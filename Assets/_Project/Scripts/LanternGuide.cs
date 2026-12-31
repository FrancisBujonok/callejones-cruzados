using UnityEngine;

/// <summary>
/// Paso 68: en la feria cerrada los farolitos estan apagados, salvo una fila que se va prendiendo
/// delante del jugador, de a uno, hacia la puerta del fondo. Es la unica guia: luz, no flechas.
///
/// Cada farolito de la lista se prende cuando el jugador queda a menos de 'ahead' metros de el
/// (medido a lo largo de la calle, en 'axis'), con una demora chica al azar y un parpadeo, como un
/// tubo que arranca. Una vez prendido queda prendido. Algunos tienen luz de verdad (lights).
/// Lo arma AtmosphereBuilder.BuildingFair.cs.
/// </summary>
public class LanternGuide : MonoBehaviour
{
    [SerializeField] private Renderer[] lanterns;      // en orden, desde la entrada
    [SerializeField] private Light[] lights;           // misma cantidad; null donde no hay luz
    [SerializeField] private Material litMaterial;     // el papel prendido
    [SerializeField] private string paperMaterial = "Farolito_Papel"; // Paso 70: el papel horneado aparte
    [SerializeField] private Bounds area;              // la feria: fuera de aca no hace nada
    [SerializeField] private float ahead = 13f;

    private Transform player;
    private float[] lightAt;
    private float[] baseIntensity;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Renderer[] row, Light[] rowLights, Material lit, Bounds fairArea)
    {
        lanterns = row; lights = rowLights; litMaterial = lit; area = fairArea;
    }

    private void Start()
    {
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        lightAt = new float[lanterns.Length];
        baseIntensity = new float[lanterns.Length];
        for (int i = 0; i < lanterns.Length; i++)
        {
            lightAt[i] = -1f;
            if (lights[i] != null) { baseIntensity[i] = lights[i].intensity; lights[i].enabled = false; }
        }
        // el papel apagado de cada farolito (el material que trae el modelo, "Prop_Farolito...")
        unlit = new Material[lanterns.Length];
        for (int j = 0; j < lanterns.Length; j++)
            if (lanterns[j] != null)
                foreach (Material m in lanterns[j].sharedMaterials)
                    if (m != null && m.name.Contains(paperMaterial)) unlit[j] = m;
    }

    private void Update()
    {
        if (player == null || !area.Contains(player.position)) return;
        for (int i = 0; i < lanterns.Length; i++)
        {
            if (lanterns[i] == null) continue;
            if (lightAt[i] < 0f && Vector3.Distance(Flat(lanterns[i].transform.position), Flat(player.position)) < ahead
                && (i == 0 || lightAt[i - 1] >= 0f))
                lightAt[i] = Time.time + 0.35f + Random.value * 0.4f; // en cadena: uno despues del otro
            if (lightAt[i] < 0f || Time.time < lightAt[i]) continue;
            float k = Time.time - lightAt[i];
            bool on = k > 0.5f || Mathf.Repeat(k * 13f, 1f) > 0.45f; // parpadea al prender
            SetLit(i, on);
        }
    }

    private void SetLit(int i, bool on)
    {
        if (lights[i] != null) lights[i].enabled = on;
        if (unlit[i] == null) return;
        Material[] ms = lanterns[i].sharedMaterials;
        for (int m = 0; m < ms.Length; m++)
            if (ms[m] != null && (ms[m] == unlit[i] || ms[m] == litMaterial)) ms[m] = on ? litMaterial : unlit[i];
        lanterns[i].sharedMaterials = ms;
    }

    private Material[] unlit;

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
