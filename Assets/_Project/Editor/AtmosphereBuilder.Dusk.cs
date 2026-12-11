using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Paso 49: arma "Reloj" (FairClock): la feria pasa del atardecer al anochecer al ritmo del gato.
///
/// Junta todo lo que se prende de noche (farolitos, bombitas de los puestos, faroles de la calle y
/// los faroles grandes del arco; no los faros de los autos) y le da a cada uno su momento:
/// - los faroles de la calle, todos juntos al principio (0.15);
/// - los faroles grandes del arco (0.3);
/// - las bombitas de los puestos, de oeste a este (0.22 a 0.42): se van prendiendo mientras el
///   jugador cruza hacia el escenario;
/// - las guirnaldas y los farolitos, de oeste a este (0.35 a 0.6).
/// Cada uno con un poco de azar, para que no se prendan en fila perfecta.
///
/// Para cambiar los momentos: LampMoments. Los colores de la noche: en el componente FairClock.
/// Lo arma Callejones > Feria de dia (capitulo 1).
/// </summary>
public static partial class AtmosphereBuilder
{
    /// <summary>Materiales que brillan de noche (por nombre) y desde/hasta cuando se prenden, de oeste a este.</summary>
    private static readonly Dictionary<string, Vector2> LampMoments = new Dictionary<string, Vector2>
    {
        { "FarolaLuz", new Vector2(0.15f, 0.15f) },
        { "FarolTela", new Vector2(0.3f, 0.3f) },
        { "FarolitoAmarillo", new Vector2(0.35f, 0.6f) },   // las bombitas de los puestos van aparte (abajo)
        { "FarolitoBlanco", new Vector2(0.35f, 0.6f) },
        { "FarolitoKanjiRojo", new Vector2(0.35f, 0.6f) },
        { "FarolitoKanjiBlanco", new Vector2(0.35f, 0.6f) },
        { "FarolitoKanjiAmarillo", new Vector2(0.35f, 0.6f) },
        { "FarolitoKanjiSake", new Vector2(0.35f, 0.6f) },
    };
    private static readonly Vector2 BulbMoments = new Vector2(0.22f, 0.42f);

    private static void BuildFairClock(Transform world, Light sun)
    {
        var lamps = new List<Renderer>();
        var moments = new List<Vector2>();
        float minX = float.MaxValue, maxX = float.MinValue;
        foreach (Renderer r in world.GetComponentsInChildren<Renderer>(true))
        {
            Material m = r.sharedMaterial;
            if (m == null || r.GetComponentInParent<TrafficCar>(true) != null) continue; // los faros de los autos, no
            if (r.name == "Llamas") continue; // las velas del altar estan siempre prendidas
            Vector2 when;
            if (r.name == "Bombitas") when = BulbMoments;
            else if (!LampMoments.TryGetValue(m.name, out when)) continue;
            lamps.Add(r);
            moments.Add(when);
            float x = r.bounds.center.x;
            minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
        }

        var rng = new System.Random(4901);
        var onAt = new float[lamps.Count];
        for (int i = 0; i < lamps.Count; i++)
        {
            float u = Mathf.InverseLerp(Mathf.Max(minX, -60f), Mathf.Min(maxX, 50f), lamps[i].bounds.center.x); // la feria va de -60 a 50
            float jitter = (float)(rng.NextDouble() - 0.5) * 0.04f;
            onAt[i] = Mathf.Clamp01(Mathf.Lerp(moments[i].x, moments[i].y, u) + jitter);
        }

        Transform g = Group(world, "Reloj");
        g.gameObject.AddComponent<FairClock>().Setup(world.GetComponentInChildren<CatTrail>(true), sun, lamps.ToArray(), onAt);
        Debug.Log("[Callejones] Reloj de la feria: " + lamps.Count + " luces que se prenden de noche.");
    }
}
