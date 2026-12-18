using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 57 (capitulo 3, prototipo): lo que pasa en el edificio.
///
/// 1. Al llegar a la calle vuelve la señal (cuatro rayitas, para siempre): lo que estaba
///    "Enviando…" o "No enviado" sale de golpe, y mamá contesta "¡Por fin!".
/// 2. En el 3F mamá pregunta en qué piso era. En el 5F el personaje se da cuenta de que no hay 4.
/// 3. Bajando del 5F, la escalera vuelve al 5F (StairLoop). La primera vez, mamá escribe
///    "Mirá bien los números." sin que nadie le pregunte nada.
/// 4. A la tercera bajada el 3F es el 4F: carteles y puertas cambian, la luz baja, y aparece en el
///    celular un mensaje tuyo que no escribiste: "Llegué." (Entregado).
/// 5. La puerta 4B se abre con E. Ahi termina el prototipo.
///
/// Tambien lleva la hora del celular (desde las 22:40) y le dice a PhoneView que los mensajes los
/// maneja este script (PhoneView.ExternalEvents). Lo arma AtmosphereBuilder.Building.cs.
/// </summary>
public class BuildingDirector : MonoBehaviour
{
    [Header("El 3F que pasa a ser el 4F")]
    [SerializeField] private Renderer[] floorPlates;   // los carteles "3F"
    [SerializeField] private Material plate4F;
    [SerializeField] private Renderer[] doorPlates;    // 3A, 3B, 3C, 3D
    [SerializeField] private Material[] doorPlates4F;  // 4A, 4B, 4C, 4D (mismo orden)
    [SerializeField] private Light[] floorLights;      // las luces de la galeria del 3F
    [SerializeField] private Color revealLight = new Color(1f, 0.55f, 0.4f);
    [SerializeField] private float revealIntensity = 0.35f;

    [Header("La puerta 4B")]
    [SerializeField] private Transform goalDoor;       // la bisagra
    [SerializeField] private float doorReach = 1.8f;

    [Header("Tiempos")]
    [SerializeField] private float signalAfter = 4f;

    private Transform player;
    private CharacterController body;
    private bool signal, said3, said5, revealed, hinted, opened;

    private void Awake()
    {
        PhoneView.ExternalEvents = true;
        PhoneView.ClockOverride = Clock;
    }

    private void OnDestroy()
    {
        PhoneView.ExternalEvents = false;
        PhoneView.ClockOverride = null;
    }

    private void Start()
    {
        var c = FindFirstObjectByType<FirstPersonController>();
        if (c != null) { player = c.transform; body = c.GetComponent<CharacterController>(); }
    }

    /// <summary>La hora del celular en el capitulo 3: desde las 22:40, un minuto cada 20 segundos.</summary>
    public static string Clock()
    {
        int minutes = 22 * 60 + 40 + Mathf.FloorToInt(Time.timeSinceLevelLoad / 20f);
        minutes %= 24 * 60;
        return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
    }

    /// <summary>En que nivel esta el jugador: 0 = 1F, 1 = 2F, 2 = 3F, 3 = 5F, 4 = 6F (3 m cada uno).</summary>
    private int Level()
    {
        float feet = body != null ? body.bounds.min.y : player.position.y - 1f;
        return Mathf.FloorToInt((feet + 0.6f) / 3f);
    }

    private void Update()
    {
        if (player == null) return;
        if (GameFlow.Instance != null && GameFlow.Instance.Current != GameFlow.State.Playing) return;

        if (!signal && Time.timeSinceLevelLoad >= signalAfter)
        {
            signal = true;
            MamaChat.Chapter3Signal();
            MamaChat.Trigger("c3_porfin", 1.5f);
            ThoughtText.Show("Señal. Cuatro rayitas.", 3f);
        }

        int level = Level();
        if (level == 2 && !said3) { said3 = true; MamaChat.Trigger("c3_piso", 2f); }
        if (level == 3 && !said5)
        {
            said5 = true;
            ThoughtText.Show("Del 3 al 5. No hay cuarto piso. Y el departamento es el 4B.", 4.5f);
        }

        if (revealed && !opened && goalDoor != null)
        {
            Vector3 d = goalDoor.position - player.position;
            d.y = 0f;
            bool near = d.magnitude < doorReach && level == 2;
            if (near && !hinted) { hinted = true; ThoughtText.Show("4B. [E]", 3f); }
            if (near && UsePressed()) StartCoroutine(OpenDoor());
        }
    }

    public void OnLooped(int count)
    {
        if (count == 1)
        {
            ThoughtText.Show("¿Otra vez el cinco?", 3f);
            MamaChat.Trigger("c3_mira", 1f);
        }
        else ThoughtText.Show("Bajé. Estoy seguro de que bajé.", 3.5f);
    }

    public void OnReveal()
    {
        if (revealed) return;
        revealed = true;
        foreach (Renderer r in floorPlates) if (r != null) r.sharedMaterial = plate4F;
        for (int i = 0; i < doorPlates.Length && i < doorPlates4F.Length; i++)
            if (doorPlates[i] != null) doorPlates[i].sharedMaterial = doorPlates4F[i];
        foreach (Light l in floorLights)
            if (l != null) { l.color = revealLight; l.intensity = revealIntensity; }
        MamaChat.AddMine("Llegué.", Clock());
        MamaChat.Trigger("c3_dormi", 5f);
    }

    private IEnumerator OpenDoor()
    {
        opened = true;
        ThoughtText.ShowNow("La llave entra. Gira.", 3f);
        Quaternion from = goalDoor.localRotation, to = from * Quaternion.Euler(0f, 95f, 0f); // hacia adentro (-Z)
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
        {
            goalDoor.localRotation = Quaternion.Slerp(from, to, t * t * (3f - 2f * t));
            yield return null;
        }
        goalDoor.localRotation = to;
        yield return new WaitForSeconds(2.5f);
        ThoughtText.Show("(Fin del prototipo del capítulo 3.)", 5f);
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Renderer[] plates, Material p4, Renderer[] doors, Material[] doors4, Light[] lights, Transform door)
    {
        floorPlates = plates; plate4F = p4; doorPlates = doors; doorPlates4F = doors4; floorLights = lights; goalDoor = door;
    }
}
