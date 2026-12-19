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
    public enum Act { Smoke, Eat, Dinner, Cook, Cashier, StarePatio, Glass, Sweep, Knocker, Pedestrian, Phone }

    [SerializeField] private Act act;
    [Tooltip("Puntos del acto (ruta, puerta, vidrio, caja...). Que es cada uno depende del acto.")]
    [SerializeField] private Vector3[] points;
    [Tooltip("Lo que tiene en la mano o usa (escoba, celular, cigarrillo).")]
    [SerializeField] private Transform prop;
    [SerializeField] private Light propLight;
    [SerializeField] private AudioSource sound;
    [SerializeField] private float walkSpeed = 0.9f;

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
        }
    }

    // ------------------------------------------------------------------ los actos

    private IEnumerator Smoke()
    {
        while (true)
        {
            if (PlayerDistance < 6f)
            {
                // deja de fumar y mira; la brasa queda apenas prendida
                RightHand(Front(0.2f, 1.0f, 0.18f), 0.4f);
                Look(PlayerEyes, 1f);
                SetEmber(0.4f);
                yield return null;
                continue;
            }
            Look(Front(6f, 1.5f, Rand(-3f, 3f)), 0.5f);
            yield return Wait(Rand(3f, 6f));
            RightHand(Mouth, 1f);
            yield return Wait(0.8f);
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { SetEmber(1.6f); RightHand(Mouth, 1f); yield return null; }
            SetEmber(0.4f);
            RightHand(Front(0.2f, 0.95f, 0.25f), 0.25f);
        }
    }

    private void SetEmber(float intensity)
    {
        if (propLight != null) propLight.intensity = Mathf.Lerp(propLight.intensity, intensity, 1f - Mathf.Exp(-6f * Time.deltaTime));
        if (prop != null && anim != null)
        {
            Transform hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand != null) prop.position = hand.position + transform.forward * 0.06f;
        }
    }

    private void LateUpdate()
    {
        // lo que tiene en la mano sigue a la mano (despues del IK)
        if (anim == null || prop == null) return;
        if (act == Act.Smoke)
        {
            Transform hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand != null) prop.position = hand.position + transform.forward * 0.06f;
        }
        else if (act == Act.Phone)
        {
            Transform hand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            if (hand != null)
            {
                prop.position = hand.position + transform.forward * 0.04f + Vector3.up * 0.03f;
                prop.rotation = Quaternion.LookRotation(-transform.forward + Vector3.up * 0.8f, Vector3.up);
            }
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

    private IEnumerator Cashier()
    {
        float nextRegister = Time.time + Rand(5f, 10f);
        while (true)
        {
            if (player != null && player.position.z < -2f && PlayerDistance < 14f) Look(PlayerEyes, 1f);
            else Look(Front(3f, 1.4f), 0.4f);
            if (Time.time > nextRegister && points != null && points.Length > 0)
            {
                RightHand(points[0], 1f);
                yield return Wait(1.6f);
                RightHand(points[0], 0f);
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
            // Paso 62: se para a 0.55 m del vidrio, asi los brazos llegan estirados (antes quedaban
            // doblados contra el pecho y parecia un mimo)
            if (unwatched > 4f && PlayerDistance < 30f && d.magnitude > 0.57f)
            {
                transform.position += d.normalized * Mathf.Min(0.15f, d.magnitude - 0.55f); // un pasito, sin que lo vean
                unwatched = 0f;
            }
            if (d.magnitude <= 0.6f)
            {
                RightHand(glass + Vector3.up * 1.35f + transform.right * 0.22f, 1f);
                LeftHand(glass + Vector3.up * 1.3f - transform.right * 0.22f, 1f);
            }
            yield return null;
        }
    }

    private IEnumerator Sweep()
    {
        int i = 0;
        float phase = 0f;
        while (true)
        {
            Vector3 target = points[i];
            i = (i + 1) % points.Length;
            // camina barriendo hasta el proximo punto, de a medio metro
            while (true)
            {
                Vector3 d = target - transform.position; d.y = 0f;
                if (d.magnitude < 0.1f) break;
                TurnTowards(target, 90f);
                // barre en el lugar un rato
                bool stare = PlayerDistance < 5f;
                float sweepFor = stare ? 0f : Rand(2.5f, 4.5f);
                for (float t = 0f; t < sweepFor; t += Time.deltaTime)
                {
                    phase += Time.deltaTime * 2.6f;
                    Broom(Mathf.Sin(phase));
                    Look(Front(1.2f, 0f), 0.6f);
                    if (PlayerDistance < 5f) break;
                    yield return null;
                }
                if (PlayerDistance < 5f)
                {
                    // deja de barrer y mira, apoyado en la escoba
                    for (float t = 0f; t < 3.5f || PlayerDistance < 3.5f; t += Time.deltaTime)
                    {
                        Broom(0f);
                        Look(PlayerEyes, 1f);
                        yield return null;
                    }
                }
                // medio paso adelante
                if (rig != null) rig.Walk(0.35f);
                for (float t = 0f; t < 1.3f && d.magnitude > 0.1f; t += Time.deltaTime)
                {
                    d = target - transform.position; d.y = 0f;
                    transform.position += d.normalized * Mathf.Min(0.35f * Time.deltaTime, d.magnitude);
                    Broom(0f);
                    yield return null;
                }
                if (rig != null) rig.Stop();
            }
        }
    }

    /// <summary>La escoba va de un lado al otro adelante (swing de -1 a 1) y las manos la siguen.</summary>
    private void Broom(float swing)
    {
        if (prop == null) return;
        prop.position = Front(0.55f, 0f, swing * 0.22f);
        prop.rotation = Quaternion.LookRotation(transform.forward, Vector3.up) * Quaternion.Euler(-28f, 0f, swing * 12f);
        RightHand(prop.position + prop.up * 1.05f, 1f);
        LeftHand(prop.position + prop.up * 0.72f, 1f);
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

    private IEnumerator Phone()
    {
        while (true)
        {
            float down = Rand(8f, 16f);
            for (float t = 0f; t < down; t += Time.deltaTime)
            {
                LeftHand(Front(0.28f, 1.15f, -0.05f), 1f);
                if (prop != null) Look(prop.position, 1f);
                yield return null;
            }
            float up = 4f;
            for (float t = 0f; t < up; t += Time.deltaTime)
            {
                LeftHand(Front(0.28f, 1.15f, -0.05f), 1f);
                Look(PlayerDistance < 15f ? PlayerEyes : Front(5f, 1.6f), 1f);
                yield return null;
            }
        }
    }
}
