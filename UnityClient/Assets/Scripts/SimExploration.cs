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
        static long Key(int x, int z) => unchecked(((long)(x * 73856093) << 32) | ((uint)z * 19349663u));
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
                    x <= Track.GroundX + Track.GridSpacing * (Track.GroundColumns - 1) && z <= Track.GroundZ + Track.GridSpacing * (Track.GroundRows - 1));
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

        // One world-space query for all ribbons. Only use the nearest segment
        // within the actual road width. At merges keep our existing line on
        // ties, so a fork cannot oscillate as the centre lines converge.
        bool FindPavement(SimKart k, out int cut, out float station, out float lane, out SimPose road)
        {
            cut = k.Cut;
            station = lane = 0;
            road = default(SimPose);
            Cell cell = At(k.X,k.Z);
            if (cell == null) return false;
            float best = float.MaxValue;
            foreach (Edge edge in cell.Roads)
            {
                int branch = edge.Line - 1;
                float width = branch < 0 ? Pavement : CutPavement;
                float d2 = SegmentDistance(edge,k.X,k.Z,out float d,out float px,out float pz);
                if (d2 > width*width || d2 > best || (d2 == best && branch != k.Cut)) continue;
                var p = Sample(d,0,branch);
                // The last segment's round end cap is not part of a fork.
                if (branch >= 0 && Math.Abs(px*p.DX + pz*p.DZ) > .65f) continue;
                // A flyover above the car is not its running surface.
                float side = px*p.DZ - pz*p.DX;
                if (Math.Abs(p.Y + CrossRise(p,side,branch) - (k.Y-k.Height)) > 3) continue;
                best = d2;
                station = k.Distance + Gap(d - k.Distance);
                lane = side;
                road = p;
                cut = branch;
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
            if (Track.Terrain == null) return BankHeight(x,z,0);
            float h = BankHeight(x,z,Track.Ground(x,z) - .16f);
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
            var p = k.Exploring ? TerrainPose(k.X,k.Z,k.Heading) : Sample(k.Distance,k.Lane,k.Cut);
            // A launch from a boxcar or low roof starts on the deck.
            if (k.Exploring && k.Air<=0 && k.Y-p.Y>.16f)
            {
                p.Y=k.Y;
                p.Grade=p.Pitch=p.Roll=0;
            }
            return p;
        }

        // Project locally while following a road. Away from its shoulder,
        // leave the station at the exit until we actually touch any ribbon.
        // World position and steering are never snapped on reacquisition.
        SimPose FollowGround(SimKart k, float old, float travel, float startX, float startZ)
        {
            int cut = k.Cut;
            if (!k.Exploring)
            {
                var pose = Locate(k,old);
                if (k.OnRoad) return pose;
                // On overlapping verges prefer actual pavement to the apron.
                if (Math.Abs(k.Lane) <= (k.Cut < 0 ? Shoulder : CutShoulder))
                {
                    if (k.OnRamp || !FindPavement(k,out int branch,out float d,out float l,out var adjacent))
                        return pose;
                    return Attach(k,old,cut,branch,d,l,adjacent,travel);
                }
                k.Distance = old;
                k.Cut = cut;
                k.Exploring = true;
                if (k.OnRamp) { k.OnRamp = false; k.Height = 0; k.QueuedTrick = 0; }
                k.BeyondShoulder = 0;
            }
            k.BeyondShoulder += travel;
            // Outside the road projection, sweep the actual movement across
            // the extended finish plane. Use the same travel budget as re-entry
            // and only arm from the final approach, never a distant parallel road.
            float line = ((float)Math.Floor(old / Length) + 1) * Length;
            if (cut < 0 && !k.MissedGate && old > 0 && line-old <= Math.Min(Length*.25f,32+k.BeyondShoulder*1.35f))
            {
                var flag = Sample(0);
                float before = (startX-flag.X)*flag.DX + (startZ-flag.Z)*flag.DZ;
                float after = (k.X-flag.X)*flag.DX + (k.Z-flag.Z)*flag.DZ;
                if (before < 0 && after >= 0 && (k.Air > 0 || DryLand(k.X,k.Z)))
                {
                    old = k.Distance = line + after;
                    k.BeyondShoulder = 0;
                }
            }
            if (FindPavement(k,out int found,out float station,out float lane,out var road))
                return Attach(k,old,cut,found,station,lane,road,k.BeyondShoulder);

            // Signed lateral separation is useful for dismounts on either
            // side. Never use it as a proxy for the actual road surface.
            var exit = Sample(old,0,cut);
            k.Lane = (k.X-exit.X)*exit.DZ - (k.Z-exit.Z)*exit.DX;
            return TerrainPose(k.X,k.Z,k.Heading);
        }

        // Reattachment always restores local interaction. A shortcut has
        // its own distance scale. Allow corner cutting and as much travel as
        // the player actually made, but don't award a skipped block or flag.
        SimPose Attach(SimKart k, float old, int origin, int branch, float station, float lane,
            SimPose road, float travel)
        {
            float ratio = Math.Max(1,Math.Max(Ratio(origin),Ratio(branch)));
            bool crossed = old >= 0 && Math.Floor(station/Length) > Math.Floor(old/Length);
            if (!k.MissedGate && (crossed || station-old > 32 + travel * 1.35f * ratio))
            {
                k.MissedGate = true;
                k.GateDistance = old;
                k.GateCut = origin;
                Say(k,crossed ? "Missed the flag!" : "Missed checkpoint!",1.6f);
            }
            k.Distance = station;
            k.Cut = branch;
            k.Lane = lane;
            k.Exploring = false;
            k.BeyondShoulder = 0;
            return road;
        }

        void CheckGate(SimKart k)
        {
            if (!k.MissedGate || k.Exploring || k.Cut != k.GateCut) return;
            float gap = Gap(k.Distance-k.GateDistance);
            if (Math.Abs(gap) > 12 || Math.Floor((k.GateDistance+gap)/Length) != Math.Floor(k.GateDistance/Length)) return;
            k.Distance = k.GateDistance + gap;
            k.MissedGate = false;
            Say(k,"Checkpoint!");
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
