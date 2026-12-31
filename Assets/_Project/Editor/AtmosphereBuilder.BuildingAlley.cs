using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 67: la 4B da a los callejones.
///
/// Lejos del edificio (unos 300 m, en la misma escena) hay una copia exacta de la habitacion 4B. Su
/// puerta esta en la pared del fondo de un callejon sin salida. Cuando el jugador abre la puerta
/// desde adentro (despues de que se cerro con el adentro), BuildingDirector lo pasa a la copia sin
/// que se note y la puerta se abre al callejon. Es el truco de StairLoop: dos lugares identicos y un
/// salto en el momento en que nada cambia en pantalla.
///
/// Los callejones son las piezas del capitulo 2 (Modulo, Esquina, Cruce y Fondo), armadas a mano:
///
///     F1 (puerta cerrada, campanitas)
///      |
///     M3 -- C1 -- M2 -- E1
///            |          |
///           M4          M1
///            |          |
///           F2          F0 (la puerta 4B)
///
/// Cuando el jugador se aleja y pierde de vista la puerta 4B, ya no esta: queda la pared lisa.
/// La puerta del fondo F1 no abre: del otro lado se oyen campanitas (lo que viene, la feria cerrada).
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 AlleyOffset = new Vector3(302f, -2 * FloorH, 292f); // del cuarto real a la copia
    private static string PrefabDir => Root + "/Prefabs";

    /// <summary>Lo que el director necesita saber de los callejones (se arma antes de FlushDrafts).</summary>
    private class AlleyData
    {
        public Transform door; public Bounds copy; public AudioSource sound; public Vector3 offset;
        public GameObject withDoor, withoutDoor; public Vector3 doorPoint, lockedPoint;
        public PortalDoor doorF1, doorF2; // Paso 68: las puertas de chapa de los fondos
    }

    private static AlleyData BuildAlley(Transform world)
    {
        Transform g = BGroup(world, "Callejones4B");
        Vector3 off = AlleyOffset;
        Vector3 door = new Vector3(-2f, 2 * FloorH, 7.9f) + off;   // el centro de la puerta, abajo
        float wz0 = 7.8f + off.z, wz1 = 8f + off.z;                  // la pared de la puerta

        // ---- la pared con la puerta 4B (y su luz), y la misma pared lisa para cuando ya no esta
        Material wall = PrefabMaterial("Fondo", "ParedN") ?? Mat("hormigon");
        Transform withDoor = BGroup(g, "ConPuerta");
        var w = new BDraft { tile = 1f };
        w.Box(new Vector3(door.x - 1.5f, door.y, wz0), new Vector3(door.x - 0.5f, door.y + 3f, wz1));
        w.Box(new Vector3(door.x + 0.5f, door.y, wz0), new Vector3(door.x + 1.5f, door.y + 3f, wz1));
        w.Box(new Vector3(door.x - 0.5f, door.y + 2.05f, wz0), new Vector3(door.x + 0.5f, door.y + 3f, wz1));
        BCommit(withDoor, "Pared", w, wall, true);
        Transform hinge = BGroup(withDoor, "Puerta4B_Callejon");
        hinge.position = new Vector3(door.x - 0.5f, door.y, door.z);
        var leaf = new BDraft { tile = 1f };
        leaf.Box(new Vector3(0f, 0f, -0.04f), new Vector3(1f, 2.05f, 0.04f));
        BCommit(hinge, "Puerta", leaf.Fit(1f, 2.05f), BMat("PuertaChapa3D", "Puerta_Chapa", Color.white, false, 1f, true), true);
        BSign(withDoor, "Numero4B", SignMat("Puerta_4B"), new Vector3(door.x, door.y + 2.28f, wz1 + 0.01f), new Vector2(0.5f, 0.25f), Vector3.forward);
        BLight(withDoor, "LuzPuerta4B", new Vector3(door.x, door.y + 2.45f, wz1 + 0.55f), new Color(1f, 0.72f, 0.42f), 0.5f, 2.4f);
        Transform withoutDoor = BGroup(g, "SinPuerta");
        var solid = new BDraft { tile = 1f };
        solid.Box(new Vector3(door.x - 1.5f, door.y, wz0), new Vector3(door.x + 1.5f, door.y + 3f, wz1));
        BCommit(withoutDoor, "Pared", solid, wall, true);
        withoutDoor.gameObject.SetActive(false);

        // ---- la copia de la habitacion (con el aviso en la puerta de la copia)
        Bounds copy = BuildRoom4B(world, off, 7, "Habitacion4B_Copia", hinge, out AudioSource copySound);

        // ---- los callejones (centro de cada pieza; las celdas son de 3 m y los modulos de 3 x 6)
        float cx = door.x, cz = wz1 + 1.5f;                          // F0: la celda de la puerta
        Piece(g, "Fondo", new Vector3(cx, 0f, cz), 180f, "ParedN", "FachadaN", "Sets");
        Piece(g, "Modulo", new Vector3(cx, 0f, cz + 4.5f), 0f);
        Piece(g, "Esquina", new Vector3(cx, 0f, cz + 9f), 0f);
        Piece(g, "Modulo", new Vector3(cx + 4.5f, 0f, cz + 9f), 90f);
        Piece(g, "Cruce", new Vector3(cx + 9f, 0f, cz + 9f), 0f);
        Piece(g, "Modulo", new Vector3(cx + 13.5f, 0f, cz + 9f), 90f);
        Piece(g, "Fondo", new Vector3(cx + 18f, 0f, cz + 9f), 90f, "ParedN", "FachadaN", "Sets");
        Piece(g, "Modulo", new Vector3(cx + 9f, 0f, cz + 4.5f), 0f);
        Piece(g, "Fondo", new Vector3(cx + 9f, 0f, cz), 180f, "ParedN", "FachadaN", "Sets");

        // ---- Paso 68: las puertas de chapa de los dos fondos son puertas-portal. La del este tiene
        // campanitas del otro lado (amortiguadas) y la primera vez da a la feria cerrada.
        Vector3 locked = new Vector3(cx + 19.4f, 0f, cz + 9f);
        PortalDoor f1 = BuildPortalDoor(g, "PuertaCallejonF1", locked, Vector3.left, "Callejones", wall, 3f, 3f, "Puerta_2C");
        PortalDoor f2 = BuildPortalDoor(g, "PuertaCallejonF2", new Vector3(cx + 9f, 0f, cz - 1.4f), Vector3.forward, "Callejones", wall, 3f, 3f, "Puerta_5A");
        AudioSource bells = BSound(g, "Campanitas", "Pista_Campanillas", locked + new Vector3(0.9f, 1.2f, 0f), 0.35f, 1f, 10f, true);
        if (bells != null) bells.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 900f;
        BLight(g, "LuzRendija", locked + new Vector3(-0.15f, 0.05f, 0f), new Color(1f, 0.55f, 0.3f), 0.25f, 1.2f); // luz por debajo de la puerta

        // ---- el aire de los callejones
        BSound(g, "Viento", "Ambiente_Viento", new Vector3(cx + 6f, 2f, cz + 6f), 0.3f, 6f, 30f, true);

        return new AlleyData
        {
            door = hinge, copy = copy, sound = copySound, offset = off, withDoor = withDoor.gameObject,
            withoutDoor = withoutDoor.gameObject, doorPoint = new Vector3(door.x, door.y + 1f, wz1 + 0.05f), lockedPoint = locked,
            doorF1 = f1, doorF2 = f2,
        };
    }

    /// <summary>Pone una pieza de los callejones (prefab del capitulo 2) y le saca los hijos que se pidan.</summary>
    private static GameObject Piece(Transform parent, string prefab, Vector3 pos, float yaw, params string[] remove)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + prefab + ".prefab");
        if (asset == null) { Debug.LogWarning("[Callejones] Falta el prefab " + prefab); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        // aca no hay cinta ni director del laberinto: el modulo queda siempre abierto (sin el bloqueo)
        CorridorSegment seg = go.GetComponent<CorridorSegment>();
        if (seg != null) seg.SetStartVariant();
        // sin los telones de niebla de las conexiones: en el capitulo 2 tapan las bocas que la cinta
        // todavia no armo; aca todas las bocas dan a otra pieza o a una pared, y se veian negros
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name.StartsWith("Conexion_")) Object.DestroyImmediate(t.gameObject);
        foreach (string n in remove)
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == n) Object.DestroyImmediate(t.gameObject);
        return go;
    }

    /// <summary>El material de una parte de un prefab (para que la pared nueva sea igual a las del callejon).</summary>
    private static Material PrefabMaterial(string prefab, string part)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + prefab + ".prefab");
        if (asset == null) return null;
        foreach (Renderer r in asset.GetComponentsInChildren<Renderer>(true))
            if (r.name == part || r.transform.parent != null && r.transform.parent.name == part) return r.sharedMaterial;
        return null;
    }
}
