using System;

namespace SundayServiceKart
{
    // A real, stationary chassis. The driver's race position keeps changing
    // while this snapshot stays at the point where they got out.
    public sealed class SimParked
    {
        public readonly int Vehicle, Cut;
        public readonly bool Exploring;
        public readonly float X, Y, Z, Distance, Lane, Yaw, Pitch, Roll;

        public int AvailableAt;

        internal SimParked(SimPose p,float distance,float lane,int vehicle)
        {
            Vehicle=vehicle;
            Cut=-1; Distance=distance; Lane=lane;
            X=p.X; Y=p.Y; Z=p.Z;
            Yaw=p.Yaw; Pitch=p.Pitch; Roll=p.Roll;
        }

        internal SimParked(SimKart k)
        {
            Vehicle = k.Vehicle;
            Exploring = k.Exploring;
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
                if (k.CPU || k.Down || k.HijackedAt == Time || Time < k.TossedAt + TossDuration || Time < k.SeizedAt + GrabDuration) continue;
                int input = Read(controls, i);
                int edges = input >> 5;
                if ((edges & 128) != 0) continue;
                if (k.Rolling || k.Sliding) continue;
                if (k.Running && (edges & (8 | 32)) == 0) BeginMovement(k, input);
                // The same button bit is a grab on foot. Resolve it before
                // boarding so one press cannot both enter and discard.
                if (!k.Running && (edges & (8|32)) == 32 && k.Finished < 0 && k.Item >= 0)
                {
                    k.DroppedAt = Time;
                    k.DroppedItem = k.Item;
                    k.AdvancePrize();
                    Say(k, "Dropped " + ItemNames[k.DroppedItem]);
                    continue;
                }
                if (k.Running && (edges & (8|32)) != 0)
                {
                    if (k.GridStart && CanRemount(k)) { Mount(k,k.Parked,0); Say(k,"Drive!"); continue; }
                    var spare=SpareTarget(k);
                    if (spare!=null) { TakeSpare(k,spare); continue; }
                }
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
                        Mount(k, p, 0);
                        Say(k, "Back in!");
                    }
                    else if (k.Walking) Say(k, "Get closer!");
                }
                else if ((edges & 32) != 0 && k.Running)
                {
                    SimKart down = LootTarget(k);
                    if (down != null) { Loot(k, down); continue; }
                    SimKart target = HijackTarget(k);
                    if (target != null) Swap(k, target);
                    else Say(k, "No kart nearby");
                }
            }
        }

        bool CanBoard(SimKart k)
        {
            return !k.Down && (k.GridStart || (!k.Rolling && !k.Sliding)) &&
                (k.Walking || (UsesPaddock(k) && k.Running)) && k.Hit <= Time && k.Air <= 0 &&
                k.Finished < 0 && !Complete && Time >= k.HijackedAt + .55f && Time >= k.TossedAt + TossDuration;
        }

        // Both physical proximity and race station must match. Never grab a
        // car on an overpass, the opposite arm of a hairpin or a shortcut.
        float RangeSquared(SimKart k, int cut, float distance, float x, float y, float z, bool roaming = false)
        {
            if ((!(k.Exploring && roaming) && (cut != k.Cut || Math.Abs(Gap(distance - k.Distance)) > (GrabRadius + 1) * Ratio(cut))) ||
                Math.Abs(k.Y - y) > 2.5f) return float.PositiveInfinity;
            float dx = k.X - x, dz = k.Z - z;
            return dx*dx+dz*dz <= GrabRadius*GrabRadius && Reachable(k,x,y,z) ? dx*dx+dz*dz : float.PositiveInfinity;
        }

        public bool CanRemount(SimKart k)
        {
            if (!CanBoard(k) || k.Parked==null) return false;
            SimParked p = k.Parked;
            if (k.Exploring || p.Exploring)
            {
                // A detour through a field can end back at the parked car.
                // Rejoin at its earned station, never at a rival's, and never
                // use a cross-country walk to move the timing point forward.
                float dx = k.X - p.X, dz = k.Z - p.Z;
                return k.ReturnAt < 0 && p.Distance <= k.Distance + BoardRadius &&
                    Math.Abs(k.Y - p.Y) <= 2.5f && dx * dx + dz * dz <= BoardRadius * BoardRadius && Reachable(k,p.X,p.Y,p.Z);
            }
            return RangeSquared(k, p.Cut, p.Distance, p.X, p.Y, p.Z) <= BoardRadius * BoardRadius;
        }

        public SimKart HijackTarget(SimKart k)
        {
            if (!CanBoard(k) || k.GridStart || InSafeZone(k)) return null;
            SimKart target = null;
            float best = GrabRadius * GrabRadius;
            foreach (SimKart other in Karts)
            {
                if (other == k || other.GridStart || InSafeZone(other) || other.Down || other.Finished >= 0 || other.ProtectedUntil > Time) continue;
                SimParked p = other.Parked;
                if (p == null && !InVehicle(other)) continue;
                if (LeMans && p!=null && !p.Exploring && Safe(p.Distance,p.Lane,p.Cut)) continue;
                // When both players are roaming, keep the thief’s last
                // timing point. A field is never a way to skip a lap.
                float d = p != null ? RangeSquared(k, p.Cut, p.Distance, p.X, p.Y, p.Z, p.Exploring)
                    : RangeSquared(k, other.Cut, other.Distance, other.X, other.Y, other.Z, other.Exploring);
                if (d > best || (d == best && target != null)) continue;
                target = other;
                best = d;
            }
            return target;
        }

        void LeaveSeat(SimKart k, SimParked parked, float shift = 0)
        {
            k.Parked = parked;
            if (k.Running) return; // An already empty car changed hands.
            if (k.Burnout || k.ReverseEntry) EndSpin(k);
            k.Running = true;
            k.Reversing = false;
            k.Find = k.StoredFind;
            k.BaseSpeed = RunSpeed;
            k.Speed = k.Boost = k.Turbo = k.Draft = k.Shove = k.SteerRate = k.Turn = 0;
            k.Charge = k.DriftYaw = k.BeyondShoulder = 0;
            k.Level = k.Slide = k.JumpLevel = k.JumpTicks = k.Preload = 0;
            k.PreloadExpiry = -1;
            if (shift == 0) shift = k.Lane > 0 ? -1.85f : 1.85f;
            SimPose p = default(SimPose);
            // Prefer the other door if a dismount or toss would end inside
            // a structure. Don't cross a thin wall to reach an empty point.
            for (int attempt=0;attempt<3;attempt++)
            {
                p=k.Exploring ? TerrainPose(k.X+Cos(k.Heading)*shift,k.Z-Sin(k.Heading)*shift,k.Heading)
                    : Sample(k.Distance,k.Lane+shift,k.Cut);
                if (attempt==2) { p.X=k.X; p.Y=k.Y; p.Z=k.Z; break; }
                if (DryLand(p.X,p.Z) && Math.Abs(p.Y-k.Y)<2 && !SolidAt(p.X,p.Y,p.Z) &&
                    Reachable(k,p.X,p.Y,p.Z)) break;
                shift = attempt==0 ? -shift : 0;
            }
            k.Lane += shift;
            k.X = p.X; k.Y = p.Y; k.Z = p.Z;
            k.Offroad = !k.OnRoad;
            k.Motion = k.Heading;
        }

        void Board(SimKart k)
        {
            StopMovement(k);
            k.BoardTick = Tick;
            k.Parked = null;
            k.GridStart = false;
            k.StoredFind = k.Find;
            k.Find = -1;
            k.PadAiming = false; k.Strafe = k.AimPitch = 0;
            k.Running = k.Exploring = k.Reversing = false;
            k.ReturnAt = -1;
            k.BaseSpeed = k.Setup.TopSpeed(k.Vehicle);
        }

        void Mount(SimKart k, SimParked seat, float speed)
        {
            // Only move the few metres to the actual seat. A lapped car can
            // never donate a lap, and the final timing beam must be driven.
            if (!seat.Exploring)
            {
                k.Cut = seat.Cut;
                k.Distance += Gap(seat.Distance - k.Distance);
            }
            bool pastFlag = !k.MissedGate && k.Distance >= 3 * Length;
            if (pastFlag) k.Distance = 3 * Length - .25f;
            k.Lap = Math.Max(1, 1 + (int)Math.Floor(k.RaceDistance / Length));
            Board(k);
            Reset(k, false);
            k.Exploring = seat.Exploring;
            k.Lane = seat.Lane;
            k.X = seat.X; k.Y = seat.Y; k.Z = seat.Z;
            if (pastFlag)
            {
                var p = Sample(k.Distance, seat.Lane, k.Cut);
                k.X = p.X; k.Y = p.Y; k.Z = p.Z;
                speed = 0;
            }
            k.Motion = k.Heading = seat.Yaw;
            k.Offroad = !k.OnRoad;
            k.Speed = Math.Min(speed, k.TopSpeed);
        }

        static void AssignVehicle(SimKart k, int vehicle, int chassis, SimSetup setup)
        {
            // Keep the driver's CPU pace relative to the tuned car. BaseSpeed
            // may currently be walking speed on either side of the exchange.
            k.Pace *= setup.TopSpeed(vehicle) / k.Setup.TopSpeed(k.Vehicle);
            k.Setup = setup.Part(3, k.Setup.Line);
            k.Chassis = chassis;
            k.Vehicle = vehicle;
        }

        void Swap(SimKart k, SimKart other)
        {
            SimParked parked = other.Parked, replacement = k.Parked;
            int chassis = k.Chassis;
            // The hardware stays with the car, the racing line display stays with its driver.
            SimSetup previous = k.Setup;
            int hull = k.Hull, next = k.NextCrash;
            k.Hull = other.Hull; k.NextCrash = other.NextCrash;
            other.Hull = hull; other.NextCrash = next;
            AssignVehicle(k, other.Vehicle, other.Chassis, other.Setup);
            AssignVehicle(other, replacement==null ? k.Vehicle : replacement.Vehicle, chassis, previous);
            if (parked == null)
            {
                k.SeizedAt = Time;
                k.GrabX = k.X; k.GrabY = k.Y; k.GrabZ = k.Z;
                float side = (k.X - other.X) * Cos(other.Heading) - (k.Z - other.Z) * Sin(other.Heading);
                k.GrabSide = side < 0 ? -1 : 1;
                // The thief catches the door as the brakes bite. The seat
                // change is atomic even if two rivals press B together.
                Mount(k, new SimParked(other), Math.Min(18, other.Speed * .53f));
                Toss(other, replacement, k.Seat, k.GrabSide);
            }
            else
            {
                Mount(k, parked, 0);
                LeaveSeat(other, replacement);
            }
            // One chassis per seat even when several drivers picked the same
            // model. A driver without a parked car leaves no replacement.
            other.HijackedAt = Time;
            other.ReturnAt = LeMans ? -1 : Time + SwapReturn;
            other.ProtectedUntil = Time + SwapReturn + 1;
            k.ProtectedUntil = Time + 3;
            Say(other, "Kart stolen!", 1.2f);
            Say(k, parked == null ? "Got your ride!" : "Finders keepers!", 1.2f);
        }

        void Toss(SimKart k, SimParked parked, int thief, int side)
        {
            k.TossedAt = Time;
            k.PulledBy = thief;
            k.GrabSide = side;
            k.Damage = 0;
            LeaveSeat(k, parked, side * 3.6f);
        }

        void Walk(SimKart k, bool forward, bool reverse, float steer, int edges, bool held)
        {
            SimPose road = Underfoot(k);
            float startX = k.X, startZ = k.Z;
            if ((k.Rolling || k.Sliding) && !CanManeuver(k)) StopMovement(k);
            float travel = k.Rolling || k.Sliding ? Evade(k) : Stride(k, road, forward, reverse, steer, edges, held);
            k.Travel += travel;

            road = FollowGround(k, k.Distance, travel, startX, startZ);
            road.Y += CrossRise(road, k.Lane, k.Cut);
            SurfaceContact(k,ref road);
            if (k.Air > 0)
            {
                StopMovement(k);
                Flight(k, road, false, 0);
            }
            if (Rescue(k)) return;
            k.Offroad = !k.OnRoad;
            k.Y = road.Y + k.Height;
            k.RoadYaw = road.Yaw;
            k.RoadRoll = k.Pitch = 0;
        }

        float Stride(SimKart k, SimPose road, bool forward, bool reverse, float steer, int edges, bool held)
        {
            // A slide on cooldown is still a slide command, never a hop.
            if ((edges & 7) == 6) edges &= ~7;
            if (!k.Down) HandleJump(k, road, edges, held, steer);
            bool sprint = forward && reverse;
            if (sprint) reverse = false;
            k.Sprinting = sprint && CanManeuver(k) && !k.ChargingJump;
            if (k.Hit > Time) { forward = reverse = false; steer = 0; }
            k.Braking = reverse;
            k.Turn = Ease(k.Turn, steer, 26);
            if (k.PadAiming) k.Strafe = Ease(k.Strafe,steer*RunSpeed,22);
            else
            {
                k.Strafe = 0;
                k.Heading = k.Motion = Angle(k.Heading + 3.85f * k.Turn * Dt);
            }
            float pace = k.Sprinting ? SprintSpeed : RunSpeed;
            float target = k.Down ? (reverse ? -CrawlSpeed*.62f : forward ? CrawlSpeed : 0) :
                reverse ? -14 : forward ? (k.Boost > Time ? Math.Max(k.BoostSpeed, pace) : pace) : 0;
            float speed = k.Reversing ? -k.Speed : k.Speed;
            float step = (target == 0 || speed * target < 0 ? 92 : k.Sprinting ? 79 : 56) * Dt;
            speed += Clamp(target - speed, -step, step);
            k.Reversing = speed < 0;
            k.Speed = Math.Abs(speed);
            float move = (float)Math.Sqrt(speed*speed + k.Strafe*k.Strafe);
            float scale = FootScale * Dt * Math.Min(1,Math.Max(RunSpeed,k.Speed)/Math.Max(.001f,move));
            return MoveWithBlast(k,(Sin(k.Heading)*speed + Cos(k.Heading)*k.Strafe)*scale,
                (Cos(k.Heading)*speed - Sin(k.Heading)*k.Strafe)*scale);
        }
    }
}
