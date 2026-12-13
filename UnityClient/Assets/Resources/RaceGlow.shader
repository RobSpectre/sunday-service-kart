Shader "Sunday Service Kart/RaceGlow" {
    Properties { _Color("Tint",Color)=(1,1,1,1) }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out { float4 pos:SV_POSITION; fixed4 tint:COLOR; };
            fixed4 _Color;
            Out vert(appdata_full v){Out o; o.pos=UnityObjectToClipPos(v.vertex); o.tint=v.color*_Color; return o;}
            fixed4 frag(Out i):SV_Target{return i.tint;}
            ENDCG
        }
    }
}
