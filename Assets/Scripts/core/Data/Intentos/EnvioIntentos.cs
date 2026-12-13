using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Envía los intentos cerrados a la colección <c>intentos</c> de Firestore (B10 · #46).
///
/// Usa el cliente de B21 (#44): <see cref="FirebaseClient.CrearIntento"/>, que abre la sesión
/// anónima y no duplica si se reenvía el mismo id. La configuración es la misma de B21:
/// Assets/Resources/Config/FirebaseConfig.json (ver docs/FIREBASE.md). Sin ese archivo el
/// envío queda apagado y todo se guarda solo en disco.
///
/// Si no hay red (o el servidor falla) el intento queda pendiente y se reintenta al abrir el
/// juego, al cerrar otro intento y cada <see cref="MinutosEntreReintentos"/> minutos.
/// Si las reglas lo rechazan (400/403) se marca como rechazado para no bloquear la cola;
/// queda en intentos.json y en el CSV con el motivo.
/// </summary>
public class EnvioIntentos : MonoBehaviour
{
    private const string LogTag = "[EnvioIntentos]";
    private const float MinutosEntreReintentos = 5f;

    private static EnvioIntentos instancia;
    private FirebaseConfig config;
    private bool enviando;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        if (instancia != null) return;
        var go = new GameObject("[EnvioIntentos]");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<EnvioIntentos>();
    }

    private void Awake()
    {
        RegistroIntentos.IntentoCerrado += AlCerrarIntento;
    }

    private void OnDestroy()
    {
        RegistroIntentos.IntentoCerrado -= AlCerrarIntento;
        if (instancia == this) instancia = null;
    }

    private IEnumerator Start()
    {
        // Solo se envía cuando la fuente de datos es Firebase (B21). Con "api" o "local" no hay a dónde.
        if (FuenteDatos.Actual != TipoFuente.Firebase)
        {
            Debug.Log($"{LogTag} Fuente de datos '{FuenteDatos.Actual}': los intentos se guardan solo en disco ({RegistroIntentos.Carpeta}).");
            yield break;
        }
        config = FirebaseConfig.Cargar();
        if (config == null) yield break; // FirebaseConfig ya explicó qué falta

        while (true)
        {
            yield return EnviarPendientes();
            yield return new WaitForSecondsRealtime(MinutosEntreReintentos * 60f);
        }
    }

    private void AlCerrarIntento(IntentoRegistro _)
    {
        if (config != null && !enviando) StartCoroutine(EnviarPendientes());
    }

    private IEnumerator EnviarPendientes()
    {
        if (enviando || config == null) yield break;
        enviando = true;
        try
        {
            var cliente = new FirebaseClient(config);
            foreach (var intento in RegistroIntentos.PendientesDeEnvio())
            {
                var resultado = new FirebaseClient.Resultado();
                yield return cliente.CrearIntento(ARemoto(intento), resultado);

                if (resultado.Exito)
                {
                    RegistroIntentos.MarcarEnviado(intento.id);
                    Debug.Log($"{LogTag} Intento {intento.id} guardado en Firebase.");
                }
                else if (resultado.Codigo == 400 || resultado.Codigo == 403)
                {
                    // Las reglas no lo aceptan: reintentar no cambiaría nada.
                    RegistroIntentos.MarcarRechazado(intento.id, $"HTTP {resultado.Codigo}");
                    Debug.LogError($"{LogTag} Firebase rechazó el intento {intento.id} (HTTP {resultado.Codigo}). " +
                                   "Revisa que los campos cumplan herramientas/firebase/firestore.rules. Queda solo en disco.");
                }
                else
                {
                    Debug.LogWarning($"{LogTag} No se pudo enviar el intento {intento.id}: {resultado.MensajeUsuario} Queda pendiente.");
                    break; // sin conexión: no insistir con el resto ahora
                }
            }
        }
        finally { enviando = false; }
    }

    /// <summary>Convierte el intento local al documento que aceptan las reglas de B21.</summary>
    public static IntentoRemoto ARemoto(IntentoRegistro x)
    {
        var remoto = new IntentoRemoto
        {
            id = x.id,
            usuario = x.usuario,
            nombre = x.nombre,
            cedula = x.cedula,
            caso = x.caso,
            modo = x.modo,
            fechaInicio = Fecha(x.inicioUtc),
            fechaFin = Fecha(x.finUtc),
            nota = Math.Max(0, Math.Min(10, x.notaMaxima > 0 ? x.nota * 10.0 / x.notaMaxima : x.nota)),
            porcentaje = Math.Max(0, Math.Min(100, x.porcentajeAvance)),
        };
        if (remoto.fechaFin < remoto.fechaInicio) remoto.fechaFin = remoto.fechaInicio;

        foreach (var r in x.respuestas)
        {
            if (remoto.respuestas.Count >= 200) break; // límite de las reglas
            remoto.respuestas.Add(new RespuestaRemota
            {
                preguntaId = r.preguntaId,
                pregunta = r.pregunta,
                respuesta = r.respuesta,
                correcta = r.esCorrecta,
                puntos = r.puntos,
            });
        }
        return remoto;
    }

    private static DateTime Fecha(string iso)
    {
        return DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d)
            ? d.ToUniversalTime() : DateTime.UtcNow;
    }
}
