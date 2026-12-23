using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/// <summary>
/// Post-procesado ligero del simulador (B14 · #58): tonemapping ACES, bloom suave, oclusión
/// ambiental y una viñeta leve. Usa el paquete Post Processing (v2), que funciona con el
/// pipeline Built-in del proyecto sin migrar materiales.
///
/// El perfil se arma en código (no hay asset que editar a mano) y se aplica a todas las cámaras
/// que dibujan en pantalla, incluidas las de los diálogos. En el modo desarrollador, F9 lo apaga
/// y enciende para comparar antes y después.
/// </summary>
public class AcabadoVisual : MonoBehaviour
{
    [Tooltip("PostProcessResources del paquete (Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset).")]
    [SerializeField] private PostProcessResources recursos;

    [Header("Tonemapping y color")]
    [SerializeField] private float exposicion = 0.15f;
    [SerializeField, Range(-100f, 100f)] private float contraste = 8f;
    [SerializeField, Range(-100f, 100f)] private float saturacion = 6f;
    [SerializeField, Range(-100f, 100f)] private float temperatura = 4f;

    [Header("Bloom")]
    [SerializeField] private float intensidadBloom = 1.2f;
    [SerializeField] private float umbralBloom = 1.1f;

    [Header("Oclusión ambiental")]
    [SerializeField, Range(0f, 4f)] private float intensidadOclusion = 0.6f;

    [Header("Viñeta")]
    [SerializeField, Range(0f, 1f)] private float intensidadVineta = 0.18f;

    [Header("Desarrollo")]
    [SerializeField] private KeyCode teclaComparar = KeyCode.F9;

    private PostProcessVolume volumen;
    private PostProcessProfile perfil;

    private void Start()
    {
        if (recursos == null)
        {
            Debug.LogWarning("[AcabadoVisual] Falta asignar PostProcessResources: el post-procesado queda apagado.");
            enabled = false;
            return;
        }

        perfil = CrearPerfil();
        volumen = PostProcessManager.instance.QuickVolume(gameObject.layer, 100f, perfil.settings.ToArray());
        volumen.name = "AcabadoVisual (volumen)";

        int camaras = Aplicar(FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        Debug.Log($"[AcabadoVisual] Post-procesado activo en {camaras} cámara(s).");
    }

    /// <summary>Agrega la capa de post-procesado a las cámaras que dibujan en pantalla y aún no la tienen.</summary>
    private int Aplicar(Camera[] camaras)
    {
        int n = 0;
        foreach (var cam in camaras)
        {
            // Las cámaras que dibujan en una textura (la de vigilancia) no lo necesitan.
            if (cam == null || cam.targetTexture != null || cam.GetComponent<PostProcessLayer>() != null) continue;
            var capaPP = cam.gameObject.AddComponent<PostProcessLayer>();
            capaPP.Init(recursos);
            capaPP.volumeLayer = 1 << gameObject.layer;
            capaPP.antialiasingMode = PostProcessLayer.Antialiasing.None; // el proyecto ya usa MSAA
            n++;
        }
        return n;
    }

    private PostProcessProfile CrearPerfil()
    {
        var p = ScriptableObject.CreateInstance<PostProcessProfile>();
        p.name = "AcabadoVisual";

        var color = p.AddSettings<ColorGrading>();
        color.enabled.Override(true);
        color.gradingMode.Override(GradingMode.HighDefinitionRange);
        color.tonemapper.Override(Tonemapper.ACES);
        color.postExposure.Override(exposicion);
        color.contrast.Override(contraste);
        color.saturation.Override(saturacion);
        color.temperature.Override(temperatura);

        var bloom = p.AddSettings<Bloom>();
        bloom.enabled.Override(true);
        bloom.intensity.Override(intensidadBloom);
        bloom.threshold.Override(umbralBloom);
        bloom.softKnee.Override(0.6f);
        bloom.diffusion.Override(6f);
        bloom.fastMode.Override(true);

        var oclusion = p.AddSettings<AmbientOcclusion>();
        oclusion.enabled.Override(intensidadOclusion > 0f);
        // MSVO necesita compute shaders; si la PC no los tiene se usa la versión escalable.
        oclusion.mode.Override(SystemInfo.supportsComputeShaders
            ? AmbientOcclusionMode.MultiScaleVolumetricObscurance
            : AmbientOcclusionMode.ScalableAmbientObscurance);
        oclusion.intensity.Override(intensidadOclusion);
        oclusion.thicknessModifier.Override(1.2f);
        oclusion.radius.Override(0.3f);
        oclusion.quality.Override(AmbientOcclusionQuality.Medium);

        var vineta = p.AddSettings<Vignette>();
        vineta.enabled.Override(intensidadVineta > 0f);
        vineta.intensity.Override(intensidadVineta);
        vineta.smoothness.Override(0.4f);

        return p;
    }

    private float proximaRevision;

    private void Update()
    {
        // Cámaras que aparecen después (p. ej. al instanciar al jugador): se revisa una vez por segundo.
        if (volumen != null && Time.unscaledTime >= proximaRevision)
        {
            proximaRevision = Time.unscaledTime + 1f;
            Aplicar(Camera.allCameras);
        }

        if (volumen != null && ModoDesarrollo.Activo && Input.GetKeyDown(teclaComparar))
        {
            volumen.enabled = !volumen.enabled;
            Debug.Log("[AcabadoVisual] Post-procesado " + (volumen.enabled ? "encendido" : "apagado") + " (" + teclaComparar + ").");
        }
    }

    private void OnDestroy()
    {
        if (volumen != null) RuntimeUtilities.DestroyVolume(volumen, true, true);
        if (perfil != null) Destroy(perfil);
    }
}
