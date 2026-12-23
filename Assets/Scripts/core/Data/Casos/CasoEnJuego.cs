using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// El caso que se está jugando y su paquete (E2 · #66). Reemplaza los "if (nroCaso == 1/4)":
/// todo lo que cambia de un caso a otro se lee de aquí.
///
/// - Los casos disponibles son los paquetes StreamingAssets/Respaldo/casoN.json que existan:
///   para agregar un caso basta con agregar su archivo (y, si se usa Firebase, importarlo).
/// - La escena tiene dos juegos de objetos por caso (personajes, puertas, escenarios, cuestionario
///   de Beck): el del caso 1 y el del caso 4. Un caso nuevo elige uno con escena.personajesCasos
///   (0-1 = juego del caso 1, 2-3 = juego del caso 4).
/// </summary>
public static class CasoEnJuego
{
    public const string CARPETA = "Respaldo";

    [Serializable] private class Archivo { public PaqueteCaso caso; }

    /// <summary>Número del caso en juego (0 si todavía no hay).</summary>
    public static int Id { get; private set; }

    /// <summary>Bloque "caso" del paquete. Nunca es null después de Elegir.</summary>
    public static PaqueteCaso Paquete { get; private set; } = new PaqueteCaso();

    /// <summary>Juego de objetos de la escena que usa este caso: 1 o 4.</summary>
    public static int Conjunto
    {
        get
        {
            int[] p = Paquete.escena != null ? Paquete.escena.personajesCasos : null;
            if (p != null && p.Length > 0) return p[0] >= 2 ? 4 : 1;
            return Id == 4 ? 4 : 1;
        }
    }

    public static bool UsaEscenaCaso1 => Conjunto == 1;
    public static bool UsaEscenaCaso4 => Conjunto == 4;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Id = 0;
        Paquete = new PaqueteCaso();
    }

    // ------------------------------------------------------------------
    //  Elegir el caso
    // ------------------------------------------------------------------

    /// <summary>
    /// Números de los paquetes casoN.json disponibles, ordenados. Los marcados "soloPrueba" solo
    /// cuentan en el modo desarrollador.
    /// </summary>
    public static List<int> Disponibles()
    {
        var ids = new List<int>();
        string carpeta = Path.Combine(Application.streamingAssetsPath, CARPETA);
        if (!Directory.Exists(carpeta)) return ids;
        foreach (string ruta in Directory.GetFiles(carpeta, "caso*.json"))
        {
            Match m = Regex.Match(Path.GetFileNameWithoutExtension(ruta), @"^caso(\d+)$");
            if (!m.Success) continue;
            int id = int.Parse(m.Groups[1].Value);
            if (!ModoDesarrollo.Activo)
            {
                PaqueteCaso p = LeerLocal(id);
                if (p == null || p.soloPrueba) continue;
            }
            ids.Add(id);
        }
        ids.Sort();
        return ids;
    }

    /// <summary>Elige el caso: el pedido (p. ej. "Volver a intentarlo") o uno al azar entre los disponibles.</summary>
    public static int Elegir(int pedido = 0)
    {
        List<int> disponibles = Disponibles();
        int id;
        if (pedido != 0 && disponibles.Contains(pedido)) id = pedido;
        else if (disponibles.Count > 0) id = disponibles[UnityEngine.Random.Range(0, disponibles.Count)];
        else
        {
            Debug.LogError("[CasoEnJuego] No hay paquetes de caso en StreamingAssets/" + CARPETA + ".");
            id = pedido != 0 ? pedido : 1;
        }
        Usar(id, LeerLocal(id));
        return id;
    }

    /// <summary>Reemplaza el bloque "caso" (p. ej. con el que llega de Firebase) si es válido.</summary>
    public static void ActualizarDesdeJson(string json, string origen)
    {
        PaqueteCaso p = Interpretar(json, origen);
        if (p != null && p.id == Id) Usar(Id, p);
    }

    private static void Usar(int id, PaqueteCaso paquete)
    {
        Id = id;
        Paquete = paquete ?? new PaqueteCaso { id = id };
        if (paquete == null) Debug.LogError($"[CasoEnJuego] Sin paquete para el caso {id}: se usan valores vacíos.");
        else Debug.Log($"[CasoEnJuego] Caso {id}: {paquete.titulo} (escena del caso {Conjunto}).");
    }

    private static PaqueteCaso LeerLocal(int id)
    {
        string ruta = Path.Combine(Application.streamingAssetsPath, CARPETA, $"caso{id}.json");
        if (!File.Exists(ruta)) return null;
        try { return Interpretar(File.ReadAllText(ruta), ruta); }
        catch (Exception e)
        {
            Debug.LogError($"[CasoEnJuego] No se pudo leer {ruta}: {e.Message}");
            return null;
        }
    }

    /// <summary>Acepta el archivo completo ({"caso": {...}, ...}) o solo el bloque "caso".</summary>
    private static PaqueteCaso Interpretar(string json, string origen)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            Archivo a = JsonUtility.FromJson<Archivo>(json);
            PaqueteCaso p = a != null && a.caso != null && a.caso.id != 0 ? a.caso : JsonUtility.FromJson<PaqueteCaso>(json);
            if (p == null || p.id == 0) { Debug.LogError($"[CasoEnJuego] {origen} no tiene un bloque \"caso\" con id."); return null; }
            return p;
        }
        catch (Exception e)
        {
            Debug.LogError($"[CasoEnJuego] Paquete inválido ({origen}): {e.Message}");
            return null;
        }
    }

    // ------------------------------------------------------------------
    //  Consultas que usan los scripts del juego
    // ------------------------------------------------------------------

    /// <summary>Posición (desde 0) tras la cual ocurre un evento, o -1.</summary>
    public static int Evento(string fase, string nombre)
    {
        PaqueteCaso.EventosCaso e = Paquete.eventos;
        if (e == null) return -1;
        switch (fase + "." + nombre)
        {
            case "Inicial.consentimiento": return e.Inicial.consentimiento;
            case "Inicial.atencion": return e.Inicial.atencion;
            case "Desarrollo.pacienteSeSienta": return e.Desarrollo.pacienteSeSienta;
            case "Desarrollo.aplicarTest": return e.Desarrollo.aplicarTest;
            case "Final.pacienteSeSienta": return e.Final.pacienteSeSienta;
            default: return -1;
        }
    }

    /// <summary>Índice del cuestionario de Beck en la escena ("uiCuestionarioBeck[3]" → 3).</summary>
    public static int IndiceCuestionarioBeck
    {
        get
        {
            Match m = Regex.Match(Paquete.beck != null ? Paquete.beck.cuestionario ?? "" : "", @"\[(\d+)\]");
            return m.Success ? int.Parse(m.Groups[1].Value) : Conjunto - 1;
        }
    }

    public static bool CoincideRespuesta(string esperada, string respuesta)
    {
        return !string.IsNullOrEmpty(esperada) && respuesta == esperada; // exacto: hay respuestas con espacio final
    }
}
