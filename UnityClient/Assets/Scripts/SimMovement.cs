using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public bool Sprinting, Rolling, Sliding;
        public int DodgeReadyTick, SlideReadyTick;
        public int MoveTick;
        public float MoveYaw;
        internal float SlideSpeed, ShieldBeforeRoll, RollShield;
        internal int BoardTick;
    }

    public sealed partial class SimRace
    {
        // On foot only. Opposite pedals mean sprint forward. A backflip
        // modifier with no jump is a roll. The impossible left+right jump
        // chord is a slide. Both taps survive the relay's paired frames.
        public const int SprintInput = 3, DodgeInput = 16 << 5, SlideInput = 6 << 5;
        // PackAim uses 1..15 on both axes. Reserve a single centred axis
        // for keyboard / unarmed packets so queued footwork stays distinct
        // from braking with auto gas or holding both pedals after boarding.
        internal const int FootMarker = 8 << 23;
        public const int RollTicks = 28, SlideTicks = 36, DodgeCooldown = 84, SlideCooldown = 72;
        public const int RollGuardTicks = 9;
        const float SprintSpeed = RunSpeed * 1.32f;

        static void StopMovement(SimKart k)
        {
            // A dodge must not lend invulnerability to a newly boarded car,
            // or truncate a stronger shield from an item or respawn.
            if (k.Rolling && k.Shield == k.RollShield) k.Shield = k.ShieldBeforeRoll;
            k.Sprinting = k.Rolling = k.Sliding = false;
        }

        bool CanManeuver(SimKart k) => k.Running && !k.Down && !k.CPU && k.Finished < 0 &&
            k.Air <= 0 && k.Hit <= Time && k.StunnedUntil <= Time && !k.OnRamp && !k.Rail &&
            Time >= k.TossedAt + TossDuration && Time >= k.SeizedAt + GrabDuration;

        void AdvanceMovement(SimKart k)
        {
            k.Sprinting = false;
            if (!k.Rolling && !k.Sliding) return;
            if (!CanManeuver(k) || Tick - k.MoveTick >= (k.Rolling ? RollTicks : SlideTicks))
                StopMovement(k);
        }

        void BeginMovement(SimKart k, int input)
        {
            int action = input & (23 << 5);
            bool roll = action == DodgeInput;
            if ((!roll && action != SlideInput) || !CanManeuver(k) || k.ChargingJump ||
                Tick < (roll ? k.DodgeReadyTick : k.SlideReadyTick)) return;

            int side = (input & 4) != 0 ? -1 : (input & 8) != 0 ? 1 : 0;
            int along = (input & 1) != 0 ? 1 : (input & 2) != 0 ? -1 : 0;
            if (!roll && along == 0 && side == 0 && k.Speed < 8)
            {
                Say(k, "Move to slide");
                return;
            }
            // Commit to the launch vector. Turning the camera during the
            // move must not redirect momentum around a wall.
            int pressure = (input >> 15) & 255;
            float across = side * (pressure == 0 ? 1 : pressure / 255f);
            k.MoveYaw = k.Heading + (side == 0 && along == 0 ? 0 : Bearing(across, along));
            k.MoveTick = Tick;
            k.Turn = k.Strafe = 0;
            k.Reversing = k.Braking = false;
            if (roll)
            {
                k.Rolling = true;
                k.DodgeReadyTick = Tick + DodgeCooldown;
                k.ShieldBeforeRoll = k.Shield;
                k.RollShield = Math.Max(k.Shield, (Tick - 180 + RollGuardTicks) / 60f);
                k.Shield = k.RollShield;
            }
            else
            {
                k.Sliding = true;
                k.SlideReadyTick = Tick + SlideCooldown;
                k.SlideSpeed = Clamp(k.Speed + 7, 30, 44);
            }
        }

        float Evade(SimKart k)
        {
            float u = (Tick - k.MoveTick) / (float)((k.Rolling ? RollTicks : SlideTicks) - 1);
            // A roll pushes off, carries over the shoulder and plants the
            // feet. A feet-first slide sheds its initial burst to friction.
            k.Speed = k.Rolling ? 6 + 18*(1-u) + 20*Sin(Pi*u) : 6 + (k.SlideSpeed-6)*(1-u)*(1-u);
            float distance = k.Speed * FootScale * Dt;
            return MoveWithBlast(k, Sin(k.MoveYaw)*distance, Cos(k.MoveYaw)*distance);
        }
    }
}
