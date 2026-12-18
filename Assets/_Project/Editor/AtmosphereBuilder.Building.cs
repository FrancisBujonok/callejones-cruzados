using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Paso 57: el PROTOTIPO del capitulo 3, "Llegué" (escena Scenes/Edificio.unity).
///
/// Sale de los callejones a una calle normal de noche y a un edificio de azulejo blanco con
/// barcitos adentro (inspirado en un edificio de Dogenzaka, Shibuya, y en The Exit 8, mezclado con
/// carteles de Corea, Taiwan, Vietnam y Japon). Sirve para ver escalas y medidas del mapa.
///
/// Medidas (en metros; el edificio va de x -8 a 8 y de z 2 a 20, la fachada mira a -Z):
/// - Cada piso mide 3 m. Se pisa en 5 niveles: 1F (y 0), 2F (3), 3F (6), 5F (9), 6F (12): no hay 4.
/// - Pasillo de entrada: 2.4 de ancho, 2.75 de alto, de z 2 a z 8, con dos barcitos a los costados.
/// - Galeria de cada piso: una franja al sur (z 8 a 10, x -6 a 6) y otra al oeste (x -6 a -3, z 10
///   a 16), alrededor del patio de luz (x -3 a 3, z 10 a 16), abierto al cielo.
/// - Caja de escalera: x 3 a 6, z 10 a 16, cerrada. Dos tramos por piso de 10 escalones (0.15 de alto
///   y 0.30 de pisada) con descanso a media altura (z 14.5 a 16). StairLoop esta en el descanso
///   entre el 3F y el 5F.
/// - La calle: vereda de 4 m, calle de 10 m, y enfrente una tienda 24 h.
///
/// Paso 58: suena a tubos fluorescentes (uno titila), a un aire acondicionado y a la ciudad lejos;
/// sin charla de gente. Techo de placas, baranda de reja, zocalo y azulejo mas parecido al real.
///
/// Menu: Callejones > Edificio (capitulo 3, prototipo). La primera vez copia la escena de la feria
/// (jugador, interfaz, celular y flujo) y le saca el mundo de la feria; despues solo rehace "Edificio".
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string BuildingScenePath = Root + "/Scenes/Edificio.unity";
    private const string BuildingTexDir = Root + "/Textures/Edificio";
    private const string BuildingMatDir = MaterialsDir + "/Edificio";
    private const float FloorH = 3f;
    private static readonly string[] BuildingFloors = { "1F", "2F", "3F", "5F", "6F" };

    private static Dictionary<string, Material> bMats;
    private static Dictionary<string, BDraft> bDrafts;

    // ================================================================== menu

    [MenuItem("Callejones/Edificio (capitulo 3, prototipo)", priority = 34)]
    public static void BuildingMenu()
    {
        if (!CanRun()) return;
        Scene current = SceneManager.GetActiveScene();
        if (current.isDirty && !string.IsNullOrEmpty(current.path)) EditorSceneManager.SaveScene(current);

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BuildingScenePath) == null &&
            !AssetDatabase.CopyAsset(FairScenePath, BuildingScenePath))
        {
            EditorUtility.DisplayDialog("Callejones", "No pude copiar la escena de la feria. ¿Existe " + FairScenePath + "?", "OK");
            return;
        }
        Scene scene = EditorSceneManager.OpenScene(BuildingScenePath);
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "Feria" || root.name == "Edificio") Object.DestroyImmediate(root);

        BuildBuildingScene();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddSceneToBuild(BuildingScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[Callejones] Edificio (prototipo del capitulo 3) listo en " + BuildingScenePath + ".");
    }

    private static void AddSceneToBuild(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene s in list) if (s.path == path) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static void BuildBuildingScene()
    {
        bMats = new Dictionary<string, Material>();
        bDrafts = new Dictionary<string, BDraft>();
        var world = new GameObject("Edificio").transform;

        SetupBuildingNight();
        SetupBuildingFlow();

        BuildStreet(world);
        BuildNeighbors(world);
        BuildBuildingShell(world);
        BuildEntrance(world);
        Light[] floor3Lights = BuildGalleries(world, out Renderer[] plates3, out Renderer[] doors3, out Transform goalDoor);
        BuildStairShaft(world);
        BuildPatio(world);
        BuildBuildingPeople(world);
        FlushDrafts(world);

        // Lo que pasa: la señal, mamá, el 3F que es el 4F, la escalera que vuelve.
        var director = new GameObject("Director").AddComponent<BuildingDirector>();
        director.transform.SetParent(world, false);
        var doors4 = new Material[4];
        for (int i = 0; i < 4; i++) doors4[i] = SignMat("Puerta_4" + "ABCD"[i]);
        director.Setup(plates3, SignMat("Piso_4F"), doors3, doors4, floor3Lights, goalDoor);
        var loop = new GameObject("EscaleraQueVuelve").AddComponent<StairLoop>();
        loop.transform.SetParent(world, false);
        float m2 = 2 * FloorH + 1.5f; // el descanso entre el 3F y el 5F
        loop.Setup(new Vector3(3f, m2 - 1.2f, 14.4f), new Vector3(6f, m2 + 2.4f, 16f), 4.5f, FloorH, 2, director);
    }

    // ================================================================== noche, jugador y flujo

    private static void SetupBuildingNight()
    {
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional)
            {
                l.name = "Luna";
                l.color = new Color(0.5f, 0.6f, 0.85f);
                l.intensity = 0.12f;
                l.shadows = LightShadows.None;
                l.transform.rotation = Quaternion.Euler(60f, -35f, 0f);
            }
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.075f, 0.08f, 0.1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.028f;
        RenderSettings.fogColor = new Color(0.05f, 0.055f, 0.07f);
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (c.CompareTag("MainCamera"))
            {
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = new Color(0.035f, 0.04f, 0.055f);
            }
    }

    private static void SetupBuildingFlow()
    {
        var player = Object.FindFirstObjectByType<FirstPersonController>();
        if (player != null)
        {
            Vector3 p = player.transform.position;
            player.transform.position = new Vector3(0f, p.y, -7.5f);
            player.transform.rotation = Quaternion.identity; // mirando al edificio (+Z)
        }
        var flow = Object.FindFirstObjectByType<GameFlow>();
        if (flow != null)
        {
            var so = new SerializedObject(flow);
            so.FindProperty("chapterNumber").stringValue = "CAPÍTULO 3";
            so.FindProperty("chapterName").stringValue = "Llegué";
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ================================================================== la calle

    private static void BuildStreet(Transform world)
    {
        Transform g = BGroup(world, "Calle");
        D("asfalto", 4f).Box(new Vector3(-32f, -0.2f, -12f), new Vector3(32f, 0f, -2f));
        D("vereda").Box(new Vector3(-32f, -0.2f, -2f), new Vector3(32f, 0.02f, 2f));
        D("vereda").Box(new Vector3(-32f, -0.2f, -14f), new Vector3(32f, 0.02f, -12f));
        for (float x = -30f; x < 30f; x += 6f) // linea de la calle
            D("pintura").Box(new Vector3(x, 0f, -7.1f), new Vector3(x + 3f, 0.012f, -6.9f));

        // Enfrente: una tienda 24 h y maquinas expendedoras (lo unico muy iluminado).
        D("oscuro", 2f).Box(new Vector3(-32f, 0f, -34f), new Vector3(32f, 14f, -14f));
        BSign(g, "VidrioTienda", BMat("TiendaLuz", null, new Color(0.9f, 0.97f, 0.95f), true, 1.6f),
            new Vector3(-3f, 1.35f, -13.98f), new Vector2(6f, 2.6f), Vector3.forward);
        BSign(g, "CartelTienda", SignMat("Cartel_Tienda", true), new Vector3(-3f, 3.05f, -13.97f), new Vector2(6f, 0.75f), Vector3.forward);
        BLight(g, "LuzTienda", new Vector3(-3f, 2.4f, -12.6f), new Color(0.85f, 0.95f, 1f), 2.2f, 9f);
        for (int i = 0; i < 2; i++)
        {
            float x = 1.2f + i * 1.1f;
            D("maquina").Box(new Vector3(x, 0f, -14f), new Vector3(x + 1f, 1.85f, -13.25f));
            BSign(g, "Maquina" + i, BMat("MaquinaLuz", null, new Color(0.8f, 0.9f, 1f), true, 1.2f),
                new Vector3(x + 0.5f, 1.2f, -13.24f), new Vector2(0.8f, 0.9f), Vector3.forward);
        }
        BLight(g, "LuzMaquinas", new Vector3(2.3f, 1.6f, -12.8f), new Color(0.8f, 0.9f, 1f), 0.9f, 4f);
        // persianas bajas al lado de la tienda
        for (int i = 0; i < 4; i++)
            BSign(g, "Persiana" + i, BMat("Persiana", "Hormigon", new Color(0.45f, 0.47f, 0.5f)),
                new Vector3(-18f + i * 7.5f + (i >= 2 ? 6f : 0f), 1.4f, -13.98f), new Vector2(4.5f, 2.8f), Vector3.forward);

        // Faroles de la calle.
        foreach (float x in new[] { -18f, -6f, 9f, 21f }) // ninguno tapa la entrada (x 0)
        {
            D("metal").Box(new Vector3(x - 0.08f, 0f, -1.75f), new Vector3(x + 0.08f, 6f, -1.6f));
            D("metal").Box(new Vector3(x - 0.06f, 5.85f, -3.2f), new Vector3(x + 0.06f, 6f, -1.6f));
            BSign(g, "Lampara", BMat("LamparaCalle", null, new Color(1f, 0.92f, 0.75f), true, 2f),
                new Vector3(x, 5.83f, -3f), new Vector2(0.3f, 0.5f), Vector3.down);
            BLight(g, "Farol", new Vector3(x, 5.6f, -3f), new Color(1f, 0.88f, 0.7f), 2.4f, 13f);
        }

        // Paredes invisibles en las puntas de la calle.
        BInvisible(g, "LimiteOeste", new Vector3(-31f, 2f, -6f), new Vector3(0.5f, 4f, 16f));
        BInvisible(g, "LimiteEste", new Vector3(31f, 2f, -6f), new Vector3(0.5f, 4f, 16f));

        // La ciudad, lejos: un rumor sin voces (Paso 58).
        BSound(g, "Ciudad", "Edificio_Ciudad", new Vector3(0f, 2f, -7f), 0.22f, 10f, 45f, false);
    }

    /// <summary>Edificios vecinos (mismo lado), con ventanas y carteles de varios paises.</summary>
    private static void BuildNeighbors(Transform world)
    {
        Transform g = BGroup(world, "Vecinos");
        var rng = new System.Random(57);
        float[,] blocks = { { -30f, -19f, 21f }, { -19f, -8f, 12f }, { 8f, 17f, 24f }, { 17f, 30f, 15f } };
        string[] verticals = { "V5_tw_01_rojo", "V5_kr_01_rojo", "V2_jp_01_papel", "V5_tw_04_rojo", "V2_kr_02_papel", "V5_jp_02_papel" };
        string[] boxes = { "S_kr_02_neon-cian", "S_tw_06_neon-rosa", "N_jp_01_neon-verde", "S_jp_01_caja-rojo" };
        for (int b = 0; b < 4; b++)
        {
            float x0 = blocks[b, 0], x1 = blocks[b, 1], h = blocks[b, 2];
            D("oscuro", 2f).Box(new Vector3(x0, 0f, 2.2f), new Vector3(x1, h, 22f));
            for (float y = 4f; y < h - 1f; y += 3f)
                for (float x = x0 + 1.5f; x < x1 - 1f; x += 2.6f)
                {
                    double r = rng.NextDouble();
                    string tex = r < 0.18 ? "Ventana_Luz" : r < 0.28 ? "Ventana_Fria" : "Ventana_Oscura";
                    BSign(g, "Ventana", WindowMat(tex), new Vector3(x, y, 2.18f), new Vector2(1.3f, 1.3f), Vector3.back);
                }
            // planta baja: persiana o local, y un cartel colgando
            BSign(g, "Local" + b, BMat("Persiana", "Hormigon", new Color(0.45f, 0.47f, 0.5f)),
                new Vector3((x0 + x1) / 2f, 1.4f, 2.18f), new Vector2(x1 - x0 - 3f, 2.8f), Vector3.back);
            Material v = CartelMat(verticals[rng.Next(verticals.Length)]);
            float sx = b < 2 ? x1 - 1.2f : x0 + 1.2f;
            BDoubleSign(g, "Vertical" + b, v, new Vector3(sx, 6f, 1.5f), 4f, Vector3.right);
            Material s = CartelMat(boxes[b]);
            if (s != null) BSign(g, "Caja" + b, s, new Vector3((x0 + x1) / 2f, 3.3f, 2.17f), CartelSize(s, 0.7f), Vector3.back);
        }
    }

    // ================================================================== el edificio

    /// <summary>La caja: fachada de azulejo blanco, paredes de los costados, techo y la placa.</summary>
    private static void BuildBuildingShell(Transform world)
    {
        Transform g = BGroup(world, "Fachada");
        // Fachada (z 2), con la entrada (x -1.2 a 1.2, 2.6 de alto). Sube a 18 m (pretil).
        D("azulejo").Box(new Vector3(-8f, 0f, 1.85f), new Vector3(-1.4f, 18f, 2.15f));
        D("azulejo").Box(new Vector3(1.4f, 0f, 1.85f), new Vector3(8f, 18f, 2.15f));
        D("azulejo").Box(new Vector3(-1.4f, 2.75f, 1.85f), new Vector3(1.4f, 18f, 2.15f));
        D("hormigon", 2f).Box(new Vector3(-8.2f, 0f, 2f), new Vector3(-8f, 18f, 20f));
        D("hormigon", 2f).Box(new Vector3(8f, 0f, 2f), new Vector3(8.2f, 18f, 20f));
        D("hormigon", 2f).Box(new Vector3(-8f, 0f, 19.8f), new Vector3(8f, 18f, 20f));
        // techo (y 15), con el agujero del patio
        D("hormigon", 2f).Box(new Vector3(-8f, 15f, 2f), new Vector3(8f, 15.3f, 10f));
        D("hormigon", 2f).Box(new Vector3(-8f, 15f, 10f), new Vector3(-3f, 15.3f, 16f));
        D("hormigon", 2f).Box(new Vector3(3f, 15f, 10f), new Vector3(8f, 15.3f, 16f));
        D("hormigon", 2f).Box(new Vector3(-8f, 15f, 16f), new Vector3(8f, 15.3f, 20f));

        // Ventanas de los departamentos que dan a la calle, y caños por fuera (como en el video).
        var rng = new System.Random(7);
        for (int k = 1; k <= 4; k++)
            foreach (float x in new[] { -6.2f, -3.6f, 3.6f, 6.2f })
            {
                string tex = rng.NextDouble() < 0.3 ? "Ventana_Luz" : "Ventana_Oscura";
                BSign(g, "Ventana", WindowMat(tex), new Vector3(x, k * FloorH + 1.4f, 1.83f), new Vector2(1.3f, 1.3f), Vector3.back);
            }
        foreach (float x in new[] { -7.4f, 2.1f, 7.5f })
            D("metal").Box(new Vector3(x - 0.07f, 0f, 1.7f), new Vector3(x + 0.07f, 17.5f, 1.84f));
        for (int k = 1; k <= 4; k++)
            D("metal").Box(new Vector3(-7.4f, k * FloorH + 2.6f, 1.72f), new Vector3(2.1f, k * FloorH + 2.7f, 1.82f));

        // Placa y carteles de la fachada (Taiwan, Vietnam, Corea).
        BSign(g, "Placa", SignMat("Placa_Edificio"), new Vector3(0f, 3.15f, 1.83f), new Vector2(2f, 0.5f), Vector3.back);
        BSign(g, "Pho", SignMat("Cartel_Pho", true), new Vector3(-4.4f, 2.6f, 1.83f), new Vector2(2.4f, 0.6f), Vector3.back);
        BDoubleSign(g, "Karaoke", SignMat("Cartel_Karaoke", true), new Vector3(6.6f, 6.5f, 1.3f), 3f, Vector3.right);
        BDoubleSign(g, "Hotel", SignMat("Cartel_Hotel", true), new Vector3(-6.8f, 9.5f, 1.3f), 2.4f, Vector3.right);
        BLight(g, "LuzKaraoke", new Vector3(6.6f, 6.5f, 0.6f), new Color(1f, 0.45f, 0.8f), 1.2f, 5f);
        BLight(g, "LuzEntrada", new Vector3(0f, 2.4f, 1.2f), new Color(1f, 0.85f, 0.6f), 1.2f, 5f);
    }

    /// <summary>Planta baja: el pasillo de entrada con dos barcitos y el pasillo que cruza.</summary>
    private static void BuildEntrance(Transform world)
    {
        Transform g = BGroup(world, "PlantaBaja");
        D("baldosa").Box(new Vector3(-8f, -0.2f, 2f), new Vector3(8f, 0f, 16f));
        // techo bajo del pasillo (es el piso del 2F)
        D("techo").Box(new Vector3(-8f, 2.75f, 2f), new Vector3(8f, 3f, 8f));

        // Pasillo: paredes con las aberturas de los barcitos.
        // Oeste (x -1.4 a -1.2): barcito coreano de z 3.5 a 6.5.
        D("azulejo").Box(new Vector3(-1.4f, 0f, 2f), new Vector3(-1.2f, 2.75f, 3.5f));
        D("azulejo").Box(new Vector3(-1.4f, 0f, 6.5f), new Vector3(-1.2f, 2.75f, 7.8f));
        D("azulejo").Box(new Vector3(-1.4f, 2.5f, 3.5f), new Vector3(-1.2f, 2.75f, 6.5f));
        // Este (x 1.2 a 1.4): fideos taiwaneses de z 4 a 7.
        D("azulejo").Box(new Vector3(1.2f, 0f, 2f), new Vector3(1.4f, 2.75f, 4f));
        D("azulejo").Box(new Vector3(1.2f, 0f, 7f), new Vector3(1.4f, 2.75f, 7.8f));
        D("azulejo").Box(new Vector3(1.2f, 2.5f, 4f), new Vector3(1.4f, 2.75f, 7f));

        Eatery(g, "Pocha", new Vector3(-1.3f, 0f, 5f), -1, 3f, "Noren_Pocha", new Color(0.55f, 0.75f, 1f));
        Eatery(g, "Fideos", new Vector3(1.3f, 0f, 5.5f), 1, 3f, "Noren_Fideos", new Color(1f, 0.7f, 0.45f));

        // Luces de tubo del pasillo y caños en el techo.
        foreach (float z in new[] { 3.4f, 6.8f })
        {
            D("tubo").Box(new Vector3(-0.08f, 2.68f, z - 0.6f), new Vector3(0.08f, 2.75f, z + 0.6f));
            BTube(g, "Tubo", new Vector3(0f, 2.5f, z), 0.9f, 5f, z < 4f); // el de la entrada titila
        }
        foreach (float x in new[] { -1.05f, 1.05f })
            D("metal").Box(new Vector3(x - 0.05f, 2.45f, 2f), new Vector3(x + 0.05f, 2.55f, 8f));

        // Pasillo que cruza (z 8 a 10): las paredes son las de la galeria (BuildGalleries).
        BTube(g, "LuzCruce", new Vector3(-2.5f, 2.6f, 9f), 0.8f, 6f, false);
    }

    /// <summary>
    /// Un barcito: un cuarto de 2.6 x 3 al costado del pasillo (side -1 = oeste, 1 = este), con
    /// barra, un cocinero, un cliente sentado, la cortina con letras, un farolito rojo, luz calida y
    /// la charla que se corta (BarChatter). 'front' es el centro de la abertura.
    /// </summary>
    private static void Eatery(Transform parent, string name, Vector3 front, int side, float width, string noren, Color light)
    {
        Transform g = BGroup(parent, name);
        float depth = 2.6f, x0 = front.x, x1 = front.x + side * depth;
        float z0 = front.z - width / 2f, z1 = front.z + width / 2f, y = front.y;
        float xa = Mathf.Min(x0, x1), xb = Mathf.Max(x0, x1);
        D("azulejo").Box(new Vector3(xa, y, z0 - 0.2f), new Vector3(xb, y + 2.75f, z0));
        D("azulejo").Box(new Vector3(xa, y, z1), new Vector3(xb, y + 2.75f, z1 + 0.2f));
        float back = x1 + side * 0.2f;
        D("azulejo").Box(new Vector3(Mathf.Min(x1, back), y, z0), new Vector3(Mathf.Max(x1, back), y + 2.75f, z1));
        D("techo").Box(new Vector3(xa, y + 2.75f, z0), new Vector3(xb, y + 3f, z1));
        // barra a 1.9 m de la abertura, el cocinero detras y un taburete adelante
        float bx = x0 + side * 1.9f;
        D("madera").Box(new Vector3(Mathf.Min(bx, bx + side * 0.45f), y, z0 + 0.3f), new Vector3(Mathf.Max(bx, bx + side * 0.45f), y + 1.0f, z1 - 0.3f));
        D("madera").Box(new Vector3(Mathf.Min(x1, x1 - side * 0.35f), y + 1.3f, z0 + 0.2f), new Vector3(Mathf.Max(x1, x1 - side * 0.35f), y + 1.35f, z1 - 0.2f));
        float sx = x0 + side * 1.35f;
        D("metal").Box(new Vector3(sx - 0.17f, y, front.z - 0.6f - 0.17f), new Vector3(sx + 0.17f, y + 0.48f, front.z - 0.6f + 0.17f));

        // cortina (noren) colgando de la abertura, del lado del pasillo
        Vector3 facing = side < 0 ? Vector3.right : Vector3.left;
        BSign(g, "Noren", SignMat(noren), new Vector3(x0 - side * 0.05f, y + 2.15f, front.z), new Vector2(width - 0.4f, 0.7f), facing, true);
        Lantern(g, new Vector3(x0 - side * 0.3f, y + 2.2f, z1 - 0.25f));
        BLight(g, "Luz", new Vector3(x0 + side * 1.3f, y + 2.3f, front.z), light, 1.6f, 4.5f);
        // Paso 58: sin charla. Solo el tubo de la barra.
        BTube(g, "TuboBarra", new Vector3(x0 + side * 1.9f, y + 2.6f, front.z), 0.5f, 3.5f, false);

        // la gente: mismos nombres = mismas personas (el barcito del 5F usa los mismos)
        float yaw = side < 0 ? 90f : -90f;
        StillPerson(g, "Vendedor_" + name, new Vector3(bx + side * 0.75f, y, front.z + 0.4f), yaw, RandomLook(new System.Random(name.Length * 31), true), Pose.Standing, FairPerson.Role.Vendor);
        StillPerson(g, "Cliente_" + name, new Vector3(sx, y, front.z - 0.6f), -yaw, RandomLook(new System.Random(name.Length * 17), false), Pose.Seated, FairPerson.Role.Seated);
    }

    /// <summary>
    /// Las galerias del 2F al 6F alrededor del patio: franja sur (con las puertas A, B y C) y franja
    /// oeste (puerta D), barandas, luces y carteles del piso al lado de la escalera. Devuelve las luces
    /// del 3F y sus carteles, para el 4F.
    /// </summary>
    private static Light[] BuildGalleries(Transform world, out Renderer[] plates3, out Renderer[] doors3, out Transform goalDoor)
    {
        Transform g = BGroup(world, "Galerias");
        var lights3 = new List<Light>();
        var p3 = new List<Renderer>();
        var d3 = new Renderer[4];
        goalDoor = null;

        // Pared de las puertas (z 7.8 a 8) y pared oeste (x -6.2 a -6), toda la altura.
        D("azulejo").Box(new Vector3(-6f, 0f, 7.8f), new Vector3(-1.4f, 3f, 8f));
        D("azulejo").Box(new Vector3(1.4f, 0f, 7.8f), new Vector3(6f, 3f, 8f));
        D("azulejo").Box(new Vector3(-1.4f, 2.75f, 7.8f), new Vector3(1.4f, 3f, 8f));
        D("azulejo").Box(new Vector3(-6.2f, 0f, 7.8f), new Vector3(-6f, 15f, 16f));
        D("azulejo").Box(new Vector3(6f, 0f, 7.8f), new Vector3(6.2f, 15f, 10f));
        D("zocalo").Box(new Vector3(-6f, 0f, 8f), new Vector3(-1.4f, 0.12f, 8.02f));
        D("zocalo").Box(new Vector3(1.4f, 0f, 8f), new Vector3(6f, 0.12f, 8.02f));
        D("zocalo").Box(new Vector3(-1.2f, 0f, 2.2f), new Vector3(-1.18f, 0.12f, 3.5f));
        D("zocalo").Box(new Vector3(-1.2f, 0f, 6.5f), new Vector3(-1.18f, 0.12f, 7.8f));
        D("zocalo").Box(new Vector3(1.18f, 0f, 2.2f), new Vector3(1.2f, 0.12f, 4f));
        D("zocalo").Box(new Vector3(1.18f, 0f, 7f), new Vector3(1.2f, 0.12f, 7.8f));

        float[] doorX = { -4.6f, -2.0f, 0.8f };
        for (int k = 1; k <= 4; k++)
        {
            float y = k * FloorH;
            string F = BuildingFloors[k].Substring(0, 1);
            Transform lg = BGroup(g, BuildingFloors[k]);

            // piso de la galeria (losa de 0.25)
            D("baldosa", 1f, k).Box(new Vector3(-6f, y - 0.25f, 8f), new Vector3(6f, y, 10f));
            D("baldosa", 1f, k).Box(new Vector3(-6f, y - 0.25f, 10f), new Vector3(-3f, y, 16f));

            // pared de las puertas, con el hueco de la 3B (la del final) en el 3F
            if (k == 2)
            {
                float hx0 = doorX[1] - 0.5f, hx1 = doorX[1] + 0.5f;
                D("azulejo", 1f, k).Box(new Vector3(-6f, y, 7.8f), new Vector3(hx0, y + 3f, 8f));
                D("azulejo", 1f, k).Box(new Vector3(hx1, y, 7.8f), new Vector3(6f, y + 3f, 8f));
                D("azulejo", 1f, k).Box(new Vector3(hx0, y + 2.05f, 7.8f), new Vector3(hx1, y + 3f, 8f));
                // atras de la puerta: un cuarto oscuro (lo que hay adentro, despues)
                D("negro", 1f, k).Box(new Vector3(hx0 - 1f, y, 5f), new Vector3(hx1 + 1f, y + 2.6f, 5.2f));
                D("negro", 1f, k).Box(new Vector3(hx0 - 1.2f, y, 5f), new Vector3(hx0 - 1f, y + 2.6f, 7.8f));
                D("negro", 1f, k).Box(new Vector3(hx1 + 1f, y, 5f), new Vector3(hx1 + 1.2f, y + 2.6f, 7.8f));
                D("negro", 1f, k).Box(new Vector3(hx0 - 1f, y + 2.6f, 5f), new Vector3(hx1 + 1f, y + 2.8f, 7.8f));
            }
            else D("azulejo", 1f, k).Box(new Vector3(-6f, y, 7.8f), new Vector3(6f, y + 3f, 8f));

            // zocalo oscuro al pie de las paredes (la mugre de abajo); en el 3F se corta en la puerta 3B
            if (k == 2)
            {
                D("zocalo", 1f, k).Box(new Vector3(-6f, y, 8f), new Vector3(doorX[1] - 0.5f, y + 0.12f, 8.02f));
                D("zocalo", 1f, k).Box(new Vector3(doorX[1] + 0.5f, y, 8f), new Vector3(6f, y + 0.12f, 8.02f));
            }
            else D("zocalo", 1f, k).Box(new Vector3(-6f, y, 8f), new Vector3(6f, y + 0.12f, 8.02f));
            D("zocalo", 1f, k).Box(new Vector3(-6f, y, 8f), new Vector3(-5.98f, y + 0.12f, 16f));

            // barandas: al borde del patio (sur y oeste)
            D("baranda", 1f, k).Box(new Vector3(-3f, y, 9.94f), new Vector3(2.85f, y + 1.0f, 10f));
            D("baranda", 1f, k).Box(new Vector3(-3.06f, y, 10f), new Vector3(-3f, y + 1.0f, 16f));
            D("metal", 1f, k).Box(new Vector3(-3.1f, y + 1.0f, 9.9f), new Vector3(2.85f, y + 1.06f, 10.05f));
            D("metal", 1f, k).Box(new Vector3(-3.1f, y + 1.0f, 10f), new Vector3(-2.95f, y + 1.06f, 16f));

            // puertas A, B, C (pared sur) y D (pared oeste), con su numero arriba
            for (int i = 0; i < 4; i++)
            {
                string label = F + "ABCD"[i];
                Vector3 pos = i < 3 ? new Vector3(doorX[i], y + 1f, 8.02f) : new Vector3(-5.98f, y + 1f, 13.5f);
                Vector3 face = i < 3 ? Vector3.forward : Vector3.right;
                Renderer plate = BSign(lg, "Numero" + label, SignMat("Puerta_" + label), pos + Vector3.up * 1.28f + face * 0.01f, new Vector2(0.5f, 0.25f), face);
                if (k == 2) d3[i] = plate;
                if (k == 2 && i == 1)
                {
                    // la puerta que se abre: con bisagra a la izquierda
                    Transform hinge = BGroup(lg, "Puerta3B_Bisagra");
                    hinge.position = new Vector3(doorX[1] - 0.5f, y, 7.9f);
                    var door = new BDraft { tile = 1f };
                    door.Box(new Vector3(0f, 0f, -0.04f), new Vector3(1f, 2.05f, 0.04f));
                    BCommit(hinge, "Puerta", door, BMat("PuertaChapa3D", "Puerta_Chapa", Color.white, false, 1f, true), true);
                    goalDoor = hinge;
                }
                else BSign(lg, "Puerta" + label, BMat("PuertaChapa", "Puerta_Chapa", Color.white, false, 1f, true), pos, new Vector2(1f, 2f), face);
            }

            // cartel del piso, al lado de la puerta de la escalera (mirando a la galeria, no adentro)
            Renderer fp = BSign(lg, "Piso" + BuildingFloors[k], SignMat("Piso_" + BuildingFloors[k]), new Vector3(5.4f, y + 1.9f, 9.83f), new Vector2(0.5f, 0.25f), Vector3.back);
            if (k == 2) p3.Add(fp);

            // luces de la galeria
            foreach (Vector3 lp in new[] { new Vector3(-1f, y + 2.7f, 9f), new Vector3(-4.5f, y + 2.7f, 13f) })
            {
                D("tubo", 1f, k).Box(lp + new Vector3(-0.5f, 0.05f, -0.06f), lp + new Vector3(0.5f, 0.12f, 0.06f));
                Light l = BTube(lg, "Tubo", lp, 0.9f, 6f, k == 3 && lp.z > 10f); // en el 5F, uno titila
                if (k == 2) lights3.Add(l);
            }
            // aire acondicionado y algo en la galeria
            D("maquina", 1f, k).Box(new Vector3(-5.95f, y + 2.0f, 15.2f), new Vector3(-5.6f, y + 2.6f, 15.9f));
        }
        // el 1F tambien tiene cartel
        BSign(g, "Piso1F", SignMat("Piso_1F"), new Vector3(5.4f, 1.9f, 9.83f), new Vector2(0.5f, 0.25f), Vector3.back);

        // El barcito del 5F: el mismo de la planta baja, con la misma gente.
        Transform same = BGroup(g, "BarcitoRepetido");
        float y5 = 3 * FloorH;
        D("madera", 1f, 3).Box(new Vector3(-5.35f, y5, 11.6f), new Vector3(-4.9f, y5 + 1f, 14.4f));
        BSign(same, "Noren", SignMat("Noren_Pocha"), new Vector3(-4.7f, y5 + 2.2f, 13f), new Vector2(2.6f, 0.7f), Vector3.right, true);
        Lantern(same, new Vector3(-4.6f, y5 + 2.25f, 14.6f));
        BLight(same, "Luz", new Vector3(-5f, y5 + 2.3f, 13f), new Color(0.55f, 0.75f, 1f), 1.4f, 4f);
        StillPerson(same, "Vendedor_Pocha", new Vector3(-5.7f, y5, 13.4f), 90f, RandomLook(new System.Random("Pocha".Length * 31), true), Pose.Standing, FairPerson.Role.Vendor);
        D("metal", 1f, 3).Box(new Vector3(-4.17f, y5, 12.23f), new Vector3(-3.83f, y5 + 0.48f, 12.57f));
        StillPerson(same, "Cliente_Pocha", new Vector3(-4f, y5, 12.4f), -90f, RandomLook(new System.Random("Pocha".Length * 17), false), Pose.Seated, FairPerson.Role.Seated);

        plates3 = p3.ToArray();
        doors3 = d3;
        return lights3.ToArray();
    }

    /// <summary>
    /// La caja de la escalera (x 3 a 6, z 10 a 16): cerrada, sin ventanas ni carteles por dentro,
    /// igual en todos los pisos (para que el salto de StairLoop no se note).
    /// </summary>
    private static void BuildStairShaft(Transform world)
    {
        Transform g = BGroup(world, "Escalera");
        // paredes: este (afuera), oeste (da al patio), norte, y sur con una puerta por piso
        D("hormigon", 2f).Box(new Vector3(6f, 0f, 10f), new Vector3(6.2f, 15f, 16f));
        D("azulejo").Box(new Vector3(2.85f, 0f, 10f), new Vector3(3f, 15f, 16f));
        D("hormigon", 2f).Box(new Vector3(3f, 0f, 16f), new Vector3(6f, 15f, 16.2f));
        for (int k = 0; k <= 4; k++)
        {
            float y = k * FloorH;
            D("azulejo", 1f, k).Box(new Vector3(3f, y, 9.85f), new Vector3(3.3f, y + 3f, 10f));
            D("azulejo", 1f, k).Box(new Vector3(4.8f, y, 9.85f), new Vector3(6f, y + 3f, 10f));
            D("azulejo", 1f, k).Box(new Vector3(3.3f, y + 2.2f, 9.85f), new Vector3(4.8f, y + 3f, 10f));
        }
        // pared del medio, entre los dos tramos
        D("hormigon", 2f).Box(new Vector3(4.45f, 0f, 11.5f), new Vector3(4.55f, 15f, 14.5f));

        Material steps = Mat("escalon");
        for (int k = 0; k <= 4; k++)
        {
            float y = k * FloorH, ym = y + 1.5f;
            Transform lg = BGroup(g, "Tramo" + BuildingFloors[k]);
            // descanso del piso (z 10 a 11.5) y descanso del medio (z 14.5 a 16)
            if (k > 0) D("escalon", 2f, k).Box(new Vector3(3f, y - 0.25f, 10f), new Vector3(6f, y, 11.5f));
            D("escalon", 2f, k).Box(new Vector3(3f, ym - 0.25f, 14.5f), new Vector3(6f, ym, 16f));
            // tramo A (sube hacia +Z por x 4.5 a 6) y tramo B (sube hacia -Z por x 3 a 4.5)
            for (int i = 0; i < 10; i++)
            {
                float za = 11.5f + i * 0.3f, top = y + 0.15f * (i + 1);
                D("escalon", 2f, k).Box(new Vector3(4.55f, top - 0.3f, za), new Vector3(6f, top, za + 0.3f));
                float zb = 14.5f - (i + 1) * 0.3f, topB = ym + 0.15f * (i + 1);
                D("escalon", 2f, k).Box(new Vector3(3f, topB - 0.3f, zb), new Vector3(4.45f, topB, zb + 0.3f));
            }
            // rampas invisibles (el jugador sube y baja liso, sin saltitos)
            // (pasan por la punta de cada escalon: 0.15 arriba del descanso de abajo, al ras del de arriba)
            BRamp(lg, "RampaA", new Vector3(5.275f, y + 0.825f, 12.85f), 1.45f, -1);
            BRamp(lg, "RampaB", new Vector3(3.725f, ym + 0.825f, 13.15f), 1.45f, 1);

            // el tubo del descanso y su zumbido: iguales en todos
            D("tubo", 1f, k).Box(new Vector3(4f, ym + 2.55f, 15.2f), new Vector3(5f, ym + 2.62f, 15.32f));
            BTube(lg, "TuboDescanso", new Vector3(4.5f, ym + 2.4f, 15.2f), 0.8f, 4.5f, false);
            BLight(lg, "TuboPiso", new Vector3(4.5f, y + 2.6f, 10.7f), new Color(0.85f, 0.95f, 0.9f), 0.6f, 4f);
        }
        // arriba del 6F no se sigue: una reja en el descanso de arriba (no se ve desde el de abajo)
        float yTop = 4 * FloorH + 1.5f;
        for (float x = 3.05f; x < 4.45f; x += 0.12f)
            D("metal").Box(new Vector3(x, yTop, 14.4f), new Vector3(x + 0.03f, yTop + 2.2f, 14.46f));
        D("baranda").Box(new Vector3(3f, yTop, 14.38f), new Vector3(4.45f, yTop + 2.2f, 14.4f));
        BSign(g, "Reja", SignMat("Cartel_Rejas"), new Vector3(3.72f, yTop + 1.2f, 14.47f), new Vector2(1.2f, 0.3f), Vector3.forward);
        if (steps == null) Debug.LogWarning("[Callejones] Falta el material de los escalones.");
    }

    /// <summary>El patio de luz: el piso que se ve y no se alcanza, ventanas, caños y aires.</summary>
    private static void BuildPatio(Transform world)
    {
        Transform g = BGroup(world, "Patio");
        // pared norte del patio (z 16), con la ventana del cuarto "entre pisos" (y 8.2 a 9.4)
        D("azulejo").Box(new Vector3(-6f, 0f, 16f), new Vector3(-1f, 15f, 16.2f));
        D("azulejo").Box(new Vector3(1f, 0f, 16f), new Vector3(3f, 15f, 16.2f));
        D("azulejo").Box(new Vector3(-1f, 0f, 16f), new Vector3(1f, 8.2f, 16.2f));
        D("azulejo").Box(new Vector3(-1f, 9.4f, 16f), new Vector3(1f, 15f, 16.2f));

        // El cuarto que no se alcanza: piso a 7.5 m (entre el 3F y el 5F), luz calida, alguien cenando.
        Transform room = BGroup(g, "CuartoEntrePisos");
        D("madera").Box(new Vector3(-1.6f, 7.25f, 16.2f), new Vector3(1.6f, 7.5f, 19.5f));
        D("madera").Box(new Vector3(-1.6f, 10f, 16.2f), new Vector3(1.6f, 10.2f, 19.5f));
        D("papel").Box(new Vector3(-1.8f, 7.25f, 16.2f), new Vector3(-1.6f, 10.2f, 19.5f));
        D("papel").Box(new Vector3(1.6f, 7.25f, 16.2f), new Vector3(1.8f, 10.2f, 19.5f));
        D("papel").Box(new Vector3(-1.8f, 7.25f, 19.5f), new Vector3(1.8f, 10.2f, 19.7f));
        D("madera").Box(new Vector3(-0.45f, 7.5f, 17.1f), new Vector3(0.45f, 8.2f, 17.7f));
        D("madera").Box(new Vector3(-0.17f, 7.5f, 18.13f), new Vector3(0.17f, 7.98f, 18.47f));
        BLight(room, "Luz", new Vector3(0f, 9.6f, 17.6f), new Color(1f, 0.72f, 0.45f), 1.6f, 4f);
        StillPerson(room, "Cenando_EntrePisos", new Vector3(0f, 7.5f, 18.3f), 180f, RandomLook(new System.Random(404), false), Pose.Seated, FairPerson.Role.Seated, false);

        // ventanas oscuras de los pisos de verdad (alineadas con los pisos: la de arriba no)
        var rng = new System.Random(11);
        for (int k = 0; k <= 4; k++)
            foreach (float x in new[] { -4.4f, 2f })
            {
                if (k == 0 && x > 0f) continue;
                string tex = rng.NextDouble() < 0.25 ? "Ventana_Fria" : "Ventana_Oscura";
                BSign(g, "Ventana", WindowMat(tex), new Vector3(x, k * FloorH + 1.5f, 15.98f), new Vector2(1.1f, 1.1f), Vector3.back);
            }
        // caños por la pared de la escalera y aires colgados
        foreach (float z in new[] { 10.4f, 15.5f })
            D("metal").Box(new Vector3(2.7f, 0f, z - 0.06f), new Vector3(2.84f, 15f, z + 0.06f));
        for (int k = 1; k <= 4; k++)
        {
            D("maquina").Box(new Vector3(2.4f, k * FloorH - 0.9f, 12f + (k % 2) * 1.6f), new Vector3(2.85f, k * FloorH - 0.3f, 12.8f + (k % 2) * 1.6f));
            D("maquina").Box(new Vector3(-0.4f + k * 0.5f, k * FloorH + 1.8f, 15.6f), new Vector3(0.4f + k * 0.5f, k * FloorH + 2.4f, 16f));
        }
        // macetas y una bici vieja (cajas) en el piso del patio
        D("planta").Box(new Vector3(-2.6f, 0f, 15.2f), new Vector3(-2f, 0.7f, 15.8f));
        D("planta").Box(new Vector3(-1.6f, 0f, 15.3f), new Vector3(-1.1f, 0.5f, 15.8f));
        D("metal").Box(new Vector3(0.5f, 0f, 15.6f), new Vector3(2.1f, 0.9f, 15.7f));
        BLight(g, "LuzPatio", new Vector3(0f, 14f, 13f), new Color(0.5f, 0.6f, 0.85f), 0.6f, 16f);
        // el aire acondicionado del patio: un motor grave que se oye desde las galerias
        BSound(g, "AireAcondicionado", "Edificio_Aire", new Vector3(2.6f, 4.4f, 12.4f), 0.35f, 1.5f, 14f, true);
    }

    /// <summary>Gente de la calle y alguien mirando el patio desde el 2F.</summary>
    private static void BuildBuildingPeople(Transform world)
    {
        Transform g = BGroup(world, "Gente");
        StillPerson(g, "Fumando_Tienda", new Vector3(-6.8f, 0f, -12.9f), 160f, RandomLook(new System.Random(3), false), Pose.Standing, FairPerson.Role.Idle);
        StillPerson(g, "Esperando_Tienda", new Vector3(3.8f, 0f, -12.8f), 200f, RandomLook(new System.Random(5), false), Pose.Standing, FairPerson.Role.Idle);
        StillPerson(g, "Mirando_Patio", new Vector3(0.6f, FloorH, 9.45f), 0f, RandomLook(new System.Random(9), false), Pose.Standing, FairPerson.Role.Idle);
    }

    // ================================================================== piezas

    private static void Lantern(Transform parent, Vector3 pos)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshesDir + "/FeriaChochin.asset");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/FarolitoKanjiRojo.mat");
        if (mesh == null || mat == null) return;
        var go = new GameObject("Farolito");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.9f;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    /// <summary>
    /// Paso 58: un tubo fluorescente (luz fria) con su zumbido en el mismo objeto. 'flicker' = titila
    /// (TubeFlicker). El zumbido se oye solo de cerca: el edificio suena a tubos, no a gente.
    /// </summary>
    private static Light BTube(Transform parent, string name, Vector3 pos, float intensity, float range, bool flicker)
    {
        Light l = BLight(parent, name, pos, new Color(0.85f, 0.95f, 0.9f), intensity, range);
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Edificio_Fluorescente.wav");
        if (c != null)
        {
            var s = l.gameObject.AddComponent<AudioSource>();
            s.clip = c;
            s.loop = true;
            s.playOnAwake = true;
            s.volume = 0.22f;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 0.4f;
            s.maxDistance = 5f;
            s.dopplerLevel = 0f;
        }
        if (flicker) l.gameObject.AddComponent<TubeFlicker>();
        return l;
    }

    private static AudioSource BSound(Transform parent, string name, string clip, Vector3 pos, float volume, float min, float max, bool spatial)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + clip + ".wav");
        if (c == null) return null;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var s = go.AddComponent<AudioSource>();
        s.clip = c;
        s.loop = true;
        s.playOnAwake = true;
        s.volume = volume;
        s.spatialBlend = spatial ? 1f : 0.5f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = min;
        s.maxDistance = max;
        s.dopplerLevel = 0f;
        s.time = 0f;
        return s;
    }

    private static Light BLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    /// <summary>Rampa invisible sobre un tramo (2.7 m de largo, 1.35 de alto). dir -1 = sube hacia +Z.</summary>
    private static void BRamp(Transform parent, string name, Vector3 center, float width, int dir)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center + Vector3.up * 0.04f;
        go.transform.rotation = Quaternion.Euler(dir * Mathf.Atan2(1.5f, 3f) * Mathf.Rad2Deg, 0f, 0f);
        var c = go.AddComponent<BoxCollider>();
        c.size = new Vector3(width, 0.08f, Mathf.Sqrt(2.7f * 2.7f + 1.35f * 1.35f) + 0.05f);
    }

    private static void BInvisible(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.AddComponent<BoxCollider>().size = size;
    }

    private static Transform BGroup(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    /// <summary>
    /// Un cartel plano mirando hacia 'facing' (el que lo mira esta de ese lado). 'center' es el centro.
    /// Sin collider. Devuelve el Renderer (para cambiarle el material).
    /// </summary>
    private static Renderer BSign(Transform parent, string name, Material mat, Vector3 center, Vector2 size, Vector3 facing, bool twoSided = false)
    {
        var d = new BDraft();
        Vector3 up = Mathf.Abs(Vector3.Dot(facing, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
        d.Sign(Vector3.zero, size, facing, up);
        if (twoSided) d.Sign(Vector3.zero - facing * 0.002f, size, -facing, up);
        GameObject go = BCommit(parent, name, d, mat, false);
        go.transform.position = center;
        return go.GetComponent<Renderer>();
    }

    /// <summary>Cartel que sale perpendicular de la pared (se ve desde los dos lados de la calle).</summary>
    private static void BDoubleSign(Transform parent, string name, Material mat, Vector3 center, float height, Vector3 facing)
    {
        if (mat == null) return;
        BSign(parent, name, mat, center, CartelSize(mat, height), facing, true);
    }

    /// <summary>Ancho y alto de un cartel con su textura sin estirar, para un alto dado.</summary>
    private static Vector2 CartelSize(Material mat, float height)
    {
        Texture t = mat.GetTexture("_BaseMap");
        float aspect = t != null ? (float)t.width / t.height : 0.25f;
        return new Vector2(height * aspect, height);
    }

    private static GameObject BCommit(Transform parent, string name, BDraft d, Material mat, bool collider)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Mesh mesh = d.ToMesh(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    /// <summary>La pieza en armado para un material (y un piso: asi cada malla recibe sus luces cercanas).</summary>
    private static BDraft D(string mat, float tile = 1f, int level = -1)
    {
        string key = mat + "@" + level;
        if (!bDrafts.TryGetValue(key, out BDraft d))
        {
            d = new BDraft { tile = tile };
            bDrafts[key] = d;
        }
        return d;
    }

    private static void FlushDrafts(Transform world)
    {
        Transform g = BGroup(world, "Mallas");
        foreach (KeyValuePair<string, BDraft> kv in bDrafts)
        {
            string mat = kv.Key.Substring(0, kv.Key.IndexOf('@'));
            BCommit(g, kv.Key.Replace("@-1", "").Replace("@", "_piso"), kv.Value, Mat(mat), true);
        }
        bDrafts.Clear();
    }

    // ================================================================== materiales

    private static Material Mat(string key)
    {
        switch (key)
        {
            case "azulejo": return BMat("Azulejo", "Azulejo_Blanco", Color.white);
            case "baldosa": return BMat("Baldosa", "Baldosa_Amarilla", Color.white);
            case "hormigon": return BMat("Hormigon", "Hormigon", Color.white);
            case "escalon": return BMat("Escalon", "Hormigon", new Color(0.85f, 0.84f, 0.8f));
            case "techo": return BMat("Techo", "Techo_Placa", Color.white);
            case "asfalto": return BMat("Asfalto", "Asfalto", Color.white);
            case "vereda": return BMat("Vereda", "Vereda", Color.white);
            case "oscuro": return BMat("Vecinos", "Hormigon", new Color(0.42f, 0.42f, 0.45f));
            case "metal": return BMat("Metal", "Hormigon", new Color(0.45f, 0.5f, 0.5f));
            case "baranda":
            {
                // reja con transparencia (los barrotes); el collider sigue siendo la caja entera
                Material m = BMat("Baranda", "Baranda_Reja", Color.white);
                Cutout(m);
                return m;
            }
            case "zocalo": return BMat("Zocalo", "Hormigon", new Color(0.32f, 0.31f, 0.3f));
            case "madera": return BMat("Madera", "Hormigon", new Color(0.55f, 0.36f, 0.22f));
            case "papel": return BMat("PapelPared", "Hormigon", new Color(0.86f, 0.74f, 0.55f));
            case "maquina": return BMat("Maquina", "Hormigon", new Color(0.82f, 0.82f, 0.78f));
            case "planta": return BMat("Planta", "Hormigon", new Color(0.25f, 0.4f, 0.22f));
            case "pintura": return BMat("Pintura", null, new Color(0.85f, 0.85f, 0.8f));
            case "negro": return BMat("Negro", null, new Color(0.01f, 0.01f, 0.012f));
            case "tubo": return BMat("Tubo", null, new Color(0.9f, 1f, 0.95f), true, 1.5f);
            default: return BMat(key, null, Color.magenta);
        }
    }

    private static Material WindowMat(string tex)
    {
        bool lit = tex != "Ventana_Oscura";
        return BMat(tex, tex, Color.white, lit, lit ? 0.9f : 0f, true);
    }

    private static Material SignMat(string tex, bool glow = false)
    {
        return BMat("Cartel_" + tex, tex, Color.white, glow, glow ? 1.1f : 0f, true);
    }

    /// <summary>Un cartel que ya existe en Materials/Carteles (los de la feria y los callejones).</summary>
    private static Material CartelMat(string name) =>
        AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Carteles/" + name + ".mat");

    /// <summary>Material PS1 (lo crea una vez en Materials/Edificio). 'clampTex' = textura de cartel, sin repetir.</summary>
    private static Material BMat(string name, string tex, Color color, bool emissive = false, float emit = 1f, bool clampTex = false)
    {
        if (bMats != null && bMats.TryGetValue(name, out Material cached)) return cached;
        EnsureFolder(BuildingMatDir);
        string path = BuildingMatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find(PS1ShaderName) ?? Shader.Find(LitShaderName);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        Texture2D t = tex != null ? BTex(tex, clampTex) : null;
        m.SetTexture("_BaseMap", t);
        m.SetTexture("_MainTex", t);
        m.SetColor("_BaseColor", color);
        m.SetColor("_Color", color);
        m.SetFloat("_Smoothness", 0.08f);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", t);
            m.SetColor("_EmissionColor", color * emit);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(m);
        if (bMats != null) bMats[name] = m;
        return m;
    }

    private static Texture2D BTex(string name, bool clamp)
    {
        string path = BuildingTexDir + "/" + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("[Callejones] Falta " + path + " (Herramientas/texturas_edificio.py).");
            return null;
        }
        bool changed = importer.filterMode != FilterMode.Point || importer.mipmapEnabled == clamp ||
                       importer.wrapMode != (clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat);
        if (changed)
        {
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = !clamp;
            importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ================================================================== mallas a mano

    /// <summary>
    /// Juntador de cajas y carteles en una sola malla. Las cajas repiten la textura cada 'tile'
    /// metros en el mundo (asi el azulejo mide lo mismo en todas las paredes).
    /// </summary>
    private class BDraft
    {
        public float tile = 1f;
        private readonly List<Vector3> v = new List<Vector3>();
        private readonly List<Vector3> n = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int> tri = new List<int>();

        /// <summary>Caja de 'min' a 'max' (en el mundo), con las 6 caras hacia afuera.</summary>
        public void Box(Vector3 min, Vector3 max)
        {
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            Face(new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), Vector3.right, 2, 1);
            Face(new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), Vector3.left, 2, 1);
            Face(new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), Vector3.up, 0, 2);
            Face(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Vector3.down, 0, 2);
            Face(new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), Vector3.forward, 0, 1);
            Face(new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), Vector3.back, 0, 1);
        }

        /// <summary>Cara de 4 puntos; si quedo al reves (mirando para adentro), se da vuelta sola.</summary>
        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, int ua, int va)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) { Vector3 t = b; b = d; d = t; }
            int i = v.Count;
            foreach (Vector3 p in new[] { a, b, c, d })
            {
                v.Add(p);
                n.Add(normal);
                uv.Add(new Vector2(p[ua] / tile, p[va] / tile));
            }
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
        }

        /// <summary>Un cartel (UV de 0 a 1, derecho para el que lo mira desde 'facing').</summary>
        public void Sign(Vector3 c, Vector2 size, Vector3 facing, Vector3 up)
        {
            Vector3 right = Vector3.Cross(up, -facing).normalized;
            Vector3 u = Vector3.Cross(-facing, right).normalized;
            Vector3 hr = right * size.x * 0.5f, hu = u * size.y * 0.5f;
            int i = v.Count;
            v.Add(c - hr + hu); uv.Add(new Vector2(0f, 1f));
            v.Add(c + hr + hu); uv.Add(new Vector2(1f, 1f));
            v.Add(c + hr - hu); uv.Add(new Vector2(1f, 0f));
            v.Add(c - hr - hu); uv.Add(new Vector2(0f, 0f));
            for (int k = 0; k < 4; k++) n.Add(facing);
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
