using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Paso 63: la luz del capitulo 3.
///
/// Antes la escena usaba el perfil de la feria (FeriaVolume, pensado para el atardecer). Ahora tiene
/// el suyo, EdificioVolume: los tubos y los carteles brillan (bloom), el blanco tira apenas a verde
/// de fluorescente, las sombras a azul verdoso y las luces a calido (split toning), menos color,
/// mas contraste, grano de pelicula y viñeta. Ademas:
/// - luz ambiente de tres tonos (cielo, horizonte, suelo) en vez de un solo color plano;
/// - la luna hace sombras suaves (el patio y la calle tienen profundidad);
/// - dos luces chicas hacen sombras: la lampara de la recepcion y la luz de la 4B (justo donde
///   pasan los sustos). Mas luces con sombra hacian caer el juego a 4 cuadros por segundo.
/// Inspiracion: la luz de Silent Hill 2 y de "Kairo" (Kiyoshi Kurosawa): verde sucio, negros que
/// se comen la imagen, y una luz calida que llama.
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string BuildingVolumePath = Root + "/Materials/Edificio/EdificioVolume.asset";
    // Solo las dos luces chicas: cada luz puntual con sombra dibuja la escena 6 veces. Con seis luces
    // grandes el juego caia a 4 cuadros por segundo; con estas dos queda en ~150.
    private static readonly string[] ShadowLights = { "LamparaMostrador", "LuzPuerta4B", "LuzHabitacion" }; // Paso 65: la del cuarto

    private static void SetupBuildingLighting(Transform world)
    {
        // ambiente de tres tonos
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.06f, 0.07f, 0.1f);
        RenderSettings.ambientEquatorColor = new Color(0.065f, 0.068f, 0.075f);
        RenderSettings.ambientGroundColor = new Color(0.045f, 0.04f, 0.035f);

        // la luna con sombras suaves; las luces clave tambien
        foreach (Light l in world.GetComponentsInChildren<Light>(true))
        {
            if (l.type == LightType.Directional)
            {
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.55f;
                continue;
            }
            if (System.Array.IndexOf(ShadowLights, l.name) < 0) continue;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.8f;
            l.shadowNearPlane = 0.1f;
        }
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { l.shadows = LightShadows.Soft; l.shadowStrength = 0.55f; }

        // el perfil de post-proceso propio
        Volume volume = Object.FindFirstObjectByType<Volume>();
        if (volume == null)
        {
            var go = new GameObject("Global Volume");
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
        }
        volume.sharedProfile = BuildingVolumeProfile();
    }

    private static VolumeProfile BuildingVolumeProfile()
    {
        EnsureFolder(BuildingMatDir);
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BuildingVolumePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, BuildingVolumePath);
        }

        Bloom bloom = VolComp<Bloom>(profile);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(0.75f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(0.95f, 1f, 0.96f));

        Tonemapping tone = VolComp<Tonemapping>(profile);
        tone.mode.Override(TonemappingMode.Neutral);

        ColorAdjustments color = VolComp<ColorAdjustments>(profile);
        color.postExposure.Override(-0.15f);
        color.contrast.Override(18f);
        color.saturation.Override(-18f);
        color.colorFilter.Override(new Color(0.96f, 1f, 0.97f));

        WhiteBalance wb = VolComp<WhiteBalance>(profile);
        wb.temperature.Override(-8f);
        wb.tint.Override(5f);   // verde de tubo fluorescente

        SplitToning split = VolComp<SplitToning>(profile);
        split.shadows.Override(new Color(0.47f, 0.5f, 0.52f));   // apenas: si no, el rojo del 4F se vuelve azul
        split.highlights.Override(new Color(0.58f, 0.54f, 0.47f));
        split.balance.Override(-10f);

        Vignette vig = VolComp<Vignette>(profile);
        vig.intensity.Override(0.34f);
        vig.smoothness.Override(0.45f);
        vig.color.Override(Color.black);

        FilmGrain grain = VolComp<FilmGrain>(profile);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.3f);
        grain.response.Override(0.8f);

        ChromaticAberration ca = VolComp<ChromaticAberration>(profile);
        ca.intensity.Override(0.05f); // mas, y las rejas de las barandas se llenan de arcoiris

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    /// <summary>El componente T del perfil (lo crea y lo guarda dentro del asset si no estaba).</summary>
    private static T VolComp<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T c;
        if (profile.TryGet(out c)) { c.active = true; return c; }
        c = profile.Add<T>(true);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }
}
