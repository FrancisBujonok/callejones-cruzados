using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 74: el final del capitulo 3. Despues de recorrer los lugares, una puerta da a la 4B (una
/// copia, lejos, como la de los callejones). Adentro todo esta como lo dejaste. La puerta ya no
/// abre. Con E junto a la cama, el personaje se acuesta: la luz se apaga, queda la luz de la ciudad
/// por la ventana, el ventilador va y viene, y la ciudad se oye cada vez mas. Fundido, tarjeta de
/// fin y vuelta al inicio.
///
/// Es el final de Chungking Express y de In the Mood for Love (Wong Kar-wai): nada se resuelve,
/// alguien se queda quieto en un cuarto chico y la ciudad sigue. Tambien el "dormir" de los
/// juegos de terror de PS1 (el save room de Silent Hill): el unico momento de paz.
///
/// Lo arma AtmosphereBuilder.BuildingEnd.cs.
/// </summary>
public class BedEnding : MonoBehaviour
{
    [SerializeField] private Transform bed;
    [SerializeField] private Light roomLight;        // el plafon: se apaga al acostarse
    [SerializeField] private Light nightLight;       // la luz de la ciudad por la ventana: se prende
    [SerializeField] private AudioSource city;       // la ciudad: sube despacio
    [SerializeField] private AudioSource lightSwitch;// el clic
    [SerializeField] private PortalDoor door;        // la puerta de la 4B: con llave al llegar
    [SerializeField] private Bounds room;
    [SerializeField] private Vector3 lieEye;         // donde queda la cabeza (mundo)
    [SerializeField] private Vector3 lieLook;        // a donde mira acostado (mundo)
    [SerializeField] private float reach = 1.6f;

    private Transform player;
    private FirstPersonController fpc;
    private bool inside, lying, hinted;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform bedT, Light roomL, Light nightL, AudioSource citySound, AudioSource click, PortalDoor roomDoor, Bounds roomBox, Vector3 eye, Vector3 look)
    {
        bed = bedT; roomLight = roomL; nightLight = nightL; city = citySound; lightSwitch = click;
        door = roomDoor; room = roomBox; lieEye = eye; lieLook = look;
    }

    private void Start()
    {
        fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
    }

    private void Update()
    {
        if (player == null || lying) return;
        if (GameFlow.Instance != null && GameFlow.Instance.Current != GameFlow.State.Playing) return;

        // al llegar: la puerta queda con llave (ya no hay a donde ir)
        if (!inside && room.Contains(player.position))
        {
            inside = true;
            if (door != null) door.Locked = true;
        }
        if (!inside || bed == null) return;

        Vector3 d = player.position - bed.position; d.y = 0f;
        bool near = d.magnitude < reach;
        if (near && !hinted)
        {
            hinted = true;
            ThoughtText.Show("La cama. Me acuesto un rato.", 3.5f);
        }
        if (near && UsePressed()) StartCoroutine(LieDown());
    }

    private IEnumerator LieDown()
    {
        lying = true;
        if (fpc != null) fpc.enabled = false;
        var body = player.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;

        // 1. acostarse: la camara va de donde esta a la almohada, mirando el techo
        Transform cam = Camera.main.transform;
        Vector3 p0 = cam.position;
        Quaternion r0 = cam.rotation;
        Quaternion r1 = Quaternion.LookRotation((lieLook - lieEye).normalized, Vector3.back);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2.6f)
        {
            float k = t * t * (3f - 2f * t);
            Vector3 arc = Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.15f;   // se agacha y se tira, no se desliza
            cam.position = Vector3.Lerp(p0, lieEye, k) + arc;
            cam.rotation = Quaternion.Slerp(r0, r1, k);
            yield return null;
        }

        // 2. la luz se apaga; queda la ciudad por la ventana
        yield return new WaitForSeconds(1.2f);
        if (lightSwitch != null) lightSwitch.Play();
        if (roomLight != null) roomLight.intensity = 0f;
        foreach (Renderer r in GetPlafon()) r.enabled = false;
        float night = 0.9f;

        // 3. quieto: respira, el ventilador va y viene, la ciudad sube
        string[] lines =
        {
            "El ventilador va y viene.",
            "Afuera la ciudad sigue. Bocinas, una moto, alguien que se rie.",
            "Mañana le escribo a mamá.",
        };
        float start = Time.time;
        int line = 0;
        float cityFrom = city != null ? city.volume : 0f;
        while (Time.time - start < 16f)
        {
            float e = Time.time - start;
            if (nightLight != null) nightLight.intensity = Mathf.Lerp(0f, night, Mathf.Clamp01(e / 3f));
            if (city != null) city.volume = Mathf.Lerp(cityFrom, 0.75f, Mathf.Clamp01(e / 12f));
            cam.position = lieEye + Vector3.up * Mathf.Sin(e * 1.3f) * 0.006f;   // respira
            if (line < lines.Length && e > 2.5f + line * 4.2f)
            {
                ThoughtText.Show(lines[line], 3.8f);
                line++;
            }
            yield return null;
        }
        MamaChat.AddMine("Ya estoy acostado. Mañana te llamo.", BuildingDirector.Clock());

        // 4. fundido, tarjeta de fin y al inicio
        if (GameFlow.Instance != null) 
        {
            var shirt = FindAnyObjectByType<YellowShirt>();                   // Paso 89: si trajiste la remera, no llegaste solo
            GameFlow.Instance.EndChapterToTitle("FIN DEL CAPÍTULO 3", shirt != null && shirt.Taken ? "Llegamos" : "Llegué");
        }
    }

    private Renderer[] GetPlafon()
    {
        // el plafon prendido esta al lado de la luz del cuarto
        if (roomLight == null) return new Renderer[0];
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in roomLight.transform.parent.GetComponentsInChildren<Renderer>())
            if (r.name == "Plafon") list.Add(r);
        return list.ToArray();
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif
}
