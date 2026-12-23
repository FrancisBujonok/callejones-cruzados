using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 71: la luz del edificio, como la de la lavanderia (Paso 69).
///
/// - Los tubos se ven: en vez de la franja que brillaba pegada al techo, cada luz tiene su artefacto
///   (el modelo horneado TuboTecho: la caja de chapa sucia y los dos tubos).
/// - Luz pareja en las galerias: dos tubos mas por piso, asi no quedan tramos negros entre luz y luz.
/// - Algunos tubos estan muertos (sin luz, el tubo gris): ahi queda un pozo de oscuridad.
/// - Sombras de verdad cerca tuyo: los dos tubos mas cercanos hacen sombra (NearShadows.cs), y las
///   paredes, pisos y muebles proyectan sombra (antes la luz pasaba a traves de todo).
///
/// Inspiracion: la lavanderia de Francis, los pasillos de Silent Hill 2 y los de "Kairo"
/// (Kiyoshi Kurosawa): luz fria y pareja donde hay tubo, negro donde no.
/// </summary>
public static partial class AtmosphereBuilder
{
    /// <summary>
    /// El artefacto de tubos pegado al techo. 'ceiling' = punto del techo (el modelo cuelga hacia
    /// abajo); 'alongX' = los tubos van en X (si no, en Z). 'dead' = tubo quemado: sin brillo.
    /// </summary>
    private static GameObject TubeFixture(Transform parent, Vector3 ceiling, bool alongX, bool dead = false)
    {
        GameObject f = Prop(parent, dead ? "TuboMuerto" : "TuboTecho", "TuboTecho", ceiling, alongX ? 90f : 0f, false);
        if (f != null && dead) SwapMaterial(f, "LuzTubo", BMat("TuboApagado", null, new Color(0.42f, 0.44f, 0.43f)));
        return f;
    }

    /// <summary>
    /// Sombras: las paredes, pisos y techos del edificio (las mallas de "Mallas") y los muebles con
    /// colision proyectan sombra; y el objeto "SombrasCercanas" reparte la sombra entre los tubos.
    /// </summary>
    private static void SetupNearShadows(Transform world)
    {
        int casters = 0;
        foreach (MeshRenderer r in world.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.shadowCastingMode != ShadowCastingMode.Off) continue;
            Material m = r.sharedMaterial;
            string mn = m != null ? m.name : "";
            if (mn.StartsWith("Luz") || mn.StartsWith("Prop_Luz") || mn == "Tubo" || mn == "CiudadLejos" || mn.Contains("Cartel")) continue;
            bool mesh = r.transform.parent != null && r.transform.parent.name == "Mallas";
            bool prop = r.GetComponent<Collider>() != null && r.GetComponent<MeshFilter>() != null && r.bounds.size.magnitude > 0.6f;
            if (!mesh && !prop) continue;
            r.shadowCastingMode = ShadowCastingMode.On;
            casters++;
        }
        var tubes = new List<Light>();
        string[] tubeNames = { "Tubo", "TuboDescanso", "TuboPiso", "LuzCruce", "LuzCruceOeste", "TuboRecepcion", "TuboBarra", "TuboTienda", "TuboLuz", "TuboGaleria" };
        foreach (Light l in world.GetComponentsInChildren<Light>(true))
            if (System.Array.IndexOf(tubeNames, l.name) >= 0 && System.Array.IndexOf(ShadowLights, l.name) < 0) tubes.Add(l);
        var go = new GameObject("SombrasCercanas");
        go.transform.SetParent(world, false);
        go.AddComponent<NearShadows>().Setup(tubes.ToArray());

        // Paso 72: los tubos que reaccionan. Cada luz con su artefacto (el renderer que tiene el
        // material del tubo, a menos de 0.7 m), para apagar tambien el tubo que se ve.
        foreach (Light l in world.GetComponentsInChildren<Light>(true))
            if (l.name == "TuboLuz" && !tubes.Contains(l)) tubes.Add(l);           // los de la lavanderia
        var glowRends = new List<Renderer>(); var glowIdx = new List<int>();
        foreach (MeshRenderer r in world.GetComponentsInChildren<MeshRenderer>(true))
        {
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null && ms[i].name.Contains("LuzTubo")) { glowRends.Add(r); glowIdx.Add(i); break; }
        }
        var rends = new Renderer[tubes.Count]; var slots = new int[tubes.Count];
        for (int t = 0; t < tubes.Count; t++)
        {
            slots[t] = -1; float best = 0.7f;
            for (int j = 0; j < glowRends.Count; j++)
            {
                float d = Vector3.Distance(glowRends[j].bounds.center, tubes[t].transform.position);
                if (d < best) { best = d; rends[t] = glowRends[j]; slots[t] = glowIdx[j]; }
            }
        }
        go.AddComponent<TubeReact>().Setup(tubes.ToArray(), rends, slots, BMat("TuboApagado", null, new Color(0.42f, 0.44f, 0.43f)));
        int paired = 0; foreach (Renderer r in rends) if (r != null) paired++;
        Debug.Log("[Callejones] Paso 72: " + tubes.Count + " tubos que reaccionan, " + paired + " con su artefacto.");
        Debug.Log("[Callejones] Paso 71: " + casters + " mallas con sombra, " + tubes.Count + " tubos que pueden hacer sombra.");
    }
}
