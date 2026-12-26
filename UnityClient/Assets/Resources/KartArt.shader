Shader "Sunday Service Kart/Kart Art"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Solid ("Solid color", Float) = 0
        _MainTex ("Artwork", 2D) = "white" {}
        _Beacon ("Lightbar phase", Float) = 0
        _Wear ("Paint damage", Range(0,1)) = 0
        _Satin ("Matte clearcoat", Float) = 0
        _Gloss ("Smoothness", Range(0,1)) = 0
        _Metal ("Metallic", Range(0,1)) = 0
        _Glow ("Emissive", Vector) = (0,0,0,0)
        _Cull ("Culling", Float) = 2
        _Unlit ("Illuminated signage", Float) = 0
        _LinearMap ("Linear texture", Float) = 0
        _Water ("River current", Float) = 0
        _Grain ("Terrain variations", 2D) = "gray" {}
        _Shoulder ("Shoulder vegetation", Vector) = (0,0,0,0)
        _Neon ("Marquee reflections", Vector) = (0,0,0,0)
        _Scenic ("Scenery lighting", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        CGINCLUDE
        #include "UnityCG.cginc"
        // Both passes use the same world-space gusts. The root vertices
        // have a zero weight, so stalks and tree trunks stay planted.
        void Sway(inout float4 position, half weight)
        {
            float2 xz = mul(unity_ObjectToWorld,position).xz;
            float wave = sin(dot(xz,float2(.47,.19)) + _Time.y * 2.7);
            float gust = sin(dot(xz,float2(.17,.34)) - _Time.y * 1.34);
            position.xz += weight * float2(.15 * wave + .08 * gust, .11 * gust);
        }
        ENDCG
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma multi_compile_local __ KART_FINISH KART_FOLIAGE KART_WORLD KART_PICKUP KART_NEON KART_PRIZE KART_MATTE KART_COAT KART_COAT_FINISH
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            // Freshly painted karts and drivers swap to these two variants.
            #ifdef KART_COAT_FINISH
                #define KART_FINISH
                #define KART_COAT
            #endif
            #ifdef KART_COAT
                #include "KartCoat.cginc"
            #endif

            sampler2D _MainTex, _Grain;
            float4 _MainTex_ST;
            half3 _Glow;
            half4 _Color;
            half _Solid, _Satin, _Wear, _Beacon;
            half _Gloss, _Metal, _Unlit, _LinearMap, _Water;
            half _Scenic;
            half4 _Shoulder, _Neon;

            struct InputVertex
            {
                float4 vertex : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
                #ifndef KART_MATTE
                    float2 uv : TEXCOORD0;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Interpolator
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD1;
                #ifndef KART_MATTE
                    float2 uv : TEXCOORD0;
                    float3 eye : TEXCOORD2;
                #endif
                half3 color : COLOR;
                #ifdef KART_FINISH
                    float3 model : TEXCOORD5;
                #endif
                #ifdef KART_COAT
                    float3 coat : TEXCOORD6;
                #endif
                UNITY_FOG_COORDS(3)
                SHADOW_COORDS(4)
            };

            Interpolator vert(InputVertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Interpolator o;
                #ifdef KART_FOLIAGE
                    Sway(v.vertex,v.color.a);
                #endif
                #ifdef KART_FINISH
                    o.model = v.vertex.xyz;
                #endif
                #ifdef KART_COAT
                    o.coat = v.vertex.xyz*_CoatScale.xyz + _CoatRest.xyz;
                #endif
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                #ifndef KART_MATTE
                    o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                    o.uv += _Water * float2(.015 * cos(_Time.y), .05 * _Time.y);
                    o.eye = WorldSpaceViewDir(v.vertex);
                #endif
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
                #ifdef KART_PICKUP
                    // A passing crate should never fill the chase camera,
                    // especially when a runner crawls beneath a full row.
                    float dither = frac(52.982 * frac(dot(i.pos.xy,float2(.06711056,.00583715))));
                    clip((length(i.eye)-4.8)*.53-dither);
                #endif
                #ifdef KART_MATTE
                    // Matte scenery uses vertex paint and the same sky fill
                    // as the full material, with no map, reflection or glow.
                    half3 albedo = i.color;
                #else
                    half3 map = tex2D(_MainTex, i.uv).rgb;
                    #ifdef UNITY_COLORSPACE_GAMMA
                        map = lerp(GammaToLinearSpace(map), map, _LinearMap);
                    #endif
                    half3 albedo = map * i.color;
                #endif
                half3 n = normalize(i.normal);
                #ifndef KART_FOLIAGE
                    n *= (facing >= 0 ? 1 : -1);
                #endif
                half3 light = _WorldSpaceLightPos0.xyz;
                half3 ambient = ShadeSH9(half4(n, 1));
                // Sky fill keeps the dark side of the kart legible at dusk.
                half3 fill = .29 + .12 * n.y + .32 * saturate(ambient);
                // Cooler bounce on the shadowed side of buildings and trunks,
                // with headroom for the warm key on roofs and tree crowns.
                half3 sky = (.17 + .085 * n.y + .224 * saturate(ambient)) * half3(.82,.92,1.13);
                half shadow = SHADOW_ATTENUATION(i);
                half3 key = _LightColor0.rgb * shadow;
                half3 direct = .47 * key * saturate(dot(n, light));
                #ifdef KART_MATTE
                    half3 lit = albedo * (sky + direct);
                #else
                    half3 halfDir = normalize(light + normalize(i.eye));
                    half3 lambert = lerp(fill,sky,_Scenic) + direct;
                    half shine = pow(saturate(dot(n, halfDir)), 8 + 80 * _Gloss);
                    half3 specular = shine * _Gloss * (.17 + .46 * _Metal) * key;
                    half3 lit = albedo * lambert + specular + map * _Glow;
                #endif
                #ifdef KART_PRIZE
                    // A cold sky contour and a warm enamel stripe lift the
                    // silhouette off the road in either daylight or neon.
                    half3 view = normalize(i.eye);
                    half edge = 1 - saturate(dot(n,view));
                    half band = 1-smoothstep(.012,.109,abs(reflect(-view,n).y-.42));
                    lit += albedo * .37 + (.13*band + .54*edge*edge*edge)
                        * (.37 + albedo) * half3(.74,.91,1.17);
                    lit += .18 * pow(saturate(dot(n,halfDir)),86);
                #endif
                #ifdef KART_FINISH
                    // Red and blue inserts crossfade gently in opposite phases.
                    if (abs(_Beacon) > .5)
                    {
                        half pulse = saturate(.5 + .5 * _Beacon * sin(_Time.y * 8.5));
                        lit += pulse*pulse * (_Glow*2.4 + .13);
                    }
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
                    // Scraped paint along the lower panels, in model space
                    // so it follows a particular kart through a seat swap.
                    half wear = _Wear * saturate(1.5-i.model.y*.6);
                    float2 uv = i.model.xz + i.model.y*float2(.041,.186);
                    half grime = sin(dot(uv,float2(13,7))) * cos(dot(uv,float2(8,11)));
                    half scratch = smoothstep(.89,1,sin(i.model.y*130+uv.y*17+grime*3));
                    lit *= 1 - wear * (.22 + grime * .17);
                    lit = lerp(lit,half3(.27,.20,.15),scratch*saturate((grime+wear-1.05)*2)*wear);
                #endif
                #ifdef KART_FOLIAGE
                    // Soft transmitted sunlight on the far side of a leaf.
                    half edge = 1 - saturate(abs(dot(n,normalize(i.eye))));
                    half back = saturate(dot(-normalize(i.eye),light));
                    lit += albedo * key * (.085 + .28 * edge * back);
                #endif
                half4 result = half4(lerp(lit, albedo, _Unlit), 1);
                #ifdef KART_COAT
                    // A thick clearcoat of its own, over glass, lamps and decals.
                    float thick;
                    half4 wet = WetCoat(i.coat,thick);
                    half3 eye = normalize(i.eye), bent = CoatNormal(n,i.eye,thick);
                    half3 paint = wet.rgb * (fill + .16 + .5*key*saturate(dot(bent,light)));
                    half3 mirror = reflect(-eye,bent);
                    half gleam = pow(saturate(dot(mirror,normalize(half3(-.35,.85,.1)-.4*eye))),20);
                    half skin = 1-saturate(dot(bent,eye));
                    paint += gleam*.42 + .3*skin*skin*skin
                        + key*(.75*pow(saturate(dot(bent,normalize(light+eye))),110));
                    result.rgb = lerp(result.rgb,paint,wet.a);
                #endif
                #ifdef KART_WORLD
                    // Heterogeneous grass, cracked paving and drifting cloud
                    // shade. World coordinates keep adjacent strips seamless.
                    float2 p = (_WorldSpaceCameraPos - i.eye).xz;
                    if (_Water > .5)
                    {
                        float2 uv = p * float2(.003,.014);
                        half2 a = tex2D(_Grain,uv + _Time.y * float2(.0018,.007)).rg;
                        half2 b = tex2D(_Grain,uv.yx * .54 + _Time.y * float2(.003,-.004)).rg;
                        half3 ripple = normalize(half3((a.x+b.x-1)*.21,1,(a.y+b.y-1)*.18));
                        half fresnel = pow(1-saturate(dot(normalize(i.eye),ripple)),4);
                        half sparkle = smoothstep(.51,.8,a.y+b.x-1);
                        half glint = pow(saturate(dot(ripple,halfDir)),96);
                        half3 skyReflection = unity_FogColor.rgb;
                        #ifdef UNITY_COLORSPACE_GAMMA
                            skyReflection = GammaToLinearSpace(skyReflection);
                        #endif
                        result.rgb *= .89 + .16 * (a.x+b.y-1);
                        result.rgb = lerp(result.rgb,skyReflection,.36*fresnel);
                        result.rgb += key * (.31 * sparkle + .65 * glint);
                    }
                    else
                    {
                        half dapple = tex2D(_Grain,p*.004).g - .5;
                        half grain = tex2D(_Grain,p*.065).r - .5;
                        half cloud = tex2D(_Grain,p*.00036 + _Time.y*.00032).b - .5;
                        half grass = saturate((i.color.g-i.color.b)*4);
                        half shade = .32*cloud + (.09+.31*grass)*dapple + .14*grain;
                        result.rgb *= 1+shade*saturate(n.y);
                        // Feather dirt into the planted edge. Both sides of
                        // the road have U=0 at the kerb and U=1 at the grass.
                        half edge = i.uv.x / max(1,_MainTex_ST.x) + .42*dapple + .18*grain;
                        result.rgb *= lerp(1,_Shoulder.rgb,_Shoulder.a*smoothstep(.44,.94,edge));
                    }
                #endif
                #ifdef KART_NEON
                    // Colored streaks follow the kerbs through bends. Vary
                    // their intensity with the view angle and surface grain.
                    float2 p = (_WorldSpaceCameraPos - i.eye).xz;
                    half roughness = tex2D(_Grain,p*.057).r - .5;
                    half2 signs = tex2D(_Grain,i.uv * float2(.16,.012) + roughness*.003).rg;
                    half streak = smoothstep(.16,.91,signs.r + .44 * roughness);
                    half lane = saturate(abs(i.uv.x * 2 - 1));
                    half grazing = 1 - saturate(dot(normalize(i.eye),n));
                    half3 hue = lerp(half3(.023,.81,1),_Neon.rgb,smoothstep(.25,.75,i.uv.x));
                    result.rgb += hue * _Neon.w * lane * lane * grazing *
                        (.15 + streak * (.57 + signs.g*.56)) * saturate(n.y);
                #endif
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
            #pragma multi_compile_local __ KART_FOLIAGE
            #include "UnityCG.cginc"
            struct Varyings { V2F_SHADOW_CASTER; };
            Varyings shadowVert(appdata_full v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                #ifdef KART_FOLIAGE
                    Sway(v.vertex,v.color.a);
                #endif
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
