using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 53: la gente nueva (proporciones reales, piel y ropa de foto), hecha en Blender con MPFB2.
///
/// Models/GenteNueva tiene una persona por FBX (Vendedor, Senora, Chica, Muchacho, Senor) que arma
/// Herramientas/mpfb_gente.py. Cada FBX trae al lado:
///   - Nombre.fbm: sus texturas (piel, ropa, pelo, ojos).
///   - Nombre.json: que textura va en cada material y cuales usan recorte por alfa (pelo, cejas).
///
/// Las animaciones son las de siempre (Gente.fbx), pasadas a Humanoid: GenteAnimaciones.fbx es una
/// copia de Gente.fbx configurada como Humanoid. Unity traduce las animaciones de ese esqueleto al
/// de cada persona nueva. GenteNueva.controller es una copia de Gente.controller con esas animaciones.
///
/// Menu Callejones > Gente nueva > Configurar modelos: deja todo eso listo (texturas, materiales
/// PS1, Humanoid, animaciones, controlador). Hay que correrlo despues de exportar personas nuevas
/// desde Blender. Lo corre solo la feria si hace falta.
///
/// AttachPeopleModel (People.cs) usa una persona nueva cuando hay una para la categoria del look;
/// si no, usa el cuerpo viejo de Gente.fbx (hoy ya no queda ninguno: la bailarina tambien es nueva).
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string NewPeopleDir = Root + "/Models/GenteNueva";
    private const string NewPeopleAnims = NewPeopleDir + "/GenteAnimaciones.fbx";
    private const string NewPeopleController = NewPeopleDir + "/GenteNueva.controller";

    // Que personas nuevas sirven para cada categoria de look (las categorias de PeopleLooks).
    private static readonly Dictionary<string, string[]> NewPeopleByCategory = new Dictionary<string, string[]>
    {
        // Una persona repetida en la lista sale mas seguido.
        { "vendedor", new[] { "Vendedor", "Vendedor", "HombreMedio", "HombreHappi", "Muchacho", "Trabajador", "Senor" } },
        { "vendedora", new[] { "MujerMedia", "MujerMedia", "MujerYukata", "Chica", "Senora" } },
        { "hombre", new[] { "Muchacho", "Joven", "Joven", "HombreMedio", "Vendedor", "Senor" } },
        { "mujer", new[] { "Chica", "MujerJoven", "MujerJoven", "MujerMedia", "Senora" } },
        { "yukata", new[] { "MujerYukata", "MujerYukata", "SenoraYukata", "SenoraYukata", "MujerJoven", "Chica" } }, // remera + pantalon pintados (mpfb_gente.py); se mezclan caras para no repetir la misma
        { "viejo", new[] { "Senor" } },
        { "vieja", new[] { "Senora" } },
        { "trabajador", new[] { "Trabajador", "Trabajador", "Muchacho" } },
        { "nene", new[] { "Nene" } },
        { "nena", new[] { "Nena" } },
    };

    // Looks especiales con una persona fija.
    private static readonly Dictionary<string, string> NewPeopleByLook = new Dictionary<string, string>
    {
        { "Adivina", "SenoraYukata" },
        { "Tambor", "HombreHappi" },
        { "Bailarin", "Bailarina" },          // la bailarina del show (Paso 51)
        { "VendedorHappiAzul", "HombreHappi" },
        { "VendedorHappiRojo", "HombreHappi" },
        { "VendedorHappiNegro", "HombreHappi" },
        { "VendedoraHappi", "MujerYukata" },
    };

    // Tonos para la ropa (se multiplican con la textura). El 0 es el tono normal.
    private static readonly Color[] ClothesTints =
    {
        new Color(0.90f, 0.93f, 0.97f), // normal (frio)
        new Color(0.70f, 0.78f, 0.95f), // azulado
        new Color(0.95f, 0.75f, 0.70f), // rojizo
        new Color(0.78f, 0.88f, 0.74f), // verdoso
        new Color(0.62f, 0.62f, 0.66f), // oscuro
        new Color(0.98f, 0.90f, 0.72f), // ocre
    };

    private static bool newPeopleChecked;

    // ================================================================== menu

    [MenuItem("Callejones/Gente nueva/Configurar modelos", priority = 69)]
    public static void NewPeopleMenu()
    {
        newPeopleChecked = false;
        bool ok = SetupNewPeople(true);
        Debug.Log(ok ? "[Callejones] Gente nueva configurada." : "[Callejones] No se pudo configurar la gente nueva (mira los avisos de arriba).");
    }

    /// <summary>Deja lista la gente nueva. Con force=false solo lo hace si falta algo.</summary>
    private static bool SetupNewPeople(bool force)
    {
        if (newPeopleChecked && !force) return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(NewPeopleController) != null;
        newPeopleChecked = true;
        if (!AssetDatabase.IsValidFolder(NewPeopleDir)) { Debug.LogWarning("[Callejones] No esta " + NewPeopleDir); return false; }
        bool needed = force || AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(NewPeopleController) == null;
        if (!needed) return true;

        foreach (string json in System.IO.Directory.GetFiles(NewPeopleDir, "*.json"))
            SetupNewPerson(System.IO.Path.GetFileNameWithoutExtension(json));
        if (!SetupNewPeopleAnimations()) return false;
        SetupNewPeopleController();
        AssetDatabase.SaveAssets();
        return true;
    }

    /// <summary>Texturas, materiales PS1 (desde el .json) y Humanoid de una persona.</summary>
    private static void SetupNewPerson(string name)
    {
        string fbx = NewPeopleDir + "/" + name + ".fbx";
        string fbm = NewPeopleDir + "/" + name + ".fbm";
        var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (importer == null) { Debug.LogWarning("[Callejones] Falta " + fbx); return; }

        // Texturas: sin filtro, piel a 256 px y el resto a 128 px.
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { fbm }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            bool skin = p.Contains("skinned") || p.Contains("eurasian") || p.Contains("skin");
            int size = skin ? 256 : 128;
            if (ti.maxTextureSize == size && ti.filterMode == FilterMode.Point) continue;
            ti.maxTextureSize = size;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }

        // Materiales: uno por material del FBX, con la textura que dice el .json.
        string matDir = NewPeopleDir + "/Materiales_" + name;
        if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(NewPeopleDir, "Materiales_" + name);
        string text = System.IO.File.ReadAllText(NewPeopleDir + "/" + name + ".json");
        var rx = new Regex("\"([^\"]+)\":\\s*\\{\\s*\"tex\":\\s*(null|\"([^\"]*)\"),\\s*\"alpha\":\\s*(true|false)");
        Shader shader = Shader.Find("Callejones/PS1 Lit");
        foreach (Match m in rx.Matches(text))
        {
            string matName = m.Groups[1].Value;
            string path = matDir + "/" + matName.Replace(".", "_") + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(fbm + "/" + m.Groups[3].Value);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", matName.Contains("shoes01") ? new Color(0.4f, 0.37f, 0.35f) : ClothesTints[0]);
            mat.SetFloat("_Smoothness", 0.1f);
            if (m.Groups[4].Value == "true")
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.45f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetFloat("_Cull", 0f);
            }
            EditorUtility.SetDirty(mat);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), matName), mat);
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.SaveAndReimport();
    }

    /// <summary>
    /// GenteAnimaciones.fbx: copia de Gente.fbx como Humanoid. Los huesos del esqueleto viejo tienen
    /// nombres propios, asi que se le dice a mano cual es cual. Y como el esqueleto viejo esta con los
    /// brazos en A, se le da como pose de referencia una T de verdad (si no, todos quedan en cruz).
    /// </summary>
    private static bool SetupNewPeopleAnimations()
    {
        if (AssetDatabase.LoadMainAssetAtPath(NewPeopleAnims) == null && !AssetDatabase.CopyAsset(PeopleFbx, NewPeopleAnims))
        {
            Debug.LogWarning("[Callejones] No pude copiar " + PeopleFbx);
            return false;
        }
        var original = (ModelImporter)AssetImporter.GetAtPath(PeopleFbx);
        var importer = (ModelImporter)AssetImporter.GetAtPath(NewPeopleAnims);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NewPeopleAnims);

        var map = new Dictionary<string, string>
        {
            { "Cadera", "Hips" }, { "Columna", "Spine" }, { "Pecho", "Chest" }, { "Cuello", "Neck" }, { "Cabeza", "Head" },
            { "HombroIzq", "LeftShoulder" }, { "BrazoIzq", "LeftUpperArm" }, { "AntebrazoIzq", "LeftLowerArm" }, { "ManoIzq", "LeftHand" },
            { "HombroDer", "RightShoulder" }, { "BrazoDer", "RightUpperArm" }, { "AntebrazoDer", "RightLowerArm" }, { "ManoDer", "RightHand" },
            { "MusloIzq", "LeftUpperLeg" }, { "PiernaIzq", "LeftLowerLeg" }, { "PieIzq", "LeftFoot" },
            { "MusloDer", "RightUpperLeg" }, { "PiernaDer", "RightLowerLeg" }, { "PieDer", "RightFoot" },
        };
        var human = new List<HumanBone>();
        foreach (var kv in map)
        {
            var hb = new HumanBone { boneName = kv.Key, humanName = kv.Value };
            hb.limit.useDefaultValues = true;
            human.Add(hb);
        }

        // La pose T: una copia del modelo con los brazos estirados hacia los costados.
        var copy = (GameObject)Object.Instantiate(prefab);
        var skeleton = new List<SkeletonBone>();
        try
        {
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (string side in new[] { "Izq", "Der" })
            {
                Transform upper = FindDeep(copy.transform, "Brazo" + side);
                Transform lower = FindDeep(copy.transform, "Antebrazo" + side);
                Transform hand = FindDeep(copy.transform, "Mano" + side);
                Vector3 outward = new Vector3(Mathf.Sign(upper.position.x), 0f, 0f);
                PointBone(upper, lower, outward);
                PointBone(lower, hand, outward);
            }
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                Transform posed = t == prefab.transform ? copy.transform : FindDeep(copy.transform, t.name);
                skeleton.Add(new SkeletonBone
                {
                    name = t.name,
                    position = t.localPosition,
                    rotation = posed != null && t != prefab.transform ? posed.localRotation : t.localRotation,
                    scale = t.localScale,
                });
            }
        }
        finally { Object.DestroyImmediate(copy); }

        var description = new HumanDescription
        {
            human = human.ToArray(),
            skeleton = skeleton.ToArray(),
            upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
            armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
        };
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.humanDescription = description;
        ModelImporterClipAnimation[] clips = original.clipAnimations; // mismos nombres y loops que Gente.fbx
        foreach (var c in clips)
        {
            c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        return true;
    }

    /// <summary>Gira 'bone' para que el tramo hasta 'child' apunte a 'dir' (en el mundo).</summary>
    private static void PointBone(Transform bone, Transform child, Vector3 dir)
    {
        Vector3 now = (child.position - bone.position).normalized;
        bone.rotation = Quaternion.FromToRotation(now, dir.normalized) * bone.rotation;
    }

    /// <summary>GenteNueva.controller: copia de Gente.controller con las animaciones Humanoid.</summary>
    private static void SetupNewPeopleController()
    {
        EnsurePeopleController();
        if (AssetDatabase.LoadMainAssetAtPath(NewPeopleController) == null)
            AssetDatabase.CopyAsset(PeopleControllerPath, NewPeopleController);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(NewPeopleController);
        var clips = new Dictionary<string, AnimationClip>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(NewPeopleAnims))
            if (o is AnimationClip c && !c.name.StartsWith("__")) clips[c.name] = c;
        foreach (AnimatorControllerLayer layer in controller.layers)
            foreach (ChildAnimatorState cs in layer.stateMachine.states)
                if (cs.state.motion is AnimationClip old && clips.TryGetValue(old.name, out AnimationClip clip))
                    cs.state.motion = clip;
        EditorUtility.SetDirty(controller);
    }

    // ================================================================== usar una persona nueva

    /// <summary>
    /// Pone una persona nueva en 'root' si hay una para este look (si no, devuelve null y se usa el
    /// cuerpo viejo). La persona sale del nombre de la persona (siempre la misma para el mismo
    /// nombre), igual que el tono de su ropa.
    /// </summary>
    private static Transform TryAttachNewPerson(Transform root, PeopleLook look, string baseState)
    {
        if (!NewPeopleByLook.TryGetValue(look.name, out string person))
        {
            if (!NewPeopleByCategory.TryGetValue(look.category, out string[] options)) return null;
            person = options[(int)(PeopleHash(root.name + "persona") % (uint)options.Length)];
        }
        if (!SetupNewPeople(false)) return null;
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(NewPeopleDir + "/" + person + ".fbx");
        if (fbx == null) return null;

        var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Modelo";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        // Los nenes nuevos ya tienen tamano de nene: se deshace la escala chica que la feria les pone
        // a los nenes (pensada para los cuerpos viejos de adulto).
        bool child = look.category == "nene" || look.category == "nena";
        if (child && root.lossyScale.y > 0.01f) model.transform.localScale = Vector3.one / root.lossyScale.y;

        int tint = (int)(PeopleHash(root.name + "tono") % (uint)ClothesTints.Length);
        if (person == "Bailarina") tint = 0; // su ropa es la del show: siempre igual
        foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (IsClothes(r.gameObject.name)) r.sharedMaterial = TintedClothes(person, r.sharedMaterial, tint);
            r.shadowCastingMode = ShadowCastingMode.On;
            r.updateWhenOffscreen = false;
            r.skinnedMotionVectors = false;
        }

        Animator anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(NewPeopleController);
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        Transform head = FindDeep(model.transform, "head");
        root.gameObject.AddComponent<PersonRig>().Setup(anim, head, baseState);
        return head;
    }

    /// <summary>La ropa (no la piel, el pelo, los ojos ni los zapatos).</summary>
    private static bool IsClothes(string meshName)
    {
        string n = meshName.ToLower();
        if (n.Contains("shoes") || n.Contains("eye") || n.Contains("lash") || n.Contains("brow") || n.Contains("low-poly")) return false;
        return n.Contains("shirt") || n.Contains("pants") || n.Contains("suit") || n.Contains("sweater") || n.Contains("top") || n.Contains("polo");
    }

    /// <summary>Una copia del material de ropa con otro tono (se guarda y se reusa).</summary>
    private static Material TintedClothes(string person, Material source, int tint)
    {
        if (source == null || tint == 0) return source;
        string path = NewPeopleDir + "/Materiales_" + person + "/" + source.name.Replace(".", "_") + "_tono" + tint + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(source) { name = source.name + "_tono" + tint };
        mat.SetColor("_BaseColor", ClothesTints[tint]);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
