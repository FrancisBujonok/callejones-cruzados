using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Paso 42: el cuerpo de la Figura hecho en Blender (Documents/Callejones/Blender/FiguraVersiones.blend,
/// coleccion FiguraFinal), exportado a Models/Figura:
/// - Figura.fbx: el cuerpo (FiguraMalla) y la cabeza (Cabeza, con el pivote en la punta del cuello),
///   2.16 m de alto, mirando a +Z. Unos 2700 triangulos.
/// - Figura.png (64 x 64): casi negra, un poco mas clara arriba para que el borde tenga de donde agarrar.
///
/// El material (Models/Figura/Figura.mat) usa el shader "Callejones/Figura": casi no la toca la luz,
/// el borde toma el color de los faroles de atras y la niebla la tapa un poco menos que a lo demas.
/// FigurePresence cambia el borde y la niebla mientras la miras o se asoma.
///
/// Lo usa "Figura y trote" al armar la Figura. Para cambiar solo el cuerpo de una escena ya armada,
/// sin tocar nada mas (la falsa salida y los ecos de la feria guardan la Figura): Callejones >
/// Figura (cuerpo de Blender), con la escena de los callejones abierta.
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string FigureDir = Root + "/Models/Figura";
    private const string FigureModelPath = FigureDir + "/Figura.fbx";
    private const string FigureMatPath = FigureDir + "/Figura.mat";

    [MenuItem("Callejones/Figura (cuerpo de Blender)", priority = 35)]
    public static void FigureModelMenu()
    {
        if (!CanRun()) return;
        FigurePresence presence = FindInScene<FigurePresence>(null);
        if (presence == null)
        {
            EditorUtility.DisplayDialog("Callejones", "No hay Figura en esta escena. Abri la de los callejones (Prototipo).", "OK");
            return;
        }
        var so = new SerializedObject(presence);
        var body = so.FindProperty("body").objectReferenceValue as Transform;
        if (body == null) { Debug.LogWarning("[Callejones] La Figura no tiene cuerpo."); return; }

        // Fuera el cuerpo viejo (cajas y piezas de torno, o un modelo anterior); el sonido se queda.
        for (int i = body.childCount - 1; i >= 0; i--)
        {
            Transform c = body.GetChild(i);
            if (c.GetComponent<AudioSource>() != null) continue;
            Undo.DestroyObjectImmediate(c.gameObject);
        }
        Transform head = BuildFigureModel(body);
        if (head == null) { Debug.LogWarning("[Callejones] Falta " + FigureModelPath); return; }
        so.FindProperty("head").objectReferenceValue = head;
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("[Callejones] Figura con el cuerpo de Blender en " + SceneManager.GetActiveScene().name + ".");
    }

    /// <summary>Pone el modelo dentro de body (pies en y = 0, mirando a +Z). Devuelve la cabeza, o null si falta el modelo.</summary>
    private static Transform BuildFigureModel(Transform body)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FigureModelPath);
        if (model == null) return null;
        SetupFigureImport();
        Material mat = FigureMaterial();

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, body);
        inst.name = "Modelo";
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
        return FindDeep(inst.transform, "Cabeza");
    }

    private static void SetupFigureImport()
    {
        var mi = AssetImporter.GetAtPath(FigureModelPath) as ModelImporter;
        if (mi != null && (mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation))
        {
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.SaveAndReimport();
        }
        var ti = AssetImporter.GetAtPath(FigureDir + "/Figura.png") as TextureImporter;
        if (ti != null && (ti.filterMode != FilterMode.Point || ti.mipmapEnabled))
        {
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }

    /// <summary>El material de la Figura. Si ya existe, se deja como esta (por si se ajusto a mano).</summary>
    private static Material FigureMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(FigureMatPath);
        if (mat != null) return mat;
        Shader shader = Shader.Find("Callejones/Figura");
        mat = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Simple Lit"));
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FigureDir + "/Figura.png"));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0f);
        mat.SetFloat("_SpecularHighlights", 0f);
        mat.SetFloat("_FigLight", 0.12f);                      // casi no la toca la luz
        mat.SetColor("_FigAmbient", new Color(0.02f, 0.02f, 0.02f));
        mat.SetFloat("_RimFromLights", 4f);                    // el borde toma la luz de los faroles
        mat.SetFloat("_RimPower", 3f);
        mat.SetFloat("_RimBackOnly", 1f);                      // sobre todo los de atras (contraluz)
        mat.SetFloat("_FogResist", 0.35f);                     // la niebla la tapa un poco menos
        AssetDatabase.CreateAsset(mat, FigureMatPath);
        return mat;
    }
}
