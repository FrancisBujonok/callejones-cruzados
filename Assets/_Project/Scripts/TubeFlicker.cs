using UnityEngine;

/// <summary>
/// Paso 58 (capitulo 3): un tubo fluorescente que titila cada tanto. La luz baja dos o tres veces
/// muy rapido y el zumbido hace "tic". Nada mas: es lo que se ve en los edificios viejos.
/// Va en el objeto de la luz (con su AudioSource del zumbido, si tiene). Lo arma
/// AtmosphereBuilder.Building.cs.
/// </summary>
[RequireComponent(typeof(Light))]
public class TubeFlicker : MonoBehaviour
{
    [Tooltip("Segundos entre titileos (al azar entre estos dos).")]
    [SerializeField] private Vector2 every = new Vector2(4f, 11f);
    [Tooltip("Cuanto baja la luz en cada parpadeo (0 = se apaga).")]
    [SerializeField] private float low = 0.1f;

    private Light tube;
    private AudioSource hum;
    private float baseIntensity, baseVolume, next, until;
    private int blinks;

    private void Start()
    {
        tube = GetComponent<Light>();
        hum = GetComponent<AudioSource>();
        baseIntensity = tube.intensity;
        if (hum != null) baseVolume = hum.volume;
        next = Time.time + Random.Range(every.x, every.y);
    }

    private void Update()
    {
        if (Time.time >= next && blinks == 0)
        {
            blinks = Random.Range(2, 5);
            until = Time.time;
        }
        if (blinks > 0 && Time.time >= until)
        {
            // cada parpadeo: apagado un instante, prendido otro instante
            bool off = tube.intensity > baseIntensity * 0.5f;
            tube.intensity = off ? baseIntensity * low : baseIntensity;
            if (hum != null) hum.volume = off ? baseVolume * 0.4f : baseVolume;
            until = Time.time + Random.Range(0.03f, 0.12f);
            if (!off && --blinks == 0) next = Time.time + Random.Range(every.x, every.y);
        }
    }
}
