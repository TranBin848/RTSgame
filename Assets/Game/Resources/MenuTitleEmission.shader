Shader "RTS/UI/Menu Title Emission"
{
    Properties
    {
        _MainTex("Font atlas", 2D) = "white" {}
        [HDR] _Emission("Title emission", Color) = (2,1.6,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZWrite Off
        Blend One One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            half4 _Emission;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half distanceField = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                half coverage = smoothstep(.46h, .54h, distanceField);
                return half4(_Emission.rgb * coverage, 0);
            }
            ENDHLSL
        }
    }
}
