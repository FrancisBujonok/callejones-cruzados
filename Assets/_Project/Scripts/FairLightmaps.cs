using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 91: la luz horneada de la feria, que igual atardece.
///
/// Hornear la luz da sombras suaves y rebotes, pero la deja fija, y la feria va de la tarde a la noche (FairClock). El truco:
/// se hornea dos veces. Un mapa tiene solo la luz del cielo, en blanco: cuanto cielo ve cada rincon. El otro, solo los faroles.
/// El shader Foto Lit los suma en cada cuadro:
///     luz = cielo x ambiente de ahora + faroles x cuanto brillan ahora
/// El ambiente lo cambia FairClock. Cuanto brillan los faroles sale de aca, con los mismos horarios que FairClock:
/// los puestos se prenden de oeste a este y las guirnaldas al final.
///
/// Va en "Feria/Luz". Lo arma Callejones > Estilo foto > Capitulo 1 - 2. Hornear la luz.
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(-50)]
public class FairLightmaps : MonoBehaviour
{
    private static readonly int LampsId = Shader.PropertyToID("_FotoLamparas"), AmbientId = Shader.PropertyToID("_FotoAmbiente");
    private static readonly int[] ShA = { Shader.PropertyToID("_FotoSHAr"), Shader.PropertyToID("_FotoSHAg"), Shader.PropertyToID("_FotoSHAb") };
    private static readonly int[] ShB = { Shader.PropertyToID("_FotoSHBr"), Shader.PropertyToID("_FotoSHBg"), Shader.PropertyToID("_FotoSHBb") };
    private static readonly int ShC = Shader.PropertyToID("_FotoSHC");

    [Header("Los dos mapas")]
    [SerializeField] private Texture2D[] skyMaps;
    [SerializeField] private Texture2D[] lampMaps;
    [SerializeField] private FairLightData data;

    [Header("El ambiente de la tarde (arriba, al costado, abajo)")]
    [SerializeField] private Color sky = new Color(0.66f, 0.72f, 0.94f);
    [SerializeField] private Color equator = new Color(0.98f, 0.76f, 0.64f);
    [SerializeField] private Color ground = new Color(0.42f, 0.33f, 0.28f);

    [Tooltip("De noche, cuanto mas clara es la penumbra que la que pide FairClock.")]
    [SerializeField] private float nightAmbient = 1.45f;

    [Header("Los faroles")]
    [Tooltip("En que momento del reloj se prenden los puestos del medio (x = 0), y cuanto mas tarde cada metro hacia el este.")]
    [SerializeField] private float lampsAt = 0.335f;
    [SerializeField] private float laterPerMeter = 0.0025f;
    [Tooltip("Metros en que pasa de apagado a prendido.")]
    [SerializeField] private float edge = 9f;
    [Tooltip("Cuanto alumbran con solo los puestos prendidos, y con todo prendido.")]
    [SerializeField] private float stallsPower = 0.7f, allPower = 1f;
    [Tooltip("Para probar sin jugar: el reloj en el editor (0 tarde, 1 noche).")]
    [SerializeField, Range(0f, 1f)] private float previewDusk;

    private LightProbes own, original;
    private SphericalHarmonicsL2[] buffer;
    private float lastDusk = -1f, wait;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Texture2D[] skyLight, Texture2D[] lampLight, FairLightData probes) { skyMaps = skyLight; lampMaps = lampLight; data = probes; lastDusk = -1f; }

    private void OnEnable()
    {
        if (skyMaps == null || lampMaps == null || skyMaps.Length == 0 || skyMaps.Length != lampMaps.Length) return;
        var maps = new LightmapData[skyMaps.Length];
        for (int i = 0; i < maps.Length; i++) maps[i] = new LightmapData { lightmapColor = skyMaps[i], lightmapDir = lampMaps[i] };
        LightmapSettings.lightmapsMode = LightmapsMode.CombinedDirectional;              // asi Unity le pasa los dos al shader
        LightmapSettings.lightmaps = maps;

        // El ambiente de la tarde. FairClock lo lee en su Start y desde ahi lo lleva a la noche.
        RenderSettings.ambientProbe = Gradient(sky, equator, ground);
        if (Application.isPlaying && LightmapSettings.lightProbes != null)
        {
            original = LightmapSettings.lightProbes;
            own = Instantiate(original);                                                 // una copia: el archivo no se toca
            LightmapSettings.lightProbes = own;
        }
        lastDusk = -1f;
        Apply(Application.isPlaying ? 0f : previewDusk);
    }

    private void OnDisable()
    {
        if (own == null) return;
        LightmapSettings.lightProbes = original;
        Destroy(own);
    }

    private void OnValidate() { if (isActiveAndEnabled && !Application.isPlaying) { RenderSettings.ambientProbe = Gradient(sky, equator, ground); Apply(previewDusk); } }

    private void LateUpdate()
    {
        float dusk = Application.isPlaying ? FairClock.Dusk : previewDusk;
        Globals(dusk);
        wait -= Time.deltaTime;
        if (wait > 0f || Mathf.Abs(dusk - lastDusk) < 0.002f) return;                     // la gente, cuatro veces por segundo como mucho
        wait = 0.25f;
        Probes(dusk);
    }

    private void Apply(float dusk) { Globals(dusk); Probes(dusk); }

    /// <summary>Hasta que x del mundo ya se prendieron los faroles, y cuanto alumbran.</summary>
    private Vector4 Lamps(float dusk)
    {
        float front = (dusk - lampsAt) / Mathf.Max(0.0001f, laterPerMeter) + edge;
        float power = Mathf.Lerp(stallsPower, allPower, Mathf.InverseLerp(0.47f, 0.60f, dusk));
        return new Vector4(power, front, edge, 1f);
    }

    private void Globals(float dusk)
    {
        Shader.SetGlobalVector(LampsId, Lamps(dusk));
        float k = Mathf.Lerp(1f, nightAmbient, dusk);
        Shader.SetGlobalVector(AmbientId, new Vector4(k, k, k, 1f));
        SphericalHarmonicsL2 s = RenderSettings.ambientProbe;
        for (int c = 0; c < 3; c++)
        {
            Shader.SetGlobalVector(ShA[c], new Vector4(s[c, 3], s[c, 1], s[c, 2], s[c, 0] - s[c, 6]));
            Shader.SetGlobalVector(ShB[c], new Vector4(s[c, 4], s[c, 5], s[c, 6] * 3f, s[c, 7]));
        }
        Shader.SetGlobalVector(ShC, new Vector4(s[0, 8], s[1, 8], s[2, 8], 1f));
    }

    /// <summary>Lo que les llega a la gente y a los autos: la misma cuenta, punto por punto.</summary>
    private void Probes(float dusk)
    {
        lastDusk = dusk;
        LightProbes probes = Application.isPlaying ? own : null;
        if (probes == null || data == null || data.points == null || data.points.Length != probes.count) return;
        int n = data.points.Length;
        if (buffer == null || buffer.Length != n) buffer = new SphericalHarmonicsL2[n];
        SphericalHarmonicsL2 now = RenderSettings.ambientProbe; Vector4 l = Lamps(dusk); float dim = Mathf.Lerp(1f, nightAmbient, dusk);
        for (int i = 0; i < n; i++)
        {
            float on = l.x * Mathf.Clamp01((l.y - data.points[i].x) / l.z);
            on /= 1f + 0.35f * on * Mathf.Max(0f, data.lamps[i * 27]);                    // justo debajo de un farol no se quema (igual que en el shader)
            for (int c = 0; c < 3; c++)
                for (int k = 0; k < 9; k++) { int at = i * 27 + c * 9 + k; buffer[i][c, k] = data.sky[at] * now[c, 0] * dim + data.lamps[at] * on; }
        }
        probes.bakedProbes = buffer;
    }

    /// <summary>Pasa tres colores (arriba, al costado, abajo) al formato que leen los shaders.</summary>
    private static SphericalHarmonicsL2 Gradient(Color up, Color side, Color down)
    {
        var s = new SphericalHarmonicsL2(); const int n = 256;
        for (int i = 0; i < n; i++)
        {
            float y = 1f - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1f - y * y), a = i * 2.399963f;
            Color c = y > 0f ? Color.Lerp(side, up, y) : Color.Lerp(side, down, -y);
            s.AddDirectionalLight(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), c, 4f / n / 1.8824f); // 1.8824: lo que devuelve esta funcion para una luz blanca pareja
        }
        return s;
    }
}
