using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 49: el reloj de la feria. La feria pasa del atardecer al anochecer al ritmo del gato
/// (CatTrail): atardecer al llegar, casi de noche con el gato en la boca del callejon. Dentro de cada
/// aparicion avanza un poco mas con el tiempo, asi nunca se queda quieta.
///
/// Lo que cambia con Dusk (0 = como esta armada la escena, 1 = de noche):
/// - El sol: baja hasta el horizonte, se pone rojo y casi se apaga.
/// - El cielo: una copia del material (el de la escena no se toca) que va hacia azul oscuro, con el
///   resplandor rojo abajo, mas estrellas y mas ventanas prendidas en la ciudad del fondo. La niebla
///   lo sigue sola (SkyFog copia los colores del cielo).
/// - La niebla y la luz ambiente.
/// - Las luces: cada farolito, bombita y farol de la calle tiene su momento para prenderse (lampOnAt);
///   antes esta "apagado" (el mismo material sin brillo). Primero los faroles de la calle, despues
///   las bombitas de los puestos de oeste a este, y por ultimo las guirnaldas y los farolitos.
///
/// Los valores del atardecer se leen de la escena al empezar; los de la noche estan aca.
/// Pruebas (solo en el editor): F7 adelanta el reloj 0.1; F1 muestra en que va.
/// Va en el objeto "Reloj". Lo arma Callejones > Feria de dia (capitulo 1) (AtmosphereBuilder.Dusk.cs).
/// </summary>
public class FairClock : MonoBehaviour
{
    /// <summary>Que tan de noche esta (0 a 1). Lo pueden leer otros scripts.</summary>
    public static float Dusk { get; private set; }

    [Header("Referencias")]
    [SerializeField] private CatTrail cat;
    [SerializeField] private Light sun;
    [Tooltip("Lo que se prende (farolitos, bombitas, faroles) y en que momento del reloj (0 a 1).")]
    [SerializeField] private Renderer[] lamps;
    [SerializeField] private float[] lampOnAt;

    [Header("Avance")]
    [Tooltip("Hasta donde llega el reloj en cada aparicion del gato (la ultima: el gato en la boca del callejon).")]
    [SerializeField] private float[] stageDusk = { 0f, 0.3f, 0.55f, 0.8f };
    [Tooltip("Cuanto mas avanza dentro de una aparicion, con el tiempo.")]
    [SerializeField] private float drift = 0.12f;
    [Tooltip("En cuantos segundos llega a ese 'drift'.")]
    [SerializeField] private float driftSeconds = 240f;
    [Tooltip("Cuando el gato ya entro al callejon.")]
    [SerializeField] private float endDusk = 0.95f;
    [Tooltip("Lo mas rapido que avanza el reloj (por segundo): el cambio de luz se nota, pero no salta.")]
    [SerializeField] private float speed = 0.012f;

    [Header("La noche")]
    [SerializeField] private Color sunNight = new Color(0.85f, 0.32f, 0.22f);
    [SerializeField] private float sunNightIntensity = 0.1f;
    [Tooltip("Que tan alto queda el sol de noche (y de la direccion: casi 0 = en el horizonte).")]
    [SerializeField] private float sunNightDrop = -0.03f;
    [SerializeField] private Color fogNight = new Color(0.20f, 0.14f, 0.20f);
    [SerializeField] private float fogNightStart = 22f, fogNightEnd = 110f;
    [SerializeField] private Color ambientSkyNight = new Color(0.16f, 0.16f, 0.32f);
    [SerializeField] private Color ambientEquatorNight = new Color(0.26f, 0.17f, 0.25f);
    [SerializeField] private Color ambientGroundNight = new Color(0.07f, 0.05f, 0.07f);
    [SerializeField] private Color skyHorizonNight = new Color(0.52f, 0.22f, 0.20f);
    [SerializeField] private Color skyGlowNight = new Color(0.60f, 0.28f, 0.20f);
    [SerializeField] private Color skyMidNight = new Color(0.20f, 0.14f, 0.30f);
    [SerializeField] private Color skyZenithNight = new Color(0.05f, 0.06f, 0.16f);
    [SerializeField] private Color skyCloudNight = new Color(0.28f, 0.18f, 0.24f);
    [SerializeField] private Color skyCityNight = new Color(0.10f, 0.07f, 0.12f);
    [SerializeField] private float skyWindowsNight = 0.14f;
    [SerializeField] private float skyStarsNight = 0.005f;
    [SerializeField] private float skyStarHeightNight = 28f;

    [Header("Pruebas")]
    [Header("Paso 52: los papeles")]
    [Tooltip("Los carteles de papel y las fotocopias tienen un poco de brillo propio para que se lean de dia. " +
             "De noche les queda esta parte de ese brillo (1 = igual que de dia, 0 = nada).")]
    [SerializeField] private float paperNight = 0.25f;

    [SerializeField] private bool debugKeys = true;

    private struct Look
    {
        public Color sunColor, fog, ambSky, ambEq, ambGround, horizon, glow, mid, zenith, cloud, city;
        public float sunIntensity, fogStart, fogEnd, windows, stars, starHeight;
        public Vector3 sunDir;
    }

    private Look day;
    private SphericalHarmonicsL2 dayProbe; // la luz ambiente "horneada" del atardecer (los shaders leen esto)
    private Material sky;
    private float dusk, debugBoost, stageStart;
    private int lastStage = -1;
    private bool[] lampOn;
    private readonly Dictionary<Material, Material> offOf = new Dictionary<Material, Material>();
    private Material[] onMats;
    private bool saidLights;
    // Paso 52: copias de los materiales de papel (para bajarles el brillo sin tocar los originales).
    private readonly Dictionary<Material, Material> paperOf = new Dictionary<Material, Material>();
    private readonly Dictionary<Material, Color> paperDay = new Dictionary<Material, Color>();
    private Camera cam;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(CatTrail trail, Light sunLight, Renderer[] lights, float[] onAt)
    {
        cat = trail; sun = sunLight; lamps = lights; lampOnAt = onAt;
    }

    private void Start()
    {
        cam = Camera.main;
        // El atardecer es como quedo armada la escena.
        day.fog = RenderSettings.fogColor;
        day.fogStart = RenderSettings.fogStartDistance;
        day.fogEnd = RenderSettings.fogEndDistance;
        day.ambSky = RenderSettings.ambientSkyColor;
        day.ambEq = RenderSettings.ambientEquatorColor;
        day.ambGround = RenderSettings.ambientGroundColor;
        dayProbe = RenderSettings.ambientProbe;
        if (sun != null) { day.sunColor = sun.color; day.sunIntensity = sun.intensity; day.sunDir = sun.transform.forward; }
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_HorizonColor"))
        {
            sky = new Material(RenderSettings.skybox) { name = RenderSettings.skybox.name + " (reloj)" };
            RenderSettings.skybox = sky;
            day.horizon = sky.GetColor("_HorizonColor");
            day.glow = sky.GetColor("_GlowColor");
            day.mid = sky.GetColor("_MidColor");
            day.zenith = sky.GetColor("_ZenithColor");
            day.cloud = sky.GetColor("_CloudColor");
            day.city = sky.GetColor("_CityColor");
            day.windows = sky.GetFloat("_WindowAmount");
            day.stars = sky.GetFloat("_StarDensity");
            day.starHeight = sky.GetFloat("_StarMinHeight");
        }

        // Cada luz arranca apagada (si le toca prenderse despues): el mismo material, sin brillo.
        int n = lamps != null ? lamps.Length : 0;
        lampOn = new bool[n];
        onMats = new Material[n];
        for (int i = 0; i < n; i++)
        {
            if (lamps[i] == null) continue;
            onMats[i] = lamps[i].sharedMaterial;
            lampOn[i] = true;
        }
        FindPapers();
        dusk = 0f;
        Apply(0f, true);
    }

    private void OnDestroy()
    {
        Dusk = 0f;
        RenderSettings.ambientProbe = dayProbe; // que en el editor no quede la noche
        foreach (Material m in offOf.Values) if (m != null) Destroy(m);
        foreach (Material m in paperOf.Values) if (m != null) Destroy(m);
        if (sky != null) Destroy(sky);
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (debugKeys && BoostPressed()) debugBoost += 0.1f;
#endif
        bool playing = GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing;
        float target = Target(playing);
        float before = dusk;
        dusk = Mathf.MoveTowards(dusk, target, speed * (debugBoost > 0f ? 8f : 1f) * Time.deltaTime);
        if (!Mathf.Approximately(before, dusk)) Apply(dusk, false);
    }

    /// <summary>Hasta donde tiene que llegar el reloj ahora.</summary>
    private float Target(bool playing)
    {
        int stage = cat != null ? cat.Current : 0;
        if (stage != lastStage) { lastStage = stage; stageStart = Time.time; }
        float t;
        if (cat != null && stage >= cat.Count) t = endDusk;
        else
        {
            int i = Mathf.Clamp(stage, 0, stageDusk.Length - 1);
            float next = i + 1 < stageDusk.Length ? stageDusk[i + 1] : endDusk;
            float creep = playing ? Mathf.Clamp01((Time.time - stageStart) / Mathf.Max(1f, driftSeconds)) : 0f;
            // Avanza dentro de la aparicion, sin pasarse de la siguiente.
            t = Mathf.Min(stageDusk[i] + drift * creep, next - 0.02f);
        }
        return Mathf.Clamp01(t + debugBoost);
    }

    private void Apply(float t, bool force)
    {
        Dusk = t;
        float k = t * t * (3f - 2f * t); // suave al empezar y al terminar

        if (sun != null)
        {
            sun.color = Color.Lerp(day.sunColor, sunNight, k);
            sun.intensity = Mathf.Lerp(day.sunIntensity, sunNightIntensity, k);
            Vector3 low = new Vector3(day.sunDir.x, sunNightDrop, day.sunDir.z).normalized;
            sun.transform.rotation = Quaternion.LookRotation(Vector3.Slerp(day.sunDir, low, k));
        }

        RenderSettings.fogColor = Color.Lerp(day.fog, fogNight, k);
        RenderSettings.fogStartDistance = Mathf.Lerp(day.fogStart, fogNightStart, k);
        RenderSettings.fogEndDistance = Mathf.Lerp(day.fogEnd, fogNightEnd, k);
        RenderSettings.ambientSkyColor = Color.Lerp(day.ambSky, ambientSkyNight, k);
        RenderSettings.ambientEquatorColor = Color.Lerp(day.ambEq, ambientEquatorNight, k);
        RenderSettings.ambientGroundColor = Color.Lerp(day.ambGround, ambientGroundNight, k);
        // Los colores de arriba no cambian lo que se ve solos: los shaders leen la luz ambiente ya
        // calculada (ambientProbe). Se escala la del atardecer, color por color, hacia la de la noche.
        SphericalHarmonicsL2 probe = dayProbe;
        Color ratio = Ratio(day.ambEq, ambientEquatorNight);
        for (int c = 0; c < 3; c++)
        {
            float f = Mathf.Lerp(1f, ratio[c], k);
            for (int i = 0; i < 9; i++) probe[c, i] = dayProbe[c, i] * f;
        }
        RenderSettings.ambientProbe = probe;

        if (sky != null)
        {
            sky.SetColor("_HorizonColor", Color.Lerp(day.horizon, skyHorizonNight, k));
            sky.SetColor("_GlowColor", Color.Lerp(day.glow, skyGlowNight, k));
            sky.SetColor("_MidColor", Color.Lerp(day.mid, skyMidNight, k));
            sky.SetColor("_ZenithColor", Color.Lerp(day.zenith, skyZenithNight, k));
            sky.SetColor("_CloudColor", Color.Lerp(day.cloud, skyCloudNight, k));
            sky.SetColor("_CityColor", Color.Lerp(day.city, skyCityNight, k));
            sky.SetFloat("_WindowAmount", Mathf.Lerp(day.windows, skyWindowsNight, k));
            sky.SetFloat("_StarDensity", Mathf.Lerp(day.stars, skyStarsNight, k));
            sky.SetFloat("_StarMinHeight", Mathf.Lerp(day.starHeight, skyStarHeightNight, k));
        }

        // Paso 52: los papeles brillan menos de noche (de dia se leen; de noche no son lamparas).
        foreach (KeyValuePair<Material, Color> p in paperDay)
            p.Key.SetColor("_EmissionColor", p.Value * Mathf.Lerp(1f, paperNight, k));

        // Las luces: cada una se prende en su momento (y queda prendida).
        if (lamps == null) return;
        for (int i = 0; i < lamps.Length; i++)
        {
            Renderer r = lamps[i];
            if (r == null || onMats[i] == null) continue;
            bool on = lampOnAt == null || i >= lampOnAt.Length || t >= lampOnAt[i];
            if (on == lampOn[i] && !force) continue;
            lampOn[i] = on;
            r.sharedMaterial = on ? onMats[i] : Off(onMats[i]);
            if (on && !force && !saidLights && r.name == "Bombitas" && SeenNow(r)) SayLights();
        }
    }

    /// <summary>
    /// Paso 52: busca los carteles de papel y las fotocopias (por el nombre del material) y les pone
    /// una copia del material, para poder bajarle el brillo de noche.
    /// </summary>
    private void FindPapers()
    {
        var lampSet = new HashSet<Renderer>();
        if (lamps != null) foreach (Renderer l in lamps) if (l != null) lampSet.Add(l);
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (lampSet.Contains(r)) continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!IsPaper(mats[i])) continue;
                if (!paperOf.TryGetValue(mats[i], out Material copy))
                {
                    copy = new Material(mats[i]) { name = mats[i].name }; // mismo nombre: SignCatalog y SignInspector buscan por nombre
                    paperOf[mats[i]] = copy;
                    paperDay[copy] = mats[i].GetColor("_EmissionColor");
                }
                mats[i] = copy;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    private static bool IsPaper(Material m) =>
        m != null && m.HasProperty("_EmissionColor") && (m.name.Contains("_papel") || m.name.Contains("fotocopia"));

    private static Color Ratio(Color from, Color to) => new Color(
        to.r / Mathf.Max(0.01f, from.r), to.g / Mathf.Max(0.01f, from.g), to.b / Mathf.Max(0.01f, from.b));

    /// <summary>La version "apagada" de un material que brilla: sin brillo y un poco mas oscura.</summary>
    private Material Off(Material on)
    {
        if (offOf.TryGetValue(on, out Material off)) return off;
        off = new Material(on) { name = on.name + " (apagado)" };
        off.DisableKeyword("_EMISSION");
        if (off.HasProperty("_EmissionColor")) off.SetColor("_EmissionColor", Color.black);
        if (off.HasProperty("_BaseColor")) off.SetColor("_BaseColor", on.GetColor("_BaseColor") * 0.6f);
        offOf[on] = off;
        return off;
    }

    private bool SeenNow(Renderer r)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(r.bounds.center);
        return v.z > 0f && v.z < 25f && v.x > 0.1f && v.x < 0.9f && v.y > 0.1f && v.y < 0.9f;
    }

    private void SayLights()
    {
        saidLights = true;
        ThoughtText.Show("Se está haciendo de noche. Las luces de los puestos se prenden solas, una por una.", 4.5f);
    }

#if ENABLE_INPUT_SYSTEM
    private static bool BoostPressed() => Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame;
#else
    private static bool BoostPressed() => Input.GetKeyDown(KeyCode.F7);
#endif

    private void OnGUI()
    {
        if (!DebugOverlay.Visible) return;
        int on = 0;
        if (lampOn != null) foreach (bool b in lampOn) if (b) on++;
        GUI.Label(new Rect(10, 434, 700, 20), "reloj: " + dusk.ToString("0.00") + " (meta " + Target(true).ToString("0.00") +
            ") · luces prendidas " + on + " de " + (lamps != null ? lamps.Length : 0));
    }
}
