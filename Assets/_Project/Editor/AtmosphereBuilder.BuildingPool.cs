using UnityEngine;

/// <summary>
/// Paso 78: la pileta de afuera de una escuela (PoolZone). Una puerta del capitulo 3 da al patio
/// de atras de una escuela japonesa, al atardecer y nublado. No hay nadie.
///
/// - La pileta de 25 m con seis carriles, el agua negra que se mueve sola, las corcheras, las
///   escaleritas, los seis bancos de largada y la silla alta del profesor.
/// - La pileta chica, vacia: azulejos sucios, tres escalones y el desague. Ahi esta la llave.
/// - La escuela al fondo (tres pisos, ventanas, el reloj en las 4:44, los vestuarios cerrados) y la
///   ducha de pies que se cruza para llegar a la pileta.
/// - Un paredon alrededor; detras, arboles oscuros, montañas lejos y un cielo cubierto.
/// - Dos reflectores: uno anda (blanco, como una linterna sobre el piso), el otro titila.
///
/// Se entra por la puerta de la escuela (z 14) y se sale por el porton del fondo (z -20), los dos
/// en la red de puertas. Inspiracion: The Mimic (Roblox, capitulo 1) y las piletas escolares
/// vacias de las fotos de "liminal spaces".
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 PoolOrigin = new Vector3(1100f, 0f, 300f);
    private const int PoolLevel = 12;

    private class PoolData
    {
        public PortalDoor schoolDoor, gate;
    }

    private static PoolData BuildPool(Transform world)
    {
        var data = new PoolData();
        Transform g = BGroup(world, "Pileta");
        Vector3 P(float x, float y, float z) => PoolOrigin + new Vector3(x, y, z);
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, PoolLevel).Box(P(x0, y0, z0), P(x1, y1, z1));

        // ---- el piso de cemento (con los huecos de las dos piletas)
        Box("hormigon", 1.5f, -30f, -0.2f, 5f, 20f, 0f, 14f);
        Box("hormigon", 1.5f, -30f, -0.2f, -20f, 20f, 0f, -5f);
        Box("hormigon", 1.5f, 12.5f, -0.2f, -5f, 20f, 0f, 5f);
        Box("hormigon", 1.5f, -17f, -0.2f, -5f, -12.5f, 0f, 5f);
        Box("hormigon", 1.5f, -30f, -0.2f, -5f, -24f, 0f, 5f);
        Box("hormigon", 1.5f, -24f, -0.2f, -5f, -17f, 0f, -3f);
        Box("hormigon", 1.5f, -24f, -0.2f, 3f, -17f, 0f, 5f);

        // ---- la pileta grande: fondo, paredes de azulejo (el borde de arriba es el cemento), agua
        Box("piletaazulejo", 1f, -12.5f, -1.9f, -5f, 12.5f, -1.7f, 5f);
        Box("piletaazulejo", 1f, -12.7f, -1.9f, -5.2f, -12.5f, -0.2f, 5.2f);
        Box("piletaazulejo", 1f, 12.5f, -1.9f, -5.2f, 12.7f, -0.2f, 5.2f);
        Box("piletaazulejo", 1f, -12.5f, -1.9f, -5.2f, 12.5f, -0.2f, -5f);
        Box("piletaazulejo", 1f, -12.5f, -1.9f, 5f, 12.5f, -0.2f, 5.2f);
        var water = new BDraft { tile = 2.5f };
        water.Box(P(-12.5f, -0.34f, -5f), P(12.5f, -0.3f, 5f));
        GameObject waterGo = BCommit(g, "Agua", water, Mat("aguapileta"), false);
        waterGo.AddComponent<PoolWater>();
        for (int k = 1; k <= 5; k++)                                  // las corcheras entre carriles
        {
            float z = -5f + k * 10f / 6f;
            Box("corchera", 1.2f, -12.45f, -0.34f, z - 0.05f, 12.45f, -0.24f, z + 0.05f);
        }
        foreach (Vector3 at in new[] { P(-10f, 0f, 5f), P(10f, 0f, 5f) })
            Prop(g, "Escalerilla", "Escalerilla", at, -90f, false);
        foreach (Vector3 at in new[] { P(-10f, 0f, -5f), P(10f, 0f, -5f) })
            Prop(g, "Escalerilla", "Escalerilla", at, 90f, false);

        // no se puede caer al agua: una pared invisible en el borde (y el personaje no quiere)
        void Think(string name, Vector3 at, Vector3 size, params string[] lines)
        {
            var z = new GameObject(name).AddComponent<ThoughtZone>();
            z.transform.SetParent(g, false);
            z.transform.position = at;
            z.Setup(size, lines);
        }
        string[] waterLines = { "El agua está negra. No se ve el fondo.", "No pienso meterme ahí." };
        BInvisible(g, "BordeN", P(0f, 0.6f, 5.05f), new Vector3(25.2f, 1.2f, 0.1f));
        BInvisible(g, "BordeS", P(0f, 0.6f, -5.05f), new Vector3(25.2f, 1.2f, 0.1f));
        BInvisible(g, "BordeO", P(-12.55f, 0.6f, 0f), new Vector3(0.1f, 1.2f, 10.2f));
        BInvisible(g, "BordeE", P(12.55f, 0.6f, 0f), new Vector3(0.1f, 1.2f, 10.2f));
        Think("PensarAguaN", P(0f, 1f, 5.6f), new Vector3(26f, 3f, 1.2f), waterLines);
        Think("PensarAguaS", P(0f, 1f, -5.6f), new Vector3(26f, 3f, 1.2f), waterLines);
        Think("PensarAguaO", P(-13.1f, 1f, 0f), new Vector3(1.2f, 3f, 11f), waterLines);
        Think("PensarAguaE", P(13.1f, 1f, 0f), new Vector3(1.2f, 3f, 11f), waterLines);

        // ---- los bancos de largada (del lado hondo), con su numero atras
        GameObject[] blocks = new GameObject[6];
        for (int i = 0; i < 6; i++)
        {
            float z = -5f + (i + 0.5f) * 10f / 6f;
            blocks[i] = Prop(g, "Banco" + (i + 1), "BloqueLargada", P(13.1f, 0f, z), 0f, true);
            BSign(g, "NumeroBanco" + (i + 1), SignMat("Bloque_" + (i + 1)), P(13.36f, 0.25f, z), new Vector2(0.28f, 0.28f), Vector3.right);
        }

        // ---- la silla del profesor y la ducha de pies
        Prop(g, "SillaProfesor", "SillaBanero", P(0f, 0f, -6.6f), 90f, true);
        Box("metal", 1f, -1.3f, 0f, 9.9f, -1.18f, 2.45f, 10.1f);
        Box("metal", 1f, 1.18f, 0f, 9.9f, 1.3f, 2.45f, 10.1f);
        Box("metal", 1f, -1.3f, 2.33f, 9.9f, 1.3f, 2.45f, 10.1f);
        for (float x = -0.8f; x <= 0.81f; x += 0.4f)                  // las regaderas
            Box("metal", 1f, x - 0.04f, 2.25f, 9.96f, x + 0.04f, 2.33f, 10.04f);
        BSign(g, "CartelDucha", SignMat("Cartel_Ducha"), P(0f, 2.68f, 10.12f), new Vector2(0.9f, 0.3f), Vector3.forward, true);

        // ---- la pileta chica, vacia: fondo, paredes, escalones y el desague
        Box("piletaazulejo", 1f, -24f, -1.0f, -3f, -17f, -0.8f, 3f);
        Box("piletaazulejo", 1f, -24.2f, -1.0f, -3.2f, -24f, -0.2f, 3.2f);
        Box("piletaazulejo", 1f, -17f, -1.0f, -3.2f, -16.8f, -0.2f, -1.2f);
        Box("piletaazulejo", 1f, -17f, -1.0f, 1.2f, -16.8f, -0.2f, 3.2f);
        Box("piletaazulejo", 1f, -24f, -1.0f, -3.2f, -17f, -0.2f, -3f);
        Box("piletaazulejo", 1f, -24f, -1.0f, 3f, -17f, -0.2f, 3.2f);
        Box("piletaazulejo", 1f, -17.4f, -1.0f, -1.2f, -16.8f, -0.2f, 1.2f);   // tres escalones
        Box("piletaazulejo", 1f, -17.8f, -1.0f, -1.2f, -17.4f, -0.4f, 1.2f);
        Box("piletaazulejo", 1f, -18.2f, -1.0f, -1.2f, -17.8f, -0.6f, 1.2f);
        Material line = BMat("PiletaLineaPiso", "Pileta_Linea", Color.white);
        line.SetFloat("_PS1DepthOffset", -2f);
        foreach (float z in new[] { -1.5f, 1.5f })
            BSign(g, "LineaChica", line, P(-21f, -0.795f, z), new Vector2(5.2f, 0.25f), Vector3.up);
        Material grate = BMat("Rejilla", "Hormigon", new Color(0.13f, 0.13f, 0.14f));
        grate.SetFloat("_PS1DepthOffset", -2f);
        BSign(g, "Desague", grate, P(-20.5f, -0.795f, 0f), new Vector2(0.45f, 0.45f), Vector3.up);
        GameObject key = Prop(g, "LlavePorton", "Llave", P(-20.42f, -0.78f, 0.12f), 35f, false);
        if (key != null) key.transform.localScale = Vector3.one * 1.6f;
        Light glint = BLight(g, "BrilloLlave", P(-20.42f, -0.55f, 0.12f), new Color(1f, 0.9f, 0.65f), 0.4f, 1.4f);

        // ---- la escuela: tres pisos, ventanas, vestuarios cerrados, el reloj y la puerta
        Box("escuelapared", 3.3f, -30.2f, 0f, 14.2f, 20.2f, 10f, 24f);
        Box("escuelapared", 3.3f, -30.2f, 0f, 14f, -1.5f, 10f, 14.2f);
        Box("escuelapared", 3.3f, 1.5f, 0f, 14f, 20.2f, 10f, 14.2f);
        Box("escuelapared", 3.3f, -1.5f, 3.1f, 14f, 1.5f, 10f, 14.2f);
        Box("hormigon", 1f, -30.4f, 10f, 13.8f, 20.4f, 10.4f, 24.2f);   // la cornisa
        data.schoolDoor = BuildPortalDoor(g, "PuertaEscuela", P(0f, 0f, 14f), Vector3.back, "Escuela", Mat("escuelapared"), 3f, 3.1f, null, 3.3f);
        Material win = SignMat("Escuela_Ventana");
        for (float x = -27f; x <= 18.1f; x += 3f)
        {
            foreach (float y in new[] { 4.9f, 8.2f })
            {
                bool lit = x == -15f && y == 8.2f;                     // una sola ventana prendida, arriba
                BSign(g, "Ventana", lit ? BMat("VentanaPrendida", "Escuela_Ventana", new Color(1f, 0.85f, 0.6f), true, 0.6f, true) : win,
                    P(x, y, 13.97f), new Vector2(1.6f, 1.6f), Vector3.back);
            }
            if (Mathf.Abs(x) > 4f && Mathf.Abs(Mathf.Abs(x) - 8f) > 1.5f)
                BSign(g, "Ventana", win, P(x, 1.7f, 13.97f), new Vector2(1.6f, 1.6f), Vector3.back);
        }
        BSign(g, "CartelPileta", SignMat("Cartel_Pileta"), P(-3.2f, 1.9f, 13.97f), new Vector2(1.28f, 0.8f), Vector3.back);
        BSign(g, "RelojEscuela", SignMat("Reloj_444"), P(0f, 6.6f, 13.97f), new Vector2(1.1f, 1.1f), Vector3.back);
        Material locker = BMat("PuertaChapa3D", "Puerta_Chapa", Color.white, false, 1f, true);
        foreach (float x in new[] { -8f, 8f })
        {
            BSign(g, "PuertaVestuario", locker, P(x, 1.03f, 13.97f), new Vector2(1f, 2.05f), Vector3.back);
            BSign(g, "CartelVestuario", SignMat(x > 0 ? "Cartel_Varones" : "Cartel_Mujeres"), P(x, 2.45f, 13.97f), new Vector2(0.8f, 0.4f), Vector3.back);
            Think("PensarVestuario", P(x, 1f, 13.4f), new Vector3(1.6f, 3f, 1.2f), "Cerrado. Adentro gotea una canilla.");
        }

        // ---- el paredon y el porton del fondo (con candado)
        Box("hormigon", 2f, -30.2f, 0f, -20.2f, -1.5f, 2.6f, -20f);
        Box("hormigon", 2f, 1.5f, 0f, -20.2f, 20.2f, 2.6f, -20f);
        Box("hormigon", 2f, -30.2f, 0f, -20f, -30f, 2.6f, 14f);
        Box("hormigon", 2f, 20f, 0f, -20f, 20.2f, 2.6f, 14f);
        data.gate = BuildPortalDoor(g, "PortonEscuela", P(0f, 0f, -20f), Vector3.forward, "Escuela", Mat("hormigon"), 3f, 2.6f, "Cartel_Salida", 2f);
        GameObject padlock = null;
        Transform gateHinge = FindChildNamed(data.gate.transform, "Bisagra");
        if (gateHinge != null)
        {
            var lockDraft = new BDraft { tile = 1f };
            lockDraft.Box(new Vector3(0.82f, 0.84f, -0.11f), new Vector3(0.92f, 0.96f, -0.07f));
            lockDraft.Box(new Vector3(0.84f, 0.96f, -0.1f), new Vector3(0.9f, 1.03f, -0.08f));
            padlock = BCommit(gateHinge, "Candado", lockDraft, BMat("Candado", "Hormigon", new Color(0.72f, 0.56f, 0.2f)), false);
        }
        Think("PensarParedonS", P(-15f, 1f, -19.4f), new Vector3(29f, 3f, 1.2f), "Del otro lado hay árboles y nada más.");
        Think("PensarParedonO", P(-29.4f, 1f, -3f), new Vector3(1.2f, 3f, 34f), "Del otro lado hay árboles y nada más.");
        Think("PensarParedonE", P(19.4f, 1f, -3f), new Vector3(1.2f, 3f, 34f), "Es muy alto para saltarlo.");

        // ---- los reflectores: uno anda (como una linterna sobre el piso), el otro titila
        Light flood = Floodlight(g, P(17.5f, 0f, 11.5f), P(0f, 0f, 0f), false);
        Floodlight(g, P(-27.5f, 0f, -17.5f), P(-18f, 0f, -4f), true);

        // ---- afuera: arboles, montañas y el cielo cubierto
        var rnd = new System.Random(78);
        foreach (Vector2 at in new[]
        {
            new Vector2(-35f, -24f), new Vector2(-34f, -9f), new Vector2(-36f, 5f), new Vector2(-33.5f, 17f),
            new Vector2(26f, -24f), new Vector2(25f, -7f), new Vector2(27f, 7f), new Vector2(24.5f, 19f),
            new Vector2(-20f, -27f), new Vector2(-5f, -28f), new Vector2(9f, -26f), new Vector2(17f, -29f),
        })
        {
            GameObject tree = Prop(g, "Arbol", "Arbol", P(at.x, 0f, at.y), rnd.Next(0, 360), false);
            if (tree != null) tree.transform.localScale = Vector3.one * (0.9f + (float)rnd.NextDouble() * 0.45f);
        }
        Box("tierra", 4f, -70f, -0.2f, -70f, -30.2f, 0f, 70f);          // el suelo de afuera del paredon
        Box("tierra", 4f, 20.2f, -0.2f, -70f, 70f, 0f, 70f);
        Box("tierra", 4f, -30.2f, -0.2f, -70f, 20.2f, 0f, -20.2f);
        Box("tierra", 4f, -30.2f, -0.2f, 24f, 20.2f, 0f, 70f);
        Prop(g, "Montanas", "Montanas", P(0f, 0f, 0f), 0f, false);
        BuildCloudySky(g, P(0f, 0f, 0f));

        // ---- la luz del cielo cubierto (prendida solo en la zona, la maneja PoolZone)
        var sun = new GameObject("LuzNublada").AddComponent<Light>();
        sun.transform.SetParent(g, false);
        sun.transform.rotation = Quaternion.Euler(52f, 140f, 0f);
        sun.type = LightType.Directional;
        sun.color = new Color(0.72f, 0.76f, 0.84f);
        sun.intensity = 0.55f;
        sun.shadows = LightShadows.None;                               // las mallas del juego no hacen sombra

        // ---- la silueta en el banco 4 y las pisadas mojadas al vestuario de varones
        GameObject figure = Prop(g, "Silueta", "Silueta", P(13.1f, 0.66f, -5f + 3.5f * 10f / 6f), 0f, false);
        Transform steps = BGroup(g, "PisadasSilueta");
        Vector3[] path = { P(13.7f, 0f, 1.0f), P(14.6f, 0f, 5.5f), P(11f, 0f, 11f), P(8.1f, 0f, 13.55f) };
        int n = 0;
        for (int s = 0; s < path.Length - 1; s++)
        {
            Vector3 a = path[s], b = path[s + 1];
            Vector3 dir = (b - a).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y + 90f;    // el modelo mira a -X
            int count = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 0.62f));
            for (int i = 0; i < count; i++, n++)
            {
                Vector3 at = Vector3.Lerp(a, b, i / (float)count) + side * (n % 2 == 0 ? 0.1f : -0.1f) + Vector3.up * 0.002f;
                GameObject step = Prop(steps, "Pisada", "Pisada", at, yaw + (n % 2 == 0 ? 4f : -4f), false);
                FrontOf(step, -2f);
            }
        }

        // ---- sonidos
        AudioSource amb = BSound(g, "Ambiente", "Piscina_Ambiente", P(0f, 2f, 0f), 0.5f, 30f, 60f, false);
        if (amb != null) { amb.loop = true; amb.playOnAwake = false; }
        AudioSource whistle = BSound(g, "Silbato", "Piscina_Silbato", P(-26f, 4f, 12f), 0.7f, 15f, 90f, true);
        AudioSource splash = BSound(g, "Chapuzon", "Piscina_Chapuzon", P(5f, -0.3f, 0f), 0.9f, 6f, 70f, true);
        AudioSource bell = BSound(g, "Timbre", "Escuela_Timbre", P(0f, 7f, 14.5f), 0.8f, 25f, 100f, true);
        AudioSource keySnd = BSound(g, "Llavero", "Llave_Agarrar", P(-20.4f, -0.5f, 0.1f), 0.8f, 2f, 10f, true);
        foreach (AudioSource s in new[] { whistle, splash, bell, keySnd })
            if (s != null) { s.loop = false; s.playOnAwake = false; }

        var zone = new GameObject("PiletaEscuela").AddComponent<PoolZone>();
        zone.transform.SetParent(g, false);
        zone.transform.position = P(-5f, 4f, -3f);
        zone.Setup(new Vector3(52f, 14f, 36f), sun, data.schoolDoor, data.gate, padlock, key != null ? key.transform : null, glint,
            figure, steps.gameObject, flood, amb, whistle, splash, bell, keySnd);
        return data;
    }

    /// <summary>Un poste de reflector de 7 m con la lampara mirando a 'aim'. Devuelve la luz.</summary>
    private static Light Floodlight(Transform g, Vector3 foot, Vector3 aim, bool flicker)
    {
        var d = new BDraft { tile = 1f };
        d.Box(foot + new Vector3(-0.09f, 0f, -0.09f), foot + new Vector3(0.09f, 7f, 0.09f));
        Vector3 head = foot + Vector3.up * 7.1f;
        d.Box(head + new Vector3(-0.35f, -0.1f, -0.35f), head + new Vector3(0.35f, 0.25f, 0.35f));
        BCommit(g, "PosteReflector", d, Mat("metal"), true);
        var lamp = new BDraft { tile = 1f };
        lamp.Box(head + new Vector3(-0.3f, -0.16f, -0.3f), head + new Vector3(0.3f, -0.1f, 0.3f));
        BCommit(g, "Lampara", lamp, Mat("tubo"), false);
        var go = new GameObject("Reflector");
        go.transform.SetParent(g, false);
        go.transform.position = head + Vector3.down * 0.2f;
        go.transform.rotation = Quaternion.LookRotation(aim - go.transform.position);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = new Color(0.9f, 0.95f, 1f);
        l.intensity = flicker ? 7f : 14f;
        l.range = 34f;
        l.spotAngle = 74f;
        l.innerSpotAngle = 30f;
        l.shadows = LightShadows.None;
        if (flicker) go.AddComponent<TubeFlicker>();
        return l;
    }

    /// <summary>El cielo cubierto: una esfera grande vista desde adentro, que no recibe luz.</summary>
    private static void BuildCloudySky(Transform g, Vector3 center)
    {
        var sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sky.name = "CieloNublado";
        Object.DestroyImmediate(sky.GetComponent<Collider>());
        sky.transform.SetParent(g, false);
        sky.transform.position = center + Vector3.down * 8f;
        sky.transform.localScale = Vector3.one * 190f;
        Material m = BMat("CieloNublado", "Cielo_Nublado", Color.white, true, 1f);
        m.SetColor("_BaseColor", Color.black);
        m.SetColor("_Color", Color.black);
        m.SetColor("_EmissionColor", Color.white * 0.85f);
        m.SetTextureScale("_BaseMap", new Vector2(3f, 1f));
        m.SetFloat("_Cull", 1f);                                    // se ve desde adentro
        var r = sky.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }
}
