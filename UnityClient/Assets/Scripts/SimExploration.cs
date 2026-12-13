using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        // Build a small spatial index only when a racer (or a cache) leaves
        // the circuit. All geometry is baked alongside the native course.
        struct Edge { public int Line, Start; }
        sealed class Cell
        {
            internal readonly List<int> Water = new List<int>();
            internal readonly List<Edge> Roads = new List<Edge>();
        }

        const int TileSize = 128, CellSize = 32;
        float BridgeStation => Track.Id == 0 ? 3920 : Track.Id == 1 ? 290 :
            Track.Id == 4 ? 2420 : Track.Id == 5 ? 525 : -100;
        HashSet<long> tiles;
        Dictionary<long, Cell> cells;
        static long Key(int x, int z) => ((long)x << 32) | (uint)z;
        static int CellOf(float value) => (int)Math.Floor(value / CellSize);
        Cell AddCell(int x, int z)
        {
            long key = Key(x, z);
            if (!cells.TryGetValue(key, out var cell)) cells.Add(key, cell = new Cell());
            return cell;
        }

        Cell At(float x, float z)
        {
            if (cells == null)
            {
                cells = new Dictionary<long, Cell>();
                float[] w = Track.Water;
                if (w != null) for (int i = 0; i + 7 < w.Length; i += 8)
                {
                    float lo = w[i], hi = lo, bottom = w[i+1], top = bottom;
                    for (int j = i+2; j <= i+6; j += 2)
                    {
                        lo = Math.Min(lo, w[j]); hi = Math.Max(hi, w[j]);
                        bottom = Math.Min(bottom, w[j+1]); top = Math.Max(top, w[j+1]);
                    }
                    for (int a = CellOf(lo); a <= CellOf(hi); a++)
                        for (int b = CellOf(bottom); b <= CellOf(top); b++)
                            AddCell(a, b).Water.Add(i);
                }
                for (int j = 0; j < lines.Length; j++)
                {
                    Line line = lines[j];
                    for (int i = 0; i < line.Count; i++)
                    {
                        SimPoint p = line.Path[i], q = line.Path[i+1];
                        int lastX = CellOf(Math.Max(p.X,q.X)+18), lastZ = CellOf(Math.Max(p.Z,q.Z)+18);
                        for (int a = CellOf(Math.Min(p.X,q.X)-18); a <= lastX; a++)
                            for (int b = CellOf(Math.Min(p.Z,q.Z)-18); b <= lastZ; b++)
                                AddCell(a,b).Roads.Add(new Edge { Line = j, Start = i });
                    }
                }
            }
            cells.TryGetValue(Key(CellOf(x), CellOf(z)), out var result);
            return result;
        }

        bool OnMap(float x, float z)
        {
            int[] pairs = Track.GroundTiles;
            if (pairs == null || pairs.Length < 2)
                return Track.Terrain == null || (x >= Track.GroundX && z >= Track.GroundZ &&
                    x <= Track.GroundX + 12 * (Track.GroundColumns - 1) && z <= Track.GroundZ + 12 * (Track.GroundRows - 1));
            if (tiles == null)
            {
                tiles = new HashSet<long>();
                for (int i = 0; i+1 < pairs.Length; i += 2) tiles.Add(Key(pairs[i], pairs[i+1]));
            }
            return tiles.Contains(Key((int)Math.Floor(x / TileSize), (int)Math.Floor(z / TileSize)));
        }

        static float Side(float[] w, int i, int j, float x, float z)
        {
            return (w[j]-w[i])*(z-w[i+1]) - (w[j+1]-w[i+1])*(x-w[i]);
        }

        static bool Inside(float[] w, int a, int b, int c, float x, float z)
        {
            float area = Side(w, a, b, w[c], w[c+1]);
            if (Math.Abs(area) < .00001f) return false;
            float u = Side(w,a,b,x,z), v = Side(w,b,c,x,z), t = Side(w,c,a,x,z);
            return area > 0 ? u >= 0 && v >= 0 && t >= 0 : u <= 0 && v <= 0 && t <= 0;
        }

        // A detour can meet a road far from the last valid timing point.
        // Tyres use the pavement under the wheels, never the frozen station
        // and never the wider apron that keeps water off the bridge deck.
        bool OnPavement(SimKart k, out int cut, out float station)
        {
            cut = k.Cut;
            station = Wrap(k.Distance);
            if (!k.Exploring && Math.Abs(k.Lane) <= (cut < 0 ? Pavement : CutPavement)) return true;
            if (k.CPU) return false;
            Cell cell = At(k.X,k.Z);
            if (cell == null) return false;
            float best = float.MaxValue;
            foreach (Edge edge in cell.Roads)
            {
                float width = edge.Line == 0 ? Pavement : CutPavement;
                float d2 = SegmentDistance(edge,k.X,k.Z,out float d,out _,out _);
                if (d2 >= width*width || d2 >= best) continue;
                best = d2;
                station = d;
                cut = edge.Line-1;
            }
            return best < float.MaxValue;
        }

        float SegmentDistance(Edge edge, float x, float z, out float station, out float px, out float pz)
        {
            Line line = lines[edge.Line];
            int i = edge.Start;
            SimPoint a = line.Path[i], b = line.Path[i+1];
            float dx = b.X-a.X, dz = b.Z-a.Z;
            px = x-a.X; pz = z-a.Z;
            float u = Clamp((px*dx + pz*dz) / Math.Max(.000001f, dx*dx+dz*dz), 0,1);
            station = line.Start + (i+u)*line.Step;
            px -= u*dx; pz -= u*dz;
            return px*px + pz*pz;
        }

        // Query rendered road coverage independently of timed race progress.
        // A bridge, another arm of a bend, or a shortcut can cover water.
        float RoadEdge(Cell cell, float x, float z, out SimPose nearest)
        {
            nearest = default(SimPose);
            float best = float.MaxValue;
            if (cell == null) return best;
            foreach (Edge edge in cell.Roads)
            {
                float d2 = SegmentDistance(edge,x,z,out float station,out float px,out float pz);
                if (d2 > 18*18) continue;
                float width = edge.Line != 0 ? 4.9f : Math.Abs(station-BridgeStation) <= 42 ? 15.205f : 14.4f;
                float gap = (float)Math.Sqrt(d2) - width;
                if (gap >= best) continue;
                best = gap;
                nearest = Sample(station, 0, edge.Line-1);
                float lane = px*nearest.DZ - pz*nearest.DX;
                nearest.Y += CrossRise(nearest, lane, edge.Line-1);
            }
            return best;
        }

        public bool DryLand(float x, float z)
        {
            if (!OnMap(x,z)) return false;
            if (Track.Water == null || Track.Water.Length == 0) return true;
            Cell cell = At(x,z);
            if (cell == null) return true;
            float[] w = Track.Water;
            foreach (int i in cell.Water)
                if (Inside(w,i,i+2,i+4,x,z) || Inside(w,i,i+4,i+6,x,z))
                    return RoadEdge(cell,x,z,out _) <= 0;
            return true;
        }

        // river.js carves down the dry approaches between the open fields
        // and the surface of a prairie river. The deck itself stays level.
        float GroundY(float x, float z, SimPose bridge)
        {
            if (Track.Terrain == null) return 0;
            float h = Track.Ground(x,z) - .16f;
            if (bridge.DX == 0 && bridge.DZ == 0) return h;
            float u = (x-bridge.X)*bridge.DZ - (z-bridge.Z)*bridge.DX;
            float v = (x-bridge.X)*bridge.DX + (z-bridge.Z)*bridge.DZ;
            if (Math.Abs(u) >= 194 || Math.Abs(v) > 55) return h;
            float edge = Math.Abs(v - 9*Sin(u*.037f) - .039f*u) - 21 - 3.6f*Sin(.075f*u+1.6f);
            float influence = (1-Smooth((edge+7)/20)) * (1-Smooth((Math.Abs(u)-164)/30));
            return h + (bridge.Y - 6.5f - h) * influence;
        }

        public SimPose TerrainPose(float x, float z, float heading)
        {
            float dx = Sin(heading), dz = Cos(heading);
            var bridge = BridgeStation >= 0 ? Sample(BridgeStation) : default(SimPose);
            float gx = (GroundY(x+1,z,bridge)-GroundY(x-1,z,bridge))*.5f;
            float gz = (GroundY(x,z+1,bridge)-GroundY(x,z-1,bridge))*.5f;
            float y = GroundY(x,z,bridge);
            float gap = RoadEdge(At(x,z),x,z,out var road);
            if (gap < 2)
            {
                float t = Smooth(1 - gap*.5f);
                y += (road.Y-y)*t;
                float cross = (float)Math.Tan(road.Roll);
                gx += (road.Grade*road.DX + cross*road.DZ - gx)*t;
                gz += (road.Grade*road.DZ - cross*road.DX - gz)*t;
            }
            float grade = dx*gx + dz*gz;
            return new SimPose { X = x, Y = y, Z = z, DX = dx, DZ = dz, Yaw = heading, Grade = grade,
                Pitch = -(float)Math.Atan(grade), Roll = (float)Math.Atan(dz*gx - dx*gz) };
        }

        SimPose Underfoot(SimKart k)
        {
            return k.Exploring ? TerrainPose(k.X,k.Z,k.Heading) : Sample(k.Distance,k.Lane,k.Cut);
        }

        // Free movement never writes a new lap or switches branches. A short
        // detour may rejoin the same ribbon within the actual distance covered.
        // Longer trips remain playable on world terrain with the clock's last
        // valid station retained for manual recovery.
        SimPose FollowGround(SimKart k, float old, float travel)
        {
            const float reach = 64;
            int cut = k.Cut;
            if (!k.Exploring)
            {
                SimPose p = Locate(k,old);
                if (Math.Abs(k.Lane) <= (k.Cut < 0 ? Shoulder : CutShoulder)) return p;
                k.Distance = old;
                k.Cut = cut;
                k.Exploring = true;
                if (k.OnRamp) { k.OnRamp = false; k.Height = 0; k.QueuedTrick = 0; }
                k.BeyondShoulder = 0;
            }
            k.BeyondShoulder = Math.Min(reach, k.BeyondShoulder + travel);
            float station = Project(k,reach);
            SimPose road = Sample(station,0,cut);
            float x = k.X-road.X, z = k.Z-road.Z;
            k.Lane = x*road.DZ-z*road.DX;
            float along = x*road.DX + z*road.DZ;
            float gap = (station-old) / Ratio(cut);
            if (Math.Abs(k.Lane) < (cut < 0 ? Shoulder : CutShoulder) && Math.Abs(along) < 1.5f &&
                Math.Abs(gap) <= reach && gap <= k.BeyondShoulder + 1 &&
                (old < 0 || Math.Floor(station/Length) <= Math.Floor(old/Length)))
            {
                k.Distance = station;
                k.Exploring = false;
                k.BeyondShoulder = 0;
                return road;
            }
            return TerrainPose(k.X,k.Z,k.Heading);
        }

        bool Rescue(SimKart k)
        {
            // Cut-offs are narrower than their steering tolerance. Check
            // water at the outer edge even before leaving the timed ribbon.
            if (!k.Exploring && (k.Cut < 0 || Math.Abs(k.Lane) < 4.9f)) return false;
            bool outside = !OnMap(k.X,k.Z);
            if (!outside && (k.Air > 0 || DryLand(k.X,k.Z))) return false;
            Reset(k);
            Say(k, outside ? "Map edge!" : "Splash!");
            return true;
        }
    }
}
