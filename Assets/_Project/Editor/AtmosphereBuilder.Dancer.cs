using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 51: arma "Bailarina" (FairDancer): la que baila en el escenario durante el show, con una
/// mascara de gato. Es uno de los cuerpos de la gente (Yukata con rodete) con una vestimenta propia,
/// mas detallada que las demas: Models/Gente/Looks/Gente_Bailarin.png, de 256 px (las otras son de
/// 128). La genera Herramientas/generar_bailarin.py a partir de Gente_YukataRoja.png (misma UV):
/// tela negra con huellas de gato color crema, ribete rojo y obi rojo con hilos dorados.
///
/// La mascara es la misma de los puestos (MaskModel, MaskKind.Gato), pegada al hueso de la cabeza.
/// Lo arma Callejones > Feria de dia (capitulo 1).
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 DancerPos = new Vector3(29.2f, 0.5f, 2.7f); // adelante en el escenario, al costado del tambor
    private const float DancerYaw = 270f; // mira al publico (oeste)

    private static void BuildFairDancer(Transform world)
    {
        if (!EnsurePeopleAssets()) { Debug.LogWarning("[Callejones] Sin Gente.fbx: no hay bailarina."); return; }
        SetupDancerTexture();

        Transform root = Group(world, "Bailarina");
        root.position = DancerPos;
        root.rotation = Quaternion.Euler(0f, DancerYaw, 0f);
        Transform head = AttachPeopleModel(root, "Bailarin", "Quieto");
        Transform model = root.Find("Modelo");

        // Que siga animando aunque no se vea (el baile se suma encima de la animacion cada cuadro).
        Animator anim = model.GetComponent<Animator>();
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // La mascara: delante de la cara, un poco arriba del hueso de la cabeza (que esta en el cuello).
        var d = new MeshDraft();
        MaskModel(d, Vector3.zero, 1f, MaskKind.Gato);
        GameObject mask = FairDraft(head, "Mascara", d, ItemsMaterial(), false);
        mask.transform.position = head.position + root.forward * 0.115f + Vector3.up * 0.1f;
        mask.transform.rotation = Quaternion.LookRotation(root.forward, Vector3.up);
        mask.transform.localScale = Vector3.one * 0.85f;

        root.gameObject.AddComponent<FairDancer>().Setup(model.gameObject,
            FindDeep(model, "Cadera"), FindDeep(model, "Pecho"), head,
            FindDeep(model, "BrazoDer"), FindDeep(model, "AntebrazoDer"), FindDeep(model, "ManoDer"),
            FindDeep(model, "BrazoIzq"), FindDeep(model, "AntebrazoIzq"), FindDeep(model, "ManoIzq"));
        // El cuerpo arranca apagado: aparece con el show (FairDancer).
        model.gameObject.SetActive(false);
    }

    /// <summary>La textura de 256 px, sin filtro, como las otras vestimentas.</summary>
    private static void SetupDancerTexture()
    {
        string path = PeopleLooksDir + "/Gente_Bailarin.png";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning("[Callejones] Falta " + path + " (Herramientas/generar_bailarin.py)."); return; }
        if (ti.filterMode == FilterMode.Point && ti.mipmapEnabled && ti.textureCompression == TextureImporterCompression.Uncompressed) return;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.SaveAndReimport();
    }
}
