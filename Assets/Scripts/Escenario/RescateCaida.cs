using UnityEngine;

/// <summary>
/// Red de seguridad del recorrido (#32 · B09): si el jugador cae por un hueco del edificio,
/// vuelve a la última posición donde estuvo parado en el suelo.
/// Va en el mismo objeto que PlayerController.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class RescateCaida : MonoBehaviour
{
    [Tooltip("Metros por debajo del último punto seguro a partir de los cuales se considera una caída.")]
    [SerializeField, Min(1f)] private float caidaMaxima = 6f;
    [Tooltip("Cada cuántos segundos se guarda la posición segura.")]
    [SerializeField, Min(0.1f)] private float intervalo = 0.5f;

    private CharacterController cc;
    private PlayerController jugador;
    private Vector3 ultimoSeguro;
    private Quaternion rotacionSegura;
    private float temporizador;
    private bool hayPuntoSeguro;

    private void Awake()
    {
        cc = GetComponent<CharacterController>();
        jugador = GetComponent<PlayerController>();
    }

    private void OnEnable()
    {
        hayPuntoSeguro = false;
        temporizador = 0f;
    }

    private void LateUpdate()
    {
        if (cc.isGrounded)
        {
            temporizador -= Time.deltaTime;
            if (temporizador <= 0f || !hayPuntoSeguro)
            {
                ultimoSeguro = transform.position;
                rotacionSegura = transform.rotation;
                hayPuntoSeguro = true;
                temporizador = intervalo;
            }
            return;
        }

        if (hayPuntoSeguro && transform.position.y < ultimoSeguro.y - caidaMaxima)
        {
            Debug.LogWarning($"[RescateCaida] El jugador cayó por un hueco cerca de {ultimoSeguro}: se lo devuelve a la última posición segura.");
            if (jugador != null) jugador.Teleport(ultimoSeguro + Vector3.up * 0.1f, rotacionSegura);
            else transform.SetPositionAndRotation(ultimoSeguro + Vector3.up * 0.1f, rotacionSegura);
        }
    }
}
