using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Keep fired ammunition independent of the weapon the driver equips
    // next. The renderer reads these positions and never advances them.
    public struct SimRound
    {
        public SimPose From, At;
        public int Seat, Kind, Fired, Ended;
        public bool Hit, Contact;
        internal int PiercedSeat, PierceTick;
        internal float VX, VY, VZ, Remaining, Speed;
    }

    public sealed partial class SimKart
    {
        public float ConfirmedAt = -100;
        internal bool MouseAim;
        internal int BurstLeft;
        internal int LockSeat = -1, LockWeapon = -1, FreeAimUntil;
    }

    public sealed partial class SimRace
    {
        // The stunt modifier is unused by runners. The direction nibbles
        // distinguish mouse / right-stick aim from the keyboard controls.
        public const int MouseAimBit = 256 << 5;
        public const int TrailTicks = 10;
        public const float PlasmaRadius = 4;
        public readonly List<SimRound> Rounds = new List<SimRound>(32);
        readonly SimPose[] lastBody = new SimPose[DriverCount];

        static float MuzzleSpeed(int kind) => kind == Sniper ? 620 : kind == RPG ? 74 :
            kind == Cannon ? 295 : kind == Carbine ? 490 :
            kind == Lever ? 565 : kind == Plasma ? 86 :
            kind == 1 ? 255 : kind == 2 ? 220 : kind == Gatling ? 345 : 420;
        static float Spread(int kind) => kind == Sniper ? .0007f : kind == RPG ? 0 :
            kind == Cannon ? .0028f : kind == Carbine ? .0022f :
            kind == Lever ? .0014f : kind == Plasma ? 0 :
            kind == 1 ? .009f : kind == 2 ? .026f : kind == Gatling ? .009f : .0035f;

        // The reticle and launch share one solution. Every projectile flies
        // freely after release, so braking, swerving or diving can still dodge it.
        internal SimPose Lead(SimKart k, SimKart rival)
        {
            if (rival == null || k.Find == 0 || Melee(k.Find) || k.Find == Zap || k.Find == SnapHook) return AimPoint(k,rival);
            if (k.MouseAim)
            {
                // The mouse fires down the barrel. Show the point on that
                // ray at target depth rather than snapping to the target.
                var point = AimPoint(k,rival);
                float dx = point.X-k.X, dz = point.Z-k.Z;
                float length = (float)Math.Sqrt(dx*dx+dz*dz);
                point.X = k.X+Sin(k.Heading)*length;
                point.Z = k.Z+Cos(k.Heading)*length;
                point.Y = k.Y+1.6f+length*Sin(k.AimPitch)/Cos(k.AimPitch);
                return point;
            }
            return Intercept(k,rival,out var aim) ? aim : AimPoint(k,null);
        }

        bool Intercept(SimKart k, SimKart rival, out SimPose point)
        {
            point = AimPoint(k,rival);
            float speed = MuzzleSpeed(k.Find);
            float forward = rival.GroundSpeed*(rival.Reversing ? -1 : 1);
            float cross = rival.Running ? rival.Strafe*FootScale : 0;
            float vx = Sin(rival.Motion)*forward + Cos(rival.Motion)*cross;
            float vz = Cos(rival.Motion)*forward - Sin(rival.Motion)*cross;
            float dx = point.X-k.X, dz = point.Z-k.Z, dy = point.Y-k.Y-1.6f;
            float dot = dx*vx + dz*vz, gap = speed*speed - vx*vx - vz*vz;
            float t = 0, lift = 0;
            // Solve |offset + velocity*t| = muzzleSpeed*t, including the
            // closing speed. Refine the vertical offset for gravity and grade.
            for (int pass=0;pass<3;pass++)
            {
                float distance2 = dx*dx+dz*dz+(dy+lift)*(dy+lift);
                float disc = dot*dot + gap*distance2;
                if (disc < 0) return false;
                float divisor = (float)Math.Sqrt(disc)-dot;
                if (divisor <= 0) return false;
                t = distance2/divisor;
                if (speed*t > Reach(k.Find)) return false;
                lift = k.Find==Plasma ? 0 : 4.905f*t*t;
                if (rival.Air<=0 && Track.Terrain!=null)
                    lift += Track.Ground(rival.X+vx*t,rival.Z+vz*t)-Track.Ground(rival.X,rival.Z);
            }
            point.X += vx*t;
            point.Z += vz*t;
            point.Y += lift;
            return true;
        }

        void FireRounds(SimKart k)
        {
            int kind = k.Find;
            var a = PulseOrigin(k);
            float x = k.PulseEnd.X-a.X, y = k.PulseEnd.Y-a.Y, z = k.PulseEnd.Z-a.Z;
            float norm = (float)Math.Sqrt(x*x+y*y+z*z);
            if (norm < .001f) return;
            x/=norm; y/=norm; z/=norm;
            // Hash the launch event separately from item rolls and bots.
            uint state = Next(seed ^ ((uint)Tick*0x9e3779b9u) ^ (uint)k.Seat);
            int count = kind == 2 ? 3 : 1;
            for (int pellet=0; pellet<count; ++pellet)
            {
                state = Next(state);
                float angle = Tau*((state>>8)/16777216f + pellet/(float)count);
                state = Next(state);
                float spread = Spread(kind) * (.32f+.68f*((state>>8)/16777216f));
                if (kind==2 && pellet==0) spread *= .18f;
                float dx=x+Cos(k.Heading)*Sin(angle)*spread, dz=z-Sin(k.Heading)*Sin(angle)*spread;
                float dy=y+Cos(angle)*spread;
                float speed = MuzzleSpeed(kind), scale = speed/(float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
                Rounds.Add(new SimRound {
                    Seat=k.Seat, Kind=kind, Fired=Tick, From=a, At=a, Remaining=Reach(kind), PiercedSeat=-1,
                    VX=dx*scale, VY=dy*scale, VZ=dz*scale, Speed=speed
                });
            }
        }

        // Sweep a line against the moving target in relative space. Scaling
        // by the body dimensions turns its ellipsoid into a unit sphere.
        static float BodyEntry(SimPose a, SimPose b, SimPose prev, SimKart r)
        {
            float width = r.Running ? .58f*r.Driver.Width : 1.19f;
            float height = r.Running ? (r.Sliding ? .61f : 1.14f)*r.Driver.Height : 1.31f;
            float ox = r.X-prev.X, oy = r.Y-prev.Y, oz = r.Z-prev.Z;
            // Ignore teleports from a reset or returning through a door.
            if (ox*ox+oy*oy+oz*oz > 9) { ox=oy=oz=0; }
            float x=(a.X-r.X+ox)/width, z=(a.Z-r.Z+oz)/width, y=(a.Y-r.Y+oy)/height-1;
            float dx=(b.X-a.X-ox)/width, dz=(b.Z-a.Z-oz)/width, dy=(b.Y-a.Y-oy)/height;
            float c=x*x+y*y+z*z-1;
            if (c<=0) return 0;
            float dot=x*dx+y*dy+z*dz, length=dx*dx+dy*dy+dz*dz;
            float disc=dot*dot-length*c;
            if (dot>=0 || disc<0) return 2;
            return (-dot-(float)Math.Sqrt(disc))/length;
        }

        void UpdateRounds()
        {
            int keep=0;
            for (int i=0;i<Rounds.Count;i++)
            {
                var round = Rounds[i];
                if (round.Ended==0) AdvanceRound(ref round);
                // Keep final streaks briefly for low frame rate displays.
                if (round.Ended==0 || Tick-round.Ended<TrailTicks) Rounds[keep++]=round;
            }
            if (keep<Rounds.Count) Rounds.RemoveRange(keep,Rounds.Count-keep);
            foreach(var r in Karts) lastBody[r.Seat]=new SimPose {X=r.X,Y=r.Y,Z=r.Z};
        }

        void AdvanceRound(ref SimRound shot)
        {
            var owner = Karts[shot.Seat];
            float travel = Math.Min(shot.Remaining,shot.Speed*Dt);
            float dt = travel/shot.Speed;
            var a = shot.At;
            float drop=shot.Kind==Plasma ? 0 : 4.905f*dt;
            var b = new SimPose { X=a.X+shot.VX*dt, Y=a.Y+(shot.VY-drop)*dt, Z=a.Z+shot.VZ*dt };
            shot.From = a;
            shot.VY -= 2*drop;
            shot.Remaining -= travel;
            float limit = ClearFraction(a,b,shot.Kind==RPG ? .12f : shot.Kind==Plasma ? .2f : .012f);
            float floor = Track.Terrain==null ? 0 : Track.Ground(b.X,b.Z);
            if (b.Y<floor && a.Y>b.Y) limit=Math.Min(limit,Clamp((a.Y-floor)/(a.Y-b.Y),0,1));
            float cover=limit;
            var victim=RoundTarget(shot.Seat,shot.PiercedSeat,a,b,ref limit);
            if (shot.Kind==Lever && shot.PiercedSeat<0 && victim!=null && CanTag(owner,victim))
            {
                // A second driver may be inside this very same tick's sweep.
                // Reuse the cover distance and never hit the first seat twice.
                Mark(owner,victim,Lever);
                shot.PiercedSeat=victim.Seat;
                shot.PierceTick=Tick;
                shot.Hit=true;
                limit=cover;
                victim=RoundTarget(shot.Seat,shot.PiercedSeat,a,b,ref limit);
            }
            shot.At = Between(a,b,limit);
            if (limit>=1 && shot.Remaining>0) return;
            shot.Ended = Tick;
            shot.Contact = limit<1;
            if (shot.Kind==RPG || shot.Kind==Plasma)
            {
                bool orb=shot.Kind==Plasma;
                float radius=orb ? PlasmaRadius : BlastRadius;
                foreach (var rival in Karts)
                {
                    if (!CanTag(owner,rival)) continue;
                    var p=AimPoint(owner,rival);
                    float dx=p.X-shot.At.X, dy=p.Y-shot.At.Y, dz=p.Z-shot.At.Z;
                    if (dx*dx+dy*dy+dz*dz > radius*radius || ClearFraction(shot.At,p)<1) continue;
                    Mark(owner,rival,shot.Kind,orb && rival!=victim ? 1 : 0);
                    shot.Hit=true;
                }
                if (!orb && !InSafeZone(owner)) BlastArea(shot.At,BlastRadius,75);
            }
            else if (victim!=null && CanTag(owner,victim))
            {
                Mark(owner,victim,shot.Kind,shot.Kind==Lever ? 2 : 0);
                shot.Hit=true;
            }
        }

        SimKart RoundTarget(int owner,int skip,SimPose a,SimPose b,ref float limit)
        {
            SimKart victim=null;
            foreach (var rival in Karts)
            {
                if (rival.Seat==owner || rival.Seat==skip || rival.Finished>=0 || rival.Down || InSafeZone(rival)) continue;
                float t=BodyEntry(a,b,lastBody[rival.Seat],rival);
                if (t>=limit) continue;
                limit=t;
                victim=rival;
            }
            return victim;
        }
    }
}
