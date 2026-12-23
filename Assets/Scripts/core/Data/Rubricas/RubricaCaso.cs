using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rúbrica de calificación de un caso clínico (B11 · #47).
///
/// Se edita en el Inspector, sin programar: criterios, peso de cada uno, nota máxima y nota
/// de aprobación. Los assets viven en Assets/Resources/Rubricas/RubricaCaso{N}.asset y se
/// cargan solos por número de caso.
///
/// Cómo se calcula la nota:
/// - Cada criterio junta los puntos que el juego suma o resta en su actividad (preguntas de
///   cada sesión, ficha DSM, Inventario de Beck, categoría de depresión).
/// - Si todos los pesos son 0, la nota es la histórica: nota máxima × puntos / puntos posibles.
///   Así están las rúbricas de los casos 1 y 4, para que la nota no cambie sin querer.
/// - Si algún peso es mayor que 0, la nota es el promedio ponderado del logro de cada criterio
///   (puntos / posibles, entre 0 y 1). Los criterios sin actividad en la partida no cuentan.
/// </summary>
[CreateAssetMenu(fileName = "RubricaCaso", menuName = "Cámara de Gesell/Rúbrica de caso", order = 50)]
public class RubricaCaso : ScriptableObject
{
    // Ids de criterio que usa el código al sumar o restar puntos (Calificacion).
    public const string PREGUNTAS_INICIAL = "preguntas_inicial";
    public const string PREGUNTAS_DESARROLLO = "preguntas_desarrollo";
    public const string PREGUNTAS_FINAL = "preguntas_final";
    public const string FICHA_DSM = "ficha_dsm";
    public const string INVENTARIO_BECK = "inventario_beck";
    public const string CATEGORIA_BECK = "categoria_beck";
    public const string SIN_CRITERIO = "otros";

    public const string CARPETA_RESOURCES = "Rubricas";

    public static string CriterioPreguntas(string fase)
    {
        switch (fase)
        {
            case "Desarrollo": return PREGUNTAS_DESARROLLO;
            case "Final": return PREGUNTAS_FINAL;
            default: return PREGUNTAS_INICIAL;
        }
    }

    [Serializable]
    public class Criterio
    {
        [Tooltip("Id que usa el código. No lo cambies: preguntas_inicial, preguntas_desarrollo, preguntas_final, ficha_dsm, inventario_beck, categoria_beck u otros.")]
        public string id;
        [Tooltip("Nombre que ve el estudiante en el resultado.")]
        public string nombre;
        [Tooltip("Peso relativo. 0 en todos los criterios = fórmula histórica (proporcional a los puntos).")]
        [Min(0)] public float peso;
        [TextArea(2, 4)] public string retroAlta;
        [TextArea(2, 4)] public string retroMedia;
        [TextArea(2, 4)] public string retroBaja;
    }

    [Header("Caso")]
    [Min(1)] public int caso = 1;

    [Header("Notas")]
    [Min(1)] public float notaMaxima = 10f;
    [Tooltip("Nota mínima para aprobar.")]
    [Min(0)] public float notaAprobacion = 7f;

    [Header("Umbrales de retroalimentación (logro del criterio, 0 a 1)")]
    [Range(0, 1)] public float umbralAlto = 0.8f;
    [Range(0, 1)] public float umbralBajo = 0.5f;

    [Header("Criterios")]
    public List<Criterio> criterios = new List<Criterio>();

    [Header("Mensajes generales")]
    [TextArea(2, 4)] public string mensajeAprobado = "Aprobaste el caso. Revisa el desglose para ver en qué puedes mejorar.";
    [TextArea(2, 4)] public string mensajeReprobado = "Aún no alcanzas la nota mínima. Revisa la retroalimentación de cada criterio y vuelve a intentarlo.";

    /// <summary>Resultado de un criterio calculado.</summary>
    public struct ResultadoCriterio
    {
        public string id, nombre, retroalimentacion;
        public double peso, obtenido, posible, logro, nota;
    }

    public struct Resultado
    {
        public double nota;
        public bool aprobado;
        public List<ResultadoCriterio> criterios;
    }

    public bool UsaPesos
    {
        get { foreach (var c in criterios) if (c != null && c.peso > 0) return true; return false; }
    }

    /// <summary>
    /// Calcula la nota con los puntajes de cada criterio.
    /// <paramref name="puntajes"/>: id de criterio → (obtenido, posible).
    /// </summary>
    public Resultado Calcular(IList<(string id, double obtenido, double posible)> puntajes)
    {
        var res = new Resultado { criterios = new List<ResultadoCriterio>() };
        var porId = new Dictionary<string, (double obt, double pos)>();
        foreach (var p in puntajes)
        {
            string id = string.IsNullOrEmpty(p.id) ? SIN_CRITERIO : p.id;
            porId.TryGetValue(id, out var acc);
            porId[id] = (acc.obt + p.obtenido, acc.pos + p.posible);
        }

        bool usaPesos = UsaPesos;
        double totalObt = 0, totalPos = 0, sumaPesos = 0;
        foreach (var kv in porId) { totalObt += kv.Value.obt; totalPos += kv.Value.pos; }
        if (usaPesos)
            foreach (var c in criterios)
                if (c != null && c.peso > 0 && porId.TryGetValue(c.id, out var v) && v.pos > 0) sumaPesos += c.peso;

        // Criterios de la rúbrica, en su orden, y después los que no estén en ella.
        var vistos = new HashSet<string>();
        foreach (var c in criterios)
        {
            if (c == null || string.IsNullOrEmpty(c.id) || !vistos.Add(c.id)) continue;
            if (!porId.TryGetValue(c.id, out var v)) continue; // sin actividad en esta partida
            res.criterios.Add(ArmarCriterio(c.id, c.nombre, c.peso, v.obt, v.pos, c, usaPesos, totalPos, sumaPesos));
        }
        foreach (var kv in porId)
        {
            if (vistos.Contains(kv.Key)) continue;
            if (usaPesos)
                Debug.LogWarning($"[RubricaCaso] Caso {caso}: el criterio '{kv.Key}' no está en la rúbrica y no cuenta para la nota.");
            res.criterios.Add(ArmarCriterio(kv.Key, NombrePorDefecto(kv.Key), 0, kv.Value.obt, kv.Value.pos, null, usaPesos, totalPos, sumaPesos));
        }

        double nota;
        if (usaPesos)
        {
            nota = 0;
            foreach (var r in res.criterios) nota += r.nota;
        }
        else
        {
            nota = totalPos > 0 ? notaMaxima * totalObt / totalPos : 0;
        }
        res.nota = Math.Round(Math.Max(0, Math.Min(notaMaxima, nota)), 2);
        res.aprobado = res.nota >= notaAprobacion;
        return res;
    }

    private ResultadoCriterio ArmarCriterio(string id, string nombre, double peso, double obt, double pos,
                                            Criterio c, bool usaPesos, double totalPos, double sumaPesos)
    {
        double logro = pos > 0 ? Math.Max(0, Math.Min(1, obt / pos)) : (obt < 0 ? 0 : 1);
        double aporte;
        if (usaPesos) aporte = (sumaPesos > 0 && pos > 0) ? notaMaxima * peso * logro / sumaPesos : 0;
        else aporte = totalPos > 0 ? notaMaxima * obt / totalPos : 0;

        string retro = "";
        if (c != null)
            retro = logro >= umbralAlto ? c.retroAlta : logro >= umbralBajo ? c.retroMedia : c.retroBaja;

        return new ResultadoCriterio
        {
            id = id,
            nombre = string.IsNullOrEmpty(nombre) ? NombrePorDefecto(id) : nombre,
            peso = peso,
            obtenido = Math.Round(obt, 2),
            posible = Math.Round(pos, 2),
            logro = logro,
            nota = Math.Round(aporte, 2),
            retroalimentacion = retro ?? "",
        };
    }

    public static string NombrePorDefecto(string id)
    {
        switch (id)
        {
            case PREGUNTAS_INICIAL: return "Preguntas de la entrevista (sesión 1)";
            case PREGUNTAS_DESARROLLO: return "Preguntas de la sesión 2";
            case PREGUNTAS_FINAL: return "Diagnóstico presuntivo (sesión 3)";
            case FICHA_DSM: return "Ficha de criterios DSM-5-TR";
            case INVENTARIO_BECK: return "Calificación del Inventario de Beck";
            case CATEGORIA_BECK: return "Categoría de depresión (Beck)";
            default: return "Otras actividades";
        }
    }

    // ------------------------------------------------------------------
    // Carga y enlace con el registro de intentos (B10)
    // ------------------------------------------------------------------

    private static readonly Dictionary<int, RubricaCaso> cache = new Dictionary<int, RubricaCaso>();

    public static RubricaCaso Cargar(int caso)
    {
        if (cache.TryGetValue(caso, out var r) && r != null) return r;
        // E2 (#66): el paquete del caso dice qué rúbrica usa (caso.rubrica); si no, RubricaCaso{N}.
        string ruta = $"{CARPETA_RESOURCES}/RubricaCaso{caso}";
        string delPaquete = CasoEnJuego.Id == caso ? CasoEnJuego.Paquete.rubrica : null;
        if (!string.IsNullOrEmpty(delPaquete))
        {
            string p = delPaquete.Replace('\\', '/');
            int i = p.IndexOf("Resources/", System.StringComparison.Ordinal);
            if (i >= 0) p = p.Substring(i + "Resources/".Length);
            if (p.EndsWith(".asset")) p = p.Substring(0, p.Length - ".asset".Length);
            ruta = p;
        }
        r = Resources.Load<RubricaCaso>(ruta);
        if (r == null) Debug.LogWarning($"[RubricaCaso] No hay rúbrica para el caso {caso} (Resources/{ruta}). Se usa la fórmula histórica.");
        cache[caso] = r;
        return r;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Enlazar()
    {
        cache.Clear();
        RegistroIntentos.CalcularNota = AplicarAlIntento;
    }

    /// <summary>Calcula la nota del intento con la rúbrica de su caso y llena el desglose.</summary>
    public static bool AplicarAlIntento(IntentoRegistro intento, Calificacion calificacion)
    {
        var rubrica = Cargar(intento.caso);
        if (rubrica == null || calificacion == null) return false;

        var puntajes = new List<(string, double, double)>();
        foreach (var p in calificacion.porCriterio) puntajes.Add((p.criterio, p.obtenido, p.posible));
        var res = rubrica.Calcular(puntajes);

        intento.nota = res.nota;
        intento.notaMaxima = rubrica.notaMaxima;
        intento.notaAprobacion = rubrica.notaAprobacion;
        intento.aprobado = res.aprobado;
        intento.criterios.Clear();
        foreach (var c in res.criterios)
            intento.criterios.Add(new CriterioRegistro
            {
                id = c.id,
                nombre = c.nombre,
                peso = c.peso,
                obtenido = c.obtenido,
                posible = c.posible,
                nota = c.nota,
                retroalimentacion = c.retroalimentacion,
            });
        return true;
    }
}
