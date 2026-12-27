using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Coins knocked out of someone. Where each one lands is settled when it
    // flies off, so all that is left to work out is how far along it is.
    public struct SimSpill
    {
        public float X, Y, Z;
        internal float FromX, FromY, FromZ, ToX, ToY, ToZ;
        public int Born, Seat, Number;
        public float Age(int tick) => (tick-Born)/60f;

        // Up in an arc, and then it stays where it landed.
        public SimPose At(float age)
        {
            float t = Math.Max(0,Math.Min(1,age/SimRace.SpillAir));
            return new SimPose { X=FromX+(ToX-FromX)*t, Y=FromY+(ToY-FromY)*t+11*t*(1-t), Z=FromZ+(ToZ-FromZ)*t };
        }
    }

    public sealed partial class SimKart
    {
        // Paint on this driver, in units. Each paintball mark is one, and
        // each one costs a share of top speed until it drips off.
        public float PaintOn { get; internal set; }
        public float WashedAt { get; internal set; } = -100;
        internal float CoinDebt;
        // When coins were last knocked out, and how many.
        public float CoinsLostAt { get; internal set; } = -100;
        public int CoinsLost { get; internal set; }
        // What is left of top speed under all that paint.
        public float PaintDrag => PaintOn <= 0 ? 1 :
            1-Math.Min(Tune[Knob.PaintSlowMost],Tune[Knob.PaintSlow]*PaintOn);
    }

    public sealed partial class SimRace
    {
        public const float PaintFull = 40;
        public const int MostSpills = 48;
        public const float SpillAir = .62f, SpillSeconds = 8;
        const float SpillReach = 2.1f;
        public readonly List<SimSpill> Spills = new List<SimSpill>(MostSpills);
        int spilled;

        internal static void Soak(SimKart k, float units) => k.PaintOn = Math.Min(PaintFull,k.PaintOn+units);

        // A full coat is gone after the time on the slider. A single splat
        // hangs on for a couple of seconds.
        void Drip(SimKart k)
        {
            if (k.PaintOn <= 0) return;
            k.PaintOn -= 3.7f*(k.PaintOn+1)*Dt/Tune[Knob.PaintDrip];
            if (k.PaintOn < .05f) k.PaintOn = 0;
        }

        void Wash(SimKart k)
        {
            if (k.PaintOn > 0) k.WashedAt = Time;
            k.PaintOn = 0;
        }

        // Every hit costs coins. Part of a coin waits for the next hit, so a
        // laser doesn't empty a purse in one sweep.
        internal void LoseCoins(SimKart k, float count, float dx, float dz)
        {
            if (k.Coins <= 0) { k.CoinDebt = 0; return; }
            k.CoinDebt += count*Tune[Knob.CoinsLost];
            int whole = (int)(k.CoinDebt+.001f), n = Math.Min(k.Coins,whole);
            if (n <= 0) return;
            k.CoinDebt = Math.Max(0,k.CoinDebt-whole);
            k.Coins -= n;
            if (Time-k.CoinsLostAt > .7f) k.CoinsLost = 0;
            k.CoinsLost += n;
            k.CoinsLostAt = Time;
            if (Trial) return;
            float along = dx != 0 || dz != 0 ? Bearing(dx,dz) : k.Motion;
            var from = new SimPose { X=k.X, Y=k.Y+1.2f, Z=k.Z };
            for (int i = 0; i < n; i++)
            {
                uint dice = Next(Next(seed ^ unchecked((uint)++spilled*0x9e3779b9u)));
                float turn = (dice >> 8)/16777216f, reach = (Next(dice) >> 8)/16777216f;
                // They scatter ahead along the road, where everyone behind
                // can still get them, and mostly to the side of the hit.
                float yaw = along+(turn-.5f)*4.4f, far = 3.2f+5*reach, roll = k.GroundSpeed*.42f;
                float x = k.X+Sin(yaw)*far+Sin(k.Motion)*roll, z = k.Z+Cos(yaw)*far+Cos(k.Motion)*roll;
                var to = new SimPose { X=x, Y=k.Y+1, Z=z };
                float clear = ClearFraction(from,to,.35f);
                if (clear < 1) { x = k.X+(x-k.X)*clear*.8f; z = k.Z+(z-k.Z)*clear*.8f; }
                if (!OnMap(x,z) || !DryLand(x,z)) { x = k.X; z = k.Z; }
                float ground = TerrainPose(x,z,0,Level(k)).Y;
                if (Math.Abs(ground-k.Y+k.Height) > 4) continue;
                if (Spills.Count >= MostSpills) Spills.RemoveAt(0);
                Spills.Add(new SimSpill {
                    X=from.X, Y=from.Y, Z=from.Z, FromX=from.X, FromY=from.Y, FromZ=from.Z,
                    ToX=x, ToY=ground+.75f, ToZ=z, Born=Tick, Seat=k.Seat, Number=spilled
                });
            }
        }

        void UpdateSpills()
        {
            int keep = 0;
            for (int i = 0; i < Spills.Count; i++)
            {
                var c = Spills[i];
                float age = c.Age(Tick);
                var at = c.At(age);
                c.X = at.X; c.Y = at.Y; c.Z = at.Z;
                if (age < SpillSeconds && (age < .3f || !Snatch(c,age))) Spills[keep++] = c;
            }
            if (keep < Spills.Count) Spills.RemoveRange(keep,Spills.Count-keep);
        }

        bool Snatch(SimSpill c, float age)
        {
            foreach (var k in Karts)
            {
                // Whoever lost it has to come round for it.
                if (k.Finished >= 0 || k.Flying || k.Crashing || k.Aloft || k.Coins >= SimKart.CoinLimit ||
                    (k.Seat == c.Seat && age < 1.1f)) continue;
                float x = c.X-k.X, z = c.Z-k.Z, reach = k.Magnet > Time ? 9 : SpillReach;
                if (x*x+z*z > reach*reach || Math.Abs(c.Y-k.Y-.7f) > 2.4f) continue;
                k.Coins++;
                k.CollectedCoins++;
                if (!k.Running && !k.Rail) k.Speed = Math.Min(Math.Max(k.Speed,k.TopSpeed),k.Speed+1.2f);
                return true;
            }
            return false;
        }
    }
}
