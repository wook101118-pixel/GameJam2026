Shader "Colony/EnemySilhouette"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            // All triangles are projected onto the same plane. Tint each pixel only once.
            ZWrite On
            ZTest Less
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float3 vertexOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(float3(vertexOS.xy, 0));
            }
            half4 Frag() : SV_Target
            {
                return half4(0.64h, 0.042h, 0.018h, 0.25h);
            }
            ENDHLSL
        }
    }
}
