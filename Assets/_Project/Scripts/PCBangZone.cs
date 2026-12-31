using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 81: el PC bang (cyber coreano de madrugada, 무인: sin nadie que atienda). Lo que pasa adentro:
///
/// 1. Cuarenta y cuatro computadoras prendidas en la pantalla de inicio de sesion. Solo la 44, en la
///    primera fila, esta abierta: tiene un chat con "엄마" (mama). Cuando te acercas, ella empieza a escribir,
///    mensaje por mensaje. Al final te pide que le escribas algo: con E contestas "estoy bien" y ella
///    cierra con la frase del capitulo: "Ahora si. Dormi." Entonces todas las pantallas dicen lo mismo.
/// 2. En la fila 2 alguien escribe rapido en un teclado. Cuando te acercas, para, y la silla gira sola
///    un poco, como si recien se hubiera levantado.
/// 3. La computadora 27 muestra su camara: el pasillo de atras tuyo... y vos no salis. Si te quedas
///    mirando, en la pantalla aparece alguien parado atras tuyo. Atras no hay nadie (esta en una capa
///    que la camara del jugador no dibuja).
/// 4. Paso 86: las camperas con la capucha puesta parecen gente sentada, y no hay nadie adentro. El ranking
///    de horas tiene primera a mama, 44 dias conectada. En la caja de objetos perdidos vibran todos los
///    celulares: llama mama. Cuando le contestas en la 44, el ranking la marca desconectada, los celulares
///    se apagan y las capuchas se inclinan, como si se quedaran dormidas.
///
/// Inspiracion: Kairo (Kiyoshi Kurosawa) y Serial Experiments Lain: lo que pasa adentro de las
/// pantallas. La espalda encapuchada que no es quien crees es la de Don't Look Now (Nicolas Roeg, 1973). Lo arma AtmosphereBuilder.BuildingPCBang.cs.
/// </summary>
public class PCBangZone : MonoBehaviour
{
    public const int GhostLayer = 30;                    // la capa que solo ve la camara de la 27

    [Header("Zona")]
    [SerializeField] private Vector3 zoneSize = new Vector3(18f, 4f, 20f);
    [SerializeField] private AudioSource ambience;

    [Header("La 44 (el chat)")]
    [SerializeField] private Renderer chatScreen;
    [SerializeField] private Material[] chatFrames;      // 16 cuadros (texturas_pcbang.py)
    [SerializeField] private Vector3 chatSeat;           // donde te paras para leer
    [SerializeField] private AudioSource ping, keys;
    [SerializeField] private Renderer[] screens;         // las otras 43
    [SerializeField] private Material loginMat, sleepMat;

    [Header("El que escribia (fila 2)")]
    [SerializeField] private AudioSource typing;
    [SerializeField] private Transform typingChair;

    [Header("La 27 (la camara)")]
    [SerializeField] private Transform camPoint;
    [SerializeField] private Renderer camScreen;
    [SerializeField] private Vector3 camSeat;
    [SerializeField] private GameObject ghost;

    [Header("Paso 86: las camperas, el ranking y los celulares")]
    [SerializeField] private Transform[] hoods;          // las capuchas (giran desde la nuca)
    [SerializeField] private Renderer rankScreen;
    [SerializeField] private Material rankOffline;
    [SerializeField] private GameObject phoneScreens;
    [SerializeField] private AudioSource buzz;
    [SerializeField] private ParticleSystem[] steams;    // los fideos humeantes

    private bool saidCoat, phonesOff;
    private Transform player;
    private bool inside, chatStarted, waitingReply, replied, typingStopped, ghostShown, ghostDone, saidInvisible;
    private float nearReplyTime, chairSpin, nearCam;
    private Camera webcam;
    private RenderTexture camRT;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Vector3 size, AudioSource amb, Renderer chat, Material[] frames, Vector3 seat44, AudioSource pingSound, AudioSource keysSound,
                      Renderer[] others, Material login, Material sleep)
    {
        zoneSize = size; ambience = amb; chatScreen = chat; chatFrames = frames; chatSeat = seat44; ping = pingSound; keys = keysSound;
        screens = others; loginMat = login; sleepMat = sleep;
    }

    /// <summary>Lo usa la herramienta de editor: el teclado de la fila 2 y la camara de la 27.</summary>
    public void SetupPresence(AudioSource typingSound, Transform chair, Transform cameraPoint, Renderer screen27, Vector3 seat27, GameObject figure)
    {
        typing = typingSound; typingChair = chair; camPoint = cameraPoint; camScreen = screen27; camSeat = seat27; ghost = figure;
    }

    /// <summary>Lo usa la herramienta de editor (Paso 86).</summary>
    public void SetupUneasy(Transform[] coatHoods, Renderer ranking, Material offline, GameObject phones, AudioSource phoneBuzz, ParticleSystem[] noodleSteam)
    {
        hoods = coatHoods; rankScreen = ranking; rankOffline = offline; phoneScreens = phones; buzz = phoneBuzz; steams = noodleSteam;
    }

    private void Start()
    {
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        if (Camera.main != null) Camera.main.cullingMask &= ~(1 << GhostLayer);   // el de atras no se ve
        if (ghost != null) ghost.SetActive(false);
        Show(0);
        MakeWebcam();
    }

    private void Update()
    {
        if (player == null) return;
        bool nowInside = new Bounds(transform.position, zoneSize).Contains(player.position);
        if (nowInside != inside)
        {
            if (nowInside) ZoneWeather.On(this, new Color(0.26f, 0.27f, 0.41f), new Color(0.27f, 0.27f, 0.38f), new Color(0.18f, 0.17f, 0.23f), new Color(0.03f, 0.03f, 0.06f), 0.02f);   // la penumbra azul de las pantallas
            else ZoneWeather.Off(this);
            if (buzz != null && !phonesOff) { if (nowInside) buzz.Play(); else buzz.Stop(); }
            if (nowInside) { if (ambience != null) ambience.Play(); if (typing != null && !typingStopped) typing.Play(); }
            else { if (ambience != null) ambience.Stop(); if (typing != null) typing.Stop(); }
        }
        inside = nowInside;
        if (!inside) { if (webcam != null) webcam.enabled = false; return; }

        Chat();
        Typing();
        Webcam();
        Coats();
    }

    // ------------------------------------------------------------------ Paso 86: las camperas

    private void Coats()
    {
        if (saidCoat || hoods == null) return;
        foreach (Transform h in hoods)
            if (h != null && Flat(player.position - h.position).magnitude < 1.5f)
            {
                saidCoat = true;
                ThoughtText.Show("Creí que era alguien. Es una campera.", 3.2f);
                return;
            }
    }

    /// <summary>Mama se desconecta: el ranking, los celulares, los fideos y las capuchas que se inclinan.</summary>
    private IEnumerator Asleep()
    {
        if (rankScreen != null && rankOffline != null) rankScreen.sharedMaterial = rankOffline;
        phonesOff = true;
        if (phoneScreens != null) phoneScreens.SetActive(false);
        if (buzz != null) buzz.Stop();
        if (steams != null) foreach (ParticleSystem p in steams) if (p != null) p.Stop();
        if (hoods == null) yield break;
        var from = new Quaternion[hoods.Length];
        for (int i = 0; i < hoods.Length; i++) if (hoods[i] != null) from[i] = hoods[i].localRotation;
        for (float t = 0f; t < 5f; t += Time.deltaTime)
        {
            for (int i = 0; i < hoods.Length; i++)                 // una despues de la otra
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - i * 0.25f) / 2.2f));
                if (hoods[i] != null) hoods[i].localRotation = from[i] * Quaternion.Euler(0f, 0f, 42f * k);   // el frente es -X
            }
            yield return null;
        }
    }

    // ------------------------------------------------------------------ el chat de la 44

    private void Show(int frame)
    {
        if (chatScreen != null && chatFrames != null && frame < chatFrames.Length) chatScreen.sharedMaterial = chatFrames[frame];
    }

    private void Chat()
    {
        float d = Flat(player.position - chatSeat).magnitude;
        if (!chatStarted && d < 4.5f) { chatStarted = true; StartCoroutine(MomWrites()); }
        if (!waitingReply || replied) return;
        if (d < 1.5f)
        {
            nearReplyTime += Time.deltaTime;
            if (nearReplyTime > 7f) { nearReplyTime = -30f; ThoughtText.Show("Podría contestarle.", 2.8f); }
            if (UsePressed()) { replied = true; StartCoroutine(Reply()); }
        }
    }

    private IEnumerator MomWrites()
    {
        for (int i = 1; i <= 8; i++)
        {
            Show(i);
            if (i % 2 == 0 && ping != null) ping.Play();              // mensaje nuevo
            yield return new WaitForSeconds(i % 2 == 1 ? 1.6f : 2.6f); // escribiendo... / el mensaje
        }
        waitingReply = true;
    }

    private IEnumerator Reply()
    {
        if (keys != null) keys.Play();
        for (int i = 9; i <= 12; i++) { Show(i); yield return new WaitForSeconds(0.4f); }
        Show(13);
        yield return new WaitForSeconds(1.6f);
        Show(14);
        yield return new WaitForSeconds(2f);
        Show(15);
        if (ping != null) ping.Play();
        yield return new WaitForSeconds(2.2f);
        // todas las pantallas dicen lo mismo
        if (screens != null) foreach (Renderer r in screens) if (r != null && r != camScreen) r.sharedMaterial = sleepMat;
        ThoughtText.Show("Todas las pantallas dicen lo mismo.", 3.2f);
        StartCoroutine(Asleep());                                      // Paso 86
        yield return new WaitForSeconds(5f);
        for (int k = 0; k < 3; k++)                                    // parpadean y vuelven
        {
            SetAll(loginMat); yield return new WaitForSeconds(0.08f);
            SetAll(sleepMat); yield return new WaitForSeconds(0.12f);
        }
        SetAll(loginMat);
    }

    private void SetAll(Material m)
    {
        if (screens == null) return;
        foreach (Renderer r in screens) if (r != null && r != camScreen) r.sharedMaterial = m;
    }

    // ------------------------------------------------------------------ el teclado de la fila 2

    private void Typing()
    {
        if (typingChair != null && chairSpin > 1f)                      // la silla gira y se frena
        {
            typingChair.Rotate(0f, chairSpin * Time.deltaTime, 0f, Space.World);
            chairSpin = Mathf.Lerp(chairSpin, 0f, Time.deltaTime * 0.9f);
        }
        if (typingStopped || typing == null) return;
        if (Flat(player.position - typing.transform.position).magnitude < 2.8f)
        {
            typingStopped = true;
            typing.Stop();
            chairSpin = 140f;
            ThoughtText.Show("Alguien estaba escribiendo acá. La silla todavía gira.", 3.4f);
        }
    }

    // ------------------------------------------------------------------ la camara de la 27

    private void MakeWebcam()
    {
        if (camPoint == null || camScreen == null) return;
        camRT = new RenderTexture(192, 108, 16) { filterMode = FilterMode.Point, name = "CamaraPC27" };
        var go = new GameObject("CamaraPC27");
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(camPoint.position, camPoint.rotation);
        webcam = go.AddComponent<Camera>();
        webcam.targetTexture = camRT;
        webcam.fieldOfView = 55f;
        webcam.nearClipPlane = 0.1f;
        webcam.farClipPlane = 30f;
        webcam.depth = -5f;
        webcam.enabled = false;
        var m = new Material(camScreen.sharedMaterial);
        m.SetTexture("_BaseMap", camRT);
        m.SetTexture("_EmissionMap", camRT);
        m.SetColor("_EmissionColor", Color.white * 2.2f);              // la imagen de la camara es oscura
        camScreen.sharedMaterial = m;
    }

    private void Webcam()
    {
        if (webcam == null) return;
        float d = Flat(player.position - camSeat).magnitude;
        webcam.enabled = d < 4f;                                       // solo se dibuja de cerca
        if (ghostDone || ghost == null) return;
        if (d < 1.4f) nearCam += Time.deltaTime; else if (!ghostShown) nearCam = 0f;
        if (!saidInvisible && nearCam > 1f) { saidInvisible = true; ThoughtText.Show("Es una cámara. Se ve el pasillo. Yo no salgo.", 3f); }
        if (!ghostShown && nearCam > 4.5f) { ghostShown = true; ghost.SetActive(true); }
        if (ghostShown && d > 2.5f)                                    // te fuiste: ya no esta
        {
            ghostDone = true;
            ghost.SetActive(false);
            ThoughtText.Show("En la pantalla había alguien atrás mío.", 3.2f);
        }
    }

    private void OnDestroy()
    {
        if (camRT != null) camRT.Release();
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.4f);
        Gizmos.DrawWireCube(transform.position, zoneSize);
        Gizmos.DrawWireSphere(chatSeat, 1.5f);
        Gizmos.DrawWireSphere(camSeat, 1.4f);
    }
}
