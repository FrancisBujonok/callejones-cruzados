using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 77: la terminal del otro lado del 44. Una terminal de omnibus comun: anden de granito,
/// tubos, boleterias cerradas, la maquina de bebidas, el tablero de salidas. Todo normal, salvo que
/// no hay nadie y todo sale a las 4:44. Los colectivos estacionados estan apagados, menos uno, al
/// fondo, en la darsena 8, con el motor en marcha y las puertas abiertas.
///
/// Es la estacion de El viaje de Chihiro (el tren sobre el agua, Miyazaki): un lugar de transito
/// sin gente, donde lo raro es la calma. Y los "liminal spaces": lugares hechos para pasar, vacios.
///
/// - BusComing / PlayerArrived: los llama PassingBus cuando el 44 entra y cuando te bajas.
/// - Al bajar suena el aviso del altoparlante (ding-dong) y nadie habla.
/// - Con E en la puerta del colectivo prendido te subis: fin de esta rama ("FINAL ALTERNATIVO ·
///   La terminal"). Ahi empezaria un capitulo aparte.
///
/// Lo arma AtmosphereBuilder.BuildingTerminal.cs.
/// </summary>
public class BusTerminal : MonoBehaviour
{
    [SerializeField] private AudioSource ambience;   // zumbido de tubos y aire (loop)
    [SerializeField] private AudioSource chime;      // el aviso del altoparlante
    [SerializeField] private AudioSource idle;       // el motor del colectivo prendido
    [SerializeField] private Transform litBus;       // el unico prendido
    [SerializeField] private Transform litDoorFront, litDoorBack, litSeat;
    [SerializeField] private float boardReach = 2.2f;

    private Transform player;
    private FirstPersonController fpc;
    private bool arrived, boarding;
    private float doorSign = 1f;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(AudioSource ambienceSound, AudioSource chimeSound, AudioSource idleSound, Transform bus, Transform front, Transform back, Transform seat)
    {
        ambience = ambienceSound; chime = chimeSound; idle = idleSound;
        litBus = bus; litDoorFront = front; litDoorBack = back; litSeat = seat;
    }

    private void Start()
    {
        fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        // el colectivo prendido espera con las puertas abiertas
        doorSign = InwardSign(litDoorFront);
        Open(litDoorFront, 82f * doorSign);
        Open(litDoorBack, 82f * doorSign);
    }

    /// <summary>El 44 esta entrando (todavia en el fundido): que ya se oiga la terminal.</summary>
    public void BusComing()
    {
        if (ambience != null && !ambience.isPlaying) ambience.Play();
        if (idle != null && !idle.isPlaying) idle.Play();
    }

    /// <summary>Te bajaste en el anden.</summary>
    public void PlayerArrived()
    {
        arrived = true;
        StartCoroutine(ArrivalBeat());
    }

    private IEnumerator ArrivalBeat()
    {
        yield return new WaitForSeconds(1.2f);
        if (chime != null) chime.Play();
        yield return new WaitForSeconds(3.4f);
        ThoughtText.Show("Una terminal. No hay nadie.", 3.5f);   // el aviso no dice nada
    }

    private void Update()
    {
        if (!arrived || boarding || player == null || litDoorFront == null) return;
        if (GameFlow.Instance != null && GameFlow.Instance.Current != GameFlow.State.Playing) return;
        Vector3 p = player.position, door = DoorCenter(litDoorFront);
        p.y = door.y;
        if (Vector3.Distance(p, door) < boardReach && UsePressed()) StartCoroutine(Board());
    }

    /// <summary>Subirse al colectivo prendido: sentarse, cierra, arranca, fin de la rama.</summary>
    private IEnumerator Board()
    {
        boarding = true;
        if (fpc != null) fpc.enabled = false;
        var body = player.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        Transform cam = Camera.main.transform;
        Vector3 p0 = cam.position, mid = DoorCenter(litDoorFront) + Vector3.up * 0.4f;
        Quaternion r0 = cam.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3f)
        {
            float k = t * t * (3f - 2f * t);
            Vector3 a = Vector3.Lerp(p0, mid, k), b = Vector3.Lerp(mid, litSeat.position, k);
            cam.position = Vector3.Lerp(a, b, k);
            cam.rotation = Quaternion.Slerp(r0, litSeat.rotation, k);
            yield return null;
        }
        yield return new WaitForSeconds(0.8f);
        // cierra las puertas
        Quaternion f0 = litDoorFront.localRotation, b0 = litDoorBack.localRotation;
        Quaternion f1 = f0 * Quaternion.Euler(0f, -82f * doorSign, 0f), b1 = b0 * Quaternion.Euler(0f, -82f * doorSign, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
        {
            litDoorFront.localRotation = Quaternion.Slerp(f0, f1, t);
            litDoorBack.localRotation = Quaternion.Slerp(b0, b1, t);
            cam.SetPositionAndRotation(litSeat.position, litSeat.rotation);
            yield return null;
        }
        ThoughtText.Show("Arranca. Tampoco dice a dónde.", 3.4f);
        // arranca despacio por el anden, y fundido
        Vector3 dir = -litBus.right;                                     // el modelo mira a -X local
        float v = 0f, e = 0f;
        bool ended = false;
        while (true)
        {
            e += Time.deltaTime;
            v = Mathf.Min(6f, v + 1.2f * Time.deltaTime);
            litBus.position += dir * v * Time.deltaTime;
            if (idle != null) idle.pitch = 0.5f + 0.08f * v;
            cam.SetPositionAndRotation(litSeat.position, litSeat.rotation);
            if (!ended && e > 3.5f && GameFlow.Instance != null)
            {
                ended = true;
                GameFlow.Instance.EndChapterToTitle("FINAL ALTERNATIVO", "La terminal");
            }
            yield return null;
        }
    }

    // ------------------------------------------------------------------ ayudas

    private static void Open(Transform door, float degrees)
    {
        if (door != null) door.localRotation *= Quaternion.Euler(0f, degrees, 0f);
    }

    private float InwardSign(Transform door)
    {
        if (door == null || litBus == null) return 1f;
        Quaternion r0 = door.localRotation;
        float closed = Mathf.Abs(litBus.InverseTransformPoint(DoorCenter(door)).z);
        door.localRotation = r0 * Quaternion.Euler(0f, 82f, 0f);
        float plus = Mathf.Abs(litBus.InverseTransformPoint(DoorCenter(door)).z);
        door.localRotation = r0;
        return plus < closed ? 1f : -1f;
    }

    private static Vector3 DoorCenter(Transform door)
    {
        Renderer r = door.GetComponent<Renderer>();
        return r != null ? r.bounds.center : door.position;
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif
}
