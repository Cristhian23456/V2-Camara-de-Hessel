using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Letrero de información que flota en el mundo junto a una entrada (B06). Aparece con un fundido
/// cuando el jugador se acerca, se oculta al alejarse y siempre mira a la cámara. No detiene el
/// juego ni pide "Aceptar".
///
/// Opcionalmente lleva un botón de acción (B07: "Empezar"): se puede pulsar con el mouse o con la
/// tecla E, porque el letrero también es un <see cref="IInteractuable"/>.
/// Se construye en tiempo de ejecución con <see cref="Crear"/>; no necesita nada en la escena.
/// </summary>
public class LetreroFlotante : MonoBehaviour, IInteractuable
{
    /// <summary>Estilo que se copia de la interfaz existente para que el letrero combine con ella.</summary>
    public struct Estilo
    {
        public Sprite fondo;
        public Sprite fondoBoton;
        public TMP_FontAsset fuenteTitulo;
        public TMP_FontAsset fuenteCuerpo;
    }

    // Lienzo en "píxeles" de diseño (mismas proporciones que panelInformacion) y su ancho en el mundo.
    private const float AnchoPx = 1125f, AltoPx = 571f;

    [SerializeField, Min(0.2f)] private float anchoMundo = 1.25f;
    [Tooltip("Distancia (m) a la que aparece el letrero.")]
    [SerializeField, Min(0.5f)] private float radioVisible = 2.4f;
    [Tooltip("Por debajo de esta distancia se oculta, para no atravesarlo con la cámara.")]
    [SerializeField, Min(0f)] private float radioMinimo = 0.45f;
    [SerializeField, Min(0.5f)] private float radioInteraccion = 1.8f;
    [SerializeField, Min(0.1f)] private float velocidadFundido = 4f;
    [Tooltip("Corrimiento lateral (m) hacia la derecha de la cámara, para que la cabeza del personaje no tape el texto.")]
    [SerializeField] private float corrimientoLateral = 0.45f;

    private Transform ancla;
    private Vector3 desplazamiento;
    private CanvasGroup grupo;
    private Canvas lienzo;
    private Transform jugador;
    private Action accion;
    private string textoInteraccion;
    private float alfa;
    private bool visible;
    private bool bloqueado;
    private readonly RaycastHit[] golpes = new RaycastHit[8];
    private float distanciaActual = float.MaxValue;

    // Solo se muestra el letrero más cercano, para que dos entradas vecinas no se encimen.
    private static readonly List<LetreroFlotante> todos = new List<LetreroFlotante>();

    public bool Visible => visible;

    /// <summary>Crea el letrero sobre <paramref name="ancla"/> (normalmente el trigger de la entrada).</summary>
    public static LetreroFlotante Crear(Transform ancla, Vector3 desplazamiento, string titulo, string cuerpo,
                                        Estilo estilo, string textoBoton = null, Action accion = null,
                                        string textoInteraccion = null)
    {
        var go = new GameObject("LetreroFlotante_" + ancla.name, typeof(RectTransform));
        var l = go.AddComponent<LetreroFlotante>();
        l.ancla = ancla;
        l.desplazamiento = desplazamiento;
        l.accion = accion;
        l.textoInteraccion = string.IsNullOrEmpty(textoInteraccion) ? textoBoton : textoInteraccion;
        l.Construir(titulo, cuerpo, estilo, textoBoton);
        // OnEnable corrió dentro de AddComponent, antes de tener la acción: se registra aquí.
        if (accion != null) InteractorJugador.Registrar(l);
        return l;
    }

    /// <summary>Oculta el letrero de inmediato y lo deja apagado hasta <see cref="Desbloquear"/>.</summary>
    public void Bloquear() { bloqueado = true; alfa = 0f; Aplicar(); }
    public void Desbloquear() { bloqueado = false; }

    // ------------------------------------------------------------------ IInteractuable
    public Vector3 PuntoInteraccion => ancla != null ? ancla.position : transform.position;
    public float RadioInteraccion => radioInteraccion;
    public string TextoInteraccion => textoInteraccion;
    public bool PuedeInteractuar => accion != null && visible && !bloqueado;
    public void Interactuar(Transform jugadorQueUsa) { if (PuedeInteractuar) accion.Invoke(); }

    private void OnEnable()
    {
        todos.Add(this);
        if (accion != null) InteractorJugador.Registrar(this);
    }

    private void OnDisable()
    {
        todos.Remove(this);
        distanciaActual = float.MaxValue;
        InteractorJugador.Quitar(this);
    }

    /// <summary>Si hay otro letrero candidato mejor ubicado (más cerca y más de frente) que este.</summary>
    private bool HayOtroMasCerca()
    {
        foreach (var otro in todos)
            if (otro != this && otro.distanciaActual < distanciaActual) return true;
        return false;
    }

    private void LateUpdate()
    {
        if (ancla == null) { Destroy(gameObject); return; }
        if (jugador == null || !jugador.gameObject.activeInHierarchy)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            jugador = p != null ? p.transform : null;
        }

        Camera cam = Camera.main;
        Vector3 lateral = Vector3.zero;
        if (cam != null)
        {
            Vector3 derecha = cam.transform.right; derecha.y = 0f;
            lateral = derecha.normalized * corrimientoLateral;
        }
        transform.position = ancla.position + desplazamiento + lateral;

        bool cerca = false;
        if (!bloqueado && ancla.gameObject.activeInHierarchy && jugador != null && jugador.gameObject.activeInHierarchy)
        {
            Vector3 d = jugador.position - ancla.position; d.y = 0f;
            float dist = d.magnitude;
            cerca = dist <= radioVisible && dist >= radioMinimo && cam != null && HayLineaDeVista(cam.transform.position);
            // Puntaje: distancia, penalizada si la entrada no está frente a la cámara.
            float dot = 1f;
            if (cam != null)
            {
                Vector3 frente = cam.transform.forward; frente.y = 0f;
                Vector3 haciaAncla = ancla.position - cam.transform.position; haciaAncla.y = 0f;
                if (frente.sqrMagnitude > 0f && haciaAncla.sqrMagnitude > 0f) dot = Vector3.Dot(frente.normalized, haciaAncla.normalized);
            }
            float penal = 2f - dot;
            distanciaActual = cerca ? dist * penal * penal : float.MaxValue;
            cerca = cerca && !HayOtroMasCerca();
        }
        else distanciaActual = float.MaxValue;
        visible = cerca && alfa > 0.5f;

        alfa = Mathf.MoveTowards(alfa, cerca ? 1f : 0f, velocidadFundido * Time.unscaledDeltaTime);
        Aplicar();

        if (cam != null && alfa > 0f)
        {
            // Gira solo en el eje vertical para mirar a la cámara (texto siempre derecho).
            Vector3 mirar = transform.position - cam.transform.position; mirar.y = 0f;
            if (mirar.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(mirar, Vector3.up);
            if (lienzo.worldCamera != cam) lienzo.worldCamera = cam;
        }
    }

    /// <summary>
    /// El letrero se dibuja por encima de todo, así que se oculta si una pared se interpone entre
    /// la cámara y la entrada (no se ve desde la sala de al lado).
    /// </summary>
    private bool HayLineaDeVista(Vector3 desde)
    {
        Vector3 hacia = ancla.position + new Vector3(desplazamiento.x, Mathf.Min(desplazamiento.y, 1.4f), desplazamiento.z);
        Vector3 dir = hacia - desde;
        float dist = dir.magnitude;
        if (dist < 0.01f) return true;
        int n = Physics.RaycastNonAlloc(desde, dir / dist, golpes, dist - 0.35f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = golpes[i].collider;
            if (c == null) continue;
            if (jugador != null && c.transform.IsChildOf(jugador)) continue;
            return false;
        }
        return true;
    }

    /// <summary>Copia el material del gráfico y lo hace dibujarse siempre encima (sin prueba de profundidad).</summary>
    private static void SiempreEncima(Graphic g)
    {
        if (g == null) return;
        var m = new Material(g.materialForRendering);
        m.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
        if (g is TMP_Text t) t.fontMaterial = m; else g.material = m;
    }

    private void Aplicar()
    {
        if (grupo == null) return;
        grupo.alpha = alfa;
        grupo.interactable = grupo.blocksRaycasts = alfa > 0.9f && accion != null;
        float s = anchoMundo / AnchoPx * Mathf.Lerp(0.92f, 1f, Mathf.SmoothStep(0f, 1f, alfa));
        transform.localScale = new Vector3(s, s, s);
        lienzo.enabled = alfa > 0.001f;
    }

    // ------------------------------------------------------------------ Construcción
    private void Construir(string titulo, string cuerpo, Estilo estilo, string textoBoton)
    {
        var rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(AnchoPx, AltoPx);
        lienzo = gameObject.AddComponent<Canvas>();
        lienzo.renderMode = RenderMode.WorldSpace;
        lienzo.sortingOrder = 5;
        gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
        grupo = gameObject.AddComponent<CanvasGroup>();
        if (textoBoton != null) gameObject.AddComponent<GraphicRaycaster>();

        // Fondo: el mismo marco de los paneles del juego; si no hay, un azul institucional.
        var fondo = Crear<Image>("Fondo", transform);
        Estirar(fondo.rectTransform);
        if (estilo.fondo != null) { fondo.sprite = estilo.fondo; fondo.color = Color.white; }
        else fondo.color = new Color32(0x0B, 0x2E, 0x5C, 0xE6);
        fondo.raycastTarget = false;

        var txtTitulo = Texto("Titulo", estilo.fuenteTitulo, 50, FontStyles.Bold, TextAlignmentOptions.Center);
        Colocar(txtTitulo.rectTransform, 70, 42, 70, AltoPx - 130);
        txtTitulo.text = titulo;
        txtTitulo.enableAutoSizing = true; txtTitulo.fontSizeMin = 30; txtTitulo.fontSizeMax = 50;

        var txtCuerpo = Texto("Cuerpo", estilo.fuenteCuerpo, 42, FontStyles.Normal, TextAlignmentOptions.Center);
        float abajo = textoBoton != null ? 135 : 70;
        Colocar(txtCuerpo.rectTransform, 85, 140, 85, abajo);
        txtCuerpo.text = cuerpo;
        txtCuerpo.enableAutoSizing = true; txtCuerpo.fontSizeMin = 26; txtCuerpo.fontSizeMax = 42;
        txtCuerpo.textWrappingMode = TextWrappingModes.Normal;

        if (textoBoton != null)
        {
            var goBoton = new GameObject("Boton", typeof(RectTransform), typeof(Image), typeof(Button));
            goBoton.transform.SetParent(transform, false);
            var rb = (RectTransform)goBoton.transform;
            rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0f);
            rb.pivot = new Vector2(0.5f, 0f);
            rb.sizeDelta = new Vector2(300f, 72f);
            rb.anchoredPosition = new Vector2(0f, 48f);
            var img = goBoton.GetComponent<Image>();
            if (estilo.fondoBoton != null) img.sprite = estilo.fondoBoton;
            else img.color = new Color32(0xE8, 0xC5, 0x6A, 0xFF);
            goBoton.GetComponent<Button>().onClick.AddListener(() => { if (accion != null && !bloqueado) accion.Invoke(); });

            var etiqueta = Texto("Texto", estilo.fuenteTitulo, 36, FontStyles.Bold, TextAlignmentOptions.Center);
            etiqueta.transform.SetParent(goBoton.transform, false);
            Estirar(etiqueta.rectTransform);
            etiqueta.text = textoBoton + "  <size=70%><color=#E8C56A>[E]</color></size>";
            etiqueta.raycastTarget = false;
        }

        if (EventSystem.current == null && textoBoton != null)
            Debug.LogWarning("[LetreroFlotante] No hay EventSystem en la escena: el botón solo responderá a la tecla E.");

        foreach (var g in GetComponentsInChildren<Graphic>(true)) SiempreEncima(g);

        alfa = 0f;
        Aplicar();
    }

    private TextMeshProUGUI Texto(string nombre, TMP_FontAsset fuente, float tam, FontStyles estilo, TextAlignmentOptions alin)
    {
        var t = Crear<TextMeshProUGUI>(nombre, transform);
        if (fuente != null) t.font = fuente;
        t.fontSize = tam;
        t.fontStyle = estilo;
        t.alignment = alin;
        t.color = Color.white;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }

    private static T Crear<T>(string nombre, Transform padre) where T : Component
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(T));
        go.transform.SetParent(padre, false);
        return go.GetComponent<T>();
    }

    private static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    /// <summary>Márgenes en píxeles de diseño: izquierda, arriba, derecha, abajo.</summary>
    private static void Colocar(RectTransform r, float izq, float arriba, float der, float abajo)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(izq, abajo);
        r.offsetMax = new Vector2(-der, -arriba);
    }
}
