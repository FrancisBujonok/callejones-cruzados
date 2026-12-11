using UnityEngine;

/// <summary>
/// Paso 50: arma "Show" (FairShow): el show del escenario. Dos fuentes de sonido en el escenario
/// para el tambor (se oyen desde toda la feria, hasta 75 m) con las mismas frases de taiko de
/// siempre (Audio/Reales/Tambor*).
///
/// Donde se junta la gente, hacia donde mira y que puestos se quedan solos: en el componente FairShow.
/// Lo arma Callejones > Feria de dia (capitulo 1).
/// </summary>
public static partial class AtmosphereBuilder
{
    private static void BuildFairShow(Transform world)
    {
        Transform g = Group(world, "Show");
        g.localPosition = new Vector3(31f, 1.2f, 1.5f); // el escenario
        AudioClip[] drums = LoadRealSounds("Tambor");
        var sources = new AudioSource[2];
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = NewSource(g, "Tambor" + i, null, false, 30);
            sources[i].volume = 0.9f;
            Make3D(sources[i], 4f, 75f);
        }
        if (drums.Length == 0) Debug.LogWarning("[Callejones] No encontre los sonidos del tambor (Tambor*): el show va a ser mudo.");
        g.gameObject.AddComponent<FairShow>().Setup(world.GetComponentInChildren<CatTrail>(true), drums, sources);
    }
}
