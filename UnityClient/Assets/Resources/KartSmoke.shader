Shader "Sunday Service Kart/Tire Smoke"
{
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Puff
            {
                float4 position:SV_POSITION;
                half4 tint:COLOR;
                half2 p:TEXCOORD0;
            };
            Puff vert(appdata_full v)
            {
                Puff o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.p=v.texcoord.xy*2-1;
                o.tint=v.color;
                o.tint.a*=smoothstep(1.35,4.8,o.position.w);
                return o;
            }
            half lobe(half2 p,half2 center,half scale)
            {
                half2 v=p-center;
                return 1-dot(v,v)*scale;
            }
            half4 frag(Puff i):SV_Target
            {
                // Layer broad, soft lobes around a shaded core. Particle
                // rotation and growth roll the edges as each puff disperses.
                half2 p=i.p;
                half body=max(lobe(p,half2(-.18,-.04),1.65),lobe(p,half2(.31,.15),2.55));
                body=max(body,lobe(p,half2(-.05,.53),5.1));
                body=max(body,lobe(p,half2(.25,-.46),4.65));
                half density=smoothstep(.02,.91,body);
                half3 color=i.tint.rgb*(.84+.22*density+.1*p.y);
                return half4(color,i.tint.a*density);
            }
            ENDCG
        }
    }
}
