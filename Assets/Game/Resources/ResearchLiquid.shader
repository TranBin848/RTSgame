Shader "RTS/ResearchLiquid"
{
    Properties { [PerRendererData] _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Flow, _Focus, _Ripple, _Branches, _Tint;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.103,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x), f.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 aspect = float2(_Focus.w,1);
                float2 uv = i.uv - .5 - _Flow.zw;
                float t = _Flow.x * .065;
                float2 p = uv * aspect * 2.65;
                float2 delta = (i.uv - _Focus.xy)*aspect;
                float hover = exp(-dot(delta,delta)*48);
                p += delta*hover*.8;
                float2 warp = float2(noise(p+t),noise(p.yx-t+7));
                float2 q = p + 1.6*warp + float2(.4,-.3)*t;
                float detail = noise(q*2.4-t);
                float n = noise(q + detail*.53 + .14*noise(q*4.8+t));
                float silk = pow(.5+.5*sin(n*30 + detail*5 + t),6);
                float veins = pow(saturate(1-abs(n-.49)*8),3);
                float2 field = uv + (warp-.5)*.32;
                float3 weights = float3(field.y, -field.x-.5*field.y, field.x-.5*field.y);
                weights = exp2(weights*7 + min(_Branches.xyz,1));
                weights /= dot(weights,float3(1,1,1));
                float3 pigment = weights.x*float3(.025,.32,.235) + weights.y*float3(.04,.18,.42)
                               + weights.z*float3(.27,.075,.4) + _Branches.w*float3(.45,.23,.03);
                float mask = lerp(.32,1,smoothstep(.04,.46,length(uv*aspect)));
                float vignette = 1-.56*smoothstep(.48,.72,length(i.uv-.5));
                float wave = abs(length((i.uv-_Ripple.xy)*aspect)-_Ripple.z-_Focus.z*.52);
                float ring = (1-smoothstep(0,.014,wave))*saturate(1-_Focus.z/.42);
                float3 col = float3(.022,.032,.058) + pigment*(.08+.34*n+.115*veins+.075*silk)*mask*vignette*(1-.55*hover);
                col += _Tint.rgb * (.018 + .095*hover);
                col += float3(.18,.125,.055)*ring;
                #ifndef UNITY_COLORSPACE_GAMMA
                    col = GammaToLinearSpace(col);
                #endif
                return half4(col,saturate(_Flow.y*2.5));
            }
            ENDCG
        }
    }
}
