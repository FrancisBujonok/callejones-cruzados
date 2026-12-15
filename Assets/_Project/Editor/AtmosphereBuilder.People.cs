using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Parte de AtmosphereBuilder (Paso 43): la gente de la feria con cuerpos de Blender, estilo PS1
/// (proporciones reales, poca geometria, caras y ropa pintadas en texturas de 128 px sin filtrar).
///
/// Models/Gente/Gente.fbx trae un solo esqueleto, cuatro cuerpos (Hombre, Mujer, Yukata, Nene),
/// los accesorios de cada uno (Gorra, PeloLargo, Rodete) y las animaciones: Quieto, Caminar,
/// Sentado, Mostrador, Atender, Senalar, Saludar, Tambor y Guitarra. Cada vestimenta ("look") es
/// una textura de Models/Gente/Looks y dice que cuerpo y que accesorios usa (PeopleLooks, abajo).
///
/// - BuildPerson (FairLife.cs) usa esto si el modelo existe; si no, arma la persona de cajas.
/// - El look sale del nombre de la persona (siempre el mismo para el mismo nombre), de su papel
///   (vendedores, clientes, sentados, los que pasean), de si es un nene (escala chica) y de los
///   especiales: la adivina, el del tambor, el musico y los trabajadores (Paso 52: sin la duena
///   del gato, que se fue en el Paso 46; su textura queda en Looks sin usar).
/// - Menu Callejones > Gente (cuerpos de Blender): cambia los cuerpos de cajas por los de Blender en
///   la escena abierta, sin rearmar el resto (deja colliders, charlas, recorridos y papeles).
///
/// Los modelos se arman en Blender con Documents/Callejones/Blender/gente.py (cuerpos, pesos y
/// texturas), gente_looks.py (las vestimentas) y gente_anim.py (las animaciones).
///
/// Paso 53: casi toda la gente usa ahora las personas nuevas de Models/GenteNueva (proporciones
/// reales, piel de foto; ver AtmosphereBuilder.NewPeople.cs). El look elegido aca decide la
/// categoria (vendedor, mujer, viejo...) y de ahi sale la persona nueva. Los nenes y la bailarina
/// siguen con estos cuerpos hasta que tengan los suyos.
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string PeopleDir = Root + "/Models/Gente";
    private const string PeopleFbx = PeopleDir + "/Gente.fbx";
    private const string PeopleControllerPath = PeopleDir + "/Gente.controller";
    private const string PeopleLooksDir = PeopleDir + "/Looks";
    private const string PeopleMatDir = PeopleDir + "/Materiales";

    private class PeopleLook
    {
        public readonly string name, body, category;
        public readonly string[] accessories;
        public PeopleLook(string name, string body, string category, params string[] accessories)
        {
            this.name = name; this.body = body; this.category = category; this.accessories = accessories;
        }
    }

    // Generada desde gente_looks.py (mismo orden y nombres).
    private static readonly PeopleLook[] PeopleLooks =
    {
        new PeopleLook("VendedorHappiAzul", "Hombre", "vendedor"),
        new PeopleLook("VendedorHappiRojo", "Hombre", "vendedor"),
        new PeopleLook("VendedorHappiNegro", "Hombre", "vendedor"),
        new PeopleLook("VendedorDelantal", "Hombre", "vendedor", "Gorra"),
        new PeopleLook("VendedorCamisa", "Hombre", "vendedor"),
        new PeopleLook("VendedoraDelantal", "Mujer", "vendedora", "Rodete"),
        new PeopleLook("VendedoraHappi", "Mujer", "vendedora", "Rodete"),
        new PeopleLook("Tambor", "Hombre", "especial"),
        new PeopleLook("HombreRemeraGris", "Hombre", "hombre"),
        new PeopleLook("HombreCuadros", "Hombre", "hombre"),
        new PeopleLook("HombrePolo", "Hombre", "hombre"),
        new PeopleLook("HombreCampera", "Hombre", "hombre", "Gorra"),
        new PeopleLook("HombreCamisaBlanca", "Hombre", "hombre"),
        new PeopleLook("HombreJinbei", "Hombre", "hombre"),
        new PeopleLook("HombreRemeraNegra", "Hombre", "hombre"),
        new PeopleLook("MujerBlusa", "Mujer", "mujer", "PeloLargo"),
        new PeopleLook("MujerCamisa", "Mujer", "mujer", "PeloLargo"),
        new PeopleLook("MujerRemeraRosa", "Mujer", "mujer", "Rodete"),
        new PeopleLook("MujerBuzo", "Mujer", "mujer"),
        new PeopleLook("MujerVestido", "Yukata", "mujer", "PeloLargo"),
        new PeopleLook("YukataAzul", "Yukata", "yukata", "Rodete"),
        new PeopleLook("YukataRoja", "Yukata", "yukata", "Rodete"),
        new PeopleLook("YukataBlanca", "Yukata", "yukata", "PeloLargo"),
        new PeopleLook("YukataVioleta", "Yukata", "yukata", "Rodete"),
        new PeopleLook("Adivina", "Yukata", "especial", "PeloLargo"),
        new PeopleLook("NeneRayas", "Nene", "nene"),
        new PeopleLook("NeneGorra", "Nene", "nene", "Gorra"),
        new PeopleLook("NeneJinbei", "Nene", "nene"),
        new PeopleLook("NenaRosa", "Nene", "nena", "PeloLargo"),
        new PeopleLook("NenaLunares", "Nene", "nena", "PeloLargo"),
        new PeopleLook("Viejo", "Hombre", "viejo"),
        new PeopleLook("Vieja", "Mujer", "vieja", "Rodete"),
        new PeopleLook("TrabajadorMameluco", "Hombre", "trabajador", "Gorra"),
        new PeopleLook("TrabajadorRemera", "Hombre", "trabajador"),
        // Paso 51: la bailarina del escenario (no sale de gente_looks.py: Herramientas/generar_bailarin.py).
        new PeopleLook("Bailarin", "Yukata", "especial", "Rodete"),
    };

    private static readonly string[] PeopleClipNames =
        { "Quieto", "Caminar", "Sentado", "Mostrador", "Atender", "Senalar", "Saludar", "Tambor", "Guitarra" };
    private static readonly HashSet<string> PeopleLoops =
        new HashSet<string> { "Quieto", "Caminar", "Sentado", "Mostrador", "Tambor", "Guitarra" };

    private static bool peopleChecked, peopleReady;
    private static Dictionary<string, Material> peopleMats;

    // ================================================================== menu

    [MenuItem("Callejones/Gente (cuerpos de Blender)", priority = 36)]
    public static void PeopleMenu()
    {
        peopleChecked = false;
        if (!EnsurePeopleAssets())
        {
            EditorUtility.DisplayDialog("Callejones", "No encontre " + PeopleFbx + ".", "OK");
            return;
        }
        int still = 0, walking = 0;
        foreach (FairPerson p in Object.FindObjectsByType<FairPerson>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (SwapToPeopleModel(p.transform, p, null)) still++;
        foreach (FairWalker w in Object.FindObjectsByType<FairWalker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (SwapToPeopleModel(w.transform, null, w)) walking++;
        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Callejones] Gente con cuerpos de Blender: " + still + " quietos y " + walking + " paseando.");
    }

    /// <summary>Cambia el cuerpo de cajas de una persona ya armada por el de Blender.</summary>
    private static bool SwapToPeopleModel(Transform root, FairPerson person, FairWalker walker)
    {
        if (root.GetComponent<PersonRig>() != null) return false;
        Transform oldHead = root.Find("Cabeza");
        bool seated = person != null && oldHead != null && oldHead.localPosition.y < 1.3f;
        FairPerson.Role role = FairPerson.Role.Idle;
        if (person != null)
            role = (FairPerson.Role)new SerializedObject(person).FindProperty("role").enumValueIndex;
        foreach (string part in new[] { "Cuerpo", "Cabeza", "BrazoIzq", "BrazoDer", "PiernaIzq", "PiernaDer" })
        {
            Transform t = root.Find(part);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        Pose pose = walker != null ? Pose.Walking : seated ? Pose.Seated : Pose.Standing;
        string look = PickPeopleLook(root.name, role, pose, root.localScale.y);
        Transform head = AttachPeopleModel(root, look, PeopleBaseState(root.name, role, pose));
        if (person != null) person.Setup(role, head, null, null);
        if (walker != null)
        {
            var so = new SerializedObject(walker);
            so.FindProperty("head").objectReferenceValue = head;
            foreach (string f in new[] { "armLeft", "armRight", "legLeft", "legRight" }) so.FindProperty(f).objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        FixPeopleProps(root);
        return true;
    }

    /// <summary>Lo que las personas tienen en la mano, acomodado al cuerpo de Blender.</summary>
    private static void FixPeopleProps(Transform root)
    {
        // La guitarra: el mastil a la izquierda del musico (la mano izquierda arma los acordes).
        Transform guitar = root.Find("Guitarra");
        if (guitar != null) guitar.localScale = new Vector3(-1f, 1f, 1f);
    }

    // ================================================================== eleccion de look y pose

    private static uint PeopleHash(string s)
    {
        uint h = 2166136261;
        foreach (char c in s) { h ^= c; h *= 16777619; }
        return h;
    }

    private static string PickPeopleLook(string personName, FairPerson.Role role, Pose pose, float scale)
    {
        if (personName.StartsWith("Adivina")) return "Adivina";
        if (personName.StartsWith("Tambor")) return "Tambor";
        if (personName.StartsWith("Musico")) return "HombreCampera";
        var rng = new System.Random((int)(PeopleHash(personName) & 0x7fffffff));
        string cat;
        if (personName.StartsWith("Trabajador")) cat = "trabajador";
        else if (scale < 0.75f) cat = rng.NextDouble() < 0.5 ? "nene" : "nena";
        else if (role == FairPerson.Role.Vendor) cat = rng.NextDouble() < 0.72 ? "vendedor" : "vendedora";
        else
        {
            double r = rng.NextDouble();
            double old = pose == Pose.Seated ? 0.3 : 0.1;
            if (r < old) cat = rng.NextDouble() < 0.5 ? "viejo" : "vieja";
            else if (r < old + (1 - old) * 0.45) cat = "hombre";
            else if (r < old + (1 - old) * 0.72) cat = "mujer";
            else cat = "yukata";
        }
        var options = new List<string>();
        foreach (PeopleLook l in PeopleLooks) if (l.category == cat) options.Add(l.name);
        return options[rng.Next(options.Count)];
    }

    private static string PeopleBaseState(string personName, FairPerson.Role role, Pose pose)
    {
        if (personName.StartsWith("Musico")) return "Guitarra";
        if (pose == Pose.Seated) return "Sentado";
        if (role == FairPerson.Role.Vendor) return "Mostrador";
        return "Quieto";
    }

    // ================================================================== el modelo

    /// <summary>
    /// Pone el cuerpo de Blender ("Modelo") dentro de 'root' con el look pedido y el Animator, y le
    /// agrega PersonRig a 'root'. Devuelve el hueso de la cabeza.
    /// </summary>
    private static Transform AttachPeopleModel(Transform root, string lookName, string baseState)
    {
        PeopleLook look = System.Array.Find(PeopleLooks, l => l.name == lookName) ?? PeopleLooks[0];
        // Paso 53: si hay una persona nueva (MPFB2) para este look, va esa (NewPeople.cs).
        Transform newHead = TryAttachNewPerson(root, look, baseState);
        if (newHead != null) return newHead;
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(PeopleFbx);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Modelo";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Material mat = PeopleLookMaterial(look.name);
        foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string n = r.gameObject.name;
            bool keep = n == look.body;
            foreach (string a in look.accessories) keep |= n == look.body + "_" + a;
            if (!keep) { Object.DestroyImmediate(r.gameObject); continue; }
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.updateWhenOffscreen = false;
            r.skinnedMotionVectors = false;
        }

        Animator anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PeopleControllerPath);
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        Transform head = FindDeep(model.transform, "Cabeza");
        root.gameObject.AddComponent<PersonRig>().Setup(anim, head, baseState);
        return head;
    }

    // ================================================================== assets (import, materiales, Animator)

    private static bool EnsurePeopleAssets()
    {
        if (peopleChecked) return peopleReady;
        peopleChecked = true;
        peopleReady = false;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PeopleFbx) == null) return false;
        SetupPeopleImport();
        SetupPeopleTextures();
        EnsurePeopleController();
        peopleMats = new Dictionary<string, Material>();
        peopleReady = true;
        return true;
    }

    private static void SetupPeopleImport()
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(PeopleFbx);
        bool changed = false;
        if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; changed = true; }
        if (mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; changed = true; }
        if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; changed = true; }
        if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; changed = true; }
        ModelImporterClipAnimation[] clips = mi.clipAnimations;
        bool clipsOk = clips != null && clips.Length == PeopleClipNames.Length;
        if (clipsOk) foreach (var c in clips) clipsOk &= System.Array.IndexOf(PeopleClipNames, c.name) >= 0;
        if (!clipsOk)
        {
            var list = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation c in mi.defaultClipAnimations)
            {
                string n = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
                c.name = n;
                c.loopTime = PeopleLoops.Contains(n);
                c.loopPose = false;
                list.Add(c);
            }
            mi.clipAnimations = list.ToArray();
            changed = true;
        }
        if (changed) mi.SaveAndReimport();
    }

    private static void SetupPeopleTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PeopleLooksDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            // Paso 45: con mipmaps (de lejos, los lunares y los cuadros de la ropa titilaban al caminar).
            if (ti.filterMode == FilterMode.Point && ti.mipmapEnabled && ti.textureCompression == TextureImporterCompression.Uncompressed) continue;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
    }

    private static Material PeopleLookMaterial(string look)
    {
        if (peopleMats != null && peopleMats.TryGetValue(look, out Material cached) && cached != null) return cached;
        EnsureFolder(PeopleMatDir);
        string path = PeopleMatDir + "/Gente_" + look + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Callejones/PS1 Lit"));
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PeopleLooksDir + "/Gente_" + look + ".png");
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0f);
            mat.SetFloat("_SpecularHighlights", 0f);
            mat.DisableKeyword("_SPECULAR_COLOR");
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            AssetDatabase.CreateAsset(mat, path);
        }
        if (peopleMats != null) peopleMats[look] = mat;
        return mat;
    }

    private static void EnsurePeopleController()
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PeopleControllerPath) != null) return;
        var clips = new Dictionary<string, AnimationClip>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(PeopleFbx))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) clips[c.name] = c;
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(PeopleControllerPath);
        ctrl.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
        AnimatorControllerParameter[] ps = ctrl.parameters;
        ps[0].defaultFloat = 1f;
        ctrl.parameters = ps;
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        foreach (string n in PeopleClipNames)
        {
            AnimatorState st = sm.AddState(n);
            if (clips.TryGetValue(n, out AnimationClip clip)) st.motion = clip;
            if (n == "Caminar") { st.speedParameterActive = true; st.speedParameter = "Velocidad"; }
            if (n == "Quieto") sm.defaultState = st;
        }
        AssetDatabase.SaveAssets();
    }
}
