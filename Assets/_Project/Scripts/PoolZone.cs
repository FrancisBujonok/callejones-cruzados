using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 78: la pileta de la escuela. Todo lo que pasa en esa zona:
///
/// 1. El clima: mientras estas adentro (o una puerta abierta da a la pileta), la noche del resto del
///    capitulo se cambia por un atardecer nublado: niebla gris, luz de cielo cubierto, la luna apagada.
///    Al salir vuelve todo como estaba.
/// 2. Las puertas: la primera vez que llegas, las dos (la de la escuela y el porton) quedan con llave.
///    La llave del porton esta en el desague de la pileta chica, que esta vacia. Brilla un poco.
///    Al agarrarla se abren las dos, para siempre.
/// 3. La presencia (no ataca nunca): una silueta negra parada en el banco de largada 4, de espaldas.
///    Desaparece si la dejas de mirar un momento, o si te acercas sin mirarla; si te acercas
///    mirandola, el reflector parpadea y en ese instante ya no esta. Despues quedan pisadas mojadas
///    del banco al vestuario. Un silbato a los 25 s. Al agarrar la llave: algo cae al agua y suena el
///    timbre de la escuela.
/// 4. Paso 85. Una pelota flota en el agua y te acompaña: va a la par tuya por el borde y frena cuando
///    frenas. Despues de agarrar la llave ya no esta: pica tres veces al lado del porton (es la guia para
///    salir, sin flechas) y te espera ahi, mojada. Los muñequitos de la ducha se hamacan con el viento y
///    el unico que tiene cara gira despacio para mirarte.
///
/// Inspiracion: la pileta de la escuela de The Mimic (Roblox, capitulo 1), por la sensacion de lugar
/// vacio; la figura que desaparece cuando no la miras es de los Weeping Angels (Doctor Who) y del
/// "Slender" que solo esta en el borde de la vista. La pelota mojada que vuelve es la de The Changeling
/// (Peter Medak, 1980). Lo arma AtmosphereBuilder.BuildingPool.cs.
/// </summary>
public class PoolZone : MonoBehaviour
{
    [Header("Zona y clima")]
    [SerializeField] private Vector3 zoneSize = new Vector3(52f, 14f, 36f);  // centrada en este objeto
    [SerializeField] private Light cloudLight;                               // el cielo cubierto
    [SerializeField] private Color fogColor = new Color(0.27f, 0.28f, 0.3f);
    [SerializeField] private float fogDensity = 0.011f;
    [SerializeField] private Color skyColor = new Color(0.29f, 0.3f, 0.34f);
    [SerializeField] private Color equatorColor = new Color(0.25f, 0.26f, 0.27f);
    [SerializeField] private Color groundColor = new Color(0.13f, 0.13f, 0.12f);

    [Header("Puertas y llave")]
    [SerializeField] private PortalDoor schoolDoor;
    [SerializeField] private PortalDoor gate;
    [SerializeField] private GameObject padlock;
    [SerializeField] private Transform key;
    [SerializeField] private Light keyGlint;
    [SerializeField] private float keyReach = 1.7f;

    [Header("Presencia")]
    [SerializeField] private GameObject silhouette;
    [SerializeField] private GameObject footprints;
    [SerializeField] private Light flood;                                    // el reflector
    [SerializeField] private AudioSource ambience, whistle, splash, bell, keySound;

    [Header("Paso 85: la pelota y los muñequitos")]
    [SerializeField] private Transform ball;
    [SerializeField] private Vector2 ballRange;                              // hasta donde llega (x del mundo)
    [SerializeField] private Vector3 ballGateSpot;                           // donde aparece despues
    [SerializeField] private GameObject ballPuddle;
    [SerializeField] private AudioSource ballBounce;
    [SerializeField] private Transform[] dolls;                              // cuelgan de su origen
    [SerializeField] private int facedDoll;                                  // el que tiene cara

    private Transform player;
    private Camera cam;
    private Vector3 ballRest;
    private float ballSpeed;
    private bool ballAtGate, saidBall;
    private Light moon;
    private PortalDoor[] doors;
    private bool inside, weatherOn, everArrived, keyTaken, gone, saidSomeone, hinted, vanishing;
    private float arrivedAt, lookAway;
    private bool seen;

    // lo que habia antes de cambiar el clima
    private UnityEngine.Rendering.AmbientMode oldMode;
    private Color oldSky, oldEquator, oldGround, oldAmbient, oldFog;
    private float oldDensity;
    private bool oldMoon;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Vector3 size, Light sky, PortalDoor door, PortalDoor exitGate, GameObject lockObj, Transform keyObj, Light glint,
                      GameObject figure, GameObject steps, Light reflector, AudioSource amb, AudioSource whistleSound,
                      AudioSource splashSound, AudioSource bellSound, AudioSource keyPick)
    {
        zoneSize = size; cloudLight = sky; schoolDoor = door; gate = exitGate; padlock = lockObj; key = keyObj; keyGlint = glint;
        silhouette = figure; footprints = steps; flood = reflector;
        ambience = amb; whistle = whistleSound; splash = splashSound; bell = bellSound; keySound = keyPick;
    }

    /// <summary>Lo usa la herramienta de editor (Paso 85).</summary>
    public void SetupUneasy(Transform floatingBall, Vector2 xRange, Vector3 gateSpot, GameObject puddle, AudioSource bounce, Transform[] hanging, int withFace)
    {
        ball = floatingBall; ballRange = xRange; ballGateSpot = gateSpot; ballPuddle = puddle; ballBounce = bounce; dolls = hanging; facedDoll = withFace;
    }

    private void Start()
    {
        if (ball != null) ballRest = ball.position;
        if (ballPuddle != null) ballPuddle.SetActive(false);
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        cam = Camera.main;
        doors = FindObjectsByType<PortalDoor>(FindObjectsSortMode.None);
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && l != cloudLight) moon = l;
        if (cloudLight != null) cloudLight.enabled = false;
        if (footprints != null) footprints.SetActive(false);
    }

    private void Update()
    {
        if (player == null) return;
        bool nowInside = new Bounds(transform.position, zoneSize).Contains(player.position);
        if (nowInside && !inside) Enter();
        if (!nowInside && inside && ambience != null) ambience.Stop();
        inside = nowInside;

        bool wantWeather = inside || DoorLooksHere();
        if (wantWeather && !weatherOn) WeatherOn();
        if (!wantWeather && weatherOn) WeatherOff();

        if (!inside) return;
        Silhouette();
        Key();
        Ball();
        Dolls();
        if (!keyTaken && !hinted && Time.time - arrivedAt > 90f)
        {
            hinted = true;
            ThoughtText.Show("La pileta chica está vacía. Algo brilla en el fondo.", 3.5f);
        }
    }

    // ------------------------------------------------------------------ llegar

    private void Enter()
    {
        if (ambience != null && !ambience.isPlaying) ambience.Play();
        if (everArrived) return;
        everArrived = true;
        arrivedAt = Time.time;
        // la primera vez, las dos puertas quedan con llave hasta encontrarla
        if (schoolDoor != null) schoolDoor.SetLocked(true, "Se cerró sola. Tiene que haber otra salida.");
        if (gate != null) gate.SetLocked(true, "El portón tiene candado. La llave tiene que estar por acá.");
        StartCoroutine(PlayLater(whistle, 25f));
    }

    private bool DoorLooksHere()
    {
        if (doors == null) return false;
        foreach (PortalDoor d in doors)
        {
            PortalDoor t = d.Target;
            if (t != null && (t == schoolDoor || t == gate) && d != schoolDoor && d != gate) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ el clima

    private void WeatherOn()
    {
        weatherOn = true;
        oldMode = RenderSettings.ambientMode;
        oldSky = RenderSettings.ambientSkyColor; oldEquator = RenderSettings.ambientEquatorColor;
        oldGround = RenderSettings.ambientGroundColor; oldAmbient = RenderSettings.ambientLight;
        oldFog = RenderSettings.fogColor; oldDensity = RenderSettings.fogDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = skyColor;
        RenderSettings.ambientEquatorColor = equatorColor;
        RenderSettings.ambientGroundColor = groundColor;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        if (moon != null) { oldMoon = moon.enabled; moon.enabled = false; }
        if (cloudLight != null) cloudLight.enabled = true;
    }

    private void WeatherOff()
    {
        weatherOn = false;
        RenderSettings.ambientMode = oldMode;
        RenderSettings.ambientSkyColor = oldSky; RenderSettings.ambientEquatorColor = oldEquator;
        RenderSettings.ambientGroundColor = oldGround; RenderSettings.ambientLight = oldAmbient;
        RenderSettings.fogColor = oldFog; RenderSettings.fogDensity = oldDensity;
        if (moon != null) moon.enabled = oldMoon;
        if (cloudLight != null) cloudLight.enabled = false;
    }

    private void OnDisable()
    {
        if (weatherOn) WeatherOff();
    }

    // ------------------------------------------------------------------ la silueta

    private void Silhouette()
    {
        if (gone || vanishing || silhouette == null || cam == null) return;
        Vector3 to = silhouette.transform.position + Vector3.up * 1.2f - cam.transform.position;
        float dist = to.magnitude;
        float angle = Vector3.Angle(cam.transform.forward, to);
        bool inView = angle < 45f;
        if (angle < 25f && dist < 45f) seen = true;

        if (dist < 7f && inView) { StartCoroutine(Blackout()); return; }   // te acercaste mirandola
        if (dist < 16f && !inView) { Vanish(); return; }                   // te acercaste sin mirarla
        lookAway = seen && angle > 60f ? lookAway + Time.deltaTime : 0f;
        if (lookAway > 1.5f) Vanish();                                      // la viste y miraste a otro lado
    }

    private IEnumerator Blackout()
    {
        vanishing = true;
        float cloud = cloudLight != null ? cloudLight.intensity : 0f;
        if (flood != null) flood.enabled = false;
        if (cloudLight != null) cloudLight.intensity = cloud * 0.25f;
        yield return new WaitForSeconds(0.18f);
        Vanish();
        yield return new WaitForSeconds(0.12f);
        if (flood != null) flood.enabled = true;
        if (cloudLight != null) cloudLight.intensity = cloud;
        vanishing = false;
    }

    private void Vanish()
    {
        gone = true;
        silhouette.SetActive(false);
        if (footprints != null) footprints.SetActive(true);
    }

    // ------------------------------------------------------------------ la llave

    private void Key()
    {
        // cerca del banco 4, despues de que no esta mas
        if (gone && !saidSomeone && silhouette != null &&
            Vector3.Distance(player.position, silhouette.transform.position) < 3f)
        {
            saidSomeone = true;
            ThoughtText.Show("Había alguien. Estoy seguro.", 3f);
        }
        if (keyTaken || key == null) return;
        if (keyGlint != null)
        {
            float p = Mathf.Repeat(Time.time, 3f) / 3f;
            keyGlint.intensity = 0.15f + 0.9f * Mathf.Pow(Mathf.Sin(p * Mathf.PI), 8f);
        }
        if (Vector3.Distance(player.position, key.position) < keyReach && UsePressed()) TakeKey();
    }

    private void TakeKey()
    {
        keyTaken = true;
        key.gameObject.SetActive(false);
        if (keyGlint != null) keyGlint.enabled = false;
        if (keySound != null) keySound.Play();
        ThoughtText.Show("La llave del portón. Estaba en el desagüe.", 3.2f);
        if (schoolDoor != null) schoolDoor.SetLocked(false, null);
        if (gate != null) gate.SetLocked(false, null);
        if (padlock != null) padlock.SetActive(false);
        StartCoroutine(PlayLater(splash, 2.2f));
        StartCoroutine(PlayLater(bell, 5.5f));
        StartCoroutine(SayLater("Algo cayó al agua.", 3.6f));
        StartCoroutine(BallToGate(9f));
    }

    // ------------------------------------------------------------------ Paso 85: la pelota y los muñequitos

    private void Ball()
    {
        if (ball == null) return;
        if (ballAtGate)
        {
            ball.position = ballGateSpot;                                    // se vuelve a poner cada frame (Unity 6)
            if (!saidBall && Vector3.Distance(player.position, ballGateSpot) < 3f)
            {
                saidBall = true;
                ThoughtText.Show("La pelota estaba en el agua. Está mojada.", 3.2f);
            }
            return;
        }
        // va a la par tuya por su carril: arranca y frena de a poco
        Vector3 p = ball.position;
        float dx = Mathf.Clamp(player.position.x, ballRange.x, ballRange.y) - p.x;
        float want = Mathf.Abs(dx) < 0.35f ? 0f : Mathf.Clamp(dx * 0.6f, -1.1f, 1.1f);
        ballSpeed = Mathf.MoveTowards(ballSpeed, want, Time.deltaTime * 0.7f);
        p.x += ballSpeed * Time.deltaTime;
        p.y = ballRest.y + Mathf.Sin(Time.time * 1.1f) * 0.015f;
        p.z = ballRest.z + Mathf.Sin(Time.time * 0.37f) * 0.12f;
        ball.position = p;
        ball.Rotate(Vector3.forward, -ballSpeed * Time.deltaTime / 0.14f * Mathf.Rad2Deg * 0.35f, Space.World);
    }

    private IEnumerator BallToGate(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (ball == null) yield break;
        ballAtGate = true;
        if (ballPuddle != null) ballPuddle.SetActive(true);
        if (ballBounce != null && inside) ballBounce.Play();
    }

    private void Dolls()
    {
        if (dolls == null) return;
        for (int i = 0; i < dolls.Length; i++)
        {
            Transform d = dolls[i];
            if (d == null) continue;
            float a = (Mathf.PerlinNoise(Time.time * 0.5f, i * 2.7f) - 0.5f) * 26f;
            float b = (Mathf.PerlinNoise(i * 5.1f, Time.time * 0.4f) - 0.5f) * 18f;
            float yaw = d.eulerAngles.y;
            if (i == facedDoll)                                             // el modelo mira a -X con yaw 0
            {
                Vector3 to = player.position - d.position; to.y = 0f;
                if (to.sqrMagnitude > 0.05f)
                    yaw = Mathf.MoveTowardsAngle(yaw, Quaternion.LookRotation(Vector3.Cross(Vector3.up, to.normalized)).eulerAngles.y, Time.deltaTime * 35f);
            }
            d.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(a, 0f, b);
        }
    }

    private IEnumerator PlayLater(AudioSource s, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (s != null && inside) s.Play();
    }

    private IEnumerator SayLater(string line, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (inside) ThoughtText.Show(line, 2.8f);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.6f, 0.7f, 0.8f, 0.4f);
        Gizmos.DrawWireCube(transform.position, zoneSize);
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif
}
