Shader "Sunday Service Kart/RaceGlow" {
    Properties {
        _Color("Tint",Color)=(1,1,1,1)
        _RaceTime("Race time",Float)=0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ KART_TIRE_PRINTS
            #include "UnityCG.cginc"
            struct Out { float4 pos:SV_POSITION; fixed4 tint:COLOR; };
            fixed4 _Color;
            float _RaceTime;
            Out vert(appdata_full v)
            {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                #ifdef KART_TIRE_PRINTS
                    // UV holds the contact time and burnout flag. All four
                    // corners share them, so expired patches can collapse.
                    float age=_RaceTime-v.texcoord.x;
                    float hot=v.texcoord.y;
                    float fade=saturate((6+5*hot-age)*.45);
                    float heat=hot*saturate(1-age*3.6);
                    float4 paint=float4(22+182*heat,17+48*heat,30,fade*(112+79*hot));
                    o.tint=floor(paint)*(1.0/255.0);
                    if(fade==0)o.pos=float4(0,0,0,1);
                #else
                    o.tint=v.color*_Color;
                #endif
                return o;
            }
            fixed4 frag(Out i):SV_Target{return i.tint;}
            ENDCG
        }
    }
}
