using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 92: los autos, las bicis, las motos y los arboles del capitulo 1, con modelos de verdad.
///
/// Los modelos salen de Herramientas/vehiculos.py, ruedas.py, dos_ruedas.py, auto_tapado.py y arboles.py (a_unity.py los pasa a FBX).
/// Aca se ponen en la escena en lugar de los de cajas: el objeto de cada auto es el mismo (FairTraffic y FairClock lo tienen
/// guardado), solo le cambia la malla, el material y donde van las ruedas. Las bicis viejas estaban pegadas a la malla de la
/// vereda: se recortan de ahi y se pone un modelo en el mismo lugar.
/// Lo llama "Capitulo 1 - 1. Texturas, materiales y gente". Se puede correr las veces que haga falta.
/// </summary>
public static partial class EstiloFoto
{
    private const string VehTex = FeriaTex + "/Vehiculos", VehMesh = FeriaMesh + "/Vehiculos", VehMat = FeriaMat + "/Vehiculos", TreeTex = FeriaTex + "/Arboles", TreeMesh = FeriaMesh + "/Arboles";

    /// <summary>Un modelo de auto: su rueda, el radio y donde van las de adelante y las de atras (x, z).</summary>
    private class Modelo { public string rueda; public float r; public Vector2 delante, detras; public Modelo(string w, float radio, float x0, float z0, float x1, float z1) { rueda = w; r = radio; delante = new Vector2(x0, z0); detras = new Vector2(x1, z1); } }

    private static readonly Dictionary<string, Modelo> Modelos = new Dictionary<string, Modelo>
    {
        { "Sedan", new Modelo("Rueda_auto", 0.31f, 0.761f, 1.35f, 0.760f, -1.32f) }, { "Taxi", new Modelo("Rueda_auto", 0.31f, 0.761f, 1.35f, 0.760f, -1.32f) },
        { "Compacto", new Modelo("Rueda_chapa", 0.27f, 0.644f, 1.10f, 0.654f, -1.10f) }, { "Furgon", new Modelo("Rueda_furgon", 0.32f, 0.789f, 1.58f, 0.790f, -1.50f) },
        { "Camioneta", new Modelo("Rueda_reparto", 0.27f, 0.646f, 1.05f, 0.650f, -1.05f) }, { "Colectivo", new Modelo("Rueda_colectivo", 0.50f, 1.165f, 3.05f, 1.165f, -2.75f) },
    };

    // El color de cada auto: el nombre del material y las dos pinturas (la segunda: franjas del taxi, del furgon y del colectivo).
    private static readonly Dictionary<string, string[]> Pinturas = new Dictionary<string, string[]>
    {
        { "Sedan_0", new[] { "Blanco", "#CFCBC0", "#CFCBC0" } }, { "Sedan_1", new[] { "Plata", "#83888C", "#83888C" } }, { "Sedan_2", new[] { "Azul", "#2C4468", "#2C4468" } }, { "Sedan_3", new[] { "Negro", "#16181C", "#16181C" } },
        { "Compacto_4", new[] { "Rojo", "#8E231B", "#CFCBC0" } }, { "Compacto_5", new[] { "Crema", "#C2B28C", "#CFCBC0" } }, { "Compacto_6", new[] { "Verde", "#6E8C64", "#CFCBC0" } },
        { "Taxi_7", new[] { "Amarillo", "#C98F1C", "#17181A" } }, { "Taxi_8", new[] { "Verde", "#2F6A4C", "#D2C7A4" } },
        { "Furgon_9", new[] { "Blanco", "#CCCAC2", "#244C86" } }, { "Furgon_10", new[] { "Azul", "#35598A", "#CFCBC0" } }, { "Camioneta_11", new[] { "Blanca", "#CCCAC2", "#CCCAC2" } }, { "Colectivo_12", new[] { "Linea44", "#CDC8B6", "#1F5C43" } },
        { "Sedan_13", new[] { "Crema", "#BBAA84", "#BBAA84" } }, { "Sedan_14", new[] { "Bordo", "#65191A", "#65191A" } }, { "Compacto_15", new[] { "Celeste", "#7FA0B4", "#CFCBC0" } }, { "Taxi_16", new[] { "Amarillo", "#C98F1C", "#17181A" } }, { "Furgon_17", new[] { "Rojo", "#CCCAC2", "#8E231B" } },
        { "CamionetaEstacionada", new[] { "Blanca", "#CCCAC2", "#CCCAC2" } }, { "AutoEstacionado0", new[] { "Gris", "#8B8C88", "#4A4C50" } }, { "AutoEstacionado1", new[] { "Crema", "#C2B28C", "#CFCBC0" } },
    };

    private static void FeriaVehiculos()
    {
        ImportVehiculos();
        int cars = 0, parked = 0;
        foreach (Transform body in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == "Carroceria").ToList())
        {
            bool moves = body.parent.GetComponent<TrafficCar>() != null; if (!Vestir(body.parent, body, moves)) continue; if (moves) cars++; else parked++;
        }
        int bikes = FeriaBicis(); int trees = FeriaArboles(); FeriaMotos();
        Debug.Log("[Foto] Vehiculos: " + cars + " autos que andan, " + parked + " estacionados, " + bikes + " bicicletas nuevas. Arboles: " + trees + ".");
    }

    // ------------------------------------------------------------------ importar

    private static void ImportVehiculos()
    {
        foreach (string id in AssetDatabase.FindAssets("t:Texture", new[] { VehTex, TreeTex }))
        {
            string path = AssetDatabase.GUIDToAssetPath(id), name = System.IO.Path.GetFileNameWithoutExtension(path); var imp = AssetImporter.GetAtPath(path) as TextureImporter; if (imp == null) continue;
            bool mask = name.EndsWith("_m"), cut = name == "Bici" || name == "Arbol_Hojas"; TextureWrapMode wrap = name == "Arbol_Corteza" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (imp.sRGBTexture == !mask && imp.filterMode == FilterMode.Trilinear && imp.wrapMode == wrap && imp.mipMapsPreserveCoverage == cut && imp.anisoLevel == 8) continue;
            imp.sRGBTexture = !mask; imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 8; imp.wrapMode = wrap; imp.mipmapEnabled = true; imp.maxTextureSize = 2048; imp.alphaIsTransparency = cut; imp.mipMapsPreserveCoverage = cut; imp.alphaTestReferenceValue = 0.45f;
            imp.textureCompression = cut ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed; imp.SaveAndReimport();
        }
        foreach (string id in AssetDatabase.FindAssets("t:Model", new[] { VehMesh, TreeMesh }))
        {
            string path = AssetDatabase.GUIDToAssetPath(id); var imp = AssetImporter.GetAtPath(path) as ModelImporter; if (imp == null) continue; bool read = path.EndsWith("Arbusto.fbx");     // los cercos juntan muchos arbustos en una malla
            if (imp.materialImportMode == ModelImporterMaterialImportMode.None && imp.isReadable == read && imp.animationType == ModelImporterAnimationType.None) continue;
            imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.animationType = ModelImporterAnimationType.None; imp.importAnimation = false; imp.importNormals = ModelImporterNormals.Import; imp.importTangents = ModelImporterTangents.None;
            imp.importCameras = false; imp.importLights = false; imp.importBlendShapes = false; imp.isReadable = read; imp.meshCompression = ModelImporterMeshCompression.Off; imp.generateSecondaryUV = false; imp.SaveAndReimport();
        }
    }

    /// <summary>Una parte de un FBX, por nombre ("Sedan", "Sedan_Faros"...).</summary>
    private static Mesh Parte(string folder, string file, string part = null)
    {
        part = part ?? file; foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(folder + "/" + file + ".fbx")) if (o is Mesh m && m.name == part) return m;
        return null;
    }

    private static Color Hex92(string h) { ColorUtility.TryParseHtmlString(h, out Color c); return c; }

    // ------------------------------------------------------------------ materiales

    private static Material MatVeh(string name, string shader = "Callejones/Foto Lit", string folder = VehMat)
    {
        EnsureFolder(folder); string path = folder + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find(shader); m.enableInstancing = true; return m;
    }

    private static Material Pintado(string name, string tex, string c1, string c2, bool cut = false)
    {
        Material m = MatVeh(name); m.SetTexture("_BaseMap", Tex92(VehTex, tex)); m.SetTexture("_AutoMascara", Tex92(VehTex, tex + "_m")); m.SetColor("_AutoColor", Hex92(c1)); m.SetColor("_AutoColor2", Hex92(c2));
        m.EnableKeyword("_FOTO_AUTO"); m.EnableKeyword("_SPECULAR_COLOR"); m.SetColor("_SpecColor", new Color(0.5f, 0.5f, 0.5f, 1f)); m.SetFloat("_FotoRelieve", 0f); if (cut) Recortado(m); Listo(m); return m;
    }

    /// <summary>Con agujeros (rayos de la bici, hojas): se recorta por la transparencia y se ve de los dos lados.</summary>
    private static void Recortado(Material m) { m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.45f); m.SetFloat("_Cull", 0f); m.renderQueue = 2450; m.SetOverrideTag("RenderType", "TransparentCutout"); }

    private static Material Luces(string name, Color glow, float tint)
    {
        Material m = MatVeh(name); Texture2D t = Tex92(VehTex, "Auto_Luces"); m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", new Color(tint, tint, tint)); m.SetFloat("_FotoRelieve", 0f); m.SetColor("_SpecColor", new Color(0.4f, 0.4f, 0.4f)); m.SetFloat("_Smoothness", 0.8f); m.EnableKeyword("_SPECULAR_COLOR");
        if (glow.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", glow); } else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        Listo(m); return m;
    }

    private static void Listo(Material m) { m.globalIlluminationFlags = m.IsKeywordEnabled("_EMISSION") ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack; EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); }

    private static Texture2D Tex92(string folder, string name) { foreach (string e in new[] { ".jpg", ".png" }) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + name + e); if (t != null) return t; } Debug.LogError("[Foto] Falta la textura " + folder + "/" + name); return null; }

    // ------------------------------------------------------------------ autos

    private static bool Vestir(Transform car, Transform body, bool moves)
    {
        Transform shell = body.Find("Malla"); if (shell == null || !Pinturas.TryGetValue(car.name, out string[] p)) return false;
        string kind = moves ? car.name.Split('_')[0] : ModeloDe(shell.GetComponent<MeshFilter>().sharedMesh); if (!Modelos.TryGetValue(kind, out Modelo k)) return false;
        Mesh m = Parte(VehMesh, kind); if (m == null) { Debug.LogError("[Foto] Falta el modelo " + kind); return false; }
        Poner(shell, m, Pintado("Auto_" + kind + "_" + p[0], "Auto_" + kind, p[1], p[2]), true);
        Transform front = body.Find("Faros"), rear = body.Find("LucesTraseras");
        if (front != null) Poner(front, Parte(VehMesh, kind, kind + "_Faros"), moves ? Luces("AutoFaros", new Color(1.7f, 1.5f, 1.15f), 1f) : Luces("AutoFarosApagados", Color.black, 0.8f), false);
        if (rear != null) Poner(rear, Parte(VehMesh, kind, kind + "_Traseras"), moves ? Luces("AutoTraseras", new Color(0.75f, 0.75f, 0.75f), 1f) : Luces("AutoTraserasApagadas", Color.black, 0.9f), false);
        Mesh wheel = Parte(VehMesh, k.rueda); Material rubber = Pintado("Auto_Ruedas", "Auto_Ruedas", "#FFFFFF", "#FFFFFF");
        for (int i = 0; i < 8; i++)
        {
            Transform w = car.Find("Rueda" + i); if (w == null) break; if (i > 3) { w.gameObject.SetActive(false); continue; }
            Vector2 at = i < 2 ? k.delante : k.detras; float side = i % 2 == 0 ? -1f : 1f; Poner(w, wheel, rubber, true);
            w.localPosition = new Vector3(side * at.x, k.r, at.y); w.localScale = new Vector3(side, 1f, 1f); w.localRotation = Quaternion.Euler(37f * i + car.GetSiblingIndex() * 23f, 0f, 0f); EditorUtility.SetDirty(w);
        }
        Bounds b = m.bounds; SombraDeAuto(car, kind == "Colectivo" ? 2.9f : b.size.x * 1.25f, b.size.z * 1.12f);
        if (moves)
        {
            var so = new SerializedObject(car.GetComponent<TrafficCar>()); so.FindProperty("wheelRadius").floatValue = k.r; so.FindProperty("length").floatValue = b.size.z; so.ApplyModifiedPropertiesWithoutUndo();
            Transform beam = car.Find("Haz"); if (beam == null) { beam = new GameObject("Haz").transform; beam.SetParent(car, false); }
            beam.localPosition = new Vector3(0f, 0.03f, b.max.z - 0.1f); beam.localScale = new Vector3(kind == "Colectivo" ? 1.35f : 1f, 1f, kind == "Colectivo" ? 1.2f : 1f); Poner(beam, HazMesh(), HazMat(), false); beam.GetComponent<MeshRenderer>().lightProbeUsage = LightProbeUsage.Off;
        }
        return true;
    }

    /// <summary>Que modelo es un auto estacionado: por el nombre de la malla (si ya se cambio) o por el tamaño de la de cajas.</summary>
    private static string ModeloDe(Mesh m)
    {
        if (Modelos.ContainsKey(m.name)) return m.name; Vector3 s = m.bounds.size;
        return s.z > 7f ? "Colectivo" : s.z > 4.6f && s.y > 1.5f ? "Furgon" : s.z > 3.8f ? "Sedan" : s.y > 1.45f ? "Camioneta" : "Compacto";
    }

    private static void Poner(Transform t, Mesh mesh, Material mat, bool shadow)
    {
        if (t == null || mesh == null) return; if (!t.TryGetComponent(out MeshFilter f)) f = t.gameObject.AddComponent<MeshFilter>(); if (!t.TryGetComponent(out MeshRenderer r)) r = t.gameObject.AddComponent<MeshRenderer>();
        f.sharedMesh = mesh; r.sharedMaterials = new[] { mat }; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.BlendProbes; EditorUtility.SetDirty(t.gameObject);
    }

    private static void SombraDeAuto(Transform car, float w, float l)
    {
        Shadow(car, 1f); Transform s = car.Find("SombraContacto"); s.localScale = new Vector3(w, l, 1f); s.localPosition = new Vector3(0f, 0.016f, 0f);
    }

    private static Material HazMat() { Material m = MatVeh("HazDeFaros", "Callejones/Haz de luz"); m.SetColor("_BaseColor", new Color(0.42f, 0.35f, 0.24f)); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); return m; }

    private static Mesh HazMesh()
    {
        string path = FeriaMesh + "/HazDeFaros.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m != null) return m;
        m = new Mesh { name = "HazDeFaros" }; m.vertices = new[] { new Vector3(-2.3f, 0f, 0f), new Vector3(-2.3f, 0f, 9f), new Vector3(2.3f, 0f, 9f), new Vector3(2.3f, 0f, 0f) }; m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        m.normals = Enumerable.Repeat(Vector3.up, 4).ToArray(); m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateBounds(); AssetDatabase.CreateAsset(m, path); return m;
    }

    // ------------------------------------------------------------------ recortar lo viejo

    /// <summary>
    /// Saca de una malla los triangulos que cumplen 'kill' (reciben las tres puntas, en coordenadas de la malla, y el centro de la UV).
    /// Los vertices quedan: asi no cambian las coordenadas de la luz horneada de todo lo demas.
    /// </summary>
    private static int Recortar(MeshFilter f, System.Func<Vector3, Vector3, Vector3, Vector2, bool> kill)
    {
        Mesh m = f.sharedMesh; if (m == null || !m.isReadable) return 0; Vector3[] v = m.vertices; Vector2[] u = m.uv; int[] t = m.triangles; var keep = new List<int>(t.Length);
        for (int i = 0; i < t.Length; i += 3) if (!kill(v[t[i]], v[t[i + 1]], v[t[i + 2]], (u[t[i]] + u[t[i + 1]] + u[t[i + 2]]) / 3f)) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
        int gone = (t.Length - keep.Count) / 3; if (gone == 0) return 0;
        m.triangles = keep.ToArray(); EditorUtility.SetDirty(m); string path = AssetDatabase.GetAssetPath(m); if (!string.IsNullOrEmpty(path)) AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path)); return gone;
    }

    private static int Celda(Vector2 uv) => Mathf.Clamp((int)(uv.x * 4f), 0, 3) + 4 * Mathf.Clamp((int)((1f - uv.y) * 4f), 0, 3);

    // ------------------------------------------------------------------ bicicletas

    private static int FeriaBicis()
    {
        string[][] paint = { new[] { "Roja", "#8E231B" }, new[] { "Azul", "#2C4468" }, new[] { "Crema", "#C2B28C" }, new[] { "Negra", "#1A1B1E" }, new[] { "Verde", "#35564A" }, new[] { "Plata", "#8B8F92" } };
        var mats = paint.Select(p => Pintado("Bici_" + p[0], "Bici", p[1], p[1], true)).ToArray(); Transform feria = GameObject.Find("Feria").transform; var spots = new List<(Vector3 at, Vector3 dir)>();
        foreach (MeshFilter f in feria.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = f.GetComponent<MeshRenderer>(); string mat = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : ""; if (mat != "FeriaCalle" && mat != "FeriaPared" && mat != "FeriaAtlas" || f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
            // El manubrio era una caja de 0,5 x 0,03 x 0,03 m a 0,96 m del piso: no hay otra cosa asi. De ahi sale donde esta cada bici.
            Vector3[] v = f.sharedMesh.vertices; int[] t = f.sharedMesh.triangles; var bars = new List<Vector3>();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c)), s = hi - lo;
                if (s.y > 0.001f || Mathf.Abs(hi.y - 0.975f) > 0.01f || Mathf.Abs(s.x - 0.5f) > 0.01f || Mathf.Abs(s.z - 0.03f) > 0.005f) continue; Vector3 m = (lo + hi) * 0.5f; if (bars.All(q => (q - m).sqrMagnitude > 0.05f)) bars.Add(m);
            }
            if (bars.Count == 0) continue;
            Recortar(f, (a, b, c, uv) => bars.Any(q => new[] { a, b, c }.All(p => Mathf.Abs(p.x - q.x) < 0.27f && Mathf.Abs(p.z - q.z - 0.45f) < 0.86f && p.y < 1.0f && p.y > -0.01f)));
            foreach (Vector3 q in bars) spots.Add((f.transform.TransformPoint(new Vector3(q.x, 0f, q.z + 0.45f)), f.transform.TransformDirection(Vector3.back)));
        }
        if (spots.Count == 0) return 0;                                                                    // ya se habian cambiado
        Transform old = feria.Find("Bicicletas"); if (old != null) Object.DestroyImmediate(old.gameObject); Transform g = new GameObject("Bicicletas").transform; g.SetParent(feria, false);
        Mesh[] meshes = { Parte(VehMesh, "BiciA"), Parte(VehMesh, "BiciB"), Parte(VehMesh, "BiciC") }; var rng = new System.Random(9201); int n = 0;
        foreach (var s in spots.OrderBy(q => q.at.x))
        {
            Transform b = new GameObject("Bici" + n).transform; b.SetParent(g, false); b.position = s.at + new Vector3((float)rng.NextDouble() * 0.16f - 0.08f, 0f, (float)rng.NextDouble() * 0.12f - 0.06f);
            b.rotation = Quaternion.LookRotation(s.dir) * Quaternion.Euler(0f, (float)rng.NextDouble() * 14f - 7f, -5f - (float)rng.NextDouble() * 2.5f);                                   // apoyada en la pata
            Poner(b, meshes[n % 3], mats[(n * 5 + n / 3) % mats.Length], true); n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ motos y un auto tapado

    private static void FeriaMotos()
    {
        Transform feria = GameObject.Find("Feria").transform, old = feria.Find("Motos"); if (old != null) Object.DestroyImmediate(old.gameObject); Transform g = new GameObject("Motos").transform; g.SetParent(feria, false);
        void Moto(string name, string model, string paint, string c1, Vector3 at, float yaw)
        {
            Transform t = new GameObject(name).transform; t.SetParent(g, false); t.position = at; t.rotation = Quaternion.Euler(0f, yaw, 0f); Transform b = new GameObject("Cuerpo").transform; b.SetParent(t, false); b.localRotation = Quaternion.Euler(0f, 0f, -6f);
            foreach (var p in new[] { ("", Pintado("Scooter_" + paint, "Scooter", c1, c1)), ("_Ruedas", Pintado("Auto_Ruedas", "Auto_Ruedas", "#FFFFFF", "#FFFFFF")), ("_Faros", Luces("AutoFarosApagados", Color.black, 0.8f)), ("_Traseras", Luces("AutoTraserasApagadas", Color.black, 0.9f)) })
            {
                Mesh m = Parte(VehMesh, model, model + p.Item1); if (m == null) continue; Transform q = new GameObject("Parte" + p.Item1).transform; q.SetParent(b, false); Poner(q, m, p.Item2, p.Item1 != "_Faros" && p.Item1 != "_Traseras");
            }
            Shadow(t, 1f); Transform s = t.Find("SombraContacto"); s.localScale = new Vector3(0.9f, 1.9f, 1f); var c = t.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0f, 0.55f, 0f); c.size = new Vector3(0.6f, 1.1f, 1.7f);
        }
        Moto("MotoDelAlmacen", "Scooter", "Celeste", "#5E8794", new Vector3(-63.55f, 0f, 10.55f), 168f);
        Moto("MotoDeLaCuadra", "Scooter", "Bordo", "#65191A", new Vector3(-32.9f, 0f, 10.5f), 196f);
        Moto("MotoDeReparto", "ScooterReparto", "Crema", "#C9BE9C", new Vector3(-4.55f, 0f, 10.6f), 98f);

        // En el lugar vacio del estacionamiento de enfrente, un auto tapado con una lona. Hace mucho que nadie lo mueve.
        Transform lot = feria.Find("Edificios/Sur44"); if (lot == null) return; Transform cover = new GameObject("AutoTapado").transform; cover.SetParent(g, false); cover.position = lot.TransformPoint(new Vector3(-5.65f, 0.04f, 3f)); cover.rotation = lot.rotation * Quaternion.Euler(0f, 88f, 0f);
        Poner(cover, Parte(VehMesh, "AutoTapado"), Lona("LonaGris", new Color(0.46f, 0.50f, 0.54f), 0.10f, 0.35f), true); SombraDeAuto(cover, 2.7f, 5.2f);
    }

    private static Material Lona(string name, Color color, float shine, float gloss)
    {
        Material m = MatVeh(name); m.SetColor("_BaseColor", color); m.EnableKeyword("_FOTO_SUPERFICIE"); m.EnableKeyword("_FOTO_MOVIL"); m.EnableKeyword("_FOTO_MANCHAS"); m.SetFloat("_FotoManchas", 0.7f); m.SetFloat("_FotoRelieve", 0.3f); m.SetFloat("_FotoEscala", 1.2f);
        for (int i = 0; i < 4; i++) m.SetVector("_Capas" + i, Vector4.one * Tela); m.SetTexture("_Superficies", AssetDatabase.LoadAssetAtPath<Texture2DArray>(FeriaTex + "/Superficies.jpg")); m.SetColor("_SpecColor", new Color(shine, shine, shine)); m.SetFloat("_Smoothness", gloss); m.EnableKeyword("_SPECULAR_COLOR"); Listo(m); return m;
    }

    // ------------------------------------------------------------------ arboles

    private static Material Corteza() { Material m = MatVeh("ArbolCorteza", folder: FeriaMat + "/Arboles"); m.SetTexture("_BaseMap", Tex92(TreeTex, "Arbol_Corteza")); m.SetFloat("_FotoRelieve", 1.3f); m.EnableKeyword("_FOTO_VIENTO"); m.SetFloat("_Viento", 0.09f); Listo(m); return m; }

    private static Material HojasMat(string name, Color tint) { Material m = MatVeh(name, folder: FeriaMat + "/Arboles"); m.SetTexture("_BaseMap", Tex92(TreeTex, "Arbol_Hojas")); m.SetColor("_BaseColor", tint); m.SetFloat("_FotoRelieve", 0f); m.EnableKeyword("_FOTO_VIENTO"); m.SetFloat("_Viento", 0.09f); Recortado(m); Listo(m); return m; }

    private static int FeriaArboles()
    {
        Transform feria = GameObject.Find("Feria").transform; Material bark = Corteza(); Material[] leaves = { HojasMat("ArbolHojas", new Color(1.06f, 1.08f, 0.98f)), HojasMat("ArbolHojasClaras", new Color(1.25f, 1.15f, 0.82f)) }; int n = 0; var rng = new System.Random(9202);
        foreach (MeshFilter f in feria.GetComponentsInChildren<MeshFilter>(true).Where(q => q.name == "Arboles" && q.sharedMesh != null && q.sharedMesh.isReadable).ToList())
        {
            // Donde estaba cada tronco y de que ancho: los vertices de mas abajo, agrupados.
            Vector3[] v = f.sharedMesh.vertices; float low = v.Min(p => p.y); var feet = new List<List<Vector3>>();
            foreach (Vector3 p in v) if (p.y < low + 0.02f) { var near = feet.FirstOrDefault(l => (l[0] - p).sqrMagnitude < 0.4f); if (near == null) feet.Add(new List<Vector3> { p }); else near.Add(p); }
            Transform old = f.transform.parent.Find("ArbolesNuevos"); if (old != null) Object.DestroyImmediate(old.gameObject); Transform g = new GameObject("ArbolesNuevos").transform; g.SetParent(f.transform.parent, false);
            foreach (List<Vector3> l in feet)
            {
                Vector3 c = new Vector3((l.Min(p => p.x) + l.Max(p => p.x)) * 0.5f, low, (l.Min(p => p.z) + l.Max(p => p.z)) * 0.5f); float size = (l.Max(p => p.x) - l.Min(p => p.x)) * 0.5f / 0.16f; string model = "Arbol" + "ABC"[n % 3];
                Transform t = new GameObject("Arbol" + n).transform; t.SetParent(g, false); t.localPosition = c + Vector3.down * 0.03f; t.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f); t.localScale = Vector3.one * Mathf.Clamp(size, 0.9f, 1.3f) * (0.88f + (float)rng.NextDouble() * 0.10f);
                Transform a = new GameObject("Tronco").transform, b = new GameObject("Hojas").transform; a.SetParent(t, false); b.SetParent(t, false); Poner(a, Parte(TreeMesh, model, model + "_Tronco"), bark, true); Poner(b, Parte(TreeMesh, model, model + "_Hojas"), leaves[n % 4 == 1 ? 1 : 0], true);
                if (t.position.y < 0.2f) { var col = t.gameObject.AddComponent<CapsuleCollider>(); col.radius = 0.17f; col.height = 2.4f; col.center = Vector3.up * 1.2f; }       // los del pasto no tienen cantero: se atravesaban
                n++;
            }
            f.gameObject.SetActive(false);                                                                    // los de antes quedan apagados: de ahi salen los lugares
        }
        FeriaArbustos(feria, leaves[0]); return n;
    }

    /// <summary>Los arbustos de los canteros del cruce, los de las macetas de cemento y los cercos de la plaza (que eran cajas verdes).</summary>
    private static void FeriaArbustos(Transform feria, Material leaf)
    {
        Mesh bush = Parte(TreeMesh, "Arbusto"); var all = new List<Matrix4x4>(); var rng = new System.Random(9203); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        void Add(Vector3 p, Vector3 s) => all.Add(Matrix4x4.TRS(p, Quaternion.Euler(0f, R(0f, 360f), 0f), s));
        Transform corner = feria.Find("Cruce/EsquinaPlantas"); bool first = corner != null && corner.gameObject.activeSelf;
        if (first)
        {
            foreach (float x in new[] { -77.3f, -74.8f }) { Add(new Vector3(x - 0.20f, 0.62f, 11.6f), Vector3.one * 0.72f); Add(new Vector3(x + 0.22f, 0.62f, 11.6f), new Vector3(0.66f, 0.95f, 0.66f)); }
            corner.gameObject.SetActive(false);
        }
        foreach (MeshFilter f in feria.GetComponentsInChildren<MeshFilter>(true).Where(q => q.transform.parent != null && q.transform.parent.name == "Plaza" && q.GetComponent<MeshRenderer>() != null && q.GetComponent<MeshRenderer>().sharedMaterial != null && q.GetComponent<MeshRenderer>().sharedMaterial.name == "FeriaCalle"))
            Recortar(f, (a, b, c, uv) =>
            {
                if (Celda(uv) != 4) return false; Vector3 lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c)), s = hi - lo; if (hi.y > 0.72f) return false;
                if (s.y < 0.01f && hi.y > 0.5f)                                       // la tapa de cada caja: de ahi sale el largo
                {
                    bool alongX = s.x > s.z; float len = alongX ? s.x : s.z; Vector3 mid = (lo + hi) * 0.5f; if (!cercos.Any(q => (q - mid).sqrMagnitude < 0.05f)) { cercos.Add(mid); int k = Mathf.Max(2, Mathf.RoundToInt(len / 0.62f)); for (int i = 0; i < k; i++) { float u = ((i + 0.5f) / k - 0.5f) * (len - 0.3f); Add(f.transform.TransformPoint(mid + (alongX ? new Vector3(u, 0f, 0f) : new Vector3(0f, 0f, u))) + Vector3.down * (hi.y + 0.04f), new Vector3(R(0.66f, 0.80f), hi.y * R(1.0f, 1.18f), R(0.66f, 0.80f))); } }
                }
                return true;
            });
        cercos.Clear(); if (all.Count > 0) Juntar(feria, "Arbustos", all, bush, leaf);

        // Las macetas de cemento: el lugar sale de la tierra (un rectangulo marron de 0,8 x 0,6), que no se borra.
        var pots = new List<Matrix4x4>(); var places = new List<Vector3>();
        foreach (MeshFilter f in feria.GetComponentsInChildren<MeshFilter>(true).Where(q => q.name == "Macetas" && q.sharedMesh != null && q.sharedMesh.isReadable))
        {
            Recortar(f, (a, b, c, uv) => uv.x > 0.505f && uv.x < 0.745f && uv.y > 0.505f && uv.y < 0.745f);                                                // las cartas del arbusto viejo
            Vector3[] v = f.sharedMesh.vertices; Vector2[] u = f.sharedMesh.uv; int[] t = f.sharedMesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector2 uv = (u[t[i]] + u[t[i + 1]] + u[t[i + 2]]) / 3f; if (uv.x < 0.38f || uv.x > 0.495f || uv.y < 0.255f || uv.y > 0.37f) continue; Vector3 a = f.transform.TransformPoint(v[t[i]]), b = f.transform.TransformPoint(v[t[i + 1]]), c = f.transform.TransformPoint(v[t[i + 2]]), lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c)), s = hi - lo;
                if (s.y > 0.01f || Mathf.Max(s.x, s.z) < 0.65f) continue; Vector3 p = (lo + hi) * 0.5f; if (places.Any(q => (q - p).sqrMagnitude < 0.1f)) continue; places.Add(p); rng = new System.Random(9300 + places.Count); pots.Add(Matrix4x4.TRS(p + Vector3.down * 0.17f, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(0.60f, 0.52f, 0.60f)));
            }
        }
        Juntar(feria, "ArbustosMacetas", pots, bush, leaf);
    }

    /// <summary>Muchos arbustos en una malla por zona de 25 m (la camara descarta la que no ve).</summary>
    private static void Juntar(Transform feria, string name, List<Matrix4x4> all, Mesh bush, Material leaf)
    {
        EnsureFolder(FeriaMesh); string path = FeriaMesh + "/" + name + ".asset"; AssetDatabase.DeleteAsset(path); Transform old = feria.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject); Transform g = new GameObject(name).transform; g.SetParent(feria, false);
        int z = 0; foreach (var zone in all.GroupBy(q => Mathf.FloorToInt(q.m03 / 25f)).OrderBy(q => q.Key))
        {
            var part = new Mesh { name = name + z, indexFormat = IndexFormat.UInt32 }; part.CombineMeshes(zone.Select(q => new CombineInstance { mesh = bush, transform = q }).ToArray(), true, true); part.RecalculateBounds();
            if (z == 0) AssetDatabase.CreateAsset(part, path); else AssetDatabase.AddObjectToAsset(part, path);
            Transform t = new GameObject(part.name).transform; t.SetParent(g, false); Poner(t, part, leaf, true); z++;
        }
        if (z > 0) AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
    }
    private static readonly List<Vector3> cercos = new List<Vector3>();
}
