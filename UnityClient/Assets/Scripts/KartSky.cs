using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // One skybox and one GPU-animated particle mesh serve every viewport.
    public sealed class KartSky : IDisposable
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
        bool disposed;

        static Color32 RGB(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        public KartSky(Transform root, int course, int sky, int zenith, int sun, bool night)
        {
            var shader = Resources.Load<Shader>("KartSky");
            if (!shader) throw new InvalidOperationException("Missing Resources/KartSky.shader");
            var rand = new System.Random(45 + course * 19);
            bool mesa = course == 1 || course == 5 || course == 12;
            bool prairie = course == 0 || course == 4 || course == 8;
            int family = prairie ? 0 : mesa ? 1 : night ? 3 : 2;
            float azimuth = (((910 + course * 657) % 3760 + 110) / 4096f - .5f) * 2 * Mathf.PI;
            Vector3 direction = new Vector3(Mathf.Cos(azimuth), mesa ? .29f : .49f, -Mathf.Sin(azimuth)).normalized;
            horizon = Panorama(rand, family, course);
            clouds = CloudBank(rand);
            skybox = new Material(shader) { name = "Race skyline" };
            skybox.SetTexture("_Horizon", horizon);
            skybox.SetTexture("_Clouds", clouds);
            skybox.SetColor("_Haze", RGB(sky));
            skybox.SetColor("_Zenith", RGB(zenith));
            skybox.SetColor("_GlowTint", RGB(sun));
            skybox.SetVector("_SunDir", direction);
            skybox.SetFloat("_Night", night ? 1 : 0);
            // Sink the city below eye level. The river's downhill approach
            // exposes more of the distant bank than the coastal circuits.
            skybox.SetFloat("_CityDrop", family < 2 ? 0 : course == 6 ? .147f : .105f);
            skybox.SetFloat("_SunSize", mesa ? .078f : .049f);
            RenderSettings.skybox = skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = RGB(sky);
            RenderSettings.fogStartDistance = course == 7 ? 30 : night ? 60 : 68;
            RenderSettings.fogEndDistance = course == 7 ? 138 : night ? 208 : 234;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = RGB(course == 7 ? 0xcbd9ff : night ? 0xd1d9ff : 0xfffaff);
            RenderSettings.ambientEquatorColor = Color.Lerp(RGB(sky), RGB(0xfffaff), .42f);
            RenderSettings.ambientGroundColor = RGB(course == 10 ? 0xec95ff : 0xb5aeb3);

            key = new GameObject("Course sunlight");
            key.transform.SetParent(root, false);
            // A lower key stretches the shadows of trees and towers across
            // the course on the sunset runs. Keep the grid lit at night.
            bool sunset = mesa || course == 6 || course == 11;
            key.transform.rotation = Quaternion.LookRotation(-direction - Vector3.up * (sunset ? .2f : .4f));
            var light = key.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = RGB(sun);
            light.intensity = night ? .83f : 1.45f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = night ? .57f : .84f;
            light.shadowBias = .045f;
            light.shadowNormalBias = .19f;
            light.shadowResolution = LightShadowResolution.High;
            RenderSettings.sun = light;

            bool confetti = course == 10, spirits = course == 7;
            bool leaves = course == 4 || course == 5 || course == 6 || course == 9 || course == 11 ||
                course == 13 || course == 14;
            int count = confetti ? 550 : spirits ? 190 : leaves ? 104 : 60;
            var swatches = confetti ? new[] { 0xff2694, 0x26fcff, 0xffdf47, 0xf2eaff }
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
            var pixels = new Color32[Width * Height];
            bool coast = (course >= 9 && course <= 11) || course == 14;
            bool dusk = course == 6 || course == 11, night = family == 3;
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
            return Band("Horizon", pixels);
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
