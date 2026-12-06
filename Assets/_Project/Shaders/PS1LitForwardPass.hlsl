// Callejones: copia de SimpleLitForwardPass.hlsl (URP 17.3) con dos agregados estilo PS1,
// marcados con "PS1:", la niebla del color del cielo (Paso 20), marcada con "CIELO:", y las
// ventanas que se prenden y se apagan (Paso 21), marcadas con "VENTANAS:", y la paleta de
// texturas (Paso 44), marcada con "ATLAS:", y la profundidad verdadera (Paso 45), marcada con
// "PROFUNDIDAD:".
// El resto es el codigo original de Unity.
#ifndef CALLEJONES_PS1_LIT_PASS_INCLUDED
#define CALLEJONES_PS1_LIT_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif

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

// VENTANAS (Paso 21): solo en los materiales con la palabra _CALLEJONES_WINDOWS (Fachada y
// FachadaFondo). Cada tramo de fachada es una celda del atlas (columna = tipo de ventana:
// 0 apagada, 1 luz calida, 2 tele, 3 altar). La malla guarda en el color de vertice un numero
// por ventana (r) y si el tramo es una ventana (g = 1). Aca, en el vertice, se elige otra
// columna corriendo la UV: la ventana se prende, se apaga o cambia, sin tocar la malla.
// - Cada ventana tiene su propio periodo (40 a 120 s); en cada periodo, una de cada cinco
//   cambia: si estaba prendida se apaga, si estaba apagada se prende.
// - Con miedo se van apagando (siempre las mismas, de a una), como la ciudad del cielo.
// - Con mucho miedo, alguna ventana apagada muestra la lucecita roja de un altar.
// _CallejonesWindowTime lo escribe SkyDirector (se congela durante un bucle) y
// _CallejonesWindowSeed lo pone WindowSeedPick en cada edificio (asi dos edificios iguales
// no cambian a la vez; en un bucle, todas las copias usan el mismo).
float _CallejonesWindowTime;
float _CallejonesWindowSeed;
float _CallejonesSkyFear;

float CallejonesHash(float n)
{
    return frac(sin(n * 12.9898 + 4.1414) * 43758.5453);
}

float2 CallejonesWindowUV(float2 uv, float4 color)
{
    if (color.g < 0.5)
        return uv;
    float seed = CallejonesHash(color.r * 113.1 + _CallejonesWindowSeed * 71.7);
    float column = floor(uv.x * 4.0);
    float period = lerp(40.0, 120.0, CallejonesHash(seed * 7.13 + 1.0));
    float epoch = floor((_CallejonesWindowTime + seed * period) / period);
    float newColumn = column;
    if (CallejonesHash(seed * 13.7 + epoch * 0.618) < 0.2)
    {
        if (column > 0.5)
            newColumn = 0.0;
        else
        {
            float k = CallejonesHash(seed * 3.1 + epoch * 1.37);
            newColumn = k < 0.6 ? 1.0 : (k < 0.9 ? 2.0 : 3.0);
        }
    }
    if (newColumn > 0.5 && CallejonesHash(seed * 31.1) < _CallejonesSkyFear * 0.6)
        newColumn = 0.0;
    if (newColumn < 0.5 && CallejonesHash(seed * 57.3) < saturate(_CallejonesSkyFear - 0.6) * 0.25)
        newColumn = 3.0;
    return float2(uv.x + (newColumn - column) * 0.25, uv.y);
}

struct Attributes
{
    float4 positionOS    : POSITION;
    float3 normalOS      : NORMAL;
    float4 tangentOS     : TANGENT;
    float2 texcoord      : TEXCOORD0;
    float2 staticLightmapUV    : TEXCOORD1;
    float2 dynamicLightmapUV    : TEXCOORD2;
#if defined(_CALLEJONES_WINDOWS)
    float4 color         : COLOR; // VENTANAS: r = numero de la ventana, g = 1 si es una ventana
#endif
#if defined(_CALLEJONES_ATLAS)
    float2 meters        : TEXCOORD3; // ATLAS: posicion sobre la cara, en metros
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv                       : TEXCOORD0;

    float3 positionWS                  : TEXCOORD1;    // xyz: posWS

    #ifdef _NORMALMAP
        half4 normalWS                 : TEXCOORD2;    // xyz: normal, w: viewDir.x
        half4 tangentWS                : TEXCOORD3;    // xyz: tangent, w: viewDir.y
        half4 bitangentWS              : TEXCOORD4;    // xyz: bitangent, w: viewDir.z
    #else
        half3  normalWS                : TEXCOORD2;
    #endif

    #ifdef _ADDITIONAL_LIGHTS_VERTEX
        half4 fogFactorAndVertexLight  : TEXCOORD5; // x: fogFactor, yzw: vertex light
    #else
        half  fogFactor                 : TEXCOORD5;
    #endif

    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
        float4 shadowCoord             : TEXCOORD6;
    #endif

    DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 7);

#ifdef DYNAMICLIGHTMAP_ON
    float2  dynamicLightmapUV : TEXCOORD8; // Dynamic lightmap UVs
#endif

#ifdef USE_APV_PROBE_OCCLUSION
    float4 probeOcclusion : TEXCOORD9;
#endif

#if defined(_CALLEJONES_ATLAS)
    float2 meters                      : TEXCOORD10; // ATLAS
#endif

    float4 positionCS                  : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

void InitializeInputData(Varyings input, half3 normalTS, out InputData inputData)
{
    inputData = (InputData)0;

    inputData.positionWS = input.positionWS;
#if defined(DEBUG_DISPLAY)
    inputData.positionCS = input.positionCS;
#endif

    #ifdef _NORMALMAP
        half3 viewDirWS = half3(input.normalWS.w, input.tangentWS.w, input.bitangentWS.w);
        inputData.tangentToWorld = half3x3(input.tangentWS.xyz, input.bitangentWS.xyz, input.normalWS.xyz);
        inputData.normalWS = TransformTangentToWorld(normalTS, inputData.tangentToWorld);
    #else
        half3 viewDirWS = GetWorldSpaceNormalizeViewDir(inputData.positionWS);
        inputData.normalWS = input.normalWS;
    #endif

    inputData.normalWS = NormalizeNormalPerPixel(inputData.normalWS);
    viewDirWS = SafeNormalize(viewDirWS);

    inputData.viewDirectionWS = viewDirWS;

    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
        inputData.shadowCoord = input.shadowCoord;
    #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        inputData.shadowCoord = TransformWorldToShadowCoord(inputData.positionWS);
    #else
        inputData.shadowCoord = float4(0, 0, 0, 0);
    #endif

    #ifdef _ADDITIONAL_LIGHTS_VERTEX
        inputData.fogCoord = InitializeInputDataFog(float4(inputData.positionWS, 1.0), input.fogFactorAndVertexLight.x);
        inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
    #else
        inputData.fogCoord = InitializeInputDataFog(float4(inputData.positionWS, 1.0), input.fogFactor);
        inputData.vertexLighting = half3(0, 0, 0);
    #endif

    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

    #if defined(DEBUG_DISPLAY)
    #if defined(DYNAMICLIGHTMAP_ON)
    inputData.dynamicLightmapUV = input.dynamicLightmapUV.xy;
    #endif
    #if defined(LIGHTMAP_ON)
    inputData.staticLightmapUV = input.staticLightmapUV;
    #else
    inputData.vertexSH = input.vertexSH;
    #endif
    #if defined(USE_APV_PROBE_OCCLUSION)
    inputData.probeOcclusion = input.probeOcclusion;
    #endif
    #endif
}

void InitializeBakedGIData(Varyings input, inout InputData inputData)
{
#if defined(_SCREEN_SPACE_IRRADIANCE)
    inputData.bakedGI = SAMPLE_GI(_ScreenSpaceIrradiance, input.positionCS.xy);
#elif defined(DYNAMICLIGHTMAP_ON)
    inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.dynamicLightmapUV, input.vertexSH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
#elif !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
    inputData.bakedGI = SAMPLE_GI(input.vertexSH,
        GetAbsolutePositionWS(inputData.positionWS),
        inputData.normalWS,
        inputData.viewDirectionWS,
        input.positionCS.xy,
        input.probeOcclusion,
        inputData.shadowMask);
#else
    inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
#endif
}

///////////////////////////////////////////////////////////////////////////////
//                  Vertex and Fragment functions                            //
///////////////////////////////////////////////////////////////////////////////

// PROFUNDIDAD (Paso 45): los vertices saltan a la grilla de pantalla (PS1SnapVertex), y con ellos se
// inclina la profundidad de cada triangulo. Dos superficies muy juntas (una ventana sobre su pared,
// un cartel sobre su pared) se inclinaban distinto y se pisaban: al caminar titilaban por triangulos.
// Aca la profundidad se recalcula: se toma el plano verdadero del triangulo (positionWS siempre cae
// sobre el, y sus derivadas dan la normal) y se lo corta con el rayo que sale de la camara por este
// pixel. Lo que se ve sigue temblando como en la PS1; solo el orden de lo que tapa a que deja de
// depender de la grilla.
// Al escribir la profundidad a mano la GPU ya no aplica el "Offset" del material, asi que
// _PS1DepthOffset se aplica aca con la misma idea: cuanto mas de costado se ve la superficie, mas se
// adelanta (negativo = hacia la camara).
float CallejonesDeviceDepth(float3 positionWS)
{
    float4 positionCS = TransformWorldToHClip(positionWS);
    float depth = positionCS.z / positionCS.w;
    return (UNITY_NEAR_CLIP_VALUE < 0) ? depth * 0.5 + 0.5 : depth; // OpenGL usa -1..1
}

float CallejonesTrueDepth(float3 positionWS, float4 positionCS)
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
    float bias = _PS1DepthOffset * (slope + 2e-7);
#if UNITY_REVERSED_Z
    depth -= bias;
#else
    depth += bias;
#endif
    return saturate(depth);
}

// Used in Standard (Simple Lighting) shader
Varyings LitPassVertexSimple(Attributes input)
{
    Varyings output = (Varyings)0;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

#if defined(_FOG_FRAGMENT)
        half fogFactor = 0;
#else
        half fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
#endif

    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
#if defined(_CALLEJONES_ATLAS)
    // ATLAS: el UV0 sigue apuntando al color de la paleta (4 x 4); el tiling del material
    // (_BaseMap_ST.xy) dice cuantas veces se repite la textura por metro.
    output.uv = input.texcoord;
    output.meters = input.meters * _BaseMap_ST.xy;
#endif
#if defined(_CALLEJONES_WINDOWS)
    output.uv = CallejonesWindowUV(output.uv, input.color); // VENTANAS: se prenden y se apagan
#endif
    output.positionWS.xyz = vertexInput.positionWS;
    output.positionCS = PS1SnapVertex(vertexInput.positionCS); // PS1: vertices en grilla

#ifdef _NORMALMAP
    half3 viewDirWS = GetWorldSpaceViewDir(vertexInput.positionWS);
    output.normalWS = half4(normalInput.normalWS, viewDirWS.x);
    output.tangentWS = half4(normalInput.tangentWS, viewDirWS.y);
    output.bitangentWS = half4(normalInput.bitangentWS, viewDirWS.z);
#else
    output.normalWS = NormalizeNormalPerVertex(normalInput.normalWS);
#endif

    OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
#ifdef DYNAMICLIGHTMAP_ON
    output.dynamicLightmapUV = input.dynamicLightmapUV.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
#endif
    OUTPUT_SH4(vertexInput.positionWS, output.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vertexInput.positionWS), output.vertexSH, output.probeOcclusion);

    #ifdef _ADDITIONAL_LIGHTS_VERTEX
        half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);
        output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);
    #else
        output.fogFactor = fogFactor;
    #endif

    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
        output.shadowCoord = GetShadowCoord(vertexInput);
    #endif

    return output;
}

// Used for StandardSimpleLighting shader
void LitPassFragmentSimple(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
    , out float outDepth : SV_Depth // PROFUNDIDAD
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    SurfaceData surfaceData;
#if defined(_CALLEJONES_ATLAS)
    // ATLAS: la celda (de 4 x 4) es la del color de la paleta; adentro, la textura se repite.
    float2 atlasCell = floor(float2(input.uv.x, 1.0 - input.uv.y) * 4.0);
    float2 atlasIn = frac(input.meters);
    float2 atlasUV = float2((atlasCell.x + atlasIn.x) * 0.25, 1.0 - (atlasCell.y + 1.0 - atlasIn.y) * 0.25);
    InitializeSimpleLitSurfaceData(atlasUV, surfaceData);
    // ATLAS: el nivel de mipmap sale de los metros (que no saltan en el borde de cada repeticion),
    // asi de lejos no titila y no aparecen rayas en las uniones. Hasta el nivel 2 (8 x 8 por
    // material), para que no se mezclen materiales vecinos del atlas.
    float2 atlasTexels = input.meters * 32.0;
    float2 atlasDx = ddx(atlasTexels), atlasDy = ddy(atlasTexels);
    float atlasLod = clamp(0.5 * log2(max(max(dot(atlasDx, atlasDx), dot(atlasDy, atlasDy)), 1e-6)), 0.0, 2.0);
    surfaceData.albedo = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, atlasUV, atlasLod).rgb * _BaseColor.rgb;
#else
    InitializeSimpleLitSurfaceData(input.uv, surfaceData);
#endif

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    InitializeBakedGIData(input, inputData);

    half4 color = UniversalFragmentBlinnPhong(inputData, surfaceData);
    color.rgb = CallejonesMixFog(color.rgb, inputData.positionWS, inputData.fogCoord); // CIELO: niebla del color del cielo
    color.rgb = PS1Quantize(color.rgb, input.positionCS.xy); // PS1: pocos colores + dithering
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));

    outColor = color;
    outDepth = CallejonesTrueDepth(input.positionWS.xyz, input.positionCS); // PROFUNDIDAD

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
