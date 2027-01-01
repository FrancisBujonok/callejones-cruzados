using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 89: el hilo que une los lugares del capitulo 3. Alguien chiquito, descalzo y mojado, juega a que no
/// lo veas (LittleSteps); su remera amarilla termina en la secadora de la lavanderia (YellowShirt).
///
/// Los rastros, uno por lugar. Ninguno da miedo solo; juntos cuentan que alguien se perdio y esta jugando:
/// - Feria: en la pileta vacia de los pececitos ahora nada uno.
/// - Karaoke: dos manitos en el vidrio de la maquina de garra.
/// - PC bang: un dibujo en el Paint del puesto 08: dos personas de la mano, abajo de la lluvia.
/// - Escuela: una rayuela sin el 4. Las pisadas no llegan al cielo.
/// - Azotea: en puntas de pie, abajo de la remera mas chica.
/// - Callejones: terminan en la pared donde estaba la 4B.
/// - Parada: las manitos en la puerta de vidrio de la lavanderia.
/// - Sentō: el locker 14 (Paso 88).
///
/// Va despues de FlushDrafts: aca solo se usan BSign, BCommit y Prop.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static Mesh footMesh;      // la misma malla para todas las pisadas

    private static void BuildYellowShirt(Transform world, PortalNetwork net, FairData fair, AlleyData alley, LaundryData laundry, PoolData pool,
                                         KaraokeData karaoke, RooftopData roof, PCBangData pcbang, EndRoomData home)
    {
        Transform g = BGroup(world, "RemeraAmarilla");
        var trails = new List<LittleSteps.Trail>();

        // un lugar: por que puertas se llega, el recorrido desde cada una y lo que deja al final
        LittleSteps.Trail Trail(string place, bool dark, string line, GameObject trace, Vector3 look, PortalDoor[] doors, params Vector3[][] paths)
        {
            Transform here = BGroup(g, "Pisadas_" + place);
            var t = new LittleSteps.Trail { place = place, line = line, trace = trace, doors = doors, paths = new Transform[paths.Length] };
            for (int i = 0; i < paths.Length; i++)
            {
                t.paths[i] = BGroup(here, "Desde_" + doors[i].name);
                LittleFootpath(t.paths[i], paths[i], dark);
            }
            t.look = BGroup(here, "Rastro");
            t.look.position = look;
            trails.Add(t);
            return t;
        }
        Material hands = GlowDecal("Manitos", "Manitos", 0.35f);
        Material darkHands = DecalMat("ManitosOscuras", "Manitos");             // para el vidrio iluminado de la garra
        darkHands.SetColor("_BaseColor", new Color(0.2f, 0.13f, 0.24f));

        // ---- la feria: la pileta de los pececitos ya no esta vacia
        {
            Vector3 P(float x, float y, float z) => FairOrigin + new Vector3(x, y, z);
            Vector3 tub = P(-2.9f, 0.34f, 14.5f);
            // el agua: antes el fondo era la textura de la ciudad de lejos, llena de puntitos (se perdia el pez)
            Material water = BMat("AguaPecera", "Agua_Pileta", new Color(0.12f, 0.2f, 0.24f), true, 0.25f);
            BSign(g, "AguaPecera", water, tub - Vector3.up * 0.004f, new Vector2(1.1f, 1.7f), Vector3.up);
            Transform fish = BGroup(g, "PececitoFeria");
            fish.position = tub;
            BSign(fish, "Pececito", GlowDecal("Pececito", "Pececito", 0.55f), tub + new Vector3(0f, 0.004f, 0.32f), new Vector2(0.36f, 0.18f), Vector3.up);
            BLight(fish, "LuzPececito", tub + Vector3.up * 0.7f, new Color(1f, 0.66f, 0.4f), 0.8f, 2f);
            fish.gameObject.AddComponent<SlowSpin>();
            Trail("Feria", true, "Hay un pececito. La otra noche estaba vacía.", fish.gameObject, tub, new[] { fair.doorA, fair.doorB },
                new[] { P(0.1f, 0f, 0.4f), P(0.3f, 0f, 8f), P(-1.0f, 0f, 13.2f), P(-2.0f, 0f, 14.4f) },
                new[] { P(0.1f, 0f, 37.6f), P(0.2f, 0f, 21f), P(-1.0f, 0f, 16f), P(-2.0f, 0f, 14.6f) });
        }

        // ---- los callejones: la pared lisa donde estaba la puerta 4B
        {
            float cx = alley.doorPoint.x, z0 = alley.doorPoint.z;              // la cara de la pared
            Renderer wallHands = BSign(g, "ManitosPared", hands, new Vector3(cx, 0.8f, z0 - 0.035f), new Vector2(0.5f, 0.4f), Vector3.forward);
            float cz = z0 + 1.45f;
            Trail("Callejones", true, "Terminan en la pared. Justo donde estaba mi puerta.", wallHands.gameObject, wallHands.transform.position, new[] { alley.doorF1, alley.doorF2 },
                new[] { new Vector3(cx + 17.4f, 0f, cz + 9f), new Vector3(cx + 9f, 0f, cz + 9.2f), new Vector3(cx + 0.4f, 0f, cz + 8.9f), new Vector3(cx + 0.1f, 0f, cz + 4f), new Vector3(cx, 0f, z0 + 0.45f) },
                new[] { new Vector3(cx + 9f, 0f, cz + 0.6f), new Vector3(cx + 8.8f, 0f, cz + 8.8f), new Vector3(cx + 0.4f, 0f, cz + 8.9f), new Vector3(cx + 0.1f, 0f, cz + 4f), new Vector3(cx, 0f, z0 + 0.45f) });
        }

        // ---- la parada: miro para adentro de la lavanderia
        Vector3 L(float x, float y, float z) => LaundryOrigin + new Vector3(x, y, z);
        {
            Renderer glassHands = BSign(g, "ManitosPuerta", hands, L(0.24f, 0.72f, -0.115f), new Vector2(0.5f, 0.4f), Vector3.back);
            Trail("Parada", false, "Miró para adentro. En una secadora da vueltas algo amarillo.", glassHands.gameObject, glassHands.transform.position, new[] { laundry.stop },
                new[] { L(5.9f, 0.12f, -11.1f), L(5.2f, 0.12f, -9.02f), L(5.1f, 0.08f, -8.95f), L(1.6f, 0.08f, -2.65f), L(1.5f, 0.12f, -2.55f), L(0.26f, 0.12f, -0.7f) });
        }

        // ---- la lavanderia: va derecho a la secadora
        Transform dryer = FindChildNamed(world, "SecadoraAndando");
        Trail("Lavanderia", false, "Algo amarillo da vueltas en la secadora.", null, L(-1.37f, 0.45f, 8.1f), new[] { laundry.staff, laundry.toilet },
            new[] { L(1.2f, 0f, 7.4f), L(0.2f, 0f, 6.7f), L(-0.9f, 0f, 7.1f), L(-1.37f, 0f, 7.85f) },
            new[] { L(1.2f, 0f, 7.5f), L(-0.4f, 0f, 7.0f), L(-1.37f, 0f, 7.85f) });

        // ---- la escuela: la rayuela, en el playon (lejos del agua)
        {
            Vector3 P(float x, float y, float z) => PoolOrigin + new Vector3(x, y, z);
            const float x0 = 4.6f, zc = 9.3f, row = 0.575f;                    // 160 x 640 px: 1.15 x 4.6 m
            var chalk = new BDraft { tile = 1f };
            chalk.Sign(P(x0 + 2.3f, 0.007f, zc), new Vector2(1.15f, 4.6f), Vector3.up, Vector3.right);
            BCommit(g, "Rayuela", chalk, DecalMat("Rayuela", "Rayuela"), false);
            LittleSteps.Trail t = Trail("Escuela", false, "Una rayuela. Falta el cuatro. Y las pisadas no llegan al cielo.", null, P(x0 + 3.6f, 0.05f, zc), new[] { pool.schoolDoor, pool.gate },
                new[] { P(0.1f, 0f, 12.8f), P(0.4f, 0f, 11.9f), P(2.4f, 0f, 10.7f), P(4.4f, 0f, zc) });
            float X(int r) => x0 + 0.2875f + row * (r + 0.5f);
            void Hop(int r, bool left, float side) => LittleFoot(t.paths[0], P(X(r), 0f, zc + side), Vector3.right, left, false);
            Hop(0, true, 0.02f);                                               // un pie, dos pies, un pie...
            Hop(1, true, 0.24f); Hop(1, false, -0.24f);
            Hop(2, false, 0f);
            Hop(3, true, 0.24f); Hop(3, false, -0.24f);
            Hop(4, true, 0.02f);
            Hop(5, true, 0.24f); Hop(5, false, -0.24f);
        }

        // ---- el karaoke: queria un conejo
        {
            Vector3 P(float x, float y, float z) => KaraokeOrigin + new Vector3(x, y, z);
            Renderer clawHands = BSign(g, "ManitosGarra", darkHands, P(-3.058f, 1.12f, -1.35f), new Vector2(0.5f, 0.4f), Vector3.right);
            Trail("Karaoke", true, "Dos manitos en el vidrio. Miraba los conejos.", clawHands.gameObject, clawHands.transform.position, new[] { karaoke.entrance, karaoke.exit },
                new[] { P(0.1f, 0f, -4.4f), P(-0.9f, 0f, -2.7f), P(-2.2f, 0f, -1.7f), P(-2.7f, 0f, -1.35f) },
                new[] { P(0.1f, 0f, 16.4f), P(0.3f, 0f, 9f), P(-0.2f, 0f, 2f), P(-0.3f, 0f, -0.6f), P(-1.4f, 0f, -1.5f), P(-2.7f, 0f, -1.35f) });
        }

        // ---- la azotea: en puntas de pie, abajo de la remera mas chica
        {
            Vector3 P(float x, float y, float z) => RooftopOrigin + new Vector3(x, y, z);
            Transform tiptoe = BGroup(g, "PuntasDePie");
            LittleFoot(tiptoe, P(-4.56f, 0f, -5.22f), Vector3.back, true, true, true);
            LittleFoot(tiptoe, P(-4.7f, 0f, -5.24f), Vector3.back, false, true, true);
            Trail("Azotea", true, "En puntas de pie. No llega a la soga.", tiptoe.gameObject, P(-4.63f, 0.05f, -5.22f), new[] { roof.arrival },
                new[] { P(-5.7f, 0f, 3.7f), P(-5.9f, 0f, -1.5f), P(-5.2f, 0f, -4.2f), P(-4.7f, 0f, -5.0f) });
        }

        // ---- el PC bang: el dibujo del puesto 08 (el "noche_larga" del ranking)
        {
            Vector3 P(float x, float y, float z) => PCBangOrigin + new Vector3(x, y, z);
            Material paint = SignMat("Paint_Dibujo", true);
            paint.SetFloat("_PS1DepthOffset", -2f);
            Renderer drawing = BSign(g, "DibujoPaint", paint, P(1.9f, 0.97f, 10.7f + 0.205f - 0.006f), new Vector2(0.56f, 0.315f), Vector3.back);
            Trail("PCBang", true, "Un dibujo. Dos de la mano, abajo de la lluvia. Uno tiene una remera amarilla.", drawing.gameObject, drawing.transform.position, new[] { pcbang.entrance, pcbang.exit },
                new[] { P(0.1f, 0f, -2.7f), P(3.4f, 0f, -0.3f), P(6.3f, 0f, 0.9f), P(6.2f, 0f, 8.4f), P(5.6f, 0f, 9.05f), P(2.4f, 0f, 9.05f), P(1.95f, 0f, 9.3f) },
                new[] { P(6f, 0f, 12.4f), P(6.1f, 0f, 9.6f), P(5.5f, 0f, 9.05f), P(2.4f, 0f, 9.05f), P(1.95f, 0f, 9.3f) });
        }

        // ---- las que caminan al lado tuyo, el sonido y el script
        Transform companion = BGroup(g, "AlLadoTuyo");
        for (int i = 0; i < 26; i++) LittleFoot(companion, LaundryOrigin + Vector3.down * 4f, Vector3.forward, i % 2 == 0, false);
        AudioSource pat = BSound(g, "Pasitos", "Pasito_1", LaundryOrigin, 1f, 2f, 24f, true);
        if (pat != null) { pat.loop = false; pat.playOnAwake = false; }
        var clips = new List<AudioClip>();
        for (int i = 1; i <= 4; i++)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Pasito_" + i + ".wav");
            if (clip != null) clips.Add(clip);
        }
        var little = new GameObject("PisadasChiquitas").AddComponent<LittleSteps>();
        little.transform.SetParent(g, false);
        little.Setup(trails.ToArray(), companion, new[] { FootMat(true, false, false), FootMat(false, false, false) }, new[] { FootMat(true, true, false), FootMat(false, true, false) },
            new[] { "Feria", "Callejones", "Karaoke", "Azotea", "PCBang" }, pat, clips.ToArray());

        BuildShirtAndHome(g, net, little, dryer, laundry, home, L);
    }

    /// <summary>La secadora con la remerita, la remerita en la mano y lo que queda en la 4B.</summary>
    private static void BuildShirtAndHome(Transform g, PortalNetwork net, LittleSteps little, Transform dryer, LaundryData laundry, EndRoomData home, System.Func<float, float, float, Vector3> L)
    {
        if (dryer == null) return;
        SwapMaterial(dryer.gameObject, "TamborRopaLuz", BMat("TamborRemera", "Tambor_Remera", Color.white, true, 0.75f, true));
        Renderer glass = null;                               // el modelo lo trae como "Vidrio.001"
        foreach (Renderer r in dryer.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("Vidrio")) glass = r;
        if (glass == null) Debug.LogWarning("[Callejones] La secadora no tiene Vidrio: la remerita no se va a ver salir.");
        BLight(g, "LuzSecadora", L(-1.37f, 0.5f, 7.9f), new Color(1f, 0.85f, 0.45f), 0.5f, 1.6f);
        AudioSource Once(string name, string clip, float volume, float max)
        {
            AudioSource s = BSound(g, name, clip, L(-1.37f, 0.6f, 8.2f), volume, 1.5f, max, true);
            if (s != null) { s.loop = false; s.playOnAwake = false; }
            return s;
        }

        // en la mano: el modelo y la chapita (el frente es -X)
        Vector3 tag = new Vector3(-0.0112f, -0.062f, -0.052f);
        Vector3 away = L(0f, -6f, 4f);
        GameObject shirt = Prop(g, "RemeraEnMano", "RemeraDoblada", away, 0f, false);
        if (shirt == null) return;
        Renderer plate = BSign(shirt.transform, "Chapita", SoftMat("Chapita", 0.4f), away + tag, new Vector2(0.08f, 0.1f), Vector3.left);
        plate.transform.position = away + tag;
        BLight(shirt.transform, "LuzMano", away + new Vector3(-0.6f, 0.25f, 0.1f), new Color(1f, 0.9f, 0.74f), 0.3f, 2.5f);

        // en la 4B: colgada en la ventana y unas pantuflas chiquitas al lado de las tuyas
        Vector3 off = EndRoomOffset;
        float y0 = RoomMin.y;
        Vector3 H(float x, float y, float z) => off + new Vector3(x, y, z);
        Transform marks = BGroup(g, "EnLa4B");
        GameObject hung = Prop(marks, "RemeraColgada", "Camiseta", H(-2.02f, y0 + 2.11f, RoomMin.z + 0.09f), 90f, false);
        if (hung != null)
        {
            hung.transform.localScale = Vector3.one * 0.42f;
            SwapMaterial(hung, "Horneado", BMat("PrendaAmarilla", "Horneado_Camiseta", new Color(1f, 0.92f, 0.34f), false, 1f, true));
        }
        GameObject slippers = Prop(marks, "PantuflasChiquitas", "Pantuflas", H(-2.68f, y0, 7.44f), -90f, false);
        if (slippers != null) slippers.transform.localScale = Vector3.one * 0.62f;
        void Think(string name, Vector3 at, Vector3 size, string line)
        {
            var z = new GameObject(name).AddComponent<ThoughtZone>();
            z.transform.SetParent(marks, false);
            z.transform.position = at;
            z.Setup(size, new[] { line });
        }
        Think("PensarRemera", H(-2.2f, y0 + 1f, 4.0f), new Vector3(1.1f, 3f, 1.1f), "La dejo en la ventana. Por si la vienen a buscar.");
        Think("PensarPantuflas", H(-2.5f, y0 + 1f, 7.3f), new Vector3(0.9f, 3f, 0.9f), "Unas pantuflas chiquitas, al lado de las mías.");

        var box = new Bounds(L(0f, 1.35f, 4.5f), new Vector3(5.6f, 3f, 9.4f));
        var ys = new GameObject("RemeritaAmarilla").AddComponent<YellowShirt>();
        ys.transform.SetParent(g, false);
        ys.Setup(little, net, dryer, glass, BMat("TamborVacio", "Horneado_TamborVacio", Color.white, true, 0.35f, true),
            Once("SecadoraTermina", "Secadora_Fin", 0.9f, 14f), Once("SecadoraAbre", "Secadora_Abre", 0.9f, 10f), Once("SonidoChapita", "Chapita", 0.8f, 8f), box);
        ys.SetupHands(shirt.transform, tag, marks.gameObject, home.room);
        net.SetLastStop(laundry.staff, ys);
    }

    // ------------------------------------------------------------------ las pisadas

    /// <summary>Una fila de pisadas descalzas a lo largo de un camino (un paso cada 36 cm, izquierda y derecha).</summary>
    private static void LittleFootpath(Transform parent, Vector3[] path, bool bright)
    {
        const float step = 0.36f;
        float ahead = 0f;                                    // cuanto falta para el proximo paso al empezar cada tramo
        int n = 0;
        for (int s = 0; s < path.Length - 1; s++)
        {
            Vector3 dir = path[s + 1] - path[s];
            float length = dir.magnitude;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z).normalized, side = Vector3.Cross(flat, Vector3.up);   // la izquierda
            for (; ahead < length; ahead += step, n++)
            {
                bool left = n % 2 == 0;
                Vector3 at = Vector3.Lerp(path[s], path[s + 1], ahead / length) + side * (left ? 0.055f : -0.055f);
                LittleFoot(parent, at, Quaternion.Euler(0f, left ? -7f : 7f, 0f) * flat, left, bright);
            }
            ahead -= length;
        }
    }

    /// <summary>Una pisada chiquita, descalza. 'bright': para pisos oscuros, donde el agua brilla.</summary>
    private static GameObject LittleFoot(Transform parent, Vector3 at, Vector3 dir, bool left, bool bright, bool tiptoe = false)
    {
        if (footMesh == null)
        {
            var d = new BDraft { tile = 1f };
            d.Sign(Vector3.zero, new Vector2(0.115f, 0.23f), Vector3.up, Vector3.forward);
            footMesh = d.ToMesh("Pie");
        }
        var go = new GameObject("Pie");
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(at + Vector3.up * 0.006f, Quaternion.LookRotation(dir));
        go.AddComponent<MeshFilter>().sharedMesh = footMesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = FootMat(left, bright, tiptoe);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    private static Material FootMat(bool left, bool bright, bool tiptoe)
    {
        string tex = "Pie_" + (tiptoe ? "Punta_" : "") + (left ? "Izq" : "Der") + (bright ? "_Brillo" : "");
        Material m = bright ? GlowDecal(tex, tex, 0.42f) : DecalMat(tex, tex);
        m.SetFloat("_QueueOffset", 5f);                      // lo que Unity usa para recalcular la cola
        m.renderQueue = 3005;                                // despues de los otros calcos: se pisa la tiza, no al reves
        return m;
    }

    /// <summary>Un calco transparente que ademas se ilumina un poco solo, para lugares oscuros.</summary>
    private static Material GlowDecal(string name, string tex, float emit)
    {
        Material m = DecalMat(name, tex);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
        m.SetColor("_EmissionColor", Color.white * emit);
        EditorUtility.SetDirty(m);
        return m;
    }
}
