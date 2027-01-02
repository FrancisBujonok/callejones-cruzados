// Callejones (Paso 91): la pasada de Foto Lit. Sale de PS1LitForwardPass.hlsl (que sale de SimpleLitForwardPass.hlsl de
// URP 17.3). Lo nuestro esta marcado: SUPERFICIES, MANCHAS, DOS LUCES, y de antes VENTANAS (Paso 21) y CIELO (Paso 20).
#ifndef CALLEJONES_FOTO_LIT_PASS_INCLUDED
#define CALLEJONES_FOTO_LIT_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif

#include "PS1Common.hlsl" // CIELO: la niebla del color del cielo

// SUPERFICIES: 16 fotos en gris medio (Herramientas/foto_feria.py las deja con promedio 0.4). Cuantas veces entra cada
// una en un metro, en el orden de la hoja: madera pintada, al natural, oscura, chapa pintada / oxido, persiana, plastico,
// tela / revoque, hormigon, goma, papel / hojas, cuero, tejas, liso.
TEXTURE2D_ARRAY(_Superficies); SAMPLER(sampler_Superficies);
static const float kFotoVeces[16] = { 0.8, 0.8, 0.6, 0.5,  0.5, 0.4, 0.7, 0.55,  0.35, 0.4, 0.7, 0.8,  1.0, 1.0, 0.35, 0.5 };

// DOS LUCES: las escribe FairLightmaps. x: cuanto brillan los faroles; y: hasta que x del mundo ya se prendieron
// (los puestos se prenden de oeste a este); z: que tan suave es ese borde; w: 1 = hay dos mapas.
float4 _FotoLamparas;
float4 _FotoAmbiente; // rgb: tinte de la luz de cielo horneada; w: fuerza

float CallejonesHashSimple(float n) { return frac(sin(n * 12.9898 + 4.1414) * 43758.5453); }

half FotoLamparas(float x) { return _FotoLamparas.x * saturate((_FotoLamparas.y - x) / max(_FotoLamparas.z, 0.01)); }

half3 FotoCapa(float capa, float2 metros, float2 dx, float2 dy)
{
    float k = kFotoVeces[(uint)(capa + 0.5) & 15u] * _FotoEscala;
    return SAMPLE_TEXTURE2D_ARRAY_GRAD(_Superficies, sampler_Superficies, metros * k, capa, dx * k, dy * k).rgb * 2.5;
}

// PINTURA (Paso 92): un auto es una textura gris y una mascara. El color lo pone el material, asi un solo dibujo sirve para todos.
TEXTURE2D(_AutoMascara); SAMPLER(sampler_AutoMascara);

// Lo que se refleja en la chapa. No hay camara de reflejos (cuesta dibujar la calle otra vez): se calcula. Desde este punto sale un
// rayo hasta la linea de fachadas del otro lado de la calle; si pega alto es cielo, si pega en la fachada es oscuro con ventanas y
// bombitas prendidas. Como el cruce es en metros del mundo, al andar el auto las luces le corren por encima.
// El cielo, como lo dibuja CieloNocturno. CallejonesSkyColor (PS1Common) usa los colores tal como los manda SkyFog, y SetGlobalColor
// NO los pasa a espacio lineal: la niebla salia lavada, mas blanca que el cielo. En el look PS1 quedo asi; aca se corrige.
half3 FotoCielo(float3 dir)
{
    float4 h = _CallejonesSkyHeights; float elev = degrees(asin(clamp(dir.y, -1.0, 1.0)));
    float t1 = saturate((elev - h.x) / max(h.y - h.x, 0.01)), t2 = saturate((elev - h.y) / max(h.z - h.y, 0.01)), t3 = saturate((elev - h.z) / max(90.0 - h.z, 0.01));
    float3 c = lerp(SRGBToLinear(_CallejonesSkyHorizon.rgb), SRGBToLinear(_CallejonesSkyGlow.rgb), smoothstep(0.0, 1.0, t1));
    c = lerp(c, SRGBToLinear(_CallejonesSkyMid.rgb), smoothstep(0.0, 1.0, t2));
    return half3(lerp(c, SRGBToLinear(_CallejonesSkyZenith.rgb), t3));
}

half3 ReflejoDeCalle(float3 p, float3 r, half3 ambiente)
{
    float3 cielo = FotoCielo(normalize(float3(r.x, max(r.y, 0.02), r.z)));
    float muro = r.z > 0.0 ? 6.5 : -17.5;
    float lejos = clamp((muro - p.z) / (abs(r.z) < 0.04 ? 0.04 * (r.z < 0.0 ? -1.0 : 1.0) : r.z), 0.5, 60.0);
    float2 q = float2(p.x + r.x * lejos, p.y + r.y * lejos);
    float techo = 8.0 + 3.0 * CallejonesHashSimple(floor(q.x / 9.0));                      // cada edificio, de otra altura
    half3 pared = ambiente * 0.22;
    float2 c = q / float2(1.7, 2.6); float2 celda = floor(c); float2 f = frac(c) - 0.5;    // ventanas
    float prendida = step(0.62, CallejonesHashSimple(celda.x * 7.3 + celda.y * 31.7)) * step(2.6, q.y);
    float ventana = smoothstep(0.34, 0.24, abs(f.x)) * smoothstep(0.34, 0.22, abs(f.y)) * prendida;
    float2 b = float2(frac(q.x / 0.75) - 0.5, (q.y - 2.9) / 0.75);                         // la guirnalda de bombitas
    float bombita = smoothstep(0.34, 0.05, length(b));
    half3 luces = (half3(1.0, 0.62, 0.30) * ventana * 0.9 + half3(1.0, 0.72, 0.42) * bombita * 1.8) * FotoLamparas(q.x);
    half3 piso = ambiente * 0.16;
    half3 o = lerp(pared + luces, cielo, smoothstep(techo - 0.4, techo + 0.4, q.y));
    return lerp(piso, o, smoothstep(-0.06, 0.03, r.y));
}

// NIEBLA (Paso 92): la de siempre (CallejonesMixFog), con el color del cielo de verdad. Lo lejano se funde con lo que tiene atras.
half3 FotoMixFog(half3 color, float3 positionWS, float fogCoord)
{
    float3 d = positionWS - _WorldSpaceCameraPos;
    float visible = saturate(length(float3(d.x, d.y * _CallejonesSkyHeights.w, d.z)) * unity_FogParams.z + unity_FogParams.w);
    half3 conCielo = lerp(FotoCielo(normalize(d)), color, visible);
    return _CallejonesSkyFogOn > 0.5 ? conCielo : MixFog(color, fogCoord);                  // SkyFog lo prende solo si hay niebla lineal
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
#if defined(_CALLEJONES_WINDOWS) || defined(_FOTO_VIENTO)
    float4 color         : COLOR; // VENTANAS: r = numero de la ventana, g = 1 si es una ventana. ARBOLES: r = cuanta luz entra hasta ahi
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

#if defined(_FOTO_SUPERFICIE) || defined(_FOTO_MANCHAS)
    float3 metros                      : TEXCOORD10; // SUPERFICIES: posicion en metros (con _CALLEJONES_ATLAS, xy)
    half3 cara                         : TEXCOORD11; // hacia donde mira, en el mismo espacio
#endif

#if defined(_FOTO_VIENTO)
    half luzCopa                       : TEXCOORD12;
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

// La luz ambiente de la escena (ambientProbe), la misma que usa lo que no esta horneado. Con lightmaps Unity no la manda por
// objeto, asi que la escribe FairLightmaps en estas siete variables (igual formato que unity_SHAr...).
float4 _FotoSHAr, _FotoSHAg, _FotoSHAb, _FotoSHBr, _FotoSHBg, _FotoSHBb, _FotoSHC;
half3 SampleSHPixelAmbiente(half3 n)
{
    float4 a = float4(n, 1); float4 b = n.xyzz * n.yzzx; float c = n.x * n.x - n.y * n.y;
    float3 s = float3(dot(_FotoSHAr, a), dot(_FotoSHAg, a), dot(_FotoSHAb, a)) + float3(dot(_FotoSHBr, b), dot(_FotoSHBg, b), dot(_FotoSHBb, b)) + _FotoSHC.rgb * c;
    return max(half3(0, 0, 0), s);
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
#elif defined(LIGHTMAP_ON) && defined(DIRLIGHTMAP_COMBINED)
    // DOS LUCES: el mapa de color trae el cielo (blanco) y el de "direcciones" trae los faroles.
    float2 staticLightmapUV = input.staticLightmapUV;
    half3 cielo = SampleSingleLightmap(TEXTURE2D_LIGHTMAP_ARGS(LIGHTMAP_NAME, LIGHTMAP_SAMPLER_NAME), LIGHTMAP_SAMPLE_EXTRA_ARGS, float4(1, 1, 0, 0), true);
    half3 faroles = SampleSingleLightmap(TEXTURE2D_LIGHTMAP_ARGS(LIGHTMAP_INDIRECTION_NAME, LIGHTMAP_SAMPLER_NAME), LIGHTMAP_SAMPLE_EXTRA_ARGS, float4(1, 1, 0, 0), true);
    faroles *= FotoLamparas(input.positionWS.x);
    inputData.bakedGI = cielo * _FotoAmbiente.rgb * SampleSHPixelAmbiente(inputData.normalWS) + faroles / (1.0 + 0.22 * faroles.g);
    inputData.shadowMask = half4(1, 1, 1, 1);
#else
    inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
#endif
}

///////////////////////////////////////////////////////////////////////////////
//                  Vertex and Fragment functions                            //
///////////////////////////////////////////////////////////////////////////////

// Used in Standard (Simple Lighting) shader
Varyings LitPassVertexSimple(Attributes input)
{
    Varyings output = (Varyings)0;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

#if defined(_FOTO_VIENTO)
    input.positionOS.xyz = VientoOS(input.positionOS.xyz);
    output.luzCopa = input.color.r;
#endif
    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

#if defined(_FOG_FRAGMENT)
        half fogFactor = 0;
#else
        half fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
#endif

    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
#if defined(_CALLEJONES_ATLAS)
    output.uv = input.texcoord; // el UV0 apunta al color de la paleta (4 x 4)
#endif
#if defined(_CALLEJONES_WINDOWS)
    output.uv = CallejonesWindowUV(output.uv, input.color); // VENTANAS: se prenden y se apagan
#endif
    output.positionWS.xyz = vertexInput.positionWS;
    output.positionCS = vertexInput.positionCS;
#if defined(_FOTO_SUPERFICIE) || defined(_FOTO_MANCHAS)
    #if defined(_FOTO_MOVIL) // pegado al objeto, pero en metros (con la escala del objeto)
        float3 escala = float3(length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)),
            length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)),
            length(float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22)));
        output.metros = input.positionOS.xyz * escala;
        output.cara = input.normalOS;
    #else
        output.metros = vertexInput.positionWS;
        output.cara = normalInput.normalWS;
    #endif
    #if defined(_CALLEJONES_ATLAS)
        output.metros = float3(input.meters, 0);
    #endif
#endif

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
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    SurfaceData surfaceData;
#if defined(_FOTO_SUPERFICIE) || defined(_FOTO_MANCHAS)
    #if defined(_CALLEJONES_ATLAS)
        float2 metros = input.metros.xy;
    #else // se proyecta por el lado que mas mira la cara
        half3 lado = abs(input.cara);
        float2 metros = lado.y > max(lado.x, lado.z) ? input.metros.xz : (lado.x > lado.z ? input.metros.zy : input.metros.xy);
    #endif
    float2 mdx, mdy; // las derivadas, sin el salto entre un lado y otro
    {
        float3 a = ddx(input.metros), b = ddy(input.metros);
        #if defined(_CALLEJONES_ATLAS)
            mdx = a.xy; mdy = b.xy;
        #else
            mdx = lado.y > max(lado.x, lado.z) ? a.xz : (lado.x > lado.z ? a.zy : a.xy);
            mdy = lado.y > max(lado.x, lado.z) ? b.xz : (lado.x > lado.z ? b.zy : b.xy);
        #endif
    }
#endif
    half relieve = 0;
#if defined(_FOTO_SUPERFICIE)
    // SUPERFICIES: el color sale del centro del cuadrito de la paleta; la foto, de la capa que le toca a ese cuadrito.
    uint2 celda = (uint2)floor(saturate(float2(input.uv.x, 1.0 - input.uv.y)) * 3.9999);
    float4 fila = celda.y == 0u ? _Capas0 : (celda.y == 1u ? _Capas1 : (celda.y == 2u ? _Capas2 : _Capas3));
    float capa = fila[celda.x];
    surfaceData = (SurfaceData)0;
    half4 base = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, (float2(celda.x, 3.0 - celda.y) + 0.5) * 0.25, 0) * _BaseColor;
    half3 foto = FotoCapa(capa, metros, mdx, mdy);
    surfaceData.albedo = base.rgb * lerp(1.0, foto, _FotoFuerza);
    surfaceData.alpha = base.a;
    surfaceData.occlusion = 1.0;
    surfaceData.normalTS = half3(0, 0, 1);
    half4 brillo = SampleSpecularSmoothness(input.uv, base.a, _SpecColor, TEXTURE2D_ARGS(_SpecGlossMap, sampler_SpecGlossMap));
    surfaceData.specular = brillo.rgb * saturate(foto.g);
    surfaceData.smoothness = brillo.a;
    #if defined(_EMISSION)
        surfaceData.emission = _EmissionColor.rgb * lerp(1.0, foto, _FotoFuerza);
    #endif
    relieve = foto.g;
#else
    InitializeSimpleLitSurfaceData(input.uv, surfaceData);
    relieve = dot(surfaceData.albedo, half3(0.6, 1.2, 0.2));
#endif
#if defined(_FOTO_AUTO)
    half3 mascara = SAMPLE_TEXTURE2D(_AutoMascara, sampler_AutoMascara, input.uv).rgb;
    surfaceData.albedo *= lerp(half3(1, 1, 1), _AutoColor.rgb, mascara.g) * lerp(half3(1, 1, 1), _AutoColor2.rgb, mascara.b);
    surfaceData.specular = mascara.r * 0.5;
    surfaceData.smoothness = lerp(0.25, 0.88, mascara.r);
    relieve = 0;
#endif
#if defined(_FOTO_VIENTO)
    surfaceData.albedo *= input.luzCopa;                                                    // adentro de la copa hay menos luz
#endif
#if defined(_FOTO_MANCHAS)
    half3 mancha = FotoCapa(9, metros * 0.3, mdx * 0.3, mdy * 0.3); mancha *= mancha; // hormigon, agrandado: una mancha cada pocos metros
    surfaceData.albedo *= lerp(1.0, mancha, _FotoManchas);
    if (_FotoDetalle > 0.0) surfaceData.albedo *= lerp(1.0, FotoCapa(8, metros * 1.4, mdx * 1.4, mdy * 1.4), _FotoDetalle); // las paredes ciegas de los edificios
#endif

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
#if !defined(_NORMALMAP)
    // Relieve barato: lo claro de la foto sobresale. Sale de comparar pixeles vecinos, no cuesta otra textura.
    if (_FotoRelieve > 0.0)
    {
        float3 px = ddx(input.positionWS), py = ddy(input.positionWS);
        float3 n = inputData.normalWS, r1 = cross(py, n), r2 = cross(n, px);
        float det = dot(px, r1);
        float cerca = saturate(1.5 - length(px) * 160.0); // de lejos se apaga solo (si no, hierve)
        float3 g = sign(det) * (ddx(relieve) * r1 + ddy(relieve) * r2);
        float3 torcida = abs(det) * n - g * (0.006 * _FotoRelieve * cerca);
        float largo = dot(torcida, torcida);               // en un triangulo finito como un hilo da cero, y dividir por cero es un punto blanco
        inputData.normalWS = largo > 1e-30 ? torcida * rsqrt(largo) : n;
    }
#endif
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    InitializeBakedGIData(input, inputData);

    half4 color = UniversalFragmentBlinnPhong(inputData, surfaceData);
#if defined(_FOTO_AUTO)
    {
        half canto = 1.0 - saturate(dot(inputData.normalWS, inputData.viewDirectionWS));    // de costado la chapa refleja mas (Fresnel)
        half cuanto = mascara.r * (0.07 + 0.60 * canto * canto * canto * canto);
        half3 reflejo = ReflejoDeCalle(inputData.positionWS, reflect(-inputData.viewDirectionWS, inputData.normalWS), inputData.bakedGI);
        color.rgb = lerp(color.rgb, reflejo, cuanto);
    }
#endif
#if defined(_FOTO_VIENTO) && defined(_ALPHATEST_ON)
    {
        // La hoja deja pasar el sol: a contraluz la copa se pone amarilla, no negra.
        Light sol = GetMainLight(inputData.shadowCoord, inputData.positionWS, half4(1, 1, 1, 1));
        half atras = saturate(-dot(inputData.normalWS, sol.direction) * 0.7 + 0.45) * (0.35 + 0.65 * pow(saturate(dot(-inputData.viewDirectionWS, sol.direction)), 3.0));
        color.rgb += surfaceData.albedo * half3(1.15, 1.10, 0.45) * sol.color * (sol.shadowAttenuation * atras * 0.75);
    }
#endif
    color.rgb = FotoMixFog(color.rgb, inputData.positionWS, inputData.fogCoord); // CIELO: niebla del color del cielo
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
