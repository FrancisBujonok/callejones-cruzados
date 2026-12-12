using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 50: el show del escenario, el punto medio de la feria.
///
/// - Empieza cuando el gato se escapa del escenario (CatTrail pasa a la tercera aparicion). El
///   tambor arranca en serio: frases de taiko una atras de la otra, mas fuerte, que se oyen desde
///   toda la feria; el del tambor toca (FairAmbience.Announce).
/// - La gente que pasea se junta frente al escenario y se queda mirando (FairWalker.Detour).
/// - Los vendedores y los clientes de los puestos del oeste (antes de la adivina) se van: cada uno
///   desaparece cuando nadie lo mira. Sus puestos quedan solos ("No hay nadie atendiendo"). El
///   murmullo suena solo frente al escenario; lejos de ahi, la feria queda en silencio.
/// - Mientras tanto, el gato aparece delante de la adivina (tercera aparicion).
/// - Termina cuando el gato aparece en la boca del callejon: el tambor se corta de golpe, la gente
///   vuelve a su vuelta y los vendedores vuelven a sus puestos, otra vez sin que nadie los vea
///   (y ahi, con lo raro al maximo, todos miran al jugador: FairUnease).
///
/// Pruebas (solo en el editor): F6 empieza o termina el show. F1 muestra en que esta.
/// Va en el objeto "Show". Lo arma Callejones > Feria de dia (capitulo 1) (AtmosphereBuilder.Show.cs).
/// </summary>
public class FairShow : MonoBehaviour
{
    /// <summary>El show esta pasando.</summary>
    public static bool Active { get; private set; }

    /// <summary>
    /// Paso 52: el tambor se calla 'seconds' segundos (lo usa la bailarina cuando para y dice la
    /// palabra: asi se oye, y el silencio de golpe tambien dice algo).
    /// </summary>
    public static void Hush(float seconds) => hushUntil = Time.time + seconds;
    private static float hushUntil = -1f;
    private bool hushed;
    private static readonly List<FairPerson> away = new List<FairPerson>();

    /// <summary>El que atiende el puesto en 'stall' se fue al show (lo usan StallShop y StallGame).</summary>
    public static bool StallEmpty(Vector3 stall)
    {
        if (!Active) return false;
        foreach (FairPerson p in away)
            if (p != null && !p.gameObject.activeSelf && p.PersonRole == FairPerson.Role.Vendor
                && Vector3.Distance(p.transform.position, stall) < 2.8f) return true;
        return false;
    }

    [Header("Referencias")]
    [SerializeField] private CatTrail cat;
    [Tooltip("En que aparicion del gato empieza (2 = la tercera: el gato ya se escapo del escenario).")]
    [SerializeField] private int startAt = 2;
    [Tooltip("En que aparicion termina (3 = la del callejon).")]
    [SerializeField] private int endAt = 3;

    [Header("El escenario")]
    [Tooltip("Donde se junta la gente (el centro), delante del escenario.")]
    [SerializeField] private Vector3 audience = new Vector3(24.5f, 0f, 1.8f);
    [SerializeField] private Vector2 audienceSize = new Vector2(6f, 3.4f);
    [Tooltip("Hacia donde mira la gente (el escenario).")]
    [SerializeField] private Vector3 stage = new Vector3(31f, 1.2f, 1.5f);
    [Tooltip("Las gente que se va: los puestos con x menor que esto (antes de la adivina).")]
    [SerializeField] private float leaveWestOf = 11f;

    [Header("El tambor")]
    [SerializeField] private AudioClip[] drums;
    [SerializeField] private AudioSource[] drumSources;
    [SerializeField] private Vector2 gap = new Vector2(0.15f, 0.6f);

    [Header("Pruebas")]
    [SerializeField] private bool debugKeys = true;

    private Transform player;
    private Camera cam;
    private FairWalker[] walkers;
    private FairPerson[] people;
    private readonly List<FairWalker> gathered = new List<FairWalker>();
    private bool started, ended, saidEmpty;
    private float startedAt, nextDrum;
    private int drumIndex, sourceIndex;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(CatTrail trail, AudioClip[] drumClips, AudioSource[] sources)
    {
        cat = trail; drums = drumClips; drumSources = sources;
    }

    private void Awake()
    {
        Active = false;
        away.Clear();
        FairAmbience.ShowOn = false;
    }

    private void OnDestroy()
    {
        Active = false;
        away.Clear();
        FairAmbience.ShowOn = false;
    }

    private void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        walkers = FindObjectsByType<FairWalker>(FindObjectsSortMode.None);
        people = FindObjectsByType<FairPerson>(FindObjectsSortMode.None);
        FairAmbience.ShowCrowd = audience;
    }

    private void Update()
    {
        if (player == null) return;
#if UNITY_EDITOR
        if (debugKeys && TogglePressed()) { if (!started) Begin(); else if (!ended) End(); }
#endif
        int c = cat != null ? cat.Current : 0;
        if (!started && c >= startAt && c < endAt) Begin();
        if (started && !ended && c >= endAt) End();

        if (Active) DuringShow();
        else if (ended) ComeBack();
    }

    // ------------------------------------------------------------------ empieza

    private void Begin()
    {
        started = true;
        Active = true;
        startedAt = Time.time;
        nextDrum = Time.time + 0.5f;
        FairAmbience.ShowOn = true;

        // La gente que pasea por la feria se junta frente al escenario (cada uno con su lugar).
        var rng = new System.Random(5001);
        int i = 0;
        foreach (FairWalker w in walkers)
        {
            if (w == null || !w.isActiveAndEnabled) continue;
            Vector3 pos = w.transform.position;
            if (pos.x < -60f || pos.x > 50f || pos.z < -4f || pos.z > 8f) continue; // los de la plaza y la otra calle, no
            if (w.OnDetour) w.EndDetour(); // si iba al altar, cambia de idea
            int col = i % 5, row = i / 5;
            float x = audience.x - audienceSize.x * 0.5f + (col + 0.5f) * audienceSize.x / 5f + (float)(rng.NextDouble() - 0.5) * 0.5f;
            float z = audience.z - audienceSize.y * 0.5f + (row % 4 + 0.5f) * audienceSize.y / 4f + (float)(rng.NextDouble() - 0.5) * 0.4f;
            x -= row / 4 * 1.2f; // si son muchos, mas filas para atras
            if (w.Detour(new Vector3(x, 0f, z), stage, 99999f, null)) gathered.Add(w);
            i++;
        }

        // Los vendedores y clientes del oeste se van (desaparecen cuando nadie los mira: DuringShow).
        away.Clear();
        foreach (FairPerson p in people)
        {
            if (p == null || !p.gameObject.activeSelf) continue;
            if (p.PersonRole != FairPerson.Role.Vendor && p.PersonRole != FairPerson.Role.Customer) continue;
            if (p.transform.position.x > leaveWestOf || p.GetComponent<FairTalk>() != null) continue;
            away.Add(p);
        }

        ThoughtText.Show("Arrancó el tambor del escenario. Todos se van para allá.", 4.5f);
    }

    private void DuringShow()
    {
        // Paso 52: callado (la bailarina habla): se corta lo que estaba sonando, una vez.
        if (Time.time < hushUntil)
        {
            if (!hushed && drumSources != null) foreach (AudioSource src in drumSources) if (src != null) src.Stop();
            hushed = true;
            nextDrum = hushUntil;
            return;
        }
        hushed = false;

        // El tambor: una frase atras de la otra.
        if (Time.time >= nextDrum && drums != null && drums.Length > 0 && drumSources != null && drumSources.Length > 0)
        {
            AudioSource s = drumSources[sourceIndex++ % drumSources.Length];
            AudioClip clip = drums[drumIndex++ % drums.Length];
            if (s != null && clip != null)
            {
                s.pitch = Random.Range(0.97f, 1.03f);
                s.PlayOneShot(clip);
                FairAmbience.Announce("Tambor", clip.length);
                nextDrum = Time.time + clip.length * 0.92f + Random.Range(gap.x, gap.y);
            }
        }

        // Los que se van: cuando nadie los mira.
        foreach (FairPerson p in away)
            if (p != null && p.gameObject.activeSelf && !Seen(p.transform.position + Vector3.up)) p.gameObject.SetActive(false);

        // Una vez, si el jugador anda lejos del escenario con los puestos ya solos.
        if (!saidEmpty && Time.time - startedAt > 12f && player.position.x < leaveWestOf - 4f && Gone() >= 6)
        {
            saidEmpty = true;
            ThoughtText.Show("Los puestos quedaron solos. No atiende nadie. El tambor se oye desde acá.", 5f);
        }
    }

    // ------------------------------------------------------------------ termina

    private void End()
    {
        ended = true;
        Active = false;
        FairAmbience.ShowOn = false;
        if (drumSources != null) foreach (AudioSource s in drumSources) if (s != null) s.Stop(); // se corta de golpe
        foreach (FairWalker w in gathered) if (w != null) w.EndDetour();
        gathered.Clear();
    }

    /// <summary>Despues del show, los que se fueron vuelven, otra vez sin que nadie los vea.</summary>
    private void ComeBack()
    {
        for (int i = away.Count - 1; i >= 0; i--)
        {
            FairPerson p = away[i];
            if (p == null) { away.RemoveAt(i); continue; }
            if (!p.gameObject.activeSelf && !Seen(p.transform.position + Vector3.up)) { p.gameObject.SetActive(true); away.RemoveAt(i); }
            else if (p.gameObject.activeSelf) away.RemoveAt(i);
        }
    }

    // ------------------------------------------------------------------ ayudas

    private int Gone()
    {
        int n = 0;
        foreach (FairPerson p in away) if (p != null && !p.gameObject.activeSelf) n++;
        return n;
    }

    /// <summary>Se ve en pantalla (cerca o lejos; sin contar paredes: alcanza para no verlo desaparecer).</summary>
    private bool Seen(Vector3 p)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(p);
        return v.z > 0f && v.z < 70f && v.x > -0.1f && v.x < 1.1f && v.y > -0.2f && v.y < 1.2f;
    }

#if ENABLE_INPUT_SYSTEM
    private static bool TogglePressed() => Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame;
#else
    private static bool TogglePressed() => Input.GetKeyDown(KeyCode.F6);
#endif

    private void OnGUI()
    {
        if (!DebugOverlay.Visible) return;
        GUI.Label(new Rect(10, 452, 700, 20), "show: " + (Active ? "pasando" : ended ? "terminado" : "todavía no") +
            " · juntos " + gathered.Count + " · se fueron " + Gone() + " de " + away.Count);
    }
}
