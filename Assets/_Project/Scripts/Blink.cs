using UnityEngine;

/// <summary>
/// Paso 60: algo que titila parejo (semaforos en amarillo, balizas de obra, luces de antena).
/// Prende y apaga todos los Renderer y Light que tenga adentro. Lo arma AtmosphereBuilder.
/// </summary>
public class Blink : MonoBehaviour
{
    [SerializeField] private float period = 1.1f;   // segundos de un ciclo completo
    [SerializeField] private float onFraction = 0.5f;

    private Renderer[] renderers;
    private Light[] lights;
    private float offset;

    private void Start()
    {
        renderers = GetComponentsInChildren<Renderer>();
        lights = GetComponentsInChildren<Light>();
        offset = Random.value * period; // que no titilen todos juntos
    }

    private void Update()
    {
        bool on = Mathf.Repeat(Time.time + offset, period) < period * onFraction;
        foreach (Renderer r in renderers) r.enabled = on;
        foreach (Light l in lights) l.enabled = on;
    }

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(float newPeriod, float newOnFraction)
    {
        period = newPeriod;
        onFraction = newOnFraction;
    }
}
