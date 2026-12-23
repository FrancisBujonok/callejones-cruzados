using System.Collections;
using UnityEngine;

/// <summary>
/// Paso 63: los sustos del capitulo 3. Son dos, y cada uno pasa una sola vez:
///
/// 1. La llave: cuando el jugador agarra la llave 4B en la recepcion (mirando el mostrador), el que
///    barre aparece parado detras suyo, con la escoba en la mano. Recien cuando el jugador se da
///    vuelta y lo ve: golpe de sonido, los tubos se callan, la camara se cierra un poco. Lo mira
///    sin moverse; cuando el jugador deja de mirarlo, vuelve a barrer en su lugar como si nada.
/// 2. La 4B: en el 4F, frente a la puerta, la vecina del 2F aparece detras del jugador. Igual que
///    el 1: el susto es cuando se da vuelta.
///
/// Paso 66: despues del susto nadie desaparece. El que barre sigue barriendo desde ahi, y la
/// vecina se va caminando a la 4D: busca la llave, abre, entra y cierra. Visto asi parece una
/// casualidad (alguien que justo pasaba), no una entidad. Solo si el susto se cancela antes de que
/// el jugador la vea, vuelve a su lugar de golpe (nadie lo ve).
///
/// Como funciona "detras": mientras la persona no se ve en pantalla, se la pone a 1.3 m a la
/// espalda del jugador (si ahi hay lugar y no hay paredes en el medio), y se la vuelve a poner si
/// el jugador camina. Si en 25 s no se da vuelta, se cancela sin susto (y no vuelve a pasar).
/// Entre un susto y otro tiene que pasar al menos un minuto. Inspiracion: P.T. (Lisa detras),
/// Fatal Frame y la regla de The Exit 8: lo que da miedo es que algo cambie a tu espalda.
///
/// Lo arma AtmosphereBuilder.BuildingLife.cs.
/// </summary>
public class BuildingScares : MonoBehaviour
{
    [SerializeField] private BuildingDirector director;
    [SerializeField] private BuildingNPC sweeper;    // el que barre (susto de la llave)
    [SerializeField] private BuildingNPC neighbor;   // la vecina del 2F (susto de la 4B)
    [SerializeField] private AudioSource sting;      // el golpe de sonido
    [SerializeField] private Vector3 doorPoint = new Vector3(-2f, 6f, 8.4f); // frente a la 4B
    [SerializeField] private float behind = 1.3f;
    [SerializeField] private float minGap = 60f;
    [Header("Paso 66: a donde se va la vecina despues del susto")]
    [SerializeField] private Vector3[] neighborPath;   // el ultimo punto es adentro de su casa
    [SerializeField] private Transform neighborDoor;   // la bisagra de la 4D
    [SerializeField] private float neighborDoorTurn = -95f;

    private Transform player, cam;
    private Camera camera3d;
    private bool keyDone, doorDone, running;
    private float lastScare = -999f;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(BuildingDirector dir, BuildingNPC sweep, BuildingNPC neigh, AudioSource src)
    {
        director = dir; sweeper = sweep; neighbor = neigh; sting = src;
    }

    /// <summary>Paso 66: el camino de la vecina a su puerta. Lo usa la herramienta de editor.</summary>
    public void SetNeighborExit(Vector3[] path, Transform door, float turn)
    {
        neighborPath = path; neighborDoor = door; neighborDoorTurn = turn;
    }

    private void Start()
    {
        var fp = FindFirstObjectByType<FirstPersonController>();
        if (fp != null) player = fp.transform;
        camera3d = Camera.main;
        if (camera3d != null) cam = camera3d.transform;
    }

    private void Update()
    {
        if (running || player == null || cam == null || director == null) return;
        if (Time.time < lastScare + minGap) return;

        // 1: recien agarrada la llave, todavia en la recepcion (abajo de la franja oeste)
        if (!keyDone && director.HasKey && sweeper != null && Feet < 1f && player.position.x < -6f && player.position.z > 10f)
            StartCoroutine(Scare(sweeper, true, () => player.position.x < -5.5f && Feet < 1f));
        // 2: en el 4F, frente a la 4B
        else if (!doorDone && director.Revealed && !director.DoorOpened && neighbor != null && director.PlayerLevel == 2 && Flat(player.position - doorPoint).magnitude < 2.6f)
            StartCoroutine(Scare(neighbor, false, () => director.PlayerLevel == 2));
    }

    private float Feet => player.position.y - 1.0f;
    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private IEnumerator Scare(BuildingNPC npc, bool isKey, System.Func<bool> stillValid)
    {
        running = true;
        if (isKey) keyDone = true; else doorDone = true;

        // A) esperar a que la persona no se vea y ponerla detras; seguir detras mientras no se vea
        float waited = 0f;
        Vector3 placedFrom = Vector3.one * 9999f;
        bool placed = false;
        while (true)
        {
            waited += Time.deltaTime;
            if (waited > 25f || !stillValid()) { if (placed) npc.EndScare(); running = false; yield break; }
            bool seen = InView(npc.HeadPosition, 0.04f) && (!placed || LineOfSight(npc));
            if (placed && seen && Vector3.Distance(npc.transform.position, player.position) < 4f) break; // se dio vuelta
            if (!seen && Flat(player.position - placedFrom).magnitude > 0.4f)
            {
                Vector3 spot;
                if (FindSpotBehind(out spot))
                {
                    npc.BeginScare(spot);
                    placed = true;
                    placedFrom = player.position;
                }
            }
            yield return null;
        }

        // B) el susto
        lastScare = Time.time;
        if (sting != null) { sting.transform.position = npc.HeadPosition; sting.Play(); }
        director.Hush(1.5f);
        TubeReact.Pulse(npc.HeadPosition, 7f, TubeReact.Kind.Out);   // Paso 72: los tubos se apagan
        StartCoroutine(FovPunch());

        // C) Paso 66: lo mira un par de segundos y sigue con lo suyo, aunque lo estes mirando
        yield return new WaitForSeconds(2.2f);
        if (!isKey && neighborPath != null && neighborPath.Length > 1) npc.EndScareGoInside(neighborPath, neighborDoor, neighborDoorTurn);
        else npc.EndScareHere();
        running = false;
    }

    /// <summary>La cabeza esta dentro de la pantalla (con un margen).</summary>
    private bool InView(Vector3 point, float margin)
    {
        Vector3 v = camera3d.WorldToViewportPoint(point);
        return v.z > 0f && v.x > -margin && v.x < 1f + margin && v.y > -margin && v.y < 1f + margin;
    }

    private bool LineOfSight(BuildingNPC npc)
    {
        RaycastHit hit;
        if (!Physics.Linecast(cam.position, npc.HeadPosition, out hit, ~0, QueryTriggerInteraction.Ignore)) return true;
        return hit.transform.IsChildOf(npc.transform);
    }

    /// <summary>
    /// Un lugar a la espalda del jugador (o de costado, si atras hay una pared, como en las galerias
    /// angostas): con piso, sin paredes en el medio, que entre una persona y que no se vea en pantalla.
    /// </summary>
    private bool FindSpotBehind(out Vector3 spot)
    {
        const QueryTriggerInteraction noTriggers = QueryTriggerInteraction.Ignore;
        Vector3 back = -Flat(cam.forward).normalized;
        Vector3 feet = new Vector3(player.position.x, Feet, player.position.z);
        Vector3 chest = feet + Vector3.up * 1.2f;
        foreach (float dist in new[] { behind, behind + 0.5f })
            foreach (float side in new[] { 0f, 25f, -25f, 45f, -45f, 70f, -70f, 100f, -100f, 130f, -130f })
            {
                Vector3 dir = Quaternion.Euler(0f, side, 0f) * back;
                Vector3 p = feet + dir * dist;
                if (InView(p + Vector3.up * 1.6f, 0.15f) || InView(p + Vector3.up * 0.9f, 0.15f)) continue; // se veria aparecer
                if (Physics.Raycast(chest, dir, dist + 0.35f, ~0, noTriggers)) continue;                         // pared en el medio
                if (Physics.CheckCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.6f, 0.28f, ~0, noTriggers)) continue; // no entra
                RaycastHit floor;
                if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out floor, 0.9f, ~0, noTriggers)) continue; // sin piso
                spot = floor.point;
                return true;
            }
        spot = Vector3.zero;
        return false;
    }

    /// <summary>La camara se cierra un poco de golpe y vuelve (el cuerpo que se tensa).</summary>
    private IEnumerator FovPunch()
    {
        float baseFov = camera3d.fieldOfView;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f) { camera3d.fieldOfView = Mathf.Lerp(baseFov, baseFov - 7f, t); yield return null; }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { camera3d.fieldOfView = Mathf.Lerp(baseFov - 7f, baseFov, t * t); yield return null; }
        camera3d.fieldOfView = baseFov;
    }
}
