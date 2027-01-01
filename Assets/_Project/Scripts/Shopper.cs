using UnityEngine;

/// <summary>
/// Prueba de estilo "foto": la gente del videoclub.
///
/// La animacion de base (parado, caminando) es siempre la misma. Lo que la hace parecer una persona y no un
/// muneco es lo que se le suma arriba, con IK (cinematica inversa: le digo a Unity donde va la mano y el
/// calcula el codo y el hombro):
/// - La cabeza mira cosas, primero los ojos y despues el cuerpo, y nunca a velocidad pareja.
/// - El peso pasa de una pierna a la otra.
/// - La mano va al estante, saca una caja, la mira y la devuelve.
/// Cada uno arranca en un momento distinto (seed). Si dos se mueven a la vez, se rompe la ilusion.
///
/// Necesita "IK Pass" prendido en el Animator Controller (lo arma EstiloFoto.Gente.cs).
/// </summary>
[RequireComponent(typeof(Animator))]
public class Shopper : MonoBehaviour
{
    public enum Kind { Browse, Read, Clerk, Walk }

    [SerializeField] private Kind kind;
    [SerializeField] private Vector3[] points;                // Browse: lugares del estante. Walk: el recorrido. Clerk: las dos manos
    [SerializeField] private Transform item;                  // la caja que tiene en la mano
    [SerializeField] private Transform attention;             // a quien mira (el vendedor al cliente)
    [SerializeField] private float seed;
    [SerializeField] private float walkSpeed = 1.05f;

    private Animator anim;
    private Transform headBone, rightHand, leftHand, chest;
    private Vector3 look, lookGoal;
    private float clock, nextLook, right, left, rightGoal, leftGoal;
    private Vector3 rightAt, leftAt;
    private int target;
    private float pause;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Kind what, Vector3[] where, Transform thing, Transform who, float random)
    {
        kind = what; points = where; item = thing; attention = who; seed = random;
    }

    private void Start()
    {
        anim = GetComponent<Animator>();
        headBone = anim.GetBoneTransform(HumanBodyBones.Head);
        rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        leftHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
        chest = anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine);
        clock = seed * 3.7f;
        look = lookGoal = headBone.position + transform.forward * 2f;
        anim.Play(kind == Kind.Walk ? "Caminar" : "Quieto", 0, Mathf.Repeat(seed * 0.37f, 1f));
        anim.speed = 0.92f + 0.05f * Mathf.Repeat(seed, 3f);
    }

    private void Update()
    {
        clock += Time.deltaTime;
        switch (kind)
        {
            case Kind.Browse: Browse(); break;
            case Kind.Read: Hold(1f); LookAtItem(); break;
            case Kind.Clerk: Attend(); break;
            case Kind.Walk: WalkAround(); break;
        }
        look = Vector3.Lerp(look, lookGoal, 1f - Mathf.Exp(-3.2f * Time.deltaTime));
        right = Mathf.MoveTowards(right, rightGoal, Time.deltaTime * 1.5f);
        left = Mathf.MoveTowards(left, leftGoal, Time.deltaTime * 1.3f);
    }

    // ------------------------------------------------------------------ que hace cada uno

    /// <summary>Un ciclo de unos 14 segundos: mirar, estirar la mano, sacar, leer la contratapa, devolver.</summary>
    private void Browse()
    {
        float t = Mathf.Repeat(clock, 14f);
        Vector3 pick = points[Mathf.FloorToInt(clock / 14f) % points.Length];
        bool holding = t > 5.4f && t < 11.6f;
        if (item != null && item.gameObject.activeSelf != holding) item.gameObject.SetActive(holding);

        if (t < 4f) { Wander(); rightGoal = 0f; leftGoal = 0f; }
        else if (t < 5.4f) { lookGoal = pick; rightGoal = 1f; rightAt = Vector3.Lerp(rightAt, pick, Time.deltaTime * 5f); }
        else if (t < 10.4f) { Hold(1f); LookAtItem(); }
        else if (t < 11.6f) { lookGoal = pick; leftGoal = 0f; rightAt = Vector3.Lerp(rightAt, pick, Time.deltaTime * 5f); }
        else { rightGoal = 0f; Wander(); }
    }

    private void Wander()
    {
        if (clock < nextLook) return;
        nextLook = clock + 0.9f + Mathf.PerlinNoise(seed, clock) * 2.2f;
        int i = Mathf.FloorToInt(Mathf.PerlinNoise(clock * 1.7f, seed) * points.Length);
        Vector3 p = points[Mathf.Clamp(i, 0, points.Length - 1)];                                // PerlinNoise a veces se pasa apenas de 1
        lookGoal = p + new Vector3(0f, (Mathf.PerlinNoise(seed + 5f, clock) - 0.5f) * 0.5f, (Mathf.PerlinNoise(clock, seed + 9f) - 0.5f) * 0.8f);
    }

    /// <summary>Las dos manos adelante del pecho, con la caja; la derecha la gira un poco.</summary>
    private void Hold(float k)
    {
        Vector3 at = transform.position + Vector3.up * (headBone.position.y - transform.position.y) * 0.735f + transform.forward * 0.30f;
        at += transform.up * Mathf.Sin(clock * 0.9f) * 0.012f;
        rightGoal = k; leftGoal = k * 0.95f;
        rightAt = Vector3.Lerp(rightAt, at + transform.right * 0.075f, Time.deltaTime * 4f);
        leftAt = Vector3.Lerp(leftAt == Vector3.zero ? at : leftAt, at - transform.right * 0.075f, Time.deltaTime * 4f);
        if (item != null && !item.gameObject.activeSelf) item.gameObject.SetActive(true);
    }

    private void LookAtItem()
    {
        if (item == null) return;
        // cada tanto levanta la vista, como quien escucho algo
        bool up = Mathf.PerlinNoise(seed * 2.3f, clock * 0.22f) > 0.68f;
        lookGoal = up ? headBone.position + transform.forward * 2f + transform.right * (Mathf.PerlinNoise(clock * 0.3f, seed) - 0.5f) * 3f : item.position;
    }

    private void Attend()
    {
        bool down = Mathf.PerlinNoise(seed, clock * 0.25f) > 0.52f;
        Vector3 hands = (points[0] + points[1]) * 0.5f;
        lookGoal = down || attention == null ? hands : attention.position + Vector3.up * 1.5f;
        rightGoal = leftGoal = 1f;
        float tap = down ? Mathf.Max(0f, Mathf.Sin(clock * 6.5f)) * 0.025f : 0f;                 // tipea o acomoda
        rightAt = points[0] + Vector3.up * tap; leftAt = points[1] + Vector3.up * (down ? Mathf.Max(0f, Mathf.Sin(clock * 6.5f + 2f)) * 0.025f : 0f);
        if (item != null) item.position = hands;
    }

    private void WalkAround()
    {
        lookGoal = headBone.position + transform.forward * 3f + transform.right * N(0.35f) * 1.2f + Vector3.down * 0.2f;
        if (pause > 0f)
        {
            pause -= Time.deltaTime;
            if (pause <= 0f) anim.CrossFadeInFixedTime("Caminar", 0.35f);
            return;
        }
        Vector3 to = points[target] - transform.position; to.y = 0f;
        if (to.magnitude < 0.15f)
        {
            target = (target + 1) % points.Length;
            if (target % 2 == 1) { pause = 3f + 2f * Mathf.PerlinNoise(clock, seed); anim.CrossFadeInFixedTime("Quieto", 0.4f); }
            return;
        }
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-3.5f * Time.deltaTime));
        transform.position += transform.forward * (walkSpeed * Time.deltaTime);
    }

    private float N(float speed) => Mathf.PerlinNoise(seed * 1.9f, clock * speed) * 2f - 1f;

    // ------------------------------------------------------------------ lo que se suma a la animacion

    private void OnAnimatorIK(int layer)
    {
        if (anim == null) return;
        if (kind != Kind.Walk)                                                 // el peso de una pierna a la otra
        {
            float shift = Mathf.SmoothStep(-1f, 1f, Mathf.PerlinNoise(seed, clock * 0.16f)) * 0.035f;
            anim.bodyPosition += transform.right * shift - Vector3.up * Mathf.Abs(shift) * 0.25f;
            anim.bodyRotation = Quaternion.AngleAxis(-shift * 60f, transform.forward) * Quaternion.AngleAxis(N(0.2f) * 4f, Vector3.up) * anim.bodyRotation;
            foreach (AvatarIKGoal f in new[] { AvatarIKGoal.LeftFoot, AvatarIKGoal.RightFoot })   // los pies no se mueven
            {
                anim.SetIKPositionWeight(f, 1f); anim.SetIKRotationWeight(f, 1f);
                anim.SetIKPosition(f, anim.GetIKPosition(f)); anim.SetIKRotation(f, anim.GetIKRotation(f));
            }
        }
        anim.SetLookAtWeight(1f, 0.22f, 0.78f, 0f, 0.62f);
        anim.SetLookAtPosition(look);

        Quaternion hold = Quaternion.LookRotation(transform.forward * 0.55f + Vector3.up * 0.85f, transform.forward * -0.6f + Vector3.up * 0.4f);
        bool flat = kind == Kind.Clerk;
        Hand(AvatarIKGoal.RightHand, Mathf.SmoothStep(0f, 1f, right), rightAt, flat ? Flat(-14f) : Quaternion.AngleAxis(-24f, transform.up) * hold);
        Hand(AvatarIKGoal.LeftHand, Mathf.SmoothStep(0f, 1f, left), leftAt, flat ? Flat(14f) : Quaternion.AngleAxis(24f, transform.up) * hold);
    }

    private Quaternion Flat(float yaw) => Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.LookRotation(transform.forward, Vector3.up);

    private void Hand(AvatarIKGoal which, float weight, Vector3 at, Quaternion turn)
    {
        anim.SetIKPositionWeight(which, weight); anim.SetIKRotationWeight(which, weight * 0.8f);
        if (weight <= 0f) return;
        anim.SetIKPosition(which, at); anim.SetIKRotation(which, turn);
    }

    /// <summary>La caja va entre las manos, mirando a la cara. Despues de la animacion, para que no tiemble.</summary>
    private void LateUpdate()
    {
        if (item == null || !item.gameObject.activeSelf || kind == Kind.Clerk) return;
        Vector3 grip = rightHand.position + rightHand.TransformDirection(Vector3.zero);
        Vector3 at = left > 0.5f ? (rightHand.position + leftHand.position) * 0.5f + Vector3.up * 0.075f + transform.forward * 0.03f : grip + Vector3.up * 0.06f + transform.forward * 0.03f;
        item.position = Vector3.Lerp(item.position, at, 1f - Mathf.Exp(-18f * Time.deltaTime));
        item.rotation = Quaternion.LookRotation(item.position - headBone.position, Vector3.up);
    }
}
