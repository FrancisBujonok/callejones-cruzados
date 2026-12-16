using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Parte de AtmosphereBuilder: Paso 54, el celular de mamá (PhoneView + MamaChat).
///
/// Arma el objeto "Celular" con su PhoneView y le pasa lo que necesita:
/// - Letras: IBM Plex Sans (normal y seminegrita) y IBM Plex Mono (licencia OFL, Fonts/IBMPlex-OFL.txt).
///   Se convierten a fuentes de TextMeshPro una sola vez, como DotGothic16.
/// - Imágenes de Textures/UI: la carcasa (UI_Cel_Carcasa, Herramientas/celular_carcasa.py en Blender)
///   y las piezas blancas que se tiñen (Herramientas/generar_ui_celular.py).
/// - Sonidos de Audio/Celular_*.wav (Herramientas/sonidos_celular.py).
///
/// Lo llama Callejones > Feria de dia (capitulo 1). Para probar sin reconstruir toda la feria:
/// Callejones > Celular de mamá (rearmar), con la escena de la feria abierta.
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string PlexSansFile = FontsDir + "/IBMPlexSans-Regular.ttf";
    private const string PlexSansBoldFile = FontsDir + "/IBMPlexSans-SemiBold.ttf";
    private const string PlexMonoFile = FontsDir + "/IBMPlexMono-Regular.ttf";

    // Los caracteres del celular: los de los menus y algunos mas de los mensajes.
    private const string PhoneChars = UiChars + "…·ª";

    [MenuItem("Callejones/Celular de mamá (rearmar)", priority = 38)]
    private static void RebuildPhoneMenu()
    {
        var controller = Object.FindFirstObjectByType<FirstPersonController>();
        BuildPhone(controller);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Callejones] Celular de mamá rearmado. Guardá la escena (Ctrl+S).");
    }

    private static PhoneView BuildPhone(FirstPersonController controller)
    {
        // Si ya hay uno (de una pasada anterior), se rehace de cero.
        foreach (PhoneView old in Object.FindObjectsByType<PhoneView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);

        TMP_FontAsset sans = EnsurePhoneFont(PlexSansFile, "IBMPlexSans SDF");
        TMP_FontAsset bold = EnsurePhoneFont(PlexSansBoldFile, "IBMPlexSans SemiBold SDF");
        TMP_FontAsset mono = EnsurePhoneFont(PlexMonoFile, "IBMPlexMono SDF");

        // Bordes del 9-slice en pixeles de la imagen (sale al doble: 2 px por unidad de interfaz).
        Sprite[] sprites =
        {
            PhoneSprite("UI_Cel_Carcasa", Vector4.zero),
            PhoneSprite("UI_Cel_Pantalla", new Vector4(58, 58, 58, 58)),
            PhoneSprite("UI_Cel_Burbuja_Ella", new Vector4(30, 30, 30, 30)),
            PhoneSprite("UI_Cel_Burbuja_Yo", new Vector4(30, 30, 30, 30)),
            PhoneSprite("UI_Cel_Redondo", new Vector4(18, 18, 18, 18)),
            PhoneSprite("UI_Cel_Circulo", Vector4.zero),
            PhoneSprite("UI_Cel_Brillo", Vector4.zero),
            PhoneSprite("UI_Cel_Sombra", Vector4.zero),
        };
        string[] names = { "Celular_Mensaje", "Celular_Enviar", "Celular_NoEnviado", "Celular_Sacar", "Celular_Guardar" };
        var clips = new AudioClip[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + names[i] + ".wav");
            if (clips[i] == null) Debug.LogWarning("[Callejones] Falta Audio/" + names[i] + ".wav (Herramientas/sonidos_celular.py).");
        }

        var go = new GameObject("Celular", typeof(RectTransform));
        go.layer = UiLayer;
        Undo.RegisterCreatedObjectUndo(go, "Crear Celular");
        var view = go.AddComponent<PhoneView>();
        view.Setup(sans, bold, mono, sprites, clips, controller);
        EditorUtility.SetDirty(view);
        return view;
    }

    /// <summary>Crea (una sola vez) una fuente de TextMeshPro a partir de un .ttf, igual que EnsureLegibleFont.</summary>
    private static TMP_FontAsset EnsurePhoneFont(string ttfPath, string assetName)
    {
        string assetPath = FontsDir + "/" + assetName + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (asset != null) return asset;
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null)
        {
            Debug.LogWarning("[Callejones] No encuentro " + ttfPath + ": el celular usa la fuente por defecto.");
            return TMP_Settings.defaultFontAsset;
        }
        // 64 de muestra y 8 de margen: esta fuente se ve grande y nitida (no pasa por las 240 lineas).
        asset = TMP_FontAsset.CreateFontAsset(font, 64, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (asset == null) return TMP_Settings.defaultFontAsset;
        asset.name = assetName;
        AssetDatabase.CreateAsset(asset, assetPath);
        asset.atlasTextures[0].name = assetName + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = assetName + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        asset.TryAddCharacters(PhoneChars, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.Log("[Callejones] " + assetName + " no tiene: " + missing);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    /// <summary>
    /// Importa un PNG del celular como Sprite suave (no pixelado: esta interfaz va nitida).
    /// 200 pixeles por unidad: la imagen esta al doble de tamano, asi en pantallas grandes no se ve borrosa.
    /// </summary>
    private static Sprite PhoneSprite(string name, Vector4 border)
    {
        string path = UiDir + "/" + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("[Callejones] Falta " + path + ".");
            return null;
        }
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spritePixelsPerUnit = 200f;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteBorder = border;
        settings.filterMode = FilterMode.Bilinear;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = true;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.npotScale = TextureImporterNPOTScale.None;
        importer.SetTextureSettings(settings);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
