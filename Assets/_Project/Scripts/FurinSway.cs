using UnityEngine;

/// <summary>
/// Paso 76: la campanita de viento (furin) colgada en la ventana de la 4B. Cuando el ventilador
/// la mira, el aire la empuja: se hamaca y suena. Como el ventilador va y viene despacio, suena
/// una vez cada vuelta, como en las tardes de verano de las peliculas japonesas (Ozu, Kore-eda).
///
/// La hamaca es un resorte con freno (como un pendulo): el viento le da un angulo objetivo y la
/// campanita lo persigue, se pasa y vuelve. Va en el grupo "Marcas", que nunca se apaga (la
/// campanita si, si no fuiste a la feria): asi el frente del ventilador se toma al empezar, quieto.
/// Lo arma AtmosphereBuilder.BuildingEnd.cs.
/// </summary>
public class FurinSway : MonoBehaviour
{
    [SerializeField] private Transform pivot;        // el gancho (el modelo cuelga de aca)
    [SerializeField] private Transform fanHead;      // el cabezal del ventilador (gira)
    [SerializeField] private Transform fanRoot;      // el ventilador entero (para saber su frente)
    [SerializeField] private AudioSource chime;
    [SerializeField] private float maxAngle = 22f;   // grados con el viento de frente
    [SerializeField] private float stiffness = 30f;  // fuerza del resorte
    [SerializeField] private float damping = 2.2f;   // freno

    private Quaternion rest, headRest;
    private Vector3 front0;                          // el frente del ventilador al empezar
    private float angle, speed;
    private float lastWind, cooldown;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform hook, Transform head, Transform fan, AudioSource sound)
    {
        pivot = hook; fanHead = head; fanRoot = fan; chime = sound;
    }

    private void Start()
    {
        if (pivot != null) rest = pivot.localRotation;
        if (fanHead != null) headRest = fanHead.rotation;
        if (fanRoot != null) front0 = fanRoot.rotation * Vector3.left;   // RoomFan: el frente es -X
    }

    private void Update()
    {
        if (pivot == null || fanHead == null || !pivot.gameObject.activeInHierarchy) return;

        // cuanto le da el viento: el frente del ventilador contra la direccion a la campanita
        Vector3 front = fanHead.rotation * Quaternion.Inverse(headRest) * front0;
        Vector3 to = pivot.position - fanHead.position;
        front.y = 0f; to.y = 0f;
        float align = Vector3.Dot(front.normalized, to.normalized);
        float wind = Mathf.InverseLerp(0.86f, 0.98f, align) / Mathf.Max(1f, to.magnitude * 0.5f);

        // el resorte: persigue el angulo que le da el viento (mas un temblor chiquito)
        float target = wind * maxAngle + Mathf.Sin(Time.time * 1.7f) * 0.6f;
        speed += (target - angle) * stiffness * Time.deltaTime;
        speed *= 1f - damping * Time.deltaTime;
        angle += speed * Time.deltaTime;
        Vector3 axis = Vector3.Cross(Vector3.up, to.normalized);             // se aleja del ventilador
        pivot.localRotation = Quaternion.AngleAxis(angle, pivot.parent != null ? pivot.parent.InverseTransformDirection(axis) : axis) * rest;

        // suena cuando el viento llega (una vez por pasada)
        cooldown -= Time.deltaTime;
        if (wind > 0.35f && lastWind <= 0.35f && cooldown <= 0f && chime != null)
        {
            chime.pitch = Random.Range(0.96f, 1.04f);
            chime.Play();
            cooldown = 2f;
        }
        lastWind = wind;
    }
}
