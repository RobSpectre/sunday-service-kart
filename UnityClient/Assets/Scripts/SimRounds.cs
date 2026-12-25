using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Positions are authoritative at 60 Hz. Each camera interpolates the
    // same ball, with its colour selected by the launching seat.
    public struct SimRound
    {
        public SimPose From, At;
        public int Seat, Gun, Fired, Ended, Target, Station, Slot;
        public bool Hit, Contact;
        internal int AimStation, Passed;
        internal float VX, VY, VZ, Remaining;
    }

    public sealed partial class SimKart
    {
        public float ConfirmedAt = -100;
        public int PaintTags;
        internal int NextTagBoost;
    }

    public sealed partial class SimRace
    {
        public const int PaintCooldown = 27, TrailTicks = 10;
        const float PaintRadius = .23f, BalloonRadius = 1.8f;
        // Original projectile IDs, cadence in ticks, range, flight speed,
        // dispersion and marks. Zero means this driver hasn't found a gun.
        public const int SMG = 1, Shotgun = 2, Rifle = 3, RPG = 4, Sniper = 12,
            Gatling = 13, Cannon = 14, Carbine = 15, Lever = 16, Plasma = 17;

        sealed class Marker
        {
            internal readonly string Name;
            internal readonly int Delay, Marks;
            internal readonly float Range, Speed, Spread;
            internal Marker(string name, int delay, float range, float speed, float spread, int marks)
            {
                Name = name; Delay = delay; Range = range; Speed = speed; Spread = spread; Marks = marks;
            }
        }

        static readonly Marker[] Markers = new Marker[Plasma + 1];
        static SimRace()
        {
            Markers[SMG]     = new Marker("Paint SMG",          4, 160, 255, .009f,  1);
            Markers[Shotgun] = new Marker("Paint Shotgun",     18,  90, 220, .026f,  1);
            Markers[Rifle]   = new Marker("Paint Rifle",        3, 280, 420, .0035f, 2);
            Markers[RPG]     = new Marker("Paint RPG",         60, 180,  74, 0,      6);
            Markers[Sniper]  = new Marker("Paint Sniper",      90, 550, 620, .0007f, 5);
            Markers[Gatling] = new Marker("Paint Gatling",      3, 210, 345, .009f,  1);
            Markers[Cannon]  = new Marker("Paint Hand Cannon", 42, 240, 295, .0028f, 4);
            Markers[Carbine] = new Marker("Burst Carbine",     15, 320, 490, .0022f, 1);
            Markers[Lever]   = new Marker("Lever Paint Rifle", 48, 430, 565, .0014f, 4);
            Markers[Plasma]  = new Marker("Plasma Paint",      25, 165,  86, 0,      3);
        }

        static Marker GunSpec(int gun) => gun > 0 && gun < Markers.Length ? Markers[gun] : null;
        public static string GunName(int gun) => GunSpec(gun)?.Name ?? "No gun";
        public static int GunCooldown(int gun) => GunSpec(gun)?.Delay ?? PaintCooldown;
        static float Drop(int gun) => gun == Plasma ? 0 : 4.905f;
        public readonly List<SimRound> Rounds = new List<SimRound>(32);
        readonly SimPose[] lastBody = new SimPose[GridSize];

        void UpdatePaint(int[] controls)
        {
            int keep = 0;
            foreach (var k in Karts)
            {
                if (k.Finished >= 0 || k.Hit > Time || GunSpec(k.Gun) == null) continue;
                // Space out computer throws. A held player button repeats
                // at a comfortable pace without requiring precise timing.
                bool paint = k.CPU ? (Tick + 21*k.Seat)%153 == 0 || NearBalloons(k) :
                    (Read(controls,k.Seat) & (64 << 5)) != 0;
                bool burst = k.Gun == Carbine && k.BurstLeft > 0;
                if ((paint || burst) && Tick - k.LastPulseTick >= (burst ? 3 : GunCooldown(k.Gun)))
                    Launch(k,burst);
            }

            for (int i = 0; i < Rounds.Count; i++)
            {
                var ball = Rounds[i];
                if (ball.Ended == 0) AdvancePaint(ref ball);
                if (ball.Ended == 0 || Tick - ball.Ended < TrailTicks) Rounds[keep++] = ball;
            }
            if (keep < Rounds.Count) Rounds.RemoveRange(keep,Rounds.Count - keep);
            foreach (var k in Karts)
                lastBody[k.Seat] = new SimPose { X = k.X, Y = k.Y, Z = k.Z };
        }

        void Launch(SimKart k, bool burst)
        {
            float sx = Sin(k.Motion), sz = Cos(k.Motion);
            var spec = Markers[k.Gun];
            float reach = k.Running ? .5f : 1.3f;
            var from = new SimPose { X = k.X + sx*reach, Y = k.Y + 1.4f, Z = k.Z + sz*reach };
            var origin = new SimPose { X = k.X, Y = from.Y, Z = k.Z };
            if (ClearFraction(origin,from,PaintRadius) < 1) from = origin;
            float speed = spec.Speed;
            var ball = new SimRound {
                Seat = k.Seat, Fired = Tick, From = from, At = from, Target = -1,
                Gun = k.Gun, Remaining = spec.Range, Passed = -1,
                AimStation = -1, Station = -1, Slot = -1,
                VX = sx*speed, VZ = sz*speed, VY = 3 - speed*Sin(k.Pitch)
            };
            if (!AimBalloon(k, ref ball, speed) && !AimKart(k, ref ball, speed, sx, sz) && k.CPU && !burst) return;
            k.LastPulseTick = Tick;
            if (k.Gun == Carbine) k.BurstLeft = burst ? k.BurstLeft - 1 : 2;

            // Use a local stream so a scatter of three paintballs cannot
            // affect any other driver's steering or prize rolls.
            uint state = Next(seed ^ unchecked((uint)Tick*0x9e3779b9u) ^ (uint)k.Seat);
            int count = k.Gun == Shotgun ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                state = Next(state);
                float angle = Tau*((state >> 8)/16777216f + i/(float)count);
                state = Next(state);
                float spread = spec.Spread * (.32f + .68f*((state >> 8)/16777216f));
                if (count > 1 && i == 0) spread *= .18f;
                float dx = ball.VX/speed + sz*Sin(angle)*spread;
                float dz = ball.VZ/speed - sx*Sin(angle)*spread;
                float dy = ball.VY/speed + Cos(angle)*spread;
                float scale = speed/(float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
                var paint = ball;
                paint.VX = dx*scale; paint.VY = dy*scale; paint.VZ = dz*scale;
                Rounds.Add(paint);
            }
        }

        bool NearBalloons(SimKart k) => k.UpcomingStation >= 0 && k.Cut < 0 && k.StationGap <= PopRange &&
            Stations[k.UpcomingStation].Type == SimStation.Pop;

        bool AimBalloon(SimKart k, ref SimRound ball, float speed)
        {
            if (!NearBalloons(k)) return false;
            int slot = k.Lane < -BalloonLane/2 ? 0 : k.Lane > BalloonLane/2 ? 2 : 1;
            var target = StationTarget(Stations[k.UpcomingStation],slot);
            var from = ball.From;
            float x = target.X - from.X, y = target.Y - from.Y, z = target.Z - from.Z;
            if (ClearFraction(from,target,PaintRadius) < 1) return false;
            float flight = Math.Max(.001f,(float)Math.Sqrt(x*x+y*y+z*z) / speed);
            ball.VX = x/flight;
            ball.VZ = z/flight;
            ball.VY = y/flight + Drop(ball.Gun)*flight;
            ball.AimStation = k.UpcomingStation;
            ball.Slot = slot;
            return true;
        }

        bool AimKart(SimKart k, ref SimRound ball, float speed, float sx, float sz)
        {
            // Lead the nearest visible kart ahead. For turns, forecast along
            // its current racing line instead of projecting through walls.
            var from = ball.From;
            float nearest = ball.Remaining;
            foreach (var other in Karts)
            {
                if (k == other || other.Finished >= 0 || other.Shield > Time || other.Hit > Time) continue;
                float x = other.X - from.X, z = other.Z - from.Z;
                float along = x*sx + z*sz;
                if (along < 0 || along >= nearest || Math.Abs(x*sz - z*sx) > 2.8f + .44f*along) continue;
                var to = new SimPose { X = other.X, Y = other.Y + 1, Z = other.Z };
                if (ClearFraction(from,to,PaintRadius) < 1) continue;
                float forward = other.Running ? 0 : other.GroundSpeed;
                float flight = Math.Max(.001f,along / Math.Max(10,speed - forward));
                for (int j = 0; j < 3; j++)
                {
                    to = Sample(other.Distance + forward*flight*Ratio(other.Cut),other.Lane,other.Cut);
                    x = to.X - from.X;
                    z = to.Z - from.Z;
                    flight = Math.Max(.001f,(float)Math.Sqrt(x*x+z*z)/speed);
                }
                if (flight*speed > ball.Remaining || x*sx+z*sz < 0) continue;
                ball.VX = x/flight;
                ball.VZ = z/flight;
                ball.VY = (to.Y + other.Height + 1 - from.Y)/flight + Drop(ball.Gun)*flight;
                nearest = along;
            }
            return nearest < ball.Remaining;
        }

        // Sweep against moving karts in relative space to avoid skipping a
        // fast crossing. Ignore resets, which can teleport across the track.
        static float Entry(SimPose from, SimPose to, SimPose prev, SimKart k)
        {
            float ox = k.X-prev.X, oy = k.Y-prev.Y, oz = k.Z-prev.Z;
            if (ox*ox+oy*oy+oz*oz > 9) ox = oy = oz = 0;
            float x = from.X-k.X+ox, z = from.Z-k.Z+oz, y = from.Y-k.Y+oy-1.1f;
            float dx = to.X-from.X-ox, dz = to.Z-from.Z-oz, dy = to.Y-from.Y-oy;
            return SphereEntry(x,y,z,dx,dy,dz,k.Running ? .87f : 1.6f);
        }

        static float SphereEntry(float x,float y,float z,float dx,float dy,float dz,float radius)
        {
            float c = x*x+y*y+z*z - radius*radius;
            if (c <= 0) return 0;
            float dot = x*dx+y*dy+z*dz, length = dx*dx+dy*dy+dz*dz;
            float discriminant = dot*dot - length*c;
            if (dot >= 0 || discriminant < 0) return 2;
            return (-dot - (float)Math.Sqrt(discriminant))/length;
        }

        void AdvancePaint(ref SimRound ball)
        {
            var a = ball.From = ball.At;
            float speed = Markers[ball.Gun].Speed;
            float travel = Math.Min(ball.Remaining, speed*Dt);
            float dt = travel / speed, drop = Drop(ball.Gun)*dt;
            ball.Remaining -= travel;
            var b = new SimPose {
                X = a.X + ball.VX*dt, Z = a.Z + ball.VZ*dt,
                Y = a.Y + (ball.VY - drop)*dt
            };
            ball.VY -= 2*drop;
            float limit = ClearFraction(a,b,PaintRadius);
            float floor = TerrainPose(b.X,b.Z,0).Y + PaintRadius;
            if (b.Y < floor && a.Y > b.Y) limit = Math.Min(limit,Clamp((a.Y-floor)/(a.Y-b.Y),0,1));
            var owner = Karts[ball.Seat];
            if (ball.AimStation >= 0)
            {
                // Each driver's targets are independent. Another kart can't
                // intercept a throw, but the road and scenery still can.
                var station = Stations[ball.AimStation];
                var p = StationTarget(station,ball.Slot);
                float t = SphereEntry(a.X-p.X,a.Y-p.Y,a.Z-p.Z,b.X-a.X,b.Y-a.Y,b.Z-a.Z,BalloonRadius+PaintRadius);
                if (t < limit)
                {
                    limit = t;
                    if (owner.CollectStar(station,ball.Slot,Time))
                    {
                        ball.Station = station.Index;
                        UpdateStation(owner,owner.Distance);
                    }
                }
            }
            else
            {
                float cover = limit;
                int target = PaintTarget(ball,a,b,ref limit);
                if (ball.Gun == Lever && ball.Passed < 0 && target >= 0 &&
                    Tag(ref ball,Karts[target],Markers[Lever].Marks))
                {
                    ball.Passed = target;
                    limit = cover;
                    target = PaintTarget(ball,a,b,ref limit);
                }
                if (target >= 0) ball.Target = target;
            }
            ball.At = Between(a,b,limit);
            if (limit >= 1 && ball.Remaining > 0) return;
            ball.Ended = Tick;
            ball.Contact = limit < 1;
            if (ball.AimStation >= 0) return;
            int marks = Markers[ball.Gun].Marks;
            if (ball.Gun == RPG || ball.Gun == Plasma)
            {
                float radius = ball.Gun == Plasma ? 4 : 6;
                int direct = ball.Target;
                foreach (var k in Karts)
                {
                    if (k.Seat == ball.Seat) continue;
                    float x = k.X-ball.At.X, y = k.Y+1-ball.At.Y, z = k.Z-ball.At.Z;
                    if (x*x+y*y+z*z > radius*radius) continue;
                    var p = new SimPose { X = k.X, Y = k.Y+1, Z = k.Z };
                    if (ClearFraction(ball.At,p) < 1) continue;
                    Tag(ref ball,k,ball.Gun == Plasma && k.Seat != direct ? 1 : marks);
                }
            }
            else if (ball.Target >= 0 && ball.Target != ball.Passed)
                Tag(ref ball,Karts[ball.Target],ball.Gun == Lever ? 2 : marks);
        }

        int PaintTarget(SimRound ball, SimPose a, SimPose b, ref float limit)
        {
            int target = -1;
            foreach (var k in Karts)
            {
                if (k.Seat == ball.Seat || k.Seat == ball.Passed || k.Finished >= 0 || k.Hit > Time) continue;
                float t = Entry(a,b,lastBody[k.Seat],k);
                if (t >= limit) continue;
                limit = t;
                target = k.Seat;
            }
            return target;
        }

        bool Tag(ref SimRound ball, SimKart target, int marks)
        {
            if (target.Finished >= 0 || target.Hit > Time || target.Shield > Time) return false;
            // Don't stop a racer in the run-up or flight through a hoop.
            // A standing start on the ramp cannot reach the scoring plane.
            if (!target.Running && target.UpcomingStation >= 0 && target.StationGap < 42 &&
                Stations[target.UpcomingStation].Type == SimStation.Ramp) return false;
            var owner = Karts[ball.Seat];
            ball.Hit = true;
            ball.Target = target.Seat;
            target.TaggedAt = owner.ConfirmedAt = Time;
            owner.PaintTags++;
            target.DriverHP = Math.Max(0,target.DriverHP - marks*(target.Running ? 16 : 6));
            if (!target.Running) target.KartHP = Math.Max(0,target.KartHP - marks*7);
            if (target.DriverHP == 0 || target.KartHP == 0)
            {
                StopKart(target);
                target.Hopping = target.Rail = target.OnRamp = false;
                target.Air = target.Height = target.VerticalSpeed = 0;
                target.Chain = target.SideHop = 0;
                RoadPose(target,Sample(target.Distance,target.Lane,target.Cut),target.Lane);
                bool timeout = target.DriverHP == 0;
                target.Hit = Time + (timeout ? 1.5f : 1.25f);
                Say(target,timeout ? "Time out!" : "Quick repair!",target.Hit-Time);
            }
            if (!owner.Running && owner.Finished < 0 && owner.Hit <= Time && Tick >= owner.NextTagBoost)
            {
                owner.NextTagBoost = Tick + PaintCooldown;
                Boost(owner,46,.65f,2);
                Say(owner,"Paint tag! +1");
            }
            return true;
        }

        void Repair(SimKart k)
        {
            if (k.DriverHP == 0) k.DriverHP = 100;
            if (k.KartHP == 0) k.KartHP = 100;
            k.Hit = 0;
            k.Shield = Time + 1.5f;
            Say(k,"Back in play!");
        }
    }
}
