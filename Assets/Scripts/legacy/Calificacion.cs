using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Puntaje de la partida. Desde B11 (#47) también lleva el puntaje por criterio de la
/// rúbrica (preguntas, ficha DSM, Beck…), para calcular la nota con <see cref="RubricaCaso"/>.
/// La fórmula histórica sigue siendo 10 × puntuacionActual / valorCalificacionTotal.
/// </summary>
public class Calificacion : MonoBehaviour
{
    [System.Serializable]
    public class PuntajeCriterio
    {
        public string criterio;
        public double obtenido;   // puede quedar negativo por las penalizaciones
        public double posible;
        public int aciertos;
        public int errores;
    }

    /// <summary>Puntaje por criterio en el orden en que aparecieron.</summary>
    public readonly List<PuntajeCriterio> porCriterio = new List<PuntajeCriterio>();

    public PuntajeCriterio Criterio(string id)
    {
        if (string.IsNullOrEmpty(id)) id = RubricaCaso.SIN_CRITERIO;
        var c = porCriterio.Find(x => x.criterio == id);
        if (c == null) { c = new PuntajeCriterio { criterio = id }; porCriterio.Add(c); }
        return c;
    }

    public double puntuacionActual=0;
    public double valorIncorrecto;
    public double valorPregunta;

    public int preguntasCant=1;
    public double valorCalificacionTotal = 0;

    private int contPre = 0;
    [SerializeField]
    private TextMeshProUGUI txtPorcentaje;
    [SerializeField]
    private TextMeshProUGUI txtPuntaje;
    [SerializeField]
    private TextMeshProUGUI txtPorcentajeFinal;
    [SerializeField]
    private TextMeshProUGUI txtPuntajeFinal;

    public double ValorPorcentaje=0;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        porcentaje();
        Vista();
    }
    public void incrementar(double cantidad, string criterio = null)
    {
        puntuacionActual += cantidad;
        var c = Criterio(criterio); c.obtenido += cantidad; c.aciertos++;
    }
    public void decrementar(double cantidad, string criterio = null)
    {
        puntuacionActual -= cantidad;
        var c = Criterio(criterio); c.obtenido -= cantidad; c.errores++;
    }

    public void incrementarFinal(double cantidad, string criterio = null)
    {
        valorCalificacionTotal += cantidad;
        Criterio(criterio).posible += cantidad;
    }
    public void decrementarFinal(double cantidad, string criterio = null)
    {
        valorCalificacionTotal -= cantidad;
        Criterio(criterio).posible -= cantidad;
    }


    public double resultado()
    {
        double result = (10 * puntuacionActual) / valorCalificacionTotal;
        return result;
    }
    public void porcentaje()
    {
        ValorPorcentaje = (100 * contPre) / preguntasCant;
    }
    public void incrementarContador()
    {
        contPre++;
    }
    public void decrementarContador()
    {
        contPre--;
    }
    public void Vista()
    {
        txtPuntaje.text = puntuacionActual.ToString("F2");
        txtPorcentaje.text = ValorPorcentaje.ToString("F0") + " %";
        txtPuntajeFinal.text = puntuacionActual.ToString("F2");
        txtPorcentajeFinal.text = ValorPorcentaje.ToString("F0") + " %";
    }
}
