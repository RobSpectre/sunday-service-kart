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
            bool mesa = course == 1 || course == 5;
            bool prairie = course == 0 || course == 4 || course == 8;
            int family = prairie ? 0 : mesa ? 1 : night ? 3 : 2;
            float azimuth = (((910 + course * 657) % 3760 + 110) / 4096f - .5f) * 2 * Mathf.PI;
            Vector3 direction = new Vector3(Mathf.Cos(azimuth), mesa ? .29f : .49f, -Mathf.Sin(azimuth)).normalized;
            horizon = Panorama(rand, family);
            clouds = CloudBank(rand);
            skybox = new Material(shader) { name = "Race skyline" };
            skybox.SetTexture("_Horizon", horizon);
            skybox.SetTexture("_Clouds", clouds);
            skybox.SetColor("_Haze", RGB(sky));
            skybox.SetColor("_Zenith", RGB(zenith));
            skybox.SetColor("_GlowTint", RGB(sun));
            skybox.SetVector("_SunDir", direction);
            skybox.SetFloat("_Night", night ? 1 : 0);
            skybox.SetFloat("_SunSize", mesa ? .078f : .049f);
            RenderSettings.skybox = skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = RGB(sky);
            RenderSettings.fogStartDistance = course == 7 ? 30 : 75;
            RenderSettings.fogEndDistance = course == 7 ? 138 : 202;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = RGB(course == 7 ? 0xcbd9ff : night ? 0xd1d9ff : 0xfffaff);
            RenderSettings.ambientEquatorColor = Color.Lerp(RGB(sky), RGB(0xfffaff), .42f);
            RenderSettings.ambientGroundColor = RGB(course == 10 ? 0xec95ff : 0xb5aeb3);

            key = new GameObject("Course sunlight");
            key.transform.SetParent(root, false);
            key.transform.rotation = Quaternion.LookRotation(-direction - Vector3.up * .85f);
            var light = key.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = RGB(sun);
            light.intensity = night ? .83f : 1.45f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = night ? .47f : .67f;
            light.shadowBias = .045f;
            light.shadowNormalBias = .19f;
            light.shadowResolution = LightShadowResolution.High;
            RenderSettings.sun = light;

            bool confetti = course == 10, spirits = course == 7;
            bool leaves = course == 4 || course == 5 || course == 6 || course == 9 || course == 11;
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
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, true, linear)
            {
                name = name, wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // Seed the same three skyline layers and four regional palettes as the
        // browser. The skyline is stationary, separate from the drifting clouds.
        static Texture2D Panorama(System.Random rand, int family)
        {
            var pixels = new Color32[Width * Height];
            int[] colors = family == 0 ? new[] { 0x98cfc6, 0x68b799, 0x488c64 }
                : family == 1 ? new[] { 0xd68669, 0xc45c45, 0x8d4038 }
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
                    int w = rand.Next(23, 72);
                    int top = 40 - layer * 15 + ripple + rand.Next(family == 3 ? 158 : 87);
                    Block(x, 0, w, top, paint);
                    if (rand.Next(5) < 2)
                    {
                        Block(x + 6, top, w - 12, 11, paint);
                        Block(x + 12, top + 11, 2, 21, paint);
                        Block(x + 11, top + 31, 4, 3, RGB(0xff647e));
                    }
                    for (int col = 5; col < w - 5; col += 8)
                        for (int y = 4; y < top - 9; y += 11)
                            if (rand.Next(5) < 2) Block(x + col, y, 4, 6,
                                RGB(family == 2 ? 0xbfe1f2 : rand.Next(2) == 0 ? 0xffe990 : 0xce9bff));
                    x += w;
                }
            }
            return Band("Horizon", pixels);
        }

        // The two channels encode coverage and height so the same cloud bank
        // picks up a warm rim at sunset and a cool underside after dark.
        static Texture2D CloudBank(System.Random rand)
        {
            var pixels = new Color32[Width * Height];
            for (int i = 0; i < 34; ++i)
            {
                int x = rand.Next(Width), y = rand.Next(31, 201);
                for (int k = -3; k <= 3; ++k)
                {
                    int radius = rand.Next(26, 57);
                    int lift = 6 + (3 - Math.Abs(k)) * rand.Next(4, 10);
                    for (int j = -radius; j <= radius; ++j)
                    {
                        float t = (float)j / radius;
                        float round = Mathf.Sqrt(1 - t * t);
                        int top = (int)(lift * round), bottom = (int)(-7 * round);
                        int u = (x + k * 25 + j) & (Width - 1);
                        for (int h = bottom; h < top; ++h)
                        {
                            int offset = (y + h) * Width + u;
                            byte value = (byte)Mathf.Clamp(74 + h * 7, 0, 255);
                            pixels[offset] = new Color32(255, Math.Max(pixels[offset].g, value), 0, 255);
                        }
                    }
                }
            }
            return Band("Cirrus", pixels, true);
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
