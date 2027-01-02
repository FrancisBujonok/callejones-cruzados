// Callejones (Paso 92): la luz de los faros sobre el asfalto. Es un rectangulo pegado al piso delante del auto que SUMA luz:
// dos ovalos que se abren con la distancia. Se prende con los faroles de la feria (_FotoLamparas), asi que de dia no cuesta nada.
// Es el truco de los juegos de manejo de PS2: una luz de verdad por auto costaria diez veces mas.
Shader "Callejones/Haz de luz"
{
    Properties
    {
        [HDR] _BaseColor("Color", Color) = (1, 0.86, 0.62, 1)
        _Separacion("Separacion de los faros (0 a 1)", Range(0, 1)) = 0.34
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Haz"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            Offset -2, -2

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PS1Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Separacion;
            CBUFFER_END
            float4 _FotoLamparas; // x: cuanto brillan los faroles (0 de dia)

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float fuerza : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 auto_ = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);                          // igual que FotoLamparas: se prenden de oeste a este
                o.fuerza = _FotoLamparas.x * saturate((_FotoLamparas.y - auto_.x) / max(_FotoLamparas.z, 0.01));
                o.positionCS = o.fuerza > 0.01 ? TransformWorldToHClip(o.positionWS) : float4(0, 0, -2, 1);                     // de dia: afuera de la pantalla
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // uv.y: 0 en el paragolpes, 1 lejos. uv.x: 0 a 1 de lado a lado.
                float y = i.uv.y, x = (i.uv.x - 0.5) * 2.0;
                float ancho = lerp(0.16, 0.62, y);
                float a = (x - _Separacion) / ancho, b = (x + _Separacion) / ancho;
                float haz = exp(-a * a * 2.2) + exp(-b * b * 2.2);
                float largo = smoothstep(0.0, 0.16, y) * pow(saturate(1.0 - y), 1.4) * smoothstep(1.0, 0.8, abs(x));
                half3 c = _BaseColor.rgb * (haz * largo * i.fuerza);
                float3 d = i.positionWS - _WorldSpaceCameraPos;
                c *= saturate(length(d) * unity_FogParams.z + unity_FogParams.w);                                          // la niebla lo apaga
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
