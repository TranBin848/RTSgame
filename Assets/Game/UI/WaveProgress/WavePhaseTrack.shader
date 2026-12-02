Shader "RTS/UI/Wave Phase Track"
{
    Properties
    {
        _Day ("Day", Color) = (1,.94,.66,1)
        _Dusk ("Dusk", Color) = (1,.64,.47,1)
        _Night ("Night", Color) = (.59,.5,.95,1)
        _DuskStart ("Dusk start", Range(0,1)) = .444444
        _NightStart ("Night start", Range(0,1)) = .666667
        _Progress ("Cycle progress", Range(0,1)) = .28
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            fixed4 _Day, _Dusk, _Night;
            float _Progress, _DuskStart, _NightStart;
            fixed4 frag(Output i) : SV_Target
            {
                float x = i.uv.x;
                float blend = max(.0001, min(.03, .5 * min(_DuskStart, min(_NightStart - _DuskStart, 1 - _NightStart))));
                fixed3 hue = lerp(_Day.rgb, _Dusk.rgb, smoothstep(_DuskStart-blend, _DuskStart+blend, x));
                hue = lerp(hue, _Night.rgb, smoothstep(_NightStart-blend, _NightStart+blend, x));
                fixed3 muted = lerp(fixed3(.16,.16,.17), hue, .31);
                float2 pixels = 1 / max(fwidth(i.uv), .00001);
                float radius = min(pixels.x, pixels.y) * .17;
                float2 corner = abs(i.uv - .5) * pixels - (.5 * pixels - radius);
                float alpha = saturate(radius + .5 - length(max(corner, 0)));
                float filled = saturate((_Progress - x) * pixels.x + .5);
                return fixed4(lerp(muted, hue, filled), alpha) * i.color;
            }
            ENDCG
        }
    }
}
