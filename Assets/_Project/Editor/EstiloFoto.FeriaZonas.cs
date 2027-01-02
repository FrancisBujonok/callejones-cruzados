using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 92: arreglos de la feria que se encontraron recorriendola de punta a punta.
///
/// - Los locales abiertos y las puertas eran rectangulos negros: ahora tienen un fondo (el truco de las vidrieras, PS1 Interior).
/// - El callejon terminaba en una pared negra: sigue diez metros mas y termina en la fachada de otro edificio.
/// - Los semaforos eran cuadrados blancos: lentes redondas con puntitos, y la persona quieta o caminando en los de peatones.
/// - Los faroles de la calle, los canteros y el cordon eran una sola malla de 300 m: se parten en tramos para que reciban la luz horneada.
/// - Lo que se podia atravesar (canteros, mastiles, cajones, heladeras) ahora tiene su tope.
/// - Al estacionamiento de enfrente le faltaban las paredes de abajo: se veia la niebla por debajo de los edificios.
/// - Los puestos cerrados del final eran cajas azules: ahora son puestos tapados con una lona atada.
/// - El fondo azul de la parada es un panel de vidrio con el recorrido del 44, el afiche de la fiesta y los horarios.
/// Lo llama "Capitulo 1 - 1. Texturas, materiales y gente", despues de los vehiculos.
/// </summary>
public static partial class EstiloFoto
{
    private static void FeriaZonas()
    {
        Transform feria = GameObject.Find("Feria").transform;
        int rooms = Fondos(feria); Callejon(feria); Estacionamiento(feria); int lights = Semaforos(feria); bool stop = Parada(feria); PuestosTapados(feria);
        Titileos(feria); int parts = Tramos(feria.Find("Vereda/Cosas")) + Tramos(feria.Find("Suelo/Cordones")), solid = Choques(feria);
        Debug.Log("[Foto] Zonas: " + rooms + " locales con fondo, " + lights + " semaforos, parada " + (stop ? "cambiada" : "ya estaba") + ", " + parts + " tramos de calle, " + solid + " topes nuevos.");
    }

    // ------------------------------------------------------------------ locales con fondo

    private static Material Fondo(string name, string room, float bright, float depth, Color tint)
    {
        var from = AssetDatabase.LoadAssetAtPath<Material>(FeriaMat + "/FeriaHabitacion" + room + ".mat"); string path = FeriaMat + "/Fondo_" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(from); AssetDatabase.CreateAsset(m, path); }
        m.shader = from.shader; m.CopyPropertiesFromMaterial(from); m.SetFloat("_Bright", bright); m.SetFloat("_Depth", depth); m.SetFloat("_Reflect", 0f); m.SetColor("_Tint", tint); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); return m;
    }

    private static int Fondos(Transform feria)
    {
        Material shop = Fondo("Deposito", "Tienda", 0.30f, 5.5f, new Color(1f, 0.84f, 0.62f)), door = Fondo("Pasillo", "Restaurante", 0.20f, 3.2f, new Color(1f, 0.78f, 0.56f)), food = Fondo("Restaurante", "Restaurante", 0.55f, 4.5f, new Color(1f, 0.86f, 0.66f)); int n = 0;
        foreach (MeshRenderer r in feria.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.sharedMaterial == null || r.sharedMaterial.name != "Hueco" || r.transform.parent.name == "Callejon") continue; var f = r.GetComponent<MeshFilter>(); Bounds b = f.sharedMesh.bounds; Vector3 k = r.transform.localScale; b = new Bounds(Vector3.Scale(b.center, k), Vector3.Scale(b.size, k)); if (b.size.x > 0.1f || b.size.z < 0.5f) continue;
            if (r.TryGetComponent(out BoxCollider box)) { box.center = Vector3.Scale(box.center, k); box.size = Vector3.Scale(box.size, k); } r.transform.localScale = Vector3.one;      // era un cubo estirado: ahora la malla ya viene en metros
            // Un solo rectangulo en la cara de afuera (+X). UV0: metros sobre la abertura. UV1: ancho, alto, altura del piso y una semilla.
            float x = b.max.x + 0.002f, w = b.size.z, h = b.size.y; var m = new Mesh { name = r.transform.parent.parent.name + "_" + r.transform.parent.name + "_Fondo" };
            m.vertices = new[] { new Vector3(x, b.min.y, b.min.z), new Vector3(x, b.max.y, b.min.z), new Vector3(x, b.max.y, b.max.z), new Vector3(x, b.min.y, b.max.z) }; m.normals = Enumerable.Repeat(Vector3.right, 4).ToArray(); m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, h), new Vector2(w, h), new Vector2(w, 0f) };
            m.SetUVs(1, Enumerable.Repeat(new Vector4(w, h + (w > 2f ? 0.5f : 0.3f), 0f, n * 0.6180339f % 1f), 4).ToList()); m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateTangents(); m.RecalculateBounds();
            f.sharedMesh = m; r.sharedMaterial = r.name == "PuertaRestaurante" ? food : w > 2f ? shop : door; r.shadowCastingMode = ShadowCastingMode.Off; EditorUtility.SetDirty(r); EditorUtility.SetDirty(f); n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ el callejon sigue

    private static void Callejon(Transform feria)
    {
        Transform alley = feria.Find("Callejon"); if (alley == null || alley.Find("Sigue") != null) return;      /* ya esta, y tiene su luz horneada */ Transform g = new GameObject("Sigue").transform; g.SetParent(alley, false);
        Transform Copia(Transform t, Vector3 move, string name)
        {
            GameObject c = Object.Instantiate(t.gameObject, g, true); c.name = name; c.transform.position += move; foreach (Collider k in c.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(k); return c.transform;
        }
        Copia(alley.Find("ParedOeste"), Vector3.forward * 10f, "ParedOeste2"); Copia(alley.Find("ParedEste"), Vector3.forward * 10f, "ParedEste2"); Copia(feria.Find("Suelo/PisoCallejon"), Vector3.forward * 10f, "Piso2");
        // La pared del final: la misma de al lado, girada. Queda de frente y cierra el pasillo.
        Transform end = Copia(alley.Find("ParedOeste"), Vector3.zero, "ParedDelFinal"); end.RotateAround(new Vector3(7f, 0f, 17f), Vector3.up, 90f); end.position += new Vector3(8.5f, 0f, 31.6f) - new Vector3(7f, 0f, 17f);
        var black = alley.Find("Fondo").GetComponent<MeshRenderer>(); black.enabled = false; EditorUtility.SetDirty(black);                                     // el tope (collider) sigue en su lugar
        // Una puerta al final, con una luz chiquita arriba.
        Transform d = new GameObject("PuertaDelFinal").transform; d.SetParent(g, false); d.position = new Vector3(8.7f, 0f, 31.58f); var p = new Prop(); p.Box(new Vector3(0f, 1.05f, 0f), new Vector3(0.95f, 2.1f, 0.05f), 8); p.Box(new Vector3(0f, 2.15f, -0.01f), new Vector3(1.15f, 0.1f, 0.12f), 9); p.Box(new Vector3(-0.53f, 1.05f, -0.01f), new Vector3(0.1f, 2.1f, 0.1f), 9); p.Box(new Vector3(0.53f, 1.05f, -0.01f), new Vector3(0.1f, 2.1f, 0.1f), 9); p.Box(new Vector3(0.34f, 1.0f, -0.05f), new Vector3(0.05f, 0.05f, 0.06f), 9);
        d.gameObject.AddComponent<MeshFilter>().sharedMesh = p.Save("PuertaDelCallejon"); d.gameObject.AddComponent<MeshRenderer>().sharedMaterial = PropMat();
    }

    /// <summary>Las medianeras del estacionamiento, con la pared de ladrillo del callejon.</summary>
    private static void Estacionamiento(Transform feria)
    {
        Transform lot = feria.Find("Edificios/Sur44"), wall = feria.Find("Callejon/ParedOeste/PlantaBaja"); if (lot == null || wall == null || lot.Find("Medianeras") != null) return; Transform g = new GameObject("Medianeras").transform; g.SetParent(lot, false);
        void Pared(string name, Vector3 center, float yaw, float height)
        {
            GameObject c = Object.Instantiate(wall.gameObject, g, true); c.name = name; if (c.TryGetComponent(out Collider k)) Object.DestroyImmediate(k); c.transform.RotateAround(new Vector3(7f, 0f, 17f), Vector3.up, yaw); c.transform.position += center - new Vector3(7f, 0f, 17f); Vector3 s = c.transform.localScale; s.y *= height / 3f; c.transform.localScale = s; Vector3 p = c.transform.position; p.y *= height / 3f; c.transform.position = p;
        }
        Pared("Oeste", new Vector3(7f, 0f, -22.5f), 0f, 3.05f); Pared("Este", new Vector3(16f, 0f, -22.5f), 180f, 3.05f); Pared("Fondo", new Vector3(11.5f, 0f, -27.5f), -90f, 2.3f);
    }

    // ------------------------------------------------------------------ semaforos

    private static Material Lente(string name, Color glow)
    {
        string path = FeriaMat + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Callejones/Foto Lit")); AssetDatabase.CreateAsset(m, path); } Texture2D t = FeriaTexture("Semaforo");
        m.shader = Shader.Find("Callejones/Foto Lit"); m.enableInstancing = true; m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", glow.maxColorComponent > 0f ? new Color(0.05f, 0.05f, 0.05f) : new Color(0.35f, 0.36f, 0.38f)); m.SetFloat("_FotoRelieve", 0f); m.SetColor("_SpecColor", new Color(0.3f, 0.3f, 0.3f)); m.SetFloat("_Smoothness", 0.8f); m.EnableKeyword("_SPECULAR_COLOR");
        if (glow.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", glow); } Listo(m); return m;
    }

    /// <summary>Un disco (o un cuadrado, si lados = 4) que mira a +Z, con un cuadro de Semaforo.png. Un poco abombado.</summary>
    private static Mesh Disco(string name, int cell, int sides, float radius, float bulge)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float s = sides == 4 ? 1f : 0.92f;
        void P(float x, float y, float z, Vector3 k) { v.Add(new Vector3(x * radius, y * radius, z)); n.Add(k.normalized); u.Add(new Vector2((cell + 0.5f + x * 0.5f * s) * 0.25f, 0.5f + y * 0.5f * s)); }
        P(0f, 0f, bulge, Vector3.forward);
        for (int i = 0; i < sides; i++) { float a = (i + (sides == 4 ? 0.5f : 0f)) * Mathf.PI * 2f / sides, c = Mathf.Cos(a) * (sides == 4 ? 1.4142f : 1f), d = Mathf.Sin(a) * (sides == 4 ? 1.4142f : 1f); P(c, d, 0f, new Vector3(c * bulge * 8f, d * bulge * 8f, 1f)); }
        for (int i = 0; i < sides; i++) t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % sides });
        for (int i = 0; i < u.Count; i++) { Vector2 q = u[i]; float c0 = cell * 0.25f; q.x = c0 + 0.25f - (q.x - c0); u[i] = q; }                                // visto de frente, +X queda a la izquierda
        EnsureFolder(FeriaMesh); string path = FeriaMesh + "/" + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool isNew = m == null; if (isNew) m = new Mesh(); m.Clear(); m.name = name; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetUVs(1, u); m.SetTriangles(t, 0); m.RecalculateBounds(); if (isNew) AssetDatabase.CreateAsset(m, path); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); return m;
    }

    private static int Semaforos(Transform feria)
    {
        Transform cross = feria.Find("Cruce"); if (cross == null) return 0; int n = 0;
        Material red = Lente("SemaforoRojo", new Color(1.9f, 0.13f, 0.07f)), amber = Lente("SemaforoAmarillo", new Color(1.7f, 0.80f, 0.08f)), green = Lente("SemaforoVerde", new Color(0.10f, 1.5f, 0.80f)), off = Lente("SemaforoApagado", Color.black);
        Mesh lens = Disco("LenteSemaforo", 0, 18, 0.105f, 0.018f), dark = Disco("LenteApagada", 3, 18, 0.108f, 0.012f), stand = Disco("LenteQuieta", 1, 4, 0.115f, 0f), walk = Disco("LenteCamina", 2, 4, 0.115f, 0f), blank = Disco("LenteVacia", 3, 4, 0.12f, 0f);
        foreach (Transform h in cross)
        {
            if (!h.name.StartsWith("Semaforo") || h.name == "Semaforos") continue; bool people = h.name == "SemaforoPeatones"; var box = h.Find("Caja"); if (box != null) Recortar(box.GetComponent<MeshFilter>(), (a, b, c, uv) => Celda(uv) == 9 && Mathf.Min(a.z, Mathf.Min(b.z, c.z)) > 0.1f);      // las lentes de antes: cuadrados grises
            Transform o = h.Find("Apagadas"); if (o != null) Object.DestroyImmediate(o.gameObject); o = new GameObject("Apagadas").transform; o.SetParent(h, false);
            foreach (Transform l in h.Cast<Transform>().ToList())
            {
                Material m = l.name == "Rojo" || l.name == "Parado" ? red : l.name == "Amarillo" ? amber : l.name == "Verde" || l.name == "Camina" ? green : null; if (m == null) continue; float z = people ? 0.126f : 0.183f;
                Poner(l, people ? (l.name == "Parado" ? stand : walk) : lens, m, false); l.localScale = Vector3.one; l.localPosition = new Vector3(0f, l.localPosition.y, z + 0.004f);
                Transform k = new GameObject("Lente").transform; k.SetParent(o, false); k.localPosition = new Vector3(0f, l.localPosition.y, z); Poner(k, people ? blank : dark, off, false);
            }
            n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ la parada

    private static bool Parada(Transform feria)
    {
        Transform walk = feria.Find("Vereda"); var things = walk.Find("Cosas").GetComponent<MeshFilter>(); Vector3 c = new Vector3(-64f, 1.4f, -4.68f);
        int cut = Recortar(things, (a, b, d, uv) => Celda(uv) == 10 && new[] { a, b, d }.All(p => Mathf.Abs(p.x - c.x) < 1.4f && Mathf.Abs(p.z - c.z) < 0.03f && Mathf.Abs(p.y - c.y) < 0.95f)); Transform old = walk.Find("PanelParada"); if (cut == 0 && old == null) return false; if (old != null) Object.DestroyImmediate(old.gameObject);
        // Dos caras, cada una con su mitad de Parada.jpg (arriba la de la peatonal, abajo la de la calle), y un marco de aluminio.
        Mesh Cara(string name, float side, float v0)
        {
            var m = new Mesh(); float w = 1.35f, h = 0.9f; m.vertices = new[] { new Vector3(side * w, -h, side * 0.014f), new Vector3(side * w, h, side * 0.014f), new Vector3(-side * w, h, side * 0.014f), new Vector3(-side * w, -h, side * 0.014f) }; m.normals = Enumerable.Repeat(Vector3.forward * side, 4).ToArray();
            m.uv = new[] { new Vector2(0f, v0), new Vector2(0f, v0 + 0.5f), new Vector2(1f, v0 + 0.5f), new Vector2(1f, v0) }; m.uv2 = m.uv; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateBounds(); string path = FeriaMesh + "/" + name + ".asset"; AssetDatabase.DeleteAsset(path); m.name = name; AssetDatabase.CreateAsset(m, path); return m;
        }
        string mp = FeriaMat + "/Parada.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (mat == null) { mat = new Material(Shader.Find("Callejones/Foto Lit")); AssetDatabase.CreateAsset(mat, mp); } mat.enableInstancing = true; mat.SetTexture("_BaseMap", FeriaTexture("Parada")); mat.SetFloat("_FotoRelieve", 0f); mat.SetColor("_SpecColor", new Color(0.3f, 0.3f, 0.3f)); mat.SetFloat("_Smoothness", 0.85f); mat.EnableKeyword("_SPECULAR_COLOR"); Listo(mat);
        Transform g = new GameObject("PanelParada").transform; g.SetParent(walk, false); g.localPosition = c; foreach (var q in new[] { ("LadoPeatonal", 1f, 0.5f), ("LadoCalle", -1f, 0f) }) { Transform t = new GameObject(q.Item1).transform; t.SetParent(g, false); Poner(t, Cara("Parada" + q.Item1, q.Item2, q.Item3), mat, true); }
        var p = new Prop(); p.Box(new Vector3(0f, 0.92f, 0f), new Vector3(2.78f, 0.05f, 0.05f), 9); p.Box(new Vector3(0f, -0.92f, 0f), new Vector3(2.78f, 0.05f, 0.05f), 9); p.Box(new Vector3(-1.37f, 0f, 0f), new Vector3(0.05f, 1.84f, 0.05f), 9); p.Box(new Vector3(1.37f, 0f, 0f), new Vector3(0.05f, 1.84f, 0.05f), 9); Transform fr = new GameObject("Marco").transform; fr.SetParent(g, false); Poner(fr, p.Save("MarcoParada"), PropMat(), true); return true;
    }

    // ------------------------------------------------------------------ los puestos cerrados

    private static void PuestosTapados(Transform feria)
    {
        Transform go = feria.Find("CalleSigue/Cosas"); if (go == null) return; var f = go.GetComponent<MeshFilter>(); var found = new List<(Vector3 at, bool green)>();
        for (int i = 0; i < 6; i++) foreach (float z in new[] { 5f, -2f })
        {
            Vector3 c = new Vector3(56f + i * 3.4f, 0f, z); bool any = false, green = false;
            Recortar(f, (a, b, d, uv) =>
            {
                int k = Celda(uv); if (k != 10 && k != 4 && k != 11 && k != 7 || !new[] { a, b, d }.All(p => Mathf.Abs(p.x - c.x) < 1.98f && Mathf.Abs(p.z - c.z) < 1.06f && p.y < 2.12f)) return false;
                if (k == 10 || k == 4) { any = true; green = k == 4; } return true;
            });
            if (any) found.Add((c, green));
        }
        if (found.Count == 0) return; Transform old = feria.Find("CalleSigue/PuestosTapados"); if (old != null) Object.DestroyImmediate(old.gameObject); Transform g = new GameObject("PuestosTapados").transform; g.SetParent(feria.Find("CalleSigue"), false);
        Material blue = Lona("LonaAzul", new Color(0.13f, 0.27f, 0.50f), 0.28f, 0.55f), dark = Lona("LonaVerde", new Color(0.17f, 0.28f, 0.18f), 0.24f, 0.5f); var rng = new System.Random(9204); int n = 0;
        foreach (var q in found)
        {
            string model = n % 2 == 0 ? "PuestoTapadoA" : "PuestoTapadoB"; Transform t = new GameObject("Puesto" + n++).transform; t.SetParent(g, false); t.position = q.at; t.rotation = Quaternion.Euler(0f, (q.at.z > 1.5f ? 180f : 0f) + (float)rng.NextDouble() * 5f - 2.5f, 0f); t.localScale = new Vector3(0.90f, 1f, 1f);
            Transform r = new GameObject("Soga").transform; r.SetParent(t, false); Poner(t, Parte(VehMesh, model), q.green ? dark : blue, true); Poner(r, Parte(VehMesh, model, model + "_Soga"), PropMat(), false);
        }
    }

    // ------------------------------------------------------------------ la calle, en tramos

    /// <summary>Parte una malla larga en pedazos de 14 m (hijos "Tramo..."). La original queda apagada: de ella salen los pedazos la proxima vez.</summary>
    private static int Tramos(Transform t)
    {
        if (t == null) return 0; Mesh m = t.GetComponent<MeshFilter>().sharedMesh; var parts = t.Cast<Transform>().Where(q => q.name.StartsWith("Tramo")).ToList();
        if (parts.Count > 0 && parts.Sum(q => q.GetComponent<MeshFilter>().sharedMesh.triangles.Length) == m.triangles.Length) return parts.Count;      // ya estan, con su luz horneada
        foreach (Transform c in parts) Object.DestroyImmediate(c.gameObject);
        var r = t.GetComponent<MeshRenderer>(); Vector3[] v = m.vertices, n = m.normals; Vector2[] u = m.uv; var metros = new List<Vector2>(); m.GetUVs(3, metros); int[] tri = m.triangles; var groups = new SortedDictionary<int, List<int>>();
        for (int i = 0; i < tri.Length; i += 3)
        {
            float x = t.TransformPoint((v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3f).x; int k = x < FeriaZone.xMin ? -1 : x > FeriaZone.xMax ? 99 : Mathf.FloorToInt((x - FeriaZone.xMin) / 14f);
            if (!groups.TryGetValue(k, out List<int> l)) groups[k] = l = new List<int>(); l.Add(tri[i]); l.Add(tri[i + 1]); l.Add(tri[i + 2]);
        }
        foreach (var g in groups)
        {
            var map = new Dictionary<int, int>(); var order = new List<int>(); int[] q = g.Value.Select(i => { if (!map.TryGetValue(i, out int j)) { map[i] = j = order.Count; order.Add(i); } return j; }).ToArray();
            var p = new Mesh { name = t.parent.name + "_" + t.name + "_T" + g.Key, indexFormat = IndexFormat.UInt32 }; p.SetVertices(order.Select(i => v[i]).ToList()); p.SetNormals(order.Select(i => n[i]).ToList()); p.SetUVs(0, order.Select(i => u[i]).ToList()); if (metros.Count > 0) p.SetUVs(3, order.Select(i => metros[i]).ToList()); p.SetTriangles(q, 0); p.RecalculateTangents(); p.RecalculateBounds();
            Transform c = new GameObject("Tramo" + g.Key).transform; c.SetParent(t, false); Poner(c, p, r.sharedMaterial, r.shadowCastingMode != ShadowCastingMode.Off);
        }
        r.enabled = false; EditorUtility.SetDirty(r); return groups.Count;
    }

    // ------------------------------------------------------------------ lo que titilaba

    /// <summary>Dos caras en el mismo plano se pelean por el mismo pixel y titilan al caminar. Se separa una de la otra un par de centimetros.</summary>
    private static void Titileos(Transform feria)
    {
        // La tierra de los canteros estaba justo a la altura del borde.
        foreach (MeshFilter f in feria.Find("Vereda/Cosas").GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh m = f.sharedMesh; if (m == null || !m.isReadable) continue; Vector3[] v = m.vertices; Vector2[] u = m.uv; bool change = false;
            for (int i = 0; i < v.Length; i++) if (Celda(u[i]) == 8 && Mathf.Abs(v[i].y - 0.50f) < 0.004f && Mathf.Abs(v[i].z + 4.9f) < 0.52f) { v[i].y = 0.518f; change = true; }
            if (!change) continue; m.vertices = v; EditorUtility.SetDirty(m); string path = AssetDatabase.GetAssetPath(m); if (!string.IsNullOrEmpty(path)) AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
        }
        // La punta de las paredes del callejon, con el frente de los edificios de al lado.
        foreach (string n in new[] { "ParedOeste", "ParedEste" }) { Transform w = feria.Find("Callejon/" + n + "/PlantaBaja"); if (w == null) continue; float z = w.GetComponent<Renderer>().bounds.min.z; if (z < 12.01f) { w.position += Vector3.forward * (12.025f - z); EditorUtility.SetDirty(w); } }
    }

    // ------------------------------------------------------------------ lo que se atravesaba

    /// <summary>
    /// Recorre la feria como el jugador: primero marca (en una grilla de 25 cm) hasta donde se puede caminar; despues mira que cosas
    /// dibujadas entre las rodillas y el pecho caen adentro de ese lugar. Si se puede caminar por donde hay algo, a ese algo le falta
    /// un collider: junta los puntos vecinos y le pone una caja.
    /// </summary>
    private static int Choques(Transform feria)
    {
        Transform old = feria.Find("Topes"); if (old != null) Object.DestroyImmediate(old.gameObject); Transform g = new GameObject("Topes").transform; g.SetParent(feria, false); Physics.SyncTransforms(); Transform player = GameObject.Find("Player").transform;
        const float S = 0.25f; float x0 = FeriaZone.xMin, z0 = -20f; int w = (int)((62f - x0) / S), h = (int)(44f / S); bool Movil(Component c) => c.transform.IsChildOf(player) || c.GetComponentInParent<PersonRig>() != null || c.GetComponentInParent<CatRig>() != null || c.GetComponentInParent<TrafficCar>() != null;
        var free = new bool[w, h]; var hits = new Collider[24];
        for (int i = 0; i < w; i++) for (int j = 0; j < h; j++)
        {
            var p = new Vector3(x0 + i * S, 0.45f, z0 + j * S); int n = Physics.OverlapCapsuleNonAlloc(p, p + Vector3.up, 0.28f, hits, ~0, QueryTriggerInteraction.Ignore); bool ok = Physics.Raycast(p, Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore); for (int k = 0; k < n && ok; k++) if (!Movil(hits[k])) ok = false; free[i, j] = ok;
        }
        var reach = new bool[w, h]; var todo = new Queue<Vector2Int>(); var start = new Vector2Int((int)((-60f - x0) / S), (int)((2f - z0) / S)); reach[start.x, start.y] = true; todo.Enqueue(start);
        while (todo.Count > 0) { Vector2Int c = todo.Dequeue(); foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { Vector2Int q = c + d; if (q.x < 0 || q.y < 0 || q.x >= w || q.y >= h || reach[q.x, q.y] || !free[q.x, q.y]) continue; reach[q.x, q.y] = true; todo.Enqueue(q); } }

        int made = 0;
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || Movil(r) || r.name.StartsWith("Cara") || r.name.StartsWith("GatoBuscado") || r.bounds.min.y > 1.4f || r.bounds.max.y < 0.35f) continue; Mesh m = r.GetComponent<MeshFilter>().sharedMesh; if (m == null || !m.isReadable) continue;
            Vector3[] v = m.vertices; int[] t = m.triangles; Matrix4x4 k = r.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) v[i] = k.MultiplyPoint3x4(v[i]); var groups = new List<Bounds>();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]] - a, c = v[t[i + 2]] - a; float l = Mathf.Max(b.magnitude, Mathf.Max(c.magnitude, (c - b).magnitude)); if (l < 0.06f) continue; int n = Mathf.Clamp((int)(l / 0.2f), 1, 60);
                for (int e = 0; e <= n; e++) for (int o = 0; o <= n - e; o++)
                {
                    Vector3 p = a + b * (e / (float)n) + c * (o / (float)n); if (p.y < 0.35f || p.y > 1.45f) continue; int gi = Mathf.RoundToInt((p.x - x0) / S), gj = Mathf.RoundToInt((p.z - z0) / S); if (gi < 0 || gj < 0 || gi >= w || gj >= h || !reach[gi, gj]) continue;
                    int at = groups.FindIndex(q => q.SqrDistance(p) < 0.09f); if (at < 0) groups.Add(new Bounds(p, Vector3.zero)); else { Bounds q = groups[at]; q.Encapsulate(p); groups[at] = q; }
                }
            }
            for (int i = 0; i < groups.Count; i++) for (int j = groups.Count - 1; j > i; j--) { Bounds q = groups[i]; q.Expand(0.25f); if (q.Intersects(groups[j])) { q = groups[i]; q.Encapsulate(groups[j]); groups[i] = q; groups.RemoveAt(j); j = groups.Count; } }
            foreach (Bounds b in groups)
            {
                Vector3 s = b.size; if (s.x > 4f || s.z > 4f || Mathf.Max(s.x, s.z) < 0.03f) continue; float top = Mathf.Max(b.max.y, 0.8f); var c = new GameObject("Tope_" + r.transform.parent.name).AddComponent<BoxCollider>(); c.transform.SetParent(g, false);
                c.transform.position = new Vector3(b.center.x, top * 0.5f, b.center.z); c.size = new Vector3(Mathf.Max(s.x, 0.12f), top, Mathf.Max(s.z, 0.12f)); made++;
            }
        }
        return made;
    }
}
