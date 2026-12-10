// Callejones (Paso 45): "habitacion falsa" (interior mapping) para las vidrieras.
// Un solo plano, el vidrio, muestra un local con fondo: por cada pixel se sigue el rayo de la
// camara hacia adentro de una caja y se pinta la pared, el piso o el techo que toca, sacados de un
// atlas (FeriaInteriores.png). Asi cada vidriera tiene profundidad de verdad desde cualquier
// angulo, sin modelar el interior.
//
// La malla (AtmosphereBuilder.FairDetail.cs, WindowRoom) trae:
//   UV0 = metros sobre el vidrio (x a la derecha vista de afuera, y para arriba).
//   UV1 = (ancho del vidrio, alto de la habitacion, altura del piso bajo el vidrio, semilla).
// El material dice el fondo de la habitacion y que celdas del atlas son cada pared.
// El local se ve iluminado por dentro (no le da el sol); encima va el reflejo del vidrio, y despues
// la niebla del cielo, el temblor de los vertices y los pocos colores, como PS1 Lit.
Shader "Callejones/PS1 Interior"
{
    Properties
    {
        [MainTexture] _BaseMap("Atlas", 2D) = "white" {}
        _Depth("Fondo de la habitacion (m)", Float) = 3.5
        _BackRect("Pared del fondo (x, y, ancho, alto en UV)", Vector) = (0, 0.75, 0.125, 0.25)
        _SideRect("Paredes de los costados", Vector) = (0.125, 0.75, 0.125, 0.25)
        _FloorRect("Piso", Vector) = (0.25, 0.75, 0.125, 0.25)
        _CeilRect("Techo", Vector) = (0.375, 0.75, 0.125, 0.25)
        _GlassRect("Reflejo del vidrio", Vector) = (0.75, 0.5, 0.125, 0.25)
        _Bright("Brillo de adentro", Float) = 1.1
        _Reflect("Reflejo", Float) = 0.6
        _Tint("Tinte del vidrio", Color) = (0.92, 0.97, 1, 1)
        _PS1DepthOffset("Corrimiento de profundidad", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PS1Common.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseMap_TexelSize; float4 _BackRect; float4 _SideRect; float4 _FloorRect; float4 _CeilRect;
                float4 _GlassRect; float4 _Tint; float _Depth; float _Bright; float _Reflect; float _PS1DepthOffset;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0; float4 room : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 room : TEXCOORD1;
                float3 viewTS : TEXCOORD2; float3 positionWS : TEXCOORD3; float fog : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                o.positionWS = ws;
                o.positionCS = PS1SnapVertex(TransformWorldToHClip(ws));
                o.uv = i.uv; o.room = i.room;
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                float3 t = TransformObjectToWorldDir(i.tangentOS.xyz);
                float3 b = cross(n, t) * i.tangentOS.w * GetOddNegativeScale();
                float3 v = ws - _WorldSpaceCameraPos;                // de la camara al vidrio
                o.viewTS = float3(dot(v, t), dot(v, b), dot(v, n));
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            void frag(Varyings i, out half4 outColor : SV_Target0, out float outDepth : SV_Depth)
            {
                // La habitacion: x de 0 al ancho, y de 0 (el piso) al alto, z de 0 (el vidrio) a -fondo.
                float W = i.room.x, H = i.room.y, D = _Depth;
                float3 p = float3(i.uv.x, i.uv.y + i.room.z, 0);
                float3 d = i.viewTS; d.z = min(d.z, -1e-4);
                float tx = (d.x > 0 ? W - p.x : -p.x) / (abs(d.x) < 1e-5 ? 1e-5 : d.x);
                float ty = (d.y > 0 ? H - p.y : -p.y) / (abs(d.y) < 1e-5 ? 1e-5 : d.y);
                float tz = -D / d.z;
                float t = min(tz, min(tx, ty));
                float3 h = p + d * t;
                float seed = i.room.w;
                // Las paredes: una "baldosa" cuadrada del alto de la habitacion (asi no se estiran);
                // el piso y el techo, de a un metro. Se elige sin "if" para poder sacar derivadas.
                bool back = t == tz, side = !back && t == tx, floorHit = !back && !side && d.y < 0;
                float2 uvBack = float2(h.x / H + seed, h.y / H);
                float2 uvSide = float2((d.x > 0 ? -h.z : D + h.z) / H + seed * 0.37, h.y / H);
                float2 uvFloor = float2(h.x, -h.z), uvCeil = float2(h.x + seed, -h.z);
                float2 uv = back ? uvBack : side ? uvSide : floorHit ? uvFloor : uvCeil;
                float4 r = back ? _BackRect : side ? _SideRect : floorHit ? _FloorRect : _CeilRect;
                half shade = back ? 0.85 : side ? 0.95 : floorHit ? 0.8 : 1.05;
                // Mipmap a mano (como el ATLAS de PS1 Lit): de lejos o de costado, los productos chicos
                // no titilan. Se limita a 2 niveles: la celda de 64 px no se mezcla con la de al lado.
                float2 texel = uv * r.zw * _BaseMap_TexelSize.zw;
                float2 tdx = ddx(texel), tdy = ddy(texel);
                float lod = clamp(0.5 * log2(max(max(dot(tdx, tdx), dot(tdy, tdy)), 1e-6)), 0.0, 2.0);
                float2 atlasUV = r.xy + clamp(frac(uv), 0.004, 0.996) * r.zw;
                half3 c = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, atlasUV, lod).rgb;
                c *= shade * lerp(1.08, 0.62, saturate(-h.z / D)) * _Bright;      // mas oscuro al fondo

                half4 g = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, _GlassRect.xy + frac(i.uv * float2(0.6, 0.45) + seed) * _GlassRect.zw, 0);
                c = lerp(c * _Tint.rgb, half3(0.96, 0.93, 0.86), g.a * _Reflect);

                c = CallejonesMixFog(c, i.positionWS, i.fog);
                outColor = half4(PS1Quantize(c, i.positionCS.xy), 1);
                outDepth = CallejonesTrueDepthOffset(i.positionWS, i.positionCS, _PS1DepthOffset);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseMap_TexelSize; float4 _BackRect; float4 _SideRect; float4 _FloorRect; float4 _CeilRect;
                float4 _GlassRect; float4 _Tint; float _Depth; float _Bright; float _Reflect; float _PS1DepthOffset;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseMap_TexelSize; float4 _BackRect; float4 _SideRect; float4 _FloorRect; float4 _CeilRect;
                float4 _GlassRect; float4 _Tint; float _Depth; float _Bright; float _Reflect; float _PS1DepthOffset;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes i) { UNITY_SETUP_INSTANCE_ID(i); Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
