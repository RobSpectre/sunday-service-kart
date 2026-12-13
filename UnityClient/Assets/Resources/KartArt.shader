Shader "Sunday Service Kart/Kart Art"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Solid ("Solid color", Float) = 0
        _MainTex ("Artwork", 2D) = "white" {}
        _Satin ("Matte clearcoat", Float) = 0
        _Gloss ("Smoothness", Range(0,1)) = 0
        _Metal ("Metallic", Range(0,1)) = 0
        _Glow ("Emissive", Vector) = (0,0,0,0)
        _Cull ("Culling", Float) = 2
        _Unlit ("Illuminated signage", Float) = 0
        _LinearMap ("Linear texture", Float) = 0
        _Water ("River current", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma multi_compile_local __ KART_FINISH
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half3 _Glow;
            half4 _Color;
            half _Solid, _Satin;
            half _Gloss, _Metal, _Unlit, _LinearMap, _Water;

            struct InputVertex
            {
                float4 vertex : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Interpolator
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 eye : TEXCOORD2;
                half3 color : COLOR;
                UNITY_FOG_COORDS(3)
                SHADOW_COORDS(4)
            };

            Interpolator vert(InputVertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Interpolator o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv += _Water * float2(.015 * cos(_Time.y), .05 * _Time.y);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.eye = WorldSpaceViewDir(v.vertex);
                // Instance paint in the archive is stored as sRGB bytes.
                o.color = lerp(GammaToLinearSpace(v.color.rgb), _Color.rgb, _Solid);
                #ifdef UNITY_COLORSPACE_GAMMA
                    if (_Solid > .5) o.color = GammaToLinearSpace(_Color.rgb);
                #endif
                UNITY_TRANSFER_FOG(o, o.pos);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(Interpolator i, float facing : VFACE) : SV_Target
            {
                half3 map = tex2D(_MainTex, i.uv).rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                    map = lerp(GammaToLinearSpace(map), map, _LinearMap);
                #endif
                half3 albedo = map * i.color;
                half3 n = normalize(i.normal) * (facing >= 0 ? 1 : -1);
                half3 light = _WorldSpaceLightPos0.xyz;
                half3 halfDir = normalize(light + normalize(i.eye));
                half3 ambient = ShadeSH9(half4(n, 1));
                // Sky fill keeps the dark side of the kart legible at dusk.
                ambient = .29 + .12 * n.y + .32 * saturate(ambient);
                half shadow = SHADOW_ATTENUATION(i);
                half3 key = _LightColor0.rgb * shadow;
                half3 lambert = ambient + .47 * key * saturate(dot(n, light));
                half shine = pow(saturate(dot(n, halfDir)), 8 + 80 * _Gloss);
                half3 specular = shine * _Gloss * (.17 + .46 * _Metal) * key;
                half3 lit = albedo * lambert + specular + map * _Glow;
                #ifdef KART_FINISH
                    // Two bands of environment light follow the contours of the
                    // chassis as the car turns. Broad satin rolloff on the AMG.
                    half3 view = normalize(i.eye);
                    half3 reflected = reflect(-view,n);
                    half horizon = smoothstep(-.14,.34,reflected.y);
                    half rim = pow(1-saturate(dot(n,view)),3);
                    half3 sheen = lerp(half3(.06,.035,.02),unity_FogColor.rgb,horizon);
                    half softness = .09 + _Satin*.23;
                    half stripe = 1-smoothstep(0,softness,abs(reflected.y-.24));
                    half clearcoat = (.27+.72*_Gloss) * (1-.72*_Satin);
                    lit += (sheen*(.05+.46*rim) + key*(.09+.12*rim)*stripe)*clearcoat;
                    lit *= lerp(.78,1.02,saturate(n.y+.76));
                #endif
                half4 result = half4(lerp(lit, albedo, _Unlit), 1);
                #ifdef UNITY_COLORSPACE_GAMMA
                    result.rgb = LinearToGammaSpace(result.rgb);
                #endif
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex shadowVert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Varyings { V2F_SHADOW_CASTER; };
            Varyings shadowVert(appdata_base v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(Varyings i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
