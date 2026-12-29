#ifndef RTS_FOG_COVERAGE_INCLUDED
#define RTS_FOG_COVERAGE_INCLUDED

float2 RtsFogCoverageUV(float2 uv, float4 texelSize)
{
    float2 mapCell = uv * texelSize.zw;
    float2 bend = .16 * sin(float2(dot(mapCell, float2(1.43, .81)), dot(mapCell, float2(-.92, 1.67))));
    bend += .055 * sin(float2(dot(mapCell, float2(-2.21, 1.86)), dot(mapCell, float2(2.63, .57))));
    float2 cell = mapCell + bend - .5;
    float flat = .10 + .085 * sin(dot(mapCell, float2(.79, -1.17)));
    return (floor(cell) + .5 + smoothstep(flat, 1 - flat, frac(cell))) * texelSize.xy;
}

float RtsFogRegion(float coverage)
{
    float edge = max(.018, fwidth(coverage) * .5);
    return smoothstep(.5 - edge, .5 + edge, coverage);
}
#endif
