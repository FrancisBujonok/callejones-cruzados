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
/// Paso 84: texturas a 512 y la decoracion inquietante (BuildKaraokeDecor, abajo).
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
        Box("karaokealfombra", 2.4f, -4.75f, -0.15f, -6.2f, 4.75f, 0f, 18.2f);
        Box("karaoketecho", 2.4f, -4.75f, H, -6.2f, 4.75f, H + 0.15f, 18.2f);
        Box("karaokepared", 2.6f, -4.15f, 0f, -6.2f, -4f, H, 0f);              // costados de la recepcion
        Box("karaokepared", 2.6f, 4f, 0f, -6.2f, 4.15f, H, 0f);
        Box("karaokepared", 2.6f, -4f, 0f, -6.2f, -1.5f, H, -6f);              // atras de la recepcion
        Box("karaokepared", 2.6f, 1.5f, 0f, -6.2f, 4f, H, -6f);
        Box("karaokepared", 2.6f, -4.75f, 0f, -0.15f, -1f, H, 0f);             // la pared de las salas 1 y 2
        Box("karaokepared", 2.6f, 1f, 0f, -0.15f, 4.75f, H, 0f);
        Box("karaokepared", 2.6f, -1f, 2.2f, -0.15f, 1f, H, 0f);               // arriba de la entrada al pasillo
        Box("karaokepared", 2.6f, -4.75f, 0f, 0f, -4.6f, H, 18.2f);             // los fondos de las salas
        Box("karaokepared", 2.6f, 4.6f, 0f, 0f, 4.75f, H, 18.2f);
        Box("karaokepared", 2.6f, -4.75f, 0f, 18f, -1f, H, 18.2f);             // el final
        Box("karaokepared", 2.6f, 1f, 0f, 18f, 4.75f, H, 18.2f);

        data.entrance = BuildPortalDoor(g, "PuertaKaraoke", P(0f, 0f, -6f), Vector3.forward, "Karaoke", Mat("karaokepared"), 3f, H, null, 2.6f);
        data.exit = BuildPortalDoor(g, "PuertaKaraokeEmergencia", P(0f, 0f, 18f), Vector3.back, "Karaoke", Mat("karaokepared"), 2f, H, "Karaoke_Emergencia", 2.6f);
        BLight(g, "LuzEmergencia", P(0f, 2.35f, 17.6f), new Color(0.3f, 1f, 0.45f), 0.5f, 3f);

        // ---- la recepcion
        Box("mostradorkaraoke", 1f, 1.6f, 0f, -3.4f, 3.8f, 1.05f, -2.6f);
        Box("mostradorkaraoke", 1f, 1.55f, 1.05f, -3.45f, 3.85f, 1.1f, -2.55f);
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
                              new Color(1f, 0.15f, 0.1f), new Color(0.62f, 0.95f, 0.85f), new Color(1f, 0.75f, 0.3f) };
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
            "Cinta roja en todo el marco. Como si adentro hubiera algo que no tiene que salir.",
            "Alguien le deja comida. El arroz todavía está caliente.", "No. Esa no.");
        foreach (float z in new[] { 1f, 7f })
            Think("PensarSala", P(0.6f, 1f, z), new Vector3(0.9f, 3f, 1.2f), "Está cerrada. Adentro la pantalla pide un número.",
                "Hay un conejo de peluche sentado frente a la puerta.");
        Think("PensarSala6", P(-0.6f, 1f, 13f), new Vector3(0.9f, 3f, 1.2f), "Cerrada. La pandereta está sobre la mesa.", "Adentro no hay nadie. Un conejo de peluche.");
        Think("PensarSala2", P(-0.6f, 1f, 1f), new Vector3(0.9f, 3f, 1.2f), "Cerrada. No hay nadie.");
        Think("PensarHelados", P(-3.1f, 1f, -3.2f), new Vector3(1.4f, 3f, 1.6f), "Helado gratis, dice. Adentro hay solo escarcha.");
        Think("PensarMostrador", P(2.7f, 1f, -2.2f), new Vector3(2.6f, 3f, 0.9f), "No hay nadie atrás del mostrador. La caja está abierta y vacía.",
            "El libro de canciones. Desde la cuarta línea es siempre la misma.");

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
        BuildKaraokeDecor(g, zone);
        return data;

        // una caja de un lado del pasillo: x de 'a' a 'b' (positivos), espejada si side es -1
        void BoxX(string mat, float sideSign, float a, float b, float y0, float z0, float y1, float z1)
        {
            float xa = sideSign * a, xb = sideSign * b;
            Box(mat, 2.6f, Mathf.Min(xa, xb), y0, z0, Mathf.Max(xa, xb), y1, z1);
        }
    }

    // ------------------------------------------------------------------ Paso 84: la decoracion inquietante

    /// <summary>
    /// Lo que hace que el lugar parezca usado... y mal. Nada ataca ni salta: son cosas que no cierran.
    /// - Recepcion: la maquina de garra llena de conejos iguales, siete paraguas mojados, las fotitos en las
    ///   que alguien se acerca, la planilla en la que de la sala 5 salio uno de mas, un abril de 44 dias.
    /// - Pasillo: seis posters de la misma cantante; al caminar, se da vuelta (un zootropo). Las normas.
    /// - Sala 4: talismanes, manos del lado de adentro del vidrio y una ofrenda en la puerta.
    /// - Sala 5: un cumpleaños sin nadie, con las velas prendidas.
    /// Inspiracion: Perfect Blue (Satoshi Kon), las fotos de Shutter (Tailandia, 2004), el manuscrito de El
    /// resplandor (el libro de canciones) y las historias de "normas" de los foros coreanos (나폴리탄 괴담).
    /// </summary>
    private static void BuildKaraokeDecor(Transform world, KaraokeZone zone)
    {
        Transform g = BGroup(world, "Decoracion");
        const float H = 2.6f;
        Vector3 P(float x, float y, float z) => KaraokeOrigin + new Vector3(x, y, z);
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, KaraokeLevel).Box(P(x0, y0, z0), P(x1, y1, z1));
        void Think(string name, Vector3 at, Vector3 size, params string[] lines)
        {
            var z = new GameObject(name).AddComponent<ThoughtZone>();
            z.transform.SetParent(g, false);
            z.transform.position = at;
            z.Setup(size, lines);
        }
        var rabbits = new System.Collections.Generic.List<Transform>();
        Transform Rabbit(Vector3 at, float yaw, float scale)
        {
            GameObject r = Prop(g, "Conejo", "ConejoPeluche", at, yaw, false);
            if (r == null) return null;
            r.transform.localScale = Vector3.one * scale;
            rabbits.Add(r.transform);
            return r.transform;
        }
        // un cartel que recibe un poco de luz propia, para que se lea en el pasillo violeta
        Material Soft(string tex, float emit) => BMat("Suave_" + tex, tex, Color.white, true, emit, true);

        // ---- la maquina de garra, contra la pared izquierda: ocho conejos iguales
        Vector3 claw = P(-3.5f, 0f, -1.35f);
        Prop(g, "MaquinaGarra", "MaquinaGarra", claw, 180f, true);
        Material pane = GlassMat("VidrioGarra", new Color(0.75f, 0.8f, 0.9f));
        var glass = new BDraft { tile = 1f };
        glass.Box(claw + new Vector3(0.425f, 0.8f, -0.41f), claw + new Vector3(0.43f, 1.74f, 0.41f));
        glass.Box(claw + new Vector3(-0.42f, 0.8f, -0.43f), claw + new Vector3(0.41f, 1.74f, -0.425f));
        glass.Box(claw + new Vector3(-0.42f, 0.8f, 0.425f), claw + new Vector3(0.41f, 1.74f, 0.43f));
        BCommit(g, "VidrioGarra", glass, pane, false);
        BSign(g, "CartelGarra", SignMat("Cartel_Garra", true), claw + new Vector3(0.465f, 1.875f, 0f), new Vector2(0.72f, 0.225f), Vector3.right);
        BLight(g, "LuzGarra", claw + new Vector3(0.1f, 1.6f, 0f), new Color(1f, 0.82f, 0.92f), 0.6f, 1.8f);
        BLight(g, "LuzGarraAfuera", claw + new Vector3(0.95f, 1.6f, 0f), new Color(1f, 0.6f, 0.8f), 1.2f, 3.4f);
        for (int i = 0; i < 9; i++)
            if (i != 4) Rabbit(claw + new Vector3(-0.22f + (i / 3) * 0.24f, 0.8f, -0.27f + (i % 3) * 0.27f), 180f, 0.72f);
        Think("PensarGarra", claw + new Vector3(0.8f, 1f, 0f), new Vector3(1.2f, 3f, 1.4f), "Son todos el mismo conejo.", "Me están mirando. Son peluches, pero me están mirando.");

        // ---- las fotitos y la planilla, a los dos lados de la entrada al pasillo
        BSign(g, "Fotos", Soft("Fotos_Tablero", 0.12f), P(-2.05f, 1.62f, -0.17f), new Vector2(1.5f, 1.125f), Vector3.back);
        BSign(g, "Planilla", Soft("Planilla_Salas", 0.12f), P(2.2f, 1.62f, -0.17f), new Vector2(1.4f, 1.05f), Vector3.back);
        BLight(g, "LuzFotos", P(-2.05f, 2.25f, -0.9f), new Color(1f, 0.86f, 0.66f), 1.3f, 2.4f);
        BLight(g, "LuzPlanilla", P(2.2f, 2.25f, -0.9f), new Color(1f, 0.86f, 0.66f), 1.3f, 2.4f);
        Think("PensarFotos", P(-2.4f, 1f, -0.7f), new Vector3(1.6f, 3f, 1.1f), "Siempre los mismos cuatro amigos. Y atrás, cada vez más cerca...", "En la última tira no queda ninguno de ellos.");
        Think("PensarPlanilla", P(2.4f, 1f, -0.7f), new Vector3(2.6f, 3f, 1.1f), "En la sala 5 entraron cuatro. Salieron cinco.");

        // ---- los paraguas mojados y el banco con el conejo
        Prop(g, "Paraguero", "Paraguero", P(-1.55f, 0f, -0.42f), 90f, true);
        BSign(g, "CharcoParaguas", DecalMat("CharcoPiso", "Charco_Piso"), P(-1.6f, 0.006f, -0.72f), new Vector2(1.1f, 0.7f), Vector3.up);
        Think("PensarParaguas", P(-1.4f, 1f, -0.8f), new Vector3(0.9f, 3f, 1.2f), "Siete paraguas mojados. Afuera no llueve.");
        Prop(g, "Banco", "SillasFila", P(-2.85f, 0f, -5.6f), 90f, true);
        Transform bench = Rabbit(P(-2.58f, 0.46f, -5.56f), 90f, 1f);

        // ---- atras del mostrador: el estante de los microfonos (falta el 4) y el almanaque
        Box("mostradorkaraoke", 1f, 1.7f, 0f, -5.98f, 3.75f, 0.9f, -5.5f);
        Box("mostradorkaraoke", 1f, 2.0f, 1.2f, -5.98f, 3.5f, 1.24f, -5.7f);
        Prop(g, "Microfonos", "RackMicrofonos", P(2.75f, 1.24f, -5.86f), 90f, false);
        BSign(g, "Almanaque", Soft("Calendario_44", 0.1f), P(3.98f, 1.65f, -4.7f), new Vector2(0.54f, 0.72f), Vector3.left);
        BLight(g, "LuzEstante", P(2.9f, 2.1f, -5.0f), new Color(1f, 0.8f, 0.6f), 1.1f, 2.6f);
        // el libro abierto, para leer desde el lado del cliente, y la tira de neon del mostrador
        Box("negro", 1f, 1.72f, 1.1f, -2.98f, 2.32f, 1.118f, -2.62f);
        Material book = Soft("Libro_Canciones", 0.1f);
        book.SetFloat("_PS1DepthOffset", -2f);
        var page = new BDraft { tile = 1f };
        page.Sign(P(2.02f, 1.125f, -2.8f), new Vector2(0.56f, 0.39f), Vector3.up, Vector3.back);
        BCommit(g, "LibroCanciones", page, book, false);
        var led = new BDraft { tile = 1f };
        led.Box(P(1.6f, 1.0f, -2.6f), P(3.8f, 1.03f, -2.57f));
        led.Box(P(1.57f, 1.0f, -3.4f), P(1.6f, 1.03f, -2.57f));
        BCommit(g, "NeonMostrador", led, BMat("NeonVioleta", null, new Color(0.75f, 0.3f, 1f), true, 2.2f), false);
        BLight(g, "LuzMostrador", P(2.3f, 1.5f, -2.1f), new Color(0.85f, 0.5f, 1f), 1.3f, 2.6f);

        // ---- el pasillo: los posters de la cantante, antes de la sala 5. En el ultimo ya te mira
        var posters = new System.Collections.Generic.List<Renderer>();
        float[] posterZ = { 2.75f, 4.05f, 5.35f, 8.75f, 10.05f, 11.35f };
        for (int i = 0; i < posterZ.Length; i++)
            posters.Add(BSign(g, "Poster" + (i + 1), Soft("Poster_" + (i + 1), 0.45f), P(0.985f, 1.52f, posterZ[i]), new Vector2(0.66f, 0.99f), Vector3.left));
        BSign(g, "Normas", Soft("Normas_Local", 0.4f), P(-0.985f, 1.5f, 3.6f), new Vector2(0.86f, 1.05f), Vector3.right);
        // una placa del techo que falta, con los cables colgando
        BSign(g, "HuecoTecho", Mat("negro"), P(-0.4f, H - 0.012f, 9.7f), new Vector2(0.62f, 0.62f), Vector3.down);
        Box("negro", 1f, -0.55f, 1.95f, 9.6f, -0.535f, H, 9.615f);
        Box("negro", 1f, -0.3f, 2.2f, 9.82f, -0.285f, H, 9.835f);
        Material confetti = DecalMat("ConfetiPiso", "Confeti_Piso");
        foreach (Vector3 c in new[] { new Vector3(2.0f, 13.5f, 1.5f), new Vector3(3.6f, 16.4f, 1.3f), new Vector3(0.25f, 13.2f, 1.2f), new Vector3(-0.2f, 15.7f, 1.1f) })
            BSign(g, "Confeti", confetti, P(c.x, 0.006f, c.y), new Vector2(c.z, c.z), Vector3.up);
        Prop(g, "GloboPasillo", "Globo", P(-0.5f, 1.66f, 14.4f), 0f, false);

        // ---- los conejos de las salas cerradas, sentados frente al vidrio
        foreach (Vector3 at in new[] { P(1.9f, 0f, 1.05f), P(1.9f, 0f, 7.05f), P(-1.9f, 0f, 13.05f) })
        {
            Rabbit(at, at.x > KaraokeOrigin.x ? 0f : 180f, 1.15f);
            BLight(g, "LuzConejo", at + Vector3.up * 1.0f, new Color(1f, 0.85f, 0.8f), 0.9f, 1.5f);
        }

        // ---- la sala 4: talismanes, manos en el vidrio (de adentro) y la ofrenda
        Material talisman = DecalMat("TalismanRojo", "Talisman_Rojo");
        var paper = new BDraft { tile = 1f };
        foreach (Vector4 c in new[]                                   // z, y, inclinacion (grados), alto
        {
            new Vector4(6.33f, 1.72f, 7f, 0.36f), new Vector4(6.27f, 1.22f, -5f, 0.34f), new Vector4(7.68f, 1.36f, 4f, 0.36f),
            new Vector4(7.74f, 0.9f, -9f, 0.32f), new Vector4(6.72f, 2.36f, 12f, 0.3f), new Vector4(7.2f, 2.38f, -6f, 0.32f),
        })
        {
            float a = c.z * Mathf.Deg2Rad;
            paper.Sign(P(-0.978f, c.y, c.x), new Vector2(c.w * 0.4f, c.w), Vector3.right, new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a)));
        }
        paper.Sign(P(-1.0f, 1.5f, 7.0f), new Vector2(0.15f, 0.375f), Vector3.right, new Vector3(0f, 0.995f, 0.1f));
        BCommit(g, "Talismanes", paper, talisman, false);
        Material hands = DecalMat("ManosVidrio", "Manos_Vidrio");
        hands.EnableKeyword("_EMISSION");
        hands.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        hands.SetTexture("_EmissionMap", hands.GetTexture("_BaseMap"));
        hands.SetColor("_EmissionColor", Color.white * 0.18f);
        BSign(g, "ManosSala4", hands, P(-1.06f, 1.04f, 7f), new Vector2(0.8f, 1.92f), Vector3.right);
        Vector3 offer = P(-0.8f, 0f, 7.0f);
        Prop(g, "Ofrenda", "Ofrenda", offer, 180f, false);
        MakePuff(g, "HumoSahumerio", offer + new Vector3(0f, 0.27f, 0f), new Color(0.75f, 0.75f, 0.8f, 0.16f), 2.5f, 0.05f, 2.6f, 0.2f);
        BLight(g, "LuzOfrenda", offer + new Vector3(0.15f, 0.35f, 0f), new Color(1f, 0.55f, 0.3f), 0.7f, 1.3f);

        // ---- la sala 5: el cumpleaños. Cinco gorritos, la torta sin cortar y las velas prendidas
        BSign(g, "CartelCumple", Soft("Cartel_Cumple", 0.2f), P(4.585f, 2.22f, 15f), new Vector2(2.4f, 0.35f), Vector3.left);
        Vector3 cake = P(2.75f, 0.44f, 14.62f);
        Prop(g, "Torta", "Torta", cake, 0f, false);
        Transform flames = BGroup(g, "Velas");
        var fire = new BDraft { tile = 1f };
        foreach (float dx in new[] { -0.03f, 0.03f })
            foreach (float dz in new[] { -0.03f, 0.03f })
                fire.Box(cake + new Vector3(dx - 0.006f, 0.17f, dz - 0.006f), cake + new Vector3(dx + 0.006f, 0.2f, dz + 0.006f));
        BCommit(flames, "Llamas", fire, BMat("LlamaVela", null, new Color(1f, 0.72f, 0.3f), true, 2.6f), false);
        Light candle = BLight(flames, "LuzVelas", cake + Vector3.up * 0.4f, new Color(1f, 0.62f, 0.28f), 1.1f, 2.4f);
        foreach (Vector2 at in new[] { new Vector2(1.56f, 14.2f), new Vector2(1.56f, 15.1f), new Vector2(1.56f, 16.0f) })
            Prop(g, "Gorrito", "Gorrito", P(at.x, 0.42f, at.y), at.y * 40f, false);
        foreach (Vector2 at in new[] { new Vector2(2.4f, 17.5f), new Vector2(3.5f, 17.5f) })
            Prop(g, "Gorrito", "Gorrito", P(at.x, 0.42f, at.y), at.x * 60f, false);
        foreach (Vector3 at in new[] { P(1.7f, 1.66f, 16.9f), P(2.2f, 1.63f, 17.4f), P(4.1f, 1.66f, 17.2f), P(4.2f, 1.62f, 12.9f), P(3.5f, 1.67f, 16.7f) })
            Prop(g, "Globo", "Globo", at, at.x * 50f, false);
        Think("PensarTorta", P(2.75f, 1f, 14.7f), new Vector3(2.2f, 3f, 2.6f), "Una torta sin cortar y cinco gorritos. Nadie se los puso.");

        // ---- sonidos y la conexion con KaraokeZone
        AudioSource music = BSound(g, "CajitaDeMusica", "Garra_Musica", claw + Vector3.up * 1.2f, 0.4f, 1.2f, 9f, true);
        if (music != null) { music.loop = true; music.playOnAwake = false; }
        AudioSource blow = BSound(g, "Soplido", "Karaoke_Soplido", cake + Vector3.up * 0.4f, 0.8f, 1.5f, 10f, true);
        if (blow != null) { blow.loop = false; blow.playOnAwake = false; }
        zone.SetupDecor(rabbits.ToArray(), bench, P(-0.45f, 0f, 1.0f), 0f, posters.ToArray(), Soft("Poster_Vacio", 0.45f),
            flames.gameObject, candle, blow, music);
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
        m.SetFloat("_BlendModePreserveSpecular", 0f);        // si no, Unity vuelve a la mezcla premultiplicada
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
