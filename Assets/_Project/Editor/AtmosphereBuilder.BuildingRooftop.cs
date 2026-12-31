using UnityEngine;

/// <summary>
/// Paso 80: la azotea (RooftopZone). El techo de un edificio de Taipei/Hong Kong, de noche:
///
/// - El techo de cemento con parches de brea y el parapeto; dos casillas de escalera: la de llegada
///   (con su lamparita y el cartel 頂樓) y la de enfrente, con una escalera que baja un piso hasta
///   una puerta "RF". Tanques de agua de acero, aires, antenas viejas, una soga con ropa, macetas de
///   telgopor con verdura y una silla de plastico roja mirando la ciudad.
/// - Alrededor, edificios con ventanas prendidas y carteles de neon verticales (按摩, 旅館, 牛肉麵,
///   KTV, 當舖); mas lejos, un anillo de torres y el cielo naranja de la ciudad.
/// - Alguien fuma en otra terraza.
///
/// Inspiracion: las azoteas de Wong Kar-wai (Chungking Express) y de Tsai Ming-liang.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 RooftopOrigin = new Vector3(1400f, 0f, 300f);
    private const int RooftopLevel = 14;

    private class RooftopData
    {
        public PortalDoor arrival, stairs;
    }

    private static RooftopData BuildRooftop(Transform world)
    {
        var data = new RooftopData();
        Transform g = BGroup(world, "Azotea");
        Vector3 P(float x, float y, float z) => RooftopOrigin + new Vector3(x, y, z);
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, RooftopLevel).Box(P(x0, y0, z0), P(x1, y1, z1));

        // ---- el techo (con el hueco de la escalera), el parapeto y la fachada de abajo
        // Paso 87: una sola malla (BDraft.Grid) con el hueco de la escalera y su descanso, sin rendijas
        D("azoteapiso", 4f, RooftopLevel).Grid(RooftopOrigin,
            new[] { -11f, -7f, -3f, 1f, 6f, 6.3f, 9.7f, 10f, 11f }, new[] { -9f, -8f, -5.5f, -3.3f, -2f, 2f, 5.5f, 9f }, -0.2f,
            (x, z) => !(x > 6f && x < 10f && z > -8f && z < -2f) || (x > 6.3f && x < 9.7f && z > -3.3f));
        Box("azoteapared", 3f, -11f, 0f, 8.75f, 11f, 1.1f, 9f);
        Box("azoteapared", 3f, -11f, 0f, -9f, 11f, 1.1f, -8.75f);
        Box("azoteapared", 3f, -11f, 0f, -8.75f, -10.75f, 1.1f, 8.75f);
        Box("azoteapared", 3f, 10.75f, 0f, -8.75f, 11f, 1.1f, 8.75f);
        Box("edificionoche", 10f, -11f, -40f, -9f, 11f, -0.2f, 9f);
        Box("asfalto", 6f, -150f, -40.2f, -150f, 150f, -40f, 150f);

        // ---- la casilla de llegada (oeste) con su puerta, la lamparita y el cartel
        Box("azoteapared", 3f, -10f, 0f, 2f, -7.2f, 2.7f, 6f);
        Box("azoteapared", 3f, -10.1f, 2.7f, 1.9f, -6.9f, 2.85f, 6.1f);
        data.arrival = BuildPortalDoor(g, "PuertaAzotea", P(-7f, 0f, 4f), Vector3.right, "Azotea", Mat("azoteapared"), 4f, 2.7f, null, 3f);
        BSign(g, "CartelAzotea", SignMat("Cartel_Azotea"), P(-6.98f, 2.4f, 3.3f), new Vector2(0.6f, 0.3f), Vector3.right);
        var bulbA = new BDraft { tile = 1f };
        bulbA.Box(P(-6.95f, 2.3f, 4.75f), P(-6.85f, 2.4f, 4.85f));
        BCommit(g, "Lamparita", bulbA, BMat("Lamparita", null, new Color(1f, 0.86f, 0.6f), true, 5f), false);
        BLight(g, "LuzLamparita", P(-6.6f, 2.3f, 4.8f), new Color(1f, 0.75f, 0.45f), 1.3f, 5.5f);

        // ---- la casilla de la escalera (este): paredes, techo, la escalera y la puerta "RF" de abajo
        Box("azoteapared", 3f, 6f, -2.6f, -8f, 6.3f, 0f, -2f);                // paredes bajo el techo
        Box("azoteapared", 3f, 9.7f, -2.6f, -8f, 10f, 0f, -2f);
        Box("azoteapared", 3f, 6f, 0f, -8f, 6.3f, 2.7f, -3.3f);               // la pared con el hueco
        Box("azoteapared", 3f, 6f, 0f, -2.3f, 6.3f, 2.7f, -2f);
        Box("azoteapared", 3f, 6f, 2.1f, -3.3f, 6.3f, 2.7f, -2.3f);
        Box("azoteapared", 3f, 9.7f, 0f, -8f, 10f, 2.7f, -2f);
        Box("azoteapared", 3f, 6.3f, 0f, -2.3f, 9.7f, 2.7f, -2f);
        Box("azoteapared", 3f, 6.3f, 0.2f, -8f, 9.7f, 2.7f, -7.7f);
        Box("azoteapared", 3f, 5.9f, 2.7f, -8.1f, 10.1f, 2.85f, -1.9f);
        const int steps = 12;
        const float run = 3.2f / steps;
        for (int i = 0; i < steps; i++)
        {
            float z0 = -3.3f - i * run;
            Box("escalon", 1f, 6.3f, -2.6f, z0 - run, 9.7f, -0.2f * (i + 1), z0);
        }
        Box("azoteapiso", 2.5f, 6.3f, -2.6f, -7.7f, 9.7f, -2.4f, -6.5f);       // el descanso de abajo
        data.stairs = BuildPortalDoor(g, "PuertaEscaleraAzotea", P(8f, -2.4f, -7.7f), Vector3.forward, "Azotea", Mat("azoteapared"), 3.4f, 2.6f, "Puerta_RF", 3f);
        var cable = new BDraft { tile = 1f };
        cable.Box(P(7.99f, 0.45f, -7.21f), P(8.01f, 2.7f, -7.19f));
        BCommit(g, "Cable", cable, Mat("metal"), false);
        var bulbB = new BDraft { tile = 1f };
        bulbB.Box(P(7.95f, 0.35f, -7.25f), P(8.05f, 0.45f, -7.15f));
        BCommit(g, "LamparitaEscalera", bulbB, BMat("Lamparita", null, new Color(1f, 0.86f, 0.6f), true, 5f), false);
        Light stairLight = BLight(g, "LuzEscalera", P(8f, 0.2f, -7.2f), new Color(1f, 0.75f, 0.45f), 1.6f, 5f);
        stairLight.gameObject.AddComponent<TubeFlicker>();

        // ---- lo de arriba: tanques, aires, antenas, macetas y la silla
        Prop(g, "Tanque", "TanqueAgua", P(-8f, 0f, -6f), 0f, true);
        Prop(g, "Tanque", "TanqueAgua", P(-8f, 0f, -2.8f), 0f, true);
        foreach (Vector3 at in new[] { P(10.2f, 0f, 2f), P(10.2f, 0f, 5.2f), P(-3f, 0f, -8.3f) })
            Prop(g, "Aire", "AireAcondicionado", at, at.x > RooftopOrigin.x ? 180f : 90f, true);
        Prop(g, "Antena", "Antena", P(-9.3f, 2.85f, 3f), 20f, false);
        Prop(g, "Antena", "Antena", P(4f, 0f, 8.4f), -35f, false);
        Prop(g, "Antena", "Antena", P(9f, 2.85f, -6f), 60f, false);
        foreach (float x in new[] { -5f, -2.2f, -1.2f, 1.2f, 2.4f, 5f })
            Prop(g, "Maceta", "MacetaTelgopor", P(x, 0f, 8.3f), 0f, true);
        Prop(g, "Silla", "SillaPlastico", P(0f, 0f, 7.9f), 90f, false);

        // ---- la soga con la ropa (una prenda menos por vuelta)
        Box("metal", 1f, -5.05f, 0f, -5.55f, -4.95f, 2.05f, -5.45f);
        Box("metal", 1f, 2.95f, 0f, -5.55f, 3.05f, 2.05f, -5.45f);
        Box("metal", 1f, -5f, 1.94f, -5.51f, 3f, 1.96f, -5.49f);
        // Paso 87: es siempre la misma remera amarilla, de la talla de un bebe a la de un adulto. Alguien la
        // sigue lavando. En cada vuelta falta la mas chica (la que gotea en el locker 14 del sentō, Paso 88).
        Material yellow = BMat("PrendaAmarilla", "Horneado_Camiseta", new Color(1f, 0.92f, 0.34f), false, 1f, true);
        var clothes = new GameObject[9];
        var sway = new Transform[9];
        float cx0 = -4.75f;
        for (int i = 0; i < 9; i++)
        {
            float size = Mathf.Lerp(0.3f, 1.2f, i / 8f), width = 0.84f * size;
            GameObject c = Prop(g, "Remera" + (i + 1), "Camiseta", P(cx0 + width / 2f, 1.95f, -5.5f), 90f, false);
            cx0 += width + 0.11f;
            if (c == null) continue;
            c.transform.localScale = Vector3.one * size;
            SwapMaterial(c, "Horneado", yellow);
            clothes[i] = c; sway[i] = c.transform;
        }
        GameObject[] order = { clothes[0], clothes[1], clothes[2], clothes[3], clothes[4] };

        // ---- los edificios de alrededor (y la terraza de abajo donde fuma alguien). Los de enfrente de
        // la silla (norte) son mas bajos que la azotea: desde ahi se ve lejos.
        float[][] blocks =
        {
            new[] { -30f, 16f, -14f, 28f, 4f }, new[] { -12f, 18f, -2f, 26f, -8f }, new[] { 0f, 15f, 12f, 30f, -6f },
            new[] { 14f, 17f, 30f, 27f, -3f }, new[] { -30f, 40f, -14f, 55f, 25f }, new[] { 15f, 38f, 40f, 50f, 18f },
            new[] { 16f, -12f, 28f, 10f, 2f }, new[] { 32f, -20f, 45f, 5f, 14f }, new[] { -30f, -10f, -16f, 12f, 6f },
            new[] { -45f, -25f, -34f, 0f, 20f }, new[] { -20f, -28f, -5f, -15f, -5f }, new[] { 0f, -30f, 20f, -16f, 9f },
        };
        for (int i = 0; i < blocks.Length; i++)
        {
            float[] b = blocks[i];
            Box(i % 2 == 0 ? "edificionoche" : "edificionoche2", 10f, b[0], -40f, b[1], b[2], b[4], b[3]);
            Box("azoteapiso", 3f, b[0] - 0.2f, b[4], b[1] - 0.2f, b[2] + 0.2f, b[4] + 0.15f, b[3] + 0.2f);   // la cornisa
        }
        var rnd = new System.Random(80);
        for (int i = 0; i < 18; i++)                                          // el anillo de torres lejanas
        {
            float a = i * Mathf.PI * 2f / 18f + (float)rnd.NextDouble() * 0.15f;
            float r = 78f + (float)rnd.NextDouble() * 12f, w = 10f + (float)rnd.NextDouble() * 7f;
            float cx = Mathf.Cos(a) * r, cz = Mathf.Sin(a) * r, top = 5f + (float)rnd.NextDouble() * 40f;
            Box(i % 2 == 0 ? "edificionoche2" : "edificionoche", 10f, cx - w / 2f, -40f, cz - w / 2f, cx + w / 2f, top, cz + w / 2f);
        }

        // ---- los carteles de neon (se apaga uno por vuelta: cada uno con su luz, en un grupo)
        GameObject Neon(string name, string tex, Vector3 at, Vector3 facing, Color col, float height)
        {
            Transform n = BGroup(g, name);
            BSign(n, "Cartel", SignMat(tex, true), at, new Vector2(height * 0.3f, height), facing, true);
            BLight(n, "Luz", at + facing * 1.2f, col, 3f, 10f);
            return n.gameObject;
        }
        var neons = new[]
        {
            Neon("Neon_Masaje", "Neon_Masaje", P(3f, -10f, 14.92f), Vector3.back, new Color(1f, 0.35f, 0.8f), 4f),
            Neon("Neon_KTV", "Neon_KTV", P(15.92f, -3f, 0f), Vector3.left, new Color(0.45f, 1f, 0.55f), 3.2f),
            Neon("Neon_Hotel", "Neon_Hotel", P(-16f, 0f, 15.92f), Vector3.back, new Color(0.35f, 0.85f, 1f), 4f),
            Neon("Neon_Fideos", "Neon_Fideos", P(17f, -7f, 16.92f), Vector3.back, new Color(1f, 0.8f, 0.25f), 4f),
            Neon("Neon_Empeno", "Neon_Empeno", P(-15.92f, 1f, -2f), Vector3.right, new Color(1f, 0.3f, 0.25f), 4f),
        };

        // ---- el que fuma en otra terraza (cada vuelta mas cerca)
        GameObject smoker = Prop(g, "QueFuma", "Silueta", P(27f, 18.15f, 40f), 0f, false);
        if (smoker != null)
        {
            var ember = new BDraft { tile = 1f };
            ember.Box(new Vector3(-0.2f, 1.42f, 0.12f), new Vector3(-0.17f, 1.45f, 0.15f));
            BCommit(smoker.transform, "Brasa", ember, BMat("Brasa", null, new Color(1f, 0.35f, 0.1f), true, 4f), false);
            Light emberLight = BLight(smoker.transform, "LuzBrasa", smoker.transform.position + new Vector3(0.2f, 1.45f, 0f), new Color(1f, 0.45f, 0.15f), 1.2f, 1.2f);
            emberLight.transform.localPosition = new Vector3(-0.3f, 1.45f, 0.15f);
        }
        Vector3[] smokerSpots = { P(27f, 18.15f, 40f), P(-7f, -7.85f, 19.5f), P(17.5f, 2.15f, -1f) };

        // ---- el cielo de la ciudad y la luz baja y naranja (prendida solo en la zona)
        var sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sky.name = "CieloCiudad";
        Object.DestroyImmediate(sky.GetComponent<Collider>());
        sky.transform.SetParent(g, false);
        sky.transform.position = P(0f, -20f, 0f);
        sky.transform.localScale = Vector3.one * 260f;
        Material skyMat = BMat("CieloCiudad", "Cielo_Ciudad", Color.white, true, 1f);
        skyMat.SetColor("_BaseColor", Color.black);
        skyMat.SetColor("_Color", Color.black);
        skyMat.SetColor("_EmissionColor", Color.white);
        skyMat.SetTextureScale("_BaseMap", new Vector2(3f, 1f));
        skyMat.SetFloat("_Cull", 1f);
        var skyR = sky.GetComponent<MeshRenderer>();
        skyR.sharedMaterial = skyMat;
        skyR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var glow = new GameObject("LuzCiudad").AddComponent<Light>();
        glow.transform.SetParent(g, false);
        glow.transform.rotation = Quaternion.Euler(14f, 200f, 0f);
        glow.type = LightType.Directional;
        glow.color = new Color(1f, 0.62f, 0.38f);
        glow.intensity = 0.6f;                                          // Paso 87: era 0.35
        glow.shadows = LightShadows.None;

        // ---- pensamientos al empujar el parapeto
        void Think(string name, Vector3 at, Vector3 size, params string[] lines)
        {
            var z = new GameObject(name).AddComponent<ThoughtZone>();
            z.transform.SetParent(g, false);
            z.transform.position = at;
            z.Setup(size, lines);
        }
        string[] edge = { "Es alto. No me quiero asomar más.", "Abajo pasan motos. Nadie mira para arriba." };
        Think("PensarBordeN", P(0f, 1f, 8.2f), new Vector3(22f, 3f, 1.2f), edge);
        Think("PensarBordeS", P(0f, 1f, -8.2f), new Vector3(22f, 3f, 1.2f), edge);
        Think("PensarBordeO", P(-10.2f, 1f, 0f), new Vector3(1.2f, 3f, 18f), edge);
        Think("PensarBordeE", P(10.2f, 1f, 0f), new Vector3(1.2f, 3f, 18f), edge);

        // ---- sonidos y la zona
        AudioSource city = BSound(g, "Ciudad", "Azotea_Ciudad", P(0f, 2f, 0f), 0.55f, 30f, 60f, false);
        AudioSource wind = BSound(g, "Viento", "Azotea_Viento", P(0f, 2f, 8f), 0.1f, 30f, 60f, false);
        AudioSource release = BSound(g, "Respiro", "Azotea_Respiro", P(0f, 2f, 9f), 0.8f, 30f, 60f, false);
        foreach (AudioSource s in new[] { city, wind }) if (s != null) { s.loop = true; s.playOnAwake = false; }
        if (release != null) { release.loop = false; release.playOnAwake = false; }

        var zone = new GameObject("Azotea").AddComponent<RooftopZone>();
        zone.transform.SetParent(g, false);
        zone.transform.position = P(0f, 0f, 0f);
        zone.Setup(new Vector3(24f, 8f, 20f), glow, data.arrival, data.stairs, P(0f, 0f, 7.3f), Vector3.forward, city, wind, release);
        zone.SetupChanges(order, sway, neons, smoker != null ? smoker.transform : null, smokerSpots);
        BuildRooftopUneasy(g, zone);
        return data;
    }

    // ------------------------------------------------------------------ Paso 87: la luz y lo que se acumula

    /// <summary>
    /// - Una guirnalda de lamparitas de una casilla a la otra y tres luces de color en los bordes (los neones).
    /// - Veinte ventanas con alguien parado en la misma pose, que aparecen de a pocas en cada vuelta.
    /// - El cartel de la clinica de ojos, que se despierta. El tacho de las ofrendas de papel, prendido, y los
    ///   dos chicos de papel que despues estan al lado de la silla.
    /// Inspiracion: El inquilino (Roman Polanski, 1976), El gran Gatsby (F. Scott Fitzgerald) y las figuras de
    /// papel que se queman por los muertos en Taiwan y Hong Kong (紙紮).
    /// </summary>
    private static void BuildRooftopUneasy(Transform world, RooftopZone zone)
    {
        Transform g = BGroup(world, "Inquietante");
        Vector3 P(float x, float y, float z) => RooftopOrigin + new Vector3(x, y, z);

        // ---- la guirnalda: un cable que cuelga y una lamparita cada metro
        Vector3 a = P(-6.9f, 2.72f, 2.3f), b = P(5.95f, 2.72f, -2.6f);
        Vector3 Hang(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (0.4f * 4f * t * (1f - t));
        var wire = new BDraft { tile = 1f };
        var bulbs = new BDraft { tile = 1f };
        const int parts = 14;
        for (int i = 0; i < parts; i++)
        {
            Vector3 p0 = Hang(i / (float)parts), p1 = Hang((i + 1) / (float)parts), d = (p1 - p0).normalized;
            foreach (Vector3 f in new[] { Vector3.Cross(d, Vector3.up).normalized, Vector3.Cross(Vector3.up, d).normalized })
                wire.Sign((p0 + p1) / 2f, new Vector2(Vector3.Distance(p0, p1), 0.016f), f, Vector3.Cross(-f, d));
            if (i == 0) continue;
            bulbs.Box(p0 + new Vector3(-0.035f, -0.11f, -0.035f), p0 + new Vector3(0.035f, -0.02f, 0.035f));
            if (i % 3 == 1) BLight(g, "LuzGuirnalda", p0 + Vector3.down * 0.25f, new Color(1f, 0.76f, 0.46f), 1.3f, 5.5f);
        }
        BCommit(g, "CableGuirnalda", wire, Mat("negro"), false);
        BCommit(g, "Guirnalda", bulbs, BMat("Lamparita", null, new Color(1f, 0.86f, 0.6f), true, 5f), false);
        BLight(g, "LuzBordeNorte", P(1f, 2.6f, 9.6f), new Color(1f, 0.35f, 0.8f), 2f, 8f);
        BLight(g, "LuzBordeEste", P(11.6f, 2.6f, 1.5f), new Color(0.4f, 1f, 0.6f), 1.5f, 8f);
        BLight(g, "LuzBordeOeste", P(-11.4f, 2.6f, -4f), new Color(1f, 0.36f, 0.26f), 1.8f, 8f);

        // ---- las ventanas (justo encima de las de la fachada: una cada 2.5 m, el centro a 1.367 del piso)
        var windows = new System.Collections.Generic.List<GameObject>();
        void Window(Vector3 at, Vector3 facing, bool warm)
        {
            Material m = SignMat(warm ? "Ventana_Figura" : "Ventana_Figura2", true);
            m.SetFloat("_PS1DepthOffset", -2f);
            windows.Add(BSign(g, "VentanaConAlguien" + (windows.Count + 1), m, at + facing * 0.06f, new Vector2(1.56f, 1.25f), facing).gameObject);
        }
        const float y0 = 1.367f;
        void South(float x, int floor) => Window(P(x, y0 + 2.5f * floor, -16f), Vector3.forward, true);
        void West(float z, int floor) => Window(P(-16f, y0 + 2.5f * floor, z), Vector3.right, true);
        void East(float z, int floor) => Window(P(32f, y0 + 2.5f * floor, z), Vector3.left, false);
        void North(float x, int floor) => Window(P(x, y0 + 2.5f * floor, x > 0f ? 38f : 40f), Vector3.back, x < 0f);
        South(6.25f, 1); North(21.25f, 2);                                            // al llegar: dos
        West(6.25f, 1); East(-3.75f, 2); North(-18.75f, 5); South(13.75f, 0);           // primera vuelta: seis
        South(1.25f, 2); South(11.25f, 2); West(1.25f, 1); West(-6.25f, 1); North(28.75f, 4); East(1.25f, 3);   // segunda: doce
        South(3.75f, 0); South(8.75f, 0); South(16.25f, 1); South(18.75f, 2); West(8.75f, 0); West(3.75f, 0); North(18.75f, 5); North(-23.75f, 3);

        // ---- el cartel de la clinica de ojos, arriba del edificio de atras de la soga
        var post = new BDraft { tile = 1f };
        foreach (float x in new[] { 6.6f, 10f, 13.4f }) post.Box(P(x - 0.1f, 9f, -16.9f), P(x + 0.1f, 14.2f, -16.7f));
        post.Box(P(5.35f, 9.65f, -16.7f), P(14.65f, 14.35f, -16.5f));
        BCommit(g, "EstructuraCartel", post, Mat("metal"), false);
        var stages = new Material[3];
        for (int k = 0; k < 3; k++)
        {
            stages[k] = SignMat("Ojos_" + k, true);
            stages[k].SetColor("_EmissionColor", Color.white * 0.75f);
        }
        Renderer eyes = BSign(g, "CartelOjos", stages[0], P(10f, 12f, -16.42f), new Vector2(9f, 4.5f), Vector3.forward);
        BLight(g, "LuzCartelOjos", P(10f, 10.2f, -14.6f), new Color(1f, 0.92f, 0.76f), 2.4f, 8f);

        // ---- el tacho de las ofrendas y los dos chicos de papel
        Vector3 drum = P(-3.2f, 0f, 0.6f);
        Prop(g, "TachoOfrendas", "TamborPapel", drum, 200f, true);
        Light fire = BLight(g, "LuzTacho", drum + Vector3.up * 1.15f, new Color(1f, 0.5f, 0.18f), 2.6f, 5f);
        MakePuff(g, "HumoTacho", drum + Vector3.up * 0.8f, new Color(0.5f, 0.48f, 0.5f, 0.2f), 5f, 0.22f, 3.6f, 0.45f);
        MakePuff(g, "ChispasTacho", drum + Vector3.up * 0.78f, new Color(1f, 0.5f, 0.12f, 0.95f), 5f, 0.025f, 1.7f, 0.7f);
        var kids = new Transform[2];
        for (int k = 0; k < 2; k++)
        {
            Vector3 at = drum + new Vector3(k == 0 ? -0.85f : 0.8f, 0f, -0.35f);
            GameObject kid = Prop(g, k == 0 ? "NinoPapel" : "NinaPapel", k == 0 ? "NinoPapel" : "NinaPapel", at, 0f, false);
            if (kid == null) continue;
            BSign(kid.transform, "Cara", SoftMat(k == 0 ? "Cara_Papel_A" : "Cara_Papel_B", 0.12f), at + new Vector3(-0.104f, 0.75f, 0f), new Vector2(0.215f, 0.22f), Vector3.left);
            Vector3 to = P(-6f, 0f, 3.6f) - at; to.y = 0f;                             // miran a la puerta por la que llegas
            kid.transform.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, to.normalized));
            kids[k] = kid.transform;
        }
        var think = new GameObject("PensarTacho").AddComponent<ThoughtZone>();
        think.transform.SetParent(g, false);
        think.transform.position = drum + Vector3.up;
        think.Setup(new Vector3(1.9f, 3f, 1.9f), new[] { "Acá se quema papel para los que no están. Plata, ropa, casas.", "También queman acompañantes." });

        zone.SetupUneasy(windows.ToArray(), eyes, stages, kids, new[] { P(-0.78f, 0f, 7.7f), P(0.78f, 0f, 7.7f) }, 90f, fire);
    }
}
