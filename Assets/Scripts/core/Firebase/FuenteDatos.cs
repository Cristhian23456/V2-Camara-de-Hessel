using System;
using System.IO;
using UnityEngine;

/// <summary>De dónde salen los diálogos y las preguntas de los casos.</summary>
public enum TipoFuente
{
    /// <summary>Base nueva en Firestore (#44 · B21).</summary>
    Firebase,
    /// <summary>API antigua en Render (hoy responde HTTP 500, ver #11).</summary>
    Api,
    /// <summary>JSON de StreamingAssets/Respaldo, sin red.</summary>
    Local
}

/// <summary>
/// Único lugar donde se elige la fuente de datos (#44 · B21, B18 · #61):
/// StreamingAssets/Config/fuente_datos.json
/// <code>
/// {
///   "fuente": "firebase",          // firebase | api | local
///   "apiComoRespaldo": true,       // si Firebase falla, probar la API antigua
///   "respaldoLocal": true,         // si todo falla, usar StreamingAssets/Respaldo (también en el build)
///   "urlApi": "https://…/api"      // URL de la API antigua (única en todo el juego)
/// }
/// </code>
/// Al estar en StreamingAssets se puede cambiar también en un juego ya compilado, sin tocar código.
/// Orden con "firebase": Firebase → API (si apiComoRespaldo) → datos locales (si respaldoLocal).
/// </summary>
public static class FuenteDatos
{
    public const string RUTA_RELATIVA = "Config/fuente_datos.json";
    public const string URL_API_POR_DEFECTO = "https://api-labpsicologia.onrender.com/api";

    [Serializable]
    private class Archivo
    {
        public string fuente = null;
        public bool apiComoRespaldo = true;
        public bool respaldoLocal = true;
        public string urlApi = URL_API_POR_DEFECTO;
    }

    private static bool leida;
    private static TipoFuente actual;
    private static Archivo config = new Archivo();

    public static TipoFuente Actual
    {
        get
        {
            Asegurar();
            return actual;
        }
    }

    /// <summary>Si Firebase falla, ¿se intenta la API antigua antes que los datos locales?</summary>
    public static bool ApiComoRespaldo { get { Asegurar(); return config.apiComoRespaldo; } }

    /// <summary>Si todo falla, ¿se usan los datos de StreamingAssets/Respaldo? (también en el build)</summary>
    public static bool RespaldoLocal { get { Asegurar(); return config.respaldoLocal; } }

    /// <summary>URL base de la API antigua (sin barra final). La usan ApiManager y LoadData.</summary>
    public static string UrlApi
    {
        get
        {
            Asegurar();
            string u = string.IsNullOrWhiteSpace(config.urlApi) ? URL_API_POR_DEFECTO : config.urlApi.Trim();
            return u.TrimEnd('/');
        }
    }

    private static void Asegurar()
    {
        if (leida) return;
        actual = Leer();
        leida = true;
    }

    // Sin recarga de dominio los estáticos sobreviven entre un Play y otro: se vuelve a leer en cada uno.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        leida = false;
    }

    private static TipoFuente Leer()
    {
        config = new Archivo();
        string ruta = Path.Combine(Application.streamingAssetsPath, RUTA_RELATIVA);
        try
        {
            if (!File.Exists(ruta))
            {
                Debug.LogWarning("[FuenteDatos] No existe " + ruta + ". Se usa Firebase.");
                return TipoFuente.Firebase;
            }

            // FromJsonOverwrite: los campos que falten en el archivo conservan sus valores por defecto.
            var archivo = new Archivo();
            JsonUtility.FromJsonOverwrite(File.ReadAllText(ruta), archivo);
            config = archivo;
            string texto = archivo.fuente != null ? archivo.fuente.Trim().ToLowerInvariant() : "";
            switch (texto)
            {
                case "firebase": return TipoFuente.Firebase;
                case "api": return TipoFuente.Api;
                case "local": return TipoFuente.Local;
            }
            Debug.LogError("[FuenteDatos] Valor no válido en " + ruta + ": usa \"firebase\", \"api\" o \"local\". Se usa Firebase.");
        }
        catch (Exception e)
        {
            Debug.LogError("[FuenteDatos] No se pudo leer " + ruta + ": " + e.Message + ". Se usa Firebase.");
        }
        return TipoFuente.Firebase;
    }
}
