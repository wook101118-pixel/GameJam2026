Shader "Colony/Title Habitat"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 position : SV_POSITION; };
            V vert(float4 vertex : POSITION)
            {
                V v;
                v.position = TransformObjectToHClip(vertex.xyz);
                return v;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(57.13, 173.53))) * 43758.545); }
            float field(float2 p)
            {
                float2 i = floor(p), f = smoothstep(0,1,frac(p));
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 frag(V input) : SV_Target
            {
                float2 uv = input.position.xy / _ScreenParams.xy;
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1-uv.y;
                #endif
                float2 p = (uv-.5)*float2(_ScreenParams.x/_ScreenParams.y,1)-float2(.32,0);
                float r = length(p);
                float n = field(p*4)+.48*field(p*11)+.18*field(p*32)+.08*field(p*90);
                float3 c = float3(.003,.009,.009)+float3(.066,.15,.098)*exp(-5*r*r)*(.36+.7*n);
                c += float3(.14,.109,.042)*exp(-12*dot(p-float2(.16,.23),p-float2(.16,.23)))*n;
                float contour = abs(frac(n*3+2*r)-.5);
                c += float3(.011,.021,.011)*(1-smoothstep(0,.026,contour))*smoothstep(.32,.65,r);
                float arc = abs(r-.37);
                float ticks = abs(frac(atan2(p.y,p.x)*19.09859)-.5);
                c += float3(.28,.21,.083)*(.48*(1-smoothstep(0,.0014,arc))+
                     .62*(1-smoothstep(.002,.011,arc))*(1-smoothstep(.01,.04,ticks)));
                float2 dust = p*9+float2(.08,-.16)*_Time.y;
                float2 cell = floor(dust);
                float lum = hash(cell);
                float d = length(frac(dust)-.2-.6*float2(lum,hash(cell+13)));
                c += float3(1,.66,.18)*pow(lum,5)*(.85*exp(-d*56)+.08*exp(-d*9))*(1-smoothstep(.08,.2,d));
                c *= 1-.66*exp(-dot(p*float2(4,12),p*float2(4,12)+float2(0,2.7))-1.9);
                c *= smoothstep(-.1,.62,uv.x)*.76+.24;
                c += .002*hash(input.position.xy);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
