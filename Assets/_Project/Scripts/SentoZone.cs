using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 82: el sentō (baño publico japones), de madrugada, con las luces prendidas y nadie. Lo que pasa:
///
/// 1. El vapor: la niebla se pone blanca y espesa a medida que entras (la entrada, el vestuario y el
///    salon de baño tienen cada uno la suya). Al salir vuelve todo como estaba.
/// 2. Las pantuflas: al subir el escalon de la entrada el personaje se las saca y quedan ahi. Cuando te
///    vas, ya no estan en la entrada: aparecen en el proximo lugar al que llegues, acomodadas frente a
///    la puerta, como si alguien te las hubiera traido.
/// 3. La presencia (no ataca): en el agua de la pileta grande hay alguien sentado, de espaldas al mural.
///    Si te acercas o lo dejas de mirar, ya no esta y el agua se mueve. Un balde se cae solo en un
///    lugar para lavarse cuando no lo miras. Una canilla quedo abierta (con E la cerras).
///
/// Inspiracion: la casa de baños de El viaje de Chihiro (Miyazaki) vacia, y los sentō de barrio de
/// Tokio con su mural de la montaña. Lo arma AtmosphereBuilder.BuildingSento.cs.
/// </summary>
public class SentoZone : MonoBehaviour
{
    [Header("Zona y vapor")]
    [SerializeField] private Vector3 zoneSize = new Vector3(13f, 6f, 26f);
    [SerializeField] private float changingZ, bathZ;              // donde empiezan el vestuario y el salon (z del mundo)
    [SerializeField] private Color steam = new Color(0.72f, 0.74f, 0.73f);
    [SerializeField] private Vector3 densities = new Vector3(0.02f, 0.035f, 0.085f);   // entrada, vestuario, salon
    [SerializeField] private AudioSource ambience;

    [Header("Las pantuflas")]
    [SerializeField] private float stepY;                         // la altura del jugador arriba del escalon
    [SerializeField] private GameObject leftSlippers;            // las que quedan en la entrada
    [SerializeField] private Transform followSlippers;           // las que aparecen en otro lugar

    [Header("La presencia")]
    [SerializeField] private GameObject bather;                  // el que esta en el agua
    [SerializeField] private PoolWater bathWater;
    [SerializeField] private AudioSource slosh;
    [SerializeField] private Transform bucket;                   // el que se cae
    [SerializeField] private AudioSource bucketSound;
    [SerializeField] private AudioSource faucet;
    [SerializeField] private Transform[] noren;                  // las cortinas que se mueven

    private Transform player;
    private Camera cam;
    private bool inside, weatherOn, saidSlippers, slippersLeft, slippersPlaced, batherGone, bucketFell, faucetClosed, seenBather;
    private float lookAway, inBath;
    private int placeFrames, bucketFrames;
    private Vector3 bucketPos;
    private Quaternion bucketRot;
    private Vector3 placePos;
    private Quaternion placeRot;

    private UnityEngine.Rendering.AmbientMode oldMode;
    private Color oldSky, oldEquator, oldGround, oldFog;
    private float oldDensity;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Vector3 size, float zChanging, float zBath, AudioSource amb, float yStep, GameObject left, Transform follow)
    {
        zoneSize = size; changingZ = zChanging; bathZ = zBath; ambience = amb; stepY = yStep; leftSlippers = left; followSlippers = follow;
    }

    /// <summary>Lo usa la herramienta de editor: la presencia.</summary>
    public void SetupPresence(GameObject figure, PoolWater water, AudioSource sloshSound, Transform fallingBucket, AudioSource bucketClack,
                              AudioSource runningFaucet, Transform[] curtains)
    {
        bather = figure; bathWater = water; slosh = sloshSound; bucket = fallingBucket; bucketSound = bucketClack; faucet = runningFaucet; noren = curtains;
    }

    private void Start()
    {
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        cam = Camera.main;
        if (leftSlippers != null) leftSlippers.SetActive(false);
        if (followSlippers != null) followSlippers.gameObject.SetActive(false);
        PortalNetwork.ArrivedAt += OnArrived;
    }

    private void OnDestroy()
    {
        PortalNetwork.ArrivedAt -= OnArrived;
    }

    private void Update()
    {
        if (player == null) return;
        // las pantuflas recien puestas: se vuelven a poner unos frames (en Unity 6 lo que se mueve una
        // sola vez por codigo a veces no se redibuja)
        if (placeFrames > 0 && followSlippers != null) { followSlippers.SetPositionAndRotation(placePos, placeRot); placeFrames--; }
        if (bucketFrames > 0 && bucket != null) { bucket.SetPositionAndRotation(bucketPos, bucketRot); bucketFrames--; }

        bool nowInside = new Bounds(transform.position, zoneSize).Contains(player.position);
        if (nowInside != inside)
        {
            if (nowInside) { if (ambience != null) ambience.Play(); if (faucet != null && !faucetClosed) faucet.Play(); }
            else { if (ambience != null) ambience.Stop(); if (faucet != null) faucet.Stop(); }
        }
        inside = nowInside;

        if (inside && !weatherOn) WeatherOn();
        if (!inside && weatherOn) WeatherOff();
        if (!inside) return;

        Steam();
        Curtains();
        Slippers();
        Bather();
        Bucket();
        Faucet();
    }

    // ------------------------------------------------------------------ el vapor

    private void Steam()
    {
        float z = player.position.z;
        float target = z < changingZ ? densities.x : (z < bathZ ? densities.y : densities.z);
        RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, target, Time.deltaTime * 1.5f);
    }

    private void WeatherOn()
    {
        weatherOn = true;
        oldMode = RenderSettings.ambientMode;
        oldSky = RenderSettings.ambientSkyColor; oldEquator = RenderSettings.ambientEquatorColor; oldGround = RenderSettings.ambientGroundColor;
        oldFog = RenderSettings.fogColor; oldDensity = RenderSettings.fogDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.34f, 0.35f, 0.36f);
        RenderSettings.ambientEquatorColor = new Color(0.28f, 0.29f, 0.29f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.16f, 0.15f);
        RenderSettings.fogColor = steam;
        RenderSettings.fogDensity = densities.x;
    }

    private void WeatherOff()
    {
        weatherOn = false;
        RenderSettings.ambientMode = oldMode;
        RenderSettings.ambientSkyColor = oldSky; RenderSettings.ambientEquatorColor = oldEquator; RenderSettings.ambientGroundColor = oldGround;
        RenderSettings.fogColor = oldFog; RenderSettings.fogDensity = oldDensity;
    }

    private void OnDisable()
    {
        if (weatherOn) WeatherOff();
    }

    private void Curtains()
    {
        if (noren == null) return;
        for (int i = 0; i < noren.Length; i++)
            if (noren[i] != null)
                noren[i].localRotation = Quaternion.Euler((Mathf.PerlinNoise(Time.time * 0.5f, i * 5f) - 0.5f) * 14f, 0f, 0f);
    }

    // ------------------------------------------------------------------ las pantuflas

    private void Slippers()
    {
        if (saidSlippers || player.position.y < stepY) return;
        saidSlippers = true;
        slippersLeft = true;
        if (leftSlippers != null) leftSlippers.SetActive(true);
        ThoughtText.Show("Me saco las pantuflas. Acá se entra descalzo.", 3.2f);
    }

    private void OnArrived(PortalDoor door)
    {
        if (!slippersLeft || slippersPlaced || door == null || door.Place == "Sento" || followSlippers == null) return;
        slippersPlaced = true;
        if (leftSlippers != null) leftSlippers.SetActive(false);          // de la entrada ya no estan
        Vector3 fwd = door.Arrival.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 from = door.Arrival.position + fwd * 1.1f + Vector3.up * 1.5f;
        placePos = Physics.Raycast(from, Vector3.down, out RaycastHit hit, 6f) ? hit.point + Vector3.up * 0.003f : door.Arrival.position + fwd * 1.1f;
        placeRot = Quaternion.LookRotation(Vector3.Cross(Vector3.up, -fwd));  // el modelo mira a -X: las puntas hacia afuera, listas para ponérselas
        followSlippers.SetPositionAndRotation(placePos, placeRot);
        followSlippers.gameObject.SetActive(true);
        placeFrames = 10;
        StartCoroutine(SayLater("Mis pantuflas. Las dejé en el sentō.", 1.6f));
    }

    private IEnumerator SayLater(string line, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        ThoughtText.Show(line, 3.2f);
    }

    // ------------------------------------------------------------------ el que esta en el agua

    private void Bather()
    {
        if (batherGone || bather == null || cam == null) return;
        Vector3 to = bather.transform.position + Vector3.up * 1.3f - cam.transform.position;
        float angle = Vector3.Angle(cam.transform.forward, to);
        if (angle < 25f && to.magnitude < 20f) seenBather = true;
        lookAway = seenBather && angle > 60f ? lookAway + Time.deltaTime : 0f;
        if (to.magnitude < 6f || lookAway > 2f)
        {
            batherGone = true;
            bather.SetActive(false);
            if (bathWater != null) bathWater.Stir(3f);
            if (slosh != null) slosh.Play();
            StartCoroutine(SayLater("Había alguien en el agua. El agua todavía se mueve.", 1.2f));
        }
    }

    // ------------------------------------------------------------------ el balde y la canilla

    private void Bucket()
    {
        if (bucketFell || bucket == null || cam == null) return;
        if (player.position.z > bathZ) inBath += Time.deltaTime;
        if (inBath < 6f) return;
        Vector3 to = bucket.position - cam.transform.position;
        if (Vector3.Angle(cam.transform.forward, to) < 70f) return;      // solo cuando no lo miras
        bucketFell = true;
        bucketRot = Quaternion.Euler(0f, 40f, 90f);                      // volcado, de costado
        bucketPos = bucket.position + new Vector3(0.25f, 0.1f, 0.15f);
        bucketFrames = 10;
        if (bucketSound != null) bucketSound.Play();
    }

    private void Faucet()
    {
        if (faucetClosed || faucet == null) return;
        Vector3 d = player.position - faucet.transform.position; d.y = 0f;
        if (d.magnitude < 1.6f && UsePressed())
        {
            faucetClosed = true;
            faucet.Stop();
            ThoughtText.Show("Estaba abierta. El agua sale caliente.", 3f);
        }
    }

    private static bool UsePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.9f, 0.9f, 0.95f, 0.4f);
        Gizmos.DrawWireCube(transform.position, zoneSize);
    }
}
