Shader "Hospital/Night Shift"
{
    Properties
    {
        _Mode("0: blued metal, 1: cloth, 2: painted, 3: garden, 4: tube, 5: soil", Float) = 0
        _Tint("Tint", Color) = (1,1,1,1)
        _BaseMap("Surface", 2D) = "white" {}
        _Cutoff("Leaf mask", Range(0,1)) = 0
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Cutout", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Culling", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Mode;
                float _Cull;
                float _Cutoff;
            CBUFFER_END
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Attributes
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 color : COLOR;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = TransformObjectToWorld(v.vertex.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = v.color.rgb * v.color.rgb * _Tint.rgb;
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 n = normalize(i.normal);
                if (_Mode > 3.5 && _Mode < 4.5) return half4(i.color * (0.46h + 0.54h * abs(n.y)), 1);
                if (_Mode > 4.5) i.uv = i.positionWS.xz * 0.22;
                half4 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                #ifdef _ALPHATEST_ON
                    clip(surface.a - _Cutoff);
                #endif
                i.color *= surface.rgb;
                if (_Mode > 2.5)
                {
                    half3 moon = half3(0.61,0.76,0.88) * (0.26h + 0.32h * saturate(n.y + n.x * 0.4h));
                    half damp = 0.92h + 0.08h * sin(dot(i.positionWS.xz, float2(1.8, 2.5)) + 0.7 * sin(i.positionWS.z));
                    half edge = 1 - saturate(abs(dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS))));
                    half3 wet = half3(0.003,0.006,0.007) * edge * edge * saturate(n.y + 0.2h);
                    half mist = smoothstep(5, 28, distance(i.positionWS, _WorldSpaceCameraPos));
                    return half4(lerp(moon * i.color * damp + wet, half3(0.038,0.071,0.105), mist), 1);
                }

                half3 eye = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half metal = 1.0h - step(0.5h, _Mode);
                half3 light = half3(0.105,0.135,0.16) * (0.82h + 0.39h * n.y);
                half3 spec = 0;
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                uint renderingLayers = GetMeshRenderingLayer();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                    if (!IsMatchingLightLayer(l, renderingLayers)) continue;
                    half3 power = l.color * min(l.distanceAttenuation, 4.0);
                    light += power * saturate(dot(n,l.direction)) * 0.34h;
                    half h = saturate(dot(n, SafeNormalize(eye + l.direction)));
                    spec += power * pow(h, 24 + surface.a * 48) * (0.012h + metal * surface.a * 0.14h);
                LIGHT_LOOP_END
                half wear = frac(52.982 * frac(dot(floor(i.uv * 650), float2(0.0671,0.00584))));
                half rim = pow(1.0h - saturate(dot(n, eye)), 3);
                half cloth = step(0.5h, _Mode) - step(1.5h, _Mode);
                // Soft bounce on the viewmodel, independent of the corridor lights.
                half bounce = saturate(dot(n, half3(-0.44h,0.82h,-0.36h)) * 0.55h + 0.45h);
                light += half3(0.21h,0.25h,0.29h) * (cloth + metal * 0.61h) * bounce;
                half3 sheen = half3(0.68,0.81,1) * ((0.004h + 0.031h * metal + 0.011h * cloth) * rim
                    + cloth * (0.003h + 0.009h * bounce) + metal * 0.017h * bounce * bounce);
                return half4(i.color * light * (0.86h + wear * 0.28h) + spec + sheen, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
