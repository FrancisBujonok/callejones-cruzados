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
/// 5. La puerta 4B se abre con E. Paso 65: adentro hay una habitacion comun (ver abajo).
///
/// Paso 59: el 4B es un cuarto del hospedaje (temporal), no su casa. La llave esta en el mostrador
/// de la recepcion vacia (1F); sin llave la puerta no se abre. Y el miedo sin medidor: a la segunda
/// vuelta de la escalera todos los tubos se callan unos segundos, y en el 4F se callan para siempre.
///
/// Paso 65: adentro de la 4B hay un cuarto comun de hospedaje (BuildRoom4B). Al entrar, la puerta se
/// cierra sola (tiene resorte, como en los hoteles) y el zumbido de los tubos de afuera queda tapado.
/// Con E cerca de la puerta, de los dos lados, se abre y se cierra. Por ahora da al 4F de siempre.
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
    // Paso 63: mas rojo y un poco mas fuerte (con el color nuevo de la escena, el rojo viejo se veia azul)
    [SerializeField] private Color revealLight = new Color(1f, 0.32f, 0.22f);
    [SerializeField] private float revealIntensity = 0.55f;

    [Header("La puerta 4B")]
    [SerializeField] private Transform goalDoor;       // la bisagra
    [SerializeField] private float doorReach = 1.8f;

    [Header("La luz de la 4B (Paso 62)")]
    [SerializeField] private Light doorLight;   // se prende cuando aparece el 4F

    [Header("La llave (Paso 59)")]
    [SerializeField] private Transform key;            // la llave 4B sobre el mostrador
    [SerializeField] private float keyReach = 1.7f;

    [Header("La habitacion (Paso 65)")]
    [SerializeField] private Bounds room;              // el cuarto 4B, para saber si estas adentro
    [SerializeField] private AudioSource doorSound;    // el resorte, el golpe y el pestillo
    [SerializeField] private float muffled = 0.25f;    // cuanto se oyen los tubos con la puerta cerrada

    [Header("Los callejones (Paso 67)")]
    [SerializeField] private Transform alleyDoor;        // la bisagra de la copia de la 4B, en el callejon
    [SerializeField] private Bounds alleyRoom;           // la copia de la habitacion
    [SerializeField] private AudioSource alleyDoorSound;
    [SerializeField] private Vector3 alleyOffset;        // de la habitacion real a la copia
    [SerializeField] private GameObject alleyWithDoor;   // la pared con la puerta (y su luz)
    [SerializeField] private GameObject alleyWithoutDoor;// la misma pared, lisa
    [SerializeField] private Vector3 alleyDoorPoint;     // el centro de la puerta, del lado del callejon
    [SerializeField] private Vector3 lockedDoorPoint;    // la puerta cerrada del fondo (con campanitas)

    [Header("Tiempos")]
    [SerializeField] private float signalAfter = 4f;

    private Transform player;
    private CharacterController body;
    private bool signal, said3, said5, revealed, hinted, opened;
    private bool hasKey, keyHinted, sawReception, saidHere, noKeyHinted;
    private AudioSource[] hums;   // el zumbido de cada tubo (Edificio_Fluorescente)
    private float[] humVolumes;
    private float silence = 1f, muffle = 1f;   // Paso 65: los dos multiplican el volumen de los tubos

    // Paso 65: la puerta despues de abrirla la primera vez
    private Quaternion closedRot, openRot;
    private Vector3 doorCenter;
    private bool doorOpen, doorMoving, enteredRoom, closedOnce;
    private float closeTimer;
    private bool inAlley, doorGone, sawGone;
    private float unseenDoor;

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

        var all = new System.Collections.Generic.List<AudioSource>();
        foreach (AudioSource a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a.clip != null && a.clip.name == "Edificio_Fluorescente") all.Add(a);
        hums = all.ToArray();
        humVolumes = new float[hums.Length];
        for (int i = 0; i < hums.Length; i++) humVolumes[i] = hums[i].volume;

        if (goalDoor != null)
        {
            closedRot = goalDoor.localRotation;
            openRot = closedRot * Quaternion.Euler(0f, 95f, 0f); // hacia adentro (-Z)
            doorCenter = goalDoor.TransformPoint(new Vector3(0.5f, 0f, 0f));
        }
    }

    /// <summary>La hora del celular en el capitulo 3: desde las 22:40, un minuto cada 20 segundos.</summary>
    public static string Clock()
    {
        int minutes = 22 * 60 + 40 + Mathf.FloorToInt(Time.timeSinceLevelLoad / 20f);
        minutes %= 24 * 60;
        return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
    }

    /// <summary>En que nivel esta el jugador: 0 = 1F, 1 = 2F, 2 = 3F, 3 = 5F, 4 = 6F (3 m cada uno).</summary>
    // Paso 63: lo que necesita BuildingScares (los sustos)
    public bool HasKey => hasKey;
    public bool Revealed => revealed;
    public bool DoorOpened => opened;
    public int PlayerLevel => player != null ? Level() : -1;
    /// <summary>Todos los tubos se callan 'hold' segundos y vuelven.</summary>
    public void Hush(float hold) => StartCoroutine(Silence(hold));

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
        if (signal && !saidHere && Time.timeSinceLevelLoad >= signalAfter + 6f)
        {
            saidHere = true;
            ThoughtText.Show("Es acá. El hospedaje está en el cuarto piso.", 3.5f);
        }

        int lvl = Level();
        if (!hasKey && key != null && lvl == 0)
        {
            Vector3 k = key.position - player.position;
            k.y = 0f;
            if (!sawReception && k.magnitude < 3.2f)
            {
                sawReception = true;
                ThoughtText.Show("No hay nadie. Dejaron la llave en el mostrador, como decía el mail.", 4f);
            }
            if (k.magnitude < keyReach)
            {
                if (!keyHinted) { keyHinted = true; ThoughtText.Show("Llave 4B. [E]", 2.5f); }
                if (UsePressed())
                {
                    hasKey = true;
                    key.gameObject.SetActive(false);
                    ThoughtText.ShowNow("La 4B. Las otras tres llaves siguen colgadas.", 3.5f);
                }
            }
        }

        int level = Level();
        if (level == 2 && !said3) { said3 = true; MamaChat.Trigger("c3_piso", 2f); }
        if (level == 3 && !said5)
        {
            said5 = true;
            ThoughtText.Show("Del 3 al 5. No hay cuarto piso. Y mi cuarto es el 4B.", 4.5f);
        }

        // Paso 65: va antes que la primera apertura, para que la misma E no abra y cierre a la vez
        if (opened && goalDoor != null) UpdateRoom(level);
        UpdateHums();

        if (revealed && !opened && goalDoor != null)
        {
            Vector3 d = goalDoor.position - player.position;
            d.y = 0f;
            bool near = d.magnitude < doorReach && level == 2;
            if (!near) noKeyHinted = false;
            if (near && !hasKey)
            {
                if (!noKeyHinted) { noKeyHinted = true; ThoughtText.Show("No tengo la llave. Quedó en la recepción.", 3f); }
            }
            else
            {
                if (near && !hinted) { hinted = true; ThoughtText.Show("4B. [E]", 3f); }
                if (near && UsePressed()) StartCoroutine(OpenDoor());
            }
        }
    }

    public void OnLooped(int count)
    {
        if (count == 1)
        {
            ThoughtText.Show("¿Otra vez el cinco?", 3f);
            MamaChat.Trigger("c3_mira", 1f);
            TubeReact.Pulse(player.position, 6f, TubeReact.Kind.Blink, 0.6f);   // Paso 72
        }
        else
        {
            ThoughtText.Show("Bajé. Estoy seguro de que bajé.", 3.5f);
            StartCoroutine(Silence(4f)); // los tubos se callan todos juntos
            TubeReact.Pulse(player.position, 8f, TubeReact.Kind.Out);           // Paso 72: y se apagan
        }
    }

    public void OnReveal()
    {
        if (revealed) return;
        revealed = true;
        foreach (Renderer r in floorPlates) if (r != null) r.sharedMaterial = plate4F;
        if (doorLight != null) doorLight.enabled = true; // lo unico calido del 4F
        for (int i = 0; i < doorPlates.Length && i < doorPlates4F.Length; i++)
            if (doorPlates[i] != null) doorPlates[i].sharedMaterial = doorPlates4F[i];
        foreach (Light l in floorLights)
            if (l != null)
            {
                l.color = revealLight;
                l.intensity = revealIntensity;
                var hum = l.GetComponent<AudioSource>();
                if (hum != null) hum.Stop(); // en el 4F los tubos no zumban
            }
        // Paso 72: la galeria se enciende de rojo de a un tubo, desde donde estas
        if (player != null) TubeReact.Pulse(player.position, 14f, TubeReact.Kind.Wave);
        MamaChat.AddMine("Llegué.", Clock());
        MamaChat.Trigger("c3_dormi", 5f);
    }

    /// <summary>Todos los zumbidos bajan a cero, esperan y vuelven (los que siguen sonando).</summary>
    private IEnumerator Silence(float hold)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { silence = 1f - t; yield return null; }
        silence = 0f;
        yield return new WaitForSeconds(hold);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f) { silence = t; yield return null; }
        silence = 1f;
    }

    /// <summary>Paso 65: el volumen de los tubos = el normal x el silencio de la escalera x la puerta cerrada.</summary>
    private void UpdateHums()
    {
        if (hums == null) return;
        bool shut = opened && !doorOpen && room.Contains(player.position);
        muffle = Mathf.MoveTowards(muffle, shut ? muffled : 1f, Time.deltaTime * 2f);
        for (int i = 0; i < hums.Length; i++) if (hums[i] != null) hums[i].volume = humVolumes[i] * silence * muffle;
    }

    /// <summary>
    /// Paso 65: la habitacion. Al entrar por primera vez, un pensamiento. Si estas adentro y lejos de
    /// la puerta, el resorte la cierra. Con E cerca de la puerta (de los dos lados) se abre o se cierra.
    /// </summary>
    private void UpdateRoom(int level)
    {
        if (inAlley) UpdateAlley();
        if (doorGone) return;
        bool inside = room.Contains(player.position);
        if (inside && !enteredRoom)
        {
            enteredRoom = true;
            ThoughtText.Show("Una pieza común.", 3f);
        }
        if (doorMoving) return;

        Vector3 d = player.position - doorCenter;
        d.y = 0f;
        if (doorOpen && inside && d.magnitude > 1.3f)
        {
            closeTimer += Time.deltaTime;
            if (closeTimer > 1.2f) { closeTimer = 0f; StartCoroutine(MoveDoor(false)); }
        }
        else closeTimer = 0f;

        // parado en el marco, la puerta no se cierra (lo atravesaria)
        bool inFrame = Mathf.Abs(d.z) < 0.45f && Mathf.Abs(d.x) < 0.65f;
        if ((level == 2 || inAlley) && d.magnitude < doorReach && UsePressed() && !(doorOpen && inFrame))
        {
            // Paso 67: la primera vez que la abris desde adentro (despues de que se cerro con vos
            // adentro), la puerta ya no da al 4F: da a un callejon
            if (!doorOpen && inside && closedOnce && !inAlley && alleyDoor != null) GoToAlley();
            StartCoroutine(MoveDoor(!doorOpen));
        }
    }

    /// <summary>
    /// Paso 67: el jugador pasa a la copia de la habitacion, que esta en los callejones. Las dos son
    /// identicas y la puerta esta cerrada, asi que no se nota (es el mismo truco que StairLoop). Desde
    /// ahora la puerta, el cuarto y el sonido de la puerta son los de la copia.
    /// </summary>
    private void GoToAlley()
    {
        inAlley = true;
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.position += alleyOffset;
        if (cc != null) cc.enabled = true;
        Physics.SyncTransforms();
        goalDoor = alleyDoor;
        room = alleyRoom;
        doorSound = alleyDoorSound;
        closedRot = goalDoor.localRotation;
        openRot = closedRot * Quaternion.Euler(0f, 95f, 0f);
        doorCenter = goalDoor.TransformPoint(new Vector3(0.5f, 0f, 0f));
    }

    /// <summary>
    /// Paso 67: afuera, en el callejon. Cuando te alejas de la puerta y la perdes de vista, ya no
    /// esta: en su lugar queda la pared lisa. Si despues miras donde estaba, el personaje lo dice.
    /// (Paso 68: la puerta del fondo con campanitas ya no es cosa de este script: es una PortalDoor.)
    /// </summary>
    private void UpdateAlley()
    {
        Vector3 toDoor = alleyDoorPoint - player.position; toDoor.y = 0f;
        if (!doorGone)
        {
            bool far = toDoor.magnitude > 3.2f && !room.Contains(player.position);
            unseenDoor = far && !CanSee(alleyDoorPoint) ? unseenDoor + Time.deltaTime : 0f;
            if (unseenDoor > 0.4f)
            {
                doorGone = true;
                if (alleyWithDoor != null) alleyWithDoor.SetActive(false);
                if (alleyWithoutDoor != null) alleyWithoutDoor.SetActive(true);
            }
        }
        else if (!sawGone && toDoor.magnitude < 9.5f && CanSee(alleyDoorPoint))
        {
            sawGone = true;
            ThoughtText.Show("Estaba acá. La puerta estaba acá.", 3.5f);
        }

    }

    /// <summary>El punto esta en pantalla y no hay nada en el medio.</summary>
    private bool CanSee(Vector3 point)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(point);
        if (v.z <= 0f || v.x < -0.05f || v.x > 1.05f || v.y < -0.05f || v.y > 1.05f) return false;
        Vector3 from = cam.transform.position, dir = point - from;
        return !Physics.Raycast(from, dir.normalized, dir.magnitude - 0.15f, ~0, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Paso 67: lo que arma la herramienta de editor para los callejones.</summary>
    public void SetAlley(Transform door, Bounds copy, AudioSource sound, Vector3 offset, GameObject withDoor, GameObject withoutDoor, Vector3 doorPoint, Vector3 lockedPoint)
    {
        alleyDoor = door; alleyRoom = copy; alleyDoorSound = sound; alleyOffset = offset;
        alleyWithDoor = withDoor; alleyWithoutDoor = withoutDoor; alleyDoorPoint = doorPoint; lockedDoorPoint = lockedPoint;
    }

    private IEnumerator MoveDoor(bool open)
    {
        doorMoving = true;
        Quaternion from = goalDoor.localRotation, to = open ? openRot : closedRot;
        // mientras se mueve, que no empuje al jugador (el collider vuelve al terminar)
        Collider doorCol = goalDoor.GetComponentInChildren<Collider>();
        if (doorCol != null) doorCol.enabled = false;
        if (!open && doorSound != null) doorSound.Play();
        float seconds = open ? 1.6f : 1.0f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            // abrir: suave; cerrar: el resorte la acelera hasta el golpe
            float k = open ? t * t * (3f - 2f * t) : t * t;
            goalDoor.localRotation = Quaternion.Slerp(from, to, k);
            yield return null;
        }
        goalDoor.localRotation = to;
        if (doorCol != null) doorCol.enabled = true;
        doorOpen = open;
        doorMoving = false;
        if (!open && !closedOnce && room.Contains(player.position))
        {
            closedOnce = true;
            yield return new WaitForSeconds(3f);
            ThoughtText.Show("Cama, ventilador, una tele. Nada raro.", 3.5f);
        }
    }

    private IEnumerator OpenDoor()
    {
        opened = true;
        ThoughtText.ShowNow("La llave entra. Gira.", 3f);
        yield return MoveDoor(true);
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Renderer[] plates, Material p4, Renderer[] doors, Material[] doors4, Light[] lights, Transform door, Transform keyOnDesk)
    {
        floorPlates = plates; plate4F = p4; doorPlates = doors; doorPlates4F = doors4; floorLights = lights; goalDoor = door;
        key = keyOnDesk;
    }

    /// <summary>Paso 62: la luz arriba de la 4B. Lo usa la herramienta de editor.</summary>
    public void SetDoorLight(Light light)
    {
        doorLight = light;
    }

    /// <summary>Paso 65: la habitacion y el sonido de la puerta. Lo usa la herramienta de editor.</summary>
    public void SetRoom(Bounds roomBounds, AudioSource closeSound)
    {
        room = roomBounds;
        doorSound = closeSound;
    }
}
