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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_FogTex); SAMPLER(sampler_FogTex);
            float4 _SpriteUV, _FogBounds;
            float2 _RadiusUV;
            half4 _GlowColor, _SpriteTint;
            float _UseCustomColor, _Intensity, _MaskFog, _UseDepth, _FootY, _EmissionThreshold, _HitShake, _OutsideOnly;
            UNITY_INSTANCING_BUFFER_START(Glow)
                UNITY_DEFINE_INSTANCED_PROP(float4, _GlowAtlas)
                UNITY_DEFINE_INSTANCED_PROP(float4, _GlowInstanceRadius)
                UNITY_DEFINE_INSTANCED_PROP(float4, _GlowInstanceTint)
            UNITY_INSTANCING_BUFFER_END(Glow)
            struct Attributes { float3 position : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                float4 atlas : TEXCOORD2;
                float2 radius : TEXCOORD3;
                half4 tint : TEXCOORD4;
                float2 anchor : TEXCOORD5;
                float intensity : TEXCOORD6;
                float preserveSprite : TEXCOORD7;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.intensity = _Intensity;
                output.preserveSprite = step(1.5, _OutsideOnly);
                #if defined(UNITY_INSTANCING_ENABLED)
                output.atlas = UNITY_ACCESS_INSTANCED_PROP(Glow, _GlowAtlas);
                float4 radius = UNITY_ACCESS_INSTANCED_PROP(Glow, _GlowInstanceRadius);
                output.radius = radius.xy;
                if (radius.z > .5) output.intensity = 1;
                output.preserveSprite = max(output.preserveSprite, radius.z);
                output.tint = UNITY_ACCESS_INSTANCED_PROP(Glow, _GlowInstanceTint);
                input.position.xy *= 1 + 2 * output.radius;
                #else
                output.atlas = _SpriteUV;
                output.radius = _RadiusUV;
                output.tint = _SpriteTint;
                float sn, cs; sincos(_HitShake, sn, cs);
                input.position.xy = float2(cs * input.position.x - sn * input.position.y,
                    sn * input.position.x + cs * input.position.y);
                #endif
                float3 world = TransformObjectToWorld(input.position);
                #if defined(UNITY_INSTANCING_ENABLED)
                world.z -= .00008;
                #else
                if (_UseDepth > .5) world.z = -1 + _FootY * .001 - .00008;
                #endif
                output.position = TransformWorldToHClip(world);
                output.world = world.xy;
                output.anchor = TransformObjectToWorld(float3(0, 0, 0)).xy;
                output.uv = input.uv * (1 + 2 * output.radius) - output.radius;
                return output;
            }

            half4 SampleSprite(float2 uv, float4 atlas)
            {
                float inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                float2 textureUV = atlas.xy + saturate(uv) * atlas.zw;
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, textureUV);
                texel.a *= inside;
                return texel;
            }

            half3 SampleGlow(float2 uv, Varyings input)
            {
                half4 texel = SampleSprite(uv, input.atlas);
                half3 tint = lerp(texel.rgb * input.tint.rgb, _GlowColor.rgb, _UseCustomColor);
                #if defined(UNITY_INSTANCING_ENABLED)
                if (input.preserveSprite > .5) tint = input.tint.rgb;
                #endif
                float outsideMode = saturate(_OutsideOnly);
                float coverage = lerp(texel.a, smoothstep(.4, .95, texel.a), outsideMode);
                float luminanceMask = smoothstep(_EmissionThreshold, 1, max(texel.r, max(texel.g, texel.b)));
                // The coloured silhouette emits even where the source has a dark ink outline.
                return tint * coverage * lerp(luminanceMask, 1, outsideMode * _UseCustomColor);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.radius.x - .000001);
                if (_MaskFog > .5)
                {
                    #if defined(UNITY_INSTANCING_ENABLED)
                    float2 anchorUV = (input.anchor - _FogBounds.xy) / max(_FogBounds.zw, .001);
                    clip(min(min(anchorUV.x, anchorUV.y), min(1 - anchorUV.x, 1 - anchorUV.y)));
                    clip(SAMPLE_TEXTURE2D(_FogTex, sampler_FogTex, anchorUV).r - .9);
                    #endif
                    float2 fogUV = (input.world - _FogBounds.xy) / max(_FogBounds.zw, .001);
                    clip(min(min(fogUV.x, fogUV.y), min(1 - fogUV.x, 1 - fogUV.y)));
                    clip(SAMPLE_TEXTURE2D(_FogTex, sampler_FogTex, fogUV).r - .9);
                }

                half3 glow = SampleGlow(input.uv, input) * .27;
                [unroll] for (int i = 0; i < 8; i++)
                {
                    float angle = i * .7853981634;
                    float2 travel = float2(cos(angle), sin(angle)) * input.radius;
                    glow += SampleGlow(input.uv + travel * .42, input) * .0675;
                    glow += SampleGlow(input.uv + travel * .83, input) * .02375;
                }
                float alpha = SampleSprite(input.uv, input.atlas).a;
                float outside = 1 - saturate(_OutsideOnly) * smoothstep(.05, .9, alpha);
                if (input.preserveSprite > .5) outside = 1 - smoothstep(.01, .15, alpha);
                return half4(glow * (input.intensity * input.tint.a * outside), 0);
            }
            ENDHLSL
        }
    }
}
