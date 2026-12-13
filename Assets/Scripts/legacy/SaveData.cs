using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class SaveData : MonoBehaviour
{
    [SerializeField]
    private string username;
    [SerializeField]
    private string idPartida;
    [SerializeField]
    public string fechaIncio;
    [SerializeField]
    public string modo;
    public int caso;
    public void writeNewUser(string name, string email, string username, string date)
    {
        User user = new User(name, email, username, date);
        print(user.username);
        print(user.nombre_completo);

    }
    public void updatePartidaUser(string faseCasoEstudio, string fechaModificacion, string partidaCaso)
    {
        Partida avancePartida = new Partida(faseCasoEstudio, fechaModificacion, partidaCaso);
        print(avancePartida.faseCasoEstudio);
        print(avancePartida.partidaCasoUsuario);

    }
    public void updateUserIntentEntry(string fecha, string progreso, double puntaje)
    {
        // Se conserva por compatibilidad; los cierres de fase ahora usan GuardarIntento (B10).
        GuardarIntento(IntentoRegistro.EN_CURSO, null);
    }

    /// <summary>
    /// Guarda el intento del estudiante (B10 · #46): en disco siempre y en Firebase cuando
    /// el intento se cierra. Se llama en todos los modos, también en "Evaluacion".
    /// </summary>
    /// <param name="estado">IntentoRegistro.EN_CURSO, PARCIAL o COMPLETADO.</param>
    /// <param name="faseTerminada">Fase que se acaba de terminar (Inicial, Desarrollo, Final).</param>
    public IntentoRegistro GuardarIntento(string estado, string faseTerminada)
    {
        var calificacion = FindAnyObjectByType<Calificacion>();
        return RegistroIntentos.Guardar(estado, faseTerminada, calificacion);
    }
}


class User
{
    public string nombre_completo;
    public string email;
    public string username;
    public string date;

    public User(string nombre_completo, string email, string username, string date)
    {
        this.nombre_completo = nombre_completo;
        this.email = email;
        this.username = username;
        this.date = date;
    }
}
[System.Serializable]
public class Response
{
    public string message;
    public string id;
}
