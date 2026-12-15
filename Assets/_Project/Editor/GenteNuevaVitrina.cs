using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Paso 53: Callejones > Gente nueva > Mostrar en la escena. Pone las cinco personas nuevas
/// (Models/GenteNueva) en fila, delante de donde empieza el jugador, para verlas. Dale Play: el que
/// esta en el medio camina en el lugar y los demas hacen otras animaciones (quieto, mostrador,
/// senalar, saludar), una despues de la otra.
///
/// Es solo para mirar: "Quitar de la escena" las saca. Si guardas la escena con ellas puestas,
/// quedan guardadas (no rompe nada, pero conviene quitarlas antes de guardar).
/// </summary>
public static class GenteNuevaVitrina
{
    private const string Dir = "Assets/_Project/Models/GenteNueva/";
    private const string RootName = "VitrinaGenteNueva";
    private static readonly string[] Names = { "Vendedor", "Senora", "Chica", "Muchacho", "Senor" };
    private static readonly string[] States = { "Mostrador", "Quieto", "Caminar", "Senalar", "Saludar" };

    [MenuItem("Callejones/Gente nueva/Mostrar en la escena", priority = 70)]
    private static void Show()
    {
        Hide();
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir + "GenteNueva.controller");
        if (ctrl == null) { Debug.LogWarning("[Callejones] Falta " + Dir + "GenteNueva.controller"); return; }

        // Delante del jugador (si hay), mirandolo.
        GameObject player = GameObject.FindWithTag("Player");
        Vector3 origin = player != null ? player.transform.position : Vector3.zero;
        Vector3 forward = player != null ? player.transform.forward : Vector3.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        float groundY = Ground(origin + Vector3.up * 0.5f); // el piso donde esta parado el jugador
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Mostrar gente nueva");
        for (int i = 0; i < Names.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + Names[i] + ".fbx");
            if (prefab == null) { Debug.LogWarning("[Callejones] Falta " + Names[i] + ".fbx"); continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            go.name = Names[i];
            Vector3 pos = origin + forward * 4.5f + right * ((i - 2) * 0.9f);
            pos.y = groundY;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(-forward);
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            go.AddComponent<VitrinaGesto>().Setup(States[i]);
        }
        Selection.activeGameObject = root;
        Debug.Log("[Callejones] Gente nueva en la escena. Dale Play para verlas moverse.");
    }

    [MenuItem("Callejones/Gente nueva/Quitar de la escena", priority = 71)]
    private static void Hide()
    {
        var old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
    }

    private static float Ground(Vector3 p)
    {
        // Hacia abajo, ignorando al jugador (su CharacterController tambien es un collider).
        float best = float.MaxValue, y = 0f;
        foreach (RaycastHit hit in Physics.RaycastAll(p, Vector3.down, 6f))
        {
            if (hit.collider.GetComponent<CharacterController>() != null) continue;
            if (hit.distance < best) { best = hit.distance; y = hit.point.y; }
        }
        return y;
    }
}
