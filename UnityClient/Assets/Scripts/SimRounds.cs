using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Positions are authoritative at 60 Hz. Each camera interpolates the
    // same ball, with its colour selected by the launching seat.
    public struct SimRound
    {
        public SimPose From, At;
        public int Seat, Fired, Ended, Target;
        public bool Hit, Contact;
        internal float VX, VY, VZ;
    }

    public sealed partial class SimKart
    {
        public float ConfirmedAt = -100;
        public int PaintTags;
    }

    public sealed partial class SimRace
    {
        public const int PaintCooldown = 27, TrailTicks = 10;
        const float PaintSpeed = 45, PaintRange = 48, PaintRadius = .23f;
        public readonly List<SimRound> Rounds = new List<SimRound>(32);
        readonly SimPose[] lastBody = new SimPose[GridSize];

        void UpdatePaint(int[] controls)
        {
            int keep = 0;
            foreach (var k in Karts)
            {
                if (k.Finished >= 0) continue;
                // Space out computer throws. A held player button repeats
                // at a comfortable pace without requiring precise timing.
                bool paint = k.CPU ? (Tick + 21*k.Seat)%153 == 0 : (Read(controls,k.Seat) & (64 << 5)) != 0;
                if (paint && Tick - k.LastPulseTick >= PaintCooldown) Launch(k);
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

        void Launch(SimKart k)
        {
            float sx = Sin(k.Motion), sz = Cos(k.Motion);
            var from = new SimPose { X = k.X + sx*1.3f, Y = k.Y + 1.4f, Z = k.Z + sz*1.3f };
            float speed = k.GroundSpeed + PaintSpeed;
            var ball = new SimRound {
                Seat = k.Seat, Fired = Tick, From = from, At = from, Target = -1,
                VX = sx*speed, VZ = sz*speed, VY = 3 - speed*Sin(k.Pitch)
            };

            // Lead the nearest visible kart ahead. For turns, forecast along
            // its current racing line instead of projecting through walls.
            float nearest = PaintRange;
            foreach (var other in Karts)
            {
                if (k == other || other.Finished >= 0 || other.Shield > Time) continue;
                float x = other.X - from.X, z = other.Z - from.Z;
                float along = x*sx + z*sz;
                if (along < 0 || along >= nearest || Math.Abs(x*sz - z*sx) > 2.8f + .44f*along) continue;
                var to = new SimPose { X = other.X, Y = other.Y + 1, Z = other.Z };
                if (ClearFraction(from,to,PaintRadius) < 1) continue;
                float flight = Math.Max(.08f,along / Math.Max(25,speed - other.GroundSpeed));
                for (int j = 0; j < 3; j++)
                {
                    to = Sample(other.Distance + other.GroundSpeed*flight*Ratio(other.Cut),other.Lane,other.Cut);
                    x = to.X - from.X;
                    z = to.Z - from.Z;
                    flight = Math.Max(.05f,(float)Math.Sqrt(x*x+z*z)/speed);
                }
                if (flight > 1.3f || x*sx+z*sz < 0) continue;
                ball.VX = x/flight;
                ball.VZ = z/flight;
                ball.VY = (to.Y + other.Height + 1 - from.Y)/flight + 4.905f*flight;
                nearest = along;
            }
            if (k.CPU && nearest == PaintRange) return;
            k.LastPulseTick = Tick;
            Rounds.Add(ball);
        }

        // Sweep against moving karts in relative space to avoid skipping a
        // fast crossing. Ignore resets, which can teleport across the track.
        static float Entry(SimPose from, SimPose to, SimPose prev, SimKart k)
        {
            float ox = k.X-prev.X, oy = k.Y-prev.Y, oz = k.Z-prev.Z;
            if (ox*ox+oy*oy+oz*oz > 9) ox = oy = oz = 0;
            float x = from.X-k.X+ox, z = from.Z-k.Z+oz, y = from.Y-k.Y+oy-1.1f;
            float dx = to.X-from.X-ox, dz = to.Z-from.Z-oz, dy = to.Y-from.Y-oy;
            float c = x*x+y*y+z*z - 1.6f*1.6f;
            if (c <= 0) return 0;
            float dot = x*dx+y*dy+z*dz, length = dx*dx+dy*dy+dz*dz;
            float discriminant = dot*dot - length*c;
            if (dot >= 0 || discriminant < 0) return 2;
            return (-dot - (float)Math.Sqrt(discriminant))/length;
        }

        void AdvancePaint(ref SimRound ball)
        {
            var a = ball.From = ball.At;
            var b = new SimPose {
                X = a.X + ball.VX*Dt, Z = a.Z + ball.VZ*Dt,
                Y = a.Y + (ball.VY - 4.905f*Dt)*Dt
            };
            ball.VY -= 9.81f*Dt;
            float limit = ClearFraction(a,b,PaintRadius);
            float floor = TerrainPose(b.X,b.Z,0).Y + PaintRadius;
            if (b.Y < floor && a.Y > b.Y) limit = Math.Min(limit,Clamp((a.Y-floor)/(a.Y-b.Y),0,1));
            foreach (var k in Karts)
            {
                if (k.Seat == ball.Seat || k.Finished >= 0) continue;
                float t = Entry(a,b,lastBody[k.Seat],k);
                if (t >= limit) continue;
                limit = t;
                ball.Target = k.Seat;
            }
            ball.At = Between(a,b,limit);
            if (limit >= 1 && Tick-ball.Fired < 90) return;
            ball.Ended = Tick;
            ball.Contact = limit < 1;
            if (ball.Target < 0 || Karts[ball.Target].Shield > Time) return;

            // A tag only rewards the thrower. The other driver never loses
            // speed, steering, coins, or their place in the race.
            ball.Hit = true;
            var owner = Karts[ball.Seat];
            Karts[ball.Target].TaggedAt = owner.ConfirmedAt = Time;
            owner.PaintTags++;
            if (owner.Finished >= 0) return;
            Boost(owner,46,.65f,2);
            Say(owner,"Paint tag! +1");
        }
    }
}
