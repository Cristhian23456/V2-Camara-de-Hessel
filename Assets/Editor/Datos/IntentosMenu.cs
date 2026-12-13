using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menú para revisar los intentos guardados en esta computadora (B10 · #46).
/// En un build, los mismos archivos están en Application.persistentDataPath/Intentos.
/// </summary>
public static class IntentosMenu
{
    [MenuItem("Tools/Datos/Abrir carpeta de intentos", priority = 20)]
    private static void AbrirCarpeta()
    {
        Directory.CreateDirectory(RegistroIntentos.Carpeta);
        EditorUtility.RevealInFinder(File.Exists(RegistroIntentos.RutaCsv) ? RegistroIntentos.RutaCsv : RegistroIntentos.Carpeta);
    }

    [MenuItem("Tools/Datos/Regenerar CSV de intentos", priority = 21)]
    private static void Regenerar()
    {
        RegistroIntentos.ExportarCsv();
        Debug.Log($"[Intentos] CSV regenerados en {RegistroIntentos.Carpeta}");
        EditorUtility.RevealInFinder(RegistroIntentos.RutaCsv);
    }
}
