Shader "Hospital/Lamp Dust"
{
    Properties
    {
        _Tint("Scattered light", Color) = (0.66,0.82,0.94,1)
        _Dust("Dust density", Range(0,2)) = 1
        _Mist("Diffusion", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Dust;
                half _Mist;
            CBUFFER_END
            struct Attributes
            {
                float3 center : POSITION;
                float2 corner : TEXCOORD0;
                float4 data : TEXCOORD1; // radius, phase, strength, diffusion sprite
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 corner : TEXCOORD0;
                half strength : TEXCOORD1;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 center = TransformObjectToWorld(v.center);
                float seed = v.data.y + dot(center.xz, float2(3.37, 5.73));
                float t = _Time.y * (0.24 + 0.19 * frac(seed));
                float haze = v.data.w;
                float3 drift = float3(sin(t + seed), sin(0.73*t + seed*3), cos(1.2*t + seed));
                center += drift * float3(0.10, 0.13, 0.08) * (1 - haze);
                float3 view = TransformWorldToView(center);
                float depth = -view.z;
                float radius = v.data.x;
                // Fade rather than sparkle when a grain would become subpixel.
                float size = max(radius, depth * 3.6 / (_ScreenParams.y * UNITY_MATRIX_P._m11));
                float fade = smoothstep(0.42, 1.15, depth) * (1 - smoothstep(5, 10, depth));
                float dust = _Dust * (0.7 + 0.3 * sin(t*2 + seed*4)) * radius / size;
                o.strength = v.data.z * fade * lerp(dust, _Mist, haze);
                view.xy += v.corner * size;
                o.positionCS = mul(UNITY_MATRIX_P, float4(view, 1));
                o.corner = v.corner;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half f = saturate(1 - dot(i.corner, i.corner));
                return half4(_Tint.rgb * (i.strength * f*f*f), 0);
            }
            ENDHLSL
        }
    }
}
