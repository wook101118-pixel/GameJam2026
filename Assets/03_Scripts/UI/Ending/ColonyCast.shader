Shader "AntCraft/ColonyCast"
{
    Properties
    {
        _Map ("Colony", 2D) = "black" {}
        _Ground ("Ground", Float) = 0
        _Flow ("Flow", Float) = -1
        _Cool ("Cooling", Float) = 0
        _Fade ("Soil fade", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Map);
            SAMPLER(sampler_Map);
            CBUFFER_START(UnityPerMaterial)
                float _Ground, _Flow, _Cool, _Fade;
            CBUFFER_END

            struct Vertex { float3 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; };

            float Hash(float2 p)
            {
                float3 v = frac(float3(p.xyx) * .1031);
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }
            float Noise(float2 p)
            {
                float2 id = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(id), Hash(id + float2(1,0)), f.x),
                            lerp(Hash(id + float2(0,1)), Hash(id + 1), f.x), f.y);
            }
            Varyings Vert(Vertex v)
            {
                Varyings o;
                if (_Ground < .5)
                {
                    float filled = smoothstep(0, .24, _Flow - v.uv.x);
                    v.pos.y *= .04 + filled * .96;
                }
                o.local = v.pos;
                o.pos = TransformObjectToHClip(v.pos);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i):SV_Target
            {
                float2 screen = GetNormalizedScreenSpaceUV(i.pos) - .5;
                if (_Ground > .5)
                {
                    float3 ground = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv).rgb;
                    float vignette = 1 - smoothstep(.12,.68,length(screen)) * .78;
                    return half4(lerp(ground * vignette, float3(.004,.005,.009), _Fade),1);
                }
                float2 p = i.local.xz;
                float front = _Flow - i.uv.x;
                float grain = Noise(p*18);
                float swirl = Noise(p*2.1 + Noise(p*3.7 + _Time.y*.6) - _Time.y*.34);
                clip(front + (swirl-.5)*.035);
                float edge = smoothstep(.82,1,i.uv.y);
                float heat = saturate(swirl*.86 + grain*.22 + .64*(1-smoothstep(0,.085,front)));
                float3 molten = lerp(float3(.82,.042,.004),float3(1,.46,.025),smoothstep(.06,.68,heat));
                molten = lerp(molten,float3(1,.96,.56),smoothstep(.61,1,heat));
                molten += edge * float3(.22,.22,.09);
                float glint = sin(p.x*.77 + p.y*.54 + _Time.y*.54 + Noise(p*1.6)*1.1);
                float side = saturate(i.normal.y);
                float light = .18 + .42*side + .18*dot(i.normal.xz,float2(-.65,.75));
                float3 steel = float3(.67,.72,.8) * (light + (grain-.5)*.2 + glint*.18);
                steel += pow(saturate(glint),15)*.39 + edge*float3(.45,.40,.3);
                return half4(lerp(molten,steel,smoothstep(.0,1,_Cool*1.3 - grain*.3)),1);
            }
            ENDHLSL
        }
    }
}
