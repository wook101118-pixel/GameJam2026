#ifndef COLONY_SOIL_INCLUDED
#define COLONY_SOIL_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Written by TunnelMap.cs. Red is 1 inside the tunnels, 0.5 at the wall and 0 in the rock.
// Green is 1 on everything the player has discovered.
TEXTURE2D(_TunnelMap);
float4 _TunnelMapArea; // xy: world position of the corner, z: 1 / size
float _HexagonRocks;     // 1 keeps the hexagon shape and the textures of the rock assets

float2 SampleTunnel(float2 xz)
{
    return SAMPLE_TEXTURE2D_LOD(_TunnelMap, sampler_LinearClamp, (xz - _TunnelMapArea.xy) * _TunnelMapArea.z, 0).rg;
}

// Moves the vertices next to a tunnel onto the smooth outline in the map, so the hexagon
// corners become round. Only the world position decides, so floors, walls and roofs stay joined.
void RoundTunnel(inout float3 positionWS, inout float3 normalWS)
{
    if (_HexagonRocks > 0.5) return;

    const float2 step = float2(0.7, 0);
    float2 p = positionWS.xz;
    float open = SampleTunnel(p).r;
    if (abs(open - 0.5) >= 0.42) return;
    float2 slope = float2(SampleTunnel(p + step.xy).r - SampleTunnel(p - step.xy).r,
                          SampleTunnel(p + step.yx).r - SampleTunnel(p - step.yx).r) / (2 * step.x);
    float nearWall = 1 - smoothstep(0.2, 0.42, abs(open - 0.5));

    float2 move = (0.5 - open) * slope / (dot(slope, slope) + 0.004);
    move *= min(1, 1.3 / max(length(move), 0.001));
    // Uneven digging, and walls that lean back so that more of them is visible.
    move += float2(sin(p.x * 1.31 + p.y * 2.17), sin(p.y * 1.57 - p.x * 1.93)) * 0.2;
    float2 inward = slope / max(length(slope), 0.001);
    move -= inward * saturate(positionWS.y / 3) * 0.55;
    positionWS.xz += move * nearWall;

    if (abs(normalWS.y) < 0.4)
        normalWS = normalize(lerp(normalWS, float3(inward.x, 0.2, inward.y), nearWall * saturate(length(slope) * 20)));
}

void RoundTunnelOS(inout float4 positionOS, inout float3 normalOS)
{
    float3 position = TransformObjectToWorld(positionOS.xyz);
    float3 normal = TransformObjectToWorldNormal(normalOS);
    RoundTunnel(position, normal);
    positionOS.xyz = TransformWorldToObject(position);
    normalOS = TransformWorldToObjectNormal(normal);
}
#endif
