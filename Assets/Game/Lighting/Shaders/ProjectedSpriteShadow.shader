Shader "RTS/Lighting/ProjectedSpriteShadow"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite silhouette",2D)="white"{}
        _Color("Shadow Color",Color)=(.025,.045,.015,.32)
        _Cutoff("Solid silhouette alpha cutoff",Range(0,1))=.75
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            half4 _Color;
            float _Cutoff, _Strength, _PointSource;
            float4 _Lamp;
            struct A {float3 position:POSITION;float2 uv:TEXCOORD0;};
            struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;float2 world:TEXCOORD1;};
            V Vert(A i){V o;float3 world=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(world);o.uv=i.uv;o.world=world.xy;return o;}
            half4 Frag(V i):SV_Target
            {
                half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;
                clip(a-_Cutoff);
                float falloff=lerp(1,1-smoothstep(_Lamp.z*.65,_Lamp.z,distance(i.world,_Lamp.xy)),_PointSource);
                return half4(_Color.rgb,_Color.a*_Strength*falloff);
            }
            ENDHLSL
        }
    }
}
