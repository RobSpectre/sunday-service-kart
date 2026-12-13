using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        const float HopDuration = .28f, HopGravity = 72;
        static readonly float[] Sparks = { 0, .10f, .38f, .71f, 1.08f };
        internal static float SparkThreshold(int level) => Sparks[level];
        static readonly float[] TurboTime = { 0, 0.72f, 1.08f, 1.54f, 2.12f };
        static readonly float[] TurboGain = { 0, 9, 13, 16.5f, 20 };
        static readonly float[] TrickTime = { 0.21f, 0.39f, 0.65f, 0.96f };

        bool InVehicle(SimKart r)
        {
            return !Trial && !Complete && Time >= 0 && !r.Running && r.Finished < 0 &&
                r.Air <= 0 && !r.OnRamp && r.Wall == 0 && !r.Rail && r.Hit <= Time && r.Shield <= Time;
        }

        internal bool CanSteal(SimKart r)
        {
            return InVehicle(r) && r.Cut < 0 && Time >= r.StolenAt + 20;
        }

        public void LoseVehicle(SimKart r, bool explode)
        {
            if (explode)
            {
                if (r.Seat != rocketSeat || r.Vehicle != 4 || r.Distance < rocketDistance || !InVehicle(r)) return;
                r.ExplodedAt = Time;
            }
            else
            {
                if (!CanSteal(r)) return;
                r.StolenAt = Time;
            }
            // Identity, chosen vehicle, lap progress and held items stay put.
            // Break any speed effects so they cannot give the runner car pace.
            r.Running = true;
            r.TopSpeed = RunSpeed;
            r.Speed = Math.Min(r.Speed * .56f, RunSpeed * .72f);
            r.Boost = r.Turbo = r.Draft = r.Charge = r.DriftYaw = r.Shove = 0;
            r.Level = r.Slide = 0;
            Say(r, explode ? "Rocket blew! Run!" : "Carjacked! Run!", 1.65f);
        }

        void VehicleEvents(SimKart r)
        {
            if (r.Running)
            {
                if (r.ExplodedAt >= 0 || Time < r.StolenAt + TheftDuration) return;
                r.Running = false;
                r.TopSpeed = Mph[r.Vehicle] * MpsPerMph;
                Say(r, "Wheels back!");
            }
            else if (r.Seat == rocketSeat && r.Distance >= rocketDistance)
                LoseVehicle(r, true);
        }

        void Boost(SimKart r, float target, float seconds, float impulse = 0)
        {
            float cap = r.TopSpeed + (target - 39) * (r.Running ? .55f : 1);
            r.Speed = Math.Max(r.Speed, Math.Min(cap, r.Speed + impulse + 1.2f + 0.22f * (target - 39)));
            r.BoostSpeed = r.Boost > Time ? Math.Max(r.BoostSpeed, cap) : cap;
            r.Boost = Math.Max(r.Boost, Time + seconds);
        }

        void Reset(SimKart r)
        {
            // Rejoin this ribbon of road. Jumping sideways to the main route
            // halfway along a shortcut could move the kart an entire block.
            r.Lane = 0;
            SimPose p = Sample(r.Distance, 0, r.Cut);
            Place(r, p);
            r.Y = p.Y;
            r.Heading = r.Motion = r.RoadYaw = p.Yaw;
            r.RoadRoll = p.Roll;
            r.Pitch = p.Pitch;
            r.Speed = Math.Min(8, r.Speed);
            r.Air = r.Height = r.VerticalSpeed = r.SteerRate = r.Shove = r.Turn = r.Bank = r.DriftYaw = 0;
            r.Hopping = r.Rail = r.OnRamp = r.FromWall = r.Offroad = r.Braking = false;
            r.Level = r.Slide = r.Chain = r.SideHop = r.Wall = r.QueuedTrick = r.Preload = 0;
            r.PreloadExpiry = -1;
            r.Boost = r.Turbo = r.Charge = r.WallPower = r.ResetTimer = r.BeyondShoulder = r.Draft = 0;
            Say(r, "Back on track");
        }

        void Drive(SimKart r, int input)
        {
            SimPose road = Sample(r.Distance, r.Lane, r.Cut);
            bool brake, gas, held = false;
            float steer;
            int edges = 0;
            if (r.CPU)
            {
                AutoDrive(r, road, out gas, out brake, out steer);
                if (r.Item >= 0 && Time >= r.UseAt) Use(r);
                if (r.Air > 0 && Time - r.JumpTime > 0.1f + 0.205f * r.Chain && r.Chain < 1 + r.Id % 3)
                    Trick(r, 1 + r.Id % 3);
            }
            else
            {
                gas = (input & 1) != 0;
                brake = (input & 2) != 0;
                int pressure = (input >> 15) & 255;
                steer = (input & 4) != 0 ? -1 : (input & 8) != 0 ? 1 : 0;
                if (pressure != 0) steer *= pressure / 255f;
                held = (input & 16) != 0;
                edges = (input >> 5) & 1023;
            }
            if ((edges & 128) != 0) { Reset(r); return; }
            if ((edges & 7) != 0 && r.Hit <= Time)
            {
                int side = (edges & 6) == 2 ? -1 : (edges & 6) == 4 ? 1 : Math.Sign(steer);
                Jump(r, road, side, (edges & 16) != 0);
            }
            if ((edges & 64) != 0) Use(r);

            if (r.Hit > Time) { steer = 0; held = false; }
            r.Braking = brake;
            r.Turn = Ease(r.Turn, steer, r.Slide * steer < 0 ? 25 : 18);
            Drift(r, held, steer, road);

            bool protectedKart = r.Shield > Time;
            bool boosting = r.Boost > Time;
            float cap = r.TopSpeed + 1.4f * r.Level;
            if (r.CPU) cap = Math.Min(cap, r.Pace + 1.3f * Sin(Time * 0.66f + r.Seat));
            if (boosting) cap = Math.Max(cap, r.BoostSpeed);
            bool rough = r.Offroad && !protectedKart && r.Air <= 0;
            float severity = rough ? ShoulderDepth(r) : 0;
            if (rough) cap = Math.Min(cap, (r.Running ? RunSpeed * .85f : Grass[r.Vehicle]) * (1 - .34f * severity));
            if (r.Hit > Time) cap = 11;
            if (r.Wall != 0 || r.Rail) cap = Math.Max(cap, r.TopSpeed + 3);
            float pull = (r.Running ? 20 : Accel[r.Vehicle]) * (1 + 0.005f * r.Coins) + (r.Slide == 0 ? 0 : 2.5f + 1.5f * r.Level);
            if (boosting) pull = Math.Max(pull, 30 + 1.35f * (r.BoostSpeed - r.TopSpeed));
            float acceleration = brake ? -(r.Running ? 55 : Brakes[r.Vehicle]) : gas || boosting ? pull : -4 - r.Speed * 0.091f;
            acceleration -= 9.81f * road.Grade;
            if (r.Air <= 0 || r.Hopping)
                r.Speed = Clamp(r.Speed + acceleration * Dt, 0, Math.Max(cap, r.Speed - (rough ? 47 + 34 * severity : 29) * Dt));

            float old = r.Distance;
            float travel = r.GroundSpeed * Dt / (float)Math.Sqrt(1 + road.Grade * road.Grade);
            r.Travel += r.GroundSpeed * Dt;
            if (r.Wall != 0 || r.Rail)
            {
                r.Distance += travel;
                road = Sample(r.Distance);
                r.Motion = r.Heading = road.Yaw;
                r.SteerRate = r.Shove = 0;
                float target = r.Wall != 0 ? WallLane * r.Wall : r.RampLane;
                r.Lane = Ease(r.Lane, target, 22);
                Place(r, road);
            }
            else
            {
                // Turn the front wheels in world space, then let tyre grip
                // rotate the velocity vector. Releasing the stick holds the
                // current bearing. Only physical contact redirects the kart.
                float grip = r.Air > 0 ? 3.8f : r.Running ? 17 : rough ? 8.2f : 12;
                float rate = (r.Running ? 2.22f : 0.92f + Steering[r.Vehicle] * 0.029f) *
                    Math.Min(1, r.Speed / 7) * (brake ? 1.32f : 1) * (rough ? 1.17f : 1);
                float wheel = r.Turn;
                if (r.Slide != 0)
                {
                    // Keep the rear stepped out to the same side. Feathering the
                    // stick opens the arc, and full countersteer straightens it.
                    float into = r.Turn * r.Slide;
                    float arc = into < 0 ? Math.Max(0, .255f + into * .64f)
                                         : .255f + into * (1.15f - .08f * into);
                    wheel = r.Slide * arc;
                    grip = into < 0 ? 11 : 6.9f;
                }
                if (!rough && !r.Running && r.Air <= 0 && r.Cut < 0 && Track.Surfaces != null)
                {
                    float station = Wrap(r.Distance);
                    foreach (var patch in Track.Surfaces)
                        if (station >= patch.Start && station < patch.End) { grip *= patch.Grip; break; }
                }
                if (r.Air > 0 && !r.Hopping) wheel *= 0.42f;
                r.SteerRate = Ease(r.SteerRate, rate * wheel, r.Slide != 0 ? 15 : 17);
                r.Heading = Angle(r.Heading + r.SteerRate * Dt);
                r.Motion = Angle(r.Motion + Angle(r.Heading - r.Motion) * (1 - (float)Math.Exp(-grip * Dt)));
                r.Shove = Ease(r.Shove, 0, 6);
                float shift = r.Shove * Dt;
                if (r.Hopping && r.SideHop != 0)
                {
                    float t = Clamp((Time - r.JumpTime) / HopDuration, 0, 1);
                    float next = Math.Min(1, t + Dt / HopDuration);
                    shift += r.SideHop * (held ? 1.26f : 1.82f) * (Cos(t * Pi) - Cos(next * Pi));
                }
                r.X += Sin(r.Motion) * travel + road.DZ * shift;
                r.Z += Cos(r.Motion) * travel - road.DX * shift;
                road = Locate(r, old);
                WallContact(r, road);
            }

            // Projection and the wall guide both return centreline poses.
            road.Y += CrossRise(road, r.Lane, r.Cut);
            if (r.Wall != 0)
            {
                r.Bank = Ease(r.Bank, r.Wall, 13);
                r.Height = Ease(r.Height, 1.6f, 12);
                r.WallPower = Math.Min(1, r.WallPower + travel / 80);
                if (r.Distance >= r.WallEnd || r.Speed < 10) Takeoff(r, road, false);
            }
            else if (r.Rail)
            {
                r.Height = 1.06f;
                if (r.Distance >= r.RailEnd) Takeoff(r, road, false);
            }
            else if (r.OnRamp)
            {
                r.Height = Clamp((r.Distance - r.RampStart) * 0.16f, 0, 1.02f);
                if (r.Distance - r.RampStart >= 6)
                {
                    int queued = r.QueuedTrick;
                    r.OnRamp = false;
                    if (r.GrabRail && queued == 0)
                    {
                        r.Rail = true;
                        r.Speed = Math.Min(r.TopSpeed + 7, r.Speed + 2.5f);
                        Say(r, "Grinding!");
                    }
                    else
                    {
                        Takeoff(r, road, false);
                        if (queued != 0) Trick(r, queued);
                    }
                }
                else if (r.Distance < r.RampStart - 0.1f) { r.OnRamp = false; r.Height = 0; }
            }
            if (r.Air > 0) Flight(r, road, held, steer);
            r.Offroad = r.Air <= 0 && r.Wall == 0 && !r.Rail && Math.Abs(r.Lane) > (r.Cut < 0 ? Pavement : CutPavement);
            float outside = Math.Abs(r.Lane) - (r.Cut < 0 ? Shoulder : CutShoulder);
            r.BeyondShoulder = r.Offroad && outside > 0 ? r.BeyondShoulder + Dt : 0;
            if (r.BeyondShoulder > .72f || (r.Offroad && outside > 4.5f))
            {
                Reset(r);
                return;
            }
            r.Y = road.Y + r.Height;
            r.RoadYaw = road.Yaw;
            r.RoadRoll = road.Roll;
            r.Pitch = road.Pitch;
        }

        static float ShoulderDepth(SimKart r)
        {
            float infield = r.Cut < 0 ? Pavement : CutPavement;
            float outer = r.Cut < 0 ? Shoulder : CutShoulder;
            return Clamp((Math.Abs(r.Lane) - infield) / (outer - infield), 0, 1);
        }

        void WallContact(SimKart r, SimPose road)
        {
            // Only a visible rideable wall blocks sideways travel. All other
            // road edges lead to unrestrained, lower-grip ground.
            float offset = Math.Abs(r.Lane);
            if (r.Cut >= 0 || offset < WallLane - 1.35f || offset > WallLane + 2.4f) return;
            int side = Math.Sign(r.Lane);
            float local = Wrap(r.Distance);
            foreach (SimWall wall in Track.Walls)
            {
                if (wall.Side != side || local < wall.Start || local >= wall.End) continue;
                if (r.Hopping && r.SideHop == side && r.Speed >= 12 && r.Hit <= Time)
                {
                    r.Wall = side;
                    r.WallEnd = r.Distance + wall.End - local;
                    r.Air = r.WallPower = r.VerticalSpeed = 0;
                    r.Hopping = false;
                    r.SideHop = r.Chain = r.Slide = r.Level = 0;
                    r.Lane = side * Math.Min(WallLane, offset);
                    Place(r, road);
                    Say(r, "Wall ride!");
                    return;
                }
                if (offset <= WallLane) return;
                r.Lane = WallLane * side;
                Place(r, road);
                float blow = Sin(r.Motion - road.Yaw) * side;
                if (blow > 0)
                {
                    r.Speed *= 1 - Math.Min(0.37f, blow * 0.47f);
                    r.Motion = road.Yaw;
                    if (Sin(r.Heading - road.Yaw) * side > 0) r.Heading = r.Motion;
                    r.SteerRate = r.Shove = 0;
                }
                return;
            }
        }

        void Drift(SimKart r, bool held, float steer, SimPose road)
        {
            if (!held || r.Hit > Time)
            {
                r.Preload = 0;
                r.PreloadExpiry = -1;
            }
            else if (r.Hopping && r.Preload == 0 && steer != 0)
            {
                // A straight hop may still pick a side in flight. The first
                // deliberate input wins, even if the stick springs past centre.
                r.Preload = Math.Sign(steer);
            }
            bool grip = r.Speed >= 7 && r.Air <= 0 && !r.Rail && !r.OnRamp && r.Wall == 0 && r.Hit <= Time;
            if (!held || !grip)
            {
                if (!held && grip && r.Level > 0)
                {
                    int n = r.Level;
                    Boost(r, 39 + TurboGain[n], TurboTime[n], 0.75f * n);
                    r.TurboLevel = n;
                    r.TurboDuration = TurboTime[n];
                    r.Turbo = Time + r.TurboDuration;
                    Say(r, n == 4 ? "Gold turbo!" : "Mini turbo!");
                }
                r.Level = r.Slide = 0;
                r.Charge = 0;
            }
            else if (r.Slide == 0 && r.PreloadExpiry >= Time && steer != 0)
                CommitSlide(r, Math.Sign(steer));
            else if (r.Slide != 0)
            {
                float bend = Angle(Sample(r.Distance + 5, 0, r.Cut).Yaw - road.Yaw) * r.Slide;
                r.Charge += Dt * (0.91f + 0.09f * steer * r.Slide) * (1 + Clamp(bend * 4.5f, 0, 0.65f));
                while (r.Level < 4 && r.Charge >= SparkThreshold(r.Level + 1)) r.Level++;
            }
            float yaw = r.Slide != 0 ? r.Slide * (.38f + .14f * r.Turn * r.Slide)
                : r.Hopping ? .17f * r.Preload : 0;
            r.DriftYaw = Ease(r.DriftYaw, yaw, r.Slide != 0 ? 17 : 21);
        }

        static void CommitSlide(SimKart r, int side)
        {
            r.Slide = side;
            r.PreloadExpiry = -1;
            // Cancel leftover steering from the previous turn without
            // replacing the driver's world bearing with the track tangent.
            if (r.SteerRate * side < 0) r.SteerRate = 0;
            if (r.DriftYaw * side < 0) r.DriftYaw = 0;
        }

        void Jump(SimKart r, SimPose ground, int side, bool brake)
        {
            int move = brake ? 2 : side != 0 ? 3 : 1;
            if (r.OnRamp) { r.QueuedTrick = move; return; }
            if (r.Wall != 0 || r.Rail) Takeoff(r, ground, false);
            if (r.Air > 0) { Trick(r, move); return; }
            if (r.Slide != 0) return;
            r.SideHop = side;
            r.Preload = side;
            r.PreloadExpiry = -1;
            if (r.Turn * side < 0) r.Turn = 0;
            if (r.SteerRate * side < 0) r.SteerRate = 0;
            Takeoff(r, ground, true);
        }

        void Takeoff(SimKart r, SimPose road, bool hop)
        {
            r.FromWall = r.Wall != 0;
            if (r.FromWall)
            {
                r.Shove = -r.Wall * 13;
                r.Heading = road.Yaw - r.Wall * 0.14f;
            }
            r.Rail = r.OnRamp = false;
            r.Hopping = hop;
            r.Wall = r.Chain = r.QueuedTrick = r.Slide = r.Level = 0;
            r.Charge = r.Bank = 0;
            r.Lift = hop ? 0 : Math.Max(0.96f, r.Height);
            r.LaunchFloor = road.Y;
            r.Slope = road.Grade * r.GroundSpeed;
            r.JumpTime = Time;
            r.Air = hop ? HopDuration : 0.84f;
            r.Kick = (hop ? HopGravity : 38) * r.Air / 2 - r.Lift / r.Air;
            r.VerticalSpeed = r.Kick;
        }

        void Trick(SimKart r, int move)
        {
            if (r.Hopping)
            {
                if (r.Chain > 0 || r.Air < 0.11f) return;
                r.Chain = 1;
                r.Trick = "Kick";
                return;
            }
            if (r.Chain >= 3 || r.Air < (r.Chain == 0 ? 0.36f : 0.2f) ||
                (r.Chain > 0 && Time - r.LastTrick <= 0.105f)) return;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                bool used = false;
                for (int j = 0; j < r.Chain; j++) if (r.Tricks[j] == move) used = true;
                if (!used) break;
                move = move % 3 + 1;
            }
            r.Tricks[r.Chain] = move;
            r.TrickTimes[r.Chain++] = Time;
            r.LastTrick = Time;
            r.Trick = move == 1 ? "360°" : move == 2 ? "Backflip" : "Barrel roll";
        }

        void Flight(SimKart r, SimPose road, bool held, float steer)
        {
            float t = Time - r.JumpTime, gravity = r.Hopping ? HopGravity : 38;
            float relief = 0.42f * (r.LaunchFloor + r.Slope * t - road.Y);
            r.Height = Math.Max(0, r.Lift + (r.Kick - 0.5f * gravity * t) * t + relief);
            float vy = r.VerticalSpeed = r.Kick - gravity * t + 0.42f * (r.Slope - road.Grade * r.GroundSpeed);
            if (t <= 0 || r.Height > 0.00001f || vy >= 0)
            {
                r.Air = Math.Max(0.001f, (vy + (float)Math.Sqrt(vy * vy + 2 * gravity * r.Height)) / gravity);
                return;
            }
            bool side = r.SideHop != 0 && r.Speed > 7;
            if ((r.Chain > 0 || side || r.FromWall) && r.Hit <= Time)
            {
                int n = r.Hopping ? 0 : r.Chain;
                float extra = r.FromWall ? 0.36f + 1.14f * r.WallPower : side ? 0.22f : 0;
                float duration = extra + (r.Chain == 0 ? 0 : TrickTime[n]);
                Boost(r, 40 + 3 * n + 4 * extra, duration);
                if (!held || r.FromWall || r.Chain > 0)
                    Say(r, r.FromWall ? "Wall boost!" : n == 3 ? "Triple boost!" : n == 2 ? "Double boost!" : n == 1 ? "Trick boost!" : "Hop boost!");
            }
            if (held && r.Hit <= Time && r.Speed >= 7)
            {
                int intent = r.Hopping && r.Preload != 0 ? r.Preload : Math.Sign(steer);
                if (intent != 0) CommitSlide(r, intent);
                else r.PreloadExpiry = Time + .13f;
            }
            r.Landed = Time;
            r.Chain = r.SideHop = r.Preload = 0;
            r.WallPower = r.Height = r.VerticalSpeed = r.Air = 0;
            r.FromWall = r.Hopping = false;
            r.Trick = "";
        }

        void Animate(SimKart r)
        {
            r.Yaw = r.Heading + r.DriftYaw;
            r.Roll = r.RoadRoll + r.Bank * 1.09f - r.Turn * 0.056f;
            if (r.Offroad && r.Shield <= Time)
            {
                float rumble = (.35f + ShoulderDepth(r) * .65f) * Math.Min(1, r.Speed / 24);
                r.Roll += .037f * rumble * Sin(r.Travel * 1.65f);
                r.Pitch += .023f * rumble * Sin(r.Travel * 2.12f);
            }
            if (r.Hit > Time) r.Yaw += Tau * Smooth((Time - r.LastHit) / (r.Hit - r.LastHit));
            if (r.Air <= 0) return;
            if (r.Hopping)
            {
                r.Roll -= (r.Chain > 0 ? 0.4f : 0.16f) * (r.SideHop == 0 ? 1 : r.SideHop) * Sin(Pi * (Time - r.JumpTime) / HopDuration);
                return;
            }
            r.Pitch -= r.VerticalSpeed * 0.012f;
            for (int j = 0; j < r.Chain; j++)
            {
                float age = Time - r.TrickTimes[j];
                float progress = Smooth(age / Math.Max(0.01f, Math.Min(0.48f - 0.07f * j, age + r.Air - 0.03f)));
                if (r.Tricks[j] == 1) r.Yaw += Tau * progress;
                if (r.Tricks[j] == 2) r.Pitch -= Tau * progress;
                if (r.Tricks[j] == 3) r.Roll += Tau * progress;
            }
        }
    }
}
