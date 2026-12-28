Shader "Hospital/Muzzle Flare"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv * 2.0 - 1.0;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                // Break up the edge of the hot gas, not the surrounding glow.
                float angle = atan2(p.y, p.x + 0.00001);
                float phase = floor(_Time.y * 27.0) * 2.4;
                float jet = saturate(sin(5.0 * angle + phase) * 0.5 + 0.5);
                float lobe = jet * jet * jet * (0.24 + 0.13 * sin(3.0 * angle - phase));
                float edge = 0.19 + lobe + 0.038 * sin(17.0 * angle + r * 34.0 + phase);
                half flame = 1.0 - smoothstep(0.04, edge, r);
                half core = exp2(-105.0 * r * r);
                half glow = exp2(-7.0 * r * r) * saturate(1.0 - r);
                return half4(half3(5.0, 3.7, 2.1) * core + half3(3.8, 1.18, 0.18) * flame
                    + half3(0.24, 0.075, 0.016) * glow, 0);
            }
            ENDHLSL
        }
    }
}
