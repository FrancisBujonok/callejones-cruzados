using UnityEngine;

/// <summary>
/// Paso 73: el colectivo que pasa y no frena.
///
/// Mientras estes en la lavanderia o en la calle nevada, cada tanto pasa un colectivo de punta a
/// punta de la calle: las ventanas prendidas, nadie adentro (ni el chofer). Frente a la parada
/// afloja (se oye el freno de aire) y sigue. No para nunca. Es la imagen de Paprika / de Satoshi
/// Kon y del colectivo de Mi vecino Totoro, pero al reves: el colectivo de los sueños que te
/// llevaria a algun lado pasa de largo. El jugador va a querer tomarlo, y no se puede.
///
/// - La primera pasada es 'firstDelay' segundos despues de que entras a la zona; despues, cada
///   'minWait' a 'maxWait' segundos (el reloj solo corre mientras estas en la zona).
/// - Si estas cerca de la parada cuando pasa, el personaje lo dice ("No paró.").
/// - Si te paras en la calle, te atraviesa: no hay golpe, no hay nada.
///
/// Lo arma AtmosphereBuilder.BuildingLaundry.cs.
/// </summary>
public class PassingBus : MonoBehaviour
{
    [SerializeField] private Transform bus;              // el modelo (con las luces adentro)
    [SerializeField] private AudioSource engine;         // el motor, en loop, va con el colectivo
    [SerializeField] private AudioSource brake;          // el "pfffs" frente a la parada
    [SerializeField] private Vector3 from, to;           // de donde sale y a donde llega (mundo)
    [SerializeField] private Vector3 stop;               // la parada (mundo)
    [SerializeField] private Bounds zone;                // donde tiene que estar el jugador
    [SerializeField] private Bounds inside;              // la lavanderia (para el pensamiento de adentro)
    [SerializeField] private float speed = 11f;          // m/s (unos 40 km/h)
    [SerializeField] private float slowSpeed = 4f;       // frente a la parada
    [SerializeField] private float slowRange = 12f;      // desde cuantos metros antes afloja
    [SerializeField] private float firstDelay = 10f;
    [SerializeField] private float minWait = 40f, maxWait = 90f;
    [SerializeField] private float nearStop = 7f;        // a cuantos metros de la parada "lo viste"

    private static readonly string[] AtStop = { "No paró.", "Tampoco.", "Iba vacío. Ni chofer tenía.", "El 44. Siempre pasa el 44." };
    private Transform player;
    private float timer = -1f;                           // -1: todavia no entraste a la zona
    private bool running;
    private int stopLines;
    private bool saidInside, saidThrough;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform busModel, AudioSource engineSound, AudioSource brakeSound, Vector3 start, Vector3 end, Vector3 stopPoint, Bounds playerZone, Bounds room)
    {
        bus = busModel; engine = engineSound; brake = brakeSound;
        from = start; to = end; stop = stopPoint; zone = playerZone; inside = room;
    }

    private void Start()
    {
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        if (bus != null) bus.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (player == null || running) return;
        if (!zone.Contains(player.position)) return;
        if (timer < 0f) timer = firstDelay;              // la primera vez que entras
        timer -= Time.deltaTime;
        if (timer <= 0f) StartCoroutine(Pass());
    }

    /// <summary>Para probar desde el editor (o para que otro script lo llame).</summary>
    public void PassNow()
    {
        if (!running) StartCoroutine(Pass());
    }

    private System.Collections.IEnumerator Pass()
    {
        running = true;
        Vector3 dir = (to - from).normalized;
        float length = Vector3.Distance(from, to);
        float stopAt = Vector3.Dot(stop - from, dir);     // en que metro del recorrido esta la parada
        float d = 0f;
        bool braked = false, passedStop = false;
        bus.gameObject.SetActive(true);
        bus.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 90f, 0f); // el modelo mira a -X
        if (engine != null) engine.Play();

        while (d < length)
        {
            // la velocidad: afloja al acercarse a la parada y vuelve a acelerar despues
            float toStop = stopAt - d;
            float v = speed;
            if (toStop < slowRange && toStop > -slowRange * 0.5f)
                v = Mathf.Lerp(slowSpeed, speed, Mathf.Abs(toStop) / (toStop > 0f ? slowRange : slowRange * 0.5f));
            if (!braked && toStop < slowRange * 0.8f)
            {
                braked = true;
                if (brake != null) brake.Play();
            }
            d += v * Time.deltaTime;

            // se mueve, con un poco de vaiven (la suspension en la nieve)
            Vector3 pos = from + dir * d;
            pos.y += Mathf.Sin(d * 0.9f) * 0.02f;
            bus.position = pos;
            if (engine != null) engine.pitch = 0.6f + 0.5f * v / speed;

            if (!passedStop && d >= stopAt)
            {
                passedStop = true;
                SayAtStop();
            }
            CheckThrough(pos, dir);
            yield return null;
        }

        if (engine != null) engine.Stop();
        bus.gameObject.SetActive(false);
        timer = Random.Range(minWait, maxWait);
        running = false;
    }

    private void SayAtStop()
    {
        if (player == null) return;
        Vector3 p = player.position; p.y = stop.y;
        if (Vector3.Distance(p, stop) < nearStop)
        {
            ThoughtText.Show(AtStop[Mathf.Min(stopLines, AtStop.Length - 1)], 3.4f);
            stopLines++;
        }
        else if (!saidInside && inside.Contains(player.position))
        {
            saidInside = true;
            ThoughtText.Show("Pasó un colectivo. Vacío, con todas las luces prendidas.", 3.8f);
        }
    }

    /// <summary>Si estas parado en la calle, el colectivo te atraviesa.</summary>
    private void CheckThrough(Vector3 pos, Vector3 dir)
    {
        if (saidThrough || player == null) return;
        Vector3 local = Quaternion.Inverse(Quaternion.LookRotation(dir)) * (player.position - pos);
        if (Mathf.Abs(local.z) < 5f && Mathf.Abs(local.x) < 1.3f)
        {
            saidThrough = true;
            ThoughtText.ShowNow("Me pasó por encima. No sentí nada.", 3.6f);
        }
    }
}
