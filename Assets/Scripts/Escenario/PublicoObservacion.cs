using UnityEngine;

/// <summary>
/// Personas sentadas en la sala de Observación (#48 · B12). Va en la raíz del prefab
/// PublicoObservacion. Cada hijo "Asiento_N" marca dónde quedan los muslos de una persona y hacia
/// dónde mira; el avatar es hijo del asiento.
///
/// Al iniciar acomoda cada avatar sobre su asiento según su pose real, así se puede cambiar el
/// modelo o la animación sin volver a ajustar posiciones. No tienen colliders: no bloquean el paso.
/// </summary>
public class PublicoObservacion : MonoBehaviour
{
    [Tooltip("Variación de velocidad entre personas, para que no se muevan al unísono.")]
    [SerializeField, Range(0f, 0.4f)] private float variacionVelocidad = 0.15f;

    private void Start()
    {
        int i = 0;
        foreach (Transform asiento in transform)
        {
            Animator animator = asiento.GetComponentInChildren<Animator>();
            if (animator == null) continue;

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Cada persona empieza en otro momento de la animación (proporción áurea: bien repartidos).
            float fase = Mathf.Repeat(i * 0.618f, 1f);
            animator.speed = 1f + Mathf.Lerp(-variacionVelocidad, variacionVelocidad, fase);
            animator.Play(0, 0, fase);
            animator.Update(0f);
            Sentar(animator, asiento.position);

            animator.cullingMode = AnimatorCullingMode.CullCompletely; // sin costo si no se ven
            i++;
        }
    }

    private static void Sentar(Animator animator, Vector3 asiento)
    {
        if (!animator.isHuman) return;
        Transform izquierda = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        Transform derecha = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        if (izquierda == null || derecha == null) return;
        animator.transform.position += asiento - (izquierda.position + derecha.position) * 0.5f;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        foreach (Transform asiento in transform)
        {
            Gizmos.DrawWireSphere(asiento.position, 0.06f);
            Gizmos.DrawRay(asiento.position, asiento.forward * 0.4f);
        }
    }
#endif
}
