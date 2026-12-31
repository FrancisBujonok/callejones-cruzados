using UnityEngine;

/// <summary>
/// Paso 81: el PC bang (PCBangZone). Un cyber coreano de madrugada, "무인" (sin nadie que atienda):
///
/// - La entrada con el neon "PC방 24시", el mostrador vacio, la maquina de bebidas, la lista de
///   precios y el kiosco para pagar solo.
/// - Cuatro filas de once puestos (44), todos en la pantalla de inicio de sesion. Tiras de luz azul en
///   el techo y el resplandor de los monitores.
/// - La 44 (primera fila, derecha): el chat con mama, un ramen a medio comer y la silla corrida.
/// - La 15: alguien escribe en el teclado. La 27: la camara.
/// - Se entra por la puerta del frente (z -4) y se sale por la escalera de emergencia (z 14).
///
/// Inspiracion: Kairo (Kiyoshi Kurosawa) y Serial Experiments Lain.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 PCBangOrigin = new Vector3(1600f, 0f, 300f);
    private const int PCBangLevel = 15;

    private class PCBangData
    {
        public PortalDoor entrance, exit;
    }

    private static PCBangData BuildPCBang(Transform world)
    {
        var data = new PCBangData();
        Transform g = BGroup(world, "PCBang");
        Vector3 P(float x, float y, float z) => PCBangOrigin + new Vector3(x, y, z);
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, PCBangLevel).Box(P(x0, y0, z0), P(x1, y1, z1));
        const float H = 2.8f;

        // ---- piso, techo, paredes y las dos puertas
        Box("pcpiso", 2.6f, -8.15f, -0.15f, -4.2f, 8.15f, 0f, 14.2f);
        Box("pctecho", 2.4f, -8.15f, H, -4.2f, 8.15f, H + 0.15f, 14.2f);
        Box("pcpared", 2.8f, -8.15f, 0f, -4.2f, -8f, H, 14.2f);
        Box("pcpared", 2.8f, 8f, 0f, -4.2f, 8.15f, H, 14.2f);
        Box("pcpared", 2.8f, -8f, 0f, -4.2f, -1.5f, H, -4f);
        Box("pcpared", 2.8f, 1.5f, 0f, -4.2f, 8f, H, -4f);
        Box("pcpared", 2.8f, -8f, 0f, 14f, 5f, H, 14.2f);
        Box("pcpared", 2.8f, 7f, 0f, 14f, 8f, H, 14.2f);
        data.entrance = BuildPortalDoor(g, "PuertaPCBang", P(0f, 0f, -4f), Vector3.forward, "PCBang", Mat("pcpared"), 3f, H, null, 2.8f);
        data.exit = BuildPortalDoor(g, "PuertaPCBangEscalera", P(6f, 0f, 14f), Vector3.back, "PCBang", Mat("pcpared"), 2f, H, "Cartel_Escalera", 2.8f);
        BLight(g, "LuzSalida", P(6f, 2.4f, 13.5f), new Color(0.3f, 1f, 0.45f), 0.5f, 3f);

        // ---- la entrada: neon, mostrador vacio, kiosco, precios, bebidas
        BSign(g, "Neon", SignMat("PCBang_Neon", true), P(0f, 2.45f, -3.97f), new Vector2(1.37f, 0.4f), Vector3.forward);
        BLight(g, "LuzNeon", P(0f, 2.3f, -3.2f), new Color(0.4f, 0.7f, 1f), 1.6f, 5f);
        Box("mostrador", 1f, 3f, 0f, -2.6f, 7f, 1.05f, -1.8f);
        Box("mostrador", 1f, 2.95f, 1.05f, -2.65f, 7.05f, 1.1f, -1.75f);
        Box("plasticonegro", 1f, 1.8f, 0f, -3.75f, 2.3f, 1.5f, -3.35f);   // el kiosco para pagar solo
        Material login = SignMat("Pantalla_Login", true);
        login.SetFloat("_PS1DepthOffset", -2f);
        BSign(g, "Kiosco", login, P(2.05f, 1.15f, -3.34f), new Vector2(0.38f, 0.22f), Vector3.forward);
        BSign(g, "Menu", SignMat("PCBang_Menu"), P(5f, 1.8f, -3.98f), new Vector2(0.72f, 0.96f), Vector3.forward);
        Prop(g, "Bebidas", "MaquinaBebidas", P(7.55f, 0f, -0.6f), 0f, true);
        BLight(g, "LuzMostrador", P(5f, 2.4f, -2.2f), new Color(1f, 0.82f, 0.6f), 2.6f, 5.5f);
        Prop(g, "Caja", "Registradora", P(4.2f, 1.1f, -2.2f), 90f, false);

        // ---- techo: dos tiras de luz azul y unas luces bajas
        Material strip = BMat("TiraAzul", null, new Color(0.35f, 0.55f, 1f), true, 2f);
        var s = new BDraft { tile = 1f };
        s.Box(P(-5.65f, H - 0.05f, -3f), P(-5.55f, H, 13.5f));
        s.Box(P(5.55f, H - 0.05f, -3f), P(5.65f, H, 13.5f));
        BCommit(g, "TirasTecho", s, strip, false);
        foreach (float z in new[] { 0.5f, 6f, 11.5f })
            BLight(g, "LuzTecho", P(0f, 2.5f, z), new Color(0.55f, 0.6f, 0.9f), 3.2f, 9f);

        // ---- los 44 puestos: 4 filas de 11, todos mirando al fondo (+z). Se numeran desde el fondo:
        // la 44 queda en la primera fila, y desde ahi se ven todas las otras pantallas de frente.
        var screens = new System.Collections.Generic.List<Renderer>();
        Renderer chatScreen = null, camScreen = null;
        Transform typingChair = null;
        var rnd = new System.Random(81);
        for (int r = 0; r < 4; r++)
        {
            float zr = 2.0f + r * 2.9f;
            for (int c = 0; c < 11; c++)
            {
                int seat = (3 - r) * 11 + c + 1;
                float x = -4.75f + c * 0.95f;
                Prop(g, "Puesto" + seat, "PuestoPC", P(x, 0f, zr), -90f, true);
                Vector3 chairAt = P(x, 0f, zr - 0.75f);
                float chairYaw = 90f + (float)(rnd.NextDouble() * 24.0 - 12.0);
                if (seat == 15) chairYaw = 135f;                      // alguien se acaba de levantar
                if (seat == 44) { chairAt = P(x + 0.55f, 0f, zr - 0.95f); chairYaw = 150f; }   // la silla corrida
                if (seat == 27) { chairAt = P(x + 0.6f, 0f, zr - 1.0f); chairYaw = 40f; }     // corrida: la camara ve el pasillo
                GameObject chair = Prop(g, "Silla" + seat, "SillaGamer", chairAt, chairYaw, false);
                if (seat == 15 && chair != null) typingChair = chair.transform;
                Material m = login;
                if (seat == 44) m = null;
                else if (seat == 27) m = BMat("PantallaCamara", "Pantalla_Login", Color.white, true, 1.1f, true);
                Renderer sc = BSign(g, "Pantalla" + seat, m ?? login, P(x, 0.97f, zr + 0.205f), new Vector2(0.56f, 0.315f), Vector3.back);
                if (seat == 44) chatScreen = sc;
                else if (seat == 27) camScreen = sc;
                else screens.Add(sc);
            }
            foreach (float lx in new[] { -3.5f, 0f, 3.5f })              // el resplandor de los monitores
                BLight(g, "LuzMonitores", P(lx, 1.1f, zr - 0.3f), new Color(0.4f, 0.55f, 1f), 1.6f, 4f);
        }
        if (camScreen != null) camScreen.sharedMaterial.SetFloat("_PS1DepthOffset", -2f);
        BLight(g, "LuzChat", P(4.75f, 1.1f, 1.6f), new Color(0.9f, 0.92f, 1f), 0.9f, 2.6f);
        Prop(g, "Ramen", "VasoRamen", P(4.43f, 0.74f, 1.85f), 30f, false);

        // ---- los cuadros del chat y la pantalla de "Ahora si. Dormi."
        var frames = new Material[16];
        for (int i = 0; i < 16; i++)
        {
            frames[i] = SignMat("Chat_" + i, true);
            frames[i].SetFloat("_PS1DepthOffset", -2f);
            frames[i].SetColor("_EmissionColor", Color.white * 0.8f);  // que se pueda leer (no encandile)
        }
        if (chatScreen != null) chatScreen.sharedMaterial = frames[0];
        Material sleep = SignMat("Pantalla_Dormi", true);
        sleep.SetFloat("_PS1DepthOffset", -2f);

        // ---- la camara de la 27 (arriba del monitor, mirando al que se para enfrente) y el que
        // aparece atras tuyo (solo en la pantalla)
        Transform camPoint = BGroup(g, "PuntoCamara27");
        camPoint.position = P(-0.95f, 1.3f, 5.0f);
        camPoint.rotation = Quaternion.LookRotation(P(-0.95f, 1.25f, 2.6f) - camPoint.position);
        GameObject ghost = Prop(g, "AtrasTuyo", "Silueta", P(-0.9f, 0f, 3.25f), 90f, false);   // mirando a la camara (a tu espalda)
        BLight(g, "LuzPasilloAtras", P(-0.9f, 1.4f, 2.6f), new Color(0.45f, 0.6f, 1f), 1.2f, 2.6f);   // recorta al de atras
        if (ghost != null)
            foreach (Transform t in ghost.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PCBangZone.GhostLayer;

        // ---- pensamientos al empujar el mostrador
        var think = new GameObject("PensarMostrador").AddComponent<ThoughtZone>();
        think.transform.SetParent(g, false);
        think.transform.position = P(4.1f, 1f, -1.4f);
        think.Setup(new Vector3(2.4f, 3f, 0.9f), new[] { "No hay nadie atrás del mostrador. El cartel dice que acá no atiende nadie." });

        // ---- sonidos y la zona
        AudioSource amb = BSound(g, "Ambiente", "PCBang_Ambiente", P(0f, 1.5f, 5f), 0.5f, 25f, 50f, false);
        AudioSource typing = BSound(g, "Teclado", "PCBang_Teclado", P(-1.9f, 0.85f, 7.5f), 0.8f, 1f, 14f, true);
        AudioSource ping = BSound(g, "Aviso", "Chat_Aviso", P(4.75f, 1f, 2.2f), 0.8f, 2f, 16f, true);
        AudioSource keys = BSound(g, "Teclear", "Chat_Teclear", P(4.75f, 0.8f, 1.7f), 0.8f, 1f, 8f, true);
        foreach (AudioSource a in new[] { amb, typing }) if (a != null) { a.loop = true; a.playOnAwake = false; }
        foreach (AudioSource a in new[] { ping, keys }) if (a != null) { a.loop = false; a.playOnAwake = false; }

        var zone = new GameObject("PCBang").AddComponent<PCBangZone>();
        zone.transform.SetParent(g, false);
        zone.transform.position = P(0f, 1.3f, 5f);
        zone.Setup(new Vector3(17f, 4f, 19f), amb, chatScreen, frames, P(4.75f, 0f, 1.15f), ping, keys, screens.ToArray(), login, sleep);
        zone.SetupPresence(typing, typingChair, camPoint, camScreen, P(-0.95f, 0f, 3.95f), ghost);
        BuildPCBangDecor(g, zone);
        return data;
    }

    // ------------------------------------------------------------------ Paso 86: la pasada de decoracion

    /// <summary>
    /// - Camperas largas con la capucha puesta en nueve sillas: de atras parece gente. Adentro no hay nadie.
    /// - Fideos recien servidos, humeando, en puestos vacios. Tres torres de vasos vacios al lado de la 44.
    /// - El ranking de horas conectadas, en la pared del fondo: primera, 엄마 (mama), 44 dias.
    /// - La caja de objetos perdidos del mostrador: todos los celulares vibran, y en todos llama mama.
    /// - Paredes con tiras de neon (magenta a la izquierda, cian a la derecha), afiches y "hay gente durmiendo".
    /// Inspiracion: Don't Look Now (Nicolas Roeg, 1973), por la figura encapuchada de espaldas, y Kairo.
    /// </summary>
    private static void BuildPCBangDecor(Transform world, PCBangZone zone)
    {
        Transform g = BGroup(world, "Decoracion");
        Vector3 P(float x, float y, float z) => PCBangOrigin + new Vector3(x, y, z);

        // ---- las paredes: neon, luces y afiches
        void Strip(string name, float x0, float x1, Color c)
        {
            var d = new BDraft { tile = 1f };
            d.Box(P(x0, 2.18f, -3.9f), P(x1, 2.26f, 13.9f));
            BCommit(g, name, d, BMat(name, null, c, true, 2f), false);
            float lx = x0 < 0f ? -7.2f : 7.2f;
            foreach (float z in new[] { -0.5f, 4.5f, 9.5f }) BLight(g, "Luz" + name, P(lx, 2f, z), c, 1.9f, 5.5f);
        }
        Strip("NeonMagentaPC", -8f, -7.96f, new Color(1f, 0.25f, 0.62f));
        Strip("NeonCianPC", 7.96f, 8f, new Color(0.25f, 0.8f, 1f));
        void Poster(string tex, float z, Vector2 size, bool left, float y = 1.62f) =>
            BSign(g, tex, SoftMat(tex, 0.3f), P(left ? -7.985f : 7.985f, y, z), size, left ? Vector3.right : Vector3.left);
        Poster("Cartel_Silencio", -1.6f, new Vector2(1.2f, 0.675f), true);
        Poster("Poster_Luna", 2.4f, new Vector2(0.78f, 1.1f), true);
        Poster("Poster_Torneo", 6.4f, new Vector2(1.5f, 1.04f), true);
        Poster("Poster_Luna", 10.6f, new Vector2(0.78f, 1.1f), true);
        Poster("Poster_Torneo", 2.6f, new Vector2(1.5f, 1.04f), false);
        Poster("Cartel_Silencio", 6.6f, new Vector2(1.2f, 0.675f), false);
        Poster("Poster_Luna", 10.4f, new Vector2(0.78f, 1.1f), false);
        BLight(g, "LuzBebidas", P(6.7f, 1.4f, -0.6f), new Color(0.8f, 0.9f, 1f), 1.3f, 3f);

        // ---- el ranking, en la pared del fondo
        var frame = new BDraft { tile = 1f };
        frame.Box(P(-4.15f, 0.5f, 13.94f), P(-0.65f, 2.74f, 14f));
        BCommit(g, "MarcoRanking", frame, Mat("plasticonegro"), false);
        Renderer ranking = BSign(g, "Ranking", SignMat("Ranking_1", true), P(-2.4f, 1.62f, 13.9f), new Vector2(3.3f, 2.17f), Vector3.back);
        BLight(g, "LuzRanking", P(-2.4f, 1.7f, 12.8f), new Color(0.5f, 0.6f, 1f), 1.4f, 4f);

        // ---- las camperas: la misma en nueve sillas, con la capucha aparte (gira desde la nuca)
        var hoods = new System.Collections.Generic.List<Transform>();
        foreach (int seat in new[] { 35, 38, 41, 24, 31, 13, 19, 4, 9 })
        {
            Transform chair = FindChildNamed(world, "Silla" + seat);
            if (chair == null) continue;
            float yaw = chair.eulerAngles.y;
            Prop(g, "Campera" + seat, "CamperaSilla", chair.position, yaw, false);
            GameObject hood = Prop(g, "Capucha" + seat, "CapuchaSilla", chair.position + chair.rotation * new Vector3(0.3f, 1.33f, 0f), yaw, false);
            if (hood != null) hoods.Add(hood.transform);
        }

        // ---- los fideos humeantes y la torre de vasos
        var steams = new System.Collections.Generic.List<ParticleSystem>();
        foreach (int seat in new[] { 36, 40, 25, 30, 14, 20, 2, 7 })
        {
            Transform desk = FindChildNamed(world, "Puesto" + seat);
            if (desk == null) continue;
            Vector3 at = desk.position + new Vector3(-0.32f, 0.74f, -0.15f);
            Prop(g, "Fideos" + seat, "VasoRamen", at, seat * 47f, false);
            steams.Add(MakePuff(g, "VaporFideos" + seat, at + Vector3.up * 0.12f, new Color(0.85f, 0.88f, 1f, 0.13f), 9f, 0.14f, 2.2f, 0.24f));
        }
        Prop(g, "TorreVasos", "TorreRamen", P(5.55f, 0f, 1.95f), 0f, true);          // en el piso, al lado de la 44: cuarenta y
        Prop(g, "TorreVasos", "TorreRamen", P(5.72f, 0f, 1.55f), 70f, true);         // cuatro dias de fideos
        Prop(g, "TorreVasos", "TorreRamen", P(5.5f, 0f, 1.2f), 200f, true);

        // ---- la caja de objetos perdidos
        Vector3 box = P(6.1f, 1.1f, -2.15f);
        Prop(g, "CajaPerdidos", "CajaPerdidos", box, 90f, false);
        BSign(g, "CartelPerdidos", SoftMat("Cartel_Perdidos", 0.15f), box + new Vector3(0f, 0.1f, 0.215f), new Vector2(0.48f, 0.17f), Vector3.forward);
        Transform phones = BGroup(g, "Celulares");
        var glass = new BDraft { tile = 1f };
        var body = new BDraft { tile = 1f };
        var rnd = new System.Random(86);
        for (int i = 0; i < 7; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, (float)rnd.NextDouble() * 70f - 35f, 0f);
            Vector3 facing = turn * new Vector3(0f, 0.8f, 0.6f), up = turn * new Vector3(0f, 0.6f, -0.8f);
            Vector3 c = box + new Vector3(-0.2f + (i % 4) * 0.13f + (i / 4) * 0.06f, 0.15f + (i % 3) * 0.02f, -0.08f + (i / 4) * 0.15f);
            glass.Sign(c, new Vector2(0.075f, 0.15f), facing, up);
            body.Sign(c - facing * 0.012f, new Vector2(0.09f, 0.17f), facing, up);
        }
        BCommit(phones, "Pantallas", glass, SignMat("Celu_Mama", true), false);
        BCommit(g, "CarcasasCelulares", body, Mat("negro"), false);
        BLight(phones, "LuzCelulares", box + new Vector3(0f, 0.45f, 0.1f), new Color(0.55f, 0.7f, 1f), 0.9f, 1.6f);
        AudioSource buzz = BSound(g, "Vibracion", "Celu_Vibra", box, 0.55f, 0.8f, 8f, true);
        if (buzz != null) { buzz.loop = true; buzz.playOnAwake = false; }
        var think = new GameObject("PensarPerdidos").AddComponent<ThoughtZone>();
        think.transform.SetParent(g, false);
        think.transform.position = P(6.1f, 1f, -1.4f);
        think.Setup(new Vector3(1.5f, 3f, 0.9f), new[] { "Objetos perdidos. En todos los celulares llama la misma persona. Mamá." });

        zone.SetupUneasy(hoods.ToArray(), ranking, SignMat("Ranking_2", true), phones.gameObject, buzz, steams.ToArray());
    }
}
