Shader "Colony/Particles"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Particle
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Particle Vert(float3 position : POSITION, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Particle output;
                output.position = TransformObjectToHClip(position);
                output.color = color;
                output.uv = uv * 2 - 1;
                return output;
            }

            half4 Frag(Particle input) : SV_Target
            {
                float radius = dot(input.uv, input.uv);
                input.color.a *= 1 - smoothstep(0.05, 1, radius);
                return input.color;
            }
            ENDHLSL
        }
    }
}
