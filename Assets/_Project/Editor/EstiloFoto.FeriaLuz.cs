using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 91: la luz horneada del capitulo 1. Se hornea dos veces (cielo y faroles) y FairLightmaps las mezcla segun la hora.
///
/// 1. Las mallas de la escena se copian a Meshes/FotoFeria/FeriaMallas.asset con las coordenadas que necesita el mapa de luz.
/// 2. Se marca que recibe mapa (pisos, paredes, puestos) y que usa puntos de luz (lo que se mueve, lo chico, lo lejano).
/// 3. Se ponen luces de mentira en cada farolito, bombita, farol y vidriera. Al terminar se borran: no cuestan nada jugando.
/// </summary>
public static partial class EstiloFoto
{
    private static readonly Rect FeriaZone = Rect.MinMaxRect(-92f, -30f, 58f, 33f);          // x, z: por donde se camina y lo que se ve cerca
    private static string LuzDir => FeriaMat + "/Luz";
    private static List<string> luzLayout;
    private static bool luzFinal;

    [MenuItem("Callejones/Estilo foto/Capitulo 1 - 2. Hornear la luz (borrador)", false, 321)] public static void Feria2() { luzFinal = false; FeriaBake(); }
    [MenuItem("Callejones/Estilo foto/Capitulo 1 - 3. Hornear la luz (final)", false, 322)] public static void Feria3() { luzFinal = true; FeriaBake(); }

    private static void FeriaBake()
    {
        if (Application.isPlaying || Lightmapping.isRunning) { Debug.LogWarning("[Foto] Sali de Play (o espera a que termine el horneado)."); return; }
        if (EditorSceneManager.GetActiveScene().path != FeriaScene) { Debug.LogWarning("[Foto] Abri Feria.unity primero."); return; }
        Transform feria = GameObject.Find("Feria").transform;
        FeriaDosLados(true); FeriaMeshes(); string report = FeriaReceivers(feria); FeriaProbes(feria); FeriaLamps(feria);
        Debug.Log("[Foto] " + report);

        EnsureFolder(LuzDir); string path = LuzDir + "/FeriaLuz.lighting"; var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path); if (s == null) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false; s.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapResolution = luzFinal ? 12f : 8f; s.lightmapPadding = 2; s.lightmapMaxSize = 2048; s.lightmapCompression = LightmapCompression.HighQuality;
        s.directSampleCount = luzFinal ? 24 : 12; s.indirectSampleCount = luzFinal ? 112 : 48; s.environmentSampleCount = luzFinal ? 112 : 48; s.maxBounces = 2; s.lightProbeSampleCountMultiplier = 4f;
        s.ao = true; s.aoMaxDistance = 0.9f; s.aoExponentIndirect = 1.3f; s.aoExponentDirect = 0.2f; s.filteringMode = LightingSettings.FilterMode.Auto; EditorUtility.SetDirty(s); AssetDatabase.SaveAssetIfDirty(s);
        // Una pared fina tiene atras "el lado de adentro" de otra. Por defecto Unity descarta los puntos que ven muchos de esos
        // lados y los deja negros: salian manchones en los mostradores y en el fondo de los puestos.
        string pp = LuzDir + "/FeriaParametros.giparams"; var lp = AssetDatabase.LoadAssetAtPath<LightmapParameters>(pp); if (lp == null) { lp = new LightmapParameters(); AssetDatabase.CreateAsset(lp, pp); }
        lp.backFaceTolerance = 0f; lp.pushoff = 0.002f; EditorUtility.SetDirty(lp); AssetDatabase.SaveAssetIfDirty(lp); var ls = new SerializedObject(s); ls.FindProperty("m_LightmapParameters").objectReferenceValue = lp; ls.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(s); AssetDatabase.SaveAssetIfDirty(s);
        Lightmapping.lightingSettings = s;

        // Primera vuelta: solo el cielo, blanco, y el rebote del sol. Los faroles, apagados.
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.white; RenderSettings.ambientIntensity = 1f;
        Light sun = RenderSettings.sun != null ? RenderSettings.sun : GameObject.Find("Sol").GetComponent<Light>();
        sun.lightmapBakeType = LightmapBakeType.Mixed; feria.Find("LucesHorneadas").gameObject.SetActive(false);
        Lightmapping.bakeCompleted -= FeriaSkyDone; Lightmapping.bakeCompleted -= FeriaLampsDone; Lightmapping.bakeCompleted += FeriaSkyDone;
        Lightmapping.BakeAsync(); Debug.Log("[Foto] Horneando la luz del cielo (1 de 2)...");
    }

    /// <summary>
    /// Mientras se hornea, la luz rebota de los dos lados de cada cara (toldos y paredes finas). Despues se saca: si queda, Unity lo
    /// corrige solo cada vez que revisa un material y en git aparecian todos como cambiados.
    /// </summary>
    private static void FeriaDosLados(bool on)
    {
        foreach (string id in AssetDatabase.FindAssets("t:Material", new[] { FeriaMat })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id)); if (m != null) m.doubleSidedGI = on; }
    }

    private static void FeriaSkyDone()
    {
        Lightmapping.bakeCompleted -= FeriaSkyDone;
        LightmapData[] maps = LightmapSettings.lightmaps; if (maps.Length == 0) { Debug.LogError("[Foto] No salio ningun mapa de luz."); return; }
        foreach (string old in AssetDatabase.FindAssets("t:Texture", new[] { LuzDir })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(old));
        for (int i = 0; i < maps.Length; i++) AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(maps[i].lightmapColor), LuzDir + "/Cielo_" + i + ".exr");
        luzLayout = FeriaLayout();
        FairLightData d = FeriaData(); LightProbes p = LightmapSettings.lightProbes; d.points = p.positions; d.sky = Flat(p.bakedProbes); EditorUtility.SetDirty(d);

        // Segunda vuelta: de noche cerrada, solo los faroles.
        Transform feria = GameObject.Find("Feria").transform; RenderSettings.ambientLight = Color.black;
        Light sun = RenderSettings.sun != null ? RenderSettings.sun : GameObject.Find("Sol").GetComponent<Light>();
        sun.lightmapBakeType = LightmapBakeType.Realtime; feria.Find("LucesHorneadas").gameObject.SetActive(true);
        Lightmapping.bakeCompleted += FeriaLampsDone; luzWait = 20; EditorApplication.update -= FeriaLampsStart; EditorApplication.update += FeriaLampsStart;
    }

    // No se puede empezar a hornear adentro del aviso de que termino el anterior: se esperan unos cuadros.
    private static int luzWait;
    private static void FeriaLampsStart()
    {
        if (luzWait-- > 0 || Lightmapping.isRunning) return;
        EditorApplication.update -= FeriaLampsStart; Lightmapping.BakeAsync(); Debug.Log("[Foto] Horneando los faroles (2 de 2)...");
    }

    private static void FeriaLampsDone()
    {
        Lightmapping.bakeCompleted -= FeriaLampsDone;
        List<string> now = FeriaLayout(); int moved = 0; for (int i = 0; i < Mathf.Min(now.Count, luzLayout.Count); i++) if (now[i] != luzLayout[i]) moved++;
        if (moved > 0 || now.Count != luzLayout.Count) Debug.LogError("[Foto] Los dos mapas no quedaron acomodados igual (" + moved + "). No se puede usar: avisar.");
        LightmapData[] maps = LightmapSettings.lightmaps; var lamps = new Texture2D[maps.Length]; var sky = new Texture2D[maps.Length];
        for (int i = 0; i < maps.Length; i++) { lamps[i] = maps[i].lightmapColor; sky[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(LuzDir + "/Cielo_" + i + ".exr"); }
        FairLightData d = FeriaData(); d.lamps = Flat(LightmapSettings.lightProbes.bakedProbes); EditorUtility.SetDirty(d); AssetDatabase.SaveAssetIfDirty(d);

        FeriaDosLados(false);
        // Todo como estaba: el ambiente de la escena (FairClock lo lee) y sin las luces de mentira.
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.66f, 0.72f, 0.94f); RenderSettings.ambientEquatorColor = new Color(0.98f, 0.76f, 0.64f); RenderSettings.ambientGroundColor = new Color(0.42f, 0.33f, 0.28f);
        Transform feria = GameObject.Find("Feria").transform; Object.DestroyImmediate(feria.Find("LucesHorneadas").gameObject);
        Transform t = feria.Find("Luz"); GameObject g = t != null ? t.gameObject : new GameObject("Luz"); g.transform.SetParent(feria, false); g.SetActive(false);
        FairLightmaps f = g.GetComponent<FairLightmaps>() ?? g.AddComponent<FairLightmaps>(); f.Setup(sky, lamps, d); g.SetActive(true); EditorUtility.SetDirty(f);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Foto] Luz lista: " + maps.Length + " x 2 mapas de " + lamps[0].width + ", " + d.points.Length + " puntos para la gente.");
    }

    private static FairLightData FeriaData()
    {
        string path = LuzDir + "/FeriaPuntos.asset"; var d = AssetDatabase.LoadAssetAtPath<FairLightData>(path);
        if (d == null) { d = ScriptableObject.CreateInstance<FairLightData>(); AssetDatabase.CreateAsset(d, path); }
        return d;
    }

    private static float[] Flat(SphericalHarmonicsL2[] p)
    {
        var o = new float[p.Length * 27];
        for (int i = 0; i < p.Length; i++) for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) o[i * 27 + c * 9 + k] = p[i][c, k];
        return o;
    }

    private static List<string> FeriaLayout() => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)
        .Where(r => r.lightmapIndex >= 0 && r.lightmapIndex < 65000).Select(r => r.GetInstanceID() + ":" + r.lightmapIndex + ":" + r.lightmapScaleOffset.ToString("F4")).ToList();

    // ------------------------------------------------------------------ 1. mallas

    private static void FeriaMeshes()
    {
        EnsureFolder(FeriaMesh); string path = FeriaMesh + "/FeriaMallas.asset"; var box = AssetDatabase.LoadAssetAtPath<FotoMeshes>(path);
        if (box == null) { box = ScriptableObject.CreateInstance<FotoMeshes>(); box.note = "Las mallas de Feria.unity, con coordenadas para la luz horneada. Lo arma Callejones > Estilo foto."; AssetDatabase.CreateAsset(box, path); }
        var map = new Dictionary<Mesh, Mesh>(); var used = new HashSet<Mesh>(); var moving = FeriaMovers();
        Mesh Boxed(Mesh m, bool lit)
        {
            if (m == null) return null; string from = AssetDatabase.GetAssetPath(m);
            if (from == path) { used.Add(m); return m; }
            if (from.Contains("/Vehiculos/") || from.Contains("/Arboles/") || from.Contains("/Arbustos")) return null;      // Paso 92: no llevan mapa de luz
            if (map.TryGetValue(m, out Mesh done)) return done;
            bool inScene = string.IsNullOrEmpty(from), uv2 = m.HasVertexAttribute(VertexAttribute.TexCoord1);
            if (!inScene && (uv2 || !lit)) return null;                                     // modelo importado que ya sirve
            if (!m.isReadable) return null;
            Mesh c = Object.Instantiate(m); c.name = m.name; if (lit && !uv2 && c.vertexCount > 2) Unwrapping.GenerateSecondaryUVSet(c);
            MeshUtility.Optimize(c); AssetDatabase.AddObjectToAsset(c, box); map[m] = c; used.Add(c); return c;
        }
        foreach (MeshFilter f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var r = f.GetComponent<MeshRenderer>(); Mesh n = Boxed(f.sharedMesh, r != null && !moving.Contains(r));
            if (n != null && n != f.sharedMesh) { f.sharedMesh = n; EditorUtility.SetDirty(f); }
        }
        foreach (MeshCollider c in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { Mesh n = Boxed(c.sharedMesh, false); if (n != null && n != c.sharedMesh) { c.sharedMesh = n; EditorUtility.SetDirty(c); } }
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Mesh m && !used.Contains(m)) Object.DestroyImmediate(m, true);       // las de una feria anterior
        EditorUtility.SetDirty(box); AssetDatabase.SaveAssetIfDirty(box);
        Debug.Log("[Foto] Mallas: " + map.Count + " nuevas, " + used.Count + " en la caja.");
    }

    // ------------------------------------------------------------------ 2. que recibe que

    /// <summary>Todo lo que se mueve o puede desaparecer: no puede tener la luz pintada.</summary>
    private static HashSet<Renderer> FeriaMovers()
    {
        var set = new HashSet<Renderer>();
        void Add(Transform t) { foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) set.Add(r); }
        foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(a.transform);
        foreach (Rigidbody a in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(a.transform);
        Transform feria = GameObject.Find("Feria").transform, player = GameObject.Find("Player").transform; Add(player);
        foreach (string n in new[] { "Transito", "RecorridoDelGato", "Gente", "Bailarina", "TarjetasDeSellos" }) { Transform t = feria.Find(n); if (t != null) Add(t); }
        foreach (Transform t in feria.GetComponentsInChildren<Transform>(true)) if (t.name == "Farol" && t.parent.name == "Callejon") Add(t);
        foreach (MonoBehaviour b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))       // lo que algun script mueve, prende o apaga
        {
            if (b == null || b is FairClock || b is FairLightmaps) continue; SerializedProperty p = new SerializedObject(b).GetIterator();
            while (p.NextVisible(true))
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference) continue; Object o = p.objectReferenceValue;
                Transform t = o is Transform ? (Transform)o : o is GameObject ? ((GameObject)o).transform : null; if (t == null || t == b.transform || !t.gameObject.scene.IsValid()) continue;
                if (t.GetComponentsInChildren<Renderer>(true).Length < 40) Add(t);
            }
        }
        return set;
    }

    private static readonly HashSet<string> FeriaMapped = new HashSet<string> { "Baldosas", "Asfalto", "Pasto", "PisoMojado", "Fachada", "Revoque", "Pared", "Persiana", "FeriaAtlas", "FeriaCalle", "FeriaPared", "FeriaCosas", "FeriaFiesta", "FeriaObjetos",
        "ToldoRayasRojo", "ToldoRayasAzul", "ToldoRayasVerde", "ToldoRayasAmarillo", "Torii", "Teja", "PinturaCalle", "Noren", "Hueco" };

    private static string FeriaReceivers(Transform feria)
    {
        HashSet<Renderer> moving = FeriaMovers(); int mapped = 0, probes = 0, far = 0; double texels = 0; float res = luzFinal ? 12f : 8f; var by = new SortedDictionary<string, double>();
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string m = r.sharedMaterial != null ? r.sharedMaterial.name : ""; Bounds b = r.bounds; GameObject go = r.gameObject;
            if (!r.enabled || !go.activeInHierarchy && r.name == "Arboles") { GameObjectUtility.SetStaticEditorFlags(go, 0); continue; }                     // Paso 92: lo que quedo de antes, apagado
            bool inside = b.max.x > FeriaZone.xMin && b.min.x < FeriaZone.xMax && b.max.z > FeriaZone.yMin && b.min.z < FeriaZone.yMax, moves = moving.Contains(r) || !r.transform.IsChildOf(feria); if (moves && r.GetComponentInParent<TrafficCar>(true) != null) inside = true;      // Paso 92: los autos esperan lejos, pero pasan por aca
            float area = moves ? 0f : Area(r), small = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            bool map = !moves && inside && FeriaMapped.Contains(m) && area > 0.25f && small > 0.35f && !((m == "FeriaAtlas" || m == "FeriaCalle") && (b.min.y > 6f || small > 70f));              // los postes de toda la calle son una sola malla: por puntos
            float scale = 1f; if (map) { if (m == "Fachada") scale = 0.45f; else if (b.min.y > 4.6f) scale = 0.3f; else if (b.size.x * b.size.z > 1500f) scale = 0.5f; if (Mathf.Abs(b.center.x) > 75f || b.center.z < -14f) scale *= 0.45f; }
            StaticEditorFlags flags = moves ? 0 : StaticEditorFlags.ContributeGI; if (!moves && (m.StartsWith("FeriaHabitacion") || m.StartsWith("Fondo_") || m == "FeriaVidrio" || m == "Cable")) flags = 0;
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            r.receiveGI = map ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = scale; r.stitchLightmapSeams = map && luzFinal;
            bool useProbes = inside && (moves || b.center.y < 5f) && small < 12f;
            r.lightProbeUsage = !map && useProbes ? LightProbeUsage.BlendProbes : map ? LightProbeUsage.BlendProbes : LightProbeUsage.Off;    // lo lejano y lo alto: el ambiente sin mas
            if (map) { mapped++; double t = area * res * res * scale * scale; texels += t; by.TryGetValue(m, out double q); by[m] = q + t; } else if (useProbes) probes++; else far++;
            EditorUtility.SetDirty(r);
        }
        return "Mapa de luz: " + mapped + " objetos, " + (texels / 1e6).ToString("0.0") + " M de puntos (" + string.Join(", ", by.OrderByDescending(x => x.Value).Take(8).Select(x => x.Key + " " + (x.Value / 1e6).ToString("0.00"))) + "). Por puntos de luz: " + probes + ". Lejos: " + far + ".";
    }

    private static float Area(MeshRenderer r)
    {
        var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || !f.sharedMesh.isReadable) return 0f;
        Vector3[] v = f.sharedMesh.vertices; int[] t = f.sharedMesh.triangles; Matrix4x4 m = r.transform.localToWorldMatrix; float a = 0f;
        for (int i = 0; i < t.Length; i += 3) { Vector3 p = m.MultiplyPoint3x4(v[t[i]]); a += Vector3.Cross(m.MultiplyPoint3x4(v[t[i + 1]]) - p, m.MultiplyPoint3x4(v[t[i + 2]]) - p).magnitude * 0.5f; }
        return a;
    }

    private static void FeriaProbes(Transform feria)
    {
        Transform old = feria.Find("PuntosDeLuz"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var g = new GameObject("PuntosDeLuz"); g.transform.SetParent(feria, false); var pts = new List<Vector3>(); Physics.SyncTransforms();
        void Grid(float x0, float x1, float z0, float z1, float step, params float[] ys)
        {
            for (float x = x0; x <= x1; x += step) for (float z = z0; z <= z1; z += step) foreach (float y in ys) { var p = new Vector3(x, y, z); if (!Physics.CheckSphere(p, 0.12f, ~0, QueryTriggerInteraction.Ignore)) pts.Add(p); }
        }
        Grid(-32f, 32f, -4f, 7f, 1.6f, 0.35f, 1.5f); Grid(-32f, 32f, -4f, 7f, 3.2f, 3.6f);            // el pasillo y los puestos, mas apretado
        Grid(-78f, -33.5f, -11f, 11f, 3.2f, 0.4f, 1.8f, 4.5f); Grid(-32f, 32f, 8.5f, 11.5f, 3f, 0.4f, 1.8f, 4.5f); Grid(33.5f, 52f, -11f, 11f, 3.2f, 0.4f, 1.8f, 4.5f);
        Grid(-32f, 32f, -26f, -6f, 5f, 0.5f, 2.2f, 6f); Grid(-90f, -34f, -28f, -13f, 5f, 0.5f, 2.2f); Grid(7.4f, 9.8f, 12.5f, 24f, 1.2f, 0.5f, 1.8f);          // la calle y el callejon
        g.AddComponent<LightProbeGroup>().probePositions = pts.ToArray();
        Debug.Log("[Foto] Puntos de luz: " + pts.Count);
    }

    // ------------------------------------------------------------------ 3. las luces de mentira

    private static void FeriaLamps(Transform feria)
    {
        Transform old = feria.Find("LucesHorneadas"); if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform g = new GameObject("LucesHorneadas").transform; g.SetParent(feria, false); int n = 0;
        void Lamp(Vector3 at, Color c, float power, float range, float radius)
        {
            if (!FeriaZone.Contains(new Vector2(at.x, at.z))) return;
            var l = new GameObject("Luz" + n++).AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = at; l.type = LightType.Point; l.color = c; l.intensity = power; l.range = range;
            l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft; l.shadowRadius = radius;
        }
        SerializedProperty list = new SerializedObject(Object.FindFirstObjectByType<FairClock>()).FindProperty("lamps");
        Color warm = new Color(1f, 0.76f, 0.46f), red = new Color(1f, 0.48f, 0.30f), white = new Color(1f, 0.86f, 0.66f), yellow = new Color(1f, 0.70f, 0.32f);
        for (int i = 0; i < list.arraySize; i++)
        {
            var r = list.GetArrayElementAtIndex(i).objectReferenceValue as MeshRenderer; if (r == null || r.name == "Faros" || r.sharedMaterial.name == "FarolTela") continue; string m = r.sharedMaterial.name;
            if (r.name == "Bombitas") foreach (Vector3 p in Groups(r, 0.75f)) Lamp(p + new Vector3(0f, -0.06f, 0f), warm, 1.05f, 7f, 0.05f);
            else if (m == "FarolaLuz") foreach (Vector3 p in Groups(r, 0.6f)) Lamp(p + Vector3.down * 0.15f, white, p.y > 4f ? 17f : 6f, 19f, 0.12f);
            else foreach (Vector3 p in Groups(r, 0.45f)) Lamp(p + Vector3.down * 0.02f, m.EndsWith("Rojo") || m.EndsWith("Sake") ? red : m.EndsWith("Blanco") ? white : yellow, r.name == "FarolesGrandes" ? 1.3f : 0.75f, 8f, 0.16f);
        }
        // el escenario (dos reflectores desde adelante y uno por cada lado) y la placa del arco: de noche quedaban negros
        foreach (float z in new[] { -1.2f, 1.5f, 4.2f }) Lamp(new Vector3(27.6f, 3.5f, z), warm, 3.2f, 11f, 0.25f); Lamp(new Vector3(31.5f, 3.0f, 1.5f), warm, 1.2f, 7f, 0.3f);
        foreach (float z in new[] { 0.9f, 2.1f }) Lamp(new Vector3(-31.6f, 4.35f, z), warm, 1.1f, 5f, 0.2f);
        foreach (MeshRenderer r in feria.GetComponentsInChildren<MeshRenderer>())                 // vidrieras y maquinas: la luz sale hacia la vereda
        {
            string m = r.sharedMaterial != null ? r.sharedMaterial.name : ""; Bounds b = r.bounds; if (b.center.y > 4f) continue;
            if (m.StartsWith("FeriaHabitacion"))
            {
                Vector3 f = r.transform.TransformDirection(r.GetComponent<MeshFilter>().sharedMesh.normals[0]).normalized; f.y = 0f; f.Normalize();
                if (Physics.CheckSphere(b.center + f * 0.7f, 0.25f, ~0, QueryTriggerInteraction.Ignore) && !Physics.CheckSphere(b.center - f * 0.7f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) f = -f;      // para afuera
                bool cold = m.EndsWith("Almacen") || m.EndsWith("Farmacia"); float w = Mathf.Max(b.size.x, b.size.z); int k = Mathf.Max(1, Mathf.RoundToInt(w / 2f)); Vector3 side = Vector3.Cross(Vector3.up, f);
                for (int i = 0; i < k; i++) Lamp(b.center + f * 0.35f + side * ((i + 0.5f) / k - 0.5f) * w, cold ? new Color(0.84f, 0.96f, 1f) : warm, 2.6f, 9f, 0.5f);
            }
            else if (m == "FeriaVitrinaMaquina") Lamp(b.center + Vector3.back * 0.4f, new Color(0.8f, 0.93f, 1f), 1f, 5f, 0.3f);
            else if (m == "NeonRosa") Lamp(b.center + Vector3.back * 0.3f, new Color(1f, 0.35f, 0.75f), 1.2f, 6f, 0.3f);
            else if (m.StartsWith("N_")) Lamp(b.center + Vector3.back * 0.4f, new Color(1f, 0.25f, 0.2f), 1f, 5f, 0.3f);
            else if (m == "CruzVerde") Lamp(b.center + Vector3.back * 0.3f, new Color(0.3f, 1f, 0.55f), 0.7f, 5f, 0.3f);
        }
        Debug.Log("[Foto] Luces para hornear: " + n);
    }

    /// <summary>Los centros de cada bombita o farol de una malla que tiene muchos juntos.</summary>
    private static List<Vector3> Groups(MeshRenderer r, float size)
    {
        var c = new List<Vector3>(); var sum = new List<Vector3>(); var k = new List<int>(); Matrix4x4 w = r.transform.localToWorldMatrix;
        foreach (Vector3 q in r.GetComponent<MeshFilter>().sharedMesh.vertices)
        {
            Vector3 p = w.MultiplyPoint3x4(q); int at = -1; float best = size * size; for (int i = 0; i < c.Count; i++) { float d = (sum[i] / k[i] - p).sqrMagnitude; if (d < best) { best = d; at = i; } }
            if (at < 0) { c.Add(p); sum.Add(p); k.Add(1); } else { sum[at] += p; k[at]++; }
        }
        for (int i = 0; i < c.Count; i++) c[i] = sum[i] / k[i]; return c;
    }
}
