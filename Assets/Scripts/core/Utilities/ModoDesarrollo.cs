using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Modo desarrollador (#26 · B03).
/// - Solo existe en el Editor: se activa desde Tools ▸ Desarrollo ▸ Modo desarrollador.
///   En un build NUNCA está activo (la preferencia vive en EditorPrefs).
/// - Con el modo activo, Play arranca directo en SampleScene con un usuario de prueba
///   (sin login) y ApiManager usa los datos locales en lugar de la API.
/// - Respaldo: si la API falla, ApiManager puede cargar los diálogos desde
///   StreamingAssets/Respaldo/caso{N}.json. Permitido en el Editor y en builds de desarrollo
///   (Development Build), nunca en el build final que reciben los estudiantes.
/// </summary>
public static class ModoDesarrollo
{
    public const string PREF_KEY = "CamaraGesell.ModoDesarrollo";
    public const string ESCENA_SIMULACION = "Assets/Scenes/SampleScene.unity";
    public const string CARPETA_RESPALDO = "Respaldo";

    /// <summary>true solo en el Editor y con el modo activado en el menú.</summary>
    public static bool Activo
    {
        get
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(PREF_KEY, false);
#else
            return false;
#endif
        }
    }

    /// <summary>Si ApiManager puede usar los datos locales cuando la API falla.</summary>
    public static bool PermitirRespaldoLocal => Application.isEditor || Debug.isDebugBuild;

    /// <summary>Se pone en true cuando la sesión usa datos locales (para mostrar el aviso una vez).</summary>
    public static bool UsandoDatosLocales { get; private set; }

    // ------------------------------------------------------------------
    // Usuario de prueba: reemplaza lo que normalmente deja la escena de login
    // (el objeto "LoginController" con DataUsers, SaveData y LoadData).
    // ------------------------------------------------------------------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CrearUsuarioDePrueba()
    {
        UsandoDatosLocales = false;
        if (!Activo) return;
        if (GameObject.Find("LoginController") != null) return;

        var go = new GameObject("LoginController");
        UnityEngine.Object.DontDestroyOnLoad(go);

        var datos = go.AddComponent<DataUsers>(); // su Awake registra DataUsers.Instance
        datos.SetUsersData("Modo desarrollador", "dev", "dev@utpl.edu.ec");

        var save = go.AddComponent<SaveData>();
        save.modo = "Simulador";
        save.fechaIncio = DateTime.Now.ToString("HH:mm:ss; dd MMMM yyyy");

        go.AddComponent<LoadData>();

        Debug.LogWarning("[ModoDesarrollo] Activo: se omitió el login y se usa un usuario de prueba. " +
                         "Desactívalo en Tools ▸ Desarrollo ▸ Modo desarrollador.");
    }

    // ------------------------------------------------------------------
    // Datos locales
    // ------------------------------------------------------------------
    [Serializable]
    private class RespaldoCaso
    {
        public List<Dialogos> Inicial;
        public List<Dialogos> Desarrollo;
        public List<Dialogos> Final;
    }

    private static readonly Dictionary<int, RespaldoCaso> cache = new Dictionary<int, RespaldoCaso>();

    public static string RutaRespaldo(int caso)
    {
        return Path.Combine(Application.streamingAssetsPath, CARPETA_RESPALDO, $"caso{caso}.json");
    }

    /// <summary>Lee los diálogos de una fase desde el JSON local. Devuelve false si no hay datos.</summary>
    public static bool IntentarCargarFase(int caso, string fase, out List<Dialogos> dialogos)
    {
        dialogos = null;
        RespaldoCaso respaldo = LeerRespaldo(caso);
        if (respaldo == null) return false;

        List<Dialogos> lista = fase == "Inicial" ? respaldo.Inicial
                             : fase == "Desarrollo" ? respaldo.Desarrollo
                             : fase == "Final" ? respaldo.Final
                             : null;
        if (lista == null || lista.Count == 0)
        {
            Debug.LogError($"[ModoDesarrollo] {RutaRespaldo(caso)} no tiene diálogos para la fase '{fase}'.");
            return false;
        }

        // Copia para no modificar la caché (DialogosManager asigna audios a las preguntas)
        dialogos = new List<Dialogos>(lista.Count);
        foreach (Dialogos d in lista)
        {
            if (d == null) continue;
            if (d.tienePregunta && (d.pregunta == null || d.pregunta.respuestas == null || d.pregunta.respuestas.Length == 0))
            {
                Debug.LogError($"[ModoDesarrollo] Diálogo orden {d.orden} ({fase}) dice tener pregunta, pero no la trae en el JSON local.");
                dialogos = null;
                return false;
            }
            dialogos.Add(d);
        }

        UsandoDatosLocales = true;
        return true;
    }

    private static RespaldoCaso LeerRespaldo(int caso)
    {
        if (cache.TryGetValue(caso, out RespaldoCaso enCache)) return enCache;

        string ruta = RutaRespaldo(caso);
        if (!File.Exists(ruta))
        {
            Debug.LogError($"[ModoDesarrollo] No existe el archivo de datos locales: {ruta}");
            return null;
        }

        try
        {
            RespaldoCaso respaldo = JsonUtility.FromJson<RespaldoCaso>(File.ReadAllText(ruta));
            cache[caso] = respaldo;
            return respaldo;
        }
        catch (Exception e)
        {
            Debug.LogError($"[ModoDesarrollo] JSON local inválido ({ruta}): {e.Message}");
            return null;
        }
    }
}
