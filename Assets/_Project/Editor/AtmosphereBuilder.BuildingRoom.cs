using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 65: la habitacion 4B, atras de la puerta del 3F que pasa a ser el 4F.
///
/// Un cuarto de hospedaje barato y nada mas, como los de Chungking Mansions en Hong Kong (los de
/// Chungking Express, de Wong Kar-wai): cama angosta de caño, mesita con la pava y dos tazas, tele
/// de tubo, ventilador de pie, ventana con cortina a la ciudad, la puerta del baño, pantuflas y el
/// aviso con las reglas en la puerta. Nada raro: despues de la escalera y del 4F, el alivio es el
/// golpe. Lo raro viene despues, cuando quieras salir.
///
/// Medidas: x -4.2 a 0.2, z 3.3 a 7.8 (la pared de las puertas), y 6 a 8.6. La puerta 4B esta en
/// x -2.5 a -1.5. Los muebles son modelos de Blender (Herramientas/modelos_edificio.py, Paso 65).
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 RoomMin = new Vector3(-4.2f, 2 * FloorH, 3.3f);
    private static readonly Vector3 RoomMax = new Vector3(0.2f, 2 * FloorH + 2.6f, 7.8f);

    /// <summary>
    /// Arma el cuarto (antes de FlushDrafts). Devuelve la caja del cuarto, para el director.
    /// Paso 67: 'off' lo corre entero (la copia de la habitacion en los callejones), 'lvl' separa sus
    /// mallas y 'hinge' es la puerta donde va el aviso de adentro.
    /// </summary>
    private static Bounds BuildRoom4B(Transform world, Vector3 off, int lvl, string name, Transform hinge, out AudioSource doorSound)
    {
        Transform g = BGroup(world, name);
        Vector3 P(Vector3 v) => v + off;
        float y = RoomMin.y, top = RoomMax.y;
        float x0 = RoomMin.x, x1 = RoomMax.x, z0 = RoomMin.z, z1 = RoomMax.z;

        // piso, techo y paredes (oeste, este; la sur con el hueco de la ventana)
        D("vinilico", 1.5f, lvl).Box(P(new Vector3(x0, y - 0.2f, z0)), P(new Vector3(x1, y, z1)));
        D("pintura", 1f, lvl).Box(P(new Vector3(x0, top, z0)), P(new Vector3(x1, top + 0.1f, z1)));
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(x0 - 0.2f, y, z0 - 0.2f)), P(new Vector3(x0, top, z1)));
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(x1, y, z0 - 0.2f)), P(new Vector3(x1 + 0.2f, top, z1)));
        float wx0 = -2.7f, wx1 = -1.3f, wy0 = y + 0.9f, wy1 = y + 2.0f;
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(x0, y, z0 - 0.2f)), P(new Vector3(wx0, top, z0)));
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(wx1, y, z0 - 0.2f)), P(new Vector3(x1, top, z0)));
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(wx0, y, z0 - 0.2f)), P(new Vector3(wx1, wy0, z0)));
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(wx0, wy1, z0 - 0.2f)), P(new Vector3(wx1, top, z0)));
        // la pared de las puertas, por dentro, con papel (afuera sigue el azulejo)
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(x0, y, z1 - 0.02f)), P(new Vector3(-2.5f, top, z1)));
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(-1.5f, y, z1 - 0.02f)), P(new Vector3(x1, top, z1)));
        D("papelhab", 1.2f, lvl).Box(P(new Vector3(-2.5f, y + 2.05f, z1 - 0.02f)), P(new Vector3(-1.5f, top, z1)));
        // zocalo
        D("zocalo", 1f, lvl).Box(P(new Vector3(x0, y, z0)), P(new Vector3(x0 + 0.02f, y + 0.1f, z1)));
        D("zocalo", 1f, lvl).Box(P(new Vector3(x1 - 0.02f, y, z0)), P(new Vector3(x1, y + 0.1f, z1)));
        D("zocalo", 1f, lvl).Box(P(new Vector3(x0, y, z0)), P(new Vector3(x1, y + 0.1f, z0 + 0.02f)));

        // la ventana: la ciudad de noche, marco de metal, alfeizar y la cortina a medio cerrar
        BSign(g, "VistaCiudad", BMat("VistaNoche", "Ciudad_Lejos", new Color(0.6f, 0.62f, 0.7f), true, 0.45f), P(new Vector3(-2f, (wy0 + wy1) / 2f, z0 - 0.15f)), new Vector2(wx1 - wx0, wy1 - wy0), Vector3.forward);
        D("metal", 1f, lvl).Box(P(new Vector3(wx0, wy0, z0 - 0.06f)), P(new Vector3(wx1, wy0 + 0.04f, z0 - 0.02f)));
        D("metal", 1f, lvl).Box(P(new Vector3(wx0, wy1 - 0.04f, z0 - 0.06f)), P(new Vector3(wx1, wy1, z0 - 0.02f)));
        D("metal", 1f, lvl).Box(P(new Vector3(wx0, wy0, z0 - 0.06f)), P(new Vector3(wx0 + 0.04f, wy1, z0 - 0.02f)));
        D("metal", 1f, lvl).Box(P(new Vector3(wx1 - 0.04f, wy0, z0 - 0.06f)), P(new Vector3(wx1, wy1, z0 - 0.02f)));
        D("metal", 1f, lvl).Box(P(new Vector3(-2.02f, wy0, z0 - 0.06f)), P(new Vector3(-1.98f, wy1, z0 - 0.02f)));
        D("madera", 1f, lvl).Box(P(new Vector3(wx0 - 0.05f, wy0 - 0.04f, z0)), P(new Vector3(wx1 + 0.05f, wy0, z0 + 0.12f)));
        D("metal", 1f, lvl).Box(P(new Vector3(wx0 - 0.3f, wy1 + 0.12f, z0)), P(new Vector3(wx1 + 0.3f, wy1 + 0.14f, z0 + 0.06f))); // el barral
        Material curtain = BMat("Cortina", "Cortina", Color.white);
        BSign(g, "CortinaIzq", curtain, P(new Vector3(wx0 - 0.05f, (wy0 + wy1) / 2f + 0.02f, z0 + 0.05f)), new Vector2(0.75f, 1.3f), Vector3.forward, true);
        BSign(g, "CortinaDer", curtain, P(new Vector3(wx1 - 0.15f, (wy0 + wy1) / 2f + 0.02f, z0 + 0.05f)), new Vector2(0.45f, 1.3f), Vector3.forward, true);

        // la luz del techo: un plafon calido (con sombras, asi no se filtra por las paredes)
        D("pintura", 1f, lvl).Box(P(new Vector3(-2.25f, top - 0.04f, 5.3f)), P(new Vector3(-1.75f, top, 5.8f)));
        var plafon = new BDraft { tile = 1f };
        plafon.Box(P(new Vector3(-2.18f, top - 0.07f, 5.37f)), P(new Vector3(-1.82f, top - 0.04f, 5.73f)));
        BCommit(g, "Plafon", plafon, BMat("Plafon", null, new Color(1f, 0.9f, 0.72f), true, 1.1f), false);
        BLight(g, "LuzHabitacion", P(new Vector3(-2f, top - 0.25f, 5.55f)), new Color(1f, 0.84f, 0.62f), 1.3f, 5.5f);

        // los muebles (frente de cada modelo = -X con yaw 0)
        Prop(g, "Cama", "Cama", P(new Vector3(-3.72f, y, 4.38f)), 0f, true);                // cabecera a la ventana
        Prop(g, "Mesita", "Mesita", P(new Vector3(-2.95f, y, 3.58f)), 0f, true);
        Prop(g, "Pava", "Pava", P(new Vector3(-2.84f, y + 0.515f, 3.56f)), 90f, false);  // el pico hacia el cuarto
        Prop(g, "Tele", "Tele", P(new Vector3(-0.05f, y, 4.7f)), 0f, true);                 // mira a la cama
        GameObject fan = Prop(g, "Ventilador", "Ventilador", P(new Vector3(-0.75f, y, 3.75f)), 14f, false);
        if (fan != null)
        {
            Transform head = null, blades = null;
            foreach (Transform t in fan.GetComponentsInChildren<Transform>())
            {
                if (t.name == "Cabezal") head = t;
                if (t.name == "Aspas") blades = t;
            }
            // el FBX deja corrido al "nieto" (las aspas quedan en el piso, por bake_space_transform):
            // se las pone delante del cabezal, a 9 cm, que es donde estan en Blender
            if (blades != null) blades.localPosition = new Vector3(-0.09f, 0f, 0f);
            fan.AddComponent<RoomFan>().Setup(head, blades);
            var box = fan.AddComponent<BoxCollider>(); // solo el pie, para no chocar con el cabezal al pasar
            box.center = new Vector3(0f, 0.5f, 0f);
            box.size = new Vector3(0.38f, 1f, 0.38f);
        }
        BSound(g, "Ventilador", "Habitacion_Ventilador", P(new Vector3(-0.75f, y + 1.1f, 3.75f)), 0.3f, 0.6f, 5f, true);
        Prop(g, "Pantuflas", "Pantuflas", P(new Vector3(-3.0f, y, 7.4f)), -90f, false);   // las puntas hacia adentro

        // la puerta del baño (pared este), cerrada; y el aviso en la puerta 4B, del lado de adentro
        // (clara y con marco: oscura se leia como un agujero en la pared)
        BSign(g, "PuertaBano", BMat("PuertaBano", "Hormigon", new Color(0.8f, 0.72f, 0.6f)), P(new Vector3(x1 - 0.01f, y + 1.0f, 6.75f)), new Vector2(0.8f, 2.0f), Vector3.left);
        D("madera", 1f, lvl).Box(P(new Vector3(x1 - 0.04f, y, 6.31f)), P(new Vector3(x1, y + 2.04f, 6.35f)));
        D("madera", 1f, lvl).Box(P(new Vector3(x1 - 0.04f, y, 7.15f)), P(new Vector3(x1, y + 2.04f, 7.19f)));
        D("madera", 1f, lvl).Box(P(new Vector3(x1 - 0.04f, y + 2.0f, 6.31f)), P(new Vector3(x1, y + 2.04f, 7.19f)));
        D("metal", 1f, lvl).Box(P(new Vector3(x1 - 0.06f, y + 0.98f, 6.43f)), P(new Vector3(x1 - 0.01f, y + 1.02f, 6.53f)));
        if (hinge != null)
        {
            Renderer aviso = BSign(hinge, "Aviso", SignMat("Aviso_Cuarto"), hinge.position + new Vector3(0.5f, 1.45f, -0.045f), new Vector2(0.27f, 0.36f), Vector3.back);
            aviso.transform.SetParent(hinge, true);
        }

        doorSound = BSound(g, "PuertaCierra", "Habitacion_Puerta", P(new Vector3(-2f, y + 1f, 7.8f)), 0.9f, 1f, 14f, true);
        if (doorSound != null) { doorSound.loop = false; doorSound.playOnAwake = false; }

        var b = new Bounds();
        b.SetMinMax(P(new Vector3(x0, y - 0.5f, z0)), P(new Vector3(x1, top + 0.5f, z1 - 0.05f)));
        return b;
    }

    /// <summary>
    /// Paso 66: la puerta 4D (pared oeste del 3F/4F) es una puerta de verdad, con bisagra, y atras
    /// tiene un recibidor oscuro. Despues del susto la vecina abre, entra y cierra: se fue a su casa.
    /// La puerta abre hacia adentro (-X). Devuelve la bisagra.
    /// </summary>
    private static Transform BuildNeighborDoor(Transform world)
    {
        float y = 2 * FloorH;
        Transform g = BGroup(world, "Casa4D");
        Transform hinge = BGroup(g, "Puerta4D_Bisagra");
        hinge.position = new Vector3(-9.1f, y, 13f);
        hinge.rotation = Quaternion.Euler(0f, -90f, 0f); // el ancho de la puerta va hacia +Z
        var door = new BDraft { tile = 1f };
        door.Box(new Vector3(0f, 0f, -0.04f), new Vector3(1f, 2.05f, 0.04f));
        BCommit(hinge, "Puerta", door.Fit(1f, 2.05f), BMat("PuertaChapa3D", "Puerta_Chapa", Color.white, false, 1f, true), true);
        // el recibidor: oscuro, con la luz apagada (lo unico que se ve es un perchero y zapatos)
        D("oscuro", 1f, 2).Box(new Vector3(-10.9f, y - 0.2f, 12.75f), new Vector3(-9.2f, y, 14.25f));
        D("negro", 1f, 2).Box(new Vector3(-10.9f, y, 12.75f), new Vector3(-10.7f, y + 2.3f, 14.25f));
        D("negro", 1f, 2).Box(new Vector3(-10.7f, y, 12.75f), new Vector3(-9.2f, y + 2.3f, 12.95f));
        D("negro", 1f, 2).Box(new Vector3(-10.7f, y, 14.05f), new Vector3(-9.2f, y + 2.3f, 14.25f));
        D("negro", 1f, 2).Box(new Vector3(-10.9f, y + 2.3f, 12.75f), new Vector3(-9.2f, y + 2.5f, 14.25f));
        D("metal", 1f, 2).Box(new Vector3(-10.68f, y + 1.6f, 13.9f), new Vector3(-10.6f, y + 1.64f, 14.02f));
        D("zocalo", 1f, 2).Box(new Vector3(-10.6f, y, 13.7f), new Vector3(-10.3f, y + 0.08f, 14.0f));
        return hinge;
    }

    private static Transform FindChildNamed(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
