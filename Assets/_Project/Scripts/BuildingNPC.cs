using System.Collections;
using UnityEngine;

/// <summary>
/// Paso 61: la gente del capitulo 3 hace cosas. Cada persona tiene un "acto" (Act) que repite:
///
/// - Smoke: fuma en la vereda (la mano a la boca y la brasa se prende); si el jugador esta cerca,
///   deja de fumar y lo mira.
/// - Eat: come o toma (la mano a la boca, cada tanto). Dinner: igual, pero si el jugador lo mira
///   un rato largo, se queda con la mano en el aire y lo mira a el.
/// - Cook: revuelve la olla sin parar; cada tanto levanta la cabeza hacia el pasillo, y revuelve
///   mas lento mientras mira.
/// - Cashier: la cajera; sigue con la mirada al jugador cuando pasa por la vereda de enfrente.
/// - StarePatio: mira el patio desde la baranda; si el jugador se acerca, se da vuelta y lo mira.
/// - Glass: el que esta parado en la tienda mirando la calle: mira al jugador, y cada vez que el
///   jugador no lo mira, esta un paso mas cerca del vidrio, hasta poner las manos en el vidrio.
/// - Sweep: barre el pasillo que cruza (con escoba), de punta a punta, muy despacio.
/// - Knocker: el vecino del 2F que golpea la puerta 2A, espera, vuelve a golpear, y despues se
///   queda un rato mirando la pared del fondo.
/// - Pedestrian: el de la vereda de enfrente: saca algo de la maquina, mira la lavanderia, y se
///   para a mirar el edificio (el cuarto piso).
/// - Phone: mira el celular; cada tanto levanta la cabeza y mira al jugador.
///
/// Todo es con la animacion de base (PersonRig) mas manos y cabeza por IK (NpcIK). Los tiempos
/// salen de una semilla con el nombre: dos personas con el mismo nombre (las del barcito del 5F y
/// las de abajo) hacen lo mismo al mismo tiempo.
/// Lo arma AtmosphereBuilder.BuildingLife.cs.
/// </summary>
public class BuildingNPC : MonoBehaviour
{
    public enum Act { Smoke, Eat, Dinner, Cook, Cashier, StarePatio, Glass, Sweep, Knocker, Pedestrian, Phone, Chop, Ladle, Drink, Noodles }

    [SerializeField] private Act act;
    [Tooltip("Puntos del acto (ruta, puerta, vidrio, caja...). Que es cada uno depende del acto.")]
    [SerializeField] private Vector3[] points;
    [Tooltip("Lo que tiene en la mano o usa (escoba, celular, cigarrillo).")]
    [SerializeField] private Transform prop;
    [SerializeField] private Light propLight;
    [SerializeField] private AudioSource sound;
    [SerializeField] private float walkSpeed = 0.9f;
    [Tooltip("Paso 64: humo (cigarrillo) o vapor; se le hace Emit en los momentos justos.")]
    [SerializeField] private ParticleSystem puff;

    private PersonRig rig;
    private Animator anim;
    private NpcIK ik;
    private Transform headBone, player, cam;
    private System.Random rng;
    private Vector3 lookGoal, rightGoal, leftGoal;
    private float lookWGoal, rightWGoal, leftWGoal, baseYaw;
    private float watched;     // segundos que el jugador lo viene mirando (Dinner)
    private float unwatched;   // segundos que el jugador no lo mira (Glass)
    private Vector3 homePos;   // Paso 63: donde estaba antes de un susto
    private Quaternion homeRot;

    /// <summary>Paso 63: esta parado detras del jugador (lo maneja BuildingScares).</summary>
    public bool Scaring { get; private set; }
    public Vector3 HeadPosition => Head;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Act what, Vector3[] pts, Transform held, Light heldLight, AudioSource src, float speed)
    {
        act = what; points = pts; prop = held; propLight = heldLight; sound = src; walkSpeed = speed;
    }

    /// <summary>Paso 64: el humo del cigarrillo o el vapor de la olla. Lo usa la herramienta de editor.</summary>
    public void SetPuff(ParticleSystem ps) => puff = ps;

    private void Start()
    {
        rig = GetComponent<PersonRig>();
        anim = GetComponentInChildren<Animator>();
        if (anim != null && anim.isHuman)
        {
            ik = anim.GetComponent<NpcIK>();
            if (ik == null) ik = anim.gameObject.AddComponent<NpcIK>();
            headBone = anim.GetBoneTransform(HumanBodyBones.Head);
        }
        var fp = FindFirstObjectByType<FirstPersonController>();
        if (fp != null) player = fp.transform;
        if (Camera.main != null) cam = Camera.main.transform;
        rng = new System.Random(gameObject.name.GetHashCode());
        baseYaw = transform.eulerAngles.y;
        lookGoal = Head + transform.forward * 3f;
        StartCoroutine(Run());
    }

    // ------------------------------------------------------------------ ayudas

    private Vector3 Head => headBone != null ? headBone.position : transform.position + Vector3.up * 1.6f;
    private Vector3 Mouth => Head + transform.forward * 0.12f - Vector3.up * 0.06f;
    private Vector3 Front(float forward, float up, float side = 0f) =>
        transform.position + transform.forward * forward + Vector3.up * up + transform.right * side;
    private Vector3 PlayerEyes => cam != null ? cam.position : (player != null ? player.position + Vector3.up * 0.6f : transform.position);
    private float PlayerDistance => player != null ? Vector3.Distance(player.position, transform.position) : 999f;
    private float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    /// <summary>El jugador lo esta mirando (lo tiene cerca del centro de la pantalla).</summary>
    private bool PlayerLooksAtMe(float maxDistance)
    {
        if (cam == null) return false;
        Vector3 d = Head - cam.position;
        return d.magnitude < maxDistance && Vector3.Dot(cam.forward, d.normalized) > 0.9f;
    }

    private void Look(Vector3 at, float w) { lookGoal = at; lookWGoal = w; }
    private void RightHand(Vector3 at, float w) { rightGoal = at; rightWGoal = w; }
    private void LeftHand(Vector3 at, float w) { leftGoal = at; leftWGoal = w; }

    private void TurnTowards(Vector3 point, float degreesPerSecond)
    {
        Vector3 d = point - transform.position; d.y = 0f;
        if (d.sqrMagnitude < 0.0001f) return;
        Quaternion want = Quaternion.LookRotation(d);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, degreesPerSecond * Time.deltaTime);
    }

    private void TurnToYaw(float yaw, float degreesPerSecond) =>
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), degreesPerSecond * Time.deltaTime);

    private IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
    }

    /// <summary>Camina hasta un punto (en linea recta) con la animacion de caminar.</summary>
    private IEnumerator WalkTo(Vector3 target)
    {
        if (rig != null) rig.Walk(walkSpeed);
        while (true)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.magnitude < 0.08f) break;
            TurnTowards(target, 240f);
            transform.position += d.normalized * Mathf.Min(walkSpeed * Time.deltaTime, d.magnitude);
            Look(Head + transform.forward * 4f, 0.2f);
            yield return null;
        }
        if (rig != null) rig.Stop();
    }

    private IEnumerator FaceYaw(float yaw)
    {
        for (float t = 0f; t < 1.2f; t += Time.deltaTime) { TurnToYaw(yaw, 200f); yield return null; }
    }

    /// <summary>Lleva la mano derecha a la boca y la baja (comer, tomar, fumar).</summary>
    private IEnumerator HandToMouth(float hold)
    {
        RightHand(Mouth, 1f);
        yield return Wait(0.9f + hold);
        RightHand(Front(0.25f, 0.95f, 0.2f), 0f);
        yield return Wait(0.8f);
    }

    // ------------------------------------------------------------------ cada cuadro

    // ------------------------------------------------------------------ Paso 63: los sustos

    /// <summary>Deja lo que estaba haciendo y aparece en 'pos', mirando al jugador. Lo usa BuildingScares.</summary>
    public void BeginScare(Vector3 pos)
    {
        if (!Scaring) { homePos = transform.position; homeRot = transform.rotation; }
        StopAllCoroutines();
        Scaring = true;
        if (rig != null) { rig.Stop(); rig.CancelGesture(); }
        transform.position = pos;
        if (player != null)
        {
            Vector3 d = player.position - pos; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }
        RightHand(Front(0.2f, 0.9f, 0.2f), 0f);
        LeftHand(Front(0.2f, 0.9f, -0.2f), 0f);
        if (ik != null) { ik.look = PlayerEyes; ik.lookW = 1f; } // ya mirando, sin girar de a poco
        Look(PlayerEyes, 1f);
    }

    /// <summary>Vuelve a donde estaba (como si nunca se hubiera ido) y sigue con lo suyo.</summary>
    public void EndScare()
    {
        if (!Scaring) return;
        Scaring = false;
        transform.position = homePos;
        transform.rotation = homeRot;
        StartCoroutine(Run());
    }

    /// <summary>
    /// Paso 66: despues del susto sigue en lo suyo desde donde esta, sin volver de golpe a su lugar
    /// (el que barre sigue barriendo hacia su recorrido, como si nada).
    /// </summary>
    public void EndScareHere()
    {
        if (!Scaring) return;
        Scaring = false;
        StopAllCoroutines();
        StartCoroutine(act == Act.Sweep && points != null && points.Length > 0 ? BackToRoute() : Run());
    }

    /// <summary>
    /// El que barre vuelve a su recorrido caminando derecho hasta la linea del pasillo (desde la
    /// recepcion, en diagonal, atravesaba la baranda del patio), con la escoba al costado.
    /// </summary>
    private IEnumerator BackToRoute()
    {
        float minX = points[0].x, maxX = points[0].x;
        foreach (Vector3 p in points) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); }
        Vector3 to = new Vector3(Mathf.Clamp(transform.position.x, minX, maxX), transform.position.y, points[0].z);
        if (rig != null) rig.Walk(walkSpeed);
        while (true)
        {
            Vector3 d = to - transform.position; d.y = 0f;
            if (d.magnitude < 0.08f) break;
            TurnTowards(to, 240f);
            transform.position += d.normalized * Mathf.Min(walkSpeed * Time.deltaTime, d.magnitude);
            BroomRest();
            Look(Head + transform.forward * 4f, 0.3f);
            yield return null;
        }
        if (rig != null) rig.Stop();
        yield return Sweep();
    }

    /// <summary>
    /// Paso 66: despues del susto se va caminando a "su casa", como cualquier vecina: recorre 'path'
    /// (el ultimo punto es adentro), frente a la puerta busca la llave, abre, entra y cierra. Recien
    /// ahi se apaga (ya no la ve nadie). Asi parece casual, no una aparicion.
    /// </summary>
    public void EndScareGoInside(Vector3[] path, Transform door, float doorTurn)
    {
        if (!Scaring) return;
        Scaring = false;
        StopAllCoroutines();
        StartCoroutine(GoInside(path, door, doorTurn));
    }

    private IEnumerator GoInside(Vector3[] path, Transform door, float doorTurn)
    {
        RightHand(Front(0.2f, 0.9f, 0.2f), 0f);
        LeftHand(Front(0.2f, 0.9f, -0.2f), 0f);
        yield return Wait(0.4f);
        for (int i = 0; i < path.Length - 1; i++) yield return WalkPolite(path[i]);
        Vector3 inside = path[path.Length - 1];
        Vector3 toDoor = inside - transform.position; toDoor.y = 0f;
        yield return FaceYaw(Quaternion.LookRotation(toDoor).eulerAngles.y);
        // una mirada atras, como quien siente que lo miran
        if (PlayerDistance < 12f) { Look(PlayerEyes, 1f); yield return Wait(1.3f); }
        // la llave en la cerradura
        if (door != null)
        {
            Vector3 lockAt = door.TransformPoint(new Vector3(0.85f, 1.0f, 0f));
            Look(lockAt, 0.8f);
            RightHand(lockAt, 1f);
            yield return Wait(1.4f);
            RightHand(lockAt, 0f);
            yield return TurnDoor(door, doorTurn);
        }
        yield return WalkTo(inside);
        if (door != null) yield return TurnDoor(door, -doorTurn);
        gameObject.SetActive(false); // ya esta en su casa
    }

    /// <summary>Gira la puerta (la bisagra) y le apaga el collider mientras se mueve.</summary>
    private IEnumerator TurnDoor(Transform hinge, float degrees)
    {
        Collider col = hinge.GetComponentInChildren<Collider>();
        if (col != null) col.enabled = false;
        Quaternion from = hinge.localRotation, to = from * Quaternion.Euler(0f, degrees, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
        {
            hinge.localRotation = Quaternion.Slerp(from, to, t * t * (3f - 2f * t));
            yield return null;
        }
        hinge.localRotation = to;
        if (col != null) col.enabled = true;
    }

    /// <summary>Como WalkTo, pero si el jugador esta en el camino, espera (no lo atraviesa).</summary>
    private IEnumerator WalkPolite(Vector3 target)
    {
        if (rig != null) rig.Walk(walkSpeed);
        bool stopped = false;
        while (true)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.magnitude < 0.08f) break;
            TurnTowards(target, 240f);
            Vector3 toPlayer = player != null ? player.position - transform.position : Vector3.one * 99f;
            toPlayer.y = 0f;
            bool blocked = toPlayer.magnitude < 0.95f && Vector3.Dot(toPlayer.normalized, d.normalized) > 0.2f;
            if (blocked)
            {
                // lo esquiva por el costado libre (como cualquiera en un pasillo); si no hay lugar, espera
                Vector3 away = Vector3.Cross(Vector3.up, d.normalized);
                if (Vector3.Dot(away, toPlayer) > 0f) away = -away;
                Vector3 chest = transform.position + Vector3.up * 1.1f;
                if (!Physics.Raycast(chest, away, 0.45f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (stopped && rig != null) rig.Walk(walkSpeed);
                    stopped = false;
                    Vector3 step = (away * 0.8f + d.normalized * 0.4f).normalized;
                    transform.position += step * walkSpeed * Time.deltaTime;
                    Look(PlayerEyes, 0.6f);
                    yield return null;
                    continue;
                }
                if (!stopped && rig != null) rig.Stop();
                stopped = true;
                Look(PlayerEyes, 1f);
                yield return null;
                continue;
            }
            if (stopped && rig != null) rig.Walk(walkSpeed);
            stopped = false;
            transform.position += d.normalized * Mathf.Min(walkSpeed * Time.deltaTime, d.magnitude);
            Look(Head + transform.forward * 4f, 0.2f);
            yield return null;
        }
        if (rig != null) rig.Stop();
    }

    private void Update()
    {
        if (Scaring)
        {
            Look(PlayerEyes, 1f);
            if (player != null) TurnTowards(player.position, 360f);
            if (act == Act.Sweep) Broom(0f); // con la escoba en la mano, quieto
        }
        if (ik == null) return;
        float k = 1f - Mathf.Exp(-4f * Time.deltaTime);
        ik.look = Vector3.Lerp(ik.look == Vector3.zero ? lookGoal : ik.look, lookGoal, k);
        ik.lookW = Mathf.Lerp(ik.lookW, lookWGoal, k);
        ik.right = Vector3.Lerp(ik.right == Vector3.zero ? rightGoal : ik.right, rightGoal, k * 1.5f);
        ik.rightW = Mathf.Lerp(ik.rightW, rightWGoal, k * 1.5f);
        ik.left = Vector3.Lerp(ik.left == Vector3.zero ? leftGoal : ik.left, leftGoal, k * 1.5f);
        ik.leftW = Mathf.Lerp(ik.leftW, leftWGoal, k * 1.5f);
    }

    private IEnumerator Run()
    {
        yield return Wait(Rand(0f, 1.5f));
        switch (act)
        {
            case Act.Smoke: yield return Smoke(); break;
            case Act.Eat: yield return Eat(false); break;
            case Act.Dinner: yield return Eat(true); break;
            case Act.Cook: yield return Cook(); break;
            case Act.Cashier: yield return Cashier(); break;
            case Act.StarePatio: yield return StarePatio(); break;
            case Act.Glass: yield return Glass(); break;
            case Act.Sweep: yield return Sweep(); break;
            case Act.Knocker: yield return Knocker(); break;
            case Act.Pedestrian: yield return Pedestrian(); break;
            case Act.Phone: yield return Phone(); break;
            case Act.Chop: yield return Chop(); break;
            case Act.Ladle: yield return Ladle(); break;
            case Act.Drink: yield return Drink(); break;
            case Act.Noodles: yield return Noodles(); break;
        }
    }

    // ------------------------------------------------------------------ los actos

    // Paso 64: fumar se lee. El cigarrillo se ve (Cigarrillo.fbx en la mano), la brasa es chica y
    // apenas alumbra la cara cuando pita (antes era una luz naranja grande, como una baliza), y
    // despues de pitar larga humo por la boca.
    private IEnumerator Smoke()
    {
        while (true)
        {
            // el brazo baja, el cigarrillo a la altura de la cadera, mirando la calle o al jugador
            RightHand(Front(0.18f, 0.98f, 0.22f), 0.35f);
            bool watching = PlayerDistance < 7f && Rand(0f, 1f) < 0.6f;
            Look(watching ? PlayerEyes : Front(6f, 1.5f, Rand(-3f, 3f)), watching ? 1f : 0.45f);
            emberGoal = 0.004f;
            yield return Wait(Rand(4f, 7f));
            // pitada: la mano a la boca, la brasa se aviva
            RightHand(Mouth + transform.right * 0.02f, 1f);
            yield return Wait(0.7f);
            emberGoal = 0.035f;
            yield return Wait(1.1f);
            emberGoal = 0.006f;
            RightHand(Front(0.2f, 1.1f, 0.24f), 0.6f);
            yield return Wait(0.5f);
            // larga el humo, con la cabeza un poco arriba
            Look(Head + transform.forward * 2f + Vector3.up * 0.8f, 0.7f);
            if (puff != null) { puff.transform.position = Mouth + transform.forward * 0.05f; puff.Emit(10); }
            yield return Wait(1.4f);
        }
    }

    private float emberGoal = 0.004f;

    private Transform Bone(HumanBodyBones b) => anim != null ? anim.GetBoneTransform(b) : null;

    /// <summary>Los modelos de Blender tienen la punta hacia -X: esto la apunta hacia 'd'.</summary>
    private static Quaternion Tip(Vector3 d) => Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);

    private void LateUpdate()
    {
        // lo que tiene en la mano sigue a la mano (despues del IK)
        if (anim == null || prop == null) return;
        Transform right = Bone(HumanBodyBones.RightHand), left = Bone(HumanBodyBones.LeftHand);
        Vector3 fwd = transform.forward, up = Vector3.up;
        switch (act)
        {
            case Act.Smoke:
                if (right == null) break;
                prop.position = right.position + fwd * 0.05f + up * 0.01f;
                prop.rotation = Tip((fwd + transform.right * 0.3f).normalized);
                if (propLight != null)
                {
                    propLight.transform.position = prop.position + fwd * 0.07f;
                    propLight.intensity = Mathf.Lerp(propLight.intensity, emberGoal, 1f - Mathf.Exp(-5f * Time.deltaTime));
                }
                break;
            case Act.Chop:
                if (right == null) break;
                prop.position = right.position + fwd * 0.04f;
                prop.rotation = Tip((fwd - transform.right * 0.4f - up * 0.25f).normalized);
                break;
            case Act.Noodles:
                if (left == null) break;
                prop.position = left.position + fwd * 0.06f + up * 0.02f;   // el cuenco levantado
                prop.rotation = Quaternion.LookRotation(fwd, up);
                break;
            case Act.Drink:
                if (right == null) break;
                prop.position = right.position + fwd * 0.03f - up * 0.02f;  // el vasito
                prop.rotation = Quaternion.LookRotation(fwd, up);
                break;
            case Act.Phone:
                if (left == null) break;
                Vector3 between = right != null ? (left.position + right.position) / 2f : left.position;
                prop.position = between + fwd * 0.03f + up * 0.03f;
                Vector3 toFace = (Head - prop.position).normalized;
                prop.rotation = Quaternion.LookRotation(toFace, up); // la pantalla (+Z) mira la cara
                if (propLight != null) propLight.transform.position = prop.position + toFace * 0.12f;
                break;
        }
    }

    private IEnumerator Eat(bool dinner)
    {
        while (true)
        {
            if (dinner)
            {
                // si lo miran mucho, se queda quieto con la mano a mitad de camino y mira
                watched = PlayerLooksAtMe(30f) ? watched + Time.deltaTime : Mathf.Max(0f, watched - Time.deltaTime * 0.3f);
                if (watched > 2.5f)
                {
                    RightHand(Front(0.3f, 1.15f, 0.1f), 1f);
                    Look(PlayerEyes, 1f);
                    float still = 0f;
                    while (still < 6f)
                    {
                        still = PlayerLooksAtMe(30f) ? 0f : still + Time.deltaTime;
                        Look(PlayerEyes, 1f);
                        yield return null;
                    }
                    watched = 0f;
                }
            }
            Look(Front(1.2f, 0.7f), 0.5f);   // mira el plato
            yield return HandToMouth(Rand(0.3f, 1.2f));
            float wait = Rand(2f, 5f);
            for (float t = 0f; t < wait; t += Time.deltaTime)
            {
                if (dinner) watched = PlayerLooksAtMe(30f) ? watched + Time.deltaTime : watched;
                if (dinner && watched > 2.5f) break;
                yield return null;
            }
        }
    }

    private IEnumerator Cook()
    {
        float phase = 0f, speed = 3.2f, nextGlance = Time.time + Rand(6f, 14f);
        LeftHand(Front(0.5f, 1.02f, -0.25f), 0.8f);
        while (true)
        {
            bool glancing = Time.time > nextGlance;
            if (glancing && Time.time > nextGlance + 4f) { nextGlance = Time.time + Rand(8f, 18f); glancing = false; }
            speed = Mathf.Lerp(speed, glancing ? 0.8f : 3.2f, 1f - Mathf.Exp(-2f * Time.deltaTime));
            phase += speed * Time.deltaTime;
            // Paso 62: adentro de la olla (Olla.fbx en la barra), no en el aire
            RightHand(Front(0.5f + Mathf.Sin(phase) * 0.06f, 1.24f, 0.12f + Mathf.Cos(phase) * 0.06f), 0.9f);
            if (glancing) Look(PlayerDistance < 10f ? PlayerEyes : Front(3f, 1.6f, 0f) + transform.forward * 2f, 1f);
            else Look(Front(0.5f, 1.15f, 0.12f), 0.7f); // la olla
            yield return null;
        }
    }

    /// <summary>
    /// Paso 64: el de la pocha pica verdura en la tabla (cuchillo en la mano, golpes cortos), cada
    /// tanto revuelve la olla de al lado, y a veces se queda con el cuchillo en el aire mirando.
    /// </summary>
    private IEnumerator Chop()
    {
        while (true)
        {
            float chopFor = Rand(3f, 6f), t0 = Time.time;
            LeftHand(Front(0.45f, 1.04f, -0.12f), 1f);                 // sostiene lo que corta
            while (Time.time - t0 < chopFor)
            {
                float k = Mathf.Abs(Mathf.Sin((Time.time - t0) * 7f)); // golpe, golpe, golpe
                float slide = (Time.time - t0) / chopFor * 0.12f;      // avanza sobre la tabla
                RightHand(Front(0.47f, 1.04f + k * 0.09f, -0.02f + slide), 1f);
                Look(Front(0.45f, 1.0f, 0f), 0.8f);
                yield return null;
            }
            if (Rand(0f, 1f) < 0.35f && PlayerDistance < 9f)
            {
                RightHand(Front(0.45f, 1.25f, 0.05f), 1f);             // cuchillo en el aire
                for (float t = 0f; t < 3f; t += Time.deltaTime) { Look(PlayerEyes, 1f); yield return null; }
            }
            // revuelve la olla (a su derecha)
            LeftHand(Front(0.45f, 1.02f, -0.25f), 0.5f);
            float stir = Rand(2f, 3.5f);
            for (float t = 0f; t < stir; t += Time.deltaTime)
            {
                RightHand(Front(0.5f + Mathf.Sin(t * 3f) * 0.05f, 1.24f, 0.42f + Mathf.Cos(t * 3f) * 0.05f), 1f);
                Look(Front(0.5f, 1.1f, 0.42f), 0.7f);
                yield return null;
            }
        }
    }

    /// <summary>Paso 64: el de los fideos revuelve el caldo y sirve con el cucharon en el cuenco.</summary>
    private IEnumerator Ladle()
    {
        LeftHand(Front(0.5f, 1.02f, -0.3f), 0.7f);
        while (true)
        {
            float stir = Rand(3f, 5f);
            for (float t = 0f; t < stir; t += Time.deltaTime)
            {
                RightHand(Front(0.5f + Mathf.Sin(t * 2.6f) * 0.06f, 1.24f, 0.12f + Mathf.Cos(t * 2.6f) * 0.06f), 1f);
                Look(Front(0.5f, 1.1f, 0.12f), 0.7f);
                yield return null;
            }
            if (puff != null) puff.Emit(6); // vapor al levantar el cucharon
            // saca caldo y lo lleva al cuenco (a su izquierda), lo vuelca despacio
            RightHand(Front(0.5f, 1.34f, 0f), 1f);
            yield return Wait(0.5f);
            RightHand(Front(0.5f, 1.16f, -0.28f), 1f);
            Look(Front(0.5f, 1.0f, -0.28f), 0.8f);
            yield return Wait(1.2f);
            if (PlayerDistance < 8f && Rand(0f, 1f) < 0.4f) { Look(PlayerEyes, 1f); yield return Wait(2.5f); }
        }
    }

    private IEnumerator Cashier()
    {
        float nextRegister = Time.time + Rand(5f, 10f);
        while (true)
        {
            // Paso 64: las manos apoyadas en el mostrador (antes quedaban flotando)
            LeftHand(Front(0.62f, 1.02f, -0.22f), 0.8f);
            RightHand(Front(0.62f, 1.02f, 0.2f), 0.8f);
            if (player != null && player.position.z < -2f && PlayerDistance < 14f) Look(PlayerEyes, 1f);
            else Look(Front(3f, 1.4f), 0.4f);
            if (Time.time > nextRegister && points != null && points.Length > 0)
            {
                RightHand(points[0], 1f);
                Look(points[0], 0.7f);
                yield return Wait(1.6f);
                nextRegister = Time.time + Rand(6f, 14f);
            }
            yield return null;
        }
    }

    private IEnumerator StarePatio()
    {
        Vector3 patio = points != null && points.Length > 0 ? points[0] : Front(3f, -3f);
        bool turned = false;
        while (true)
        {
            float d = PlayerDistance;
            if (d < 4.5f) turned = true;
            else if (d > 7f) turned = false;
            if (turned) { TurnTowards(player.position, 60f); Look(PlayerEyes, 1f); }
            else { TurnToYaw(baseYaw, 40f); Look(patio, 0.8f); }
            yield return null;
        }
    }

    private IEnumerator Glass()
    {
        Vector3 glass = points[0]; // un punto en el vidrio (el de verdad), a la altura del piso
        while (true)
        {
            Look(PlayerEyes, PlayerDistance < 25f ? 1f : 0.3f);
            unwatched = PlayerLooksAtMe(40f) ? 0f : unwatched + Time.deltaTime;
            Vector3 d = glass - transform.position; d.y = 0f;
            // Paso 64: se acerca hasta quedar casi pegado (0.38 m); recien ahi apoya las palmas, a la
            // altura de la cara y con los codos doblados. Antes, desde mas lejos, estiraba los brazos
            // al frente como un zombi.
            if (unwatched > 4f && PlayerDistance < 30f && d.magnitude > 0.4f)
            {
                transform.position += d.normalized * Mathf.Min(0.15f, d.magnitude - 0.38f); // un pasito, sin que lo vean
                unwatched = 0f;
            }
            // brazos caidos; solo cuando el jugador esta cerca apoya UNA palma en el vidrio, a la
            // altura del hombro (las dos manos arriba se leian como "manos arriba")
            if (d.magnitude <= 0.42f && PlayerDistance < 3.5f)
                RightHand(glass + Vector3.up * 1.32f + transform.right * 0.22f, 1f);
            else RightHand(Front(0.2f, 0.9f, 0.2f), 0f);
            LeftHand(Front(0.2f, 0.9f, -0.2f), 0f);
            yield return null;
        }
    }

    // Paso 64: barrer de verdad. La escoba va inclinada con las cerdas en el piso adelante; las dos
    // manos agarran el palo (la derecha arriba, la izquierda mas abajo); barre de lado a lado,
    // avanza de a medio paso, y solo una vez por pasada para y mira al jugador.
    private IEnumerator Sweep()
    {
        int i = 0;
        float phase = 0f;
        while (true)
        {
            Vector3 target = points[i];
            i = (i + 1) % points.Length;
            bool staredThisPass = false;
            while (true)
            {
                Vector3 d = target - transform.position; d.y = 0f;
                if (d.magnitude < 0.1f) break;
                TurnTowards(target, 90f);
                float sweepFor = Rand(2.5f, 4f);
                for (float t = 0f; t < sweepFor; t += Time.deltaTime)
                {
                    phase += Time.deltaTime * 2.4f;
                    Broom(Mathf.Sin(phase));
                    Look(Front(1.0f, 0f, Mathf.Sin(phase) * 0.3f), 0.7f);
                    yield return null;
                }
                if (!staredThisPass && PlayerDistance < 4f)
                {
                    staredThisPass = true;
                    for (float t = 0f; t < 2.5f; t += Time.deltaTime) { BroomRest(); Look(PlayerEyes, 1f); yield return null; }
                }
                if (rig != null) rig.Walk(0.35f);
                for (float t = 0f; t < 1.3f && d.magnitude > 0.1f; t += Time.deltaTime)
                {
                    d = target - transform.position; d.y = 0f;
                    transform.position += d.normalized * Mathf.Min(0.35f * Time.deltaTime, d.magnitude);
                    phase += Time.deltaTime * 2.4f;
                    Broom(Mathf.Sin(phase) * 0.5f);
                    yield return null;
                }
                if (rig != null) rig.Stop();
            }
        }
    }

    /// <summary>La escoba barriendo: cerdas en el piso adelante (de lado a lado), el palo hacia las manos.</summary>
    private void Broom(float swing)
    {
        if (prop == null) return;
        Vector3 bristles = Front(0.65f, 0f, swing * 0.3f);
        Vector3 top = Front(0.12f, 1.22f, 0.16f + swing * 0.05f);
        Vector3 axis = (top - bristles).normalized;
        prop.position = bristles;
        prop.rotation = Quaternion.LookRotation(Vector3.Cross(transform.right, axis), axis); // el palo (+Y del modelo) hacia arriba
        RightHand(bristles + axis * 1.18f, 1f);
        LeftHand(bristles + axis * 0.78f, 1f);
    }

    /// <summary>La escoba parada al costado, en la mano derecha (cuando para y mira).</summary>
    private void BroomRest()
    {
        if (prop == null) return;
        Vector3 bristles = Front(0.25f, 0f, 0.32f);
        Vector3 axis = (Front(0.12f, 1.25f, 0.24f) - bristles).normalized;
        prop.position = bristles;
        prop.rotation = Quaternion.LookRotation(Vector3.Cross(transform.right, axis), axis);
        RightHand(bristles + axis * 1.12f, 1f);
        LeftHand(Front(0.2f, 0.9f, -0.2f), 0f);
    }

    private IEnumerator Knocker()
    {
        // points: 0 frente a la puerta, 1 la esquina, 2 frente a la pared del fondo, 3 la puerta (donde golpea)
        while (true)
        {
            yield return WalkTo(points[1]);
            yield return WalkTo(points[0]);
            yield return FaceYaw(Quaternion.LookRotation(points[3] - points[0]).eulerAngles.y);
            for (int round = 0; round < 2; round++)
            {
                for (int knock = 0; knock < 3; knock++)
                {
                    RightHand(points[3] - transform.forward * 0.12f, 1f);
                    yield return Wait(0.22f);
                    RightHand(points[3], 1f);
                    if (knock == 0 && sound != null) sound.Play();
                    yield return Wait(0.2f);
                }
                RightHand(points[3], 0f);
                Look(points[3] + Vector3.up * 0.2f, 0.6f);
                yield return Wait(Rand(5f, 8f));  // nadie abre
                if (PlayerDistance < 8f) { Look(PlayerEyes, 1f); yield return Wait(3f); }
            }
            yield return WalkTo(points[1]);
            yield return WalkTo(points[2]);
            yield return FaceYaw(-90f); // la pared del fondo
            Look(Front(1f, 1.6f), 0.6f);
            yield return Wait(Rand(8f, 12f));
        }
    }

    private IEnumerator Pedestrian()
    {
        // points: 0 maquina (y 1 su boton), 2 lavanderia, 3 donde mira el edificio, 4 lo que mira
        while (true)
        {
            yield return WalkTo(points[0]);
            yield return FaceYaw(180f);
            for (int k = 0; k < 2; k++)
            {
                RightHand(points[1], 1f);
                yield return Wait(0.7f);
                RightHand(points[1], 0f);
                yield return Wait(0.5f);
            }
            if (sound != null) sound.Play();
            Look(points[1] - Vector3.up * 0.8f, 0.8f);
            yield return Wait(2.5f);
            yield return WalkTo(points[2]);
            yield return FaceYaw(180f);
            Look(points[2] + new Vector3(0f, 1.3f, -2f), 0.8f);
            yield return Wait(Rand(5f, 8f));
            yield return WalkTo(points[3]);
            yield return FaceYaw(0f);
            float stand = Rand(8f, 12f);
            for (float t = 0f; t < stand; t += Time.deltaTime) { Look(points[4], 1f); yield return null; } // el cuarto piso
        }
    }

    /// <summary>
    /// Paso 64: el celular con las dos manos, a la altura del pecho; la pantalla le ilumina la cara
    /// desde abajo. Cada tanto levanta la vista y mira al jugador.
    /// </summary>
    private IEnumerator Phone()
    {
        while (true)
        {
            float down = Rand(8f, 16f);
            for (float t = 0f; t < down; t += Time.deltaTime)
            {
                LeftHand(Front(0.3f, 1.22f, -0.04f), 1f);
                RightHand(Front(0.3f, 1.22f + Mathf.Max(0f, Mathf.Sin(t * 5f)) * 0.02f, 0.05f), 1f); // toca la pantalla
                if (prop != null) Look(prop.position, 0.9f);
                yield return null;
            }
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                LeftHand(Front(0.28f, 1.15f, -0.04f), 1f);
                RightHand(Front(0.28f, 1.15f, 0.05f), 0.6f);
                Look(PlayerDistance < 15f ? PlayerEyes : Front(5f, 1.6f), 1f);
                yield return null;
            }
        }
    }

    /// <summary>
    /// Paso 64: el de la pocha toma soju en vasito: lo levanta, echa la cabeza atras y lo baja de
    /// golpe; entre trago y trago pica algo de la mesita con la mano.
    /// </summary>
    private IEnumerator Drink()
    {
        Vector3 table = points != null && points.Length > 0 ? points[0] : Front(0.55f, 0.5f);
        while (true)
        {
            LeftHand(table - transform.right * 0.15f + Vector3.up * 0.04f, 0.7f);
            RightHand(table + transform.right * 0.12f + Vector3.up * 0.06f, 0.9f);   // el vasito en la mesa
            Look(table, 0.7f);
            yield return Wait(Rand(2f, 4f));
            RightHand(Mouth, 1f);
            yield return Wait(0.6f);
            Look(Head + transform.forward + Vector3.up * 1.2f, 0.8f);                // cabeza atras
            yield return Wait(0.7f);
            RightHand(table + transform.right * 0.12f + Vector3.up * 0.06f, 1f);
            yield return Wait(0.6f);
            for (int k = 0; k < 2; k++)                                              // pica algo
            {
                RightHand(table + Vector3.up * 0.05f, 1f); yield return Wait(0.5f);
                RightHand(Mouth, 1f); yield return Wait(0.6f);
            }
            if (PlayerDistance < 6f && Rand(0f, 1f) < 0.3f) { Look(PlayerEyes, 1f); yield return Wait(2.5f); }
        }
    }

    /// <summary>
    /// Paso 64: el de los fideos levanta el cuenco con la izquierda hasta el pecho y sorbe con la
    /// derecha (tres o cuatro veces rapido); despues lo apoya en la mesa y descansa.
    /// </summary>
    private IEnumerator Noodles()
    {
        Vector3 table = points != null && points.Length > 0 ? points[0] : Front(0.55f, 0.5f);
        while (true)
        {
            LeftHand(Front(0.3f, 0.95f, -0.02f), 1f);                                 // cuenco arriba
            Look(Front(0.3f, 0.95f, 0f), 0.8f);
            int slurps = Mathf.RoundToInt(Rand(3f, 5f));
            for (int k = 0; k < slurps; k++)
            {
                RightHand(Front(0.3f, 1.0f, 0.03f), 1f); yield return Wait(0.35f);
                RightHand(Mouth + transform.forward * 0.03f, 1f); yield return Wait(0.45f);
            }
            LeftHand(table + Vector3.up * 0.06f, 1f);                                   // lo apoya
            RightHand(table + transform.right * 0.15f + Vector3.up * 0.05f, 0.8f);
            Look(table, 0.6f);
            yield return Wait(Rand(2f, 4f));
            if (PlayerDistance < 6f && Rand(0f, 1f) < 0.3f) { Look(PlayerEyes, 1f); yield return Wait(2.5f); }
        }
    }
}
