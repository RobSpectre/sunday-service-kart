using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class KartArtInstance
    {
        Mesh[] originalWheels;
        MeshFilter[] rims;
        Mesh fittedTire, wingMesh;
        MeshFilter spoiler;
        int tireStyle, wingStyle;
        float tireRadius = 1, springTravel = 1, rideHeight, trackWidth;

        // All vehicle archives have four animated wheel joints. Replace only
        // their mesh filters, preserving steering, shadows and brake effects.
        // Stock meshes and the paint are owned by the archive, not the kit.
        internal void Fit(int vehicle, SimSetup setup)
        {
            if (count == 0) return;
            if (tireStyle != setup.Tires) FitTires(vehicle, setup.Tires);
            if (wingStyle != setup.Wing) FitWing(vehicle, setup.Wing);

            // Move the seat and fixed body panels in model space. The outer
            // transform stays free for a parked car, podium or garage camera.
            float height = setup.Suspension == 1 ? -.086f : setup.Suspension == 2 ? .146f : 0;
            springTravel = setup.Suspension == 1 ? .61f : setup.Suspension == 2 ? 1.29f : 1;
            if (rideHeight == height) return;
            foreach (Transform part in transform)
            {
                if (part.name == "seat" || (part.TryGetComponent<MeshRenderer>(out var paint) &&
                    paint.sharedMaterial.IsKeywordEnabled("KART_FINISH")))
                    part.localPosition += Vector3.up * (height - rideHeight);
            }
            rideHeight = height;
        }

        Vector3 WheelRest(int i)
        {
            var p = axles[i];
            p.y *= tireRadius;
            p.x += Mathf.Sign(p.x) * trackWidth;
            return p;
        }

        void FitTires(int vehicle, int style)
        {
            if (originalWheels == null)
            {
                originalWheels = new Mesh[count];
                rims = new MeshFilter[count];
                for (int i = 0; i < count; i++)
                {
                    rims[i] = wheels[i].GetComponentInChildren<MeshFilter>(true);
                    originalWheels[i] = rims[i].sharedMesh;
                }
            }
            tireStyle = style;
            tireRadius = style == 1 ? .967f : style == 2 ? 1.063f : 1;
            trackWidth = style == 1 ? .053f : style == 2 ? .073f : 0;
            if (fittedTire) Destroy(fittedTire);
            fittedTire = style == 0 ? null : new Kit().Tire(style == 2);
            for (int i = 0; i < count; i++)
            {
                var hub = WheelRest(i);
                wheels[i].localPosition = hub;
                var rim = rims[i];
                rim.sharedMesh = fittedTire ? fittedTire : originalWheels[i];
                float halfWidth = style == 1 ? .235f : .219f;
                if (vehicle == 0 && hub.z > 0) halfWidth += .039f;
                rim.transform.localScale = fittedTire ? new Vector3(halfWidth, hub.y, hub.y) : Vector3.one;
                rim.transform.localRotation = fittedTire && hub.x < 0
                    ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            }
        }

        void FitWing(int vehicle, int style)
        {
            wingStyle = style;
            if (!spoiler)
            {
                var node = new GameObject("Rear wing") { layer = gameObject.layer };
                node.transform.SetParent(transform, false);
                node.transform.localPosition = Vector3.up * rideHeight;
                spoiler = node.AddComponent<MeshFilter>();
                var renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = wheels[0].GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                AddCoat(renderer);
            }
            if (wingMesh) Destroy(wingMesh);
            wingMesh = style == 0 ? null : new Kit().Wing(vehicle, style == 2);
            spoiler.sharedMesh = wingMesh;
            spoiler.gameObject.SetActive(style != 0);
        }

        // One vertex-coloured mesh for all four tyres, one for the entire
        // spoiler assembly. No extra materials or per-frame mesh generation.
        sealed class Kit
        {
            const int Carbon = 0x1c2335, Rubber = 0x151925, Edge = 0x303a4b;
            const int Alloy = 0xb9cedd, White = 0xf2f8ff, Gold = 0xffbc28;
            const float Tau = Mathf.PI * 2;
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> indices = new List<int>();
            static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);

            void Vertex(int color, Vector3 p, Vector3 normal)
            {
                points.Add(p);
                normals.Add(normal);
                colors.Add(new Color32((byte)(color>>16), (byte)(color>>8), (byte)color, 255));
            }

            void Face(int a, int b, int c)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
            }

            void Panel(int color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = points.Count;
                Vector3 n = Vector3.Cross(b-a, d-a).normalized;
                Vertex(color,a,n); Vertex(color,b,n); Vertex(color,c,n); Vertex(color,d,n);
                Face(i,i+1,i+2); Face(i,i+2,i+3);
            }

            void Block(int color, Vector3 p, Vector3 size, Quaternion rotation)
            {
                Vector3 x = rotation * Vector3.right * (.5f*size.x);
                Vector3 y = rotation * Vector3.up * (.5f*size.y);
                Vector3 z = rotation * Vector3.forward * (.5f*size.z);
                Vector3 a = p-x-y, b = p+x-y, c = p+x+y, d = p-x+y;
                Panel(color,a+z,b+z,c+z,d+z); Panel(color,b-z,a-z,d-z,c-z);
                Panel(color,b+z,b-z,c-z,c+z); Panel(color,a-z,a+z,d+z,d-z);
                Panel(color,d+z,c+z,c-z,d-z); Panel(color,a-z,b-z,b+z,a+z);
            }

            Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                mesh.UploadMeshData(true);
                return mesh;
            }

            // Revolve a section around the rolling axis. Axial positions are
            // fractions of tyre half-width, radial positions of tyre radius.
            void Section(int color, float x, float r, float x1, float r1, int steps = 48)
            {
                int first = points.Count;
                for (int i = 0; i < steps; i++)
                {
                    float angle = i*Tau/steps;
                    Vector3 radial = V(0, Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector3 n = (radial*(x1-x) + Vector3.right*(r-r1)).normalized;
                    Vertex(color, Vector3.right*x + radial*r, n);
                    Vertex(color, Vector3.right*x1 + radial*r1, n);
                    int a = first + 2*i, b = first + 2*((i+1)%steps);
                    if (r > 0) Face(a,b,a+1);
                    if (r1 > 0) Face(a+1,b,b+1);
                }
            }

            internal Mesh Tire(bool rally)
            {
                int accent = rally ? 0xff7823 : Gold;
                float rim = rally ? .59f : .716f;
                float tread = rally ? .929f : 1;
                Section(Carbon, -.92f, 0, -.92f, .82f);
                Section(Rubber, -.92f,.82f, -.871f,tread-.03f);
                Section(Edge, -.871f,tread-.03f, -.76f,tread);
                Section(Rubber, -.76f,tread, .61f,tread);
                Section(rally ? Rubber : accent, .61f,tread, .68f,tread);
                Section(Rubber, .68f,tread, .804f,tread);
                Section(Edge, .804f,tread, .949f,tread-.034f);
                Section(Rubber, .949f,tread-.034f, 1,.86f);
                Section(rally ? Edge : Gold, 1,.86f, 1,.824f);
                Section(Rubber, 1,.824f, .98f,rim+.045f);
                Section(Alloy, .98f,rim+.045f, 1.011f,rim);
                Section(rally ? accent : Carbon, 1.011f,rim, 1.011f,rim-.052f);
                Section(Edge, 1.011f,rim-.052f, .857f,rim-.071f);
                Section(0x0c1420, .857f,rim-.071f, .856f,0);
                Section(0x576579, .89f,.187f, .89f,.435f);
                Section(Carbon, .89f,.435f, .896f,.214f);

                if (rally)
                {
                    // Interleaved centre blocks and shoulder lugs.
                    for (int i = 0; i < 22; i++)
                    {
                        var turn = Quaternion.Euler(i*360f/22,0,0);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var angle = turn * Quaternion.Euler(0,side*13,0);
                            Block(Edge,turn*V(side*.251f,.949f,.037f),V(.489f,.094f,.169f),angle);
                            Block(0x242c38,turn*V(side*.71f,.929f,-.06f),V(.448f,.127f,.174f),angle);
                        }
                    }
                }
                int spokes = rally ? 8 : 5;
                for (int i = 0; i < spokes; i++)
                {
                    var turn = Quaternion.Euler(360f*i/spokes,0,0);
                    if (rally)
                    {
                        Block(White,turn*V(.984f,.341f,0),V(.128f,.401f,.097f),turn);
                        Block(Carbon,turn*V(1.055f,.42f,0),V(.026f,.108f,.039f),turn);
                    }
                    else
                    {
                        for (int side = -1; side <= 1; side += 2)
                            Block(Alloy, turn*V(.957f,.398f,side*.059f),V(.121f,.51f,.057f),
                                turn*Quaternion.Euler(side*12,0,0));
                    }
                    Block(Alloy,turn*V(1.057f,.159f,0),V(.055f,.04f,.039f),turn);
                    Block(rally ? White : Gold,turn*V(1.005f,.766f,0),V(.023f,.062f,.119f),turn);
                }
                Section(Carbon,.89f,.242f,1.05f,.201f,32);
                Section(Edge,1.05f,.201f,1.05f,.104f,32);
                Section(accent,1.05f,.104f,1.079f,.082f,32);
                Section(Alloy,1.079f,.082f,1.079f,0,32);
                return Finish(rally ? "Rally tread" : "Circuit slick");
            }

            // Each mount is built against the actual deck or roof of its
            // vehicle. X is half the bracket spacing, Z points forward.
            static readonly Vector3[] Foot = new Vector3[SimRace.VehicleCount] {
                V(.422f,2.046f,-1.13f), V(.46f,1.601f,-1.361f), V(.46f,.991f,-1.52f),
                V(.477f,1.112f,-1.528f), V(.336f,1.423f,-1.47f), V(.489f,1.754f,-1.494f),
                V(.443f,1.538f,-1.797f), V(.451f,1.78f,-1.515f), V(.473f,.95f,-1.785f),
                V(.443f,.946f,-1.603f), V(.482f,1.12f,-1.929f), V(.54f,1.538f,-1.957f),
                V(.465f,1.384f,-1.772f), V(.499f,1.52f,-1.935f), V(.504f,1.68f,-1.777f),
                V(.512f,1.455f,-1.93f), V(.46f,1.535f,-1.807f), V(.49f,1.478f,-1.886f),
                V(.45f,.995f,-1.779f), V(.49f,.996f,-1.91f),
                V(.504f,1.164f,-1.944f), V(.47f,1.356f,-1.808f),
                V(.55f,1.9f,-1.76f), V(.47f,.976f,-1.802f), V(.49f,1.038f,-1.877f)
            };
            static readonly int[] Accent = new int[SimRace.VehicleCount] {
                0xf43b2f, 0x36dcca, 0xff4632, 0x48dbe7, 0x2783ff, 0xbe89ff, 0xff972c,
                0x3678ff, 0xff3356, 0xffac0d, 0x38d7ec, 0xff246e, 0xff4328, 0xf4e534, 0xf43528, 0xff5924,
                0x0ce1ca, 0xffcc28, 0xff642a, 0xe92f25, 0xffb024, 0x1665eb,
                0xffb128, 0x9558ef, 0xeeb960
            };

            // Taper both ends of a cambered foil with a contrasting lip.
            void Foil(float height, float rear, float halfSpan, float chord, int accent)
            {
                const int slices = 20;
                for (int i=0; i<slices; i++)
                {
                    float a = 2f*i/slices-1, b = 2f*(i+1)/slices-1;
                    Vector3 start = V(a*halfSpan,height+.053f*a*a,rear-.092f*a*a);
                    Vector3 end = V(b*halfSpan,height+.053f*b*b,rear-.092f*b*b);
                    float x = chord*(1-.18f*a*a), y = chord*(1-.18f*b*b);
                    Vector3 p = start+V(0,.031f,-x*.5f), q = end+V(0,.031f,-y*.5f);
                    Vector3 m = start+V(0,.045f,.083f*x), n = end+V(0,.045f,.083f*y);
                    Vector3 f = start+V(0,-.009f,.5f*x), g = end+V(0,-.009f,.5f*y);
                    Vector3 r = p-Vector3.up*.064f, s = q-Vector3.up*.064f;
                    Panel(Carbon,p,m,n,q); Panel(Edge,m,f,g,n);
                    Panel(accent,q,s,r,p);
                    Panel(Carbon,r,s,g,f);
                }
            }

            internal Mesh Wing(int vehicle, bool high)
            {
                var foot = Foot[vehicle];
                int accent = Accent[vehicle];
                bool shepard = vehicle == 4;
                float span = (high ? 1.237f : 1.062f) + (vehicle == 6 || shepard ? .109f : 0);
                float z = foot.z - (shepard ? .746f : .335f);
                float y = foot.y + (high ? .577f : .239f) + (shepard || vehicle == 6 ? .116f : 0);
                Foil(y,z,span,high ? .437f : .334f,accent);
                if (high) Foil(y+.154f,z-.147f,span,.221f,Alloy);
                for (int side = -1; side <= 1; side += 2)
                {
                    var basePoint = V(foot.x*side,foot.y,foot.z);
                    var top = V(foot.x*side,y,z);
                    Block(Edge,basePoint,V(.173f,.066f,.218f),Quaternion.identity);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Vector3 anchor = basePoint+V(0,0,.073f*j);
                        Vector3 direction = top+V(0,-.016f,.096f*j)-anchor;
                        var tilt = Quaternion.LookRotation(direction,Vector3.up);
                        Block(j < 0 ? Carbon : Alloy,anchor+direction*.5f,
                            V(.061f,.049f,direction.magnitude),tilt);
                        Block(accent,anchor+V(0,.036f,0),V(.098f,.022f,.038f),Quaternion.identity);
                    }
                    // Canted end plates and an inset slash on the outboard face.
                    var fin = V(side*span,y+(high ? .113f : .04f),z-.113f);
                    var rake = Quaternion.Euler(13,0,-side*6);
                    var size = V(.062f,high ? .391f : .203f,high ? .528f : .411f);
                    Block(Carbon,fin,size,rake);
                    Block(accent,fin+rake*V(0,0,-size.z*.49f),V(.073f,size.y,.031f),rake);
                    Block(accent,fin+rake*V(side*.034f,0,.031f),
                        V(.022f,size.y*.52f,size.z*.168f),rake*Quaternion.Euler(32,0,0));
                    Block(White,fin+rake*V(side*.035f,-.007f,-.077f),
                        V(.022f,size.y*.42f,size.z*.073f),rake*Quaternion.Euler(32,0,0));
                }
                return Finish(high ? "High rear wing" : "Sport rear wing");
            }
        }
    }
}
