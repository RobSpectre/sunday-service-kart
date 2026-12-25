using System;

namespace SundayServiceKart
{
    // The exporter includes both endpoints of each polyline. A lap's last
    // point is a duplicate of its first. Distances are in main-route metres.
    [Serializable] public sealed class SimTrack
    {
        public int Id;
        public float Length;
        public bool CrossSlope;
        public SimPoint[] Path;
        public SimCut[] Cuts;
        public SimPad[] Pads;
        public SimSurface[] Surfaces;
        public SimLandmark[] Landmarks;
        public int GroundX, GroundZ, GroundColumns, GroundRows;
        public int GroundStep;
        public int GridSpacing => GroundStep > 0 ? GroundStep : 12;
        public float[] Terrain;
        // The exported terrain mesh is irregular. Each pair is a 128 m
        // tile in Unity coordinates. Water stores XZ quads (ABC and ACD).
        public int[] GroundTiles;
        public float[] Water;
        [NonSerialized] public SimScenery Scenery;

        // Scenery and free movement share this grid. The road has its own
        // denser centreline with independently sampled edge heights.
        public float Ground(float x, float z)
        {
            if (Terrain == null || GroundColumns < 2 || GroundRows < 2) return 0;
            float u = Math.Max(0, Math.Min(GroundColumns - 1, (x - GroundX) / GridSpacing));
            float v = Math.Max(0, Math.Min(GroundRows - 1, (z - GroundZ) / GridSpacing));
            int col = Math.Min(GroundColumns - 2, (int)u), row = Math.Min(GroundRows - 2, (int)v);
            int a = row * GroundColumns + col, b = a + GroundColumns;
            // PlaneGeometry split, reflected in Z on the way to Unity.
            u -= col; v -= row;
            return v >= u ? Terrain[a] + v*(Terrain[b]-Terrain[a]) + u*(Terrain[b+1]-Terrain[b])
                : Terrain[a] + u*(Terrain[a+1]-Terrain[a]) + v*(Terrain[b+1]-Terrain[a+1]);
        }
    }

    [Serializable] public struct SimSurface { public float Start, End, Grip; }
    [Serializable] public struct SimLandmark { public string Name; public float D; public int Side; }
    [Serializable] public struct SimPoint { public float X, Y, Z, LeftY, RightY; }
    [Serializable] public sealed class SimCut
    {
        public float Start, End, Lane;
        public SimPoint[] Path;
    }
    [Serializable] public struct SimPad { public float D, X, Size; public int Type; }

    public struct SimPose
    {
        public float X, Y, Z, Yaw, Pitch, Roll, DX, DZ, Grade;
        internal float LeftRise, RightRise;
    }

    public sealed partial class SimRace
    {
        const float Pi = (float)Math.PI, Tau = Pi * 2f;
        static float Clamp(float x, float lo, float hi) { return x < lo ? lo : x > hi ? hi : x; }
        static float Smooth(float x) { x = Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
        static float Sin(float a) { return (float)Math.Sin(a); }
        static float Cos(float a) { return (float)Math.Cos(a); }
        static float Bearing(float x, float z) { return (float)Math.Atan2(x, z); }
        static float Wrap(float x, float length)
        {
            // Most angle differences and nearby route gaps fit inside one period.
            if (x >= length || x <= -length) x %= length;
            return x < 0 ? x + length : x;
        }
        static float Angle(float x) { return Wrap(x + Pi, Tau) - Pi; }
        static float Ease(float a, float b, float rate) { return b + (a - b) * (float)Math.Exp(-rate * Dt); }

        // Each branch has a separate metric. A metre spent on a shorter
        // branch advances race progress by more than a metre on the main road.
        sealed class Line
        {
            public readonly SimPoint[] Path;
            public readonly SimPoint[] Tangents;
            public readonly float Start, Span, Ratio, Step;
            public readonly int Count;
            public Line(SimPoint[] points, float start, float span, bool closed)
            {
                if (points == null || points.Length < 2 || span <= 0)
                    throw new ArgumentException("A route needs two or more samples and a positive length.");
                Path = points;
                Count = points.Length - 1;
                Step = span / Count;
                Span = span;
                Start = start;
                float length = 0;
                Tangents = new SimPoint[points.Length];
                for (int i = 0; i <= Count; i++)
                {
                    SimPoint a = points[i > 0 ? i - 1 : closed ? Count - 1 : 0];
                    SimPoint b = points[i < Count ? i + 1 : closed ? 1 : Count];
                    float x = b.X - a.X, z = b.Z - a.Z;
                    float scale = 1 / Math.Max(0.0001f, (float)Math.Sqrt(x * x + z * z));
                    Tangents[i] = new SimPoint { X = x * scale, Y = (b.Y - a.Y) * scale, Z = z * scale };
                    if (i == 0) continue;
                    x = points[i].X - a.X;
                    z = points[i].Z - a.Z;
                    length += (float)Math.Sqrt(x * x + z * z);
                }
                Ratio = closed ? 1 : span / Math.Max(0.001f, length);
            }
        }

        readonly Line[] lines;
        public readonly SimTrack Track;
        public float Length { get { return Track.Length; } }
        public float Wrap(float d) { return Wrap(d, Length); }
        float Gap(float d) { return Wrap(d + Length * 0.5f) - Length * 0.5f; }
        float Ratio(int cut) { return lines[cut + 1].Ratio; }

        // Sample and projection both interpolate between the very same pairs
        // of samples. Smooth tangents keep the wheels steady on coarse curves.
        SimPoint Tangent(Line line, float distance, int cut, out int i, out float t)
        {
            float d = cut < 0 ? Wrap(distance) : Gap(distance - line.Start - line.Span / 2) + line.Span / 2;
            float u = Clamp(d / line.Step, 0, line.Count);
            i = Math.Min((int)u, line.Count - 1);
            t = u - i;
            float s = 1 - t;
            SimPoint p = line.Tangents[i], q = line.Tangents[i + 1];
            float dx = s * p.X + t * q.X, dz = s * p.Z + t * q.Z;
            float inv = 1 / Math.Max(0.0001f, (float)Math.Sqrt(dx * dx + dz * dz));
            return new SimPoint { X = dx * inv, Y = s * p.Y + t * q.Y, Z = dz * inv };
        }

        // Rivals read eight headings per tick to anticipate bends. Skip
        // height, camber and position but use the same normalized tangent.
        float CourseYaw(float distance, int cut)
        {
            SimPoint p = Tangent(lines[cut + 1], distance, cut, out _, out _);
            return Bearing(p.X, p.Z);
        }

        public SimPose Sample(float distance, float lane = 0, int cut = -1)
        {
            Line line = lines[cut + 1];
            SimPoint tangent = Tangent(line, distance, cut, out int i, out float t);
            float dx = tangent.X, dz = tangent.Z, grade = tangent.Y;
            SimPoint a = line.Path[i], b = line.Path[i + 1];
            var result = new SimPose {
                X = a.X + (b.X - a.X) * t + dz * lane,
                Y = a.Y + (b.Y - a.Y) * t,
                Z = a.Z + (b.Z - a.Z) * t - dx * lane,
                DX = dx, DZ = dz, Grade = grade, Pitch = -(float)Math.Atan(grade),
                Yaw = Bearing(dx, dz)
            };
            if (Track.CrossSlope)
            {
                result.LeftRise = a.LeftY + (b.LeftY - a.LeftY) * t - result.Y;
                result.RightRise = a.RightY + (b.RightY - a.RightY) * t - result.Y;
                result.Roll = (float)Math.Atan((result.RightRise - result.LeftRise) /
                    (2 * (cut < 0 ? Pavement : CutPavement)));
                result.Y += CrossRise(result, lane, cut);
            }
            return result;
        }

        // Heights are sampled separately at both kerbs, so camber and crown
        // can vary across the road. Continue gently into the grass.
        static float CrossRise(SimPose road, float lane, int cut)
        {
            float f = Math.Min(1.55f, Math.Abs(lane) / (cut < 0 ? Pavement : CutPavement));
            return f * (lane < 0 ? road.LeftRise : road.RightRise);
        }

        // Physics integrates freely in XZ. Only project onto neighbouring
        // segments, so two sides of a hairpin cannot steal a lap or a fork.
        float Project(SimKart r, float reach = 5)
        {
            Line line = lines[r.Cut + 1];
            float local = Wrap(r.Distance) - line.Start;
            int center = (int)(local / line.Step);
            int radius = Math.Min(line.Count, 2 + (int)(reach * line.Ratio / line.Step));
            float best = float.MaxValue, along = local;
            for (int n = center - radius; n <= center + radius; n++)
            {
                if (r.Cut >= 0 && (n < 0 || n >= line.Count)) continue;
                int j = (n + line.Count) % line.Count;
                SimPoint a = line.Path[j], b = line.Path[j + 1];
                float dx = b.X - a.X, dz = b.Z - a.Z;
                float x = r.X - a.X, z = r.Z - a.Z;
                float t = Clamp((dx * x + dz * z) / Math.Max(0.000001f, dx * dx + dz * dz), 0, 1);
                x -= t * dx;
                z -= t * dz;
                float err = x * x + z * z;
                if (err >= best) continue;
                best = err;
                along = (n + t) * line.Step;
            }
            return r.Distance + (along - local);
        }

        SimPose Locate(SimKart r, float old)
        {
            r.Distance = Project(r);
            if (r.Cut >= 0)
            {
                SimCut c = Track.Cuts[r.Cut];
                float d = Wrap(r.Distance);
                if (d >= c.End - 0.001f || d <= c.Start + 0.001f)
                {
                    r.Cut = -1;
                    r.Distance = Project(r);
                }
            }
            else if (r.Distance > old && !r.Rail && !r.OnRamp)
            {
                for (int k = 0; k < Track.Cuts.Length; k++)
                {
                    SimCut c = Track.Cuts[k];
                    float gap = Wrap(c.Start - old);
                    if (gap > r.Distance - old) continue;
                    SimPose fork = Sample(c.Start);
                    float lane = (r.X - fork.X) * fork.DZ - (r.Z - fork.Z) * fork.DX;
                    if (Math.Sign(c.Lane) * lane < 2.5f || Math.Abs(lane - c.Lane) > CutPavement) continue;
                    r.Cut = k;
                    r.Distance = Project(r);
                    break;
                }
            }
            SimPose p = Sample(r.Distance, 0, r.Cut);
            r.Lane = (r.X - p.X) * p.DZ - (r.Z - p.Z) * p.DX;
            return p;
        }

        static void Place(SimKart r, SimPose p)
        {
            r.X = p.X + p.DZ * r.Lane;
            r.Z = p.Z - p.DX * r.Lane;
        }

        // The local projection is only meaningful while beside this road.
        // Out in the fields keep steering in world space and hold the exit
        // station. Use the existing terrain index to find real pavement.
        SimPose DrivingSurface(SimKart k, float old, float startX, float startZ)
        {
            int origin = k.Cut;
            if (!k.Exploring)
            {
                var local = Locate(k,old);
                if (Math.Abs(k.Lane) <= (k.Cut < 0 ? Shoulder : CutShoulder) &&
                    Math.Abs(k.Distance-old) <= 4 * Ratio(k.Cut) &&
                    (k.Cut < 0 || Math.Abs(k.Lane) < 4.9f || DryLand(k.X,k.Z)))
                {
                    CheckRejoin(k);
                    return local;
                }
                k.Cut = origin;
                k.Distance = old;
                k.Exploring = true;
                k.BeyondShoulder = 0;
                if (k.OnRamp) { k.OnRamp = false; k.Height = 0; k.QueuedTrick = 0; }
            }
            // Slide to a stop at the edge of playable ground. Let the
            // driver turn away, or explicitly recall their kart.
            if (!OnMap(k.X,k.Z) || (k.Air <= 0 && !DryLand(k.X,k.Z)))
            {
                k.X = startX; k.Z = startZ;
                k.Speed = 0;
                k.ContactTick = Tick;
            }
            float dx = k.X-startX, dz = k.Z-startZ;
            k.BeyondShoulder += (float)Math.Sqrt(dx*dx+dz*dz);
            var cell = At(k.X,k.Z);
            float best = float.MaxValue, station = old, lane = 0;
            int cut = origin;
            SimPose road = default(SimPose);
            if (cell != null) foreach (var edge in cell.Roads)
            {
                int branch = edge.Line-1;
                float width = branch < 0 ? Pavement : CutPavement;
                float d2 = SegmentDistance(edge,k.X,k.Z,out float d,out float x,out float z);
                if (d2 > width*width || d2 > best || (d2 == best && branch != origin)) continue;
                var p = Sample(d,0,branch);
                if (branch >= 0 && Math.Abs(x*p.DX+z*p.DZ) > .65f) continue;
                float side = x*p.DZ-z*p.DX;
                if (Math.Abs(p.Y+CrossRise(p,side,branch)-(k.Y-k.Height)) > 3) continue;
                best = d2;
                road = p;
                lane = side;
                station = old + Gap(d-old);
                cut = branch;
            }
            if (best == float.MaxValue)
            {
                var exit = Sample(old,0,origin);
                k.Lane = (k.X-exit.X)*exit.DZ - (k.Z-exit.Z)*exit.DX;
                return TerrainPose(k.X,k.Z,k.Heading);
            }
            // Allow a nearby corner cut, scaled by actual travel on a
            // shortcut. Circling off-road can't bank a whole skipped block.
            float reach = Math.Min(48,5+k.BeyondShoulder*1.25f) * Math.Max(1,Ratio(origin));
            if (!k.MissedGate && (station-old > reach || station >= Length ||
                (cut >= 0 && cut != origin && station-Track.Cuts[cut].Start > 12)))
                MissGate(k,old,origin);
            k.Distance = station;
            k.Cut = cut;
            k.GuideLane = k.Lane = lane;
            k.Exploring = false;
            k.BeyondShoulder = 0;
            CheckRejoin(k);
            return road;
        }

        void MissGate(SimKart k,float old,int cut)
        {
            k.MissedGate = true;
            k.GateDistance = Math.Min(old,Length-12);
            k.GateCut = cut;
        }

        void CheckRejoin(SimKart k)
        {
            if (!k.MissedGate || k.Cut != k.GateCut || !k.OnRoad) return;
            float gap = Gap(k.Distance-k.GateDistance);
            if (Math.Abs(gap) > 8 || k.GateDistance+gap >= Length) return;
            k.Distance = k.GateDistance+gap;
            k.MissedGate = false;
        }
    }
}
