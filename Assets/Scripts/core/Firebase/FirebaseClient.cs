using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Cliente de Firestore por API REST (#44 · B21), sin el SDK de Firebase.
/// Todas las operaciones son corrutinas: yield return cliente.LeerCaso(1, resultado).
///
/// Cada equipo usa una identidad anónima de Firebase. No reemplaza al login de campus3d: solo
/// permite que las reglas de Firestore exijan una sesión y que cada quien cree sus intentos.
/// </summary>
public class FirebaseClient
{
    public class Resultado
    {
        public bool Exito;
        public string MensajeUsuario;
        public long Codigo;
        public string Cuerpo;
    }

    /// <summary>Contenido completo de un caso: las tres fases, ya con sus preguntas.</summary>
    public class ContenidoCaso : Resultado
    {
        public List<Dialogos> Inicial;
        public List<Dialogos> Desarrollo;
        public List<Dialogos> Final;
        /// <summary>Bloque "caso" del paquete (E2), si el importador lo subió; si no, null.</summary>
        public string PaqueteJson;
    }

    private const string LogTag = "[Firebase]";
    private const string PREF_REFRESH = "Firebase.SesionAnonima";
    private const int TIMEOUT = 20;
    private const int MAX_INTENTOS = 3;
    private const int TAMANO_PAGINA = 300;

    // Direcciones de Google; solo cambian en las pruebas.
    public static string UrlFirestore = "https://firestore.googleapis.com/v1";
    public static string UrlRegistro = "https://identitytoolkit.googleapis.com/v1/accounts:signUp";
    public static string UrlRenovacion = "https://securetoken.googleapis.com/v1/token";

    private static string idToken;
    private static string uid;
    private static DateTime vence = DateTime.MinValue;

    private readonly FirebaseConfig config;

    public FirebaseClient(FirebaseConfig config)
    {
        this.config = config;
    }

    private string Documentos
    {
        get { return UrlFirestore + "/projects/" + Uri.EscapeDataString(config.projectId) + "/databases/(default)/documents/"; }
    }

    // =====================================================================
    //  Casos (solo lectura)
    // =====================================================================
    public IEnumerator LeerCaso(int caso, ContenidoCaso salida)
    {
        var sesion = new Resultado();
        yield return AsegurarSesion(sesion);
        if (!sesion.Exito) { salida.MensajeUsuario = sesion.MensajeUsuario; yield break; }

        var dialogos = new List<FirestoreJson.Documento>();
        var paso = new Resultado();
        yield return LeerColeccion("casos/caso" + caso + "/dialogos", dialogos, paso);
        if (!paso.Exito) { salida.MensajeUsuario = paso.MensajeUsuario; yield break; }

        var preguntas = new List<FirestoreJson.Documento>();
        paso = new Resultado();
        yield return LeerColeccion("casos/caso" + caso + "/preguntas", preguntas, paso);
        if (!paso.Exito) { salida.MensajeUsuario = paso.MensajeUsuario; yield break; }

        // E2 (#66): el bloque "caso" del paquete va como texto en casos/casoN.paqueteJson (opcional).
        var docCaso = new Resultado();
        yield return Enviar(() => Autorizar(UnityWebRequest.Get(Documentos + "casos/caso" + caso)), "leer el paquete del caso", docCaso);
        if (docCaso.Exito)
        {
            try
            {
                var doc = FirestoreJson.Parsear(docCaso.Cuerpo) as Dictionary<string, object>;
                object campos;
                if (doc != null && doc.TryGetValue("fields", out campos))
                {
                    var leido = FirestoreJson.LeerCampos(campos);
                    string paquete = FirestoreJson.Texto(leido, "paqueteJson");
                    if (paquete.Length > 0) salida.PaqueteJson = paquete;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogTag + " No se pudo leer el paquete del caso " + caso + ": " + e.Message);
            }
        }

        string error = Armar(caso, dialogos, preguntas, salida);
        if (error != null)
        {
            Debug.LogError(LogTag + " Contenido incompleto: " + error + " Vuelve a ejecutar el importador (docs/FIREBASE.md).");
            salida.MensajeUsuario = "El contenido del caso está incompleto en el servidor. Avisa al docente.";
            yield break;
        }

        Debug.Log(LogTag + " Caso " + caso + ": " + dialogos.Count + " diálogos y " + preguntas.Count + " preguntas.");
        salida.Exito = true;
    }

    private IEnumerator LeerColeccion(string ruta, List<FirestoreJson.Documento> destino, Resultado salida)
    {
        string pagina = null;
        do
        {
            string url = Documentos + ruta + "?pageSize=" + TAMANO_PAGINA;
            if (!string.IsNullOrEmpty(pagina)) url += "&pageToken=" + Uri.EscapeDataString(pagina);

            var http = new Resultado();
            yield return Enviar(() => Autorizar(UnityWebRequest.Get(url)), "leer " + ruta, http);
            if (!http.Exito) { salida.MensajeUsuario = http.MensajeUsuario; yield break; }

            string problema = null;
            try
            {
                destino.AddRange(FirestoreJson.LeerPagina(http.Cuerpo, out pagina));
            }
            catch (Exception e)
            {
                problema = e.Message;
            }
            if (problema != null)
            {
                Debug.LogError(LogTag + " Respuesta no válida al leer " + ruta + ": " + problema);
                salida.MensajeUsuario = "El servidor envió datos que el juego no entiende. Avisa al docente.";
                yield break;
            }
        } while (!string.IsNullOrEmpty(pagina));

        salida.Exito = true;
    }

    // ---------------- De documentos de Firestore a Dialogos / Preguntas ----------------

    /// <summary>
    /// Llena las tres fases. Devuelve el motivo si falta algo: es mejor avisar al cargar que
    /// fallar a mitad de la entrevista.
    /// </summary>
    private static string Armar(int caso, List<FirestoreJson.Documento> dialogos,
                                List<FirestoreJson.Documento> docsPreguntas, ContenidoCaso salida)
    {
        var preguntas = new Dictionary<string, Preguntas>();
        foreach (FirestoreJson.Documento doc in docsPreguntas) preguntas[doc.Id] = APregunta(doc);

        string error;
        salida.Inicial = ArmarFase(caso, "Inicial", dialogos, preguntas, out error);
        if (error == null) salida.Desarrollo = ArmarFase(caso, "Desarrollo", dialogos, preguntas, out error);
        if (error == null) salida.Final = ArmarFase(caso, "Final", dialogos, preguntas, out error);
        return error;
    }

    private static List<Dialogos> ArmarFase(int caso, string fase, List<FirestoreJson.Documento> docs,
                                            Dictionary<string, Preguntas> preguntas, out string error)
    {
        error = null;
        var lista = new List<Dialogos>();
        foreach (FirestoreJson.Documento doc in docs)
        {
            Dictionary<string, object> c = doc.Campos;
            if (FirestoreJson.Texto(c, "fase") != fase) continue;

            var d = new Dialogos(
                FirestoreJson.Entero(c, "orden"),
                FirestoreJson.Texto(c, "contenido"),
                FirestoreJson.Logico(c, "tienePregunta"),
                FirestoreJson.Texto(c, "preguntaId"),
                FirestoreJson.Texto(c, "personaje"),
                caso, null,
                FirestoreJson.Logico(c, "esImportante"));

            if (d.tienePregunta)
            {
                Preguntas p;
                if (!preguntas.TryGetValue(d.preguntaId, out p) || p.respuestas.Length == 0)
                {
                    error = "el diálogo " + d.orden + " de la fase " + fase + " (caso " + caso + ") usa la pregunta '" +
                            d.preguntaId + "', que no existe o no tiene respuestas.";
                    return null;
                }
                d.pregunta = p;
            }
            lista.Add(d);
        }

        if (lista.Count == 0)
        {
            error = "el caso " + caso + " no tiene diálogos para la fase " + fase + ".";
            return null;
        }
        lista.Sort((a, b) => a.orden.CompareTo(b.orden));
        return lista;
    }

    private static Preguntas APregunta(FirestoreJson.Documento doc)
    {
        Dictionary<string, object> c = doc.Campos;
        var respuestas = new List<Respuestas>();
        object valor;
        if (c.TryGetValue("respuestas", out valor) && valor is List<object>)
        {
            foreach (object o in (List<object>)valor)
            {
                var r = o as Dictionary<string, object>;
                if (r == null) continue;
                respuestas.Add(new Respuestas(FirestoreJson.Texto(r, "retroalimentacion"), FirestoreJson.Logico(r, "esCorrecta"),
                                              FirestoreJson.Texto(r, "respuesta"), null, FirestoreJson.Texto(r, "srcAudio")));
            }
        }
        return new Preguntas(FirestoreJson.Entero(c, "calificacion"), FirestoreJson.Logico(c, "tieneDialogo"),
                             FirestoreJson.Texto(c, "personajePregunta"), FirestoreJson.Texto(c, "pregunta"),
                             respuestas.ToArray(), FirestoreJson.Texto(c, "srcAudio"), null, doc.Id);
    }

    // =====================================================================
    //  Intentos (solo crear)
    // =====================================================================
    /// <summary>
    /// Guarda un intento terminado. Es seguro reintentar con el mismo IntentoRemoto.id: si ya se
    /// había guardado (p. ej. se cortó la red antes de recibir la respuesta) cuenta como éxito.
    /// </summary>
    public IEnumerator CrearIntento(IntentoRemoto intento, Resultado salida)
    {
        var sesion = new Resultado();
        yield return AsegurarSesion(sesion);
        if (!sesion.Exito) { salida.MensajeUsuario = sesion.MensajeUsuario; yield break; }

        string id = Uri.EscapeDataString(intento.id);
        string json = FirestoreJson.Escribir(intento.ACampos(uid));
        var http = new Resultado();
        yield return Enviar(() => Autorizar(PostJson(Documentos + "intentos?documentId=" + id, json)), "guardar el intento", http);

        bool guardado = http.Exito || http.Codigo == 409;
        if (!guardado && http.Codigo == 403)
        {
            // Crear sobre un documento que ya existe puede salir como "prohibido": se mira si ya es nuestro.
            var previo = new Resultado();
            yield return Enviar(() => Autorizar(UnityWebRequest.Get(Documentos + "intentos/" + id)), "comprobar el intento", previo);
            guardado = previo.Exito;
        }

        salida.Exito = guardado;
        salida.Codigo = http.Codigo;
        salida.MensajeUsuario = guardado ? null : http.MensajeUsuario;
    }

    // =====================================================================
    //  Sesión anónima
    // =====================================================================
    private IEnumerator AsegurarSesion(Resultado salida)
    {
        if (!string.IsNullOrEmpty(idToken) && DateTime.UtcNow < vence) { salida.Exito = true; yield break; }

        string clave = "?key=" + Uri.EscapeDataString(config.apiKey);

        // Se reutiliza la identidad del equipo: crear una por partida agotaría el límite de
        // altas por IP, que en el laboratorio comparten todas las computadoras.
        string refresh = PlayerPrefs.GetString(PREF_REFRESH, "");
        if (!string.IsNullOrEmpty(refresh))
        {
            string cuerpo = "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(refresh);
            var renovar = new Resultado();
            yield return Enviar(() => Post(UrlRenovacion + clave, cuerpo, "application/x-www-form-urlencoded"), "renovar la sesión", renovar);
            if (renovar.Exito && GuardarSesion(renovar.Cuerpo, "id_token", "refresh_token", "expires_in", "user_id"))
            {
                salida.Exito = true;
                yield break;
            }
            if (!renovar.Exito && renovar.Codigo != 400) { salida.MensajeUsuario = renovar.MensajeUsuario; yield break; }
            PlayerPrefs.DeleteKey(PREF_REFRESH); // la identidad ya no vale (otro proyecto o borrada)
        }

        var registro = new Resultado();
        yield return Enviar(() => PostJson(UrlRegistro + clave, "{\"returnSecureToken\":true}"), "iniciar la sesión anónima", registro);
        if (registro.Exito && GuardarSesion(registro.Cuerpo, "idToken", "refreshToken", "expiresIn", "localId"))
        {
            salida.Exito = true;
            yield break;
        }
        if (registro.Codigo == 400)
            Debug.LogError(LogTag + " Revisa que el proveedor Anónimo esté activado en Authentication y que la apiKey sea correcta.");
        salida.MensajeUsuario = registro.MensajeUsuario ?? "No se pudo iniciar la sesión con el servidor. Avisa al docente.";
    }

    private static bool GuardarSesion(string json, string claveToken, string claveRefresh, string claveExpira, string claveUid)
    {
        Dictionary<string, object> r;
        try { r = FirestoreJson.Parsear(json) as Dictionary<string, object>; }
        catch (FormatException) { return false; }
        if (r == null) return false;

        string token = FirestoreJson.Texto(r, claveToken);
        string usuario = FirestoreJson.Texto(r, claveUid);
        if (token.Length == 0 || usuario.Length == 0) return false;

        int segundos;
        if (!int.TryParse(FirestoreJson.Texto(r, claveExpira), out segundos)) segundos = 3600;
        idToken = token;
        uid = usuario;
        vence = DateTime.UtcNow.AddSeconds(Math.Max(60, segundos - 120));
        PlayerPrefs.SetString(PREF_REFRESH, FirestoreJson.Texto(r, claveRefresh));
        PlayerPrefs.Save();
        return true;
    }

    private static UnityWebRequest Autorizar(UnityWebRequest r)
    {
        r.SetRequestHeader("Authorization", "Bearer " + idToken);
        return r;
    }

    // =====================================================================
    //  HTTP con reintentos
    // =====================================================================
    private static UnityWebRequest PostJson(string url, string json)
    {
        return Post(url, json, "application/json");
    }

    private static UnityWebRequest Post(string url, string cuerpo, string tipo)
    {
        var r = new UnityWebRequest(url, "POST");
        r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpo));
        r.downloadHandler = new DownloadHandlerBuffer();
        r.SetRequestHeader("Content-Type", tipo);
        return r;
    }

    private static IEnumerator Enviar(Func<UnityWebRequest> crear, string accion, Resultado salida)
    {
        float espera = 1f;
        for (int intento = 1; intento <= MAX_INTENTOS; intento++)
        {
            using (UnityWebRequest r = crear())
            {
                r.timeout = TIMEOUT;
                yield return r.SendWebRequest();

                salida.Codigo = r.responseCode;
                salida.Cuerpo = r.downloadHandler != null ? r.downloadHandler.text : "";
                if (r.result == UnityWebRequest.Result.Success)
                {
                    salida.Exito = true;
                    salida.MensajeUsuario = null;
                    yield break;
                }

                bool sinRed = r.result == UnityWebRequest.Result.ConnectionError;
                bool transitorio = sinRed || r.responseCode == 429 || r.responseCode >= 500;
                salida.MensajeUsuario = sinRed
                    ? "No hay conexión con el servidor. Verifica tu internet e inténtalo de nuevo."
                    : "El servidor rechazó la solicitud (código " + r.responseCode + "). Avisa al docente.";

                // No se imprime la URL: en las de sesión lleva la clave.
                string detalle = LogTag + " Error al " + accion + " (intento " + intento + "/" + MAX_INTENTOS + "): HTTP " +
                                 r.responseCode + " " + r.error + "\n" + salida.Cuerpo;
                if (!transitorio) { Debug.LogError(detalle); yield break; }
                Debug.LogWarning(detalle);
            }
            if (intento == MAX_INTENTOS) yield break;
            yield return new WaitForSecondsRealtime(espera);
            espera *= 2f;
        }
    }
}
