using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 51: la bailarina con mascara de gato, en el escenario, mientras dura el show (FairShow).
///
/// - Aparece cuando arranca el show y se va cuando termina, siempre sin que el jugador la vea
///   aparecer o desaparecer (como la gente que se va de los puestos en FairShow).
/// - Baila un bon odori lento, de ocho tiempos, hecho a mano sobre los huesos (no hay animacion de
///   baile en Gente.fbx): mira la luna con la mano derecha, con la izquierda, empuja, descansa y
///   aplaude dos veces. Cada pose dice hacia donde apunta el brazo y el antebrazo, en el espacio del
///   cuerpo (x derecha, y arriba, z adelante); el script gira cada hueso para que apunte ahi.
/// - Si el jugador estuvo mirando el show (a menos de watchNear metros, con ella en pantalla, al menos
///   watchNeeded segundos: Paso 52) y se va (mas de leaveAt),
///   deja de bailar, se da vuelta y lo mira. La primera vez dice la palabra (WordTrail.SayFrom).
///   Cuando el jugador ya esta lejos (o no la ve), vuelve a bailar.
///
/// Lo arma Callejones > Feria de dia (capitulo 1) (AtmosphereBuilder.Dancer.cs).
/// </summary>
[DefaultExecutionOrder(100)] // despues de PersonRig, para que lo nuestro quede encima
public class FairDancer : MonoBehaviour
{
    [Header("Cuerpo (lo llena la herramienta de editor)")]
    [SerializeField] private GameObject model;
    [SerializeField] private Transform hips, chest, head;
    [SerializeField] private Transform armR, foreR, handR, armL, foreL, handL;

    [Header("Baile")]
    [Tooltip("Segundos por tiempo. Son ocho tiempos por vuelta.")]
    [SerializeField] private float beat = 1.1f;
    [Tooltip("Cuanto sube y baja la cadera en cada tiempo (metros).")]
    [SerializeField] private float bob = 0.03f;
    [Tooltip("Cuanto gira la cadera de un lado a otro (grados).")]
    [SerializeField] private float sway = 9f;

    [Header("Mirar al que se va")]
    [Tooltip("A esta distancia (metros) cuenta que el jugador esta mirando el show.")]
    [SerializeField] private float watchNear = 9f;
    [Tooltip("Cuantos segundos tiene que estar cerca y mirandola para que cuente que miro el show.")]
    [SerializeField] private float watchNeeded = 6f;
    [Tooltip("Si el jugador estuvo mirando y se aleja mas que esto, ella deja de bailar y lo mira.")]
    [SerializeField] private float leaveAt = 10.5f;
    [Tooltip("Mas lejos que esto (o si el jugador ya no la ve), vuelve a bailar.")]
    [SerializeField] private float forgetAt = 24f;
    [SerializeField] private int voice = 1; // mujer
    [SerializeField] private bool debugKeys = true;

    // Una pose: hacia donde apunta cada parte del brazo derecho y del izquierdo (espacio del cuerpo).
    private struct Pose
    {
        public Vector3 armR, foreR, armL, foreL;
        public Pose(Vector3 aR, Vector3 fR, Vector3 aL, Vector3 fL) { armR = aR; foreR = fR; armL = aL; foreL = fL; }
    }

    private static readonly Pose Rest = new Pose(new Vector3(0.25f, -1f, 0.1f), new Vector3(0.15f, -1f, 0.35f), new Vector3(-0.25f, -1f, 0.1f), new Vector3(-0.15f, -1f, 0.35f));
    private static readonly Pose MoonR = new Pose(new Vector3(0.55f, 0.45f, 0.7f), new Vector3(-0.65f, 0.35f, 0.15f), new Vector3(-0.3f, -1f, -0.25f), new Vector3(-0.1f, -1f, 0.1f));
    private static readonly Pose MoonL = new Pose(new Vector3(0.3f, -1f, -0.25f), new Vector3(0.1f, -1f, 0.1f), new Vector3(-0.55f, 0.45f, 0.7f), new Vector3(0.65f, 0.35f, 0.15f));
    private static readonly Pose Push = new Pose(new Vector3(0.15f, -0.25f, 1f), new Vector3(0f, 0.1f, 1f), new Vector3(-0.15f, -0.25f, 1f), new Vector3(0f, 0.1f, 1f));
    private static readonly Pose Clap = new Pose(new Vector3(0.25f, -0.5f, 0.8f), new Vector3(-0.8f, 0.25f, 0.6f), new Vector3(-0.25f, -0.5f, 0.8f), new Vector3(0.8f, 0.25f, 0.6f));
    private static readonly Pose Open = new Pose(new Vector3(0.35f, -0.5f, 0.75f), new Vector3(0.2f, 0.2f, 1f), new Vector3(-0.35f, -0.5f, 0.75f), new Vector3(-0.2f, 0.2f, 1f));
    // Los ocho tiempos: luna, luna, luna (izq), luna (izq), empuja, descansa, aplaude, aplaude.
    private static readonly Pose[] Steps = { MoonR, MoonR, MoonL, MoonL, Push, Rest, Clap, Open };
    private static readonly int[] Leans = { 1, 1, -1, -1, 0, 0, 0, 0 }; // para que lado se inclina el pecho

    private enum State { Hidden, Dancing, Watching }
    private State state = State.Hidden;
    private Transform player;
    private Camera cam;
    private float danceWeight, turn, watchStart, clock;
    private bool playerWatched, saidWord, toldStare;
    private float watchedSeconds;
    private Quaternion stageRotation;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(GameObject body, Transform hipsBone, Transform chestBone, Transform headBone,
        Transform armRight, Transform foreRight, Transform handRight, Transform armLeft, Transform foreLeft, Transform handLeft)
    {
        model = body; hips = hipsBone; chest = chestBone; head = headBone;
        armR = armRight; foreR = foreRight; handR = handRight;
        armL = armLeft; foreL = foreLeft; handL = handLeft;
    }

    private void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        stageRotation = transform.rotation;
        if (model != null) model.SetActive(false);
    }

    private void Update()
    {
        if (player == null || model == null) return;
#if UNITY_EDITOR
        // F12: hace como si el jugador recien se fuera (para probar la mirada sin caminar).
        if (debugKeys && state == State.Dancing && WatchPressed()) { playerWatched = true; StartWatching(); }
#endif
        switch (state)
        {
            case State.Hidden:
                if (FairShow.Active && !Seen()) { model.SetActive(true); state = State.Dancing; clock = 0f; }
                break;
            case State.Dancing:
                if (!FairShow.Active && !Seen()) { Hide(); break; }
                float d = FlatDistance();
                // Paso 52: cuenta como que la miro solo si estuvo cerca Y mirandola un rato (no alcanza
                // con pasar por el escenario siguiendo al gato).
                if (d < watchNear && Seen()) watchedSeconds += Time.deltaTime;
                if (watchedSeconds >= watchNeeded) playerWatched = true;
                if (playerWatched && d > leaveAt && FairShow.Active) StartWatching();
                break;
            case State.Watching:
                float far = FlatDistance();
                // Si se fue de espaldas, el pensamiento llega cuando se da vuelta y la ve (antes de la palabra).
                if (!toldStare && Seen()) { toldStare = true; Think("La que baila con la máscara de gato paró. Me está mirando a mí."); }
                // La palabra, una sola vez, cuando ya se dio vuelta del todo.
                if (!saidWord && Time.time - watchStart > 2.6f)
                {
                    saidWord = true;
                    toldStare = true; // si no la vio parar, despues ya no tiene sentido decirlo
                    // Paso 52: la voz llega lejos (desde el escenario, a mas de 10 m).
                    WordTrail.SayFrom(transform, voice, 8f);
                    Think(FairWord.Format("«{Palabra}». Desde el escenario, con la máscara puesta. Para mí."));
                    // Paso 52: si todavia no se la habia dicho nadie a el, esta es la idea nueva (el vendedor ya no la repite).
                    if (FairWord.SetIdea(2)) { Think(FairWord.Ideas[2]); PocketView.Flash(2.5f); }
                }
                bool lost = Time.time - watchStart > 8f && !Seen();
                if (Time.time - watchStart > 4f && (far > forgetAt || lost || far < watchNear - 2f))
                {
                    state = State.Dancing;
                    playerWatched = false;
                    watchedSeconds = 0f;
                }
                if (!FairShow.Active && !Seen()) Hide();
                break;
        }

        // El baile entra y sale de a poco; el cuerpo gira hacia el jugador o vuelve al publico.
        float wantDance = state == State.Dancing ? 1f : 0f;
        danceWeight = Mathf.MoveTowards(danceWeight, wantDance, Time.deltaTime * 1.5f);
        if (state == State.Dancing) clock += Time.deltaTime * Mathf.Max(danceWeight, 0.2f);
        Quaternion want = stageRotation;
        if (state == State.Watching)
        {
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) want = Quaternion.LookRotation(to);
        }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, Time.deltaTime * 90f);
    }

    private void StartWatching()
    {
        state = State.Watching;
        watchStart = Time.time;
        toldStare = saidWord; // el pensamiento de que me mira, solo la primera vez
        // Paso 52: la primera vez que para, el tambor para con ella (y asi la palabra se oye).
        if (!saidWord) FairShow.Hush(7f);
    }

    private void Hide()
    {
        model.SetActive(false);
        state = State.Hidden;
        transform.rotation = stageRotation;
        danceWeight = 0f;
    }

    // ------------------------------------------------------------------ el baile, encima de la animacion

    private void LateUpdate()
    {
        if (model == null || !model.activeSelf) return;

        if (danceWeight > 0.001f)
        {
            float t = clock / beat;
            int step = Mathf.FloorToInt(t);
            float inBeat = t - step;
            Pose from = Steps[(step + Steps.Length - 1) % Steps.Length];
            Pose to = Steps[step % Steps.Length];
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(inBeat / 0.45f)); // llega a la pose en casi medio tiempo
            float w = danceWeight;

            // Cadera: baja en cada tiempo y gira un poco de lado a lado.
            if (hips != null)
            {
                hips.position += Vector3.down * bob * w * Mathf.Abs(Mathf.Sin(t * Mathf.PI));
                hips.rotation = Quaternion.AngleAxis(Mathf.Sin(t * Mathf.PI * 0.5f) * sway * w, transform.up) * hips.rotation;
            }
            // Pecho: se inclina hacia el lado de la mano que mira la luna.
            if (chest != null)
            {
                float lean = Mathf.Lerp(Leans[(step + Steps.Length - 1) % Steps.Length], Leans[step % Steps.Length], k);
                chest.rotation = Quaternion.AngleAxis(-lean * 7f * w, transform.forward) * chest.rotation;
            }
            // Los brazos.
            Point(armR, foreR, Vector3.Lerp(from.armR, to.armR, k), w);
            Point(foreR, handR, Vector3.Lerp(from.foreR, to.foreR, k), w);
            Point(armL, foreL, Vector3.Lerp(from.armL, to.armL, k), w);
            Point(foreL, handL, Vector3.Lerp(from.foreL, to.foreL, k), w);
            // La cabeza sigue a la mano que mira la luna (mira un poco hacia arriba).
            if (head != null)
            {
                float lean = Mathf.Lerp(Leans[(step + Steps.Length - 1) % Steps.Length], Leans[step % Steps.Length], k);
                head.rotation = Quaternion.AngleAxis(lean * 18f * w, transform.up) * Quaternion.AngleAxis(-Mathf.Abs(lean) * 12f * w, transform.right) * head.rotation;
            }
        }

        // Mirando al jugador: la cabeza termina de girar lo que el cuerpo todavia no giro.
        if (state == State.Watching && head != null && player != null)
        {
            Vector3 to = player.position + Vector3.up * 1.5f - head.position;
            Vector3 flat = transform.InverseTransformDirection(to);
            float yaw = Mathf.Clamp(Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, -60f, 60f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(flat.y, new Vector2(flat.x, flat.z).magnitude) * Mathf.Rad2Deg, -20f, 25f);
            head.rotation = Quaternion.AngleAxis(yaw, transform.up) * Quaternion.AngleAxis(pitch, transform.right) * head.rotation;
        }
    }

    /// <summary>Gira 'bone' para que el tramo hasta 'child' apunte a 'dir' (espacio del cuerpo), con peso w.</summary>
    private void Point(Transform bone, Transform child, Vector3 dir, float w)
    {
        if (bone == null || child == null) return;
        Vector3 now = child.position - bone.position;
        Vector3 wanted = transform.TransformDirection(dir.normalized);
        Quaternion full = Quaternion.FromToRotation(now, wanted);
        bone.rotation = Quaternion.Slerp(Quaternion.identity, full, w) * bone.rotation;
    }

    // ------------------------------------------------------------------ ayudas

    // Paso 52: ThoughtText ya tiene su fila de espera: no pisa la linea que este en pantalla.
    private void Think(string line) => ThoughtText.Show(line, 4f);

    private float FlatDistance()
    {
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    /// <summary>Se ve en pantalla (sin contar paredes; como en FairShow).</summary>
    private bool Seen()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(transform.position + Vector3.up * 1.2f);
        return v.z > 0f && v.z < 70f && v.x > -0.1f && v.x < 1.1f && v.y > -0.2f && v.y < 1.2f;
    }

#if ENABLE_INPUT_SYSTEM
    private static bool WatchPressed() => Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame;
#else
    private static bool WatchPressed() => Input.GetKeyDown(KeyCode.F12);
#endif

    private void OnGUI()
    {
        if (!DebugOverlay.Visible) return;
        GUI.Label(new Rect(10, 470, 700, 20), "bailarina: " + (state == State.Hidden ? "no está" : state == State.Dancing ? "bailando" : "mirándome") +
            (saidWord ? " · ya dijo la palabra" : "") + (playerWatched ? " · la estuve mirando" : ""));
    }
}
