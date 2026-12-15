using System;
using System.Collections.Generic;

/// <summary>
/// Un intento terminado, listo para la colección "intentos" de Firestore (#44 · B21).
/// Lo llena y lo envía B10 (#46) con FirebaseClient.CrearIntento.
/// </summary>
[Serializable]
public class IntentoRemoto
{
    /// <summary>Identificador propio: si se reenvía el mismo intento, no se duplica.</summary>
    public string id = Guid.NewGuid().ToString("N");
    public string usuario;
    public string nombre;
    public string cedula;
    public int caso;
    public string modo;
    public DateTime fechaInicio;
    public DateTime fechaFin;
    public double nota;
    public double porcentaje;
    public List<RespuestaRemota> respuestas = new List<RespuestaRemota>();

    /// <summary>Campos del documento. Las reglas de Firestore exigen exactamente estos.</summary>
    public Dictionary<string, object> ACampos(string uid)
    {
        var lista = new List<object>();
        foreach (RespuestaRemota r in respuestas)
        {
            lista.Add(new Dictionary<string, object>
            {
                { "preguntaId", r.preguntaId ?? "" },
                { "pregunta", r.pregunta ?? "" },
                { "respuesta", r.respuesta ?? "" },
                { "correcta", r.correcta },
                { "puntos", r.puntos }
            });
        }
        return new Dictionary<string, object>
        {
            { "uid", uid },
            { "usuario", usuario ?? "" },
            { "nombre", nombre ?? "" },
            { "cedula", cedula ?? "" },
            { "caso", caso },
            { "modo", modo ?? "" },
            { "fechaInicio", fechaInicio },
            { "fechaFin", fechaFin },
            { "nota", nota },
            { "porcentaje", porcentaje },
            { "respuestas", lista }
        };
    }
}

[Serializable]
public class RespuestaRemota
{
    public string preguntaId;
    public string pregunta;
    public string respuesta;
    public bool correcta;
    public double puntos;
}
