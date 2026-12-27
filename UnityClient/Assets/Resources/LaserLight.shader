// Beams and flashes that add their light to the picture, but keep their own
// colour in front of a bright sky or a sunlit road.
Shader "Sunday Service Kart/Laser Light" {
    SubShader {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Light { float4 pos:SV_POSITION; half4 tint:COLOR; };
            Light vert(appdata_full v)
            {
                Light o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.tint=v.color;
                o.tint.a*=smoothstep(.6,2.4,o.pos.w);
                return o;
            }
            half4 frag(Light i):SV_Target
            {
                half a=i.tint.a*i.tint.a;
                return half4(i.tint.rgb*a*1.25,a*.62);
            }
            ENDCG
        }
    }
}
