using UnityEngine;

/// <summary>
/// Paso 69: un lavarropas (o una secadora) que esta andando solo, de madrugada, sin nadie.
///
/// Gira el vidrio del ojo (el hijo "Vidrio"): como la ropa esta pintada en el vidrio, se ve la ropa
/// dando vueltas. Ciclo del lavarropas: lava (despacio, cambiando de sentido) y centrifuga (rapido,
/// con temblor); la secadora gira siempre parejo. El sonido sube de tono con la velocidad.
///
/// Inspiracion: la lavanderia de noche de los cuadros de Edward Hopper (luz fria, nadie) y la escena
/// del lavarropas que se prende solo en "Dark Water" (Hideo Nakata).
/// Lo arma AtmosphereBuilder.BuildingLaundry.cs.
/// </summary>
public class Washer : MonoBehaviour
{
    [SerializeField] private Transform drum;         // el vidrio que gira
    [SerializeField] private bool dryer;             // secadora: sin centrifugado
    [SerializeField] private float washRpm = 35f;
    [SerializeField] private float spinRpm = 240f;
    [SerializeField] private float shake = 0.004f;   // metros de temblor al centrifugar
    [SerializeField] private AudioSource sound;
    [SerializeField] private Light glow;             // la luz de adentro (si tiene)

    private Vector3 basePos, pivot, axis;
    private float rpm, angle, phaseTime, baseVolume, baseGlow;
    private int phase;                               // 0 lava a un lado, 1 al otro, 2 centrifuga, 3 pausa
    private static readonly float[] PhaseLength = { 6f, 6f, 9f, 3f };

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform glass, bool isDryer, AudioSource audioSource, Light inside)
    {
        drum = glass; dryer = isDryer; sound = audioSource; glow = inside;
        if (isDryer) { washRpm = 45f; shake = 0.0015f; }
    }

    private void Start()
    {
        basePos = transform.position;
        Renderer r = drum != null ? drum.GetComponent<Renderer>() : null;
        pivot = r != null ? r.bounds.center : transform.position;
        axis = transform.right;                       // el frente del modelo mira a -X local
        if (sound != null) baseVolume = sound.volume;
        if (glow != null) baseGlow = glow.intensity;
        phase = Random.Range(0, 2);
    }

    private void Update()
    {
        // la fase del ciclo
        phaseTime += Time.deltaTime;
        if (!dryer && phaseTime > PhaseLength[phase]) { phaseTime = 0f; phase = (phase + 1) % 4; }
        float target = dryer ? washRpm : phase == 0 ? washRpm : phase == 1 ? -washRpm : phase == 2 ? spinRpm : 0f;
        rpm = Mathf.MoveTowards(rpm, target, (phase == 2 ? 60f : 90f) * Time.deltaTime);

        // girar el vidrio alrededor del centro del ojo
        float step = rpm * 6f * Time.deltaTime;       // rpm -> grados por segundo
        if (drum != null) drum.RotateAround(pivot, axis, step);

        // temblor (solo rapido)
        float k = Mathf.Clamp01((Mathf.Abs(rpm) - 120f) / 120f);
        transform.position = basePos + (k > 0f ? Random.insideUnitSphere * shake * k : Vector3.zero);
        if (drum != null && k > 0f) pivot = drum.GetComponent<Renderer>().bounds.center;

        // sonido y luz
        float speed = Mathf.Abs(rpm) / spinRpm;
        if (sound != null)
        {
            sound.pitch = 0.8f + (dryer ? 0.2f : speed * 0.7f);
            sound.volume = baseVolume * (Mathf.Abs(rpm) < 1f ? 0.25f : 0.6f + 0.4f * speed);
        }
        if (glow != null) glow.intensity = baseGlow * (0.9f + 0.1f * Mathf.Sin(Time.time * 7f));
    }
}
