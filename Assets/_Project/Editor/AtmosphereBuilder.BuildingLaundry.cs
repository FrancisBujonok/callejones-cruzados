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
        public PortalDoor stop;   // Paso 73: la puerta del bloque, del otro lado de la calle
        public PassingBus bus;    // Paso 77: para conectarlo con la terminal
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
        BuildLaundryClock(g, P);                                     // Paso 77: el reloj que anda mientras esperas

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
        // Paso 73: la calle sigue 60 m para cada lado (por ahi viene el colectivo), pero se camina
        // solo entre x -14 y 14.
        const float SL = 60f;
        // Paso 83 (el bug del piso de la nieve): antes era una sola caja de 120 m por lado, con las
        // huellas de asfalto a 1 cm de la nieve. Con los vertices que saltan a la grilla de la pantalla
        // (PS1 Lit), una cara tan larga "nada" y tiembla cuando caminas, y las huellas peleaban con la
        // nieve (z-fighting: se veian rayas que titilaban). Ahora la cara de arriba va en tramos de 4 m (BDraft.Slab), y las huellas
        // son surcos: la nieve queda 5 cm mas arriba que el asfalto de las ruedas.
        void Slab(string mat, float tile, float z0, float y1, float z1) =>
            D(mat, tile, LaundryLevel).Slab(P(-SL, -0.2f, z0), P(SL, y1, z1), 4f);
        Slab("veredanieve", 2f, -2.6f, 0.12f, -0.2f);
        Slab("nieve", 2f, -4.85f, 0.08f, -2.6f);
        Slab("nieve", 2f, -6.45f, 0.08f, -5.15f);
        Slab("nieve", 2f, -9f, 0.08f, -6.75f);
        foreach (float z in new[] { -5.0f, -6.6f })                              // los surcos de las ruedas
            Slab("asfalto", 1f, z - 0.15f, 0.03f, z + 0.15f);
        Slab("veredanieve", 2f, -12.5f, 0.12f, -9f);
        // el bloque de paneles, con el hueco de la puerta (x 5.2 a 6.8)
        const float DX = 6f;
        Box("panel", 12f, -SL, 0f, -16f, DX - 0.8f, 15f, -12.5f);
        Box("panel", 12f, DX + 0.8f, 0f, -16f, SL, 15f, -12.5f);
        Box("panel", 12f, DX - 0.8f, 2.7f, -16f, DX + 0.8f, 15f, -12.5f);
        for (int i = 0; i < 16; i++)                                             // ventanas con luz
        {
            int col = rng.Next(-14, 14), row = rng.Next(0, 5);
            float x = col * 3f + 1.5f;
            float y = row * 3f + 1.55f;
            if (row == 0 && Mathf.Abs(x - DX) < 2f) continue;                    // no sobre la puerta
            BSign(g, "VentanaLuz", WindowMat("Ventana_Luz"), P(x, y, -12.47f), new Vector2(1.3f, 1.3f), Vector3.forward);
        }
        ld.stop = BuildPortalDoor(g, "PuertaBloque", P(DX, 0.12f, -12.5f), Vector3.forward, "Parada", Mat("panel"), 1.6f, 2.7f, "Puerta_Orc", 12f);
        Box("hormigon", 1f, DX - 1.1f, 2.75f, -12.5f, DX + 1.1f, 2.9f, -11.6f);  // el alerito de la entrada
        Box("nieve", 1f, DX - 1.05f, 2.9f, -12.45f, DX + 1.05f, 3.0f, -11.65f);   // Paso 83: 10 cm de nieve, no 2
        BLight(g, "LuzEntrada", P(DX, 2.6f, -12.1f), new Color(1f, 0.8f, 0.55f), 0.8f, 3.5f);

        Prop(g, "Parada", "ParadaColectivo", P(0.6f, 0.12f, -10.6f), 90f, true);
        GameObject lamp = Prop(g, "Farola", "Farola", P(-2.8f, 0.12f, -9.4f), 90f, true);
        BLight(g, "LuzFarola", P(-2.8f, 5.2f, -7.9f), new Color(1f, 0.86f, 0.6f), 5f, 14f);
        // Paso 73: mas farolas a lo largo de la calle, mas flojas (para ver venir al colectivo)
        foreach (float x in new[] { -34f, -18f, 16f, 32f, 48f })
        {
            Prop(g, "Farola", "Farola", P(x, 0.12f, -9.4f), 90f, true);
            BLight(g, "LuzFarola", P(x, 5.2f, -7.9f), new Color(1f, 0.86f, 0.6f), 3f, 11f);
        }
        BLight(g, "LuzCalle", P(4f, 6f, -8f), new Color(0.55f, 0.62f, 0.8f), 1.5f, 16f);    // el reflejo de la nieve, frio
        BLight(g, "LuzVidriera", P(0f, 1.6f, -1.3f), new Color(0.85f, 0.95f, 0.9f), 1.0f, 5f);
        BSound(g, "AfueraNieve", "Lavanderia_Nieve", P(0f, 2f, -4f), 0.35f, 3f, 16f, true);
        var zoneStop = new GameObject("PensarParada").AddComponent<ThoughtZone>();
        zoneStop.transform.SetParent(g, false);
        zoneStop.transform.position = P(0.6f, 1f, -10.9f);
        zoneStop.Setup(new Vector3(2.8f, 3f, 1.4f), new[] { "Líneas 7, 22 y 44. No dice horarios.", "Hace mucho frío para esperar. Igual espero." });

        BuildLaundryFacade(g, P);
        BuildStreetLimits(g, P);
        ld.bus = BuildPassingBus(g, P);
        Snow(g, P(0f, 9f, -8.5f));
        return ld;
    }

    /// <summary>
    /// Paso 77: el reloj de la lavanderia (LaundryClock). Mas grande que el de antes y con la cara
    /// iluminada, para que se lea por la vidriera desde la parada. Las agujas son carteles con el
    /// pivote en el centro; cada una un poco mas adelante que la anterior (si no, titilan).
    /// </summary>
    private static void BuildLaundryClock(Transform g, System.Func<float, float, float, Vector3> P)
    {
        Vector3 center = P(2.28f, 2.2f, 8.99f);                       // a la derecha de la puerta del personal: se ve por la vidriera de la derecha desde toda la parada
        BSign(g, "Reloj", SignMat("Reloj_Cara", true), center, new Vector2(0.6f, 0.6f), Vector3.back);
        Transform Hand(string name, string tex, float length, float width, float zOffset)
        {
            Transform pivot = BGroup(g, name);
            pivot.position = center + new Vector3(0f, 0f, -zOffset);
            Renderer r = BSign(pivot, name + "Aguja", SignMat(tex), pivot.position + Vector3.up * (length / 2f - 0.03f), new Vector2(width, length), Vector3.back);
            if (r != null) r.transform.SetParent(pivot, true);
            return pivot;
        }
        Transform hour = Hand("AgujaHora", "Reloj_Aguja", 0.17f, 0.035f, 0.015f);
        Transform minute = Hand("AgujaMinutos", "Reloj_Aguja", 0.26f, 0.025f, 0.03f);
        Transform second = Hand("Segundero", "Reloj_Segundero", 0.27f, 0.012f, 0.045f);
        g.gameObject.AddComponent<LaundryClock>().Setup(hour, minute, second);
        var zone = new GameObject("PensarReloj").AddComponent<ThoughtZone>();
        zone.transform.SetParent(g, false);
        zone.transform.position = P(1.8f, 1f, 7.4f);
        zone.Setup(new Vector3(3f, 3f, 2.6f), new[] { "El reloj está parado. Las cuatro y cuarenta." });
    }

    /// <summary>
    /// Paso 73: la fachada de la lavanderia vista desde la parada. Abajo, locales cerrados con
    /// persianas de chapa (un almacen, una farmacia, todo apagado menos la cruz verde); arriba, cuatro
    /// pisos del mismo bloque de paneles. La lavanderia es lo unico prendido de la cuadra: como el
    /// diner de Nighthawks de Hopper, una caja de luz en la calle vacia.
    /// </summary>
    private static void BuildLaundryFacade(Transform g, System.Func<float, float, float, Vector3> P)
    {
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, LaundryLevel).Box(P(x0, y0, z0), P(x1, y1, z1));
        const float SL = 60f, fz0 = -0.3f, fz1 = -0.2f;
        Box("hormigon", 3f, -SL, 0f, fz0, -2.8f, 3.1f, fz1);                     // planta baja
        Box("hormigon", 3f, 2.8f, 0f, fz0, SL, 3.1f, fz1);
        Box("hormigon", 3f, -2.8f, 2.4f, fz0, 2.8f, 3.1f, fz1);                   // sobre la vidriera
        Box("hormigon", 1f, -SL, 3.0f, -0.6f, SL, 3.1f, fz0);                    // la cornisa...
        Box("nieve", 1f, -SL, 3.1f, -0.55f, SL, 3.2f, fz0);                      // ...con nieve (Paso 83: 5 cm adentro del borde, no 2 cm afuera)
        Box("panel", 12f, -SL, 3.1f, fz0, SL, 15.1f, fz1);                        // los pisos de arriba
        var rng = new System.Random(73);
        for (int i = 0; i < 10; i++)
        {
            int col = rng.Next(-12, 12), row = rng.Next(0, 4);
            BSign(g, "VentanaLuz", WindowMat("Ventana_Luz"), P(col * 3f + 1.5f, 3.1f + row * 3f + 1.55f, fz0 - 0.01f), new Vector2(1.3f, 1.3f), Vector3.back);
        }
        // las persianas de los locales vecinos (de a 4.2 m, a los dos lados)
        Material shutter = BMat("PersianaNieve", "Persiana_Nieve", Color.white, false, 1f, true);
        for (float x = 5f; x < SL; x += 4.2f)
            foreach (float sx in new[] { -1f, 1f })
                BSign(g, "Persiana", shutter, P(sx * x, 1.3f, fz0 - 0.01f), new Vector2(3.6f, 2.6f), Vector3.back);
        BSign(g, "CartelAlmacen", SignMat("Cartel_Huns"), P(-5f, 2.78f, fz0 - 0.02f), new Vector2(2.6f, 0.65f), Vector3.back);
        BSign(g, "CartelFarmacia", SignMat("Cartel_Emiin", true), P(5f, 2.78f, fz0 - 0.02f), new Vector2(2.6f, 0.65f), Vector3.back);
        BLight(g, "LuzFarmacia", P(5f, 2.6f, -0.9f), new Color(0.4f, 1f, 0.6f), 0.6f, 3.5f);
        // la lavanderia: su cartel de afuera, prendido
        BSign(g, "CartelLavanderia", SignMat("Lav_Cartel", true), P(0f, 2.75f, fz0 - 0.02f), new Vector2(2.6f, 0.65f), Vector3.back);
    }

    /// <summary>
    /// Paso 73: el borde de lo que se puede caminar (x -14 a 14). Montañas de nieve que dejo la
    /// pala en las veredas y una pared invisible; la calle sigue (por ahi pasa el colectivo).
    /// </summary>
    private static void BuildStreetLimits(Transform g, System.Func<float, float, float, Vector3> P)
    {
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, LaundryLevel).Box(P(x0, y0, z0), P(x1, y1, z1));
        foreach (float sx in new[] { -1f, 1f })
        {
            float x = 14f * sx;
            foreach (var zz in new[] { new Vector2(-2.5f, -0.4f), new Vector2(-12.4f, -9.1f) })
            {
                Box("nieve", 2f, x - 0.9f, 0.1f, zz.x, x + 0.9f, 0.7f, zz.y);       // la montaña
                Box("nieve", 2f, x - 0.5f, 0.7f, zz.x + 0.3f, x + 0.6f, 1.15f, zz.y - 0.3f);
                Box("nieve", 2f, x - 0.2f, 1.15f, zz.x + 0.7f, x + 0.3f, 1.4f, zz.y - 0.8f);
            }
            var wall = new GameObject("LimiteCalle").AddComponent<BoxCollider>();
            wall.transform.SetParent(g, false);
            wall.transform.position = P(x, 2f, -6.4f);
            wall.size = new Vector3(0.4f, 4f, 12.4f);
            var zone = new GameObject("PensarLimite").AddComponent<ThoughtZone>();
            zone.transform.SetParent(g, false);
            zone.transform.position = P(x - sx * 1.2f, 1f, -6.4f);
            zone.Setup(new Vector3(2f, 3f, 12f), new[] { "Para allá no hay nada. Nieve y nada.", "No. Me quedo cerca de la luz." });
        }
    }

    /// <summary>
    /// Paso 73: el colectivo 44, que pasa por el carril de la parada (z -7.3) hacia +X y no frena.
    /// El modelo mira a -X: con yaw 180 mira a +X y las puertas quedan del lado de la parada.
    /// </summary>
    private static PassingBus BuildPassingBus(Transform g, System.Func<float, float, float, Vector3> P)
    {
        Vector3 start = P(-70f, 0.02f, -7.3f), end = P(70f, 0.02f, -7.3f);
        GameObject bus = Prop(g, "Colectivo", "Colectivo", start, 180f, false);
        if (bus == null) return null;
        Transform b = bus.transform;
        // los faros (dos spots) y la luz de adentro, en coordenadas del colectivo (frente = -X)
        foreach (float side in new[] { -0.95f, 0.95f })
        {
            var go = new GameObject("Faro");
            go.transform.SetParent(b, false);
            go.transform.localPosition = new Vector3(-5.3f, 0.75f, side);
            go.transform.localRotation = Quaternion.Euler(8f, -90f, 0f);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Spot; l.color = new Color(1f, 0.93f, 0.78f);
            l.intensity = 6f; l.range = 22f; l.spotAngle = 55f; l.shadows = LightShadows.None;
        }
        // Paso 75: adentro ahora se ve (vidrios transparentes): dos luces, adelante y atras
        foreach (float x in new[] { -2.6f, 2.4f })
        {
            var inner = new GameObject("LuzAdentro");
            inner.transform.SetParent(b, false);
            inner.transform.localPosition = new Vector3(x, 2.3f, 0f);
            Light li = inner.AddComponent<Light>();
            li.type = LightType.Point; li.color = new Color(0.8f, 0.96f, 0.86f); li.intensity = 1.6f; li.range = 5.5f; li.shadows = LightShadows.None;
        }
        // el cartel de la linea (LEDs) sobre el parabrisas, y el de costado, arriba de la puerta
        Renderer sign = BSign(b, "CartelLinea", SignMat("Colectivo_44", true), start + new Vector3(5.28f, 2.73f, 0f), new Vector2(1.8f, 0.26f), Vector3.right);
        if (sign != null) sign.transform.SetParent(b, true);
        Renderer sideSign = BSign(b, "CartelCostado", SignMat("Colectivo_44", true), start + new Vector3(2.9f, 2.75f, -1.34f), new Vector2(0.96f, 0.24f), Vector3.back);
        if (sideSign != null) sideSign.transform.SetParent(b, true);
        // Paso 75: la cabeza sentado (del lado de la lavanderia, mirando por la ventana y un poco adelante)
        var seat = new GameObject("AsientoVista").transform;
        seat.SetParent(b, false);
        seat.localPosition = new Vector3(-1.68f, 1.62f, -0.78f);     // el banco de x 1.75 (Blender), al medio de la ventana
        seat.localRotation = Quaternion.LookRotation(new Vector3(-0.25f, -0.12f, -1f));
        // el motor (loop, viaja con el colectivo) y el freno de aire
        AudioSource engine = BSound(b, "Motor", "Colectivo_Nieve", start + Vector3.up, 0.9f, 3f, 50f, true);
        if (engine != null) { engine.loop = true; engine.playOnAwake = false; engine.dopplerLevel = 1.2f; engine.transform.SetParent(b, true); }
        AudioSource brake = BSound(b, "Freno", "Colectivo_Freno", start + Vector3.up * 0.6f, 0.8f, 3f, 35f, true);
        if (brake != null) { brake.loop = false; brake.playOnAwake = false; brake.transform.SetParent(b, true); }

        var zone = new Bounds(P(0f, 3f, -3.5f), new Vector3(30f, 10f, 27f));   // la lavanderia y la calle
        var room = new Bounds(P(0f, 1.35f, 4.5f), new Vector3(5.6f, 3f, 9.4f));
        var pb = new GameObject("ColectivoQuePasa").AddComponent<PassingBus>();
        pb.transform.SetParent(g, false);
        pb.Setup(b, engine, brake, start, end, P(0.6f, 0.12f, -10.6f), zone, room);
        // Paso 75: el final alternativo. Esperando en la parada 4 minutos, para con la puerta de
        // adelante (4.1 m delante del centro) frente al costado de la parada.
        var waitZone = new Bounds(P(0.6f, 1f, -10.9f), new Vector3(4.5f, 3f, 3.2f));
        pb.SetupEnding(waitZone, P(-0.7f, 0.02f, -7.3f), FindChildNamed(b, "PuertaDelantera"), FindChildNamed(b, "PuertaTrasera"), seat);
        return pb;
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
