using UnityEngine;

/// <summary>
/// Paso 33: una persona que pasea por la feria. Recorre una vuelta de puntos (ida por un lado del
/// pasillo, vuelta por el otro), a su propio paso. Cada tanto se para unos segundos a mirar un
/// puesto. Si el jugador esta justo adelante, espera a que se corra (tiene un collider: no se lo
/// atraviesa).
///
/// Mientras camina mueve piernas y brazos y sube y baja un poco; parado, mira para los costados.
/// Paso 36 (lo raro de a poco), lo maneja FairUnease:
/// - Freeze: por unos segundos, una parte de los que pasean se queda quieta y se da vuelta hacia
///   el jugador. Despues siguen como si nada.
/// - VanishShare: hacia el final, algunos desaparecen cuando el jugador no los esta mirando.
///
/// El modelo mira hacia +Z. Pivotes: "Cabeza", "BrazoIzq", "BrazoDer", "PiernaIzq", "PiernaDer".
/// Paso 43: con el cuerpo de Blender (PersonRig) camina con la animacion "Caminar" (al paso de
/// 'speed') y parado vuelve a "Quieto"; la cabeza gira encima de la animacion.
/// Paso 47: Detour: se desvia a un punto (el altar), se queda unos segundos mirando para un lado,
/// avisa al llegar (deja su ofrenda) y despues sigue su vuelta.
/// Lo arma Callejones > Feria de dia (capitulo 1), dentro de "Gente".
/// </summary>
public class FairWalker : MonoBehaviour
{
    [SerializeField] private Vector3[] route;
    [SerializeField] private Transform head, armLeft, armRight, legLeft, legRight;
    [SerializeField] private float speed = 1.2f;
    [Tooltip("Probabilidad de pararse a mirar al llegar a cada punto.")]
    [SerializeField, Range(0f, 1f)] private float stopChance = 0.3f;
    [SerializeField] private Vector2 stopSeconds = new Vector2(2f, 6f);

    /// <summary>Paso 36: hasta cuando (Time.time) se quedan quietos los elegidos por Freeze.</summary>
    public static float FreezeUntil;
    /// <summary>Paso 36: que parte de los que pasean se queda quieta con Freeze.</summary>
    public static float FreezeShare;
    /// <summary>Paso 36: que parte desaparece cuando nadie la mira (0 = ninguno).</summary>
    public static float VanishShare;
    /// <summary>Paso 36: cuantos de los que estan quietos mirando se ven ahora en pantalla (cerca).</summary>
    public static int FrozenInView { get; private set; }
    private static int frozenCountFrame = -1, frozenCounting;

    /// <summary>Paso 36: una parte de los que pasean se queda quieta mirando al jugador.</summary>
    public static void Freeze(float seconds, float share)
    {
        FreezeUntil = Time.time + seconds;
        FreezeShare = share;
    }

    /// <summary>Paso 36: vuelve todo a la calma (al cargar la escena).</summary>
    public static void ResetUnease()
    {
        FreezeUntil = 0f; FreezeShare = 0f; VanishShare = 0f; FrozenInView = 0;
    }

    private Transform player;
    private PersonRig rig;   // Paso 43
    private float rigYaw;    // Paso 43
    private Camera cam;
    private float rank;
    private int target;
    private float phase, waitUntil, glanceYaw, nextGlance;
    private Quaternion headRest, aL, aR, lL, lR;

    // Paso 47: el desvio al altar.
    private bool detour, detourReached;
    private Vector3 detourSpot, detourFace;
    private float detourStay, detourLeaveAt, detourGiveUpAt;
    private System.Action detourArrive;

    /// <summary>Paso 47: esta yendo (o parado) en un desvio.</summary>
    public bool OnDetour => detour;
    /// <summary>Paso 47: esta quieto mirando al jugador (FairUnease).</summary>
    public bool Frozen => player != null && Time.time < FreezeUntil && rank < FreezeShare;

    /// <summary>Paso 50: deja el desvio (por ejemplo, termina el show) y vuelve a su vuelta.</summary>
    public void EndDetour()
    {
        detour = false;
        detourArrive = null;
        waitUntil = 0f;
    }

    /// <summary>
    /// Paso 47: ir hasta 'spot', quedarse 'stay' segundos mirando hacia 'face', llamar a 'arrive'
    /// al llegar y despues seguir la vuelta. Devuelve false si ya estaba en otro desvio.
    /// </summary>
    public bool Detour(Vector3 spot, Vector3 face, float stay, System.Action arrive)
    {
        if (detour || !isActiveAndEnabled) return false;
        detour = true;
        detourReached = false;
        detourSpot = new Vector3(spot.x, transform.position.y, spot.z);
        detourFace = face;
        detourStay = stay;
        detourArrive = arrive;
        detourGiveUpAt = Time.time + 25f; // si no llega (algo en el camino), sigue su vuelta
        waitUntil = 0f;
        return true;
    }

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Vector3[] points, int startPoint, float walkSpeed, Transform headPivot,
        Transform leftArm, Transform rightArm, Transform leftLeg, Transform rightLeg)
    {
        route = points;
        target = startPoint;
        speed = walkSpeed;
        head = headPivot;
        armLeft = leftArm; armRight = rightArm;
        legLeft = leftLeg; legRight = rightLeg;
    }

    private void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        rig = GetComponent<PersonRig>();
        rank = Random.value;
        if (head != null) headRest = head.localRotation;
        if (armLeft != null) aL = armLeft.localRotation;
        if (armRight != null) aR = armRight.localRotation;
        if (legLeft != null) lL = legLeft.localRotation;
        if (legRight != null) lR = legRight.localRotation;
        phase = Random.value * 10f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || route == null || route.Length < 2) return;
        float t = Time.time;

        // Paso 36: desaparecer cuando nadie mira.
        bool inView = InView();
        if (rank < VanishShare && !inView && Distance() > 7f)
        {
            gameObject.SetActive(false);
            return;
        }

        // Paso 36: quieto, dado vuelta hacia el jugador.
        bool frozen = player != null && t < FreezeUntil && rank < FreezeShare;
        if (Time.frameCount != frozenCountFrame) { FrozenInView = frozenCounting; frozenCounting = 0; frozenCountFrame = Time.frameCount; }
        if (frozen && inView && Distance() < 18f) frozenCounting++;

        Vector3 goal = detour ? detourSpot : route[target];
        Vector3 to = goal - transform.position;
        to.y = 0f;
        bool blocked = Blocked();
        if (detour && !detourReached)
        {
            // Paso 47: si el jugador esta parado delante del altar, se queda donde llego (cerca).
            if (blocked && to.magnitude < 2.4f) to = Vector3.zero;
            else if (t >= detourGiveUpAt) { detour = false; detourArrive = null; goal = route[target]; to = goal - transform.position; to.y = 0f; }
        }
        bool walking = !frozen && t >= waitUntil && (!blocked || (detour && to.sqrMagnitude < 0.0001f));
        if (frozen)
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), 1f - Mathf.Exp(-2.5f * dt));
        }

        if (walking)
        {
            if (to.sqrMagnitude > 0.0001f)
            {
                Quaternion face = Quaternion.LookRotation(to.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-5f * dt));
            }
            Vector3 step = transform.forward * (speed * dt);
            step.y = 0f;
            transform.position += Vector3.ClampMagnitude(step, to.magnitude);
            phase += dt * speed * 5.2f;

            if (to.magnitude < 0.25f)
            {
                if (detour)
                {
                    // Paso 47: llego al altar: se queda, deja lo suyo y despues sigue.
                    if (!detourReached)
                    {
                        detourReached = true;
                        detourLeaveAt = t + detourStay;
                        waitUntil = detourLeaveAt;
                        walking = false;
                        detourArrive?.Invoke();
                    }
                }
                else
                {
                    target = (target + 1) % route.Length;
                    if (Random.value < stopChance) waitUntil = t + Random.Range(stopSeconds.x, stopSeconds.y);
                }
            }
        }

        // Paso 47: parado en el desvio, mirando el altar; al terminar, vuelve a su vuelta.
        if (detour && detourReached)
        {
            Vector3 f = detourFace - transform.position;
            f.y = 0f;
            if (!frozen && f.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f.normalized), 1f - Mathf.Exp(-4f * dt));
            if (t >= detourLeaveAt) { detour = false; detourArrive = null; }
        }

        // Paso 43: cuerpo de Blender.
        if (rig != null)
        {
            if (walking) rig.Walk(speed); else rig.Stop();
            if (!walking && !frozen && t >= nextGlance) { glanceYaw = Random.Range(-60f, 60f); nextGlance = t + Random.Range(1.5f, 3.5f); }
            rigYaw = Mathf.Lerp(rigYaw, walking || frozen ? 0f : glanceYaw, 1f - Mathf.Exp(-3f * dt));
            rig.SetLook(rigYaw, 0f);
            return;
        }

        // Piernas y brazos: un paso completo cada 2 * pi de 'phase'; parado vuelven al lugar.
        float swing = walking ? Mathf.Sin(phase) : 0f;
        float k = 1f - Mathf.Exp(-10f * dt);
        if (legLeft != null) legLeft.localRotation = Quaternion.Slerp(legLeft.localRotation, lL * Quaternion.Euler(swing * 28f, 0f, 0f), k);
        if (legRight != null) legRight.localRotation = Quaternion.Slerp(legRight.localRotation, lR * Quaternion.Euler(-swing * 28f, 0f, 0f), k);
        if (armLeft != null) armLeft.localRotation = Quaternion.Slerp(armLeft.localRotation, aL * Quaternion.Euler(-swing * 18f, 0f, 0f), k);
        if (armRight != null) armRight.localRotation = Quaternion.Slerp(armRight.localRotation, aR * Quaternion.Euler(swing * 18f, 0f, 0f), k);

        // Parado, mira para los costados (hacia los puestos); caminando, adelante.
        if (head != null)
        {
            if (!walking && !frozen && t >= nextGlance) { glanceYaw = Random.Range(-60f, 60f); nextGlance = t + Random.Range(1.5f, 3.5f); }
            float yaw = walking || frozen ? 0f : glanceYaw;
            head.localRotation = Quaternion.Slerp(head.localRotation, headRest * Quaternion.Euler(0f, yaw, 0f), 1f - Mathf.Exp(-3f * dt));
        }
    }

    private float Distance() => player != null ? Vector3.Distance(player.position, transform.position) : 999f;

    /// <summary>Paso 36: se ve en pantalla (sin contar paredes: alcanza para decidir si desaparecer).</summary>
    private bool InView()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return true;
        Vector3 v = cam.WorldToViewportPoint(transform.position + Vector3.up * 1.0f);
        return v.z > 0f && v.z < 80f && v.x > -0.15f && v.x < 1.15f && v.y > -0.2f && v.y < 1.2f;
    }

    /// <summary>El jugador esta a menos de 1.3 m y adelante.</summary>
    private bool Blocked()
    {
        if (player == null) return false;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.magnitude < 1.3f && Vector3.Dot(d.normalized, transform.forward) > 0.3f;
    }
}
