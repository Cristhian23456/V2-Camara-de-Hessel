using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Al presionar Play en el Editor, el juego empieza en la escena de login.
/// Con el modo desarrollador activo (#26), empieza directo en SampleScene sin login.
/// </summary>
[InitializeOnLoad]
public static class PlayModeStartSceneSetter
{
    public const string ESCENA_LOGIN = "Assets/Scenes/Iniciar sesion.unity";

    static PlayModeStartSceneSetter()
    {
        Aplicar();
    }

    public static void Aplicar()
    {
        string scenePath = ModoDesarrollo.Activo ? ModoDesarrollo.ESCENA_SIMULACION : ESCENA_LOGIN;
        SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        if (sceneAsset != null)
        {
            EditorSceneManager.playModeStartScene = sceneAsset;
            Debug.Log($"[PlayModeStartScene] Play inicia desde: {scenePath}" + (ModoDesarrollo.Activo ? " (modo desarrollador)" : ""));
        }
        else
        {
            Debug.LogWarning($"[PlayModeStartScene] No se encontró la escena: {scenePath}");
        }
    }
}
