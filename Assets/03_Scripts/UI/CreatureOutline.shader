Shader "Hidden/Colony/Creature Outline"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "Silhouette"
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 Vertex(float3 position : POSITION) : SV_POSITION { return TransformObjectToHClip(position); }
            half4 Fragment() : SV_Target { return 1; }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            half4 _OutlineColor;
            float2 _OutlineStep; // Outline width in texture coordinates.

            half Silhouette(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).r;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // Solid where the silhouette is within the width, but only outside of the creature.
                half near = 0;
                for (int i = 0; i < 16; i++)
                {
                    float2 direction;
                    sincos(i * (TWO_PI / 16), direction.y, direction.x);
                    near = max(near, Silhouette(input.texcoord + direction * _OutlineStep));
                    near = max(near, Silhouette(input.texcoord + direction * _OutlineStep * 0.5));
                }
                half outside = 1 - Silhouette(input.texcoord);
                return half4(_OutlineColor.rgb, _OutlineColor.a * near * outside);
            }
            ENDHLSL
        }
    }
}
