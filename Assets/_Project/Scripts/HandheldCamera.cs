using UnityEngine;

/// <summary>
/// Prueba de estilo "foto": la camara en la mano.
///
/// 1. Al empezar hace una toma sola, como en el video de referencia: recorre unos puntos (posicion, a donde
///    mira y en que segundo) con una curva suave. Cualquier tecla o clic la corta.
/// 2. Despues le da el control al jugador, y la camara sigue flotando un poco: nadie la tiene fija.
///
/// El temblor no es al azar cuadro a cuadro (eso es un terremoto): es ruido de Perlin, que cambia despacio.
/// Tres capas: el peso del cuerpo (lento), la respiracion y el pulso (chiquito y rapido).
/// </summary>
public class HandheldCamera : MonoBehaviour
{
    [SerializeField] private FirstPersonController player;
    [SerializeField] private Transform head;                  // el padre de la camara, a la altura de los ojos
    [SerializeField] private Vector3[] positions, looks;
    [SerializeField] private float[] times;

    [Header("El pulso")]
    [SerializeField] private float turn = 0.75f;              // grados
    [SerializeField] private float drift = 0.018f;            // metros
    [SerializeField] private float stepBob = 0.022f;

    private float clock, walked;
    private Vector3 lastPlayer;
    private bool shooting;

    /// <summary>Cuanto va de la toma (la usa la herramienta que graba el video).</summary>
    public bool Shooting => shooting;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(FirstPersonController fpc, Transform eyes, Vector3[] at, Vector3[] look, float[] when)
    {
        player = fpc; head = eyes; positions = at; looks = look; times = when;
    }

    private void Start()
    {
        shooting = positions != null && positions.Length > 1;
        if (shooting && player != null) player.enabled = false;
        lastPlayer = player != null ? player.transform.position : Vector3.zero;
    }

    private void LateUpdate()
    {
        clock += Time.deltaTime;
        if (shooting)
        {
            if (clock > times[times.Length - 1] || (clock > 0.5f && AnyKey())) { Release(); return; }
            Vector3 p = Along(positions, clock), l = Along(looks, clock);
            transform.SetPositionAndRotation(p + transform.rotation * Drift(1f), Quaternion.LookRotation(l - p) * Shake(1f));
            return;
        }
        Vector3 moved = player.transform.position - lastPlayer; moved.y = 0f;
        lastPlayer = player.transform.position;
        walked += moved.magnitude;
        float speed = Mathf.Clamp01(moved.magnitude / Mathf.Max(Time.deltaTime, 0.001f) / 2.5f);
        Vector3 bob = new Vector3(Mathf.Cos(walked * 2.1f) * 0.6f, -Mathf.Abs(Mathf.Sin(walked * 2.1f)), 0f) * (stepBob * speed);
        transform.localPosition = Vector3.Lerp(transform.localPosition, Drift(0.6f) + bob, 1f - Mathf.Exp(-12f * Time.deltaTime));
        transform.localRotation = Shake(0.55f + 0.5f * speed);
    }

    /// <summary>Termina la toma: el jugador queda parado donde estaba la camara, mirando para el mismo lado.</summary>
    private void Release()
    {
        shooting = false;
        Vector3 e = transform.eulerAngles, p = transform.position;
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.SetPositionAndRotation(new Vector3(p.x, player.transform.position.y, p.z), Quaternion.Euler(0f, e.y, 0f));
        body.enabled = true;
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        lastPlayer = player.transform.position;
        player.enabled = true;
        player.SetPitch(Mathf.DeltaAngle(0f, e.x));
    }

    // ------------------------------------------------------------------ el recorrido

    /// <summary>Curva de Catmull-Rom: pasa por todos los puntos sin esquinas.</summary>
    private Vector3 Along(Vector3[] pts, float t)
    {
        int i = 0;
        while (i < times.Length - 2 && t > times[i + 1]) i++;
        float k = Mathf.Clamp01((t - times[i]) / (times[i + 1] - times[i]));
        Vector3 a = pts[Mathf.Max(0, i - 1)], b = pts[i], c = pts[i + 1], d = pts[Mathf.Min(pts.Length - 1, i + 2)];
        return 0.5f * (2f * b + (c - a) * k + (2f * a - 5f * b + 4f * c - d) * k * k + (3f * b - a - 3f * c + d) * k * k * k);
    }

    private static float N(float seed, float speed) => Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;

    private Quaternion Shake(float k) => Quaternion.Euler(
        (N(1.3f, 0.45f) * 0.9f + N(4.7f, 1.7f) * 0.30f + N(8.1f, 5.5f) * 0.06f) * turn * k,
        (N(2.9f, 0.38f) * 1.1f + N(5.3f, 1.5f) * 0.28f + N(9.7f, 5.1f) * 0.06f) * turn * k,
        (N(3.1f, 0.30f) * 0.8f + N(6.9f, 1.1f) * 0.20f) * turn * k);

    private Vector3 Drift(float k) => new Vector3(N(11.2f, 0.5f), N(12.6f, 0.7f) * 0.7f, N(13.4f, 0.4f) * 0.6f) * (drift * k);

    private static bool AnyKey()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        var ms = UnityEngine.InputSystem.Mouse.current;
        return (kb != null && kb.anyKey.wasPressedThisFrame) || (ms != null && ms.leftButton.wasPressedThisFrame);
#else
        return Input.anyKeyDown;
#endif
    }
}
