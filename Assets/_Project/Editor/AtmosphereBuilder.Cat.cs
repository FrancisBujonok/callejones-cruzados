using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Paso 41: el gato con esqueleto (Manchas). El modelo, la textura y las animaciones vienen de
/// Blender (Documents/Callejones/Blender/Gato.blend), exportados a Models/Gato:
/// - Gato.fbx: malla de unos 1200 triangulos, 21 huesos y las animaciones Sentado, Maullar,
///   Levantarse y Trotar.
/// - Gato.png (64 x 64) y Gato_Emision.png (solo los ojos, para el material de noche).
///
/// Esto arma con eso:
/// - la importacion (Generic, con los clips nombrados y en loop los que van en loop);
/// - los materiales Gato (de dia) y GatoNoche (los ojos brillan un poco: capitulo 2);
/// - el Animator "Gato" (Sentado por defecto; Maullar vuelve a Sentado; Levantarse sigue en Trotar,
///   que va a la velocidad del parametro "Velocidad");
/// - el prefab Prefabs/Gato.prefab, con CatRig.
///
/// Lo usan los menus de la feria y de los ecos (PlaceCat). Menu propio: Callejones > Gato (prefab),
/// por si se vuelve a exportar desde Blender.
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string CatDir = Root + "/Models/Gato";
    private const string CatModelPath = CatDir + "/Gato.fbx";
    private const string CatControllerPath = CatDir + "/Gato.controller";
    private const string CatPrefabPath = Root + "/Prefabs/Gato.prefab";

    private static readonly string[] CatLoops = { "Sentado", "Trotar" };

    [MenuItem("Callejones/Gato (prefab)", priority = 34)]
    public static void CatPrefabMenu()
    {
        GameObject prefab = EnsureCatPrefab(true);
        Debug.Log(prefab != null ? "[Callejones] Prefab del gato listo: " + CatPrefabPath : "[Callejones] Falta " + CatModelPath);
    }

    /// <summary>Pone un gato (instancia del prefab) en parent. night: ojos que brillan.</summary>
    private static CatRig PlaceCat(Transform parent, string name, bool night)
    {
        GameObject prefab = EnsureCatPrefab(false);
        if (prefab == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        CatRig rig = go.GetComponent<CatRig>();
        if (night && rig != null) rig.SetMaterial(AssetDatabase.LoadAssetAtPath<Material>(CatDir + "/GatoNoche.mat"));
        return rig;
    }

    private static bool catPrefabDone; // una vez por recompilacion: los menus grandes lo llaman muchas veces

    private static GameObject EnsureCatPrefab(bool force)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CatModelPath) == null) return null;
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(CatPrefabPath);
        if (existing != null && catPrefabDone && !force) return existing;
        catPrefabDone = true;

        SetupCatImport();
        Material day = CatMaterial("Gato", false);
        CatMaterial("GatoNoche", true);
        AnimatorController controller = CatController();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(CatModelPath);
        // El FBX llega mirando a -Z: va dentro de una raiz que mira a +Z (como el resto del juego).
        var inst = new GameObject("Gato");
        var modelInst = (GameObject)Object.Instantiate(model, inst.transform);
        modelInst.name = "Esqueleto";
        modelInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        Animator anim = modelInst.GetComponent<Animator>();
        if (anim == null) anim = modelInst.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        SkinnedMeshRenderer smr = inst.GetComponentInChildren<SkinnedMeshRenderer>();
        if (smr != null)
        {
            smr.sharedMaterial = day;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            smr.localBounds = new Bounds(new Vector3(0f, 0.2f, 0f), new Vector3(0.6f, 0.6f, 0.7f)); // sentado y trotando
        }
        Transform head = FindDeep(inst.transform, "Cabeza");
        CatRig rig = inst.AddComponent<CatRig>();
        rig.Setup(anim, head, smr);

        EnsureFolder(Root + "/Prefabs");
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(inst, CatPrefabPath);
        Object.DestroyImmediate(inst);
        return saved;
    }

    private static void SetupCatImport()
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(CatModelPath);
        bool dirty = mi.animationType != ModelImporterAnimationType.Generic || !mi.bakeAxisConversion
                     || mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.clipAnimations.Length == 0;
        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.bakeAxisConversion = true;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = false;
        var clips = new List<ModelImporterClipAnimation>();
        foreach (ModelImporterClipAnimation def in mi.defaultClipAnimations)
        {
            string take = def.takeName;
            int bar = take.LastIndexOf('|');
            def.name = bar >= 0 ? take.Substring(bar + 1) : take;
            def.loopTime = System.Array.IndexOf(CatLoops, def.name) >= 0;
            def.loopPose = false;
            clips.Add(def);
        }
        if (mi.clipAnimations.Length != clips.Count) dirty = true;
        mi.clipAnimations = clips.ToArray();
        if (dirty) mi.SaveAndReimport();

        foreach (string tex in new[] { "Gato", "Gato_Emision" })
        {
            var ti = AssetImporter.GetAtPath(CatDir + "/" + tex + ".png") as TextureImporter;
            if (ti == null) continue;
            if (ti.filterMode == FilterMode.Point && !ti.mipmapEnabled && ti.textureCompression == TextureImporterCompression.Uncompressed) continue;
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false; // 64 px: con mipmaps titila de lejos
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }

    private static Material CatMaterial(string name, bool night)
    {
        string path = CatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var basis = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/FeriaPaleta.mat"); // el shader PS1 de todo
        if (mat == null)
        {
            mat = basis != null ? new Material(basis) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (basis != null && mat.shader != basis.shader) mat.shader = basis.shader;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CatDir + "/Gato.png");
        mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        mat.SetColor("_BaseColor", Color.white);
        if (night)
        {
            mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CatDir + "/Gato_Emision.png"));
            mat.SetColor("_EmissionColor", Color.white * 0.9f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // con None, el shader apaga la emision
            mat.EnableKeyword("_EMISSION");
        }
        else
        {
            mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.DisableKeyword("_EMISSION");
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static AnimatorController CatController()
    {
        var clips = new Dictionary<string, AnimationClip>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(CatModelPath))
            if (o is AnimationClip c && !c.name.StartsWith("__preview")) clips[c.name] = c;

        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CatControllerPath);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(CatControllerPath);
        foreach (AnimatorControllerParameter p in ctrl.parameters) ctrl.RemoveParameter(p);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "Velocidad", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        foreach (ChildAnimatorState s in sm.states) sm.RemoveState(s.state);
        AnimatorState Add(string n, Vector3 pos)
        {
            AnimatorState s = sm.AddState(n, pos);
            if (clips.TryGetValue(n, out AnimationClip clip)) s.motion = clip;
            s.writeDefaultValues = true;
            return s;
        }
        AnimatorState sit = Add("Sentado", new Vector3(300, 0, 0));
        AnimatorState meow = Add("Maullar", new Vector3(300, 120, 0));
        AnimatorState stand = Add("Levantarse", new Vector3(560, 0, 0));
        AnimatorState trot = Add("Trotar", new Vector3(820, 0, 0));
        trot.speedParameterActive = true;
        trot.speedParameter = "Velocidad";
        sm.defaultState = sit;

        AnimatorStateTransition t1 = meow.AddTransition(sit);
        t1.hasExitTime = true; t1.exitTime = 0.95f; t1.duration = 0.12f; t1.hasFixedDuration = true;
        AnimatorStateTransition t2 = stand.AddTransition(trot);
        t2.hasExitTime = true; t2.exitTime = 0.92f; t2.duration = 0.08f; t2.hasFixedDuration = true;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }
}
