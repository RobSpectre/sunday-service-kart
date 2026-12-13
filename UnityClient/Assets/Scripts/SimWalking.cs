using System;

namespace SundayServiceKart
{
    // A real, stationary chassis. The driver's race position keeps changing
    // while this snapshot stays at the point where they got out.
    public sealed class SimParked
    {
        public readonly int Vehicle, Cut;
        public readonly float X, Y, Z, Distance, Lane, Yaw, Pitch, Roll;

        internal SimParked(SimKart k)
        {
            Vehicle = k.Vehicle;
            Cut = k.Cut;
            Distance = k.Distance;
            Lane = k.Lane;
            X = k.X; Y = k.Y; Z = k.Z;
            Yaw = k.Heading; Pitch = k.Pitch; Roll = k.RoadRoll;
        }
    }

    public sealed partial class SimRace
    {
        const float GrabRadius = 9, BoardRadius = 5.5f, SwapReturn = 5;

        void VehicleActions(int[] controls)
        {
            for (int i = 0; i < Humans; i++)
            {
                SimKart k = Karts[i];
                if (k.CPU || k.HijackedAt == Time) continue;
                int edges = Read(controls, i) >> 5;
                if ((edges & 128) != 0) continue;
                if ((edges & 8) != 0)
                {
                    if (InVehicle(k))
                    {
                        LeaveSeat(k, new SimParked(k));
                        Say(k, "On foot!");
                    }
                    else if (CanRemount(k))
                    {
                        SimParked p = k.Parked;
                        if (k.Exploring) { k.Distance = p.Distance; k.Cut = p.Cut; }
                        Mount(k, p.Distance, p.Lane, p.Yaw, 0);
                        Say(k, "Back in!");
                    }
                    else if (k.Walking) Say(k, "Get closer!");
                }
                else if ((edges & 32) != 0 && k.Walking)
                {
                    SimKart target = HijackTarget(k);
                    if (target != null) Swap(k, target);
                    else Say(k, "No kart nearby");
                }
            }
        }

        bool CanBoard(SimKart k)
        {
            return k.Walking && k.Hit <= Time && k.Air <= 0 &&
                k.Finished < 0 && !Complete && Time >= k.HijackedAt + .55f;
        }

        // Both physical proximity and race station must match. Never grab a
        // car on an overpass, the opposite arm of a hairpin or a shortcut.
        float RangeSquared(SimKart k, int cut, float distance, float x, float y, float z)
        {
            if (cut != k.Cut || Math.Abs(Gap(distance - k.Distance)) > (GrabRadius + 1) * Ratio(cut) ||
                Math.Abs(k.Y - y) > 2.5f) return float.PositiveInfinity;
            float dx = k.X - x, dz = k.Z - z;
            return dx * dx + dz * dz;
        }

        public bool CanRemount(SimKart k)
        {
            if (!CanBoard(k)) return false;
            SimParked p = k.Parked;
            if (k.Exploring)
            {
                // A detour through a field can end back at the parked car.
                // Rejoin at its earned station, never at a rival's, and never
                // use a cross-country walk to move the timing point forward.
                float dx = k.X - p.X, dz = k.Z - p.Z;
                return k.ReturnAt < 0 && p.Distance <= k.Distance + BoardRadius &&
                    Math.Abs(k.Y - p.Y) <= 2.5f && dx * dx + dz * dz <= BoardRadius * BoardRadius;
            }
            return RangeSquared(k, p.Cut, p.Distance, p.X, p.Y, p.Z) <= BoardRadius * BoardRadius;
        }

        public SimKart HijackTarget(SimKart k)
        {
            if (!CanBoard(k) || k.Exploring) return null;
            SimKart target = null;
            float best = GrabRadius * GrabRadius;
            foreach (SimKart other in Karts)
            {
                if (other == k || other.Finished >= 0 || other.ProtectedUntil > Time) continue;
                SimParked p = other.Parked;
                if (p == null && !InVehicle(other)) continue;
                float d = p != null ? RangeSquared(k, p.Cut, p.Distance, p.X, p.Y, p.Z)
                    : RangeSquared(k, other.Cut, other.Distance, other.X, other.Y, other.Z);
                if (d > best || (d == best && target != null)) continue;
                target = other;
                best = d;
            }
            return target;
        }

        void LeaveSeat(SimKart k, SimParked parked)
        {
            k.Parked = parked;
            if (k.Running) return; // An already empty car changed hands.
            k.Running = true;
            k.TopSpeed = RunSpeed;
            k.Speed = k.Boost = k.Turbo = k.Draft = k.Shove = k.SteerRate = k.Turn = 0;
            k.Charge = k.DriftYaw = k.Bank = k.BeyondShoulder = 0;
            k.Level = k.Slide = k.JumpLevel = k.JumpTicks = k.Preload = 0;
            k.PreloadExpiry = -1;
            k.Lane += k.Lane > 0 ? -1.85f : 1.85f;
            SimPose p = Sample(k.Distance, k.Lane, k.Cut);
            k.X = p.X; k.Y = p.Y; k.Z = p.Z;
            k.Motion = k.Heading;
        }

        void Board(SimKart k)
        {
            k.Parked = null;
            k.Running = k.Exploring = k.Reversing = false;
            k.ReturnAt = -1;
            k.TopSpeed = Mph[k.Vehicle] * MpsPerMph;
        }

        void Mount(SimKart k, float distance, float lane, float heading, float speed)
        {
            // Only move the few metres to the actual seat. A lapped car can
            // never donate a lap, and the final timing beam must be driven.
            k.Distance = Math.Min(3 * Length - .02f, k.Distance + Gap(distance - k.Distance));
            k.Lap = Math.Max(1, 1 + (int)Math.Floor(k.Distance / Length));
            Board(k);
            Reset(k);
            k.Lane = lane;
            SimPose p = Sample(k.Distance, lane, k.Cut);
            k.X = p.X; k.Y = p.Y; k.Z = p.Z;
            k.Motion = k.Heading = heading;
            k.Speed = Math.Min(speed, k.TopSpeed);
        }

        static void AssignVehicle(SimKart k, int vehicle, int chassis)
        {
            k.Pace *= (float)Mph[vehicle] / Mph[k.Vehicle];
            k.Chassis = chassis;
            k.Vehicle = vehicle;
        }

        void Swap(SimKart k, SimKart other)
        {
            SimParked parked = other.Parked, replacement = k.Parked;
            int chassis = k.Chassis;
            AssignVehicle(k, other.Vehicle, other.Chassis);
            AssignVehicle(other, replacement.Vehicle, chassis);
            if (parked == null) Mount(k, other.Distance, other.Lane, other.Heading, other.Speed);
            else Mount(k, parked.Distance, parked.Lane, parked.Yaw, 0);
            LeaveSeat(other, replacement);
            // One chassis per seat even when several drivers picked the same
            // model. The victim can grab another or wait for their replacement.
            other.HijackedAt = Time;
            other.ReturnAt = Time + SwapReturn;
            other.ProtectedUntil = other.ReturnAt + 1;
            k.ProtectedUntil = Time + 3;
            Say(other, "Kart stolen!", 1.2f);
            Say(k, parked == null ? "Got your ride!" : "Finders keepers!", 1.2f);
        }

        void Walk(SimKart k, bool forward, bool reverse, float steer, int edges, bool held)
        {
            SimPose road = Sample(k.Distance, k.Lane, k.Cut);
            HandleJump(k, road, edges, held, steer);
            if (k.Hit > Time) { forward = reverse = false; steer = 0; }
            k.Braking = reverse;
            k.Turn = Ease(k.Turn, steer, 26);
            k.Heading = k.Motion = Angle(k.Heading + 3.85f * k.Turn * Dt);
            float target = reverse ? -14 : forward ? (k.Boost > Time ? k.BoostSpeed : RunSpeed) : 0;
            float speed = k.Reversing ? -k.Speed : k.Speed;
            float step = (target == 0 || speed * target < 0 ? 92 : 56) * Dt;
            speed += Clamp(target - speed, -step, step);
            k.Reversing = speed < 0;
            k.Speed = Math.Abs(speed);
            k.Travel += k.GroundSpeed * Dt;
            k.X += Sin(k.Heading) * speed * PaceScale * Dt;
            k.Z += Cos(k.Heading) * speed * PaceScale * Dt;

            // Outside the shoulder keep the last valid station and branch.
            // Only reattach near that station. Walking across the infield to
            // a different part of the lap cannot teleport race progress.
            float station = k.Distance;
            int cut = k.Cut;
            SimPose anchor = Sample(station, 0, cut);
            float along = (k.X - anchor.X) * anchor.DX + (k.Z - anchor.Z) * anchor.DZ;
            if (!k.Exploring || Math.Abs(along) < 1.5f)
            {
                road = Locate(k, station);
                k.Exploring = Math.Abs(k.Lane) > (k.Cut < 0 ? Shoulder : CutShoulder) ||
                    Math.Abs(k.Distance - station) > 2 * Math.Max(Ratio(cut), Ratio(k.Cut));
            }
            if (k.Exploring)
            {
                k.Distance = station;
                k.Cut = cut;
                k.Lane = (k.X - anchor.X) * anchor.DZ - (k.Z - anchor.Z) * anchor.DX;
                road = anchor;
                road.Y += CrossRise(road, k.Lane, cut);
                float blend = Smooth((Math.Max(Math.Abs(k.Lane), Math.Abs(along)) - (cut < 0 ? Shoulder : CutShoulder)) / 4);
                if (Track.Terrain != null) road.Y += blend * (Track.Ground(k.X, k.Z) - road.Y);
            }
            else road.Y += CrossRise(road, k.Lane, k.Cut);
            if (k.Air > 0) Flight(k, road, false, 0);
            k.Offroad = k.Exploring || Math.Abs(k.Lane) > (k.Cut < 0 ? Pavement : CutPavement);
            k.Y = road.Y + k.Height;
            k.RoadYaw = road.Yaw;
            k.RoadRoll = k.Pitch = 0;
        }
    }
}
