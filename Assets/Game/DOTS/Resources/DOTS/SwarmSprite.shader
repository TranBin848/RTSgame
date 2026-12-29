Shader "RTS/DOTS/SwarmSprite"
{
    Properties
    {
        _MainTex("Sprite sheet", 2D) = "white" {}
        [HideInInspector] _SwarmFog("Fog coverage", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite On Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_SwarmFog); SAMPLER(sampler_SwarmFog);
            #include "Assets/Game/Resources/FogCoverage.hlsl"
            float4 _SwarmFogBounds, _SwarmLight, _SwarmFog_TexelSize;
            float _SwarmFogEnabled, _SwarmPointSampling, _SwarmSoftFog;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _UVRect)
                UNITY_DEFINE_INSTANCED_PROP(float4, _InstanceColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _InstanceBrightnessBoost)
                UNITY_DEFINE_INSTANCED_PROP(float, _IsActor)
                UNITY_DEFINE_INSTANCED_PROP(float, _InstanceHitFlash)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; float brightness : TEXCOORD2; float4 color : COLOR0; float hitFlash : TEXCOORD3; float actor : TEXCOORD4; };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o;
                float3 world = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(world);
                if(_SwarmPointSampling>.5)
                {
                    float4 anchor=TransformWorldToHClip(TransformObjectToWorld(float3(0,0,0)));
                    float2 pixel=anchor.xy/anchor.w*_ScreenParams.xy*.5;
                    o.positionCS.xy+=(round(pixel)-pixel)*2/_ScreenParams.xy*o.positionCS.w;
                }
                float4 rect = UNITY_ACCESS_INSTANCED_PROP(Props, _UVRect);
                o.uv = rect.xy + input.uv * rect.zw;
                o.world = world.xy;
                o.color = UNITY_ACCESS_INSTANCED_PROP(Props, _InstanceColor);
                o.brightness = UNITY_ACCESS_INSTANCED_PROP(Props, _InstanceBrightnessBoost);
                o.actor = UNITY_ACCESS_INSTANCED_PROP(Props, _IsActor);
                o.hitFlash = UNITY_ACCESS_INSTANCED_PROP(Props, _InstanceHitFlash);
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (_SwarmPointSampling > .5) color = SAMPLE_TEXTURE2D(_MainTex, sampler_PointClamp, input.uv);
                // Tiny Swords paints contact shadows at 69 or 80/255. Test before death fade.
                if (input.actor > .5) clip(color.a - .45);
                color *= input.color;
                if (_SwarmFogEnabled > 0.5)
                {
                    float2 uv = (input.world - _SwarmFogBounds.xy) / max(_SwarmFogBounds.zw, 0.001);
                    float2 sampleUV = _SwarmSoftFog > .5 ? RtsFogCoverageUV(uv, _SwarmFog_TexelSize) : uv;
                    float2 fog = SAMPLE_TEXTURE2D(_SwarmFog, sampler_SwarmFog, sampleUV).rg;
                    float visible = _SwarmSoftFog > .5 ? min(RtsFogRegion(fog.r), smoothstep(.49, .65, fog.g)) : fog.r;
                    color.a *= visible * step(0, uv.x) * step(0, uv.y) * step(uv.x, 1) * step(uv.y, 1);
                }
                clip(color.a - 0.05);
                color.rgb += min(color.rgb * input.brightness, max(1.12 - color.rgb, 0)) * step(.9, color.a);
                color.rgb *= _SwarmLight.rgb;
                color.rgb = lerp(color.rgb, half3(1, 1, 1), input.hitFlash * smoothstep(.4, .9, color.a));
                return color;
            }
            ENDHLSL
        }
    }
}
