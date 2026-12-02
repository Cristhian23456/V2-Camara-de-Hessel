using UnityEditor;
using UnityEngine;

/// <summary>
/// Menú del modo desarrollador (#26 · B03). La preferencia se guarda en EditorPrefs,
/// por eso nunca llega a un build.
/// </summary>
public static class ModoDesarrolloMenu
{
    private const string MENU = "Tools/Desarrollo/Modo desarrollador (saltar login, datos locales)";

    [MenuItem(MENU, priority = 1)]
    private static void Alternar()
    {
        bool nuevo = !ModoDesarrollo.Activo;
        EditorPrefs.SetBool(ModoDesarrollo.PREF_KEY, nuevo);
        PlayModeStartSceneSetter.Aplicar();
        Debug.Log(nuevo
            ? "[ModoDesarrollo] ACTIVADO: Play entra directo a SampleScene con un usuario de prueba y datos locales."
            : "[ModoDesarrollo] Desactivado: Play vuelve a empezar en el login y usa la API.");
    }

    [MenuItem(MENU, true)]
    private static bool AlternarValidar()
    {
        Menu.SetChecked(MENU, ModoDesarrollo.Activo);
        return !EditorApplication.isPlaying;
    }

    [MenuItem("Tools/Desarrollo/Abrir carpeta de datos locales", priority = 2)]
    private static void AbrirDatosLocales()
    {
        EditorUtility.RevealInFinder(ModoDesarrollo.RutaRespaldo(1));
    }
}
