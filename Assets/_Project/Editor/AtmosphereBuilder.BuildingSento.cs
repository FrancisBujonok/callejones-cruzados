using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

/// <summary>
/// Paso 82: el sentō (SentoZone). Un baño publico japones de barrio, de madrugada, vacio:
///
/// - La entrada (genkan) con las zapateras de madera (falta la llave 44), el escalon y las dos cortinas:
///   男 (abierta, al vestuario) y 女 (detras, la pared del 番台, el puesto vacio del que cobra).
/// - El vestuario: lockers, canastas de mimbre, banco, ventilador, la heladera de leche, los precios.
/// - El salon de baño: piso de mosaiquito, azulejo celeste, diez lugares para lavarse con su banquito y
///   su balde, la pileta grande con agua caliente y el mural de la montaña sobre el mar.
/// - Se entra por la puerta de la calle (z -3) y se sale por la del personal del vestuario.
///
/// Inspiracion: El viaje de Chihiro (Miyazaki) y los sentō de barrio de Tokio.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 SentoOrigin = new Vector3(1750f, 0f, 300f);
    private const int SentoLevel = 16;

    private class SentoData
    {
        public PortalDoor entrance, exit;
    }

    private static SentoData BuildSento(Transform world)
    {
        var data = new SentoData();
        Transform g = BGroup(world, "Sento");
        Vector3 P(float x, float y, float z) => SentoOrigin + new Vector3(x, y, z);
        void Box(string mat, float tile, float x0, float y0, float z0, float x1, float y1, float z1) =>
            D(mat, tile, SentoLevel).Box(P(x0, y0, z0), P(x1, y1, z1));
        void Think(string name, Vector3 at, Vector3 size, params string[] lines)
        {
            var z = new GameObject(name).AddComponent<ThoughtZone>();
            z.transform.SetParent(g, false);
            z.transform.position = at;
            z.Setup(size, lines);
        }
        const float F = 0.25f;                                       // el piso de adentro (arriba del escalon)

        // ---- la entrada (genkan): piso de piedra, zapateras, el escalon, las cortinas
        Box("sentopiedra", 1f, -3f, -0.15f, -3f, 3f, 0f, 0f);
        Box("sentomadera", 1f, -3f, 0f, 0f, 3f, F, 0.5f);           // el escalon
        Box("sentopared", 2f, -3.15f, 0f, -3.2f, -3f, 2.6f, 0.5f);
        Box("sentopared", 2f, 3f, 0f, -3.2f, 3.15f, 2.6f, 0.5f);
        Box("sentopared", 2f, -3f, 0f, -3.2f, -1.5f, 2.6f, -3f);
        Box("sentopared", 2f, 1.5f, 0f, -3.2f, 3f, 2.6f, -3f);
        Box("techo", 1.2f, -3.15f, 2.6f, -3.2f, 3.15f, 2.75f, 0.5f);
        data.entrance = BuildPortalDoor(g, "PuertaSento", P(0f, 0f, -3f), Vector3.forward, "Sento", Mat("sentopared"), 3f, 2.6f, null, 2f);
        BSign(g, "CartelSento", SignMat("Cartel_Sento"), P(0f, 2.35f, -2.95f), new Vector2(0.8f, 0.35f), Vector3.forward);
        foreach (float sx in new[] { -1f, 1f })
        {
            Box("sentomaderaoscura", 1f, sx > 0 ? 2.6f : -3f, 0f, -2.6f, sx > 0 ? 3f : -2.6f, 1.8f, -0.2f);
            BSign(g, "Zapatera", SignMat("Getabako"), P(sx * 2.55f, 0.9f, -1.4f), new Vector2(2.4f, 1.8f), sx > 0 ? Vector3.left : Vector3.right);
        }
        BTube(g, "LuzEntrada", P(0f, 2.3f, -1.4f), 1.6f, 6f, false).color = new Color(1f, 0.88f, 0.7f);

        // la pared de las cortinas (z 0.5): 男 abierta a la derecha, 女 cerrada a la izquierda
        Box("sentopared", 2f, -6f, F, 0.5f, -1.6f, 2.8f, 0.65f);
        Box("sentopared", 2f, -0.4f, F, 0.5f, 0.4f, 2.8f, 0.65f);
        Box("sentopared", 2f, 1.6f, F, 0.5f, 6f, 2.8f, 0.65f);
        Box("sentopared", 2f, -1.6f, 2.1f, 0.5f, -0.4f, 2.8f, 0.65f);
        Box("sentopared", 2f, 0.4f, 2.1f, 0.5f, 1.6f, 2.8f, 0.65f);
        Box("sentomaderaoscura", 1f, -1.6f, F, 0.65f, -0.4f, 2.1f, 0.85f);   // detras de 女: la espalda del 番台
        Box("sentomaderaoscura", 1f, -1.9f, F, 0.85f, -0.1f, 1.25f, 1.8f);   // el 番台 (puesto del que cobra), vacio
        Box("sentomadera", 1f, -1.95f, 1.25f, 0.8f, -0.05f, 1.3f, 1.85f);
        var noren = new Transform[2];
        for (int k = 0; k < 2; k++)
        {
            float cx = k == 0 ? 1f : -1f;
            Transform hang = BGroup(g, "Noren" + k);
            hang.position = P(cx, 2.08f, 0.45f);
            BSign(hang, "Cortina", SignMat(k == 0 ? "Noren_Otoko" : "Noren_Onna"), P(cx, 1.68f, 0.45f), new Vector2(1.2f, 0.8f), Vector3.back, true);
            noren[k] = hang;
        }
        Think("PensarMujeres", P(-1f, 1f, 0.2f), new Vector3(1.4f, 3f, 0.7f), "Es el lado de las mujeres. Del otro lado se oye agua.");

        // ---- el vestuario
        Box("sentomadera", 1f, -6f, 0.1f, 0.5f, 6f, F, 9f);
        Box("sentopared", 2f, -6.15f, F, 0.5f, -6f, 4.5f, 22.15f);
        Box("sentopared", 2f, 6f, F, 0.5f, 6.15f, 2.8f, 1.5f);
        Box("sentopared", 2f, 6f, F, 3.5f, 6.15f, 2.8f, 9f);
        Box("techo", 1.2f, -6.15f, 2.8f, 0.5f, 6.15f, 2.95f, 9f);
        data.exit = BuildPortalDoor(g, "PuertaSentoFondo", P(6f, F, 2.5f), Vector3.left, "Sento", Mat("sentopared"), 2f, 2.55f, "Puerta_Personal", 2f);
        Box("sentomaderaoscura", 1f, -6f, F, 1.5f, -5.5f, 2f, 8f);           // lockers
        BSign(g, "Lockers", SignMat("Locker_Sento"), P(-5.45f, 1.12f, 4.75f), new Vector2(6.5f, 1.75f), Vector3.right);
        Box("sentomadera", 1f, 5.5f, F, 4f, 6f, 1.5f, 8f);                   // estante de canastas
        foreach (float z in new[] { 4.6f, 5.6f, 6.6f, 7.5f })
            Prop(g, "Canasta", "Canasta", P(5.72f, 1.5f, z), 90f, false);
        Box("sentomadera", 1f, -1.5f, F, 4.5f, 1.5f, 0.7f, 5.1f);            // banco
        Prop(g, "Ventilador", "Ventilador", P(-4.5f, F, 7.8f), 45f, true);
        Box("sentomaderaoscura", 1f, 2.6f, F, 8.3f, 3.8f, 2f, 8.9f);         // heladera de leche
        BSign(g, "Leche", SignMat("Heladera_Leche", true), P(3.2f, 1.2f, 8.25f), new Vector2(1.0f, 1.5f), Vector3.back);
        BLight(g, "LuzLeche", P(3.2f, 1.2f, 7.8f), new Color(0.8f, 0.9f, 1f), 0.6f, 2.5f);
        BSign(g, "Precios", SignMat("Precios_Sento"), P(3.5f, 1.8f, 0.7f), new Vector2(0.72f, 0.96f), Vector3.forward);
        foreach (float z in new[] { 2.5f, 6.5f })
        {
            TubeFixture(g, P(0f, 2.8f, z), true);
            BTube(g, "TuboVestuario", P(0f, 2.5f, z), 2f, 7.5f, false);
        }

        // la pared de vidrio empañado entre el vestuario y el salon (abierta en el medio)
        Box("sentoazulejo", 1f, -6f, F, 8.85f, -1f, 0.9f, 9f);
        Box("sentoazulejo", 1f, 1f, F, 8.85f, 6f, 0.9f, 9f);
        Box("sentoazulejo", 1f, -6f, 2.4f, 8.85f, 6f, 4.5f, 9f);
        Box("sentoazulejo", 1f, -1f, 2.2f, 8.85f, 1f, 2.4f, 9f);
        Material steamGlass = GlassMat("VidrioVapor", new Color(0.85f, 0.9f, 0.9f));
        foreach (float cx in new[] { -3.5f, 3.5f })
            BSign(g, "VidrioVapor", steamGlass, P(cx, 1.65f, 8.92f), new Vector2(5f, 1.5f), Vector3.back, true);

        // ---- el salon de baño
        Box("sentopiso", 1f, -6f, 0.1f, 9f, 6f, F, 18.5f);
        Box("sentopiso", 1f, -6f, 0.1f, 18.5f, -5f, F, 22f);
        Box("sentopiso", 1f, 5f, 0.1f, 18.5f, 6f, F, 22f);
        Box("sentoazulejo", 1f, 6f, F, 9f, 6.15f, 4.5f, 22.15f);
        Box("sentoazulejo", 1f, -6f, F, 22f, 6f, 4.5f, 22.15f);
        Box("techo", 1.2f, -6.15f, 4.5f, 9f, 6.15f, 4.65f, 22.15f);
        for (int side = -1; side <= 1; side += 2)                           // diez lugares para lavarse
            for (int k = 0; k < 5; k++)
            {
                float z = 10.5f + k * 1.5f;
                float wx = side * 5.95f;
                BSign(g, "Grifo", SignMat("Grifo_Sento"), P(wx, 1.05f, z), new Vector2(0.9f, 1.35f), side < 0 ? Vector3.right : Vector3.left);
                Box("sentoazulejo", 1f, side < 0 ? -6f : 5.75f, 0.6f, z - 0.45f, side < 0 ? -5.75f : 6f, 0.65f, z + 0.45f);
                Prop(g, "Banquito", "Banquito", P(side * 5.3f, F, z), 0f, false);
                Prop(g, "Balde" + side + "_" + k, "Balde", P(side * 5.15f, F, z + 0.38f), 0f, false);
            }
        // la pileta grande: borde, fondo hundido, agua y el mural
        Box("sentoazulejo", 1f, -5f, -0.5f, 18.5f, 5f, 0.75f, 18.75f);
        Box("sentoazulejo", 1f, -5f, -0.5f, 18.75f, -4.75f, 0.75f, 22f);
        Box("sentoazulejo", 1f, 4.75f, -0.5f, 18.75f, 5f, 0.75f, 22f);
        Box("sentoazulejo", 1f, -4.75f, -0.5f, 22f, 4.75f, F, 22.15f);
        Box("sentoazulejo", 1f, -4.75f, -0.65f, 18.75f, 4.75f, -0.5f, 22f);
        var water = new BDraft { tile = 2f };
        water.Box(P(-4.75f, 0.58f, 18.75f), P(4.75f, 0.62f, 22f));
        GameObject waterGo = BCommit(g, "AguaSento", water, SentoWaterMat(), false);
        PoolWater bathWater = waterGo.AddComponent<PoolWater>();
        BSign(g, "Mural", SignMat("Mural_Fuji"), P(0f, 2.75f, 21.95f), new Vector2(11.6f, 3.6f), Vector3.back);
        Think("PensarPileta", P(0f, 1f, 18.1f), new Vector3(10.5f, 3f, 0.9f), "El agua está muy caliente. Mejor no me meto.");
        foreach (float z in new[] { 11f, 15.5f, 20f })
        {
            TubeFixture(g, P(0f, 4.5f, z), true);
            BTube(g, "TuboSalon", P(0f, 4.2f, z), 2.6f, 10f, false);
        }

        // ---- las pantuflas (las que quedan en la entrada y las que aparecen en otro lado)
        GameObject left = Prop(g, "PantuflasEntrada", "Pantuflas", P(0.95f, 0.002f, -0.35f), -90f, false);
        GameObject follow = Prop(g, "PantuflasQueSiguen", "Pantuflas", P(0.95f, -5f, -0.35f), -90f, false);

        // ---- la presencia: el que esta en el agua, el balde que se cae, la canilla abierta
        GameObject bather = Prop(g, "EnElAgua", "Silueta", P(1.6f, -0.45f, 20.6f), -90f, false);   // asoman la cabeza y los hombros
        Transform bucket = FindChildNamed(g, "Balde1_4");
        AudioSource slosh = BSound(g, "AguaQueSeMueve", "Sento_Agua", P(1.6f, 0.7f, 20.6f), 0.8f, 3f, 20f, true);
        AudioSource clack = BSound(g, "BaldeCae", "Sento_Balde", P(5.15f, 0.4f, 16.88f), 1f, 3f, 30f, true);
        AudioSource faucet = BSound(g, "Canilla", "Sento_Canilla", P(-5.7f, 0.9f, 13.5f), 0.7f, 1f, 12f, true);
        AudioSource amb = BSound(g, "Ambiente", "Sento_Ambiente", P(0f, 2f, 12f), 0.5f, 25f, 50f, false);
        foreach (AudioSource a in new[] { slosh, clack }) if (a != null) { a.loop = false; a.playOnAwake = false; }
        foreach (AudioSource a in new[] { faucet, amb }) if (a != null) { a.loop = true; a.playOnAwake = false; }

        var zone = new GameObject("Sento").AddComponent<SentoZone>();
        zone.transform.SetParent(g, false);
        zone.transform.position = P(0f, 1.5f, 9.5f);
        zone.Setup(new Vector3(13f, 7f, 26.5f), P(0, 0, 0.5f).z, P(0, 0, 9f).z, amb, SentoOrigin.y + F + 0.9f, left,
            follow != null ? follow.transform : null);
        zone.SetupPresence(bather, bathWater, slosh, bucket, clack, faucet, noren);
        return data;
    }

    /// <summary>El agua de la pileta del sentō: clara y celeste, se ve el fondo de azulejo.</summary>
    private static Material SentoWaterMat()
    {
        Material m = BMat("AguaSento", "Agua_Pileta", new Color(0.55f, 0.8f, 0.82f, 0.55f), true, 0.15f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }
}
