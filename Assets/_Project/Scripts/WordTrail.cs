using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 46: la palabra va cambiando de lugar, al ritmo del gato (CatTrail):
///
///   1. En las cosas (antes de la segunda aparicion del gato): esta escrita con marcador encima
///      de los afiches del gato (WordMark). Al ver el segundo, el personaje cree que es como le
///      dicen al gato ahi.
///   2. En la gente (segunda y tercera aparicion): cada tanto, alguien cerca la dice en voz baja
///      mirando hacia el callejon, y el de al lado mira para el mismo lado. A la segunda vez que la
///      escucha, el personaje cambia de idea: no es como le dicen al gato.
///   3. A el (cuarta aparicion, con el gato en la boca del callejon): un vendedor se la dice a el,
///      amable, como quien da indicaciones. El personaje cree que se la estan diciendo a el.
///
/// Lo que cree queda en FairWord (y en el bolsillo). Nunca se confirma nada.
/// La gente con la que se habla (FairTalk) tambien la puede decir: SayFrom.
///
/// Pruebas (solo en el editor): F8 hace que alguien cerca la diga ya. F1 muestra en que tramo esta.
/// Va en el objeto "LaPalabra". Lo arma Callejones > Feria de dia (capitulo 1) (AtmosphereBuilder.Word.cs).
/// </summary>
public class WordTrail : MonoBehaviour
{
    public static WordTrail Instance { get; private set; }

    [Header("Referencias")]
    [SerializeField] private CatTrail cat;
    [Tooltip("La boca del callejon: hacia donde miran los que dicen la palabra.")]
    [SerializeField] private Vector3 alleyMouth = new Vector3(8.5f, 1.5f, 12f);
    [Tooltip("Las voces: 0 hombre, 1 mujer, 2 senora, 3 nene, 4 susurro de hombre, 5 susurro de mujer.")]
    [SerializeField] private AudioClip[] voices;
    [Tooltip("Dos fuentes 3D: se ponen en la cabeza del que habla.")]
    [SerializeField] private AudioSource[] mouths;

    [Header("En la gente (tramo 2)")]
    [SerializeField] private Vector2 everySeconds = new Vector2(16f, 28f);
    [SerializeField] private Vector2 distance = new Vector2(2.5f, 9f);

    [Header("A el (tramo 3)")]
    [Tooltip("A cuantos metros tiene que estar el vendedor.")]
    [SerializeField] private float vendorDistance = 6f;

    [Header("Pruebas")]
    [SerializeField] private bool debugKeys = true;

    private Transform player;
    private Camera cam;
    private FairPerson[] people;
    private float nextMurmur;
    private int mouthIndex;
    private bool toldToPlayer;
    private Coroutine thoughts;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(CatTrail trail, Vector3 mouth, AudioClip[] voiceClips, AudioSource[] sources)
    {
        cat = trail; alleyMouth = mouth; voices = voiceClips; mouths = sources;
    }

    /// <summary>En que tramo esta: 0 en las cosas, 1 en la gente, 2 a el.</summary>
    public int Stage
    {
        get
        {
            if (cat == null) return 0;
            int c = cat.Current, last = cat.Count - 1;
            if (c >= last) return 2;
            return c >= 1 ? 1 : 0;
        }
    }

    private void Awake() { Instance = this; }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        people = FindObjectsByType<FairPerson>(FindObjectsSortMode.None);
        nextMurmur = Time.time + Random.Range(everySeconds.x * 0.5f, everySeconds.y * 0.5f);
    }

    private static bool Playing() => GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing;

    private void Update()
    {
        if (player == null || !Playing()) return;
#if UNITY_EDITOR
        if (debugKeys && DebugPressed()) { Murmur(true); return; }
#endif
        int stage = Stage;
        if (stage == 1 && Time.time >= nextMurmur)
        {
            // Si no encontro a nadie cerca, vuelve a probar pronto.
            nextMurmur = Time.time + (Murmur(false) ? Random.Range(everySeconds.x, everySeconds.y) : 3f);
        }
        // Paso 52: si la bailarina ya se la dijo (idea 2), el vendedor no la repite.
        else if (stage == 2 && !toldToPlayer && FairWord.Idea < 2)
        {
            TellPlayer();
        }
    }

    // ------------------------------------------------------------------ 1. en las cosas

    /// <summary>El jugador miro de cerca una palabra escrita (WordMark).</summary>
    public void NoticeMark(WordMark mark)
    {
        FairWord.MarkSeen();
        if (FairWord.MarksSeen == 1)
        {
            Think(FairWord.Heard
                ? "Alguien escribió algo encima del afiche del gato. Como lo que dijeron: «{palabra}»."
                : "Alguien escribió algo con marcador encima del afiche del gato. Una letra que no conozco.");
        }
        else if (FairWord.MarksSeen == 2 && FairWord.Idea < 0)
        {
            FairWord.SetIdea(0);
            Think("Está escrita en todos los afiches del gato.", FairWord.Ideas[0]);
        }
    }

    // ------------------------------------------------------------------ 2. en la gente

    /// <summary>
    /// Alguien cerca (no un vendedor) la dice en voz baja mirando el callejon; el de al lado mira
    /// para el mismo lado. Devuelve si encontro a alguien.
    /// </summary>
    private bool Murmur(bool force)
    {
        FairPerson speaker = Pick(p => p.PersonRole != FairPerson.Role.Vendor && p.PersonRole != FairPerson.Role.Drummer,
            distance.x, distance.y, 0.25f);
        if (speaker == null)
        {
            if (!force) return false;
            speaker = Pick(p => true, 0f, 20f, -2f);
            if (speaker == null) return false;
        }

        speaker.LookAtPoint(alleyMouth, 4f);
        // El de al lado (a menos de 2.5 m) tambien mira, un poco despues.
        FairPerson other = null;
        float best = 2.5f;
        foreach (FairPerson p in people)
        {
            if (p == null || p == speaker || !p.isActiveAndEnabled) continue;
            float d = Vector3.Distance(p.transform.position, speaker.transform.position);
            if (d < best) { best = d; other = p; }
        }
        if (other != null) StartCoroutine(LookLater(other, 0.6f));

        Say(speaker.transform, Random.value < 0.5f ? 4 : 5, 0.75f);
        FairWord.MarkHeard();

        if (FairWord.TimesHeard == 1 || (FairWord.Idea < 1 && !saidFirstMurmur))
        {
            saidFirstMurmur = true;
            Think(FairWord.Seen
                ? "Dijeron «{palabra}» mirando para allá. Lo mismo que estaba escrito en los afiches."
                : "Alguien dijo algo en voz baja, mirando para allá. Sonó como «{palabra}».");
        }
        else if (FairWord.Idea < 1)
        {
            FairWord.SetIdea(1);
            Think("Otra vez «{palabra}». Y otra vez mirando para el mismo lado.", FairWord.Ideas[1]);
        }
        return true;
    }

    private bool saidFirstMurmur;

    private IEnumerator LookLater(FairPerson p, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (p != null) p.LookAtPoint(alleyMouth, 3f);
    }

    // ------------------------------------------------------------------ 3. a el

    private void TellPlayer()
    {
        FairPerson vendor = Pick(p => p.PersonRole == FairPerson.Role.Vendor, 0f, vendorDistance, 0.3f);
        if (vendor == null)
        {
            // Si va derecho al callejon sin pasar por un puesto: cualquiera que este cerca de la boca.
            Vector3 flat = player.position - alleyMouth; flat.y = 0f;
            if (flat.magnitude > 9f) return;
            vendor = Pick(p => true, 0f, 12f, -2f);
            if (vendor == null) return;
        }
        toldToPlayer = true;
        vendor.LookAtPoint(player.position + Vector3.up * 0.6f, 5f);
        PersonRig rig = vendor.GetComponent<PersonRig>();
        if (rig != null && !rig.IsSeated) rig.Gesture("Saludar", 2f);
        Say(vendor.transform, Random.value < 0.5f ? 0 : 1, 1f);
        FairWord.MarkHeard();
        FairWord.SetIdea(2);
        Think("Un vendedor me la dice a mí: «{palabra}». Amable, como quien indica el camino.", FairWord.Ideas[2]);
    }

    // ------------------------------------------------------------------ la voz

    /// <summary>Alguien dice la palabra (lo usa FairTalk). voice -1: segun el nombre.</summary>
    public static void SayFrom(Transform speaker, int voice, float reach = 1.5f)
    {
        if (Instance == null || speaker == null) return;
        if (voice < 0) voice = Mathf.Abs(speaker.name.GetHashCode()) % 2; // hombre o mujer
        Instance.Say(speaker, voice, 1f, reach);
        FairWord.MarkHeard();
    }

    /// <summary>
    /// 'reach': hasta cuantos metros se oye a todo volumen (Paso 52: la bailarina habla desde el
    /// escenario con 8; el resto, con 1,5 como siempre).
    /// </summary>
    private void Say(Transform speaker, int voice, float volume, float reach = 1.5f)
    {
        if (voices == null || voices.Length == 0 || mouths == null || mouths.Length == 0) return;
        AudioSource mouth = mouths[mouthIndex++ % mouths.Length];
        if (mouth == null) return;
        PersonRig rig = speaker.GetComponent<PersonRig>();
        Vector3 head = rig != null && rig.Head != null ? rig.Head.position : speaker.position + Vector3.up * 1.55f;
        mouth.transform.position = head;
        mouth.minDistance = reach;
        mouth.maxDistance = Mathf.Max(14f, reach * 4f);
        mouth.pitch = Random.Range(0.96f, 1.04f);
        mouth.PlayOneShot(voices[Mathf.Clamp(voice, 0, voices.Length - 1)], volume);
    }

    // ------------------------------------------------------------------ ayudas

    /// <summary>
    /// La persona mas cercana que cumple 'ok', entre minD y maxD metros, que este adelante del
    /// jugador (minDot: 1 = justo adelante, -1 = cualquier lado) y no tenga un objeto en el medio.
    /// </summary>
    private FairPerson Pick(System.Predicate<FairPerson> ok, float minD, float maxD, float minDot)
    {
        if (people == null) return null;
        Vector3 look = cam != null ? cam.transform.forward : player.forward;
        look.y = 0f; look.Normalize();
        FairPerson best = null;
        float bestD = maxD;
        foreach (FairPerson p in people)
        {
            if (p == null || !p.isActiveAndEnabled || !ok(p)) continue;
            Vector3 to = p.transform.position - player.position;
            to.y = 0f;
            float d = to.magnitude;
            if (d < minD || d > bestD) continue;
            if (d > 0.01f && Vector3.Dot(look, to / d) < minDot) continue;
            bestD = d; best = p;
        }
        return best;
    }

    /// <summary>Muestra una o dos lineas de pensamiento, una despues de la otra.</summary>
    private void Think(string first, string second = null)
    {
        if (thoughts != null) StopCoroutine(thoughts);
        thoughts = StartCoroutine(ThinkLines(FairWord.Format(first), FairWord.Format(second)));
    }

    private IEnumerator ThinkLines(string first, string second)
    {
        ThoughtText.Show(first, 4.2f);
        if (string.IsNullOrEmpty(second)) yield break;
        yield return new WaitForSeconds(4.4f);
        ThoughtText.Show(second, 4.5f);
        PocketView.Flash(2.5f); // la idea nueva queda anotada
    }

#if ENABLE_INPUT_SYSTEM
    private static bool DebugPressed() => Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame;
#else
    private static bool DebugPressed() => Input.GetKeyDown(KeyCode.F8);
#endif

    private void OnGUI()
    {
        if (!DebugOverlay.Visible) return;
        GUI.Label(new Rect(10, 398, 700, 20), "palabra: tramo " + (Stage + 1) + " de 3 · vista " + FairWord.MarksSeen +
            " · escuchada " + FairWord.TimesHeard + " · idea " + FairWord.Idea + (toldToPlayer ? " · ya se la dijeron" : ""));
    }
}
