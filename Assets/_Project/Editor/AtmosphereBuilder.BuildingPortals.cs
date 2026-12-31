using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 68: arma las puertas-portal (PortalDoor) y la red que decide a donde da cada una
/// (PortalNetwork). Todas son la misma puerta de chapa del edificio, con un numero distinto: esa es
/// la regla que el jugador puede aprender ("las puertas de chapa no son lo que parecen").
/// </summary>
public static partial class AtmosphereBuilder
{
    /// <summary>
    /// Una pared de 'wallWidth' x 'wallHeight' con el hueco de la puerta, la hoja con bisagra (abre
    /// hacia el jugador), el plano del portal y los marcos 'Marco' y 'Llegada'.
    /// 'center': el centro del hueco a nivel del piso, en la cara de la pared del lado del lugar.
    /// 'outDir': hacia el lugar (donde esta el que la abre). 'label': el numero en la chapita.
    /// 'wallTile': cada cuantos metros se repite la textura de la pared (Paso 69).
    /// </summary>
    private static PortalDoor BuildPortalDoor(Transform parent, string name, Vector3 center, Vector3 outDir, string place, Material wallMat, float wallWidth, float wallHeight, string label, float wallTile = 1f)
    {
        outDir.y = 0f; outDir.Normalize();
        Transform g = BGroup(parent, name);
        Quaternion into = Quaternion.LookRotation(-outDir);

        // la pared con el hueco (en coordenadas de la puerta: +Z hacia adentro de la pared)
        Transform w = BGroup(g, "Pared");
        w.SetPositionAndRotation(center, into);
        float hw = wallWidth / 2f;
        var wall = new BDraft { tile = wallTile };   // Paso 69: las paredes nuevas cubren 3 m con una textura
        wall.Box(new Vector3(-hw, 0f, 0f), new Vector3(-0.5f, wallHeight, 0.2f));
        wall.Box(new Vector3(0.5f, 0f, 0f), new Vector3(hw, wallHeight, 0.2f));
        wall.Box(new Vector3(-0.5f, 2.05f, 0f), new Vector3(0.5f, wallHeight, 0.2f));
        BCommit(w, "Pared", wall, wallMat, true);
        var jamb = new BDraft { tile = 1f };                       // el marco de metal
        jamb.Box(new Vector3(-0.56f, 0f, -0.02f), new Vector3(-0.5f, 2.11f, 0.02f));
        jamb.Box(new Vector3(0.5f, 0f, -0.02f), new Vector3(0.56f, 2.11f, 0.02f));
        jamb.Box(new Vector3(-0.56f, 2.05f, -0.02f), new Vector3(0.56f, 2.11f, 0.02f));
        BCommit(w, "Marco", jamb, Mat("metal"), false);

        // la hoja: bisagra a la izquierda (mirando la puerta), abre hacia afuera
        Transform hinge = BGroup(w, "Bisagra");
        hinge.localPosition = new Vector3(-0.5f, 0f, 0.06f);
        hinge.localRotation = Quaternion.identity;
        var leaf = new BDraft { tile = 1f };
        leaf.Box(new Vector3(0f, 0f, -0.03f), new Vector3(1f, 2.05f, 0.03f));
        BCommit(hinge, "Hoja", leaf.Fit(1f, 2.05f), BMat("PuertaChapa3D", "Puerta_Chapa", Color.white, false, 1f, true), true);
        var knob = new BDraft { tile = 1f };
        knob.Box(new Vector3(0.84f, 0.98f, -0.08f), new Vector3(0.9f, 1.04f, -0.03f));
        BCommit(hinge, "Picaporte", knob, Mat("metal"), false);

        // la chapita con el numero y el plano del portal (adentro del hueco, detras de la hoja)
        if (!string.IsNullOrEmpty(label))
            BSign(g, "Numero", SignMat(label), center + Vector3.up * 2.3f + outDir * 0.01f, new Vector2(0.5f, 0.25f), outDir);
        Renderer view = BSign(g, "Vista", PortalViewMaterial(), center - outDir * 0.12f + Vector3.up * 1.03f, new Vector2(1.0f, 2.06f), outDir);

        // los marcos del portal
        Transform frame = BGroup(g, "Marco");
        frame.SetPositionAndRotation(center, into);
        Transform arrival = BGroup(g, "Llegada");
        arrival.SetPositionAndRotation(center + outDir * 0.8f, Quaternion.LookRotation(outDir));

        var door = g.gameObject.AddComponent<PortalDoor>();
        door.Setup(hinge, 100f, frame, arrival, view, PortalViewMaterial(), place, null);
        return door;
    }

    private static Material PortalViewMaterial()
    {
        string path = BuildingMatDir + "/PortalVista.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Callejones/Portal"));
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }
}
