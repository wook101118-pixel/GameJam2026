// Title lettering: a lit edge on the letters and a soft light around them.
// Both follow the text color, so recoloring the text recolors its light too.
Shader "Colony/Title Lettering"
{
    Properties
    {
        [PerRendererData] _MainTex ("Font Atlas", 2D) = "white" {}
        _Warmth ("Edge Tint", Color) = (1, .86, .58, 1)
        _Edge ("Edge Light", Range(0, 1)) = 1
        _EdgeWidth ("Edge Width", Range(.02, .4)) = .13
        _Halo ("Halo Strength", Range(0, 1)) = .13
        _LightAngle ("Light Angle", Range(0, 360)) = 50
        _Shade ("Light On Far Side", Range(0, 1)) = .3
        _Padding ("Quad Padding (at most the atlas padding)", Float) = 19
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        half4 _Warmth;
        half _Edge, _EdgeWidth, _Halo, _LightAngle, _Shade;

        struct V
        {
            float4 position : SV_POSITION;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        V vert(float4 vertex : POSITION, half4 color : COLOR, float4 uv : TEXCOORD0)
        {
            V v;
            v.position = UnityObjectToClipPos(vertex);
            v.color = color;
            v.uv = uv.xy;
            return v;
        }

        // 0 on the outline, 1 deep inside, -1 at the end of the atlas padding.
        float distanceAt(float2 uv) { return tex2D(_MainTex, uv).a * 2 - 1; }

        // How much this side of a letter faces the light.
        half facing(float2 uv)
        {
            float2 e = _MainTex_TexelSize.xy * 2;
            float2 outward = float2(distanceAt(uv - float2(e.x, 0)) - distanceAt(uv + float2(e.x, 0)),
                                    distanceAt(uv - float2(0, e.y)) - distanceAt(uv + float2(0, e.y)));
            outward /= max(length(outward), .0001);
            float2 light;
            sincos(radians(_LightAngle), light.y, light.x);
            return lerp(_Shade, 1, smoothstep(-.7, .9, dot(outward, light)));
        }

        half3 lightColor(half3 face) { return lerp(face * 3, _Warmth.rgb, .4); }
        ENDCG

        // The halo of every letter goes first, so it never washes over the letter beside it.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V v) : SV_Target
            {
                half near = saturate(1 + distanceAt(v.uv));
                half glow = near * near * near * near * _Halo * v.color.a;
                return half4(lightColor(v.color.rgb) * glow, glow * .35);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V v) : SV_Target
            {
                float d = distanceAt(v.uv);
                half cover = saturate(d / max(fwidth(d), .0001) + .5) * v.color.a;
                half edge = (1 - smoothstep(_EdgeWidth * .35, _EdgeWidth, d)) * _Edge * facing(v.uv);
                return half4(lerp(v.color.rgb, lightColor(v.color.rgb), edge) * cover, cover);
            }
            ENDCG
        }
    }
}
