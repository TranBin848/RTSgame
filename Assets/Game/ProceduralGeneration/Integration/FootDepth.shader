Shader "RTS/Presentation/FootDepth"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        [HideInInspector] _DepthFog("Fog coverage", 2D) = "white" {}
        [HideInInspector] _DepthFogEnabled("Fog enabled", Float) = 0
        [PerRendererData] _SelectionPunch("Selection Punch",Float)=0
        [PerRendererData] _HitShake("Hit Shake Angle (Radians)",Float)=0
        [PerRendererData] _ProductionScale("Production Punch Scale",Float)=1
        [PerRendererData] _ProductionTilt("Production Tilt (Radians)",Float)=0
        [PerRendererData] _ProductionPivotY("Production Foot Pivot",Float)=0
        [PerRendererData] _SpawnExitOffset("Spawn Exit Offset",Vector)=(0,0,0,0)
        [PerRendererData] _FlashColor("Flash Color", Color) = (1,1,1,1)
        [PerRendererData] _FlashAmount("Flash Amount", Range(0,1)) = 0
        [PerRendererData] _SelectionOutline("Selection Outline", Range(0,1)) = 0
        [PerRendererData] _CinematicCampSprite("Cinematic Camp Sprite", Float) = 0
        [PerRendererData] _NightSpriteBrightnessBoost("Night Sprite Brightness Boost", Range(0,1)) = 0
        [PerRendererData] _CostumeAccent("Costume Accent Strength", Float) = 0
        [Toggle] _EmissionEnabled("Enable Emission",Float)=0
        [HDR] _EmissionColor("Emission Color",Color)=(1,1,1,1)
        _EmissionIntensity("Emission Intensity",Range(0,5))=0
        _EmissionThreshold("Emission Mask Threshold",Range(0,1))=.35
        [Toggle] _EmissionUseSpriteColor("Use Sprite Color",Float)=1
        _OutlineWidth("Outline Width (Sprite Pixels)", Range(0,4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite On Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            float4 _MainTex_TexelSize;
            TEXTURE2D(_DepthFog); SAMPLER(sampler_DepthFog);
            #include "Assets/Game/Resources/FogCoverage.hlsl"
            float4 _DepthFogBounds, _DepthFog_TexelSize;
            float _DepthSoftFog, _DepthExploredOpacity;
            float _DepthFogEnabled, _DepthFootY, _DepthFade, _DepthRoofY, _DepthMobile, _CinematicCampSprite;
            half4 _EmissionColor;
            float _EmissionEnabled,_EmissionIntensity,_EmissionThreshold,_EmissionUseSpriteColor;
            half4 _FlashColor;
            float _FlashAmount, _HitShake, _SelectionPunch;
            float _ProductionScale, _ProductionTilt, _ProductionPivotY;
            float4 _SpawnExitOffset;
            float _SelectionOutline;
            float _NightSpriteBrightnessBoost;
            float _CostumeAccent;
            float _OutlineWidth;
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input); SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                float2 production = input.positionOS.xy - float2(0, _ProductionPivotY);
                production *= _ProductionScale;
                float ps, pc; sincos(_ProductionTilt, ps, pc);
                input.positionOS.xy = float2(pc * production.x - ps * production.y,
                    ps * production.x + pc * production.y) + float2(0, _ProductionPivotY);
                input.positionOS.xy *= 1 + _SelectionPunch; float sn, cs; sincos(_HitShake, sn, cs);
                input.positionOS.xy = float2(cs * input.positionOS.x - sn * input.positionOS.y,
                    sn * input.positionOS.x + cs * input.positionOS.y);
                float3 world = TransformObjectToWorld(input.positionOS);
                world.xy += _SpawnExitOffset.xy;
                world.z = -1 + _DepthFootY * .001;
                Varyings o; o.positionCS = TransformWorldToHClip(world); o.world = world.xy;
                float3 anchor=TransformObjectToWorld(float3(0,0,0)); anchor.z=world.z;
                float4 anchorCS=TransformWorldToHClip(anchor);
                float2 pixel=anchorCS.xy/anchorCS.w*_ScreenParams.xy*.5;
                o.positionCS.xy+=(round(pixel)-pixel)*2/_ScreenParams.xy*o.positionCS.w;
                o.uv = input.uv; o.color = input.color * unity_SpriteColor; return o;
            }
            // Match the two cloth colours in each Tiny Swords palette before scene grading.
            half ClothPixel(half3 rgb, half3 key)
            {
                half3 delta = abs(rgb - key / 255.0h);
                return 1 - smoothstep(.02h, .06h, max(delta.r, max(delta.g, delta.b)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_PointClamp, input.uv) * input.color;
                if (_CostumeAccent > 0 && color.a > .9h)
                {
                    half3 rgb = color.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = LinearToSRGB(rgb);
                    #endif
                    half red = max(ClothPixel(rgb, half3(146,65,89)), ClothPixel(rgb, half3(231,97,97)));
                    half gold = max(ClothPixel(rgb, half3(213,204,69)), ClothPixel(rgb, half3(220,170,70)));
                    half violet = max(ClothPixel(rgb, half3(92,84,126)), ClothPixel(rgb, half3(171,110,156)));
                    half3 accent = red * half3(1,.055,.12) + gold * half3(1,.56,.025) + violet * half3(.57,.15,1);
                    color.rgb += accent * _CostumeAccent * saturate(1 - color.rgb);
                }
                // Leave translucent baked shadows at their original brightness.
                color.rgb += min(color.rgb * _NightSpriteBrightnessBoost, max(1.12 - color.rgb, 0)) * step(.9, color.a);
                if (_SelectionOutline > .5 && _OutlineWidth > 0)
                {
                    float2 texel = _MainTex_TexelSize.xy * clamp(_OutlineWidth, 0, 4);
                    half edge = max(max(
                        SAMPLE_TEXTURE2D(_MainTex, sampler_PointClamp, input.uv + float2(texel.x, 0)).a,
                        SAMPLE_TEXTURE2D(_MainTex, sampler_PointClamp, input.uv - float2(texel.x, 0)).a), max(
                        SAMPLE_TEXTURE2D(_MainTex, sampler_PointClamp, input.uv + float2(0, texel.y)).a,
                        SAMPLE_TEXTURE2D(_MainTex, sampler_PointClamp, input.uv - float2(0, texel.y)).a));
                    // Baked translucent ground shadows must not become selection rings.
                    edge = step(.9, edge) * input.color.a;
                    half outline = saturate(edge - color.a);
                    color.rgb = lerp(color.rgb, half3(1, 1, 1), step(.05, outline));
                    color.a = max(color.a, edge);
                }
                float visibility = 1;
                float exploredShade = 1;
                if (_DepthFogEnabled > .5 && _CinematicCampSprite < .5)
                {
                    float2 uv = (input.world - _DepthFogBounds.xy) / max(_DepthFogBounds.zw, .001);
                    if (_DepthSoftFog > .5)
                    {
                        float2 coverageUV = RtsFogCoverageUV(uv, _DepthFog_TexelSize);
                        float2 mask = SAMPLE_TEXTURE2D(_DepthFog, sampler_DepthFog, coverageUV).rg;
                        float visible = RtsFogRegion(mask.r);
                        float known = RtsFogRegion(mask.g) * smoothstep(.49, .65, mask.g);
                        visibility = _DepthMobile > .5 ? min(known, visible) : known;
                        exploredShade = 1 - _DepthExploredOpacity * (1 - visible);
                    }
                    else
                    {
                        visibility = SAMPLE_TEXTURE2D(_DepthFog, sampler_DepthFog, uv).r;
                        if (_DepthMobile > .5) visibility = step(.9, visibility);
                    }
                    visibility *= step(0, uv.x) * step(0, uv.y) * step(uv.x, 1) * step(uv.y, 1);
                }
                color.a = min(color.a, visibility);
                clip(color.a - .05);
                // Pixel stipple leaves real depth holes for the later instanced pass, only above roof/trunk.
                float coverage = lerp(1, .4, _DepthFade * step(.9, visibility) * smoothstep(_DepthRoofY, _DepthRoofY + .15, input.world.y));
                int2 p = int2(input.positionCS.xy) & 3;
                static const float bayer[16] = {0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
                clip(coverage - (bayer[p.y * 4 + p.x] + .5) / 16);
                half mask=smoothstep(_EmissionThreshold,1,max(color.r,max(color.g,color.b)));
                color.rgb+=lerp(_EmissionColor.rgb,color.rgb,_EmissionUseSpriteColor)*(_EmissionEnabled*_EmissionIntensity*mask);
                color.rgb = lerp(color.rgb, _FlashColor.rgb, saturate(_FlashAmount));
                color.rgb *= exploredShade;
                return color;
            }
            ENDHLSL
        }
    }
}
