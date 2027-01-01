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
/// Medidas (en metros; el edificio va de x -11 a 8 y de z 2 a 20, la fachada mira a -Z):
/// - Cada piso mide 3 m. Se pisa en 5 niveles: 1F (y 0), 2F (3), 3F (6), 5F (9), 6F (12): no hay 4.
/// - Pasillo de entrada: 2.4 de ancho, 2.75 de alto, de z 2 a z 8, con dos barcitos a los costados.
/// - Galeria de cada piso: una franja al sur (z 8 a 10, x -9 a 6) y otra al oeste (x -9 a -6, z 10
///   a 16), alrededor del patio de luz (x -6 a 3, z 10 a 16), abierto al cielo.
/// - Paso 59: 3 m mas ancho hacia el oeste. Abajo de la franja oeste, la recepcion del hospedaje
///   (el "旅館" del cuarto piso), vacia, con la llave 4B esperando en el mostrador.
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
        Transform key = BuildReception(world);
        BuildDecorations(world);
        BuildMoreDecorations(world);
        BuildDecorations3(world);                                     // Paso 66
        Bounds room4B = BuildRoom4B(world, Vector3.zero, 2, "Habitacion4B", FindChildNamed(world, "Puerta3B_Bisagra"), out AudioSource doorShut); // Paso 65
        Transform door4D = BuildNeighborDoor(world);                  // Paso 66
        AlleyData alley = BuildAlley(world);                          // Paso 67
        FairData fair = BuildFair(world);                             // Paso 68
        LaundryData laundry = BuildLaundry(world);                    // Paso 69
        EndRoomData endRoom = BuildEndRoom(world);                    // Paso 74
        TerminalData terminal = BuildTerminal(world);                 // Paso 77: el otro lado del 44
        if (laundry.bus != null)
            laundry.bus.SetupTerminal(terminal.terminal, terminal.from, terminal.stopAt, terminal.exit, terminal.exitLook);
        PoolData pool = BuildPool(world);                             // Paso 78: la pileta de una escuela
        KaraokeData karaoke = BuildKaraoke(world);                    // Paso 79: el noraebang
        RooftopData roof = BuildRooftop(world);                       // Paso 80: la azotea
        PCBangData pcbang = BuildPCBang(world);                       // Paso 81: el PC bang
        SentoData sento = BuildSento(world);                          // Paso 82: el sentō
        FlushDrafts(world);
        // Paso 65/66: las paredes del cuarto 4B hacen sombra (si no, su luz pasaba a la galeria)
        foreach (MeshRenderer r in world.GetComponentsInChildren<MeshRenderer>())
            if (r.name == "papelhab_piso2" || r.name == "vinilico_piso2" || r.name == "papelhab_piso7" || r.name == "vinilico_piso7")
                r.shadowCastingMode = ShadowCastingMode.On;

        // Lo que pasa: la señal, mamá, el 3F que es el 4F, la escalera que vuelve.
        var director = new GameObject("Director").AddComponent<BuildingDirector>();
        director.transform.SetParent(world, false);
        var doors4 = new Material[4];
        for (int i = 0; i < 4; i++) doors4[i] = SignMat("Puerta_4" + "ABCD"[i]);
        director.Setup(plates3, SignMat("Piso_4F"), doors3, doors4, floor3Lights, goalDoor, key);
        // Paso 62: una luz chiquita y calida arriba de la 4B, apagada hasta que aparece el 4F
        // (con la luz roja, la puerta se veia como un agujero negro)
        Light doorLight = BLight(director.transform, "LuzPuerta4B", new Vector3(-2.0f, 2 * FloorH + 2.45f, 8.55f), new Color(1f, 0.82f, 0.55f), 0.6f, 2.2f);
        doorLight.enabled = false;
        director.SetDoorLight(doorLight);
        director.SetRoom(room4B, doorShut);
        director.SetAlley(alley.door, alley.copy, alley.sound, alley.offset, alley.withDoor, alley.withoutDoor, alley.doorPoint, alley.lockedPoint); // Paso 67
        // Paso 68: las puertas que no deberian estar (la del callejon con campanitas da primero a la feria)
        var net = new GameObject("Puertas").AddComponent<PortalNetwork>();
        net.transform.SetParent(world, false);
        net.Setup(new[] { alley.doorF1, alley.doorF2, fair.doorA, fair.doorB, laundry.staff, laundry.toilet, laundry.stop, endRoom.door,
                           pool.schoolDoor, pool.gate, karaoke.entrance, karaoke.exit,
                           roof.arrival, roof.stairs, pcbang.entrance, pcbang.exit,
                           sento.entrance, sento.exit }, alley.doorF1, fair.doorA,
            new[] { "Feria", "Callejones", "Lavanderia", "Parada", "4B", "Escuela", "Karaoke", "Azotea", "PCBang", "Sento" },
            new[] { "La feria de la otra noche. Cerrada. No hay nadie.", "", "Una lavanderia. Hay una maquina andando y no hay nadie.",
                    "Afuera. Hace un frío de verdad. Enfrente, la lavandería prendida.",   // Paso 73
                    "La 4B. Mi pieza. Todo está como lo dejé.",                            // Paso 74
                    "Una escuela. La pileta de atrás. Ya está oscureciendo.",              // Paso 78
                    "Un noraebang. Todas las salas están prendidas y no hay nadie.",       // Paso 79
                    "Una azotea. Abajo, una ciudad que no conozco. Hay viento.",            // Paso 80
                    "Un PC bang. Todas las computadoras prendidas, esperando a alguien.",   // Paso 81
                    "Un sentō. Las luces prendidas y el agua caliente. No hay nadie." });   // Paso 82
        BuildYellowShirt(world, net, fair, alley, laundry, pool, karaoke, roof, pcbang, endRoom);   // Paso 89: las pisadas chiquitas y la remera
        net.SetFinal(endRoom.door, 4); // Paso 74: la 4B sale recien cuando estuviste en todos lados

        // Paso 63: los dos sustos (el que barre al agarrar la llave, la vecina frente a la 4B)
        AudioSource sting = BSound(director.transform, "Susto", "Edificio_Susto", Vector3.zero, 1f, 2f, 25f, false);
        if (sting != null) { sting.loop = false; sting.playOnAwake = false; sting.spatialBlend = 0.35f; }
        var scares = director.gameObject.AddComponent<BuildingScares>();
        scares.Setup(director, FindNpc(world, "Barrendero"), FindNpc(world, "Vecino_2A"), sting);
        // Paso 66: despues del susto, la vecina se va a la 4D (por la galeria y la franja oeste)
        float y4 = 2 * FloorH;
        scares.SetNeighborExit(new[]
        {
            new Vector3(-7.5f, y4, 9.0f), new Vector3(-7.6f, y4, 13.5f), new Vector3(-8.55f, y4, 13.5f), new Vector3(-10.25f, y4, 13.6f),
        }, door4D, -95f);
        // Paso 63: la luz (perfil propio, ambiente de tres tonos, sombras en las luces clave)
        SetupBuildingLighting(world);
        SetupNearShadows(world);                                      // Paso 71: sombras de los tubos cercanos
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
        RenderSettings.fogDensity = 0.02f; // Paso 60: menos niebla, para que se vea la ciudad lejos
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
            // Paso 66: mas flaco y un poco mas bajo en el edificio. Con 0.5 de radio (1 m de ancho)
            // no pasaba por las puertas de 1 m, como la 4B; y con 2 m de alto (mas el borde) chocaba
            // con el dintel a 2.05. Los pies quedan donde estaban (centro -0.1, alto 1.8).
            var body = player.GetComponent<CharacterController>();
            if (body != null) { body.radius = 0.35f; body.height = 1.8f; body.center = new Vector3(0f, -0.1f, 0f); }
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

    // BuildStreet y BuildNeighbors: en AtmosphereBuilder.BuildingStreet.cs (Paso 60).

    // ================================================================== el edificio

    /// <summary>La caja: fachada de azulejo blanco, paredes de los costados, techo y la placa.</summary>
    private static void BuildBuildingShell(Transform world)
    {
        Transform g = BGroup(world, "Fachada");
        // Fachada (z 2), con la entrada (x -1.2 a 1.2, 2.6 de alto). Sube a 18 m (pretil).
        D("azulejo").Box(new Vector3(-11f, 0f, 1.85f), new Vector3(-1.4f, 18f, 2.15f));
        D("azulejo").Box(new Vector3(1.4f, 0f, 1.85f), new Vector3(8f, 18f, 2.15f));
        D("azulejo").Box(new Vector3(-1.4f, 2.75f, 1.85f), new Vector3(1.4f, 18f, 2.15f));
        D("hormigon", 2f).Box(new Vector3(-11.2f, 0f, 2f), new Vector3(-11f, 18f, 20f));
        D("hormigon", 2f).Box(new Vector3(8f, 0f, 2f), new Vector3(8.2f, 18f, 20f));
        D("hormigon", 2f).Box(new Vector3(-11f, 0f, 19.8f), new Vector3(8f, 18f, 20f));
        // techo (y 15), con el agujero del patio
        D("hormigon", 2f).Box(new Vector3(-11f, 15f, 2f), new Vector3(8f, 15.3f, 10f));
        D("hormigon", 2f).Box(new Vector3(-11f, 15f, 10f), new Vector3(-6f, 15.3f, 16f));
        D("hormigon", 2f).Box(new Vector3(3f, 15f, 10f), new Vector3(8f, 15.3f, 16f));
        D("hormigon", 2f).Box(new Vector3(-11f, 15f, 16f), new Vector3(8f, 15.3f, 20f));

        // Ventanas de los departamentos que dan a la calle, y caños por fuera (como en el video).
        var rng = new System.Random(7);
        for (int k = 1; k <= 4; k++)
            foreach (float x in new[] { -9.4f, -6.6f, -3.6f, 3.6f, 6.2f })
            {
                string tex = StreetWindows[rng.Next(StreetWindows.Length)]; // Paso 60: ventanas variadas
                BSign(g, "Ventana", WindowMat(tex), new Vector3(x, k * FloorH + 1.4f, 1.83f), new Vector2(1.3f, 1.3f), Vector3.back);
            }
        foreach (float x in new[] { -10.4f, 2.1f, 7.5f })
            D("metal").Box(new Vector3(x - 0.07f, 0f, 1.7f), new Vector3(x + 0.07f, 17.5f, 1.84f));
        for (int k = 1; k <= 4; k++)
            D("metal").Box(new Vector3(-10.4f, k * FloorH + 2.6f, 1.72f), new Vector3(2.1f, k * FloorH + 2.7f, 1.82f));

        // Placa y carteles de la fachada (Taiwan, Vietnam, Corea).
        BSign(g, "Placa", SignMat("Placa_Edificio"), new Vector3(0f, 3.15f, 1.83f), new Vector2(2f, 0.5f), Vector3.back);
        BSign(g, "Pho", SignMat("Cartel_Pho", true), new Vector3(-4.4f, 2.6f, 1.83f), new Vector2(2.4f, 0.6f), Vector3.back);
        BDoubleSign(g, "Karaoke", SignMat("Cartel_Karaoke", true), new Vector3(6.6f, 6.5f, 1.3f), 3f, Vector3.right);
        BDoubleSign(g, "Hotel", SignMat("Cartel_Hotel", true), new Vector3(-9.8f, 9.5f, 1.3f), 2.4f, Vector3.right);
        BLight(g, "LuzKaraoke", new Vector3(6.6f, 6.5f, 0.6f), new Color(1f, 0.45f, 0.8f), 1.2f, 5f);
        BLight(g, "LuzEntrada", new Vector3(0f, 2.4f, 1.2f), new Color(1f, 0.85f, 0.6f), 1.2f, 5f);
    }

    /// <summary>Planta baja: el pasillo de entrada con dos barcitos y el pasillo que cruza.</summary>
    private static void BuildEntrance(Transform world)
    {
        Transform g = BGroup(world, "PlantaBaja");
        D("baldosa").Box(new Vector3(-11f, -0.2f, 2f), new Vector3(8f, 0f, 16f));
        // techo bajo del pasillo (es el piso del 2F)
        D("techo").Box(new Vector3(-11f, 2.75f, 2f), new Vector3(8f, 3f, 8f));
        D("techo").Box(new Vector3(-9f, 2.7f, 8f), new Vector3(3f, 2.75f, 10f)); // el pasillo que cruza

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
            TubeFixture(g, new Vector3(0f, 2.75f, z), false);              // Paso 71: el artefacto se ve
            BTube(g, "Tubo", new Vector3(0f, 2.5f, z), 1.1f, 5.5f, z < 4f); // el de la entrada titila
        }
        foreach (float x in new[] { -1.05f, 1.05f })
            D("metal").Box(new Vector3(x - 0.05f, 2.45f, 2f), new Vector3(x + 0.05f, 2.55f, 8f));

        // Pasillo que cruza (z 8 a 10): las paredes son las de la galeria (BuildGalleries).
        TubeFixture(g, new Vector3(-2.5f, 2.7f, 9f), true);
        BTube(g, "LuzCruce", new Vector3(-2.5f, 2.45f, 9f), 1.0f, 6f, false);
        TubeFixture(g, new Vector3(-7f, 2.7f, 9f), true);
        BTube(g, "LuzCruceOeste", new Vector3(-7f, 2.45f, 9f), 0.9f, 5.5f, false);
    }

    /// <summary>
    /// Un barcito que da al pasillo de entrada. Paso 64: cada uno se lee como lo que es.
    /// - Pocha (포장마차, la carpa coreana de comida y soju): lona naranja en las paredes, heladera
    ///   con bebidas, botellas verdes de soju en el estante, el cocinero pica verdura (cuchillo y
    ///   tabla) y revuelve, y el cliente toma soju en una mesita baja de plastico.
    /// - Fideos (牛肉麵, sopa de fideos con carne de Taiwan): zocalo de azulejo rojo, mesada de acero,
    ///   la olla grande humeando, frascos de aji en el estante, el cocinero revuelve y sirve en el
    ///   cuenco, y el cliente sorbe con el cuenco levantado.
    /// </summary>
    private static void Eatery(Transform parent, string name, Vector3 front, int side, float width, string noren, Color light)
    {
        bool pocha = name == "Pocha";
        Transform g = BGroup(parent, name);
        float depth = 2.6f, x0 = front.x, x1 = front.x + side * depth;
        float z0 = front.z - width / 2f, z1 = front.z + width / 2f, y = front.y;
        float xa = Mathf.Min(x0, x1), xb = Mathf.Max(x0, x1);
        D("azulejo").Box(new Vector3(xa, y, z0 - 0.2f), new Vector3(xb, y + 2.75f, z0));
        D("azulejo").Box(new Vector3(xa, y, z1), new Vector3(xb, y + 2.75f, z1 + 0.2f));
        float back = x1 + side * 0.2f;
        D("azulejo").Box(new Vector3(Mathf.Min(x1, back), y, z0), new Vector3(Mathf.Max(x1, back), y + 2.75f, z1));
        D("techo").Box(new Vector3(xa, y + 2.75f, z0), new Vector3(xb, y + 3f, z1));
        Vector3 facing = side < 0 ? Vector3.right : Vector3.left;   // hacia el pasillo
        float inner = x1 - side * 0.02f;                             // la cara de la pared del fondo

        // el revestimiento: lona naranja (pocha) o zocalo de azulejo rojo (fideos)
        if (pocha)
        {
            D("lona").Box(new Vector3(Mathf.Min(x1, x1 - side * 0.03f), y + 0.9f, z0), new Vector3(Mathf.Max(x1, x1 - side * 0.03f), y + 2.6f, z1));
            D("lona").Box(new Vector3(xa, y + 0.9f, z0), new Vector3(xb, y + 2.6f, z0 + 0.03f));
            D("lona").Box(new Vector3(xa, y + 0.9f, z1 - 0.03f), new Vector3(xb, y + 2.6f, z1));
        }
        else
        {
            D("azulejorojo").Box(new Vector3(Mathf.Min(x1, x1 - side * 0.03f), y, z0), new Vector3(Mathf.Max(x1, x1 - side * 0.03f), y + 1.1f, z1));
            D("azulejorojo").Box(new Vector3(xa, y, z0), new Vector3(xb, y + 1.1f, z0 + 0.03f));
            D("azulejorojo").Box(new Vector3(xa, y, z1 - 0.03f), new Vector3(xb, y + 1.1f, z1));
        }

        // barra a 1.5 m de la abertura, con tapa de acero; el estante alto con lo suyo
        float bx = x0 + side * 1.5f;
        D("madera").Box(new Vector3(Mathf.Min(bx, bx + side * 0.45f), y, z0 + 0.3f), new Vector3(Mathf.Max(bx, bx + side * 0.45f), y + 0.97f, z1 - 0.3f));
        D("metal").Box(new Vector3(Mathf.Min(bx, bx + side * 0.45f) - 0.02f, y + 0.97f, z0 + 0.28f), new Vector3(Mathf.Max(bx, bx + side * 0.45f) + 0.02f, y + 1.0f, z1 - 0.28f));
        D("madera").Box(new Vector3(Mathf.Min(x1, x1 - side * 0.25f), y + 1.9f, z0 + 0.2f), new Vector3(Mathf.Max(x1, x1 - side * 0.25f), y + 1.95f, z1 - 0.2f));
        float shelfX = x1 - side * 0.13f;
        for (int i = 0; i < 7; i++)
        {
            float z = z0 + 0.45f + i * 0.3f;
            if (pocha && i % 3 != 2) Prop(g, "Soju", "BotellaSoju", new Vector3(shelfX, y + 1.95f, z), 0f, false);
            else
            {
                // frascos: rojos (aji, kimchi) o claros (fideos secos)
                Material jar = BMat(i % 2 == 0 ? "FrascoRojo" : "FrascoClaro", "Hormigon", i % 2 == 0 ? new Color(0.7f, 0.15f, 0.1f) : new Color(0.85f, 0.78f, 0.6f));
                var jd = new BDraft { tile = 1f };
                jd.Box(new Vector3(shelfX - 0.07f, y + 1.95f, z - 0.07f), new Vector3(shelfX + 0.07f, y + 2.15f, z + 0.07f));
                BCommit(g, "Frasco", jd, jar, false);
            }
        }
        // los menus colgados en la pared del fondo, a los dos lados del cocinero
        string menu = pocha ? "Menu_Pocha" : "Menu_Fideos";
        BSign(g, "Menu", SignMat(menu), new Vector3(inner, y + 2.32f, front.z - 0.85f), new Vector2(0.4f, 0.5f), facing);
        BSign(g, "Menu", SignMat(menu), new Vector3(inner, y + 2.32f, front.z + 1.05f), new Vector2(0.4f, 0.5f), facing);

        // cortina (noren), farolito y luces
        BSign(g, "Noren", SignMat(noren), new Vector3(x0 - side * 0.05f, y + 2.15f, front.z), new Vector2(width - 0.4f, 0.7f), facing, true);
        Lantern(g, new Vector3(x0 - side * 0.3f, y + 2.2f, z1 - 0.25f));
        BLight(g, "Luz", new Vector3(x0 + side * 1.3f, y + 2.3f, front.z), light, 1.6f, 4.5f);
        BTube(g, "TuboBarra", new Vector3(x0 + side * 1.9f, y + 2.6f, front.z), 0.5f, 3.5f, false);
        BLight(g, "LuzBarra", new Vector3(bx + side * 0.2f, y + 1.7f, front.z), pocha ? new Color(1f, 0.6f, 0.3f) : new Color(1f, 0.85f, 0.6f), 0.9f, 2.6f);

        // el cocinero, lo que usa en la barra y el vapor
        float yaw = side < 0 ? 90f : -90f;
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 cook = new Vector3(bx + side * 0.75f, y, front.z + 0.4f);
        Rig cookRig = StillPerson(g, "Vendedor_" + name, cook, yaw, RandomLook(new System.Random(name.Length * 31), true), Pose.Standing, FairPerson.Role.Vendor);
        Vector3 potAt = cook + q * new Vector3(pocha ? 0.42f : 0.12f, 1.0f, 0.5f);
        Prop(g, "Olla", "Olla", potAt, 0f, false);
        ParticleSystem steam = MakePuff(g, "Vapor", potAt + Vector3.up * 0.24f, new Color(0.9f, 0.9f, 0.88f, 0.22f), 3f, 0.12f, 2.2f, 0.25f);
        if (pocha)
        {
            Prop(g, "Tabla", "TablaCortar", cook + q * new Vector3(0.03f, 1.0f, 0.46f), yaw + 90f, false);
            GameObject knife = Prop(g, "Cuchillo", "Cuchillo", cook + Vector3.up * 1.0f, 0f, false);
            Npc(cookRig, BuildingNPC.Act.Chop, null, knife != null ? knife.transform : null).SetPuff(steam);
            // heladera con bebidas en el rincon
            Vector3 fr = new Vector3(x1 - side * 0.35f, y, z0 + 0.4f);
            D("maquina").Box(new Vector3(fr.x - 0.3f, y, fr.z - 0.3f), new Vector3(fr.x + 0.3f, y + 1.75f, fr.z + 0.3f));
            BSign(g, "Heladera", BMat("HeladeraChica", "Heladera_Bebidas", Color.white, true, 0.8f, true), new Vector3(fr.x - side * 0.31f, y + 1.0f, fr.z), new Vector2(0.5f, 1.3f), facing);
        }
        else
        {
            Prop(g, "Cuenco", "Cuenco", cook + q * new Vector3(-0.28f, 1.0f, 0.5f), 0f, false);
            Npc(cookRig, BuildingNPC.Act.Ladle).SetPuff(steam);
            // la olla grande del caldo en el rincon, humeando
            Vector3 big = new Vector3(x1 - side * 0.4f, y, z0 + 0.45f);
            D("metal").Box(new Vector3(big.x - 0.3f, y, big.z - 0.3f), new Vector3(big.x + 0.3f, y + 0.7f, big.z + 0.3f));
            GameObject stock = Prop(g, "OllaGrande", "Olla", big + Vector3.up * 0.7f, 0f, false);
            if (stock != null) stock.transform.localScale = Vector3.one * 1.8f;
            MakePuff(g, "VaporGrande", big + Vector3.up * 1.12f, new Color(0.92f, 0.92f, 0.9f, 0.25f), 5f, 0.2f, 2.8f, 0.3f);
        }

        // el cliente: taburete y mesita baja de plastico, con lo suyo arriba
        Vector3 seat = new Vector3(x0 + side * 0.75f, y, front.z - 0.95f);
        Vector3 table = new Vector3(seat.x, y, front.z - 0.35f);
        Prop(g, "Taburete", "Taburete", seat, 0f, true);
        Prop(g, "Mesita", "MesaPlastico", table, 0f, true);
        Vector3 top = table + Vector3.up * 0.495f;
        Rig client = StillPerson(g, "Cliente_" + name, seat, 0f, RandomLook(new System.Random(name.Length * 17), false), Pose.Seated, FairPerson.Role.Seated);
        if (pocha)
        {
            Prop(g, "Soju", "BotellaSoju", top + new Vector3(-0.18f, 0f, 0.12f), 0f, false);
            Prop(g, "Cuenco", "Cuenco", top + new Vector3(0.05f, 0f, 0.15f), 0f, false);
            GameObject glass = Prop(g, "Vaso", "Vaso", top, 0f, false);
            Npc(client, BuildingNPC.Act.Drink, new[] { top }, glass != null ? glass.transform : null);
        }
        else
        {
            Prop(g, "Vaso", "Vaso", top + new Vector3(0.16f, 0f, 0.12f), 0f, false);
            GameObject bowl = Prop(g, "Cuenco", "Cuenco", top, 0f, false);
            Npc(client, BuildingNPC.Act.Noodles, new[] { top }, bowl != null ? bowl.transform : null);
        }
    }

    /// <summary>
    /// Paso 64: humo o vapor (particulas con un circulito difuso, Humo.png). 'rate' por segundo;
    /// con rate 0 solo sale cuando BuildingNPC hace Emit (la bocanada del que fuma).
    /// </summary>
    private static ParticleSystem MakePuff(Transform parent, string name, Vector3 pos, Color color, float rate, float size, float life, float rise)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(Vector3.up);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = life;
        main.startSpeed = rise;
        main.startSize = size;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        var em = ps.emission;
        em.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = 0.03f;
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 0.6f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = SmokeMaterial();
        return ps;
    }

    private static Material SmokeMaterial()
    {
        string path = BuildingMatDir + "/Humo.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(BuildingTexDir + "/Humo.png");
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Surface", 1f);          // transparente
        m.SetFloat("_Blend", 0f);            // alpha
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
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
        D("azulejo").Box(new Vector3(-9f, 0f, 7.8f), new Vector3(-1.4f, 3f, 8f));
        D("azulejo").Box(new Vector3(1.4f, 0f, 7.8f), new Vector3(6f, 3f, 8f));
        D("azulejo").Box(new Vector3(-1.4f, 2.75f, 7.8f), new Vector3(1.4f, 3f, 8f));
        // pared oeste, con el hueco de la 4D en el 3F/4F (Paso 66: ahi entra la vecina)
        D("azulejo").Box(new Vector3(-9.2f, 0f, 7.8f), new Vector3(-9f, 2 * FloorH, 16f));
        D("azulejo").Box(new Vector3(-9.2f, 2 * FloorH + 2.05f, 7.8f), new Vector3(-9f, 15f, 16f));
        D("azulejo").Box(new Vector3(-9.2f, 2 * FloorH, 7.8f), new Vector3(-9f, 2 * FloorH + 2.05f, 13f));
        D("azulejo").Box(new Vector3(-9.2f, 2 * FloorH, 14f), new Vector3(-9f, 2 * FloorH + 2.05f, 16f));
        D("azulejo").Box(new Vector3(6f, 0f, 7.8f), new Vector3(6.2f, 15f, 10f));
        D("zocalo").Box(new Vector3(-9f, 0f, 8f), new Vector3(-1.4f, 0.12f, 8.02f));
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
            D("baldosa", 1f, k).Box(new Vector3(-9f, y - 0.25f, 8f), new Vector3(6f, y, 10f));
            D("baldosa", 1f, k).Box(new Vector3(-9f, y - 0.25f, 10f), new Vector3(-6f, y, 16f));

            // pared de las puertas, con el hueco de la 3B (la del final) en el 3F
            if (k == 2)
            {
                float hx0 = doorX[1] - 0.5f, hx1 = doorX[1] + 0.5f;
                D("azulejo", 1f, k).Box(new Vector3(-9f, y, 7.8f), new Vector3(hx0, y + 3f, 8f));
                D("azulejo", 1f, k).Box(new Vector3(hx1, y, 7.8f), new Vector3(6f, y + 3f, 8f));
                D("azulejo", 1f, k).Box(new Vector3(hx0, y + 2.05f, 7.8f), new Vector3(hx1, y + 3f, 8f));
                // atras de la puerta: la habitacion 4B (Paso 65, AtmosphereBuilder.BuildingRoom.cs)
            }
            else D("azulejo", 1f, k).Box(new Vector3(-9f, y, 7.8f), new Vector3(6f, y + 3f, 8f));

            // zocalo oscuro al pie de las paredes (la mugre de abajo); en el 3F se corta en la puerta 3B
            if (k == 2)
            {
                D("zocalo", 1f, k).Box(new Vector3(-9f, y, 8f), new Vector3(doorX[1] - 0.5f, y + 0.12f, 8.02f));
                D("zocalo", 1f, k).Box(new Vector3(doorX[1] + 0.5f, y, 8f), new Vector3(6f, y + 0.12f, 8.02f));
            }
            else D("zocalo", 1f, k).Box(new Vector3(-9f, y, 8f), new Vector3(6f, y + 0.12f, 8.02f));
            D("zocalo", 1f, k).Box(new Vector3(-9f, y, 8f), new Vector3(-8.98f, y + 0.12f, 16f));

            // barandas: al borde del patio (sur y oeste)
            D("baranda", 1f, k).Box(new Vector3(-6f, y, 9.94f), new Vector3(2.85f, y + 1.0f, 10f));
            D("baranda", 1f, k).Box(new Vector3(-6.06f, y, 10f), new Vector3(-6f, y + 1.0f, 16f));
            D("metal", 1f, k).Box(new Vector3(-6.1f, y + 1.0f, 9.9f), new Vector3(2.85f, y + 1.06f, 10.05f));
            D("metal", 1f, k).Box(new Vector3(-6.1f, y + 1.0f, 10f), new Vector3(-5.95f, y + 1.06f, 16f));

            // puertas A, B, C (pared sur) y D (pared oeste), con su numero arriba
            for (int i = 0; i < 4; i++)
            {
                string label = F + "ABCD"[i];
                Vector3 pos = i < 3 ? new Vector3(doorX[i], y + 1f, 8.02f) : new Vector3(-8.98f, y + 1f, 13.5f);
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
                    BCommit(hinge, "Puerta", door.Fit(1f, 2.05f), BMat("PuertaChapa3D", "Puerta_Chapa", Color.white, false, 1f, true), true);
                    goalDoor = hinge;
                }
                else if (!(k == 2 && i == 3)) // la 4D la arma BuildNeighborDoor (Paso 66)
                    BSign(lg, "Puerta" + label, BMat("PuertaChapa", "Puerta_Chapa", Color.white, false, 1f, true), pos, new Vector2(1f, 2f), face);
            }

            // cartel del piso, al lado de la puerta de la escalera (mirando a la galeria, no adentro)
            Renderer fp = BSign(lg, "Piso" + BuildingFloors[k], SignMat("Piso_" + BuildingFloors[k]), new Vector3(5.4f, y + 1.9f, 9.83f), new Vector2(0.5f, 0.25f), Vector3.back);
            if (k == 2) p3.Add(fp);

            // luces de la galeria
            // Paso 71: cuatro tubos por piso (antes dos) con su artefacto a la vista; en el 2F y en el
            // 5F hay uno quemado, que deja un pozo oscuro en la galeria.
            Vector3[] spots = { new Vector3(3.2f, y + 2.75f, 9f), new Vector3(-1f, y + 2.75f, 9f), new Vector3(-5f, y + 2.75f, 9f), new Vector3(-7.5f, y + 2.75f, 13f) };
            for (int t = 0; t < spots.Length; t++)
            {
                Vector3 cp = spots[t];
                bool dead = (k == 1 && t == 0) || (k == 4 && t == 2);
                TubeFixture(lg, cp, t < 3, dead);
                if (dead) continue;
                Light l = BTube(lg, t == 1 || t == 3 ? "Tubo" : "TuboGaleria", cp - new Vector3(0f, 0.3f, 0f), 1.0f, 5.5f, k == 3 && t == 3); // en el 5F, uno titila
                if (k == 2) lights3.Add(l);
            }
            // aire acondicionado y algo en la galeria
            D("maquina", 1f, k).Box(new Vector3(-8.95f, y + 2.0f, 15.2f), new Vector3(-8.6f, y + 2.6f, 15.9f));
        }
        // el 1F tambien tiene cartel
        BSign(g, "Piso1F", SignMat("Piso_1F"), new Vector3(5.4f, 1.9f, 9.83f), new Vector2(0.5f, 0.25f), Vector3.back);

        // El barcito del 5F: el mismo de la planta baja, con la misma gente.
        Transform same = BGroup(g, "BarcitoRepetido");
        float y5 = 3 * FloorH;
        D("madera", 1f, 3).Box(new Vector3(-8.35f, y5, 11.6f), new Vector3(-7.9f, y5 + 1f, 14.4f));
        BSign(same, "Noren", SignMat("Noren_Pocha"), new Vector3(-7.7f, y5 + 2.2f, 13f), new Vector2(2.6f, 0.7f), Vector3.right, true);
        Lantern(same, new Vector3(-7.6f, y5 + 2.25f, 14.6f));
        BLight(same, "Luz", new Vector3(-8f, y5 + 2.3f, 13f), new Color(0.55f, 0.75f, 1f), 1.4f, 4f);
        // Paso 64: igual que abajo: pica en la tabla y el cliente toma soju en la mesita
        GameObject knife5 = Prop(same, "Cuchillo", "Cuchillo", new Vector3(-8.7f, y5 + 1f, 13.4f), 0f, false);
        Npc(StillPerson(same, "Vendedor_Pocha", new Vector3(-8.7f, y5, 13.4f), 90f, RandomLook(new System.Random("Pocha".Length * 31), true), Pose.Standing, FairPerson.Role.Vendor),
            BuildingNPC.Act.Chop, null, knife5 != null ? knife5.transform : null);
        Prop(same, "Olla", "Olla", new Vector3(-8.2f, y5 + 1.0f, 12.98f), 0f, false);
        Prop(same, "Tabla", "TablaCortar", new Vector3(-8.24f, y5 + 1.0f, 13.37f), 180f, false);
        Prop(same, "Taburete", "Taburete", new Vector3(-7f, y5, 12.05f), 0f, true);
        Prop(same, "Mesita", "MesaPlastico", new Vector3(-7f, y5, 12.65f), 0f, true);
        Vector3 top5 = new Vector3(-7f, y5 + 0.495f, 12.65f);
        Prop(same, "Soju", "BotellaSoju", top5 + new Vector3(-0.18f, 0f, 0.12f), 0f, false);
        Prop(same, "Cuenco", "Cuenco", top5 + new Vector3(0.05f, 0f, 0.15f), 0f, false);
        GameObject glass5 = Prop(same, "Vaso", "Vaso", top5, 0f, false);
        Npc(StillPerson(same, "Cliente_Pocha", new Vector3(-7f, y5, 12.05f), 0f, RandomLook(new System.Random("Pocha".Length * 17), false), Pose.Seated, FairPerson.Role.Seated),
            BuildingNPC.Act.Drink, new[] { top5 }, glass5 != null ? glass5.transform : null);
        D("lona", 1f, 3).Box(new Vector3(-9.0f, y5 + 0.9f, 11.6f), new Vector3(-8.97f, y5 + 2.6f, 14.4f));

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
            TubeFixture(lg, new Vector3(4.5f, ym + 2.62f, 15.26f), true);  // Paso 71
            BTube(lg, "TuboDescanso", new Vector3(4.5f, ym + 2.4f, 15.2f), 1.2f, 5.5f, false); // Paso 62: mas luz
            BLight(lg, "TuboPiso", new Vector3(4.5f, y + 2.6f, 10.7f), new Color(0.85f, 0.95f, 0.9f), 1.0f, 5f);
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
        D("azulejo").Box(new Vector3(-9f, 0f, 16f), new Vector3(-1f, 15f, 16.2f));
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
        Npc(StillPerson(room, "Cenando_EntrePisos", new Vector3(0f, 7.5f, 18.3f), 180f, RandomLook(new System.Random(404), false), Pose.Seated, FairPerson.Role.Seated, false), BuildingNPC.Act.Dinner);

        // ventanas oscuras de los pisos de verdad (alineadas con los pisos: la de arriba no)
        var rng = new System.Random(11);
        for (int k = 0; k <= 4; k++)
            foreach (float x in new[] { -7.6f, -4.4f, 2f })
            {
                if (k == 0 && (x > 0f || x < -6f)) continue; // abajo: la recepcion y la escalera
                string tex = rng.NextDouble() < 0.25 ? "Ventana_Fria" : "Ventana_Oscura";
                BSign(g, "Ventana", WindowMat(tex), new Vector3(x, k * FloorH + 1.5f, 15.98f), new Vector2(1.1f, 1.1f), Vector3.back);
            }
        // caños por la pared de la escalera y aires colgados
        foreach (float z in new[] { 10.4f, 15.5f })
            D("metal").Box(new Vector3(2.7f, 0f, z - 0.06f), new Vector3(2.84f, 15f, z + 0.06f));
        for (int k = 1; k <= 4; k++)
        {
            // Paso 62: aires de Blender (las cajas se veian como cuadrados negros flotando en el patio)
            Prop(g, "AirePatio", "AireAcondicionado", new Vector3(2.65f, k * FloorH - 0.9f, 12.4f + (k % 2) * 1.6f), -90f, false);
            Prop(g, "AirePatio", "AireAcondicionado", new Vector3(k == 2 ? 2.1f : k * 0.5f, k * FloorH + 1.8f, 15.8f), 180f, false); // el del 3F no tapa la ventana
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
        // Paso 61: el que fuma (con la brasa), la que camina por la vereda de enfrente y el que mira el patio
        Rig smoker = StillPerson(g, "Fumando_Tienda", new Vector3(-7.4f, 0f, -13.45f), 15f, RandomLook(new System.Random(3), false), Pose.Standing, FairPerson.Role.Idle);
        // Paso 64: un cigarrillo de verdad (blanco, con la punta encendida) y una brasa chiquita que
        // solo se aviva al pitar; el humo sale de la boca. Antes era un cubito naranja que titilaba.
        GameObject cig = Prop(g, "Cigarrillo", "Cigarrillo", new Vector3(-7.4f, 1.0f, -13.45f), 0f, false);
        // la punta: rojo apagado, por debajo del umbral del bloom (si no, se ve como una baliza)
        if (cig != null) cig.transform.localScale = Vector3.one * 1.4f; // un poco mas grande para que se lea en PS1
        SwapMaterial(cig, "LuzBrasa", BMat("BrasaTenue", null, new Color(0.55f, 0.12f, 0.03f), true, 0.9f));
        Light emberLight = BLight(g, "Brasa", new Vector3(-7.4f, 1.0f, -13.45f), new Color(1f, 0.45f, 0.2f), 0.004f, 0.35f); // casi nada: la mano esta a 5 cm
        ParticleSystem smoke = MakePuff(g, "Humo", new Vector3(-7.4f, 1.6f, -13.45f), new Color(0.36f, 0.37f, 0.4f, 0.12f), 0f, 0.11f, 3f, 0.15f);
        Npc(smoker, BuildingNPC.Act.Smoke, null, cig != null ? cig.transform : null, emberLight).SetPuff(smoke);
        Rig walker = StillPerson(g, "Esperando_Tienda", new Vector3(3.8f, 0f, -12.8f), 200f, RandomLook(new System.Random(5), false), Pose.Standing, FairPerson.Role.Idle);
        AudioSource can = BSound(g, "Lata", "Edificio_Lata", new Vector3(1.7f, 0.4f, -13.3f), 0.6f, 1f, 12f, true);
        if (can != null) { can.loop = false; can.playOnAwake = false; }
        Npc(walker, BuildingNPC.Act.Pedestrian, new[]
        {
            new Vector3(1.7f, 0f, -12.55f), new Vector3(1.7f, 1.25f, -13.2f), new Vector3(7f, 0f, -12.75f),
            new Vector3(-20f, 0f, -12.9f), new Vector3(-2f, 10.5f, 2f),
        }, null, null, can, 0.85f);
        Npc(StillPerson(g, "Mirando_Patio", new Vector3(0.6f, FloorH, 9.45f), 0f, RandomLook(new System.Random(9), false), Pose.Standing, FairPerson.Role.Idle),
            BuildingNPC.Act.StarePatio, new[] { new Vector3(-1.5f, 0f, 13f) });
        BuildBuildingLife(world);
    }

    // ================================================================== Paso 59: el hospedaje y las paredes

    /// <summary>
    /// La recepcion del hospedaje, abajo de la franja oeste (x -9 a -6, z 10 a 16), abierta al pasillo
    /// que cruza. No hay nadie: un mostrador con el timbre, el aviso de "self check-in", la llave 4B
    /// sobre el mostrador, el tablero con las otras tres llaves colgadas, una tele con lluvia y el
    /// altarcito de Tudigong (dios de la tierra, de Taiwan y el sur de China) con su luz roja.
    /// Devuelve la llave (la levanta BuildingDirector).
    /// </summary>
    private static Transform BuildReception(Transform world)
    {
        Transform g = BGroup(world, "Recepcion");
        // pared con ventana hacia el patio (x -6.2 a -6)
        D("azulejo").Box(new Vector3(-6.2f, 0f, 10f), new Vector3(-6f, 2.75f, 11.5f));
        D("azulejo").Box(new Vector3(-6.2f, 0f, 14.5f), new Vector3(-6f, 2.75f, 16f));
        D("azulejo").Box(new Vector3(-6.2f, 0f, 11.5f), new Vector3(-6f, 1f, 14.5f));
        D("azulejo").Box(new Vector3(-6.2f, 2.2f, 11.5f), new Vector3(-6f, 2.75f, 14.5f));
        D("metal").Box(new Vector3(-6.15f, 1f, 12.98f), new Vector3(-6.05f, 2.2f, 13.02f)); // marco
        D("techo").Box(new Vector3(-9f, 2.7f, 10f), new Vector3(-6.2f, 2.75f, 16f));
        D("zocalo").Box(new Vector3(-9f, 0f, 10f), new Vector3(-8.98f, 0.12f, 16f));

        // mostrador (no se puede pasar atras) y lo que hay arriba
        D("madera").Box(new Vector3(-9f, 0f, 12.9f), new Vector3(-6.2f, 1.05f, 13.3f));
        D("maquina").Box(new Vector3(-7.25f, 1.05f, 13.0f), new Vector3(-7.13f, 1.12f, 13.12f));      // timbre
        D("papel").Box(new Vector3(-8.5f, 1.05f, 13.0f), new Vector3(-8.1f, 1.08f, 13.25f));          // libro de huespedes
        BSign(g, "AvisoCheckin", SignMat("Aviso_Checkin"), new Vector3(-8.0f, 0.62f, 12.88f), new Vector2(0.26f, 0.32f), Vector3.back);
        Renderer key = BSign(g, "Llave4B", SignMat("Llave_4B"), new Vector3(-7.6f, 1.056f, 13.1f), new Vector2(0.06f, 0.12f), Vector3.up);
        key.transform.rotation = Quaternion.Euler(0f, 25f, 0f);

        // atras: tablero de llaves (falta la 4B), tele con lluvia, silla, altar y calendario
        BSign(g, "TableroLlaves", SignMat("Tablero_Llaves"), new Vector3(-7.6f, 1.65f, 15.97f), new Vector2(0.64f, 0.32f), Vector3.back);
        D("metal").Box(new Vector3(-7.9f, 0f, 14.2f), new Vector3(-7.5f, 0.48f, 14.6f));             // silla
        D("metal").Box(new Vector3(-7.9f, 0.48f, 14.55f), new Vector3(-7.5f, 0.95f, 14.6f));
        D("madera").Box(new Vector3(-6.95f, 1.5f, 15.4f), new Vector3(-6.25f, 1.55f, 16f));          // estante
        D("maquina").Box(new Vector3(-6.85f, 1.55f, 15.5f), new Vector3(-6.35f, 1.95f, 15.95f));     // tele
        BSign(g, "TeleLluvia", BMat("TeleLluvia", "TV_Estatica", Color.white, true, 0.9f), new Vector3(-6.6f, 1.75f, 15.49f), new Vector2(0.4f, 0.3f), Vector3.back);
        Light tv = BLight(g, "LuzTele", new Vector3(-6.6f, 1.75f, 15.1f), new Color(0.6f, 0.7f, 0.9f), 0.5f, 2.5f);
        tv.gameObject.AddComponent<TubeFlicker>();
        D("madera").Box(new Vector3(-8.95f, 1.9f, 15.45f), new Vector3(-8.3f, 1.95f, 16f));          // altar
        BSign(g, "Altar", SignMat("Altar"), new Vector3(-8.62f, 2.28f, 15.97f), new Vector2(0.14f, 0.48f), Vector3.back);
        Material vela = BMat("VelaRoja", null, new Color(1f, 0.15f, 0.1f), true, 2.2f);
        foreach (float x in new[] { -8.85f, -8.4f })
            BSign(g, "Vela", vela, new Vector3(x, 2.05f, 15.7f), new Vector2(0.04f, 0.18f), Vector3.back, true);
        BLight(g, "LuzAltar", new Vector3(-8.6f, 2.15f, 15.5f), new Color(1f, 0.2f, 0.15f), 0.9f, 2.8f);
        BSign(g, "Calendario", SignMat("Calendario"), new Vector3(-8.98f, 1.6f, 14.3f), new Vector2(0.3f, 0.38f), Vector3.right);
        // Paso 62: una lampara de escritorio en el mostrador (antes la llave casi no se veia)
        D("metal").Box(new Vector3(-8.75f, 1.05f, 13.0f), new Vector3(-8.6f, 1.07f, 13.15f));
        D("metal").Box(new Vector3(-8.69f, 1.07f, 13.06f), new Vector3(-8.66f, 1.45f, 13.09f));
        D("planta").Box(new Vector3(-8.78f, 1.42f, 12.98f), new Vector3(-8.5f, 1.52f, 13.18f));
        BLight(g, "LamparaMostrador", new Vector3(-8.3f, 1.4f, 13.05f), new Color(1f, 0.85f, 0.6f), 1.1f, 2.4f);

        // cartel arriba de la entrada a la recepcion, y su tubo
        Material cartel = SignMat("Recepcion_Cartel", true);
        BSign(g, "Cartel", cartel, new Vector3(-7.6f, 2.48f, 10.02f), CartelSize(cartel, 0.3f), Vector3.back, true);
        TubeFixture(g, new Vector3(-7.6f, 2.7f, 11.96f), true);           // Paso 71
        BTube(g, "TuboRecepcion", new Vector3(-7.6f, 2.45f, 12f), 0.9f, 5f, false);
        return key.transform;
    }

    /// <summary>
    /// Lo que la gente cuelga y deja: felpudos, zapatos, 福 en rombo, talismanes, plantas,
    /// paraguas, medidores de luz, gabinetes de incendio, avisos de papel y ropa tendida en el patio.
    /// Todo al azar con semilla (sale igual cada vez). Cerca de la escalera (x > 1.5) no se pone
    /// nada distinto entre pisos, para que el salto de StairLoop no se note.
    /// </summary>
    private static void BuildDecorations(Transform world)
    {
        Transform g = BGroup(world, "Decoracion");
        var rng = new System.Random(59);
        float[] doorX = { -4.6f, -2.0f, 0.8f };
        string[] papers = { "Aviso_Agua", "Aviso_Alquiler", "Aviso_Reciclaje" };
        Material zapato = BMat("Zapato", "Hormigon", new Color(0.18f, 0.16f, 0.15f));
        Material maceta = BMat("Maceta", "Hormigon", new Color(0.55f, 0.3f, 0.2f));
        Material rojo = BMat("GabineteRojo", "Hormigon", new Color(0.7f, 0.12f, 0.1f));
        Color[] ropa = { new Color(0.55f, 0.6f, 0.65f), new Color(0.75f, 0.72f, 0.62f), new Color(0.45f, 0.25f, 0.25f), new Color(0.3f, 0.35f, 0.45f), new Color(0.8f, 0.8f, 0.78f) };

        // ---- planta baja: buzones (sin fila del 4), avisos y un gabinete de incendio
        Transform pb = BGroup(g, "1F");
        D("metal").Box(new Vector3(-4.48f, 0.85f, 8f), new Vector3(-3.52f, 1.35f, 8.12f));
        BSign(pb, "Buzones", SignMat("Buzones"), new Vector3(-4f, 1.1f, 8.13f), new Vector2(0.94f, 0.47f), Vector3.forward);
        BSign(pb, "AvisoGato", SignMat("Aviso_Gato"), new Vector3(-5.5f, 1.5f, 8.02f), new Vector2(0.26f, 0.32f), Vector3.forward);
        BSign(pb, "AvisoAgua", SignMat("Aviso_Agua"), new Vector3(-5.85f, 1.55f, 8.02f), new Vector2(0.26f, 0.32f), Vector3.forward);
        BSign(pb, "AvisoReciclaje", SignMat("Aviso_Reciclaje"), new Vector3(-2.6f, 1.5f, 8.02f), new Vector2(0.26f, 0.32f), Vector3.forward);
        Cabinet(pb, rojo, new Vector3(-8.2f, 0f, 8f));
        foreach (float x in new[] { 2.3f, 2.7f }) Meter(pb, new Vector3(x, 0f, 8f));
        BSign(pb, "AvisoAlquiler", SignMat("Aviso_Alquiler"), new Vector3(5.2f, 1.5f, 8.02f), new Vector2(0.26f, 0.26f), Vector3.forward);
        // cajas de carton apiladas al lado de la escalera
        Material carton = BMat("Carton", "Hormigon", new Color(0.62f, 0.48f, 0.32f));
        var cajas = new BDraft { tile = 1f };
        cajas.Box(new Vector3(5.2f, 0f, 8.05f), new Vector3(5.8f, 0.4f, 8.5f));
        cajas.Box(new Vector3(5.28f, 0.4f, 8.08f), new Vector3(5.72f, 0.7f, 8.42f));
        BCommit(pb, "Cajas", cajas, carton, true);

        // ---- galerias del 2F al 6F
        for (int k = 1; k <= 4; k++)
        {
            float y = k * FloorH;
            Transform lg = BGroup(g, BuildingFloors[k]);

            for (int i = 0; i < 4; i++)
            {
                Vector3 face = i < 3 ? Vector3.forward : Vector3.right;
                Vector3 side = i < 3 ? Vector3.right : Vector3.back;
                Vector3 b = i < 3 ? new Vector3(doorX[i], y, 8.02f) : new Vector3(-8.98f, y, 13.5f);
                bool goal = k == 2 && i == 1; // la 3B/4B tiene bisagra: nada pegado a la puerta

                if (rng.NextDouble() < 0.7) // felpudo
                    BSign(lg, "Felpudo", SignMat("Felpudo"), b + face * 0.3f + Vector3.up * 0.012f, i < 3 ? new Vector2(0.7f, 0.4f) : new Vector2(0.4f, 0.7f), Vector3.up);
                if (rng.NextDouble() < 0.6) // un par de zapatos al costado
                {
                    var zd = new BDraft { tile = 1f };
                    Vector3 c = b + face * 0.25f + side * 0.75f;
                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 o = c + side * (z * 0.13f);
                        zd.Box(o - side * 0.05f, o + side * 0.05f + face * 0.26f + Vector3.up * 0.08f);
                    }
                    BCommit(lg, "Zapatos", zd, zapato, false);
                }
                if (!goal && rng.NextDouble() < 0.45 && !(k == 2 && i == 3)) // 福 en rombo (Paso 66: no en la 4D, que se abre)
                {
                    Renderer fu = BSign(lg, "Fu", SignMat("Fu"), b + Vector3.up * 1.45f + face * 0.012f, new Vector2(0.26f, 0.26f), face);
                    fu.transform.rotation = Quaternion.AngleAxis(45f, face);
                }
                if (rng.NextDouble() < 0.3) // talisman arriba del marco
                    BSign(lg, "Talisman", SignMat("Talisman"), b + Vector3.up * 2.25f + face * 0.012f - side * 0.35f, new Vector2(0.09f, 0.3f), face);
                double r = rng.NextDouble();
                if (r < 0.3) // maceta con planta
                {
                    Vector3 c = b + face * 0.3f - side * 0.8f;
                    var md = new BDraft { tile = 1f };
                    md.Box(c - new Vector3(0.16f, 0f, 0.16f), c + new Vector3(0.16f, 0.3f, 0.16f));
                    BCommit(lg, "Maceta", md, maceta, true);
                    D("planta", 1f, k).Box(c + new Vector3(-0.2f, 0.3f, -0.2f), c + new Vector3(0.2f, 0.75f, 0.2f));
                }
                else if (r < 0.5) // paraguas apoyado
                {
                    Vector3 c = b + face * 0.08f - side * 0.65f;
                    D("metal", 1f, k).Box(c - new Vector3(0.03f, 0f, 0.03f), c + new Vector3(0.03f, 0.85f, 0.03f));
                }
            }

            // al oeste de la puerta A: medidores, gabinete de incendio y un aviso (distinto por piso)
            foreach (float x in new[] { -8.5f, -8.1f }) Meter(lg, new Vector3(x, y, 8f));
            Cabinet(lg, rojo, new Vector3(-6.4f, y, 8f));
            string paper = k == 3 ? "Aviso_Gato" : papers[rng.Next(papers.Length)]; // el gato otra vez en el 5F
            BSign(lg, "Aviso", SignMat(paper), new Vector3(-7.3f, y + 1.5f, 8.02f), new Vector2(0.26f, paper == "Aviso_Alquiler" ? 0.26f : 0.32f), Vector3.forward);

            // ropa tendida sobre la baranda (del lado del patio)
            for (int i = 0; i < 2; i++)
            {
                float x = -5.4f + (float)rng.NextDouble() * 5.5f;
                Material m = RopaMat(rng, ropa);
                BSign(lg, "Ropa", m, new Vector3(x, y + 0.78f, 10.03f), new Vector2(0.45f, 0.5f), Vector3.forward, true);
            }
            // y una soga de lado a lado del patio, con ropa (Paso 62: no en el 3F, que tapaba la
            // ventana del que cena entre pisos)
            if (k == 2) continue;
            float zl = k % 2 == 0 ? 12.2f : 13.8f;
            D("metal", 1f, k).Box(new Vector3(-6f, y + 2.3f, zl - 0.01f), new Vector3(2.85f, y + 2.32f, zl + 0.01f));
            for (int i = 0; i < 4; i++)
            {
                float x = -5.2f + i * 2f + (float)rng.NextDouble() * 0.8f;
                float h = 0.4f + (float)rng.NextDouble() * 0.4f;
                Material m = RopaMat(rng, ropa);
                BSign(lg, "Tendida", m, new Vector3(x, y + 2.3f - h / 2f, zl), new Vector2(0.45f, h), Vector3.forward, true);
            }
        }
    }

    /// <summary>Paso 63: la persona con ese nombre (BuildingNPC) dentro del edificio.</summary>
    private static BuildingNPC FindNpc(Transform world, string name)
    {
        foreach (BuildingNPC n in world.GetComponentsInChildren<BuildingNPC>(true))
            if (n.name == name) return n;
        return null;
    }

    /// <summary>Paso 62: ropa tendida con un poco de brillo propio (si no, en el patio se ve negra).</summary>
    private static Material RopaMat(System.Random rng, Color[] ropa)
    {
        int i = rng.Next(ropa.Length);
        return BMat("RopaTendida" + i, "Hormigon", ropa[i], true, 0.3f);
    }

    /// <summary>Medidor de luz en la pared sur (mirando +Z): caja gris con su cartel.</summary>
    private static void Meter(Transform parent, Vector3 floor)
    {
        D("maquina").Box(floor + new Vector3(-0.15f, 1.55f, 0f), floor + new Vector3(0.15f, 1.95f, 0.1f));
        BSign(parent, "Medidor", SignMat("Medidor"), floor + new Vector3(0f, 1.75f, 0.11f), new Vector2(0.28f, 0.37f), Vector3.forward);
    }

    /// <summary>Gabinete de incendio rojo (消火栓) en la pared sur.</summary>
    private static void Cabinet(Transform parent, Material red, Vector3 floor)
    {
        var d = new BDraft { tile = 1f };
        d.Box(floor + new Vector3(-0.3f, 0.6f, 0f), floor + new Vector3(0.3f, 1.4f, 0.18f));
        BCommit(parent, "Gabinete", d, red, true);
        BSign(parent, "GabineteCartel", SignMat("Gabinete_Incendio"), floor + new Vector3(0f, 1.0f, 0.19f), new Vector2(0.5f, 0.62f), Vector3.forward);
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
            case "lona": return BMat("Lona", "Lona_Naranja", Color.white);
            case "azulejorojo": return BMat("AzulejoRojo", "Azulejo_Rojo", Color.white);
            case "calentador": return BMat("Calentador", "Hormigon", new Color(0.84f, 0.83f, 0.79f));
            case "gas": return BMat("CanoGas", "Hormigon", new Color(0.78f, 0.64f, 0.18f));
            case "balde": return BMat("Balde", null, new Color(0.2f, 0.42f, 0.7f));
            case "pvc": return BMat("PVC", "Hormigon", new Color(0.58f, 0.6f, 0.58f));
            case "luzroja": return BMat("LuzRojaCamara", null, new Color(1f, 0.1f, 0.08f), true, 1.5f);
            case "vinilico": return BMat("PisoVinilico", "Piso_Vinilico", Color.white);
            case "papelhab": return BMat("PapelHabitacion", "Papel_Habitacion", Color.white);
            case "madera": return BMat("Madera", "Hormigon", new Color(0.55f, 0.36f, 0.22f));
            case "papel": return BMat("PapelPared", "Hormigon", new Color(0.86f, 0.74f, 0.55f));
            case "maquina": return BMat("Maquina", "Hormigon", new Color(0.82f, 0.82f, 0.78f));
            case "planta": return BMat("Planta", "Hormigon", new Color(0.25f, 0.4f, 0.22f));
            case "pintura": return BMat("Pintura", null, new Color(0.85f, 0.85f, 0.8f));
            case "negro": return BMat("Negro", null, new Color(0.01f, 0.01f, 0.012f));
            case "tubo": return BMat("Tubo", null, new Color(0.9f, 1f, 0.95f), true, 1.5f);
            case "tiendapiso": return BMat("TiendaPiso", "Azulejo_Blanco", new Color(0.92f, 0.92f, 0.9f));
            case "lejos": return BMat("CiudadLejos", "Ciudad_Lejos", Color.white, true, 0.9f);
            case "negrobolsa": return BMat("BolsaNegra", "Hormigon", new Color(0.08f, 0.08f, 0.09f));
            // Paso 69: la lavanderia y la calle nevada (texturas nuevas, Herramientas/texturas_lavanderia.py)
            case "lavpiso": return BMat("LavPiso", "Lav_Piso", Color.white);
            case "lavpared": return BMat("LavPared", "Lav_Pared", Color.white);
            case "lavtecho": return BMat("LavTecho", "Lav_Techo", Color.white);
            case "aluminio": return BMat("Aluminio", "Hormigon", new Color(0.62f, 0.64f, 0.66f));
            case "nieve": return BMat("Nieve", "Nieve", Color.white);
            case "veredanieve": return BMat("VeredaNieve", "Vereda_Nieve", Color.white);
            case "panel": return BMat("BloquePanel", "Bloque_Panel", Color.white);
            // Paso 77: la terminal (Herramientas/texturas_terminal.py)
            case "terminalpiso": return BMat("TerminalPiso", "Terminal_Piso", Color.white);
            case "terminalpared": return BMat("TerminalPared", "Terminal_Pared", Color.white);
            case "chapa": return BMat("ChapaAcanalada", "Chapa_Acanalada", Color.white);
            case "lineaamarilla": return BMat("LineaAmarilla", "Hormigon", new Color(0.86f, 0.68f, 0.12f));
            // Paso 78: la pileta de la escuela
            case "piletaazulejo": return BMat("PiletaAzulejo", "Pileta_Azulejo", Color.white);
            case "aguapileta": return BMat("AguaPileta", "Agua_Pileta", Color.white, true, 0.35f);
            case "corchera": return BMat("Corchera", "Corchera", Color.white);
            case "escuelapared": return BMat("EscuelaPared", "Escuela_Pared", Color.white);
            // Paso 83: la pasada de la pileta
            case "deckpileta": return BMat("DeckPileta", "Deck_Pileta", Color.white);
            case "paredon": return BMat("Paredon", "Paredon", Color.white);
            case "tablaazul": return BMat("TablaAzul", "Hormigon", new Color(0.2f, 0.38f, 0.78f));
            case "tablaamarilla": return BMat("TablaAmarilla", "Hormigon", new Color(0.88f, 0.72f, 0.2f));
            case "banderaroja": return BMat("BanderaRoja", "Hormigon", new Color(0.78f, 0.16f, 0.12f));
            case "banderablanca": return BMat("BanderaBlanca", "Hormigon", new Color(0.92f, 0.9f, 0.86f));
            case "banderaazul": return BMat("BanderaAzul", "Hormigon", new Color(0.18f, 0.28f, 0.62f));
            case "tierra": return BMat("TierraOscura", "Hormigon", new Color(0.2f, 0.22f, 0.17f));
            // Paso 79: el noraebang
            case "karaokealfombra": return BMat("KaraokeAlfombra", "Karaoke_Alfombra", Color.white);
            case "karaokepared": return BMat("KaraokePared", "Karaoke_Pared", Color.white);
            case "karaoketecho": return BMat("KaraokeTecho", "Karaoke_Techo", Color.white);
            case "mostradorkaraoke": return BMat("MostradorKaraoke", "Mostrador_Karaoke", Color.white);   // Paso 84
            case "mostrador": return BMat("Mostrador", "Hormigon", new Color(0.28f, 0.13f, 0.08f));
            // Paso 80: la azotea
            case "azoteapiso": return BMat("AzoteaPiso", "Azotea_Piso", Color.white);
            case "azoteapared": return BMat("AzoteaPared", "Azotea_Pared", Color.white);
            case "edificionoche": return BMat("EdificioNoche", "Edificio_Noche", Color.white, true, 1.1f);   // Paso 87: era 0.6
            case "edificionoche2": return BMat("EdificioNoche2", "Edificio_Noche2", Color.white, true, 1.1f);
            // Paso 81: el PC bang
            case "pcpiso": return BMat("PCBangPiso", "PCBang_Piso", Color.white);
            case "pcpared": return BMat("PCBangPared", "PCBang_Pared", Color.white);
            case "pctecho": return BMat("PCBangTecho", "PCBang_Techo", Color.white);
            case "plasticonegro": return BMat("PlasticoNegro", null, new Color(0.04f, 0.04f, 0.05f));
            // Paso 82: el sentō
            case "sentopiso": return BMat("SentoPiso", "Sento_Piso", Color.white);
            case "sentoazulejo": return BMat("SentoAzulejo", "Sento_Azulejo", Color.white);
            case "sentomadera": return BMat("SentoMadera", "Sento_Madera", Color.white);
            case "sentomaderaoscura": return BMat("SentoMaderaOscura", "Sento_Madera", new Color(0.55f, 0.45f, 0.38f));
            case "sentopiedra": return BMat("SentoPiedra", "Sento_Piso", new Color(0.5f, 0.5f, 0.48f));
            case "sentopared": return BMat("SentoPared", "Sento_Pared", Color.white);   // Paso 88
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

    /// <summary>Paso 86: un cartel que se ilumina un poco solo ('emit' de 0 a 1), para leerlo en lugares oscuros.</summary>
    private static Material SoftMat(string tex, float emit) => BMat("Suave_" + tex, tex, Color.white, true, emit, true);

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
            // Con None, Unity apaga _EMISSION cada vez que revalida el material (por ejemplo, al hornear luz)
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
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
            Vector3 lo = Vector3.Min(min, max), hi = Vector3.Max(min, max); // Paso 59: en cualquier orden
            min = lo; max = hi;
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            Face(new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), Vector3.right, 2, 1);
            Face(new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), Vector3.left, 2, 1);
            Face(new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), Vector3.up, 0, 2);
            Face(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Vector3.down, 0, 2);
            Face(new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), Vector3.forward, 0, 1);
            Face(new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), Vector3.back, 0, 1);
        }

        /// <summary>
        /// Paso 85: un piso con huecos (el de la pileta), en una sola malla sin rendijas. 'xs' y 'zs' son
        /// los cortes; 'solid' dice que celdas tienen piso. Todas las celdas vecinas comparten sus esquinas,
        /// asi que con el temblor de la grilla PS1 se mueven juntas. Con cajas sueltas de distinto largo,
        /// las esquinas de una caian en el medio del borde de otra y se veia una linea de puntitos.
        /// </summary>
        public void Grid(Vector3 origin, float[] xs, float[] zs, float bottom, System.Func<float, float, bool> solid)
        {
            Vector3 V(float x, float y, float z) => origin + new Vector3(x, y, z);
            bool Solid(int i, int k) => i >= 0 && k >= 0 && i < xs.Length - 1 && k < zs.Length - 1 &&
                                        solid((xs[i] + xs[i + 1]) / 2f, (zs[k] + zs[k + 1]) / 2f);
            for (int i = 0; i < xs.Length - 1; i++)
                for (int k = 0; k < zs.Length - 1; k++)
                {
                    if (!Solid(i, k)) continue;
                    float x0 = xs[i], x1 = xs[i + 1], z0 = zs[k], z1 = zs[k + 1], b = bottom;
                    Face(V(x0, 0f, z1), V(x1, 0f, z1), V(x1, 0f, z0), V(x0, 0f, z0), Vector3.up, 0, 2);
                    // los costados, solo donde hay un hueco al lado
                    if (!Solid(i + 1, k)) Face(V(x1, 0f, z0), V(x1, 0f, z1), V(x1, b, z1), V(x1, b, z0), Vector3.right, 2, 1);
                    if (!Solid(i - 1, k)) Face(V(x0, 0f, z1), V(x0, 0f, z0), V(x0, b, z0), V(x0, b, z1), Vector3.left, 2, 1);
                    if (!Solid(i, k + 1)) Face(V(x1, 0f, z1), V(x0, 0f, z1), V(x0, b, z1), V(x1, b, z1), Vector3.forward, 0, 1);
                    if (!Solid(i, k - 1)) Face(V(x0, 0f, z0), V(x1, 0f, z0), V(x1, b, z0), V(x0, b, z0), Vector3.back, 0, 1);
                }
        }

        /// <summary>
        /// Paso 84: acomoda la textura para que entre una sola vez en una pieza de 'width' x 'height'
        /// metros (armada desde el origen). La hoja de las puertas mide 2.05 m y su textura es de cartel
        /// (no se repite): sin esto quedaba entera en el primer metro y arriba se estiraba el borde.
        /// </summary>
        public BDraft Fit(float width, float height)
        {
            for (int i = 0; i < uv.Count; i++) uv[i] = new Vector2(uv[i].x * tile / width, uv[i].y * tile / height);
            return this;
        }

        /// <summary>
        /// Paso 83: como Box, pero la cara de arriba va partida en tramos de 'step' metros a lo largo de x.
        /// Para pisos muy largos: con los vertices que saltan a la grilla de la pantalla, una cara de
        /// 120 m tiembla; partida en tramos no. Y al ser una sola caja no quedan caras escondidas entre
        /// tramos (esas caras de canto se colaban por las juntas como una linea de puntitos).
        /// </summary>
        public void Slab(Vector3 min, Vector3 max, float step)
        {
            Vector3 lo = Vector3.Min(min, max), hi = Vector3.Max(min, max);
            float x0 = lo.x, y0 = lo.y, z0 = lo.z, x1 = hi.x, y1 = hi.y, z1 = hi.z;
            Face(new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), Vector3.right, 2, 1);
            Face(new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), Vector3.left, 2, 1);
            for (float a = x0; a < x1 - 0.001f; a += step)
            {
                float b = Mathf.Min(a + step, x1);
                Face(new Vector3(a, y1, z1), new Vector3(b, y1, z1), new Vector3(b, y1, z0), new Vector3(a, y1, z0), Vector3.up, 0, 2);
                // los costados largos, partidos igual (si no, sus bordes no coinciden con los de arriba)
                Face(new Vector3(b, y1, z1), new Vector3(a, y1, z1), new Vector3(a, y0, z1), new Vector3(b, y0, z1), Vector3.forward, 0, 1);
                Face(new Vector3(a, y1, z0), new Vector3(b, y1, z0), new Vector3(b, y0, z0), new Vector3(a, y0, z0), Vector3.back, 0, 1);
            }
            Face(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Vector3.down, 0, 2);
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
