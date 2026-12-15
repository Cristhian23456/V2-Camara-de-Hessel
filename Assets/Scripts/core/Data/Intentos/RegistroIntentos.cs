using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Guarda los intentos de los estudiantes (B10 · #46).
///
/// Dónde quedan:
///   Application.persistentDataPath/Intentos/intentos.json  (todos los intentos, fuente de verdad local)
///   Application.persistentDataPath/Intentos/intentos.csv   (uno por fila, para Excel)
///   Application.persistentDataPath/Intentos/respuestas.csv (una fila por respuesta)
/// En Windows: %USERPROFILE%\AppData\LocalLow\&lt;empresa&gt;\&lt;producto&gt;\Intentos
///
/// Flujo: DialogosManager llama a <see cref="Asegurar"/> al empezar cada fase y a
/// <see cref="RegistrarRespuesta"/> en cada respuesta; los cierres de fase llaman a
/// <see cref="Guardar"/>. Cuando el intento termina (completado o "Enviar y salir") se
/// encola para enviarlo a Firebase con <see cref="EnvioIntentos"/>.
/// </summary>
public static class RegistroIntentos
{
    public const string CARPETA = "Intentos";
    public const string MODO_DESARROLLADOR = "Desarrollador";
    private static readonly CultureInfo Excel = CultureInfo.GetCultureInfo("es-ES"); // coma decimal
    private static readonly object candado = new object();

    /// <summary>El intento que se está jugando ahora (null si no hay).</summary>
    public static IntentoRegistro Actual { get; private set; }

    /// <summary>Se dispara cuando un intento queda cerrado (para enviarlo o mostrar resultados).</summary>
    public static event Action<IntentoRegistro> IntentoCerrado;

    public static string Carpeta => Path.Combine(Application.persistentDataPath, CARPETA);
    public static string RutaJson => Path.Combine(Carpeta, "intentos.json");
    public static string RutaCsv => Path.Combine(Carpeta, "intentos.csv");
    public static string RutaCsvRespuestas => Path.Combine(Carpeta, "respuestas.csv");

    // ------------------------------------------------------------------
    // Ciclo del intento
    // ------------------------------------------------------------------

    /// <summary>Abre un intento si no hay uno en curso para ese caso.</summary>
    public static IntentoRegistro Asegurar(int caso, string modo, string fase)
    {
        if (Actual != null && Actual.caso == caso && Actual.estado == IntentoRegistro.EN_CURSO)
            return Actual;

        var datos = DataUsers.Instance;
        Actual = new IntentoRegistro
        {
            id = Guid.NewGuid().ToString("N"),
            usuario = datos != null ? datos.username : "",
            nombre = datos != null ? datos.nombre : "",
            email = datos != null ? datos.email : "",
            cedula = "",
            caso = caso,
            // Las partidas del modo desarrollador (B03) se guardan en disco pero nunca se suben.
            modo = ModoDesarrollo.Activo ? MODO_DESARROLLADOR : (string.IsNullOrEmpty(modo) ? "Simulador" : modo),
            faseInicio = fase,
            inicioUtc = AhoraUtc(),
            versionJuego = Application.version,
        };
        return Actual;
    }

    public static void RegistrarRespuesta(string fase, string preguntaId, string pregunta, string respuesta, bool esCorrecta, double puntos)
    {
        if (Actual == null) return;
        int previas = 0;
        foreach (var r in Actual.respuestas) if (r.preguntaId == preguntaId) previas++;
        Actual.respuestas.Add(new RespuestaRegistro
        {
            fase = fase,
            preguntaId = preguntaId,
            pregunta = pregunta,
            respuesta = respuesta != null ? respuesta.Trim() : "",
            esCorrecta = esCorrecta,
            puntos = puntos,
            intentoNumero = previas + 1,
            fechaUtc = AhoraUtc(),
        });
    }

    /// <summary>
    /// Guarda el estado del intento en curso. <paramref name="estado"/>: EN_CURSO al terminar una
    /// fase y seguir, PARCIAL al "Enviar y salir", COMPLETADO al terminar el caso.
    /// </summary>
    public static IntentoRegistro Guardar(string estado, string faseTerminada, Calificacion calificacion)
    {
        if (Actual == null) return null;
        var intento = Actual;

        intento.estado = estado;
        if (!string.IsNullOrEmpty(faseTerminada)) intento.faseAlcanzada = faseTerminada;
        if (calificacion != null) CopiarNota(intento, calificacion);
        if (estado != IntentoRegistro.EN_CURSO)
        {
            intento.finUtc = AhoraUtc();
            Actual = null;
        }

        try { Persistir(intento); }
        catch (Exception e) { Debug.LogError($"[RegistroIntentos] No se pudo guardar el intento: {e.Message}"); }

        if (estado != IntentoRegistro.EN_CURSO)
            IntentoCerrado?.Invoke(intento);
        return intento;
    }

    /// <summary>
    /// Nota del intento. Si hay una rúbrica activa (B11) la calcula ella; si no, se usa la
    /// fórmula histórica de Calificacion: 10 × puntos / puntos posibles.
    /// </summary>
    public static Func<IntentoRegistro, Calificacion, bool> CalcularNota;

    private static void CopiarNota(IntentoRegistro intento, Calificacion c)
    {
        intento.puntos = Math.Round(c.puntuacionActual, 2);
        intento.puntosPosibles = Math.Round(c.valorCalificacionTotal, 2);
        intento.porcentajeAvance = Math.Round(c.ValorPorcentaje, 0);

        if (CalcularNota == null || !CalcularNota(intento, c))
        {
            double nota = c.valorCalificacionTotal > 0 ? 10.0 * c.puntuacionActual / c.valorCalificacionTotal : 0;
            intento.nota = Math.Round(Math.Max(0, Math.Min(10, nota)), 2);
            intento.aprobado = intento.nota >= intento.notaAprobacion;
        }
    }

    // ------------------------------------------------------------------
    // Disco
    // ------------------------------------------------------------------

    public static ListaIntentos LeerTodos()
    {
        lock (candado)
        {
            try
            {
                if (File.Exists(RutaJson))
                {
                    var lista = JsonUtility.FromJson<ListaIntentos>(File.ReadAllText(RutaJson, Encoding.UTF8));
                    if (lista != null && lista.intentos != null) return lista;
                }
            }
            catch (Exception e)
            {
                // No se pisa el archivo dañado: se aparta para poder revisarlo.
                Debug.LogError($"[RegistroIntentos] intentos.json ilegible ({e.Message}); se aparta como copia.");
                try { File.Move(RutaJson, RutaJson + "." + DateTime.Now.ToString("yyyyMMddHHmmss") + ".danado"); } catch { }
            }
            return new ListaIntentos();
        }
    }

    /// <summary>Inserta o actualiza el intento (por id) y regenera los CSV.</summary>
    public static void Persistir(IntentoRegistro intento)
    {
        lock (candado)
        {
            Directory.CreateDirectory(Carpeta);
            var lista = LeerTodos();
            int i = lista.intentos.FindIndex(x => x.id == intento.id);
            if (i >= 0) lista.intentos[i] = intento; else lista.intentos.Add(intento);
            EscribirSeguro(RutaJson, JsonUtility.ToJson(lista, true));
            ExportarCsv(lista);
        }
    }

    public static void MarcarEnviado(string id)
    {
        lock (candado)
        {
            var lista = LeerTodos();
            var intento = lista.intentos.Find(x => x.id == id);
            if (intento == null || intento.enviado) return;
            intento.enviado = true;
            EscribirSeguro(RutaJson, JsonUtility.ToJson(lista, true));
            ExportarCsv(lista);
        }
    }

    public static void MarcarRechazado(string id, string motivo)
    {
        lock (candado)
        {
            var lista = LeerTodos();
            var intento = lista.intentos.Find(x => x.id == id);
            if (intento == null) return;
            intento.rechazado = true;
            intento.errorEnvio = motivo;
            EscribirSeguro(RutaJson, JsonUtility.ToJson(lista, true));
            ExportarCsv(lista);
        }
    }

    /// <summary>
    /// Intentos cerrados que faltan subir. Se omiten los rechazados, los del modo desarrollador
    /// y los que no tienen usuario (las reglas de Firebase lo exigen).
    /// </summary>
    public static List<IntentoRegistro> PendientesDeEnvio()
    {
        var lista = LeerTodos();
        return lista.intentos.FindAll(x => !x.enviado && !x.rechazado && x.estado != IntentoRegistro.EN_CURSO
                                           && x.modo != MODO_DESARROLLADOR
                                           && !string.IsNullOrEmpty(x.usuario) && (x.caso == 1 || x.caso == 4));
    }

    // Escribe en un temporal y luego reemplaza, para no dejar el archivo a medias si el juego se cierra.
    private static void EscribirSeguro(string ruta, string contenido)
    {
        string tmp = ruta + ".tmp";
        File.WriteAllText(tmp, contenido, new UTF8Encoding(false));
        if (File.Exists(ruta)) File.Replace(tmp, ruta, null);
        else File.Move(tmp, ruta);
    }

    // ------------------------------------------------------------------
    // CSV para el docente (Excel en español: separador ';', UTF-8 con BOM)
    // ------------------------------------------------------------------

    public static void ExportarCsv(ListaIntentos lista = null)
    {
        if (lista == null) lista = LeerTodos();
        Directory.CreateDirectory(Carpeta);

        var sb = new StringBuilder();
        Fila(sb, "id", "usuario", "nombre", "email", "cedula", "caso", "modo", "estado", "fase_inicio", "fase_alcanzada",
             "inicio", "fin", "duracion_min", "nota", "nota_maxima", "aprobado", "puntos", "puntos_posibles",
             "avance_%", "respuestas_correctas", "respuestas_total", "enviado_firebase", "error_envio", "version");
        foreach (var x in lista.intentos)
        {
            Fila(sb, x.id, x.usuario, x.nombre, x.email, x.cedula, x.caso.ToString(), x.modo, x.estado, x.faseInicio, x.faseAlcanzada,
                 Local(x.inicioUtc), Local(x.finUtc), Duracion(x), Num(x.nota), Num(x.notaMaxima), x.aprobado ? "Sí" : "No",
                 Num(x.puntos), Num(x.puntosPosibles), Num(x.porcentajeAvance), x.RespuestasCorrectas.ToString(),
                 x.respuestas.Count.ToString(), x.enviado ? "Sí" : "No", x.errorEnvio, x.versionJuego);
        }
        File.WriteAllText(RutaCsv, sb.ToString(), new UTF8Encoding(true));

        sb.Clear();
        Fila(sb, "intento_id", "usuario", "caso", "fase", "pregunta_id", "pregunta", "respuesta", "correcta", "puntos", "intento_n", "fecha");
        foreach (var x in lista.intentos)
            foreach (var r in x.respuestas)
                Fila(sb, x.id, x.usuario, x.caso.ToString(), r.fase, r.preguntaId, r.pregunta, r.respuesta,
                     r.esCorrecta ? "Sí" : "No", Num(r.puntos), r.intentoNumero.ToString(), Local(r.fechaUtc));
        File.WriteAllText(RutaCsvRespuestas, sb.ToString(), new UTF8Encoding(true));
    }

    private static void Fila(StringBuilder sb, params string[] celdas)
    {
        for (int i = 0; i < celdas.Length; i++)
        {
            if (i > 0) sb.Append(';');
            string c = celdas[i] ?? "";
            // Evita que Excel interprete textos como fórmulas (=, +, -, @).
            if (c.Length > 0 && "=+-@".IndexOf(c[0]) >= 0 && !double.TryParse(c, NumberStyles.Any, Excel, out _)) c = "'" + c;
            if (c.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0) c = "\"" + c.Replace("\"", "\"\"") + "\"";
            sb.Append(c);
        }
        sb.Append("\r\n");
    }

    private static string Num(double v) => v.ToString("0.##", Excel);

    private static string Local(string iso)
    {
        if (string.IsNullOrEmpty(iso)) return "";
        return DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d)
            ? d.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss", Excel) : iso;
    }

    private static string Duracion(IntentoRegistro x)
    {
        if (DateTime.TryParse(x.inicioUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var a) &&
            DateTime.TryParse(x.finUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var b))
            return Num(Math.Round((b - a).TotalMinutes, 1));
        return "";
    }

    public static string AhoraUtc() => DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
}
