using System.Collections.Generic;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Cámara en tercera persona con Cinemachine 3 que orbita con el mouse (#31 · B08).
/// Va en la cámara hija del jugador ("Main Camera (1)"), junto al CinemachineBrain. La cámara virtual
/// "CM CamaraJugador" está guardada en SampleScene; distancia, límites y sensibilidad se ajustan en
/// el Inspector de este componente y se aplican a ella al iniciar.
///
/// - Cuando el jugador se desactiva (entrevista, cinemáticas) la cámara se apaga con él y siguen
///   mandando las cámaras de la Cámara de Gesell.
/// - Cursor bloqueado durante el recorrido; libre si el movimiento está bloqueado, si hay un panel
///   con botones en pantalla, con Esc o si un script lo pide con SolicitarCursorLibre().
/// </summary>
[RequireComponent(typeof(Camera))]
public class CamaraJugador : MonoBehaviour
{
    [Tooltip("Punto del jugador que la cámara sigue y mira (cabeza/cuello).")]
    [SerializeField] private Transform pivote;
    [Tooltip("Cámara de Cinemachine guardada en la escena (\"CM CamaraJugador\"). Si falta, se crea al iniciar.")]
    [SerializeField] private CinemachineCamera camaraVirtual;

    [Header("Órbita")]
    [SerializeField, Range(0.8f, 5f)] private float distancia = 1.8f;
    [Tooltip("Límites de inclinación en grados (abajo, arriba).")]
    [SerializeField] private Vector2 limitesVerticales = new Vector2(-20f, 60f);
    [SerializeField] private float inclinacionInicial = 15f;

    [Header("Sensibilidad")]
    [SerializeField, Range(0.1f, 10f)] private float sensibilidadHorizontal = 3f;
    [SerializeField, Range(0.1f, 10f)] private float sensibilidadVertical = 2f;
    [SerializeField] private bool invertirVertical = false;

    [Header("Paredes")]
    [SerializeField, Range(0.02f, 0.4f)] private float radioCamara = 0.12f;
    [Tooltip("Más cerca que esto del jugador se oculta su cuerpo (queda la sombra) para no ver el modelo por dentro.")]
    [SerializeField, Min(0f)] private float distanciaOcultarJugador = 0.45f;

    [Header("Cursor")]
    [Tooltip("Botones que están siempre visibles y no deben liberar el cursor.")]
    [SerializeField] private List<Selectable> ignorarSelectables = new List<Selectable>();

    public const string PREF_SENSIBILIDAD = "CamaraJugador.Sensibilidad";
    private const float SALTO_TELETRANSPORTE = 2f;

    private static readonly HashSet<object> solicitudesCursor = new HashSet<object>();

    private PlayerController jugador;
    private CinemachineCamera vcam;
    private CinemachineOrbitalFollow orbital;
    private Renderer[] cuerpo;
    private Vector3 pivoteAnterior;
    private bool cuerpoOculto;
    private bool liberadoPorUsuario;
    private float multiplicador = 1f;

    /// <summary>Pide el cursor libre (p. ej. un panel propio). Llamar con false al cerrarlo.</summary>
    public static void SolicitarCursorLibre(object quien, bool libre)
    {
        if (quien == null) return;
        if (libre) solicitudesCursor.Add(quien);
        else solicitudesCursor.Remove(quien);
    }

    /// <summary>Multiplicador de sensibilidad (1 = valores del Inspector). Se guarda en PlayerPrefs.</summary>
    public float Sensibilidad => multiplicador;

    public void CambiarSensibilidad(float valor)
    {
        multiplicador = Mathf.Clamp(valor, 0.1f, 5f);
        PlayerPrefs.SetFloat(PREF_SENSIBILIDAD, multiplicador);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        solicitudesCursor.Clear();
    }

    private void Awake()
    {
        jugador = GetComponentInParent<PlayerController>();
        if (jugador == null || pivote == null)
        {
            Debug.LogError("[CamaraJugador] Debe estar en una cámara hija del jugador y tener asignado el 'pivote'.", this);
            enabled = false;
            return;
        }
        multiplicador = PlayerPrefs.GetFloat(PREF_SENSIBILIDAD, 1f);
        cuerpo = jugador.GetComponentsInChildren<Renderer>(true);
        if (GetComponent<CinemachineBrain>() == null) gameObject.AddComponent<CinemachineBrain>();

        if (camaraVirtual != null && camaraVirtual.TryGetComponent(out orbital))
        {
            vcam = camaraVirtual; // la que está guardada en la escena
            orbital.Radius = distancia;
            orbital.VerticalAxis.Range = limitesVerticales;
            orbital.VerticalAxis.Value = Mathf.Clamp(inclinacionInicial, limitesVerticales.x, limitesVerticales.y);
        }
        else
            CrearCamaraVirtual();
    }

    private void OnEnable()
    {
        if (vcam == null) return;
        vcam.gameObject.SetActive(true);
        ColocarDetrasDelJugador();
    }

    private void OnDisable()
    {
        if (vcam != null) vcam.gameObject.SetActive(false);
        MostrarCuerpo(true);
        AplicarCursor(true);
    }

    private void OnDestroy()
    {
        // Solo se destruye la que se creó por código; la de la escena se queda.
        if (vcam != null && vcam != camaraVirtual) Destroy(vcam.gameObject);
    }

    /// <summary>Respaldo si la escena no tiene la cámara virtual guardada.</summary>
    private void CrearCamaraVirtual()
    {
        Camera camara = GetComponent<Camera>();
        Debug.LogWarning("[CamaraJugador] Falta 'camaraVirtual' en la escena: se crea por código.", this);

        // Fuera del jugador: si fuera su hija, el giro del personaje arrastraría la órbita.
        var go = new GameObject("CM CamaraJugador");
        vcam = go.AddComponent<CinemachineCamera>();
        vcam.Follow = pivote;
        vcam.LookAt = pivote;
        LensSettings lente = vcam.Lens;
        lente.FieldOfView = camara.fieldOfView;
        lente.NearClipPlane = camara.nearClipPlane;
        lente.FarClipPlane = camara.farClipPlane;
        vcam.Lens = lente;

        orbital = go.AddComponent<CinemachineOrbitalFollow>();
        orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        orbital.Radius = distancia;
        TrackerSettings seguimiento = orbital.TrackerSettings;
        seguimiento.BindingMode = BindingMode.WorldSpace;
        seguimiento.PositionDamping = new Vector3(0.1f, 0.2f, 0.1f);
        orbital.TrackerSettings = seguimiento;
        orbital.VerticalAxis.Range = limitesVerticales;
        orbital.VerticalAxis.Value = Mathf.Clamp(inclinacionInicial, limitesVerticales.x, limitesVerticales.y);

        go.AddComponent<CinemachineHardLookAt>();

        // El jugador comparte la capa Default con las paredes: se lo excluye por etiqueta, no por capa.
        var paredes = go.AddComponent<CinemachineDeoccluder>();
        paredes.CollideAgainst = Physics.DefaultRaycastLayers;
        paredes.IgnoreTag = jugador.tag;
        paredes.MinimumDistanceFromTarget = 0.1f;
        CinemachineDeoccluder.ObstacleAvoidance evitar = paredes.AvoidObstacles;
        evitar.Enabled = true;
        evitar.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
        evitar.CameraRadius = radioCamara;
        evitar.DampingWhenOccluded = 0f; // se acerca al instante: nunca se ve a través de la pared
        evitar.Damping = 0.4f;           // y se aleja con suavidad
        paredes.AvoidObstacles = evitar;
    }

    private void Update()
    {
        // Teletransporte (pilar del tutorial): la cámara salta con el jugador en vez de cruzar el edificio.
        if ((pivote.position - pivoteAnterior).sqrMagnitude > SALTO_TELETRANSPORTE * SALTO_TELETRANSPORTE)
            ColocarDetrasDelJugador();
        pivoteAnterior = pivote.position;

        MostrarCuerpo((transform.position - pivote.position).sqrMagnitude > distanciaOcultarJugador * distanciaOcultarJugador);

        // Esc libera el cursor; un clic en el juego (no sobre la interfaz) lo vuelve a bloquear.
        if (Input.GetKeyDown(KeyCode.Escape)) liberadoPorUsuario = true;
        else if (liberadoPorUsuario && Input.GetMouseButtonDown(0) && !PunteroSobreUI()) liberadoPorUsuario = false;

        bool libre = liberadoPorUsuario || solicitudesCursor.Count > 0
                     || !jugador.enabled || Time.timeScale <= 0f || HayPanelAbierto();
        AplicarCursor(libre);
        if (libre) return;

        float dx = Input.GetAxis("Mouse X") * sensibilidadHorizontal * multiplicador;
        float dy = Input.GetAxis("Mouse Y") * sensibilidadVertical * multiplicador * (invertirVertical ? 1f : -1f);
        orbital.HorizontalAxis.Value = Mathf.DeltaAngle(0f, orbital.HorizontalAxis.Value + dx);
        orbital.VerticalAxis.Value = Mathf.Clamp(orbital.VerticalAxis.Value + dy, limitesVerticales.x, limitesVerticales.y);
    }

    private void ColocarDetrasDelJugador()
    {
        orbital.HorizontalAxis.Value = Mathf.DeltaAngle(0f, jugador.transform.eulerAngles.y);
        vcam.PreviousStateIsValid = false;
        pivoteAnterior = pivote.position;
    }

    private void MostrarCuerpo(bool visible)
    {
        if (cuerpo == null || cuerpoOculto == !visible) return;
        cuerpoOculto = !visible;
        foreach (Renderer r in cuerpo)
            if (r != null) r.shadowCastingMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
    }

    private bool HayPanelAbierto()
    {
        foreach (Selectable s in Selectable.allSelectablesArray)
        {
            if (s == null || !s.IsInteractable() || ignorarSelectables.Contains(s)) continue;
            Canvas canvas = s.GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.isActiveAndEnabled) continue;
            if (canvas.rootCanvas.renderMode == RenderMode.WorldSpace) continue; // los letreros del edificio no cuentan
            return true;
        }
        return false;
    }

    private static bool PunteroSobreUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private static void AplicarCursor(bool libre)
    {
        CursorLockMode modo = libre ? CursorLockMode.None : CursorLockMode.Locked;
        if (Cursor.lockState != modo) Cursor.lockState = modo;
        if (Cursor.visible != libre) Cursor.visible = libre;
    }
}
