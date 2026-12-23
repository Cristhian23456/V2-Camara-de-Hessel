using System;
using UnityEngine;

/// <summary>
/// Datos del proyecto de Firebase (#44 · B21). Se leen de
/// Assets/Resources/Config/FirebaseConfig.json, que git ignora igual que WebServiceConfig.json.
/// Plantilla: Assets/Scripts/core/Firebase/FirebaseConfig.example.json
/// La clave web viaja dentro del juego: la seguridad la dan las reglas de Firestore
/// (herramientas/firebase/firestore.rules), no el secreto de esta clave.
/// </summary>
[Serializable]
public class FirebaseConfig
{
    public const string RUTA_RESOURCES = "Config/FirebaseConfig";

    private static bool avisoFaltaMostrado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarAviso() => avisoFaltaMostrado = false;

    public string projectId;
    public string apiKey;

    /// <summary>Devuelve null (y lo explica en consola) si falta el archivo o está sin completar.</summary>
    public static FirebaseConfig Cargar()
    {
        TextAsset archivo = Resources.Load<TextAsset>(RUTA_RESOURCES);
        if (archivo == null)
        {
            // Lo piden la carga de casos y el envío de intentos: se avisa una sola vez por sesión.
            // Sin el archivo el juego sigue con la API o con los datos locales, y los intentos
            // quedan en disco (intentos.csv) para enviarlos cuando haya configuración.
            if (!avisoFaltaMostrado)
            {
                avisoFaltaMostrado = true;
                Debug.LogError("[Firebase] Falta Assets/Resources/" + RUTA_RESOURCES + ".json (Git no lo sube porque lleva " +
                               "la clave del proyecto). Pídelo al equipo o copia Assets/Scripts/core/Firebase/FirebaseConfig.example.json " +
                               "a esa ruta y complétalo (ver docs/FIREBASE.md). Mientras tanto el juego usa los respaldos y guarda los intentos en disco.");
            }
            return null;
        }

        FirebaseConfig config = null;
        try
        {
            config = JsonUtility.FromJson<FirebaseConfig>(archivo.text);
        }
        catch (Exception e)
        {
            Debug.LogError("[Firebase] FirebaseConfig.json inválido: " + e.Message);
        }

        if (config == null || string.IsNullOrWhiteSpace(config.projectId) || string.IsNullOrWhiteSpace(config.apiKey)
            || config.projectId.StartsWith("ID_DEL_PROYECTO"))
        {
            Debug.LogError("[Firebase] FirebaseConfig.json está sin completar: revisa 'projectId' y 'apiKey'.");
            return null;
        }

        config.projectId = config.projectId.Trim();
        config.apiKey = config.apiKey.Trim();
        return config;
    }
}
