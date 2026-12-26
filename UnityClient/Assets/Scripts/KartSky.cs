using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // One skybox and one GPU-animated particle mesh serve every viewport.
    public sealed partial class KartSky : IDisposable
    {
        readonly Material oldSky = RenderSettings.skybox;
        readonly Light oldSun = RenderSettings.sun;
        readonly AmbientMode oldAmbient = RenderSettings.ambientMode;
        readonly Color oldTop = RenderSettings.ambientSkyColor, oldMid = RenderSettings.ambientEquatorColor,
                       oldBase = RenderSettings.ambientGroundColor, oldFog = RenderSettings.fogColor;
        readonly bool fogEnabled = RenderSettings.fog;
        readonly FogMode oldMode = RenderSettings.fogMode;
        readonly float oldNear = RenderSettings.fogStartDistance, oldFar = RenderSettings.fogEndDistance;
        readonly GameObject key, flakes;
        readonly Material skybox, weather;
        readonly Texture2D horizon, clouds;
        readonly Mesh motes;
        readonly float fogNear, fogFar;
        bool disposed;

        // Bring the haze forward with the revised draw distance, leaving
        // the entire playable sightline in view on the lightest setting.
        internal float SetDistance(int course,int tier)
        {
            float full=course>=15 ? 390 : 280;
            float distance=tier==1 ? (course==SimRace.CloudCarnival?256:200) : tier==2 ? full*.8f : full;
            RenderSettings.fogStartDistance=Mathf.Min(fogNear,distance*(course==SimRace.CloudCarnival?.55f:.42f));
            RenderSettings.fogEndDistance=Mathf.Min(fogFar,distance-8);
            return distance;
        }

        static Color32 RGB(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        public KartSky(Transform root, int course, int sky, int zenith, int sun, bool night)
        {
            var shader = Resources.Load<Shader>("KartSky");
            if (!shader) throw new InvalidOperationException("Missing Resources/KartSky.shader");
            var rand = new System.Random(45 + course * 19);
            bool mesa = course == 1 || course == 5 || course == 12;
            bool prairie = course == 0 || course == 4 || course == 8;
            int family = prairie ? 0 : mesa ? 1 : night ? 3 : 2;
            bool harvest = course == SimRace.PumpkinParade;
            float disc = harvest ? 204 : (910 + course * 657) % 3760 + 110;
            float azimuth = (disc / 4096f - .5f) * 2 * Mathf.PI;
            Vector3 direction = new Vector3(Mathf.Cos(azimuth), harvest ? .25f : mesa ? .29f : .49f, -Mathf.Sin(azimuth)).normalized;
            bool carnival = course == SimRace.CloudCarnival;
            horizon = carnival ? null : Panorama(rand, family, course);
            clouds = CloudBank(rand);
            skybox = new Material(shader) { name = "Race skyline" };
            skybox.SetTexture("_Horizon", horizon);
            skybox.SetTexture("_Clouds", clouds);
            skybox.SetColor("_Haze", RGB(sky));
            skybox.SetColor("_Zenith", RGB(zenith));
            skybox.SetColor("_GlowTint", RGB(sun));
            skybox.SetVector("_SunDir", direction);
            skybox.SetFloat("_Night", night ? 1 : 0);
            skybox.SetFloat("_Harvest", harvest ? 1 : 0);
            // Sink the city below eye level. The river's downhill approach
            // exposes more of the distant bank than the coastal circuits.
            skybox.SetFloat("_CityDrop", carnival ? -1 : harvest ? .043f : family < 2 ? 0 : course == 6 ? .147f : .105f);
            skybox.SetFloat("_SunSize", harvest ? .066f : mesa ? .078f : .049f);
            RenderSettings.skybox = skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = RGB(sky);
            RenderSettings.fogStartDistance = fogNear = carnival || SimRace.GrandPrix(course) ? 140 : course >= 15 ? (night ? 90 : 118) : course == 7 ? 30 : night ? 60 : 68;
            RenderSettings.fogEndDistance = fogFar = course >= 15 ? (night ? 290 : 344) : course == 7 ? 138 : night ? 208 : 234;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = RGB(course == 7 ? 0xcbd9ff : night ? 0xd1d9ff : 0xfffaff);
            RenderSettings.ambientEquatorColor = Color.Lerp(RGB(sky), RGB(0xfffaff), carnival ? .55f : .42f);
            RenderSettings.ambientGroundColor = RGB(carnival ? 0xb3dafe : harvest ? 0xffaca5 : course == 10 || course == 18 ? 0xec95ff : 0xb5aeb3);

            key = new GameObject("Course sunlight");
            key.transform.SetParent(root, false);
            // A lower key stretches the shadows of trees and towers across
            // the course on the sunset runs. Keep the grid lit at night.
            bool sunset = mesa || course == 6 || course == 11 || course == 16 || course == 17;
            key.transform.rotation = Quaternion.LookRotation(-direction - Vector3.up * (sunset ? .2f : .4f));
            var light = key.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = RGB(sun);
            light.intensity = harvest ? 1.16f : night ? .83f : 1.45f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = night ? .57f : .84f;
            light.shadowBias = .045f;
            light.shadowNormalBias = .19f;
            light.shadowResolution = LightShadowResolution.FromQualitySettings;
            RenderSettings.sun = light;

            bool blossom = course == SimRace.Suzuka;
            bool confetti = carnival || blossom || course == 10 || course == 18, spirits = course == 7 || harvest;
            bool leaves = course == 4 || course == 5 || course == 6 || course == 9 || course == 11 ||
                course >= 13 && course <= 17;
            int count = carnival ? 155 : blossom ? 210 : confetti ? 550 : spirits ? 190 : leaves ? 104 : 60;
            var swatches = blossom ? new[] { 0xffb3ca, 0xffd9e5, 0xff94b6 } : confetti ? new[] { 0xff2694, 0x26fcff, 0xffdf47, 0xf2eaff }
                : harvest ? new[] { 0xfff2a4, 0xffd566, 0xffac58 }
                : spirits ? new[] { 0x7fffe6, 0x8ad4ff, 0xeb8cff }
                : leaves ? new[] { 0xffc526, 0xee7722, 0xa9e235 }
                : new[] { 0xfff8c4, 0xffec97, 0xfffad6 };
            weather = new Material(shader) { name = "Drifting accents", renderQueue = (int)RenderQueue.Transparent };
            weather.EnableKeyword("KART_WEATHER");
            weather.SetFloat("_Kind", confetti ? 1 : spirits ? 2 : leaves ? 3 : 0);
            motes = Flakes(rand, swatches, count);
            flakes = new GameObject("Track atmosphere");
            flakes.transform.SetParent(root, false);
            flakes.AddComponent<MeshFilter>().sharedMesh = motes;
            var renderer = flakes.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = weather;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic = false;
        }

        const int Width = 4096, Height = 256;
        static Texture2D Band(string name, Color32[] pixels, bool linear = false)
        {
            var texture = new Texture2D(Width, pixels.Length / Width, TextureFormat.RGBA32, true, linear)
            {
                name = name, wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // The skyline is stationary, separate from the drifting clouds.
        static Texture2D Panorama(System.Random rand, int family, int course)
        {
            if (course >= 15 && course <= 17) return RiverCities(rand, course);
            var circuit = CircuitHorizon(rand, course);
            if (circuit) return circuit;
            var pixels = new Color32[Width * Height];
            bool coast = (course >= 9 && course <= 11) || course >= 14;
            bool dusk = course == 6 || course == 11 || course == 16 || course == 17, night = family == 3;
            int[] colors = family == 0 ? new[] { 0x98cfc6, 0x68b799, 0x488c64 }
                : family == 1 ? new[] { 0xd68669, 0xc45c45, 0x8d4038 }
                : dusk ? new[] { 0xb88c8b, 0x856c85, 0x48476e }
                : family == 2 ? new[] { 0x99bcd3, 0x7899b6, 0x526f91 }
                : new[] { 0x635093, 0x352b6a, 0x201b4b };
            void Block(int x, int y, int w, int h, Color32 color)
            {
                for (int j = Math.Max(y, 0); j < Math.Min(y + h, Height); ++j)
                    for (int i = x; i < x + w; ++i) pixels[j * Width + (i & (Width - 1))] = color;
            }
            if (course == SimRace.PumpkinParade)
            {
                // Houses on the next hill echo the lit gables beside the track.
                for (int layer = 0; layer < 2; layer++)
                {
                    var color = RGB(layer == 0 ? 0x874884 : 0x542d72);
                    for (int x = 0; x < Width; x += 33)
                    {
                        int y = 61 - layer * 22 + Mathf.RoundToInt(11 * Mathf.Sin(16 * Mathf.PI * x / Width + layer));
                        for (int i = -55; i <= 55; i++)
                        {
                            int h = Mathf.RoundToInt(29 * Mathf.Sqrt(Mathf.Max(0, 1 - i * i / 3025f)));
                            Block(x + i, 0, 1, y + h, color);
                        }
                        if (rand.NextDouble() > .45) continue;
                        Block(x, y, 36, 35, color);
                        for (int i = 0; i < 18; i++) Block(x + i, y + 35 + i, 36 - 2 * i, 1, color);
                        for (int k = 0; k < 3; k++) Block(x + 5 + 11 * k, y + 26, 4, 6, RGB(0xffcc85));
                    }
                }
                return Band("Cottage lights", pixels);
            }
            for (int layer = 0; layer < 3; ++layer)
            {
                Color32 paint = RGB(colors[layer]);
                for (int x = 0; x < Width;)
                {
                    float a = x * (2 * Mathf.PI / Width);
                    int ripple = Mathf.RoundToInt(9 * (Mathf.Sin(a * 8 + layer) + Mathf.Sin(a * 20)));
                    if (family < 2)
                    {
                        bool cliffs = family == 1;
                        int y = 39 - layer * 13 + ripple + (cliffs ? 28 + rand.Next(40) : rand.Next(17));
                        int half = cliffs ? rand.Next(36, 100) : rand.Next(22, 54);
                        for (int u = -half; u <= half; ++u)
                        {
                            float t = Mathf.Abs((float)u / half);
                            int h = cliffs ? (int)(y * Mathf.Clamp01((1 - t) * 3.4f))
                                : y + (int)(17 * Mathf.Sqrt(1 - t * t));
                            Block(x + u, 0, 1, h, paint);
                            if (cliffs && h > 4) Block(x + u, h - 4, 1, 4, Color.Lerp(paint, RGB(0xffba70), .29f));
                        }
                        x += cliffs ? half : half / 2;
                        continue;
                    }
                    // Small, pale towers behind larger, darker blocks. Keep
                    // Wichita low so its landmark silhouettes clear the roofs.
                    int w = rand.Next(13, 33) + layer * 6;
                    int rise = (coast ? 86 : 47) + (night ? 34 : 0);
                    int top = 77 - layer * 17 + ripple / 2 + rand.Next(rise - layer * 11);
                    Color32 lit = Color.Lerp(paint, RGB(dusk ? 0xffc291 : night ? 0x918eff : 0xc6ebff),
                        .08f + rand.Next(9) * .01f);
                    int corner = rand.Next(w / 2, w * 4 / 5);
                    Block(x, 0, w, top, paint);
                    Block(x, 0, corner, top, lit);
                    int crown = rand.Next(7);
                    if (crown < 3)
                    {
                        Block(x + 3, top, w - 6, 4, paint);
                        Block(x + 3, top, corner - 3, 4, lit);
                        if (crown == 0)
                        {
                            Block(x + w / 4, top + 4, w / 2, 6, paint);
                            Block(x + w / 2, top + 10, 1, 9, paint);
                            if (night) Block(x + w / 2, top + 19, 1, 1, RGB(0xff647e));
                        }
                    }
                    int pitch = 4 + layer;
                    Color32 glint = Color.Lerp(lit, RGB(night ? (rand.Next(2) == 0 ? 0xffe990 : 0xce9bff)
                        : dusk ? 0xffd79b : 0xd1edff), night ? .7f : .24f + layer * .08f);
                    for (int y = top - pitch; y > 3; y -= pitch)
                    {
                        if (crown == 4) Block(x + 1, y, corner - 2, 1, glint);
                        else
                            for (int col = 2; col < w - pitch; col += pitch)
                                if (rand.Next(5) < 2) Block(x + col, y, pitch - 2, 2, glint);
                    }
                    x += w;
                }
            }
            KartHorizon.Paint(pixels, course, RGB(colors[0]), RGB(colors[2]), RGB(night ? 0xffd99a : family == 0 ? 0xe3f4d2 : family == 1 ? 0xffcf94 : dusk ? 0xffd2a4 : 0xe9f7ff));
            return Band("Horizon", pixels);
        }

        // The European courses share the same angular scale as the rest of
        // the skybox. Row 69 is eye level. Leave air above the roofline for
        // the nearby landmarks and use the taller silhouettes sparingly.
        static Texture2D RiverCities(System.Random rand, int course)
        {
            bool london = course == 15, neva = course == 16;
            var pixels = new Color32[Width * Height];
            Color32 haze = RGB(london ? 0xbcd8e8 : neva ? 0xf6b990 : 0xffd5a3);
            Color32 slate = RGB(london ? 0x435778 : neva ? 0x464766 : 0x3b405d);
            Color32 copper = RGB(london ? 0x548490 : 0x487774);
            Color32 stone = RGB(london ? 0x827789 : neva ? 0xbc8886 : 0xb67a63);
            Color32 gilding = RGB(neva ? 0xffc763 : 0xffdba3);
            Color32 Blend(Color32 c, float depth) => Color.Lerp(c, haze, depth);
            void Fill(int x, int y, int w, int h, Color32 color)
            {
                for (int j = y; j < Math.Min(Height, y + h); j++)
                    for (int i = x; i < x + w; i++) pixels[j * Width + (i & (Width - 1))] = color;
            }
            void Spire(int x, int y, int r, int h, Color32 color)
            {
                for (int j = 0; j < h; j++)
                {
                    int half = r * (h - j) / h;
                    Fill(x - half, y + j, 2 * half + 1, 1, color);
                }
                Fill(x - 1, y + h, 3, 3, gilding);
            }
            void Dome(int x, int y, int r, Color32 color, bool bulb)
            {
                Fill(x - r * 3 / 4, 0, r * 3 / 2, y, Blend(slate, .38f));
                for (int u = -r / 2; u <= r / 2; u += 5)
                    Fill(x + u, y - 13, 2, 12, Blend(gilding, .4f));
                int height = bulb ? r * 2 : r;
                for (int j = 0; j < height; j++)
                {
                    float t = (float)j / height;
                    int half = (int)(r * (bulb ? Mathf.Sin((.24f + .76f * t) * Mathf.PI) : Mathf.Sqrt(1 - t * t)));
                    Fill(x - half, y + j, 2 * half + 1, 1, color);
                    Fill(x - half * 3 / 4, y + j, half / 3, 1, Blend(color, .32f));
                }
                Fill(x - 2, y + height, 5, 6, color);
                Fill(x, y + height + 6, 1, 11, gilding);
                Fill(x - 3, y + height + 12, 7, 1, gilding);
            }
            // London looks east along +X. Group the glass towers there and
            // in the City to the northeast, leaving the west low and brick.
            if (london)
            {
                foreach (int district in new[] { 1460, 2075 })
                    for (int j = -4; j <= 4; j++)
                    {
                        int x = district + j * 37 + rand.Next(11);
                        int roof = rand.Next(154, 191) - Math.Abs(j) * 12;
                        int width = rand.Next(31, 52);
                        Color32 glass = Blend(slate, rand.Next(39, 64) * .01f);
                        for (int u = 0; u < width; u++)
                        {
                            int top = roof - (j % 3 == 0 ? u : Math.Abs(u - width / 2) / 3);
                            Fill(x + u, 0, 1, top, u < width * 2 / 3 ? Blend(glass, .23f) : glass);
                            if (u % 7 == 0) Fill(x + u, 0, 1, top, Blend(glass, .55f));
                        }
                        for (int v = 90; v < roof - width; v += 6)
                            Fill(x, v, width, 1, glass);
                    }
                for (int i = 0; i < 4; i++)
                {
                    int x = 3610 + i * 32;
                    Fill(x, 70, 8, 75, Blend(stone, .46f));
                    Fill(x - 1, 142, 10, 4, Blend(slate, .5f));
                }
            }
            // Letná and the castle district rise above the west bank.
            int Hill(int x) => london || neva ? 0 : Mathf.RoundToInt(
                18 * Mathf.Sin(x * 2 * Mathf.PI / Width) + 7 * Mathf.Sin(x * 18 * Mathf.PI / Width));
            for (int layer = 0; layer < 3; layer++)
            {
                float mist = .61f - .2f * layer;
                Color32 shade = Blend(slate, mist);
                Color32 metal = Blend(copper, mist);
                for (int x = 0; x < Width;)
                {
                    int w = neva ? rand.Next(61, 125) : rand.Next(19, 46);
                    int y = 83 - layer * 16 + Hill(x) + rand.Next(neva ? 10 : 19);
                    int pitch = neva ? 6 : london ? rand.Next(6, 13) : rand.Next(12, 24);
                    Color32 face = Blend(rand.Next(4) == 0 ? slate : stone, mist + rand.Next(13) * .01f);
                    Color32 tile = london ? shade : neva ? metal : Blend(RGB(0xa04543), mist);
                    Fill(x, 0, w, y, face);
                    Fill(x, 0, w / 5, y, shade);
                    Fill(x, y - 2, w, 2, Blend(face, .25f));
                    for (int u = 3; u < w - 3; u += 6)
                        for (int v = y - 8; v > 8; v -= 8)
                            Fill(x + u, v, 2, 4, rand.Next(7) == 0 ? Blend(gilding, .65f) : shade);
                    for (int j = 0; j < pitch; j++)
                    {
                        int inset = j * (neva ? 13 : w / 2 - 2) / pitch;
                        Fill(x + inset, y + j, w - 2 * inset, 1, tile);
                    }
                    if (london)
                    {
                        Fill(x + 3, y, 6, pitch + 4, shade);
                        for (int j = 0; j < 3; j++) Fill(x + 2 + 3 * j, y + pitch + 4, 2, 4, shade);
                    }
                    if (neva) Fill(x + 2, y - 21, w - 4, 1, Blend(face, .25f));
                    x += w;
                }
                if (layer == 2) break;
                for (int x = 125 + layer * 210; x < Width; x += rand.Next(337, 575))
                {
                    int y = 109 + rand.Next(16) - layer * 16 + Hill(x);
                    if (neva && rand.Next(3) != 0)
                    {
                        // Groups of smaller onion domes flanking the main drum.
                        Dome(x - 32, y - 13, 11, metal, true);
                        Dome(x + 32, y - 13, 11, metal, true);
                        Dome(x, y, 23, rand.Next(2) == 0 ? Blend(gilding, mist) : metal, rand.Next(2) == 0);
                    }
                    else if (!neva && rand.Next(4) == 0) Dome(x, y, 24, metal, false);
                    else
                    {
                        int twins = !neva && !london && rand.Next(2) == 0 ? 2 : 1;
                        for (int i = 0; i < twins; i++)
                        {
                            int center = x + i * 36;
                            Fill(center - 10, 0, 21, y, shade);
                            Fill(center - 13, y - 3, 27, 4, shade);
                            for (int col = -6; col <= 6; col += 6)
                                Fill(center + col - 1, y - 16, 3, 10, Blend(gilding, mist));
                            Spire(center, y, neva ? 6 : 12, neva ? 70 : 39, neva ? Blend(gilding, .21f) : shade);
                            if (!neva && !london)
                            {
                                Spire(center - 10, y, 4, 16, shade);
                                Spire(center + 10, y, 4, 16, shade);
                            }
                        }
                    }
                }
            }
            return Band("River skyline", pixels);
        }

        // Build a seamless band of overlapping cumulus lobes once per course.
        // The shader uses the coverage, light and rim channels twice, at
        // different heights and speeds, with no ray marching per viewport.
        static Texture2D CloudBank(System.Random rand)
        {
            const int rows = 384;
            var pixels = new Color32[Width * rows];
            void Puff(int cx, int cy, int rx, int ry, float light)
            {
                float dx = 1f / rx, dy = 1f / ry;
                for (int y = -ry; y <= ry; ++y)
                {
                    if (cy + y < 1 || cy + y >= rows - 1) continue;
                    float v = y * dy;
                    int width = (int)(rx * Mathf.Sqrt(Mathf.Max(0, 1 - v * v)));
                    for (int x = -width; x <= width; ++x)
                    {
                        float u = x * dx, depth = 1 - u * u - v * v;
                        float cover = Mathf.Clamp01(depth * 4);
                        float value = Mathf.Clamp01(light + .35f * v - .11f * u + .21f * depth);
                        float rim = Mathf.Clamp01((v - depth * 1.45f) * 1.46f);
                        int index = (cy + y) * Width + ((cx + x) & (Width - 1));
                        var p = pixels[index];
                        pixels[index] = new Color32(
                            Math.Max(p.r, (byte)(255 * cover)),
                            Math.Max(p.g, (byte)(255 * value * cover)),
                            Math.Max(p.b, (byte)(255 * rim * cover)), 255);
                    }
                }
            }
            for (int i = 0; i < 29; ++i)
            {
                int x = rand.Next(Width), y = rand.Next(29, 254);
                int r = rand.Next(42, 106);
                for (int j = -3; j <= 3; ++j)
                {
                    int scale = r * (5 - Math.Abs(j)) / 5;
                    int radius = rand.Next(scale / 2, scale + 1);
                    int cx = x + j * r / 2;
                    Puff(cx, y + scale / 2, radius, radius * 2 / 3, .57f);
                    // Overlapping low wisps soften the base without creating
                    // a single oval under the entire cloud bank.
                    Puff(cx - 11, y + scale / 9, r / 2, r / 6, .48f);
                    Puff(cx + 10, y - scale / 11, r / 3, radius / 6, .49f);
                }
            }
            return Band("Cumulus", pixels, true);
        }

        static Mesh Flakes(System.Random rand, int[] colors, int count)
        {
            var vertices = new Vector3[count * 4];
            var uv = new Vector2[count * 4];
            var paint = new Color32[count * 4];
            var indices = new int[count * 6];
            float Seed() => (float)rand.NextDouble();
            for (int i = 0; i < count; ++i)
            {
                var seed = new Vector3(Seed(), Seed(), Seed());
                int v = 4 * i, t = 6 * i;
                for (int j = 0; j < 4; ++j)
                {
                    vertices[v + j] = seed;
                    uv[v + j] = new Vector2((j & 1) * 2 - 1, (j & 2) - 1);
                    paint[v + j] = RGB(colors[i % colors.Length]);
                }
                indices[t] = v; indices[t + 1] = v + 1; indices[t + 2] = v + 2;
                indices[t + 3] = v + 2; indices[t + 4] = v + 1; indices[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "Weather seeds", vertices = vertices, uv = uv, colors32 = paint, triangles = indices };
            // Vertex positions are evaluated around each camera in the shader.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000);
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (RenderSettings.skybox == skybox)
            {
                RenderSettings.skybox = oldSky;
                RenderSettings.sun = oldSun;
                RenderSettings.ambientMode = oldAmbient;
                RenderSettings.ambientSkyColor = oldTop;
                RenderSettings.ambientEquatorColor = oldMid;
                RenderSettings.ambientGroundColor = oldBase;
                RenderSettings.fog = fogEnabled;
                RenderSettings.fogMode = oldMode;
                RenderSettings.fogColor = oldFog;
                RenderSettings.fogStartDistance = oldNear;
                RenderSettings.fogEndDistance = oldFar;
            }
            Object.Destroy(key);
            Object.Destroy(flakes);
            Object.Destroy(motes);
            Object.Destroy(weather);
            Object.Destroy(clouds);
            Object.Destroy(horizon);
            Object.Destroy(skybox);
        }
    }
}
