using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // The biplane and the gyrocopter from aircraft-models.js. The archives
    // hold X reflected like the karts, so +Z is the nose and +X the right.
    public static partial class KartArt
    {
        const string PilotPaint = " tint";
        static bool Racer(string key) => key.StartsWith("driver", StringComparison.Ordinal) ||
            key.StartsWith("vehicle", StringComparison.Ordinal) ||
            key.StartsWith("aircraft", StringComparison.Ordinal) && !Editable(key);

        // Distant aircraft take the pilot's colour and airfields follow the
        // ground, so these small meshes stay readable.
        static bool Editable(string key) => key.EndsWith("-far", StringComparison.Ordinal) ||
            key.StartsWith("airfield", StringComparison.Ordinal);

        internal static bool TakesPaint(Material material) =>
            material.name.IndexOf(PilotPaint, StringComparison.Ordinal) > 0;

        internal static GameObject Aircraft(int kind, bool light) => Load("aircraft" + kind, light);
        internal static GameObject DistantAircraft(int kind) => Load("aircraft" + kind + "-far");
        internal static GameObject Airfield(int kind, bool light) => Load("airfield" + kind, light);
        internal static GameObject DistantAirfield(int kind) => Load("airfield" + kind + "-far");
        internal static GameObject Parachute(bool light) => Load("parachute0", light);
    }

    public sealed partial class KartArtInstance
    {
        // Under the parachute: both hands on the lines, legs dangling. For a
        // runner whose SetRider is on foot.
        internal void HangPose(float time)
        {
            var d = driver;
            d.staged = true;
            d.transform.SetLocalPositionAndRotation(Vector3.up * 1.957f, Quaternion.identity);
            d.head.localRotation = Quaternion.Euler(12 + 3 * Mathf.Sin(time * 2), 14 * Mathf.Sin(time * .8f), 0);
            void Hang(Limb limb, float side)
            {
                limb.thigh.gameObject.SetActive(true);
                float kick = Mathf.Sin(time * 3.1f + side * 1.4f);
                limb.Reach(1, new Vector3(-30 + 17 * kick, 0, 0), 34 - 12 * kick, 10, new Vector3(-62 + 4 * Mathf.Sin(time * 2.3f + side), 15 * side, 0), -22);
            }
            Hang(d.left, -1);
            Hang(d.right, 1);
        }
    }

    // Parts that every aircraft view shares.
    static class AircraftParts
    {
        internal static readonly int Tint = Shader.PropertyToID("_Color"), Solid = Shader.PropertyToID("_Solid");
        static MaterialPropertyBlock block;

        internal static void Paint(Renderer renderer, Color color)
        {
            block = block ?? new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor(Tint, color);
            block.SetFloat(Solid, 1);
            renderer.SetPropertyBlock(block);
        }

        internal static void Fade(Renderer renderer, float alpha)
        {
            block = block ?? new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor(Tint, new Color(1, 1, 1, alpha));
            renderer.SetPropertyBlock(block);
        }

        internal static MeshRenderer Draw(Transform parent, string name, Mesh mesh, Material material, bool shadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        internal static void Show(Renderer[] parts, bool on)
        {
            foreach (var part in parts) part.enabled = on;
        }

        internal static void Shadows(Renderer[] parts, bool on)
        {
            foreach (var part in parts) part.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
    }

    // One aircraft with its moving parts, two levels of detail and a seat for
    // the driver that also sits in the karts. Same names as aircraftRig in the
    // browser. Angles in radians, stick x right and y climb from -1 to 1.
    internal sealed class AircraftArt : IDisposable
    {
        internal const float Far = 60, Near = 52;
        internal static readonly Color Unmanned = new Color32(0xfe, 0xf7, 0xe6, 255);
        static readonly Vector3[][] MuzzlesAt = {
            new[] { new Vector3(-2.45f, 1.06f, 2.3f), new Vector3(2.45f, 1.06f, 2.3f) },
            new[] { new Vector3(0, .58f, 2.7f) } };
        static readonly Vector3[] DropAt = { new Vector3(0, .5f, .1f), new Vector3(0, .36f, -1) };
        static readonly Vector3[] SmokeAt = { new Vector3(.8f, .92f, .95f), new Vector3(.5f, 1.3f, -1.8f) };
        static readonly float[] PivotAt = { 1.9f, 1.7f }, ScarfLength = { 1.75f, 1.05f };

        internal readonly Transform Root;
        internal readonly KartArtInstance Rig;
        internal readonly int Kind;
        internal Transform Seat => Rig.Seat;
        internal Vector3 Drop => DropAt[Kind];
        // The left smoke pipe mirrors this one.
        internal Vector3 Smoke => SmokeAt[Kind];
        // Height to roll and loop around.
        internal float Pivot => PivotAt[Kind];
        internal float Scarf => ScarfLength[Kind];
        // Standing on its wheels: degrees about X, and the height that goes with them.
        internal static readonly Vector2[] Park = { Rest(.46f, 1, .735f, -3.38f), Vector2.zero };

        readonly Transform prop, rotor, farRotor, rudder, elevator, left, right, wheels, nose, gun, balloon;
        readonly Transform[] discs;
        readonly Renderer[] close, away, blurs;
        readonly Mesh farPaint;
        readonly Color32[] farColors;
        readonly int[] farTinted;
        static Material haze;
        static int hazeUsers;
        bool distant;
        float shownPace = -1;
        internal bool Distant => distant;

        static Vector2 Rest(float radius, float axle, float tail, float back)
        {
            float pitch = -Mathf.Atan2(tail, axle - back);
            return new Vector2(pitch * Mathf.Rad2Deg, radius - (radius * Mathf.Cos(pitch) - axle * Mathf.Sin(pitch)));
        }

        internal AircraftArt(Transform parent, int kind, bool light)
        {
            Kind = kind;
            Root = new GameObject(kind == 0 ? "Biplane" : "Gyrocopter").transform;
            Root.SetParent(parent, false);
            var model = KartArt.Aircraft(kind, light);
            model.transform.SetParent(Root, false);
            Rig = model.GetComponent<KartArtInstance>();
            close = model.GetComponentsInChildren<Renderer>();
            Transform Find(string name) => model.transform.Find(name);
            prop = Find("prop"); rotor = Find("rotor"); rudder = Find("rudder"); elevator = Find("elevator");
            left = Find("aileronL"); right = Find("aileronR"); wheels = Find("wheels"); nose = Find("nosewheel");
            gun = Find("gun"); balloon = Find("balloon");

            var speck = KartArt.DistantAircraft(kind);
            speck.transform.SetParent(Root, false);
            farRotor = speck.transform.Find("rotor");
            away = speck.GetComponentsInChildren<Renderer>();
            AircraftParts.Shadows(away, false);
            // This pilot's own copy, since both aircraft of a course share the model.
            foreach (var filter in speck.GetComponentsInChildren<MeshFilter>())
            {
                var colors = filter.sharedMesh.colors32;
                farTinted = Array.FindAll(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0, colors.Length)),
                    i => colors[i].r == 0xfe && colors[i].g == 0xf7 && colors[i].b == 0xe6);
                if (farTinted.Length == 0) continue;
                farColors = colors;
                farPaint = Object.Instantiate(filter.sharedMesh);
                filter.sharedMesh = farPaint;
                break;
            }
            AircraftParts.Show(away, false);

            if (!haze) haze = new Material(Resources.Load<Shader>("RaceGlow")) { name = "Turning blades" };
            hazeUsers++;
            discs = rotor ? new[] { prop, rotor } : new[] { prop };
            blurs = new Renderer[discs.Length];
            for (int i = 0; i < discs.Length; i++)
            {
                bool flat = discs[i] == rotor;
                var mesh = Blur(flat ? 3.82f : rotor ? .94f : 1.38f, flat, rotor ? new Color32(0xff, 0x7a, 0x1c, 255) : new Color32(0xff, 0xc6, 0x1f, 255));
                blurs[i] = AircraftParts.Draw(Root, "Blur", mesh, haze, false);
                blurs[i].transform.localPosition = discs[i].localPosition + (flat ? Vector3.up * .02f : Vector3.zero);
                blurs[i].enabled = false;
            }
            FitLasers();
            Paint(Unmanned);
        }

        static Material podPaint;
        static readonly Mesh[] pods = new Mesh[2];

        // A pod under each lower wing, or one big lamp where the
        // gyrocopter's gun swivels.
        void FitLasers()
        {
            if (!podPaint)
            {
                podPaint = new Material(Resources.Load<Shader>("PartyPlastic")) { name = "Laser pods" };
                podPaint.SetFloat("_Dissolve", 1);
            }
            if (!pods[Kind]) pods[Kind] = PartyArt.LaserPod(Kind == 0);
            foreach (var at in MuzzlesAt[Kind])
            {
                var pod = AircraftParts.Draw(gun ? gun : Root, "Laser", pods[Kind], podPaint, false).transform;
                pod.localPosition = gun ? at - gun.localPosition : at;
            }
        }

        // Clear in the middle with a bright edge.
        static Mesh Blur(float radius, bool flat, Color32 edge)
        {
            const int around = 40, rings = 8;
            var points = new Vector3[(around + 1) * (rings + 1)];
            var colors = new Color32[points.Length];
            var indices = new int[around * rings * 6];
            for (int j = 0, at = 0; j <= rings; j++)
            for (int i = 0; i <= around; i++)
            {
                float a = i * 2 * Mathf.PI / around, r = Mathf.Lerp(.12f, 1, j / (float)rings);
                float x = radius * r * Mathf.Cos(a), y = radius * r * Mathf.Sin(a);
                int k = j * (around + 1) + i;
                points[k] = flat ? new Vector3(x, 0, y) : new Vector3(x, y, 0);
                colors[k] = r > .85f ? edge : new Color32(255, 248, 232, 255);
                colors[k].a = (byte)(r > .85f ? 77 : 20 + 26 * r);
                if (i == around || j == rings) continue;
                indices[at++] = k; indices[at++] = k + 1; indices[at++] = k + around + 1;
                indices[at++] = k + 1; indices[at++] = k + around + 2; indices[at++] = k + around + 1;
            }
            var mesh = new Mesh { name = "Turning blades", vertices = points, colors32 = colors, triangles = indices };
            mesh.UploadMeshData(true);
            return mesh;
        }

        internal void Paint(Color color)
        {
            foreach (var part in close)
                if (KartArt.TakesPaint(part.sharedMaterial)) AircraftParts.Paint(part, color);
            if (!farPaint) return;
            Color32 paint = color;
            foreach (int i in farTinted) farColors[i] = paint;
            farPaint.colors32 = farColors;
        }

        // Two draws beyond sixty metres. The driver in the seat stays visible.
        internal void Show(float distance)
        {
            bool now = distance > (distant ? Near : Far);
            if (now == distant) return;
            distant = now;
            AircraftParts.Show(close, !now);
            AircraftParts.Show(away, now);
            Smear();
        }

        // Far away the blades alone are enough.
        void Smear()
        {
            foreach (var blur in blurs)
            {
                blur.enabled = shownPace > .25f && !distant;
                AircraftParts.Fade(blur, Mathf.Clamp01(shownPace * 1.2f));
            }
        }

        internal void Pose(float spin, float turn, float roll, float pace, float x, float y, float yaw, float pitch, bool loaded)
        {
            const float deg = Mathf.Rad2Deg;
            prop.localRotation = Quaternion.Euler(0, 0, -spin * deg);
            if (rotor)
            {
                var disc = Quaternion.Euler((-.05f * y - .03f * pace) * deg, 0, -.05f * x * deg);
                blurs[1].transform.localRotation = disc;
                rotor.localRotation = farRotor.localRotation = disc * Quaternion.Euler(0, -turn * deg, 0);
            }
            wheels.localRotation = Quaternion.Euler(roll * deg, 0, 0);
            if (nose) nose.localRotation = Quaternion.Euler(roll * 1.2f * deg, 0, 0);
            rudder.localRotation = Quaternion.Euler(0, -.42f * x * deg, 0);
            elevator.localRotation = Quaternion.Euler(.38f * y * deg, 0, 0);
            if (left)
            {
                left.localRotation = Quaternion.Euler(-.42f * x * deg, 0, 0);
                right.localRotation = Quaternion.Euler(.42f * x * deg, 0, 0);
            }
            if (gun) gun.localRotation = Quaternion.Euler(-pitch * deg, yaw * deg, 0);
            if (balloon.gameObject.activeSelf != loaded) balloon.gameObject.SetActive(loaded);
            if (pace == shownPace) return;
            shownPace = pace;
            Smear();
        }

        // Where a shot leaves the guns, in the frame of Root.
        internal Vector3 Muzzle(int shot)
        {
            var points = MuzzlesAt[Kind];
            var at = points[shot % points.Length];
            return gun ? gun.localPosition + gun.localRotation * (at - gun.localPosition) : at;
        }

        public void Dispose()
        {
            if (farPaint) Object.Destroy(farPaint);
            // Quitting in the middle of a race takes the models away first.
            foreach (var blur in blurs) if (blur) Object.Destroy(blur.GetComponent<MeshFilter>().sharedMesh);
            if (--hazeUsers == 0) { Object.Destroy(haze); haze = null; }
            if (Root) Object.Destroy(Root.gameObject);
        }
    }

    // The mown strip or the round pad, laid on the real ground. Ground takes
    // the local x and z and returns the height above the middle of the spot.
    internal sealed class AirfieldArt : IDisposable
    {
        // Width and length. The nose of a parked aircraft points along +Z.
        internal static readonly Vector2[] Size = { new Vector2(9.6f, 22), new Vector2(10, 10) };
        internal readonly Transform Root;
        readonly Transform sock;
        readonly Renderer[] close, away;
        readonly Mesh[] laid;
        bool distant;

        internal AirfieldArt(Transform parent, int kind, bool light, Func<float, float, float> ground = null)
        {
            Root = new GameObject(kind == 0 ? "Airstrip" : "Helipad").transform;
            Root.SetParent(parent, false);
            var model = KartArt.Airfield(kind, light);
            var speck = KartArt.DistantAirfield(kind);
            model.transform.SetParent(Root, false);
            speck.transform.SetParent(Root, false);
            sock = model.transform.Find("sock");
            close = model.GetComponentsInChildren<Renderer>();
            away = speck.GetComponentsInChildren<Renderer>();
            AircraftParts.Shadows(away, false);
            AircraftParts.Show(away, false);
            var filters = Root.GetComponentsInChildren<MeshFilter>();
            laid = new Mesh[ground == null ? 0 : filters.Length];
            for (int i = 0; i < laid.Length; i++)
            {
                if (sock && filters[i].transform.IsChildOf(sock)) continue;
                var mesh = laid[i] = Object.Instantiate(filters[i].sharedMesh);
                var points = mesh.vertices;
                for (int j = 0; j < points.Length; j++) points[j].y += ground(points[j].x, points[j].z);
                mesh.vertices = points;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                filters[i].sharedMesh = mesh;
            }
            if (sock && ground != null) sock.localPosition += Vector3.up * ground(sock.localPosition.x, sock.localPosition.z);
        }

        internal void Show(float distance)
        {
            bool now = distance > (distant ? AircraftArt.Near : AircraftArt.Far);
            if (now == distant) return;
            distant = now;
            AircraftParts.Show(close, !now);
            AircraftParts.Show(away, now);
        }

        // A light breeze. Heading turns the sock with the wind.
        internal void Pose(float time, float heading = .5f)
        {
            if (sock && !distant) sock.localRotation = Quaternion.Euler((.16f + .06f * Mathf.Sin(time * 2.1f)) * Mathf.Rad2Deg,
                -(heading + .16f * Mathf.Sin(time * .9f)) * Mathf.Rad2Deg, 0);
        }

        public void Dispose()
        {
            foreach (var mesh in laid) if (mesh) Object.Destroy(mesh);
            if (Root) Object.Destroy(Root.gameObject);
        }
    }

    // Hangs from the driver's shoulders. Its parent is the Torso of the runner.
    internal sealed class ParachuteArt : IDisposable
    {
        internal readonly Transform Root;
        readonly Transform canopy;
        readonly Renderer[] parts;

        internal ParachuteArt(Transform parent, bool light)
        {
            Root = KartArt.Parachute(light).transform;
            Root.name = "Parachute";
            Root.SetParent(parent, false);
            canopy = Root.Find("canopy");
            parts = Root.GetComponentsInChildren<Renderer>();
            Root.gameObject.SetActive(false);
        }

        internal void Paint(Color color)
        {
            foreach (var part in parts) if (KartArt.TakesPaint(part.sharedMaterial)) AircraftParts.Paint(part, color);
        }

        // Open runs from 0 (in the pack) to 1. Sway tilts the whole canopy, in radians.
        internal void Pose(float open, float swayX = 0, float swayZ = 0)
        {
            bool on = open > .01f;
            if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on);
            if (!on) return;
            float pop = open < 1 ? Mathf.Sin(open * Mathf.PI * .5f) * (1 + .22f * Mathf.Sin(open * Mathf.PI)) : 1;
            float wide = .12f + .88f * pop;
            canopy.localScale = new Vector3(wide, Mathf.Min(1.12f, .3f + .8f * open - .1f * open * open), wide);
            canopy.localRotation = Quaternion.Euler(swayX * Mathf.Rad2Deg, 0, swayZ * Mathf.Rad2Deg);
        }

        public void Dispose() { if (Root) Object.Destroy(Root.gameObject); }
    }

    // A scarf in the pilot's colour. Give it the driver's torso as its parent.
    internal sealed class ScarfArt : IDisposable
    {
        const int Rows = 14, Around = 24, Tube = 8;
        readonly GameObject root;
        readonly Mesh loop, tail;
        readonly Material cloth;
        readonly Vector3[] points = new Vector3[(Rows + 1) * 3], normals = new Vector3[(Rows + 1) * 3];
        readonly float length;

        internal ScarfArt(float length)
        {
            this.length = length;
            root = new GameObject("Scarf");
            cloth = new Material(Resources.Load<Shader>("KartArt")) { name = "Scarf" };
            cloth.SetFloat("_Solid", 1);
            cloth.SetInt("_Cull", (int)CullMode.Off);
            loop = new Mesh { name = "Scarf loop" };
            var ring = new Vector3[(Around + 1) * (Tube + 1)];
            var facing = new Vector3[ring.Length];
            var faces = new int[Around * Tube * 6];
            var tilt = Quaternion.Euler(9, 0, 0);
            for (int i = 0, at = 0; i <= Around; i++)
            for (int j = 0; j <= Tube; j++)
            {
                float a = i * 2 * Mathf.PI / Around, b = j * 2 * Mathf.PI / Tube;
                var outward = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                int k = i * (Tube + 1) + j;
                facing[k] = tilt * (outward * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b));
                ring[k] = tilt * (outward * (.36f + .115f * Mathf.Cos(b)) + Vector3.up * (.144f * Mathf.Sin(b))) + new Vector3(0, -.41f, .03f);
                if (i == Around || j == Tube) continue;
                faces[at++] = k; faces[at++] = k + 1; faces[at++] = k + Tube + 1;
                faces[at++] = k + 1; faces[at++] = k + Tube + 2; faces[at++] = k + Tube + 1;
            }
            loop.vertices = ring; loop.normals = facing; loop.triangles = faces;
            loop.UploadMeshData(true);
            tail = new Mesh { name = "Scarf tail" };
            tail.MarkDynamic();
            var ribbon = new int[Rows * 12];
            for (int j = 0, at = 0; j < Rows; j++)
            for (int i = 0; i < 2; i++)
            {
                int k = j * 3 + i;
                ribbon[at++] = k; ribbon[at++] = k + 3; ribbon[at++] = k + 1;
                ribbon[at++] = k + 1; ribbon[at++] = k + 3; ribbon[at++] = k + 4;
            }
            tail.vertices = points;
            tail.triangles = ribbon;
            tail.bounds = new Bounds(new Vector3(0, -.6f, -1), Vector3.one * 5);
            AircraftParts.Draw(root.transform, "Loop", loop, cloth, true);
            AircraftParts.Draw(root.transform, "Tail", tail, cloth, true);
        }

        internal void Paint(Color color) => cloth.SetColor(AircraftParts.Tint, color);

        internal void Wear(Transform torso)
        {
            root.SetActive(torso);
            if (torso) root.transform.SetParent(torso, false);
        }

        // Speed 0 hangs down the back, 1 stands straight out behind.
        internal void Wave(float time, float speed, float lean = 0)
        {
            // In flight it lifts over the headrest before it streams back.
            float droop = (1 - speed) * 1.25f - .1f * speed, y = -.3f + .06f * speed, z = -.34f, x = -.1f;
            for (int j = 0; j <= Rows; j++)
            {
                float t = j / (float)Rows, flap = t * (.16f + .1f * speed), a = time * (5 + 9 * speed) - t * 7;
                float sag = droop * (1 - .25f * t) - .55f * speed * Mathf.Max(0, 1 - t * 3), step = length / Rows;
                for (int i = 0; i < 3; i++)
                {
                    float side = i - 1;
                    points[j * 3 + i] = new Vector3(x + side * (.15f + .05f * t) - flap * Mathf.Sin(a * .7f + .5f),
                        y + flap * Mathf.Sin(a) + side * .05f * Mathf.Sin(a * .7f), z + .03f * side);
                    normals[j * 3 + i] = new Vector3(.2f * Mathf.Sin(a * .7f), Mathf.Cos(sag), -Mathf.Sin(sag) + .6f * Mathf.Cos(a) * t).normalized;
                }
                y -= step * Mathf.Sin(sag);
                z -= step * Mathf.Cos(sag);
                x += step * lean;
            }
            tail.vertices = points;
            tail.normals = normals;
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root);
            Object.Destroy(loop);
            Object.Destroy(tail);
            Object.Destroy(cloth);
        }
    }
}
