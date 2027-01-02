using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Paso 91: el capitulo 1 (la feria) en el estilo "foto" del videoclub.
///
/// No arma nada nuevo: abre Feria.unity tal como la deja Callejones > Feria de dia (capitulo 1) y le cambia la piel.
/// Cada material se reemplaza por otro CON EL MISMO NOMBRE en Materials/FotoFeria (los scripts del juego buscan por
/// nombre: FairClock, SignCatalog...). Los de siempre no se tocan. Se puede correr todas las veces que haga falta.
///
/// Orden: 1 (materiales, gente y camara) y despues 2 (luz). Si se rearma la feria, hay que correr los dos de nuevo.
/// Las texturas salen de Herramientas/foto_feria.py y foto_carteles.py.
/// </summary>
public static partial class EstiloFoto
{
    private const string FeriaScene = Root + "/Scenes/Feria.unity";
    private const string FeriaTex = Root + "/Textures/FotoFeria", FeriaMat = Root + "/Materials/FotoFeria", FeriaMesh = Root + "/Meshes/FotoFeria";

    // Las 16 fotos de Superficies.jpg, en orden.
    private const int MaderaPintada = 0, Madera = 1, MaderaVieja = 2, Chapa = 3, Oxido = 4, Cortina = 5, Plastico = 6, Tela = 7,
        Yeso = 8, Hormigon = 9, Goma = 10, Papel = 11, Hojas = 12, Cuero = 13, Tejas = 14, Liso = 15;

    /// <summary>Lo que va en cada material que era de color liso. capas: 1 (todo igual) o 16 (una por color de la paleta).</summary>
    private class Piel
    {
        public int[] capas; public bool movil; public float manchas, relieve = 0.6f, fuerza = 1f, escala = 1f, brillo, pulido = 0.3f;
        public Piel(params int[] c) { capas = c; }
    }

    private static readonly Dictionary<string, Piel> Pieles = new Dictionary<string, Piel>
    {
        // rojo, blanco, azul, amarillo / verde, naranja, rosa, madera / madera oscura, metal, plastico azul, negro / crema, violeta, verde claro, concreto
        { "FeriaAtlas", new Piel(MaderaPintada, MaderaPintada, Tela, MaderaPintada,  MaderaPintada, Cuero, Tela, Madera,  Madera, Chapa, Plastico, Goma,  MaderaPintada, Tela, Cuero, Hormigon) },
        // La misma paleta segun DONDE esta: un poste verde es de chapa, un puesto verde es de madera y una pared verde es de revoque (VarianteDe).
        { "FeriaCalle", new Piel(Chapa, Chapa, Chapa, Chapa,  Chapa, Plastico, Plastico, Madera,  Madera, Chapa, Plastico, Goma,  Hormigon, Chapa, Hojas, Hormigon) },
        { "FeriaPared", new Piel(Yeso, Yeso, Yeso, Yeso,  Yeso, Yeso, Yeso, Madera,  Madera, Chapa, Chapa, Goma,  Yeso, Yeso, Yeso, Hormigon) { manchas = 0.6f } },
        { "FeriaCosas", new Piel(Cuero, Plastico, Plastico, Cuero,  Cuero, Cuero, Cuero, Madera,  Madera, Chapa, Plastico, Goma,  Papel, Cuero, Cuero, Hormigon) { relieve = 0.3f, brillo = 0.12f, pulido = 0.5f } },
        { "FeriaAutos", new Piel(Liso, Liso, Liso, Liso,  Liso, Liso, Liso, Madera,  Goma, Chapa, Liso, Goma,  Liso, Liso, Liso, Chapa) { relieve = 0.05f, brillo = 0.35f, pulido = 0.72f, manchas = 0.18f } },
        // los mismos colores en lo que se mueve: autos, ruedas, peces
        { "FeriaPaleta", new Piel(Cuero, Cuero, Cuero, Cuero,  Cuero, Cuero, Cuero, Cuero,  Cuero, Chapa, Plastico, Goma,  Cuero, Cuero, Cuero, Chapa) { movil = true, fuerza = 0.7f, relieve = 0.1f, brillo = 0.25f, pulido = 0.55f } },
        // Paleta de los edificios: marco, hormigon claro, oxido, metal / ropa y toldos x4 / rosa, plantas, celeste, caja / aluminio, verde, madera, negro
        { "Detalles", new Piel(Chapa, Yeso, Oxido, Chapa,  Tela, Tela, Tela, Tela,  Tela, Hojas, Plastico, Hormigon,  Chapa, Hojas, Madera, Liso) { manchas = 0.5f } },
        { "PersonasPaleta", new Piel(Cuero) { movil = true, relieve = 0.2f } },
        { "MetalOscuro", new Piel(Chapa) }, { "Persiana", new Piel(Cortina) { manchas = 0.4f, relieve = 0f, fuerza = 0.55f, escala = 1.4f } },
        { "Revoque", new Piel(Yeso) { manchas = 0.7f } }, { "Noren", new Piel(Tela) { relieve = 0.3f } }, { "Toldo", new Piel(Tela) },
        { "Teja", new Piel(Tejas) }, { "Torii", new Piel(MaderaPintada) }, { "PinturaCalle", new Piel(Hormigon) { manchas = 0.8f } },
        { "BolsaBasura", new Piel(Cuero) { brillo = 0.5f, pulido = 0.7f } }, { "FarolTapa", new Piel(Madera) }, { "VentanaLuz", new Piel(Tela) { manchas = 0.3f, relieve = 0f } }, { "Cable", new Piel(Liso) },
        { "AguaPecera", new Piel(Liso) { fuerza = 0.4f, relieve = 0f, brillo = 0.5f, pulido = 0.9f } },
    };

    // Los que ya tenian dibujo: cuantas veces se repite respecto de antes, manchas, relieve, brillo y pulido.
    private static readonly Dictionary<string, float[]> Dibujos = new Dictionary<string, float[]>
    {
        { "Baldosas", new[] { 0.5f, 0.55f, 0.28f, 0.05f, 0.4f } }, { "Asfalto", new[] { 0.5f, 0.7f, 0.4f, 0.04f, 0.4f } }, { "Pared", new[] { 2f, 0.6f, 1.2f, 0f, 0.2f } },
        { "Pasto", new[] { 1f, 0.5f, 1.2f, 0f, 0.2f } }, { "PisoMojado", new[] { 1f, 0.3f, 0.5f, 0.6f, 0.8f } }, { "Fachada", new[] { 1f, 0.35f, 0.5f, 0f, 0.2f } }, { "FachadaFondo", new[] { 1f, 0.35f, 0f, 0f, 0.2f } },
    };

    // ================================================================== 1. materiales, gente y camara

    [MenuItem("Callejones/Estilo foto/Capitulo 1 - 1. Texturas, materiales y gente", false, 320)]
    public static void Feria1()
    {
        if (Application.isPlaying) { Debug.LogWarning("[Foto] Sali de Play primero."); return; }
        if (EditorSceneManager.GetActiveScene().path != FeriaScene) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(FeriaScene); }
        if (!File.Exists(FeriaTex + "/Superficies.jpg")) { Debug.LogError("[Foto] Faltan las texturas de " + FeriaTex + ". Corre Herramientas/foto_feria.py."); return; }

        ImportFeriaTextures();
        var classic = ClassicMaterials(); var done = new Dictionary<string, Material>(); int swapped = 0;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Material[] ms = r.sharedMaterials; bool change = false;
            for (int i = 0; i < ms.Length; i++) { Material n = FeriaMaterial(ms[i], classic, done); if (n != null && n != ms[i]) { ms[i] = n; change = true; } }
            if (change) { r.sharedMaterials = ms; swapped++; EditorUtility.SetDirty(r); }
        }
        // La paleta de la feria (FeriaAtlas) es un solo material para todo: se reparte en cinco segun que es cada cosa.
        foreach (string v in new[] { "FeriaCalle", "FeriaPared", "FeriaCosas", "FeriaAutos" }) FeriaVariant(v, classic, done);
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string m = r.sharedMaterial != null ? r.sharedMaterial.name : ""; if (m != "FeriaAtlas" && m != "FeriaCalle" && m != "FeriaPared" && m != "FeriaCosas" && m != "FeriaAutos") continue;
            Material want = done[VariantOf(r.transform)]; if (r.sharedMaterial != want) { r.sharedMaterial = want; EditorUtility.SetDirty(r); }
        }
        // Los materiales que los scripts tienen guardados (los carteles que cambia FairUnease, por ejemplo).
        int refs = 0;
        foreach (MonoBehaviour b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b == null || b is UnityEngine.UI.Graphic) continue;                       // la interfaz queda como esta
            var so = new SerializedObject(b); SerializedProperty p = so.GetIterator(); bool change = false;
            while (p.Next(true))
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                var m = p.objectReferenceValue as Material; Material n = FeriaMaterial(m, classic, done);
                if (n != null && n != m) { p.objectReferenceValue = n; change = true; refs++; }
            }
            if (change) so.ApplyModifiedPropertiesWithoutUndo();
        }
        FeriaVehiculos();                                                                    // Paso 92
        FeriaZonas();
        int people = FeriaPeople();
        FeriaCamera();
        SaveFeria();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Foto] Feria: " + done.Count + " materiales, " + swapped + " objetos, " + refs + " referencias en scripts, " + people + " personas.");
    }

    private static void SaveFeria()
    {
        foreach (string id in AssetDatabase.FindAssets("", new[] { FeriaMat, MeshDir + "/Armadas" })) AssetDatabase.SaveAssetIfDirty(new GUID(id));
    }

    // ------------------------------------------------------------------ texturas

    private static void ImportFeriaTextures()
    {
        foreach (string id in AssetDatabase.FindAssets("t:Texture", new[] { FeriaTex }))
        {
            string path = AssetDatabase.GUIDToAssetPath(id), name = Path.GetFileNameWithoutExtension(path); if (name.StartsWith("FeriaPaleta") || path.Contains("/Vehiculos/") || path.Contains("/Arboles/")) continue; var imp = AssetImporter.GetAtPath(path) as TextureImporter; if (imp == null) continue;
            bool sheet = name == "Superficies", sign = Regex.IsMatch(name, "^(H5|V5|V2|K|N|P)_"), cut = name == "FeriaPlantas" || name.StartsWith("Palabra_") || name.StartsWith("N_");
            bool clamp = sign || name.StartsWith("Palabra_") || Regex.IsMatch(name, "^(Feria|Objetos|Gato|Parada|Semaforo)"); TextureWrapMode wrap = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; int size = sheet || name == "FeriaInteriores" ? 4096 : 2048;
            if (imp.filterMode == FilterMode.Trilinear && imp.wrapMode == wrap && imp.maxTextureSize == size && imp.anisoLevel == 8 && (!sheet || imp.textureShape == TextureImporterShape.Texture2DArray)) continue;
            imp.textureType = TextureImporterType.Default; imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 8; imp.wrapMode = wrap; imp.mipmapEnabled = true; imp.maxTextureSize = size;
            imp.npotScale = TextureImporterNPOTScale.None; imp.textureCompression = sheet ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;
            imp.alphaIsTransparency = cut; imp.mipMapsPreserveCoverage = cut; imp.alphaTestReferenceValue = 0.45f;
            if (sheet)
            {
                imp.textureShape = TextureImporterShape.Texture2DArray;
                var s = new TextureImporterSettings(); imp.ReadTextureSettings(s); s.flipbookColumns = 4; s.flipbookRows = 4; imp.SetTextureSettings(s);
            }
            imp.SaveAndReimport();
        }
    }

    private static Texture2D FeriaTexture(string name)
    {
        foreach (string ext in new[] { ".jpg", ".png" }) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(FeriaTex + "/" + name + ext); if (t != null) return t; }
        return null;
    }

    // ------------------------------------------------------------------ materiales

    /// <summary>Los de siempre, por nombre: de ahi se copian colores, brillo propio y recortes, tambien la segunda vez.</summary>
    private static Dictionary<string, Material> ClassicMaterials()
    {
        var d = new Dictionary<string, Material>();
        foreach (string id in AssetDatabase.FindAssets("t:Material", new[] { Root + "/Materials", Root + "/Models" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(id);
            if (path.Contains("/Foto") || path.Contains("/Edificio/")) continue;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && m.shader != null && m.shader.name.StartsWith("Callejones/PS1") && !d.ContainsKey(m.name)) d[m.name] = m;
        }
        return d;
    }

    /// <summary>Que es este objeto, por su lugar en la jerarquia.</summary>
    private static string VariantOf(Transform t)
    {
        if (t.name.StartsWith("Tramo") && t.parent != null) return VariantOf(t.parent);      // Paso 92: un pedazo de la calle
        string n = t.name, p = t.parent != null ? t.parent.name : "";
        if (p == "Carroceria") return "FeriaAutos";
        if (n == "Revoque") return "FeriaPared";
        if (n == "Cosas" || n == "Postes" && p == "Cruce" || n == "Caja" || n == "Esquina" || n == "Plaza" || n == "Cordones" || n == "Detalles" || n == "Estacionamiento" || n == "Bases") return "FeriaCalle";
        if (n == "Mercaderia" || n == "Manzana" || n == "Botella" || n == "Papel" || n.StartsWith("Bocado") || n.StartsWith("Pelota") || n.StartsWith("Pez") || n.StartsWith("Aro") || n.StartsWith("Lata") || p.StartsWith("Ofrenda")) return "FeriaCosas";
        return "FeriaAtlas";
    }

    private static void FeriaVariant(string name, Dictionary<string, Material> classic, Dictionary<string, Material> done)
    {
        var copy = new Material(classic["FeriaAtlas"]) { name = name }; classic[name] = copy; FeriaMaterial(copy, classic, done); classic.Remove(name); Object.DestroyImmediate(copy);
    }

    private static Material FeriaMaterial(Material old, Dictionary<string, Material> classic, Dictionary<string, Material> done)
    {
        if (old == null || !classic.TryGetValue(old.name, out Material source)) return null;
        if (done.TryGetValue(old.name, out Material ready)) return ready;
        bool person = AssetDatabase.GetAssetPath(source).Contains("/GenteNueva/"), room = source.shader.name == "Callejones/PS1 Interior";
        string path = FeriaMat + (person ? "/Gente/" : "/") + source.name + ".mat"; EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(source); AssetDatabase.CreateAsset(m, path); }
        m.shader = source.shader; m.CopyPropertiesFromMaterial(source);
        if (!room) m.shader = Shader.Find("Callejones/Foto Lit");
        m.enableInstancing = true;

        foreach (string slot in new[] { "_BaseMap", "_EmissionMap", "_MainTex" })
        {
            if (!m.HasProperty(slot) || m.GetTexture(slot) == null) continue;
            Texture t = m.GetTexture(slot); Texture2D big = person ? PersonBig(t, source) : FeriaTexture(t.name); if (big != null) m.SetTexture(slot, big);
        }
        if (room) { done[old.name] = m; EditorUtility.SetDirty(m); return m; }

        foreach (string k in new[] { "_FOTO_SUPERFICIE", "_FOTO_MOVIL", "_FOTO_MANCHAS", "_CALLEJONES_ATLAS" }) m.DisableKeyword(k);
        float shine = 0f, gloss = 0.3f, relief = 0f;
        if (Pieles.TryGetValue(m.name, out Piel s))
        {
            m.EnableKeyword("_FOTO_SUPERFICIE"); if (s.movil) m.EnableKeyword("_FOTO_MOVIL"); if (source.IsKeywordEnabled("_CALLEJONES_ATLAS")) { m.EnableKeyword("_CALLEJONES_ATLAS"); m.SetTexture("_BaseMap", m.name == "FeriaCalle" ? FeriaPalette("FeriaPaletaCalle", 4, "#2E4F3E") : FeriaPalette()); }
            for (int f = 0; f < 4; f++) { var v = new Vector4(); for (int c = 0; c < 4; c++) v[c] = s.capas[s.capas.Length == 1 ? 0 : f * 4 + c]; m.SetVector("_Capas" + f, v); }
            m.SetTexture("_Superficies", AssetDatabase.LoadAssetAtPath<Texture2DArray>(FeriaTex + "/Superficies.jpg")); m.SetFloat("_FotoEscala", s.escala); m.SetFloat("_FotoFuerza", s.fuerza);
            if (s.manchas > 0f) { m.EnableKeyword("_FOTO_MANCHAS"); m.SetFloat("_FotoManchas", s.manchas); }
            relief = s.relieve; shine = s.brillo; gloss = s.pulido;
            if (m.name == "VentanaLuz") { m.SetColor("_BaseColor", new Color(0.55f, 0.42f, 0.26f)); m.SetColor("_EmissionColor", new Color(0.86f, 0.55f, 0.24f)); }       // cortina con la luz atras, no un rectangulo blanco
            if (m.name == "Detalles") { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }    // brillaba un poco para no quedar negro: ahora hay luz rebotada
        }
        else if (Dibujos.TryGetValue(m.name, out float[] q))
        {
            m.SetTextureScale("_BaseMap", source.GetTextureScale("_BaseMap") * q[0]); m.EnableKeyword("_FOTO_MANCHAS"); m.SetFloat("_FotoManchas", q[1]); m.SetTexture("_Superficies", AssetDatabase.LoadAssetAtPath<Texture2DArray>(FeriaTex + "/Superficies.jpg")); m.SetFloat("_FotoEscala", 1f);
            relief = q[2]; shine = q[3]; gloss = q[4]; m.SetFloat("_FotoDetalle", m.name.StartsWith("Fachada") ? 0.7f : 0f);
        }
        else if (person)
        {
            bool skin = m.name.Contains("_body"), eye = m.name.Contains("ojos"); shine = eye ? 0.5f : skin ? 0.10f : 0.04f; gloss = eye ? 0.8f : skin ? 0.42f : 0.25f;
            m.SetColor("_BaseColor", Warm(source.GetColor("_BaseColor")));
            if (!skin && !eye && !m.name.Contains("shoes")) m.SetFloat("_Cull", 0f);      // la ropa, de los dos lados: sin la piel de abajo, un pliegue dado vuelta era un agujero
        }
        else if (m.name == "Gato") { shine = 0.03f; gloss = 0.2f; }
        else if (m.name == "MaquinaLuz") { Texture2D t = FeriaTexture("MaquinaLuz"); m.SetTexture("_BaseMap", t); m.SetTexture("_EmissionMap", t); m.SetTextureScale("_BaseMap", -Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.one); /* la cara del cubo esta dada vuelta */ m.SetColor("_BaseColor", Color.white); m.SetColor("_EmissionColor", Color.white * 0.9f); }
        else if (m.name == "FeriaPlantas") m.SetColor("_BaseColor", new Color(0.78f, 0.78f, 0.74f));
        else { shine = source.IsKeywordEnabled("_SPECULAR_COLOR") ? 0.4f : 0f; gloss = source.GetFloat("_Smoothness"); }

        m.SetFloat("_FotoRelieve", relief); m.SetFloat("_Smoothness", gloss); m.SetColor("_SpecColor", new Color(shine, shine, shine, 1f));
        if (shine > 0f) m.EnableKeyword("_SPECULAR_COLOR"); else m.DisableKeyword("_SPECULAR_COLOR");
        if (m.IsKeywordEnabled("_ALPHATEST_ON")) m.SetFloat("_Cutoff", 0.42f);
        // Si no dice que brilla, Unity le apaga el brillo la proxima vez que revisa el material.
        m.globalIlluminationFlags = m.IsKeywordEnabled("_EMISSION") ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(m); done[old.name] = m; return m;
    }

    /// <summary>
    /// Los 16 colores de la feria, con las maderas mas claras. Con luz pintada a mano alcanzaba un marron casi negro; con luz de
    /// verdad, un mostrador de ese color no devuelve nada y de noche parecia un agujero.
    /// </summary>
    private static Texture2D FeriaPalette(string name = "FeriaPaleta", int change = -1, string to = null)        // Paso 92: la de la calle tiene el verde de los postes, no el de los puestos
    {
        string path = FeriaTex + "/" + name + ".png";
        if (!File.Exists(path))
        {
            string[] hex = { "#B8301E", "#E4DCC8", "#35639A", "#DDA93A", "#4C8042", "#D86A28", "#D88AA0", "#A8764A", "#7C5436", "#6A6A68", "#3A6ABA", "#1C1817", "#D8C8A0", "#68447C", "#8AB040", "#9A948A" };
            if (change >= 0) hex[change] = to; var t = new Texture2D(16, 16, TextureFormat.RGB24, false);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { ColorUtility.TryParseHtmlString(hex[(3 - y / 4) * 4 + x / 4], out Color c); t.SetPixel(x, y, c); }
            File.WriteAllBytes(path, t.EncodeToPNG()); AssetDatabase.ImportAsset(path);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp.mipmapEnabled || imp.filterMode != FilterMode.Point) { imp.mipmapEnabled = false; imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.npotScale = TextureImporterNPOTScale.None; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>La gente tenia un tinte azulado para el look PS1. Se lo saca sin perder los tonos de ropa.</summary>
    private static Color Warm(Color c) => Mathf.Abs(c.r - 0.902f) < 0.01f && Mathf.Abs(c.b - 0.969f) < 0.01f ? Color.white : c;

    private static Texture2D PersonBig(Texture t, Material source)
    {
        string file = AssetDatabase.GetAssetPath(t); if (!File.Exists(file)) return null;
        bool alpha = source.IsKeywordEnabled("_ALPHATEST_ON"), skin = source.name.Contains("_body");
        return PeopleTexture(file, alpha, skin || source.name.Contains("suit") ? 1024 : 512);
    }

    // ------------------------------------------------------------------ gente

    private static int FeriaPeople()
    {
        int n = 0;
        foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string who = null;
            foreach (SkinnedMeshRenderer r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("_body")) who = r.sharedMaterial.name.Split('_')[0];
            if (who == null) continue;
            foreach (SkinnedMeshRenderer r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool face = Regex.IsMatch(r.sharedMaterial != null ? r.sharedMaterial.name : "", "eyebrow|eyelashes|ojos");
                if (face) r.shadowCastingMode = ShadowCastingMode.Off;                // las pestanas no hacen sombra
                r.lightProbeUsage = LightProbeUsage.BlendProbes; r.quality = SkinQuality.Bone4; EditorUtility.SetDirty(r);
            }
            FitBody(a.gameObject, who); var sits = a.GetComponentInParent<PersonRig>(true); FitBounds(a.gameObject, who, (sits != null && sits.IsSeated) || a.GetComponentInParent<FairDancer>(true) != null); n++;
            FairWalker w = a.GetComponentInParent<FairWalker>(true); if (w != null && a.GetComponent<FootPlant>() == null) a.gameObject.AddComponent<FootPlant>();
            var rig = a.GetComponentInParent<PersonRig>(true); if (rig != null) Shadow(rig.transform, rig.DefaultBase == "Sentado" || rig.DefaultBase == "Guitarra" ? 0f : 0.95f);
            if (rig != null) { var so = new SerializedObject(rig); so.FindProperty("walkClipSpeed").floatValue = 1.5f; so.ApplyModifiedPropertiesWithoutUndo(); }
        }
        foreach (CatRig c in Object.FindObjectsByType<CatRig>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Shadow(c.transform, 0.42f);
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Suave")) { RenderSettings.skybox.SetFloat("_Suave", 1f); RenderSettings.skybox.SetFloat("_HazeBottom", 6f); RenderSettings.skybox.SetFloat("_HazeTop", 19f); /* Paso 92: la ciudad dibujada en el cielo se pierde en la bruma, igual que los edificios de verdad */ EditorUtility.SetDirty(RenderSettings.skybox); AssetDatabase.SaveAssetIfDirty(RenderSettings.skybox); }      // nubes suaves (el material lo usa solo esta escena)
        FeriaHands(); FeriaSeats(); FeriaDrummer(); FeriaGuitar(); FeriaPool();
        foreach (FairDancer d in Object.FindObjectsByType<FairDancer>(FindObjectsInactive.Include, FindObjectsSortMode.None))      // la mascara flotaba a 5 cm de la cara
            foreach (Transform m in d.GetComponentsInChildren<Transform>(true)) if (m.name == "Mascara") { Vector3 l = m.localPosition; l.z = 0.109f; m.localPosition = l; EditorUtility.SetDirty(m); }
        // Los farolitos que se venden colgaban a la altura de la cabeza del vendedor.
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (r.name.StartsWith("Farolitos") && r.transform.parent != null && r.transform.parent.name.EndsWith("_Farolitos")) { Vector3 l = r.transform.localPosition; l.y = 0.27f; r.transform.localPosition = l; EditorUtility.SetDirty(r.transform); }
        // La adivina estaba sentada adentro de la mesa de atras de su puesto: ahora esta sentada arriba.
        GameObject teller = GameObject.Find("Adivina"); if (teller != null && teller.transform.position.y < 0.1f) { teller.transform.position += Vector3.up * 0.34f; EditorUtility.SetDirty(teller.transform); }
        // Las dos que escuchan al musico estaban paradas adentro de la pared de atras del puesto.
        foreach (FairPerson f in Object.FindObjectsByType<FairPerson>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (f.name.StartsWith("Escucha") && f.transform.position.z > -3.3f) { Vector3 p = f.transform.position; p.z = -3.5f; p.x = p.x < -4f ? -4.95f : -3.0f; f.transform.position = p; EditorUtility.SetDirty(f.transform); }
        Transform crowd = GameObject.Find("Feria").transform.Find("Gente"); if (crowd != null && crowd.GetComponent<CrowdDetail>() == null) crowd.gameObject.AddComponent<CrowdDetail>();
        return n;
    }

    /// <summary>La sombra de contacto: un circulo borroso abajo de los pies. De noche no hay sol y sin esto parecen flotar.</summary>
    private static void Shadow(Transform who, float size)
    {
        Transform old = who.Find("SombraContacto"); if (old != null) Object.DestroyImmediate(old.gameObject); if (size <= 0f) return;
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "SombraContacto"; q.transform.SetParent(who, false);
        q.transform.localPosition = Vector3.up * 0.014f; q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); q.transform.localScale = new Vector3(size, size * 0.85f, 1f);
        var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = BlobMat(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off;
    }

    /// <summary>Busca el mostrador de cada vendedor: rayos hacia abajo sobre lo que tiene adelante, un poco a cada lado.</summary>
    private static void FeriaHands()
    {
        int found = 0; var near = new List<MeshRenderer>();
        foreach (FairPerson f in Object.FindObjectsByType<FairPerson>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var rig = f.GetComponent<PersonRig>(); var anim = f.GetComponentInChildren<Animator>(true); if (rig == null || anim == null || rig.DefaultBase != "Mostrador") continue;
            Transform t = f.transform; near.Clear();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (!r.transform.IsChildOf(t) && r.bounds.SqrDistance(t.position + t.forward * 0.5f + Vector3.up) < 0.2f) near.Add(r);
            for (float d = 0.30f; d < 0.72f; d += 0.03f)
            {
                float l = TopUnder(near, t.position + t.forward * (d + 0.07f) - t.right * 0.21f, 0.7f, 1.2f), q = TopUnder(near, t.position + t.forward * (d + 0.07f) + t.right * 0.21f, 0.7f, 1.2f);
                if (l < 0f || q < 0f || Mathf.Abs(l - q) > 0.05f) continue;
                CounterHands h = anim.GetComponent<CounterHands>() ?? anim.gameObject.AddComponent<CounterHands>(); Vector3 a = t.position + t.forward * (d + 0.05f) - t.right * 0.22f, b = t.position + t.forward * (d + 0.05f) + t.right * 0.22f; a.y = l + 0.055f; b.y = q + 0.055f;
                h.Setup(a, b); EditorUtility.SetDirty(h); found++; break;
            }
        }
        Debug.Log("[Foto] Vendedores con las manos en el mostrador: " + found);
    }

    // ------------------------------------------------------------------ el tambor y la guitarra

    /// <summary>Un material de 16 colores como FeriaPaleta, pero con la foto pegada al objeto (para lo que se mueve con la mano).</summary>
    private static Material PropMat()
    {
        string path = FeriaMat + "/FeriaInstrumentos.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Callejones/Foto Lit")); AssetDatabase.CreateAsset(m, path); }
        int[] c = { Madera, Madera, Cuero, Madera, Cuero, Cuero, Cuero, Madera, Madera, Chapa, Plastico, Liso, Madera, Cuero, Cuero, Chapa };
        for (int f = 0; f < 4; f++) m.SetVector("_Capas" + f, new Vector4(c[f * 4], c[f * 4 + 1], c[f * 4 + 2], c[f * 4 + 3]));
        m.EnableKeyword("_FOTO_SUPERFICIE"); m.EnableKeyword("_FOTO_MOVIL"); m.EnableKeyword("_SPECULAR_COLOR"); m.SetTexture("_BaseMap", FeriaPalette()); m.SetTexture("_Superficies", AssetDatabase.LoadAssetAtPath<Texture2DArray>(FeriaTex + "/Superficies.jpg"));
        m.SetFloat("_FotoEscala", 2.2f); m.SetFloat("_FotoFuerza", 0.8f); m.SetFloat("_FotoRelieve", 0.1f); m.SetColor("_SpecColor", new Color(0.3f, 0.3f, 0.3f)); m.SetFloat("_Smoothness", 0.6f); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }

    /// <summary>Junta caras con el color de un cuadrito de la paleta. Para objetos chicos hechos a mano.</summary>
    private class Prop
    {
        private readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); private readonly List<Vector2> u = new List<Vector2>(); private readonly List<int> t = new List<int>();
        private static Vector2 Cell(int c) => new Vector2((c % 4 + 0.5f) / 4f, 1f - (c / 4 + 0.5f) / 4f);
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color) { int i = v.Count; Vector3 k = Vector3.Cross((b - a) * 1000f, (c - a) * 1000f).normalized; /* por mil: en caras de un milimetro .normalized da cero, y una normal en cero es un punto blanco enceguecedor */ foreach (Vector3 p in new[] { a, b, c, d }) { v.Add(p); n.Add(k); u.Add(Cell(color)); } t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
        /// <summary>Una cara que mira para el lado contrario a 'center'.</summary>
        public void Out(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 center, int color) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c + d) * 0.25f - center) < 0f) Quad(d, c, b, a, color); else Quad(a, b, c, d, color); }
        /// <summary>Una hoja finita que se ve de los dos lados (aletas).</summary>
        public void Both(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color) { Quad(a, b, c, d, color); Quad(d, c, b, a, color); }
        public void Box(Vector3 c, Vector3 s, int color)
        {
            Vector3 x = Vector3.right * s.x * 0.5f, y = Vector3.up * s.y * 0.5f, z = Vector3.forward * s.z * 0.5f;
            foreach (var f in new[] { new[] { x, y, z }, new[] { -x, z, y }, new[] { y, z, x }, new[] { -y, x, z }, new[] { z, x, y }, new[] { -z, y, x } }) Quad(c + f[0] - f[1] - f[2], c + f[0] + f[1] - f[2], c + f[0] + f[1] + f[2], c + f[0] - f[1] + f[2], color);
        }
        /// <summary>Un contorno (visto desde +Z, en contra del reloj) con espesor: tapa de adelante, de atras y costado.</summary>
        public void Slab(List<Vector2> o, float z0, float z1, int front, int side)
        {
            Vector2 m = Vector2.zero; foreach (Vector2 p in o) m += p; m /= o.Count;
            for (int i = 0; i < o.Count; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % o.Count]; Tri(new Vector3(m.x, m.y, z1), new Vector3(b.x, b.y, z1), new Vector3(a.x, a.y, z1), Vector3.forward, front); Tri(new Vector3(m.x, m.y, z0), new Vector3(a.x, a.y, z0), new Vector3(b.x, b.y, z0), Vector3.back, side);
                if (z1 - z0 > 0.01f) Quad(new Vector3(a.x, a.y, z0), new Vector3(a.x, a.y, z1), new Vector3(b.x, b.y, z1), new Vector3(b.x, b.y, z0), side);
            }
        }
        private void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 k, int color) { int i = v.Count; if (Vector3.Dot(Vector3.Cross(b - a, c - a), k) < 0f) { Vector3 s = b; b = c; c = s; } foreach (Vector3 p in new[] { a, b, c }) { v.Add(p); n.Add(k); u.Add(Cell(color)); } t.AddRange(new[] { i, i + 1, i + 2 }); }
        public Mesh Save(string name)
        {
            EnsureFolder(FeriaMesh); string path = FeriaMesh + "/" + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool isNew = m == null; if (isNew) m = new Mesh(); m.Clear(); m.name = name;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents(); if (isNew) AssetDatabase.CreateAsset(m, path); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); return m;
        }
    }

    /// <summary>El del tambor: medio metro para atras (estaba pegado al parche), con dos palillos.</summary>
    private static void FeriaDrummer()
    {
        GameObject g = GameObject.Find("Feria/Gente/Tambor"); if (g == null) return; Transform t = g.transform; var anim = g.GetComponentInChildren<Animator>(true); if (anim == null) return;
        if (t.position.x > 29.9f) t.position += Vector3.left * 0.48f;
        var p = new Prop(); p.Box(new Vector3(0f, 0f, 0.2f), new Vector3(0.026f, 0.026f, 0.4f), 12); p.Box(new Vector3(0f, 0f, 0.395f), new Vector3(0.034f, 0.034f, 0.03f), 12); Mesh m = p.Save("Bachi"); var s = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            string name = i == 0 ? "BachiIzq" : "BachiDer"; Transform old = t.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject);
            var q = new GameObject(name); q.transform.SetParent(t, false); q.AddComponent<MeshFilter>().sharedMesh = m; q.AddComponent<MeshRenderer>().sharedMaterial = PropMat(); s[i] = q.transform;
        }
        DrumHands d = anim.GetComponent<DrumHands>() ?? anim.gameObject.AddComponent<DrumHands>(); d.Setup(new Vector3(30.43f, 1.27f, 1.5f), s[0], s[1]); EditorUtility.SetDirty(d);
    }

    /// <summary>La guitarra del musico del banco era una caja con un cuadradito. Ahora tiene forma de guitarra.</summary>
    private static void FeriaGuitar()
    {
        GameObject g = GameObject.Find("Feria/Gente/Musico/Guitarra"); if (g == null) return;
        var half = new[] { new Vector2(-0.215f, 0.06f), new Vector2(-0.19f, 0.125f), new Vector2(-0.14f, 0.168f), new Vector2(-0.085f, 0.178f), new Vector2(-0.03f, 0.158f), new Vector2(0.03f, 0.125f), new Vector2(0.075f, 0.118f), new Vector2(0.125f, 0.130f), new Vector2(0.17f, 0.124f), new Vector2(0.205f, 0.085f), new Vector2(0.222f, 0.03f) };
        var o = new List<Vector2>(); for (int i = half.Length - 1; i >= 0; i--) o.Add(half[i]); foreach (Vector2 h in half) o.Add(new Vector2(h.x, -h.y));
        List<Vector2> Disc(float cx, float r) { var l = new List<Vector2>(); for (int i = 0; i < 12; i++) l.Add(new Vector2(cx + Mathf.Cos(i * Mathf.PI / 6f) * r, Mathf.Sin(i * Mathf.PI / 6f) * r)); return l; }
        var p = new Prop(); p.Slab(o, -0.048f, 0.048f, 3, 8); p.Slab(Disc(0.065f, 0.056f), 0.0485f, 0.0495f, 7, 7); p.Slab(Disc(0.065f, 0.045f), 0.0496f, 0.0500f, 11, 11);
        p.Box(new Vector3(-0.095f, 0f, 0.053f), new Vector3(0.03f, 0.15f, 0.012f), 8); p.Box(new Vector3(0.385f, 0f, 0.034f), new Vector3(0.37f, 0.046f, 0.034f), 7); p.Box(new Vector3(0.345f, 0f, 0.056f), new Vector3(0.45f, 0.050f, 0.010f), 11);
        for (int i = 0; i < 11; i++) p.Box(new Vector3(0.565f - 0.45f * (1f - Mathf.Pow(0.944f, i + 1)) * 1.05f, 0f, 0.0618f), new Vector3(0.003f, 0.048f, 0.002f), 9);               // trastes: cada vez mas juntos
        p.Box(new Vector3(0.635f, 0f, 0.036f), new Vector3(0.14f, 0.066f, 0.022f), 8); for (int i = 0; i < 6; i++) p.Box(new Vector3(0.595f + (i % 3) * 0.038f, i < 3 ? 0.043f : -0.043f, 0.036f), new Vector3(0.012f, 0.026f, 0.014f), 15);
        for (int i = 0; i < 6; i++) p.Box(new Vector3(0.24f, (i - 2.5f) * 0.0072f, 0.0655f), new Vector3(0.68f, 0.0014f, 0.0014f), 15);
        g.GetComponent<MeshFilter>().sharedMesh = p.Save("Guitarra"); g.GetComponent<MeshRenderer>().sharedMaterial = PropMat();
        g.transform.localPosition = new Vector3(0.05f, 0.76f, 0.25f); g.transform.localRotation = Quaternion.Euler(0f, 0f, -9f); g.transform.localScale = new Vector3(-1f, 1f, 1f); EditorUtility.SetDirty(g);
        var anim = g.transform.parent.GetComponentInChildren<Animator>(true); CounterHands c = anim.GetComponent<CounterHands>() ?? anim.gameObject.AddComponent<CounterHands>();      // la muneca: atras y abajo del mastil; adelante y arriba de la boca
        c.Setup(g.transform.TransformPoint(new Vector3(0.43f, -0.105f, 0.075f)), g.transform.TransformPoint(new Vector3(-0.055f, 0.115f, 0.10f)), "Guitarra", 0.035f, g.transform); EditorUtility.SetDirty(c);
    }

    /// <summary>La pileta de los peces: agua con luz que se mueve, y peces con forma de pez (eran un ladrillito naranja).</summary>
    private static void FeriaPool()
    {
        var game = Object.FindFirstObjectByType<FishScoop>(FindObjectsInactive.Include); if (game == null) return;
        Transform water = game.transform.Find("Agua"); Texture2D tex = FeriaTexture("AguaPecera");
        if (water != null && tex != null)
        {
            var r = water.GetComponent<MeshRenderer>(); Material m = r.sharedMaterial;
            m.DisableKeyword("_FOTO_SUPERFICIE"); m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * 1.6f); m.SetColor("_BaseColor", Color.white); m.SetTexture("_EmissionMap", tex); m.SetColor("_EmissionColor", new Color(0.16f, 0.16f, 0.16f)); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m);
            if (water.GetComponent<WaterDrift>() == null) water.gameObject.AddComponent<WaterDrift>();
        }
        Mesh orange = Fish("PezNaranja", 5, 5), spotted = Fish("PezBlanco", 1, 0); int n = 0;
        foreach (Transform t in game.transform)
        {
            if (!Regex.IsMatch(t.name, "^Pez\\d+$")) continue;
            t.GetComponent<MeshFilter>().sharedMesh = n % 4 == 3 ? spotted : orange; t.GetComponent<MeshRenderer>().sharedMaterial = PropMat(); t.localScale = Vector3.one * (0.9f + 0.12f * (n % 3)); EditorUtility.SetDirty(t.gameObject); n++;
        }
    }

    /// <summary>Un pez dorado visto de arriba: seis anillos de seis lados, la cola abierta en dos y dos aletas. Mira hacia +Z.</summary>
    private static Mesh Fish(string name, int body, int spots)
    {
        float[] z = { 0.052f, 0.040f, 0.022f, 0.000f, -0.018f, -0.030f }, w = { 0.003f, 0.0125f, 0.0175f, 0.0160f, 0.0090f, 0.0035f }, h = { 0.003f, 0.0080f, 0.0115f, 0.0110f, 0.0070f, 0.0045f }; var p = new Prop();
        Vector3 At(int ring, int k) { float a = (k + 0.5f) * Mathf.PI / 3f; return new Vector3(Mathf.Cos(a) * w[ring], 0.006f + Mathf.Sin(a) * h[ring], z[ring]); }
        for (int i = 0; i < 5; i++) for (int k = 0; k < 6; k++) p.Out(At(i, k), At(i, k + 1), At(i + 1, k + 1), At(i + 1, k), new Vector3(0f, 0.006f, (z[i] + z[i + 1]) * 0.5f), (i * 7 + k * 5) % 11 < 4 ? spots : body);
        for (int s = -1; s <= 1; s += 2)
        {
            var root = new Vector3(0f, 0.007f, -0.028f); p.Both(root, new Vector3(s * 0.007f, 0.008f, -0.045f), new Vector3(s * 0.021f, 0.006f, -0.064f), new Vector3(s * 0.016f, 0.007f, -0.041f), body);      // la cola
            p.Both(new Vector3(s * 0.014f, 0.005f, 0.026f), new Vector3(s * 0.029f, 0.004f, 0.012f), new Vector3(s * 0.024f, 0.004f, 0.006f), new Vector3(s * 0.014f, 0.005f, 0.012f), body);                        // la aleta
            p.Box(new Vector3(s * 0.0085f, 0.0125f, 0.040f), new Vector3(0.0035f, 0.0035f, 0.0035f), 11);                                                                                                            // el ojo
        }
        p.Both(new Vector3(0f, 0.016f, 0.020f), new Vector3(0f, 0.023f, 0.006f), new Vector3(0f, 0.020f, -0.010f), new Vector3(0f, 0.014f, -0.012f), body);
        return p.Save(name);
    }

    /// <summary>A que altura esta el asiento de cada uno que esta sentado (SeatFit lo acomoda al empezar).</summary>
    private static void FeriaSeats()
    {
        int found = 0; var near = new List<MeshRenderer>();
        foreach (PersonRig rig in Object.FindObjectsByType<PersonRig>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!rig.IsSeated || rig.name == "Adivina") continue; Transform t = rig.transform; near.Clear();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (!r.transform.IsChildOf(t) && r.bounds.SqrDistance(t.position + Vector3.up * 0.45f) < 0.05f) near.Add(r);
            float top = -1f; foreach (float d in new[] { 0f, -0.06f, 0.06f }) top = Mathf.Max(top, TopUnder(near, t.position + t.forward * d, 0.28f, 0.62f)); if (top < 0f) continue;
            SeatFit s = rig.GetComponent<SeatFit>() ?? rig.gameObject.AddComponent<SeatFit>(); s.Setup(top); EditorUtility.SetDirty(s); found++;
        }
        Debug.Log("[Foto] Sentados con asiento medido: " + found);
    }

    /// <summary>La altura de la cara que mira para arriba debajo de 'p' (entre 'low' y 'high'), o -1.</summary>
    private static float TopUnder(List<MeshRenderer> near, Vector3 p, float low, float high)
    {
        float best = -1f;
        foreach (MeshRenderer r in near)
        {
            Mesh m = r.GetComponent<MeshFilter>().sharedMesh; if (m == null || !m.isReadable || p.x < r.bounds.min.x || p.x > r.bounds.max.x || p.z < r.bounds.min.z || p.z > r.bounds.max.z) continue;
            Vector3[] v = m.vertices; int[] t = m.triangles; Matrix4x4 w = r.transform.localToWorldMatrix;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = w.MultiplyPoint3x4(v[t[i]]), b = w.MultiplyPoint3x4(v[t[i + 1]]), c = w.MultiplyPoint3x4(v[t[i + 2]]); float y = Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - 0f; if (y < low || y > high || y < best) continue;
                if (Vector3.Cross(b - a, c - a).normalized.y < 0.9f) continue;
                float d1 = (b.x - a.x) * (p.z - a.z) - (b.z - a.z) * (p.x - a.x), d2 = (c.x - b.x) * (p.z - b.z) - (c.z - b.z) * (p.x - b.x), d3 = (a.x - c.x) * (p.z - c.z) - (a.z - c.z) * (p.x - c.x);
                if ((d1 >= 0f && d2 >= 0f && d3 >= 0f) || (d1 <= 0f && d2 <= 0f && d3 <= 0f)) best = y;
            }
        }
        return best;
    }

    // ------------------------------------------------------------------ camara

    private static void FeriaCamera()
    {
        Camera cam = Camera.main; if (cam == null) return;
        var retro = cam.GetComponent<RetroSettings>(); if (retro != null) { retro.enabled = false; EditorUtility.SetDirty(retro); }
        UniversalAdditionalCameraData d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.Medium; EditorUtility.SetDirty(d);

        string path = FeriaMat + "/FeriaPost.asset"; AssetDatabase.DeleteAsset(path); var profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path);
        T Add<T>() where T : VolumeComponent { T c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
        Add<Tonemapping>().mode.value = TonemappingMode.Neutral;
        var bloom = Add<Bloom>(); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.35f; bloom.scatter.value = 0.64f;
        var c1 = Add<ColorAdjustments>(); c1.postExposure.value = 0.25f; c1.contrast.value = 12f; c1.saturation.value = -6f;
        var vg = Add<Vignette>(); vg.intensity.value = 0.22f; vg.smoothness.value = 0.5f;
        var gr = Add<FilmGrain>(); gr.type.value = FilmGrainLookup.Thin1; gr.intensity.value = 0.16f; gr.response.value = 0.7f;
        EditorUtility.SetDirty(profile);
        var sun = GameObject.Find("Sol").GetComponent<Light>(); sun.intensity = 2.1f; sun.color = new Color(1f, 0.70f, 0.42f); sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.92f; EditorUtility.SetDirty(sun);     // FairClock lo lee al empezar
        var clock = new SerializedObject(Object.FindFirstObjectByType<FairClock>()); clock.FindProperty("ambientEquatorNight").colorValue = new Color(0.235f, 0.20f, 0.285f); clock.ApplyModifiedPropertiesWithoutUndo();      // menos violeta: la luz de noche ahora la ponen los faroles
        foreach (Volume v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.isGlobal) { v.sharedProfile = profile; EditorUtility.SetDirty(v); }
    }
}
