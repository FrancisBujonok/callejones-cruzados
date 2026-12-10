using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parte de AtmosphereBuilder (Paso 44): la feria con texturas.
///
/// 1) La paleta con texturas. Las mallas de la feria (MeshDraft) apuntan con el UV0 a uno de los
///    16 colores de FeriaPaleta. Con la palabra _CALLEJONES_ATLAS del shader PS1 Lit, ese mismo UV0
///    elige uno de los 16 materiales de FeriaAtlas.png (madera, metal, tela, plastico, cemento...)
///    y el UV3, en metros sobre cada cara, lo repite cada metro. Asi todo lo que ya estaba hecho con
///    la paleta queda texturizado sin tocar cada objeto: FairDraft cambia FeriaPaleta por FeriaAtlas.
///
/// 2) Objetos con textura propia (FeriaObjetos.png, celdas de 64 px): la conservadora, los cajones
///    de cerveza, las banderas de hielo, takoyaki y kingyo, los menus, los afiches, las cajas de
///    fruta, las de carton, los carteles de precio, las maquinas expendedoras (con la vitrina que
///    brilla), las etiquetas de los frascos, el faldon del carrito y los tachos.
///
/// Las texturas las pinta Herramientas/generar_objetos.py (estilo: pintado a mano y usado). Si se
/// mueve una celda alla, hay que moverla aca (ObjectCells).
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string FairAtlasTexPath = Root + "/Textures/Feria/FeriaAtlas.png";
    private const string FairObjectsTexPath = Root + "/Textures/Feria/FeriaObjetos.png";
    private const float ObjectsSheetW = 512f, ObjectsSheetH = 256f;

    private static Material fairPaletteMat, fairAtlasMat, fairObjectsMat, fairObjectsGlowMat;

    // Celdas de FeriaObjetos.png: columna, fila, ancho y alto (en celdas de 64 px, desde arriba a la izquierda).
    private static readonly Dictionary<string, Vector4> ObjectCells = new Dictionary<string, Vector4>
    {
        { "HieleraFrente", new Vector4(0, 0, 1, 1) }, { "HieleraCostado", new Vector4(1, 0, 1, 1) },
        { "HieleraTapa", new Vector4(2, 0, 1, 1) }, { "BanderaHielo", new Vector4(3, 0, 1, 1) },
        { "BanderaTakoyaki", new Vector4(4, 0, 1, 1) }, { "BanderaKingyo", new Vector4(5, 0, 1, 1) },
        { "AficheRamune", new Vector4(6, 0, 1, 1) }, { "AficheCerveza", new Vector4(7, 0, 1, 1) },
        { "CajonCostado", new Vector4(0, 1, 1, 1) }, { "CajonPunta", new Vector4(1, 1, 1, 1) },
        { "CajonArriba", new Vector4(2, 1, 1, 1) }, { "CajaManzana", new Vector4(3, 1, 1, 1) },
        { "CajaMandarina", new Vector4(4, 1, 1, 1) }, { "CajaCarton", new Vector4(5, 1, 1, 1) },
        { "PrecioFruta", new Vector4(6, 1, 1, 1) }, { "PrecioJuego", new Vector4(7, 1, 1, 1) },
        { "MenuBebidas", new Vector4(0, 2, 1, 2) }, { "MenuComida", new Vector4(1, 2, 1, 2) },
        { "MaquinaFrente", new Vector4(2, 2, 1, 2) }, { "MaquinaCostado", new Vector4(3, 2, 1, 2) },
        { "Vitrina", new Vector4(4, 2, 1, 1) }, { "Etiquetas", new Vector4(4, 3, 1, 1) },
        { "FaldonYakitori", new Vector4(5, 2, 2, 0.5f) }, { "Tachos", new Vector4(5, 3, 1, 1) },
        { "PrecioGeneral", new Vector4(6, 3, 1, 1) },
    };

    // ================================================================== materiales

    /// <summary>Lo llama BuildFairMaterials: FeriaAtlas (la paleta con texturas) y FeriaObjetos.</summary>
    private static void SetupFairAtlas(FairMats f)
    {
        fairPaletteMat = f.paleta;
        fairAtlasMat = fairObjectsMat = fairObjectsGlowMat = null;

        if (AssetImporter.GetAtPath(FairAtlasTexPath) is TextureImporter ti)
        {
            // Con mipmaps: el shader elige el nivel con los metros (no titila de lejos ni raya las uniones).
            if (ti.filterMode != FilterMode.Point || !ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed)
            {
                ti.textureType = TextureImporterType.Default;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = true;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(FairAtlasTexPath);
            fairAtlasMat = Mat("FeriaAtlas", Color.white, 0.15f, baseMap: atlas);
            fairAtlasMat.EnableKeyword("_CALLEJONES_ATLAS");
            EditorUtility.SetDirty(fairAtlasMat);
        }
        else Debug.LogWarning("[Callejones] Falta " + FairAtlasTexPath + ". Corre Herramientas/generar_objetos.py.");

        if (AssetImporter.GetAtPath(FairObjectsTexPath) != null)
        {
            SetupSignImport(FairObjectsTexPath); // como los carteles: pixeles duros, mipmaps para que las letras no hiervan
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(FairObjectsTexPath);
            fairObjectsMat = Mat("FeriaObjetos", Color.white, 0.15f, baseMap: sheet);
            fairObjectsGlowMat = Mat("FeriaObjetosLuz", Color.white, 0.2f, 0f, null, Color.white * 0.85f, sheet, sheet);
        }
        else Debug.LogWarning("[Callejones] Falta " + FairObjectsTexPath + ". Corre Herramientas/generar_objetos.py.");

        SetupFairDetail(); // Paso 45: plantas, interiores y la fiesta (AtmosphereBuilder.FairDetail.cs)
    }

    // ================================================================== UV

    /// <summary>
    /// UV en metros sobre cada cara (proyeccion por el eje dominante de la normal), orientado para
    /// que la textura se lea derecha desde afuera: las tablas, letras y vetas no quedan espejadas.
    /// </summary>
    private static List<Vector2> MeterUVs(List<Vector3> v, List<Vector3> n)
    {
        var uv = new List<Vector2>(v.Count);
        for (int i = 0; i < v.Count; i++)
        {
            Vector3 p = v[i], q = n[i];
            float ax = Mathf.Abs(q.x), ay = Mathf.Abs(q.y), az = Mathf.Abs(q.z);
            if (ay >= ax && ay >= az) uv.Add(new Vector2(p.x, q.y > 0f ? p.z : -p.z));
            else if (ax >= az) uv.Add(new Vector2(q.x > 0f ? p.z : -p.z, p.y));
            else uv.Add(new Vector2(q.z > 0f ? -p.x : p.x, p.y));
        }
        return uv;
    }

    private static Rect ObjRect(string cell)
    {
        Vector4 c = ObjectCells[cell];
        float ex = 0.5f / ObjectsSheetW, ey = 0.5f / ObjectsSheetH;
        float w = c.z * 64f / ObjectsSheetW, h = c.w * 64f / ObjectsSheetH;
        return new Rect(c.x * 64f / ObjectsSheetW + ex, 1f - c.y * 64f / ObjectsSheetH - h + ey, w - 2f * ex, h - 2f * ey);
    }

    /// <summary>Una franja horizontal de una celda (k = 0 arriba), para las etiquetas y los tachos.</summary>
    private static Rect ObjStrip(string cell, int k, int count)
    {
        Rect r = ObjRect(cell);
        float h = r.height / count;
        return new Rect(r.xMin, r.yMax - (k + 1) * h, r.width, h);
    }

    // ================================================================== piezas con textura propia

    /// <summary>Cuadrado con la textura de 'r' (esquinas abajo-izq, abajo-der, arriba-der, arriba-izq vistas de afuera).</summary>
    private static void ObjQuad(MeshDraft d, Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector3 outward, Rect r)
    {
        AddQuad(d.v, d.n, d.t, bl, br, tr, tl, outward);
        d.uv.Add(new Vector2(r.xMin, r.yMin)); d.uv.Add(new Vector2(r.xMax, r.yMin));
        d.uv.Add(new Vector2(r.xMax, r.yMax)); d.uv.Add(new Vector2(r.xMin, r.yMax));
        for (int i = 0; i < 4; i++) d.c.Add(FairNoWindow);
    }

    /// <summary>
    /// Caja con una celda por cara: adelante (+Z), atras, derecha (+X), izquierda, arriba y abajo
    /// (en el espacio de la caja, girado por 'q').
    /// </summary>
    private static void ObjBox(MeshDraft d, Vector3 c, Vector3 s, Quaternion q,
        string front, string back, string right, string left, string top, string bottom)
    {
        Vector3 h = s * 0.5f;
        Vector3[] nrm = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
        Vector3[] rgt = { Vector3.left, Vector3.right, Vector3.forward, Vector3.back, Vector3.right, Vector3.right };
        Vector3[] up = { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.forward, Vector3.back };
        string[] cells = { front, back, right, left, top, bottom };
        for (int f = 0; f < 6; f++)
        {
            Vector3 N = q * Vector3.Scale(nrm[f], h), Rr = q * Vector3.Scale(rgt[f], h), U = q * Vector3.Scale(up[f], h);
            ObjQuad(d, c + N - Rr - U, c + N + Rr - U, c + N + Rr + U, c + N - Rr + U, q * nrm[f], ObjRect(cells[f]));
        }
    }

    /// <summary>Panel fino (bandera, afiche, menu): la misma celda adelante y atras.</summary>
    private static void ObjPanel(MeshDraft d, Vector3 c, float w, float h, Quaternion q, string cell, float thick = 0.01f)
    {
        ObjBox(d, c, new Vector3(w, h, thick), q, cell, cell, cell, cell, cell, cell);
    }

    /// <summary>Banda alrededor de un cilindro (etiquetas de frascos, tachos); la textura da 'repeat' vueltas.</summary>
    private static void ObjBand(MeshDraft d, Vector3 foot, float radius, float height, int sides, Rect r, int repeat = 1)
    {
        Vector3 top = foot + Vector3.up * height;
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
            var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
            float u0 = (float)i * repeat / sides % 1f, u1 = u0 + (float)repeat / sides;
            var sub = new Rect(r.xMin + u0 * r.width, r.yMin, (u1 - u0) * r.width, r.height);
            ObjQuad(d, foot + d0, foot + d1, top + d1, top + d0, (d0 + d1).normalized, sub);
        }
    }

    // ================================================================== en los puestos

    /// <summary>
    /// Lo que cada puesto tiene con textura propia. Espacio local del puesto: el frente en z = 0
    /// mirando a +Z, el mostrador arriba en y = 0.94, la lona de atras en z = -2.
    /// </summary>
    private static void StallObjects(Transform t, int type, System.Random rng)
    {
        if (fairObjectsMat == null) return;
        var d = new MeshDraft();
        Quaternion id = Quaternion.identity;
        const float top = 0.94f;
        bool shop = type == 0 || type == 1 || type == 2 || type == 3 || type == 6 || type == 7;

        switch (type)
        {
            case 7: // bebidas: la conservadora, la bandera de hielo, el menu, el afiche de ramune, frascos y cajones
                ObjBox(d, new Vector3(-0.5f, 0.27f, 0.47f), new Vector3(0.66f, 0.54f, 0.46f), id,
                    "HieleraFrente", "HieleraCostado", "HieleraCostado", "HieleraCostado", "HieleraTapa", "HieleraCostado");
                ObjBox(d, new Vector3(-0.5f, 0.575f, 0.47f), new Vector3(0.68f, 0.07f, 0.48f), id,
                    "HieleraTapa", "HieleraTapa", "HieleraTapa", "HieleraTapa", "HieleraTapa", "HieleraTapa");
                ObjPanel(d, new Vector3(1.15f, 1.5f, 0.2f), 0.4f, 0.5f, id, "BanderaHielo");
                ObjPanel(d, new Vector3(-1.1f, 0.42f, 0.09f), 0.42f, 0.8f, Quaternion.Euler(-8f, 0f, 0f), "MenuBebidas", 0.03f);
                ObjPanel(d, new Vector3(0.75f, 1.5f, -1.97f), 0.42f, 0.55f, id, "AficheRamune", 0.005f);
                for (int k = 0; k < 4; k++)
                    ObjBand(d, new Vector3(-1.0f + k * 0.45f, top + 0.12f, -0.4f), 0.153f, 0.16f, 8, ObjStrip("Etiquetas", k, 4), 2);
                for (int k = 0; k < 2; k++)
                    ObjBox(d, new Vector3(1.05f, 0.15f + k * 0.3f, -1.05f), new Vector3(0.46f, 0.3f, 0.36f), Quaternion.Euler(0f, k * 5f - 2f, 0f),
                        "CajonCostado", "CajonCostado", "CajonPunta", "CajonPunta", "CajonArriba", "CajonPunta");
                break;

            case 0: // comida: bandera de takoyaki, menu y el afiche de cerveza
                ObjPanel(d, new Vector3(1.15f, 1.5f, 0.2f), 0.4f, 0.5f, id, "BanderaTakoyaki");
                ObjPanel(d, new Vector3(-1.1f, 0.42f, 0.09f), 0.42f, 0.8f, Quaternion.Euler(-8f, 0f, 0f), "MenuComida", 0.03f);
                ObjPanel(d, new Vector3(-0.75f, 1.5f, -1.97f), 0.42f, 0.42f, id, "AficheCerveza", 0.005f);
                break;

            case 1: // frutas: los cajones con su etiqueta y un cartel de precio clavado en cada uno
                for (int k = 0; k < 3; k++)
                {
                    float x = -0.9f + k * 0.9f;
                    string label = k == 1 ? "CajaMandarina" : "CajaManzana";
                    ObjBox(d, new Vector3(x, top + 0.08f, -0.35f), new Vector3(0.75f, 0.16f, 0.55f), id, label, label, label, label, "CajaCarton", label);
                    ObjPanel(d, new Vector3(x + 0.22f, top + 0.33f, -0.1f), 0.15f, 0.12f, Quaternion.Euler(-15f, 0f, 0f), "PrecioFruta", 0.008f);
                }
                break;

            case 4:  // peces dorados y la pesca: la bandera de kingyo
            case 10:
                ObjPanel(d, new Vector3(-1.15f, 1.5f, 0.2f), 0.4f, 0.5f, id, "BanderaKingyo");
                break;

            case 5: // juegos: el cartel del precio sobre el mostrador
            case 9:
                ObjPanel(d, new Vector3(0.35f, top + 0.08f, -0.15f), 0.18f, 0.15f, Quaternion.Euler(-12f, 0f, 0f), "PrecioJuego", 0.008f);
                break;

            case 2: case 3: case 6:
                ObjPanel(d, new Vector3(-0.95f, top + 0.08f, -0.12f), 0.18f, 0.15f, Quaternion.Euler(-12f, 0f, 0f), "PrecioGeneral", 0.008f);
                break;
        }

        // Cajas de carton adentro, al costado del vendedor (una o dos).
        if (shop)
        {
            float yaw = (float)rng.NextDouble() * 20f - 10f;
            ObjBox(d, new Vector3(-1.12f, 0.18f, -1.05f), new Vector3(0.42f, 0.36f, 0.4f), Quaternion.Euler(0f, yaw, 0f),
                "CajaCarton", "CajaCarton", "CajaCarton", "CajaCarton", "CajaCarton", "CajaCarton");
            if (rng.NextDouble() < 0.5)
                ObjBox(d, new Vector3(-1.1f, 0.5f, -1.05f), new Vector3(0.34f, 0.28f, 0.32f), Quaternion.Euler(0f, -yaw * 1.5f, 0f),
                    "CajaCarton", "CajaCarton", "CajaCarton", "CajaCarton", "CajaCarton", "CajaCarton");
        }

        FairDraft(t, "Objetos", d, fairObjectsMat, true);
    }
}
