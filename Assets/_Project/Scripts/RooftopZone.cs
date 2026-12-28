using System.Collections;
using UnityEngine;

/// <summary>
/// Paso 80: la azotea. Un techo de edificio de Taipei/Hong Kong, de noche, entre carteles de neon.
/// Es el lugar para respirar del capitulo, y la unica forma de irse es justamente esa:
///
/// 1. Al llegar, la puerta por la que entraste (la casilla de la escalera) queda trabada.
/// 2. La otra casilla tiene una escalera que baja un piso hasta una puerta ("RF"). Esa puerta da...
///    a la azotea otra vez: salis por la casilla por la que llegaste. Cada vuelta cambia algo: falta una
///    prenda en la soga, se apaga un cartel de neon, y alguien que fuma en otra terraza esta mas cerca.
/// 3. El lazo se corta cuando paras: sentarte frente a la ciudad (quedarte quieto cerca de la silla,
///    mirando hacia afuera) unos segundos. La ciudad se oye mas bajo, sube el viento, suenan unas
///    campanitas, los carteles vuelven a prender y el que fumaba ya no esta. Desde ahi la escalera
///    lleva a otro lugar, como cualquier puerta.
///
/// Inspiracion: las azoteas de Chungking Express y Fallen Angels (Wong Kar-wai) y de Tsai Ming-liang;
/// la escalera que vuelve es la de P.T. (Kojima), pero aca no se rompe con miedo sino quedandose quieto.
/// Lo arma AtmosphereBuilder.BuildingRooftop.cs.
/// </summary>
public class RooftopZone : MonoBehaviour
{
    [Header("Zona y clima")]
    [SerializeField] private Vector3 zoneSize = new Vector3(24f, 8f, 20f);   // centrada en este objeto
    [SerializeField] private Color fogColor = new Color(0.14f, 0.1f, 0.12f);
    [SerializeField] private float fogDensity = 0.009f;
    [SerializeField] private Color skyColor = new Color(0.16f, 0.12f, 0.18f);
    [SerializeField] private Color equatorColor = new Color(0.15f, 0.11f, 0.11f);
    [SerializeField] private Color groundColor = new Color(0.06f, 0.05f, 0.05f);
    [SerializeField] private Light cityGlow;                                  // luz baja y naranja, solo en la zona

    [Header("Las puertas")]
    [SerializeField] private PortalDoor arrivalDoor;      // la casilla por la que llegas
    [SerializeField] private PortalDoor stairDoor;        // la de abajo de la escalera ("RF")

    [Header("Respirar")]
    [SerializeField] private Vector3 breathSpot;          // al lado de la silla
    [SerializeField] private Vector3 outward = Vector3.forward;   // hacia la ciudad
    [SerializeField] private float breathSeconds = 8f;
    [SerializeField] private AudioSource city, wind, release;

    [Header("Lo que cambia en cada vuelta")]
    [SerializeField] private GameObject[] laundry;        // se va una prenda por vuelta
    [SerializeField] private Transform[] laundrySway;     // las que se mueven con el viento
    [SerializeField] private GameObject[] neons;          // se apaga un cartel por vuelta (con su luz)
    [SerializeField] private Transform smoker;            // el que fuma en otra terraza
    [SerializeField] private Vector3[] smokerSpots;       // cada vez mas cerca

    private Transform player;
    private Camera cam;
    private bool inside, weatherOn, everArrived, released, saidChair;
    private int loops;
    private float lastY, still;
    private Vector3 lastPos;
    private PortalDoor[] doors;

    private UnityEngine.Rendering.AmbientMode oldMode;
    private Color oldSky, oldEquator, oldGround, oldFog;
    private float oldDensity;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Vector3 size, Light glow, PortalDoor arrival, PortalDoor stairs, Vector3 spot, Vector3 toCity,
                      AudioSource citySound, AudioSource windSound, AudioSource releaseSound)
    {
        zoneSize = size; cityGlow = glow; arrivalDoor = arrival; stairDoor = stairs; breathSpot = spot; outward = toCity;
        city = citySound; wind = windSound; release = releaseSound;
    }

    /// <summary>Lo usa la herramienta de editor: lo que cambia con cada vuelta.</summary>
    public void SetupChanges(GameObject[] clothes, Transform[] sway, GameObject[] signs, Transform smokerFigure, Vector3[] spots)
    {
        laundry = clothes; laundrySway = sway; neons = signs; smoker = smokerFigure; smokerSpots = spots;
    }

    private void Start()
    {
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) { player = fpc.transform; lastPos = player.position; lastY = player.position.y; }
        cam = Camera.main;
        doors = FindObjectsByType<PortalDoor>(FindObjectsSortMode.None);
        if (cityGlow != null) cityGlow.enabled = false;
        if (stairDoor != null && arrivalDoor != null) stairDoor.SetFixedTarget(arrivalDoor);   // la escalera vuelve
        PlaceSmoker();
    }

    private void Update()
    {
        if (player == null) return;
        bool nowInside = new Bounds(transform.position, zoneSize).Contains(player.position);
        if (nowInside && !inside) Enter();
        if (!nowInside && inside) Leave();
        inside = nowInside;

        bool wantWeather = inside || DoorLooksHere();
        if (wantWeather && !weatherOn) WeatherOn();
        if (!wantWeather && weatherOn) WeatherOff();

        Sway();
        if (inside)
        {
            Loop();
            Breathe();
            if (smoker != null && smoker.gameObject.activeSelf)          // el que fuma te mira
            {
                Vector3 d = player.position - smoker.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) smoker.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, d.normalized));
            }
        }
        lastY = player.position.y;
        lastPos = player.position;
    }

    private void Enter()
    {
        if (city != null) city.Play();
        if (wind != null) { wind.volume = 0.1f; wind.Play(); }
        if (everArrived) return;
        everArrived = true;
        if (arrivalDoor != null && !released) arrivalDoor.SetLocked(true, "No abre. Del otro lado ya no hay escalera.");
    }

    private void Leave()
    {
        if (city != null) city.Stop();
        if (wind != null) wind.Stop();
    }

    // ------------------------------------------------------------------ la vuelta por la escalera

    private void Loop()
    {
        if (released || arrivalDoor == null) return;
        // el salto del portal es de un frame: recien estabas abajo de la escalera y ahora estas afuera de la casilla
        bool wasDown = lastY < transform.position.y - 0.5f;                // en el techo y = 1.05; abajo, -1.35
        bool nowAtArrival = Vector3.Distance(player.position, arrivalDoor.Arrival.position + Vector3.up) < 1.6f;
        if (!wasDown || !nowAtArrival) return;
        loops++;
        if (laundry != null && loops - 1 < laundry.Length && laundry[loops - 1] != null) laundry[loops - 1].SetActive(false);
        if (neons != null && loops - 1 < neons.Length && neons[loops - 1] != null) neons[loops - 1].SetActive(false);
        PlaceSmoker();
        string[] lines =
        {
            "Bajé un piso. Y estoy arriba otra vez.",
            "Otra vez la azotea. Falta una remera en la soga.",
            "No es la escalera. Soy yo, que no paro.",
            "Hay una silla mirando la ciudad.",
        };
        ThoughtText.Show(lines[Mathf.Min(loops - 1, lines.Length - 1)], 3.4f);
    }

    private void PlaceSmoker()
    {
        if (smoker == null || smokerSpots == null || smokerSpots.Length == 0) return;
        smoker.position = smokerSpots[Mathf.Min(loops, smokerSpots.Length - 1)];
    }

    // ------------------------------------------------------------------ respirar

    private void Breathe()
    {
        if (released) return;
        Vector3 flat = player.position - breathSpot; flat.y = 0f;
        bool near = flat.magnitude < 1.6f;
        if (near && !saidChair && loops == 0)
        {
            saidChair = true;
            ThoughtText.Show("Una silla de plástico mirando la ciudad.", 3f);
        }
        float moved = (player.position - lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        bool looking = cam != null && Vector3.Dot(Flat(cam.transform.forward).normalized, outward) > 0.6f;
        if (near && moved < 0.15f && looking) still += Time.deltaTime;
        else still = Mathf.Max(0f, still - Time.deltaTime * 2f);

        float k = Mathf.Clamp01(still / breathSeconds);                  // la ciudad baja, el viento sube
        if (city != null) city.volume = Mathf.Lerp(0.55f, 0.18f, k);
        if (wind != null) wind.volume = Mathf.Lerp(0.1f, 0.6f, k);
        if (still >= breathSeconds) StartCoroutine(Release());
    }

    private IEnumerator Release()
    {
        released = true;
        if (release != null) release.Play();
        if (neons != null) foreach (GameObject n in neons) if (n != null) n.SetActive(true);
        if (smoker != null) smoker.gameObject.SetActive(false);
        if (stairDoor != null) stairDoor.SetFixedTarget(null);
        if (arrivalDoor != null) arrivalDoor.SetLocked(false, null);
        ThoughtText.Show("...", 2f);
        yield return new WaitForSeconds(3.5f);
        ThoughtText.Show("Ya está. Ya puedo bajar.", 3.2f);
        for (float t = 0f; t < 3f; t += Time.deltaTime)                   // la ciudad vuelve de a poco
        {
            if (city != null) city.volume = Mathf.Lerp(0.18f, 0.45f, t / 3f);
            if (wind != null) wind.volume = Mathf.Lerp(0.6f, 0.2f, t / 3f);
            yield return null;
        }
    }

    // ------------------------------------------------------------------ la ropa con el viento

    private void Sway()
    {
        if (laundrySway == null) return;
        float gust = 1f + (released ? 0f : Mathf.Clamp01(still / breathSeconds) * 1.5f);
        for (int i = 0; i < laundrySway.Length; i++)
        {
            Transform c = laundrySway[i];
            if (c == null || !c.gameObject.activeInHierarchy) continue;
            float a = (Mathf.PerlinNoise(Time.time * 0.6f, i * 3.1f) - 0.5f) * 30f * gust;
            c.localRotation = Quaternion.Euler(0f, c.localEulerAngles.y, a);
        }
    }

    // ------------------------------------------------------------------ el clima

    private bool DoorLooksHere()
    {
        if (doors == null) return false;
        foreach (PortalDoor d in doors)
        {
            PortalDoor t = d.Target;
            if (t != null && (t == arrivalDoor || t == stairDoor) && d != arrivalDoor && d != stairDoor) return true;
        }
        return false;
    }

    private void WeatherOn()
    {
        weatherOn = true;
        oldMode = RenderSettings.ambientMode;
        oldSky = RenderSettings.ambientSkyColor; oldEquator = RenderSettings.ambientEquatorColor; oldGround = RenderSettings.ambientGroundColor;
        oldFog = RenderSettings.fogColor; oldDensity = RenderSettings.fogDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = skyColor; RenderSettings.ambientEquatorColor = equatorColor; RenderSettings.ambientGroundColor = groundColor;
        RenderSettings.fogColor = fogColor; RenderSettings.fogDensity = fogDensity;
        if (cityGlow != null) cityGlow.enabled = true;
    }

    private void WeatherOff()
    {
        weatherOn = false;
        RenderSettings.ambientMode = oldMode;
        RenderSettings.ambientSkyColor = oldSky; RenderSettings.ambientEquatorColor = oldEquator; RenderSettings.ambientGroundColor = oldGround;
        RenderSettings.fogColor = oldFog; RenderSettings.fogDensity = oldDensity;
        if (cityGlow != null) cityGlow.enabled = false;
    }

    private void OnDisable()
    {
        if (weatherOn) WeatherOff();
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.3f, 0.4f);
        Gizmos.DrawWireCube(transform.position, zoneSize);
        Gizmos.DrawWireSphere(breathSpot, 1.6f);
    }
}
