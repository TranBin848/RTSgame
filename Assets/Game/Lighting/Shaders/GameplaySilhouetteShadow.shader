Shader "RTS/Lighting/GameplaySilhouetteShadow"
{
 Properties { _MainTex("Sprite",2D)="white"{} _Color("Shadow",Color)=(.025,.045,.015,.3) _Cutoff("Solid alpha cutoff",Range(0,1))=.75 }
 SubShader
 {
  Tags {"Queue"="Transparent+1" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   TEXTURE2D(_FogTex); SAMPLER(sampler_FogTex);
   TEXTURE2D(_GroundTex); SAMPLER(sampler_GroundTex);
   float4 _FogBounds,_GroundBounds;half4 _Color;float _Cutoff,_FogEnabled;
   struct A {float3 position:POSITION;float2 uv:TEXCOORD0;float4 lamp:TEXCOORD1;half4 color:COLOR;};
   struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;float4 lamp:TEXCOORD1;float2 world:TEXCOORD2;half4 color:COLOR;};
   V Vert(A i){V o;float3 w=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(w);o.world=w.xy;o.uv=i.uv;o.lamp=i.lamp;o.color=i.color;return o;}
   half4 Frag(V i):SV_Target
   {
    clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a-_Cutoff);
    float2 ground=(i.world-_GroundBounds.xy)/max(_GroundBounds.zw,.001);
    clip(min(min(ground.x,ground.y),min(1-ground.x,1-ground.y)));
    clip(SAMPLE_TEXTURE2D(_GroundTex,sampler_GroundTex,ground).r-.5);
    if(_FogEnabled>.5 && i.color.r<.5){float2 uv=(i.world-_FogBounds.xy)/max(_FogBounds.zw,.001);clip(min(min(uv.x,uv.y),min(1-uv.x,1-uv.y)));clip(SAMPLE_TEXTURE2D(_FogTex,sampler_FogTex,uv).r-.9);}
    float falloff=i.lamp.z>0?1-smoothstep(i.lamp.z*.65,i.lamp.z,distance(i.world,i.lamp.xy)):1;
    return half4(_Color.rgb,_Color.a*i.color.a*falloff);
   }
   ENDHLSL
  }
 }
}
