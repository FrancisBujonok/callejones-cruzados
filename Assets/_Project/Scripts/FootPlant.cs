using UnityEngine;

/// <summary>
/// Paso 91: el pie que apoya se queda clavado. La animacion de caminar lleva el pie para atras a un ritmo que nunca coincide
/// del todo con lo que avanza la persona, y por eso los pies patinaban sobre las baldosas. Aca, mientras un pie esta apoyado,
/// se guarda el punto del piso donde cayo y se lo sostiene ahi con IK (cinematica inversa: se dice donde va el pie y Unity
/// acomoda la pierna). Cuando la animacion lo levanta, se lo suelta de a poco.
/// Es el truco de siempre en juegos en tercera persona ("foot locking").
///
/// Va en el mismo objeto que el Animator. Necesita "IK Pass" en la capa del controlador.
/// Lo agrega Callejones > Estilo foto > Capitulo 1 - 1.
/// </summary>
[RequireComponent(typeof(Animator))]
public class FootPlant : MonoBehaviour
{
    [Tooltip("En que parte del paso (0 a 1) apoya cada pie en la animacion Caminar.")]
    [SerializeField] private Vector2 leftDown = new Vector2(0.01f, 0.42f);
    [SerializeField] private Vector2 rightDown = new Vector2(0.51f, 0.92f);
    [Tooltip("Cuanto se puede alejar el pie clavado del de la animacion antes de soltarlo (metros).")]
    [SerializeField] private float maxStretch = 0.17f;

    private static readonly int WalkState = Animator.StringToHash("Caminar");
    private Animator animator;
    private Vector3 atL, atR;
    private float wL, wR;
    private bool downL, downR;

    private void Awake() => animator = GetComponent<Animator>();

    private void OnAnimatorIK(int layer)
    {
        AnimatorStateInfo now = animator.GetCurrentAnimatorStateInfo(0);
        bool walking = now.shortNameHash == WalkState && !animator.IsInTransition(0);
        float phase = Mathf.Repeat(now.normalizedTime, 1f);
        Foot(AvatarIKGoal.LeftFoot, walking && phase > leftDown.x && phase < leftDown.y, ref atL, ref wL, ref downL);
        Foot(AvatarIKGoal.RightFoot, walking && phase > rightDown.x && phase < rightDown.y, ref atR, ref wR, ref downR);
    }

    private void Foot(AvatarIKGoal goal, bool planted, ref Vector3 at, ref float w, ref bool down)
    {
        Vector3 p = animator.GetIKPosition(goal);
        if (planted && !down)
        {
            Vector3 left = at - p; left.y = 0f;                              // si todavia se estaba soltando del paso anterior, sigue desde ahi: sin salto
            at = p + (w > 0f ? Vector3.ClampMagnitude(left, maxStretch) * (w * w * (3f - 2f * w)) : Vector3.zero); down = true; w = 1f;
        }
        if (!planted) down = false;
        Vector3 off = at - p; off.y = 0f;                                   // la altura la sigue poniendo la animacion (el talon se levanta)
        if (down && off.magnitude > maxStretch) at = p + off.normalized * maxStretch;
        w = down ? 1f : Mathf.MoveTowards(w, 0f, Time.deltaTime / 0.14f);
        if (w <= 0f) { animator.SetIKPositionWeight(goal, 0f); return; }
        off = at - p; off.y = 0f;
        animator.SetIKPositionWeight(goal, 1f);
        animator.SetIKPosition(goal, p + Vector3.ClampMagnitude(off, maxStretch) * (w * w * (3f - 2f * w)));
    }
}
