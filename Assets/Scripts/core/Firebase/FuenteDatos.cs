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
/// Único lugar donde se elige la fuente de datos (#44 · B21):
/// StreamingAssets/Config/fuente_datos.json → { "fuente": "firebase" | "api" | "local" }.
/// Al estar en StreamingAssets se puede cambiar también en un juego ya compilado, sin tocar código.
/// </summary>
public static class FuenteDatos
{
    public const string RUTA_RELATIVA = "Config/fuente_datos.json";

    [Serializable]
    private class Archivo
    {
        public string fuente = null;
    }

    private static bool leida;
    private static TipoFuente actual;

    public static TipoFuente Actual
    {
        get
        {
            if (!leida)
            {
                actual = Leer();
                leida = true;
            }
            return actual;
        }
    }

    // Sin recarga de dominio los estáticos sobreviven entre un Play y otro: se vuelve a leer en cada uno.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        leida = false;
    }

    private static TipoFuente Leer()
    {
        string ruta = Path.Combine(Application.streamingAssetsPath, RUTA_RELATIVA);
        try
        {
            if (!File.Exists(ruta))
            {
                Debug.LogWarning("[FuenteDatos] No existe " + ruta + ". Se usa Firebase.");
                return TipoFuente.Firebase;
            }

            Archivo archivo = JsonUtility.FromJson<Archivo>(File.ReadAllText(ruta));
            string texto = archivo != null && archivo.fuente != null ? archivo.fuente.Trim().ToLowerInvariant() : "";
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
