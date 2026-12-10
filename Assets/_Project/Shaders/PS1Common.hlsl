// Callejones (Paso 45): lo que comparten los shaders del juego (PS1 Lit y PS1 Interior):
// el temblor de los vertices y los pocos colores (PS1:), la niebla del color del cielo (CIELO:)
// y la profundidad verdadera (PROFUNDIDAD:). Antes estaba todo en PS1LitForwardPass.hlsl.
// Se incluye despues de Core.hlsl (o Lighting.hlsl).
#ifndef CALLEJONES_PS1_COMMON_INCLUDED
#define CALLEJONES_PS1_COMMON_INCLUDED

// PS1: variables globales. Las escribe RetroSettings con Shader.SetGlobalFloat.
// Con valor 0, el efecto correspondiente queda apagado.
float _PS1SnapResolution;   // alto de la grilla de vertices (ej. 160)
float _PS1ColorLevels;      // niveles por canal de color (ej. 32, como la PS1)
float _PS1DitherStrength;   // 0 = sin dithering, 1 = dithering completo

// PS1: la consola no tenia precision por debajo del pixel. Cada vertice se
// "redondea" a una grilla de pantalla, y por eso la geometria tiembla al moverse.
float4 PS1SnapVertex(float4 positionCS)
{
    if (_PS1SnapResolution <= 0.0 || positionCS.w <= 0.0001)
        return positionCS;

    float2 grid = float2(_PS1SnapResolution * _ScreenParams.x / _ScreenParams.y, _PS1SnapResolution) * 0.5;
    float2 ndc = positionCS.xy / positionCS.w;
    ndc = round(ndc * grid) / grid;
    positionCS.xy = ndc * positionCS.w;
    return positionCS;
}

// PS1: color de pocos bits con dithering ordenado (matriz de Bayer 4x4).
// Se cuantiza en un espacio aproximado a sRGB para que las sombras no se aplasten.
static const float kPS1Bayer[16] =
{
     0.0,  8.0,  2.0, 10.0,
    12.0,  4.0, 14.0,  6.0,
     3.0, 11.0,  1.0,  9.0,
    15.0,  7.0, 13.0,  5.0
};

half3 PS1Quantize(half3 color, float2 pixel)
{
    if (_PS1ColorLevels <= 0.0)
        return color;

    uint2 p = uint2(pixel) % 4u;
    float threshold = (kPS1Bayer[p.y * 4u + p.x] + 0.5) / 16.0 - 0.5;

    float3 c = pow(max(float3(color), 0.0), 1.0 / 2.2);
    c = floor(c * _PS1ColorLevels + threshold * _PS1DitherStrength + 0.5) / _PS1ColorLevels;
    return half3(pow(max(c, 0.0), 2.2));
}

// CIELO: niebla del color del cielo (Paso 20). Las variables las escribe SkyFog (Main Camera)
// copiando el degrade del material del cielo. Sin SkyFog, la niebla es la de siempre.
float _CallejonesSkyFogOn;          // 1 = encendida
float4 _CallejonesSkyHorizon;       // colores del degrade, en espacio lineal
float4 _CallejonesSkyGlow;
float4 _CallejonesSkyMid;
float4 _CallejonesSkyZenith;
float4 _CallejonesSkyHeights;       // x, y, z: alturas del degrade (grados); w: peso de lo vertical

// El color que tiene el cielo detras de este punto, sin estrellas ni nubes: el mismo degrade
// que dibuja CieloNocturno.shader.
half3 CallejonesSkyColor(float3 dir)
{
    float4 h = _CallejonesSkyHeights;
    float elev = degrees(asin(clamp(dir.y, -1.0, 1.0)));
    float t1 = saturate((elev - h.x) / max(h.y - h.x, 0.01));
    float t2 = saturate((elev - h.y) / max(h.z - h.y, 0.01));
    float t3 = saturate((elev - h.z) / max(90.0 - h.z, 0.01));
    float3 sky = lerp(_CallejonesSkyHorizon.rgb, _CallejonesSkyGlow.rgb, smoothstep(0.0, 1.0, t1));
    sky = lerp(sky, _CallejonesSkyMid.rgb, smoothstep(0.0, 1.0, t2));
    return half3(lerp(sky, _CallejonesSkyZenith.rgb, t3));
}

// Niebla lineal medida desde la camara (no por profundidad), con lo vertical atenuado para que
// las alturas de los edificios se sigan leyendo, y tenida con el cielo de atras.
half3 CallejonesMixFog(half3 color, float3 positionWS, float fogCoord)
{
#if defined(FOG_LINEAR)
    if (_CallejonesSkyFogOn > 0.5)
    {
        float3 d = positionWS - _WorldSpaceCameraPos;
        float distance = length(float3(d.x, d.y * _CallejonesSkyHeights.w, d.z));
        // unity_FogParams.z = -1 / (fin - inicio), unity_FogParams.w = fin / (fin - inicio)
        float visible = saturate(distance * unity_FogParams.z + unity_FogParams.w);
        return lerp(CallejonesSkyColor(normalize(d)), color, visible);
    }
#endif
    return MixFog(color, fogCoord);
}

// PROFUNDIDAD (Paso 45): los vertices saltan a la grilla de pantalla (PS1SnapVertex), y con ellos se
// inclina la profundidad de cada triangulo. Dos superficies muy juntas (una ventana sobre su pared,
// un cartel sobre su pared) se inclinaban distinto y se pisaban: al caminar titilaban por triangulos.
// Aca la profundidad se recalcula: se toma el plano verdadero del triangulo (positionWS siempre cae
// sobre el, y sus derivadas dan la normal) y se lo corta con el rayo que sale de la camara por este
// pixel. Lo que se ve sigue temblando como en la PS1; solo el orden de lo que tapa a que deja de
// depender de la grilla.
// Al escribir la profundidad a mano la GPU ya no aplica el "Offset" del material, asi que
// el corrimiento (_PS1DepthOffset del material) se aplica aca con la misma idea: cuanto mas de costado se ve la superficie, mas se
// adelanta (negativo = hacia la camara).
float CallejonesDeviceDepth(float3 positionWS)
{
    float4 positionCS = TransformWorldToHClip(positionWS);
    float depth = positionCS.z / positionCS.w;
    return (UNITY_NEAR_CLIP_VALUE < 0) ? depth * 0.5 + 0.5 : depth; // OpenGL usa -1..1
}

float CallejonesTrueDepthOffset(float3 positionWS, float4 positionCS, float depthOffset)
{
    float3 hitWS = positionWS;
    float3 planeNormal = cross(ddy(positionWS), ddx(positionWS));
    float2 screenUV = GetNormalizedScreenSpaceUV(positionCS);
    float3 farWS = ComputeWorldSpacePosition(screenUV, UNITY_RAW_FAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
    float3 rayDir = farWS - _WorldSpaceCameraPos;
    float facing = dot(rayDir, planeNormal);
    // Si el triangulo se ve de canto (o la normal no sirve), se queda con positionWS.
    if (abs(facing) > 1e-6 * length(rayDir) * length(planeNormal) && dot(planeNormal, planeNormal) > 1e-20)
    {
        float t = dot(positionWS - _WorldSpaceCameraPos, planeNormal) / facing;
        if (t > 0.0) hitWS = _WorldSpaceCameraPos + rayDir * t;
    }
    float depth = CallejonesDeviceDepth(hitWS);
    float slope = max(abs(ddx(depth)), abs(ddy(depth)));
    float bias = depthOffset * (slope + 2e-7);
#if UNITY_REVERSED_Z
    depth -= bias;
#else
    depth += bias;
#endif
    return saturate(depth);
}

#endif
