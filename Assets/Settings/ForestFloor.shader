Shader "Colony/Forest Floor"
{
    Properties
    {
        [MainTexture] _BaseMap("Soil", 2D) = "white" {}
        [HideInInspector] _Cull("Cull", Float) = 0
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float3 position : POSITION;
                half3 normal : NORMAL;
                half4 tint : COLOR;
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tint : TEXCOORD2;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position);
                output.clip = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.tint = input.tint;
                return output;
            }
            half4 Frag(Varyings input, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float2 p = input.world.xz;
                half3 soil = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p * 0.105).rgb;
                half3 albedo = input.tint.rgb * lerp(1, soil * 2.4, input.tint.a);
                half3 n = normalize(input.normal) * IS_FRONT_VFACE(side, 1, -1);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                half diffuse = saturate(dot(n, sun.direction));
                half sky = 0.24 + 0.24 * saturate(n.y);
                half3 light = sky * half3(0.77, 0.91, 1) + sun.color * diffuse * sun.shadowAttenuation;
                return half4(albedo * light, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
