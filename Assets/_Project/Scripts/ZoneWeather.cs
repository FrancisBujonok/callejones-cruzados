using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 88: quien manda sobre la luz ambiente y la niebla.
///
/// Antes cada zona (pileta, azotea, sentō) guardaba lo que habia al entrar y lo devolvia al salir. Si
/// pasabas derecho de una a otra por una puerta, el orden salia mal: el sentō ponia su vapor y recien
/// despues la azotea "devolvia" la noche, y el sentō quedaba oscuro y sin vapor. Ahora hay una pila: la
/// ultima zona que entro es la que se ve; cuando una se va, vuelve la que estaba abajo, o la noche del
/// capitulo si no queda ninguna.
/// </summary>
public static class ZoneWeather
{
    private class Look
    {
        public object who;
        public Color sky, equator, ground, fog;
        public float density;
    }

    private static readonly List<Look> stack = new List<Look>();
    private static AmbientMode baseMode;
    private static Color baseSky, baseEquator, baseGround, baseFog;
    private static float baseDensity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear() => stack.Clear();          // al darle Play, sin restos de la vez anterior

    /// <summary>true si esta zona es la que se esta viendo (la de arriba de la pila).</summary>
    public static bool IsOn(object who) => stack.Count > 0 && stack[stack.Count - 1].who == who;

    public static void On(object who, Color sky, Color equator, Color ground, Color fog, float density)
    {
        if (stack.Count == 0)                               // la noche del capitulo, para devolverla al final
        {
            baseMode = RenderSettings.ambientMode;
            baseSky = RenderSettings.ambientSkyColor; baseEquator = RenderSettings.ambientEquatorColor; baseGround = RenderSettings.ambientGroundColor;
            baseFog = RenderSettings.fogColor; baseDensity = RenderSettings.fogDensity;
        }
        stack.RemoveAll(l => l.who == who);
        stack.Add(new Look { who = who, sky = sky, equator = equator, ground = ground, fog = fog, density = density });
        Apply();
    }

    public static void Off(object who)
    {
        if (stack.RemoveAll(l => l.who == who) > 0) Apply();
    }

    private static void Apply()
    {
        if (stack.Count == 0)
        {
            RenderSettings.ambientMode = baseMode;
            Set(baseSky, baseEquator, baseGround, baseFog, baseDensity);
            return;
        }
        Look top = stack[stack.Count - 1];
        RenderSettings.ambientMode = AmbientMode.Trilight;
        Set(top.sky, top.equator, top.ground, top.fog, top.density);
    }

    private static void Set(Color sky, Color equator, Color ground, Color fog, float density)
    {
        RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
        RenderSettings.fogColor = fog; RenderSettings.fogDensity = density;
    }
}
