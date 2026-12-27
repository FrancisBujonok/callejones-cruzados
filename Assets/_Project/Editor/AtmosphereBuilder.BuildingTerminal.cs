using UnityEngine;

/// <summary>
/// Paso 77: la terminal del otro lado del 44 (BusTerminal). Una terminal de omnibus comun, de
/// noche y vacia, lejos de todo (x 900):
///
/// - El anden de granito con la linea amarilla, el techo de chapa sobre los carriles, tubos.
/// - El hall: boleterias cerradas, el tablero de salidas (todo a las 4:44), bancos, la maquina de
///   bebidas prendida, el reloj parado en las 4:44 y el cartel "TERMINAL DE OMNIBUS · 客运总站".
/// - Ocho darsenas con su cartel colgado. El 44 para en la 4. Los colectivos estacionados estan
///   apagados; el unico prendido espera en la darsena 8 con las puertas abiertas.
/// - Afuera, un paredon y la oscuridad. No hay calle por donde irse caminando.
///
/// Inspiracion: la estacion de El viaje de Chihiro y los "liminal spaces" (lugares de paso vacios).
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 TerminalOrigin = new Vector3(900f, 0f, 300f);
    private const int TerminalLevel = 11;

    private class TerminalData
    {
        public BusTerminal terminal;
        public Vector3 from, stopAt, exit, exitLook;
    }

    private static TerminalData BuildTerminal(Transform world)
    {
        var data = new TerminalData();
        Transform g = BGroup(world, "Terminal");
        Vector3 P(float x, float y, float z) => TerminalOrigin + new Vector3(x, y, z);
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, TerminalLevel).Box(P(x0, y0, z0), P(x1, y1, z1));
        const float FL = 0.18f;                                       // el piso del anden y del hall

        // ---- la calle, el anden (con la linea amarilla y el cordon) y el paredon del fondo
        Box("asfalto", 3f, -90f, -0.2f, 4f, 60f, 0f, 16f);
        Box("terminalpiso", 1.2f, -32f, -0.2f, -13f, 32f, FL, 3.55f);
        Box("lineaamarilla", 1f, -32f, -0.2f, 3.55f, 32f, FL, 3.75f);
        Box("hormigon", 1f, -32f, -0.2f, 3.75f, 32f, FL, 4f);
        Box("hormigon", 2f, -90f, 0f, 16f, 60f, 2.6f, 16.3f);
        foreach (float x in new[] { -60f, -30f, 0f, 30f })            // marcas de los carriles
            Box("lineaamarilla", 1f, x, 0f, 7.85f, x + 12f, 0.03f, 8.0f);

        // ---- el hall: pared del fondo, techo, columnas al frente, viga con el cartel
        Box("terminalpared", 3f, -32f, FL, -13f, 32f, 4.8f, -12.8f);
        Box("terminalpared", 3f, -32.2f, FL, -13f, -32f, 4.8f, -1f);
        Box("terminalpared", 3f, 32f, FL, -13f, 32.2f, 4.8f, -1f);
        Box("techo", 1.2f, -32f, 4.6f, -13f, 32f, 4.8f, -1f);
        Box("hormigon", 1f, -32f, 4.15f, -1.3f, 32f, 4.8f, -0.7f);
        for (float x = -28f; x <= 28.1f; x += 8f)
            Box("hormigon", 1f, x - 0.25f, FL, -1.25f, x + 0.25f, 4.15f, -0.75f);
        BSign(g, "CartelTerminal", SignMat("Terminal_Cartel", true), P(0f, 4.47f, -0.68f), new Vector2(3.3f, 0.6f), Vector3.forward);

        // boleterias cerradas, el tablero, el reloj, bancos, la maquina, tachos
        foreach (float x in new[] { -18f, -10f, -2f, 6f })
            BSign(g, "Boleteria", SignMat("Boleteria_Cerrada"), P(x, FL + 1.35f, -12.78f), new Vector2(2.4f, 1.8f), Vector3.forward);
        BSign(g, "TableroSalidas", SignMat("Terminal_Salidas", true), P(16f, FL + 2.9f, -12.77f), new Vector2(4.2f, 2.1f), Vector3.forward);
        BLight(g, "LuzTablero", P(16f, FL + 2.9f, -12f), new Color(1f, 0.62f, 0.2f), 0.7f, 4f);
        BSign(g, "Reloj", SignMat("Reloj_444"), P(22.5f, FL + 3.2f, -12.78f), new Vector2(0.6f, 0.6f), Vector3.forward);
        foreach (float z in new[] { -6f, -8.6f })
            foreach (float x in new[] { -20f, -14f, -8f, 4f, 10f })
                Prop(g, "Bancos", "SillasFila", P(x, FL, z), 90f, true);
        GameObject machine = Prop(g, "Maquina", "MaquinaBebidas", P(27f, FL, -12.4f), 90f, true);
        if (machine != null) BLight(g, "LuzMaquina", P(27f, FL + 1.2f, -11.5f), new Color(0.85f, 0.92f, 1f), 1.1f, 3.5f);
        foreach (float x in new[] { -24f, -8f, 8f, 24f })
            Prop(g, "Tacho", "Lata", P(x + 0.6f, FL, -0.4f), 0f, true);

        // ---- el techo de chapa sobre el anden y los carriles, con sus columnas
        Box("chapa", 2f, -34f, 5.6f, -1.3f, 34f, 5.8f, 13f);
        for (float x = -32f; x <= 32.1f; x += 8f)
            Box("metal", 1f, x - 0.15f, 0f, 12.45f, x + 0.15f, 5.6f, 12.75f);

        // ---- los tubos: en el hall, sobre el anden y sobre el carril (alguno muerto)
        for (float x = -28f; x <= 28.1f; x += 8f)
        {
            bool dead = x == -20f;
            TubeFixture(g, P(x, 4.6f, -7f), true, dead);
            if (!dead) BLight(g, "TuboTerminal", P(x, 4.3f, -7f), new Color(0.92f, 1f, 0.95f), 3.2f, 9.5f);
            bool deadOut = x == 12f;
            TubeFixture(g, P(x, 5.6f, 2f), true, deadOut);
            if (!deadOut) BLight(g, "TuboTerminal", P(x, 5.3f, 2f), new Color(0.92f, 1f, 0.95f), 3.6f, 11f);
        }
        for (float x = -24f; x <= 24.1f; x += 16f)
        {
            TubeFixture(g, P(x, 5.6f, 8.5f), true);
            BLight(g, "TuboTerminal", P(x, 5.3f, 8.5f), new Color(0.92f, 1f, 0.95f), 2.6f, 10f);
        }

        // ---- las darsenas: carteles colgados del techo
        for (int n = 1; n <= 8; n++)
        {
            float x = -30f + (n - 0.5f) * 7.5f;
            Box("metal", 1f, x - 0.02f, 4.85f, 3.38f, x + 0.02f, 5.6f, 3.42f);
            BSign(g, "Darsena" + n, SignMat("Darsena_" + n), P(x, 4.4f, 3.4f), new Vector2(0.72f, 0.9f), Vector3.forward, true);
        }

        // ---- los colectivos estacionados: apagados
        Material off = BMat("ColectivoApagado", null, new Color(0.16f, 0.17f, 0.16f));
        foreach (Vector2 at in new[] { new Vector2(7.5f, 5.5f), new Vector2(-22f, 9.6f), new Vector2(-6f, 9.6f), new Vector2(10f, 9.6f) })
        {
            GameObject parked = Prop(g, "ColectivoApagado", "Colectivo", P(at.x, 0.02f, at.y), 180f, false);
            if (parked != null) SwapMaterial(parked, "Luz", off);
        }

        // ---- el unico prendido, en la darsena 8, con el motor en marcha
        GameObject lit = Prop(g, "ColectivoPrendido", "Colectivo", P(22.5f, 0.02f, 5.5f), 180f, false);
        Transform seat = null;
        AudioSource idle = null;
        if (lit != null)
        {
            Transform b = lit.transform;
            foreach (float x in new[] { -2.6f, 2.4f })
            {
                var inner = new GameObject("LuzAdentro");
                inner.transform.SetParent(b, false);
                inner.transform.localPosition = new Vector3(x, 2.3f, 0f);
                Light li = inner.AddComponent<Light>();
                li.type = LightType.Point; li.color = new Color(0.8f, 0.96f, 0.86f); li.intensity = 1.6f; li.range = 5.5f; li.shadows = LightShadows.None;
            }
            Vector3 c = P(22.5f, 0.02f, 5.5f);
            Renderer front = BSign(b, "CartelLinea", SignMat("Colectivo_Vacio", true), c + new Vector3(5.28f, 2.73f, 0f), new Vector2(1.8f, 0.26f), Vector3.right);
            if (front != null) front.transform.SetParent(b, true);
            Renderer side = BSign(b, "CartelCostado", SignMat("Colectivo_Vacio", true), c + new Vector3(2.9f, 2.75f, -1.34f), new Vector2(0.96f, 0.24f), Vector3.back);
            if (side != null) side.transform.SetParent(b, true);
            seat = new GameObject("AsientoVista").transform;
            seat.SetParent(b, false);
            seat.localPosition = new Vector3(-1.68f, 1.62f, -0.78f);
            seat.localRotation = Quaternion.LookRotation(new Vector3(-0.25f, -0.12f, -1f));
            idle = BSound(b, "Motor", "Colectivo_Nieve", c + Vector3.up, 0.55f, 3f, 30f, true);
            if (idle != null) { idle.loop = true; idle.playOnAwake = false; idle.pitch = 0.5f; idle.transform.SetParent(b, true); }
        }

        // ---- el sonido de la terminal y el aviso del altoparlante
        AudioSource amb = BSound(g, "Ambiente", "Terminal_Ambiente", P(0f, 3f, 0f), 0.5f, 28f, 60f, true);
        if (amb != null) { amb.loop = true; amb.playOnAwake = false; }
        AudioSource chime = BSound(g, "Aviso", "Terminal_Aviso", P(0f, 4.4f, -6f), 0.8f, 35f, 80f, true);
        if (chime != null) { chime.loop = false; chime.playOnAwake = false; }

        // ---- los bordes: no se sale caminando
        foreach (Vector3[] w in new[]
        {
            new[] { P(-33f, 2f, 1.5f), new Vector3(0.4f, 4f, 5f) },   // las puntas del anden
            new[] { P(33f, 2f, 1.5f), new Vector3(0.4f, 4f, 5f) },
            new[] { P(-33f, 2f, 10f), new Vector3(0.4f, 4f, 12f) },   // las puntas de la calle
            new[] { P(33f, 2f, 10f), new Vector3(0.4f, 4f, 12f) },
        })
        {
            var col = new GameObject("LimiteTerminal").AddComponent<BoxCollider>();
            col.transform.SetParent(g, false);
            col.transform.position = w[0];
            col.size = w[1];
        }

        // ---- pensamientos
        void Think(string name, Vector3 at, Vector3 size, params string[] lines)
        {
            var z = new GameObject(name).AddComponent<ThoughtZone>();
            z.transform.SetParent(g, false);
            z.transform.position = at;
            z.Setup(size, lines);
        }
        Think("PensarTablero", P(16f, 1f, -10.5f), new Vector3(7f, 3f, 4f), "Todas las salidas son a las 4:44.");
        Think("PensarBoleterias", P(-6f, 1f, -11f), new Vector3(20f, 3f, 3f), "Cerrado. Todas cerradas.");
        Think("PensarMaquina", P(27f, 1f, -11f), new Vector3(3f, 3f, 3f), "La máquina de bebidas funciona. Lo único que funciona acá.");
        Think("PensarPrendido", P(26f, 1f, 2.8f), new Vector3(7f, 3f, 2.2f), "Uno solo prendido. Con las puertas abiertas, esperando.");
        Think("PensarParedon", P(-10f, 1f, 14.8f), new Vector3(46f, 3f, 2f), "Del otro lado no hay nada. Ni calle.");

        var bt = new GameObject("TerminalVacia").AddComponent<BusTerminal>();
        bt.transform.SetParent(g, false);
        bt.Setup(amb, chime, idle, lit != null ? lit.transform : null,
            lit != null ? FindChildNamed(lit.transform, "PuertaDelantera") : null,
            lit != null ? FindChildNamed(lit.transform, "PuertaTrasera") : null, seat);

        data.terminal = bt;
        data.from = P(-85f, 0.02f, 5.5f);
        data.stopAt = P(-7.85f, 0.02f, 5.5f);                          // la puerta de adelante en la darsena 4
        data.exit = P(-3.75f, FL, 2.6f);
        data.exitLook = P(20f, FL, 2.2f);                              // mirando el anden, hacia el prendido
        return data;
    }
}
