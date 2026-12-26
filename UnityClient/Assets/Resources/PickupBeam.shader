Shader "Sunday Service Kart/Pickup Beam"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Beam { float4 pos:SV_POSITION; half4 tint:COLOR; float rise:TEXCOORD0; };
            Beam vert(appdata_full v)
            {
                Beam o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.tint=v.color;
                // Clear the view of a driver standing inside the light.
                o.tint.a*=smoothstep(3,9,o.pos.w);
                o.rise=v.vertex.y;
                return o;
            }
            half4 frag(Beam i):SV_Target
            {
                half4 c=i.tint;
                half band=smoothstep(.62,.98,sin(i.rise*2.6-_Time.y*3.4));
                c.rgb=lerp(c.rgb,half3(1,1,1),.18+.35*band);
                c.a=saturate(c.a*(1+.75*band));
                return c;
            }
            ENDCG
        }
    }
}
