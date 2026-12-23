using System;
using System.Collections.Generic;

/// <summary>
/// Bloque "caso" del paquete de caso (E1 · #63, esquema en docs/casos/PAQUETE_CASO.md).
/// Clases con los mismos nombres de campo que el JSON, para leerlo con JsonUtility.
/// </summary>
[Serializable]
public class PaqueteCaso
{
    public int version;
    public int id;
    public string estadoGuion;
    public string titulo;
    /// <summary>Caso de prueba: solo aparece en el modo desarrollador, nunca a los estudiantes.</summary>
    public bool soloPrueba;
    public DatosPaciente paciente = new DatosPaciente();
    public DatosTerapeuta terapeuta = new DatosTerapeuta();
    public DatosEscena escena = new DatosEscena();
    public TextosCaso textos = new TextosCaso();
    public EventosCaso eventos = new EventosCaso();
    public FichaDSMCaso fichaDSM = new FichaDSMCaso();
    public BeckCaso beck = new BeckCaso();
    public string rubrica;
    public TextosComunes comun = new TextosComunes();

    [Serializable] public class DatosPaciente { public string nombre; public int edad; public string genero; public string estadoCivil; public string ocupacion; public string motivoConsulta; }
    [Serializable] public class DatosTerapeuta { public string nombreEnIntro; }

    [Serializable]
    public class DatosEscena
    {
        public string terapeuta;
        public string paciente;
        /// <summary>Índices de ApiManager.personajesCasos que se activan (0-1 = juego del caso 1, 2-3 = del caso 4).</summary>
        public int[] personajesCasos = new int[0];
    }

    [Serializable] public class TextosCaso { public string introCaso; public string bienvenida; }

    [Serializable]
    public class EventosCaso
    {
        public EventosInicial Inicial = new EventosInicial();
        public EventosDesarrollo Desarrollo = new EventosDesarrollo();
        public EventosFinal Final = new EventosFinal();
        public EventoPregunta sentarseTrasPregunta = new EventoPregunta();
        public EventoLlanto llanto = new EventoLlanto();
    }

    [Serializable] public class EventosInicial { public int consentimiento = -1; public int atencion = -1; }
    [Serializable] public class EventosDesarrollo { public int pacienteSeSienta = -1; public int aplicarTest = -1; }
    [Serializable] public class EventosFinal { public int pacienteSeSienta = -1; }
    [Serializable] public class EventoPregunta { public string preguntaId; public string respuesta; }

    [Serializable]
    public class EventoLlanto
    {
        public string textoQueLoInicia;
        public string preguntaId;
        public string respuestaQueLoDetiene;
        /// <summary>"llanto": null en el JSON deja los textos vacíos: el caso no tiene llanto.</summary>
        public bool Existe => !string.IsNullOrEmpty(textoQueLoInicia);
    }

    [Serializable]
    public class FichaDSMCaso
    {
        public int criteriosCorrectos;
        public bool[] respuestas = new bool[0];
        public string[] retroalimentacion = new string[0];
    }

    [Serializable]
    public class BeckCaso
    {
        public int puntajeCorrecto;
        public int categoriaCorrecta;
        /// <summary>Ej.: "uiCuestionarioBeck[3]": índice del cuestionario de la escena.</summary>
        public string cuestionario;
    }

    [Serializable]
    public class TextosComunes
    {
        public string introGeneral;
        public string[] indicacionesSesion2 = new string[0];
        public string[] indicacionesSesion3 = new string[0];
        public string notaFichaDSM;
        public string notaBeck;
        public string textoCategoriaBeck;
        public List<CategoriaBeck> categoriasBeck = new List<CategoriaBeck>();
    }

    [Serializable] public class CategoriaBeck { public string categoria; public int desde; public int hasta; }
}
