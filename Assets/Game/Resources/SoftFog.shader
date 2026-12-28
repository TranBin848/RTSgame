Shader "RTS/World/Soft Fog"
{
    Properties
    {
        _FogColors ("Fog colors", 2D) = "black" {}
        _FogArea ("World origin and size", Vector) = (0,0,1,1)
        _CinematicArea ("Cinematic center, radius and enabled", Vector) = (0,0,0,0)
        _Unknown ("Unexplored", Color) = (0,0,0,1)
        _Known ("Explored", Color) = (0,0,0,.55)
        _Visible ("Visible", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FogColors);
            SAMPLER(sampler_FogColors);
            CBUFFER_START(UnityPerMaterial)
                float4 _FogArea;
                float4 _CinematicArea;
                float4 _FogColors_TexelSize;
                half4 _Unknown, _Known, _Visible;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 fogUV : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(world);
                output.fogUV = (world.xy - _FogArea.xy) / _FogArea.zw;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 mapCell = input.fogUV * _FogColors_TexelSize.zw;
                // Bend the edge by a fraction of a cell using continuous, map-fixed waves.
                float2 bend = sin(float2(dot(mapCell, float2(1.43, .81)), dot(mapCell, float2(-.92, 1.67))));
                bend = .16 * bend + .055 * sin(float2(dot(mapCell, float2(-2.21, 1.86)), dot(mapCell, float2(2.63, .57))));
                float2 cell = mapCell + bend - .5;
                float flat = .10 + .085 * sin(dot(mapCell, float2(.79, -1.17)));
                float2 weights = smoothstep(flat, 1 - flat, frac(cell));
                float2 uv = (floor(cell) + .5 + weights) * _FogColors_TexelSize.xy;
                float2 coverage = SAMPLE_TEXTURE2D(_FogColors, sampler_FogColors, uv).rg;
                if (_CinematicArea.w > 0)
                {
                    float2 world = input.fogUV * _FogArea.zw + _FogArea.xy;
                    float reveal = 1 - smoothstep(_CinematicArea.z - 2, _CinematicArea.z, distance(world, _CinematicArea.xy));
                    coverage = max(coverage, reveal);
                }
                float2 edge = max(.018, fwidth(coverage) * .5);
                float2 region = smoothstep(.5 - edge, .5 + edge, coverage);
                // Nested masks keep a visible-to-unknown edge free of a spurious explored band.
                half4 fog = _Unknown * (1 - region.g) + _Known * (region.g - region.r) + _Visible * region.r;

                // Let the black fog feather slightly onto the revealed side.
                float rim = 1 - smoothstep(.49, .65, coverage.g);
                return lerp(fog, _Unknown, rim);
            }
            ENDHLSL
        }
    }
}
