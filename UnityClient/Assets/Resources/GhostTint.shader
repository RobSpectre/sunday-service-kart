Shader "Sunday Service Kart/Ghost" {
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out {float4 pos:SV_POSITION; float rim:TEXCOORD0;};
            Out vert(appdata_base v){
                Out o; o.pos=UnityObjectToClipPos(v.vertex);
                o.rim=1-saturate(dot(normalize(ObjSpaceViewDir(v.vertex)),v.normal));
                return o;
            }
            fixed4 frag(Out i):SV_Target {return fixed4(.2+i.rim*.7,.94,1,.073+.19*i.rim);}
            ENDCG
        }
    }
}
