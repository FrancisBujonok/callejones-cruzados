using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Parte de AtmosphereBuilder: lo que se ve en la feria (Paso 32). Lo usa AtmosphereBuilder.Fair.cs.
///
/// Casi todo se dibuja con MeshDraft (como los detalles de los edificios) y una paleta propia,
/// FeriaPaleta.png: 16 colores en cuadritos, cada cara apunta a uno. Asi un puesto entero es una
/// o dos mallas. Las mallas de la feria se guardan DENTRO de la escena (no son archivos), salvo las
/// de los edificios, que arma BuildBuildingSide como siempre.
///
/// Puestos (BuildStall): mostrador, mesa de atras, cuatro postes, toldo a rayas, cartel, bombitas y
/// la mercaderia segun el tipo: comida, frutas, juguetes, mascaras, peces, tiro al blanco,
/// farolitos, bebidas y la adivina (uno solo, al lado del callejon).
///
/// Paso 44: la paleta tiene texturas (FeriaAtlas: madera, metal, tela...) y cada puesto suma objetos
/// con textura propia (StallObjects, en AtmosphereBuilder.FairAtlas.cs).
/// </summary>
public static partial class AtmosphereBuilder
{
    private class FairMats
    {
        public Material paleta, baldosa, asfalto, pintura, revoque, farola, farolitoBlanco, farolitoAmarillo;
        public Material agua, arco, escenario, bola;
        public Material[] toldos;
        public readonly List<Material> carteles = new List<Material>();  // horizontales (H5): los puestos
        public readonly List<Material> afiches = new List<Material>();   // afiches de locales (K)
        public readonly List<Material> nobori = new List<Material>();    // verticales (V5): los nobori
        public Material gatoBuscado;                                     // SE BUSCA / MANCHAS
        public readonly List<Material> avisos = new List<Material>();    // Paso 36: H5 de "no mires atras" (lo raro)
    }

    // Colores de FeriaPaleta.png (cuadritos de 4 x 4 pixeles, en el orden de PaletteUV).
    private const int FRojo = 0, FBlanco = 1, FAzul = 2, FAmarillo = 3, FVerde = 4, FNaranja = 5, FRosa = 6,
        FMadera = 7, FMaderaOscura = 8, FMetal = 9, FPlasticoAzul = 10, FNegro = 11, FCrema = 12, FVioleta = 13,
        FVerdeClaro = 14, FConcreto = 15;
    private static readonly string[] FairPaletteHex =
    {
        "#B8301E", "#E8E2D0", "#2F5A8A", "#E0B040", "#4A7A40", "#D86A28", "#D88AA0", "#8A5A34",
        "#4A2E1C", "#5A5A5A", "#3A6ABA", "#141010", "#D8C8A0", "#5A3A6A", "#8AB040", "#9A948A",
    };
    private static readonly Color FairNoWindow = new Color(0f, 0f, 0f, 1f);

    // Lo llenan los puestos; lo usan el sonido, la gente (Paso 33) y las marcas.
    private static readonly List<Vector3> FairVendorSpots = new List<Vector3>();
    private struct StallInfo { public Vector3 pos; public float yaw; public int type; public Vector3 vendor; public bool game; }
    // Paso 36: los carteles y las bombitas de los puestos (los usa FairUnease: cambian y titilan).
    private static readonly List<Renderer> FairStallSigns = new List<Renderer>();
    private static readonly List<Renderer> FairStallLights = new List<Renderer>();
    private static readonly List<StallInfo> FairStalls = new List<StallInfo>();
    private static Vector3 FortuneStallSpot = new Vector3(13f, 1.5f, 5f);

    // Puestos: centros en x y las dos filas (el frente del puesto, del lado del pasillo).
    private const float StallStep = 3.25f, StallFirstX = -26f, RowSouthZ = -1f, RowNorthZ = 4f;
    private const int StallCount = 17;

    // ================================================================== materiales

    private static FairMats BuildFairMaterials(Mats m)
    {
        var f = new FairMats();
        Texture2D paleta = GetOrCreateTexture("FeriaPaleta", 16, 16, 1, (px, w, h, r) =>
        {
            for (int i = 0; i < 16; i++)
            {
                Color c = Hex(FairPaletteHex[i]);
                int cx = (i % 4) * 4, cy = h - 4 - (i / 4) * 4; // fila 0 arriba
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                        px[(cy + y) * w + cx + x] = c;
            }
        });
        f.paleta = Mat("FeriaPaleta", Color.white, 0.15f, baseMap: paleta);

        // Toldos a rayas: 4 rayas por textura, de adelante hacia atras.
        string[,] stripes = { { "Rojo", "#B8301E" }, { "Azul", "#2F5A8A" }, { "Verde", "#3E7040" }, { "Amarillo", "#D8A030" } };
        f.toldos = new Material[stripes.GetLength(0)];
        for (int i = 0; i < f.toldos.Length; i++)
        {
            Color a = Hex(stripes[i, 1]), b = Hex("#E8E0CC");
            Texture2D t = GetOrCreateTexture("ToldoRayas" + stripes[i, 0], 16, 8, 2 + i, (px, w, h, r) =>
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        px[y * w + x] = ((x / 2) % 2 == 0 ? a : b) * (0.94f + 0.06f * Rand(r));
            });
            UseMipmaps(t); // las rayas de los toldos lejanos tambien titilaban
            f.toldos[i] = Mat("ToldoRayas" + stripes[i, 0], Color.white, 0.15f, baseMap: t);
        }

        // Baldosas de la peatonal: 0.5 m (16 pixeles), beige con juntas.
        Texture2D baldosa = GetOrCreateTexture("Baldosas", 64, 64, 61, (px, w, h, r) =>
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int tile = (x / 16) + (y / 16) * 4;
                    float shade = 0.92f + 0.08f * (float)new System.Random(tile * 7 + 3).NextDouble();
                    bool joint = x % 16 == 0 || y % 16 == 0;
                    Color c = Hex("#B8AC98") * shade * (0.95f + 0.05f * Rand(r));
                    px[y * w + x] = joint ? Hex("#7A7064") : c;
                }
        });
        f.baldosa = Mat("Baldosas", Color.white, 0.2f, baseMap: baldosa);
        // Paso 32b: el piso de la feria se ve de lejos (en los callejones no pasa de 30 m). Sin
        // mipmaps, las juntas a lo lejos titilan al caminar; con mipmaps (y pixeles duros igual), no.
        UseMipmaps(baldosa);

        Texture2D asfalto = GetOrCreateTexture("Asfalto", 64, 64, 67, (px, w, h, r) =>
        {
            for (int i = 0; i < px.Length; i++)
            {
                float n = Rand(r);
                px[i] = Hex("#3A3836") * (0.85f + 0.3f * n * n);
            }
        });
        f.asfalto = Mat("Asfalto", Color.white, 0.25f, baseMap: asfalto);
        UseMipmaps(asfalto);
        f.pintura = Mat("PinturaCalle", Hex("#DEDAD0"), 0.2f);
        f.revoque = Mat("Revoque", Hex("#A89A86"), 0.1f);
        f.farola = Mat("FarolaLuz", Hex("#FFE2B0"), 0.3f, 0f, null, Hex("#FFE2B0") * 1.6f);
        f.farolitoBlanco = Mat("FarolitoBlanco", Hex("#EFE4CC"), 0.2f, 0f, null, Hex("#EFE4CC") * 1.3f);
        f.farolitoAmarillo = Mat("FarolitoAmarillo", Hex("#F2C14E"), 0.2f, 0f, null, Hex("#F2C14E") * 1.5f);
        f.agua = Mat("AguaPecera", Hex("#4A86B0"), 0.9f, 0f, new Color(0.8f, 0.85f, 0.9f), Hex("#2A5A80") * 0.4f);
        f.bola = Mat("BolaCristal", Hex("#B8D8F0"), 0.9f, 0f, new Color(0.9f, 0.9f, 1f), Hex("#7AA8D0") * 0.9f);
        f.arco = FairTextureMat("FeriaArco", "Feria_Arco");
        f.escenario = FairTextureMat("FeriaEscenario", "Feria_Escenario");

        foreach (Material s in m.signsH5.mats) if (s != null && !SignCatalog.IsWarning(s.name)) f.carteles.Add(s);
        foreach (Material s in m.signsH5.mats) if (s != null && SignCatalog.IsWarning(s.name)) f.avisos.Add(s);
        foreach (Material s in m.signsK.mats) if (s != null) f.afiches.Add(s);
        foreach (Material s in m.signsV5.mats) if (s != null && !SignCatalog.IsWarning(s.name)) f.nobori.Add(s);
        f.gatoBuscado = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Carteles/P_es_01_fotocopia.mat");
        SetupFairAtlas(f); // Paso 44: la paleta con texturas y los objetos (AtmosphereBuilder.FairAtlas.cs)
        return f;
    }

    private static void UseMipmaps(Texture2D tex)
    {
        var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
        if (importer == null || importer.mipmapEnabled) return;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();
    }

    private static Material FairTextureMat(string matName, string texName)
    {
        string path = Root + "/Textures/Feria/" + texName + ".png";
        if (AssetImporter.GetAtPath(path) != null) SetupSignImport(path);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null) Debug.LogWarning("[Callejones] Falta " + path + ". Corre Herramientas/generar_feria.py.");
        return Mat(matName, Color.white, 0.2f, 0f, null, Color.white * 0.15f, tex, tex);
    }

    // ================================================================== el mundo

    private static void BuildFairWorld(Transform world, Mats m, FairMats f)
    {
        FairVendorSpots.Clear();
        FairStalls.Clear();
        FairStallSigns.Clear();
        FairStallLights.Clear();
        // Mallas compartidas que arman otros menus: por si la feria se arma primero.
        BuildLathe(GetOrCreateMesh("Chochin"), ChochinProfile, 8);
        BuildShutter(GetOrCreateMesh("Persiana"), ShutterWidth, ShutterHeight, 0.12f, 0.04f);
        BuildFairGround(Group(world, "Suelo"), f);
        BuildFairBlocks(Group(world, "Edificios"), m, f); // Paso 34: variados (AtmosphereBuilder.FairBlocks.cs)
        BuildFairStalls(Group(world, "Puestos"), m, f);
        BuildFairOverhead(Group(world, "Arriba"), m, f);
        BuildFairSidewalk(Group(world, "Vereda"), m, f);
        BuildFairBackStrip(Group(world, "DetrasDeLosPuestos"), m, f);
        BuildFairGate(Group(world, "Arco"), m, f);
        BuildFairStage(Group(world, "Escenario"), m, f);
        BuildFairBounds(Group(world, "Limites"), f);
    }

    // ------------------------------------------------------------------ suelo y calle

    private static void BuildFairGround(Transform g, FairMats f)
    {
        // Paso 35: la calle sigue de x = -152 a 142 y la corta la transversal del cruce (calzada de
        // x = -86 a -78). La peatonal llega hasta el cordon de la transversal; del otro lado, la plaza.
        float eastW = StreetEastX - CrossRoadX1, westW = CrossRoadX0 - StreetWestX;
        FloorPiece(g, "Peatonal", f.baldosa, new Vector3((CrossRoadX1 + StreetEastX) * 0.5f, 0f, 2.75f), new Vector3(eastW, 0f, 18.5f));
        FloorPiece(g, "PeatonalOeste", f.baldosa, new Vector3((StreetWestX + CrossRoadX0) * 0.5f, 0f, 2.75f), new Vector3(westW, 0f, 18.5f));
        FloorPiece(g, "VeredaEnfrente", f.baldosa, new Vector3((CrossRoadX1 + StreetEastX) * 0.5f, 0f, -16f), new Vector3(eastW, 0f, 3f));
        FloorPiece(g, "VeredaEnfrenteOeste", f.baldosa, new Vector3((StreetWestX + CrossRoadX0) * 0.5f, 0f, -16f), new Vector3(westW, 0f, 3f));
        FloorPiece(g, "Calle", f.asfalto, new Vector3(-5f, -0.15f, -10.5f), new Vector3(310f, 0f, 8f));
        // La transversal (sin la parte de la calle principal, que ya tiene piso) y sus veredas.
        float rx = (CrossRoadX0 + CrossRoadX1) * 0.5f, rw = CrossRoadX1 - CrossRoadX0;
        FloorPiece(g, "TransversalSur", f.asfalto, new Vector3(rx, -0.15f, (-150f - 14.5f) * 0.5f), new Vector3(rw, 0f, 150f - 14.5f));
        FloorPiece(g, "TransversalNorte", f.asfalto, new Vector3(rx, -0.15f, (150f - 6.5f) * 0.5f), new Vector3(rw, 0f, 150f + 6.5f));
        foreach (var (x0, x1, nameSide) in new[] { (CrossWalkX0, CrossRoadX0, "Oeste"), (CrossRoadX1, CrossWalkX1, "Este") })
        {
            FloorPiece(g, "VeredaTrans" + nameSide + "N", f.baldosa, new Vector3((x0 + x1) * 0.5f, 0f, (150f + 12f) * 0.5f), new Vector3(x1 - x0, 0f, 150f - 12f));
            FloorPiece(g, "VeredaTrans" + nameSide + "S", f.baldosa, new Vector3((x0 + x1) * 0.5f, 0f, (-150f - 17.5f) * 0.5f), new Vector3(x1 - x0, 0f, 150f - 17.5f));
        }
        FloorPiece(g, "PisoCallejon", null, new Vector3((AlleyX0 + AlleyX1) * 0.5f, 0.005f, FairBackZ + AlleyDepth * 0.5f), new Vector3(AlleyX1 - AlleyX0, 0f, AlleyDepth));

        // Un solo collider grande para el piso (las calles quedan 15 cm mas abajo, pero no se llega).
        var floor = new GameObject("PisoCollider");
        floor.transform.SetParent(g, false);
        BoxCollider box = floor.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, -0.1f, 0f);
        box.size = new Vector3(340f, 0.2f, 320f);

        var d = new MeshDraft();
        // Cordones (15 cm): los de la calle principal, cortados en el cruce, y los de la transversal.
        foreach (float z in new[] { -6.65f, -14.35f })
        {
            LongBoxX(d, -160f, CrossRoadX0, -0.075f, z, 0.15f, 0.3f, FConcreto);
            LongBoxX(d, CrossRoadX1, 150f, -0.075f, z, 0.15f, 0.3f, FConcreto);
        }
        foreach (float x in new[] { CrossRoadX0 - 0.15f, CrossRoadX1 + 0.15f })
        {
            LongBoxZ(d, -150f, -14.5f, -0.075f, x, 0.15f, 0.3f, FConcreto);
            LongBoxZ(d, -6.5f, 150f, -0.075f, x, 0.15f, 0.3f, FConcreto);
        }
        FairDraft(g, "Cordones", d, f.paleta, false);

        var paint = new MeshDraft();
        for (float x = -160f; x < 150f; x += 6f)
            if (x + 3f < CrossRoadX0 - 1f || x > CrossRoadX1 + 1f)
                paint.Box(new Vector3(x + 1.5f, -0.145f, -10.5f), new Vector3(3f, 0.01f, 0.15f), FBlanco);
        foreach (float z in new[] { -7.2f, -13.8f })
        {
            LongBoxX(paint, -160f, CrossRoadX0 - 1f, -0.145f, z, 0.01f, 0.12f, FBlanco);
            LongBoxX(paint, CrossRoadX1 + 1f, 150f, -0.145f, z, 0.01f, 0.12f, FBlanco);
        }
        // Senda peatonal a mitad de la feria.
        for (float z = -13.6f; z <= -7.4f; z += 0.8f)
            paint.Box(new Vector3(-27f, -0.145f, z), new Vector3(3f, 0.01f, 0.4f), FBlanco);
        // El cruce: la senda que cruza la transversal (por donde vino el jugador), las lineas de
        // detencion de los cuatro carriles y la linea del medio de la transversal.
        for (float x = CrossRoadX0 + 0.5f; x < CrossRoadX1; x += 1f)
            paint.Box(new Vector3(x, -0.145f, 2f), new Vector3(0.5f, 0.01f, 4f), FBlanco);
        paint.Box(new Vector3(CrossRoadX0 - 1f, -0.145f, -8.5f), new Vector3(0.35f, 0.01f, 3.8f), FBlanco);
        paint.Box(new Vector3(CrossRoadX1 + 1f, -0.145f, -12.5f), new Vector3(0.35f, 0.01f, 3.8f), FBlanco);
        paint.Box(new Vector3(rx - 2f, -0.145f, -15.3f), new Vector3(3.8f, 0.01f, 0.35f), FBlanco);
        paint.Box(new Vector3(rx + 2f, -0.145f, 5f), new Vector3(3.8f, 0.01f, 0.35f), FBlanco);
        for (float z = -150f; z < 150f; z += 6f)
            if ((z + 3f < -15.6f || z > 5.3f) && !(z > -1f && z < 5f))
                paint.Box(new Vector3(rx, -0.145f, z + 1.5f), new Vector3(0.15f, 0.01f, 3f), FBlanco);
        FairDraft(g, "Pintura", paint, f.pintura, false);
    }

    /// <summary>Como LongBoxX, pero a lo largo de Z (cordones de la transversal).</summary>
    private static void LongBoxZ(MeshDraft d, float z0, float z1, float y, float x, float height, float width, int palette)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 3f));
        float step = (z1 - z0) / count;
        for (int i = 0; i < count; i++)
            d.Box(new Vector3(x, y, z0 + step * (i + 0.5f)), new Vector3(width, height, step), palette);
    }

    /// <summary>
    /// Paso 32b: el piso va en baldosones de 2 m como mucho, no en un solo cuadrado. El shader PS1
    /// mueve cada vertice a una grilla de la pantalla; con un cuadrado de 222 m, sus esquinas quedan
    /// lejisimos y al saltar arrastran todo el piso: se veia "nadar" al caminar. Con cuadrados chicos
    /// el temblor queda en cada baldosa, como en los callejones.
    /// </summary>
    private static Mesh TiledFloorMesh(string name, Vector3 size, float cell = 2f)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        int nx = Mathf.Max(1, Mathf.CeilToInt(size.x / cell)), nz = Mathf.Max(1, Mathf.CeilToInt(size.z / cell));
        float hx = size.x * 0.5f, hz = size.z * 0.5f;
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                float x0 = -hx + size.x * i / nx, x1 = -hx + size.x * (i + 1) / nx;
                float z0 = -hz + size.z * j / nz, z1 = -hz + size.z * (j + 1) / nz;
                AddQuadUV(v, n, uv, t, new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x0, 0f, z1),
                    Vector3.right, Vector3.forward, Vector3.up);
            }
        var mesh = new Mesh { name = name };
        mesh.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        Apply(mesh, v, n, t, uv);
        return mesh;
    }

    /// <summary>Una tira larga a lo largo de X (cordon, linea) cortada en tramos de 3 m (Paso 32b).</summary>
    private static void LongBoxX(MeshDraft d, float x0, float x1, float y, float z, float height, float depth, int palette)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 3f));
        float step = (x1 - x0) / count;
        for (int i = 0; i < count; i++)
            d.Box(new Vector3(x0 + step * (i + 0.5f), y, z), new Vector3(step, height, depth), palette);
    }

    private static void FloorPiece(Transform parent, string name, Material mat, Vector3 center, Vector3 size)
    {
        Mesh mesh = TiledFloorMesh("Feria_" + name, size);
        GameObject go = MeshChild(parent, name, mesh, mat, center);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        if (mat == null) go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/PisoMojado.mat");
    }

    // ------------------------------------------------------------------ edificios

    /// <summary>
    /// Planta baja en espacio de lado: pared en x = 0 mirando a +X, a lo largo de z.
    /// Paso 34: signs = false deja solo persianas (sin carteles ni toldos); skipBay saltea los
    /// tramos donde va un local especial (la pared igual se arma).
    /// </summary>
    private static void FairStorefront(Transform side, float length, System.Random rng, bool near, Mesh shutter, Mats m, FairMats f,
        bool signs = true, System.Func<int, bool> skipBay = null)
    {
        float half = length * 0.5f;
        for (float z = -half; z < half - 0.01f; z += 3f)
            SolidBoxChild(side, "PlantaBaja", f.revoque, new Vector3(-0.15f, 1.5f, z + 1.5f), new Vector3(0.3f, 3f, 3f), Vector3.zero);
        var d = new MeshDraft();
        for (float z = -half; z < half - 0.01f; z += 3f) // de a 3 m, por el temblor de los vertices (Paso 32b)
        {
            d.Box(new Vector3(0.04f, 3.0f, z + 1.5f), new Vector3(0.12f, 0.14f, 3f), FConcreto); // cornisa
            d.Box(new Vector3(0.03f, 0.08f, z + 1.5f), new Vector3(0.08f, 0.16f, 3f), FMaderaOscura); // zocalo
        }

        int bays = Mathf.RoundToInt(length / 3f);
        for (int j = 0; j < bays; j++)
        {
            float zc = -half + 1.5f + j * 3f;
            if (skipBay != null && skipBay(j)) continue;
            int type = near && signs ? rng.Next(5) : 0;
            Transform bay = Group(side, "Local" + j);
            bay.localPosition = new Vector3(0f, 0f, zc);
            switch (type)
            {
                case 0: // persiana baja
                case 1:
                    CreateShutter(bay, "Persiana", Vector3.zero, false, shutter, m);
                    break;
                case 2: // vidriera prendida, con un afiche
                    // Paso 45: con el local adentro (habitacion falsa, FairDetail.cs); si no, el panel que brilla.
                    if (fairRoomMats.Count > 0)
                    {
                        var wr = DetailRng(1);
                        RoomKind kind = new[] { RoomKind.Tienda, RoomKind.Tienda, RoomKind.Almacen, RoomKind.Restaurante, RoomKind.Farmacia }[wr.Next(5)];
                        WindowRoom(bay, "Vidriera", new Vector3(0.041f, 0.55f, -1.15f), new Vector3(0.041f, 0.55f, 1.15f), new Vector3(0.041f, 2.15f, 1.15f),
                            new Vector3(0.041f, 2.15f, -1.15f), Vector3.right, 0.55f, 0.45f, kind, wr.Next(1000));
                    }
                    else BoxChild(bay, "Vidriera", m.ventanaLuz, new Vector3(0.02f, 1.35f, 0f), new Vector3(0.04f, 1.6f, 2.3f), Vector3.zero);
                    d.Box(new Vector3(0.05f, 1.35f, zc - 1.2f), new Vector3(0.08f, 1.7f, 0.08f), FMetal);
                    d.Box(new Vector3(0.05f, 1.35f, zc + 1.2f), new Vector3(0.08f, 1.7f, 0.08f), FMetal);
                    d.Box(new Vector3(0.05f, 2.2f, zc), new Vector3(0.08f, 0.08f, 2.48f), FMetal);
                    if (f.afiches.Count > 0)
                        SignFace(bay, "Afiche", new Vector3(0.06f, 1.4f, 0.5f), new Vector2(0.45f, 0.6f), -90f, f.afiches[rng.Next(f.afiches.Count)]);
                    break;
                case 3: // puerta con noren
                    BoxChild(bay, "Hueco", m.hueco, new Vector3(0.01f, 1.05f, 0f), new Vector3(0.02f, 2.1f, 1.3f), Vector3.zero);
                    d.Box(new Vector3(0.05f, 1.1f, zc - 0.7f), new Vector3(0.1f, 2.2f, 0.1f), FMadera);
                    d.Box(new Vector3(0.05f, 1.1f, zc + 0.7f), new Vector3(0.1f, 2.2f, 0.1f), FMadera);
                    d.Box(new Vector3(0.06f, 2.2f, zc), new Vector3(0.12f, 0.1f, 1.5f), FMadera);
                    for (int k = 0; k < 3; k++)
                        BoxChild(bay, "Tela" + k, m.noren, new Vector3(0.14f, 1.78f, -0.42f + k * 0.42f), new Vector3(0.015f, 0.6f, 0.39f), Vector3.zero);
                    break;
                default: // local abierto y oscuro, con mostrador
                    BoxChild(bay, "Hueco", m.hueco, new Vector3(0.01f, 1.2f, 0f), new Vector3(0.02f, 2.3f, 2.4f), Vector3.zero);
                    d.Box(new Vector3(0.25f, 0.45f, zc), new Vector3(0.5f, 0.9f, 2.2f), FMaderaOscura);
                    break;
            }

            if (!near || !signs) continue;
            // Arriba de cada local: un cartel horizontal o un toldito.
            if (rng.NextDouble() < 0.6 && f.carteles.Count > 0)
            {
                Material sign = f.carteles[rng.Next(f.carteles.Count)];
                Vector2 size = FitSign(sign, 2.3f, 0.5f);
                d.Box(new Vector3(0.04f, 2.62f, zc), new Vector3(0.06f, size.y + 0.08f, size.x + 0.08f), FNegro);
                SignFace(bay, "Cartel", new Vector3(0.08f, 2.62f, 0f), size, -90f, sign);
            }
            else
            {
                d.Box(new Vector3(0.45f, 2.55f, zc), new Vector3(0.9f, 0.05f, 2.6f), rng.NextDouble() < 0.5 ? FRojo : FAzul);
            }
        }
        FairDraft(side, "Detalles", d, f.paleta, true);
    }

    /// <summary>El tamano de un cartel que entra en w x h sin deformar la imagen.</summary>
    private static Vector2 FitSign(Material sign, float w, float h)
    {
        Texture t = sign != null ? sign.GetTexture("_BaseMap") : null;
        float aspect = t != null && t.height > 0 ? t.width / (float)t.height : 4f;
        return aspect >= w / h ? new Vector2(w, w / aspect) : new Vector2(h * aspect, h);
    }

    // ------------------------------------------------------------------ puestos

    private static void BuildFairStalls(Transform g, Mats m, FairMats f)
    {
        var rng = new System.Random(3202);
        // Huecos: en la fila del norte frente al callejon (y uno para las mesas); en la del sur, dos
        // pasos hacia la vereda.
        var skipNorth = new HashSet<int> { 3, 10, 11 };
        var skipSouth = new HashSet<int> { 5, 13 };
        int[] cycle = { 0, 1, 2, 3, 4, 5, 6, 7, 0, 2, 5, 7, 1, 6 };
        int c = rng.Next(cycle.Length);
        for (int row = 0; row < 2; row++)
        {
            bool north = row == 1;
            for (int i = 0; i < StallCount; i++)
            {
                if ((north ? skipNorth : skipSouth).Contains(i)) continue;
                float x = StallFirstX + i * StallStep;
                int type = north && i == 12 ? 8 : cycle[c++ % cycle.Length]; // la adivina, al lado del callejon
                // Paso 36: de los cuatro tiro al blanco que salian, uno es el de los aros (S3, cerca de la
                // entrada), otro el de las latas (N15, cerca del escenario) y los otros dos cambian.
                if (!north && i == 3) type = 9;
                else if (!north && i == 12) type = 10; // Paso 37: la pesca del pez dorado
                else if (north && i == 15) type = 5;
                else if (type == 5) type = north ? 3 : 0;
                var pos = new Vector3(x, 0f, north ? RowNorthZ : RowSouthZ);
                BuildStall(g, (north ? "N" : "S") + i, pos, north ? 180f : 0f, type, 3300 + row * 50 + i, m, f);
            }
        }
    }

    private static readonly string[] StallNames = { "Comida", "Frutas", "Juguetes", "Mascaras", "Peces", "TiroAlBlanco", "Farolitos", "Bebidas", "Adivina", "Aros", "PescaPeces" };

    /// <summary>Un puesto. Espacio local: el frente (del lado de la gente) en z = 0 mirando a +Z.</summary>
    private static void BuildStall(Transform parent, string id, Vector3 pos, float yaw, int type, int seed, Mats m, FairMats f)
    {
        var rng = new System.Random(seed);
        Transform t = Group(parent, "Puesto_" + id + "_" + StallNames[type]);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        BoxCollider col = t.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.2f, -1f);
        col.size = new Vector3(3f, 2.4f, 2f);

        int cloth = new[] { FRojo, FAzul, FVerde, FAmarillo, FCrema }[rng.Next(5)];
        if (type == 8) cloth = FVioleta;
        var d = new MeshDraft();
        bool tub = type == 4 || type == 10;
        if (!tub)
        {
            d.Box(new Vector3(0f, 0.45f, -0.35f), new Vector3(2.8f, 0.9f, 0.6f), cloth);       // faldon del mostrador
            d.Box(new Vector3(0f, 0.92f, -0.35f), new Vector3(2.9f, 0.04f, 0.7f), FMadera);    // tabla
        }
        d.Box(new Vector3(0f, 0.4f, -1.6f), new Vector3(2.6f, 0.8f, 0.5f), FMaderaOscura);     // mesa de atras
        d.Box(new Vector3(0f, 1.3f, -2.0f), new Vector3(2.9f, 2.0f, 0.04f), cloth);            // lona de atras
        foreach (float sx in new[] { -1.45f, 1.45f })
        {
            d.Box(new Vector3(sx, 1.22f, 0.15f), new Vector3(0.06f, 2.44f, 0.06f), FMetal);
            d.Box(new Vector3(sx, 1.1f, -1.95f), new Vector3(0.06f, 2.2f, 0.06f), FMetal);
            d.Box(new Vector3(sx, 0.7f, -1.0f), new Vector3(0.03f, 1.4f, 2f), cloth);          // lona del costado (abajo)
        }

        // Cartel colgado debajo del toldo.
        Material sign = f.carteles.Count > 0 ? f.carteles[rng.Next(f.carteles.Count)] : null;
        if (sign != null && type != 8)
        {
            Vector2 size = FitSign(sign, 1.7f, 0.36f);
            d.Box(new Vector3(0f, 2.0f, 0.13f), new Vector3(size.x + 0.08f, size.y + 0.08f, 0.04f), FMaderaOscura); // Paso 44: marco de madera
            FairStallSigns.Add(SignFace(t, "Cartel", new Vector3(0f, 2.0f, 0.16f), size, 180f, sign));
        }

        var goods = new MeshDraft();
        var lit = new MeshDraft();      // bombitas y lo que brilla (farolitos amarillos)
        StallGoods(t, type, rng, goods, lit, m, f);
        StallObjects(t, type, new System.Random(seed * 7 + 1)); // Paso 44: lo que tiene textura propia (FairAtlas.cs)
        StallFiesta(t, type); // Paso 45: enrejado, tablero, precios y carteles de mascaras y peluches (FairDetail.cs)

        // Bombitas debajo del borde del toldo.
        for (float x = -1.35f; x <= 1.36f; x += 0.3f)
            lit.Box(new Vector3(x, 2.17f + 0.03f * Mathf.Sin(x * 3f), 0.22f), new Vector3(0.05f, 0.06f, 0.05f), FAmarillo);

        FairDraft(t, "Estructura", d, f.paleta, true);
        FairDraft(t, "Mercaderia", goods, f.paleta, true);
        GameObject bulbs = FairDraft(t, "Bombitas", lit, f.farolitoAmarillo, false);
        if (bulbs != null) FairStallLights.Add(bulbs.GetComponent<MeshRenderer>());

        Material stripes = type == 8 ? f.toldos[1] : f.toldos[rng.Next(f.toldos.Length)];
        GameObject canopy = MeshChild(t, "Toldo", CanopyMesh(3.2f, 2.3f, 2.45f, 2.2f, 0.25f), stripes, Vector3.zero);
        canopy.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;

        // Donde se para el vendedor (Paso 33): detras del mostrador; en los peces, al costado de la
        // pileta; la adivina, sentada detras de su mesita.
        // Paso 36: en los juegos, al costado (no tapa las latas ni las botellas).
        bool game = type == 5 || type == 9 || type == 10;
        Vector3 vendorLocal = type == 4 || type == 10 ? new Vector3(1.15f, 0f, -0.2f) : type == 8 ? new Vector3(0f, 0f, -1.45f)
            : game ? new Vector3(1.12f, 0f, -1.0f) : new Vector3(0f, 0f, -1.0f);
        Vector3 vendor = t.TransformPoint(vendorLocal);
        FairVendorSpots.Add(vendor);
        FairStalls.Add(new StallInfo { pos = pos, yaw = yaw, type = type, vendor = vendor, game = game });
        if (game) BuildStallGame(t, type, f); // AtmosphereBuilder.FairGames.cs
        else BuildStallShop(t, type);          // Paso 37: comprar (AtmosphereBuilder.FairPocket.cs)
        if (type == 8) FortuneStallSpot = t.TransformPoint(new Vector3(0f, 1.6f, -0.8f));
    }

    /// <summary>La mercaderia de cada tipo de puesto.</summary>
    private static void StallGoods(Transform t, int type, System.Random rng, MeshDraft d, MeshDraft lit, Mats m, FairMats f)
    {
        const float top = 0.94f; // arriba del mostrador
        switch (type)
        {
            case 0: // comida: olla, cuencos, brochetas, botellas de salsa y una arrocera atras
                d.Cylinder(new Vector3(-0.8f, top, -0.35f), 0.22f, 0.3f, 8, FMetal);
                d.Cylinder(new Vector3(-0.8f, top + 0.3f, -0.35f), 0.24f, 0.03f, 8, FMetal);
                for (int k = 0; k < 3; k++) d.Cylinder(new Vector3(0.05f, top + k * 0.05f, -0.3f), 0.1f, 0.05f, 8, FBlanco);
                for (int k = 0; k < 6; k++)
                {
                    float x = 0.45f + k * 0.12f;
                    d.Box(new Vector3(x, top + 0.02f, -0.3f), new Vector3(0.03f, 0.03f, 0.35f), FMaderaOscura);
                    d.Box(new Vector3(x, top + 0.04f, -0.24f), new Vector3(0.06f, 0.05f, 0.14f), FNaranja);
                }
                d.Box(new Vector3(1.25f, top + 0.09f, -0.5f), new Vector3(0.06f, 0.18f, 0.06f), FRojo);
                d.Box(new Vector3(1.33f, top + 0.09f, -0.5f), new Vector3(0.06f, 0.18f, 0.06f), FAmarillo);
                d.Cylinder(new Vector3(0.6f, 0.8f, -1.6f), 0.2f, 0.35f, 8, FBlanco);
                break;

            case 1: // frutas: cajones inclinados con frutas
                for (int k = 0; k < 3; k++)
                {
                    float x = -0.9f + k * 0.9f;
                    int fruit = new[] { FRojo, FNaranja, FVerdeClaro }[k];
                    if (fairObjectsMat == null) // Paso 44: si no, el cajon con etiqueta lo pone StallObjects
                        d.Box(new Vector3(x, top + 0.08f, -0.35f), new Vector3(0.75f, 0.16f, 0.55f), FMadera);
                    for (int a = 0; a < 5; a++)
                        for (int b = 0; b < 3; b++)
                            d.Box(new Vector3(x - 0.28f + a * 0.14f, top + 0.2f, -0.52f + b * 0.15f), new Vector3(0.1f, 0.1f, 0.1f), fruit);
                }
                d.Box(new Vector3(-0.6f, 0.95f, -1.6f), new Vector3(0.6f, 0.3f, 0.4f), FPlasticoAzul);
                break;

            case 2: // juguetes: peluches en estantes y globos arriba
                d.Box(new Vector3(0f, 1.25f, -1.85f), new Vector3(2.6f, 0.04f, 0.3f), FMadera);
                d.Box(new Vector3(0f, 1.7f, -1.85f), new Vector3(2.6f, 0.04f, 0.3f), FMadera);
                // Paso 40: ositos con textura, sentados en los estantes.
                var bears = new MeshDraft();
                for (int k = 0; k < 8; k++)
                {
                    float x = -1.1f + (k % 4) * 0.7f, y = k < 4 ? 1.27f : 1.72f;
                    BearModel(bears, new Vector3(x, y, -1.85f), 1.25f, (BearColor)((k + 1) % 4), (k % 3 - 1) * 12f);
                }
                FairDraft(t, "Peluches", bears, ItemsMaterial(), true);
                for (int k = 0; k < 5; k++)
                {
                    var c = new Vector3(-1.0f + k * 0.5f, 2.9f + 0.15f * (k % 2), -0.3f);
                    FairBall(d, c, 0.16f, new[] { FRojo, FAzul, FAmarillo, FVerde, FRosa }[k]);
                    d.Box(new Vector3(c.x, 2.55f, c.z), new Vector3(0.01f, 0.55f, 0.01f), FBlanco);
                }
                break;

            case 3: // mascaras colgadas en la lona de atras
                // Paso 40: mascaras con textura (zorro, gato, oni y zorro negro).
                var masks = new MeshDraft();
                for (int k = 0; k < 10; k++)
                {
                    float x = -1.15f + (k % 5) * 0.58f, y = k < 5 ? 1.92f : 1.37f;
                    MaskModel(masks, new Vector3(x, y, -1.96f), 1.05f, (MaskKind)((k + k / 5) % 4));
                }
                FairDraft(t, "Mascaras", masks, ItemsMaterial(), true);
                break;

            case 4: // peces dorados: una pileta baja con pececitos naranjas
                d.Box(new Vector3(0f, 0.2f, -0.65f), new Vector3(2.4f, 0.4f, 1.1f), FPlasticoAzul);
                for (int k = 0; k < 14; k++)
                    d.Box(new Vector3(-1.0f + (float)rng.NextDouble() * 2f, 0.385f, -1.1f + (float)rng.NextDouble() * 0.9f),
                        new Vector3(0.07f, 0.02f, 0.035f), FNaranja);
                GameObject water = MeshChild(t, "Agua", GetFloorMesh(new Vector3(2.3f, 0f, 1.0f)), f.agua, new Vector3(0f, 0.37f, -0.65f));
                water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                for (int k = 0; k < 3; k++) d.Box(new Vector3(-0.8f + k * 0.8f, 0.15f, 0.35f), new Vector3(0.3f, 0.3f, 0.3f), FRojo); // banquitos
                break;

            case 5: // Paso 36: tiro al blanco (latas). Las latas y las pelotitas las arma BuildStallGame.
                StallPrizeMasks(t);
                d.Box(new Vector3(0.95f, top + 0.05f, -0.3f), new Vector3(0.3f, 0.1f, 0.22f), FMadera); // canastita
                d.Box(new Vector3(-0.9f, top + 0.12f, -0.4f), new Vector3(0.36f, 0.24f, 0.2f), FBlanco); // cartelito
                d.Box(new Vector3(-0.9f, top + 0.16f, -0.29f), new Vector3(0.24f, 0.05f, 0.01f), FRojo);
                break;

            case 10: // Paso 37: la pesca. La pileta, el cuenco y los peces los arma FishPool / BuildFishGame.
                FishPool(t, d, f);
                break;

            case 9: // Paso 36: aros. Botellas en la mesa de atras (las bocas las marca BuildStallGame) y peluches.
                StallPrizePlush(t);
                RingBottles(d);
                d.Box(new Vector3(-0.9f, top + 0.01f, -0.3f), new Vector3(0.7f, 0.02f, 0.3f), FRojo); // pañito de los aros
                break;

            case 6: // farolitos de colores colgados del toldo
            {
                var reds = new List<Matrix4x4>(); var whites = new List<Matrix4x4>(); var yellows = new List<Matrix4x4>();
                for (int r = 0; r < 2; r++)
                    for (int k = 0; k < 5; k++)
                    {
                        var p = new Vector3(-1.1f + k * 0.55f, 1.55f + r * 0.0f, -0.25f - r * 0.75f);
                        var mtx = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * 0.9f);
                        ((k + r) % 3 == 0 ? reds : (k + r) % 3 == 1 ? whites : yellows).Add(mtx);
                        d.Box(new Vector3(p.x, 2.0f, p.z), new Vector3(0.01f, 0.1f, 0.01f), FNegro);
                    }
                // Paso 45: con kanji (祭, 祝, 夏) si estan las texturas (FairDetail.cs).
                FairLanterns(t, "FarolitosRojos", reds, LanternDesign.Rojo, m.farolTela);
                FairLanterns(t, "FarolitosBlancos", whites, LanternDesign.Blanco, f.farolitoBlanco);
                FairLanterns(t, "FarolitosAmarillos", yellows, LanternDesign.Amarillo, f.farolitoAmarillo);
                break;
            }

            case 7: // bebidas: frascos grandes de colores, vasos y una conservadora
                for (int k = 0; k < 4; k++)
                {
                    float x = -1.0f + k * 0.45f;
                    d.Cylinder(new Vector3(x, top, -0.4f), 0.15f, 0.42f, 8, new[] { FRosa, FAmarillo, FVerdeClaro, FNaranja }[k]);
                    d.Cylinder(new Vector3(x, top + 0.42f, -0.4f), 0.1f, 0.05f, 8, FMetal);
                }
                for (int k = 0; k < 3; k++) d.Cylinder(new Vector3(0.8f + k * 0.18f, top, -0.3f), 0.06f, 0.3f, 6, FBlanco);
                if (fairObjectsMat == null) // Paso 44: si no, la conservadora con etiqueta la pone StallObjects
                {
                    d.Box(new Vector3(-0.5f, 0.25f, 0.45f), new Vector3(0.6f, 0.5f, 0.4f), FPlasticoAzul);
                    d.Box(new Vector3(-0.5f, 0.52f, 0.45f), new Vector3(0.62f, 0.06f, 0.42f), FBlanco);
                }
                break;

            case 8: // la adivina: cortinas a medio cerrar, una mesita con la bola y campanillas
                foreach (float sx in new[] { -1f, 1f })
                    for (int k = 0; k < 2; k++)
                        BoxChild(t, "Cortina" + sx + k, m.noren, new Vector3(sx * (1.25f - k * 0.28f), 1.3f, 0.12f),
                            new Vector3(0.27f, 2.0f, 0.02f), new Vector3(0f, sx * k * 6f, 0f));
                d.Box(new Vector3(0f, 0.75f, -0.9f), new Vector3(0.7f, 0.04f, 0.7f), FMaderaOscura);
                d.Box(new Vector3(0f, 0.37f, -0.9f), new Vector3(0.1f, 0.74f, 0.1f), FMaderaOscura);
                d.Box(new Vector3(0f, 0.8f, -0.9f), new Vector3(0.7f, 0.06f, 0.72f), FVioleta);
                GameObject ball = MeshChild(t, "Bola", BallMesh(), f.bola, new Vector3(0f, 0.92f, -0.9f));
                ball.transform.localScale = Vector3.one * 0.13f;
                for (int k = 0; k < 4; k++)
                {
                    d.Box(new Vector3(-0.45f + k * 0.3f, 2.05f, 0.05f), new Vector3(0.008f, 0.2f, 0.008f), FBlanco);
                    d.Cylinder(new Vector3(-0.45f + k * 0.3f, 1.86f, 0.05f), 0.035f, 0.08f, 6, FAmarillo);
                }
                if (f.afiches.Count > 0)
                    SignFace(t, "Afiche", new Vector3(0f, 1.75f, -1.97f), new Vector2(0.54f, 0.72f), 180f,
                        f.afiches.Find(a => a.name.Contains("adivina")) ?? f.afiches[0]);
                break;
        }
    }

    /// <summary>El toldo a rayas: una tapa inclinada y el faldon de adelante, de las dos caras.</summary>
    private static Mesh CanopyMesh(float w, float depth, float hFront, float hBack, float valance)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        float x0 = -w * 0.5f, x1 = w * 0.5f, zf = 0.25f, zb = -depth;
        void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float v0, float v1)
        {
            foreach (Vector3 o in new[] { outward, -outward })
            {
                AddQuad(v, n, t, a, b, c, d, o);
                uv.Add(new Vector2(0f, v0)); uv.Add(new Vector2(2f, v0)); uv.Add(new Vector2(2f, v1)); uv.Add(new Vector2(0f, v1));
            }
        }
        Q(new Vector3(x0, hFront, zf), new Vector3(x1, hFront, zf), new Vector3(x1, hBack, zb), new Vector3(x0, hBack, zb), Vector3.up, 0f, 1f);
        Q(new Vector3(x0, hFront - valance, zf), new Vector3(x1, hFront - valance, zf), new Vector3(x1, hFront, zf), new Vector3(x0, hFront, zf), Vector3.forward, 0f, 0.25f);
        var mesh = new Mesh { name = "Toldo" };
        Apply(mesh, v, n, t, uv);
        return mesh;
    }

    // ------------------------------------------------------------------ arriba del pasillo

    /// <summary>
    /// Postes altos a los dos lados del pasillo (entre puestos), guirnaldas de farolitos en X entre
    /// ellos, banderines a lo largo y de lado a lado, y nobori (banderas verticales) entre medio.
    /// </summary>
    private static void BuildFairOverhead(Transform g, Mats m, FairMats f)
    {
        var poles = new MeshDraft();
        var flags = new MeshDraft();
        var spans = new List<Span>();
        var reds = new List<Matrix4x4>(); var whites = new List<Matrix4x4>(); var yellows = new List<Matrix4x4>();
        const float zs = RowSouthZ + 0.15f, zn = RowNorthZ - 0.15f, top = 4.6f;
        var xs = new List<float>();
        for (float x = StallFirstX + StallStep * 0.5f; x < -StallFirstX; x += StallStep * 2f) xs.Add(x);

        foreach (float x in xs)
            foreach (float z in new[] { zs, zn })
                poles.Box(new Vector3(x, top * 0.5f, z), new Vector3(0.08f, top, 0.08f), FMetal);

        int lantern = 0;
        for (int i = 0; i + 1 < xs.Count; i++)
        {
            // En X entre los postes de un tramo: dos guirnaldas de farolitos.
            foreach (var (a, b) in new[] { (new Vector3(xs[i], top - 0.1f, zs), new Vector3(xs[i + 1], top - 0.1f, zn)),
                                           (new Vector3(xs[i], top - 0.1f, zn), new Vector3(xs[i + 1], top - 0.1f, zs)) })
            {
                const float sag = 0.7f;
                spans.Add(new Span(a, b, sag, 0.012f));
                int count = Mathf.FloorToInt(Vector3.Distance(a, b) / 0.85f);
                for (int k = 1; k < count; k++)
                {
                    float u = k / (float)count;
                    Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u) + 0.45f);
                    var mtx = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one);
                    (lantern % 4 == 2 ? whites : lantern % 4 == 3 ? yellows : reds).Add(mtx);
                    lantern++;
                }
            }
            // Banderines a lo largo de cada lado y de lado a lado.
            Bunting(flags, spans, new Vector3(xs[i], 3.9f, zs), new Vector3(xs[i + 1], 3.9f, zs), 0.35f, i);
            Bunting(flags, spans, new Vector3(xs[i], 3.9f, zn), new Vector3(xs[i + 1], 3.9f, zn), 0.35f, i + 3);
            Bunting(flags, spans, new Vector3(xs[i], 4.2f, zs), new Vector3(xs[i], 4.2f, zn), 0.4f, i + 1);
        }

        FairDraft(g, "Postes", poles, f.paleta, true);
        FairDraft(g, "Banderines", flags, f.paleta, false);
        CablesChild(g, "Feria_Guirnaldas", spans, m);
        FairLanterns(g, "FarolitosRojos", reds, LanternDesign.Rojo, m.farolTela);          // Paso 45: con kanji
        FairLanterns(g, "FarolitosBlancos", whites, LanternDesign.Blanco, f.farolitoBlanco);
        FairLanterns(g, "FarolitosAmarillos", yellows, LanternDesign.Amarillo, f.farolitoAmarillo);

        // Nobori: en los otros huecos entre puestos, banderas altas mirando a lo largo del pasillo.
        int flag = 0;
        for (float x = StallFirstX + StallStep * 1.5f; x < -StallFirstX - 1f; x += StallStep * 4f)
            foreach (float z in new[] { zs - 0.05f, zn + 0.05f })
            {
                if (f.nobori.Count == 0) break;
                Transform t = Group(g, "Nobori" + flag);
                t.localPosition = new Vector3(x, 0f, z);
                BoxChild(t, "Mastil", m.metal, new Vector3(0f, 1.7f, 0f), new Vector3(0.04f, 3.4f, 0.04f), Vector3.zero);
                BoxChild(t, "Brazo", m.metal, new Vector3(0f, 3.3f, z < 1.5f ? 0.25f : -0.25f), new Vector3(0.03f, 0.03f, 0.55f), Vector3.zero);
                Material mat = f.nobori[flag % f.nobori.Count];
                Vector2 size = FitSign(mat, 0.5f, 2.2f);
                Vector3 c = new Vector3(0f, 3.25f - size.y * 0.5f, z < 1.5f ? 0.27f : -0.27f);
                SignFace(t, "CaraA", c + new Vector3(0.006f, 0f, 0f), size, -90f, mat);
                SignFace(t, "CaraB", c - new Vector3(0.006f, 0f, 0f), size, 90f, mat);
                flag++;
            }
    }

    /// <summary>Banderines triangulares colgando de un cable (de las dos caras).</summary>
    private static void Bunting(MeshDraft d, List<Span> spans, Vector3 a, Vector3 b, float sag, int colorOffset)
    {
        spans.Add(new Span(a, b, sag, 0.008f));
        int[] colors = { FRojo, FAmarillo, FAzul, FVerde, FBlanco, FRosa };
        float len = Vector3.Distance(a, b);
        int count = Mathf.FloorToInt(len / 0.36f);
        Vector3 along = (b - a).normalized;
        Vector3 side = Vector3.Cross(along, Vector3.up).normalized;
        for (int k = 1; k < count; k++)
        {
            float u = k / (float)count;
            Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u));
            Vector3 l = p - along * 0.12f, r = p + along * 0.12f, tip = p + Vector3.down * 0.28f;
            int pal = colors[(k + colorOffset) % colors.Length];
            FairTri(d, l, r, tip, side, pal);
            FairTri(d, l, r, tip, -side, pal);
        }
    }

    // ------------------------------------------------------------------ la vereda (lado de la calle)

    private static void BuildFairSidewalk(Transform g, Mats m, FairMats f)
    {
        var d = new MeshDraft();
        var heads = new MeshDraft();

        // Bolardos a lo largo del cordon (Paso 33: toda la peatonal, de una valla a la otra).
        // Paso 35: tambien mas alla de los bordes (se ven de lejos), menos en el cruce.
        for (float x = StreetWestX + 2f; x <= StreetEastX - 2f; x += 1.6f)
        {
            if (x > CrossWalkX0 - 1f && x < FairWestX + 1f) continue;
            d.Cylinder(new Vector3(x, 0f, -6.2f), 0.09f, 0.85f, 6, FNegro);
            d.Cylinder(new Vector3(x, 0.62f, -6.2f), 0.095f, 0.1f, 6, FAmarillo);
        }

        // Faroles de calle, con el afiche del gato perdido en algunos.
        float[] lamps = { -147f, -134f, -121f, -108f, -95f, -69f, -56f, -43f, -30f, -17f, -4f, 9f, 22f, 35f, 48f, 61f, 74f, 87f, 100f, 113f, 126f, 139f };
        for (int i = 0; i < lamps.Length; i++)
        {
            float x = lamps[i];
            d.Cylinder(new Vector3(x, 0f, -5.9f), 0.08f, 5.6f, 6, FVerde);
            d.Box(new Vector3(x, 5.55f, -6.5f), new Vector3(0.07f, 0.07f, 1.2f), FVerde);
            heads.Box(new Vector3(x, 5.42f, -7.05f), new Vector3(0.28f, 0.12f, 0.45f), FBlanco);
            if (f.gatoBuscado != null && i % 2 == 0 && x > FairWestX && x < FairEastX)
            {
                SignFace(g, "GatoBuscado" + i, new Vector3(x, 1.6f, -5.81f), new Vector2(0.3f, 0.42f), 180f, f.gatoBuscado);
                SignFace(g, "GatoBuscadoB" + i, new Vector3(x, 1.55f, -5.99f), new Vector2(0.3f, 0.42f), 0f, f.gatoBuscado);
            }
        }

        // Arboles en canteros, con bancos entre medio.
        // Paso 45: tronco con ramas y matas de hojas (AtmosphereBuilder.FairDetail.cs).
        float[] trees = { -140.5f, -127.5f, -114.5f, -101.5f, -62.5f, -49.5f, -36.5f, -23.5f, -10.5f, 2.5f, 15.5f, 28.5f, 41.5f, 54.5f, 67.5f, 80.5f, 93.5f, 106.5f, 119.5f, 132.5f };
        var treeDraft = new MeshDraft();
        var treeRng = new System.Random(4501);
        foreach (float x in trees)
        {
            d.Box(new Vector3(x, 0.25f, -4.9f), new Vector3(1.2f, 0.5f, 1.2f), FConcreto);
            d.Box(new Vector3(x, 0.47f, -4.9f), new Vector3(1.0f, 0.06f, 1.0f), FMaderaOscura);
            if (fairPlantsMat != null)
                FairTree(treeDraft, new Vector3(x, 0.5f, -4.9f), 0.92f + (float)treeRng.NextDouble() * 0.16f, treeRng, StreetTreeLeaves);
            else
            {
                d.Cylinder(new Vector3(x, 0.5f, -4.9f), 0.12f, 2.4f, 6, FMaderaOscura);
                FairBall(d, new Vector3(x, 3.4f, -4.9f), 1.25f, FVerde);
                FairBall(d, new Vector3(x + 0.4f, 4.1f, -4.6f), 0.85f, FVerdeClaro);
            }
            AddSolid(g, "Cantero", new Vector3(x, 0.6f, -4.9f), new Vector3(1.2f, 1.2f, 1.2f));
        }
        if (fairPlantsMat != null) FairDraft(g, "Arboles", treeDraft, fairPlantsMat, true);
        foreach (float x in new[] { -134f, -108f, -43f, -17f, -4f, 9f, 22f, 61f, 87f, 113f })
        {
            FairBench(d, new Vector3(x, 0f, -4.6f), 0f);
            AddSolid(g, "Banco", new Vector3(x, 0.4f, -4.6f), new Vector3(1.8f, 0.8f, 0.6f));
        }
        var labels = new MeshDraft(); // Paso 44: la etiqueta de los tachos ("燃えるゴミ")
        foreach (float x in new[] { -121.5f, -58.5f, -40.5f, -12.5f, 5.5f, 18.5f, 37.5f, 74.5f, 100.5f })
        {
            d.Cylinder(new Vector3(x, 0f, -4.3f), 0.25f, 0.85f, 8, FVerde);
            d.Cylinder(new Vector3(x, 0.85f, -4.3f), 0.27f, 0.05f, 8, FNegro);
            if (fairObjectsMat != null) ObjBand(labels, new Vector3(x, 0.5f, -4.3f), 0.254f, 0.22f, 8, ObjStrip("Tachos", 0, 2), 2);
            AddSolid(g, "Tacho", new Vector3(x, 0.45f, -4.3f), new Vector3(0.5f, 0.9f, 0.5f));
        }
        if (fairObjectsMat != null) FairDraft(g, "EtiquetasTachos", labels, fairObjectsMat, false);

        // Parada de colectivo (Paso 33: al principio, donde se baja el jugador).
        const float bx = BusStopX, bz = -5.3f;
        foreach (float sx in new[] { -1.3f, 1.3f })
            d.Box(new Vector3(bx + sx, 1.2f, bz + 0.3f), new Vector3(0.08f, 2.4f, 0.08f), FMetal);
        d.Box(new Vector3(bx, 2.45f, bz), new Vector3(2.9f, 0.08f, 1.3f), FMetal);
        d.Box(new Vector3(bx, 1.4f, bz + 0.62f), new Vector3(2.7f, 1.8f, 0.03f), FPlasticoAzul);
        FairBench(d, new Vector3(bx, 0f, bz + 0.25f), 180f);
        d.Box(new Vector3(bx + 1.7f, 1.5f, bz - 0.4f), new Vector3(0.06f, 3f, 0.06f), FMetal);
        d.Box(new Vector3(bx + 1.7f, 2.9f, bz - 0.4f), new Vector3(0.45f, 0.45f, 0.04f), FAzul);
        // Paso 46: los dos afiches miraban para el lado de la pared (no se veian de ningun lado).
        // Ahora van del lado de adentro del refugio, mirando a la calle, donde se baja el jugador.
        if (f.afiches.Count > 0)
            SignFace(g, "AficheParada", new Vector3(bx - 0.6f, 1.45f, bz + 0.58f), new Vector2(0.6f, 0.8f), 0f, f.afiches[f.afiches.Count / 2]);
        // Lo primero que se ve al bajar del colectivo: el afiche del gato perdido, en la parada.
        if (f.gatoBuscado != null)
            SignFace(g, "GatoBuscadoParada", new Vector3(bx + 0.55f, 1.5f, bz + 0.58f), new Vector2(0.36f, 0.5f), 0f, f.gatoBuscado);
        AddSolid(g, "Parada", new Vector3(bx, 1.2f, bz + 0.45f), new Vector3(2.8f, 2.4f, 0.5f));

        FairDraft(g, "Cosas", d, f.paleta, true);
        FairDraft(g, "LucesFaroles", heads, f.farola, false);
    }

    private static void FairBench(MeshDraft d, Vector3 at, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
        d.Box(P(0f, 0.45f, 0f), AbsV(q * new Vector3(1.8f, 0.06f, 0.45f)), FMadera);
        d.Box(P(0f, 0.75f, -0.2f), AbsV(q * new Vector3(1.8f, 0.3f, 0.05f)), FMadera);
        foreach (float sx in new[] { -0.75f, 0.75f })
            d.Box(P(sx, 0.22f, 0f), AbsV(q * new Vector3(0.06f, 0.44f, 0.4f)), FMetal);
    }

    private static Vector3 AbsV(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    private static void AddSolid(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name + "Collider");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.AddComponent<BoxCollider>().size = size;
    }

    // ------------------------------------------------------------------ detras de los puestos del norte

    private static void BuildFairBackStrip(Transform g, Mats m, FairMats f)
    {
        var d = new MeshDraft();
        var rng = new System.Random(3203);

        // Cajones apilados detras de los puestos.
        for (int i = 0; i < StallCount; i++)
        {
            if (i == 3 || i == 10 || i == 11 || rng.NextDouble() < 0.4) continue;
            float x = StallFirstX + i * StallStep + (float)(rng.NextDouble() - 0.5) * 1.6f;
            int stack = 1 + rng.Next(3);
            for (int k = 0; k < stack; k++)
            {
                int col = rng.NextDouble() < 0.5 ? FMadera : rng.NextDouble() < 0.5 ? FPlasticoAzul : FRojo;
                d.Box(new Vector3(x + k * 0.03f, 0.17f + k * 0.34f, 6.45f), new Vector3(0.55f, 0.32f, 0.4f), col);
            }
        }

        // El generador y sus cables por el piso hasta algunos puestos.
        const float gx = -1.5f, gz = 9f;
        d.Box(new Vector3(gx, 0.4f, gz), new Vector3(1.2f, 0.8f, 0.7f), FAmarillo);
        d.Box(new Vector3(gx, 0.85f, gz), new Vector3(1.0f, 0.1f, 0.5f), FNegro);
        d.Cylinder(new Vector3(gx + 0.45f, 0.9f, gz), 0.04f, 0.3f, 6, FMetal);
        AddSolid(g, "Generador", new Vector3(gx, 0.45f, gz), new Vector3(1.2f, 0.9f, 0.7f));
        var cables = new List<Span>();
        foreach (float x in new[] { -13f, -6.5f, 0f, 13f, 19.5f })
            cables.Add(new Span(new Vector3(gx, 0.06f, gz), new Vector3(x, 0.06f, 6.1f), 0f, 0.02f));
        CablesChild(g, "Feria_CablesPiso", cables, m);

        // Mesas plegables y banquitos de plastico en el hueco de la fila (frente al puesto 3).
        float sx = StallFirstX + 3 * StallStep;
        foreach (var (tx, tz) in new[] { (sx - 1.1f, 5.2f), (sx + 1.1f, 8.4f), (sx - 0.8f, 9.8f) })
        {
            d.Box(new Vector3(tx, 0.72f, tz), new Vector3(0.9f, 0.04f, 0.9f), FBlanco);
            d.Box(new Vector3(tx, 0.36f, tz), new Vector3(0.06f, 0.72f, 0.06f), FMetal);
            AddSolid(g, "Mesa", new Vector3(tx, 0.4f, tz), new Vector3(0.9f, 0.8f, 0.9f));
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + 0.4f;
                var p = new Vector3(tx + Mathf.Cos(a) * 0.7f, 0f, tz + Mathf.Sin(a) * 0.7f);
                d.Cylinder(p, 0.15f, 0.42f, 6, FRojo);
            }
        }

        // Motos estacionadas contra las fachadas, al este del callejon.
        for (int k = 0; k < 3; k++)
        {
            float x = 20f + k * 1.4f;
            d.Box(new Vector3(x, 0.45f, 11.2f), new Vector3(0.35f, 0.5f, 1.3f), new[] { FRojo, FBlanco, FAzul }[k]);
            d.Cylinder(new Vector3(x, 0f, 10.65f), 0.22f, 0.12f, 8, FNegro);
            d.Cylinder(new Vector3(x, 0f, 11.75f), 0.22f, 0.12f, 8, FNegro);
            d.Box(new Vector3(x, 0.95f, 10.75f), new Vector3(0.6f, 0.05f, 0.05f), FMetal);
            AddSolid(g, "Moto", new Vector3(x, 0.5f, 11.2f), new Vector3(0.5f, 1f, 1.4f));
        }

        // Una maquina expendedora contra la pared, al oeste.
        if (VendingReady)
        {
            // Paso 45: con la vitrina hundida, latas y vidrio (FairDetail.cs).
            var vb = new MeshDraft(); var vs = new MeshDraft(); var vg = new MeshDraft();
            FairVendingMachine(vb, vs, vg, new Vector3(-6f, 0f, 11.55f), 0f, new System.Random(4511));
            FairVendingFlush(g, "Maquina", vb, vs, vg);
        }
        else
        {
            d.Box(new Vector3(-6f, 0.95f, 11.55f), new Vector3(1.0f, 1.9f, 0.7f), FBlanco);
            BoxChild(g, "PanelMaquina", m.maquinaLuz, new Vector3(-6f, 1.2f, 11.19f), new Vector3(0.8f, 0.9f, 0.02f), Vector3.zero);
        }
        AddSolid(g, "Maquina", new Vector3(-6f, 0.95f, 11.55f), new Vector3(1f, 1.9f, 0.7f));

        // Bolsas de basura junto a un poste.
        TrashMeshSet trash = TrashMeshes();
        CreateTrashBag(g, "Bolsa0", new Vector3(-21f, 0f, 11.3f), 20f, m, trash);
        CreateTrashBag(g, "Bolsa1", new Vector3(-20.5f, 0f, 11.5f), 80f, m, trash);
        CreateTrashBag(g, "Bolsa2", new Vector3(27f, 0f, 11.4f), 140f, m, trash);

        FairDraft(g, "Cosas", d, f.paleta, true);
    }

    // ------------------------------------------------------------------ arco de entrada

    private static void BuildFairGate(Transform g, Mats m, FairMats f)
    {
        const float x = -30.5f, z0 = -1.6f, z1 = 4.6f;
        float zc = (z0 + z1) * 0.5f, span = z1 - z0;
        var d = new MeshDraft();
        foreach (float z in new[] { z0, z1 })
        {
            d.Box(new Vector3(x, 0.2f, z), new Vector3(0.6f, 0.4f, 0.6f), FConcreto);
            SolidBoxChild(g, "Pilar", m.torii, new Vector3(x, 2.4f, z), new Vector3(0.32f, 4.8f, 0.32f), Vector3.zero);
        }
        BoxChild(g, "VigaBaja", m.torii, new Vector3(x, 4.0f, zc), new Vector3(0.24f, 0.24f, span), Vector3.zero);
        BoxChild(g, "VigaAlta", m.torii, new Vector3(x, 4.65f, zc), new Vector3(0.3f, 0.26f, span + 1.2f), Vector3.zero);
        BoxChild(g, "Techo", m.teja, new Vector3(x, 4.9f, zc), new Vector3(0.9f, 0.18f, span + 1.6f), Vector3.zero);
        if (fairFiestaMat != null)
        {
            // Paso 45: la placa de madera con "夏祭り" y una fila de farolitos (FairDetail.cs).
            d.Box(new Vector3(x, 4.33f, zc), new Vector3(0.18f, 0.56f, 2.16f), FMaderaOscura);
            GateFiesta(g, x, zc, span, m, f);
        }
        else
        {
            d.Box(new Vector3(x, 4.33f, zc), new Vector3(0.18f, 0.5f, 1.85f), FNegro);
            SignFace(g, "PlacaOeste", new Vector3(x - 0.1f, 4.33f, zc), new Vector2(1.7f, 0.53f), -90f + 180f, f.arco);
            SignFace(g, "PlacaEste", new Vector3(x + 0.1f, 4.33f, zc), new Vector2(1.7f, 0.53f), -90f, f.arco);
        }
        FairDraft(g, "Bases", d, f.paleta, true);

        // Dos faroles grandes colgando del arco y el afiche del gato en un pilar.
        var big = new List<Matrix4x4>
        {
            Matrix4x4.TRS(new Vector3(x, 3.1f, zc - 1.6f), Quaternion.identity, Vector3.one * 1.8f),
            Matrix4x4.TRS(new Vector3(x, 3.1f, zc + 1.6f), Quaternion.identity, Vector3.one * 1.8f),
        };
        FairLanterns(g, "FarolesGrandes", big, LanternDesign.Rojo, m.farolTela);
        if (f.gatoBuscado != null)
            SignFace(g, "GatoBuscado", new Vector3(x + 0.17f, 1.5f, z1), new Vector2(0.3f, 0.42f), -90f, f.gatoBuscado);
    }

    // ------------------------------------------------------------------ escenario

    private static void BuildFairStage(Transform g, Mats m, FairMats f)
    {
        const float x0 = 28.6f, x1 = 33.8f, z0 = -0.9f, z1 = 3.9f;
        float xc = (x0 + x1) * 0.5f, zc = (z0 + z1) * 0.5f;
        var d = new MeshDraft();
        d.Box(new Vector3(xc, 0.25f, zc), new Vector3(x1 - x0, 0.5f, z1 - z0), FMadera);
        d.Box(new Vector3(x0 - 0.25f, 0.12f, zc), new Vector3(0.5f, 0.24f, 1.4f), FMaderaOscura);
        AddSolid(g, "Tarima", new Vector3(xc, 0.25f, zc), new Vector3(x1 - x0, 0.5f, z1 - z0));
        foreach (float z in new[] { z0 + 0.1f, z1 - 0.1f })
            d.Box(new Vector3(x1 - 0.1f, 2.0f, z), new Vector3(0.1f, 3.0f, 0.1f), FMetal);
        d.Box(new Vector3(x1 - 0.1f, 3.5f, zc), new Vector3(0.1f, 0.1f, z1 - z0), FMetal);
        if (fairFiestaMat != null)
        {
            // Paso 45: telon, tela roja y blanca, cartel, taiko con su piel y farolitos (FairDetail.cs).
            d.Box(new Vector3(x1 - 0.12f, 2.0f, zc), new Vector3(0.04f, 2.2f, 4.1f), FMaderaOscura); // marco del telon
            d.Box(new Vector3(30.8f, 0.68f, zc), new Vector3(0.55f, 0.36f, 0.95f), FMaderaOscura);   // soporte del taiko
            d.Box(new Vector3(30.8f, 0.95f, zc - 0.36f), new Vector3(0.08f, 0.3f, 0.08f), FMaderaOscura);
            d.Box(new Vector3(30.8f, 0.95f, zc + 0.36f), new Vector3(0.08f, 0.3f, 0.08f), FMaderaOscura);
            StageFiesta(g, x0, x1, z0, z1, m, f);
        }
        else
        {
            SignFace(g, "Telon", new Vector3(x1 - 0.18f, 2.05f, zc), new Vector2(3.9f, 2.6f), 90f, f.escenario);
            // Taiko en su soporte y uno chico.
            d.Box(new Vector3(30.8f, 0.8f, zc), new Vector3(0.5f, 0.6f, 0.9f), FMaderaOscura);
            d.Cylinder(new Vector3(30.8f, 1.1f, zc), 0.45f, 0.6f, 10, FMadera);
            d.Cylinder(new Vector3(30.8f, 1.7f, zc), 0.42f, 0.02f, 10, FCrema);
            d.Cylinder(new Vector3(32.2f, 0.5f, zc + 1.2f), 0.25f, 0.4f, 8, FRojo);
            d.Cylinder(new Vector3(32.2f, 0.9f, zc + 1.2f), 0.23f, 0.02f, 8, FCrema);
        }
        FairDraft(g, "Tarima", d, f.paleta, true);
        // El toldo mira al oeste (hacia la gente): girado -90, su frente (+Z local) queda hacia -X.
        GameObject roof = MeshChild(g, "Toldo", CanopyMesh(z1 - z0 + 0.4f, x1 - x0 - 0.2f, 3.6f, 3.3f, 0.3f), f.toldos[0], new Vector3(x0 + 0.05f, 0f, zc));
        roof.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        roof.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
    }

    // ------------------------------------------------------------------ limites

    /// <summary>
    /// Paso 35: sin vallas. Paredes invisibles donde el personaje no quiere seguir (el cordon del
    /// cruce, la vereda de la transversal, la otra punta pasando el escenario y el cordon de la
    /// calle), cada una con su franja de pensamientos (ThoughtZone).
    /// </summary>
    private static void BuildFairBounds(Transform g, FairMats f)
    {
        AddSolid(g, "BordeCruce", new Vector3(FairWestX - 0.15f, 1.5f, 2.75f), new Vector3(0.3f, 3f, 18.5f));
        AddSolid(g, "BordeVeredaTrans", new Vector3((FairWestX + CrossWalkX1) * 0.5f, 1.5f, FairBackZ + 0.15f), new Vector3(CrossWalkX1 - FairWestX, 3f, 0.3f));
        AddSolid(g, "BordeEste", new Vector3(FairEastX + 0.15f, 1.5f, 2.75f), new Vector3(0.3f, 3f, 18.5f));
        AddSolid(g, "Cordon", new Vector3((FairWestX + FairEastX) * 0.5f, 1.5f, -6.35f), new Vector3(FairEastX - FairWestX + 1f, 3f, 0.3f));

        string[] back =
        {
            "Recién crucé. No tengo ganas de volver.",
            "La feria está para el otro lado.",
            "¿Dar toda la vuelta a la manzana? Ahora no.",
        };
        string[] further =
        {
            "Más allá ya no hay feria. Mejor vuelvo.",
            "Todavía no vi bien la feria.",
            "Por ahí no hay nada que me interese.",
        };
        string[] street =
        {
            "Con estos autos, mejor no cruzar.",
            "No tengo nada que hacer del otro lado.",
        };
        Zone("NoQuiereIrCruce", new Vector3(FairWestX + 0.7f, 1.5f, 2.75f), new Vector3(1.4f, 3f, 18.5f), back);
        Zone("NoQuiereIrTransversal", new Vector3((FairWestX + CrossWalkX1) * 0.5f, 1.5f, FairBackZ - 0.6f), new Vector3(CrossWalkX1 - FairWestX, 3f, 1.3f), back);
        Zone("NoQuiereIrMasAlla", new Vector3(FairEastX - 0.7f, 1.5f, 2.75f), new Vector3(1.4f, 3f, 18.5f), further);
        Zone("NoQuiereCruzarLaCalle", new Vector3((FairWestX + FairEastX) * 0.5f, 1.5f, -5.6f), new Vector3(FairEastX - FairWestX, 3f, 1.3f), street);

        void Zone(string name, Vector3 center, Vector3 size, string[] lines)
        {
            var go = new GameObject(name);
            go.transform.SetParent(g, false);
            go.transform.localPosition = center;
            go.AddComponent<ThoughtZone>().Setup(size, lines);
        }
    }

    // ------------------------------------------------------------------ la salida (el callejon)

    /// <summary>
    /// El callejon detras de la feria (x de 7 a 10, de z = 12 a 22): paredes de ladrillo con pisos
    /// arriba que sobresalen, piso mojado, un farol rojo en la entrada, un cartel, el afiche del gato,
    /// el fondo oscuro, el gato que guia (LeadingCat) y el fin del capitulo (ChapterExit) a 6 m.
    /// </summary>
    private static void BuildFairExit(Transform world, Mats m, FairMats f, Transform player)
    {
        Transform g = Group(world, "Callejon");
        float xc = (AlleyX0 + AlleyX1) * 0.5f, z0 = FairBackZ, z1 = FairBackZ + AlleyDepth, zc = (z0 + z1) * 0.5f;

        foreach (bool left in new[] { true, false })
        {
            Transform side = Group(g, left ? "ParedOeste" : "ParedEste");
            side.localPosition = new Vector3(left ? AlleyX0 : AlleyX1, 0f, zc);
            side.localRotation = Quaternion.Euler(0f, left ? 0f : 180f, 0f);
            SolidBoxChild(side, "PlantaBaja", m.pared, new Vector3(-0.15f, 1.5f, 0f), new Vector3(0.3f, 3f, AlleyDepth), Vector3.zero);
            // Paso 34: el relleno de arriba llega a 8 pisos (24 m), como los edificios de al lado.
            BuildBuildingSide(side, "Feria_Callejon" + (left ? "O" : "E"), AlleyDepth - 1f, 4, left ? 971 : 972, true, m, fillTo: 8);
        }
        // El fondo: oscuro, como si el callejon siguiera y doblara.
        SolidBoxChild(g, "Fondo", m.hueco, new Vector3(xc, 3f, z1), new Vector3(AlleyX1 - AlleyX0, 6f, 0.3f), Vector3.zero);
        AddSolid(g, "PisoCallejon", new Vector3(xc, -0.1f, zc), new Vector3(AlleyX1 - AlleyX0, 0.2f, AlleyDepth));

        // La entrada: farol rojo, cables, un cartel vertical y el afiche del gato.
        GameObject farol = AssetDatabase.LoadAssetAtPath<GameObject>(FarolPath);
        if (farol != null)
        {
            var f1 = (GameObject)PrefabUtility.InstantiatePrefab(farol, g);
            f1.transform.localPosition = new Vector3(xc, 3.2f, z0 + 0.8f);
            var f2 = (GameObject)PrefabUtility.InstantiatePrefab(farol, g);
            f2.transform.localPosition = new Vector3(xc + 0.4f, 3.2f, z0 + 5.5f);
        }
        var cables = new List<Span>
        {
            new Span(new Vector3(AlleyX0, 3.25f, z0 + 0.8f), new Vector3(AlleyX1, 3.25f, z0 + 0.8f), 0.08f),
            new Span(new Vector3(AlleyX0, 3.25f, z0 + 5.5f), new Vector3(AlleyX1, 3.25f, z0 + 5.5f), 0.1f),
            new Span(new Vector3(AlleyX0, 3.6f, z0 + 2f), new Vector3(AlleyX1, 3.4f, z0 + 7f), 0.3f),
        };
        CablesChild(g, "Feria_CablesCallejon", cables, m);
        if (f.nobori.Count > 0)
        {
            Material v = f.nobori.Find(s => s.name.Contains("jp")) ?? f.nobori[0];
            Vector2 size = FitSign(v, 0.4f, 1.6f);
            SignFace(g, "CartelEntrada", new Vector3(AlleyX0 + 0.03f, 2.0f, z0 + 1.6f), size, -90f, v);
        }
        if (f.gatoBuscado != null)
            SignFace(g, "GatoBuscado", new Vector3(AlleyX1 - 0.03f, 1.5f, z0 + 1.2f), new Vector2(0.3f, 0.42f), 90f, f.gatoBuscado);

        // El fin del capitulo, el tapon de la entrada y el recorrido del gato (Paso 33).
        var exit = new GameObject("FinDelCapitulo");
        exit.transform.SetParent(g, false);
        exit.transform.localPosition = new Vector3(xc, 1.5f, z0 + 6.5f);
        exit.AddComponent<ChapterExit>().Setup("Prototipo", player, new Vector3(AlleyX1 - AlleyX0, 3f, 2f));
        AlleyGate gate = BuildAlleyGate(g, m, f);
        BuildCatTrail(world, f, player, gate, exit,
            new[] { new Vector3(xc, 0f, z0 + 3f), new Vector3(xc + 0.2f, 0f, z0 + 7f), new Vector3(xc, 0f, z1 - 0.5f) });
    }

    /// <summary>Un gato blanco con manchas negras, sentado, mirando hacia la feria (low poly).</summary>
    private static LeadingCat BuildLeadingCat(Transform parent, string name, FairMats f, Transform player, Vector3 at, float yaw,
        Vector3[] path, float callDistance = 6f)
    {
        Transform cat = Group(parent, name);
        cat.localPosition = at;
        cat.localRotation = Quaternion.Euler(0f, yaw, 0f);
        cat.localScale = Vector3.one * 1.25f; // un poco mas grande que uno real: si no, en la penumbra no se ve

        // Paso 41: el gato con esqueleto (Prefabs/Gato, hecho en Blender). Si falta el modelo, el de cajas.
        CatRig rig = PlaceCat(cat, "Modelo", false);
        Transform head = null, tail = null;
        if (rig == null)
        {
            var body = new MeshDraft();
            body.Box(new Vector3(0f, 0.13f, -0.05f), new Vector3(0.17f, 0.17f, 0.32f), FBlanco);
            body.Box(new Vector3(0f, 0.2f, 0.07f), new Vector3(0.15f, 0.2f, 0.12f), FBlanco);
            body.Box(new Vector3(0.03f, 0.2f, -0.1f), new Vector3(0.175f, 0.09f, 0.14f), FNegro);
            foreach (float sx in new[] { -0.05f, 0.05f })
                body.Box(new Vector3(sx, 0.04f, 0.1f), new Vector3(0.04f, 0.08f, 0.04f), FBlanco);
            FairDraft(cat, "Cuerpo", body, f.paleta, true);
            head = Group(cat, "Cabeza");
            head.localPosition = new Vector3(0f, 0.32f, 0.1f);
            var h = new MeshDraft();
            h.Box(Vector3.zero, new Vector3(0.13f, 0.11f, 0.11f), FBlanco);
            h.Box(new Vector3(0.035f, 0.035f, -0.01f), new Vector3(0.07f, 0.05f, 0.1f), FNegro);
            foreach (float sx in new[] { -0.04f, 0.04f })
                FairTri(h, new Vector3(sx - 0.025f, 0.05f, 0f), new Vector3(sx + 0.025f, 0.05f, 0f), new Vector3(sx, 0.1f, 0f), Vector3.forward, sx < 0f ? FBlanco : FNegro);
            h.Box(new Vector3(-0.03f, 0.01f, 0.056f), new Vector3(0.02f, 0.015f, 0.005f), FVerdeClaro);
            h.Box(new Vector3(0.03f, 0.01f, 0.056f), new Vector3(0.02f, 0.015f, 0.005f), FVerdeClaro);
            FairDraft(head, "Malla", h, f.paleta, true);
            tail = Group(cat, "Cola");
            tail.localPosition = new Vector3(0f, 0.08f, -0.2f);
            var t = new MeshDraft();
            t.Box(new Vector3(0.06f, 0.0f, -0.1f), new Vector3(0.035f, 0.035f, 0.22f), FNegro);
            t.Box(new Vector3(0.11f, 0.03f, -0.2f), new Vector3(0.035f, 0.035f, 0.08f), FNegro);
            FairDraft(tail, "Malla", t, f.paleta, true);
        }

        AudioSource voice = NewSource(cat, "Voz", null, false, 40);
        voice.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        Make3D(voice, 2f, 28f);
        LeadingCat leading = cat.gameObject.AddComponent<LeadingCat>();
        if (rig != null) leading.Setup(player, rig, voice, LoadRealSounds("Gato"), path);
        else leading.Setup(player, head, tail, voice, LoadRealSounds("Gato"), path);
        var so = new SerializedObject(leading);
        so.FindProperty("callDistance").floatValue = callDistance;
        so.ApplyModifiedPropertiesWithoutUndo();
        return leading;
    }

    // ================================================================== ayudas de malla

    private static GameObject FairDraft(Transform parent, string name, MeshDraft d, Material mat, bool shadows)
    {
        if (d.v.Count == 0) return null;
        // Paso 44: lo que se dibuja con la paleta sale con la paleta de texturas (FeriaAtlas).
        if (mat != null && mat == fairPaletteMat && fairAtlasMat != null) mat = fairAtlasMat;
        var mesh = new Mesh { name = parent.name + "_" + name };
        mesh.indexFormat = d.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        Apply(mesh, d.v, d.n, d.t, d.uv);
        mesh.SetUVs(3, MeterUVs(d.v, d.n)); // Paso 44: para la paleta de texturas (FairAtlas.cs)
        GameObject go = MeshChild(parent, name, mesh, mat, Vector3.zero);
        go.GetComponent<MeshRenderer>().shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    /// <summary>Muchas copias de una malla (farolitos) juntas en una sola, con un material.</summary>
    private static void CombinedChild(Transform parent, string name, Mesh source, List<Matrix4x4> where, Material mat)
    {
        if (where.Count == 0 || source == null) return;
        var parts = new CombineInstance[where.Count];
        for (int i = 0; i < where.Count; i++) parts[i] = new CombineInstance { mesh = source, transform = where[i] };
        var mesh = new Mesh { name = parent.name + "_" + name };
        mesh.indexFormat = source.vertexCount * where.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.CombineMeshes(parts, true, true);
        GameObject go = MeshChild(parent, name, mesh, mat, Vector3.zero);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void FairTri(MeshDraft d, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, int palette)
    {
        Vector2 uv = PaletteUV(palette);
        int first = d.v.Count;
        AddTriangle(d.v, d.n, d.t, a, b, c, outward);
        for (int i = first; i < d.v.Count; i++) { d.uv.Add(uv); d.c.Add(FairNoWindow); }
    }

    /// <summary>Una "bola" de 8 caras (octaedro): frutas, globos, copas de arboles. Muy PS1.</summary>
    private static void FairBall(MeshDraft d, Vector3 c, float r, int palette)
    {
        Vector3 up = c + Vector3.up * r, down = c + Vector3.down * r * 0.85f;
        Vector3[] ring = { c + Vector3.right * r, c + Vector3.forward * r, c + Vector3.left * r, c + Vector3.back * r };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = ring[i], b = ring[(i + 1) % 4];
            FairTri(d, up, a, b, (up + a + b) / 3f - c, palette);
            FairTri(d, down, b, a, (down + a + b) / 3f - c, palette);
        }
    }

    private static Mesh BallMesh()
    {
        var d = new MeshDraft();
        FairBall(d, Vector3.zero, 1f, FBlanco);
        var mesh = new Mesh { name = "Bola" };
        Apply(mesh, d.v, d.n, d.t, d.uv);
        return mesh;
    }
}
