Shader "Hospital/Rain Glass"
{
    Properties { _Rain("Streaks and condensation", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Rain);
            SAMPLER(sampler_Rain);
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 local : TEXCOORD1;
            };
            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(vertex.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.local = vertex.xy;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = float2(i.positionWS.x + i.positionWS.z, i.positionWS.y);
                float2 wind = float2(uv.x - uv.y * 0.19, uv.y);
                half rain = SAMPLE_TEXTURE2D(_Rain, sampler_Rain, wind * float2(0.78,0.45) + float2(0,_Time.y * 1.84)).r;
                rain += 0.57h * SAMPLE_TEXTURE2D(_Rain, sampler_Rain, wind * float2(1.32,0.84) + float2(0,_Time.y * 2.6)).r;
                half beads = SAMPLE_TEXTURE2D(_Rain, sampler_Rain, uv * 0.84).g;
                half edges = smoothstep(0.41,0.69,max(abs(i.local.x * 0.88),abs(i.local.y)));
                half wet = saturate(rain * 0.42h + beads * 0.32h);
                return half4(half3(0.10,0.16,0.19) + wet * 0.55h, 0.065h + edges * 0.18h + wet);
            }
            ENDHLSL
        }
    }
}
