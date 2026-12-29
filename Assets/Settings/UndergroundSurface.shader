Shader "Colony/Underground Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.08
        _Metallic("Metallic", Range(0,1)) = 0
        _Damage("Excavation", Range(0,1)) = 0
        [HideInInspector] _WallOpacity("Wall opacity", Float) = 1
        [HideInInspector] _WallDepth("Wall depth write", Float) = 1
        [HDR] _EmissionColor("Indirect light", Color) = (0,0,0,1)
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Underground"
            Tags { "LightMode"="UniversalForward" }
            ZWrite [_WallDepth]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex LitPassVertex
            #pragma fragment ShadeUnderground
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_local_fragment _ _TUNNEL_GROUND
            #define _NORMALMAP 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            float _Damage;
            half _WallOpacity;

            float Grain(float2 p)
            {
                float3 h = frac(float3(p.xyx) * 0.1031);
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }

            float Mottling(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Grain(cell), Grain(cell + float2(1,0)), f.x),
                            lerp(Grain(cell + float2(0,1)), Grain(cell + 1), f.x), f.y);
            }

            half4 ShadeUnderground(Varyings input) : SV_Target
            {
                #if defined(_TUNNEL_GROUND)
                input.uv = input.positionWS.xz * 0.085;
                #endif
                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv, surface);
                InputData lighting;
                InitializeInputData(input, surface.normalTS, lighting);
                InitializeBakedGIData(input, lighting);

                float2 p = input.positionWS.xz;
                float mottling = Mottling(p * 0.16);
                float variation = 0.62 + 0.76 * mottling;
                float grain = Grain(floor(p * 18));
                variation += (grain - 0.5) * 0.3 * saturate(1 - fwidth(p.x) * 12);
                // Deepen the contact shadow at the foot of the rock.
                float contact = lerp(0.62, 1, saturate(input.positionWS.y * 1.7 + input.normalWS.y));
                surface.albedo *= variation * contact;
                surface.emission = _EmissionColor.rgb * (0.25 + surface.albedo);

                if (_Damage > 0)
                {
                    float2 split = p * 0.76 + mottling * 0.6;
                    float2 ridge = abs(frac(split + float2(0, 0.5)) - 0.5);
                    float edge = min(ridge.x, ridge.y);
                    float crack = 1 - smoothstep(0.012, 0.012 + fwidth(edge), edge);
                    crack *= smoothstep(0, 0.18, _Damage - Grain(floor(split)));
                    surface.albedo *= 1 - 0.94 * crack;
                    surface.emission += half3(0.32, 0.1, 0.02) * crack;
                }
                half4 color = UniversalFragmentPBR(lighting, surface, false, true, false, false, true, false, true);
                color.a = _WallOpacity;
                return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
