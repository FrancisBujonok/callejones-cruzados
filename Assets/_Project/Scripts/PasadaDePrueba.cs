using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Paso 52: una pasada de prueba del capitulo 1 sin tocar el teclado. Camina al jugador por la feria
/// (a la velocidad de caminar, sin correr), sigue al gato aparicion por aparicion y anota en un
/// registro todo lo que pasa y en que segundo: cada pensamiento que sale en pantalla, cada vez que
/// el gato cambia de lugar, el show, la palabra, cuanto oscurecio y el final.
///
/// Dos maneras de caminar:
/// - Directa: va derecho a cada gato. Es lo minimo que puede durar el capitulo.
/// - Curiosa: ademas se para en algunos lugares (la caja de las tarjetas, el altar, mira el show un
///   rato, la adivina), como haria alguien que mira la feria antes de seguir.
///
/// No usa teclas de prueba ni saltea nada: el gato se escapa porque el jugador se le acerca, igual
/// que jugando. Camina sin chocar (atraviesa los puestos), asi que los tiempos son un poco
/// mas cortos que caminando de verdad.
///
/// Se usa en Play desde el menu Callejones > Pasada de prueba. El registro queda en
/// Temp/PasadaDePrueba.txt (y un resumen en la consola).
/// </summary>
public class PasadaDePrueba : MonoBehaviour
{
    public enum Manera { Directa, Curiosa }

    [SerializeField] private Manera manera = Manera.Curiosa;
    [Tooltip("Metros por segundo (FirstPersonController camina a 2,5).")]
    [SerializeField] private float walkSpeed = 2.5f;
    [Tooltip("La calle principal: para ir de una punta a la otra camina por esta z.")]
    [SerializeField] private float laneZ = 1.0f;
    [Tooltip("Si en este tiempo no termino, corta (segundos).")]
    [SerializeField] private float giveUpAfter = 900f;

    // Una parada de la manera curiosa: despues de que el gato llega a 'afterCat', ir a 'spot' y quedarse 'stay' segundos.
    private struct Stop
    {
        public int afterCat;
        public Vector3 spot, look;
        public float stay;
        public string what;
        public Stop(int after, Vector3 at, Vector3 lookAt, float seconds, string name)
        { afterCat = after; spot = at; look = lookAt; stay = seconds; what = name; }
    }

    private static readonly Stop[] Stops =
    {
        new Stop(1, new Vector3(-35f, 0f, -2.2f), new Vector3(-35.1f, 1f, -3.4f), 6f, "la caja de las tarjetas"),
        new Stop(1, new Vector3(5.8f, 0f, 2.6f), new Vector3(5.8f, 1f, 4.3f), 15f, "el altar"),
        new Stop(2, new Vector3(24.5f, 0f, 1.8f), new Vector3(30f, 1.5f, 2f), 25f, "el show"),
        new Stop(2, new Vector3(14f, 0f, 1.0f), new Vector3(30f, 1.5f, 2f), 6f, "irse del show (mirando para atras)"),
        new Stop(2, new Vector3(13f, 0f, 2.6f), new Vector3(13f, 1.2f, 4f), 10f, "la adivina"),
    };

    private Transform player, cam;
    private CharacterController controller;
    private Behaviour fps;
    private CatTrail trail;
    private Transform exitPoint;
    private readonly StringBuilder log = new StringBuilder();
    private float started, stayUntil = -1f, nextDuskLog;
    private int lastCat = -2, stopIndex, lastIdea = -2;
    private string lastLine = "";
    private bool lastShow, finished;
    private readonly List<string> lines = new List<string>();

    /// <summary>Lo usa el menu.</summary>
    public void Begin(Manera how) => manera = how;

    private void Start()
    {
        player = transform;
        controller = GetComponent<CharacterController>();
        Camera c = Camera.main;
        if (c != null) cam = c.transform;
        // El control normal se apaga mientras dura la pasada.
        foreach (MonoBehaviour m in GetComponents<MonoBehaviour>())
            if (m.GetType().Name == "FirstPersonController") { fps = m; m.enabled = false; }
        if (controller != null) controller.enabled = false;
        trail = FindFirstObjectByType<CatTrail>(FindObjectsInactive.Include);
        ChapterExit exit = FindFirstObjectByType<ChapterExit>(FindObjectsInactive.Include);
        if (exit != null) exitPoint = exit.transform;
        started = Time.time;
        Write("empieza la pasada (" + manera + ")");
    }

    private void Update()
    {
        if (finished) return;
        float t = Time.time - started;
        Watch(t);

        if (GameFlow.Instance != null && GameFlow.Instance.Current == GameFlow.State.Ending) { Finish("termina el capítulo"); return; }
        if (t > giveUpAfter) { Finish("se cortó: pasaron " + giveUpAfter + " s"); return; }
        if (Time.time < stayUntil) return;

        int cat = trail != null ? trail.Current : 0;
        // Primero las paradas de la manera curiosa que ya corresponden.
        if (manera == Manera.Curiosa && stopIndex < Stops.Length && cat >= Stops[stopIndex].afterCat)
        {
            Stop s = Stops[stopIndex];
            if (WalkTo(s.spot))
            {
                Look(s.look);
                stayUntil = Time.time + s.stay;
                Write("se queda " + s.stay + " s en " + s.what);
                stopIndex++;
            }
            return;
        }
        // Despues, el gato (o la salida, si ya no quedan gatos).
        Vector3 target;
        if (trail != null && cat < trail.Count)
        {
            LeadingCat lc = trail.Sighting(cat);
            if (lc == null || !lc.gameObject.activeInHierarchy) return; // el del callejon espera a que lo destapen
            target = lc.transform.position;
        }
        else if (exitPoint != null) target = exitPoint.position;
        else return;
        WalkTo(target);
    }

    // ------------------------------------------------------------------ caminar

    /// <summary>Un paso hacia 'target' (por la calle si esta lejos). Devuelve true si ya llego.</summary>
    private bool WalkTo(Vector3 target)
    {
        Vector3 pos = player.position;
        Vector3 goal = target;
        // Lejos en x: primero a la calle, despues por la calle, al final derecho.
        if (Mathf.Abs(target.x - pos.x) > 4f && Mathf.Abs(pos.z - laneZ) > 0.3f) goal = new Vector3(pos.x, 0f, laneZ);
        else if (Mathf.Abs(target.x - pos.x) > 4f) goal = new Vector3(target.x, 0f, laneZ);
        Vector3 flat = goal - pos;
        flat.y = 0f;
        if (flat.magnitude < 0.25f) return goal == target;
        Vector3 step = flat.normalized * Mathf.Min(walkSpeed * Time.deltaTime, flat.magnitude);
        player.position = new Vector3(pos.x + step.x, pos.y, pos.z + step.z);
        player.rotation = Quaternion.LookRotation(flat.normalized);
        if (cam != null) cam.localRotation = Quaternion.identity;
        return false;
    }

    private void Look(Vector3 at)
    {
        Vector3 d = at - player.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f) player.rotation = Quaternion.LookRotation(d);
        if (cam != null) cam.localRotation = Quaternion.identity;
    }

    // ------------------------------------------------------------------ el registro

    private void Watch(float t)
    {
        string line = ThoughtText.CurrentLine;
        if (!string.IsNullOrEmpty(line) && line != lastLine) { Write("piensa: " + line); lines.Add(line); }
        lastLine = line;
        int cat = trail != null ? trail.Current : -1;
        if (cat != lastCat) { Write(cat < (trail != null ? trail.Count : 0) ? "gato: aparición " + (cat + 1) : "gato: ya no hay más apariciones"); lastCat = cat; }
        if (FairShow.Active != lastShow) { Write(FairShow.Active ? "empieza el show" : "termina el show"); lastShow = FairShow.Active; }
        if (FairWord.Idea != lastIdea) { if (FairWord.Idea >= 0) Write("idea de la palabra: " + FairWord.CurrentIdea); lastIdea = FairWord.Idea; }
        if (t >= nextDuskLog) { Write("oscuridad " + FairClock.Dusk.ToString("F2")); nextDuskLog = t + 15f; }
    }

    private void Write(string what)
    {
        float t = Time.time - started;
        log.AppendLine(((int)t / 60) + ":" + ((int)t % 60).ToString("00") + "  " + what);
        // Se guarda cada vez: si el final cambia de escena, el registro ya esta escrito.
        System.IO.File.WriteAllText(LogPath, log.ToString());
    }

    private static string LogPath => System.IO.Path.Combine(Application.dataPath, "../Temp/PasadaDePrueba.txt");

    private void Finish(string why)
    {
        finished = true;
        Write(why);
        Write("oscuridad final " + FairClock.Dusk.ToString("F2") + " · palabra oída " + FairWord.TimesHeard + " veces, vista " + FairWord.MarksSeen +
              " marcas · pensamientos " + lines.Count);
        Debug.Log("[Callejones] Pasada de prueba (" + manera + "): " + why + ". Registro en Temp/PasadaDePrueba.txt\n" + log);
        if (controller != null) controller.enabled = true;
        if (fps != null) fps.enabled = true;
    }

    /// <summary>El registro hasta ahora (para mirarlo sin esperar al final).</summary>
    public string Log => log.ToString();
}
