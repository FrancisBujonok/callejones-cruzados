using UnityEngine;

/// <summary>
/// Paso 68: la feria cerrada. Es la feria del capitulo 1, pero de madrugada: persianas bajas con el
/// papelito de "準備中" (en preparacion) o "本日休業" (hoy cerrado), los puestos tapados con lona
/// azul y atados, los farolitos apagados, nadie. Al fondo, el torii con sus campanitas (lo que se
/// oia desde el callejon). Una fila de farolitos se va prendiendo delante del jugador, de a uno,
/// hacia la puerta del fondo: es la unica guia.
///
/// Referencias: el parque de diversiones vacio de "El viaje de Chihiro" (Miyazaki) y las calles de
/// los matsuri cuando ya levantaron todo; las lonas azules ("blue sheet") de los puestos de Japon y
/// de los mercados nocturnos de Taiwan.
///
/// Esta en la misma escena del edificio, lejos (x 600). Se llega por puertas-portal (Paso 68).
/// Coordenadas locales: la calle va por +Z (0 a 39), con veredas y edificios a los costados.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 FairOrigin = new Vector3(600f, 0f, 300f);
    private const int FairLevel = 8; // mallas propias

    private class FairData
    {
        public PortalDoor doorA, doorB;
    }

    private static FairData BuildFair(Transform world)
    {
        var fd = new FairData();
        Transform g = BGroup(world, "FeriaCerrada");
        Vector3 O = FairOrigin;
        var rng = new System.Random(68);
        Vector3 P(float x, float y, float z) => O + new Vector3(x, y, z);
        void Box(string mat, float x0, float y0, float z0, float x1, float y1, float z1) => D(mat, 1f, FairLevel).Box(P(x0, y0, z0), P(x1, y1, z1));

        // ---- piso: calle y veredas
        Box("asfalto", -4f, -0.2f, -1f, 4f, 0f, 39f);
        Box("vereda", -10f, -0.2f, -1f, -4f, 0.12f, 39f);
        Box("vereda", 4f, -0.2f, -1f, 10f, 0.12f, 39f);

        // ---- edificios a los dos lados: planta baja con persiana, ventanas arriba
        string[] walls = { "azulejo", "hormigon", "pintura" };
        Material shutter = BMat("PersianaFeria", "Persiana_Local", Color.white);
        Material window = BMat("VentanaFeria", "Ventana_Persiana", new Color(0.75f, 0.75f, 0.8f));
        for (int side = -1; side <= 1; side += 2)
        {
            float face = side * 6f, back = side * 10f;
            Vector3 toStreet = side < 0 ? Vector3.right : Vector3.left;
            for (float z = -1f; z < 39f; z += 6f)
            {
                float z1 = Mathf.Min(z + 6f, 39f);
                int floors = 2 + rng.Next(2);
                Box(walls[rng.Next(walls.Length)], Mathf.Min(face, back), 0f, z, Mathf.Max(face, back), floors * 3f, z1);
                for (float bz = z + 1.5f; bz < z1; bz += 3f)
                {
                    BSign(g, "Persiana", shutter, P(face - side * 0.01f, 1.2f, bz), new Vector2(2.6f, 2.4f), toStreet);
                    int note = rng.Next(4);
                    if (note < 2) BSign(g, "Papelito", SignMat(note == 0 ? "Aviso_Preparacion" : "Aviso_HoyCerrado"), P(face - side * 0.02f, 1.45f, bz + 0.5f), new Vector2(0.32f, 0.24f), toStreet);
                    for (int f = 1; f < floors; f++)
                        BSign(g, "Ventana", window, P(face - side * 0.01f, f * 3f + 1.4f, bz), new Vector2(1.2f, 1.0f), toStreet);
                }
            }
        }

        // ---- los dos extremos: el edificio de la entrada (puerta A) y el del fondo (puerta B)
        Material endWall = Mat("hormigon");
        Box("hormigon", -10f, 0f, -5f, -1.5f, 6f, -1f);
        Box("hormigon", 1.5f, 0f, -5f, 10f, 6f, -1f);
        Box("hormigon", -1.5f, 3f, -5f, 1.5f, 6f, -1f);
        fd.doorA = BuildPortalDoor(g, "PuertaFeriaA", P(0f, 0f, -1f), Vector3.forward, "Feria", endWall, 3f, 3f, "Puerta_3D");
        Box("azulejo", -10f, 0f, 39f, -1.5f, 9f, 43f);
        Box("azulejo", 1.5f, 0f, 39f, 10f, 9f, 43f);
        Box("azulejo", -1.5f, 3f, 39f, 1.5f, 9f, 43f);
        fd.doorB = BuildPortalDoor(g, "PuertaFeriaB", P(0f, 0f, 39f), Vector3.back, "Feria", Mat("azulejo"), 3f, 3f, "Puerta_6B");

        // ---- el torii, con su campana
        Material red = BMat("ToriiRojo", "Hormigon", new Color(0.75f, 0.12f, 0.08f));
        var torii = new BDraft { tile = 1f };
        foreach (float x in new[] { -2.2f, 2.2f }) torii.Box(P(x - 0.16f, 0f, 31.84f), P(x + 0.16f, 4.2f, 32.16f));
        torii.Box(P(-3.2f, 4.2f, 31.8f), P(3.2f, 4.45f, 32.2f));
        torii.Box(P(-2.7f, 3.5f, 31.9f), P(2.7f, 3.7f, 32.1f));
        torii.Box(P(-0.1f, 3.7f, 31.92f), P(0.1f, 4.2f, 32.08f));
        BCommit(g, "Torii", torii, red, true);
        Box("negro", -3.3f, 4.45f, 31.75f, 3.3f, 4.56f, 32.25f);
        Box("metal", -0.12f, 2.9f, 31.88f, 0.12f, 3.15f, 32.12f);       // la campana (suzu)
        Box("papel", -0.02f, 2.2f, 31.98f, 0.02f, 2.9f, 32.02f);        // la cuerda
        BSound(g, "Campanas", "Torii_Campanas", P(0f, 3.2f, 32f), 0.3f, 2f, 18f, true);
        BSound(g, "Campanitas", "Pista_Campanillas", P(0f, 2.5f, 20f), 0.2f, 3f, 25f, true);
        BSound(g, "Viento", "Ambiente_Viento", P(0f, 2f, 19f), 0.25f, 8f, 40f, true);

        // ---- los puestos tapados (dos filas, mirando al centro), con huecos para otras cosas
        string[] colors = { "Rojo", "Azul", "Amarillo", "Verde", "Naranja" };
        Color[] rgb = { new Color(0.7f, 0.12f, 0.1f), new Color(0.15f, 0.3f, 0.65f), new Color(0.85f, 0.7f, 0.1f), new Color(0.2f, 0.5f, 0.25f), new Color(0.85f, 0.4f, 0.1f) };
        string[] nobori = { "Nobori_Shateki", "Nobori_Takoyaki", "Nobori_Wata", "Nobori_Matsuri" };
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 9; i++)
            {
                float z = 2.5f + i * 3f;
                float x = side * 2.9f;
                if (side < 0 && i == 4) { GoldfishPool(g, P(x, 0f, z)); continue; }   // el de los pececitos, sin lona
                if (side > 0 && i == 8) { Seating(g, P(x, 0f, z)); continue; }
                if (side < 0 && i == 7) { Stools(g, P(-3.3f, 0f, z)); continue; }
                GameObject stall = Prop(g, "Puesto", "PuestoTapado", P(x, 0f, z), side < 0 ? 180f : 0f, true);
                int c = rng.Next(colors.Length);
                // Paso 70: el toldo viene horneado en gris (Horneado_PuestoTapado_Toldo) y aca se tiñe
                SwapMaterial(stall, "PuestoTapado_Toldo", BMat("Toldo" + colors[c], "Horneado_PuestoTapado_Toldo", rgb[c], false, 1f, true));
                if (rng.Next(3) == 0) Nobori(g, P(x - side * 0.4f, 0f, z + 1.45f), nobori[rng.Next(nobori.Length)], side < 0 ? Vector3.right : Vector3.left);
            }
        }

        // ---- cables de lado a lado con farolitos apagados (algunos blancos)
        Material white = BMat("FarolitoBlanco", "Horneado_Farolito_Papel", new Color(1f, 0.98f, 0.92f), false, 1f, true);
        for (float z = 4f; z < 36f; z += 6f)
        {
            Box("negro", -6f, 4.29f, z - 0.01f, 6f, 4.31f, z + 0.01f);
            for (float x = -4.5f; x <= 4.6f; x += 1f)
            {
                GameObject l = Prop(g, "Farolito", "Farolito", P(x, 4.18f, z), 0f, false);
                if (rng.Next(3) == 0) SwapMaterial(l, "Farolito_Papel", white);
            }
        }

        // ---- la fila guia: un cable por el medio, a lo largo, con farolitos que se prenden
        Box("negro", -0.01f, 3.21f, -1f, 0.01f, 3.23f, 39f);
        var row = new System.Collections.Generic.List<Renderer>();
        var lights = new System.Collections.Generic.List<Light>();
        int n = 0;
        for (float z = 1.5f; z < 38.6f; z += 2f, n++)
        {
            GameObject l = Prop(g, "Guia", "Farolito", P(0f, 3.1f, z), 0f, false);
            row.Add(l != null ? l.GetComponentInChildren<Renderer>() : null);
            lights.Add(n % 2 == 1 ? BLight(g, "LuzGuia", P(0f, 2.7f, z), new Color(1f, 0.45f, 0.25f), 1.0f, 5f) : null);
        }
        var guide = g.gameObject.AddComponent<LanternGuide>();
        var area = new Bounds();
        area.SetMinMax(P(-10f, -5f, -6f), P(10f, 12f, 44f));
        guide.Setup(row.ToArray(), lights.ToArray(), BMat("FarolitoPrendido", "Horneado_Farolito_Papel", new Color(1f, 0.55f, 0.35f), true, 2.2f, true), area);

        // ---- la luz del amanecer: fria, pareja, desde arriba (como la hora azul en las fotos de
        // calles vacias de Tokio de Michael Kenna). Sin ella los puestos son manchas negras.
        for (float z = 4f; z < 39f; z += 10f)
            BLight(g, "Amanecer", P(0f, 7f, z), new Color(0.45f, 0.52f, 0.7f), 1.5f, 20f);

        // ---- cosas sueltas: maquina de bebidas encendida, bolsas de basura
        Box("maquina", -6f, 0.12f, 11.55f, -5.3f, 1.97f, 12.45f);
        BSign(g, "Maquina", BMat("MaquinaBebidasLuz", "Maquina_Bebidas", Color.white, true, 0.75f, true), P(-5.29f, 1.17f, 12f), new Vector2(0.78f, 1.3f), Vector3.right);
        BLight(g, "LuzMaquina", P(-4.7f, 1.2f, 12f), new Color(0.75f, 0.85f, 1f), 0.4f, 2.6f);
        for (int i = 0; i < 6; i++)
        {
            float x = (i % 2 == 0 ? -1f : 1f) * (4.4f + (float)rng.NextDouble() * 1.2f);
            float z = 1f + (float)rng.NextDouble() * 34f;
            Box("negrobolsa", x - 0.25f, 0.12f, z - 0.25f, x + 0.25f, 0.62f, z + 0.25f);
        }
        return fd;
    }

    /// <summary>La pileta de los pececitos (金魚すくい), sin pececitos, y su cartel.</summary>
    private static void GoldfishPool(Transform g, Vector3 c)
    {
        D("balde", 1f, FairLevel).Box(c + new Vector3(-0.6f, 0f, -0.9f), c + new Vector3(0.6f, 0.32f, 0.9f));
        D("negro", 1f, FairLevel).Box(c + new Vector3(-0.55f, 0.32f, -0.85f), c + new Vector3(0.55f, 0.33f, 0.85f));
        Nobori(g, c + new Vector3(-0.5f, 0f, 1.1f), "Nobori_Kingyo", Vector3.right);
    }

    /// <summary>Banquitos de plastico apilados (los que sacan a la noche).</summary>
    private static void Stools(Transform g, Vector3 c)
    {
        for (int i = 0; i < 4; i++) Prop(g, "Taburetes", "Taburete", c + new Vector3(0f, i * 0.12f, 0f), i * 7f, i == 0);
        for (int i = 0; i < 3; i++) Prop(g, "Taburetes", "Taburete", c + new Vector3(0.1f, i * 0.12f, 0.7f), i * 11f, i == 0);
    }

    /// <summary>Mesitas y banquitos donde se comia, quedaron como estaban.</summary>
    private static void Seating(Transform g, Vector3 c)
    {
        Prop(g, "Mesita", "MesaPlastico", c, 0f, true);
        Prop(g, "Taburete", "Taburete", c + new Vector3(0.6f, 0f, 0.1f), 20f, true);
        Prop(g, "Taburete", "Taburete", c + new Vector3(-0.1f, 0f, -0.65f), 0f, true);
        Prop(g, "Botella", "BotellaSoju", c + new Vector3(0.1f, 0.495f, 0.05f), 0f, false);
        Prop(g, "Cuenco", "Cuenco", c + new Vector3(-0.12f, 0.495f, -0.1f), 0f, false);
    }

    /// <summary>Un nobori: el estandarte vertical en un palito, al lado de un puesto.</summary>
    private static void Nobori(Transform g, Vector3 foot, string tex, Vector3 facing)
    {
        D("metal", 1f, FairLevel).Box(foot + new Vector3(-0.02f, 0f, -0.02f), foot + new Vector3(0.02f, 2.6f, 0.02f));
        Material m = SignMat(tex);
        BSign(g, "Nobori", m, foot + new Vector3(0f, 1.75f, 0.3f), new Vector2(0.45f, 1.6f), facing, true);
    }
}
