using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Cierre y reinicio de la simulación (B19 · #60).
///
/// - <see cref="VolverAIntentar"/>: recarga la escena con el MISMO caso, desde la sesión 1.
///   La calificación se reinicia sola (vive en la escena) y RegistroIntentos abre un intento nuevo.
/// - <see cref="Finalizar"/>: vuelve al login dejando todo limpio para el siguiente estudiante.
///
/// El caso elegido se guarda aquí (estático) porque ApiManager se crea de nuevo con la escena;
/// lo consume <see cref="TomarCasoPendiente"/> en ApiManager.Start.
/// </summary>
public static class SesionSimulacion
{
    public const string ESCENA_LOGIN = "Iniciar Sesion";
    private const string LogTag = "[SesionSimulacion]";

    private static int casoPendiente; // 0 = ninguno: ApiManager sortea como siempre

    /// <summary>Caso que debe repetirse al recargar la escena (0 si no hay). Se consume una sola vez.</summary>
    public static int TomarCasoPendiente()
    {
        int c = casoPendiente;
        casoPendiente = 0;
        return c;
    }

    /// <summary>Repite el caso <paramref name="caso"/> desde la sesión 1.</summary>
    public static void VolverAIntentar(int caso)
    {
        casoPendiente = caso;
        Debug.Log($"{LogTag} Volver a intentar el caso {caso}.");
        LimpiarEstado();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>Termina la simulación y vuelve al login.</summary>
    public static void Finalizar()
    {
        casoPendiente = 0;
        Debug.Log($"{LogTag} Simulación finalizada: vuelta al login.");
        LimpiarEstado();
        SceneManager.LoadScene(ESCENA_LOGIN);
    }

    /// <summary>
    /// Deja el estado global como al entrar por primera vez: sin historial de fases (si no,
    /// ManagerData saltaría a la fase siguiente), tiempo normal, cursor libre y sin audio sonando.
    /// </summary>
    private static void LimpiarEstado()
    {
        var login = GameObject.Find("LoginController");
        var loadData = login != null ? login.GetComponent<LoadData>() : null;
        if (loadData != null)
        {
            loadData.tieneHistorial = false;
            loadData.fase = "";
        }
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
