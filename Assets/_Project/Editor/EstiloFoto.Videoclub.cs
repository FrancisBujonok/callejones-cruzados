using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Prueba de estilo "foto": un videoclub en el borde de la feria, al anochecer.
///
/// Menu: Callejones > Prueba de estilo foto. "1. Armar" hace la escena; "2" y "3. Hornear la luz" calculan las sombras
/// (la 2 es un borrador rapido). Es una escena aparte (PruebaVideoclub): no toca la feria, los callejones ni el edificio.
///
/// El nombre del local, 彼岸 ("la otra orilla"), es la contracara de 迷津, el vado donde uno se pierde.
/// Todas las tapas son fotos de lugares del juego. La tele muestra el local en vivo, vacio.
/// Medidas: x a la derecha, z hacia el fondo, el pasillo en x 0.
/// </summary>
public static partial class EstiloFoto
{
    private const string ScenePath = Root + "/Scenes/PruebaVideoclub.unity";
    private static System.Random dice;
    private static float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);

    [MenuItem("Callejones/Prueba de estilo foto/1. Armar el videoclub")]
    public static void BuildVideoStore()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        dice = new System.Random(44); papers.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Transform world = new GameObject("Videoclub").transform;
        Shell(world); Entrance(world); Shelves(world); Counter(world); Hanging(world); Outside(world);
        Lights(world); Crowd(world); CameraAndPlayer(world); Sounds(world); Atmosphere(world);
        EnsureFolder(Root + "/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        SaveOwn();
        Debug.Log("[Foto] Videoclub armado. Falta hornear la luz (menu 2).");
    }

    // ================================================================== el local

    private static void Shell(Transform w)
    {
        Material floor = Shiny("Piso", Tex("Piso"), new Color(0.88f, 0.92f, 0.92f, 1f), 0.72f, false, true);
        Material slat = Surface("Ranurado", "Ranurado"), wall = Surface("Revoque", "Revoque"), tin = Surface("Chapa", "Chapa", 0.12f, 0.4f);
        Material green = Surface("Verde", "Pintado_Verde", 0.10f, 0.45f), grey = Surface("Gris", "Pintado_Gris", 0.08f, 0.4f), wood = Surface("Madera", "Madera");

        var f = new Piece(3.4f); f.Metric(new Vector3(0f, 0f, 3.2f), Vector3.right * 6f, Vector3.forward * 8.4f); Commit(w, "Piso", f, floor, true, 1.6f);

        var s = new Piece(1.2f);                                                     // las paredes con ranuras
        s.Metric(new Vector3(-4.2f, 1.35f, 3.2f), Vector3.back * -4.6f, Vector3.up * 1.35f);
        s.Metric(new Vector3(4.5f, 1.35f, 3.6f), Vector3.back * 5.4f, Vector3.up * 1.35f);
        Commit(w, "ParedesRanuradas", s, slat, true, 1f);

        var g = new Piece(3f);                                                       // revoque: arriba, el fondo y afuera
        g.Box(new Vector3(-4.6f, 0f, -1.6f), new Vector3(-4.21f, 3.5f, 8.2f)); g.Box(new Vector3(4.51f, 0f, -2.2f), new Vector3(4.9f, 4.1f, 9.4f));
        g.Box(new Vector3(-6f, 0f, 11.2f), new Vector3(6f, 3.6f, 11.6f)); g.Box(new Vector3(-6f, 0f, 8.2f), new Vector3(-4.2f, 3.5f, 8.5f)); g.Box(new Vector3(-6f, 0f, 8.5f), new Vector3(-5.7f, 3.3f, 11.2f));
        g.Box(new Vector3(4.9f, 0f, 9.1f), new Vector3(6f, 3.7f, 9.4f)); g.Box(new Vector3(5.7f, 0f, 9.4f), new Vector3(6f, 3.6f, 11.2f));
        g.Box(new Vector3(-6f, 0f, -4.9f), new Vector3(-4.6f, 3.4f, -4.6f)); g.Box(new Vector3(-6f, 0f, -4.6f), new Vector3(-5.7f, 3.4f, -1.6f)); g.Box(new Vector3(5.6f, 0f, -4.9f), new Vector3(5.9f, 4f, -2.2f)); g.Box(new Vector3(-6f, 0f, -5.2f), new Vector3(6f, 3.2f, -4.9f));
        Commit(w, "Revoque", g, wall, true, 0.7f);

        var v = new Piece(1f);                                                       // vigas y columnas verdes
        v.Box(new Vector3(-4.21f, 2.7f, -1.6f), new Vector3(-4.05f, 2.98f, 8.2f)); v.Box(new Vector3(4.34f, 3.22f, -2.2f), new Vector3(4.51f, 3.52f, 9.4f));
        foreach (Vector3 c in new[] { new Vector3(2.92f, 0f, 3.75f), new Vector3(2.92f, 0f, 8.6f), new Vector3(-3.0f, 0f, 7.9f), new Vector3(2.92f, 0f, -2.1f), new Vector3(-3.0f, 0f, -1.55f) }) v.Box(c + new Vector3(-0.07f, 0f, -0.07f), c + new Vector3(0.07f, c.x > 0f ? 3.18f : 2.92f, 0.07f));
        v.Box(new Vector3(2.85f, 3.08f, -2.2f), new Vector3(2.99f, 3.22f, 9.4f)); v.Box(new Vector3(-3.07f, 2.80f, -1.6f), new Vector3(-2.93f, 2.94f, 8.2f)); v.Box(new Vector3(-6f, 2.72f, 11.05f), new Vector3(6f, 2.96f, 11.2f));
        Commit(w, "VigasVerdes", v, green, true, 0.8f);

        var c1 = new Piece(2.4f);                                                    // los aleros de chapa, con su caida
        c1.Corrugated(new Vector3(-4.7f, 3.52f, -1.9f), new Vector3(2.15f, -0.52f, 0f), Vector3.forward * 10.3f); c1.Corrugated(new Vector3(5.0f, 4.02f, -2.4f), new Vector3(-2.5f, -0.72f, 0f), Vector3.forward * 12f);
        c1.Corrugated(new Vector3(-6f, 3.75f, 11.6f), new Vector3(0f, -0.42f, -1.7f), Vector3.right * 12f);
        Commit(w, "Aleros", c1, tin, false, 0.7f);

        var b = new Piece(1.2f);                                                     // tirantes de madera
        for (float z = -1.2f; z < 8.3f; z += 1.35f) b.Box(new Vector3(-3.62f, 3.17f, z), new Vector3(1.95f, 0.09f, 0.06f), Quaternion.Euler(0f, 0f, -13.6f));
        for (float z = -1.8f; z < 9.4f; z += 1.35f) b.Box(new Vector3(3.76f, 3.58f, z), new Vector3(2.35f, 0.09f, 0.06f), Quaternion.Euler(0f, 0f, 16.1f));
        Commit(w, "Tirantes", b, wood, false, 0.6f);

        // la puerta del fondo y la del deposito
        var d = new Piece(1f); d.Box(new Vector3(-0.55f, 0f, 11.12f), new Vector3(0.45f, 2.1f, 11.19f)); d.Box(new Vector3(4.42f, 0f, 3.35f), new Vector3(4.5f, 2.1f, 4.3f)); Commit(w, "Puertas", d, grey, true, 0.8f);
        var knob = new Piece(1f); knob.Box(new Vector3(0.28f, 1.0f, 11.07f), new Vector3(0.36f, 1.05f, 11.12f)); knob.Box(new Vector3(4.37f, 1.0f, 3.45f), new Vector3(4.42f, 1.05f, 3.53f)); Commit(w, "Picaportes", knob, PhotoMat("Metal", null, new Color(0.45f, 0.44f, 0.42f), 0.5f, 0.7f), false, 0.3f);
    }

    /// <summary>La pared por donde se entra: persiana de chapa a medio bajar, cartel, afiches y lo que sobra del dia.</summary>
    private static void Entrance(Transform w)
    {
        Transform g = new GameObject("Entrada").transform; g.SetParent(w, false);
        Material green = Surface("Verde", "Pintado_Verde", 0.10f, 0.45f), tin = Surface("Chapa", "Chapa", 0.12f, 0.4f); const float Z = -4.9f;
        var s = new Piece(2f); s.Corrugated(new Vector3(-1.5f, 0.02f, Z + 0.05f), Vector3.right * 3f, Vector3.up * 2.42f, 0.11f, 0.02f); Commit(g, "Persiana", s, tin, true, 0.8f);
        var f = new Piece(1f); f.Box(new Vector3(-1.64f, 0f, Z), new Vector3(-1.5f, 2.56f, Z + 0.12f)); f.Box(new Vector3(1.5f, 0f, Z), new Vector3(1.64f, 2.56f, Z + 0.12f)); f.Box(new Vector3(-1.64f, 2.42f, Z), new Vector3(1.64f, 2.62f, Z + 0.24f)); f.Box(new Vector3(-6f, 3.08f, Z), new Vector3(6f, 3.24f, Z + 0.14f)); Commit(g, "MarcoPersiana", f, green, true, 0.8f);
        Sign(g, "Cartel_Local", new Vector3(0f, 2.86f, Z + 0.17f), new Vector2(2.4f, 0.41f), Vector3.forward, 0.5f);
        Sign(g, "Cartel_Devolucion", new Vector3(2.45f, 1.62f, Z + 0.03f), new Vector2(0.9f, 0.28f), Vector3.forward); Sign(g, "Cartel_Oferta", new Vector3(-2.35f, 1.5f, Z + 0.03f), new Vector2(0.7f, 0.21f), Vector3.forward, 0f, -2f);
        var eave = new Piece(2.4f); eave.Corrugated(new Vector3(-6f, 3.62f, -5.2f), new Vector3(0f, -0.30f, 1.25f), Vector3.right * 12f); Commit(g, "AleroEntrada", eave, tin, false, 0.7f);
        Model(g, "Cajon", new Vector3(2.35f, 0f, -4.45f), 85f, 1f, true); Model(g, "CajaCarton", new Vector3(2.9f, 0f, -4.4f), 20f, 1f, true, 1.2f); Model(g, "CajaRota", new Vector3(-2.4f, 0f, -4.35f), -65f, 1f, true, 1.2f); Model(g, "SillaMonobloc", new Vector3(-3.4f, 0f, -4.2f), -60f, 1f, true); Model(g, "TeleTubo", new Vector3(3.75f, 0f, -4.35f), -70f, 1f, true);
    }

    // ================================================================== los estantes

    private static Rect CoverUV(int i) { i %= 70; return new Rect((i % 10 * 204 + 5) / 2048f, 1f - (i / 10 * 292 + 293) / 2048f, 202f / 2048f, 290f / 2048f); }
    private static Rect SpineUV(int i) => new Rect((i % 70 * 29 + 9.5f) / 2048f, 0.002f, 28f / 2048f, 0.996f);
    private static readonly Rect Dark = new Rect(2040f / 2048f, 0.5f, 0.001f, 0.001f);

    /// <summary>Las cajas de una pared: tapas y lomos van en dos mallas, y cada fila tiene su franja en la luz horneada.</summary>
    private class Cases
    {
        public readonly Piece covers = new Piece(), spines = new Piece();
        private readonly List<System.Action<int>> strips = new List<System.Action<int>>();
        public float length;

        public void Row(Vector3 start, Vector3 along, Vector3 facing, float len, bool faceOut, float thick = 0.0145f, float fill = 1f, float lean = 0f)
        {
            Vector3 a = along.normalized, f = facing.normalized; int c0 = covers.v.Count, s0 = spines.v.Count; float x = 0f; int film = dice.Next(70), left = 0; float h = 0.19f, depth = 0.135f;
            while (x < len)
            {
                if (left-- <= 0) { film = dice.Next(70); left = faceOut ? 0 : dice.Next(1, 7); if (dice.NextDouble() > fill) { x += faceOut ? 0.15f : R(0.03f, 0.16f); continue; } }
                if (faceOut)
                {
                    Quaternion q = Quaternion.LookRotation(-f, Vector3.up) * Quaternion.Euler(-lean + R(-1.5f, 1.5f), R(-2f, 2f), 0f); Vector3 c = start + a * (x + 0.07f) + Vector3.up * h * 0.5f + f * R(-0.004f, 0.006f);
                    Vector3 r = q * Vector3.right * depth * 0.5f, u = q * Vector3.up * h * 0.5f, k = q * Vector3.back * thick * 0.5f;
                    covers.Quad(c + k, r, u, CoverUV(film)); spines.Quad(c + r, -k, u, SpineUV(film)); spines.Quad(c - r, k, u, SpineUV(film)); spines.Quad(c + u, r, -k, Dark); x += 0.148f;
                }
                else
                {
                    float tilt = dice.NextDouble() < 0.05 ? R(4f, 11f) : R(-0.6f, 0.6f); Quaternion q = Quaternion.AngleAxis(tilt, f) * Quaternion.LookRotation(-f, Vector3.up); Vector3 c = start + a * (x + thick * 0.5f) + Vector3.up * h * 0.5f + f * (R(-0.010f, 0.004f) - depth * 0.5f);
                    Vector3 r = q * Vector3.right * thick * 0.49f, u = q * Vector3.up * h * 0.5f, k = q * Vector3.back * depth * 0.5f;
                    spines.Quad(c + k, r, u, SpineUV(film)); covers.Quad(c + r, -k, u, CoverUV(film)); covers.Quad(c - r, k, u, CoverUV(film)); spines.Quad(c + u, r, -k, Dark); x += thick + (Mathf.Abs(tilt) > 3f ? 0.02f : 0.0004f);
                }
            }
            length = Mathf.Max(length, len + 0.2f); Vector3 o = start;
            strips.Add(n => { Strip(covers, c0, n, o, a, f); Strip(spines, s0, n, o, a, f); }); ends.Add(new Vector2Int(covers.v.Count, spines.v.Count));
        }

        private readonly List<Vector2Int> ends = new List<Vector2Int>();
        private int index;

        /// <summary>UV de la luz: se proyecta la fila de frente en una franja. Alcanza: la luz cambia de a poco.</summary>
        private void Strip(Piece p, int from, int count, Vector3 o, Vector3 a, Vector3 f)
        {
            int to = p == covers ? ends[index].x : ends[index].y; float y0 = (index + 0.1f) / count, dy = 0.8f / count;
            for (int i = from; i < to; i++) { Vector3 d = p.v[i] - o; p.uv2.Add(new Vector2(0.01f + 0.98f * Mathf.Clamp01((Vector3.Dot(d, a) + 0.05f) / length), y0 + dy * Mathf.Clamp01((d.y + 0.02f - Vector3.Dot(d, f) * 0.15f) / 0.26f))); }
        }

        /// <summary>Cajas sueltas (pilas, vitrinas): la luz horneada con UV automaticas.</summary>
        public void CommitLoose(Transform w, string name)
        {
            EstiloFoto.Commit(w, name + "_Tapas", covers, Print("Tapas", "Tapas", 0.16f), false, 0.5f); EstiloFoto.Commit(w, name + "_Lomos", spines, Print("Lomos", "Lomos", 0.16f), false, 0.25f);
        }

        public void Commit(Transform w, string name)
        {
            for (index = 0; index < strips.Count; index++) strips[index](strips.Count);
            EstiloFoto.Commit(w, name + "_Tapas", covers, Print("Tapas", "Tapas", 0.16f), false, 0.55f); EstiloFoto.Commit(w, name + "_Lomos", spines, Print("Lomos", "Lomos", 0.16f), false, 0.55f);
        }
    }

    private static void Shelves(Transform w)
    {
        Material board = Surface("Laminado", "Laminado", 0.10f, 0.45f), grey = Surface("Gris", "Pintado_Gris", 0.08f, 0.4f);
        var b = new Piece(1.5f); var k = new Piece(1f); var price = new Piece(); var lip = new Piece(1.5f);   // lip: los bordes. Son finos, asi que llevan mas puntos de luz por metro (si no, salen negros)
        void Board(Vector3 min, Vector3 max) => b.Box(min, max);
        void Prices(Vector3 from, Vector3 along, Vector3 facing, float len) { for (float x = R(0.1f, 0.4f); x < len; x += R(0.35f, 0.8f)) { int i = dice.Next(16); price.Quad(from + along * x + facing * 0.004f, Vector3.Cross(facing, Vector3.up) * 0.032f, Vector3.up * 0.016f, new Rect(i % 4 / 4f, i / 4 / 4f, 0.25f, 0.25f)); } }

        // ---- izquierda: cuatro alturas, de la heladera hasta el fondo. Los estantes salen de la pared.
        var L = new Cases(); Vector3 r = Vector3.right, z = Vector3.forward;
        foreach (float y in new[] { 0.42f, 0.86f, 1.30f })
        {
            float dep = y < 0.5f ? 0.42f : 0.30f; Board(new Vector3(-4.2f, y - 0.03f, -0.35f), new Vector3(-4.2f + dep, y, 5.6f)); lip.Box(new Vector3(-4.2f + dep, y - 0.055f, -0.35f), new Vector3(-4.2f + dep + 0.016f, y + 0.014f, 5.6f));
            Prices(new Vector3(-4.2f + dep + 0.016f, y - 0.020f, -0.3f), z, r, 5.6f);
            for (float s = 0.1f; s < 5.6f; s += 1.2f) k.Box(new Vector3(-4.2f, y - 0.16f, s), new Vector3(-4.2f + dep * 0.8f, y - 0.03f, s + 0.02f));
            L.Row(new Vector3(-4.2f + dep - 0.02f, y, -0.3f), z, r, 5.8f, false, y > 1f ? 0.0145f : 0.026f, 0.93f);
        }
        foreach (float y in new[] { 1.72f, 2.03f }) { L.Row(new Vector3(-4.13f, y, y < 1.8f ? 0.1f : 0.9f), z, r, y < 1.8f ? 5.2f : 3.4f, true, 0.0145f, 0.86f, 7f); b.Box(new Vector3(-4.2f, y - 0.012f, y < 1.8f ? 0.1f : 0.9f), new Vector3(-4.06f, y, y < 1.8f ? 5.4f : 4.4f)); lip.Box(new Vector3(-4.06f, y - 0.030f, y < 1.8f ? 0.1f : 0.9f), new Vector3(-4.046f, y + 0.012f, y < 1.8f ? 5.4f : 4.4f)); }
        L.Commit(w, "EstantesIzq");

        // ---- derecha, atras del mostrador: arriba de frente, abajo de lomo
        var D = new Cases(); Vector3 l = Vector3.left;
        foreach (float y in new[] { 0.35f, 0.66f, 0.97f, 1.28f, 1.59f, 1.90f })
            foreach (Vector2 span in new[] { new Vector2(-1.9f, 3.2f), new Vector2(4.45f, 8.9f) })
            {
                Board(new Vector3(4.18f, y - 0.025f, span.x), new Vector3(4.5f, y, span.y)); lip.Box(new Vector3(4.164f, y - 0.045f, span.x), new Vector3(4.18f, y + 0.012f, span.y)); bool face = y > 1.5f || (y > 1.2f && span.x > 0f);
                Prices(new Vector3(4.164f, y - 0.017f, span.x + 0.1f), z, l, span.y - span.x - 0.2f);
                D.Row(new Vector3(face ? 4.24f : 4.20f, y, span.x + 0.05f), z, l, span.y - span.x - 0.15f, face, y < 0.7f ? 0.026f : 0.0145f, 0.95f, 9f);
            }
        foreach (float s in new[] { -1.9f, 0.65f, 3.2f, 4.43f, 6.65f, 8.9f }) lip.Box(new Vector3(4.17f, 0f, s - 0.016f), new Vector3(4.5f, 2.20f, s + 0.016f)); foreach (Vector2 span in new[] { new Vector2(-1.9f, 3.2f), new Vector2(4.45f, 8.9f) }) lip.Box(new Vector3(4.15f, 2.20f, span.x), new Vector3(4.5f, 2.225f, span.y));
        D.Commit(w, "EstantesDer");

        // ---- el fondo
        var B = new Cases();
        foreach (float y in new[] { 0.35f, 0.70f, 1.05f, 1.40f, 1.75f, 2.10f })
            foreach (Vector2 span in new[] { new Vector2(-5.4f, -0.9f), new Vector2(0.8f, 5.4f) })
            {
                Board(new Vector3(span.x, y - 0.025f, 10.87f), new Vector3(span.y, y, 11.2f)); lip.Box(new Vector3(span.x, y - 0.045f, 10.855f), new Vector3(span.y, y + 0.012f, 10.87f)); B.Row(new Vector3(span.x + 0.05f, y, 10.90f), r, Vector3.back, span.y - span.x - 0.15f, y > 1.6f, 0.02f, 0.93f, 8f);
            }
        B.Commit(w, "EstantesFondo");

        // ---- una gondola baja a la izquierda, donde se junta la gente
        var G = new Cases();
        foreach (Vector2 g in new[] { new Vector2(5.95f, 7.5f) })
        {
            k.Box(new Vector3(-3.9f, 0f, g.x), new Vector3(-3.1f, 0.12f, g.y)); Board(new Vector3(-3.95f, 0.12f, g.x), new Vector3(-3.05f, 0.16f, g.y)); k.Box(new Vector3(-3.53f, 0.16f, g.x), new Vector3(-3.47f, 1.12f, g.y)); Board(new Vector3(-3.8f, 1.12f, g.x), new Vector3(-3.2f, 1.15f, g.y));
            foreach (float y in new[] { 0.48f, 0.80f }) { Board(new Vector3(-3.85f, y - 0.02f, g.x), new Vector3(-3.15f, y, g.y)); G.Row(new Vector3(-3.17f, y, g.x + 0.03f), z, r, g.y - g.x - 0.1f, false, 0.0145f, 0.95f); }
            G.Row(new Vector3(-3.09f, 0.16f, g.x + 0.03f), z, r, g.y - g.x - 0.1f, false, 0.026f, 0.95f);
        }
        G.Commit(w, "Gondola");
        Commit(w, "Tablas", b, board, true, 1f); Commit(w, "BordesEstantes", lip, board, false, 3f); Commit(w, "Soportes", k, grey, false, 0.5f); Commit(w, "Precios", price, Print("Precios", "Precios"), false, 0.3f, false);
    }

    // ================================================================== el mostrador

    private static void Counter(Transform w)
    {
        Transform g = new GameObject("Mostrador").transform; g.SetParent(w, false);
        var loose = new Cases(); var paper = new Piece(); var stack = new Piece(); const float X = 1.62f, H = 1.02f; float[] zs = { -0.95f, 0.65f, 2.25f, 4.95f, 6.55f };
        foreach (float z in zs)                                                      // el frente de la vitrina mira al pasillo (-X)
        {
            Model(g, "Vitrina", new Vector3(X, 0f, z), 0f, 1.2f, true);
            for (int s = 0; s < 2; s++)                                              // lo que hay adentro
            {
                float y = s == 0 ? 0.222f : 0.570f;
                for (float q = -0.66f; q < 0.68f; q += 0.22f)
                {
                    string m = null; float yaw = R(-14f, 14f), step = 0f; double what = dice.NextDouble();
                    if (z < 0f && what < 0.62 || what < 0.30) { m = new[] { "Videocasetera", "Walkman", "ReproductorVCD", "Filmadora", "Grabador", "GatoSuerte", "Casete", "TelefonoMovil" }[dice.Next(8)]; if (m == "Videocasetera") step = 0.30f; }
                    if (m != null && q + step < 0.75f) { float sc = 1f; Model(g, m, new Vector3(X - 0.06f + R(-0.04f, 0.04f), y + (m == "Videocasetera" ? 0.009f : 0f), z + q + step * 0.5f), yaw, 0.25f, false, sc); q += step; }
                    else { int n = dice.Next(2, 7); int film = dice.Next(70); for (int i = 0; i < n; i++) Lying(loose, new Vector3(X - 0.05f + R(-0.01f, 0.01f), y + 0.0075f + i * 0.015f, z + q), yaw + R(-3f, 3f), film + (i % 3 == 0 ? dice.Next(3) : 0)); }
                }
                for (int i = 0; i < 4; i++) { int p = dice.Next(16); paper.Quad(new Vector3(X - 0.255f, y + 0.022f, z - 0.6f + i * 0.4f + R(-0.08f, 0.08f)), Vector3.back * 0.045f, new Vector3(0.012f, 0.02f, 0f), new Rect(p % 4 / 4f, p / 4 / 4f, 0.25f, 0.25f)); }
            }
        }
        // arriba: la tele, las cajas registradoras y lo que se va juntando
        GameObject tv = Model(g, "TeleVieja", new Vector3(X + 0.06f, H, -0.62f), -46f, 1f, true); Renderer tube = Tube(tv, new Vector3(-0.196f, 0.26f, 0.0725f), 0.35f, 0.275f, 0.024f);
        Model(g, "Videocasetera", new Vector3(X + 0.08f, H + 0.009f, 0.10f), 8f, 1f); Model(g, "GatoSuerte", new Vector3(X - 0.02f, H, 0.42f), 22f, 1f);
        Model(g, "Registradora", new Vector3(X + 0.05f, H, 2.45f), 176f, 1.2f); Model(g, "Proyector", new Vector3(X + 0.04f, H, 7.12f), -20f, 1f); Model(g, "CajaAntigua", new Vector3(-3.5f, 1.15f, 7.05f), 172f, 1f); Model(g, "TeleChica", new Vector3(-3.5f, 1.15f, 6.32f), 160f, 1f); Model(g, "Registradora", new Vector3(X + 0.05f, H, 5.55f), 184f, 1.2f);
        Model(g, "BolsaNylon", new Vector3(X - 0.04f, H, 1.55f), -12f, 1.2f); Model(g, "Radiocasetera", new Vector3(X + 0.10f, H, 6.62f), -10f, 1f); Model(g, "CajaCarton", new Vector3(X + 0.06f, H, 4.5f), 78f, 1f); Model(g, "BolsaNylon", new Vector3(X, H, 6.15f), 160f, 1f, false, 0.92f);
        for (int i = 0; i < 9; i++) Lying(loose, new Vector3(X + 0.10f + R(-0.012f, 0.012f), H + 0.0075f + i * 0.0148f, 1.10f), 4f + R(-6f, 6f), 11 + i * 3); for (int i = 0; i < 6; i++) Lying(loose, new Vector3(X - 0.10f + R(-0.01f, 0.01f), H + 0.0075f + i * 0.0148f, 1.98f), -10f + R(-5f, 5f), 40 + i); for (int i = 0; i < 12; i++) Lying(loose, new Vector3(X + 0.02f + R(-0.012f, 0.012f), H + 0.0075f + i * 0.0148f, 5.05f), 90f + R(-5f, 5f), 22 + i * 5);
        void Mag(float x, float z, float yaw, int i) { Quaternion q = Quaternion.Euler(0f, yaw, 0f); paper2.Quad(new Vector3(x, H + 0.0035f + paper2.v.Count * 0.0002f, z), q * Vector3.right * 0.105f, q * Vector3.forward * 0.14f, new Rect(i % 4 / 4f, i / 4 % 2 / 2f, 0.25f, 0.5f)); }
        paper2 = new Piece(); for (int i = 0; i < 9; i++) Mag(X - 0.17f + R(-0.03f, 0.05f) + (i % 3) * 0.10f, -1.62f + i * 0.085f, 88f + R(-26f, 26f), i); for (int i = 0; i < 6; i++) Mag(X - 0.17f + R(-0.02f, 0.03f), -0.2f + i * 0.13f, 90f + R(-14f, 14f), i + 3); Mag(X - 0.13f, 0.78f, 95f, 3); Mag(X - 0.10f, 2.02f, 70f, 6); Mag(X - 0.16f, 2.86f, 104f, 1); Mag(X - 0.13f, 6.42f, 88f, 4); Mag(X - 0.12f, 7.10f, 96f, 7);
        Commit(g, "PreciosVitrina", paper, Print("Precios", "Precios"), false, 0.3f, false); Commit(g, "Revistas", paper2, Print("Revistas", "Revistas", 0.2f), false, 1f, false);

        // en el piso
        Model(g, "Canasto", new Vector3(-3.05f, 0f, -0.55f), 62f, 1.2f); for (int i = 0; i < 5; i++) Model(g, "Canasto", new Vector3(-1.85f + R(-0.012f, 0.012f), i * 0.09f, -0.75f + R(-0.012f, 0.012f)), 24f + R(-4f, 4f), i == 4 ? 1.2f : 0.3f, i == 0, 1.25f); Model(g, "CajaRota", new Vector3(3.6f, 0f, 1.2f), 14f, 1f); Model(g, "CajaRota", new Vector3(3.75f, 0f, 6.9f), -30f, 1f); Model(g, "CajaRota", new Vector3(-4.6f, 0f, 9.2f), 40f, 1f, false, 1.2f); Model(g, "CajaCarton", new Vector3(-4.65f, 0f, 9.8f), 70f, 1f, false, 1.3f);
        Model(g, "Cajon", new Vector3(-3.35f, 0f, 0.35f), 96f, 1.2f, true); Model(g, "Cajon", new Vector3(0.95f, 0f, -1.35f), 12f, 1.2f, true); Model(g, "Cajon", new Vector3(0.97f, 0.266f, -1.33f), -4f, 1.2f); Model(g, "SillaMonobloc", new Vector3(3.3f, 0f, -0.6f), 40f, 1f, true); Model(g, "SillaMonobloc", new Vector3(-4.9f, 0f, 10.2f), 150f, 1f, true); Model(g, "Matafuego", new Vector3(4.2f, 0f, 3.27f), 0f, 1f);
        foreach (Vector4 c in new[] { new Vector4(-3.35f, 0.03f, 0.35f, 6f), new Vector4(0.97f, 0.296f, -1.33f, -4f) })          // peliculas paradas en los cajones
            for (int k = 0; k < 13; k++) Standing(loose, new Vector3(c.x, c.y, c.z) + Quaternion.Euler(0f, c.w + 90f, 0f) * new Vector3(0f, 0f, -0.19f + k * 0.031f), c.w + 90f + R(-3f, 3f), dice.Next(70));
        Model(g, "HeladeraExhibidora", new Vector3(-3.82f, 0f, -0.95f), 180f, 1.2f, true); Sign(g, "Cartel_Frio", new Vector3(-3.445f, 1.895f, -0.95f), new Vector2(0.62f, 0.155f), Vector3.right, 1.0f);

        loose.CommitLoose(g, "CajasSueltas");

        // la tele: el circuito cerrado
        var eye = new GameObject("CamaraDeSeguridad").AddComponent<Camera>(); eye.transform.SetParent(w, false);
        eye.transform.position = new Vector3(3.55f, 2.92f, 7.6f); Model(g, "CamaraSeguridad", new Vector3(3.80f, 2.86f, 7.95f), 48f, 0.5f); eye.transform.rotation = Quaternion.LookRotation(new Vector3(-0.2f, 0.7f, 0.8f) - eye.transform.position);
        eye.fieldOfView = 72f; eye.nearClipPlane = 0.1f; eye.farClipPlane = 40f; eye.cullingMask = ~(1 << PeopleLayer); eye.depth = -5f;
        var data = eye.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = false;
        var glow = new GameObject("LuzTele").AddComponent<Light>(); glow.transform.SetParent(w, false); glow.transform.position = new Vector3(X - 0.42f, H + 0.3f, -1.1f); glow.color = new Color(0.62f, 0.78f, 1f); glow.intensity = 0.45f; glow.range = 2.2f; glow.shadows = LightShadows.None;
        var circuit = new GameObject("CircuitoCerrado").AddComponent<ClosedCircuit>(); circuit.transform.SetParent(w, false); circuit.Setup(eye, tube, glow);
    }

    private static Piece paper2;

    /// <summary>El cable de la lampara china, colgado de la soga que cruza.</summary>
    private static void wire2(Transform g)
    {
        var p = new Piece(1f); p.Cable(new Vector3(-0.1f, 3.05f, 5.0f), new Vector3(-0.1f, 3.6f, 5.0f), 0f, 0.012f, 2); p.Cable(new Vector3(-2.95f, 2.95f, 4.9f), new Vector3(-0.1f, 3.05f, 5.0f), 0.03f, 0.012f, 8); p.Cable(new Vector3(-0.1f, 3.05f, 5.0f), new Vector3(2.92f, 3.2f, 5.1f), 0.03f, 0.012f, 8);
        Commit(g, "CableLampara", p, PhotoMat("Soga", null, new Color(0.05f, 0.05f, 0.05f), 0.05f, 0.2f), false, 0.1f, false);
    }

    /// <summary>Una caja parada en un cajon, con la tapa a la vista.</summary>
    private static void Standing(Cases c, Vector3 at, float yaw, int film)
    {
        Quaternion q = Quaternion.Euler(R(-14f, -4f), yaw, 0f); Vector3 r = q * Vector3.right * 0.0675f, u = q * Vector3.up * 0.095f, k = q * Vector3.back * 0.0072f, m = at + Vector3.up * 0.095f;
        c.covers.Quad(m + k, r, u, CoverUV(film)); c.covers.Quad(m - k, -r, u, CoverUV(film + 1)); c.spines.Quad(m + u, r, -k, Dark); c.spines.Quad(m + r, -k, u, SpineUV(film)); c.spines.Quad(m - r, k, u, SpineUV(film));
    }

    /// <summary>Una caja acostada, tapa para arriba.</summary>
    private static void Lying(Cases c, Vector3 at, float yaw, int film)
    {
        Quaternion q = Quaternion.Euler(0f, yaw - 90f, 0f); Vector3 r = q * Vector3.right * 0.0675f, u = q * Vector3.forward * 0.095f, k = Vector3.up * 0.0072f; film = Mathf.Abs(film) % 70;
        c.covers.Quad(at + k, r, u, CoverUV(film)); c.spines.Quad(at - r, u * -1f, k, new Rect(SpineUV(film).x, 0f, 0.013f, 0.01f)); c.spines.Quad(at + r, u, k, Dark); c.spines.Quad(at - u, r, k, Dark); c.spines.Quad(at + u, -r, k, Dark);
    }

    // ================================================================== carteles y cosas colgadas

    private static void Sign(Transform g, string tex, Vector3 at, Vector2 size, Vector3 facing, float glow = 0f, float roll = 0f)
    {
        var p = new Piece(); Quaternion q = Quaternion.LookRotation(-facing) * Quaternion.Euler(0f, 0f, roll); p.Quad(at + facing * 0.012f, q * Vector3.right * size.x * 0.5f, q * Vector3.up * size.y * 0.5f, new Rect(0f, 0f, 1f, 1f));
        var e = new Piece(1f); e.Box(at, new Vector3(size.x + 0.02f, size.y + 0.02f, 0.02f), q);
        Texture2D t = Tex(tex, true); Material m = glow > 0f ? Glow(tex + "_Luz", t, Color.white, Color.white, glow * 0.55f, true) : Print(tex, tex, 0.08f);
        string id = tex + "_" + Mathf.RoundToInt(at.x * 10) + "_" + Mathf.RoundToInt(at.z * 10); Commit(g, id, p, m, false, 0.8f, false); Commit(g, id + "_Borde", e, PhotoMat("BordeCartel", null, new Color(0.10f, 0.10f, 0.11f), 0.1f, 0.4f), false, 0.2f);
    }

    private static void Hanging(Transform w)
    {
        Transform g = new GameObject("Carteles").transform; g.SetParent(w, false); Vector3 L = Vector3.right, D = Vector3.left, B = Vector3.back;
        Sign(g, "Cartel_Local", new Vector3(4.30f, 2.66f, 0.75f), new Vector2(4.9f, 0.84f), D, 0.55f); Sign(g, "Cartel_Local", new Vector3(4.30f, 2.66f, 6.7f), new Vector2(4.4f, 0.76f), D, 0.55f);
        Sign(g, "Cartel_Local_B", new Vector3(-4.12f, 2.42f, -0.2f), new Vector2(1.15f, 0.55f), L); Sign(g, "Cartel_Devolucion", new Vector3(4.36f, 2.36f, 3.83f), new Vector2(1.1f, 0.34f), D);
        Sign(g, "Cartel_Estrenos", new Vector3(-3.86f, 1.535f, 0.75f), new Vector2(0.44f, 0.135f), L); Sign(g, "Cartel_Terror", new Vector3(-3.86f, 1.095f, 2.3f), new Vector2(0.44f, 0.135f), L); Sign(g, "Cartel_Drama", new Vector3(-3.86f, 1.535f, 4.2f), new Vector2(0.44f, 0.135f), L); Sign(g, "Cartel_Oferta", new Vector3(-3.86f, 1.095f, 0.2f), new Vector2(0.44f, 0.135f), L);
        Sign(g, "Cartel_Alquiler", new Vector3(-2.9f, 2.55f, 11.05f), new Vector2(1.7f, 0.5f), B); Sign(g, "Cartel_Terror", new Vector3(2.9f, 2.55f, 11.05f), new Vector2(1.7f, 0.5f), B); Sign(g, "Cartel_Local_B", new Vector3(-0.05f, 2.55f, 11.05f), new Vector2(1.5f, 0.7f), B, 0.5f);
        Sign(g, "Cartel_Caja", new Vector3(1.75f, 2.15f, 2.45f), new Vector2(0.34f, 0.34f), D, 0f, 2f);

        // afiches: arriba a la derecha, en la pared izquierda del fondo y en sogas que cruzan el pasillo
        var p = new Piece(); var wire = new Piece(1f); int n = 0; Rect Poster(int i) { i %= 12; return new Rect(i % 4 / 4f + 0.001f, 1f - (i / 4 * 682 + 681) / 2048f, 0.248f, 680f / 2048f); }
        void Put(Vector3 at, Vector3 facing, float height, float roll, float lean, int back = 1) { Quaternion q = Quaternion.LookRotation(-facing) * Quaternion.Euler(lean, 0f, roll); Vector3 r = q * Vector3.right * height * 0.375f, u = q * Vector3.up * height * 0.5f; int i = n++ * 5 + 3; p.Paper(at, r, u, Poster(i), 0.03f); if (back == 1) p.Paper(at - q * Vector3.back * 0.004f, -r, u, Poster(i + 7), 0f); }
        for (int i = 0; i < 8; i++) Put(new Vector3(2.36f + 0.03f * (i % 2), 2.80f + 0.05f * (i % 3 - 1), -1.75f + i * 1.0f), new Vector3(-1f, 0f, -0.55f).normalized, i % 3 == 1 ? 0.84f : 0.96f, R(-3f, 3f), R(2f, 6f));
        for (int i = 0; i < 7; i++) Put(new Vector3(-4.02f, 2.36f - (i > 4 ? 0.28f : 0f), 1.05f + i * 0.92f + 0.4f), L, i % 2 == 0 ? 0.62f : 0.56f, R(-2.5f, 2.5f), 3f, 0);
        wire.Cable(new Vector3(2.36f, 3.27f, -1.9f), new Vector3(2.36f, 3.27f, 6.2f), 0.02f, 0.008f);
        foreach (float z in new[] { 5.6f, 8.4f })
        {
            Vector3 a = new Vector3(-3.0f, 2.92f, z), b = new Vector3(2.92f, 3.15f, z + 0.2f); wire.Cable(a, b, 0.22f, 0.008f);
            for (int i = 0; i < 6; i++) { float k = 0.09f + i * 0.164f; Vector3 q = Vector3.Lerp(a, b, k) + Vector3.down * (0.22f * 4f * k * (1f - k)); float h = z < 7f ? 0.62f : 0.8f; Put(q + Vector3.down * h * 0.5f, B, h, R(-4f, 4f), R(-3f, 5f)); }
        }
        // farolitos y lamparitas cruzando de alero a alero
        var bulbs = new Piece(1f);
        foreach (float z in new[] { 0.6f, 3.4f, 7.0f, 9.8f })
        {
            Vector3 a = new Vector3(-2.95f, 3.0f, z - 0.4f), b = new Vector3(2.9f, 3.28f, z + 0.5f); wire.Cable(a, b, 0.30f, 0.010f);
            for (int i = 0; i < 9; i++) { float k = 0.06f + i * 0.11f; Vector3 q = Vector3.Lerp(a, b, k) + Vector3.down * (0.30f * 4f * k * (1f - k)); if (i % 4 == 2) Model(g, "FarolPapel", q + Vector3.down * 0.56f, R(0f, 90f), 0.6f, false, R(0.85f, 1.05f)); else { wire.Box(q + Vector3.down * 0.03f, new Vector3(0.022f, 0.05f, 0.022f), Quaternion.identity); bulbs.Box(q + Vector3.down * 0.078f, Vector3.one * 0.045f, Quaternion.Euler(R(0f, 90f), 45f, 45f)); } }
        }
        Commit(g, "Afiches", p, Print("Afiches", "Afiches", 0.14f), false, 0.9f); Commit(g, "Sogas", wire, PhotoMat("Soga", null, new Color(0.05f, 0.05f, 0.05f), 0.05f, 0.2f), false, 0.1f, false);
        Commit(g, "Lamparitas", bulbs, Glow("Luz_Calida", null, Color.white, new Color(1f, 0.50f, 0.17f), 1.7f, false), false, 0.2f, false);
        Model(g, "LamparaChina", new Vector3(-0.1f, 3.05f, 5.0f), 20f, 1f, false, 0.8f); wire2(g);
        Model(g, "PezPapel", new Vector3(-0.75f, 2.72f, 3.1f), 68f, 0.8f, false, 1.0f);
    }

    // ================================================================== lo de atras

    private static void Outside(Transform w)
    {
        Transform g = new GameObject("Afuera").transform; g.SetParent(w, false);
        void Card(string name, string tex, Vector3 at, float width, float height, float tint, float yaw = 0f)
        {
            Texture2D t = Tex(tex, true); string path = MatDir + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); EnsureFolder(MatDir); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", Color.white * tint); m.SetFloat("_AlphaClip", 0f); m.DisableKeyword("_ALPHATEST_ON"); Transparent(m); m.renderQueue = 2900 + (name.StartsWith("Arboles") ? 5 : 0); EditorUtility.SetDirty(m);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = name; q.transform.SetParent(g, false); q.transform.SetPositionAndRotation(at + Vector3.up * height * 0.5f, Quaternion.Euler(0f, yaw, 0f)); q.transform.localScale = new Vector3(width, height, 1f); q.GetComponent<Renderer>().sharedMaterial = m; q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        Card("ArbolesFondo", "Arboles", new Vector3(1f, 0.6f, 17f), 24f, 12f, 1f); Card("CiudadFondo", "Ciudad", new Vector3(-4f, -1f, 34f), 58f, 15f, 0.9f); Card("ArbolesIzq", "Arboles", new Vector3(-13f, 0f, 5f), 26f, 13f, 1f, -90f); Card("CiudadDer", "Ciudad", new Vector3(26f, -1f, 4f), 52f, 15f, 0.8f, 90f); Card("CiudadAtras", "Ciudad", new Vector3(0f, -1f, -24f), 52f, 14f, 0.8f, 180f);
    }

    // ================================================================== la luz

    private static Light Lamp(Transform g, string name, LightType type, Vector3 at, Color c, float power, float range, LightmapBakeType bake)
    {
        var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = at; l.type = type; l.color = c; l.intensity = power; l.range = range; l.lightmapBakeType = bake; l.shadows = LightShadows.Soft; return l;
    }

    private static void Lights(Transform w)
    {
        Transform g = new GameObject("Luces").transform; g.SetParent(w, false); Color cold = new Color(1f, 0.985f, 0.94f), warm = new Color(1f, 0.60f, 0.32f); var tubes = new Piece(1f); var cases = new Piece(1f);
        // tubos fluorescentes: luces de area, solo horneadas. Una luz grande da sombras suaves: es medio secreto del look.
        void Tube(Vector3 at, float len, Vector3 along, float power, Vector3 aim)
        {
            Quaternion q = Quaternion.LookRotation(aim, along); tubes.Box(at, new Vector3(0.035f, len, 0.035f), q); cases.Box(at - aim.normalized * 0.035f, new Vector3(0.11f, len + 0.08f, 0.03f), q);
            Light l = Lamp(g, "Tubo", LightType.Rectangle, at + aim.normalized * 0.04f, cold, power, 9f, LightmapBakeType.Baked); l.transform.rotation = q; l.areaSize = new Vector2(0.14f, len);
        }
        foreach (float z in new[] { -0.6f, 1.7f, 5.6f, 7.8f }) Tube(new Vector3(3.25f, 3.12f, z), 1.25f, Vector3.forward, 175f, new Vector3(0.12f, -1f, 0f));
        foreach (float z in new[] { 1.0f, 3.6f, 6.4f }) Tube(new Vector3(-3.15f, 2.76f, z), 1.25f, Vector3.forward, 150f, new Vector3(-0.35f, -1f, 0f));
        foreach (float x in new[] { -3.2f, 2.6f }) Tube(new Vector3(x, 2.98f, 10.45f), 1.3f, Vector3.right, 170f, new Vector3(0f, -1f, 0.35f));
        Tube(new Vector3(0f, 3.02f, -4.45f), 1.3f, Vector3.right, 170f, new Vector3(0f, -1f, -0.25f));
        Commit(g, "Tubos", tubes, Glow("Luz_Tubo", null, Color.white, cold, 3.2f, false), false, 0.1f, false); Commit(g, "Plafones", cases, PhotoMat("Plafon", null, new Color(0.7f, 0.7f, 0.68f), 0.1f, 0.4f), false, 0.1f, false);

        foreach (Vector3 p in new[] { new Vector3(-1.6f, 2.25f, 0.4f), new Vector3(1.1f, 2.4f, 0.8f), new Vector3(-1.4f, 2.25f, 3.3f), new Vector3(1.2f, 2.4f, 3.7f), new Vector3(-0.2f, 2.3f, 7.0f), new Vector3(0.6f, 2.3f, 9.8f) }) Lamp(g, "FarolLuz", LightType.Point, p, warm, 1.5f, 4.5f, LightmapBakeType.Baked).shadowRadius = 0.18f;
        Lamp(g, "LuzHeladera", LightType.Point, new Vector3(-3.35f, 1.1f, -0.95f), new Color(0.80f, 0.94f, 1f), 0.9f, 2.6f, LightmapBakeType.Baked).shadowRadius = 0.25f; Lamp(g, "LuzHeladeraAdentro", LightType.Point, new Vector3(-3.72f, 1.62f, -0.95f), new Color(0.86f, 0.96f, 1f), 0.6f, 1.6f, LightmapBakeType.Baked).shadowRadius = 0.1f;
        foreach (float z in new[] { -0.95f, 0.65f, 2.25f, 4.95f, 6.55f }) Lamp(g, "LuzVitrina", LightType.Point, new Vector3(1.40f, 0.90f, z), new Color(0.92f, 0.98f, 1f), 0.16f, 1.1f, LightmapBakeType.Baked).shadowRadius = 0.1f;

        // tres focos mixtos: la luz que rebota se hornea, pero la directa es en vivo, asi la gente hace sombra
        void Spot(Vector3 at, Vector3 to, float power) { Light l = Lamp(g, "Foco", LightType.Spot, at, cold, power, 8f, LightmapBakeType.Mixed); l.transform.rotation = Quaternion.LookRotation(to - at); l.spotAngle = 118f; l.innerSpotAngle = 50f; l.shadowStrength = 0.75f; }
        Spot(new Vector3(2.05f, 3.05f, 2.2f), new Vector3(0.6f, 0f, 2.4f), 7f); Spot(new Vector3(-2.35f, 2.85f, 2.4f), new Vector3(-2.6f, 0f, 2.6f), 5f); Spot(new Vector3(0.2f, 3.0f, 7.6f), new Vector3(0f, 0f, 7.2f), 5f);

        // sondas: muestras de la luz en el aire. De ahi sacan su color las personas, que no se pueden hornear.
        var probes = new GameObject("SondasDeLuz").AddComponent<LightProbeGroup>(); probes.transform.SetParent(g, false); var at2 = new List<Vector3>();
        for (float x = -3.6f; x <= 4.01f; x += 0.95f) for (float z = -4f; z <= 10.6f; z += 1.1f) foreach (float y in new[] { 0.15f, 1.0f, 1.75f, 2.6f }) if (!(Mathf.Abs(x - 1.62f) < 0.4f && y < 1.2f && z < 7.4f && z > -1.8f)) at2.Add(new Vector3(x, y, z));
        probes.probePositions = at2.ToArray();
        var mirror = new GameObject("SondaDeReflejos").AddComponent<ReflectionProbe>(); mirror.transform.SetParent(g, false); mirror.transform.position = new Vector3(-0.3f, 1.5f, 2.6f); mirror.size = new Vector3(11f, 6f, 18f); mirror.resolution = 256; mirror.boxProjection = true; mirror.mode = ReflectionProbeMode.Baked; mirror.nearClipPlane = 0.1f; mirror.cullingMask = ~(1 << PeopleLayer);
    }

    private static void Atmosphere(Transform w)
    {
        string sky = MatDir + "/CieloFoto.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(sky); if (m == null) { m = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(m, sky); }
        m.SetTexture("_MainTex", Tex("Cielo")); m.SetFloat("_Exposure", 0.42f); m.SetFloat("_Rotation", 120f); EditorUtility.SetDirty(m);
        RenderSettings.skybox = m; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.62f, 0.60f, 0.62f); RenderSettings.ambientEquatorColor = new Color(0.44f, 0.41f, 0.40f); RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.11f); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(0.10f, 0.085f, 0.10f); RenderSettings.fogDensity = 0.022f;

        string path = MatDir + "/VideoclubPost.asset"; AssetDatabase.DeleteAsset(path); var profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path);
        T Add<T>() where T : VolumeComponent { T c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
        Add<Tonemapping>().mode.value = TonemappingMode.Neutral;
        var bloom = Add<Bloom>(); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.32f; bloom.scatter.value = 0.62f;
        var c1 = Add<ColorAdjustments>(); c1.postExposure.value = 0.30f; c1.contrast.value = 14f; c1.saturation.value = -10f; c1.colorFilter.value = new Color(0.98f, 1f, 0.96f);
        var wb = Add<WhiteBalance>(); wb.temperature.value = 1f; wb.tint.value = -4f;
        var vg = Add<Vignette>(); vg.intensity.value = 0.24f; vg.smoothness.value = 0.5f;
        var gr = Add<FilmGrain>(); gr.type.value = FilmGrainLookup.Thin1; gr.intensity.value = 0.18f; gr.response.value = 0.7f;
        EditorUtility.SetDirty(profile);
        var v = new GameObject("Volumen").AddComponent<Volume>(); v.transform.SetParent(w, false); v.isGlobal = true; v.sharedProfile = profile;
    }

    // ================================================================== la gente

    private static void Crowd(Transform w)
    {
        Transform g = new GameObject("Gente").transform; g.SetParent(w, false);
        Transform Case(Transform who, int film)
        {
            var p = new Piece(); Rect a = CoverUV(film), b = CoverUV(film + 9), s = SpineUV(film); Vector3 r = Vector3.right * 0.0675f, u = Vector3.up * 0.095f, k = Vector3.back * 0.0072f; p.Quad(k, r, u, a); p.Quad(-k, -r, u, b); p.Quad(r, -k, u, Dark); p.Quad(-r, k, u, Dark); p.Quad(u, r, -k, Dark); p.Quad(-u, r, k, Dark);
            var go = new GameObject("Caja"); go.transform.SetParent(who, false); go.layer = PeopleLayer; Mesh m = p.ToMesh("Caja_" + film); string path = MeshDir + "/Armadas/Caja_" + film + ".asset"; EnsureFolder(MeshDir + "/Armadas"); var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (old != null) { EditorUtility.CopySerialized(m, old); m = old; } else AssetDatabase.CreateAsset(m, path);
            go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = Print("Tapas", "Tapas", 0.16f); return go.transform;
        }
        GameObject Put(string who, string label, Vector3 at, float yaw, Shopper.Kind kind, Vector3[] pts, int film, Transform see, float seed, params object[] tint)
        {
            var t = new Dictionary<string, Color>(); for (int i = 0; i + 1 < tint.Length; i += 2) t[(string)tint[i]] = (Color)tint[i + 1];
            GameObject p = Person(g, who, label, at, yaw, t); if (p == null) return null; p.AddComponent<Shopper>().Setup(kind, pts, film >= 0 ? Case(p.transform, film) : null, see, seed); return p;
        }
        Vector3 V(float x, float y, float z) => new Vector3(x, y, z); Color C(float r, float gg, float b) => new Color(r, gg, b);
        // los de la izquierda, contra el estante
        Put("Joven", "ClienteRemeraNegra", V(-3.28f, 0f, 1.35f), -90f, Shopper.Kind.Browse, new[] { V(-3.93f, 1.42f, 1.55f), V(-3.93f, 1.42f, 1.15f), V(-3.95f, 1.02f, 1.5f), V(-4.1f, 1.8f, 1.2f) }, 26, null, 1.1f);
        Put("MujerJoven", "ClientaPeloLargo", V(-3.22f, 0f, 2.75f), -82f, Shopper.Kind.Read, new[] { V(-3.9f, 1.3f, 2.8f) }, 41, null, 4.3f);
        Put("Muchacho", "ClienteMuchacho", V(-3.25f, 0f, 4.15f), -96f, Shopper.Kind.Browse, new[] { V(-3.93f, 1.02f, 4.2f), V(-3.93f, 1.42f, 4.0f), V(-3.93f, 1.42f, 4.4f) }, 13, null, 7.7f, "crude_t-shirt", C(0.55f, 0.16f, 0.16f));
        Put("Senora", "ClientaSenora", V(-2.62f, 0f, 6.6f), -78f, Shopper.Kind.Read, new[] { V(-3.1f, 1f, 6.6f) }, 52, null, 9.1f);
        // en el mostrador
        GameObject c1 = Put("HombreMedio", "ClienteEsperando", V(0.92f, 0f, 2.72f), 84f, Shopper.Kind.Read, new[] { V(1.6f, 1.1f, 2.7f) }, 8, null, 2.6f); GameObject c2 = Put("Chica", "ClientaColita", V(0.90f, 0f, 5.62f), 92f, Shopper.Kind.Read, new[] { V(1.6f, 1.1f, 5.6f) }, 33, null, 5.9f);
        Color teal = C(0.10f, 0.34f, 0.32f); Put("Vendedor", "VendedorA", V(2.32f, 0f, 2.58f), -90f, Shopper.Kind.Clerk, new[] { V(1.90f, 1.05f, 2.40f), V(1.90f, 1.05f, 2.80f) }, -1, c1 != null ? c1.transform : null, 3.3f, "polo_shirt", teal); Put("Trabajador", "VendedorB", V(2.34f, 0f, 5.58f), -90f, Shopper.Kind.Clerk, new[] { V(1.92f, 1.05f, 5.40f), V(1.92f, 1.05f, 5.78f) }, -1, c2 != null ? c2.transform : null, 6.2f, "worksuit", C(0.42f, 0.62f, 0.60f));
        // al fondo
        Put("Senor", "ClienteSombrero", V(-1.7f, 0f, 10.25f), 4f, Shopper.Kind.Browse, new[] { V(-1.7f, 1.5f, 10.85f), V(-2.0f, 1.2f, 10.85f), V(-1.4f, 1.5f, 10.85f) }, 60, null, 8.4f); Put("MujerMedia", "ClientaFondo", V(2.1f, 0f, 10.2f), -6f, Shopper.Kind.Read, new[] { V(2.1f, 1.4f, 10.85f) }, 19, null, 12.2f);
        // el que camina: viene, mira y vuelve
        Put("HombreHappi", "ClienteQueCamina", V(-0.75f, 0f, 1.6f), 0f, Shopper.Kind.Walk, new[] { V(-0.55f, 0f, 9.1f), V(-0.75f, 0f, 9.3f), V(-1.1f, 0f, 0.2f), V(-1.35f, 0f, 0.1f) }, -1, null, 10.5f);
    }

    // ================================================================== la camara y el jugador

    private static void CameraAndPlayer(Transform w)
    {
        var body = new GameObject("Player"); body.tag = "Player"; body.transform.position = new Vector3(-0.4f, 0.95f, -2.6f);
        var cc = body.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.28f; cc.center = Vector3.zero;
        var head = new GameObject("Cabeza").transform; head.SetParent(body.transform, false); head.localPosition = Vector3.up * 0.70f;
        var fpc = body.AddComponent<FirstPersonController>(); var so = new SerializedObject(fpc); so.FindProperty("cameraPivot").objectReferenceValue = head; so.FindProperty("walkSpeed").floatValue = 1.9f; so.ApplyModifiedPropertiesWithoutUndo();
        var cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.transform.SetParent(head, false); cam.fieldOfView = 60f; cam.nearClipPlane = 0.08f; cam.farClipPlane = 90f; cam.gameObject.AddComponent<AudioListener>();
        var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.Medium;
        Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        cam.gameObject.AddComponent<HandheldCamera>().Setup(fpc, head,
            new[] { V(-0.10f, 1.62f, -3.25f), V(-0.40f, 1.60f, -2.2f), V(-1.35f, 1.58f, -0.8f), V(-1.45f, 1.55f, -0.1f), V(0.18f, 1.50f, -1.45f), V(-0.10f, 1.56f, -0.35f), V(-0.55f, 1.62f, 1.5f), V(-0.45f, 1.62f, 3.4f) },
            new[] { V(0.35f, 1.42f, 5.0f), V(-0.6f, 1.40f, 5.0f), V(-3.4f, 1.28f, 2.6f), V(-3.5f, 1.25f, 3.0f), V(1.72f, 1.12f, -0.50f), V(2.4f, 1.22f, 2.4f), V(1.2f, 1.35f, 6.5f), V(-0.3f, 1.45f, 10f) },
            new[] { 0f, 1.6f, 3.6f, 5.4f, 7.0f, 8.8f, 11.0f, 13.5f });
    }

    /// <summary>Sonidos que el juego ya tenia: el zumbido de los tubos, la heladera, la ciudad, la feria de lejos y una radio.</summary>
    private static void Sounds(Transform w)
    {
        Transform g = new GameObject("Sonidos").transform; g.SetParent(w, false);
        void Play(string clip, Vector3 at, float volume, float space, float far, float muffled = 0f)
        {
            AudioClip c = null; foreach (string id in AssetDatabase.FindAssets(clip + " t:AudioClip", new[] { Root })) { var a = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(id)); if (a != null && a.name == clip) c = a; }
            if (c == null) { Debug.LogWarning("[Foto] Falta el sonido " + clip); return; }
            var s = new GameObject("Sonido_" + clip).AddComponent<AudioSource>(); s.transform.SetParent(g, false); s.transform.position = at; s.clip = c; s.loop = true; s.playOnAwake = true; s.volume = volume; s.spatialBlend = space; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1f; s.maxDistance = far;
            if (muffled > 0f) s.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = muffled;
        }
        Play("Edificio_Ciudad", Vector3.zero, 0.22f, 0f, 50f); Play("Feria_2", new Vector3(-2f, 2f, 17f), 0.55f, 0.85f, 30f, 1400f);
        Play("Edificio_Fluorescente", new Vector3(3.2f, 3.1f, 1.7f), 0.20f, 1f, 7f); Play("Edificio_Fluorescente", new Vector3(-3.1f, 2.7f, 3.6f), 0.18f, 1f, 7f); Play("Edificio_Aire", new Vector3(-3.8f, 0.5f, -0.95f), 0.30f, 1f, 5f); Play("Garra_Musica", new Vector3(1.72f, 1.2f, 6.62f), 0.22f, 1f, 11f, 2600f);
    }

    // ================================================================== hornear

    [MenuItem("Callejones/Prueba de estilo foto/2. Hornear la luz (borrador, 2 minutos)")]
    public static void BakeDraft() => Bake(11f, 24, 96);

    [MenuItem("Callejones/Prueba de estilo foto/3. Hornear la luz (final, tarda mas)")]
    public static void BakeFinal() => Bake(20f, 32, 192);

    private static void Bake(float texels, int direct, int bounce)
    {
        string path = MatDir + "/VideoclubLuz.lighting"; EnsureFolder(MatDir); var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path); if (s == null) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false; s.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapResolution = texels; s.lightmapPadding = 2; s.lightmapMaxSize = 2048; s.lightmapCompression = LightmapCompression.HighQuality; s.directSampleCount = direct; s.indirectSampleCount = bounce; s.environmentSampleCount = 128; s.maxBounces = 3;
        s.ao = true; s.aoMaxDistance = 0.7f; s.aoExponentIndirect = 1.4f; s.aoExponentDirect = 0.3f; s.filteringMode = LightingSettings.FilterMode.Auto; EditorUtility.SetDirty(s);
        Lightmapping.lightingSettings = s; Lightmapping.bakeCompleted -= Baked2; Lightmapping.bakeCompleted += Baked2; Lightmapping.BakeAsync(); Debug.Log("[Foto] Horneando la luz...");
    }

    private static void Baked2()
    {
        Lightmapping.bakeCompleted -= Baked2; EditorSceneManager.SaveOpenScenes(); Debug.Log("[Foto] Luz lista: " + LightmapSettings.lightmaps.Length + " mapas de luz.");
    }
}
