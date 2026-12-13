using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pantalla de resultado al terminar un caso (B11 · #47): nota final, si aprobó, y el
/// desglose por criterio de la rúbrica con su retroalimentación.
///
/// Se arma por código (no hay que tocar la escena). Deja listos los dos botones de B19:
/// "Volver a intentarlo" y "Finalizar juego"; quien la abre decide qué hace cada uno.
/// </summary>
public class PantallaResultado : MonoBehaviour
{
    // Colores institucionales suaves (mismos tonos que los letreros de B04/B06).
    private static readonly Color Fondo = new Color(0.05f, 0.09f, 0.20f, 0.97f);
    private static readonly Color Tarjeta = new Color(1f, 1f, 1f, 0.06f);
    private static readonly Color Dorado = new Color32(0xE8, 0xC5, 0x6A, 0xFF);
    private static readonly Color Verde = new Color32(0x4C, 0xC0, 0x7A, 0xFF);
    private static readonly Color Rojo = new Color32(0xE0, 0x6C, 0x5C, 0xFF);
    private static readonly Color Texto = new Color(0.93f, 0.95f, 1f, 1f);
    private static readonly Color TextoSuave = new Color(0.75f, 0.80f, 0.90f, 1f);
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    private static PantallaResultado abierta;

    /// <summary>Muestra el resultado. Si <paramref name="volverAIntentar"/> es null, ese botón no aparece.</summary>
    public static PantallaResultado Mostrar(IntentoRegistro intento, Action volverAIntentar, Action finalizar)
    {
        if (intento == null) { finalizar?.Invoke(); return null; }
        if (abierta != null) Destroy(abierta.gameObject);

        var go = new GameObject("[PantallaResultado]");
        abierta = go.AddComponent<PantallaResultado>();
        abierta.Construir(intento, volverAIntentar, finalizar);
        return abierta;
    }

    private void OnDestroy() { if (abierta == this) abierta = null; }

    private void Construir(IntentoRegistro x, Action volver, Action finalizar)
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920, 1080);
        escala.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // Velo y panel central
        var velo = Rect("Velo", transform);
        Estirar(velo);
        velo.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.55f);

        var panel = Rect("Panel", velo);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1100, 900);
        panel.gameObject.AddComponent<Image>().color = Fondo;
        var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(60, 60, 44, 40);
        vl.spacing = 18;
        vl.childControlWidth = vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        var rubrica = RubricaCaso.Cargar(x.caso);
        Etiqueta(panel, $"Resultado del caso {x.caso}", 40, Dorado, FontStyles.Bold, TextAlignmentOptions.Center);

        // Nota grande
        Color colorNota = x.aprobado ? Verde : Rojo;
        Etiqueta(panel, $"{x.nota.ToString("0.##", Es)} / {x.notaMaxima.ToString("0.##", Es)}", 84, colorNota, FontStyles.Bold, TextAlignmentOptions.Center);
        Etiqueta(panel, (x.aprobado ? "Aprobado" : "No aprobado") + $"  ·  nota mínima {x.notaAprobacion.ToString("0.##", Es)}",
                 26, colorNota, FontStyles.Normal, TextAlignmentOptions.Center);

        int correctas = x.RespuestasCorrectas, total = x.respuestas.Count;
        string mensaje = rubrica != null ? (x.aprobado ? rubrica.mensajeAprobado : rubrica.mensajeReprobado) : "";
        if (total > 0) mensaje = $"Respuestas correctas: {correctas} de {total} intentos de respuesta. " + mensaje;
        if (!string.IsNullOrEmpty(mensaje)) Etiqueta(panel, mensaje, 22, TextoSuave, FontStyles.Normal, TextAlignmentOptions.Center);

        // Desglose con scroll
        var scroll = Rect("Desglose", panel);
        var le = scroll.gameObject.AddComponent<LayoutElement>();
        le.flexibleHeight = 1; le.minHeight = 300;
        scroll.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.15f);
        var sr = scroll.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.scrollSensitivity = 30;
        var vista = Rect("Vista", scroll); Estirar(vista);
        vista.gameObject.AddComponent<RectMask2D>();
        var contenido = Rect("Contenido", vista);
        contenido.anchorMin = new Vector2(0, 1); contenido.anchorMax = new Vector2(1, 1); contenido.pivot = new Vector2(0.5f, 1);
        contenido.sizeDelta = Vector2.zero;
        var cl = contenido.gameObject.AddComponent<VerticalLayoutGroup>();
        cl.padding = new RectOffset(16, 16, 16, 16); cl.spacing = 12;
        cl.childControlWidth = cl.childControlHeight = true; cl.childForceExpandHeight = false;
        contenido.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.viewport = vista; sr.content = contenido;

        if (x.criterios.Count == 0)
            Etiqueta(contenido, "No hay desglose por criterio para este intento.", 22, TextoSuave, FontStyles.Italic, TextAlignmentOptions.Left);
        foreach (var c in x.criterios) Criterio(contenido, c);

        // Botones
        var fila = Rect("Botones", panel);
        var hl = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 24; hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = false;
        fila.gameObject.AddComponent<LayoutElement>().minHeight = 70;
        if (volver != null) Boton(fila, "Volver a intentarlo", Dorado, new Color(0.1f, 0.1f, 0.1f), () => { Destroy(gameObject); volver(); });
        Boton(fila, "Finalizar juego", new Color(1, 1, 1, 0.12f), Texto, () => { Destroy(gameObject); finalizar?.Invoke(); });
    }

    private void Criterio(RectTransform padre, CriterioRegistro c)
    {
        var caja = Rect(c.id, padre);
        caja.gameObject.AddComponent<Image>().color = Tarjeta;
        var vl = caja.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(20, 20, 14, 14); vl.spacing = 6;
        vl.childControlWidth = vl.childControlHeight = true; vl.childForceExpandHeight = false;

        double logro = c.posible > 0 ? Math.Max(0, Math.Min(1, c.obtenido / c.posible)) : (c.obtenido < 0 ? 0 : 1);
        Color color = logro >= 0.8 ? Verde : logro >= 0.5 ? Dorado : Rojo;
        string puntos = c.posible > 0 ? $"{c.obtenido.ToString("0.##", Es)} de {c.posible.ToString("0.##", Es)} pts" : $"{c.obtenido.ToString("0.##", Es)} pts";
        Etiqueta(caja, $"<b>{c.nombre}</b>   <color=#{ColorUtility.ToHtmlStringRGB(color)}>{puntos}  ·  aporta {c.nota.ToString("0.##", Es)}</color>",
                 24, Texto, FontStyles.Normal, TextAlignmentOptions.Left);

        // Barra de logro
        var barra = Rect("Barra", caja);
        barra.gameObject.AddComponent<LayoutElement>().minHeight = 10;
        barra.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.1f);
        var relleno = Rect("Relleno", barra);
        relleno.anchorMin = Vector2.zero; relleno.anchorMax = new Vector2((float)logro, 1);
        relleno.offsetMin = relleno.offsetMax = Vector2.zero;
        relleno.gameObject.AddComponent<Image>().color = color;

        if (!string.IsNullOrEmpty(c.retroalimentacion))
            Etiqueta(caja, c.retroalimentacion, 21, TextoSuave, FontStyles.Normal, TextAlignmentOptions.Left);
    }

    // ------------------------------------------------------------------ utilidades de UI
    private static RectTransform Rect(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    private static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI Etiqueta(Transform padre, string texto, float tam, Color color, FontStyles estilo, TextAlignmentOptions alineacion)
    {
        var r = Rect("Texto", padre);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = texto; t.fontSize = tam; t.color = color; t.fontStyle = estilo; t.alignment = alineacion;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    private static void Boton(Transform padre, string texto, Color fondo, Color colorTexto, Action accion)
    {
        var r = Rect(texto, padre);
        var le = r.gameObject.AddComponent<LayoutElement>();
        le.minWidth = 320; le.minHeight = 64;
        var img = r.gameObject.AddComponent<Image>();
        img.color = fondo;
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => accion());
        var t = Etiqueta(r, texto, 26, colorTexto, FontStyles.Bold, TextAlignmentOptions.Center);
        Estirar((RectTransform)t.transform);
    }
}
