Shader "RTS/Menu/VignetteFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _FlashAmount ("Flash Amount", Range(0,1)) = 0
        [Toggle] _EmissionEnabled ("Enable Emission", Float) = 0
        [HDR] _EmissionColor ("Emission Color", Color) = (1,1,1,1)
        _EmissionIntensity ("Emission Intensity", Range(0,5)) = 1
        _EmissionRadius ("Emission Radius (Canvas Pixels)", Range(0,64)) = 12
        _EmissionThreshold ("Emission Mask Threshold", Range(0,1)) = 0.35
        [Toggle] _EmissionUseSpriteColor ("Use Sprite Color", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma target 3.0
            #pragma fragment Frag
            #include "UnityCG.cginc"
            struct Attributes { float4 position : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 glow : TEXCOORD1; float4 bounds : TEXCOORD2; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float4 glow : TEXCOORD1; float4 bounds : TEXCOORD2; };
            sampler2D _MainTex;
            half _FlashAmount;
            half4 _EmissionColor;
            half _EmissionEnabled, _EmissionIntensity, _EmissionThreshold, _EmissionUseSpriteColor;
            float _EmissionRadius;
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv;
                output.glow = input.glow;
                output.bounds = input.bounds;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                if (input.glow.w > .5)
                {
                    if (_EmissionRadius <= 0 || _EmissionEnabled < .5) return 0;
                    half3 light = 0;
                    float2 pixel = input.glow.xy;
                    [unroll] for (int ring = 1; ring <= 3; ring++)
                    [unroll] for (int i = 0; i < 12; i++)
                    {
                        float angle = (i + ring * .37) * .5235987756;
                        float2 uv = input.uv + float2(cos(angle), sin(angle)) * pixel * (_EmissionRadius * ring / 3);
                        float inside = step(input.bounds.x, uv.x) * step(uv.x, input.bounds.z)
                            * step(input.bounds.y, uv.y) * step(uv.y, input.bounds.w);
                        half4 texel = tex2D(_MainTex, clamp(uv, input.bounds.xy, input.bounds.zw)) * input.color;
                        half mask = smoothstep(_EmissionThreshold, 1, max(texel.r, max(texel.g, texel.b)));
                        light += lerp(_EmissionColor.rgb, texel.rgb, _EmissionUseSpriteColor) * texel.a * mask * inside * (4 - ring);
                    }
                    light *= _EmissionEnabled * _EmissionIntensity / 72;
                    half alpha = saturate(max(light.r, max(light.g, light.b)));
                    return half4(light / max(alpha, .0001), alpha);
                }
                half4 color = tex2D(_MainTex, input.uv) * input.color;
                half brightness = max(color.r, max(color.g, color.b));
                half emissionMask = smoothstep(_EmissionThreshold, 1, brightness);
                half3 emission = lerp(_EmissionColor.rgb, color.rgb, _EmissionUseSpriteColor);
                color.rgb = lerp(color.rgb, half3(1, 1, 1), _FlashAmount);
                color.rgb += emission * (_EmissionEnabled * _EmissionIntensity * emissionMask);
                return color;
            }
            ENDCG
        }
    }
    CustomEditor "MenuEmissionMaterialInspector"
}
