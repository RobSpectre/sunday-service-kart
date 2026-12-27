using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // Counterpart to tools/unity-art.mjs. Archives contain the source geometry
    // once, then affine transforms grouped by material, pose joint and world tile.
    public static partial class KartArt
    {
        public static GameObject Course(int id) => Load("course" + id, RaceGraphics.Fast);
        public static GameObject Vehicle(int id) => Vehicle(id, id);

        // Each chassis stores its own seat socket. An unoccupied kart has
        // driver = -1, so roadside actors can take the wheel without a double.
        public static GameObject Vehicle(int driver, int vehicle, bool showroom = false) =>
            BuildVehicle(driver, vehicle, !showroom && RaceGraphics.Fast);

        // Some drivers race their starter kart in their own colours. The
        // paint stays with the kart when somebody else borrows it.
        public static bool OwnLivery(int driver, int vehicle) =>
            driver == SimDriver.Ada && vehicle == 4 || driver == SimDriver.Zelda && vehicle == 0;

        internal static GameObject BuildVehicle(int driver, int vehicle, bool light, int owner = -1)
        {
            if (owner < 0) owner = driver;
            var kart = Load("vehicle" + vehicle + (OwnLivery(owner, vehicle) ? "-" + owner : ""), light);
            if (driver < 0) return kart;
            var rig = kart.GetComponent<KartArtInstance>();
            var seat = kart.transform.Find("seat");
            if (!seat)
                throw new InvalidDataException("Missing seat. Re-export vehicles with tools/unity-art.mjs.");
            var profile = SimDriver.For(driver);
            // Raise the neck together with the torso but keep hips on the seat.
            float scale = vehicle == 0 ? .84f : 1;
            seat.localPosition += Vector3.up * ((profile.Height - 1) * .88f * scale);
            var actor = Load("driver" + driver, light);
            rig.Attach(actor, seat, false, vehicle == 0);
            actor.transform.localScale = scale * new Vector3(profile.Width, profile.Height, profile.Depth);
            return kart;
        }

        public static GameObject Runner(int driver) => BuildRunner(driver, RaceGraphics.Fast);

        internal static GameObject BuildRunner(int driver, bool light)
        {
            var actor = Load("driver" + driver, light);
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
        // Keep meshes available between uses without creating hidden renderers.
        internal static Action HoldItem(int id) => Asset("item" + id).Retain();

        // Positive steering turns right. For a runner, pass the accumulated
        // stride phase in degrees as wheelAngle and normalized speed as pace.
        public static void Pose(GameObject kart, float steering, float wheelAngle, float cheer, float pace = 1f)
        {
            if (kart && kart.TryGetComponent<KartArtInstance>(out var rig))
                rig.Pose(Mathf.Clamp(steering, -1f, 1f), wheelAngle, Mathf.Clamp01(cheer), Mathf.Clamp01(pace));
        }

        static readonly Dictionary<(string, bool), Model> Models = new Dictionary<(string, bool), Model>();
        static string Folder => Path.Combine(Application.streamingAssetsPath, "KartArt");

        static GameObject Load(string key, bool light = false)
        {
            Keep(key, light);
            return Asset(key, light).Create();
        }

        // Reading a racer takes far longer than drawing one, and people race
        // again and again. Everybody who has been on the grid stays loaded,
        // and so does the last course until another one replaces it.
        static readonly HashSet<(string, bool)> kept = new HashSet<(string, bool)>();
        static (string, bool) lastCourse;
        static Action releaseCourse;

        static void Keep(string key, bool light)
        {
            if (Racer(key))
            {
                if (kept.Add((key, light))) Asset(key, light).Retain();
                return;
            }
            if (!key.StartsWith("course", StringComparison.Ordinal) || releaseCourse != null && lastCourse == (key, light)) return;
            // Never two cities in memory at once.
            releaseCourse?.Invoke();
            releaseCourse = null;
            var model = Asset(key, light);
            releaseCourse = model.Retain();
            lastCourse = (key, light);
        }

        static Model Asset(string key, bool light = false)
        {
            if (!Models.TryGetValue((key, light), out var model))
            {
                model = new Model(key, light);
                Models.Add((key, light), model);
            }
            return model;
        }

        static Vector3 Vec(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        static Color32 Tint(int c)
        {
            return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        }

        // The archive stores little-endian 32-bit words. Stream a block into
        // its final array instead of calling BinaryReader for each component.
        static void ReadBlock<T>(BinaryReader reader, Span<T> records, int stride) where T : struct
        {
            var bytes = MemoryMarshal.AsBytes(records);
            if (bytes.Length != records.Length * stride) throw new InvalidDataException("Unexpected KartArt record size");
            while (!bytes.IsEmpty)
            {
                // Mono rents a temporary array for span reads. Keep it at the
                // stream buffer size even for multi-megabyte terrain shapes.
                int n = reader.Read(bytes.Slice(0, Math.Min(bytes.Length, 65536)));
                if (n == 0) throw new EndOfStreamException("Incomplete KartArt record");
                bytes = bytes.Slice(n);
            }
            if (BitConverter.IsLittleEndian) return;
            var words = MemoryMarshal.Cast<T, int>(records);
            for (int i = 0; i < words.Length; i++) words[i] = BinaryPrimitives.ReverseEndianness(words[i]);
        }

        // Disk order differs from Unity's vertex attribute order below.
        [StructLayout(LayoutKind.Sequential)]
        struct SourceVertex
        {
            public Vector3 position, normal;
            public Vector2 uv;
            public int rgb;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Instance
        {
            public int shape, tint;
            public Vector4 x, y, z;

            public Matrix4x4 Matrix()
            {
                var m = Matrix4x4.identity;
                m.SetRow(0, x);
                m.SetRow(1, y);
                m.SetRow(2, z);
                return m;
            }
        }

        // Expand shared shapes into GPU-only meshes a tile at a time. Reusing
        // the scratch buffers bounds memory even for a city full of windows.
        struct Vertex
        {
            public Vector3 position, normal;
            public Color32 color;
            public Vector2 uv;
        }

        // Untextured scenery needs no UVs or fine specular normals. A packed
        // normal leaves the world positions at full precision in a 20 B stride.
        [StructLayout(LayoutKind.Sequential)]
        struct MatteVertex
        {
            public Vector3 position;
            public sbyte nx, ny, nz, pad;
            public Color32 color;
        }

        sealed partial class Shape
        {
            public readonly SourceVertex[] vertices;
            public readonly int[] triangles;
            Shape reduced;
            Shape xPanel, zPanel, slimDetail;
            public bool UniformFaces { get; private set; }
            // trackside.js points every blade's normal up to match the turf.
            public bool Planting { get; private set; }

            public Shape(BinaryReader r)
            {
                vertices = new SourceVertex[r.ReadInt32()];
                triangles = new int[r.ReadInt32()];
                ReadBlock(r, vertices.AsSpan(), 36);
                ReadBlock(r, triangles.AsSpan(), 4);
                Planting = vertices.Length > 40 && vertices.Length < 1500 &&
                    Array.TrueForAll(vertices, v => v.normal.y > .99f);
            }

            public Shape ForRace(Matrix4x4 matrix)
            {
                // Compute this only for shapes referenced by untextured
                // materials. In particular, never resample a terrain grid.
                if (reduced == null) reduced = RaceDetail() ?? this;
                if (reduced == this) return this;
                // Keep large landmark silhouettes at original resolution.
                for (int i = 0; i < 3; ++i)
                    if (matrix.GetColumn(i).sqrMagnitude > 36) return this;
                return reduced;
            }

            Shape(SourceVertex[] points, int[] indices)
            {
                vertices = points;
                triangles = indices;
            }

            public Shape ForScenery(Matrix4x4 matrix)
            {
                // The scenery-parts.js unit spheres cover tiny bulbs as well
                // as blimps. Keep the full outline of the large landmarks.
                int n = vertices.Length;
                if (n == 24) return Panel(matrix);
                bool ball = n == 17*12 && triangles.Length == 16*10*6;
                bool tube = n == 6*24+4 && triangles.Length == 24*12;
                const float slim = .55f * .55f;
                if ((tube || ball && matrix.GetColumn(1).sqrMagnitude < slim) &&
                    matrix.GetColumn(0).sqrMagnitude < slim && matrix.GetColumn(2).sqrMagnitude < slim)
                {
                    // A tall lamp post only needs the same number of sides
                    // as a short one of the same radius.
                    if (slimDetail == null) slimDetail = RaceDetail(true) ?? this;
                    return slimDetail;
                }
                return ForRace(matrix);
            }

            // Tall window panes are exported as thin boxes. Retain both
            // broad faces at their original depths (centering would flicker
            // against the wall). Leave the kerbs and breakables alone.
            Shape Panel(Matrix4x4 matrix)
            {
                if (xPanel == null)
                {
                    xPanel = zPanel = this;
                    if (triangles.Length != 36) return this;
                    // Only recognize the exporter's six independent quads,
                    // paired along X, Y and Z in that order.
                    for (int face = 0; face < 6; face++)
                    {
                        int a = face * 4, i = face * 6;
                        if (triangles[i] != a || triangles[i+1] != a+2 || triangles[i+2] != a+1 ||
                            triangles[i+3] != a+2 || triangles[i+4] != a+3 || triangles[i+5] != a+1) return this;
                        var axis = face < 2 ? Vector3.right : face < 4 ? Vector3.up : Vector3.forward;
                        if ((face & 1) != 0) axis = -axis;
                        for (int j = a; j < a+4; j++)
                        {
                            var v = vertices[j];
                            if (v.rgb != 0xffffff || (v.normal - axis).sqrMagnitude > 1e-9f ||
                                Mathf.Abs(v.position.x) != .5f || Mathf.Abs(v.position.y) != .5f ||
                                Mathf.Abs(v.position.z) != .5f) return this;
                        }
                    }
                    var indices = new int[12];
                    Array.Copy(triangles, indices, 12);
                    Shape Pair(int start)
                    {
                        var points = new SourceVertex[8];
                        Array.Copy(vertices, start, points, 0, 8);
                        return new Shape(points, indices);
                    }
                    xPanel = Pair(0);
                    zPanel = Pair(16);
                    UniformFaces = xPanel.UniformFaces = zPanel.UniformFaces = true;
                }
                if (xPanel == this || matrix.GetColumn(1).sqrMagnitude < 1) return this;
                float x = matrix.GetColumn(0).sqrMagnitude, z = matrix.GetColumn(2).sqrMagnitude;
                const float thin = .21f * .21f;
                return x < thin && z > 1 ? xPanel : z < thin && x > 1 ? zPanel : this;
            }

            // The exporter shares these untextured shapes across thousands of
            // props. Collapse alternate rings once, before expanding the tiles.
            // Match the full index layout so custom geometry passes through if
            // the exporter changes. Keep authored colors, normals and winding.
            Shape RaceDetail(bool small = false)
            {
                int size = vertices.Length;
                if (triangles.Length < 3) return null;
                // Six faces with n² quads and six unshared vertices per quad.
                if (size == triangles.Length && size == 36*3*3) return RoundedBox(3);
                if (size == triangles.Length && size == 36*7*7) return RoundedBox(7);
                // Sphere, lathe and torus indices give the stride in the
                // first triangle. Check both dimensions before reading cells.
                int columns = Math.Max(triangles[0], triangles[1]) - 1;
                int rows = columns > 0 ? size / (columns + 1) - 1 : 0;
                bool ball = columns >= 16 && rows >= 8 && size == (columns+1)*(rows+1) &&
                    triangles.Length == columns*(rows-1)*6;
                bool grid = columns >= 4 && rows >= 4 && Math.Max(columns,rows) >= 16 &&
                    size == (columns+1)*(rows+1) && triangles.Length == columns*rows*6;
                // grove.js exports the crown as 11 large and 15 small lobes.
                bool crown = size == 11*63+15*35 && triangles.Length == (11*80+15*36)*3;
                int sides = (size - 4) / 6;
                bool tube = sides >= 12 && sides % 2 == 0 && size == 6*sides+4 && triangles.Length == 12*sides;
                if (!ball && !crown && !tube && !grid) return null;
                var map = new int[vertices.Length];
                var points = new List<SourceVertex>();
                var indices = new List<int>();
                int read = 0, start = 0;
                bool Face(int a, int b, int c)
                {
                    if (triangles[read++] != a || triangles[read++] != b || triangles[read++] != c) return false;
                    a = map[a]; b = map[b]; c = map[c];
                    if (a != b && b != c && a != c)
                    {
                        indices.Add(a); indices.Add(b); indices.Add(c);
                    }
                    return true;
                }
                bool GridCell(int a, int b, int c, int d, int stride)
                {
                    // Windings used by the exported wheels and rails. Handle
                    // the three possible starting corners of the second face.
                    if (triangles[0] == stride) return Face(b,a,d) && Face(a,c,d);
                    if (!Face(a,b,c)) return false;
                    if (triangles[3] == 1) return Face(c,b,d);
                    if (triangles[3] == stride) return Face(b,d,c);
                    return Face(d,c,b);
                }
                bool Sphere(int columns, int rows, int width, int height)
                {
                    // All longitudes meet at the poles. No UV seam is needed
                    // on vertex-painted leaves and round details.
                    int first = points.Count, stride = columns + 1;
                    for (int y = 0; y <= height; ++y)
                    {
                        int row = start + Mathf.RoundToInt((float)y * rows / height) * stride;
                        int count = y == 0 || y == height ? 1 : width;
                        for (int x = 0; x < count; ++x) points.Add(vertices[row + x * columns / width]);
                    }
                    for (int y = 0; y <= rows; ++y)
                    for (int x = 0; x <= columns; ++x)
                    {
                        int r = Mathf.RoundToInt((float)y * height / rows);
                        int i = start + y * stride + x;
                        map[i] = r == 0 ? first : r == height ? points.Count - 1 :
                            first + 1 + (r - 1) * width + (x * width / columns) % width;
                        if (x == 0 || y == 0) continue;
                        if (y > 1 && !Face(i - stride, i - stride - 1, i)) return false;
                        if (y < rows && !Face(i - stride - 1, i - 1, i)) return false;
                    }
                    start += stride * (rows + 1);
                    return true;
                }
                if (ball && !Sphere(columns, rows, columns / 2, small ? 4 : Mathf.Max(6, rows / 2))) return null;
                if (grid)
                {
                    // Wheel treads, rims and trim. Keep the entire cross-section
                    // when it is already small, and both ends of each seam.
                    int dx = columns >= 16 && columns % 2 == 0 ? 2 : 1;
                    int dy = rows >= 16 && rows % 2 == 0 ? 2 : 1;
                    int stride = columns+1;
                    if (dx == 1 && dy == 1) return null;
                    for (int y = 0; y <= rows; ++y)
                    for (int x = 0; x <= columns; ++x)
                    {
                        int i = y*stride + x;
                        map[i] = y/dy * (columns/dx+1) + x/dx;
                        if (x%dx == 0 && y%dy == 0) points.Add(vertices[i]);
                        if (x == 0 || y == 0) continue;
                        if (!GridCell(i-stride-1, i-1, i-stride, i, stride)) return null;
                    }
                }
                if (crown)
                {
                    // grove.js canopy consists of a core and ten boughs.
                    if (!Sphere(8, 6, 8, 4)) return null;
                    for (int i = 0; i < 10; ++i)
                    {
                        if (!Sphere(8, 6, 8, 4) || !Sphere(6, 4, 6, 3)) return null;
                        if (i % 2 != 0 && !Sphere(6, 4, 6, 3)) return null;
                    }
                }
                if (tube)
                {
                    // Keep the cap normals separate from the curved walls.
                    int stride = sides+1, top = 2*stride, bottom = top+sides+stride;
                    int step = small && sides == 24 ? 3 : 2;
                    foreach (int ring in new[] { 0, stride, top+sides, bottom+sides })
                    {
                        int first = points.Count;
                        for (int i = 0; i < sides; i += step) points.Add(vertices[ring + i]);
                        for (int i = 0; i <= sides; ++i) map[ring + i] = first + i % sides / step;
                    }
                    foreach (int center in new[] { top, bottom })
                    {
                        for (int i = 0; i < sides; ++i) map[center + i] = points.Count;
                        points.Add(vertices[center]);
                    }
                    for (int i = 0; i < sides; ++i)
                        if (!Face(i, i+stride, i+1) || !Face(i+stride, i+stride+1, i+1)) return null;
                    for (int i = top; i < top+sides; ++i) if (!Face(i+sides, i+sides+1, i)) return null;
                    for (int i = bottom; i < bottom+sides; ++i) if (!Face(i+sides+1, i+sides, i)) return null;
                }
                var result = new Shape(points.ToArray(), indices.ToArray());
                // Record the ring layout while its topology is known.
                if (ball) result.sphereWidth = columns / 2;
                if (tube) result.ringWidth = (points.Count - 2) / 4;
                return result;
            }

            // RoundedBoxGeometry exports six non-indexed grids. Sample the
            // corners and both edges of the flat centre of each panel. A
            // seven-segment bevel keeps its outline with 96 instead of 1764
            // vertices; a three-segment bevel loses no triangles.
            Shape RoundedBox(int n)
            {
                for (int i = 0; i < triangles.Length; ++i) if (triangles[i] != i) return null;
                for (int i = 0; i < vertices.Length; i += 6)
                    if ((vertices[i+1].position - vertices[i+3].position).sqrMagnitude > 1e-9f ||
                        (vertices[i+2].position - vertices[i+5].position).sqrMagnitude > 1e-9f) return null;
                var points = new SourceVertex[6*16];
                var indices = new int[6*9*6];
                int write = 0;
                int Grid(int i) => i == 0 ? 0 : i == 3 ? n : n / 2 + i - 1;
                for (int face = 0; face < 6; ++face)
                for (int y = 0; y < 4; ++y)
                for (int x = 0; x < 4; ++x)
                {
                    int i = face*16 + y*4 + x;
                    int col = Grid(x), row = Grid(y);
                    int cell = (face*n + Mathf.Min(n-1, row))*n + Mathf.Min(n-1, col);
                    int corner = row == n ? (col == n ? 4 : 1) : (col == n ? 2 : 0);
                    points[i] = vertices[cell*6 + corner];
                    if (y == 3 || x == 3) continue;
                    indices[write++] = i;   indices[write++] = i+4; indices[write++] = i+1;
                    indices[write++] = i+4; indices[write++] = i+5; indices[write++] = i+1;
                }
                return new Shape(points, indices) { roundedBox = true };
            }
        }

        sealed partial class Builder
        {
            readonly bool light, actor, racer, circuit, canPack, open;
            readonly Dictionary<(int, int), Shade> ground;
            readonly List<Object> resources;
            readonly List<Mesh> tiles = new List<Mesh>();
            readonly Shape[] shapes;
            Instance[] instances = Array.Empty<Instance>();
            Vertex[] vertices = Array.Empty<Vertex>();
            MatteVertex[] matte = Array.Empty<MatteVertex>();
            int[] triangles = Array.Empty<int>();
            static readonly VertexAttributeDescriptor[] Layout = {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
            };
            static readonly VertexAttributeDescriptor[] MatteLayout = {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4)
            };

            public Builder(BinaryReader r, bool light, bool racer, List<Object> resources, Dictionary<(int, int), Shade> ground = null, bool open = false)
            {
                this.open = open;
                this.ground = ground;
                circuit = ground != null;
                this.resources = resources;
                this.light = light;
                this.racer = racer;
                actor = light && racer;
                canPack = light && !actor && SystemInfo.SupportsVertexAttributeFormat(VertexAttributeFormat.SNorm8, 4);
                shapes = new Shape[r.ReadInt32()];
                for (int i = 0; i < shapes.Length; ++i) shapes[i] = new Shape(r);
            }

            public List<Mesh> Build(BinaryReader r, string name, bool plain, bool split, bool scenery, Shade shade = null, Material caster = null)
            {
                int nv = r.ReadInt32(), ni = r.ReadInt32(), count = r.ReadInt32();
                bool pack = scenery && canPack;
                bool detail = racer && ni >= DetailThreshold;
                // The full model also carries the race geometry for later.
                bool full = detail && !light;
                if (detail && nv*2 > remap.Length) remap = new int[Mathf.NextPowerOfTwo(nv*2)];
                if (pack)
                {
                    if (nv > matte.Length) matte = new MatteVertex[Mathf.NextPowerOfTwo(nv)];
                }
                else if (nv*2 > vertices.Length) vertices = new Vertex[Mathf.NextPowerOfTwo(nv*2)];
                if (ni*2 > triangles.Length) triangles = new int[Mathf.NextPowerOfTwo(ni*2)];
                if (count > instances.Length) instances = new Instance[Mathf.NextPowerOfTwo(count)];
                ReadBlock(r, instances.AsSpan(0, count), 56);
                int v = 0, t = 0, near = 0, sourceVertices = 0, sourceIndices = 0;
                bool sift = circuit && plain;
                if (sift) { fewer.Clear(); fewest.Clear(); }
                for (int n0 = full ? count*2 : count, i0 = 0; i0 < n0; ++i0)
                {
                    int k = i0 % count;
                    bool again = i0 >= count;
                    var shape = shapes[instances[k].shape];
                    var tint = Tint(instances[k].tint);
                    var matrix = instances[k].Matrix();
                    if (!again)
                    {
                        sourceVertices += shape.vertices.Length;
                        sourceIndices += shape.triangles.Length;
                        shade?.Add(shape.ForDriver(matrix,plain), matrix);
                    }
                    else if (i0 == count) near = t;
                    if (scenery && shape.Planting && k % 3 != 0) continue;
                    if (scenery) shape = shape.ForScenery(matrix);
                    else if (actor || again) shape = shape.ForDriver(matrix,plain);
                    else if (light && plain) shape = shape.ForRace(matrix);
                    if (detail && (light || again)) shape.MapDistance(remap, v, matrix);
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
                    if (sift) Sift(shape, matrix, t-indices.Length, caster);
                    var points = shape.vertices;
                    // All four corners of an exported box face share the
                    // same paint and transformed normal.
                    int stride = pack && shape.UniformFaces ? 4 : 1;
                    for (int i = 0; i < points.Length; i += stride)
                    {
                        ref readonly var source = ref points[i];
                        var color = tint;
                        if (source.rgb != 0xffffff)
                        {
                            var c = Tint(source.rgb);
                            color = new Color32(
                                (byte)((c.r * tint.r + 127) / 255),
                                (byte)((c.g * tint.g + 127) / 255),
                                (byte)((c.b * tint.b + 127) / 255), 255);
                        }
                        var n = normal.MultiplyVector(source.normal).normalized;
                        if (pack)
                        {
                            var vertex = new MatteVertex { color=color, nx=(sbyte)(n.x*127.5f),
                                ny=(sbyte)(n.y*127.5f), nz=(sbyte)(n.z*127.5f) };
                            for (int j = i; j < i+stride; j++)
                            {
                                vertex.position = matrix.MultiplyPoint3x4(points[j].position);
                                matte[v++] = vertex;
                            }
                        }
                        else
                        {
                            vertices[v].position = matrix.MultiplyPoint3x4(source.position);
                            vertices[v].normal = n;
                            vertices[v].uv = source.uv;
                            vertices[v++].color = color;
                        }
                    }
                }
                if (sourceVertices != nv || sourceIndices != ni) throw new InvalidDataException("Invalid KartArt mesh " + name);
                tiles.Clear();
                if (split && t > 4000*3) UploadRoad(name, v, t);
                else if (full) Upload(name, 0, v, 0, near, false, t-near, DistantIndices(near, t-near));
                else if (sift) UploadSifted(name, v, t, pack);
                else Upload(name, 0, v, 0, t, pack, detail ? DistantIndices(0, t) : 0);
                return tiles;
            }

            // Long road and shoulder ribbons span a whole lap. Split on
            // triangle boundaries, duplicating only the shared edge rows.
            // A minimum batch avoids small draws at material transitions.
            void UploadRoad(string name, int vertexCount, int indexCount)
            {
                const int run = 320, minIndices = 1000*3;
                for (int first = 0, end; first < indexCount; first = end)
                {
                    int min = vertexCount, max = 0;
                    var anchor = vertices[triangles[first]].position;
                    end = first;
                    while (end < indexCount)
                    {
                        if (end - first >= minIndices &&
                            (vertices[triangles[end]].position - anchor).sqrMagnitude > run*run) break;
                        for (int k = 0; k < 3; ++k)
                        {
                            int j = triangles[end++];
                            min = Math.Min(min, j);
                            max = Math.Max(max, j);
                        }
                    }
                    for (int k = first; k < end; ++k) triangles[k] -= min;
                    Upload(name, min, max-min+1, first, end-first);
                }
            }

            void Upload(string name, int vertexStart, int nv, int indexStart, int ni, bool pack = false, int middle = 0, int distant = 0)
            {
                // Model.Free also runs if this upload or a later tile fails.
                var mesh = new Mesh();
                resources.Add(mesh);
                mesh.name = name;
                mesh.SetVertexBufferParams(nv, pack ? MatteLayout : Layout);
                if (pack) mesh.SetVertexBufferData(matte, vertexStart, 0, nv);
                else mesh.SetVertexBufferData(vertices, vertexStart, 0, nv);
                mesh.indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetIndices(triangles, indexStart, ni+middle+distant, MeshTopology.Triangles, 0, false);
                // World tiles store absolute coordinates in the interleaved buffer.
                // Cull using each tile's true extent, independent of the root transform.
                Vector3 low=pack ? matte[vertexStart].position : vertices[vertexStart].position,high=low;
                for(int i=vertexStart+1;i<vertexStart+nv;i++)
                {
                    var p=pack ? matte[i].position : vertices[i].position;
                    low=Vector3.Min(low,p);high=Vector3.Max(high,p);
                }
                mesh.bounds=new Bounds((low+high)*.5f,high-low+Vector3.one*.05f);
                if (middle > 0) SetDistance(mesh, circuit ? 6 : light ? 28 : 56, ni, middle, distant);
                mesh.UploadMeshData(!open);
                tiles.Add(mesh);
            }
        }

        sealed class Part
        {
            public int joint;
            public Material material, wet;
            public Mesh mesh;
        }

        // A shadow map cannot resolve bevels or trim. One simple silhouette
        // per pose joint casts for every paint fixed to it.
        sealed class Shade
        {
            readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<int> faces = new List<int>();
            readonly Dictionary<(Vector3Int, Vector3Int),int> cells = new Dictionary<(Vector3Int, Vector3Int),int>();
            public Material material;
            public Mesh mesh;
            public Vector3 offset;

            // Only the pieces large enough to leave a mark on the shadow map.
            public void Add(Shape shape, Matrix4x4 matrix, float least)
            {
                var reach = shape.Reach;
                var normal = matrix.inverse.transpose;
                bool flip = matrix.determinant < 0;
                var indices = shape.triangles;
                var moved = new Dictionary<int, int>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    if (reach[i/3] < least) continue;
                    for (int j = 0; j < 3; ++j)
                    {
                        int from = indices[i + (flip && j > 0 ? 3-j : j)];
                        if (!moved.TryGetValue(from, out int to))
                        {
                            moved.Add(from, to = points.Count);
                            points.Add(matrix.MultiplyPoint3x4(shape.vertices[from].position));
                            normals.Add(normal.MultiplyVector(shape.vertices[from].normal).normalized);
                        }
                        faces.Add(to);
                    }
                }
            }

            public bool Empty => faces.Count == 0;

            public void Add(Shape shape, Matrix4x4 matrix)
            {
                var normal = matrix.inverse.transpose;
                bool flip = matrix.determinant < 0;
                var corners = shape.vertices;
                var map = new int[corners.Length];
                for (int i = 0; i < map.Length; ++i)
                {
                    var p = offset + matrix.MultiplyPoint3x4(corners[i].position);
                    var n = normal.MultiplyVector(corners[i].normal).normalized;
                    var key = (Shape.Cell(p, .045f), Shape.Cell(n, .8f));
                    if (!cells.TryGetValue(key, out map[i]))
                    {
                        cells.Add(key, map[i] = points.Count);
                        points.Add(p);
                        normals.Add(n);
                    }
                }
                var indices = shape.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = map[indices[i]], b = map[indices[i + (flip ? 2 : 1)]], c = map[indices[i + (flip ? 1 : 2)]];
                    if (a == b || b == c || c == a) continue;
                    faces.Add(a); faces.Add(b); faces.Add(c);
                }
            }

            public Mesh Finish(string name)
            {
                mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetTriangles(faces, 0);
                mesh.UploadMeshData(true);
                points.Clear(); normals.Clear(); faces.Clear(); cells.Clear();
                return mesh;
            }
        }

        sealed class Model
        {
            readonly string key;
            readonly bool light;
            readonly string[] joints;
            readonly Vector3[] origins;
            readonly List<Part> parts;
            readonly Shade[] shades;
            readonly Dictionary<(int, int), Shade> ground;
            readonly List<Object> resources = new List<Object>();
            Texture2D grain;
            int references;

            public Model(string key, bool light)
            {
                this.key = key;
                this.light = light;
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
                            var plain = new bool[materials.Length];
                            var matte = new bool[materials.Length];
                            for (int i = 0; i < materials.Length; ++i)
                                materials[i] = Paint(shader, r, out plain[i], out matte[i]);
                            var wet = new Material[materials.Length];
                            bool racer = Racer(key);
                            if (racer)
                                for (int i = 0; i < wet.Length; ++i) resources.Add(wet[i] = KartArtInstance.WetPaint(materials[i]));
                            bool course = light && key.StartsWith("course", StringComparison.Ordinal);
                            if (racer) shades = new Shade[joints.Length];
                            if (Circuit(key)) ground = new Dictionary<(int, int), Shade>();
                            var builder = new Builder(r, light, racer, resources, ground, Editable(key));
                            int blocks = r.ReadInt32();
                            parts = new List<Part>(blocks);
                            for (int i = 0; i < blocks; ++i)
                            {
                                int paint = r.ReadInt32();
                                var material = materials[paint];
                                int joint = r.ReadInt32();
                                bool split = course && joint == 0 && !plain[paint] && material.GetFloat("_Water") == 0;
                                Shade shade = null;
                                if (racer && material.GetFloat("_Unlit") == 0)
                                {
                                    // Wheels cast together with the body above them.
                                    bool wheel = joints[joint] == "wheel";
                                    shade = shades[wheel ? 0 : joint] ??= new Shade { material = material };
                                    shade.offset = wheel ? origins[joint] : Vector3.zero;
                                    if (material.GetFloat("_Cull") == 0) shade.material = material;
                                }
                                foreach (var mesh in builder.Build(r, key + " " + i, plain[paint], split, joint == 0 && matte[paint], shade,
                                    joint == 0 && !light && material.GetFloat("_Unlit") == 0 ? material : null))
                                    parts.Add(new Part { material = material, wet = wet[paint], joint = joint, mesh = mesh });
                            }
                            if (racer)
                                for (int i = 0; i < shades.Length; ++i)
                                    if (shades[i] != null) resources.Add(shades[i].Finish(key + " shadow " + joints[i]));
                            if (ground != null)
                                foreach (var pair in ground)
                                    if (!pair.Value.Empty) resources.Add(pair.Value.Finish(key + " shadow " + pair.Key));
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

            bool IsPickup => key=="item13" || key=="item15";

            Material Paint(Shader shader, BinaryReader r, out bool plain, out bool matte)
            {
                string texture = Text(r);
                plain = texture.Length == 0;
                int flags = r.ReadInt32();
                var mat = new Material(shader) { name = key + ((flags & 256) != 0 ? PilotPaint : " paint"), enableInstancing = true };
                resources.Add(mat);
                bool course = key.StartsWith("course", StringComparison.Ordinal);
                if (course || key.StartsWith("airfield", StringComparison.Ordinal)) mat.SetFloat("_Scenic", 1);
                if(IsPickup) mat.EnableKeyword("KART_PICKUP");
                else if(key!="item14" && key.StartsWith("item",StringComparison.Ordinal)) mat.EnableKeyword("KART_PRIZE");
                mat.mainTextureScale = new Vector2(r.ReadSingle(), r.ReadSingle());
                float gloss = r.ReadSingle();
                mat.SetFloat("_Gloss", gloss);
                if(key.StartsWith("vehicle", StringComparison.Ordinal) || key.StartsWith("aircraft", StringComparison.Ordinal))
                {
                    mat.EnableKeyword("KART_FINISH");
                    mat.SetFloat("_Satin",key=="vehicle2" ? .68f : 0);
                    if((flags & 192)!=0)mat.SetFloat("_Beacon",(flags & 64)!=0 ? 1 : -1);
                }
                mat.SetFloat("_Metal", r.ReadSingle());
                Vector3 glow = Vec(r);
                matte = light && course && plain && (flags & ~1) == 0 && gloss == 0 && glow.sqrMagnitude == 0;
                if (matte) mat.EnableKeyword("KART_MATTE");
                mat.SetVector("_Glow", new Vector4(glow.x, glow.y, glow.z, 0));
                // A broad sky bounce keeps the faces and candy colours on
                // Cloud Carnival's shaded towers bright from both approaches.
                // Keep the road, vehicles and all other venues fully lit.
                float fill = !plain ? 0 : key == "course" + SimRace.CloudCarnival ? .41f :
                    key == "course" + SimRace.PumpkinParade ? .29f : 0;
                mat.SetFloat("_Unlit", (flags & 1) != 0 ? 1 : fill);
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

            public Action Retain()
            {
                ++references;
                return Release;
            }

            public GameObject Create()
            {
                var root = new GameObject(key);
                var rig = root.AddComponent<KartArtInstance>();
                rig.release = Retain();
                var nodes = new Transform[joints.Length];
                nodes[0] = root.transform;
                for (int i = 1; i < nodes.Length; ++i)
                {
                    var node = nodes[i] = new GameObject(joints[i]).transform;
                    node.SetParent(root.transform, false);
                    node.localPosition = origins[i];
                    rig.Bind(node);
                }
                bool silhouettes = shades != null && !RaceGraphics.Fast;
                foreach (var part in parts)
                {
                    var go = parts.Count == 1 ? root : new GameObject(part.mesh.name);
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
                    if (part.material.GetFloat("_Unlit") > 0 || silhouettes || ground != null && part.joint == 0 && !Overhead(part.material))
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    if (part.wet) rig.AddCoat(renderer, part.wet, origins[part.joint], joints[part.joint]);
                }
                for (int i = 0; silhouettes && i < shades.Length; ++i)
                {
                    if (shades[i] == null) continue;
                    var go = new GameObject(shades[i].mesh.name);
                    go.transform.SetParent(nodes[i], false);
                    go.AddComponent<MeshFilter>().sharedMesh = shades[i].mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = shades[i].material;
                    renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
                if (ground != null)
                    foreach (var shade in ground.Values)
                    {
                        if (!shade.mesh) continue;
                        var go = new GameObject(shade.mesh.name);
                        go.transform.SetParent(root.transform, false);
                        go.AddComponent<MeshFilter>().sharedMesh = shade.mesh;
                        var renderer = go.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = shade.material;
                        renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                        renderer.lightProbeUsage = LightProbeUsage.Off;
                        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    }
                return root;
            }

            void Release()
            {
                if (--references == 0)
                {
                    Models.Remove((key, light));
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
