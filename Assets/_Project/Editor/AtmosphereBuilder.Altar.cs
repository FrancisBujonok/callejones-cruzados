using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 47: el altarcito de la feria (OfferingAltar), en el hueco de la fila norte, al oeste de la
/// entrada del callejon. Mira al pasillo.
///
/// - Una base de piedra con un estante de madera adelante, una casita con techo a dos aguas, la
///   cuerda con papeles, dos velas con luz y, en el frente de la base, una tabla con la palabra de
///   la feria tallada (el mismo dibujo, Glyph en AtmosphereBuilder.Word.cs).
/// - Las ofrendas de la gente: monedas y frutas en el estante, escondidas hasta que alguien las
///   deja (las tres primeras ya estan).
/// - Lo que puede dejar el jugador: una moneda, el peluche, las mascaras, el pez, la bolita y el
///   papelito, cada uno con su modelo, escondido hasta que lo deja.
///
/// Para moverlo: AltarPos y AltarYaw. Lo arma Callejones > Feria de dia (capitulo 1).
/// </summary>
public static partial class AtmosphereBuilder
{
    /// <summary>Donde va el altar (el hueco de la fila norte va de x = 5 a 11; el callejon, de 7 a 10).</summary>
    private static readonly Vector3 AltarPos = new Vector3(5.75f, 0f, 4.3f);
    /// <summary>180: el frente (el +Z de la malla) mira hacia el pasillo (-Z del mundo).</summary>
    private const float AltarYaw = 180f;

    private static void BuildFairAltar(Transform world, FairMats f)
    {
        Transform g = Group(world, "Altar");
        g.localPosition = AltarPos;
        g.localRotation = Quaternion.Euler(0f, AltarYaw, 0f);

        // 1. El altar (con la paleta de la feria). En la malla, el frente es +Z.
        var d = new MeshDraft();
        d.Box(new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 0.6f), FConcreto);            // base de piedra
        d.Box(new Vector3(0f, 0.03f, 0f), new Vector3(1.0f, 0.06f, 0.7f), FConcreto);          // zocalo
        d.Box(new Vector3(0f, 0.82f, 0.2f), new Vector3(1.0f, 0.04f, 0.24f), FMaderaOscura);  // el estante de adelante
        d.Box(new Vector3(0f, 1.07f, -0.08f), new Vector3(0.56f, 0.46f, 0.4f), FMadera);       // la casita
        d.Box(new Vector3(0f, 1.05f, 0.125f), new Vector3(0.28f, 0.3f, 0.01f), FNegro);        // la puertita (oscura)
        foreach (float sx in new[] { -0.26f, 0.26f })
            d.Box(new Vector3(sx, 1.07f, 0.13f), new Vector3(0.04f, 0.46f, 0.04f), FMaderaOscura); // pilares
        // Techo a dos aguas (dos planos inclinados) con la cumbrera.
        Vector3 ridgeA = new Vector3(-0.38f, 1.48f, -0.08f), ridgeB = new Vector3(0.38f, 1.48f, -0.08f);
        foreach (float side in new[] { 1f, -1f })
        {
            Vector3 eaveA = new Vector3(-0.38f, 1.26f, -0.08f + side * 0.34f), eaveB = new Vector3(0.38f, 1.26f, -0.08f + side * 0.34f);
            Vector3 outward = new Vector3(0f, 0.8f, side * 0.6f);
            if (side > 0) d.Quad(eaveA, eaveB, ridgeB, ridgeA, outward, PaletteUV(FRojo));
            else d.Quad(eaveB, eaveA, ridgeA, ridgeB, outward, PaletteUV(FRojo));
            // Las mismas caras por debajo (el techo se ve desde abajo al agacharse a mirar).
            if (side > 0) d.Quad(ridgeA, ridgeB, eaveB, eaveA, -outward, PaletteUV(FMaderaOscura));
            else d.Quad(ridgeB, ridgeA, eaveA, eaveB, -outward, PaletteUV(FMaderaOscura));
        }
        d.Box(new Vector3(0f, 1.49f, -0.08f), new Vector3(0.8f, 0.04f, 0.05f), FMaderaOscura);  // cumbrera
        d.Box(new Vector3(0f, 1.3f, 0.15f), new Vector3(0.6f, 0.035f, 0.035f), FCrema);        // la cuerda
        foreach (float sx in new[] { -0.14f, 0.14f })
            d.Box(new Vector3(sx, 1.22f, 0.16f), new Vector3(0.05f, 0.12f, 0.005f), FBlanco);  // papeles en zigzag
        d.Box(new Vector3(0f, 0.5f, 0.302f), new Vector3(0.4f, 0.4f, 0.01f), FMadera);         // la tabla del frente
        // Velas.
        foreach (float sx in new[] { -0.42f, 0.42f })
            d.Cylinder(new Vector3(sx, 0.84f, 0.22f), 0.025f, 0.11f, 6, FBlanco);
        FairDraft(g, "Altar", d, f.paleta, true);

        var flames = new MeshDraft();
        foreach (float sx in new[] { -0.42f, 0.42f })
            flames.Box(new Vector3(sx, 0.975f, 0.22f), new Vector3(0.02f, 0.04f, 0.02f), FAmarillo);
        FairDraft(g, "Llamas", flames, f.farolitoAmarillo, false);
        var lightGo = new GameObject("LuzVelas");
        lightGo.transform.SetParent(g, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.25f, 0.55f);
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.72f, 0.42f);
        light.range = 2.2f;
        light.intensity = 0.45f; // mas no: lo que se deja adelante quedaba quemado
        light.shadows = LightShadows.None;

        // La palabra tallada: tinta oscura sobre la tabla (recorte por alfa).
        Texture2D carvedTex = GlyphTexture(WordDir, "Palabra_Tallada", 64, 4, Hex("#2A160C"), 0.1f, false, true, 4701);
        Material carved = Mat("PalabraTallada", Color.white, 0.1f, baseMap: carvedTex);
        Cutout(carved);
        // El Quad se ve desde -Z: con yaw 180 queda mirando hacia el +Z de la malla (el frente).
        MeshRenderer glyph = SignFace(g, "PalabraTallada", new Vector3(0f, 0.5f, 0.31f), new Vector2(0.34f, 0.34f), 180f, carved);
        glyph.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        AddSolid(g, "Altar", new Vector3(0f, 0.6f, 0f), new Vector3(1.0f, 1.2f, 0.7f));

        // 2. Las ofrendas de la gente: monedas y frutas en el estante (y arriba de la base).
        Vector3[] slots =
        {
            new Vector3(-0.36f, 0.84f, 0.2f), new Vector3(0.33f, 0.84f, 0.26f), new Vector3(-0.2f, 0.84f, 0.27f),
            new Vector3(0.22f, 0.84f, 0.17f), new Vector3(-0.3f, 0.8f, -0.2f), new Vector3(0.32f, 0.8f, -0.18f),
            new Vector3(-0.12f, 0.84f, 0.15f), new Vector3(0.38f, 0.8f, 0.02f), new Vector3(-0.38f, 0.8f, 0.0f),
            new Vector3(0.12f, 0.84f, 0.28f),
        };
        var visitors = new GameObject[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            var o = new MeshDraft();
            switch (i % 3)
            {
                case 0: // una moneda acostada
                    o.Cylinder(slots[i], 0.022f, 0.006f, 8, FAmarillo);
                    break;
                case 1: // una mandarina
                    FairBall(o, slots[i] + new Vector3(0f, 0.035f, 0f), 0.035f, FNaranja);
                    o.Box(slots[i] + new Vector3(0f, 0.072f, 0f), new Vector3(0.012f, 0.01f, 0.012f), FVerde);
                    break;
                default: // dos monedas apiladas
                    o.Cylinder(slots[i], 0.022f, 0.006f, 8, FAmarillo);
                    o.Cylinder(slots[i] + new Vector3(0.006f, 0.006f, 0.004f), 0.022f, 0.006f, 8, FAmarillo);
                    break;
            }
            Transform slot = Group(g, "OfrendaGente" + i);
            FairDraft(slot, "Malla", o, f.paleta, false);
            visitors[i] = slot.gameObject;
            slot.gameObject.SetActive(i < 3); // las tres primeras ya estan (OfferingAltar hace lo mismo al empezar)
        }

        // 3. Lo que puede dejar el jugador, adelante en el centro del estante.
        Material items = ItemsMaterial();
        var ids = new[] { "Moneda", "Peluche", "Mascara", "MascaraGato", "Pez", "Bolita", "Papelito" };
        var models = new GameObject[ids.Length];
        Vector3 center = new Vector3(0f, 0.84f, 0.22f);
        for (int i = 0; i < ids.Length; i++)
        {
            Transform t = Group(g, "Ofrenda_" + ids[i]);
            var m = new MeshDraft();
            switch (ids[i])
            {
                case "Moneda": m.Cylinder(center, 0.022f, 0.006f, 8, FAmarillo); break;
                case "Peluche": BearModel(m, center + new Vector3(0f, 0f, -0.03f), 0.8f, BearColor.Marron, 0f); break;
                case "Mascara": MaskModel(m, center + new Vector3(0f, 0.11f, -0.07f), 0.8f, MaskKind.Zorro, 0f); break;
                case "MascaraGato": MaskModel(m, center + new Vector3(0f, 0.11f, -0.07f), 0.8f, MaskKind.Gato, 0f); break;
                case "Pez": FishBagModel(m, center, 0.8f); break;
                case "Bolita": MarbleModel(m, center + new Vector3(0f, 0.022f, 0f), 0.022f); break;
                case "Papelito": NoteModel(m, center + new Vector3(0f, 0.002f, 0f), 15f); break;
            }
            FairDraft(t, "Malla", m, ids[i] == "Moneda" ? f.paleta : items, false);
            models[i] = t.gameObject;
            t.gameObject.SetActive(false); // aparece cuando el jugador lo deja
        }

        // 4. Donde se para el que deja algo, y las campanitas.
        Transform spot = Group(g, "DondeSeDeja");
        spot.localPosition = new Vector3(0f, 0f, 1.15f);
        spot.localRotation = Quaternion.Euler(0f, 180f, 0f); // mirando al altar
        AudioClip[] bells = LoadRealSounds("Campanillas");
        AudioSource bellSource = null;
        if (bells.Length > 0)
        {
            bellSource = NewSource(g, "Campanitas", bells[bells.Length - 1], false, 90);
            bellSource.transform.localPosition = new Vector3(0f, 1.3f, 0.2f);
            bellSource.volume = 0.6f;
            Make3D(bellSource, 1.5f, 12f);
        }

        g.gameObject.AddComponent<OfferingAltar>().Setup(spot, visitors, 3, ids, models, bellSource);
    }
}
