Shader "Sunday Service Kart/Party Plastic"
{
    Properties
    {
        _RaceTime("Race time",Float)=0
        _Dissolve("Camera clearance",Float)=6
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _RaceTime, _Dissolve;
            struct Toy
            {
                float4 pos:SV_POSITION;
                half3 tint:COLOR;
                half3 normal:TEXCOORD0;
                half3 eye:TEXCOORD1;
                float depth:TEXCOORD2;
            };
            Toy vert(appdata_full v)
            {
                Toy o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.depth=o.pos.w;
                o.eye=normalize(WorldSpaceViewDir(v.vertex));
                o.normal=UnityObjectToWorldNormal(v.normal);
                half pulse=sin(7.0*_RaceTime-6.28318*v.color.a);
                half lamp=step(v.color.a,.97);
                o.tint=lerp(v.color.rgb,lerp(v.color.rgb*.59,half3(1,1,.95),saturate(.46+.59*pulse)),lamp);
                return o;
            }
            half4 frag(Toy i):SV_Target
            {
                // Dissolve passing balloons and overhead bars before they
                // can block the path from a driver's chase camera.
                float pattern=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
                clip(i.depth-_Dissolve-.88*pattern);
                half3 n=normalize(i.normal);
                half3 eye=normalize(i.eye);
                half3 key=half3(-.44,.81,-.39);
                half sky=.86+.14*n.y+.125*dot(n,key);
                half rim=1-saturate(dot(n,eye));
                half spec=saturate(dot(n,normalize(key+eye)));
                half glaze=.24*pow(spec,26)+.39*rim*rim*rim;
                half3 c=i.tint*sky+glaze*half3(.85,.94,1);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return half4(c,1);
            }
            ENDCG
        }
    }
}
