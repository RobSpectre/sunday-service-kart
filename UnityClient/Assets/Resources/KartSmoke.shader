Shader "Sunday Service Kart/Tire Smoke"
{
    Properties { _MainTex("Billows",2D)="white" {} }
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
            sampler2D _MainTex;
            struct Puff
            {
                float4 position:SV_POSITION;
                half4 tint:COLOR;
                half2 uv:TEXCOORD0;
            };
            Puff vert(appdata_full v)
            {
                Puff o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.tint=v.color;
                // A cloud remains visible from a following kart, then fades
                // as that camera passes through it. Per-view in split screen.
                o.tint.a*=smoothstep(2.5,8.4,o.position.w);
                return o;
            }
            half4 frag(Puff i):SV_Target
            {
                return tex2D(_MainTex,i.uv)*i.tint;
            }
            ENDCG
        }
    }
}
