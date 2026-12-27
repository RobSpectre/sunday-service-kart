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
            // Where each view's lens and its own racer are, and the plane of
            // the road below that racer.
            float4 _Lenses[4], _Racers[4], _Roads[4];
            struct Puff
            {
                float4 position:SV_POSITION;
                half4 tint:COLOR;
                half2 uv:TEXCOORD0;
                float3 world:TEXCOORD1;
                float4 racer:TEXCOORD2;
                float height:TEXCOORD3;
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
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.racer=0;
                o.height=1;
                for(int n=0;n<4;n++)
                {
                    float3 off=_Lenses[n].xyz-_WorldSpaceCameraPos;
                    if(_Lenses[n].w<=0 || dot(off,off)>=.01)continue;
                    o.racer=float4(_Racers[n].xyz,1);
                    o.height=dot(_Roads[n],float4(o.world,1));
                }
                return o;
            }
            half4 frag(Puff i):SV_Target
            {
                half4 puff=tex2D(_MainTex,i.uv)*i.tint;
                // Nobody loses their own racer in a cloud. Smoke between the
                // lens and the racer thins out where it would cover them.
                float3 sight=i.racer.xyz-_WorldSpaceCameraPos, ray=i.world-_WorldSpaceCameraPos;
                float reach=max(length(sight),.01), along=dot(ray,sight)/reach;
                float aside=length(ray*(reach/max(along,.5))-sight);
                float open=(1-smoothstep(1.5,3.9,aside))*(1-smoothstep(reach+.5,reach+3.5,along))*i.racer.w;
                puff.a*=1-.86*open;
                // Let puffs melt into the road instead of being cut by it.
                float near=1-smoothstep(9,18,length(i.world-i.racer.xyz));
                puff.a*=lerp(1,smoothstep(0,.5,i.height),near*i.racer.w);
                return puff;
            }
            ENDCG
        }
    }
}
