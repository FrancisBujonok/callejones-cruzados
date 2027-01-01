using UnityEngine;

/// <summary>
/// Paso 91: el que atiende un puesto apoya las manos en SU mostrador. La animacion "Mostrador" las dejaba en el aire, a la
/// altura de la panza, porque no sabe que tan alto ni que tan lejos esta el mostrador. Los dos puntos los busca la herramienta
/// de editor (tira rayos hacia abajo sobre la malla del puesto) y aca se llevan las manos con IK.
/// Cuando atiende, senala o mira de mas, las suelta.
/// Lo usa tambien el musico del banco (estado "Guitarra"): la izquierda en el mastil y la derecha rasguea sobre la boca.
/// Va en el mismo objeto que el Animator. Lo agrega Callejones > Estilo foto > Capitulo 1 - 1.
/// </summary>
[RequireComponent(typeof(Animator))]
public class CounterHands : MonoBehaviour
{
    [SerializeField] private Vector3 left, right;      // en el mundo
    [SerializeField, Range(0f, 1f)] private float hold = 0.95f;
    [Tooltip("En que animacion se apoyan.")]
    [SerializeField] private string state = "Mostrador";
    [Tooltip("Metros que sube y baja la mano derecha (rasguear). 0 = quieta.")]
    [SerializeField] private float strum;
    [Tooltip("Solo el musico: la guitarra (X = mastil, Y = arriba, Z = las cuerdas).")]
    [SerializeField] private Transform guitar;

    private int restState;
    private Animator animator;
    private float w, seed, chord;
    private Transform hand; private Transform[] fingers; private Quaternion written;      // para la mano del mastil

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Vector3 leftHand, Vector3 rightHand, string restingState = "Mostrador", float strumming = 0f, Transform instrument = null) { left = leftHand; right = rightHand; state = restingState; strum = strumming; guitar = instrument; }

    /// <summary>Lo llama SeatFit cuando sube o baja a la persona: los puntos se mueven con ella.</summary>
    public void Shift(Vector3 by) { left += by; right += by; }

    private void Awake() { animator = GetComponent<Animator>(); seed = Random.value * 20f; restState = Animator.StringToHash(state);
        if (guitar == null || !animator.isHuman) return;
        hand = animator.GetBoneTransform(HumanBodyBones.LeftHand); fingers = new Transform[12];      // indice, mayor, anular y menique: tres huesos cada uno
        for (int i = 0; i < 12; i++) fingers[i] = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal + i);
        foreach (Transform f in fingers) if (f == null) hand = null;
    }

    private void OnAnimatorIK(int layer)
    {
        AnimatorStateInfo now = animator.GetCurrentAnimatorStateInfo(0), next = animator.GetNextAnimatorStateInfo(0);
        bool resting = animator.IsInTransition(0) ? next.shortNameHash == restState : now.shortNameHash == restState;
        w = Mathf.MoveTowards(w, resting ? 1f : 0f, Time.deltaTime / 0.35f);
        float k = hold * w * w * (3f - 2f * w);
        Vector3 l = left;
        if (guitar != null)
        {   // cada tanto cambia de acorde: la mano corre unos centimetros por el mastil
            chord = Mathf.MoveTowards(chord, Mathf.Floor(Mathf.PerlinNoise(seed, Time.time * 0.4f) * 4f) * 0.045f - 0.05f, Time.deltaTime * 0.25f);
            l += guitar.TransformVector(Vector3.right) * chord;
        }
        Hand(AvatarIKGoal.LeftHand, l, k, seed); Hand(AvatarIKGoal.RightHand, right + Vector3.up * (strum * Mathf.Sin(Time.time * 7.5f) * (0.6f + 0.4f * Mathf.Sin(Time.time * 1.9f))), k, seed + 7f);
        // los codos para afuera y abajo, no metidos en la panza
        animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, k * 0.6f); animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, k * 0.6f);
        animator.SetIKHintPosition(AvatarIKHint.LeftElbow, transform.position + transform.rotation * new Vector3(-0.55f, 1.0f, -0.25f));
        animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.position + transform.rotation * new Vector3(0.55f, 1.0f, -0.25f));
    }

    private void Hand(AvatarIKGoal goal, Vector3 at, float k, float s)
    {
        animator.SetIKPositionWeight(goal, k);
        // nunca del todo quietas: un centimetro, muy lento
        animator.SetIKPosition(goal, at + new Vector3(Mathf.PerlinNoise(s, Time.time * 0.15f) - 0.5f, 0f, Mathf.PerlinNoise(Time.time * 0.15f, s) - 0.5f) * 0.03f);
    }

    /// <summary>La mano del mastil: el IK la lleva al lugar, pero la deja como caiga. Aca se la gira (la palma mira al musico,
    /// los dedos suben por adelante) y se le cierran los dedos sobre las cuerdas.</summary>
    private void LateUpdate()
    {
        if (hand == null || w < 0.01f || fingers[0].localRotation == written) return;      // si el Animator no la movio (no se ve), no se acumula
        Vector3 up = guitar.TransformDirection(Vector3.up), front = guitar.TransformDirection(Vector3.forward);
        Vector3 f = (fingers[3].position - hand.position).normalized, across = fingers[9].position - fingers[0].position, palm = Vector3.Cross(f, across).normalized;
        Quaternion turn = Quaternion.LookRotation(-front, up + front * 0.15f) * Quaternion.Inverse(Quaternion.LookRotation(palm, f));
        hand.rotation = Quaternion.Slerp(hand.rotation, turn * hand.rotation, w);
        f = (fingers[3].position - hand.position).normalized; across = fingers[9].position - fingers[0].position; Vector3 axis = Vector3.Cross(f, Vector3.Cross(f, across)).normalized;
        for (int i = 0; i < 12; i++) fingers[i].rotation = Quaternion.AngleAxis((i % 3 == 0 ? 18f : 34f) * w, axis) * fingers[i].rotation;
        written = fingers[0].localRotation;
    }
}
