using System;

namespace SundayServiceKart
{
    // Final positions are available before launch so each view can mark
    // the landing spots. Height is measured above the interpolated road.
    public sealed class SimPeanut
    {
        public readonly float Distance, Lane;
        public float Height, Progress;
        public bool Active;

        internal SimPeanut(float distance, float lane)
        {
            Distance = distance;
            Lane = lane;
        }
    }

    public sealed partial class SimKart
    {
        public float PeanutSpinUntil = -100;
    }

    public sealed partial class SimRace
    {
        // Clear right verges on Sharon, Times Square and Pumpkin Parade.
        // Use the same road coordinates in every party layout and room.
        public bool PeanutEnabled = true;
        public bool HasPeanuts => PeanutEnabled && !Trial && PeanutDistance > 0;
        public float PeanutDistance => Track.Id == 0 ? 2524 : Track.Id == 10 ? 1696 :
            Track.Id == PumpkinParade ? 1250 : 0;
        public float PeanutShoulder => 11.3f;
        public float PeanutThrowTime = -100;
        public int PeanutCall;
        public readonly SimPeanut[] Peanuts;

        const int WindupTicks = 36, FlightTicks = 38;
        const float PeanutSpinDuration = .6f;
        int launchTick, spunKarts, spunDrivers;

        bool ApproachingToasty()
        {
            // All peers know the same occupied seats. Local cameras must
            // never change the tick on which a shared hazard becomes live.
            bool human = false, cpuInRange = false;
            foreach (var k in Karts)
            {
                if (k.Finished >= 0) continue;
                if (!k.CPU) human = true;
                float gap = Peanuts[0].Distance - k.Distance;
                if (k.Cut >= 0 || gap < 0 || gap > Math.Max(68,2.15f*k.GroundSpeed)) continue;
                if (!k.CPU) return true;
                cpuInRange = true;
            }
            return !human && cpuInRange;
        }

        void UpdatePeanuts()
        {
            if (PeanutCall == 0)
            {
                if (!ApproachingToasty()) return;
                PeanutCall++;
                launchTick = Tick + WindupTicks;
            }
            int age = Tick - launchTick;
            if (age < 0) return;
            if (age == 0) PeanutThrowTime = Time;
            for (int i = 0; i < Peanuts.Length; i++)
            {
                SimPeanut nut = Peanuts[i];
                if (nut.Progress == 1) continue;
                nut.Active = true;
                float t = nut.Progress = Clamp(age/(float)(FlightTicks + i*3),0,1);
                nut.Height = .4f + (1-t)*(2.9f + 12*t);
            }

            // Paint, health, steering and the physical heading are independent
            // of the single presentation turn. Leave both outside lanes open.
            foreach (var k in Karts)
            {
                if (k.Finished >= 0 || k.Running || k.Cut >= 0 || k.Air > 0 || k.OnRamp || k.Rail ||
                    k.Hit > Time || (spunKarts & (1 << k.KartId)) != 0 ||
                    (spunDrivers & (1 << k.Seat)) != 0) continue;
                foreach (var nut in Peanuts)
                {
                    if (nut.Progress < 1 || Math.Abs(k.Distance-nut.Distance) > 1.6f ||
                        Math.Abs(k.Lane-nut.Lane) > 1.35f) continue;
                    spunKarts |= 1 << k.KartId;
                    spunDrivers |= 1 << k.Seat;
                    k.Speed *= .68f;
                    k.PeanutSpinUntil = Time + PeanutSpinDuration;
                    break;
                }
            }
        }
    }
}
