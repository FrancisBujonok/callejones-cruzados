using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Parte de AtmosphereBuilder (Paso 45): el detalle que faltaba en la feria.
///
/// 1) Arboles y plantas (FeriaPlantas.png, con alfa): cada arbol es un tronco con ramas y, en la
///    punta de cada rama, una mata de cartas cruzadas con hojas pintadas (version C de la prueba).
///    Las cartas tienen las normales "de bola" (desde el centro de la mata), asi la luz las sombrea
///    como un volumen y no como planos. Macetas con helecho, hortensia, aspidistra o un arbusto.
///
/// 2) Vidrieras con "habitacion falsa" (shader Callejones/PS1 Interior, FeriaInteriores.png): un
///    solo plano en el vidrio que muestra un local con fondo (almacen, tienda, restaurante o
///    farmacia). Ver PS1Interior.shader.
///
/// 3) Maquinas expendedoras con la vitrina hundida: estantes, latas de verdad (cilindros con su
///    etiqueta), precios y botones, el fondo que brilla y el vidrio con reflejo.
///
/// 4) La fiesta (FeriaFiesta.png): farolitos con kanji (祭, 祝, 夏, 酒), la tela roja y blanca y
///    el taiko del escenario, el telon y el cartel, la placa del arco, y los estantes de mascaras y
///    peluches con su enrejado, su tablero, el cartel de arriba y los precios.
///
/// Las texturas las pinta Herramientas/generar_feria45.py. Si se mueve una celda alla, hay que
/// moverla aca (PlantCells, RoomCells, FiestaCells).
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string FairPlantsTexPath = Root + "/Textures/Feria/FeriaPlantas.png";
    private const string FairInteriorsTexPath = Root + "/Textures/Feria/FeriaInteriores.png";
    private const string FairFiestaTexPath = Root + "/Textures/Feria/FeriaFiesta.png";
    private const string InteriorShaderName = "Callejones/PS1 Interior";

    private static Material fairPlantsMat, fairShowcaseMat, fairGlassMat, fairFiestaMat;
    private static Material[] fairLanternMats;
    private static readonly Dictionary<RoomKind, Material> fairRoomMats = new Dictionary<RoomKind, Material>();

    private enum RoomKind { Almacen, Tienda, Restaurante, Farmacia }

    // Sorteos propios del Paso 45: no le sacan numeros a los sorteos de antes, asi lo demas de la
    // feria (carteles, gente, colores) sale igual que antes de agregar esto.
    private static int fairDetailCounter;
    private static System.Random DetailRng(int salt) => new System.Random(4600 + salt * 7919 + fairDetailCounter++ * 104729);
    private enum LanternDesign { Rojo, Blanco, Amarillo, Sake }

    // Celdas en pixeles (x, y desde arriba a la izquierda, ancho, alto).
    private static readonly Dictionary<string, RectInt> PlantCells = new Dictionary<string, RectInt>
    {
        { "Mata1", new RectInt(0, 0, 64, 64) }, { "Mata2", new RectInt(64, 0, 64, 64) }, { "Mata3", new RectInt(128, 0, 64, 64) },
        { "MataFlor", new RectInt(192, 0, 64, 64) }, { "Helecho", new RectInt(0, 64, 64, 64) }, { "Hortensia", new RectInt(64, 64, 64, 64) },
        { "Arbusto", new RectInt(128, 64, 64, 64) }, { "HojasLargas", new RectInt(192, 64, 64, 64) },
        { "Corteza", new RectInt(0, 128, 32, 64) }, { "CortezaClara", new RectInt(32, 128, 32, 64) },
        { "Terracota", new RectInt(64, 128, 32, 32) }, { "Esmalte", new RectInt(96, 128, 32, 32) },
        { "Cemento", new RectInt(64, 160, 32, 32) }, { "Tierra", new RectInt(96, 160, 32, 32) },
        { "MataGinkgo", new RectInt(128, 128, 64, 64) }, { "MataAlta", new RectInt(192, 128, 64, 64) },
    };
    private static readonly Dictionary<string, RectInt> RoomCells = new Dictionary<string, RectInt>
    {
        { "AlmacenFondo", new RectInt(0, 0, 64, 64) }, { "AlmacenCostado", new RectInt(64, 0, 64, 64) },
        { "AlmacenPiso", new RectInt(128, 0, 64, 64) }, { "AlmacenTecho", new RectInt(192, 0, 64, 64) },
        { "TiendaFondo", new RectInt(256, 0, 64, 64) }, { "TiendaCostado", new RectInt(320, 0, 64, 64) },
        { "TiendaPiso", new RectInt(384, 0, 64, 64) }, { "TiendaTecho", new RectInt(448, 0, 64, 64) },
        { "RestauranteFondo", new RectInt(0, 64, 64, 64) }, { "RestauranteCostado", new RectInt(64, 64, 64, 64) },
        { "RestaurantePiso", new RectInt(128, 64, 64, 64) }, { "RestauranteTecho", new RectInt(192, 64, 64, 64) },
        { "FarmaciaFondo", new RectInt(256, 64, 64, 64) }, { "FarmaciaCostado", new RectInt(320, 64, 64, 64) },
        { "Reflejo", new RectInt(384, 64, 64, 64) }, { "Latas", new RectInt(448, 64, 64, 64) },
        { "Botones", new RectInt(0, 128, 64, 64) }, { "FondoMaquina", new RectInt(64, 128, 64, 64) },
    };
    private static readonly Dictionary<string, RectInt> FiestaCells = new Dictionary<string, RectInt>
    {
        { "FarolRojo", new RectInt(0, 0, 64, 64) }, { "FarolBlanco", new RectInt(64, 0, 64, 64) },
        { "FarolAmarillo", new RectInt(128, 0, 64, 64) }, { "FarolSake", new RectInt(192, 0, 64, 64) },
        { "Kohaku", new RectInt(256, 0, 64, 64) }, { "TaikoPiel", new RectInt(320, 0, 64, 64) },
        { "TaikoCuerpo", new RectInt(384, 0, 64, 64) }, { "Precios", new RectInt(448, 0, 64, 64) },
        { "PlacaArco", new RectInt(0, 64, 256, 64) }, { "CabeceraOmen", new RectInt(256, 64, 128, 32) },
        { "CabeceraKeihin", new RectInt(256, 96, 128, 32) }, { "Enrejado", new RectInt(384, 64, 64, 64) },
        { "Tablero", new RectInt(448, 64, 64, 64) }, { "Telon", new RectInt(0, 128, 256, 128) },
        { "Banderin", new RectInt(256, 128, 256, 32) },
    };

    private static Rect SheetRect(RectInt px, float w, float h)
    {
        float ex = 0.5f / w, ey = 0.5f / h; // medio pixel adentro: que no se cuele la celda de al lado
        return new Rect(px.x / w + ex, 1f - (px.y + px.height) / h + ey, px.width / w - 2f * ex, px.height / h - 2f * ey);
    }
    private static Rect PlantRect(string c) => SheetRect(PlantCells[c], 256f, 256f);
    private static Rect RoomRect(string c) => SheetRect(RoomCells[c], 512f, 256f);
    private static Rect FiestaRect(string c) => SheetRect(FiestaCells[c], 512f, 256f);
    private static Vector4 RoomRectV(string c) { Rect r = RoomRect(c); return new Vector4(r.x, r.y, r.width, r.height); }

    /// <summary>Una franja horizontal de una celda (k = 0 arriba), para precios y botones.</summary>
    private static Rect Strip(Rect r, int k, int count)
    {
        float h = r.height / count;
        return new Rect(r.xMin, r.yMax - (k + 1) * h, r.width, h);
    }

    // ================================================================== materiales

    /// <summary>Lo llama SetupFairAtlas (al armar los materiales de la feria).</summary>
    private static void SetupFairDetail()
    {
        fairPlantsMat = fairShowcaseMat = fairGlassMat = fairFiestaMat = null;
        fairLanternMats = null;
        fairRoomMats.Clear();
        fairDetailCounter = 0;

        Texture2D plants = DetailTexture(FairPlantsTexPath);
        if (plants != null)
        {
            fairPlantsMat = Mat("FeriaPlantas", Color.white, 0.05f, baseMap: plants);
            Cutout(fairPlantsMat);
        }

        Texture2D rooms = DetailTexture(FairInteriorsTexPath);
        if (rooms != null)
        {
            // La vitrina se ve prendida, pero sin quemarse cuando ademas le da el sol.
            fairShowcaseMat = Mat("FeriaVitrinaMaquina", new Color(0.8f, 0.8f, 0.8f), 0.2f, 0f, null, Color.white * 0.42f, rooms, rooms);
            fairGlassMat = Mat("FeriaVidrio", new Color(0.92f, 0.96f, 1f, 0.7f), 0.85f, 0f, new Color(0.5f, 0.5f, 0.5f), null, rooms);
            Transparent(fairGlassMat);
            Shader interior = Shader.Find(InteriorShaderName);
            if (interior != null)
            {
                fairRoomMats[RoomKind.Almacen] = RoomMat("FeriaHabitacionAlmacen", interior, rooms, "Almacen", "Almacen", 4.5f, 1.15f);
                fairRoomMats[RoomKind.Tienda] = RoomMat("FeriaHabitacionTienda", interior, rooms, "Tienda", "Tienda", 3.2f, 1.0f);
                fairRoomMats[RoomKind.Restaurante] = RoomMat("FeriaHabitacionRestaurante", interior, rooms, "Restaurante", "Restaurante", 3.6f, 0.95f);
                fairRoomMats[RoomKind.Farmacia] = RoomMat("FeriaHabitacionFarmacia", interior, rooms, "Farmacia", "Almacen", 3.2f, 1.15f);
            }
            else Debug.LogWarning("[Callejones] Falta el shader " + InteriorShaderName + " (Shaders/PS1Interior.shader).");
        }

        Texture2D fiesta = DetailTexture(FairFiestaTexPath);
        if (fiesta != null)
        {
            fairFiestaMat = Mat("FeriaFiesta", Color.white, 0.15f, baseMap: fiesta);
            fairLanternMats = new[]
            {
                LanternMat("FarolitoKanjiRojo", fiesta, "FarolRojo", 1.0f),
                LanternMat("FarolitoKanjiBlanco", fiesta, "FarolBlanco", 0.95f),
                LanternMat("FarolitoKanjiAmarillo", fiesta, "FarolAmarillo", 1.05f),
                LanternMat("FarolitoKanjiSake", fiesta, "FarolSake", 0.9f),
            };
            BuildFairLanternMesh(GetOrCreateMesh("FeriaChochin"));
        }
    }

    private static Texture2D DetailTexture(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter ti))
        {
            Debug.LogWarning("[Callejones] Falta " + path + ". Corre Herramientas/generar_feria45.py.");
            return null;
        }
        // Pixeles duros, con mipmaps (que de lejos no titile) y sin comprimir (los colores pintados).
        if (ti.filterMode != FilterMode.Point || !ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed
            || ti.wrapMode != TextureWrapMode.Clamp || !ti.alphaIsTransparency)
        {
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Recorte por alfa y las dos caras (las cartas de hojas se ven de los dos lados).</summary>
    private static void Cutout(Material m)
    {
        m.SetFloat("_AlphaClip", 1f);
        m.SetFloat("_Cutoff", 0.5f);
        m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 0f);
        m.renderQueue = (int)RenderQueue.AlphaTest;
        m.SetOverrideTag("RenderType", "TransparentCutout");
        EditorUtility.SetDirty(m);
    }

    /// <summary>Transparente (el vidrio): mezcla por alfa y no escribe profundidad.</summary>
    private static void Transparent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        EditorUtility.SetDirty(m);
    }

    private static Material RoomMat(string name, Shader shader, Texture2D tex, string walls, string floors, float depth, float bright)
    {
        string path = MaterialsDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != shader) m.shader = shader;
        m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Depth", depth);
        m.SetFloat("_Bright", bright);
        m.SetFloat("_Reflect", 0.6f);
        m.SetVector("_BackRect", RoomRectV(walls + "Fondo"));
        m.SetVector("_SideRect", RoomRectV(walls + "Costado"));
        m.SetVector("_FloorRect", RoomRectV(floors + "Piso"));
        m.SetVector("_CeilRect", RoomRectV(floors + "Techo"));
        m.SetVector("_GlassRect", RoomRectV("Reflejo"));
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>
    /// Un farolito con kanji: toda la hoja FeriaFiesta, corrida a su celda con el tiling y el
    /// offset del material (la malla FeriaChochin va de 0 a 1). Brilla con su propio papel.
    /// </summary>
    private static Material LanternMat(string name, Texture2D sheet, string cell, float glow)
    {
        Material m = Mat(name, Color.white, 0.2f, 0f, null, Color.white * glow, sheet, sheet);
        Rect r = FiestaRect(cell);
        m.SetTextureScale("_BaseMap", r.size);
        m.SetTextureOffset("_BaseMap", r.position);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>
    /// El mismo farolito (ChochinProfile), con UV: u da una vuelta (el kanji esta pintado dos veces,
    /// adelante y atras) y v baja por el perfil; las tapas toman las bandas negras de los extremos.
    /// </summary>
    private static void BuildFairLanternMesh(Mesh mesh)
    {
        Vector2[] prof = ChochinProfile;
        const int sides = 8;
        float total = 0f;
        var acc = new float[prof.Length];
        for (int i = 1; i < prof.Length; i++) { total += Vector2.Distance(prof[i], prof[i - 1]); acc[i] = total; }
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int s = 0; s < sides; s++)
        {
            float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
            var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            float u0 = s / (float)sides, u1 = (s + 1) / (float)sides; // crece hacia la derecha de quien mira: el kanji no queda espejado
            for (int i = 0; i < prof.Length - 1; i++)
            {
                Vector2 p = prof[i], q = prof[i + 1];
                float v0 = 1f - acc[i] / total, v1 = 1f - acc[i + 1] / total;
                int first = v.Count;
                AddQuad(v, n, t, d0 * p.x + Vector3.up * p.y, d1 * p.x + Vector3.up * p.y, d1 * q.x + Vector3.up * q.y, d0 * q.x + Vector3.up * q.y, (d0 + d1).normalized);
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u1, v0)); uv.Add(new Vector2(u1, v1)); uv.Add(new Vector2(u0, v1));
            }
            Vector2 top = prof[0], bottom = prof[prof.Length - 1];
            AddTriangle(v, n, t, Vector3.up * top.y, d0 * top.x + Vector3.up * top.y, d1 * top.x + Vector3.up * top.y, Vector3.up);
            uv.Add(new Vector2(0.5f, 0.985f)); uv.Add(new Vector2(u0, 0.95f)); uv.Add(new Vector2(u1, 0.95f));
            AddTriangle(v, n, t, Vector3.up * bottom.y, d0 * bottom.x + Vector3.up * bottom.y, d1 * bottom.x + Vector3.up * bottom.y, Vector3.down);
            uv.Add(new Vector2(0.5f, 0.015f)); uv.Add(new Vector2(u0, 0.05f)); uv.Add(new Vector2(u1, 0.05f));
        }
        Apply(mesh, v, n, t, uv);
    }

    /// <summary>
    /// Farolitos en las posiciones dadas, con el diseño que toca (o los lisos de antes si faltan
    /// las texturas). 'fallback' es el material liso de ese color.
    /// </summary>
    private static void FairLanterns(Transform parent, string name, List<Matrix4x4> where, LanternDesign design, Material fallback)
    {
        if (where.Count == 0) return;
        if (fairLanternMats != null) CombinedChild(parent, name, GetOrCreateMesh("FeriaChochin"), where, fairLanternMats[(int)design]);
        else CombinedChild(parent, name, GetOrCreateMesh("Chochin"), where, fallback);
    }

    // ================================================================== piezas con textura

    /// <summary>Caja con un rectangulo de UV por cara: +Z, -Z, +X, -X, +Y, -Y (en el espacio de la caja).</summary>
    private static void RectBox(MeshDraft d, Vector3 c, Vector3 s, Quaternion q, Rect[] r)
    {
        Vector3 h = s * 0.5f;
        Vector3[] nrm = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
        Vector3[] rgt = { Vector3.left, Vector3.right, Vector3.forward, Vector3.back, Vector3.right, Vector3.right };
        Vector3[] up = { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.forward, Vector3.back };
        for (int f = 0; f < 6; f++)
        {
            Vector3 N = q * Vector3.Scale(nrm[f], h), Rr = q * Vector3.Scale(rgt[f], h), U = q * Vector3.Scale(up[f], h);
            ObjQuad(d, c + N - Rr - U, c + N + Rr - U, c + N + Rr + U, c + N - Rr + U, q * nrm[f], r[f]);
        }
    }

    /// <summary>
    /// Tubo de 'a' a 'b' (puede afinarse), con la textura dando 'turns' vueltas. 'phase' corre la
    /// textura: con 0.5 el medio de la celda queda mirando a -Z (el frente de una lata).
    /// </summary>
    private static void RectTube(MeshDraft d, Vector3 a, Vector3 b, float ra, float rb, int sides, Rect r, float turns = 1f, float phase = 0f)
    {
        Vector3 ax = (b - a).normalized;
        Vector3 side = Vector3.Cross(ax, Mathf.Abs(ax.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        Vector3 up2 = Vector3.Cross(side, ax);
        for (int k = 0; k < sides; k++)
        {
            float a0 = k * Mathf.PI * 2f / sides, a1 = (k + 1) * Mathf.PI * 2f / sides;
            Vector3 d0 = side * Mathf.Cos(a0) + up2 * Mathf.Sin(a0), d1 = side * Mathf.Cos(a1) + up2 * Mathf.Sin(a1);
            float u0 = (k * turns / sides + phase) % 1f, u1 = u0 + turns / sides;
            var sub = new Rect(r.xMin + u0 * r.width, r.yMin, (u1 - u0) * r.width, r.height);
            ObjQuad(d, a + d0 * ra, a + d1 * ra, b + d1 * rb, b + d0 * rb, (d0 + d1).normalized, sub);
        }
    }

    /// <summary>Disco (la piel del taiko): la celda entera, recortada en circulo.</summary>
    private static void RectDisc(MeshDraft d, Vector3 c, Vector3 normal, float radius, int sides, Rect r)
    {
        Vector3 side = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        Vector3 up2 = Vector3.Cross(side, normal);
        for (int k = 0; k < sides; k++)
        {
            float a0 = k * Mathf.PI * 2f / sides, a1 = (k + 1) * Mathf.PI * 2f / sides;
            Vector3 p0 = c + (side * Mathf.Cos(a0) + up2 * Mathf.Sin(a0)) * radius, p1 = c + (side * Mathf.Cos(a1) + up2 * Mathf.Sin(a1)) * radius;
            int first = d.v.Count;
            AddTriangle(d.v, d.n, d.t, c, p0, p1, normal);
            d.uv.Add(r.center);
            d.uv.Add(new Vector2(r.center.x + Mathf.Cos(a0) * r.width * 0.5f, r.center.y + Mathf.Sin(a0) * r.height * 0.5f));
            d.uv.Add(new Vector2(r.center.x + Mathf.Cos(a1) * r.width * 0.5f, r.center.y + Mathf.Sin(a1) * r.height * 0.5f));
            for (int i = first; i < d.v.Count; i++) d.c.Add(FairNoWindow);
        }
    }

    // ================================================================== arboles y plantas

    private static readonly string[] StreetTreeLeaves = { "Mata1", "Mata2", "Mata3" };
    private static readonly string[] ParkTreeLeaves = { "Mata1", "Mata2", "Mata3", "MataFlor" };

    /// <summary>
    /// Una carta de hojas: plano de w x h centrado en 'c', girado por 'q', con las normales "de bola"
    /// desde 'center' (y un poco hacia arriba), asi la luz la sombrea como parte de un volumen.
    /// </summary>
    private static void LeafCard(MeshDraft d, Vector3 c, float w, float h, Quaternion q, Rect r, Vector3 center, bool flip = false)
    {
        Vector3 R = q * Vector3.right * (w * 0.5f), U = q * Vector3.up * (h * 0.5f);
        int first = d.v.Count;
        if (flip) r = new Rect(r.xMax, r.yMin, -r.width, r.height);
        ObjQuad(d, c - R - U, c + R - U, c + R + U, c - R + U, q * Vector3.back, r);
        for (int i = first; i < d.v.Count; i++) d.n[i] = ((d.v[i] - center).normalized + Vector3.up * 0.5f).normalized;
    }

    /// <summary>Una mata: tres cartas cruzadas (cada 60 grados) y una acostada arriba.</summary>
    private static void LeafCluster(MeshDraft d, Vector3 c, float size, Rect r, System.Random rng)
    {
        Vector3 center = c - Vector3.up * size * 0.35f;
        float yaw0 = (float)rng.NextDouble() * 60f;
        for (int k = 0; k < 3; k++)
        {
            Quaternion q = Quaternion.Euler((float)rng.NextDouble() * 16f - 8f, yaw0 + k * 60f, (float)rng.NextDouble() * 10f - 5f);
            LeafCard(d, c, size * 2f, size * 2f, q, r, center, k == 1);
        }
        LeafCard(d, c + Vector3.up * size * 0.22f, size * 1.6f, size * 1.6f, Quaternion.Euler(90f, yaw0, 0f), r, center);
    }

    /// <summary>
    /// Arbol (version C): tronco que se afina, cinco ramas que salen hacia arriba y afuera, y en la
    /// punta de cada rama (y arriba del tronco) una mata de cartas. 'scale' 1 = unos 4.6 m.
    /// </summary>
    private static void FairTree(MeshDraft d, Vector3 foot, float scale, System.Random rng, string[] leaves)
    {
        Rect bark = PlantRect(rng.NextDouble() < 0.3 ? "CortezaClara" : "Corteza");
        float s = scale;
        Vector3 top = foot + new Vector3((float)rng.NextDouble() * 0.3f - 0.15f, 3.75f * s, (float)rng.NextDouble() * 0.3f - 0.15f);
        RectTube(d, foot, foot + Vector3.up * 2.35f * s, 0.16f * s, 0.11f * s, 6, bark, 2f);
        RectTube(d, foot + Vector3.up * 2.3f * s, top, 0.11f * s, 0.05f * s, 5, bark);
        var tips = new List<Vector3> { top + Vector3.up * 0.15f * s };
        float yaw = (float)rng.NextDouble() * 360f;
        int branches = 5;
        for (int k = 0; k < branches; k++)
        {
            float a = (yaw + k * 360f / branches + (float)rng.NextDouble() * 30f) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), 0.85f + (float)rng.NextDouble() * 0.35f, Mathf.Sin(a)).normalized;
            Vector3 start = foot + Vector3.up * (1.75f + k * 0.14f + (float)rng.NextDouble() * 0.2f) * s;
            Vector3 end = start + dir * (1.15f + (float)rng.NextDouble() * 0.35f) * s;
            RectTube(d, start, end, 0.07f * s, 0.035f * s, 5, bark);
            tips.Add(end + Vector3.up * 0.15f * s);
        }
        foreach (Vector3 tip in tips)
        {
            Rect r = PlantRect(leaves[rng.Next(leaves.Length)]);
            LeafCluster(d, tip, (0.78f + (float)rng.NextDouble() * 0.2f) * s, r, rng);
        }
    }

    /// <summary>
    /// Una maceta redonda con su planta. kind: 0 helecho en terracota, 1 hortensia en maceta
    /// esmaltada, 2 aspidistra en terracota, 3 arbusto en maceta de cemento (cuadrada).
    /// </summary>
    private static void FairPot(MeshDraft d, Vector3 foot, int kind, float scale, System.Random rng)
    {
        float s = scale;
        if (kind == 3)
        {
            Rect cem = PlantRect("Cemento");
            RectBox(d, foot + Vector3.up * 0.3f * s, new Vector3(0.8f, 0.6f, 0.6f) * s, Quaternion.identity, new[] { cem, cem, cem, cem, PlantRect("Tierra"), cem });
            Rect bush = PlantRect("Arbusto");
            Vector3 bc = foot + Vector3.up * 0.88f * s;
            for (int k = 0; k < 3; k++)
                LeafCard(d, bc, 0.95f * s, 0.6f * s, Quaternion.Euler(0f, k * 60f + 15f, 0f), bush, bc - Vector3.up * 0.35f * s, k == 1);
            return;
        }
        Rect pot = PlantRect(kind == 1 ? "Esmalte" : "Terracota");
        RectTube(d, foot, foot + Vector3.up * 0.5f * s, 0.22f * s, 0.29f * s, 8, pot);
        ObjQuad(d, foot + new Vector3(-0.25f, 0.46f, -0.25f) * s, foot + new Vector3(0.25f, 0.46f, -0.25f) * s,
            foot + new Vector3(0.25f, 0.46f, 0.25f) * s, foot + new Vector3(-0.25f, 0.46f, 0.25f) * s, Vector3.up, PlantRect("Tierra"));
        string plant = kind == 0 ? "Helecho" : kind == 1 ? "Hortensia" : "HojasLargas";
        float size = (kind == 1 ? 0.8f : 0.85f) * s;
        Vector3 c = foot + Vector3.up * (0.46f * s + size * 0.5f);
        float yaw0 = (float)rng.NextDouble() * 60f;
        for (int k = 0; k < 3; k++)
            LeafCard(d, c, size, size, Quaternion.Euler(0f, yaw0 + k * 60f, 0f), PlantRect(plant), c - Vector3.up * size * 0.45f, k == 1);
    }

    // ================================================================== vidrieras (habitacion falsa)

    /// <summary>
    /// El vidrio de una vidriera con su local adentro. Esquinas vistas de afuera (abajo-izq, abajo-der,
    /// arriba-der, arriba-izq). 'sill': cuanto mas abajo del vidrio esta el piso del local; 'above':
    /// cuanto mas arriba del vidrio esta el techo.
    /// </summary>
    private static void WindowRoom(Transform parent, string name, Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector3 outward,
        float sill, float above, RoomKind kind, int seed)
    {
        if (!fairRoomMats.TryGetValue(kind, out Material mat)) return;
        float w = Vector3.Distance(bl, br), h = Vector3.Distance(bl, tl);
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        AddQuad(v, n, t, bl, br, tr, tl, outward);
        var uv = new List<Vector2> { new Vector2(0f, 0f), new Vector2(w, 0f), new Vector2(w, h), new Vector2(0f, h) };
        float s = (seed * 0.6180339f) % 1f;
        var room = new Vector4(w, h + sill + above, sill, s);
        var uv1 = new List<Vector4> { room, room, room, room };
        var mesh = new Mesh { name = parent.name + "_" + name };
        Apply(mesh, v, n, t, uv);
        mesh.SetUVs(1, uv1);
        mesh.RecalculateTangents();
        GameObject go = MeshChild(parent, name, mesh, mat, Vector3.zero);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ================================================================== maquinas expendedoras

    /// <summary>
    /// Maquina de bebidas (version A): el cuerpo con su textura (FeriaObjetos), la vitrina hundida
    /// 24 cm con tres estantes de seis latas, la tira de precios y botones de cada estante, el fondo
    /// que brilla y el vidrio con reflejo. 'foot': centro de la base; con yaw 0 el frente mira a -Z.
    /// </summary>
    private static void FairVendingMachine(MeshDraft body, MeshDraft show, MeshDraft glass, Vector3 foot, float yaw, System.Random rng)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f), qb = Quaternion.Euler(0f, 180f + yaw, 0f);
        Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z);
        const float zf = -0.375f, depth = 0.24f, y0 = 0.86f, y1 = 1.64f, hw = 0.42f;
        Rect front = ObjRect("MaquinaFrente"), side = ObjRect("MaquinaCostado");
        var low = new Rect(front.x, front.y, front.width, front.height * (y0 / 1.9f));
        var high = new Rect(front.x, front.y + front.height * (y1 / 1.9f), front.width, front.height * (1f - y1 / 1.9f));
        RectBox(body, P(0f, y0 * 0.5f, 0f), new Vector3(0.98f, y0, 0.75f), qb, new[] { low, side, side, side, side, side });
        RectBox(body, P(0f, (y1 + 1.9f) * 0.5f, 0f), new Vector3(0.98f, 1.9f - y1, 0.75f), qb, new[] { high, side, side, side, side, side });
        foreach (float sx in new[] { -1f, 1f })
            RectBox(body, P(sx * (hw + 0.035f), (y0 + y1) * 0.5f, 0f), new Vector3(0.07f, y1 - y0, 0.75f), qb, new[] { side, side, side, side, side, side });
        RectBox(body, P(0f, (y0 + y1) * 0.5f, (zf + depth + 0.375f) * 0.5f), new Vector3(hw * 2f, y1 - y0, 0.375f - zf - depth), qb,
            new[] { side, side, side, side, side, side });

        Rect back = RoomRect("FondoMaquina"), cans = RoomRect("Latas"), buttons = RoomRect("Botones");
        Vector3 inward = q * Vector3.forward, outward = -inward;
        float zb = zf + depth;
        ObjQuad(show, P(-hw, y0, zb), P(hw, y0, zb), P(hw, y1, zb), P(-hw, y1, zb), outward, back);
        // costados y techo de la vitrina, del blanco del fondo
        Rect white = new Rect(back.x, back.y + back.height * 0.2f, back.width, back.height * 0.6f);
        ObjQuad(show, P(-hw, y0, zf), P(-hw, y0, zb), P(-hw, y1, zb), P(-hw, y1, zf), q * Vector3.right, white);
        ObjQuad(show, P(hw, y0, zb), P(hw, y0, zf), P(hw, y1, zf), P(hw, y1, zb), q * Vector3.left, white);
        ObjQuad(show, P(-hw, y1, zf), P(hw, y1, zf), P(hw, y1, zb), P(-hw, y1, zb), q * Vector3.down, white);
        int flavor = rng.Next(8);
        for (int f = 0; f < 3; f++)
        {
            float y = y0 + 0.02f + f * 0.25f;
            RectBox(show, P(0f, y, zf + depth * 0.5f), new Vector3(hw * 2f, 0.015f, depth), qb, new[] { white, white, white, white, white, white });
            ObjQuad(show, P(-hw, y - 0.006f, zf + 0.004f), P(hw, y - 0.006f, zf + 0.004f), P(hw, y + 0.052f, zf + 0.004f), P(-hw, y + 0.052f, zf + 0.004f),
                outward, Strip(buttons, (f + rng.Next(2)) % 4, 4));
            for (int c = 0; c < 6; c++)
            {
                int k = (flavor + c + f * 3) % 8;
                var lr = new Rect(cans.x + (k % 4) * cans.width / 4f, cans.y + (1 - k / 4) * cans.height / 2f, cans.width / 4f, cans.height / 2f);
                Vector3 bc = P(-0.35f + c * 0.14f, y + 0.06f, zf + depth * 0.5f);
                // El medio de la etiqueta (el nombre) mirando al frente.
                RectTube(show, bc, bc + Vector3.up * 0.15f, 0.042f, 0.042f, 6, lr, 1f, 0.5f);
            }
        }
        ObjQuad(glass, P(-hw, y0, zf - 0.004f), P(hw, y0, zf - 0.004f), P(hw, y1, zf - 0.004f), P(-hw, y1, zf - 0.004f), outward, RoomRect("Reflejo"));
    }

    /// <summary>Las tres mallas de las maquinas (cuerpo, vitrina y vidrio) bajo 'parent'.</summary>
    private static void FairVendingFlush(Transform parent, string name, MeshDraft body, MeshDraft show, MeshDraft glass)
    {
        FairDraft(parent, name, body, fairObjectsMat, true);
        FairDraft(parent, name + "Vitrina", show, fairShowcaseMat, false);
        FairDraft(parent, name + "Vidrio", glass, fairGlassMat, false);
    }

    private static bool VendingReady => fairObjectsMat != null && fairShowcaseMat != null && fairGlassMat != null;

    // ================================================================== estantes de los puestos

    /// <summary>
    /// Lo de la fiesta en cada puesto: el enrejado y los precios de las mascaras, el tablero, los
    /// precios y el cartel de los peluches. Espacio local del puesto (frente en z = 0 mirando a +Z).
    /// </summary>
    private static void StallFiesta(Transform t, int type)
    {
        if (fairFiestaMat == null) return;
        var d = new MeshDraft();
        Rect tags = FiestaRect("Precios");
        if (type == 3)
        {
            Rect lattice = FiestaRect("Enrejado");
            // Enrejado en tres paneles (la textura es de un metro), delante de la lona.
            for (int k = 0; k < 3; k++) FrontQuad(d, -0.92f + k * 0.92f, 0.92f, 1.06f, 2.22f, -1.975f, lattice);
            for (int k = 0; k < 10; k++)
            {
                float x = -1.15f + (k % 5) * 0.58f, y = (k < 5 ? 1.92f : 1.37f) - 0.24f;
                FrontQuad(d, x, 0.16f, y, y + 0.05f, -1.955f, Strip(tags, k == 2 ? 2 : (k % 3 == 0 ? 1 : 0), 4));
            }
            CounterHeader(d, FiestaRect("CabeceraOmen"));
        }
        else if (type == 2)
        {
            Rect board = FiestaRect("Tablero");
            for (int k = 0; k < 3; k++) FrontQuad(d, -0.92f + k * 0.92f, 0.92f, 1.08f, 2.05f, -1.975f, board);
            for (int k = 0; k < 8; k++)
            {
                float x = -1.1f + (k % 4) * 0.7f, y = (k < 4 ? 1.25f : 1.7f) - 0.075f;
                FrontQuad(d, x, 0.18f, y, y + 0.055f, -1.698f, Strip(tags, k == 5 ? 3 : (k % 2 == 0 ? 1 : 2), 4));
            }
            CounterHeader(d, FiestaRect("CabeceraKeihin"));
        }
        else return;
        FairDraft(t, "Estante", d, fairFiestaMat, false);
    }

    /// <summary>
    /// Cuadrado que mira a +Z (hacia la gente, en el espacio del puesto), centrado en x, de ancho w.
    /// Visto de adelante la derecha es -X: por eso la esquina de abajo a la izquierda va en +X.
    /// </summary>
    private static void FrontQuad(MeshDraft d, float x, float w, float y0, float y1, float z, Rect r)
    {
        float h = w * 0.5f;
        ObjQuad(d, new Vector3(x + h, y0, z), new Vector3(x - h, y0, z), new Vector3(x - h, y1, z), new Vector3(x + h, y1, z), Vector3.forward, r);
    }

    /// <summary>
    /// El cartel del puesto ("お面", "景品") clavado en el frente del mostrador: arriba, contra la
    /// lona, lo tapaba el cartel colgado del toldo.
    /// </summary>
    private static void CounterHeader(MeshDraft d, Rect r) => FrontQuad(d, 0f, 0.92f, 0.52f, 0.75f, -0.043f, r);

    // ================================================================== escenario y arco

    /// <summary>
    /// Lo de la fiesta en el escenario: la tela roja y blanca alrededor de la tarima, el telon, el
    /// cartel colgado, los dos taiko con su piel y su cuerpo, y una fila de farolitos.
    /// </summary>
    private static void StageFiesta(Transform g, float x0, float x1, float z0, float z1, Mats m, FairMats f)
    {
        var d = new MeshDraft();
        Rect kohaku = FiestaRect("Kohaku");
        const float yb = 0.02f, yt = 0.49f;
        // Adelante (mirando a -X) y los dos costados, en tramos de un metro.
        for (float z = z0; z < z1 - 0.01f; z += 1f)
        {
            float za = z, zb = Mathf.Min(z + 1f, z1), cut = (zb - za);
            var r = new Rect(kohaku.x, kohaku.y, kohaku.width * cut, kohaku.height);
            ObjQuad(d, new Vector3(x0 - 0.012f, yb, zb), new Vector3(x0 - 0.012f, yb, za), new Vector3(x0 - 0.012f, yt, za), new Vector3(x0 - 0.012f, yt, zb), Vector3.left, r);
        }
        foreach (float zs in new[] { z0, z1 })
        {
            float sgn = zs == z0 ? -1f : 1f;
            for (float x = x0; x < x1 - 0.01f; x += 1f)
            {
                float xa = x, xb = Mathf.Min(x + 1f, x1);
                var r = new Rect(kohaku.x, kohaku.y, kohaku.width * (xb - xa), kohaku.height);
                Vector3 a = new Vector3(xa, yb, zs + sgn * 0.012f), b = new Vector3(xb, yb, zs + sgn * 0.012f);
                if (sgn < 0) ObjQuad(d, a, b, b + Vector3.up * (yt - yb), a + Vector3.up * (yt - yb), Vector3.back, r);
                else ObjQuad(d, b, a, a + Vector3.up * (yt - yb), b + Vector3.up * (yt - yb), Vector3.forward, r);
            }
        }
        float zc = (z0 + z1) * 0.5f;
        // Telon (mirando a -X, hacia la gente).
        Rect telon = FiestaRect("Telon");
        float xt = x1 - 0.17f;
        ObjQuad(d, new Vector3(xt, 0.95f, zc + 2.0f), new Vector3(xt, 0.95f, zc - 2.0f), new Vector3(xt, 3.05f, zc - 2.0f), new Vector3(xt, 3.05f, zc + 2.0f), Vector3.left, telon);
        // El cartel colgado del borde del toldo.
        Rect banner = FiestaRect("Banderin");
        ObjQuad(d, new Vector3(x0 - 0.02f, 2.92f, zc + 1.5f), new Vector3(x0 - 0.02f, 2.92f, zc - 1.5f), new Vector3(x0 - 0.02f, 3.3f, zc - 1.5f), new Vector3(x0 - 0.02f, 3.3f, zc + 1.5f), Vector3.left, banner);
        ObjQuad(d, new Vector3(x0 - 0.03f, 2.92f, zc - 1.5f), new Vector3(x0 - 0.03f, 2.92f, zc + 1.5f), new Vector3(x0 - 0.03f, 3.3f, zc + 1.5f), new Vector3(x0 - 0.03f, 3.3f, zc - 1.5f), Vector3.right, banner);
        // Taiko grande, acostado sobre su soporte, con la piel hacia la gente; y uno chico parado.
        Rect skin = FiestaRect("TaikoPiel"), drum = FiestaRect("TaikoCuerpo");
        var big = new Vector3(30.8f, 1.22f, zc);
        RectTube(d, big + Vector3.left * 0.3f, big + Vector3.right * 0.3f, 0.42f, 0.42f, 12, drum, 2f);
        RectDisc(d, big + Vector3.left * 0.3f, Vector3.left, 0.42f, 12, skin);
        RectDisc(d, big + Vector3.right * 0.3f, Vector3.right, 0.42f, 12, skin);
        var small = new Vector3(32.2f, 0.5f, zc + 1.2f);
        RectTube(d, small, small + Vector3.up * 0.4f, 0.25f, 0.25f, 10, drum, 1f);
        RectDisc(d, small + Vector3.up * 0.4f, Vector3.up, 0.25f, 10, skin);
        FairDraft(g, "Fiesta", d, fairFiestaMat, true);

        // Farolitos a lo largo del borde del toldo.
        var reds = new List<Matrix4x4>(); var whites = new List<Matrix4x4>();
        for (int k = 0; k < 7; k++)
        {
            var p = new Vector3(x0 + 0.15f, 2.45f, z0 + 0.3f + k * (z1 - z0 - 0.6f) / 6f);
            (k % 2 == 0 ? reds : whites).Add(Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * 0.85f));
        }
        FairLanterns(g, "FarolitosRojos", reds, LanternDesign.Rojo, m.farolTela);
        FairLanterns(g, "FarolitosBlancos", whites, LanternDesign.Blanco, f.farolitoBlanco);
    }

    /// <summary>La placa del arco (las dos caras) y una fila de farolitos colgando de la viga baja.</summary>
    private static void GateFiesta(Transform g, float x, float zc, float span, Mats m, FairMats f)
    {
        var d = new MeshDraft();
        Rect plate = FiestaRect("PlacaArco");
        const float w = 1.05f, y0 = 4.08f, y1 = 4.58f;
        ObjQuad(d, new Vector3(x - 0.101f, y0, zc + w), new Vector3(x - 0.101f, y0, zc - w), new Vector3(x - 0.101f, y1, zc - w), new Vector3(x - 0.101f, y1, zc + w), Vector3.left, plate);
        ObjQuad(d, new Vector3(x + 0.101f, y0, zc - w), new Vector3(x + 0.101f, y0, zc + w), new Vector3(x + 0.101f, y1, zc + w), new Vector3(x + 0.101f, y1, zc - w), Vector3.right, plate);
        FairDraft(g, "Placa", d, fairFiestaMat, false);
        var reds = new List<Matrix4x4>(); var yellows = new List<Matrix4x4>();
        for (int k = 0; k < 6; k++)
        {
            float z = zc - span * 0.5f + 0.75f + k * (span - 1.5f) / 5f;
            if (Mathf.Abs(z - zc) < 1.15f) continue; // debajo de la placa no
            (k % 2 == 0 ? reds : yellows).Add(Matrix4x4.TRS(new Vector3(x, 3.45f, z), Quaternion.identity, Vector3.one * 0.8f));
        }
        FairLanterns(g, "FarolitosArcoRojos", reds, LanternDesign.Rojo, m.farolTela);
        FairLanterns(g, "FarolitosArcoAmarillos", yellows, LanternDesign.Amarillo, f.farolitoAmarillo);
    }
}
