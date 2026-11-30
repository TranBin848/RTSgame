Shader "RTS/Presentation/WorldSpriteGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend One One ColorMask RGB
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_FogTex); SAMPLER(sampler_FogTex);
            float4 _SpriteUV, _FogBounds;
            float2 _RadiusUV;
            half4 _GlowColor, _SpriteTint;
            float _UseCustomColor, _Intensity, _MaskFog, _UseDepth, _FootY, _EmissionThreshold, _HitShake;
            struct Attributes { float3 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float sn, cs; sincos(_HitShake, sn, cs);
                input.position.xy = float2(cs * input.position.x - sn * input.position.y,
                    sn * input.position.x + cs * input.position.y);
                float3 world = TransformObjectToWorld(input.position);
                if (_UseDepth > .5) world.z = -1 + _FootY * .001 - .00008;
                output.position = TransformWorldToHClip(world);
                output.world = world.xy;
                output.uv = input.uv * (1 + 2 * _RadiusUV) - _RadiusUV;
                return output;
            }

            half3 SampleGlow(float2 uv)
            {
                float inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                float2 textureUV = _SpriteUV.xy + saturate(uv) * _SpriteUV.zw;
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, textureUV);
                half3 tint = lerp(texel.rgb * _SpriteTint.rgb, _GlowColor.rgb, _UseCustomColor);
                return tint * texel.a * inside * smoothstep(_EmissionThreshold, 1, max(texel.r, max(texel.g, texel.b)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (_MaskFog > .5)
                {
                    float2 fogUV = (input.world - _FogBounds.xy) / max(_FogBounds.zw, .001);
                    clip(min(min(fogUV.x, fogUV.y), min(1 - fogUV.x, 1 - fogUV.y)));
                    clip(SAMPLE_TEXTURE2D(_FogTex, sampler_FogTex, fogUV).r - .9);
                }

                half3 glow = SampleGlow(input.uv) * .27;
                [unroll] for (int i = 0; i < 8; i++)
                {
                    float angle = i * .7853981634;
                    float2 travel = float2(cos(angle), sin(angle)) * _RadiusUV;
                    glow += SampleGlow(input.uv + travel * .42) * .0675;
                    glow += SampleGlow(input.uv + travel * .83) * .02375;
                }
                return half4(glow * (_Intensity * _SpriteTint.a), 0);
            }
            ENDHLSL
        }
    }
}
