using UnityEngine;

/// <summary>
/// Paso 89: alguien chiquito, descalzo y mojado, que juega con vos a "un, dos, tres, cigarrillo 43".
/// Nunca se lo ve: solo quedan las pisadas.
///
/// - En cada lugar hay un recorrido de pisadas ya armado (apagado). Al llegar se ven las primeras (y se ven
///   desde el otro lado de la puerta, antes de cruzar: paso primero).
/// - Las siguientes aparecen de a una, corriendo, SOLO mientras no miras el punto donde van a caer. Si te das
///   vuelta, se frena. Despues de cada corrida espera a que la mires, para no irse del todo.
/// - No llevan a la salida: llevan a un rastro (unas manitos en un vidrio, una rayuela, un pececito).
/// - Con la remerita en la mano (YellowShirt), las pisadas caminan al lado tuyo.
///
/// Inspiracion: Daruma-san ga koronda / "un, dos, tres, cigarrillo 43", la nena de Dark Water (Hideo Nakata),
/// el abrigo rojo de Don't Look Now, que siempre dobla la esquina antes, e Ico (Fumito Ueda, 2001), por
/// llevar a alguien de la mano. Lo arma AtmosphereBuilder.BuildingShirt.cs.
/// </summary>
public class LittleSteps : MonoBehaviour
{
    [System.Serializable]
    public class Trail
    {
        public string place;             // en que lugar es
        public PortalDoor[] doors;       // por que puerta se llega...
        public Transform[] paths;        // ...y el recorrido que sale de ahi (los hijos, en orden, son las pisadas)
        public GameObject trace;         // lo que deja al final (puede no haber)
        public Transform look;           // a donde hay que mirar para encontrarlo
        public string line;              // lo que dice el personaje

        [System.NonSerialized] public Transform path;
        [System.NonSerialized] public int shown;
        [System.NonSerialized] public bool found;
    }

    public static LittleSteps Instance { get; private set; }

    [SerializeField] private Trail[] trails;
    [SerializeField] private Transform companion;             // las pisadas que caminan con vos (los hijos)
    [SerializeField] private Material[] darkFeet, brightFeet; // izquierda y derecha, para pisos claros y oscuros
    [SerializeField] private string[] darkFloors;             // los lugares de piso oscuro (ahi el agua brilla)
    [SerializeField] private AudioSource pat;
    [SerializeField] private AudioClip[] patClips;

    [Header("La corrida")]
    [SerializeField] private int atArrival = 4;               // las que ya estan cuando llegas
    [SerializeField] private float stepTime = 0.17f;          // corre: una pisada cada tanto
    [SerializeField] private float unseenFor = 0.45f;         // cuanto tiene que estar sin mirar antes de largar
    [SerializeField] private float hearing = 20f;             // mas lejos que esto te espera

    private Transform player;
    private Camera cam;
    private PortalDoor[] allDoors;
    private Trail current;
    private float unseen, stepClock, staring, waiting;
    private int burst;
    private bool ran, saidFirst, saidStops, saidMoves, saidGame;
    private int trailsStarted;

    // las que caminan con vos
    private bool walking;
    private Vector3 lastWalk;
    private int walkIndex;

    /// <summary>Cuantos rastros encontraste (el locker 14 del sentō cuenta como uno).</summary>
    public int Found { get; private set; }

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Trail[] all, Transform walkers, Material[] dark, Material[] bright, string[] darkPlaces, AudioSource source, AudioClip[] clips)
    {
        trails = all; companion = walkers; darkFeet = dark; brightFeet = bright; darkFloors = darkPlaces; pat = source; patClips = clips;
    }

    private void Awake()
    {
        Instance = this;
        foreach (Trail t in trails)
        {
            foreach (Transform p in t.paths) Show(p, 0);
            if (t.trace != null) t.trace.SetActive(false);
        }
        if (companion != null) Show(companion, 0);
    }

    private void Start()
    {
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        cam = Camera.main;
        allDoors = FindObjectsByType<PortalDoor>(FindObjectsSortMode.None);
        PortalNetwork.ArrivedAt += OnArrived;
    }

    private void OnDestroy()
    {
        PortalNetwork.ArrivedAt -= OnArrived;
        if (Instance == this) Instance = null;
    }

    /// <summary>Lo llama SentoZone cuando el locker 14 se cierra: ese rastro no tiene recorrido propio.</summary>
    public void Note() => Found++;

    private void Update()
    {
        if (player == null || cam == null) return;
        foreach (PortalDoor d in allDoors)                     // una puerta abierta: del otro lado ya paso
            if (d != null && d.Target != null) Prepare(Find(d.Target.Place), d.Target);
        if (current != null && !current.found) Run(current);
        if (walking) Walk();
    }

    // ------------------------------------------------------------------ el recorrido de cada lugar

    private Trail Find(string place)
    {
        foreach (Trail t in trails) if (t.place == place) return t;
        return null;
    }

    private static void Show(Transform path, int count)
    {
        for (int i = 0; i < path.childCount; i++) path.GetChild(i).gameObject.SetActive(i < count);
    }

    /// <summary>Elige el recorrido segun la puerta y deja las primeras pisadas. Si ya habia avanzado, no lo toca.</summary>
    private void Prepare(Trail t, PortalDoor door)
    {
        if (t == null || t.found || t.shown > atArrival) return;
        int which = Mathf.Max(0, System.Array.IndexOf(t.doors, door));
        Transform path = t.paths[Mathf.Min(which, t.paths.Length - 1)];
        if (t.path == path) return;
        if (t.path != null) Show(t.path, 0);
        t.path = path;
        t.shown = Mathf.Min(atArrival, path.childCount);
        Show(path, t.shown);
    }

    private void OnArrived(PortalDoor door)
    {
        lastWalk = player.position;
        current = null;
        if (door == null) return;
        SetFloor(door.Place);
        if (walking) return;                                   // ya no se esconde
        current = Find(door.Place);
        if (current == null || current.found) { current = null; return; }
        Prepare(current, door);
        trailsStarted++;
        burst = 0; unseen = 0f; waiting = 0f; staring = 0f; ran = false;
    }

    private void Run(Trail t)
    {
        Vector3 last = t.path.GetChild(Mathf.Max(0, t.shown - 1)).position;
        bool seesLast = CanSee(last) && Vector3.Distance(player.position, last) < 14f;
        Teach(seesLast, Vector3.Distance(player.position, last));

        if (t.shown >= t.path.childCount) { Finish(t); return; }

        // espera a que mires hasta donde llego (o se aburre a los 12 segundos) y arma otra corrida
        waiting += Time.deltaTime;
        if (burst <= 0 && (seesLast || waiting > 12f)) { burst = Mathf.Max(7, t.path.childCount / 4); waiting = 0f; }

        Vector3 next = t.path.GetChild(t.shown).position;
        bool hidden = !CanSee(next) && Vector3.Distance(player.position, next) < hearing;
        unseen = hidden ? unseen + Time.deltaTime : 0f;
        if (burst <= 0 || unseen < unseenFor) { stepClock = 0f; return; }

        stepClock -= Time.deltaTime;
        if (stepClock > 0f) return;
        stepClock = stepTime * Random.Range(0.85f, 1.2f);
        t.path.GetChild(t.shown).gameObject.SetActive(true);
        t.shown++;
        burst--;
        waiting = 0f;
        ran = true;
        Pat(next, 0.9f);
    }

    private void Finish(Trail t)
    {
        Vector3 at = t.look.position;
        if (t.trace != null && !t.trace.activeSelf)
        {
            if (CanSee(at) && Vector3.Distance(player.position, at) < 9f) return;   // que no aparezca delante tuyo
            t.trace.SetActive(true);
        }
        float angle = Vector3.Angle(cam.transform.forward, at - cam.transform.position);
        if (Vector3.Distance(cam.transform.position, at) > 3.6f || angle > 32f || !CanSee(at, 0.7f)) return;   // con margen: el puesto de la PC es una caja mas grande que la pantalla
        t.found = true;
        Found++;
        ThoughtText.Show(t.line, 4f);
    }

    /// <summary>Las reglas se aprenden mirando: que hay pisadas, que se cortan, que avanzan si no las ves.</summary>
    private void Teach(bool seesLast, float distance)
    {
        staring = seesLast && distance < 3.4f ? staring + Time.deltaTime : 0f;
        if (!seesLast) return;
        if (!saidFirst) { if (distance < 7f) { saidFirst = true; ThoughtText.Show("Pisadas mojadas. Chiquitas. De alguien descalzo.", 3.6f); } return; }
        if (ran && !saidMoves) { saidMoves = true; ThoughtText.Show("Cuando no miro, avanza.", 3.2f); }
        else if (ran && trailsStarted > 1 && !saidGame) { saidGame = true; ThoughtText.Show("Un, dos, tres, cigarrillo cuarenta y tres. Está jugando.", 3.8f); }
        else if (!ran && !saidStops && staring > 1.5f) { saidStops = true; ThoughtText.Show("Se cortan acá.", 2.6f); }
        ran = false;
    }

    /// <summary>El punto esta en pantalla y no hay nada en el medio (apenas arriba del piso).</summary>
    private bool CanSee(Vector3 point, float margin = 0.2f)
    {
        point += Vector3.up * 0.1f;
        Vector3 v = cam.WorldToViewportPoint(point);
        if (v.z <= 0f || v.x < -0.04f || v.x > 1.04f || v.y < -0.04f || v.y > 1.04f) return false;
        Vector3 from = cam.transform.position, dir = point - from;
        return !Physics.Raycast(from, dir.normalized, dir.magnitude - margin, ~0, QueryTriggerInteraction.Ignore);
    }

    private void Pat(Vector3 at, float volume)
    {
        if (pat == null || patClips.Length == 0) return;
        pat.transform.position = at;
        pat.pitch = Random.Range(0.94f, 1.12f);
        pat.PlayOneShot(patClips[Random.Range(0, patClips.Length)], volume);
    }

    // ------------------------------------------------------------------ al lado tuyo

    /// <summary>Desde que tenes la remerita: ya no se esconde, camina con vos.</summary>
    public void WalkWithYou()
    {
        walking = true;
        current = null;
        lastWalk = player.position;
    }

    public void StopWalking() => walking = false;

    private void SetFloor(string place)
    {
        if (companion == null) return;
        Material[] feet = System.Array.IndexOf(darkFloors, place) >= 0 ? brightFeet : darkFeet;
        for (int i = 0; i < companion.childCount; i++) companion.GetChild(i).GetComponent<Renderer>().sharedMaterial = feet[i % 2];
    }

    /// <summary>Un paso cada 36 cm, a tu izquierda; si de ese lado hay una pared, te sigue de atras.</summary>
    private void Walk()
    {
        Vector3 moved = player.position - lastWalk; moved.y = 0f;
        if (moved.magnitude < 0.36f) return;
        Vector3 dir = moved.normalized, left = Vector3.Cross(dir, Vector3.up);
        lastWalk = player.position;
        if (moved.magnitude > 2f) return;                      // cruzaste una puerta

        bool wall = Physics.Raycast(player.position, left, 0.85f, ~0, QueryTriggerInteraction.Ignore);
        Vector3 beside = player.position + (wall ? -dir * 0.7f : left * 0.6f - dir * 0.1f);
        beside += left * (walkIndex % 2 == 0 ? 0.05f : -0.05f);
        if (!Physics.Raycast(beside, Vector3.down, out RaycastHit hit, 2.2f, ~0, QueryTriggerInteraction.Ignore)) return;

        int n = companion.childCount;
        Transform foot = companion.GetChild(walkIndex % n);
        foot.SetPositionAndRotation(hit.point + Vector3.up * 0.006f, Quaternion.LookRotation(dir));
        foot.gameObject.SetActive(true);
        companion.GetChild((walkIndex + 2) % n).gameObject.SetActive(false);   // la mas vieja se seca (y queda libre para moverla)
        walkIndex++;
        Pat(hit.point, 0.4f);
    }
}
