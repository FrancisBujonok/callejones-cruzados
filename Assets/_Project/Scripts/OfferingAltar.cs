using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 47: el altarcito de la feria, en el hueco de la fila norte, al lado del callejon. Tiene la
/// palabra de la feria tallada en la madera.
///
/// - La costumbre: cada tanto, alguien que pasea se desvia (FairWalker.Detour), se queda un momento
///   delante del altar, hace el gesto de dejar algo y aparece una ofrenda mas (una moneda o una
///   fruta). Nadie le pide nada al jugador.
/// - El jugador: cerca y mirandolo aparece "E - Dejar una moneda". Q pasa a otra de las cosas que
///   lleva (los premios, las mascaras, la bolita, el papelito de la adivina). Se deja una sola vez.
/// - Lo que deja no viaja al capitulo 2: se saca de FairPocket o FairPrizes. Sin la mascara, la
///   Figura aparece como siempre; sin el papelito, la frase no se cumple; sin el peluche, el pez o
///   la bolita, ese objeto no aparece tirado (FairEchoes ya lo lee asi). Una moneda no cambia nada.
/// - Al dejar algo, el personaje mira lo tallado: la palabra (FairWord) es vieja, no la escribio
///   nadie hoy.
///
/// Va en el objeto "Altar". Lo arma Callejones > Feria de dia (capitulo 1) (AtmosphereBuilder.Altar.cs).
/// </summary>
public class OfferingAltar : MonoBehaviour
{
    [Header("Lugar")]
    [Tooltip("Donde se para el que deja algo (delante del altar).")]
    [SerializeField] private Transform frontSpot;
    [SerializeField] private float promptDistance = 1.7f;

    [Header("Ofrendas")]
    [Tooltip("Las de la gente (monedas y frutas), escondidas hasta que alguien las deja.")]
    [SerializeField] private GameObject[] visitorOfferings;
    [Tooltip("Cuantas hay al empezar (las primeras de la lista).")]
    [SerializeField] private int startOfferings = 3;
    [Tooltip("Lo que puede dejar el jugador: Moneda, Peluche, Mascara, MascaraGato, Pez, Bolita, Papelito.")]
    [SerializeField] private string[] itemIds;
    [SerializeField] private GameObject[] itemModels;

    [Header("La gente")]
    [SerializeField] private Vector2 visitEvery = new Vector2(30f, 55f);
    [Tooltip("De cuan lejos puede venir alguien que pasea.")]
    [SerializeField] private float visitorRange = 14f;
    [SerializeField] private AudioSource bells;

    private Transform player;
    private Camera cam;
    private FairWalker[] walkers;
    private int nextVisitor;
    private float nextVisit;
    private int choice;
    private bool left;

    private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
    {
        { "Moneda", "una moneda" }, { "Peluche", "el peluche" }, { "Mascara", "la máscara de zorro" },
        { "MascaraGato", "la máscara de gato" }, { "Pez", "el pez en su bolsita" }, { "Bolita", "la bolita de vidrio" },
        { "Papelito", "el papelito de la adivina" },
    };

    private static readonly Dictionary<string, string> LeaveLines = new Dictionary<string, string>
    {
        { "Moneda", "Dejo una moneda, como los demás." },
        { "Peluche", "Dejo el peluche. Queda sentado, mirando la feria." },
        { "Mascara", "Dejo la máscara de zorro, boca arriba." },
        { "MascaraGato", "Dejo la máscara de gato. Se parece demasiado al del afiche." },
        { "Pez", "Dejo el pez en su bolsita. Alguien le va a dar de comer, supongo." },
        { "Bolita", "Dejo la bolita de vidrio. Rueda un poco y se queda quieta." },
        { "Papelito", "Dejo el papelito de la adivina. Lo que decía ya no es mío." },
    };

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform spot, GameObject[] visitors, int atStart, string[] ids, GameObject[] models, AudioSource bellSource)
    {
        frontSpot = spot; visitorOfferings = visitors; startOfferings = atStart;
        itemIds = ids; itemModels = models; bells = bellSource;
    }

    private void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        walkers = FindObjectsByType<FairWalker>(FindObjectsSortMode.None);
        for (int i = 0; i < visitorOfferings.Length; i++)
            if (visitorOfferings[i] != null) visitorOfferings[i].SetActive(i < startOfferings);
        nextVisitor = Mathf.Min(startOfferings, visitorOfferings.Length);
        foreach (GameObject m in itemModels) if (m != null) m.SetActive(false);
        nextVisit = Time.time + Random.Range(visitEvery.x * 0.4f, visitEvery.y * 0.6f);
    }

    private static bool Playing() => GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing;

    private void Update()
    {
        if (player == null || frontSpot == null || !Playing()) return;
        if (Time.time >= nextVisit) nextVisit = Time.time + (SendVisitor() ? Random.Range(visitEvery.x, visitEvery.y) : 5f);
        if (!Near()) return;

        if (left) { InteractPrompt.Show("Ya dejé " + FairPocket.OfferingName); return; }
        List<string> options = Options();
        if (options.Count == 0) { InteractPrompt.Show("No tengo nada para dejar"); return; }
        choice = (choice % options.Count + options.Count) % options.Count;
        string id = options[choice];
        InteractPrompt.Show("E  -  Dejar " + Names[id] + (options.Count > 1 ? "     Q  -  otra cosa" : ""));
        if (OtherPressed() && options.Count > 1) { choice++; PocketSounds.Play("Papel", 0.5f); }
        else if (UsePressed()) Leave(id);
    }

    // ------------------------------------------------------------------ el jugador

    /// <summary>Lo que lleva que puede dejar, en el orden de itemIds.</summary>
    private List<string> Options()
    {
        var list = new List<string>();
        foreach (string id in itemIds)
        {
            bool has = id == "Moneda" ? FairPocket.Coins > 0
                : id == "Peluche" || id == "Mascara" || id == "Pez" ? FairPrizes.Has(id)
                : FairPocket.HasItem(id);
            if (has && Names.ContainsKey(id)) list.Add(id);
        }
        return list;
    }

    private bool Near()
    {
        Vector3 d = frontSpot.position - player.position;
        d.y = 0f;
        if (d.magnitude > promptDistance) return false;
        Vector3 look = cam != null ? cam.transform.forward : player.forward;
        Vector3 toAltar = transform.position - player.position;
        look.y = 0f; toAltar.y = 0f;
        return Vector3.Dot(look.normalized, toAltar.normalized) > 0.6f;
    }

    private void Leave(string id)
    {
        left = true;
        if (id == "Moneda") FairPocket.Pay(1);
        else if (id == "Peluche" || id == "Mascara" || id == "Pez") FairPrizes.Remove(id);
        else FairPocket.RemoveItem(id);
        FairPocket.SetOffering(id, Names[id]);
        PocketSounds.Play(id == "Moneda" ? "Moneda" : "Papel");
        if (bells != null) { bells.volume = 0.6f; bells.Play(); }
        GameObject model = Model(id);
        if (model != null) model.SetActive(true);
        StartCoroutine(Thoughts(LeaveLines[id]));
    }

    private IEnumerator Thoughts(string first)
    {
        ThoughtText.Show(first, 4f);
        yield return new WaitForSeconds(4.3f);
        // Lo tallado: si ya conoce la palabra, la reconoce; si no, es una letra vieja.
        bool known = FairWord.Known;
        FairWord.MarkSeen();
        ThoughtText.Show(known
            ? "La misma palabra, tallada en madera vieja. Esto no lo escribió nadie hoy."
            : "En la madera hay una letra tallada. Vieja, gastada de tanto tocarla.", 5f);
    }

    private GameObject Model(string id)
    {
        for (int i = 0; i < itemIds.Length && i < itemModels.Length; i++) if (itemIds[i] == id) return itemModels[i];
        return null;
    }

    // ------------------------------------------------------------------ la gente

    /// <summary>Alguien que pasea cerca se desvia y deja algo. Devuelve si encontro a alguien.</summary>
    private bool SendVisitor()
    {
        if (walkers == null || nextVisitor >= visitorOfferings.Length) return true; // ya esta lleno: no busca mas
        // De a uno, y no mientras el jugador esta parado delante del altar.
        foreach (FairWalker w in walkers) if (w != null && w.OnDetour) return false;
        if (Vector3.Distance(player.position, frontSpot.position) < 1.6f) return false;
        FairWalker best = null;
        float bestD = visitorRange;
        foreach (FairWalker w in walkers)
        {
            if (w == null || !w.isActiveAndEnabled || w.OnDetour || w.Frozen) continue;
            float d = Vector3.Distance(w.transform.position, frontSpot.position);
            if (d < 2f || d > bestD) continue; // ni el que ya esta encima ni los lejanos
            bestD = d; best = w;
        }
        if (best == null) return false;
        // Un poco al costado del lugar del jugador, para no pararse justo donde esta el.
        Vector3 spot = frontSpot.position + frontSpot.right * Random.Range(-0.35f, 0.35f);
        return best.Detour(spot, transform.position, Random.Range(3f, 4.5f), () => VisitorArrived(best));
    }

    private void VisitorArrived(FairWalker w)
    {
        PersonRig rig = w != null ? w.GetComponent<PersonRig>() : null;
        if (rig != null) rig.Gesture("Atender", 1.67f); // el gesto de dejar algo
        StartCoroutine(PlaceLater(0.9f));
    }

    private IEnumerator PlaceLater(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (nextVisitor < visitorOfferings.Length && visitorOfferings[nextVisitor] != null)
            visitorOfferings[nextVisitor].SetActive(true);
        nextVisitor++;
        if (bells != null && player != null && Vector3.Distance(player.position, transform.position) < 12f)
        {
            bells.volume = 0.25f;
            bells.Play();
        }
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    private static bool OtherPressed() => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
    private static bool OtherPressed() => Input.GetKeyDown(KeyCode.Q);
#endif

    private void OnGUI()
    {
        if (!DebugOverlay.Visible) return;
        GUI.Label(new Rect(10, 416, 700, 20), "altar: ofrendas de la gente " + Mathf.Min(nextVisitor, visitorOfferings.Length) + " de " +
            visitorOfferings.Length + " · dejé " + (FairPocket.Offering == "" ? "nada" : FairPocket.Offering) +
            " · próxima visita en " + Mathf.Max(0f, nextVisit - Time.time).ToString("0") + " s");
    }
}
