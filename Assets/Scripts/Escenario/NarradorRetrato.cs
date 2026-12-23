using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Narrador 3D de medio cuerpo (B13 · #57). Reemplaza la animación 2D "TutorGif" del panel de
/// diálogo por un retrato en vivo de un personaje del proyecto, en el mismo lugar y tamaño, así que
/// no tapa el texto ni las opciones.
///
/// - Personaje: una copia del terapeuta que NO se usa en la partida (el del otro juego de escena),
///   para que el narrador no sea la misma persona que el estudiante tiene delante. A la copia se le
///   quitan los scripts y colisionadores; conserva su Animator, que le da la pose de reposo.
/// - Labios: los modelos no traen blendshapes de visemas, así que la mandíbula (CC_Base_JawRoot) se
///   abre según el volumen del audio, con subida rápida y bajada suave.
/// - Vida en reposo: respiración (pecho) y pequeños movimientos de cabeza. Los modelos no tienen
///   párpados articulados ni blendshapes, por eso no hay parpadeo.
/// - La cámara del retrato solo se enciende mientras algún hueco está visible.
/// </summary>
public class NarradorRetrato : MonoBehaviour
{
    [Header("Dónde se muestra")]
    [Tooltip("Los objetos de la UI cuyo nombre empieza así se reemplazan por el retrato (la animación 2D del tutor).")]
    [SerializeField] private string prefijoHueco = "TutorGif";

    [Header("Personaje")]
    [Tooltip("Personajes candidatos, por nombre. Se usa el primero que esté desactivado (el que no juega en esta partida).")]
    [SerializeField] private string[] candidatos = { "TerapeutaC4", "TerapeutaC1" };
    [SerializeField] private string capa = "Narrador";

    [Header("Audio de la narración")]
    [SerializeField] private AudioSource fuente;
    [SerializeField, Range(0.5f, 10f)] private float sensibilidad = 4f;
    [SerializeField, Range(0f, 30f)] private float aperturaMaxima = 14f;

    [Header("Encuadre")]
    [SerializeField] private float distancia = 0.95f;
    [SerializeField] private float bajarMirada = 0.18f;
    [SerializeField, Range(10f, 60f)] private float campoVision = 24f;
    [SerializeField] private Color fondo = new Color(0.17f, 0.2f, 0.25f, 1f);

    private static readonly Vector3 Lugar = new Vector3(0f, -500f, 0f);

    private readonly List<RectTransform> huecos = new List<RectTransform>();
    private readonly float[] muestras = new float[256];
    private Camera camara;
    private RenderTexture textura;
    private Transform raiz, mandibula, pecho, cabeza;
    private Animator animador;
    private int hashHablar;
    private bool tieneHablar;
    private float apertura;
    private bool listo, fallo;

    private void Start()
    {
        foreach (var rt in Resources.FindObjectsOfTypeAll<RectTransform>())
        {
            if (rt.gameObject.scene.IsValid() && rt.name.StartsWith(prefijoHueco)) huecos.Add(rt);
        }
        if (huecos.Count == 0) Debug.LogWarning("[NarradorRetrato] No hay objetos '" + prefijoHueco + "' en la UI.");
    }

    private bool AlgunoVisible()
    {
        foreach (var h in huecos) if (h != null && h.gameObject.activeInHierarchy) return true;
        return false;
    }

    private void Update()
    {
        bool visible = AlgunoVisible();
        // El personaje se arma la primera vez que hace falta: para entonces ya se activaron los del caso.
        if (visible && !listo && !fallo) Armar();
        if (camara != null) camara.enabled = visible;
        if (!listo || !visible) { apertura = 0f; return; }

        float objetivo = 0f;
        if (fuente != null && fuente.isPlaying)
        {
            fuente.GetOutputData(muestras, 0);
            float suma = 0f;
            for (int i = 0; i < muestras.Length; i++) suma += muestras[i] * muestras[i];
            objetivo = Mathf.Clamp01(Mathf.Sqrt(suma / muestras.Length) * sensibilidad);
            if (objetivo < 0.04f) objetivo = 0f;
        }
        // Abre rápido y cierra suave, para que no tiemble.
        float velocidad = objetivo > apertura ? 25f : 12f;
        apertura = Mathf.Lerp(apertura, objetivo, 1f - Mathf.Exp(-velocidad * Time.deltaTime));
        if (tieneHablar) animador.SetBool(hashHablar, fuente != null && fuente.isPlaying);
    }

    private void LateUpdate()
    {
        if (!listo || camara == null || !camara.enabled) return;
        Vector3 derecha = raiz.right;
        float t = Time.time;
        // Después del Animator: los ajustes se suman a la pose de este cuadro.
        if (pecho != null) pecho.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.6f) * 0.9f, derecha) * pecho.rotation;
        if (cabeza != null)
        {
            float giro = (Mathf.PerlinNoise(t * 0.25f, 0.3f) - 0.5f) * 5f;
            float cabeceo = (Mathf.PerlinNoise(0.7f, t * 0.2f) - 0.5f) * 3f;
            cabeza.rotation = Quaternion.AngleAxis(giro, raiz.up) * Quaternion.AngleAxis(cabeceo, derecha) * cabeza.rotation;
        }
        // Un giro positivo alrededor del eje derecho del personaje baja la barbilla.
        if (mandibula != null) mandibula.rotation = Quaternion.AngleAxis(apertura * aperturaMaxima, derecha) * mandibula.rotation;
    }

    private void Armar()
    {
        GameObject original = ElegirPersonaje();
        if (original == null)
        {
            Debug.LogWarning("[NarradorRetrato] No se encontró ningún personaje candidato: se mantiene la imagen 2D.");
            fallo = true;
            return;
        }

        int numCapa = LayerMask.NameToLayer(capa);
        if (numCapa < 0) numCapa = 8;

        // Se copia dentro de un contenedor apagado: así los scripts de la copia nunca se ejecutan.
        var contenedor = new GameObject("NarradorRetrato (personaje)");
        contenedor.SetActive(false);
        contenedor.transform.position = Lugar;
        var copia = Instantiate(original, contenedor.transform);
        copia.name = "Narrador";
        copia.transform.localPosition = Vector3.zero;
        copia.transform.localRotation = Quaternion.identity;
        copia.SetActive(true);
        Limpiar(copia);
        PonerCapa(copia.transform, numCapa);
        raiz = copia.transform;

        animador = copia.GetComponentInChildren<Animator>();
        if (animador != null)
        {
            animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animador.applyRootMotion = false;
            foreach (var p in animador.parameters)
                if (p.name == "hablar" && p.type == AnimatorControllerParameterType.Bool) { tieneHablar = true; hashHablar = p.nameHash; }
        }
        mandibula = Buscar(raiz, "CC_Base_JawRoot");
        cabeza = Buscar(raiz, "CC_Base_Head");
        pecho = Buscar(raiz, "CC_Base_Spine02");
        if (animador != null && animador.isHuman)
        {
            if (cabeza == null) cabeza = animador.GetBoneTransform(HumanBodyBones.Head);
            if (pecho == null) pecho = animador.GetBoneTransform(HumanBodyBones.Chest);
            if (mandibula == null) mandibula = animador.GetBoneTransform(HumanBodyBones.Jaw);
        }
        contenedor.SetActive(true);

        Vector2 tam = huecos[0].rect.size;
        float aspecto = tam.y > 1f ? Mathf.Clamp(tam.x / tam.y, 0.5f, 2.5f) : 1.4f;
        textura = new RenderTexture(Mathf.RoundToInt(512 * aspecto), 512, 24, RenderTextureFormat.ARGB32) { name = "NarradorRetrato", antiAliasing = 4 };

        var camGO = new GameObject("NarradorRetrato (cámara)");
        camGO.transform.SetParent(contenedor.transform, false);
        camara = camGO.AddComponent<Camera>();
        camara.targetTexture = textura;
        camara.cullingMask = 1 << numCapa;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = fondo;
        camara.fieldOfView = campoVision;
        camara.nearClipPlane = 0.05f;
        camara.farClipPlane = 10f;
        camara.depth = -50;

        // Encuadre de medio cuerpo, de frente al personaje.
        Vector3 objetivo = (cabeza != null ? cabeza.position : raiz.position + Vector3.up * 1.6f) - raiz.up * bajarMirada;
        camGO.transform.position = objetivo + raiz.forward * distancia + raiz.up * 0.04f;
        camGO.transform.LookAt(objetivo, raiz.up);

        var luzGO = new GameObject("NarradorRetrato (luz)");
        luzGO.transform.SetParent(camGO.transform, false);
        luzGO.transform.localPosition = new Vector3(0.6f, 0.5f, 0f);
        luzGO.transform.LookAt(objetivo);
        var luz = luzGO.AddComponent<Light>();
        luz.type = LightType.Spot;
        luz.spotAngle = 60f;
        luz.range = 5f;
        luz.intensity = 2.2f;
        luz.color = new Color(1f, 0.95f, 0.88f);
        luz.cullingMask = 1 << numCapa;

        foreach (var h in huecos) Colocar(h);
        listo = true;
        Debug.Log("[NarradorRetrato] Narrador 3D listo con '" + original.name + "'" + (mandibula == null ? " (sin mandíbula: no moverá la boca)." : "."));
    }

    private GameObject ElegirPersonaje()
    {
        var encontrados = new Dictionary<string, GameObject>();
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (!t.gameObject.scene.IsValid() || encontrados.ContainsKey(t.name)) continue;
            foreach (var c in candidatos) if (t.name == c) { encontrados[c] = t.gameObject; break; }
        }
        foreach (var c in candidatos)
            if (encontrados.TryGetValue(c, out var go) && !go.activeInHierarchy) return go;
        foreach (var c in candidatos)
            if (encontrados.TryGetValue(c, out var go)) return go;
        return null;
    }

    /// <summary>Deja solo lo que se dibuja y anima: quita scripts, físicas, audio y navegación.</summary>
    private static void Limpiar(GameObject go)
    {
        // Primero los scripts (del último al primero, que suelen depender de los anteriores) y después
        // lo demás: así no se intenta quitar un componente que otro todavía exige.
        var scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = scripts.Length - 1; i >= 0; i--) if (scripts[i] != null) DestroyImmediate(scripts[i]);
        var resto = go.GetComponentsInChildren<Component>(true);
        for (int i = resto.Length - 1; i >= 0; i--)
        {
            var c = resto[i];
            if (c == null || c is Transform || c is Animator || c is Renderer || c is MeshFilter) continue;
            DestroyImmediate(c);
        }
    }

    private static void PonerCapa(Transform t, int numCapa)
    {
        t.gameObject.layer = numCapa;
        foreach (Transform h in t) PonerCapa(h, numCapa);
    }

    private static Transform Buscar(Transform t, string nombre)
    {
        if (t.name == nombre) return t;
        foreach (Transform h in t)
        {
            var r = Buscar(h, nombre);
            if (r != null) return r;
        }
        return null;
    }

    /// <summary>Pone el retrato encima del hueco, del mismo tamaño, y apaga la animación 2D.</summary>
    private void Colocar(RectTransform hueco)
    {
        var img = hueco.GetComponent<Image>();
        if (img != null) img.enabled = false;
        var anim = hueco.GetComponent<Animator>();
        if (anim != null) anim.enabled = false;

        var go = new GameObject("Retrato3D", typeof(RectTransform), typeof(RawImage));
        var rt = (RectTransform)go.transform;
        rt.SetParent(hueco, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var raw = go.GetComponent<RawImage>();
        raw.texture = textura;
        raw.raycastTarget = false;
    }

    private void OnDestroy()
    {
        if (textura != null)
        {
            if (camara != null) camara.targetTexture = null;
            textura.Release();
            Destroy(textura);
        }
    }
}
