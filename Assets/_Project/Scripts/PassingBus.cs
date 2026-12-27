using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 73: el colectivo que pasa y no frena.
///
/// Mientras estes en la lavanderia o en la calle nevada, cada tanto pasa un colectivo de punta a
/// punta de la calle: las ventanas prendidas, nadie adentro (ni el chofer). Frente a la parada
/// afloja (se oye el freno de aire) y sigue. Es el colectivo de Mi vecino Totoro al reves: el de
/// los sueños pasa de largo.
///
/// - La primera pasada es 'firstDelay' segundos despues de que entras a la zona; despues, cada
///   'minWait' a 'maxWait' segundos (el reloj solo corre mientras estas en la zona).
/// - Si estas cerca de la parada cuando pasa, el personaje lo dice ("No paró.").
/// - Si te paras en la calle, te atraviesa: no hay golpe, no hay nada.
///
/// Paso 75: el final alternativo. Si esperas en la parada 4 minutos seguidos (el 44 a los 4
/// minutos: 4-44, como el reloj de la lavanderia), el colectivo para y abre las puertas. Con E
/// junto a la puerta de adelante te subis: te sentas del lado de la ventana, las puertas se
/// cierran y arranca; la lavanderia se queda atras. Fundido, tarjeta "FINAL ALTERNATIVO · El 44"
/// y vuelta al inicio. Si no subis en 'boardTime' segundos, cierra y se va (y hay que esperar de
/// nuevo). Es el tren de Night on the Galactic Railroad (Kenji Miyazawa): un viaje sin vuelta.
///
/// Paso 77: el otro lado del 44. El viaje ya no termina en la tarjeta: fundido a negro y el
/// colectivo entra a una terminal de omnibus comun y vacia (BusTerminal). Para en la darsena 4,
/// abre las puertas, te bajas, cierra y se apaga de a poco, como si terminara su recorrido. Ademas,
/// el reloj de la lavanderia (LaundryClock) anda solo mientras esperas: WaitedSeconds.
///
/// Lo arma AtmosphereBuilder.BuildingLaundry.cs.
/// </summary>
public class PassingBus : MonoBehaviour
{
    [SerializeField] private Transform bus;              // el modelo (con las luces adentro)
    [SerializeField] private AudioSource engine;         // el motor, en loop, va con el colectivo
    [SerializeField] private AudioSource brake;          // el "pfffs" frente a la parada (y de las puertas)
    [SerializeField] private Vector3 from, to;           // de donde sale y a donde llega (mundo)
    [SerializeField] private Vector3 stop;               // la parada (mundo)
    [SerializeField] private Bounds zone;                // donde tiene que estar el jugador
    [SerializeField] private Bounds inside;              // la lavanderia (para el pensamiento de adentro)
    [SerializeField] private float speed = 11f;          // m/s (unos 40 km/h)
    [SerializeField] private float slowSpeed = 4f;       // frente a la parada
    [SerializeField] private float slowRange = 12f;      // desde cuantos metros antes afloja
    [SerializeField] private float firstDelay = 10f;
    [SerializeField] private float minWait = 40f, maxWait = 90f;
    [SerializeField] private float nearStop = 7f;        // a cuantos metros de la parada "lo viste"

    [Header("Paso 75: el final alternativo")]
    [SerializeField] private Bounds waitZone;            // la parada: ahi hay que esperar
    [SerializeField] private float waitNeeded = 240f;    // 4 minutos seguidos
    [SerializeField] private Vector3 stopAt;             // donde queda el centro del colectivo cuando para
    [SerializeField] private Transform doorFront, doorBack; // las hojas (pivote en la bisagra)
    [SerializeField] private Transform seatView;         // donde queda la cabeza sentado (hijo del colectivo)
    [SerializeField] private float boardTime = 40f;      // cuanto espera con las puertas abiertas
    [SerializeField] private float boardReach = 2.2f;

    [Header("Paso 77: la terminal")]
    [SerializeField] private BusTerminal terminal;       // si no hay, el viaje termina en la tarjeta (Paso 75)
    [SerializeField] private Vector3 terminalFrom;       // por donde entra a la terminal
    [SerializeField] private Vector3 terminalStopAt;     // donde para (centro del colectivo)
    [SerializeField] private Vector3 terminalExit;       // donde quedas parado al bajar (el piso del anden)
    [SerializeField] private Vector3 terminalExitLook;   // hacia donde miras al bajar

    private static readonly string[] AtStop = { "No paró.", "Tampoco.", "Iba vacío. Ni chofer tenía.", "El 44. Siempre pasa el 44." };
    private Transform player;
    private FirstPersonController fpc;
    private float timer = -1f;                           // -1: todavia no entraste a la zona
    private bool running;
    private int stopLines;
    private bool saidInside, saidThrough;
    private float waited;                                // Paso 75: segundos seguidos en la parada
    private bool special, boarding, hinted3;
    private Quaternion frontClosed, backClosed;
    private float doorSign = 1f;
    private bool hintedClock;

    /// <summary>Paso 77: cuantos segundos seguidos llevas esperando en la parada (lo lee el reloj).</summary>
    public float WaitedSeconds => waited;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform busModel, AudioSource engineSound, AudioSource brakeSound, Vector3 start, Vector3 end, Vector3 stopPoint, Bounds playerZone, Bounds room)
    {
        bus = busModel; engine = engineSound; brake = brakeSound;
        from = start; to = end; stop = stopPoint; zone = playerZone; inside = room;
    }

    /// <summary>Paso 77: lo usa la herramienta de editor.</summary>
    public void SetupTerminal(BusTerminal busTerminal, Vector3 from, Vector3 stopAt, Vector3 exit, Vector3 exitLook)
    {
        terminal = busTerminal; terminalFrom = from; terminalStopAt = stopAt; terminalExit = exit; terminalExitLook = exitLook;
    }

    /// <summary>Paso 75: lo usa la herramienta de editor.</summary>
    public void SetupEnding(Bounds stopZone, Vector3 busStopsAt, Transform front, Transform back, Transform seat)
    {
        waitZone = stopZone; stopAt = busStopsAt; doorFront = front; doorBack = back; seatView = seat;
    }

    private void Start()
    {
        fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        if (doorFront != null) frontClosed = doorFront.localRotation;
        if (doorBack != null) backClosed = doorBack.localRotation;
        doorSign = InwardSign(doorFront);
        if (bus != null) bus.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (player == null || special) return;
        if (GameFlow.Instance != null && GameFlow.Instance.Current != GameFlow.State.Playing) return;

        // Paso 75: la espera en la parada (se corta si te vas)
        if (waitZone.Contains(player.position)) waited += Time.deltaTime; else waited = 0f;
        if (!hintedClock && waited > 75f)                // Paso 77: el reloj de enfrente anda
        {
            hintedClock = true;
            ThoughtText.Show("¿El reloj de la lavandería se movió?", 3.4f);
        }
        if (!hinted3 && waited > 180f)
        {
            hinted3 = true;
            ThoughtText.Show("Tres minutos. Si me quedo, capaz que para.", 3.8f);
        }
        if (waited >= waitNeeded && !running)
        {
            StartCoroutine(Arrive());
            return;
        }

        if (running || !zone.Contains(player.position)) return;
        if (timer < 0f) timer = firstDelay;              // la primera vez que entras
        timer -= Time.deltaTime;
        bool soon = waited > waitNeeded - 25f;            // que no pase uno comun justo antes del que para
        if (timer <= 0f && !soon) StartCoroutine(Pass());
    }

    /// <summary>Para probar desde el editor (o para que otro script lo llame).</summary>
    public void PassNow()
    {
        if (!running) StartCoroutine(Pass());
    }

    /// <summary>Paso 75: para probar el final alternativo sin esperar 4 minutos.</summary>
    public void ArriveNow()
    {
        if (!running && !special) StartCoroutine(Arrive());
    }

    // ------------------------------------------------------------------ la pasada comun

    private IEnumerator Pass()
    {
        running = true;
        Vector3 dir = (to - from).normalized;
        float length = Vector3.Distance(from, to);
        float stopD = Vector3.Dot(stop - from, dir);      // en que metro del recorrido esta la parada
        float d = 0f;
        bool braked = false, passedStop = false;
        ShowBus(dir);

        while (d < length)
        {
            // la velocidad: afloja al acercarse a la parada y vuelve a acelerar despues
            float toStop = stopD - d;
            float v = speed;
            if (toStop < slowRange && toStop > -slowRange * 0.5f)
                v = Mathf.Lerp(slowSpeed, speed, Mathf.Abs(toStop) / (toStop > 0f ? slowRange : slowRange * 0.5f));
            if (!braked && toStop < slowRange * 0.8f)
            {
                braked = true;
                if (brake != null) brake.Play();
            }
            d += v * Time.deltaTime;
            MoveTo(d, dir, v);

            if (!passedStop && d >= stopD)
            {
                passedStop = true;
                SayAtStop();
            }
            CheckThrough(bus.position, dir);
            yield return null;
        }
        HideBus();
    }

    // ------------------------------------------------------------------ Paso 75: el que para

    private IEnumerator Arrive()
    {
        special = true;
        running = true;
        Vector3 dir = (to - from).normalized;
        float stopD = Vector3.Dot(stopAt - from, dir);
        float d = 0f;
        bool braked = false;
        ShowBus(dir);

        // 1. llega y frena de verdad, despacio, hasta quedar con la puerta frente a la parada
        while (d < stopD)
        {
            float left = stopD - d;
            float v = left > 25f ? speed : Mathf.Max(0.8f, speed * Mathf.Sqrt(left / 25f));
            if (!braked && left < 20f)
            {
                braked = true;
                if (brake != null) brake.Play();
            }
            d = Mathf.Min(stopD, d + v * Time.deltaTime);
            MoveTo(d, dir, v);
            CheckThrough(bus.position, dir);
            yield return null;
        }
        if (engine != null) engine.pitch = 0.5f;          // en punto muerto
        yield return new WaitForSeconds(0.8f);
        if (Near(stop, nearStop)) ThoughtText.ShowNow("Paró.", 2.6f);

        // 2. abre las puertas
        yield return new WaitForSeconds(1.2f);
        if (brake != null) brake.Play();
        yield return Doors(true);
        Vector3 doorPoint = DoorCenter(doorFront);
        if (Near(stop, nearStop + 3f)) ThoughtText.Show("Abrió las puertas. Adentro no hay nadie.", 3.6f);

        // 3. espera que subas
        float t = 0f;
        while (t < boardTime && !boarding)
        {
            t += Time.deltaTime;
            bool playing = GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing;
            if (playing && Near(doorPoint, boardReach) && UsePressed())
            {
                boarding = true;
                yield return Board(dir, d);
                yield break;
            }
            yield return null;
        }

        // 4. no subiste: cierra y se va
        if (brake != null) brake.Play();
        yield return Doors(false);
        if (Near(stop, nearStop + 3f)) ThoughtText.Show("Se fue.", 2.6f);
        float length = Vector3.Distance(from, to);
        float v2 = 0f;
        while (d < length)
        {
            v2 = Mathf.Min(speed, v2 + 2.5f * Time.deltaTime);
            d += v2 * Time.deltaTime;
            MoveTo(d, dir, v2);
            yield return null;
        }
        HideBus();
        waited = 0f;
        hinted3 = false;
        special = false;
    }

    /// <summary>Paso 75: subirse. La camara va al asiento, se cierran las puertas y arranca.</summary>
    private IEnumerator Board(Vector3 dir, float d)
    {
        if (fpc != null) fpc.enabled = false;
        var body = player.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        Transform cam = Camera.main.transform;
        Vector3 camLocalPos = cam.localPosition;                     // Paso 77: para devolverla al bajar
        Quaternion camLocalRot = cam.localRotation;
        float camOffset = cam.position.y - player.position.y;

        // 1. sube y se sienta (pasa por la puerta de adelante)
        Vector3 p0 = cam.position;
        Quaternion r0 = cam.rotation;
        Vector3 mid = DoorCenter(doorFront) + Vector3.up * 0.5f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3f)
        {
            float k = t * t * (3f - 2f * t);
            Vector3 a = Vector3.Lerp(p0, mid, k), b = Vector3.Lerp(mid, seatView.position, k);
            cam.position = Vector3.Lerp(a, b, k);
            cam.rotation = Quaternion.Slerp(r0, seatView.rotation, k);
            yield return null;
        }
        cam.SetPositionAndRotation(seatView.position, seatView.rotation);

        // 2. cierra las puertas y arranca
        yield return new WaitForSeconds(0.8f);
        if (brake != null) brake.Play();
        yield return Doors(false);
        yield return new WaitForSeconds(0.6f);
        ThoughtText.Show("No hay nadie. Ni el chofer.", 3.4f);

        float v = 0f, e = 0f;
        bool ended = false, texted = false;
        int line = 0;
        string[] lines = { "La lavandería se queda atrás.", "¿A dónde va el 44?" };
        float length = Vector3.Distance(from, to);
        GameUI ui = FindAnyObjectByType<GameUI>();
        while (true)
        {
            e += Time.deltaTime;
            v = Mathf.Min(9f, v + 1.6f * Time.deltaTime);
            if (d < length) d += v * Time.deltaTime;
            MoveTo(d, dir, v);
            // la cabeza va con el colectivo, con el traqueteo
            cam.SetPositionAndRotation(seatView.position + Vector3.up * Mathf.Sin(e * 9f) * 0.004f * v / 9f, seatView.rotation);
            if (line < lines.Length && e > 3f + line * 4.5f)
            {
                ThoughtText.Show(lines[line], 3.6f);
                line++;
            }
            if (!texted && e > 5.5f)
            {
                texted = true;
                MamaChat.AddMine("Me subí a un colectivo. El 44. No sé a dónde va.", BuildingDirector.Clock());
            }
            if (terminal != null && ui != null && e > 10f) break;        // Paso 77: sigue en la terminal
            if (!ended && e > 11f && GameFlow.Instance != null)
            {
                ended = true;
                GameFlow.Instance.EndChapterToTitle("FINAL ALTERNATIVO", "El 44");
            }
            yield return null;
        }

        // ---- Paso 77: fundido a negro sin dejar de andar, y aparece entrando a la terminal
        StartCoroutine(ui.FadeScreen(1f, 2.2f));
        for (float t = 0f; t < 3.4f; t += Time.deltaTime)
        {
            d += v * Time.deltaTime;
            MoveTo(d, dir, v);
            cam.SetPositionAndRotation(seatView.position, seatView.rotation);
            yield return null;
        }
        yield return TerminalArrival(ui, cam, camLocalPos, camLocalRot, camOffset);
    }

    /// <summary>
    /// Paso 77: la llegada a la terminal. Entra, para en la darsena 4, abre, te bajas al anden,
    /// cierra y se apaga de a poco. Despues la terminal es tuya (BusTerminal).
    /// </summary>
    private IEnumerator TerminalArrival(GameUI ui, Transform cam, Vector3 camLocalPos, Quaternion camLocalRot, float camOffset)
    {
        from = terminalFrom;
        to = terminalStopAt;
        Vector3 dir = (terminalStopAt - terminalFrom).normalized;
        float stopD = Vector3.Distance(terminalFrom, terminalStopAt);
        float d = 0f, v = 7f;
        bool braked = false;
        bus.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 90f, 0f);
        MoveTo(d, dir, v);
        cam.SetPositionAndRotation(seatView.position, seatView.rotation);
        if (terminal != null) terminal.BusComing();
        StartCoroutine(ui.FadeScreen(0f, 2.5f));
        while (d < stopD)
        {
            float left = stopD - d;
            v = left > 18f ? 7f : Mathf.Max(0.6f, 7f * Mathf.Sqrt(left / 18f));
            if (!braked && left < 14f)
            {
                braked = true;
                if (brake != null) brake.Play();
            }
            d = Mathf.Min(stopD, d + v * Time.deltaTime);
            MoveTo(d, dir, v);
            cam.SetPositionAndRotation(seatView.position, seatView.rotation);
            yield return null;
        }
        if (engine != null) engine.pitch = 0.5f;
        yield return new WaitForSeconds(1f);
        if (brake != null) brake.Play();
        yield return Doors(true);
        ThoughtText.Show("Llegamos. No sé a dónde.", 3f);
        yield return new WaitForSeconds(1.6f);

        // ---- bajar: del asiento a la puerta y al anden
        Quaternion look = Quaternion.LookRotation(new Vector3(terminalExitLook.x - terminalExit.x, 0f, terminalExitLook.z - terminalExit.z));
        Vector3 exitEye = terminalExit + Vector3.up * (1.05f + camOffset);
        Vector3 p0 = cam.position, mid = DoorCenter(doorFront) + Vector3.up * 0.4f;
        Quaternion r0 = cam.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3f)
        {
            float k = t * t * (3f - 2f * t);
            Vector3 a = Vector3.Lerp(p0, mid, k), b = Vector3.Lerp(mid, exitEye, k);
            cam.position = Vector3.Lerp(a, b, k);
            cam.rotation = Quaternion.Slerp(r0, look, k);
            yield return null;
        }
        // devolverle el cuerpo al jugador
        player.SetPositionAndRotation(terminalExit + Vector3.up * 1.05f, look);
        cam.localPosition = camLocalPos;
        cam.localRotation = camLocalRot;
        var body = player.GetComponent<CharacterController>();
        if (body != null) body.enabled = true;
        Physics.SyncTransforms();
        if (fpc != null) { fpc.SetPitch(0f); fpc.enabled = true; }
        if (terminal != null) terminal.PlayerArrived();

        // ---- el 44 cierra y se apaga: termino su recorrido
        yield return new WaitForSeconds(4f);
        if (brake != null) brake.Play();
        yield return Doors(false);
        yield return new WaitForSeconds(1.5f);
        yield return TurnOff();
    }

    /// <summary>Paso 77: se apaga de a poco: las luces de adentro, el cartel, los faros, el motor.</summary>
    private IEnumerator TurnOff()
    {
        Material dark = new Material(Shader.Find("Callejones/PS1 Lit"));
        dark.SetColor("_BaseColor", new Color(0.16f, 0.17f, 0.16f));
        string[][] steps = { new[] { "LuzTecho" }, new[] { "LuzCartel", "CartelLinea", "CartelCostado" }, new[] { "LuzFaro", "LuzGuino", "LuzRoja" } };
        string[][] lights = { new[] { "LuzAdentro" }, new string[0], new[] { "Faro" } };
        for (int i = 0; i < steps.Length; i++)
        {
            foreach (Renderer r in bus.GetComponentsInChildren<Renderer>())
            {
                if (System.Array.IndexOf(steps[i], r.name) >= 0) { r.enabled = false; continue; }
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                    foreach (string key in steps[i])
                        if (mats[m] != null && mats[m].name.Contains(key)) { mats[m] = dark; changed = true; }
                if (changed) r.sharedMaterials = mats;
            }
            foreach (Light l in bus.GetComponentsInChildren<Light>())
                if (System.Array.IndexOf(lights[i], l.name) >= 0) l.enabled = false;
            if (i == 0 && engine != null) StartCoroutine(EngineOff());
            yield return new WaitForSeconds(i == 0 ? 1.4f : 1.1f);
        }
    }

    private IEnumerator EngineOff()
    {
        float p0 = engine.pitch, v0 = engine.volume;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2f)
        {
            engine.pitch = Mathf.Lerp(p0, 0.25f, t);
            engine.volume = Mathf.Lerp(v0, 0f, t);
            yield return null;
        }
        engine.Stop();
    }

    // ------------------------------------------------------------------ ayudas

    private void ShowBus(Vector3 dir)
    {
        bus.gameObject.SetActive(true);
        bus.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 90f, 0f); // el modelo mira a -X
        if (engine != null) engine.Play();
    }

    private void HideBus()
    {
        if (engine != null) engine.Stop();
        bus.gameObject.SetActive(false);
        timer = Random.Range(minWait, maxWait);
        running = false;
    }

    /// <summary>Lo pone en el metro 'd' del recorrido, con un poco de vaiven (la suspension en la nieve).</summary>
    private void MoveTo(float d, Vector3 dir, float v)
    {
        Vector3 pos = from + dir * d;
        pos.y += Mathf.Sin(d * 0.9f) * 0.02f;
        bus.position = pos;
        if (engine != null) engine.pitch = 0.55f + 0.55f * v / speed;
    }

    private IEnumerator Doors(bool open)
    {
        if (doorFront == null || doorBack == null) yield break;
        Quaternion f0 = doorFront.localRotation, b0 = doorBack.localRotation;
        Quaternion f1 = open ? frontClosed * Quaternion.Euler(0f, 82f * doorSign, 0f) : frontClosed;
        Quaternion b1 = open ? backClosed * Quaternion.Euler(0f, 82f * doorSign, 0f) : backClosed;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
        {
            float k = t * t * (3f - 2f * t);
            doorFront.localRotation = Quaternion.Slerp(f0, f1, k);
            doorBack.localRotation = Quaternion.Slerp(b0, b1, k);
            yield return null;
        }
        doorFront.localRotation = f1;
        doorBack.localRotation = b1;
    }

    /// <summary>Para que lado gira la hoja hacia adentro del colectivo (se prueba girandola).</summary>
    private float InwardSign(Transform door)
    {
        if (door == null || bus == null) return 1f;
        Quaternion r0 = door.localRotation;
        float closed = Mathf.Abs(bus.InverseTransformPoint(DoorCenter(door)).z);
        door.localRotation = r0 * Quaternion.Euler(0f, 82f, 0f);
        float plus = Mathf.Abs(bus.InverseTransformPoint(DoorCenter(door)).z);
        door.localRotation = r0;
        return plus < closed ? 1f : -1f;
    }

    private static Vector3 DoorCenter(Transform door)
    {
        if (door == null) return Vector3.zero;
        Renderer r = door.GetComponent<Renderer>();
        return r != null ? r.bounds.center : door.position;
    }

    private bool Near(Vector3 point, float radius)
    {
        if (player == null) return false;
        Vector3 p = player.position; p.y = point.y;
        return Vector3.Distance(p, point) < radius;
    }

    private void SayAtStop()
    {
        if (player == null) return;
        if (Near(stop, nearStop))
        {
            ThoughtText.Show(AtStop[Mathf.Min(stopLines, AtStop.Length - 1)], 3.4f);
            stopLines++;
        }
        else if (!saidInside && inside.Contains(player.position))
        {
            saidInside = true;
            ThoughtText.Show("Pasó un colectivo. Vacío, con todas las luces prendidas.", 3.8f);
        }
    }

    /// <summary>Si estas parado en la calle, el colectivo te atraviesa.</summary>
    private void CheckThrough(Vector3 pos, Vector3 dir)
    {
        if (saidThrough || player == null) return;
        Vector3 local = Quaternion.Inverse(Quaternion.LookRotation(dir)) * (player.position - pos);
        if (Mathf.Abs(local.z) < 5f && Mathf.Abs(local.x) < 1.3f)
        {
            saidThrough = true;
            ThoughtText.ShowNow("Me pasó por encima. No sentí nada.", 3.6f);
        }
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif
}
