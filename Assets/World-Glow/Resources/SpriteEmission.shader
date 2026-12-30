Shader "RTS/Presentation/SpriteEmission"
{
 Properties {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  [Toggle] _EmissionEnabled("Enable Emission",Float)=1
  [HDR] _EmissionColor("Emission Color",Color)=(1,1,1,1)
  [Toggle] _GlowHaloOnly("Glow Outside Sprite Only",Float)=0
  _EmissionIntensity("Emission Intensity",Range(0,5))=1
  _EmissionRadius("Emission Radius (Sprite Pixels)",Range(0,64))=12
  _EmissionThreshold("Emission Mask Threshold",Range(0,1))=.35
  [Toggle] _EmissionUseSpriteColor("Use Sprite Color",Float)=1
  [PerRendererData] _SelectionPunch("Selection Punch",Float)=0
        [PerRendererData] _HitShake("Hit Shake Angle (Radians)",Float)=0
  [PerRendererData] _FlashAmount("Flash Amount",Range(0,1))=0
  [PerRendererData] _FlashColor("Flash Color",Color)=(1,1,1,1)
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   Tags {"LightMode"="SRPDefaultUnlit"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
   TEXTURE2D(_MainTex);
   float _EmissionEnabled,_EmissionIntensity,_EmissionThreshold,_EmissionUseSpriteColor,_GlowHaloOnly,_FlashAmount, _HitShake, _SelectionPunch;
   half4 _EmissionColor,_FlashColor;
   struct A {float3 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   V Vert(A i){UNITY_SETUP_INSTANCE_ID(i);SetUpSpriteInstanceProperties();i.positionOS=UnityFlipSprite(i.positionOS,unity_SpriteProps.xy);i.positionOS.xy *= 1 + _SelectionPunch; float sn,cs;sincos(_HitShake,sn,cs);i.positionOS.xy=float2(cs*i.positionOS.x-sn*i.positionOS.y,sn*i.positionOS.x+cs*i.positionOS.y);V o;o.positionCS=TransformObjectToHClip(i.positionOS);o.uv=i.uv;o.color=i.color*unity_SpriteColor;return o;}
   half4 Frag(V i):SV_Target {half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_PointClamp,i.uv)*i.color;half mask=smoothstep(_EmissionThreshold,1,max(c.r,max(c.g,c.b)));c.rgb+=lerp(_EmissionColor.rgb,c.rgb,_EmissionUseSpriteColor)*(_EmissionEnabled*_EmissionIntensity*mask*(1-_GlowHaloOnly));c.rgb=lerp(c.rgb,_FlashColor.rgb,saturate(_FlashAmount));return c;}
   ENDHLSL
  }
 }
 CustomEditor "SpriteEmissionMaterialInspector"
}
