using System;
using System.Collections.Generic;

/// <summary>
/// Un intento de un estudiante en un caso clínico (B10 · #46).
/// Es lo que se guarda en disco, se exporta a CSV y se envía a la colección
/// <c>intentos</c> de Firebase. Nunca contiene contraseñas ni tokens.
/// Las fechas van en ISO 8601 (UTC) para que JsonUtility las serialice.
/// </summary>
[Serializable]
public class IntentoRegistro
{
    public const string EN_CURSO = "en curso";
    public const string PARCIAL = "parcial";       // el estudiante eligió "Enviar y salir" a mitad del caso
    public const string COMPLETADO = "completado";

    public string id;                 // GUID: también es el id del documento en Firestore
    public string usuario;
    public string nombre;
    public string email;
    public string cedula;             // el login actual no la entrega; queda lista para cuando exista
    public int caso;
    public string modo;               // Simulador / Evaluacion
    public string estado = EN_CURSO;
    public string faseInicio;         // en qué fase empezó (puede continuar desde el historial)
    public string faseAlcanzada;      // última fase terminada
    public string inicioUtc;
    public string finUtc;
    public double puntos;             // puntaje acumulado de Calificacion
    public double puntosPosibles;
    public double nota;               // sobre 10
    public double notaMaxima = 10;
    public double notaAprobacion = 7;
    public bool aprobado;
    public double porcentajeAvance;   // % de preguntas/actividades completadas
    public string versionJuego;
    public bool enviado;              // ya está en Firebase
    public bool rechazado;            // Firebase no lo aceptó (reglas): no se reintenta
    public string errorEnvio;
    public List<RespuestaRegistro> respuestas = new List<RespuestaRegistro>();
    public List<CriterioRegistro> criterios = new List<CriterioRegistro>(); // desglose de la rúbrica (B11)

    public int RespuestasCorrectas
    {
        get { int n = 0; foreach (var r in respuestas) if (r.esCorrecta) n++; return n; }
    }
}

/// <summary>Cada clic del estudiante en una respuesta (si se equivoca y reintenta, queda cada intento).</summary>
[Serializable]
public class RespuestaRegistro
{
    public string fase;
    public string preguntaId;
    public string pregunta;
    public string respuesta;
    public bool esCorrecta;
    public double puntos;             // positivo si acierta, negativo si resta
    public int intentoNumero;         // 1 = primera vez que respondió esa pregunta
    public string fechaUtc;
}

/// <summary>Resultado de un criterio de la rúbrica (lo llena B11).</summary>
[Serializable]
public class CriterioRegistro
{
    public string id;
    public string nombre;
    public double peso;
    public double obtenido;
    public double posible;
    public double nota;               // aporte del criterio sobre la nota máxima
    public string retroalimentacion;
}

[Serializable]
public class ListaIntentos
{
    public List<IntentoRegistro> intentos = new List<IntentoRegistro>();
}
