using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Prueba de estilo "foto": las herramientas para armar mallas y materiales del videoclub.
/// Todo mide en metros y la textura tambien: "2 m" quiere decir que la foto se repite cada dos metros,
/// asi el grano mide lo mismo en todos lados. Es lo primero que delata a un escenario de juego.
/// </summary>
public static partial class EstiloFoto
{
    /// <summary>Junta cajas y laminas en una sola malla con un material.</summary>
    private class Piece
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>();
        public readonly List<int> t = new List<int>();
        private readonly float tile;
        public Piece(float metres = 1f) { tile = metres; }

        /// <summary>Un cuadrado: centro, medio ancho, medio alto (la cara mira a up x right).</summary>
        public void Quad(Vector3 c, Vector3 right, Vector3 up, Rect r)
        {
            int b = v.Count; Vector3 nn = Vector3.Cross(up, right).normalized;
            v.Add(c - right - up); v.Add(c + right - up); v.Add(c + right + up); v.Add(c - right + up);
            for (int i = 0; i < 4; i++) n.Add(nn);
            uv.Add(new Vector2(r.xMin, r.yMin)); uv.Add(new Vector2(r.xMax, r.yMin)); uv.Add(new Vector2(r.xMax, r.yMax)); uv.Add(new Vector2(r.xMin, r.yMax));
            t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }

        /// <summary>Un cuadrado con la textura en metros.</summary>
        public void Metric(Vector3 c, Vector3 right, Vector3 up)
        {
            float u = Vector3.Dot(c, right.normalized) / tile, w = Vector3.Dot(c, up.normalized) / tile, a = right.magnitude / tile, b = up.magnitude / tile;
            Quad(c, right, up, Rect.MinMaxRect(u - a, w - b, u + a, w + b));
        }

        public void Box(Vector3 min, Vector3 max) => Box((min + max) * 0.5f, max - min, Quaternion.identity);

        public void Box(Vector3 c, Vector3 size, Quaternion q)
        {
            Vector3 x = q * Vector3.right * size.x * 0.5f, y = q * Vector3.up * size.y * 0.5f, z = q * Vector3.forward * size.z * 0.5f;
            Metric(c + z, -x, y); Metric(c - z, x, y); Metric(c + x, z, y); Metric(c - x, -z, y); Metric(c + y, x, z); Metric(c - y, x, -z);
        }

        /// <summary>Chapa acanalada: 'along' es para donde corren las ondas, 'across' el ancho.</summary>
        public void Corrugated(Vector3 origin, Vector3 along, Vector3 across, float wave = 0.09f, float height = 0.018f)
        {
            int k = Mathf.CeilToInt(across.magnitude / wave) * 4; Vector3 up = Vector3.Cross(along, across).normalized; if (up.y < 0f) up = -up;
            for (int side = 0; side < 2; side++)
            {
                int b = v.Count;
                for (int i = 0; i <= k; i++)
                {
                    float a = i / 4f * Mathf.PI * 2f; Vector3 p = origin + across * i / k + up * (Mathf.Sin(a) * height);
                    Vector3 nn = (up - across.normalized * Mathf.Cos(a) * height * Mathf.PI * 2f / wave).normalized * (side == 0 ? 1f : -1f);
                    v.Add(p); v.Add(p + along); n.Add(nn); n.Add(nn);
                    uv.Add(new Vector2(across.magnitude * i / k / tile, 0f)); uv.Add(new Vector2(across.magnitude * i / k / tile, along.magnitude / tile));
                }
                bool flip = Vector3.Dot(Vector3.Cross(v[b + 1] - v[b], v[b + 2] - v[b]), n[b]) < 0f;
                for (int i = 0; i < k; i++)
                {
                    int q = b + i * 2;
                    if (flip) t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); else t.AddRange(new[] { q, q + 1, q + 2, q + 1, q + 3, q + 2 });
                }
            }
        }

        /// <summary>Un cable o soga que cuelga entre dos puntos.</summary>
        public void Cable(Vector3 a, Vector3 b, float sag, float r, int steps = 14)
        {
            Vector3 P(float k) => Vector3.Lerp(a, b, k) + Vector3.down * (sag * 4f * k * (1f - k));
            for (int i = 0; i < steps; i++)
            {
                Vector3 p = P(i / (float)steps), q = P((i + 1) / (float)steps), d = q - p;
                Box((p + q) * 0.5f, new Vector3(r, r, d.magnitude * 1.02f), Quaternion.LookRotation(d));
            }
        }

        /// <summary>Una lamina de papel apenas curvada (los afiches nunca cuelgan planos).</summary>
        public void Paper(Vector3 c, Vector3 right, Vector3 up, Rect r, float bend)
        {
            const int k = 6; Vector3 nn = Vector3.Cross(up, right).normalized; int b = v.Count;
            for (int j = 0; j <= k; j++)
            {
                float f = j / (float)k, y = f * 2f - 1f, d = (1f - y * y) * bend + (1f - f) * (1f - f) * bend * 1.6f;
                float slope = (-2f * y * bend - 3.2f * (1f - f) * bend) / (2f * up.magnitude) * 2f; Vector3 m = (nn - up.normalized * slope).normalized;
                foreach (float s in new[] { -1f, 1f }) { v.Add(c + right * s + up * y + nn * d); n.Add(m); uv.Add(new Vector2(s < 0f ? r.xMin : r.xMax, Mathf.Lerp(r.yMin, r.yMax, f))); }
                if (j == 0) continue;
                int q = b + (j - 1) * 2; t.AddRange(new[] { q, q + 3, q + 1, q, q + 2, q + 3 });
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
            if (uv2.Count == v.Count) m.SetUVs(1, uv2);
            m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }

    private const StaticEditorFlags Baked = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

    /// <summary>Guarda la malla, le arma el segundo juego de UV (el de la luz horneada) y la pone en la escena.</summary>
    private static GameObject Commit(Transform parent, string name, Piece p, Material mat, bool solid = false, float lightDetail = 1f, bool cast = true)
    {
        if (p.v.Count == 0) return null;
        Mesh m = p.ToMesh(name);
        if (p.uv2.Count == 0) Unwrapping.GenerateSecondaryUVSet(m);
        string path = MeshDir + "/Armadas/" + name + ".asset";
        EnsureFolder(MeshDir + "/Armadas");
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(m, old); m = old; } else AssetDatabase.CreateAsset(m, path);
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.receiveGI = ReceiveGI.Lightmaps; r.scaleInLightmap = lightDetail;
        r.shadowCastingMode = cast ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(go, Baked);
        if (solid) go.AddComponent<MeshCollider>().sharedMesh = m;
        return go;
    }

    // ------------------------------------------------------------------ materiales

    private static Texture2D Tex(string name, bool clamp = false) => PhotoTexture(TexDir + "/" + name + ".png", clamp);
    private static Material Surface(string name, string tex, float shine = 0.05f, float gloss = 0.3f) => PhotoMat(name, Tex(tex), Color.white, shine, gloss);
    private static Material Print(string name, string tex, float shine = 0.10f) => PhotoMat(name, Tex(tex, true), Color.white, shine, 0.55f);

    /// <summary>Material que brilla (tubos, farolitos, pantallas). 'bake': si ademas ilumina en el horneado.</summary>
    private static Material Glow(string name, Texture2D tex, Color tint, Color glow, float power, bool bake)
    {
        Material m = PhotoMat(name, tex, tint, 0.02f, 0.3f);
        m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", tex); m.SetColor("_EmissionColor", glow * power);
        m.globalIlluminationFlags = bake ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.RealtimeEmissive;   // ojo: con "None" o "EmissiveIsBlack" URP apaga el brillo
        return m;
    }

    /// <summary>Vidrio o piso mojado: el material "Lit", que refleja lo que ve la sonda de reflejos.</summary>
    private static Material Shiny(string name, Texture2D tex, Color tint, float smooth, bool glass, bool smoothFromAlpha = false)
    {
        string path = MatDir + "/" + name + ".mat"; EnsureFolder(MatDir);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
        m.shader = s; m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        if (smoothFromAlpha) { m.SetFloat("_SmoothnessTextureChannel", 1f); m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); }
        if (glass)                                             // transparente, pero el reflejo queda entero (por eso "premultiplicado")
        {
            Transparent(m);
            m.SetFloat("_BlendModePreserveSpecular", 1f); m.SetFloat("_SrcBlend", 1f); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ modelos de Blender

    /// <summary>Pone un modelo de Meshes/Foto. El frente mira a -X con yaw 0, igual que en el resto del juego.</summary>
    private static GameObject Model(Transform parent, string model, Vector3 pos, float yaw, float lightDetail = 1f, bool solid = false, float scale = 1f, string texture = null)
    {
        string path = MeshDir + "/" + model + ".fbx";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) { Debug.LogWarning("[Foto] Falta el modelo " + path); return null; }
        if (!imp.generateSecondaryUV || imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
        {
            imp.generateSecondaryUV = true; imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.importAnimation = false; imp.importCameras = false; imp.importLights = false; imp.SaveAndReimport();
        }
        var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
        go.name = model; go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f)); go.transform.localScale *= scale;
        foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
        {
            Material[] ms = r.sharedMaterials; PaperUV(go, r, ms, model);
            for (int i = 0; i < ms.Length; i++) ms[i] = ModelMat(ms[i] != null ? ms[i].name : "", texture ?? model);
            r.sharedMaterials = ms;
            bool glass = ms[0] != null && ms[0].renderQueue >= 3000;
            r.receiveGI = ReceiveGI.Lightmaps; r.scaleInLightmap = lightDetail;
            if (glass) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; continue; }
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, Baked);
            if (solid) r.gameObject.AddComponent<BoxCollider>();
        }
        return go;
    }

    private static readonly Dictionary<string, Mesh> papers = new Dictionary<string, Mesh>();

    /// <summary>
    /// Al papel encendido (farol, pez) le acomoda la textura por posicion: al farol se le envuelve alrededor, al pez se
    /// le proyecta de costado. Guarda una copia de la malla; el modelo de Blender no se toca.
    /// </summary>
    private static void PaperUV(GameObject go, MeshRenderer r, Material[] slots, string model)
    {
        if (model != "FarolPapel" && model != "PezPapel") return;
        var f = r.GetComponent<MeshFilter>(); Mesh m;
        if (!papers.TryGetValue(model + r.name, out m))
        {
            Mesh src = f.sharedMesh; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); src.GetVertices(v); src.GetNormals(n); src.GetUVs(0, uv); src.GetUVs(1, uv2);
            Matrix4x4 at = Matrix4x4.TRS(go.transform.position, go.transform.rotation, Vector3.one).inverse * r.transform.localToWorldMatrix; float size = 1f / go.transform.localScale.x; if (Mathf.Abs(size) > 20f || Mathf.Abs(size) < 0.05f) size = 1f; var subs = new List<List<int>>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = new List<int>(src.GetTriangles(s)); string slot = slots[s] != null ? slots[s].name : ""; subs.Add(t); if (!slot.StartsWith("Luz_")) continue;
                for (int i = 0; i < t.Count; i += 3)
                {
                    float first = 0f;
                    for (int k = 0; k < 3; k++)                                      // cada triangulo con sus vertices: asi la costura no se estira
                    {
                        int a = t[i + k]; Vector3 p = at.MultiplyPoint3x4(v[a]) * size; Vector2 q;
                        if (model == "FarolPapel") { float u = Mathf.Atan2(p.z, p.x) / (Mathf.PI * 2f) + 0.5f; if (k == 0) first = u; else if (u - first > 0.5f) u -= 1f; else if (first - u > 0.5f) u += 1f; q = new Vector2(u, p.y / 0.42f); }
                        else q = slot == "Luz_Pez" ? new Vector2((0.62f - p.z) / 1.24f, (p.y + 0.33f) / 0.66f) : new Vector2(p.z * 1.2f, p.y * 1.2f);
                        v.Add(v[a]); n.Add(n[a]); uv.Add(q); if (uv2.Count > 0) uv2.Add(uv2[a]); t[i + k] = v.Count - 1;
                    }
                }
            }
            m = new Mesh { name = "Papel_" + model }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); if (uv2.Count == v.Count) m.SetUVs(1, uv2); m.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s); m.RecalculateBounds();
            string path = MeshDir + "/Armadas/Papel_" + model + ".asset"; EnsureFolder(MeshDir + "/Armadas"); var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (old != null) { EditorUtility.CopySerialized(m, old); m = old; } else AssetDatabase.CreateAsset(m, path);
            papers[model + r.name] = m;
        }
        f.sharedMesh = m;
    }

    /// <summary>La pantalla de una tele de tubo: una lamina con panza, un poco adelante del vidrio del modelo.</summary>
    private static Renderer Tube(GameObject tv, Vector3 centre, float width, float height, float belly)
    {
        const int k = 8; var p = new Piece();
        for (int i = 0; i <= k; i++)
            for (int j = 0; j <= k; j++)
            {
                float a = i / (float)k * 2f - 1f, b = j / (float)k * 2f - 1f;
                p.v.Add(centre + new Vector3(-belly * (1f - a * a) * (1f - b * b) - 0.003f, b * height * 0.5f, -a * width * 0.5f)); p.n.Add(new Vector3(-1f, b * 0.12f, -a * 0.12f).normalized); p.uv.Add(new Vector2(i / (float)k, j / (float)k));
                if (i == 0 || j == 0) continue;
                int q = i * (k + 1) + j, l = q - k - 1; p.t.AddRange(new[] { l - 1, l, q, l - 1, q, q - 1 });
            }
        string path = MeshDir + "/Armadas/Pantalla_" + tv.name + ".asset"; EnsureFolder(MeshDir + "/Armadas"); Mesh m = p.ToMesh("Pantalla_" + tv.name); var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (old != null) { EditorUtility.CopySerialized(m, old); m = old; } else AssetDatabase.CreateAsset(m, path);
        var go = new GameObject("PantallaTele"); go.transform.SetParent(tv.transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = ModelMat("Pantalla_Tele", ""); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    private static Material ModelMat(string slot, string model)
    {
        // los de Poly Haven traen su foto: el material se llama "PH_" + el nombre original
        if (slot == "PH_classic_laptop_screen") slot = "Pantalla_Caja";
        if (slot.StartsWith("PH_")) return PhotoMat("PolyHaven/" + slot, PhotoTexture(TexDir + "/" + slot + ".jpg", false), Color.white, slot.Contains("cardboard") || slot.Contains("chandelier") ? 0.03f : 0.16f, 0.5f);
        if (slot.StartsWith("Cristal")) return Shiny("Cristal", null, new Color(0.62f, 0.74f, 0.72f, 0.11f), 0.93f, true);
        if (slot.StartsWith("Pantalla_Caja")) return Glow("PantallaCaja", PhotoTexture(TexDir + "/Calcos/Foto_Monitor.png", true), Color.black, Color.white, 0.9f, false);
        if (slot.StartsWith("Pantalla_Tele")) return Glow("PantallaTele", null, Color.black, Color.white, 1.15f, false);
        if (slot == "Luz_Papel") return Glow("Luz_Papel", Tex("PapelFarol"), new Color(0.35f, 0.35f, 0.35f), Color.white, 1.15f, false);
        if (slot == "Luz_Pez") return Glow("Luz_Pez", Tex("PapelPez"), new Color(0.35f, 0.35f, 0.35f), Color.white, 0.95f, false);
        if (slot == "Luz_Aleta") return Glow("Luz_Aleta", Tex("PapelAleta"), new Color(0.35f, 0.35f, 0.35f), Color.white, 0.6f, false);
        if (slot.StartsWith("Luz")) return Glow("Luz_Fria", null, Color.white, new Color(0.86f, 0.95f, 1f), 2.2f, true);
        return PhotoMat("Modelo_" + model, PhotoTexture(TexDir + "/Horneado_Foto_" + model + ".png", false), Color.white, 0.09f, 0.4f);
    }
}
