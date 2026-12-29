Shader "Colony/Soil"
{
    // UndergroundLighting copies the rock materials into this shader. The floor always uses the soil textures.
    // Rocks use the textures of their own asset, or the soil textures when Hexagon Rocks is off.
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.08
        _Damage("Excavation", Range(0,1)) = 0
        [HideInInspector] _Chamber("Chamber center and scale", Vector) = (0,0,0,0)
        [HideInInspector] _ChamberTint("Chamber soil", Color) = (1,1,1,1)
        [HideInInspector] _Bedrock("Bedrock", Float) = 0
        [HideInInspector] _WallOpacity("Wall opacity", Float) = 1
        [HideInInspector] _WallDepth("Wall depth write", Float) = 1
        [HideInInspector] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Soil"
            Tags { "LightMode"="UniversalForward" }
            ZWrite [_WallDepth]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex SoilVertex
            #pragma fragment SoilFragment
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_local_fragment _ _TUNNEL_GROUND
            #define _NORMALMAP 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "ColonySoil.hlsl"

            // rg: normal, b: height, a: stones (top) or cracks (clay)
            TEXTURE2D(_SoilTop);  SAMPLER(sampler_SoilTop);
            TEXTURE2D(_SoilClay); SAMPLER(sampler_SoilClay);
            half4 _SoilRoofColor;
            half4 _SoilFloorColor;
            half4 _SoilWallColor;
            half _SoilUnseen;
            float4 _Chamber;
            half4 _ChamberTint;
            half _Bedrock;
            float _Damage;
            half _WallOpacity;

            #define TOP(uv)  SAMPLE_TEXTURE2D(_SoilTop, sampler_SoilTop, uv)
            #define CLAY(uv) SAMPLE_TEXTURE2D(_SoilClay, sampler_SoilClay, uv)

            // Distance to the nearest border between irregular clods.
            float CrackDistance(float2 p)
            {
                float2 cell = floor(p);
                float first = 9, second = 9;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 c = cell + float2(x, y);
                        float2 center = c + frac(sin(float2(dot(c, float2(127.1, 311.7)), dot(c, float2(269.5, 183.3)))) * 43758.5);
                        float d = distance(p, center);
                        second = min(second, max(first, d));
                        first = min(first, d);
                    }
                return second - first;
            }

            Varyings SoilVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                RoundTunnelOS(input.positionOS, input.normalOS);
                return LitPassVertex(input);
            }

            half4 SoilFragment(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                half3 normal = normalize(input.normalWS);
                half2 tunnel = SampleTunnel(p.xz);
                // Most of the screen can be unexplored. Keep the occluding depth, skip lighting.
                UNITY_BRANCH if (tunnel.g < 0.025 && _SoilUnseen == 0) return half4(0, 0, 0, _WallOpacity);
                // Slow changes that hide the repeating texture.
                half broad = CLAY(p.zx * 0.021).b;
                half seen = lerp(_SoilUnseen, 1, smoothstep(0.12, 0.9, tunnel.g + (broad - 0.5) * 0.18));

                half3 albedo;
                half3 bump;
                half occlusion;
                half smoothness;
                half3 normalTS = half3(0, 0, 1);
                bool ownTexture = false;
            #if defined(_TUNNEL_GROUND)
                half4 clay = CLAY(p.xz * 0.09);
                half4 fine = CLAY(p.zx * 0.23 + 0.37);
                half height = clay.b * 0.65 + fine.b * 0.35;
                albedo = _SoilFloorColor.rgb * lerp(0.42, 1.5, smoothstep(0.32, 0.7, height)) * lerp(0.7, 1.3, broad);
                half2 tilt = (clay.rg * 2 - 1) + (fine.gr * 2 - 1) * 0.45;
                bump = half3(tilt.x, 0, tilt.y) * 1.9;
                // Soft contact shadow and loose dark soil along the walls.
                occlusion = lerp(0.3, 1, smoothstep(0.48, 0.92, tunnel.r + (height - 0.5) * 0.25));
                if (_Chamber.z > 0)
                {
                    // A shallow bowl and a ragged lip of fresh spoil, fading before the cell edge.
                    float radius = length(p.xz - _Chamber.xy) * _Chamber.z;
                    float edge = radius + (height - 0.5) * 0.09 + (fine.a - 0.5) * 0.026;
                    half bowl = 1 - smoothstep(0.30, 0.36, edge);
                    half lip = smoothstep(0.30, 0.34, edge) * (1 - smoothstep(0.36, 0.42, edge));
                    albedo = lerp(albedo, _ChamberTint.rgb * (0.45 + height), 0.52 * bowl + 0.28 * lip);
                    albedo *= 1 + lip * 0.50;
                    occlusion *= 1 - 0.36 * bowl;
                }
                smoothness = 0.18;
            #else
                half4 top = TOP(p.xz * 0.095);
                half4 small = CLAY(p.zx * 0.19);
                half3 roof = _SoilRoofColor.rgb * lerp(0.35, 1.5, smoothstep(0.2, 0.72, top.b)) * lerp(0.6, 1.4, broad);
                // Stones stay as dark as the soil. They are cooler and show through their shape.
                roof *= lerp(0.7, 1.3, small.b);
                roof = lerp(roof, dot(roof, 0.333) * half3(1.0, 0.9, 0.8), top.a * 0.5);
                half3 roofBump = half3(top.r * 2 - 1, 0, top.g * 2 - 1);

                half2 side = pow(abs(normal.xz), 4);
                side /= side.x + side.y + 0.001;
                half4 wallX = CLAY(p.zy * 0.13);
                half4 wallZ = CLAY(p.xy * 0.13 + 0.5);
                half4 cut = wallX * side.x + wallZ * side.y;
                half3 cutBump = half3(0, wallX.g * 2 - 1, wallX.r * 2 - 1) * side.x
                              + half3(wallZ.r * 2 - 1, wallZ.g * 2 - 1, 0) * side.y;
                half3 wall = _SoilWallColor.rgb * lerp(0.4, 1.45, smoothstep(0.32, 0.7, cut.b)) * lerp(0.75, 1.25, broad);
                // Shared world height keeps the exposed sediment continuous across the tunnel.
                float stratum = p.y + broad * 1.7 + cut.b * 0.36;
                half layer = 0.5 + 0.5 * sin(stratum * 7.5 + sin(stratum * 3.0));
                wall *= lerp(half3(0.60, 0.64, 0.65), half3(1.02, 1.08, 1.03), layer);

                // Only cuts that face a tunnel are fresh clay. Gaps inside the rock look like the rock.
                half fresh = (1 - smoothstep(0.35, 0.75, normal.y)) * smoothstep(0.2, 0.36, tunnel.r);
                albedo = lerp(roof, wall, fresh);
                bump = lerp(roofBump * 1.35, cutBump * 1.8, fresh);
                half foot = lerp(0.32, 1, smoothstep(-0.1, 1.5, p.y + (cut.b - 0.5)));
                occlusion = lerp(lerp(0.55, 1, smoothstep(0.2, 0.5, top.b)), foot, fresh);
                // Dry crumbled edge above the tunnel.
                albedo *= 1 + 0.7 * smoothstep(0.3, 0.48, tunnel.r) * (1 - fresh);
                // Exposed permanent stone must remain distinct from excavatable soil.
                albedo = lerp(albedo, roof * half3(0.42, 0.52, 0.56), _Bedrock);
                smoothness = lerp(0.1 + 0.08 * top.a, 0.16, fresh);

                ownTexture = _HexagonRocks > 0.5;
                if (ownTexture)
                {
                    SurfaceData rock;
                    InitializeStandardLitSurfaceData(input.uv, rock);
                    half cutFace = 1 - smoothstep(0.35, 0.75, normal.y);
                    // The warm lamps would turn the slate green and the clay orange.
                    albedo = rock.albedo * lerp(half3(1.0, 1.06, 1.4), half3(0.78, 0.72, 0.8), cutFace) * lerp(0.7, 1.3, broad);
                    normalTS = rock.normalTS;
                    smoothness = rock.smoothness;
                    // Dark where the wall meets the floor.
                    occlusion = lerp(1, lerp(0.35, 1, smoothstep(-0.1, 1.5, p.y)), cutFace);
                }
            #endif

                half3 glow = 0;
            #if !defined(_TUNNEL_GROUND)
                if (_Damage > 0)
                {
                    float crack = 1 - smoothstep(0.02, 0.06 + 0.07 * _Damage, CrackDistance(p.xz * 0.5 + p.y * 0.35 + small.rg * 0.5 + top.rg * 0.7));
                    // The cracks spread from one patch to the whole rock.
                    crack *= smoothstep(0, 0.25, _Damage * 1.25 - broad * 0.6 - small.b * 0.4 + 0.25);
                    albedo *= 1 - 0.9 * crack;
                    glow = half3(0.07, 0.022, 0.006) * crack * crack;
                }
            #endif

                InputData lighting;
                InitializeInputData(input, normalTS, lighting);
                if (!ownTexture) lighting.normalWS = normalize(normal + bump);
                InitializeBakedGIData(input, lighting);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo * lerp(0.6, 1, occlusion);
                surface.smoothness = smoothness * occlusion;
                surface.occlusion = occlusion;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = glow;
                surface.alpha = 1;
                half4 color = UniversalFragmentPBR(lighting, surface, false, true, false, false, true, false, true);
                color.rgb *= seen;
                color.a = _WallOpacity;
                return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex SoilVertex
            #pragma fragment ShadowPassFragment
            #pragma target 3.5
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            #include "ColonySoil.hlsl"
            Varyings SoilVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                RoundTunnelOS(input.positionOS, input.normalOS);
                return ShadowPassVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex SoilVertex
            #pragma fragment DepthOnlyFragment
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            #include "ColonySoil.hlsl"
            Varyings SoilVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 normal = float3(0, 1, 0);
                RoundTunnelOS(input.position, normal);
                return DepthOnlyVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex SoilVertex
            #pragma fragment DepthNormalsFragment
            #pragma target 3.5
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            #include "ColonySoil.hlsl"
            Varyings SoilVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                RoundTunnelOS(input.positionOS, input.normal);
                return DepthNormalsVertex(input);
            }
            ENDHLSL
        }
    }
}
