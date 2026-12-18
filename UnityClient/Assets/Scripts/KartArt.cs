using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // Counterpart to tools/unity-art.mjs. Archives contain the source geometry
    // once, then affine transforms grouped by material, pose joint and world tile.
    public static class KartArt
    {
        public static GameObject Course(int id) => Load("course" + id);
        public static GameObject Vehicle(int id) => Vehicle(id, id);

        // Each chassis stores its own seat socket. An unoccupied kart has
        // driver = -1, so roadside actors can take the wheel without a double.
        public static GameObject Vehicle(int driver, int vehicle)
        {
            var kart = Load("vehicle" + vehicle);
            if (driver < 0) return kart;
            var rig = kart.GetComponent<KartArtInstance>();
            var seat = kart.transform.Find("seat");
            if (!seat)
                throw new InvalidDataException("Missing seat. Re-export vehicles with tools/unity-art.mjs.");
            var profile = SimDriver.For(driver);
            // Raise the neck together with the torso but keep hips on the seat.
            float scale = vehicle == 0 ? .84f : 1;
            seat.localPosition += Vector3.up * ((profile.Height - 1) * .88f * scale);
            var actor = Load("driver" + driver);
            rig.Attach(actor, seat, false, vehicle == 0);
            actor.transform.localScale = scale * new Vector3(profile.Width, profile.Height, profile.Depth);
            return kart;
        }

        public static GameObject Runner(int driver)
        {
            var actor = Load("driver" + driver);
            var root = new GameObject("Runner");
            var rig = root.AddComponent<KartArtInstance>();
            var shape = new GameObject("Build").transform;
            shape.SetParent(root.transform, false);
            var profile = SimDriver.For(driver);
            shape.localScale = new Vector3(profile.Width,profile.Height,profile.Depth);
            rig.Attach(actor, shape, true, false);
            rig.Pose(0, 0, 0, 0);
            return root;
        }

        // 0..12 and 16..22 are reel items. 13 is the crate, 14 the puddle, 15 a coin.
        public static GameObject Item(int id) => Load("item" + id);
        public static GameObject Crate() => Item(13);

        // Positive steering turns right. For a runner, pass the accumulated
        // stride phase in degrees as wheelAngle and normalized speed as pace.
        public static void Pose(GameObject kart, float steering, float wheelAngle, float cheer, float pace = 1f)
        {
            if (kart && kart.TryGetComponent<KartArtInstance>(out var rig))
                rig.Pose(Mathf.Clamp(steering, -1f, 1f), wheelAngle, Mathf.Clamp01(cheer), Mathf.Clamp01(pace));
        }

        static readonly Dictionary<string, Model> Models = new Dictionary<string, Model>();
        static string Folder => Path.Combine(Application.streamingAssetsPath, "KartArt");

        static GameObject Load(string key)
        {
            if (!Models.TryGetValue(key, out var model))
            {
                model = new Model(key);
                Models.Add(key, model);
            }
            return model.Create();
        }

        static Vector3 Vec(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        static Color32 Tint(BinaryReader r)
        {
            int c = r.ReadInt32();
            return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        }

        static Matrix4x4 TransformMatrix(BinaryReader r)
        {
            Matrix4x4 m = Matrix4x4.identity;
            m.m00 = r.ReadSingle(); m.m01 = r.ReadSingle(); m.m02 = r.ReadSingle(); m.m03 = r.ReadSingle();
            m.m10 = r.ReadSingle(); m.m11 = r.ReadSingle(); m.m12 = r.ReadSingle(); m.m13 = r.ReadSingle();
            m.m20 = r.ReadSingle(); m.m21 = r.ReadSingle(); m.m22 = r.ReadSingle(); m.m23 = r.ReadSingle();
            return m;
        }

        // Expand shared shapes into GPU-only meshes a tile at a time. Reusing
        // the scratch buffers bounds memory even for a city full of windows.
        struct Vertex
        {
            public Vector3 position, normal;
            public Color32 color;
            public Vector2 uv;
        }

        sealed class Shape
        {
            public readonly Vertex[] vertices;
            public readonly int[] triangles;
            public Shape(BinaryReader r)
            {
                vertices = new Vertex[r.ReadInt32()];
                triangles = new int[r.ReadInt32()];
                for (int i = 0; i < vertices.Length; ++i)
                {
                    vertices[i].position = Vec(r);
                    vertices[i].normal = Vec(r);
                    vertices[i].uv = new Vector2(r.ReadSingle(), r.ReadSingle());
                    vertices[i].color = Tint(r);
                }
                for (int i = 0; i < triangles.Length; ++i)
                    triangles[i] = r.ReadInt32();
            }
        }

        sealed class Builder
        {
            readonly Shape[] shapes;
            Vertex[] vertices = Array.Empty<Vertex>();
            int[] triangles = Array.Empty<int>();
            static readonly VertexAttributeDescriptor[] Layout = {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
            };

            public Builder(BinaryReader r)
            {
                shapes = new Shape[r.ReadInt32()];
                for (int i = 0; i < shapes.Length; ++i) shapes[i] = new Shape(r);
            }

            public Mesh Build(BinaryReader r, string name)
            {
                int nv = r.ReadInt32(), ni = r.ReadInt32(), count = r.ReadInt32();
                if (nv > vertices.Length) vertices = new Vertex[Mathf.NextPowerOfTwo(nv)];
                if (ni > triangles.Length) triangles = new int[Mathf.NextPowerOfTwo(ni)];
                int v = 0, t = 0;
                for (int k = 0; k < count; ++k)
                {
                    var shape = shapes[r.ReadInt32()];
                    var tint = Tint(r);
                    var matrix = TransformMatrix(r);
                    var normal = matrix.inverse.transpose;
                    // World uses (x,y,-z). Karts reflect X instead so local +Z is
                    // forward. Compensate winding once, including mirrored parts.
                    bool flip = matrix.determinant < 0;
                    var indices = shape.triangles;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        triangles[t++] = v + indices[i];
                        triangles[t++] = v + indices[i + (flip ? 2 : 1)];
                        triangles[t++] = v + indices[i + (flip ? 1 : 2)];
                    }
                    foreach (var source in shape.vertices)
                    {
                        var c = source.color;
                        vertices[v].position = matrix.MultiplyPoint3x4(source.position);
                        vertices[v].normal = normal.MultiplyVector(source.normal).normalized;
                        vertices[v].uv = source.uv;
                        vertices[v].color = new Color32(
                            (byte)((c.r * tint.r + 127) / 255),
                            (byte)((c.g * tint.g + 127) / 255),
                            (byte)((c.b * tint.b + 127) / 255), 255);
                        ++v;
                    }
                }
                if (v != nv || t != ni) throw new InvalidDataException("Invalid KartArt mesh " + name);
                var mesh = new Mesh { name = name };
                mesh.SetVertexBufferParams(nv, Layout);
                mesh.SetVertexBufferData(vertices, 0, 0, nv);
                mesh.indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetIndices(triangles, 0, ni, MeshTopology.Triangles, 0, false);
                // World tiles store absolute coordinates in the interleaved buffer.
                // Cull using each tile's true extent, independent of the root transform.
                Vector3 low=vertices[0].position,high=low;
                for(int i=1;i<nv;i++)
                {
                    var p=vertices[i].position;
                    low=Vector3.Min(low,p);high=Vector3.Max(high,p);
                }
                mesh.bounds=new Bounds((low+high)*.5f,high-low+Vector3.one*.05f);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        sealed class Part
        {
            public int joint;
            public Material material;
            public Mesh mesh;
        }

        sealed class Model
        {
            readonly string key;
            readonly string[] joints;
            readonly Vector3[] origins;
            readonly Part[] parts;
            readonly List<Object> resources = new List<Object>();
            Texture2D grain;
            int references;

            public Model(string key)
            {
                this.key = key;
                var shader = Resources.Load<Shader>("KartArt");
                if (!shader) throw new InvalidOperationException("Missing Resources/KartArt.shader");
                try
                {
                    // Archives are strictly sequential. Feeding the reader
                    // in chunks avoids keeping the entire decompressed city
                    // alongside its expanded meshes during course changes.
                    using (var file = File.OpenRead(Path.Combine(Folder, key + ".kart")))
                    using (var zip = new GZipStream(file, CompressionMode.Decompress))
                    using (var stream = new BufferedStream(zip, 65536))
                    {
                        using (var r = new BinaryReader(stream))
                        {
                            if (r.ReadUInt32() != 0x314b5353)
                                throw new InvalidDataException("Unsupported KartArt format in " + key);
                            joints = new string[r.ReadInt32()];
                            origins = new Vector3[joints.Length];
                            for (int i = 0; i < joints.Length; ++i)
                            {
                                joints[i] = Text(r);
                                origins[i] = Vec(r);
                            }
                            var materials = new Material[r.ReadInt32()];
                            for (int i = 0; i < materials.Length; ++i) materials[i] = Paint(shader, r);
                            var builder = new Builder(r);
                            parts = new Part[r.ReadInt32()];
                            for (int i = 0; i < parts.Length; ++i)
                            {
                                var material = materials[r.ReadInt32()];
                                int joint = r.ReadInt32();
                                var mesh = builder.Build(r, key + " " + i);
                                resources.Add(mesh);
                                parts[i] = new Part { material = material, joint = joint, mesh = mesh };
                            }
                            if (stream.ReadByte() != -1)
                                throw new InvalidDataException("Trailing data in " + key);
                        }
                    }
                }
                catch
                {
                    Free();
                    throw;
                }
            }

            // One small, repeatable noise table per course. Bilinear filtering
            // joins neighbouring values and mipmaps suppress distant shimmer.
            Texture2D TerrainGrain()
            {
                if (grain) return grain;
                const int size = 128;
                var data = new byte[size * size * 4];
                new System.Random(719).NextBytes(data);
                grain = new Texture2D(size, size, TextureFormat.RGBA32, true, true) {
                    name = "Terrain variation", wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Trilinear
                };
                resources.Add(grain);
                grain.SetPixelData(data, 0);
                grain.Apply(true, true);
                return grain;
            }

            Material Paint(Shader shader, BinaryReader r)
            {
                string texture = Text(r);
                int flags = r.ReadInt32();
                var mat = new Material(shader) { name = key + " paint", enableInstancing = true };
                resources.Add(mat);
                bool course = key.StartsWith("course", StringComparison.Ordinal);
                if (course) mat.SetFloat("_Scenic", 1);
                if(key=="item13" || key=="item15") mat.EnableKeyword("KART_PICKUP");
                else if(key!="item14" && key.StartsWith("item",StringComparison.Ordinal)) mat.EnableKeyword("KART_PRIZE");
                mat.mainTextureScale = new Vector2(r.ReadSingle(), r.ReadSingle());
                mat.SetFloat("_Gloss", r.ReadSingle());
                if(key.StartsWith("vehicle", StringComparison.Ordinal))
                {
                    mat.EnableKeyword("KART_FINISH");
                    mat.SetFloat("_Satin",key=="vehicle2" ? .68f : 0);
                    if((flags & 192)!=0)mat.SetFloat("_Beacon",(flags & 64)!=0 ? 1 : -1);
                }
                mat.SetFloat("_Metal", r.ReadSingle());
                Vector3 glow = Vec(r);
                mat.SetVector("_Glow", new Vector4(glow.x, glow.y, glow.z, 0));
                mat.SetFloat("_Unlit", flags & 1);
                mat.SetInt("_Cull", (int)((flags & 2) != 0 ? CullMode.Off : CullMode.Back));
                mat.SetFloat("_Water", (flags & 32) != 0 ? 1 : 0);
                // Repeating surface textures only. Leave artwork, lettering
                // and racers unaffected by terrain and river shading.
                if (course && (flags & 12) != 0)
                {
                    bool neon = (flags & 3) == 2 && mat.mainTextureScale.x == 1 &&
                        (key == "course10" || key == "course3" || key == "course7" || key == "course18" || key == "course19");
                    mat.EnableKeyword(neon ? "KART_NEON" : "KART_WORLD");
                    mat.SetTexture("_Grain", TerrainGrain());
                    if (neon) mat.SetVector("_Neon", key == "course10" ? new Vector4(1,.025f,.43f,.14f) :
                        (key == "course18" || key == "course19") ? new Vector4(.04f,.9f,1,.14f) :
                        key == "course3" ? new Vector4(1,.22f,.09f,.057f) : new Vector4(.51f,.1f,1,.049f));
                    // Native shoulders are double-sided grass strips. The
                    // exported turf map repeats 250 times on the ground.
                    if (mat.mainTextureScale.x == 250 && (flags & 2) != 0)
                        mat.SetVector("_Shoulder", key == "course0" ? new Vector4(.36f,1.11f,.43f,1) :
                            key == "course5" ? new Vector4(1.22f,.74f,.36f,1) : new Vector4(.86f,1.11f,.32f,1));
                }
                if (texture.Length > 0)
                {
                    bool linear = (flags & 16) != 0;
                    var image = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear) { name = texture };
                    resources.Add(image);
                    if (!image.LoadImage(File.ReadAllBytes(Path.Combine(Folder, texture)), true))
                        throw new InvalidDataException("Failed to decode " + texture);
                    image.filterMode = FilterMode.Trilinear;
                    image.anisoLevel = 8;
                    image.wrapModeU = (flags & 4) != 0 ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    image.wrapModeV = (flags & 8) != 0 ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    mat.mainTexture = image;
                    mat.SetFloat("_LinearMap", linear ? 1 : 0);
                }
                return mat;
            }

            public GameObject Create()
            {
                var root = new GameObject(key);
                var rig = root.AddComponent<KartArtInstance>();
                ++references;
                rig.release = Release;
                var nodes = new Transform[joints.Length];
                nodes[0] = root.transform;
                for (int i = 1; i < nodes.Length; ++i)
                {
                    var node = nodes[i] = new GameObject(joints[i]).transform;
                    node.SetParent(root.transform, false);
                    node.localPosition = origins[i];
                    rig.Bind(node);
                }
                foreach (var part in parts)
                {
                    var go = parts.Length == 1 ? root : new GameObject(part.mesh.name);
                    if (go != root) go.transform.SetParent(nodes[part.joint], false);
                    go.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = part.material;
                    if (part.material.IsKeywordEnabled("KART_FINISH") &&
                        part.material.GetVector("_Glow").x > .28f)
                        rig.Lights(renderer);
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    renderer.receiveShadows = true;
                    if (part.material.GetFloat("_Unlit") > 0)
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                return root;
            }

            void Release()
            {
                if (--references == 0)
                {
                    Models.Remove(key);
                    Free();
                }
            }

            void Free()
            {
                foreach (var resource in resources) Object.Destroy(resource);
                resources.Clear();
            }
        }
    }
}
