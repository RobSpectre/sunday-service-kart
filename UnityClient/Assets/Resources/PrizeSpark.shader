Shader "Sunday Service Kart/Prize Spark"
{
    Properties { _Chip("Chip",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Chip;
            struct Spark { float4 position:SV_POSITION; half2 uv:TEXCOORD0; half4 tint:COLOR; };
            Spark vert(appdata_full v)
            {
                Spark o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy*2-1;
                o.tint=v.color;
                o.tint.a*=smoothstep(1,3,o.position.w);
                return o;
            }
            half4 frag(Spark i):SV_Target
            {
                half2 p=abs(i.uv);
                half4 c=i.tint;
                if(_Chip>.5)
                {
                    // Two facets catch the light as the fragments tumble.
                    c.a*=1-smoothstep(.81,.98,p.x*1.62+p.y);
                    c.rgb=lerp(c.rgb*.73,c.rgb*.78+.22,step(i.uv.y*.31,i.uv.x));
                }
                else
                {
                    half halo=saturate(1-dot(p,p));
                    half rays=saturate(1-min(p.x,p.y)*10)*saturate(1-max(p.x,p.y));
                    half core=saturate(1-dot(p,p)*14);
                    c.a*=saturate(halo*halo*.33+rays*1.65+core);
                    c.rgb=lerp(c.rgb,half3(1,1,1),core);
                }
                return c;
            }
            ENDCG
        }
    }
}
