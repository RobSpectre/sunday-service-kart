using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public SimPose ParkedPose;
        internal bool ParkedOffTrack;
        internal float ReturnStartTravel;
        internal int AbandonTick = int.MaxValue;
        // Not one button since the landing.
        internal bool HandsOff;
        // Knocked out and on hands and knees until back at the kart. Each
        // press of a jump button winds up the scramble.
        public bool Crawling => Running && MustReturn && !Flying;
        public float Scramble { get; internal set; }
        // How long a press on the run back that came too early still counts,
        // and how long one that came too late does not.
        internal int BoardUntil, HurryUntil, SteppedOut;
    }

    public sealed partial class SimRace
    {
        public const int BoardBit = 32 << 5;
        const float BoardRange = 5.5f;
        const float ReturnRange = 2.65f;
        // As far as anyone runs before the spare kart is there.
        const float NearHome = 10*RunSpeed;

        static void Park(SimKart k)
        {
            k.ParkedDistance = k.Distance;
            k.ParkedLane = k.Lane;
            k.ParkedCut = k.Cut;
            k.ParkedOffTrack = k.Exploring;
            k.ParkedPose = new SimPose {
                X=k.X, Y=k.Y-k.Height, Z=k.Z, Yaw=k.Heading,
                Pitch=k.Air > 0 ? 0 : k.Pitch, Roll=k.RoadRoll
            };
        }

        public bool AtKart(SimKart k)
        {
            var p = k.ParkedPose;
            float dx = k.X-p.X, dz = k.Z-p.Z;
            return k.Running && !k.Flying && !k.WreckFlying && k.Air <= 0 &&
                (!k.MustReturn || k.Travel-k.ReturnStartTravel >= .45f) && Math.Abs(k.Y-p.Y) < 2.5f &&
                dx*dx+dz*dz <= ReturnRange*ReturnRange && ClearReach(k,p);
        }

        static void FaceKart(SimKart k)
        {
            k.Heading = k.Motion = Bearing(k.ParkedPose.X-k.X,k.ParkedPose.Z-k.Z);
            k.AimPitch = 0;
        }

        // Nobody hits the button just as they reach the kart, and one that
        // takes its driver in by itself is quicker than the thumb. A press
        // this close to it, before or after, was meant for getting in.
        const int HurriedThumb = 45;

        void Remount(SimKart k)
        {
            StopKart(k);
            k.HurryUntil = Tick;
            if (k.MustReturn)
            {
                // Some of the paint came off on the grass.
                k.PaintOn *= .5f;
                k.HurryUntil += HurriedThumb;
                // As after a crash, so nobody is thrown out again and again.
                // Hopping out and in on purpose is no shelter.
                k.Shield = Math.Max(k.Shield,Time+Rest(k,k.LaunchedAt,Time));
            }
            k.Running = k.ManualAim = k.MustReturn = false;
            k.ReturnTick = 0;
            k.AimPitch = 0;
            k.Cut = k.ParkedCut;
            // Whoever ran all the way round and was nearly back at the kart
            // keeps that lap.
            bool round = k.ParkedDistance < 0 && k.ParkedDistance+Length < k.Distance+NearHome;
            k.Distance = k.ParkedDistance+(round ? Length : 0);
            k.Exploring = k.ParkedOffTrack;
            RoadPose(k,k.ParkedPose,k.ParkedLane);
            k.RoadYaw = k.Exploring ? k.Heading : Sample(k.Distance,0,k.Cut).Yaw;
            Say(k,"Back in!");
        }

        void VehicleActions(int[] controls)
        {
            foreach (var k in Karts)
            {
                int bits = k.CPU ? 0 : Read(controls,k.Seat);
                TakeOnLanding(k,ref bits);
                if (k.Finished >= 0 || k.Hit > Time || k.Air > 0 || k.Rail || k.OnRamp) continue;
                bool recall = (bits & (128 << 5)) != 0;
                if (AircraftAction(k,bits)) continue;
                // No delivery, swap or reset shortcut after a paint launch.
                // Reset turns the camera towards the kart for the run back.
                if (k.MustReturn)
                {
                    if (recall || k.CPU) FaceKart(k);
                    // Home is the only place anyone crawls to, so whoever
                    // gets there climbs in, whatever they were pressing.
                    // The youngest only hold the gas.
                    const int scramble = (1 << 5) | DodgeInput | SlideInput;
                    if ((bits & (255 << 5) & ~scramble) != 0) k.HandsOff = false;
                    if ((bits & (BoardBit | scramble)) != 0) k.BoardUntil = Tick+HurriedThumb;
                    bool ready = k.CPU || k.HandsOff || Tick <= k.BoardUntil;
                    if (Time > k.Landed && !recall && AtKart(k)) Remount(k);
                    // The way back can be shut off by a wall. After ten seconds
                    // either button does, and a rival needs none.
                    else if (!k.Flying && Tick >= k.AbandonTick && (ready || recall)) Remount(k);
                    continue;
                }
                if (k.Running && (recall || (Tick >= k.ReturnTick && (k.CPU || k.ReturnTick > 0))))
                {
                    // A displaced driver or a disconnected seat can always
                    // resume at their own station, even across a fork.
                    Board(k,0);
                    if (!recall) k.HurryUntil += HurriedThumb;
                    continue;
                }
                bool slid = (bits & BoardBit) == 0 && k.Running && k.Sliding;
                if (((bits & BoardBit) == 0 && !slid) || recall) continue;
                if (!k.Running)
                {
                    if (Tick <= k.HurryUntil) continue;
                    Park(k);
                    LeaveKart(k);
                    Say(k,"On foot!");
                    continue;
                }
                if (k.ReturnTick > Tick) continue;
                SimKart closest = null;
                float best = BoardRange * BoardRange;
                foreach (var other in Karts)
                {
                    if (other.Finished >= 0 || other.Hit > Time || other.MustReturn ||
                        (other != k && (Tick < other.BoardLock || other.Shield > Time)) ||
                        (!other.Running && (other.Air > 0 || other.Rail || other.OnRamp))) continue;
                    int cut = other.Running ? other.ParkedCut : other.Cut;
                    float d = other.Running ? other.ParkedDistance : other.Distance;
                    if (cut != k.Cut || Math.Abs(d-k.Distance) > BoardRange*Ratio(cut)) continue;
                    var p = other.Running ? other.ParkedPose :
                        new SimPose { X=other.X, Y=other.Y, Z=other.Z };
                    float x = p.X-k.X, z = p.Z-k.Z, gap = x*x + z*z;
                    if (gap > best || (gap == best && closest != null && other != k) || (slid && !SlidesInto(k,p)) ||
                        Math.Abs(p.Y-k.Y) > 2.5f || !ClearReach(k,p)) continue;
                    best = gap;
                    closest = other;
                }
                if (closest == null)
                {
                    if (slid) continue;
                    Board(k,k.Lane);
                    Say(k,"Kart delivered!");
                    continue;
                }
                float targetLane = closest.Running ? closest.ParkedLane : closest.Lane;
                if (closest == k && (k.ParkedOffTrack || k.Exploring)) Remount(k);
                else
                {
                    if (closest != k) SwapKart(k,closest);
                    Board(k,targetLane);
                }
                if (slid) k.HurryUntil = Tick+HurriedThumb;
            }
        }

        bool ClearReach(SimKart k, SimPose p)
        {
            var from = new SimPose { X=k.X, Y=k.Y+1, Z=k.Z };
            p.Y++;
            return ClearFraction(from,p,.33f) >= 1;
        }

        static void StopKart(SimKart k)
        {
            k.Speed = k.Shove = k.Turn = k.SteerRate = k.DriftYaw = k.ResetTimer = k.BeyondShoulder = 0;
            k.Boost = k.Draft = k.Turbo = k.Charge = k.Grind = 0;
            k.Boosts.Clear();
            k.Slide = k.Level = k.JumpLevel = k.JumpTicks = k.QueuedTrick = k.BurstLeft = 0;
            k.Braking = k.Burnout = false;
            k.Park();
            k.StopFootwork();
        }

        static void RoadPose(SimKart k, SimPose p, float lane)
        {
            k.X = p.X; k.Y = p.Y + k.Height; k.Z = p.Z;
            k.Motion = k.Heading = k.RoadYaw = p.Yaw;
            k.Pitch = p.Pitch; k.RoadRoll = p.Roll;
            k.GuideLane = k.Lane = lane;
            k.Offroad = !k.OnRoad;
        }

        void LeaveKart(SimKart k)
        {
            StopKart(k);
            k.SteppedOut = Tick;
            k.Running = true;
            float side = k.Lane > 0 ? -1.85f : 1.85f;
            for (int i = 0; i < 2; i++, side = -side)
            {
                var p = k.Exploring ? FootGround(k.X+Cos(k.Heading)*side,k.Z-Sin(k.Heading)*side,k.Heading,Level(k))
                    : Sample(k.Distance,k.Lane+side,k.Cut);
                if (SolidAt(p.X,p.Y,p.Z) || !DryLand(p.X,p.Z) || !ClearReach(k,p)) continue;
                RoadPose(k,p,k.Exploring ? k.Lane : k.Lane+side);
                break;
            }
        }

        void Board(SimKart k, float lane)
        {
            StopKart(k);
            k.HurryUntil = Tick;
            k.Running = k.ManualAim = k.Exploring = false;
            k.AimPitch = 0;
            k.ReturnTick = 0;
            // Keep the driver's earned distance, never the other driver's
            // timing point. A reset likewise recalls only the empty vehicle.
            var p = Sample(k.Distance,lane,k.Cut);
            if (SolidAt(p.X,p.Y,p.Z,1.3f) || !DryLand(p.X,p.Z))
            {
                lane = 0;
                p = Sample(k.Distance,0,k.Cut);
            }
            RoadPose(k,p,lane);
            Say(k,"Back in!");
        }

        static void AssignKart(SimKart k, int id, int vehicle, SimSetup setup, int hp)
        {
            k.KartId = id;
            k.Vehicle = vehicle;
            k.Setup = setup.Part(3,k.Setup.Line);
            k.KartHP = hp;
            float speed = k.Setup.TopSpeed(vehicle);
            k.Pace *= speed / k.BaseSpeed;
            k.BaseSpeed = speed;
        }

        void SwapKart(SimKart k, SimKart other)
        {
            int id = k.KartId, vehicle = k.Vehicle, hp = k.KartHP;
            var setup = k.Setup;
            AssignKart(k,other.KartId,other.Vehicle,other.Setup,other.KartHP);
            AssignKart(other,id,vehicle,setup,hp);
            bool occupied = !other.Running;
            if (occupied) LeaveKart(other);
            other.ParkedDistance = k.ParkedDistance;
            other.ParkedLane = k.ParkedLane;
            other.ParkedCut = k.ParkedCut;
            other.ParkedPose = k.ParkedPose;
            other.ParkedOffTrack = k.ParkedOffTrack;
            if (Battle)
            {
                var ride=k.Ride;
                k.Ride=other.Ride;
                other.Ride=ride;
                float damage=k.KartScratch;
                k.KartScratch=other.KartScratch;
                other.KartScratch=damage;
                return;
            }
            // Prevent a chain of steals within one tick. A player who was
            // already exploring may stay on foot as long as they like.
            k.BoardLock = other.BoardLock = Tick + 120;
            if (occupied) other.ReturnTick = Tick + 90;
            Say(other,"Kart swap!",1.4f);
        }

        // Bits 24..30 are held, never edges. Zero keeps keyboard assistance.
        // The room strips action edges (5..14) between updates. On foot
        // reserve the low steering bits for the mouse and a held jump,
        // keeping 6 strafe bits.
        public const int MouseAimBit = 1 << 15;
        internal static int PackSteering(int pressure,bool walking,bool jump = false) =>
            walking ? ((pressure & 252) << 15) | (jump ? FootJumpBit : 0) : pressure << 15;

        // Keep the sign, steering-assist (23) and room-ready (14) bits free.
        // On foot a held jump has its own bit, so the kart's charge bit
        // carries a half-step of pitch. Centre and full deflection are unchanged.
        public static int PackAim(float x,float y)
        {
            int yaw = 8+(int)Math.Round(Clamp(x,-1,1)*7);
            int pitch = 8+(int)Math.Round(Clamp(y,-1,1)*6);
            return (yaw << 24) | ((pitch >> 1) << 28) | ((pitch & 1) << 4);
        }

        static float AimResponse(int value,int steps)
        {
            float a = value == 0 ? 0 : (value-8)/(float)steps;
            return a*(.29f+.71f*Math.Abs(a));
        }

        void ReadAim(SimKart k,int bits)
        {
            int axes = (bits >> 24) & 127;
            k.ManualAim = axes != 0;
            k.MouseAim = k.ManualAim && (bits & MouseAimBit) != 0;
            if (!k.ManualAim || k.MouseAim || k.LockGun != k.Gun)
            {
                k.LockSeat = -1;
                k.LockGun = k.Gun;
                k.FreeAimUntil = 0;
            }
            if (!k.ManualAim) { k.AimPitch = 0; return; }
            float x = AimResponse(axes & 15,7), y = AimResponse(((axes >> 4) << 1) | ((bits >> 4) & 1),6);
            if (!k.MouseAim && x*x+y*y > .045f)
            {
                k.LockSeat = -1;
                k.FreeAimUntil = Tick+8;
            }
            k.Heading = Angle(k.Heading + x*3.8f*Dt);
            k.AimPitch = Clamp(k.AimPitch + y*1.9f*Dt,-.49f,.62f);
        }

        SimPose FootGround(float x,float z,float yaw,float level) => TerrainPose(x,z,yaw,level);

        bool ClearStep(SimPose from,SimPose to)
        {
            if (Arena!=null) return Arena.Fits(to.X,to.Z,from.Y,.55f,from.X,from.Z);
            if (Math.Abs(from.Y-to.Y)>1.1f || !DryLand(to.X,to.Z) || SolidAt(to.X,to.Y,to.Z)) return false;
            from.Y++; to.Y++;
            return ClearFraction(from,to,.33f) >= 1;
        }

        void Walk(SimKart k, int bits)
        {
            if (k.CPU) bits = RivalFeet(k);
            if ((bits & BoardBit) != 0) bits &= ~31;
            // Nobody aims a blaster on their knees.
            ReadAim(k,k.Crawling ? 0 : bits);
            float yaw = k.Heading;
            float level = Level(k);
            var start = FootGround(k.X,k.Z,k.RoadYaw,level);
            Footwork(k,bits,out float vx,out float vz);
            // A crawl turns towards the kart by itself.
            if (k.Crawling) yaw = k.Heading;
            float dx = vx*Dt, dz = vz*Dt;
            var p = FootGround(k.X+dx,k.Z+dz,k.RoadYaw,level);
            if (!ClearStep(start,p))
            {
                // Slide along the open axis instead of sticking at a fence.
                p = FootGround(k.X+dx,k.Z,k.RoadYaw,level);
                if (!ClearStep(start,p)) p = FootGround(k.X,k.Z+dz,k.RoadYaw,level);
                if (!ClearStep(start,p)) p = start;
            }
            dx = p.X-k.X; dz = p.Z-k.Z;
            k.WalkVX = dx/Dt;
            k.WalkVZ = dz/Dt;
            float travel = (float)Math.Sqrt(dx*dx+dz*dz);
            k.Travel += travel;
            k.Speed = travel / (Dt*PaceScale);
            k.X = p.X; k.Z = p.Z;
            // The return walk is physical only. A launch, even over the
            // finish stripe, cannot advance a timing point or take a fork.
            if (!k.MustReturn)
            {
                // Use the same pavement re-entry as a kart.
                var road = DrivingSurface(k,k.Distance,start.X,start.Z);
                k.RoadYaw = road.Yaw;
                k.GuideLane = k.Lane;
            }
            p = Ramp(k,p);
            Land(k,p);
            k.Y = p.Y+k.Height;
            k.Pitch = k.RoadRoll = 0;
            k.Offroad = !k.OnRoad;
            if (!k.ManualAim && !k.MustReturn && !k.Exploring) yaw = k.RoadYaw;
            k.Motion = k.Heading = yaw;
        }

        // Index the course surface for paintball contact, spectators and water.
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

        internal bool OnMap(float x, float z)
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
        float RoadEdge(Cell cell, float x, float z, out SimPose nearest, float level = float.NaN)
        {
            nearest = default(SimPose);
            float best = float.MaxValue;
            if (cell == null) return best;
            foreach (Edge edge in cell.Roads)
            {
                float d2 = SegmentDistance(edge,x,z,out float station,out float px,out float pz);
                if (d2 > 18*18 || Overhead(edge,station,level)) continue;
                float width = edge.Line != 0 ? 4.9f : Math.Abs(station-BridgeStation) <= 42 ? 15.205f : 14.4f;
                float gap = (float)Math.Sqrt(d2) - width;
                // Standing on a bridge, its deck hides the road underneath.
                if (edge.Line == 0 && gap <= 0 && OnDeck(station)) gap -= 100;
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

        public SimPose TerrainPose(float x, float z, float heading, float level = float.NaN)
        {
            if (Arena != null) return new SimPose { X=x, Z=z, Y=Arena.Floor(x,z), Yaw=heading };
            float dx = Sin(heading), dz = Cos(heading);
            var bridge = BridgeStation >= 0 ? Sample(BridgeStation) : default(SimPose);
            float gx = (GroundY(x+1,z,bridge)-GroundY(x-1,z,bridge))*.5f;
            float gz = (GroundY(x,z+1,bridge)-GroundY(x,z-1,bridge))*.5f;
            float y = GroundY(x,z,bridge);
            float gap = RoadEdge(At(x,z),x,z,out var road,level);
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

        bool Rescue(SimKart k)
        {
            // Cut-offs are narrower than their steering tolerance. Check
            // water at the outer edge even before leaving the timed ribbon.
            if (k.Cut < 0 || Math.Abs(k.Lane) < 4.9f) return false;
            bool outside = !OnMap(k.X,k.Z);
            if (!outside && (k.Air > 0 || DryLand(k.X,k.Z))) return false;
            Reset(k);
            Say(k, outside ? "Map edge!" : "Splash!");
            return true;
        }
    }
}
