using UnityEngine;

/// <summary>
/// Paso 91: el del tambor le pega AL TAMBOR. La animacion "Tambor" mueve los brazos arriba de la caja y golpeaba el aire, sin
/// palillos. Aca, mientras toca, las manos van por IK a un golpe alternado: una baja, la otra sube. Cada palillo (bachi) sale
/// de la mano y en el golpe su punta llega al parche.
/// Va en el mismo objeto que el Animator. Lo agrega Callejones > Estilo foto > Capitulo 1 - 1.
/// </summary>
[RequireComponent(typeof(Animator))]
public class DrumHands : MonoBehaviour
{
    [Tooltip("El centro del parche, en el mundo.")]
    [SerializeField] private Vector3 skin;
    [SerializeField] private Transform stickLeft, stickRight;      // el origen del palillo es el mango; apunta hacia su +Z
    [SerializeField] private float stickLength = 0.4f;
    [Tooltip("Golpes por segundo de cada mano.")]
    [SerializeField] private float rate = 1.15f;

    private static readonly int DrumState = Animator.StringToHash("Tambor");
    private Animator animator;
    private Transform handL, handR;
    private float w, clock;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Vector3 skinCenter, Transform left, Transform right) { skin = skinCenter; stickLeft = left; stickRight = right; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        handL = animator.GetBoneTransform(HumanBodyBones.LeftHand); handR = animator.GetBoneTransform(HumanBodyBones.RightHand);
    }

    /// <summary>0 = pegando, 1 = bien arriba. Baja mas rapido de lo que sube.</summary>
    private static float Lift(float t) { t = Mathf.Repeat(t, 1f); return t < 0.62f ? Mathf.Sin(t / 0.62f * Mathf.PI * 0.5f) : Mathf.Cos((t - 0.62f) / 0.38f * Mathf.PI * 0.5f); }

    private Vector3 Hit(float side) => skin + transform.right * (0.11f * side);

    private void OnAnimatorIK(int layer)
    {
        AnimatorStateInfo now = animator.GetCurrentAnimatorStateInfo(0), next = animator.GetNextAnimatorStateInfo(0);
        bool playing = animator.IsInTransition(0) ? next.shortNameHash == DrumState : now.shortNameHash == DrumState;
        w = Mathf.MoveTowards(w, playing ? 1f : 0f, Time.deltaTime / 0.3f);
        if (playing) clock += Time.deltaTime * rate;
        Hand(AvatarIKGoal.RightHand, 1f, Lift(clock)); Hand(AvatarIKGoal.LeftHand, -1f, Lift(clock + 0.5f));
    }

    private void Hand(AvatarIKGoal goal, float side, float lift)
    {
        Vector3 fwd = transform.forward, grip = Hit(side) - fwd * (stickLength * 0.93f) + Vector3.up * 0.10f + transform.right * (0.06f * side);
        grip += Vector3.up * (0.40f * lift) - fwd * (0.10f * lift) + transform.right * (0.05f * side * lift);
        animator.SetIKPositionWeight(goal, w); animator.SetIKPosition(goal, grip);
    }

    private void LateUpdate()
    {
        Stick(stickRight, handR, 1f, Lift(clock)); Stick(stickLeft, handL, -1f, Lift(clock + 0.5f));
    }

    private void Stick(Transform stick, Transform hand, float side, float lift)
    {
        if (stick == null || hand == null) return;
        Vector3 from = hand.position + (hand.position - hand.parent.position).normalized * 0.07f;      // el hueso es la muneca: el palillo sale de la palma
        Vector3 rest = (transform.forward * 0.55f - Vector3.up * 0.85f).normalized, up = (transform.forward * 0.45f + Vector3.up).normalized;
        Vector3 play = Vector3.Slerp((Hit(side) - from).normalized, up, lift);
        stick.SetPositionAndRotation(from - Vector3.Slerp(rest, play, w) * 0.05f, Quaternion.LookRotation(Vector3.Slerp(rest, play, w), transform.right));
    }
}
