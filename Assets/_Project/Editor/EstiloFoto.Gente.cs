using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Prueba de estilo "foto": la gente. Son LOS MISMOS modelos de la feria y el edificio. No hay un solo
/// poligono nuevo. Lo que cambia es la textura: en el juego se importan a 128 px y sin suavizar (el look PS1),
/// y aca se copian a 1024 y suavizadas, con un material normal en vez del de PS1.
///
/// Las copias van a Textures/Foto/Gente y los materiales a Materials/Foto/Gente: los de siempre no se tocan.
/// </summary>
public static partial class EstiloFoto
{
    private const string Root = "Assets/_Project";
    private const string People = Root + "/Models/GenteNueva";
    private const string TexDir = Root + "/Textures/Foto", MatDir = Root + "/Materials/Foto", MeshDir = Root + "/Meshes/Foto";
    public const int PeopleLayer = 1;                         // "TransparentFX": no la usa nadie y evita crear una capa nueva

    private static readonly Dictionary<string, Color> NoTint = new Dictionary<string, Color>();

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }

    /// <summary>
    /// Guarda SOLO lo de esta prueba. AssetDatabase.SaveAssets() guarda todo lo que Unity tenga pendiente, y asi la
    /// primera vez se colaron 203 materiales del edificio con el brillo apagado.
    /// </summary>
    private static void SaveOwn()
    {
        foreach (string id in AssetDatabase.FindAssets("", new[] { MatDir, MeshDir + "/Armadas" }))
            AssetDatabase.SaveAssetIfDirty(new GUID(id));
    }

    // ------------------------------------------------------------------ texturas y materiales

    /// <summary>Copia una textura de la persona achicada a 'size'. Devuelve la copia ya importada.</summary>
    private static Texture2D PeopleTexture(string source, bool alpha, int size)
    {
        string dest = TexDir + "/Gente/" + Path.GetFileNameWithoutExtension(source) + (alpha ? ".png" : ".jpg");
        if (!File.Exists(dest))
        {
            EnsureFolder(TexDir + "/Gente");
            var big = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            big.LoadImage(File.ReadAllBytes(source));
            big.filterMode = FilterMode.Trilinear;
            int w = Mathf.Min(size, big.width), h = Mathf.Max(4, Mathf.RoundToInt((float)w * big.height / big.width / 4f) * 4);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(big, rt);
            RenderTexture before = RenderTexture.active; RenderTexture.active = rt;
            var small = new Texture2D(w, h, TextureFormat.RGBA32, false);
            small.ReadPixels(new Rect(0, 0, w, h), 0, 0); small.Apply();
            RenderTexture.active = before; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(dest, alpha ? small.EncodeToPNG() : small.EncodeToJPG(92));
            Object.DestroyImmediate(big); Object.DestroyImmediate(small);
            AssetDatabase.ImportAsset(dest);
        }
        return PhotoTexture(dest, false);
    }

    /// <summary>Importa como foto: suavizada, con mipmaps y comprimida (lo contrario del look PS1).</summary>
    private static Texture2D PhotoTexture(string path, bool clamp)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("[Foto] Falta " + path); return null; }
        TextureWrapMode wrap = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (imp.filterMode != FilterMode.Trilinear || imp.anisoLevel != 6 || imp.wrapMode != wrap || !imp.mipmapEnabled)
        {
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 6; imp.wrapMode = wrap; imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.maxTextureSize = 2048;
            imp.alphaIsTransparency = false; imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Material simple (Blinn-Phong, el de aquella epoca). Se guarda en Materials/Foto.</summary>
    private static Material PhotoMat(string name, Texture2D tex, Color tint, float shine = 0.06f, float gloss = 0.35f, bool cutout = false)
    {
        string path = MatDir + "/" + name + ".mat";
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader s = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
        m.shader = s;
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", tint);
        m.SetColor("_SpecColor", new Color(shine, shine, shine, 1f)); m.SetFloat("_Smoothness", gloss);
        m.EnableKeyword("_SPECULAR_COLOR");
        if (cutout)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.38f); m.SetFloat("_Cull", 0f); m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450; m.SetOverrideTag("RenderType", "TransparentCutout");
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ una persona

    /// <summary>
    /// Pone a una persona en la escena con sus materiales de foto. 'tints': color por prenda (una parte del
    /// nombre del material, por ejemplo "polo"), para que dos con el mismo modelo no sean iguales.
    /// </summary>
    private static GameObject Person(Transform parent, string who, string label, Vector3 pos, float yaw, Dictionary<string, Color> tints)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(People + "/" + who + ".fbx");
        if (prefab == null) { Debug.LogWarning("[Foto] Falta la persona " + who); return null; }
        var go = (GameObject)Object.Instantiate(prefab, parent);
        go.name = label;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

        // que textura va en cada material: lo dice el .json que exporta Blender
        string json = File.ReadAllText(People + "/" + who + ".json");
        var maps = new Dictionary<string, KeyValuePair<string, bool>>();
        foreach (Match x in Regex.Matches(json, "\"([^\"]+)\":\\s*\\{\\s*\"tex\":\\s*\"([^\"]+)\",\\s*\"alpha\":\\s*(true|false)"))
            maps[x.Groups[1].Value.Replace('.', '_')] = new KeyValuePair<string, bool>(x.Groups[2].Value, x.Groups[3].Value == "true");

        foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                string slot = ms[i] != null ? Regex.Replace(ms[i].name, "_tono\\d+$", "") : "";
                if (!maps.TryGetValue(slot, out KeyValuePair<string, bool> map)) continue;
                string file = People + "/" + who + ".fbm/" + map.Key;
                if (!File.Exists(file)) continue;
                bool skin = slot.Contains("body"), eye = slot.Contains("ojos");
                Texture2D tex = PeopleTexture(file, map.Value, skin || map.Key.Contains("suit") ? 1024 : 512);
                Color tint = Color.white; string suffix = "";
                foreach (var t in tints) if (slot.Contains(t.Key)) { tint = t.Value; suffix = "_" + label; }
                ms[i] = PhotoMat("Gente/" + slot + suffix, tex, tint, eye ? 0.5f : skin ? 0.10f : 0.04f, eye ? 0.8f : skin ? 0.42f : 0.25f, map.Value);
            }
            r.sharedMaterials = ms;
            r.gameObject.layer = PeopleLayer;
            r.updateWhenOffscreen = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            r.quality = SkinQuality.Bone4;
        }
        FitBody(go, who); FitBounds(go, who, false);
        var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        anim.runtimeAnimatorController = PeopleController();
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        var body = go.AddComponent<CapsuleCollider>();
        body.radius = 0.24f; body.height = 1.7f; body.center = Vector3.up * 0.85f;

        // la sombra de contacto: un circulo borroso abajo de los pies. Lo que los pega al piso.
        var blob = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(blob.GetComponent<Collider>());
        blob.name = "SombraContacto"; blob.layer = PeopleLayer;
        blob.transform.SetParent(go.transform, false);
        blob.transform.localPosition = Vector3.up * 0.012f; blob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); blob.transform.localScale = new Vector3(0.95f, 0.8f, 1f);
        blob.GetComponent<Renderer>().sharedMaterial = BlobMat();
        blob.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    /// <summary>
    /// Al doblar el codo, la piel se asomaba por la manga: cuerpo y ropa se deforman apenas distinto. El arreglo de
    /// siempre: donde hay ropa arriba, el cuerpo se hunde 1,6 cm. No se ve, porque esta tapado.
    /// Paso 91: y lo que queda bien adentro de la ropa se borra. Sentado, el muslo se estira mas que 1,6 cm y volvia a asomar.
    /// </summary>
    private static void FitBody(GameObject go, string who)
    {
        SkinnedMeshRenderer body = null; var cloth = new List<Vector3>(); var hair = new List<Vector3>();
        foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string m = r.sharedMaterial != null ? r.sharedMaterial.name : ""; if (m.Contains("_body")) { body = r; continue; }
            if (Regex.IsMatch(m, "eyebrow|eyelashes|ojos|fedora")) continue; var to = Regex.IsMatch(m, "short0|long0|ponytail|bob0") ? hair : cloth;
            var cv = new List<Vector3>(); r.sharedMesh.GetVertices(cv); foreach (int i in r.sharedMesh.triangles) to.Add(cv[i]);
        }
        if (body == null) return;
        string path = MeshDir + "/Armadas/Cuerpo_" + who + ".asset"; EnsureFolder(MeshDir + "/Armadas"); Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path), done = old;
        Mesh original = OriginalBody(who) ?? body.sharedMesh;
        if (old != null && old.name != "Cuerpo_" + who) { old.name = "Cuerpo_" + who; EditorUtility.SetDirty(old); AssetDatabase.SaveAssetIfDirty(old); }
        if (old == null || (original != old && (old.uv8.Length == 0 || old.uv8[0].x < BodyVersion)))
        {
            done = Object.Instantiate(original); done.name = "Cuerpo_" + who; var inside = new bool[done.vertexCount]; var v = new List<Vector3>(); var n = new List<Vector3>(); done.GetVertices(v); done.GetNormals(n);
            Vector3 size = done.bounds.size; float unit = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) / 1.75f; int hidden = 0;
            for (int i = 0; i < v.Count; i++)
            {
                bool covered = false;                                                // un rayo desde la piel para afuera: toca ropa?
                for (int t = 0; t < cloth.Count && !covered; t += 3) covered = Hit(v[i] - n[i] * 0.025f * unit, n[i], cloth[t], cloth[t + 1], cloth[t + 2], 0.13f * unit, false);
                if (covered) { v[i] -= n[i] * 0.016f * unit; hidden++; inside[i] = true; continue; }
                for (int t = 0; t < hair.Count && !covered; t += 3) covered = Hit(v[i] - n[i] * 0.012f * unit, n[i], hair[t], hair[t + 1], hair[t + 2], 0.032f * unit, true);
                if (covered) { v[i] -= n[i] * 0.009f * unit; hidden++; }                    // y el craneo bajo el pelo, 9 mm
            }
            done.SetVertices(v); int cut = CutHidden(done, v, inside, Limbs(done, body.bones, inside)); var mark = new Vector2[done.vertexCount]; mark[0].x = BodyVersion; done.uv8 = mark;      // la marca de con que version se arreglo
            if (old != null) { EditorUtility.CopySerialized(done, old); EditorUtility.SetDirty(old); AssetDatabase.SaveAssetIfDirty(old); Resources.UnloadAsset(old); done = AssetDatabase.LoadAssetAtPath<Mesh>(path); /* se vuelve a leer del disco: si no, la placa de video sigue dibujando la vieja */ } else AssetDatabase.CreateAsset(done, path);
            Debug.Log("[Foto] " + who + ": " + hidden + " de " + v.Count + " puntos del cuerpo hundidos bajo la ropa, " + cut + " caras borradas.");
        }
        body.sharedMesh = done;
    }

    /// <summary>
    /// La caja con la que Unity decide si algo se ve viene medida de pie y quieto. Alguien sentado tiene la cabeza 40 cm mas
    /// abajo: de cerca, la caja del pelo y de los ojos quedaba fuera de la pantalla y el personaje aparecia pelado y con los
    /// ojos en blanco. Lo de la cabeza sigue al hueso de la cabeza. La ropa y el cuerpo de los sentados, a la cadera; los de
    /// los demas se quedan con su caja, un poco mas ancha (los brazos al caminar).
    /// </summary>
    private static void FitBounds(GameObject go, string who, bool seated)
    {
        Animator a = go.GetComponentInChildren<Animator>(true); if (a == null || !a.isHuman) return;
        Transform head = a.GetBoneTransform(HumanBodyBones.Head), hips = a.GetBoneTransform(HumanBodyBones.Hips); if (head == null || hips == null) return;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(People + "/" + who + ".fbx"); var originals = new Dictionary<string, SkinnedMeshRenderer>();
        if (source != null) foreach (SkinnedMeshRenderer r in source.GetComponentsInChildren<SkinnedMeshRenderer>(true)) originals[r.name] = r;
        foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string m = r.sharedMaterial != null ? r.sharedMaterial.name : ""; EditorUtility.SetDirty(r);
            bool eyes = Regex.IsMatch(m, "eyebrow|eyelashes|ojos"), hair = Regex.IsMatch(m, "short0|long0|ponytail|bob0|braid0|fedora");
            if (hair || m.Contains("shoes")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;      // su sombra cae adentro de la del cuerpo
            if (eyes || hair || seated || !originals.TryGetValue(r.name, out SkinnedMeshRenderer o) || o.rootBone == null)
            {
                Transform bone = eyes || hair ? head : hips; float size = (eyes ? 0.32f : hair ? 0.64f : 1.8f) / Mathf.Max(0.01f, bone.lossyScale.y);
                r.rootBone = bone; r.localBounds = new Bounds(eyes || hair ? new Vector3(0f, 0.05f, 0f) : Vector3.zero, Vector3.one * size); continue;
            }
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) if (t.name == o.rootBone.name) { r.rootBone = t; break; }
            Bounds b = o.localBounds; b.Expand(0.3f); r.localBounds = b;
        }
    }

    /// <summary>El cuerpo tal como vino de Blender (el de la escena puede ser ya uno arreglado).</summary>
    private static Mesh OriginalBody(string who)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(People + "/" + who + ".fbx"); if (prefab == null) return null;
        foreach (SkinnedMeshRenderer r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("_body")) return r.sharedMesh;
        foreach (SkinnedMeshRenderer r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.Contains("body")) return r.sharedMesh;
        return null;
    }

    private const int BodyVersion = 4;

    /// <summary>
    /// Con pantalon largo (la pantorrilla tapada entera) la pierna no se ve nunca: se va toda, sin franja. Con manga larga, el
    /// brazo igual. Con short o remera queda como estaba.
    /// </summary>
    private static bool[] Limbs(Mesh m, Transform[] bones, bool[] inside)
    {
        BoneWeight[] w = m.boneWeights; var part = new string[w.Length]; var all = new Dictionary<string, int>(); var hid = new Dictionary<string, int>(); var o = new bool[w.Length];
        for (int i = 0; i < w.Length; i++) { string b = part[i] = bones[w[i].boneIndex0].name; all.TryGetValue(b, out int n); all[b] = n + 1; hid.TryGetValue(b, out int h); hid[b] = h + (inside[i] ? 1 : 0); }
        bool Full(string b) => all.ContainsKey(b) && hid[b] >= all[b] * 0.97f;
        for (int i = 0; i < w.Length; i++)
        {
            string side = part[i].EndsWith("_l") ? "_l" : "_r";
            if (part[i].StartsWith("calf") || part[i].StartsWith("thigh")) o[i] = Full("calf" + side);
            else if (part[i].StartsWith("upperarm")) o[i] = Full("lowerarm" + side);
        }
        return o;
    }

    /// <summary>
    /// Borra las caras que estan tapadas y rodeadas de caras tapadas. Se deja una franja de dos caras en el borde (cuello,
    /// puno, tobillo), que es por donde se podria ver que falta.
    /// </summary>
    private static int CutHidden(Mesh m, List<Vector3> v, bool[] inside, bool[] limb)
    {
        var at = new Dictionary<Vector3Int, bool>(); System.Func<int, Vector3Int> key = i => Vector3Int.RoundToInt(v[i] * (10000f / Mathf.Max(0.001f, m.bounds.size.magnitude)));      // los puntos repetidos en las costuras cuentan como uno
        for (int i = 0; i < v.Count; i++) { Vector3Int k = key(i); at[k] = inside[i] && (!at.TryGetValue(k, out bool q) || q); }
        int[] t = m.triangles;
        for (int ring = 0; ring < 2; ring++)
        {
            var next = new Dictionary<Vector3Int, bool>(at);
            for (int i = 0; i < t.Length; i += 3) if (!at[key(t[i])] || !at[key(t[i + 1])] || !at[key(t[i + 2])]) for (int j = 0; j < 3; j++) next[key(t[i + j])] = false;
            at = next;
        }
        var keep = new List<int>(); int cut = 0;
        for (int i = 0; i < t.Length; i += 3) { if (at[key(t[i])] && at[key(t[i + 1])] && at[key(t[i + 2])] || limb[t[i]] && limb[t[i + 1]] && limb[t[i + 2]]) { cut++; continue; } keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
        m.SetTriangles(keep, 0, true); return cut;
    }

    /// <summary>Rayo contra triangulo (Moller-Trumbore). Solo cuenta si el triangulo mira para el mismo lado que la piel.</summary>
    private static bool Hit(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, float far, bool bothSides)
    {
        if ((a - o).sqrMagnitude > far * far * 9f) return false;
        Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-12f) return false;
        if (!bothSides && Vector3.Dot(Vector3.Cross(e1, e2).normalized, d) < 0.15f) return false;
        Vector3 s = o - a; float u = Vector3.Dot(s, p) / det; if (u < 0f || u > 1f) return false;
        Vector3 q = Vector3.Cross(s, e1); float w = Vector3.Dot(d, q) / det; if (w < 0f || u + w > 1f) return false;
        float k = Vector3.Dot(e2, q) / det; return k > 0f && k < far;
    }

    private static Material BlobMat()
    {
        string tex = TexDir + "/SombraContacto.png";
        if (!File.Exists(tex))
        {
            EnsureFolder(TexDir);
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f, a = Mathf.Clamp01(1f - d);
                    t.SetPixel(x, y, new Color(0f, 0f, 0f, a * a * (3f - 2f * a) * 0.72f));
                }
            File.WriteAllBytes(tex, t.EncodeToPNG());
            AssetDatabase.ImportAsset(tex);
        }
        string path = MatDir + "/SombraContacto.mat";
        EnsureFolder(MatDir);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", PhotoTexture(tex, true));
        Transparent(m);
        m.SetFloat("_QueueOffset", -10f); m.renderQueue = 2990;                             // Paso 92: el corrimiento tambien va escrito, si no Unity lo vuelve a 3000
        return m;
    }

    /// <summary>Pasa un material de URP a transparente (mezcla alfa comun, sin escribir profundidad).</summary>
    private static void Transparent(Material m)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
    }

    /// <summary>El Animator con las animaciones de siempre, pero con "IK Pass": sin eso las manos no llegan.</summary>
    private static AnimatorController PeopleController()
    {
        string path = MatDir + "/GenteFoto.controller";
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (c != null) return c;
        EnsureFolder(MatDir);
        c = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorControllerLayer[] layers = c.layers;
        layers[0].iKPass = true;
        c.layers = layers;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(People + "/GenteAnimaciones.fbx"))
        {
            var clip = o as AnimationClip;
            if (clip == null || clip.name.StartsWith("__")) continue;
            AnimatorState s = c.layers[0].stateMachine.AddState(clip.name);
            s.motion = clip; s.iKOnFeet = false;
            if (clip.name == "Quieto") c.layers[0].stateMachine.defaultState = s;
        }
        AssetDatabase.SaveAssetIfDirty(c);
        return c;
    }
}
