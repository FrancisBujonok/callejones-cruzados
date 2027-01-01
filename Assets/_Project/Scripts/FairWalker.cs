using System.Collections.Generic;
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
/// Paso 91: arranca y frena de a poco (pace), dobla a una velocidad de persona y afloja el paso en las curvas. Antes pasaba
/// de quieto a 1,2 m/s en un cuadro y giraba de golpe en cada punto de la vuelta.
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
    private static readonly List<FairWalker> all = new List<FairWalker>();
    private float pace, turnRate;   // Paso 91: a cuanto va ahora (m/s) y cuanto esta girando (grados por segundo)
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
        // Paso 91: cada uno por su linea (hasta 28 cm al costado): con la misma ruta, caminaban uno adentro del otro.
        float own = Random.Range(-0.28f, 0.28f);
        if (route != null) { route = (Vector3[])route.Clone(); for (int i = 0; i < route.Length; i++) { Vector3 along = Flat(route[(i + 1) % route.Length] - route[i]); route[i] += new Vector3(-along.z, 0f, along.x) * own; } }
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

        // Paso 91: a que velocidad quiere ir. Mas despacio cuanto mas tiene que doblar, y al llegar a donde se queda.
        float want = 0f;
        if (walking)
        {
            float angle = to.sqrMagnitude > 0.0001f ? Vector3.SignedAngle(transform.forward, to.normalized, Vector3.up) : 0f;
            if (!detour || to.magnitude > 1.6f) angle += GiveWay(to);
            turnRate = Mathf.MoveTowards(turnRate, Mathf.Clamp(angle * 4f, -170f, 170f), 620f * dt);
            transform.Rotate(0f, turnRate * dt, 0f, Space.World);
            want = speed * Mathf.Lerp(1f, 0.3f, Mathf.InverseLerp(20f, 110f, Mathf.Abs(angle)));
            if (detour) want = Mathf.Min(want, Mathf.Max(0.35f, to.magnitude * 1.3f));
        }
        else turnRate = 0f;
        pace = Mathf.MoveTowards(pace, want, (want < pace ? 3.6f : 2.2f) * dt);
        if (blocked && !detour) pace = Mathf.MoveTowards(pace, 0f, 6f * dt);
        if (!walking && pace > 0.01f && !(detour && detourReached)) transform.position += Flat(transform.forward) * (pace * dt);   // el ultimo paso, frenando

        if (walking)
        {
            transform.position += Vector3.ClampMagnitude(Flat(transform.forward) * (pace * dt), Mathf.Max(to.magnitude, 0.02f));
            if (!detour) StepAside(dt);
            phase += dt * pace * 5.2f;

            if (to.magnitude < (detour ? 0.25f : Taken(goal) ? 1.5f : 0.45f))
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
            if (pace > 0.12f) rig.Walk(pace); else if (!walking) rig.Stop();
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

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    // Cuanto se puede correr de la linea recta (grados). Positivo = a su derecha.
    private static readonly float[] Options = { 0f, 10f, -10f, 22f, -22f, 36f, -36f, 54f, -54f };
    private static FairPerson[] standing;           // los que estan quietos (clientes, vendedores): tambien se esquivan
    private const float Room = 0.66f;               // de centro a centro, para que no se rocen los hombros
    private float steer, nextSteer;

    /// <summary>
    /// Paso 91: cuantos grados se corre para no atravesar a nadie. Prueba nueve direcciones y, para cada una, calcula que tan
    /// cerca va a pasar de cada persona en los proximos dos segundos si todos siguen como van. Se queda con la mas barata:
    /// la que pasa lejos sin desviarse mucho, y a igualdad, por la derecha (como en la vereda; asi dos que vienen de frente no
    /// se corren para el mismo lado). Es la idea de los "velocity obstacles" de los juegos con multitudes.
    /// </summary>
    private float GiveWay(Vector3 to)
    {
        if (Time.time < nextSteer) return steer;
        nextSteer = Time.time + Random.Range(0.10f, 0.16f);
        if (standing == null || (standing.Length > 0 && standing[0] == null)) standing = FindObjectsByType<FairPerson>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Vector3 me = transform.position, straight = to.normalized; float best = float.MaxValue, pick = 0f;
        foreach (float option in Options)
        {
            Vector3 v = Quaternion.AngleAxis(option, Vector3.up) * straight * speed;
            float cost = Mathf.Abs(option) * 0.014f + (option < 0f ? 0.10f : 0f) + Mathf.Abs(option - steer) * 0.005f;
            foreach (FairWalker o in all) if (o != this) cost += Risk(o.transform.position - me, o.transform.forward * o.pace - v);
            foreach (FairPerson o in standing) if (o != null && o.isActiveAndEnabled) cost += Risk(o.transform.position - me, -v);
            if (cost < best) { best = cost; pick = option; }
        }
        return steer = pick;
    }

    /// <summary>Cuanto molesta alguien que esta en 'away' y se mueve 'speed' respecto de mi: 0 si no me lo cruzo.</summary>
    private static float Risk(Vector3 away, Vector3 speed)
    {
        away.y = 0f; speed.y = 0f;
        if (away.sqrMagnitude > 25f) return 0f;
        float t = speed.sqrMagnitude < 0.01f ? 0f : Mathf.Clamp(-Vector3.Dot(away, speed) / speed.sqrMagnitude, 0f, 2.2f);
        float near = (away + speed * t).magnitude;
        return near >= Room ? 0f : (1f - near / Room) * Mathf.Lerp(4f, 1.2f, t / 2.2f);
    }

    /// <summary>Paso 91: hay otro parado en ese punto: con llegar cerca alcanza.</summary>
    private bool Taken(Vector3 spot)
    {
        foreach (FairWalker o in all) { if (o == this || o.pace > 0.3f) continue; Vector3 d = o.transform.position - spot; d.y = 0f; if (d.sqrMagnitude < 0.64f) return true; }
        return false;
    }

    /// <summary>Paso 91: el ultimo recurso: si igual quedaron encimados, el que camina se abre de a poco.</summary>
    private void StepAside(float dt)
    {
        foreach (FairWalker o in all)
        {
            if (o == this) continue; Vector3 d = transform.position - o.transform.position; d.y = 0f; float m = d.magnitude; if (m > 0.58f) continue;
            Vector3 side = m > 0.05f ? Vector3.Project(d, transform.right) : transform.right * 0.05f; if (side.sqrMagnitude < 0.0004f) side = transform.right * (GetInstanceID() > o.GetInstanceID() ? 0.1f : -0.1f);
            transform.position += side.normalized * ((0.58f - m) * 1.9f * dt);
        }
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }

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
