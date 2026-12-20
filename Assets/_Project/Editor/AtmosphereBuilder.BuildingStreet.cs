using UnityEngine;

/// <summary>
/// Paso 60: la calle del capitulo 3 (escena Edificio).
///
/// - Enfrente: la tienda 24 h se ve por dentro (gondolas, heladera, caja, revistas, una cajera y
///   alguien mirando la calle), pero no se puede entrar. Al lado: farmacia cerrada, lavanderia
///   de monedas abierta y vacia, locales con persiana, pisos de arriba con ventanas distintas.
/// - La calle sigue: 140 m de largo, dos calles que cruzan (x -46 a -38 y 36 a 44), postes de luz
///   con cables, autos estacionados, bolsas de basura, semaforos en amarillo que titilan, y la
///   ciudad lejos (edificios con ventanas prendidas en la niebla y un cartel en una terraza).
/// - Lo que no se puede pasar tiene motivo: en x = ±31 la calle esta cortada por obras.
///
/// Medidas: la calle va de z -12 a -2; vereda del edificio z -2 a 2; vereda de enfrente z -14 a -12;
/// los locales de enfrente tienen el frente en z -14.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly string[] StreetWindows = { "Ventana_Oscura", "Ventana_Oscura", "Ventana_Oscura", "Ventana_Luz", "Ventana_Fria", "Ventana_Persiana", "Ventana_Reja" };

    // ================================================================== la calle

    private static void BuildStreet(Transform world)
    {
        Transform g = BGroup(world, "Calle");
        var rng = new System.Random(60);

        // Asfalto, veredas (cortadas en las esquinas) y la linea del medio.
        D("asfalto", 4f).Box(new Vector3(-70f, -0.2f, -12f), new Vector3(70f, 0f, -2f));
        foreach (Vector2 seg in new[] { new Vector2(-70f, -46f), new Vector2(-38f, 36f), new Vector2(44f, 70f) })
        {
            D("vereda").Box(new Vector3(seg.x, -0.2f, -2f), new Vector3(seg.y, 0.02f, 2f));
            D("vereda").Box(new Vector3(seg.x, -0.2f, -14f), new Vector3(seg.y, 0.02f, -12f));
        }
        // Paso 62: un zocalo oscuro al pie de los locales y los vecinos (tapaba una ranura que se veia
        // como una linea blanca titilante entre la vereda y las paredes)
        foreach (Vector2 seg in new[] { new Vector2(-70f, -46f), new Vector2(-38f, 36f), new Vector2(44f, 70f) })
        {
            D("zocalo").Box(new Vector3(seg.x, -0.2f, -14.05f), new Vector3(seg.y, 0.07f, -13.97f));
            if (seg.x > -40f && seg.y < 40f)
            {
                D("zocalo").Box(new Vector3(seg.x, -0.2f, 2.12f), new Vector3(-11.2f, 0.07f, 2.22f));
                D("zocalo").Box(new Vector3(8f, -0.2f, 2.12f), new Vector3(seg.y, 0.07f, 2.22f));
            }
            else D("zocalo").Box(new Vector3(seg.x, -0.2f, 2.12f), new Vector3(seg.y, 0.07f, 2.22f));
        }
        for (float x = -68f; x < 68f; x += 6f)
            if (x + 3f < -46f || (x > -38f && x + 3f < 36f) || x > 44f)
                D("pintura").Box(new Vector3(x, 0f, -7.1f), new Vector3(x + 3f, 0.012f, -6.9f));

        // Las dos calles que cruzan, con sus sendas peatonales, y que se pierden en la niebla.
        foreach (float cx in new[] { -42f, 40f })
        {
            D("asfalto", 4f).Box(new Vector3(cx - 4f, -0.2f, -70f), new Vector3(cx + 4f, 0f, -12f));
            D("asfalto", 4f).Box(new Vector3(cx - 4f, -0.2f, -2f), new Vector3(cx + 4f, 0f, 60f));
            foreach (float side in new[] { -1f, 1f })
            {
                float sx = cx + side * 5.8f; // senda a cada lado del cruce
                for (float z = -11.6f; z < -2.4f; z += 0.9f)
                    D("pintura").Box(new Vector3(sx - 1.2f, 0f, z), new Vector3(sx + 1.2f, 0.012f, z + 0.45f));
            }
            TrafficLight(g, new Vector3(cx - 4.6f, 0f, -1.4f));
            TrafficLight(g, new Vector3(cx + 4.6f, 0f, -12.6f));
        }

        BuildStoreRow(g, rng);
        BuildStreetProps(g, rng);
        BuildRoadworks(g, -31f);
        BuildRoadworks(g, 31f);
        BuildFarCity(world, rng);

        // Faroles de la calle (ninguno tapa la entrada, en x 0).
        foreach (float x in new[] { -58f, -30f, -18f, -6f, 9f, 21f, 33f, 56f })
        {
            D("metal").Box(new Vector3(x - 0.08f, 0f, -1.75f), new Vector3(x + 0.08f, 6f, -1.6f));
            D("metal").Box(new Vector3(x - 0.06f, 5.85f, -3.2f), new Vector3(x + 0.06f, 6f, -1.6f));
            BSign(g, "Lampara", BMat("LamparaCalle", null, new Color(1f, 0.92f, 0.75f), true, 2f),
                new Vector3(x, 5.83f, -3f), new Vector2(0.3f, 0.5f), Vector3.down);
            BLight(g, "Farol", new Vector3(x, 5.6f, -3f), new Color(1f, 0.88f, 0.7f), 2.4f, 13f);
        }

        // Paredes invisibles en las obras.
        BInvisible(g, "LimiteOeste", new Vector3(-31f, 2f, -6f), new Vector3(0.5f, 4f, 16f));
        BInvisible(g, "LimiteEste", new Vector3(31f, 2f, -6f), new Vector3(0.5f, 4f, 16f));

        // La ciudad, lejos: un rumor sin voces (Paso 58).
        BSound(g, "Ciudad", "Edificio_Ciudad", new Vector3(0f, 2f, -7f), 0.22f, 10f, 45f, false);
    }

    /// <summary>
    /// Edificios vecinos del lado del edificio (frente en z 2, mirando -Z), hasta las calles que
    /// cruzan y despues de ellas. Paso 60: persianas dibujadas y ventanas de varios tipos.
    /// </summary>
    private static void BuildNeighbors(Transform world)
    {
        Transform g = BGroup(world, "Vecinos");
        var rng = new System.Random(57);
        float[,] blocks =
        {
            { -70f, -58f, 18f }, { -58f, -46f, 11f }, { -38f, -30f, 14f }, { -30f, -19f, 21f }, { -19f, -11.2f, 12f },
            { 8f, 17f, 24f }, { 17f, 30f, 15f }, { 30f, 36f, 10f }, { 44f, 57f, 20f }, { 57f, 70f, 14f },
        };
        string[] verticals = { "V5_tw_01_rojo", "V5_kr_01_rojo", "V2_jp_01_papel", "V5_tw_04_rojo", "V2_kr_02_papel", "V5_jp_02_papel" };
        string[] boxes = { "S_kr_02_neon-cian", "S_tw_06_neon-rosa", "N_jp_01_neon-verde", "S_jp_01_caja-rojo" };
        Material persiana = BMat("PersianaLocal", "Persiana_Local", Color.white, false, 1f, true);
        for (int b = 0; b < blocks.GetLength(0); b++)
        {
            float x0 = blocks[b, 0], x1 = blocks[b, 1], h = blocks[b, 2];
            D("oscuro", 2f).Box(new Vector3(x0, -0.2f, 2.2f), new Vector3(x1, h, 22f));
            for (float y = 4f; y < h - 1f; y += 3f)
                for (float x = x0 + 1.5f; x < x1 - 1f; x += 2.6f)
                {
                    string tex = StreetWindows[rng.Next(StreetWindows.Length)];
                    BSign(g, "Ventana", WindowMat(tex), new Vector3(x, y, 2.18f), new Vector2(1.3f, 1.3f), Vector3.back);
                    if (rng.NextDouble() < 0.2)
                        Prop(g, "Aire", "AireAcondicionado", new Vector3(x, y - 1.25f, 2.0f), 180f, false);
                }
            // planta baja: persianas, y un cartel colgando cada tanto
            float w = x1 - x0;
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 5f));
            for (int k = 0; k < n; k++)
                BSign(g, "Local" + b, persiana, new Vector3(x0 + (k + 0.5f) * w / n, 1.45f, 2.18f), new Vector2(w / n - 0.6f, 2.9f), Vector3.back);
            if (b % 2 == 0)
            {
                Material v = CartelMat(verticals[rng.Next(verticals.Length)]);
                float sx = x1 < 0f ? x1 - 1.2f : x0 + 1.2f;
                BDoubleSign(g, "Vertical" + b, v, new Vector3(sx, 6f, 1.5f), 4f, Vector3.right);
            }
            Material s = CartelMat(boxes[b % boxes.Length]);
            if (s != null) BSign(g, "Caja" + b, s, new Vector3((x0 + x1) / 2f, 3.3f, 2.17f), CartelSize(s, 0.7f), Vector3.back);
        }
    }

    /// <summary>
    /// Los locales de enfrente (frente en z -14, mirando +Z): cada tramo es (x0, x1, alto, tipo).
    /// Tipos: 0 persiana, 1 tienda 24 h, 2 maquinas, 3 farmacia, 4 lavanderia, 5 banh mi, 6 hof.
    /// </summary>
    private static void BuildStoreRow(Transform g, System.Random rng)
    {
        float[,] row =
        {
            { -70f, -58f, 16f, 0 }, { -58f, -46f, 22f, 6 }, { -38f, -24f, 20f, 0 }, { -24f, -12f, 12f, 5 },
            { -12f, -6f, 10f, 3 }, { -6f, 0f, 14f, 1 }, { 0f, 4f, 14f, 2 }, { 4f, 10f, 9f, 4 },
            { 10f, 18f, 22f, 0 }, { 18f, 36f, 15f, 6 }, { 44f, 56f, 18f, 0 }, { 56f, 70f, 13f, 5 },
        };
        Material persiana = BMat("PersianaLocal", "Persiana_Local", Color.white, false, 1f, true);
        for (int i = 0; i < row.GetLength(0); i++)
        {
            float x0 = row[i, 0], x1 = row[i, 1], h = row[i, 2];
            int kind = (int)row[i, 3];
            float mid = (x0 + x1) / 2f, w = x1 - x0;
            Transform lg = BGroup(g, "Local" + i);

            if (kind == 1) BuildStore(lg, x0, x1, h);
            else if (kind == 4) BuildLaundry(lg, x0, x1, h);
            else D("oscuro", 2f).Box(new Vector3(x0, -0.2f, -34f), new Vector3(x1, h, -14f));

            // planta baja
            if (kind == 0 || kind == 5 || kind == 6)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 5f)); // persianas de unos 4.5 m, no una estirada
                for (int k = 0; k < n; k++)
                    BSign(lg, "Persiana", persiana, new Vector3(x0 + (k + 0.5f) * w / n, 1.45f, -13.98f), new Vector2(w / n - 0.6f, 2.9f), Vector3.forward);
                if (kind == 5) BSign(lg, "Cartel", SignMat("Cartel_Bun"), new Vector3(mid, 3.35f, -13.97f), new Vector2(3f, 0.75f), Vector3.forward);
                if (kind == 6)
                {
                    BSign(lg, "Cartel", SignMat("Cartel_Hof", true), new Vector3(mid, 3.35f, -13.97f), new Vector2(3f, 0.75f), Vector3.forward);
                    BLight(lg, "LuzCartel", new Vector3(mid, 3.3f, -13.2f), new Color(1f, 0.75f, 0.3f), 0.6f, 4f);
                }
            }
            else if (kind == 2)
            {
                // dos maquinas expendedoras (Paso 60: con su frente dibujado)
                Material front = BMat("MaquinaBebidas", "Maquina_Bebidas", Color.white, true, 1.1f, true);
                for (int k = 0; k < 2; k++)
                {
                    float x = 1.2f + k * 1.1f;
                    D("maquina").Box(new Vector3(x, 0f, -14f), new Vector3(x + 1f, 1.85f, -13.25f));
                    BSign(lg, "Maquina" + k, front, new Vector3(x + 0.5f, 1.05f, -13.24f), new Vector2(0.86f, 1.29f), Vector3.forward);
                }
                BLight(lg, "LuzMaquinas", new Vector3(2.3f, 1.6f, -12.8f), new Color(0.8f, 0.9f, 1f), 0.9f, 4f);
                BSign(lg, "Persiana", persiana, new Vector3(mid, 2.4f, -13.98f), new Vector2(w - 0.4f, 1.0f), Vector3.forward);
            }
            else if (kind == 3)
            {
                // farmacia: la persiana baja hasta la mitad y abajo se ve oscuro, con la cruz prendida
                BSign(lg, "Persiana", persiana, new Vector3(mid, 1.9f, -13.98f), new Vector2(w - 1f, 2f), Vector3.forward);
                BSign(lg, "Adentro", BMat("NegroVerde", null, new Color(0.02f, 0.05f, 0.03f)), new Vector3(mid, 0.45f, -13.99f), new Vector2(w - 1f, 0.9f), Vector3.forward);
                BSign(lg, "Cartel", SignMat("Cartel_Farmacia", true), new Vector3(mid, 3.3f, -13.97f), new Vector2(3.6f, 0.9f), Vector3.forward);
                BLight(lg, "LuzCruz", new Vector3(mid, 3.2f, -13.2f), new Color(0.3f, 1f, 0.5f), 0.9f, 5f);
            }

            // pisos de arriba: ventanas distintas y algun aire acondicionado
            for (float y = 4.6f; y < h - 1f; y += 3f)
                for (float x = x0 + 1.3f; x < x1 - 1f; x += 2.6f)
                {
                    string tex = StreetWindows[rng.Next(StreetWindows.Length)];
                    BSign(lg, "Ventana", WindowMat(tex), new Vector3(x, y, -13.98f), new Vector2(1.3f, 1.3f), Vector3.forward);
                    if (rng.NextDouble() < 0.25)
                        Prop(lg, "Aire", "AireAcondicionado", new Vector3(x, y - 1.25f, -13.8f), 0f, false);
                }
        }
        // carteles verticales que salen de la pared (de los que ya habia en la feria)
        string[] verticals = { "V5_tw_01_rojo", "V5_kr_01_rojo", "V2_jp_01_papel", "V5_tw_04_rojo" };
        float[] vx = { -50f, -26f, 12.5f, 30f };
        for (int i = 0; i < vx.Length; i++)
            BDoubleSign(g, "Vertical", CartelMat(verticals[i]), new Vector3(vx[i], 6.5f, -13.5f), 4f, Vector3.right);
    }

    /// <summary>La tienda 24 h (x0 a x1, 7 m de fondo): se ve todo, pero un vidrio invisible no deja entrar.</summary>
    private static void BuildStore(Transform g, float x0, float x1, float h)
    {
        const float zf = -14f, zb = -21f, top = 3.4f;
        float mid = (x0 + x1) / 2f;
        D("oscuro", 2f).Box(new Vector3(x0, top, -34f), new Vector3(x1, h, zf));
        D("oscuro", 2f).Box(new Vector3(x0, -0.2f, -34f), new Vector3(x1, top, zb - 0.2f));
        D("tiendapiso", 4.8f).Box(new Vector3(x0, -0.2f, zb), new Vector3(x1, 0.02f, zf));
        D("azulejo").Box(new Vector3(x0, 0f, zb), new Vector3(x0 + 0.1f, top, zf));
        D("azulejo").Box(new Vector3(x1 - 0.1f, 0f, zb), new Vector3(x1, top, zf));
        D("azulejo").Box(new Vector3(x0, 0f, zb - 0.2f), new Vector3(x1, top, zb));
        D("techo").Box(new Vector3(x0, 3.2f, zb), new Vector3(x1, top, zf));
        // frente: marco de metal y la franja del cartel; el vidrio no se ve, pero esta
        D("metal").Box(new Vector3(x0, 2.75f, zf - 0.1f), new Vector3(x1, top, zf));
        foreach (float x in new[] { x0 + 0.05f, mid, x1 - 0.05f })
            D("metal").Box(new Vector3(x - 0.05f, 0f, zf - 0.08f), new Vector3(x + 0.05f, 2.75f, zf));
        BInvisible(g, "Vidrio", new Vector3(mid, 1.5f, zf + 0.02f), new Vector3(x1 - x0, 3f, 0.1f));
        GlassPanes(g, x0, x1, zf, 2.75f);
        BSign(g, "CartelTienda", SignMat("Cartel_Tienda", true), new Vector3(mid, 3.07f, zf + 0.02f), new Vector2(x1 - x0, 0.7f), Vector3.forward);
        BSign(g, "Oferta1", SignMat("Poster_Oferta"), new Vector3(x0 + 0.6f, 1.95f, zf + 0.01f), new Vector2(0.46f, 0.58f), Vector3.forward, true);
        BSign(g, "Oferta2", SignMat("Poster_Oferta"), new Vector3(x1 - 0.6f, 1.95f, zf + 0.01f), new Vector2(0.46f, 0.58f), Vector3.forward, true);

        // gondolas con productos de los dos lados
        Material productos = SignMat("Estante_Productos");
        foreach (float gx in new[] { mid - 1.2f, mid + 0.6f })
        {
            D("metal").Box(new Vector3(gx - 0.35f, 0f, -19.6f), new Vector3(gx + 0.35f, 1.55f, -15.8f));
            BSign(g, "Gondola", productos, new Vector3(gx - 0.36f, 0.85f, -17.7f), new Vector2(3.6f, 1.3f), Vector3.left);
            BSign(g, "Gondola", productos, new Vector3(gx + 0.36f, 0.85f, -17.7f), new Vector2(3.6f, 1.3f), Vector3.right);
            BSign(g, "PuntaGondola", productos, new Vector3(gx, 0.85f, -15.79f), new Vector2(0.68f, 1.3f), Vector3.forward); // Paso 62
        }
        // heladera de bebidas al fondo y el cajero automatico
        D("maquina").Box(new Vector3(x0 + 0.2f, 0f, zb), new Vector3(x0 + 3.4f, 2.1f, zb + 0.6f));
        BSign(g, "Heladera", BMat("HeladeraBebidas", "Heladera_Bebidas", Color.white, true, 0.9f, true), new Vector3(x0 + 1.8f, 1.1f, zb + 0.61f), new Vector2(3.1f, 1.8f), Vector3.forward);
        D("maquina").Box(new Vector3(x1 - 1.4f, 0f, zb), new Vector3(x1 - 0.6f, 1.7f, zb + 0.5f));
        BSign(g, "Cajero", SignMat("Cajero_ATM", true), new Vector3(x1 - 1f, 1.05f, zb + 0.51f), new Vector2(0.6f, 1f), Vector3.forward);
        // caja (mostrador) a la derecha, con la cajera
        D("madera").Box(new Vector3(x1 - 1.7f, 0f, -17.4f), new Vector3(x1 - 1.1f, 1.0f, -14.8f));
        Prop(g, "Registradora", "Registradora", new Vector3(x1 - 1.4f, 1.0f, -16.2f), 180f, false);
        Npc(StillPerson(g, "Cajera_Tienda", new Vector3(x1 - 0.55f, 0f, -16.2f), -90f, RandomLook(new System.Random(24), true), Pose.Standing, FairPerson.Role.Vendor),
            BuildingNPC.Act.Cashier, new[] { new Vector3(x1 - 1.2f, 1.1f, -16.05f) }); // Paso 64: el lado de las teclas, al alcance (antes estiraba el brazo entero)
        // revistas contra el vidrio y alguien que mira la calle (no lee)
        D("metal").Box(new Vector3(x0 + 0.2f, 0f, -14.75f), new Vector3(x0 + 1.9f, 1.15f, -14.35f));
        BSign(g, "Revistas", SignMat("Revistas"), new Vector3(x0 + 1.05f, 0.8f, -14.34f), new Vector2(1.6f, 0.6f), Vector3.forward);
        // Paso 61: cada vez que el jugador no lo mira, esta un paso mas cerca del vidrio
        Npc(StillPerson(g, "Mirando_Calle", new Vector3(x0 + 2.3f, 0f, -15.6f), 0f, RandomLook(new System.Random(44), false), Pose.Standing, FairPerson.Role.Idle),
            BuildingNPC.Act.Glass, new[] { new Vector3(x0 + 2.4f, 0f, zf - 0.06f) }); // Paso 62: el vidrio de verdad
        // tubos del techo (luz fuerte, fria) y la luz que sale a la vereda
        foreach (float z in new[] { -15.5f, -18f, -20.3f })
        {
            D("tubo").Box(new Vector3(x0 + 0.6f, 3.12f, z - 0.06f), new Vector3(x1 - 0.6f, 3.2f, z + 0.06f));
            BLight(g, "TuboTienda", new Vector3(mid, 2.9f, z), new Color(0.9f, 0.97f, 1f), 1.3f, 5.5f);
        }
        BLight(g, "LuzTienda", new Vector3(mid, 2.4f, -12.6f), new Color(0.85f, 0.95f, 1f), 2.2f, 9f);
    }

    /// <summary>
    /// Paso 62: el vidrio del frente se ve (reflejos de luz en diagonal y la franja de seguridad a la
    /// altura de las manos), asi el que apoya las manos no queda apoyandolas en la nada.
    /// </summary>
    private static void GlassPanes(Transform g, float x0, float x1, float zf, float top)
    {
        Material glass = BMat("VidrioReflejo", "Vidrio_Reflejo", Color.white, false, 1f, false);
        Cutout(glass);
        float w = x1 - x0;
        BSign(g, "Vidrio", glass, new Vector3((x0 + x1) / 2f, top / 2f, zf - 0.01f), new Vector2(w - 0.1f, top), Vector3.forward, true);
        BSign(g, "FranjaVidrio", SignMat("Vidrio_Franja"), new Vector3((x0 + x1) / 2f, 1.15f, zf - 0.02f), new Vector2(w - 0.2f, 0.08f), Vector3.forward, true);
    }

    /// <summary>Lavanderia de monedas abierta 24 h, sin nadie: lavarropas, secarropas y un banco.</summary>
    private static void BuildLaundry(Transform g, float x0, float x1, float h)
    {
        const float zf = -14f, zb = -18f, top = 3.2f;
        float mid = (x0 + x1) / 2f;
        D("oscuro", 2f).Box(new Vector3(x0, top, -34f), new Vector3(x1, h, zf));
        D("oscuro", 2f).Box(new Vector3(x0, -0.2f, -34f), new Vector3(x1, top, zb - 0.2f));
        D("tiendapiso", 4.8f).Box(new Vector3(x0, -0.2f, zb), new Vector3(x1, 0.02f, zf));
        D("azulejo").Box(new Vector3(x0, 0f, zb), new Vector3(x0 + 0.1f, top, zf));
        D("azulejo").Box(new Vector3(x1 - 0.1f, 0f, zb), new Vector3(x1, top, zf));
        D("azulejo").Box(new Vector3(x0, 0f, zb - 0.2f), new Vector3(x1, top, zb));
        D("techo").Box(new Vector3(x0, 3.0f, zb), new Vector3(x1, top, zf));
        D("metal").Box(new Vector3(x0, 2.6f, zf - 0.1f), new Vector3(x1, top, zf));
        BInvisible(g, "Vidrio", new Vector3(mid, 1.5f, zf + 0.02f), new Vector3(x1 - x0, 3f, 0.1f));
        GlassPanes(g, x0, x1, zf, 2.6f);
        BSign(g, "Cartel", SignMat("Cartel_Lavanderia", true), new Vector3(mid, 2.9f, zf + 0.02f), new Vector2(x1 - x0 - 0.4f, 0.5f), Vector3.forward);
        Material puerta = BMat("PuertaLavarropas", null, new Color(0.06f, 0.07f, 0.09f));
        for (int i = 0; i < 6; i++)
        {
            float x = x0 + 0.4f + i * 0.85f;
            D("maquina").Box(new Vector3(x, 0f, zb), new Vector3(x + 0.75f, 0.9f, zb + 0.7f));       // lavarropas
            D("maquina").Box(new Vector3(x, 0.9f, zb), new Vector3(x + 0.75f, 1.65f, zb + 0.7f));    // secarropas encima
            BSign(g, "Puerta", puerta, new Vector3(x + 0.375f, 0.5f, zb + 0.71f), new Vector2(0.45f, 0.45f), Vector3.forward);
            BSign(g, "Puerta", puerta, new Vector3(x + 0.375f, 1.27f, zb + 0.71f), new Vector2(0.45f, 0.45f), Vector3.forward);
        }
        D("madera").Box(new Vector3(x0 + 1f, 0f, zf - 1.2f), new Vector3(x1 - 1f, 0.45f, zf - 0.8f));     // banco
        D("tubo").Box(new Vector3(x0 + 0.6f, 2.92f, -16.06f), new Vector3(x1 - 0.6f, 3f, -15.94f));
        BLight(g, "TuboLavanderia", new Vector3(mid, 2.7f, -16f), new Color(0.85f, 0.95f, 1f), 1.1f, 5f);
        BLight(g, "LuzVereda", new Vector3(mid, 2.2f, -12.8f), new Color(0.8f, 0.9f, 1f), 0.8f, 5f);
    }

    /// <summary>Postes con cables, autos estacionados, motos, bolsas y tachos.</summary>
    private static void BuildStreetProps(Transform g, System.Random rng)
    {
        // postes de luz (madera/hormigon) a los dos lados, con cables entre ellos y cruzando
        float[] px = { -62f, -50f, -34f, -24f, -12f, 5.5f, 15f, 27f, 50f, 62f }; // Paso 62: el de x 2.5 tapaba las maquinas y la entrada
        foreach (float zs in new[] { -1.4f, -12.6f })
        {
            for (int i = 0; i < px.Length; i++)
            {
                float x = px[i];
                D("hormigon", 2f).Box(new Vector3(x - 0.12f, 0f, zs - 0.12f), new Vector3(x + 0.12f, 8.2f, zs + 0.12f));
                D("metal").Box(new Vector3(x - 0.8f, 7.6f, zs - 0.05f), new Vector3(x + 0.8f, 7.7f, zs + 0.05f));   // cruceta
                if (i % 3 == 0) D("maquina").Box(new Vector3(x + 0.15f, 6.2f, zs - 0.25f), new Vector3(x + 0.6f, 6.9f, zs + 0.2f)); // transformador
                if (i + 1 < px.Length && !(px[i] < -46f && px[i + 1] > -38f) && !(px[i] < 36f && px[i + 1] > 44f))
                    for (int k = 0; k < 3; k++)
                    {
                        float y = 7.65f - k * 0.25f - (k == 2 ? 0.3f : 0f), off = -0.6f + k * 0.6f;
                        D("negro").Box(new Vector3(x, y, zs + off * 0.05f - 0.01f), new Vector3(px[i + 1], y + 0.02f, zs + off * 0.05f + 0.01f));
                    }
            }
        }
        foreach (float x in new[] { -24f, 5.5f, 27f })
            D("negro").Box(new Vector3(x - 0.01f, 7.4f, -12.6f), new Vector3(x + 0.01f, 7.42f, -1.4f));            // cables que cruzan

        // autos estacionados contra la vereda de enfrente y uno del otro lado del cruce
        // Paso 61: modelos de Blender (Meshes/Edificio)
        Prop(g, "Auto", "Auto", new Vector3(-22f, 0f, -10.9f), 0f, true);
        Prop(g, "Taxi", "Taxi", new Vector3(17f, 0f, -10.9f), 0f, true);
        Prop(g, "Auto", "Auto", new Vector3(-54f, 0f, -10.9f), 0f, true);
        Prop(g, "Taxi", "Taxi", new Vector3(52f, 0f, -3.1f), 180f, true);
        // motos contra el edificio vecino, con la trompa hacia la pared (Paso 61: de Blender)
        for (int i = 0; i < 3; i++)
            Prop(g, "Moto", "Moto", new Vector3(10.2f + i * 0.95f, 0f, 1.0f), 90f + (i - 1) * 6f, true);
        // bolsas de basura y tachos de reciclaje al pie de algunos postes
        Material verde = BMat("TachoVerde", "Hormigon", new Color(0.2f, 0.45f, 0.25f));
        foreach (float x in new[] { -24f, 15f, -12f })
        {
            for (int k = 0; k < 3; k++)
            {
                float bx = x + 0.4f + k * 0.45f, s = 0.35f + (float)rng.NextDouble() * 0.15f;
                D("negrobolsa").Box(new Vector3(bx, 0f, -13.6f), new Vector3(bx + s, s * 1.1f, -13.6f + s));
            }
            var t = new BDraft { tile = 1f };
            t.Box(new Vector3(x - 1.2f, 0f, -13.7f), new Vector3(x - 0.6f, 0.95f, -13.1f));
            BCommit(g, "Tacho", t, verde, true);
        }
    }

    /// <summary>Semaforo en amarillo intermitente (como a la madrugada).</summary>
    private static void TrafficLight(Transform g, Vector3 foot)
    {
        D("metal").Box(foot + new Vector3(-0.07f, 0f, -0.07f), foot + new Vector3(0.07f, 3.4f, 0.07f));
        D("negro").Box(foot + new Vector3(-0.18f, 2.6f, -0.18f), foot + new Vector3(0.18f, 3.5f, 0.18f));
        Transform t = BGroup(g, "Semaforo");
        Material amber = BMat("LuzAmbar", null, new Color(1f, 0.65f, 0.1f), true, 2.5f);
        foreach (Vector3 f in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            BSign(t, "Ambar", amber, foot + new Vector3(0f, 3.05f, 0f) + f * 0.19f, new Vector2(0.2f, 0.2f), f);
        BLight(t, "LuzAmbar", foot + new Vector3(0f, 3.05f, 0f), new Color(1f, 0.65f, 0.1f), 1.2f, 6f);
        t.gameObject.AddComponent<Blink>();
    }

    /// <summary>Calle cortada por obras en x (las paredes invisibles quedan detras de las vallas).</summary>
    private static void BuildRoadworks(Transform g, float x)
    {
        Transform t = BGroup(g, "Obras");
        Material valla = SignMat("Barrera_Obras");
        float face = x < 0f ? 1f : -1f; // mira hacia el edificio
        for (float z = -13.6f; z < 1.8f; z += 2.1f)
        {
            BSign(t, "Valla", valla, new Vector3(x + face * 0.3f, 0.75f, z + 1f), new Vector2(2f, 0.5f), Vector3.right * face, true);
            D("metal").Box(new Vector3(x + face * 0.3f - 0.04f, 0f, z + 0.1f), new Vector3(x + face * 0.3f + 0.04f, 1f, z + 0.18f));
            D("metal").Box(new Vector3(x + face * 0.3f - 0.04f, 0f, z + 1.82f), new Vector3(x + face * 0.3f + 0.04f, 1f, z + 1.9f));
        }
        BSign(t, "Cartel", SignMat("Cartel_Obras"), new Vector3(x + face * 0.32f, 1.35f, -7f), new Vector2(1.6f, 0.4f), Vector3.right * face, true);
        Transform lamps = BGroup(t, "Balizas");
        Material amber = BMat("LuzAmbar", null, new Color(1f, 0.65f, 0.1f), true, 2.5f);
        foreach (float z in new[] { -11f, -7f, -3f })
            BSign(lamps, "Baliza", amber, new Vector3(x + face * 0.3f, 1.12f, z), new Vector2(0.12f, 0.12f), Vector3.right * face, true);
        BLight(lamps, "LuzBalizas", new Vector3(x + face * 0.8f, 1.2f, -7f), new Color(1f, 0.6f, 0.1f), 0.8f, 6f);
        lamps.gameObject.AddComponent<Blink>();
        // del otro lado de la valla, la calle sigue: un cono y una maquina parada
        Material cono = BMat("Cono", "Hormigon", new Color(0.9f, 0.35f, 0.1f));
        var d = new BDraft { tile = 1f };
        d.Box(new Vector3(x - face * 1.5f - 0.15f, 0f, -9f), new Vector3(x - face * 1.5f + 0.15f, 0.6f, -8.7f));
        d.Box(new Vector3(x - face * 4f - 0.15f, 0f, -5f), new Vector3(x - face * 4f + 0.15f, 0.6f, -4.7f));
        BCommit(t, "Conos", d, cono, true);
        D("maquina").Box(new Vector3(x - face * 6f - 1.2f, 0f, -10f), new Vector3(x - face * 6f + 1.2f, 1.6f, -8.4f));
    }

    /// <summary>
    /// La ciudad lejos: bloques altos con ventanas prendidas (en la niebla), del otro lado de las
    /// calles que cruzan y detras de todo; un cartel en una terraza y luces rojas de antena.
    /// </summary>
    private static void BuildFarCity(Transform world, System.Random rng)
    {
        Transform g = BGroup(world, "CiudadLejos");
        // a los costados de las calles que cruzan (se ven al mirar por ellas)
        foreach (float cx in new[] { -42f, 40f })
            for (float z = -66f; z < 58f; z += 12f)
            {
                if (z > -22f && z < 10f) continue;
                float hgt = 10f + (float)rng.NextDouble() * 18f;
                D("lejos", 50f).Box(new Vector3(cx - 14f, 0f, z), new Vector3(cx - 5f, hgt, z + 11f));
                D("lejos", 50f).Box(new Vector3(cx + 5f, 0f, z), new Vector3(cx + 14f, hgt, z + 11f));
            }
        // anillo de edificios altos alrededor de todo
        for (float x = -96f; x < 96f; x += 8f + (float)rng.NextDouble() * 10f)
        {
            float w = 7f + (float)rng.NextDouble() * 8f;
            D("lejos", 50f).Box(new Vector3(x, 0f, -78f), new Vector3(x + w, 22f + (float)rng.NextDouble() * 34f, -66f));
            D("lejos", 50f).Box(new Vector3(x, 0f, 62f), new Vector3(x + w, 24f + (float)rng.NextDouble() * 36f, 74f));
        }
        for (float z = -66f; z < 62f; z += 9f + (float)rng.NextDouble() * 8f)
        {
            float w = 7f + (float)rng.NextDouble() * 6f;
            D("lejos", 50f).Box(new Vector3(-100f, 0f, z), new Vector3(-86f, 18f + (float)rng.NextDouble() * 30f, z + w));
            D("lejos", 50f).Box(new Vector3(86f, 0f, z), new Vector3(100f, 18f + (float)rng.NextDouble() * 30f, z + w));
        }
        // cartel prendido en una terraza (se ve por encima de los locales de enfrente)
        Material lejos = SignMat("Cartel_Lejos", true);
        D("oscuro", 2f).Box(new Vector3(-20f, 0f, -60f), new Vector3(-4f, 30f, -48f));
        BSign(g, "CartelTerraza", lejos, new Vector3(-12f, 32.5f, -47.9f), new Vector2(15f, 2.8f), Vector3.forward);
        D("metal").Box(new Vector3(-19f, 30f, -48.2f), new Vector3(-5f, 31f, -48f));
        // luces rojas de antena que titilan lento
        Transform beacons = BGroup(g, "Antenas");
        Material red = BMat("LuzAntena", null, new Color(1f, 0.1f, 0.08f), true, 3f);
        foreach (Vector3 p in new[] { new Vector3(-60f, 58f, -70f), new Vector3(35f, 62f, 66f), new Vector3(90f, 50f, -20f) })
        {
            D("metal").Box(p + new Vector3(-0.15f, -8f, -0.15f), p + new Vector3(0.15f, 0f, 0.15f));
            BSign(beacons, "Antena", red, p + Vector3.up * 0.3f, new Vector2(0.8f, 0.8f), (new Vector3(0f, 0f, -7f) - p).normalized, true);
        }
        var blink = beacons.gameObject.AddComponent<Blink>();
        blink.Setup(1.4f, 0.4f);
    }

    /// <summary>Paso 60: mas cosas adentro del edificio (menus, reloj parado, bici, cables, lavarropas).</summary>
    private static void BuildMoreDecorations(Transform world)
    {
        Transform g = BGroup(world, "Decoracion2");
        // menus en las paredes del pasillo de entrada, al lado de cada barcito
        BSign(g, "MenuPocha", SignMat("Menu_Pocha"), new Vector3(-1.18f, 1.5f, 2.75f), new Vector2(0.32f, 0.4f), Vector3.right);
        BSign(g, "MenuFideos", SignMat("Menu_Fideos"), new Vector3(1.18f, 1.5f, 3f), new Vector2(0.32f, 0.4f), Vector3.left);
        // el reloj del pasillo que cruza, parado en las 4:44 (y el mismo en el 5F)
        BSign(g, "Reloj", SignMat("Reloj_444"), new Vector3(-3.1f, 2.2f, 8.02f), new Vector2(0.35f, 0.35f), Vector3.forward);
        BSign(g, "Reloj5F", SignMat("Reloj_444"), new Vector3(-3.1f, 3 * FloorH + 2.2f, 8.02f), new Vector2(0.35f, 0.35f), Vector3.forward);
        // una bici de paseo (con canasto) apoyada en el pasillo que cruza (Paso 61: de Blender)
        // Paso 64: afuera, contra la pared al lado de la entrada (adentro tapaba el paso a la llave)
        Prop(g, "Bici", "Bicicleta", new Vector3(3.1f, 0f, 1.5f), 0f, true);
        // cables y un caño a lo largo del techo de cada galeria (iguales en todos los pisos)
        for (int k = 1; k <= 4; k++)
        {
            float y = k * FloorH;
            // Paso 62: techo de placas en la galeria (antes se veian las baldosas del piso de arriba)
            // y los cables por debajo (antes quedaban dentro de la losa)
            D("techo", 1f, k).Box(new Vector3(-9f, y + 2.71f, 8f), new Vector3(6f, y + 2.75f, 10f));
            D("techo", 1f, k).Box(new Vector3(-9f, y + 2.71f, 10f), new Vector3(-6f, y + 2.75f, 16f));
            D("negro", 1f, k).Box(new Vector3(-9f, y + 2.64f, 8.15f), new Vector3(6f, y + 2.66f, 8.17f));
            D("negro", 1f, k).Box(new Vector3(-9f, y + 2.6f, 8.22f), new Vector3(6f, y + 2.62f, 8.24f));
            D("metal", 1f, k).Box(new Vector3(-9f, y + 2.5f, 8.3f), new Vector3(6f, y + 2.58f, 8.38f));
            if (k == 1 || k == 4) // un lavarropas en la franja oeste (no en el 5F: ahi esta el barcito)
            {
                D("maquina", 1f, k).Box(new Vector3(-8.95f, y, 10.6f), new Vector3(-8.3f, y + 0.85f, 11.25f));
                BSign(g, "Lavarropas", BMat("PuertaLavarropas", null, new Color(0.06f, 0.07f, 0.09f)), new Vector3(-8.29f, y + 0.5f, 10.925f), new Vector2(0.4f, 0.4f), Vector3.right);
            }
        }
    }
}
