using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Efecto visual del pilar de entrada del tutorial: un cilindro translúcido en dorado suave
/// (tono institucional, el mismo dorado de los paneles del juego) cuyo brillo y transparencia
/// "respiran", con una luz tenue que acompaña el pulso. Se intensifica un poco cuando el
/// jugador se acerca y gira despacio.
///
/// La transparencia se aplica en tiempo de ejecución sobre una copia del material (Standard
/// en modo Fade), así que el material original del proyecto no se modifica.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class PilarPortal : MonoBehaviour
{
    [Header("Color")]
    [Tooltip("Color del pilar. Por defecto, dorado suave institucional.")]
    [SerializeField] private Color colorPilar = new Color32(0xE8, 0xC5, 0x6A, 0xFF);
    [Tooltip("Opacidad mínima y máxima durante el pulso (0 = invisible, 1 = sólido).")]
    [SerializeField, Range(0f, 1f)] private float opacidadMin = 0.22f;
    [SerializeField, Range(0f, 1f)] private float opacidadMax = 0.40f;

    [Header("Pulso")]
    [SerializeField, Min(0.05f)] private float periodo = 2.2f;
    [Tooltip("Brillo propio (emisión). Bajo, para que no se vea sólido.")]
    [SerializeField, Range(0f, 2f)] private float brilloMin = 0.10f;
    [SerializeField, Range(0f, 2f)] private float brilloMax = 0.45f;
    [Tooltip("Cuánto se intensifica (0 a 1) cuando el jugador está cerca.")]
    [SerializeField, Range(0f, 1f)] private float realceCerca = 0.5f;
    [SerializeField, Min(0.1f)] private float distanciaCerca = 3f;

    [Header("Movimiento y luz")]
    [SerializeField] private float velocidadGiro = 20f;
    [SerializeField] private bool crearLuz = true;
    [SerializeField, Min(0f)] private float intensidadLuzMax = 1.2f;

    private Renderer rend;
    private MaterialPropertyBlock bloque;
    private Light luz;
    private Transform jugador;
    private static readonly int Emision = Shader.PropertyToID("_EmissionColor");
    private static readonly int ColorBase = Shader.PropertyToID("_Color");

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        bloque = new MaterialPropertyBlock();

        // Copias del material en modo transparente (Fade del Standard shader).
        foreach (var m in rend.materials) HacerTranslucido(m);
        rend.shadowCastingMode = ShadowCastingMode.Off;   // algo translúcido no proyecta sombra sólida
        rend.receiveShadows = false;

        if (crearLuz)
        {
            var go = new GameObject("LuzPilar");
            go.transform.SetParent(transform, false);
            luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = colorPilar;
            luz.range = 2.5f;
            luz.shadows = LightShadows.None;
        }
    }

    private void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) jugador = p.transform;
    }

    private void Update()
    {
        float onda = 0.5f + 0.5f * Mathf.Sin(Time.time * 2f * Mathf.PI / periodo);

        float cerca = 0f;
        if (jugador != null)
        {
            Vector3 d = jugador.position - transform.position; d.y = 0f;
            cerca = 1f - Mathf.Clamp01(d.magnitude / distanciaCerca);
        }
        float realce = 1f + cerca * realceCerca;

        float alfa = Mathf.Clamp01(Mathf.Lerp(opacidadMin, opacidadMax, onda) * realce);
        float brillo = Mathf.Lerp(brilloMin, brilloMax, onda) * realce;

        Color c = colorPilar; c.a = alfa;
        rend.GetPropertyBlock(bloque);
        bloque.SetColor(ColorBase, c);
        bloque.SetColor(Emision, colorPilar * brillo);
        rend.SetPropertyBlock(bloque);

        if (luz != null) luz.intensity = Mathf.Lerp(0.3f, intensidadLuzMax, onda) * realce;
        transform.Rotate(0f, velocidadGiro * Time.deltaTime, 0f, Space.World);
    }

    /// <summary>Pasa un material Standard a modo Fade (transparente con brillo suave).</summary>
    private static void HacerTranslucido(Material m)
    {
        if (m == null) return;
        if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 2f);   // 2 = Fade
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.6f);
        m.renderQueue = (int)RenderQueue.Transparent;
    }
}
