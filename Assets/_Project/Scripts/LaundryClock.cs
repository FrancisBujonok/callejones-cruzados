using UnityEngine;

/// <summary>
/// Paso 77: el reloj de la lavanderia. Esta parado en las 4:40, con el segundero quieto en las 12.
/// Solo anda mientras esperas en la parada de enfrente: se ve por la vidriera como avanza, minuto
/// a minuto, hasta las 4:44, que es cuando para el 44. Si te vas de la parada, vuelve a las 4:40.
/// El tiempo del lugar esta atado a tu espera, como los relojes parados de Grandes esperanzas
/// (Dickens) o el de la casa de El resplandor: la pista para el final alternativo, sin flechas.
///
/// Lee PassingBus.WaitedSeconds. Lo arma AtmosphereBuilder.BuildingLaundry.cs.
/// </summary>
public class LaundryClock : MonoBehaviour
{
    [SerializeField] private Transform hourHand, minuteHand, secondHand; // pivotes en el centro de la cara
    [SerializeField] private float startHour = 4f, startMinute = 40f;    // la hora en que esta parado

    private PassingBus bus;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform hour, Transform minute, Transform second)
    {
        hourHand = hour; minuteHand = minute; secondHand = second;
    }

    private void Start()
    {
        bus = FindAnyObjectByType<PassingBus>();
        Show(0f);
    }

    private void Update()
    {
        float waited = bus != null ? bus.WaitedSeconds : 0f;
        Show(waited);
    }

    private void Show(float waited)
    {
        // minutos desde las 0:00, con los segundos de la espera
        float minutes = startHour * 60f + startMinute + waited / 60f;
        int second = Mathf.FloorToInt(waited) % 60;                      // el segundero salta, no se desliza
        Set(hourHand, minutes / 720f * 360f);
        Set(minuteHand, (minutes % 60f) / 60f * 360f);
        Set(secondHand, second * 6f);
    }

    /// <summary>Gira la aguja en el sentido del reloj, visto de frente (el eje es la cara).</summary>
    private static void Set(Transform hand, float degrees)
    {
        if (hand != null) hand.localRotation = Quaternion.AngleAxis(-degrees, Vector3.forward);
    }
}
