using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Monta en la escena abierta la cámara del recorrido con Cinemachine 3 (#31 · B08):
/// - CinemachineBrain en la cámara del jugador.
/// - "CM CamaraJugador": CinemachineCamera + OrbitalFollow (esfera) + RotationComposer
///   + Deoccluder (no atraviesa paredes) + CamaraJugador (mouse, cursor, sensibilidad).
/// - Desactiva el CameraController antiguo y CamaraSinParedes (se pueden reactivar con "Quitar").
/// Todo con Undo. Después hay que guardar la escena y hacer commit.
/// </summary>
public static class CamaraCinemachineSetup
{
    private const string NOMBRE_VCAM = "CM CamaraJugador";
    private const string NOMBRE_PIVOTE = "PivoteCamara";

    [MenuItem("Tools/Cámara/Configurar cámara Cinemachine (escena abierta)", priority = 1)]
    public static void Configurar()
    {
        Scene escena = SceneManager.GetActiveScene();
        PlayerController jugador = BuscarJugador(escena);
        if (jugador == null)
        {
            EditorUtility.DisplayDialog("Cámara Cinemachine", "No se encontró un PlayerController en la escena abierta.", "OK");
            return;
        }

        Camera camara = jugador.GetComponentInChildren<Camera>(true);
        if (camara == null) camara = Camera.main;
        if (camara == null)
        {
            EditorUtility.DisplayDialog("Cámara Cinemachine", "No se encontró la cámara del jugador.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Configurar cámara Cinemachine");
        int grupo = Undo.GetCurrentGroup();

        // 1) Brain en la cámara del jugador
        if (camara.GetComponent<CinemachineBrain>() == null)
            Undo.AddComponent<CinemachineBrain>(camara.gameObject);

        // 2) Retirar los controles antiguos (desactivados, no borrados)
        DesactivarSiExiste<CameraController>(camara.gameObject);
        DesactivarSiExiste<CamaraSinParedes>(camara.gameObject);

        // 3) Pivote a la altura del pecho/cuello del jugador
        Transform pivote = jugador.transform.Find(NOMBRE_PIVOTE);
        float altura = 1.4f;
        var cc = jugador.GetComponent<CharacterController>();
        if (cc != null) altura = cc.center.y + cc.height * 0.35f;
        if (pivote == null)
        {
            var go = new GameObject(NOMBRE_PIVOTE);
            Undo.RegisterCreatedObjectUndo(go, "Crear pivote de cámara");
            Undo.SetTransformParent(go.transform, jugador.transform, "Crear pivote de cámara");
            go.transform.localPosition = new Vector3(0f, altura, 0f);
            go.transform.localRotation = Quaternion.identity;
            pivote = go.transform;
        }

        // 4) Cámara virtual
        GameObject vcamGO = BuscarEnEscena(escena, NOMBRE_VCAM);
        if (vcamGO == null)
        {
            vcamGO = new GameObject(NOMBRE_VCAM);
            Undo.RegisterCreatedObjectUndo(vcamGO, "Crear cámara virtual");
            SceneManager.MoveGameObjectToScene(vcamGO, escena);
        }
        vcamGO.transform.SetPositionAndRotation(camara.transform.position, camara.transform.rotation);

        var vcam = ObtenerOAgregar<CinemachineCamera>(vcamGO);
        Undo.RecordObject(vcam, "Configurar cámara virtual");
        vcam.Follow = pivote;
        vcam.LookAt = pivote;
        LensSettings lente = vcam.Lens;
        lente.FieldOfView = camara.fieldOfView;
        lente.NearClipPlane = Mathf.Min(camara.nearClipPlane, 0.05f);
        lente.FarClipPlane = camara.farClipPlane;
        vcam.Lens = lente;

        var orbital = ObtenerOAgregar<CinemachineOrbitalFollow>(vcamGO);
        Undo.RecordObject(orbital, "Configurar órbita");
        orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        float distancia = Vector3.Distance(camara.transform.position, pivote.position);
        orbital.Radius = Mathf.Clamp(distancia, 1.2f, 4f);
        TrackerSettings tracker = orbital.TrackerSettings;
        tracker.BindingMode = BindingMode.WorldSpace; // la órbita no gira con el jugador
        orbital.TrackerSettings = tracker;
        InputAxis vertical = orbital.VerticalAxis;
        vertical.Range = new Vector2(-10f, 45f);
        vertical.Value = 10f;
        orbital.VerticalAxis = vertical;

        ObtenerOAgregar<CinemachineRotationComposer>(vcamGO);

        var deoccluder = ObtenerOAgregar<CinemachineDeoccluder>(vcamGO);
        Undo.RecordObject(deoccluder, "Configurar deoccluder");
        deoccluder.CollideAgainst = ~(1 << jugador.gameObject.layer);
        if (!jugador.CompareTag("Untagged")) deoccluder.IgnoreTag = jugador.tag;

        var control = ObtenerOAgregar<CamaraJugador>(vcamGO);
        var so = new SerializedObject(control);
        so.FindProperty("jugador").objectReferenceValue = jugador.gameObject;
        so.ApplyModifiedProperties();

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = vcamGO;

        EditorUtility.DisplayDialog("Cámara Cinemachine",
            "Listo. Se creó \"" + NOMBRE_VCAM + "\" y se desactivaron CameraController y CamaraSinParedes.\n\n" +
            "Guarda la escena, prueba en Play (Esc libera el cursor) y haz commit de la escena.", "OK");
    }

    [MenuItem("Tools/Cámara/Quitar cámara Cinemachine (volver a la anterior)", priority = 2)]
    public static void Quitar()
    {
        Scene escena = SceneManager.GetActiveScene();
        PlayerController jugador = BuscarJugador(escena);
        Camera camara = jugador != null ? jugador.GetComponentInChildren<Camera>(true) : Camera.main;

        Undo.SetCurrentGroupName("Quitar cámara Cinemachine");
        GameObject vcamGO = BuscarEnEscena(escena, NOMBRE_VCAM);
        if (vcamGO != null) Undo.DestroyObjectImmediate(vcamGO);
        if (camara != null)
        {
            var brain = camara.GetComponent<CinemachineBrain>();
            if (brain != null) Undo.DestroyObjectImmediate(brain);
            ActivarSiExiste<CameraController>(camara.gameObject);
            ActivarSiExiste<CamaraSinParedes>(camara.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(escena);
    }

    // ------------------------------------------------------------------
    private static PlayerController BuscarJugador(Scene escena)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            var pc = raiz.GetComponentInChildren<PlayerController>(true);
            if (pc != null) return pc;
        }
        return null;
    }

    private static GameObject BuscarEnEscena(Scene escena, string nombre)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            if (raiz.name == nombre) return raiz;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t.gameObject;
        }
        return null;
    }

    private static T ObtenerOAgregar<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }

    private static void DesactivarSiExiste<T>(GameObject go) where T : Behaviour
    {
        T c = go.GetComponent<T>();
        if (c == null || !c.enabled) return;
        Undo.RecordObject(c, "Desactivar " + typeof(T).Name);
        c.enabled = false;
    }

    private static void ActivarSiExiste<T>(GameObject go) where T : Behaviour
    {
        T c = go.GetComponent<T>();
        if (c == null || c.enabled) return;
        Undo.RecordObject(c, "Activar " + typeof(T).Name);
        c.enabled = true;
    }
}
