using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 61: la gente del capitulo 3 hace cosas (BuildingNPC) y los objetos de Blender.
///
/// - Npc: a una persona quieta (StillPerson) le saca FairPerson (lo de la feria) y le pone un
///   acto de BuildingNPC. Prende "IK Pass" en GenteNueva.controller (para manos y mirada).
/// - Gente nueva: el que barre el pasillo que cruza, el vecino que golpea la 2A, el que mira el
///   celular en la vereda. La de la vereda de enfrente ahora camina (maquina, lavanderia, mira el
///   edificio) y el que fuma tiene la brasa que se prende.
/// - Prop: pone un modelo de Meshes/Edificio (bici, moto, autos, escoba, aire acondicionado; los
///   hace Herramientas/modelos_edificio.py en Blender) con materiales PS1 del mismo color.
///   Los modelos miran hacia -X (el frente de la bici, de la moto y de los autos).
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string BuildingMeshDir = Root + "/Meshes/Edificio";

    // ================================================================== gente

    /// <summary>Le saca FairPerson y le pone un acto. Devuelve el BuildingNPC.</summary>
    private static BuildingNPC Npc(Rig rig, BuildingNPC.Act act, Vector3[] points = null, Transform prop = null,
        Light light = null, AudioSource sound = null, float speed = 0.9f)
    {
        var fp = rig.root.GetComponent<FairPerson>();
        if (fp != null) Object.DestroyImmediate(fp);
        var npc = rig.root.gameObject.AddComponent<BuildingNPC>();
        npc.Setup(act, points, prop, light, sound, speed);
        return npc;
    }

    /// <summary>"IK Pass" en la capa de GenteNueva.controller (si no, OnAnimatorIK no se llama).</summary>
    private static void EnsurePeopleIK()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(NewPeopleController);
        if (controller == null) return;
        AnimatorControllerLayer[] layers = controller.layers;
        if (layers.Length == 0 || layers[0].iKPass) return;
        layers[0].iKPass = true;
        controller.layers = layers;
        EditorUtility.SetDirty(controller);
    }

    /// <summary>La gente nueva del capitulo 3 (la que hace cosas sola).</summary>
    private static void BuildBuildingLife(Transform world)
    {
        EnsurePeopleIK();
        Transform g = BGroup(world, "GenteQueHace");

        // El que barre el pasillo que cruza, de punta a punta, muy despacio.
        Rig sweeper = StillPerson(g, "Barrendero", new Vector3(-6.4f, 0f, 9.0f), 90f, RandomLook(new System.Random(611), false), Pose.Standing, FairPerson.Role.Idle);
        GameObject broom = Prop(g, "Escoba", "Escoba", new Vector3(-5.8f, 0f, 9.0f), 0f, false);
        AudioSource brush = BSound(sweeper.root, "Escoba", "Edificio_Escoba", sweeper.root.position + Vector3.up * 0.3f, 0.18f, 0.6f, 7f, true);
        Npc(sweeper, BuildingNPC.Act.Sweep, new[] { new Vector3(-1.8f, 0f, 9.0f), new Vector3(-6.4f, 0f, 9.0f) }, broom != null ? broom.transform : null, null, brush, 0.35f);

        // El vecino del 2F que golpea la puerta 2A (nadie abre).
        float y2 = FloorH;
        Rig neighbor = StillPerson(g, "Vecino_2A", new Vector3(-8.3f, y2, 13f), -90f, RandomLook(new System.Random(612), false), Pose.Standing, FairPerson.Role.Idle);
        AudioSource knock = BSound(g, "Golpes2A", "Edificio_Golpes", new Vector3(-4.6f, y2 + 1.4f, 8.1f), 0.8f, 1f, 16f, true);
        if (knock != null) { knock.loop = false; knock.playOnAwake = false; }
        Npc(neighbor, BuildingNPC.Act.Knocker, new[]
        {
            new Vector3(-4.6f, y2, 8.65f), new Vector3(-7.5f, y2, 9.25f), // Paso 62: esquina mas lejos de la maceta
            new Vector3(-8.3f, y2, 13f), new Vector3(-4.6f, y2 + 1.45f, 8.08f), // Paso 64: estos dos estaban adentro del comentario
        }, null, null, knock, 0.8f);

        // Alguien en la vereda del edificio mirando el celular (la luz de la pantalla en la cara).
        Rig phoneGuy = StillPerson(g, "Celular_Vereda", new Vector3(-14.5f, 0f, 1.0f), 180f, RandomLook(new System.Random(613), false), Pose.Standing, FairPerson.Role.Idle);
        // Paso 64: un celular de verdad (Celular.fbx) entre las dos manos; la pantalla le ilumina la cara.
        GameObject phone = Prop(g, "Celular", "Celular", new Vector3(-14.5f, 1.2f, 1.0f), 0f, false);
        // pantalla tenue y luz chiquita: con mas, la cara se quemaba en blanco y no se entendia nada
        SwapMaterial(phone, "LuzPantalla", BMat("PantallaTenue", null, new Color(0.45f, 0.58f, 0.75f), true, 1f));
        Light screen = BLight(g, "Pantalla", new Vector3(-14.5f, 1.3f, 1.0f), new Color(0.6f, 0.75f, 1f), 0.02f, 0.7f); // la luz esta a centimetros de la cara: muy poca
        Npc(phoneGuy, BuildingNPC.Act.Phone, null, phone != null ? phone.transform : null, screen);
    }

    /// <summary>Paso 64: cambia en un modelo los materiales cuyo nombre tiene 'part' (ej. el brillo de una pantalla).</summary>
    private static void SwapMaterial(GameObject model, string part, Material mat)
    {
        if (model == null) return;
        foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>())
        {
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null && ms[i].name.Contains(part)) ms[i] = mat;
            r.sharedMaterials = ms;
        }
    }

    /// <summary>Una cosita que brilla (brasa, pantalla) con su luz chiquita. La mueve BuildingNPC.</summary>
    private static Transform SmallGlow(Transform parent, string name, Vector3 size, Color color, out Light light, float intensity, float range)
    {
        var d = new BDraft { tile = 1f };
        d.Box(-size / 2f, size / 2f);
        GameObject go = BCommit(parent, name, d, BMat("Brillo_" + name, null, color, true, 2f), false);
        light = BLight(go.transform, "Luz", go.transform.position, color, intensity, range);
        return go.transform;
    }

    // ================================================================== objetos de Blender

    /// <summary>
    /// Pone un modelo de Meshes/Edificio. 'yaw' en grados (0 = como viene: el frente mira a -X).
    /// Cada material de Blender pasa a un material PS1 del mismo color ("Luz..." y "Cartel..."
    /// brillan). Con 'collider' le pone una caja del tamaño del modelo. Paso 69: los "Horneado_..."
    /// usan su textura horneada.
    /// </summary>
    /// <summary>
    /// Paso 75: vidrio transparente con el shader PS1 (modo Transparent de Simple Lit): se ve lo
    /// de atras, un poco teñido, con un brillo muy suave. Lo usan los modelos con "Cristal...".
    /// </summary>
    private static Material GlassMat(string name, Color color)
    {
        Material m = BMat(name, null, new Color(color.r, color.g, color.b, 0.22f), true, 0.05f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_BlendModePreserveSpecular", 0f);        // si no, Unity vuelve a la mezcla premultiplicada
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static GameObject Prop(Transform parent, string name, string model, Vector3 pos, float yaw, bool collider)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(BuildingMeshDir + "/" + model + ".fbx");
        if (fbx == null) { Debug.LogWarning("[Callejones] Falta el modelo " + model + ".fbx"); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string n = mats[i].name.Replace(" (Instance)", "");
                // Paso 69: los modelos con textura horneada (Herramientas/modelos_horneados.py) traen
                // un material "Horneado_<Modelo>": se usa la textura del mismo nombre, sin teñir.
                if (n.StartsWith("Horneado_")) { mats[i] = BMat(n, n, Color.white, false, 1f, true); continue; }
                Color c = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : mats[i].color;
                // Paso 75: "Cristal..." = vidrio transparente (las ventanas del colectivo, el furin)
                if (n.StartsWith("Cristal")) { mats[i] = GlassMat("Prop_" + n, c); continue; }
                bool glow = n.StartsWith("Luz") || n.StartsWith("Cartel");
                mats[i] = BMat("Prop_" + n, glow ? null : "Hormigon", c, glow, 1.6f);
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (collider)
        {
            var mf = go.GetComponentInChildren<MeshFilter>();
            if (mf != null)
            {
                var box = mf.gameObject.AddComponent<BoxCollider>();
                box.center = mf.sharedMesh.bounds.center;
                box.size = mf.sharedMesh.bounds.size;
            }
        }
        return go;
    }
}
