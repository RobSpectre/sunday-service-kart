using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // All crossing motion is driven by the race clock. No colliders, animators,
    // frame-rate dependent state or random calls enter the simulation.
    public sealed partial class CrossingView : IDisposable
    {
        const int Ink = 0x171934, Milk = 0xfff7dc, Gold = 0xffbd19, Red = 0xe42a3f;
        const int Blue = 0x2566af, Glass = 0x28567e, Chrome = 0xcbe1ef, Teal = 0x12bcb1;
        const int Fur = 0x984a27, Cocoa = 0x602b21, Peach = 0xffb077, Plum = 0x48285d;
        const float Rad = Mathf.Rad2Deg;
        static readonly int[] Sides = { -1, 1 };
        readonly Transform root;
        readonly int course;
        readonly SimRace race;
        readonly Material paint;
        readonly Texture2D colors;
        readonly Dictionary<int, Vector2> uv = new Dictionary<int, Vector2>();
        readonly Dictionary<string, Mesh> library = new Dictionary<string, Mesh>();
        readonly Dictionary<PrimitiveType, Shape> shapes = new Dictionary<PrimitiveType, Shape>();
        readonly View[] views;
        Transform zeldaTag;

        sealed class View
        {
            public Transform root, spill;
            public Action<SimActor> animate;
            public bool visible, spilling;
            public int stageSide;
            public Vector3 stage;
        }

        // Copy each built-in primitive once. Bake the colored pieces of each
        // rigid part together so, for example, all the cab checks cost one draw
        // together with its chassis. Instances share both mesh and material.
        sealed class Shape
        {
            public readonly Vector3[] points, normals;
            public readonly int[] triangles;
            public Shape(PrimitiveType kind)
            {
                var source = GameObject.CreatePrimitive(kind);
                source.SetActive(false);
                var mesh = source.GetComponent<MeshFilter>().sharedMesh;
                points = mesh.vertices;
                normals = mesh.normals;
                triangles = mesh.triangles;
                Object.Destroy(source);
            }
        }

        readonly List<Vector3> positions = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> tex = new List<Vector2>();
        readonly List<int> indices = new List<int>();

        public CrossingView(Transform parent, SimRace sim, int course)
        {
            this.course = course;
            race = sim;
            root = Group(parent, "Crossings");
            views = new View[sim.Actors.Length];
            colors = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                name = "Crossing palette",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            paint = new Material(Resources.Load<Shader>("KartArt"))
            {
                name = "Roadside enamel",
                mainTexture = colors,
                enableInstancing = true
            };
            paint.SetFloat("_Solid", 1);
            paint.SetFloat("_Gloss", .23f);
            for (int i = 0; i < views.Length; i++)
            {
                var actor = sim.Actors[i];
                if (actor.Type < 0 || actor.Type > SimActor.Picket) continue;
                var node = Group(root, "Crossing " + i);
                views[i] = new View { root = node, animate = Make(node, actor, i) };
                if (actor.Type == 3 || actor.Type == SimActor.SantaCon) views[i].spill = Spill(root);
                node.gameObject.SetActive(false);
            }
            if (course == 8) BuildFlightLine(sim);
            colors.Apply(false, true);
            shapes.Clear();
            positions.TrimExcess(); normals.TrimExcess(); tex.TrimExcess(); indices.TrimExcess();
        }

        static Transform Group(Transform parent, string name, float x = 0, float y = 0, float z = 0)
        {
            Transform tr = new GameObject(name).transform;
            tr.SetParent(parent, false);
            tr.localPosition = new Vector3(x, y, z);
            return tr;
        }

        Transform Part(Transform parent, string name, Action build, float x = 0, float y = 0, float z = 0)
        {
            if (!library.TryGetValue(name, out Mesh mesh))
            {
                build();
                mesh = new Mesh { name = name };
                mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetUVs(0, tex);
                mesh.SetTriangles(indices, 0); mesh.UploadMeshData(true);
                positions.Clear(); normals.Clear(); tex.Clear(); indices.Clear();
                library.Add(name, mesh);
            }
            var tr = Group(parent, name, x, y, z);
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return tr;
        }

        void Stamp(PrimitiveType kind, int color, Vector3 center, Vector3 size, Quaternion q, float taper = 0)
        {
            if (!shapes.TryGetValue(kind, out var src)) shapes[kind] = src = new Shape(kind);
            if (!uv.TryGetValue(color, out var chip))
            {
                int x = uv.Count % 16, y = uv.Count / 16;
                colors.SetPixel(x, y, new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255));
                uv[color] = chip = new Vector2((x + .5f) / 16, (y + .5f) / 16);
            }
            int start = positions.Count;
            Vector3 inverse = new Vector3(1 / size.x, 1 / size.y, 1 / size.z);
            for (int i = 0; i < src.points.Length; i++)
            {
                Vector3 v = src.points[i], n = src.normals[i];
                if (taper != 0)
                {
                    float s = 1 - (v.y + 1) * .5f * taper;
                    v.x *= s; v.z *= s;
                    if (Mathf.Abs(n.y) < .1f) n.y = taper * .25f;
                }
                positions.Add(center + q * Vector3.Scale(v, size));
                normals.Add(q * Vector3.Scale(n, inverse).normalized);
                tex.Add(chip);
            }
            foreach (int index in src.triangles) indices.Add(start + index);
        }

        void Box(int c, float x, float y, float z, float w, float h, float d, float rz = 0, float rx = 0)
            => Stamp(PrimitiveType.Cube, c, new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.Euler(rx, 0, rz));
        void Oval(int c, float x, float y, float z, float w, float h, float d, float rz = 0, float rx = 0)
            => Stamp(PrimitiveType.Sphere, c, new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.Euler(rx, 0, rz));
        void Tube(int c, float x, float y, float z, float w, float h, float rz = 0, float rx = 0, float taper = 0)
            => Stamp(PrimitiveType.Cylinder, c, new Vector3(x, y, z), new Vector3(w, h * .5f, w), Quaternion.Euler(rx, 0, rz), taper);

        // The placards use raised block lettering, including in builds with
        // no dynamic fonts. Each nibble is one three-pixel row, top to bottom.
        static readonly Dictionary<char, int> Font = new Dictionary<char, int>
        {
            ['A'] = 0x25755,
            ['B'] = 0x65656,
            ['C'] = 0x74447,
            ['D'] = 0x65556,
            ['E'] = 0x74647,
            ['F'] = 0x74644,
            ['G'] = 0x74557,
            ['H'] = 0x55755,
            ['I'] = 0x72227,
            ['K'] = 0x55655,
            ['L'] = 0x44447,
            ['M'] = 0x57755,
            ['N'] = 0x57555,
            ['O'] = 0x75557,
            ['P'] = 0x75744,
            ['R'] = 0x65655,
            ['S'] = 0x74717,
            ['T'] = 0x72222,
            ['U'] = 0x55557,
            ['V'] = 0x55552,
            ['W'] = 0x55775,
            ['X'] = 0x55255,
            ['Y'] = 0x55222,
            ['Z'] = 0x71247,
            ['!'] = 0x22202
        };

        // Mirror the glyph positions (not the text) on the back of a
        // placard so it is readable both on approach and in the rear view.
        void PlacardText(string text, int c, float y, float depth, float width, float height)
        {
            Label(text,c,y,-depth,width,height);
            Label(text,c,y,depth,width,height,true);
        }

        void Label(string text, int c, float y, float z, float width, float height, bool reverse = false)
        {
            float dx = width / (4 * text.Length - 1), dy = height / 5;
            for (int i = 0; i < text.Length; i++)
            {
                if (!Font.TryGetValue(text[i], out int glyph)) continue;
                for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                        if ((glyph & (4 << (row * 4) >> col)) != 0)
                            Box(c, (reverse ? -1 : 1)*(dx * (4 * i + col + .5f) - width / 2),
                                y + (row - 2) * dy, z, dx, dy, .025f);
            }
        }

        Action<SimActor> Make(Transform node, SimActor actor, int i)
        {
            switch (actor.Type)
            {
                case 0: return WaterRally(node);
                case 1:
                case 3:
                case SimActor.March:
                case SimActor.SantaCon:
                    return Person(node, actor.Type, i);
                case SimActor.Thief: return KartThief(node);
                case SimActor.Busker: return Guitarist(node);
                case SimActor.Worker: return Waver(node, i);
                case SimActor.Picket: return Picket(node);
                case 2: return Downtown(node, actor);
                case 4: return Bale(node);
                case 5: case 14: return Runner(node, actor.Type == 14);
                case 6: case 9: case 15: case 16: return Bird(node, actor.Type, i);
                case 7: return Ghost(node);
                default: return Vehicle(node, actor.Type, i);
            }
        }

        // Fleet models face +Z. Signal arrows and brake lamps are separate
        // batches so the lane-change warning precedes the actual turn.
        string Fleet(int type, int i)
        {
            if (course >= 15 && (type == 10 || type == 12))
                return type == 10 || i % 4 == 0 ? "Transit" : "Taxi";
            if (type == 2) return "Night rider";
            if (type == 8) return "Tug";
            if (type == 10) return "Taxi";
            if (type == 11) return "Freight";
            if (type == 13) return "Scrubber";
            switch (course)
            {
                case 3: case 10: return i % 3 == 0 ? "Courier" : "Taxi";
                case 6: return i % 2 == 0 ? "Parks" : "Pickup";
                case 8: return i % 2 == 0 ? "Tug" : "Pickup";
                case 9: return i % 2 == 0 ? "Parks" : "Taxi";
                default: return i % 2 == 0 ? "Courier" : "Pickup";
            }
        }

        void Chassis(string fleet, int c)
        {
            bool sedan = fleet == "Taxi" || fleet == "Night rider";
            Box(Ink, 0, .53f, 0, 2.2f, .39f, 4.64f);
            Box(c, 0, 1, 0, 2.24f, .92f, 4.52f);
            Box(Ink, 0, 1, -2.26f, 2, .43f, .09f);
            Box(Milk, 0, .97f, -2.32f, .64f, .26f, .05f);
            Box(Ink, 0, .89f, 2.27f, 1.11f, .44f, .08f);
            for (int i = 0; i < 3; i++) Box(Chrome, 0, .78f + i * .1f, 2.32f, 1, .035f, .04f);
            foreach (int s in Sides)
            {
                Box(Chrome, 0, .61f, 2.3f * s, 2.15f, .17f, .16f);
                Box(Milk, s * .81f, 1.12f, 2.25f, .45f, .28f, .1f);
                Box(0x9a1528, s * .76f, 1.03f, -2.316f, .4f, .27f, .043f);
                Box(Ink, s * 1.11f, 1.53f, 1.18f, .33f, .18f, .15f);
                Box(Milk, s * 1.12f, 1.08f, 0, .027f, .29f, 4.26f);
                foreach (int j in Sides)
                {
                    Tube(Ink, s * 1.056f, .48f, j * 1.39f, 1, .36f, 90);
                    Tube(Chrome, s * 1.245f, .48f, j * 1.39f, .69f, .036f, 90);
                    Tube(Glass, s * 1.27f, .48f, j * 1.39f, .49f, .04f, 90);
                    Tube(Gold, s * 1.3f, .48f, j * 1.39f, .24f, .04f, 90);
                }
            }
            if (fleet == "Transit") { CityTransit(c); return; }
            if (fleet == "Freight")
            {
                for (int k = -1; k <= 1; k++)
                {
                    float z = k * 1.38f;
                    Box(0xa96633, 0, 2.16f, z, 2, 1.45f, 1.31f);
                    foreach (int s in Sides)
                    {
                        Box(0xffc47e, s, 2.16f, z, .09f, .17f, 1.74f, 0, 42);
                        Box(0x693828, 0, 2.16f, z + s * .57f, 2.09f, 1.5f, .12f);
                    }
                }
                return;
            }
            float mid = sedan ? -.12f : .9f, depth = sedan ? 2.74f : 1.49f;
            Box(Glass, 0, 1.82f, mid, 1.95f, .9f, depth);
            Box(c, 0, 2.27f, mid, 2, .18f, depth);
            foreach (int s in Sides)
            {
                Box(0x73bdda, 0, 1.84f, mid + s * depth / 2, 1.77f, .71f, .14f, 0, -s * 14);
                Box(c, .972f * s, 1.82f, mid, .09f, .88f, .16f);
                if (fleet == "Taxi")
                    for (int j = 0; j < 16; j++)
                        Box(Ink, s * 1.14f, 1.036f + (j % 2) * .112f, j * .24f - 1.8f, .029f, .135f, .232f);
            }
            if (fleet == "Taxi")
            {
                Box(Ink, 0, 2.49f, 0, 1.3f, .47f, .36f);
                Box(Milk, 0, 2.51f, 0, 1.22f, .37f, .39f);
                Label("TAXI", Ink, 2.51f, -.201f, 1, .26f);
            }
            else if (fleet == "Courier")
            {
                Box(c, 0, 2, -.96f, 2.22f, 1.9f, 2.5f);
                foreach (int s in Sides)
                {
                    Box(Milk, s * .52f, 2, -2.23f, .95f, 1.32f, .06f);
                    Box(Ink, s * .12f, 1.87f, -2.29f, .085f, .27f, .08f);
                    Box(Milk, s * 1.12f, 2, -.94f, .05f, .37f, 1.86f, 0, -17);
                    Box(c, 0, 2.36f, -2.27f, .95f, .13f, .04f, s * 26);
                }
            }
            else if (!sedan)
            {
                Box(Ink, 0, 1.48f, -1, 1.9f, .12f, 2);
                foreach (int s in Sides) Box(c, .98f * s, 1.6f, -1, .2f, .36f, 2.29f);
                Box(Blue, 0, 1.89f, -.65f, 1.63f, .74f, 1.28f);
                Box(Milk, 0, 2.22f, -.65f, 1.75f, .12f, 1.39f);
                if (fleet == "Pickup") return;
                Tube(Ink, 0, 2.43f, .9f, .53f, .17f);
                Tube(Gold, 0, 2.67f, .9f, .4f, .36f, 0, 0, .22f);
                foreach (int s in Sides)
                {
                    Tube(0xff6612, s * .53f, 1.93f, -1.71f, .68f, .85f, 0, 0, .83f);
                    Tube(Milk, s * .53f, 1.98f, -1.71f, .415f, .14f, 0, 0, .22f);
                }
            }
        }

        // Match the crossing footprint exactly. The cab, windows, lettering
        // and city-specific roof equipment all bake into the same mesh.
        void CityTransit(int color)
        {
            bool decker = course == 15, tram = course == 17;
            float roof = decker ? 4.19f : 3.05f;
            int trim = tram ? 0xffe8ae : decker ? color : Milk;
            Box(trim, 0, (roof + 1.42f) / 2, 0, 2.21f, roof - 1.42f, 4.49f);
            Box(trim, 0, roof, 0, 2.27f, .13f, 4.53f);
            for (int row = 0; row < (decker ? 2 : 1); row++)
            {
                float y = 1.96f + 1.52f * row;
                foreach (int side in Sides)
                {
                    Box(Ink, 0, y, side * 2.25f, 2.02f, .95f, .05f);
                    for (int pane = -1; pane <= 1; pane += 2)
                        Box(Glass, pane * .48f, y, side * 2.29f, .89f, .81f, .042f);
                    for (int i = -2; i <= 2; i++)
                    {
                        float z = i * .85f;
                        Box(Ink, side * 1.11f, y, z, .045f, .94f, .79f);
                        Box(i % 2 == 0 ? Glass : 0x40709a, side * 1.14f, y, z, .03f, .81f, .69f);
                        Box(0x99ddee, side * 1.16f, y + .29f, z, .025f, .04f, .65f);
                    }
                }
            }
            Box(Ink, 0, 2.72f, 0, 1.96f, .47f, 4.56f);
            PlacardText(decker ? "CITY" : tram ? "PRAHA" : course == 16 ? "NEVA" : "BAY",
                course == 18 ? 0x76ffee : Gold, 2.72f, 2.30f, 1.46f, .28f);
            foreach (int side in Sides)
            {
                Box(Milk, side * 1.12f, 2.72f, 0, .05f, .32f, 4.4f);
                Box(color, side * 1.15f, 2.72f, 0, .04f, .14f, 3.85f);
                Box(Gold, side * .99f, roof - .08f, 2.25f, .12f, .10f, .05f);
                if (tram)
                {
                    // Two hinged arms meet the contact shoe above the tram.
                    Box(Ink, side * .26f, roof + .33f, .33f, .07f, .07f, 1.05f, 0, -34);
                    Box(Ink, side * .26f, roof + .89f, .33f, .07f, .07f, 1.05f, 0, 34);
                }
                if (course == 16)
                    Box(Ink, side * .44f, roof + .55f, -.60f, .075f, .075f, 3.5f, 0, 17);
            }
            if (tram) Box(Chrome, 0, roof + 1.17f, -.11f, 1.72f, .10f, .21f);
            if (course == 18)
            {
                Box(Chrome, 0, roof + .15f, -.22f, 1.81f, .31f, 2.65f);
                for (int i = -3; i <= 3; i++)
                    Box(Teal, 0, roof + .32f, -.22f + i * .32f, 1.62f, .05f, .08f);
            }
        }

        Action<SimActor> Vehicle(Transform node, int type, int i)
        {
            string fleet = Fleet(type, i);
            int c = fleet == "Taxi" ? Gold : fleet == "Pickup" ? Red : fleet == "Courier" ? 0x8653e4 :
                fleet == "Parks" ? 0x26ad61 : fleet == "Scrubber" ? Teal : fleet == "Tug" ? Milk :
                fleet == "Night rider" ? 0x522f73 : 0xf47426;
            if (fleet == "Transit") c = course == 16 ? Blue : course == 18 ? Teal : Red;
            if (fleet == "Taxi" && course >= 15)
                c = course == 15 ? 0x282839 : course == 16 ? Milk : course == 17 ? Gold : 0x36acdf;
            var body = Part(node, fleet, () => Chassis(fleet, c));
            if (type == 13 || fleet == "Parks") node.localScale = Vector3.one * .8f;
            var brakes = Part(node, "Brake lamps", () =>
            {
                foreach (int s in Sides) Box(0xff4148, s * .76f, 1.03f, -2.36f, .44f, .32f, .06f);
                Box(Red, 0, 1.4f, -2.29f, .82f, .114f, .05f);
            });
            var arrow = Part(node, "Blinker", () =>
            {
                Box(Gold, 0, 0, 0, .87f, .16f, .11f);
                foreach (int s in Sides) Box(Gold, .27f, .15f * s, 0, .49f, .16f, .12f, -s * 42);
            });
            Transform[] brushes = null;
            if (type == 13)
            {
                brushes = new Transform[2];
                for (int k = 0; k < 2; k++)
                    brushes[k] = Part(node, "Floor polish", () =>
                    {
                        Tube(Ink, 0, 0, 0, 1.39f, .24f);
                        Tube(Teal, 0, .13f, 0, 1.35f, .12f);
                        for (int j = 0; j < 12; j++)
                            Box(j % 2 == 0 ? Chrome : Blue, Mathf.Sin(j * Mathf.PI / 6) * .67f, -.067f,
                                Mathf.Cos(j * Mathf.PI / 6) * .67f, .24f, .21f, .24f);
                    }, k == 0 ? -.77f : .77f, .19f, 2.55f);
            }
            return a =>
            {
                body.localRotation = Quaternion.Euler(a.Braking ? 2.6f : 0, 0, -a.Signal * 1.3f);
                brakes.gameObject.SetActive(a.Braking);
                arrow.gameObject.SetActive(a.Signal != 0 && Mathf.Sin(a.Pose * 14) > 0);
                arrow.localPosition = new Vector3(a.Signal * .64f, 1.65f, -2.4f);
                arrow.localRotation = Quaternion.Euler(0, 0, a.Signal < 0 ? 180 : 0);
                if (brushes != null)
                    for (int k = 0; k < 2; k++) brushes[k].localRotation = Quaternion.Euler(0, a.Pose * 430 * Sides[k], 0);
            };
        }

        void StreetCostume(int type, int coat)
        {
            bool wonky = type == SimActor.SantaCon;
            Oval(coat, 0, 1.04f, 0, .94f, 1.06f, .68f);
            if (type == 1)
            {
                Tube(Plum, 0, .62f, 0, 1.24f, 1.02f, 0, 0, .44f);
                Tube(Ink, 0, .21f, 0, 1.24f, .12f);
                Box(Gold, 0, 1.02f, -.393f, .076f, .33f, .043f);
                Box(Gold, 0, 1.07f, -.395f, .246f, .072f, .05f);
                foreach (int s in Sides)
                    Oval(Milk, .2f * s, 1.36f, -.21f, .48f, .29f, .34f, s * 23);
            }
            else if (type == 3 || wonky)
            {
                if (wonky)
                    for (int i = 0; i < 6; i++) Oval(i % 2 == 0 ? Gold : 0x4cdd82,
                        (i - 2.5f) * .107f, 1.059f + Mathf.Abs(i - 2.5f) * .066f, -.365f, .105f, .124f, .102f);
                Tube(Ink, 0, .91f, 0, .923f, .16f, wonky ? -12 : 0);
                Box(Gold, wonky ? .132f : 0, .91f, -.47f, .23f, .19f, .052f, wonky ? -12 : 0);
            }
            else Box(Milk, 0, 1.05f, -.344f, .07f, .57f, .05f);
        }

        void Portrait(int type, int coat, int skin)
        {
            Oval(skin, 0, 1.82f, 0, 1.04f, .99f, .94f);
            if (type == 1)
            {
                Oval(Ink, 0, 2.03f, .22f, 1.36f, 1.39f, 1.19f);
                Oval(0x342442, 0, 2.24f, -.05f, 1.57f, .2f, 1.34f);
                Oval(Plum, 0, 2.45f, .02f, 1.13f, .36f, 1.07f);
                foreach (int s in Sides)
                {
                    Oval(Chrome, .46f * s, 1.99f, -.08f, .24f, .5f, .48f, s * 18);
                    Oval(Ink, .2f * s, 1.86f, -.419f, .361f, .326f, .113f);
                    Oval(Milk, .2f * s, 1.86f, -.444f, .31f, .28f, .126f);
                }
                Box(Ink, 0, 1.87f, -.483f, .143f, .033f, .041f);
            }
            else if (type == 3 || type == SimActor.SantaCon)
            {
                bool wonky = type == SimActor.SantaCon;
                Oval(Milk, wonky ? -.1f : 0, 1.55f, -.19f, 1.05f, .72f, .68f, wonky ? -24 : 0);
                Tube(Milk, 0, 2.15f, 0, 1.12f, .19f, wonky ? -11 : 0);
                if (wonky)
                {
                    Oval(Red, .12f, 2.4f, 0, 1.04f, .58f, .91f, -9);
                    Tube(Red, .51f, 2.35f, 0, .56f, .61f, -129, 0, .7f);
                    Oval(Milk, .724f, 2.11f, 0, .309f, .312f, .31f);
                    foreach (int s in Sides)
                        Oval(0xf67258, s * .331f, 1.789f, -.407f, .169f, .079f, .048f, s * 18);
                }
                else
                {
                    Tube(Red, 0, 2.52f, 0, 1.09f, .66f, 0, 0, .92f);
                    Oval(Milk, 0, 2.85f, 0, .32f, .32f, .32f);
                }
            }
            else
            {
                Oval(Ink, 0, 1.98f, .12f, 1.13f, .76f, 1.01f);
                Oval(coat, 0, 2.18f, 0, 1.13f, .5f, 1.12f);
                Oval(coat, 0, 2.1f, -.46f, 1.09f, .103f, .73f);
            }
            foreach (int s in Sides)
            {
                float z = type == 1 ? -.507f : -.444f;
                Oval(Ink, s * .185f, 1.87f, z, .124f, .171f, .077f);
                Oval(Milk, s * .185f - .016f, 1.915f, z - .031f, .039f, .045f, .026f);
                Oval(Ink, s * .19f, 2.025f, z + .03f, .24f, .063f, .074f, s * 19);
                if (type == 3 || type == SimActor.SantaCon) Oval(Milk, s * .15f, 1.67f, -.53f, .36f, .14f, .1f, -s * 15);
            }
            Oval(skin, 0, 1.75f, -.489f, .2f, .145f, .19f);
        }

        Action<SimActor> Person(Transform node, int type, int index)
        {
            bool march = type == SimActor.March, tipsy = type == SimActor.SantaCon;
            var acts = new Action<SimActor>[march ? 3 : type == 1 ? 1 : 2];
            for (int i = 0; i < acts.Length; i++)
            {
                int j = i;
                int coat = type == 1 ? Plum : type == 3 || tipsy ? Red :
                    j == 0 ? 0xad4397 : j == 1 ? 0xff7437 : 0x1b9dbe;
                int skin = j == 1 ? 0xc87b4c : Peach;
                string name = type == 1 ? "Carrie Nation" : (tipsy ? "Reveler " : march ? "Marcher " : "Santa ") + j;
                float offset = i - (acts.Length - 1) * .5f;
                var pivot = Group(node, name, offset * .68f, 0, offset * 1.43f);
                pivot.localScale = Vector3.one * (type == 1 ? 1.56f : type == 3 || tipsy ? 1.17f : 1);
                var body = Part(pivot, name, () => StreetCostume(type, coat));
                var head = Group(body, "Neck",0,1.43f,0);
                Part(head, name + " face", () => Portrait(type, coat, skin), 0,-1.43f,0);
                var mouth = Part(head, "Singer", () => Oval(0x702438,0,0,0,.23f,.19f,.082f),
                    0,.18f,type == 3 || tipsy ? -.528f : -.433f);
                var arms = new Transform[2];
                var legs = new Transform[2];
                for (int k = 0; k < 2; k++)
                {
                    arms[k] = Part(body, "Sleeve " + coat + skin, () =>
                    {
                        Tube(coat, 0, -.265f, 0, .28f, .57f);
                        Oval(skin, 0, -.582f, 0, .326f, .335f, .31f);
                    }, Sides[k] * .393f, 1.29f, 0);
                    legs[k] = Part(pivot, "Running boot", () =>
                    {
                        Tube(Ink, 0, -.28f, 0, .284f, .57f);
                        Oval(0x372236, 0, -.572f, -.074f, .37f, .31f, .52f);
                    }, Sides[k] * .19f, .73f, 0);
                }
                if (tipsy)
                    Part(arms[0], "Festival cup", () =>
                    {
                        Tube(0xfb4232, 0, 0, 0, .231f, .398f, 0, 0, -.39f);
                        Tube(Milk, 0, .19f, 0, .335f, .063f);
                    }, -.12f, -.568f, -.134f);
                Transform board = null;
                if (type == 1 || march)
                {
                    string sign = march ? (j == 0 ? "NO" : j == 1 ? "SAVE" : "BIKE") : "WATER";
                    string bottom = march ? (j == 0 ? "TOLLS" : j == 1 ? "PARKS" : "LANES") : "ONLY!";
                    board = Part(body, sign + bottom, () =>
                    {
                        Box(Cocoa, .39f, -.74f, 0, .074f, 1.57f, .067f);
                        Box(Milk, 0, 0, 0, 1.89f, 1.107f, .09f);
                        Box(type == 1 ? 0x922350 : j == 0 ? Red : j == 1 ? Blue : 0x16825c, 0, 0, 0, 1.8f, 1.03f, .14f);
                        PlacardText(sign, Milk, .228f, .086f, 1.51f, .34f);
                        PlacardText(bottom, Milk, -.228f, .086f, 1.53f, .34f);
                    }, .2f, 3.067f, 0);
                }
                acts[j] = a =>
                {
                    bool carrie = type == 1;
                    float phase = (a.Startled ? 16 : 9)*race.Time + j*2 + index;
                    float stride = Mathf.Sin(phase), beat = Mathf.Cos(phase);
                    float chant = Mathf.Sin(11*race.Time + j*.73f);
                    float follow = a.Startled ? 0 : Mathf.Clamp01(1 - (race.Time - a.ThrowTime) * 3);
                    float lean = !a.Startled && (type == 3 || tipsy) ? Mathf.Clamp01(1 - Mathf.Abs(a.Pose - (tipsy ? 1.56f : 1.19f)) * 3) : 0;
                    // These portraits face local -Z. Turn to face the field
                    // while stepping sideways in the direction of travel.
                    float yaw = carrie ? 136 : -110;
                    if (march)
                    {
                        // Fan out from a single-file queue, avoiding a
                        // one-frame flip as the crossing direction changes.
                        float spread = a.Active ? Mathf.SmoothStep(0,1,Mathf.Min(a.Pose,3.62f-a.Pose)/.56f) : 0;
                        spread *= 1-a.Retreat.Spread;
                        yaw = Mathf.Lerp(-90,-110,spread);
                        pivot.localPosition = new Vector3(offset*a.Side*1.48f,0,offset*1.43f*spread);
                    }
                    // Break up the queue, opening space between neighbours.
                    if (!march) pivot.localPosition = new Vector3(offset*.68f,0,offset*1.43f);
                    if (a.Startled) pivot.localPosition += new Vector3(offset*2.3f*a.Side,0,1.2f*Mathf.Cos(j*2.1f))*a.Retreat.Spread;
                    pivot.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(a.Side*yaw, 180, a.Retreat.Run), 0);
                    float look = LookAtField(race,pivot,out float near);
                    float run = a.Startled ? a.Retreat.Run : a.Active && !carrie ? 1 : 0;
                    body.localPosition = new Vector3(0, (.08f+.08f*run)*stride*stride, .2f*near);
                    body.localRotation = Quaternion.Euler(-lean*23-follow*12+near*10, a.Windup*19, stride*6);
                    head.localRotation = Quaternion.Euler(chant*10+lean*12, -look*34+beat*9, -stride*9);
                    mouth.localScale = new Vector3(1,.72f + chant*.54f + near*.4f,1);
                    for (int k = 0; k < 2; k++)
                    {
                        MarchStep(legs[k],Sides[k],phase,run,run*a.Side);
                        arms[k].localRotation = Quaternion.Euler(32+beat*Sides[k]*40, 0, Sides[k]*(33-stride*27+61*near));
                    }
                    if (march || carrie)
                    {
                        arms[0].localRotation = carrie
                            ? Quaternion.Euler(-123*a.Windup+96*follow+15*beat, 0, -51+24*chant)
                            : Quaternion.Euler(24, 0, -104+52*chant);
                        arms[1].localRotation = Quaternion.Euler(-12,0,149+17*chant);
                        board.localRotation = Quaternion.Euler(-near*7,carrie ? -15 : 6*stride, j*5-5+9*chant);
                        // Keep the pole in the gloved hand as it pumps.
                        board.localPosition = arms[1].localPosition
                            + arms[1].localRotation * new Vector3(0,-.582f,0)
                            - board.localRotation * new Vector3(.39f,-1.45f,0);
                    }
                    else if (tipsy)
                    {
                        float stagger = Mathf.Sin(a.Pose * 6.1f + j * 2);
                        body.localRotation = Quaternion.Euler(-lean * 37, stagger * 12, stagger * 21);
                        arms[0].localRotation = Quaternion.Euler(55, 0, -47 + stride * 21);
                        arms[1].localRotation = Quaternion.Euler(32, 0, 123 + stagger * 35);
                    }
                };
            }
            return a => { foreach (var animate in acts) animate(a); };
        }

        Transform Spill(Transform where)
        {
            var tr = Part(where, "Santa spill", () =>
            {
                Oval(0x8dc51c, 0, 0, 0, 3.74f, .124f, 2.43f);
                for (int j = 0; j < 9; j++)
                    Oval(j % 2 == 0 ? 0xcdf343 : 0xb6d736, 1.63f * Mathf.Sin(j * 2.4f), .036f,
                        1.25f * Mathf.Cos(j * 2.4f), 1.08f, .148f, .89f);
            });
            tr.gameObject.SetActive(false);
            return tr;
        }

        Action<SimActor> Downtown(Transform node, SimActor actor)
        {
            if (!actor.Smoke) return Vehicle(node, 2, 0);
            var cloud = Part(node, "Dust cloud", () =>
            {
                for (int j = 0; j < 13; j++)
                    Oval(j % 2 == 0 ? 0x656179 : 0xa7a1b7, Mathf.Sin(j * 8) * 1.2f, .47f + j * .22f,
                        Mathf.Cos(j) * .97f, 1.87f, 1.85f, 2.1f);
            });
            var star = Part(node, "Flash", () =>
            {
                for (int j = 0; j < 6; j++)
                    Box(j % 2 == 0 ? Gold : Milk, 0, 0, 0, .38f, 3.69f, .22f, j * 30);
            }, 0, 1.69f, 0);
            return a =>
            {
                float t = a.Pose;
                float scale = Mathf.Clamp01((t - .42f) * 4) * Mathf.Clamp01((2.17f - t) * 3);
                cloud.localScale = Vector3.one * (scale * (1 + .1f * Mathf.Sin(t * 8)));
                cloud.localRotation = Quaternion.Euler(0, t * 60, 0);
                star.localScale = Vector3.one * Mathf.Clamp01(1 - Mathf.Abs(t - .65f) * 4);
                star.localRotation = Quaternion.Euler(0, -90 * a.Side, t * 120);
            };
        }

        Action<SimActor> Bale(Transform node)
        {
            var bale = Part(node, "Runaway bale", () =>
            {
                Tube(Gold, 0, 0, 0, 2.35f, 2.25f, 90);
                for (int j = 0; j < 24; j++)
                {
                    float a = j * 15;
                    Box(j % 3 == 0 ? 0xed8d12 : 0xffd752, 0, 1.166f * Mathf.Cos(a / Rad), 1.166f * Mathf.Sin(a / Rad),
                        2.24f, .124f, .296f, 0, a);
                }
                foreach (int s in Sides)
                {
                    Tube(Cocoa, s * .68f, 0, 0, 2.5f, .139f, 90);
                    for (int n = 0; n < 5; n++) Tube(n % 2 == 0 ? 0xda7621 : Gold, s * (1.132f + .017f * n), 0, 0,
                        2.04f - .39f * n, .025f, 90);
                }
            });
            // Large round roadside bale. Kart items use a separate scale.
            bale.localScale = Vector3.one * SimRace.BaleRadius / 1.25f;
            return a =>
            {
                bale.localPosition = new Vector3(0, SimRace.BaleRadius + .125f * Mathf.Abs(Mathf.Sin(a.Pose * 9)), 0);
                bale.localRotation = Quaternion.Euler(a.Pose * 306 * 1.8f / SimRace.BaleRadius, 0, 0);
            };
        }

        Action<SimActor> Ghost(Transform node)
        {
            const int mist = 0x8fffea;
            var body = Part(node, "Fountain ghost", () =>
            {
                Oval(mist, 0, 0, 0, 2.08f, 2.53f, 2);
                for (int j = 0; j < 9; j++)
                    Oval(j % 2 == 0 ? mist : 0x65eedc, Mathf.Cos(j * .698f) * .746f, -.77f, Mathf.Sin(j * .698f) * .74f,
                        .62f, 1.17f, .62f);
                foreach (int s in Sides)
                {
                    Oval(Ink, s * .32f, .18f, -.947f, .32f, .53f, .25f);
                    Oval(Milk, s * .32f - .044f, .289f, -1.057f, .112f, .141f, .08f);
                    Oval(0x45cae3, s * .635f, -.118f, -.798f, .29f, .15f, .083f);
                }
                Oval(Ink, 0, -.35f, -.965f, .43f, .55f, .21f);
            });
            var arms = new Transform[2];
            for (int i = 0; i < 2; i++)
                arms[i] = Part(body, "Spectral sleeve", () => Oval(mist, 0, .44f, 0, .62f, 1.34f, .61f), Sides[i] * .89f, -.23f, 0);
            return a =>
            {
                float glance = LookAtField(race,node,out float near);
                body.localPosition = new Vector3(0, 1.56f + .38f * Mathf.Sin(a.Pose * 4) + .67f*near, 0);
                body.localRotation = Quaternion.Euler(-19*near, -90 * a.Side + Mathf.Sin(a.Pose * 4) * 15 + 14*glance, Mathf.Cos(a.Pose * 5) * 8);
                body.localScale = new Vector3(1-.17f*near,1+.24f*near,1);
                for (int i = 0; i < 2; i++)
                    arms[i].localRotation = Quaternion.Euler(-25, 0, -Sides[i] * (54 + Mathf.Sin(a.Pose * 8 + i) * 33));
            };
        }

        Action<SimActor> Bird(Transform node, int type, int index)
        {
            bool farm = type >= 15, guinea = type == 16, goose = type == 6, hen = type == 15;
            int feathers = goose || hen ? Milk : guinea ? 0x455269 : 0x9398c2;
            int wing = goose ? 0x896042 : hen ? 0xbb6430 : 0x434b6b;
            string name = goose ? "Goose" : hen ? "Hen" : guinea ? "Guinea" : "Pigeon";
            int count = farm ? 1 : 3;
            var bodies = new Transform[count];
            var wings = new Transform[count * 2];
            for (int i = 0; i < count; i++)
            {
                var body = bodies[i] = Part(node, name, () =>
                {
                    float h = goose ? 1.64f : 1.18f;
                    int neck = goose ? Ink : guinea ? 0x7abfff : hen ? 0xd98842 : 0x297b7d;
                    Oval(feathers, 0, .61f, 0, .96f, .97f, 1.55f);
                    Oval(wing, 0, .73f, -.64f, .63f, .37f, .9f, 0, 31);
                    Tube(neck, 0, (.7f + h) * .5f, .47f, .368f, h - .62f, 0, 8);
                    Oval(guinea ? 0x86d4ec : hen ? Milk : Ink, 0, h, .56f, .71f, .71f, .74f);
                    Oval(Gold, 0, h - .05f, .947f, .38f, .18f, .53f);
                    if (hen || guinea)
                    {
                        if (hen)
                            for (int l = -1; l <= 1; l++) Oval(Red, 0, h + .395f, .5f + l * .16f, .15f, .28f, .22f);
                        else Tube(0xc47736, 0, h + .4f, .5f, .28f, .23f, 0, 11, .84f);
                        Oval(Red, 0, h - .21f, .89f, .135f, .29f, .126f);
                    }
                    foreach (int s in Sides)
                    {
                        Oval(Milk, .28f * s, h + .043f, .756f, .19f, .23f, .19f);
                        Oval(Ink, .336f * s, h + .047f, .804f, .119f, .16f, .124f);
                        Tube(Gold, s * .17f, .21f, 0, .107f, .333f);
                        Oval(Gold, s * .17f, .061f, .079f, .248f, .125f, .42f);
                    }
                }, (i - 1) * .94f, 0, (i - 1) * 1.35f);
                if (farm)
                {
                    body.localPosition = Vector3.zero;
                    body.localScale = Vector3.one * .79f;
                }
                for (int k = 0; k < 2; k++)
                {
                    var w = Part(body, name + " wing", () =>
                    {
                        Oval(wing, 0, .42f, -.19f, .25f, 1.15f, 1.08f);
                        for (int j = 0; j < 3; j++)
                            Oval(wing, 0, .91f - j * .09f, -.09f - j * .3f, .19f, .64f, .31f, 0, -16);
                        if (guinea)
                            for (int m = 0; m < 6; m++) Oval(Milk, 0, .237f + m % 2 * .31f, .075f - m / 2 * .26f, .258f, .08f, .08f);
                    }, Sides[k] * .36f, .73f, 0);
                    wings[2 * i + k] = w;
                }
            }
            return a =>
            {
                float lift = farm ? Mathf.Clamp01(a.Y - race.Sample(a.Distance).Y) : .85f;
                for (int i = 0; i < count; i++)
                {
                    float beat = a.Pose * (farm ? 17 : 10) + i * 2.3f + index, flap = Mathf.Sin(beat);
                    var body = bodies[i];
                    Vector3 p = body.localPosition;
                    p.y = .112f * Mathf.Abs(flap);
                    body.localPosition = p;
                    body.localRotation = Quaternion.Euler(flap * 7, 0, 4 * Mathf.Cos(beat));
                    float sweep = Mathf.Lerp(158, 85 + flap * 58, lift);
                    for (int k = 0; k < 2; k++)
                        wings[2 * i + k].localRotation = Quaternion.Euler(0, 0, -sweep * Sides[k]);
                }
            };
        }

        void LabFace()
        {
            Oval(Fur, 0, .05f, 0, 1.11f, 1.025f, 1.032f);
            Oval(Cocoa, 0, -.104f, .19f, .997f, .71f, .787f);
            Oval(Ink, 0, -.237f, .431f, .634f, .389f, .569f, 0, -11);
            Oval(Cocoa, 0, -.36f, .42f, .57f, .243f, .49f);
            foreach (int s in Sides)
            {
                Oval(Milk, s * .245f, .147f, .395f, .304f, .367f, .221f);
                Oval(Ink, s * .242f, .145f, .476f, .216f, .299f, .14f);
                Oval(Milk, s * .243f - .031f, .212f, .536f, .079f, .084f, .04f);
                Oval(0xc97d42, s * .263f, .362f, .329f, .248f, .085f, .11f, -s * 12);
                Oval(0xb96738, s * .15f, -.091f, .545f, .489f, .35f, .42f);
                for (int j = 0; j < 3; j++)
                    Oval(Cocoa, s * (.192f + j * .054f), -.087f - .052f * (j % 2), .732f - .006f * j, .035f, .033f, .041f);
            }
            Oval(Ink, 0, .041f, .723f, .44f, .255f, .25f);
            Oval(Chrome, -.061f, .101f, .817f, .12f, .028f, .033f);
        }

        void BisonFace()
        {
            Oval(0x502b24, 0, .02f, 0, 1.82f, 1.89f, 1.83f);
            Oval(0x935849, 0, -.35f, .69f, 1.14f, .739f, 1.06f);
            foreach (int s in Sides)
            {
                Oval(Ink, .234f * s, -.33f, 1.18f, .155f, .168f, .14f);
                Oval(Milk, .548f * s, .096f, .645f, .391f, .38f, .367f);
                Oval(Ink, .551f * s, .079f, .747f, .262f, .25f, .248f);
                Oval(Cocoa, .517f * s, .286f, .714f, .503f, .168f, .372f, s * 27);
                Oval(Milk, .849f * s, .409f, .012f, .827f, .464f, .53f);
                Tube(Milk, 1.052f * s, .799f, .013f, .446f, .849f, -s * 19, 0, .94f);
            }
            for (int j = -1; j <= 1; j++) Oval(0x4c2924, .224f * j, -.855f, .302f, .429f, .828f, .524f);
        }

        Action<SimActor> Runner(Transform node, bool dog)
        {
            string name = dog ? "Zelda" : "Bison";
            float height = dog ? 1.021f : 1.506f;
            var body = Part(node, name, () =>
            {
                if (dog)
                {
                    Oval(Fur, 0, 0, 0, .824f, .831f, 1.95f, 0, 5);
                    Oval(Fur, 0, -.025f, .47f, .91f, 1.01f, 1.02f);
                    Oval(Fur, 0, .257f, .684f, .75f, 1.14f, .703f, 0, 28);
                    Tube(0x075769, 0, .238f, .708f, .858f, .265f, 0, 31);
                    Tube(Teal, 0, .238f, .708f, .881f, .188f, 0, 31);
                    Tube(Gold, 0, -.197f, 1.113f, .27f, .069f, 0, 90);
                }
                else
                {
                    Oval(0x844128, 0, 0, -.31f, 1.62f, 1.96f, 2.81f);
                    Oval(0x512b24, 0, .428f, .506f, 1.94f, 2.49f, 2.18f);
                }
            });
            var head = Part(body, name + " face", () => { if (dog) LabFace(); else BisonFace(); },
                0, dog ? .55f : .245f, dog ? .97f : 1.38f);
            var tail = Part(body, name + " tail", () =>
            {
                if (dog)
                {
                    Oval(Fur, 0, .158f, -.376f, .181f, .207f, .937f, 0, 22);
                    Oval(Cocoa, 0, .407f, -.846f, .134f, .168f, .474f, 0, 41);
                }
                else
                {
                    Tube(Cocoa, 0, -.389f, 0, .129f, .914f);
                    Oval(Ink, 0, -.879f, 0, .254f, .486f, .271f);
                }
            }, 0, .103f, dog ? -.825f : -1.68f);
            Transform[] ears = new Transform[2];
            Transform tongue = null;
            if (dog)
            {
                for (int j = 0; j < 2; j++)
                    ears[j] = Part(head, "Retriever ear", () => Oval(Cocoa, 0, -.26f, 0, .32f, .71f, .531f),
                        Sides[j] * .494f, .216f, 0);
                tongue = Part(head, "Tongue", () => Oval(0xfb7187, 0, -.123f, .04f, .239f, .366f, .156f), 0, -.219f, .659f);
                zeldaTag = Part(node, "Zelda nameplate", () =>
                {
                    Box(Gold, 0, 0, 0, 2.071f, .711f, .157f);
                    foreach (int s in Sides)
                        foreach (int j in Sides) Oval(Gold, s * 1.056f, j * .276f, 0, .56f, .55f, .157f);
                    Label("ZELDA", Ink, 0, -.091f, 1.795f, .445f);
                }, 0, 2.794f, 0);
                zeldaTag.localRotation = Quaternion.Euler(0, 180, 0);
            }
            // Two rigid parts per leg. The lifted paw follows the swing while
            // the elbow and hock fold in opposite directions.
            Transform[] upper = new Transform[4], lower = new Transform[4];
            float half = (height - .113f) * .5f;
            for (int i = 0; i < 4; i++)
            {
                upper[i] = Part(body, name + " upper", () =>
                {
                    Tube(dog ? Fur : Cocoa, 0, -half / 2, 0, dog ? .289f : .577f, half + .138f, 0, 0, .03f);
                    Oval(dog ? Fur : Cocoa, 0, 0, 0, dog ? .343f : .683f, half + .185f, dog ? .47f : .816f);
                }, Sides[i % 2] * (dog ? .253f : .538f), 0, i < 2 ? (dog ? .559f : .915f) : (dog ? -.54f : -1.12f));
                lower[i] = Part(upper[i], name + " lower", () =>
                {
                    Tube(dog ? Fur : Cocoa, 0, -half / 2, 0, dog ? .173f : .381f, half + .095f);
                    Oval(dog ? Fur : Ink, 0, -half, .055f, dog ? .218f : .497f, dog ? .235f : .327f, dog ? .35f : .571f);
                }, 0, -half, 0);
            }
            return a =>
            {
                float t = a.Pose, phase = t * (dog ? 15.59f : 9.41f);
                float beat = Mathf.Sin(phase);
                body.localPosition = new Vector3(0, height - .061f * Mathf.Cos(2 * phase), 0);
                body.localRotation = Quaternion.Euler(beat * 5, 0, 0);
                head.localRotation = Quaternion.Euler(-beat * 5, Mathf.Sin(t * 2) * 8, Mathf.Sin(t * 2.43f) * 5);
                tail.localRotation = Quaternion.Euler(beat * 9, Mathf.Sin(t * 13) * 34, dog ? 0 : 22 * beat);
                if (dog)
                {
                    tongue.localRotation = Quaternion.Euler(beat * 11, 0, Mathf.Cos(phase) * 8);
                    for (int j = 0; j < 2; j++)
                        ears[j].localRotation = Quaternion.Euler(11 + Mathf.Cos(phase) * 14, 0, Sides[j] * (17 + beat * 11));
                }
                for (int i = 0; i < 4; i++)
                {
                    float step = phase + Sides[i % 2] * (dog ? .48f : 1.57f) + (i < 2 ? 0 : Mathf.PI);
                    float lift = Mathf.Max(0, Mathf.Cos(step));
                    float bend = (i < 2 ? -1 : 1) * (11 + lift * (dog ? 64 : 38));
                    upper[i].localRotation = Quaternion.Euler(Mathf.Sin(step) * (dog ? 35 : 24) - bend * .5f, 0, 0);
                    lower[i].localRotation = Quaternion.Euler(bend, 0, 0);
                }
            };
        }

        // Find a passer-by independently of the camera. Everyone in split
        // screen sees the same glance and duck as the nearest kart goes by.
        internal static float LookAtField(SimRace sim, Transform person, out float flinch, float x = 0)
        {
            person.GetPositionAndRotation(out var origin,out var rotation);
            if (x != 0) origin += (rotation*Vector3.right)*x;
            Vector3 target = Vector3.zero;
            float best = 34 * 34;
            foreach (var k in sim.Karts)
            {
                Vector3 delta = new Vector3(k.X,k.Y,k.Z) - origin;
                float distance = delta.sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                target = delta;
            }
            if (best == 34 * 34) { flinch = 0; return 0; }
            float gap = Mathf.Sqrt(best);
            flinch = Mathf.SmoothStep(1, 0, (gap - 2) / 7);
            var local = Quaternion.Inverse(rotation) * target;
            return Mathf.Clamp(local.x / Mathf.Max(3, Mathf.Abs(local.z)), -1, 1)
                * Mathf.SmoothStep(1, 0, (gap - 20) / 14);
        }

        // While waiting, line up along the shoulder. Unfold into the actual
        // obstacle width as the simulation moves the formation across the road.
        static float FormationProgress(SimActor a)
        {
            // Match SimRace.PicketLine's entry, hold and departure.
            if (!a.Active) return 0;
            float entry = Mathf.Clamp01(Mathf.Min(a.Pose, 5.8f - a.Pose) / 1.2f);
            return a.Startled ? entry * (1-a.Retreat.Spread) : entry;
        }

        // Normally the picket moves as a single formation. Once the banner
        // drops, give every marcher a different start, pace and clear refuge.
        // The shared simulation still controls when the crossing is clear.
        struct Escape
        {
            internal float signal;
            internal CrowdRetreat route;
        }
        void BreakFormation(SimActor a,Transform body,ref Escape escape,int index,float offset)
        {
            if(!a.Startled) { escape=default; return; }
            ref CrowdRetreat path=ref escape.route;
            if(!path.Active || escape.signal!=a.Retreat.Start)
            {
                Vector3 pos=body.position;
                var at=new SimPose{X=pos.x,Y=pos.y,Z=pos.z};
                var shoulder=race.Sample(a.Home+offset*a.Side, a.Side*(SimRace.Pavement+1.85f));
                float seed=a.Home+index*3.43f;
                escape.signal=a.Retreat.Start;
                path=default;
                race.Scatter(ref path,at,shoulder,shoulder.Yaw+a.Side*Mathf.PI*.5f,seed);
                path.Start=escape.signal+.083f*Mathf.Sin(seed*3);
                path.Duration*=.83f+.16f*Mathf.Cos(seed*2.4f);
            }
            path.Until=a.Retreat.Until;
            var p=race.RetreatPose(ref path);
            float stride=Mathf.Abs(Mathf.Sin(race.Time*17+1.7f*index));
            body.position=new Vector3(p.X,p.Y+.18f*stride*path.Run,p.Z);
            if(path.Run>0)body.rotation=Quaternion.Slerp(body.rotation,
                Quaternion.Euler(15,path.Facing*Rad,6*Mathf.Sin(race.Time*13+index)),Mathf.Clamp01(1.45f*path.Run));
        }

        static float CrossingStride(SimActor a, out float across)
        {
            if (a.Startled) { across = 0; return a.Retreat.Run; }
            float u = FormationProgress(a);
            float speed = 4*u*(1-u);
            across = a.Side * speed * (a.Pose < 1.2f ? 1 : -1);
            return speed;
        }

        static void MarchStep(Transform leg, int side, float phase, float running, float across)
        {
            float stride = Mathf.Sin(phase) * side;
            float lift = Mathf.Max(0, Mathf.Cos(phase) * side);
            leg.localRotation = Quaternion.Euler(-stride * (15 + 22*running), 0,
                side * 5 + stride * across * 24);
            leg.localScale = new Vector3(1, 1 - lift * (.18f + .13f*running), 1);
        }

        int drawnTick = int.MinValue;
        public void Draw(SimRace sim, SimKart[] local)
        {
            // Crossing poses, glances and visibility all use physics positions.
            if (sim.Tick == drawnTick) return;
            drawnTick = sim.Tick;
            if (course == 8) DrawFlightLine(sim, local);
            for (int i = 0; i < views.Length; i++)
            {
                var view = views[i];
                if (view == null) continue;
                var a = sim.Actors[i];
                bool formation = a.Type == 0 || a.Type == SimActor.Picket;
                bool waiting = !a.Active && (formation || a.Type == SimActor.March);
                // Sharon alternates shoulders. The NY marchers walk all
                // the way across and wait there before crossing back.
                if (waiting && a.Type == 0 && sim.Time - a.Start < 8) waiting = false;
                int side = waiting && a.Type == 0 ? -a.Side : a.Side;
                // The staging station is fixed. Only the shoulder can change.
                if (waiting && view.stageSide != side)
                {
                    var p = sim.Sample(a.Home, side * (SimRace.Pavement + (formation ? 1.8f : 2.5f)));
                    view.stage = new Vector3(p.X, p.Y, p.Z);
                    view.stageSide = side;
                }
                var origin = waiting ? view.stage : new Vector3(a.X, a.Y, a.Z);
                bool show = false;
                if (a.Active || waiting)
                    foreach (var kart in local)
                    {
                        float dx = kart.X - origin.x, dz = kart.Z - origin.z;
                        if (dx * dx + dz * dz < 155 * 155) { show = true; break; }
                    }
                if (view.visible != show) view.root.gameObject.SetActive(show);
                bool spill = show && a.Spill > 0 && view.spill;
                if (view.spilling != spill) view.spill.gameObject.SetActive(spill);
                view.visible = show;
                view.spilling = spill;
                if (!show) continue;
                var road = sim.Sample(a.Distance);
                var tilt = Quaternion.Euler(road.Pitch * Rad, road.Yaw * Rad, road.Roll * Rad);
                if (spill)
                {
                    view.spill.SetPositionAndRotation(new Vector3(road.X, road.Y + .064f, road.Z), tilt);
                    view.spill.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(a.Spill, 2.5f - a.Spill) * 8);
                }
                // Bank a crossing vehicle with the road underneath it, even
                // when its heading is perpendicular to the uphill direction.
                float heading = waiting ? side * 90 : (a.Yaw - road.Yaw) * Rad;
                if (formation)
                    heading = 180 + side*89*Mathf.SmoothStep(1, 0, FormationProgress(a));
                else if (a.Startled)
                    heading = Mathf.LerpAngle(heading, (a.Retreat.Facing-road.Yaw)*Rad, a.Retreat.Run);
                view.root.SetPositionAndRotation(origin, tilt * Quaternion.Euler(0,heading,0));
                if (a.Type == 14)
                {
                    float gap = sim.Length;
                    foreach (var kart in local)
                        if (kart.Cut < 0) gap = Mathf.Min(gap, sim.Wrap(a.Distance - kart.Distance));
                    float scale = Mathf.Clamp01(Mathf.Min(gap - 4, 55 - gap) / 6);
                    zeldaTag.gameObject.SetActive(scale > 0);
                    zeldaTag.localScale = Vector3.one * (scale * (.9f + gap * .014f));
                }
                view.animate(a);
            }
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            foreach (var mesh in library.Values) Object.Destroy(mesh);
            library.Clear();
            Object.Destroy(paint);
            Object.Destroy(colors);
        }
    }
}
