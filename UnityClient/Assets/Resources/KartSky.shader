Shader "Sunday Service Kart/Race Sky"
{
    Properties
    {
        _Horizon ("Landscape", 2D) = "black" {}
        _Clouds ("Cloud bank", 2D) = "black" {}
        _Haze ("Horizon", Color) = (0.4,0.8,1,1)
        _Zenith ("Upper sky", Color) = (0.1,0.35,0.9,1)
        _GlowTint ("Key light", Color) = (1,0.95,0.8,1)
        _SunDir ("Sun direction", Vector) = (-0.69,0.43,0.6,0)
        _Night ("Night", Float) = 0
        _Harvest ("Harvest moon", Float) = 0
        _CityDrop ("City base below horizon (radians)", Float) = 0
        _SunSize ("Solar radius", Float) = 0.05
        _Kind ("Weather", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ KART_WEATHER
            #include "UnityCG.cginc"

            #if defined(KART_WEATHER)
            float _Kind;
            struct WeatherVertex
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct WeatherPixel
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            WeatherPixel vert(WeatherVertex v)
            {
                WeatherPixel o;
                float3 seed = v.vertex.xyz;
                float t = _Time.y;
                float phase = 53.0 * seed.x + t * (1.8 + seed.z);
                float3 cell = float3(84, 15, 84);
                float3 drift = float3(1.31 * sin(phase) + t * .53, -t * (.87 + seed.z * .93), .62 * t + cos(phase));
                bool flicker = _Kind == 2 || _Kind == 0;
                if (flicker) drift.y = 1.2 * sin(phase) + .34 * t;

                // Repeat a world-space volume separately around each camera.
                // Fade out the edges before recycling, including the vertical seam.
                float3 p = (frac(seed + (drift - _WorldSpaceCameraPos) / cell + .5) - .5) * cell;
                float dist = length(p);
                float visibility = smoothstep(6, 11, dist) * (1 - smoothstep(31, 41, dist));
                visibility *= 1 - smoothstep(5.0, 7.45, abs(p.y));
                float2 corner = v.uv;
                if (flicker)
                {
                    corner *= (_Kind == 2 ? .16 : .075) * (1 + .28 * cos(phase));
                    visibility *= .71 + .29 * sin(phase);
                }
                else
                {
                    corner *= float2(.046 * (.18 + .82 * abs(cos(phase * 1.66))), .106);
                    float s, c;
                    sincos(phase, s, c);
                    corner = float2(c * corner.x - s * corner.y, s * corner.x + c * corner.y);
                }
                float3 eye = mul((float3x3)UNITY_MATRIX_V, p);
                o.pos = mul(UNITY_MATRIX_P, float4(eye + float3(corner, 0), 1));
                o.uv = v.uv;
                o.color = half4(v.color.rgb, visibility);
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color.rgb = GammaToLinearSpace(o.color.rgb);
                #endif
                return o;
            }

            half4 frag(WeatherPixel i) : SV_Target
            {
                half4 ink = i.color;
                float2 p = abs(i.uv);
                if (_Kind == 2 || _Kind == 0)
                {
                    float r = length(p);
                    float core = 1 - smoothstep(.09, .28, r);
                    float glint = (1 - smoothstep(0, .13, min(p.x,p.y))) * saturate(1 - r);
                    ink.rgb += .7 * core;
                    ink.a *= saturate(core + glint + .33 * saturate(1 - r));
                }
                if (_Kind == 3)
                {
                    ink.a *= 1 - smoothstep(.82, 1, p.x * p.x + p.y);
                    ink.rgb *= .78 + .22 * step(0, i.uv.x);
                }
                return ink;
            }

            #else
            sampler2D _Clouds, _Horizon;
            half3 _Haze, _Zenith, _GlowTint;
            float3 _SunDir;
            float _Night, _SunSize, _CityDrop, _Harvest;

            struct SkyPixel
            {
                float4 pos : SV_POSITION;
                float3 ray : TEXCOORD0;
            };
            SkyPixel vert(float4 vertex : POSITION)
            {
                SkyPixel o;
                o.pos = UnityObjectToClipPos(vertex);
                o.ray = vertex.xyz;
                return o;
            }

            float starfield(float2 uv)
            {
                float2 tile = floor(uv);
                float3 h = frac(tile.xyx * float3(.113, .127, .163));
                h += dot(h, h.yzx + 13.09);
                float3 random = frac((h.xxy + h.yzz) * h.zyx);
                float2 offset = abs(frac(uv) - .2 - .6 * random.xy);
                float twinkle = .66 + .34 * cos(_Time.y * (1 + random.y) + random.x * 71);
                float r = length(offset);
                float shine = 1 - smoothstep(.015, .078, r);
                shine += (1 - smoothstep(0, .026, min(offset.x, offset.y))) * saturate(1 - r * 5) * .62;
                return shine * twinkle * step(.63, random.z);
            }

            half4 frag(SkyPixel i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float u = .5 + atan2(-d.z,d.x) * .15915494;
                float elevation = asin(clamp(d.y,-1,1));
                float t = _Time.y;
                half3 sky = lerp(_Haze, _Zenith, smoothstep(0, .67, d.y));
                if (_Harvest > .5)
                {
                    half3 blush = lerp(_Haze, half3(.81,.4,.55), smoothstep(0,.15,d.y));
                    sky = lerp(blush, _Zenith, smoothstep(.15,.42,d.y));
                }
                float radius = distance(d, _SunDir);
                float blur = max(.0015, fwidth(radius));
                float disk = 1 - smoothstep(_SunSize - blur, _SunSize + blur, radius);
                float halo = exp2(-radius * radius * 14) * .26 + exp2(-radius * 17) * .55;
                half3 discColor = lerp(half3(1,.98,.74), half3(.99,.93,1), _Night);
                if (_Night > .5)
                {
                    float3 side = normalize(cross(float3(0,1,0), _SunDir));
                    float3 shade = normalize(_SunDir + side * .024 + float3(0,.017,0));
                    if (_Harvest > .5)
                    {
                        // A full golden moon over the starting straight. Use
                        // three softly edged spots to give the disc depth.
                        float2 uv = float2(dot(d,side),d.y-_SunDir.y) / _SunSize;
                        float spot = min(distance(uv,float2(-.33,.16))-.26,
                            min(distance(uv,float2(.33,-.26))-.16,distance(uv,float2(.07,-.53))-.096));
                        discColor = lerp(half3(1,.86,.6),half3(1,.93,.73),smoothstep(-.02,.02,spot));
                        halo *= 2;
                    }
                    else disk *= smoothstep(.04 - blur, .04 + blur, distance(d,shade));
                    sky += starfield(float2(u * 128, elevation * 23)) * smoothstep(.1,.4,d.y)
                         * smoothstep(.06,.14,radius) * half3(.86,.88,1);
                }
                sky += _GlowTint * halo * lerp(1, .24, _Night);
                sky = lerp(sky, discColor, disk);

                float2 cloudUV = float2(u - t * .0016, elevation * 1.12 - .068);
                half3 cloud = tex2D(_Clouds, cloudUV).rgb;
                half high = tex2D(_Clouds, float2(u + .36 - t * .0008, elevation * 1.9 - .41)).r;
                half3 lit = lerp(_Haze, _GlowTint, .64);
                half3 ice = lerp(_Zenith, _Haze, .67);
                sky = lerp(sky, lit, high * lerp(.23,.085,_Night));
                half3 silver = lerp(lerp(ice,lit,.4), lit + .15, cloud.g);
                half3 moonlight = lerp(ice * .68, ice + .17, cloud.g);
                half3 rim = _GlowTint * cloud.b * (.06 + .14 * saturate(1 - radius));
                sky = lerp(sky, lerp(silver,moonlight,_Night) + rim, cloud.r * lerp(.9,.46,_Night));

                if (_CityDrop < 0)
                {
                    // Float above a drifting bank instead of a city skyline.
                    half bank = tex2D(_Clouds,float2(u+.15 + t*.0006,elevation*1.8+.26)).r;
                    half base = smoothstep(-.15,.09,-elevation);
                    sky = lerp(sky,lerp(_Haze,half3(1,.96,1),.85),base*.63+.33*bank);
                    return half4(sky,1);
                }
                half4 land = tex2D(_Horizon, float2(u, (elevation + _CityDrop) * 2.55));
                if (_CityDrop > 0)
                {
                    // Fade the distant district towards the local haze, but
                    // keep its foundation opaque all the way to the riverbank.
                    // The transparent texels around roofs are black, so the
                    // mip-filtered colour already includes edge coverage.
                    half mist = lerp(.31, .15, smoothstep(-.14, .1, elevation));
                    half3 city = lerp(land.rgb, _Haze * land.a, mist);
                    return half4(sky * (1 - land.a) + city, 1);
                }
                sky = lerp(sky, land.rgb, land.a * smoothstep(-.032,.078,elevation));
                return half4(lerp(_Haze, sky, smoothstep(-.025,.035,elevation)), 1);
            }
            #endif
            ENDCG
        }
    }
}
