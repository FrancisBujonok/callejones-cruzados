using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

/// <summary>
/// Paso 79: el noraebang (KaraokeZone). Un karaoke coreano de subsuelo, a la madrugada, sin nadie:
///
/// - La recepcion: el mostrador con la caja, la lista de precios, la heladera de helados gratis y el
///   cartel de neon "노래방" sobre la entrada al pasillo.
/// - El pasillo (2 m x 18 m) con alfombra de los 90, tiras de neon violeta y seis salas, tres de cada
///   lado, con puertas de vidrio esmerilado. Cada sala tiene su luz de color, dos sillones, la mesa
///   con los microfonos, los parlantes y la pantalla.
/// - Sala 5 (fondo, derecha): la puerta entreabierta y la cancion. Sala 2: la que sigue despues.
///   Sala 4: sellada con cinta roja, con la estatica en la pantalla y la sombra que camina.
/// - Se entra por la puerta de la recepcion (z -6) y se sale por la de emergencia del fondo (z 18).
///
/// Inspiracion: Kairo (Kiyoshi Kurosawa) y los noraebang de los subsuelos de Seul.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 KaraokeOrigin = new Vector3(1250f, 0f, 300f);
    private const int KaraokeLevel = 13;

    private class KaraokeData
    {
        public PortalDoor entrance, exit;
    }

    private static KaraokeData BuildKaraoke(Transform world)
    {
        var data = new KaraokeData();
        Transform g = BGroup(world, "Karaoke");
        Vector3 P(float x, float y, float z) => KaraokeOrigin + new Vector3(x, y, z);
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, KaraokeLevel).Box(P(x0, y0, z0), P(x1, y1, z1));
        const float H = 2.6f;

        // ---- piso, techo y paredes de afuera
        Box("karaokealfombra", 2f, -4.75f, -0.15f, -6.2f, 4.75f, 0f, 18.2f);
        Box("karaoketecho", 2f, -4.75f, H, -6.2f, 4.75f, H + 0.15f, 18.2f);
        Box("karaokepared", 1.3f, -4.15f, 0f, -6.2f, -4f, H, 0f);              // costados de la recepcion
        Box("karaokepared", 1.3f, 4f, 0f, -6.2f, 4.15f, H, 0f);
        Box("karaokepared", 1.3f, -4f, 0f, -6.2f, -1.5f, H, -6f);              // atras de la recepcion
        Box("karaokepared", 1.3f, 1.5f, 0f, -6.2f, 4f, H, -6f);
        Box("karaokepared", 1.3f, -4.75f, 0f, -0.15f, -1f, H, 0f);             // la pared de las salas 1 y 2
        Box("karaokepared", 1.3f, 1f, 0f, -0.15f, 4.75f, H, 0f);
        Box("karaokepared", 1.3f, -1f, 2.2f, -0.15f, 1f, H, 0f);               // arriba de la entrada al pasillo
        Box("karaokepared", 1.3f, -4.75f, 0f, 0f, -4.6f, H, 18.2f);             // los fondos de las salas
        Box("karaokepared", 1.3f, 4.6f, 0f, 0f, 4.75f, H, 18.2f);
        Box("karaokepared", 1.3f, -4.75f, 0f, 18f, -1f, H, 18.2f);             // el final
        Box("karaokepared", 1.3f, 1f, 0f, 18f, 4.75f, H, 18.2f);

        data.entrance = BuildPortalDoor(g, "PuertaKaraoke", P(0f, 0f, -6f), Vector3.forward, "Karaoke", Mat("karaokepared"), 3f, H, null, 1.3f);
        data.exit = BuildPortalDoor(g, "PuertaKaraokeEmergencia", P(0f, 0f, 18f), Vector3.back, "Karaoke", Mat("karaokepared"), 2f, H, "Karaoke_Emergencia", 1.3f);
        BLight(g, "LuzEmergencia", P(0f, 2.35f, 17.6f), new Color(0.3f, 1f, 0.45f), 0.5f, 3f);

        // ---- la recepcion
        Box("mostrador", 1f, 1.6f, 0f, -3.4f, 3.8f, 1.05f, -2.6f);
        Box("mostrador", 1f, 1.55f, 1.05f, -3.45f, 3.85f, 1.1f, -2.55f);
        Prop(g, "Caja", "Registradora", P(2.9f, 1.1f, -2.95f), 90f, false);
        BSign(g, "Precios", SignMat("Karaoke_Precios"), P(3.98f, 1.7f, -3.0f), new Vector2(0.72f, 0.96f), Vector3.left);
        Prop(g, "Helados", "FreezerHelados", P(-3.55f, 0f, -3.2f), 180f, true);
        BSign(g, "CartelHelado", SignMat("Karaoke_Helado"), P(-3.98f, 1.45f, -3.2f), new Vector2(0.6f, 0.2f), Vector3.right);
        BLight(g, "LuzHelados", P(-3.4f, 1.1f, -3.2f), new Color(0.7f, 0.85f, 1f), 0.6f, 2.2f);
        BSign(g, "Neon", SignMat("Karaoke_Neon", true), P(0f, 2.4f, -0.17f), new Vector2(1.37f, 0.4f), Vector3.back);
        BLight(g, "LuzNeon", P(0f, 2.2f, -0.8f), new Color(1f, 0.4f, 0.9f), 2f, 5f);
        TubeFixture(g, P(0f, H, -3.5f), true);
        BTube(g, "TuboRecepcion", P(0f, H - 0.3f, -3.5f), 2.4f, 7f, true);

        // ---- el pasillo: tiras de neon arriba y luces violetas
        Material neon = BMat("NeonVioleta", null, new Color(0.75f, 0.3f, 1f), true, 2.2f);
        var strip = new BDraft { tile = 1f };
        strip.Box(P(-0.98f, 2.48f, 0.2f), P(-0.92f, 2.53f, 17.8f));
        strip.Box(P(0.92f, 2.48f, 0.2f), P(0.98f, 2.53f, 17.8f));
        BCommit(g, "TirasNeon", strip, neon, false);
        foreach (float z in new[] { 2f, 7f, 12f, 16.5f })
            BLight(g, "LuzPasillo", P(0f, 2.3f, z), new Color(0.65f, 0.3f, 0.95f), 2.2f, 6f);

        // ---- las seis salas: derecha 1, 3, 5; izquierda 2, 4, 6
        Material glass = FrostedGlassMat();
        Renderer[] screens = new Renderer[7];
        Color[] roomLight = { Color.black, new Color(1f, 0.3f, 0.6f), new Color(0.3f, 0.6f, 1f), new Color(0.9f, 0.5f, 1f),
                              new Color(1f, 0.15f, 0.1f), new Color(0.3f, 1f, 0.8f), new Color(1f, 0.75f, 0.3f) };
        GameObject song5Door = null;
        for (int room = 1; room <= 6; room++)
        {
            float side = room % 2 == 1 ? 1f : -1f;                  // derecha (+x) o izquierda (-x)
            int slot = (room - 1) / 2;
            float z0 = slot * 6f, z1 = z0 + 6f, zm = z0 + 3f;
            float doorZ = z0 + 1f;
            float fx = side * 1.075f;                              // el medio de la pared del frente

            // pared del frente con el hueco de la puerta, y la pared entre salas
            BoxX("karaokepared", side, 1f, 1.15f, 0f, z0, H, doorZ - 0.45f);
            BoxX("karaokepared", side, 1f, 1.15f, 0f, doorZ + 0.45f, H, z1);
            BoxX("karaokepared", side, 1f, 1.15f, 2.1f, doorZ - 0.45f, H, doorZ + 0.45f);
            if (slot < 2) BoxX("karaokepared", side, 1.15f, 4.6f, 0f, z1 - 0.075f, H, z1 + 0.075f);

            // la puerta de vidrio esmerilado (la de la 5, entreabierta hacia adentro)
            Transform hinge = BGroup(g, "PuertaSala" + room);
            hinge.position = P(fx, 0f, doorZ - 0.45f);
            bool ajar = room == 5;
            hinge.rotation = Quaternion.Euler(0f, ajar ? side * 72f : 0f, 0f);
            var frame = new BDraft { tile = 1f };
            frame.Box(new Vector3(-0.025f, 0f, 0f), new Vector3(0.025f, 2.08f, 0.05f));
            frame.Box(new Vector3(-0.025f, 0f, 0.85f), new Vector3(0.025f, 2.08f, 0.9f));
            frame.Box(new Vector3(-0.025f, 0f, 0.05f), new Vector3(0.025f, 0.08f, 0.85f));
            frame.Box(new Vector3(-0.025f, 2.0f, 0.05f), new Vector3(0.025f, 2.08f, 0.85f));
            frame.Box(new Vector3(-0.05f * side - 0.012f, 1.0f, 0.74f), new Vector3(-0.05f * side + 0.012f, 1.25f, 0.78f));   // la manija
            GameObject leaf = BCommit(hinge, "Marco", frame, Mat("metal"), true);
            var pane = new BDraft { tile = 1f };
            pane.Box(new Vector3(-0.008f, 0.08f, 0.05f), new Vector3(0.008f, 2.0f, 0.85f));
            GameObject paneGo = BCommit(hinge, "Vidrio", pane, glass, false);
            if (!ajar)
            {
                var shut = new GameObject("PuertaCerrada").AddComponent<BoxCollider>();
                shut.transform.SetParent(hinge, false);
                shut.center = new Vector3(0f, 1.05f, 0.45f);
                shut.size = new Vector3(0.06f, 2.1f, 0.9f);
            }
            else song5Door = leaf;
            BSign(g, "NumeroSala" + room, SignMat("Sala_" + room), P(side * 0.985f, 1.75f, doorZ + 0.8f), new Vector2(0.36f, 0.24f), Vector3.left * side);

            // adentro: pantalla en el fondo, dos sillones, la mesa, los parlantes y la luz de color
            float back = side * 4.6f;
            var bezel = new BDraft { tile = 1f };
            bezel.Box(P(back - side * 0.06f, 0.95f, zm - 0.88f), P(back, 1.95f, zm + 0.88f));
            BCommit(g, "MarcoPantalla", bezel, BMat("PlasticoNegro", null, new Color(0.04f, 0.04f, 0.05f)), false);
            Material screenMat = room == 4 ? SignMat("Pantalla_Estatica", true) : SignMat("Pantalla_Espera", true);
            screens[room] = BSign(g, "Pantalla" + room, screenMat, P(back - side * 0.065f, 1.45f, zm), new Vector2(1.6f, 0.9f), Vector3.left * side);
            Prop(g, "Sillon", "SofaKaraoke", P(side * 1.47f, 0f, z0 + 3.1f), side > 0 ? 180f : 0f, true);
            Prop(g, "Sillon", "SofaKaraoke", P(side * 2.95f, 0f, z1 - 0.4f), -90f, true);
            Prop(g, "Mesa", "MesaKaraoke", P(side * 2.75f, 0f, z0 + 3.1f), side > 0 ? 180f : 0f, true);
            foreach (float pz in new[] { z0 + 0.9f, z1 - 1.3f })
                Prop(g, "Parlante", "Parlante", P(side * 4.35f, 1.85f, pz), side > 0 ? 0f : 180f, false);
            float intensity = room == 4 ? 0.9f : 3.2f;
            BLight(g, "LuzSala" + room, P(side * 2.9f, 2.3f, zm), roomLight[room], intensity, 6f);
            BLight(g, "LuzPantalla" + room, P(back - side * 0.8f, 1.45f, zm), room == 4 ? new Color(0.7f, 0.7f, 0.75f) : new Color(0.4f, 0.55f, 1f), 1.4f, 3f);
        }
        Prop(g, "Pandereta", "Pandereta", P(-2.6f, 0.47f, 14.9f), 20f, false);         // la de la sala 6, sobre la mesa

        // ---- la sala 4: cinta roja en el marco y en cruz sobre el vidrio
        Material tape = BMat("CintaRoja", null, new Color(0.75f, 0.06f, 0.05f), true, 0.35f);
        tape.SetFloat("_PS1DepthOffset", -2f);                       // pegada a la pared: que no titile
        var tapeD = new BDraft { tile = 1f };
        float tx = -1.0f + 0.012f;                                   // apenas delante de la pared del pasillo
        tapeD.Box(P(tx - 0.004f, 0.02f, 6.5f), P(tx, 2.16f, 6.58f));
        tapeD.Box(P(tx - 0.004f, 0.02f, 7.42f), P(tx, 2.16f, 7.5f));
        tapeD.Box(P(tx - 0.004f, 2.1f, 6.5f), P(tx, 2.16f, 7.5f));
        Vector3 c4 = P(tx - 0.03f, 1.05f, 7f);
        float diag = Mathf.Atan2(1.9f, 0.8f);                        // la cruz va de esquina a esquina del vidrio
        float cd = Mathf.Cos(diag), sd = Mathf.Sin(diag);
        tapeD.Sign(c4, new Vector2(2.05f, 0.07f), Vector3.right, new Vector3(0f, cd, -sd));
        tapeD.Sign(c4 + Vector3.right * 0.003f, new Vector2(2.05f, 0.07f), Vector3.right, new Vector3(0f, cd, sd));
        BCommit(g, "CintaSala4", tapeD, tape, false);
        GameObject figure = Prop(g, "SombraSala4", "Silueta", P(-3.9f, 0f, 9f), 90f, false);
        BLight(g, "LuzDetrasSala4", P(-3.4f, 1.5f, 7.4f), new Color(0.75f, 0.8f, 0.9f), 6f, 3.2f);   // recorta la sombra contra el vidrio

        // ---- pensamientos (al empujar contra algo)
        void Think(string name, Vector3 at, Vector3 size, params string[] lines)
        {
            var z = new GameObject(name).AddComponent<ThoughtZone>();
            z.transform.SetParent(g, false);
            z.transform.position = at;
            z.Setup(size, lines);
        }
        Think("PensarSala4", P(-0.6f, 1f, 7f), new Vector3(0.9f, 3f, 1.2f),
            "Cinta roja en todo el marco. Como si adentro hubiera algo que no tiene que salir.", "No. Esa no.");
        foreach (float z in new[] { 1f, 7f })
            Think("PensarSala", P(0.6f, 1f, z), new Vector3(0.9f, 3f, 1.2f), "Está cerrada. Adentro la pantalla pide un número.");
        Think("PensarSala6", P(-0.6f, 1f, 13f), new Vector3(0.9f, 3f, 1.2f), "Cerrada. La pandereta está sobre la mesa.");
        Think("PensarSala2", P(-0.6f, 1f, 1f), new Vector3(0.9f, 3f, 1.2f), "Cerrada. No hay nadie.");
        Think("PensarHelados", P(-3.1f, 1f, -3.2f), new Vector3(1.4f, 3f, 1.6f), "Helado gratis, dice. Adentro hay solo escarcha.");
        Think("PensarMostrador", P(2.7f, 1f, -2.2f), new Vector3(2.6f, 3f, 0.9f), "No hay nadie atrás del mostrador. La caja está abierta y vacía.");

        // ---- sonidos
        AudioSource amb = BSound(g, "Ambiente", "Karaoke_Ambiente", P(0f, 1.5f, 6f), 0.5f, 20f, 40f, false);
        if (amb != null) { amb.loop = true; amb.playOnAwake = false; }
        AudioSource song = SongSource(g, "Cancion5", P(3.3f, 1.4f, 15f));
        AudioSource song2 = SongSource(g, "Cancion2", P(-3.3f, 1.4f, 3f));
        if (song2 != null) song2.GetComponent<AudioLowPassFilter>().cutoffFrequency = 1100f;   // la puerta de la 2 esta cerrada
        AudioSource fanfare = BSound(g, "Fanfarria", "Karaoke_Fanfarria", P(4.2f, 1.6f, 15f), 0.9f, 3f, 25f, true);
        AudioSource knock = BSound(g, "Golpes", "Karaoke_Golpe", P(-1.2f, 1.4f, 7f), 1f, 1f, 12f, true);
        AudioSource tamb = BSound(g, "Pandereta", "Karaoke_Pandereta", P(-2.6f, 0.6f, 14.9f), 0.8f, 1.5f, 12f, true);
        foreach (AudioSource s in new[] { fanfare, knock, tamb })
            if (s != null) { s.loop = false; s.playOnAwake = false; }

        var lyrics = new Material[24];
        for (int line = 0; line < 8; line++)
            for (int stage = 0; stage < 3; stage++)
                lyrics[line * 3 + stage] = SignMat("Letra_" + (line + 1) + "_" + stage, true);

        var zone = new GameObject("Noraebang").AddComponent<KaraokeZone>();
        zone.transform.SetParent(g, false);
        zone.transform.position = P(0f, 1.3f, 6f);
        zone.Setup(new Vector3(10f, 4f, 25f), amb, new Bounds(P(2.9f, 1.3f, 15f), new Vector3(3.3f, 3f, 5.8f)), song, screens[5], lyrics,
            SignMat("Pantalla_Puntaje", true), fanfare, song2, screens[2]);
        zone.SetupRooms(figure != null ? figure.transform : null, P(-3.9f, 0f, 0f).x, new Vector2(P(0, 0, 6.6f).z, P(0, 0, 10.9f).z),
            P(-1f, 0f, 7f), knock, P(-1f, 0f, 13f), tamb);
        return data;

        // una caja de un lado del pasillo: x de 'a' a 'b' (positivos), espejada si side es -1
        void BoxX(string mat, float sideSign, float a, float b, float y0, float z0, float y1, float z1)
        {
            float xa = sideSign * a, xb = sideSign * b;
            Box(mat, 1.3f, Mathf.Min(xa, xb), y0, z0, Mathf.Max(xa, xb), y1, z1);
        }
    }

    /// <summary>La cancion de una sala: 3D, en loop, con un filtro de graves (para oirla ahogada).</summary>
    private static AudioSource SongSource(Transform g, string name, Vector3 at)
    {
        AudioSource s = BSound(g, name, "Karaoke_Cancion", at, 0.8f, 2f, 26f, true);
        if (s == null) return null;
        s.loop = true; s.playOnAwake = false;
        var lp = s.gameObject.AddComponent<AudioLowPassFilter>();
        lp.cutoffFrequency = 900f;
        return s;
    }

    /// <summary>
    /// El vidrio esmerilado de las puertas: oscuro y poco opaco. Si es claro, la luz del pasillo lo
    /// ilumina tanto que tapa lo de atras (la sombra de la sala 4 no se veia).
    /// </summary>
    private static Material FrostedGlassMat()
    {
        Material m = BMat("VidrioEsmerilado", "Vidrio_Esmerilado", new Color(0.32f, 0.32f, 0.4f, 0.3f), true, 0.03f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }
}
