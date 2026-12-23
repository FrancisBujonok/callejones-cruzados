using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Paso 72: los tubos reaccionan cuando pasa algo raro.
///
/// Cualquier script puede llamar a TubeReact.Pulse(lugar, radio, tipo) y los tubos de alrededor
/// responden. El artefacto tambien: el tubo se ve apagado mientras la luz esta apagada.
/// - Blink: dos a cuatro parpadeos rapidos, como una baja de tension.
/// - Out: se apagan un segundo largo y vuelven tartamudeando.
/// - Wave: parpadean de a uno, empezando por el mas cercano a 'lugar' y alejandose (o acercandose):
///   como si algo pasara caminando por abajo de los tubos.
///
/// Ademas, cada tanto (70 a 140 s), si estas en una galeria del edificio, pasa una ola sola: empieza
/// en el tubo mas lejano de tu piso y viene hacia vos, y se corta justo arriba tuyo. No hay nadie.
///
/// Referencias: "Kairo" (Kiyoshi Kurosawa) y "Lights Out" (David F. Sandberg): la luz como el unico
/// aviso de que algo esta ahi. Lo arma AtmosphereBuilder.BuildingTubes.cs.
/// </summary>
public class TubeReact : MonoBehaviour
{
    public enum Kind { Blink, Out, Wave }

    [SerializeField] private Light[] tubes;            // las luces de los tubos
    [SerializeField] private Renderer[] fixtures;      // el artefacto de cada uno (puede faltar)
    [SerializeField] private int[] glowSlot;           // en que material del artefacto esta el tubo
    [SerializeField] private Material deadTube;        // el tubo apagado
    [SerializeField] private Vector2 ambientEvery = new Vector2(70f, 140f);
    [SerializeField] private Bounds galleries = new Bounds(new Vector3(-1.5f, 8f, 12f), new Vector3(16f, 12f, 9f));

    private static TubeReact instance;
    private bool[] busy;
    private Material[] glowMat;
    private Transform player;
    private float nextAmbient;

    public void Setup(Light[] lights, Renderer[] rends, int[] slots, Material dead)
    {
        tubes = lights; fixtures = rends; glowSlot = slots; deadTube = dead;
    }

    private void Awake()
    {
        instance = this;
        busy = new bool[tubes.Length];
        glowMat = new Material[tubes.Length];
        for (int i = 0; i < tubes.Length; i++)
            if (fixtures[i] != null && glowSlot[i] >= 0) glowMat[i] = fixtures[i].sharedMaterials[glowSlot[i]];
    }

    private void Start()
    {
        var fp = FindFirstObjectByType<FirstPersonController>();
        if (fp != null) player = fp.transform;
        nextAmbient = Time.time + Random.Range(ambientEvery.x, ambientEvery.y);
    }

    /// <summary>Que reaccionen los tubos a menos de 'radius' de 'at'. 'delay': esperar antes.</summary>
    public static void Pulse(Vector3 at, float radius, Kind kind, float delay = 0f)
    {
        if (instance != null) instance.StartCoroutine(instance.DoPulse(at, radius, kind, delay));
    }

    private IEnumerator DoPulse(Vector3 at, float radius, Kind kind, float delay, bool sameFloor = false)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        for (int i = 0; i < tubes.Length; i++)
        {
            Light l = tubes[i];
            if (l == null || !l.isActiveAndEnabled || busy[i]) continue;
            float d = Vector3.Distance(l.transform.position, at);
            if (d > radius) continue;
            if (sameFloor && Mathf.Abs(l.transform.position.y - at.y) > 1f) continue;
            float wait = kind == Kind.Wave ? d * 0.3f : Random.Range(0f, 0.08f);
            StartCoroutine(Tube(i, kind, wait));
        }
    }

    private IEnumerator Tube(int i, Kind kind, float wait)
    {
        busy[i] = true;
        if (wait > 0f) yield return new WaitForSeconds(wait);
        Light l = tubes[i];
        var flicker = l.GetComponent<TubeFlicker>();
        if (flicker != null) flicker.enabled = false;
        float on = l.intensity;
        if (kind == Kind.Out)
        {
            Set(i, false, on); yield return new WaitForSeconds(Random.Range(0.9f, 1.4f));
            for (int k = Random.Range(3, 6); k > 0; k--)              // vuelve tartamudeando
            {
                Set(i, true, on); yield return new WaitForSeconds(Random.Range(0.03f, 0.1f));
                Set(i, false, on); yield return new WaitForSeconds(Random.Range(0.05f, 0.2f));
            }
        }
        else
        {
            int blinks = kind == Kind.Wave ? Random.Range(1, 3) : Random.Range(2, 5);
            for (int k = 0; k < blinks; k++)
            {
                Set(i, false, on); yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
                Set(i, true, on); yield return new WaitForSeconds(Random.Range(0.04f, 0.15f));
            }
        }
        Set(i, true, on);
        if (flicker != null) flicker.enabled = true;
        busy[i] = false;
    }

    /// <summary>Prende o apaga un tubo: la luz y como se ve el artefacto.</summary>
    private void Set(int i, bool lit, float on)
    {
        tubes[i].intensity = lit ? on : on * 0.04f;
        Renderer r = fixtures[i];
        if (r == null || glowSlot[i] < 0 || deadTube == null) return;
        Material[] mats = r.sharedMaterials;
        mats[glowSlot[i]] = lit ? glowMat[i] : deadTube;
        r.sharedMaterials = mats;
    }

    private void Update()
    {
        if (player == null || Time.time < nextAmbient) return;
        nextAmbient = Time.time + Random.Range(ambientEvery.x, ambientEvery.y);
        if (!galleries.Contains(player.position)) return;
        // la ola sola: desde el tubo mas lejano del piso (a menos de 14 m) hacia el jugador
        int far = -1; float farD = 0f;
        for (int i = 0; i < tubes.Length; i++)
        {
            Light l = tubes[i];
            if (l == null || !l.isActiveAndEnabled) continue;
            Vector3 v = l.transform.position - player.position;
            if (Mathf.Abs(v.y - 1.3f) > 1.6f) continue;                 // solo los de tu piso
            float d = new Vector2(v.x, v.z).magnitude;
            if (d < 14f && d > farD) { farD = d; far = i; }
        }
        if (far < 0 || farD < 5f) return;
        Vector3 origin = tubes[far].transform.position;
        // solo los tubos que estan entre el origen y el jugador (la ola se corta arriba tuyo)
        float reach = Vector3.Distance(origin, player.position) + 0.5f;
        StartCoroutine(DoPulse(origin, reach, Kind.Wave, 0f, true));
    }
}
