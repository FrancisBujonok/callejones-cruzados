using UnityEngine;

/// <summary>
/// Paso 69: el tercer lugar de las puertas. Una lavanderia automatica (コインランドリー) a la
/// madrugada: tubos fluorescentes, lavarropas en fila, uno andando solo con ropa adentro, las
/// sillas de plastico, la mesa para doblar. Afuera, por la vidriera, nieva: una calle con una
/// parada de colectivo y un bloque de departamentos como los de Ulan Bator. Adentro es Japon,
/// afuera es Mongolia, y hace un rato era verano en la feria: el sueño no cierra y no tiene que cerrar.
///
/// Es la primera prueba del estilo nuevo de texturas: modelos con textura horneada en Blender
/// (Herramientas/modelos_horneados.py) y texturas de 256 px con mugre en capas
/// (Herramientas/texturas_lavanderia.py). Referencias: las dos imagenes que mando Francis, los
/// cuadros nocturnos de Edward Hopper y "Dark Water" (Hideo Nakata).
///
/// Esta en la misma escena, lejos (x 660). Coordenadas locales: el salon va de x -2.6 a 2.6 y de
/// z 0 (la vidriera) a z 9 (el fondo); la calle queda hacia -Z.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 LaundryOrigin = new Vector3(660f, 0f, 300f);
    private const int LaundryLevel = 9;

    private class LaundryData
    {
        public PortalDoor staff, toilet;
    }

    private static LaundryData BuildLaundry(Transform world)
    {
        var ld = new LaundryData();
        Transform g = BGroup(world, "Lavanderia");
        Vector3 O = LaundryOrigin;
        var rng = new System.Random(69);
        Vector3 P(float x, float y, float z) => O + new Vector3(x, y, z);
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, LaundryLevel).Box(P(x0, y0, z0), P(x1, y1, z1));
        const float H = 2.7f;

        // ---- el salon: piso, techo y paredes (texturas nuevas: tile en metros)
        Box("lavpiso", 1.2f, -2.8f, -0.2f, -0.2f, 2.8f, 0f, 9.2f);
        Box("lavtecho", 1.2f, -2.8f, H, -0.2f, 2.8f, H + 0.2f, 9.2f);
        Box("lavpared", 3f, -2.8f, 0f, -0.2f, -2.6f, H, 9.2f);                 // izquierda (lavarropas)
        Box("lavpared", 3f, 2.6f, 0f, -0.2f, 2.8f, H, 6.8f);                    // derecha, hasta la puerta del baño
        Box("lavpared", 3f, 2.6f, 0f, 8.4f, 2.8f, H, 9.2f);
        Box("lavpared", 3f, -2.8f, 0f, 9f, 0.6f, H, 9.2f);                      // fondo, hasta la puerta del personal
        Box("lavpared", 3f, 2.2f, 0f, 9f, 2.8f, H, 9.2f);
        Material wall = Mat("lavpared");
        ld.staff = BuildPortalDoor(g, "PuertaLavanderiaPersonal", P(1.4f, 0f, 9f), Vector3.back, "Lavanderia", wall, 1.6f, H, "Puerta_Personal", 3f);
        ld.toilet = BuildPortalDoor(g, "PuertaLavanderiaBano", P(2.6f, 0f, 7.6f), Vector3.left, "Lavanderia", wall, 1.6f, H, "Puerta_Bano", 3f);

        // ---- la vidriera (z 0): dos ventanales y la puerta de vidrio, cerrada con llave
        Box("lavpared", 3f, -2.8f, 0f, -0.2f, -0.6f, 0.9f, 0f);                 // antepechos
        Box("lavpared", 3f, 0.6f, 0f, -0.2f, 2.8f, 0.9f, 0f);
        Box("lavpared", 3f, -2.8f, 2.4f, -0.2f, 2.8f, H, 0f);                    // dintel
        foreach (float x in new[] { -0.75f, 0.6f }) Box("lavpared", 3f, x, 0.9f, -0.2f, x + 0.15f, 2.4f, 0f); // al lado de la puerta
        foreach (float x in new[] { -2.8f, 2.45f }) Box("lavpared", 3f, x, 0.9f, -0.2f, x + 0.35f, 2.4f, 0f);
        foreach (float x0 in new[] { -2.45f, 0.75f })                            // marcos de aluminio
        {
            float x1 = x0 + 1.7f;
            Box("aluminio", 1f, x0, 0.9f, -0.14f, x1, 0.95f, -0.06f);
            Box("aluminio", 1f, x0, 2.35f, -0.14f, x1, 2.4f, -0.06f);
            Box("aluminio", 1f, x0, 0.9f, -0.14f, x0 + 0.05f, 2.4f, -0.06f);
            Box("aluminio", 1f, x1 - 0.05f, 0.9f, -0.14f, x1, 2.4f, -0.06f);
            Box("aluminio", 1f, (x0 + x1) / 2f - 0.02f, 0.9f, -0.14f, (x0 + x1) / 2f + 0.02f, 2.4f, -0.06f);
            var stop = new GameObject("NoSalir").AddComponent<BoxCollider>();      // no se sale por la ventana
            stop.transform.SetParent(g, false);
            stop.transform.position = P((x0 + x1) / 2f, 1.65f, -0.1f);
            stop.size = new Vector3(x1 - x0, 1.5f, 0.1f);
        }
        // la puerta de vidrio: marco, un vidrio con reflejo y el cartelito
        var glassDoor = new BDraft { tile = 1f };
        glassDoor.Box(P(-0.6f, 0f, -0.14f), P(0.6f, 0.08f, -0.06f));
        glassDoor.Box(P(-0.6f, 0f, -0.14f), P(-0.54f, 2.4f, -0.06f));
        glassDoor.Box(P(0.54f, 0f, -0.14f), P(0.6f, 2.4f, -0.06f));
        glassDoor.Box(P(-0.6f, 2.15f, -0.14f), P(0.6f, 2.4f, -0.06f));
        glassDoor.Box(P(-0.02f, 0f, -0.14f), P(0.02f, 2.15f, -0.06f));
        glassDoor.Box(P(-0.54f, 0.95f, -0.14f), P(0.54f, 1.0f, -0.05f));        // la barra para empujar
        BCommit(g, "PuertaVidrio", glassDoor, Mat("aluminio"), false);
        BSign(g, "VidrioPuerta", BMat("VidrioPuertaLav", "Vidrio_Reflejo", new Color(0.55f, 0.6f, 0.65f)), P(0f, 1.12f, -0.1f), new Vector2(1.08f, 2.06f), Vector3.forward, true);
        var shut = new GameObject("PuertaCerrada").AddComponent<BoxCollider>();
        shut.transform.SetParent(g, false);
        shut.transform.position = P(0f, 1.2f, -0.1f);
        shut.size = new Vector3(1.2f, 2.4f, 0.1f);
        BSign(g, "Horario", SignMat("Lav_Cartel"), P(0f, 2.28f, -0.03f), new Vector2(0.5f, 0.125f), Vector3.forward);
        var zone = new GameObject("PensarPuerta").AddComponent<ThoughtZone>();
        zone.transform.SetParent(g, false);
        zone.transform.position = P(0f, 1f, 0.5f);
        zone.Setup(new Vector3(1.4f, 3f, 1.1f), new[] { "Cerrada con llave. Del otro lado nieva.", "No abre. Afuera no pasa nadie." });
        foreach (float x in new[] { -1.65f, 1.65f })
        {
            var zoneWin = new GameObject("PensarVentana").AddComponent<ThoughtZone>();
            zoneWin.transform.SetParent(g, false);
            zoneWin.transform.position = P(x, 1f, 0.45f);
            zoneWin.Setup(new Vector3(1.9f, 3f, 1f), new[] { "Nieva. Hace un rato era verano.", "Los carteles de afuera estan en otro idioma." });
        }

        // ---- adentro: los lavarropas contra la pared izquierda (mirando a +X)
        float[] wz = { 1.7f, 2.45f, 3.2f, 3.95f, 4.7f, 5.45f, 6.2f };
        const int running = 3;
        for (int i = 0; i < wz.Length; i++)
        {
            GameObject w = Prop(g, "Lavarropas", "Lavarropas", P(-2.22f, 0f, wz[i]), 180f, true);
            if (w == null) continue;
            if (i == running)
            {
                w.name = "LavarropasAndando";
                SwapMaterial(w, "Horneado_TamborVacio", BMat("TamborRopaLuz", "Horneado_TamborRopa", new Color(1f, 0.85f, 0.7f), true, 0.9f, true));
                Light inside = BLight(w.transform, "LuzTambor", P(-1.75f, 0.52f, wz[i]), new Color(1f, 0.62f, 0.32f), 0.7f, 2.2f);
                AudioSource s = BSound(w.transform, "Motor", "Lavanderia_Lavarropas", P(-1.9f, 0.6f, wz[i]), 0.55f, 1f, 9f, true);
                w.AddComponent<Washer>().Setup(FindChildNamed(w.transform, "Vidrio"), false, s, inside);
            }
        }
        BSign(g, "Cartel", SignMat("Lav_Cartel", true), P(-2.59f, 2.25f, 4f), new Vector2(1.6f, 0.4f), Vector3.right);

        // ---- el fondo: secadoras de a dos (mirando a -Z), una andando
        float[] dx = { -2.15f, -1.37f, -0.59f };
        for (int i = 0; i < dx.Length; i++)
            for (int k = 0; k < 2; k++)
            {
                GameObject d = Prop(g, "Secadora", "Secadora", P(dx[i], k * 0.95f, 8.62f), 270f, true);
                if (d != null && i == 1 && k == 0)
                {
                    d.name = "SecadoraAndando";
                    SwapMaterial(d, "Horneado_TamborVacio", BMat("TamborRopaLuz", "Horneado_TamborRopa", new Color(1f, 0.85f, 0.7f), true, 0.9f, true));
                    AudioSource s = BSound(d.transform, "Secado", "Lavanderia_Secadora", P(dx[i], 0.5f, 8.2f), 0.45f, 1f, 8f, true);
                    d.AddComponent<Washer>().Setup(FindChildNamed(d.transform, "Vidrio"), true, s, null);
                }
            }
        BSign(g, "Reloj", SignMat("Reloj_444"), P(-1.37f, 2.3f, 8.99f), new Vector2(0.32f, 0.32f), Vector3.back);

        // ---- la pared derecha: sillas, mesa para doblar, avisos
        Prop(g, "Sillas", "SillasFila", P(2.27f, 0f, 3.2f), 0f, true);
        Prop(g, "Mesa", "MesaDoblar", P(2.28f, 0f, 5.5f), 0f, true);
        BSign(g, "Avisos", SignMat("Lav_Avisos"), P(2.59f, 1.55f, 5.2f), new Vector2(0.4f, 0.5f), Vector3.left);
        BSign(g, "Media", SignMat("Lav_Media"), P(2.59f, 1.45f, 5.75f), new Vector2(0.24f, 0.24f), Vector3.left);
        Prop(g, "Lata", "Lata", P(1.75f, 0f, 2.6f), 35f, false);                 // la lata en el piso (como en la foto)
        Prop(g, "Lata", "Lata", P(2.15f, 0.9f, 5.9f), 120f, false);
        Prop(g, "Jabon", "ExpendedoraJabon", P(-2.36f, 0f, 0.65f), 180f, true);

        // ---- los tubos del techo
        int t = 0;
        foreach (float z in new[] { 2.4f, 6.4f })
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                Prop(g, "Tubo", "TuboTecho", P(x, H, z), 0f, false);
                Light l = BLight(g, "TuboLuz", P(x, H - 0.3f, z), new Color(0.9f, 1f, 0.94f), 1.1f, 5.8f);
                if (t++ == 2)
                {
                    AudioSource hum = l.gameObject.AddComponent<AudioSource>();
                    var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Edificio_Fluorescente.wav");
                    hum.clip = clip; hum.loop = true; hum.playOnAwake = true; hum.volume = 0.25f;
                    hum.spatialBlend = 1f; hum.rolloffMode = AudioRolloffMode.Linear; hum.minDistance = 1f; hum.maxDistance = 8f;
                    l.gameObject.AddComponent<TubeFlicker>();
                }
            }

        // ---- afuera: vereda, calle y la otra vereda, con nieve; parada, farola y el bloque
        Box("veredanieve", 2f, -25f, -0.2f, -2.6f, 25f, 0.12f, -0.2f);
        Box("nieve", 2f, -25f, -0.2f, -9f, 25f, 0.02f, -2.6f);
        foreach (float z in new[] { -5.0f, -6.6f })                              // huellas de las ruedas
            Box("asfalto", 1f, -25f, 0f, z - 0.15f, 25f, 0.03f, z + 0.15f);
        Box("veredanieve", 2f, -25f, -0.2f, -12.5f, 25f, 0.12f, -9f);
        Box("panel", 12f, -25f, 0f, -16f, 25f, 15f, -12.5f);
        for (int i = 0; i < 9; i++)                                              // ventanas con luz
        {
            int col = rng.Next(-8, 8), row = rng.Next(0, 5);
            float x = col * 3f + 1.5f;
            float y = row * 3f + 1.55f;
            BSign(g, "VentanaLuz", WindowMat("Ventana_Luz"), P(x, y, -12.47f), new Vector2(1.3f, 1.3f), Vector3.forward);
        }
        Prop(g, "Parada", "ParadaColectivo", P(0.6f, 0.12f, -10.6f), 90f, true);
        GameObject lamp = Prop(g, "Farola", "Farola", P(-2.8f, 0.12f, -9.4f), 90f, true);
        BLight(g, "LuzFarola", P(-2.8f, 5.2f, -7.9f), new Color(1f, 0.86f, 0.6f), 5f, 14f);
        BLight(g, "LuzCalle", P(4f, 6f, -8f), new Color(0.55f, 0.62f, 0.8f), 1.5f, 16f);    // el reflejo de la nieve, frio
        BLight(g, "LuzVidriera", P(0f, 1.6f, -1.3f), new Color(0.85f, 0.95f, 0.9f), 1.0f, 5f);
        BSound(g, "AfueraNieve", "Lavanderia_Nieve", P(0f, 2f, -4f), 0.35f, 3f, 16f, true);
        Snow(g, P(0f, 9f, -8.5f));
        return ld;
    }

    /// <summary>La nieve que cae afuera: copitos chicos y lentos, que se mueven un poco de costado.</summary>
    private static void Snow(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Nieve");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 10f; main.loop = true; main.prewarm = true;
        main.startLifetime = 14f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
        main.startColor = new Color(0.95f, 0.96f, 1f, 0.9f);
        main.maxParticles = 3000; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 200f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 0.5f, 12f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.25f); vel.y = new ParticleSystem.MinMaxCurve(-0.75f, -0.55f); vel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.4f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = SnowMaterial();
    }

    private static Material SnowMaterial()
    {
        string path = BuildingMatDir + "/Copo.mat";
        var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            UnityEditor.AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", Color.white);
        UnityEditor.EditorUtility.SetDirty(m);
        return m;
    }
}
