using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Cámara en tercera persona con Cinemachine 3 que orbita con el mouse (#31 · B08).
/// Va en el objeto "CM CamaraJugador" junto a CinemachineCamera y CinemachineOrbitalFollow.
/// Se crea con Tools ▸ Cámara ▸ Configurar cámara Cinemachine.
///
/// - Mouse X / Mouse Y mueven la órbita (sensibilidad e inversión configurables).
/// - La cámara solo manda mientras el jugador está activo: en la entrevista el jugador se
///   desactiva y las cámaras de la Cámara de Gesell vuelven a funcionar como antes.
/// - Cursor bloqueado durante el recorrido; libre si hay un panel con botones en pantalla,
///   si se pulsa Esc o si algún script lo pide con SolicitarCursorLibre().
/// - Las paredes las resuelve CinemachineDeoccluder.
/// </summary>
[RequireComponent(typeof(CinemachineCamera))]
[RequireComponent(typeof(CinemachineOrbitalFollow))]
public class CamaraJugador : MonoBehaviour
{
    [Header("Jugador")]
    [Tooltip("Objeto del jugador (con PlayerController). La cámara solo se usa mientras está activo.")]
    [SerializeField] private GameObject jugador;

    [Header("Sensibilidad")]
    [SerializeField, Range(0.1f, 10f)] private float sensibilidadHorizontal = 3f;
    [SerializeField, Range(0.1f, 10f)] private float sensibilidadVertical = 2f;
    [SerializeField] private bool invertirVertical = false;
    [Tooltip("Límites de inclinación en grados (abajo, arriba).")]
    [SerializeField] private Vector2 limitesVerticales = new Vector2(-10f, 45f);

    [Header("Cursor")]
    [Tooltip("Liberar el cursor si hay botones visibles en un Canvas de pantalla (paneles abiertos).")]
    [SerializeField] private bool liberarConPanelesAbiertos = true;
    [Tooltip("Botones de la interfaz que están siempre visibles y no deben liberar el cursor.")]
    [SerializeField] private List<Selectable> ignorarSelectables = new List<Selectable>();

    public const string PREF_SENSIBILIDAD = "CamaraJugador.Sensibilidad";

    private static readonly HashSet<object> solicitudesCursor = new HashSet<object>();

    private CinemachineCamera vcam;
    private CinemachineOrbitalFollow orbital;
    private bool liberadoPorUsuario;
    private bool estabaActivo;
    private float multiplicador = 1f;

    /// <summary>Pide el cursor libre (p. ej. un panel propio). Llamar con false al cerrarlo.</summary>
    public static void SolicitarCursorLibre(object quien, bool libre)
    {
        if (quien == null) return;
        if (libre) solicitudesCursor.Add(quien);
        else solicitudesCursor.Remove(quien);
    }

    /// <summary>Multiplicador de sensibilidad (1 = valor del Inspector). Se guarda en PlayerPrefs.</summary>
    public void CambiarSensibilidad(float valor)
    {
        multiplicador = Mathf.Clamp(valor, 0.1f, 5f);
        PlayerPrefs.SetFloat(PREF_SENSIBILIDAD, multiplicador);
    }

    public float Sensibilidad => multiplicador;

    private void Awake()
    {
        vcam = GetComponent<CinemachineCamera>();
        orbital = GetComponent<CinemachineOrbitalFollow>();
        multiplicador = PlayerPrefs.GetFloat(PREF_SENSIBILIDAD, 1f);

        InputAxis v = orbital.VerticalAxis;
        v.Range = limitesVerticales;
        v.Value = Mathf.Clamp(v.Value, limitesVerticales.x, limitesVerticales.y);
        orbital.VerticalAxis = v;
    }

    private void OnDisable()
    {
        AplicarCursor(true);
    }

    private void Update()
    {
        bool jugadorActivo = jugador != null && jugador.activeInHierarchy;

        // La cámara solo manda durante el recorrido
        if (vcam.enabled != jugadorActivo) vcam.enabled = jugadorActivo;
        if (jugadorActivo && !estabaActivo) ColocarDetrasDelJugador();
        estabaActivo = jugadorActivo;

        if (!jugadorActivo)
        {
            AplicarCursor(true);
            return;
        }

        // Esc libera el cursor; un clic en el juego (no sobre la interfaz) lo vuelve a bloquear
        if (Input.GetKeyDown(KeyCode.Escape)) liberadoPorUsuario = true;
        else if (liberadoPorUsuario && Input.GetMouseButtonDown(0) && !PunteroSobreUI()) liberadoPorUsuario = false;

        bool libre = liberadoPorUsuario || solicitudesCursor.Count > 0 || (liberarConPanelesAbiertos && HayPanelAbierto());
        AplicarCursor(libre);
        if (libre) return;

        // Órbita con el mouse
        float dx = Input.GetAxis("Mouse X") * sensibilidadHorizontal * multiplicador;
        float dy = Input.GetAxis("Mouse Y") * sensibilidadVertical * multiplicador * (invertirVertical ? 1f : -1f);

        InputAxis h = orbital.HorizontalAxis;
        h.Value = Mathf.Repeat(h.Value + dx + 180f, 360f) - 180f;
        orbital.HorizontalAxis = h;

        InputAxis v = orbital.VerticalAxis;
        v.Value = Mathf.Clamp(v.Value + dy, limitesVerticales.x, limitesVerticales.y);
        orbital.VerticalAxis = v;
    }

    /// <summary>Al volver al recorrido, la cámara empieza detrás del jugador.</summary>
    private void ColocarDetrasDelJugador()
    {
        if (jugador == null) return;
        InputAxis h = orbital.HorizontalAxis;
        h.Value = Mathf.Repeat(jugador.transform.eulerAngles.y + 180f, 360f) - 180f;
        orbital.HorizontalAxis = h;
        vcam.PreviousStateIsValid = false;
    }

    private bool HayPanelAbierto()
    {
        Selectable[] activos = Selectable.allSelectablesArray;
        for (int i = 0; i < activos.Length; i++)
        {
            Selectable s = activos[i];
            if (s == null || !s.IsInteractable() || ignorarSelectables.Contains(s)) continue;
            Canvas padre = s.GetComponentInParent<Canvas>();
            Canvas canvas = padre != null ? padre.rootCanvas : null;
            if (canvas == null || !canvas.isActiveAndEnabled) continue;
            if (canvas.renderMode == RenderMode.WorldSpace) continue; // letreros en el mundo no cuentan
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
