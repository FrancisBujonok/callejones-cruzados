using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 27: LA FIGURA (prototipo). Una figura demasiado alta y flaca, quieta, que aparece
/// DETRAS del jugador cuando el miedo esta alto. No persigue, no toca, no hace perder: solo
/// esta ahi. Lo que la hace inquietante son sus reglas, no un susto:
///
/// 1. Aparece donde no la ves. Se ubica 9 a 13 m atras, sobre el camino que ya caminaste, en un
///    punto que ahora esta fuera de la camara pero que se ve si te das vuelta. Nunca aparece
///    delante de tus ojos.
/// 2. Mientras la miras, no se mueve. Solo la cabeza: empieza mirando hacia un costado y gira
///    hacia vos, muy despacio, inclinandose un poco. Solo gira mientras la miras.
/// 3. Cuando dejas de mirarla, decide: a veces da un paso hacia vos (2 m) y queda mirandote
///    de frente; otras veces ya no esta. Como mucho dos pasos, y nunca a menos de 5.5 m.
/// 4. Si la miras fijo 3 s, o te acercas, se va: los faroles cercanos se cortan un instante y
///    cuando vuelven ya no esta.
/// 5. Respira. Una respiracion cada 6.5 s, mas lenta que la de una persona. Se oye solo de cerca.
///
/// Suma miedo al verla (8), al volver a verla despues de un paso (5) y al desaparecer (3).
/// Para probar: F6 la pone detras ahora mismo, sin importar el miedo (si hay lugar).
///
/// Paso 31: ASOMARSE. Para que no se le agarre el ritmo, no siempre aparece igual:
/// - Con miedo medio (desde peekFromFear) se asoma detras de una esquina o un cruce de ADELANTE,
///   a 7-13 m. Aparece escondida del todo detras de la pared y se inclina despacio hasta que se
///   ve un pedazo (la cabeza y un hombro). Apenas la miras, se esconde rapido y ya no esta.
/// - Con miedo alto aparece atras, como antes, pero parte de las veces (peekShareHighFear) se
///   asoma adelante.
/// - Si te acercas o quedas viendola entera, se esconde (o, si no la estas mirando, se va).
/// El lugar se busca probando posiciones en la boca del ramal (de 10 cm a 1.3 m hacia adentro: de
/// lejos, de un ramal de costado solo se ve el borde): una donde no se ve casi nada de ella (como
/// mucho 1 de 8 puntos del cuerpo: el borde de un brazo, en la oscuridad) y, a 15 cm-1.2 m hacia el
/// lado abierto, otra donde, inclinada (leanAngle), se ve la cabeza y entre el 12 y el 65% del
/// cuerpo. La inclinacion cuenta: la cabeza sale de la esquina antes que los pies.
/// Para probar: F8 la hace asomarse ya (si hay una esquina adelante).
///
/// Paso 40: FairEchoes la cambia segun lo que paso en la feria (ChanceScale, NoSteps,
/// PeekShareOverride): con la mascara puesta aparece menos; si la adivina dijo "lo que te sigue no
/// camina", no da pasos y casi siempre espera adelante.
///
/// Paso 42: el cuerpo es el modelo de Blender (Models/Figura) con el shader "Callejones/Figura", y
/// la luz juega con ella:
/// - Casi no la toca la luz, pero el borde toma el color de los faroles que tiene cerca (sobre
///   todo los de atras): se recorta a contraluz. Cuando se cortan los faroles al irse, el borde
///   se apaga con ellos.
/// - Mientras la miras fijo, el borde se enciende de a poco (stareRimBoost): justo antes de irse
///   es cuando mas se le ve el contorno.
/// - Al asomarse, la niebla casi no la tapa (peekFogResist): de lejos es un recorte negro.
/// Con el cuerpo viejo (cajas, sin esas propiedades), todo esto no hace nada.
///
/// Va en el objeto "Figura" (raiz de la escena). Lo arma Callejones > Figura y trote.
/// </summary>
public class FigurePresence : MonoBehaviour
{
    public enum State { Hidden, Waiting, Watched, Unwatched, Peeking, Retreating }

    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private FearMeter fear;
    [Tooltip("Para no aparecer mientras suena una pista.")]
    [SerializeField] private LookBackLures lures;
    [Tooltip("El cuerpo (pies en y = 0, mirando hacia +Z).")]
    [SerializeField] private Transform body;
    [Tooltip("El pivote de la cabeza, en la punta del cuello.")]
    [SerializeField] private Transform head;
    [SerializeField] private AudioSource breath;

    [Header("Cuando aparece")]
    [Tooltip("Miedo (0 a 1) desde el que puede aparecer.")]
    [SerializeField, Range(0f, 1f)] private float appearFromFear = 0.4f;
    [Tooltip("Segundos de juego antes de la primera vez.")]
    [SerializeField] private float firstAfter = 45f;
    [Tooltip("Segundos entre una aparicion y la siguiente.")]
    [SerializeField] private float cooldown = 75f;
    [SerializeField] private float checkEvery = 2f;
    [SerializeField, Range(0f, 1f)] private float chancePerCheck = 0.3f;

    [Header("Donde")]
    [Tooltip("Metros de camino detras del jugador: entre min y max.")]
    [SerializeField] private float minBehind = 9f;
    [SerializeField] private float maxBehind = 13f;
    [Tooltip("La niebla tapa todo a 16 m: mas lejos no se ve.")]
    [SerializeField] private float viewDistance = 15.5f;

    [Header("Que hace")]
    [Tooltip("Segundos mirandola sin parar hasta que se va.")]
    [SerializeField] private float stareToVanish = 3f;
    [Tooltip("Si te acercas a menos de esto, se va.")]
    [SerializeField] private float vanishIfCloser = 5.5f;
    [SerializeField] private float stepCloser = 2f;
    [SerializeField] private int maxSteps = 2;
    [SerializeField, Range(0f, 1f)] private float stepChance = 0.65f;
    [Tooltip("Segundos sin verla antes de decidir si da un paso o se va.")]
    [SerializeField] private float unseenToDecide = 0.6f;
    [Tooltip("Si pasa este tiempo sin que la veas, se va sola.")]
    [SerializeField] private float forgetAfter = 25f;
    [Tooltip("Grados por segundo que gira la cabeza, solo mientras la miras.")]
    [SerializeField] private float headTurnSpeed = 9f;
    [SerializeField] private float headTiltMax = 22f;

    [Header("Miedo")]
    [SerializeField] private float fearOnSight = 8f;
    [SerializeField] private float fearOnStep = 5f;
    [SerializeField] private float fearOnVanish = 3f;

    [Header("Asomarse (Paso 31)")]
    [Tooltip("El laberinto: de ahi salen las esquinas de adelante. Si se deja vacio, lo busca.")]
    [SerializeField] private CorridorTreadmill paths;
    [Tooltip("Miedo (0 a 1) desde el que puede asomarse en una esquina de adelante.")]
    [SerializeField, Range(0f, 1f)] private float peekFromFear = 0.2f;
    [Tooltip("Con miedo alto (desde appearFromFear), parte de las veces se asoma en vez de aparecer atras.")]
    [SerializeField, Range(0f, 1f)] private float peekShareHighFear = 0.3f;
    [SerializeField] private float peekMinDistance = 7f;
    [SerializeField] private float peekMaxDistance = 10.5f; // Paso 32: lo probado en el Paso 31 (mas lejos, con la niebla no se ve)
    [Tooltip("Cuanto se ve de ella asomada: entre estas fracciones del cuerpo (0 = nada, 1 = entera).")]
    [SerializeField] private Vector2 peekVisible = new Vector2(0.12f, 0.65f);
    [Tooltip("Escondida: como mucho esta fraccion del cuerpo a la vista (0.13 = 1 de 8 puntos).")]
    [SerializeField, Range(0f, 0.5f)] private float peekHiddenMax = 0.13f;
    [Tooltip("Grados que se inclina el cuerpo hacia el lado abierto al asomarse (a 2 m de altura, 12 grados = 42 cm).")]
    [SerializeField] private float leanAngle = 12f;
    [Tooltip("Segundos que tarda en asomarse.")]
    [SerializeField] private float leanTime = 1.4f;
    [Tooltip("Grados desde el centro de la vista: mas cerca que esto, la notaste.")]
    [SerializeField] private float noticeAngle = 22f;
    [SerializeField] private float noticeTime = 0.2f;
    [Tooltip("Metros por segundo al esconderse.")]
    [SerializeField] private float hideSpeed = 5f;
    [Tooltip("Si nadie la ve en este tiempo, se va sola.")]
    [SerializeField] private float peekForget = 15f;
    [SerializeField] private float peekCooldown = 45f;
    [SerializeField] private float fearOnPeek = 5f;

    [Header("Al irse")]
    [SerializeField] private float flickerRadius = 9f;
    [SerializeField] private float flickerTime = 0.15f;

    [Header("Luz (Paso 42)")]
    [Tooltip("Cuanto se enciende el borde mientras la miras fijo (veces el normal, al llegar a stareToVanish).")]
    [SerializeField] private float stareRimBoost = 2.6f;
    [Tooltip("Cuanto deja de taparla la niebla mientras se asoma (0 a 1).")]
    [SerializeField, Range(0f, 1f)] private float peekFogResist = 0.8f;

    [Header("Debug")]
    [SerializeField] private bool showDebugOverlay = true;
    [Tooltip("Prototipo: F6 la pone detras del jugador ahora, sin importar el miedo.")]
    [SerializeField] private bool forceKey = true;
    [Tooltip("Prototipo: F8 la hace asomarse en una esquina de adelante.")]
    [SerializeField] private bool peekKey = true;

    /// <summary>Paso 40: multiplica la probabilidad de aparecer en cada intento (1 = normal).</summary>
    public static float ChanceScale = 1f;
    /// <summary>Paso 40: true = nunca da pasos hacia el jugador.</summary>
    public static bool NoSteps;
    /// <summary>Paso 40: si es 0 o mas, reemplaza la parte de las veces que se asoma adelante con miedo alto.</summary>
    public static float PeekShareOverride = -1f;

    public State Current { get; private set; } = State.Hidden;
    public int Appearances { get; private set; }
    public string LastEvent { get; private set; } = "-";

    // Migas: por donde camino el jugador, una cada 0.3 m (las ultimas 48 m).
    private const float CrumbStep = 0.3f;
    private const int MaxCrumbs = 160;
    private readonly List<Vector3> crumbs = new List<Vector3>();
    private readonly List<Vector3> candidates = new List<Vector3>();
    private Renderer[] parts;

    private float playTime, nextCheck, availableAt;
    private float aliveTime, stare, unseenTime, losTimer;
    private bool losClear, decided, stepPending;
    private int steps;
    private float headYaw, headRoll, tiltSign = 1f;

    // Paso 31: asomarse.
    private static readonly Vector2[] PeekSamples =
    {
        new Vector2(0f, 1.98f), new Vector2(0f, 1.78f), new Vector2(-0.17f, 1.7f), new Vector2(0.17f, 1.7f),
        new Vector2(0f, 1.35f), new Vector2(-0.08f, 1.0f), new Vector2(0.08f, 1.0f), new Vector2(0f, 0.5f),
    };
    private static readonly float[] PeekDepths = { 0.1f, 0.25f, 0.45f, 0.8f, 1.3f };
    private readonly List<CorridorTreadmill.Mouth> mouths = new List<CorridorTreadmill.Mouth>();
    private readonly List<Vector3> peekHidden = new List<Vector3>();
    private readonly List<Vector3> peekOut = new List<Vector3>();
    private Vector3 hiddenPos, peekPos, peekLean;
    private float leanT, notice, peekFraction, peekCheck;
    private bool lastWasPeek;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform playerTransform, Camera cam, FearMeter fearMeter, LookBackLures lookBackLures,
        Transform bodyTransform, Transform headPivot, AudioSource breathSource)
    {
        player = playerTransform;
        playerCamera = cam;
        fear = fearMeter;
        lures = lookBackLures;
        body = bodyTransform;
        head = headPivot;
        breath = breathSource;
    }

    private void Awake()
    {
        if (player == null || playerCamera == null || body == null)
        {
            Debug.LogWarning("[FigurePresence] Faltan referencias. Ejecuta Callejones > Figura y trote.", this);
            enabled = false;
            return;
        }
        parts = body.GetComponentsInChildren<Renderer>(true);
        InitLook();
        if (paths == null) paths = FindAnyObjectByType<CorridorTreadmill>();
        availableAt = firstAfter;
        Hide(null);
    }

    private static bool Playing() =>
        GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing;

    private void Update()
    {
        if (!Playing())
        {
            if (Current != State.Hidden) Hide(null); // titulo, final: no queda nada
            crumbs.Clear();
            return;
        }

        float dt = Time.deltaTime;
        playTime += dt;
        RecordCrumb();

        if (forceKey && ForcePressed()) TryAppear(true);
        if (peekKey && PeekPressed()) TryPeek(true);

        if (Current == State.Hidden)
        {
            if (playTime < availableAt || playTime < nextCheck) return;
            nextCheck = playTime + checkEvery;
            if (fear == null || Random.value >= chancePerCheck * ChanceScale) return;
            // Paso 31: con miedo alto, casi siempre atras; con miedo medio, asomada adelante.
            float f = fear.Normalized;
            float share = PeekShareOverride >= 0f ? PeekShareOverride : peekShareHighFear;
            if (f >= appearFromFear && Random.value >= share) TryAppear(false);
            else if (f >= peekFromFear) TryPeek(false);
            return;
        }

        if (Current == State.Peeking || Current == State.Retreating) UpdatePeek(dt);
        else UpdatePresent(dt);
    }

    // ------------------------------------------------------------------ aparecer

    private void RecordCrumb()
    {
        Vector3 p = player.position;
        if (crumbs.Count > 0 && (p - crumbs[crumbs.Count - 1]).sqrMagnitude < CrumbStep * CrumbStep) return;
        // Un salto grande (teletransporte al volver a empezar) corta el camino: lo viejo no sirve.
        if (crumbs.Count > 0 && (p - crumbs[crumbs.Count - 1]).sqrMagnitude > 4f) crumbs.Clear();
        crumbs.Add(p);
        if (crumbs.Count > MaxCrumbs) crumbs.RemoveAt(0);
    }

    private void TryAppear(bool forced)
    {
        if (Current != State.Hidden) Hide(null);
        if (!forced && (SignInspector.IsOpen || (lures != null && lures.Active != LookBackLures.Cue.None))) return;

        if (!FindSpotBehind(out Vector3 feet))
        {
            if (forced) LastEvent = "no hay lugar atras (camino corto o con giros)";
            return;
        }

        ShowAt(feet);
        LastEvent = forced ? "puesta con F6" : "aparecio atras";
        Debug.Log($"[FigurePresence] {LastEvent} (a {FlatDistance():0.0} m).");
    }

    /// <summary>La para ahi, quieta y mirando hacia un costado, lista para que la veas.</summary>
    private void ShowAt(Vector3 feet)
    {
        body.position = feet;
        FacePlayer();
        lastWasPeek = false;
        headYaw = (Random.value < 0.5f ? -1f : 1f) * Random.Range(60f, 85f); // mirando hacia un costado
        headRoll = 0f;
        tiltSign = Random.value < 0.5f ? -1f : 1f;
        ApplyHead();
        SetVisible(true);
        if (breath != null && breath.clip != null)
        {
            breath.Play();
            breath.timeSamples = Random.Range(0, breath.clip.samples);
        }

        Current = State.Waiting;
        Appearances++;
        aliveTime = stare = unseenTime = 0f;
        steps = 0;
        decided = stepPending = false;
        losTimer = 0f;
    }

    /// <summary>
    /// Recorre las migas desde la mas nueva hacia atras, sumando metros de camino. Sirven las que
    /// quedan entre minBehind y maxBehind, tienen piso, estan fuera de la camara ahora y se ven
    /// desde los ojos del jugador (si se da vuelta, la ve). Elige una al azar.
    /// </summary>
    private bool FindSpotBehind(out Vector3 feet)
    {
        feet = Vector3.zero;
        candidates.Clear();
        Vector3 eye = playerCamera.transform.position;
        Vector3 prev = player.position;
        float path = 0f;

        for (int i = crumbs.Count - 1; i >= 0; i--)
        {
            path += Vector3.Distance(prev, crumbs[i]);
            prev = crumbs[i];
            if (path < minBehind) continue;
            if (path > maxBehind) break;

            if (!Physics.Raycast(crumbs[i] + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                continue;
            Vector3 p = hit.point;
            float d = Flat(p - player.position).magnitude;
            if (d < minBehind * 0.8f || d > viewDistance - 1f) continue;
            if (InFrame(p, 0.15f)) continue;                     // nunca delante de tus ojos
            if (!ClearLine(eye, p + Vector3.up * 1.6f)) continue; // si te das vuelta, se ve
            candidates.Add(p);
        }

        if (candidates.Count == 0) return false;
        feet = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    // ------------------------------------------------------------------ mientras esta

    private void UpdatePresent(float dt)
    {
        aliveTime += dt;
        bool seen = IsSeen(dt);
        float distance = FlatDistance();

        if (seen)
        {
            if (Current == State.Waiting) { AddFear(fearOnSight); LastEvent = "la viste"; }
            else if (stepPending) { AddFear(fearOnStep); LastEvent = "la viste mas cerca"; }
            stepPending = false;
            Current = State.Watched;
            unseenTime = 0f;
            decided = false;
            stare += dt;

            // La cabeza gira hacia vos y se inclina, despacio. Solo mientras la miras.
            headYaw = Mathf.MoveTowards(headYaw, 0f, headTurnSpeed * dt);
            headRoll = Mathf.MoveTowards(headRoll, tiltSign * headTiltMax, headTurnSpeed * 0.6f * dt);
            ApplyHead();

            float k = Mathf.Clamp01(stare / stareToVanish);
            ApplyLook(1f + (stareRimBoost - 1f) * k * k, baseFog);
            if (stare >= stareToVanish) Vanish("la miraste fijo");
            else if (distance < vanishIfCloser) Vanish("te acercaste");
            return;
        }

        stare = 0f;
        ApplyLook(1f, baseFog);
        if (Current == State.Waiting)
        {
            if (aliveTime > forgetAfter) Hide("nunca la viste");
            return;
        }

        Current = State.Unwatched;
        unseenTime += dt;
        if (!decided && unseenTime >= unseenToDecide)
        {
            decided = true;
            Decide();
        }
        else if (Current != State.Hidden && unseenTime > forgetAfter)
        {
            Hide("se fue sin que la vieras");
        }
    }

    /// <summary>Cuando dejas de mirarla: un paso hacia vos (y te mira de frente), o se va.</summary>
    private void Decide()
    {
        if (!NoSteps && steps < maxSteps && Random.value < stepChance && TryStep()) return;
        Hide("ya no esta");
    }

    private bool TryStep()
    {
        Vector3 to = Flat(player.position - body.position);
        float d = to.magnitude;
        if (d - stepCloser < vanishIfCloser + 0.5f) return false;
        Vector3 target = body.position + to / d * stepCloser;
        if (!Physics.Raycast(target + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2f, ~0, QueryTriggerInteraction.Ignore))
            return false;
        target = hit.point;
        if (InFrame(target, 0.15f)) return false; // no se mueve donde la podes ver
        if (!ClearLine(playerCamera.transform.position, target + Vector3.up * 1.6f)) return false;

        body.position = target;
        FacePlayer();
        headYaw = 0f; // ahora te mira de frente, con la cabeza ya inclinada
        ApplyHead();
        steps++;
        stepPending = true;
        LastEvent = $"dio un paso ({steps})";
        return true;
    }

    private void Vanish(string reason)
    {
        // Los faroles cercanos se cortan un instante; cuando vuelven, ya no esta.
        foreach (LanternLight lantern in FindObjectsByType<LanternLight>(FindObjectsSortMode.None))
            if ((lantern.transform.position - body.position).sqrMagnitude < flickerRadius * flickerRadius)
                lantern.Dropout(flickerTime);
        AddFear(fearOnVanish);
        Hide(reason);
    }

    private void Hide(string reason)
    {
        SetVisible(false);
        if (breath != null) breath.Stop();
        bool wasPresent = Current != State.Hidden;
        Current = State.Hidden;
        if (wasPresent) availableAt = playTime + (lastWasPeek ? peekCooldown : cooldown);
        if (reason != null)
        {
            LastEvent = reason;
            Debug.Log($"[FigurePresence] Se fue: {reason}.");
        }
    }

    // ------------------------------------------------------------------ asomarse (Paso 31)

    private void TryPeek(bool forced)
    {
        if (Current != State.Hidden) Hide(null);
        if (!forced && (SignInspector.IsOpen || (lures != null && lures.Active != LookBackLures.Cue.None))) return;
        if (paths == null || !FindPeekSpot())
        {
            if (forced) LastEvent = "no hay una esquina adelante para asomarse";
            return;
        }

        lastWasPeek = true;
        body.position = hiddenPos;
        leanT = notice = 0f;
        peekCheck = 0f;
        peekFraction = 0f;
        ApplyLean(0f);
        SetVisible(true);
        if (breath != null && breath.clip != null)
        {
            breath.Play();
            breath.timeSamples = Random.Range(0, breath.clip.samples);
        }

        Current = State.Peeking;
        Appearances++;
        aliveTime = 0f;
        LastEvent = forced ? "asomada con F8" : "se asoma en una esquina";
        Debug.Log($"[FigurePresence] {LastEvent} (a {FlatDistance():0.0} m).");
    }

    /// <summary>
    /// Prueba posiciones en los ramales de las esquinas y cruces de adelante. En cada uno barre de
    /// pared a pared a varias profundidades y busca un borde: un lugar donde casi no se ve y, hasta
    /// 1.2 m hacia el lado abierto, uno donde (inclinada) se ve la cabeza y un pedazo del cuerpo.
    /// Elige uno al azar.
    /// </summary>
    private bool FindPeekSpot()
    {
        peekHidden.Clear();
        peekOut.Clear();
        paths.GetMouthsAhead(peekMinDistance - 3f, peekMaxDistance + 3f, mouths);
        Vector3 eye = playerCamera.transform.position;
        Vector3 view = Flat(playerCamera.transform.forward).normalized;
        const int count = 15;
        const float step = 0.15f;
        var pos = new Vector3[count];
        var frac = new float[count];
        var ok = new bool[count];

        foreach (CorridorTreadmill.Mouth m in mouths)
        {
            Vector3 toMouth = Flat(m.position - eye);
            if (toMouth.magnitude < peekMinDistance - 2f || Vector3.Dot(toMouth.normalized, view) < 0.2f) continue;
            Vector3 f = Flat(m.outward).normalized;
            Vector3 across = Vector3.Cross(Vector3.up, f);

            foreach (float depth in PeekDepths)
            {
                for (int i = 0; i < count; i++)
                {
                    ok[i] = false;
                    Vector3 p = m.position + f * depth + across * (-1.05f + i * step);
                    if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2f, ~0, QueryTriggerInteraction.Ignore))
                        continue;
                    float d = Flat(hit.point - player.position).magnitude;
                    if (d < peekMinDistance || d > peekMaxDistance) continue;
                    pos[i] = hit.point;
                    frac[i] = VisibleFraction(hit.point, Vector3.zero);
                    ok[i] = true;
                }

                for (int i = 0; i < count; i++)
                {
                    if (!ok[i] || frac[i] > peekHiddenMax || HeadVisible(pos[i], Vector3.zero)) continue;
                    foreach (int dir in new[] { -1, 1 })
                    {
                        for (int k = 1; k <= 8; k++)
                        {
                            int j = i + dir * k;
                            if (j < 0 || j >= count || !ok[j] || frac[j] > peekVisible.y) break;
                            if (frac[j] < frac[i]) break; // hacia el lado cerrado, no
                            // Inclinada hacia el lado abierto: la cabeza y los hombros salen primero.
                            Vector3 lean = Flat(pos[j] - pos[i]).normalized * Mathf.Tan(leanAngle * Mathf.Deg2Rad);
                            float leaning = VisibleFraction(pos[j], lean);
                            if (leaning >= peekVisible.x && leaning <= peekVisible.y && HeadVisible(pos[j], lean))
                            {
                                peekHidden.Add(pos[i]);
                                peekOut.Add(pos[j]);
                                break;
                            }
                        }
                    }
                }
            }
        }

        if (peekHidden.Count == 0) return false;
        int pick = Random.Range(0, peekHidden.Count);
        hiddenPos = peekHidden[pick];
        peekPos = peekOut[pick];
        peekLean = Flat(peekPos - hiddenPos).normalized * Mathf.Tan(leanAngle * Mathf.Deg2Rad);
        return true;
    }

    /// <summary>
    /// Que parte de ella (0 a 1) se ve desde los ojos del jugador si estuviera parada ahi.
    /// 'lean' = cuanto se corre cada punto por metro de altura (inclinada hacia un costado).
    /// </summary>
    private float VisibleFraction(Vector3 feet, Vector3 lean)
    {
        Vector3 eye = playerCamera.transform.position;
        Vector3 right = Vector3.Cross(Vector3.up, Flat(feet - eye)).normalized;
        int clear = 0;
        foreach (Vector2 sample in PeekSamples)
            if (ClearLine(eye, feet + Vector3.up * sample.y + right * sample.x + lean * sample.y)) clear++;
        return clear / (float)PeekSamples.Length;
    }

    private bool HeadVisible(Vector3 feet, Vector3 lean) =>
        ClearLine(playerCamera.transform.position, feet + (Vector3.up + lean) * PeekSamples[0].y);

    private void UpdatePeek(float dt)
    {
        aliveTime += dt;

        if (Current == State.Retreating)
        {
            body.position = Vector3.MoveTowards(body.position, hiddenPos, hideSpeed * dt);
            if ((body.position - hiddenPos).sqrMagnitude < 0.0004f) Hide(null);
            return;
        }

        leanT += dt;
        float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(leanT / leanTime));
        body.position = Vector3.Lerp(hiddenPos, peekPos, s);
        ApplyLean(s);
        ApplyLook(1f, Mathf.Lerp(baseFog, peekFogResist, s));

        peekCheck -= dt;
        if (peekCheck <= 0f)
        {
            peekCheck = 0.1f;
            peekFraction = VisibleFraction(body.position, peekLean * s);
        }

        float distance = FlatDistance();
        bool inFrame = InFrame(body.position, 0f);

        // Te acercaste o la estas viendo casi entera: se esconde (o se va, si no la mirabas).
        if (distance < vanishIfCloser + 0.5f || peekFraction > 0.75f)
        {
            if (inFrame) Retreat("se escondio (te acercaste)");
            else Hide("ya no esta");
            return;
        }

        // La notaste: se esconde rapido.
        bool looking = inFrame && peekFraction > 0f && distance <= viewDistance
                       && AngleFromView(body.position + Vector3.up * 1.6f) < noticeAngle;
        if (looking)
        {
            notice += dt;
            if (notice >= noticeTime)
            {
                AddFear(fearOnPeek);
                Retreat("la viste asomada");
            }
        }
        else notice = Mathf.Max(0f, notice - dt);

        if (aliveTime > peekForget && !inFrame) Hide("se fue sin que la vieras");
    }

    private void Retreat(string reason)
    {
        Current = State.Retreating;
        LastEvent = reason;
        Debug.Log($"[FigurePresence] {reason}.");
    }

    /// <summary>De frente al jugador; al asomarse se inclina hacia el lado abierto, y la cabeza mas.</summary>
    private void ApplyLean(float s)
    {
        Vector3 to = Flat(player.position - body.position);
        Quaternion face = to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : body.rotation;
        Vector3 side = Flat(peekPos - hiddenPos);
        float sign = Vector3.Dot(side, face * Vector3.right) >= 0f ? 1f : -1f;
        body.rotation = face * Quaternion.Euler(0f, 0f, -sign * leanAngle * s);
        headYaw = 0f;
        headRoll = -sign * 24f * s;
        ApplyHead();
    }

    private float AngleFromView(Vector3 point) =>
        Vector3.Angle(playerCamera.transform.forward, point - playerCamera.transform.position);

    /// <summary>Paso 31: la pone atras ahora (si hay lugar en el camino recorrido). true si aparecio.</summary>
    public bool AppearBehindNow(string why)
    {
        TryAppear(true);
        if (Current == State.Hidden) return false;
        LastEvent = why;
        return true;
    }

    /// <summary>
    /// Paso 31: la pone en ese punto, con las mismas reglas de siempre: fuera de la imagen y donde
    /// se ve si te das vuelta. La usa la falsa salida (en el cruce por el que entraste). true si aparecio.
    /// </summary>
    public bool AppearAt(Vector3 point, string why)
    {
        if (!Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2f, ~0, QueryTriggerInteraction.Ignore))
            return false;
        Vector3 feet = hit.point;
        if (InFrame(feet, 0.15f) || !ClearLine(playerCamera.transform.position, feet + Vector3.up * 1.6f)) return false;
        if (Current != State.Hidden) Hide(null);
        ShowAt(feet);
        LastEvent = why;
        Debug.Log($"[FigurePresence] {why} (a {FlatDistance():0.0} m).");
        return true;
    }

    // ------------------------------------------------------------------ vista

    /// <summary>
    /// La ves si esta en la camara, mas cerca que la niebla y sin nada en el medio (hasta la
    /// cabeza o el pecho). La linea se revisa 10 veces por segundo.
    /// </summary>
    private bool IsSeen(float dt)
    {
        Vector3 chest = body.position + Vector3.up * 1.3f;
        if (!InFrame(body.position, 0f)) return false;
        if (FlatDistance() > viewDistance) return false;
        losTimer -= dt;
        if (losTimer <= 0f)
        {
            losTimer = 0.1f;
            Vector3 eye = playerCamera.transform.position;
            losClear = ClearLine(eye, chest) || ClearLine(eye, chest + Vector3.up * 0.7f);
        }
        return losClear;
    }

    /// <summary>El punto (o la figura parada ahi) cae dentro de la imagen, con un margen.</summary>
    private bool InFrame(Vector3 feet, float margin)
    {
        for (int i = 0; i < 3; i++)
        {
            Vector3 v = playerCamera.WorldToViewportPoint(feet + Vector3.up * (i * 1.05f));
            if (v.z > 0f && v.x > -margin && v.x < 1f + margin && v.y > -margin && v.y < 1f + margin) return true;
        }
        return false;
    }

    private static bool ClearLine(Vector3 from, Vector3 to) =>
        !Physics.Linecast(from, to, ~0, QueryTriggerInteraction.Ignore);

    // ------------------------------------------------------------------ utilidades

    private void FacePlayer()
    {
        Vector3 to = Flat(player.position - body.position);
        if (to.sqrMagnitude > 0.01f) body.rotation = Quaternion.LookRotation(to);
    }

    private void ApplyHead()
    {
        if (head != null) head.localRotation = Quaternion.Euler(6f, headYaw, headRoll);
    }

    // ------------------------------------------------------------------ luz (Paso 42)

    private MaterialPropertyBlock look;
    private bool lookable;
    private float baseRim, baseFog;
    private static readonly int RimFromLightsId = Shader.PropertyToID("_RimFromLights");
    private static readonly int FogResistId = Shader.PropertyToID("_FogResist");

    private void InitLook()
    {
        look = new MaterialPropertyBlock();
        Material m = parts != null && parts.Length > 0 && parts[0] != null ? parts[0].sharedMaterial : null;
        lookable = m != null && m.HasProperty(RimFromLightsId) && m.HasProperty(FogResistId);
        if (!lookable) return;
        baseRim = m.GetFloat(RimFromLightsId);
        baseFog = m.GetFloat(FogResistId);
    }

    /// <summary>El borde (veces el normal) y cuanto la tapa la niebla, sin tocar el material.</summary>
    private void ApplyLook(float rimTimes, float fogResist)
    {
        if (!lookable) return;
        foreach (Renderer r in parts)
        {
            if (r == null) continue;
            r.GetPropertyBlock(look);
            look.SetFloat(RimFromLightsId, baseRim * rimTimes);
            look.SetFloat(FogResistId, fogResist);
            r.SetPropertyBlock(look);
        }
    }

    private void SetVisible(bool value)
    {
        if (value) ApplyLook(1f, baseFog);
        if (parts == null) return;
        foreach (Renderer r in parts) if (r != null) r.enabled = value;
    }

    private void AddFear(float amount)
    {
        if (fear != null && amount > 0f) fear.AddFear(amount);
    }

    private float FlatDistance() => Flat(player.position - body.position).magnitude;
    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    [ContextMenu("Probar: aparecer atras")]
    private void TestAppear() => TryAppear(true);

#if ENABLE_INPUT_SYSTEM
    private static bool ForcePressed() => Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame;
    private static bool PeekPressed() => Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame;
#else
    private static bool ForcePressed() => Input.GetKeyDown(KeyCode.F6);
    private static bool PeekPressed() => Input.GetKeyDown(KeyCode.F8);
#endif

    private void OnGUI()
    {
        if (!showDebugOverlay || !DebugOverlay.Visible || !Playing()) return;
        string state = Current == State.Hidden
            ? (playTime < availableAt ? $"oculta (disponible en {availableAt - playTime:0} s)" : "oculta")
            : Current == State.Peeking || Current == State.Retreating
                ? $"{Current} a {FlatDistance():0.0} m, se ve {peekFraction * 100f:0}%"
                : $"{Current} a {FlatDistance():0.0} m, pasos {steps}, mirada {stare:0.0} s";
        GUI.Label(new Rect(12, 298, 900, 22), $"Figura: {state}, veces {Appearances}, ultimo: {LastEvent} (F6 atras, F8 asomada)");
    }
}
