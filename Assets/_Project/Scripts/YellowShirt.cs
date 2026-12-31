using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 89: la remerita amarilla, el cierre del hilo.
///
/// 1. Da vueltas en la secadora de la lavanderia. Mientras no encontraste bastantes rastros (o no recorriste
///    todo), la secadora sigue andando y no se abre.
/// 2. Despues se frena sola. Con E la sacas: tiene una chapita cosida, "SI ME PIERDO, 4B". Es una maigo-fuda
///    (迷子札), la placa con sus datos que llevaban los chicos en el Japon de Edo por si se perdian.
/// 3. Mamá escribe. Las pisadas dejan de esconderse y caminan al lado tuyo (LittleSteps.WalkWithYou).
/// 4. En la 4B, la remerita queda colgada y hay unas pantuflas chiquitas al lado de las tuyas.
///
/// Quien es no se dice nunca: los mensajes de mamá (MamaChat, "c3_remera" y "c3_muchacho") lo dejan pensar.
/// Lo arma AtmosphereBuilder.BuildingShirt.cs.
/// </summary>
public class YellowShirt : MonoBehaviour
{
    [SerializeField] private LittleSteps steps;
    [SerializeField] private PortalNetwork network;
    [SerializeField] private int needed = 4;                  // cuantos rastros hacen falta

    [Header("La secadora")]
    [SerializeField] private Transform dryer;
    [SerializeField] private Washer spin;
    [SerializeField] private AudioSource spinSound;
    [SerializeField] private Renderer drum;
    [SerializeField] private Material emptyDrum;
    [SerializeField] private AudioSource ending, opening, jingle;
    [SerializeField] private Bounds laundry;
    [SerializeField] private float reach = 2.1f;               // hasta el centro de la maquina (el frente queda 40 cm antes)

    [Header("La remerita en la mano y en casa")]
    [SerializeField] private Transform inHand;                // el frente del modelo es -X
    [SerializeField] private Vector3 tagAt;                   // donde esta la chapita, en el modelo
    [SerializeField] private GameObject atHome;
    [SerializeField] private Bounds home;

    private const float CloseScale = 2f;

    private Transform player;
    private FirstPersonController fpc;
    private float inLaundry;
    private bool stopped, hinted, triedEarly, arrived;

    /// <summary>La tenes: la usan PortalNetwork (deja abrir la 4B) y BedEnding ("Llegamos").</summary>
    public bool Taken { get; private set; }

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(LittleSteps little, PortalNetwork net, Transform machine, Renderer glass, Material empty, AudioSource end, AudioSource open, AudioSource tagSound, Bounds laundryBox)
    {
        steps = little; network = net; dryer = machine; drum = glass; emptyDrum = empty; ending = end; opening = open; jingle = tagSound; laundry = laundryBox;
        spin = machine.GetComponent<Washer>();
        spinSound = machine.GetComponentInChildren<AudioSource>();
    }

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void SetupHands(Transform shirt, Vector3 tag, GameObject homeMarks, Bounds homeBox)
    {
        inHand = shirt; tagAt = tag; atHome = homeMarks; home = homeBox;
    }

    private void Start()
    {
        fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        if (inHand != null) inHand.gameObject.SetActive(false);
        if (atHome != null) atHome.SetActive(false);
    }

    private void Update()
    {
        if (player == null) return;
        if (Taken)
        {
            if (!arrived && home.Contains(player.position)) Arrive();
            return;
        }
        bool inside = laundry.Contains(player.position);
        inLaundry = inside ? inLaundry + Time.deltaTime : 0f;
        if (!inside) return;

        bool ready = steps.Found >= needed || network.ReadyForEnd;
        if (!stopped && ready && inLaundry > 5f) StopDryer();

        Vector3 d = player.position - dryer.position; d.y = 0f;
        if (d.magnitude > reach) return;
        if (stopped && !hinted) { hinted = true; ThoughtText.Show("La secadora terminó. [E]", 3f); }
        if (!UsePressed()) return;
        if (stopped) StartCoroutine(Take());
        else if (!triedEarly) { triedEarly = true; ThoughtText.Show("Está andando. No se abre.", 2.8f); }
    }

    private void StopDryer()
    {
        stopped = true;
        if (spin != null) spin.enabled = false;
        if (spinSound != null) spinSound.Stop();
        if (ending != null) ending.Play();
    }

    /// <summary>La saca, la mira de cerca y lee la chapita. Dura unos nueve segundos; con E se corta antes.</summary>
    private IEnumerator Take()
    {
        Taken = true;
        fpc.enabled = false;
        if (opening != null) opening.Play();
        yield return new WaitForSeconds(0.6f);
        if (drum != null) drum.sharedMaterial = emptyDrum;
        ThoughtText.ShowNow("Una remerita. Está seca. Tibia.", 3f);

        inHand.SetParent(Camera.main.transform, false);
        inHand.localRotation = Quaternion.LookRotation(Vector3.left);
        inHand.gameObject.SetActive(true);
        Vector3 below = new Vector3(0f, -0.42f, 0.46f), whole = new Vector3(0f, -0.02f, 0.46f);
        // la chapita en el medio de la pantalla. No se puede acercar mas de 30 cm (ahi la camara corta), asi que en vez
        // de acercarla se agranda: al doble de tamaño y al doble de distancia se ve igual
        Vector3 close = new Vector3(tagAt.z, -tagAt.y + 0.012f, 0.215f) * CloseScale;
        yield return Move(below, whole, 1f, 1f, 0.8f);
        yield return Hold(2.6f);
        if (jingle != null) jingle.Play();
        ThoughtText.ShowNow("Tiene una chapita cosida.", 2.6f);
        yield return Move(whole, close, 1f, CloseScale, 0.9f);
        yield return Hold(3.4f);
        ThoughtText.ShowNow("El 4B es mi pieza.", 3f);
        yield return Move(close, below, CloseScale, 1f, 0.7f);
        inHand.gameObject.SetActive(false);
        fpc.enabled = true;

        MamaChat.Trigger("c3_remera", 9f);
        yield return new WaitForSeconds(2.6f);
        ThoughtText.Show("Bueno. Vamos.", 2.8f);
        steps.WalkWithYou();
    }

    private IEnumerator Move(Vector3 from, Vector3 to, float size, float newSize, float seconds)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            float k = t * t * (3f - 2f * t);
            inHand.localPosition = Vector3.Lerp(from, to, k);
            inHand.localScale = Vector3.one * Mathf.Lerp(size, newSize, k);
            yield return null;
        }
        inHand.localPosition = to;
        inHand.localScale = Vector3.one * newSize;
    }

    private IEnumerator Hold(float seconds)
    {
        Vector3 at = inHand.localPosition;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            inHand.localPosition = at + new Vector3(0f, Mathf.Sin(Time.time * 1.6f) * 0.0015f, 0f);   // la mano respira
            if (t > 0.8f && UsePressed()) yield break;
            yield return null;
        }
    }

    /// <summary>La pieza: ya llegaron los dos.</summary>
    private void Arrive()
    {
        arrived = true;
        steps.StopWalking();
        ThoughtText.Show("Llegamos.", 3f);
        MamaChat.Trigger("c3_muchacho", 7f);
    }

    /// <summary>Lo llama PortalNetwork cuando va a abrir la 4B (asi se ve desde el otro lado de la puerta).</summary>
    public void PrepareHome()
    {
        if (atHome != null) atHome.SetActive(Taken);
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif
}
