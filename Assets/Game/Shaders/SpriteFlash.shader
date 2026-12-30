Shader "Custom/SpriteFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _FlashAmount ("Flash Amount", Range(0,1)) = 0
        [PerRendererData] _SelectionPunch("Selection Punch",Float)=0
        [PerRendererData] _HitShake ("Hit Shake Angle (Radians)", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord  : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _FlashColor;
            float _FlashAmount, _HitShake, _SelectionPunch;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                IN.vertex.xy *= 1 + _SelectionPunch; float sn, cs;
                sincos(_HitShake, sn, cs);
                IN.vertex.xy = float2(cs * IN.vertex.x - sn * IN.vertex.y, sn * IN.vertex.x + cs * IN.vertex.y);
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.texcoord);
                fixed4 flash = _FlashColor;
                flash.a = c.a * IN.color.a;
                
                fixed4 finalColor;
                finalColor.rgb = lerp(c.rgb, flash.rgb, _FlashAmount);
                finalColor.a = c.a * IN.color.a;
                
                finalColor.rgb *= finalColor.a; // Premultiplied alpha
                return finalColor;
            }
            ENDCG
        }
    }
}
