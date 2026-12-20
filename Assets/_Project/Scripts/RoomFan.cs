using UnityEngine;

/// <summary>
/// Paso 65: el ventilador de pie de la habitacion 4B. El cabezal va de lado a lado despacio y las
/// aspas giran. El modelo (Ventilador.fbx) trae el cabezal y las aspas como hijos, con el pivote
/// donde corresponde (la articulacion y el centro de las aspas).
///
/// El eje de giro de las aspas se calcula al empezar: es el frente del modelo (Prop deja el frente
/// mirando a -X del objeto). Lo arma AtmosphereBuilder.Building.cs (BuildRoom4B).
/// </summary>
public class RoomFan : MonoBehaviour
{
    [SerializeField] private Transform head;     // "Cabezal"
    [SerializeField] private Transform blades;   // "Aspas"
    [SerializeField] private float sweep = 35f;  // grados para cada lado
    [SerializeField] private float period = 8.25f;
    [SerializeField] private float turnsPerSecond = 13f;

    private Quaternion headRest;
    private Vector3 spinAxis; // en el espacio local de las aspas
    private float offset;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform headPart, Transform bladesPart)
    {
        head = headPart;
        blades = bladesPart;
    }

    private void Start()
    {
        if (head != null) headRest = head.rotation;
        Vector3 front = transform.rotation * Vector3.left;
        if (blades != null) spinAxis = blades.InverseTransformDirection(front);
        offset = Random.value * period;
    }

    private void Update()
    {
        if (head != null)
        {
            float angle = Mathf.Sin((Time.time + offset) / period * 2f * Mathf.PI) * sweep;
            head.rotation = Quaternion.AngleAxis(angle, Vector3.up) * headRest;
        }
        if (blades != null) blades.Rotate(spinAxis, turnsPerSecond * 360f * Time.deltaTime, Space.Self);
    }
}
