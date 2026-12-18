using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public bool Burnout, ReverseEntry, Catching;
        public int DonutCount;
        public float BurnCharge;
        public float EntryAngle => ReverseEntry ? Math.Abs(SlipAngle) * (180f / (float)Math.PI) : 0;

        internal float SlipAngle, DonutArc, CatchSlip;
        internal int EntrySide, TurnTick, CatchTick, NextSpinReward;
        internal bool EntryLocked, CleanCatch;
    }

    public sealed partial class SimRace
    {
        // The top action bit is held, like an on-foot trigger. Auto throttle
        // never sets it, so braking through zero still engages ordinary reverse.
        public const int BothPedals = 512 << 5;
        const float EntrySpeed = 60 * MpsPerMph;
        const int BurnTicks = 72, EntryTicks = 69, CatchTicks = 21;

        bool CanSpin(SimKart k)
        {
            return !k.CPU && !k.Running && k.Finished < 0 && k.Hit <= Time &&
                k.Wall == 0 && !k.Rail && !k.OnRamp && k.Air <= 0 &&
                Time >= k.SeizedAt + GrabDuration && Time >= k.TossedAt + TossDuration;
        }

        static void EndSpin(SimKart k)
        {
            k.Burnout = k.ReverseEntry = k.Catching = k.CleanCatch = false;
            k.BurnCharge = k.DonutArc = k.SlipAngle = k.CatchSlip = 0;
            k.DonutCount = k.EntrySide = 0;
            k.SteerRate = 0;
        }

        // Both stunts share a recharge clock. A quick, shallow flick between
        // opposite locks must not refresh a turbo while it's still running.
        bool SpinReward(SimKart k)
        {
            if (Tick < k.NextSpinReward) return false;
            k.NextSpinReward = Tick + 78;
            return true;
        }

        // Stunts supply ground velocity and body heading to the same collision,
        // projection, gate and pickup pass as a normal drive. The rear can lead
        // without changing gear or reversing the direction of travel.
        bool StuntDrive(SimKart k, int input, bool gas, bool brake, bool held, float steer)
        {
            bool both = gas && brake && (input & BothPedals) != 0;
            if (!brake || !held) k.EntryLocked = false;
            if (!CanSpin(k))
            {
                if (k.Burnout || k.ReverseEntry) EndSpin(k);
                return false;
            }
            // Players often put their foot on the brake a beat before gas.
            // Bring reverse travel to a stop before winding up the rear axle.
            if (k.Reversing)
            {
                if (!both) return false;
                k.Speed = Math.Max(0, k.Speed - 48 * Dt);
                if (k.Speed > 0) return true;
                k.Reversing = false;
            }
            if (k.Burnout && !both)
            {
                float charge = k.BurnCharge;
                bool donut = k.DonutCount > 0;
                k.Motion = k.Heading;
                EndSpin(k);
                if (gas && !brake && charge >= .25f && SpinReward(k))
                {
                    Boost(k, 44 + 9 * charge, .24f + charge * .84f, 11 * charge);
                    Say(k, donut ? "Donut launch!" : "Burnout launch!");
                }
                return false;
            }
            if (!k.Burnout && !k.ReverseEntry)
            {
                if (both && k.Speed <= 9)
                {
                    k.Burnout = true;
                    k.Boost = k.Turbo = k.Draft = 0;
                    k.Motion = k.Heading;
                    Say(k, "Burnout!");
                }
                else if (brake && held && Math.Abs(steer) >= .35f && !k.EntryLocked &&
                    k.Speed >= EntrySpeed && !k.ChargingJump)
                {
                    k.EntryLocked = k.ReverseEntry = true;
                    k.EntrySide = Math.Sign(steer);
                    k.SlipAngle = Angle(k.Heading + k.DriftYaw - k.Motion);
                    Say(k, "Reverse entry!");
                }
                else return false;
                k.TurnTick = Tick;
                k.Level = k.Slide = k.Preload = k.JumpTicks = k.JumpLevel = 0;
                k.PreloadExpiry = -1;
                k.SteerRate = k.DriftYaw = k.Charge = 0;
            }
            k.Turn = Ease(k.Turn, steer, 18);
            if (k.Burnout) SpinTires(k, steer);
            else BackItIn(k, brake, held, steer);
            return true;
        }

        // The launch indicator predicts the driver's aim without changing it.
        public float LaunchYaw(SimKart k) => k.Heading;

        public bool LaunchAligned(SimKart k) => k.Burnout && k.OnRoad && k.BurnCharge >= 1 &&
            Tick >= k.NextSpinReward && Math.Abs(Angle(LaunchYaw(k) - k.RoadYaw)) < .33f;

        void SpinTires(SimKart k, float steer)
        {
            int ticks = Tick - k.TurnTick + 1;
            k.BurnCharge = Math.Min(1, ticks / (float)BurnTicks);
            // Tie speed to angular velocity. Steering changes the radius and
            // rotation rate, with no forward creep when the wheels straighten.
            float lockAmount = Clamp((Math.Abs(steer) - .12f) / .88f, 0, 1);
            float target = Math.Sign(steer) * (2.2f + 2.1f * lockAmount) * Smooth(lockAmount * 3);
            k.SteerRate = Ease(k.SteerRate, target, 9);
            if (lockAmount == 0 && Math.Abs(k.SteerRate) < .06f) k.SteerRate = 0;
            float yaw = k.SteerRate * Dt;
            float previous = k.Heading;
            k.Motion = Angle(k.Motion + yaw);
            k.SlipAngle = k.SteerRate * .174f;
            k.Heading = Angle(k.Motion + k.SlipAngle);
            k.Speed = Math.Abs(k.SteerRate) * (3.15f - .89f * lockAmount) / PaceScale;
            // Count the visible rotation. At full lock the nose leads the
            // velocity vector by more than forty degrees.
            k.DonutArc += Angle(k.Heading - previous);
            if (Math.Abs(k.DonutArc) >= Tau)
            {
                k.DonutArc -= Math.Sign(k.DonutArc) * Tau;
                k.DonutCount++;
                Say(k, "Donut x" + k.DonutCount + "!");
            }
            else if (ticks >= BurnTicks && Tick == Math.Max(k.TurnTick + BurnTicks - 1, k.NextSpinReward))
                Say(k, "Launch ready!");
        }

        void BackItIn(SimKart k, bool brake, bool held, float steer)
        {
            int age = Tick - k.TurnTick;
            bool counter = steer * k.EntrySide < -.18f;
            bool timedOut = age >= EntryTicks || k.Speed < 12;
            if (!k.Catching && (!brake || !held || counter || timedOut))
            {
                k.Catching = true;
                k.CatchTick = Tick;
                k.CatchSlip = k.SlipAngle;
                k.CleanCatch = !timedOut && k.EntryAngle >= 95;
                if (timedOut) Say(k, "Too deep!");
            }
            // The tires follow the player's lock even if the road bends away.
            float turn = k.Catching ? (counter ? steer * .88f : steer * .42f)
                : k.EntrySide * (.18f + .52f * Math.Abs(steer));
            k.SteerRate = Ease(k.SteerRate, turn, k.Catching ? 17 : 10);
            k.Motion = Angle(k.Motion + k.SteerRate * Dt);
            k.Speed = Math.Max(0, k.Speed - (k.Catching && !brake ? 3 : 13 + 6 * Math.Abs(steer)) * Dt);
            if (!k.Catching)
            {
                k.SlipAngle = Ease(k.SlipAngle, k.EntrySide * 2.79f, 4.3f);
                k.Heading = Angle(k.Motion + k.SlipAngle);
                return;
            }
            int elapsed = Tick - k.CatchTick + 1;
            k.SlipAngle = k.CatchSlip * (1 - Smooth(elapsed / (float)CatchTicks));
            k.Heading = Angle(k.Motion + k.SlipAngle);
        }

        // Wait until impacts, theft and pickup responses for this tick have
        // resolved before paying out a catch.
        void ResolveSpin(SimKart k)
        {
            if (!CanSpin(k) || k.BumpedAt == Time)
            {
                if (k.ReverseEntry && !k.Running) k.Heading = k.Motion;
                EndSpin(k);
                return;
            }
            if (!k.Catching || Tick - k.CatchTick + 1 < CatchTicks) return;
            if (k.CleanCatch && k.Speed >= 10 && SpinReward(k))
            {
                Boost(k, 54, .93f, 5);
                Say(k, "Caught it!");
            }
            EndSpin(k);
        }
    }
}
