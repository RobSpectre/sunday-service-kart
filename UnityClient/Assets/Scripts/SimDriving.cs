using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        const float HopDuration = .28f, HopGravity = 72;
        public const int JumpTierTicks = 12, MaxJumpTicks = 45;
        const float JumpGravity = 56;
        static readonly float[] JumpDuration = { 0, .52f, .74f, .96f };
        static readonly float[] Sparks = { 0, .10f, .38f, .71f, 1.08f };
        internal static float SparkThreshold(int level) => Sparks[level];
        static readonly float[] TurboTime = { 0, 0.72f, 1.08f, 1.54f, 2.12f };
        static readonly float[] TurboGain = { 0, 9, 13, 16.5f, 20 };
        static readonly float[] TrickTime = { 0, .27f, .49f, .76f };

        bool InVehicle(SimKart r)
        {
            return !Trial && !Complete && Time >= 0 && !r.Running && r.Finished < 0 &&
                r.Air <= 0 && !r.OnRamp && r.Wall == 0 && !r.Rail && r.Hit <= Time && r.Shield <= Time;
        }

        internal bool CanSteal(SimKart r)
        {
            return !r.Exploring && InVehicle(r) && r.Cut < 0 && Time >= r.ProtectedUntil && Time >= r.StolenAt + 20;
        }

        public void LoseVehicle(SimKart r, bool explode)
        {
            if (explode)
            {
                if (rocketFailed || r.Chassis != rocketSeat || r.Vehicle != 4 || r.RaceDistance < rocketDistance || !InVehicle(r)) return;
                rocketFailed = true;
                r.ExplodedAt = Time;
            }
            else
            {
                if (!CanSteal(r)) return;
                r.StolenAt = Time;
            }
            // Identity, chosen vehicle, lap progress and held items stay put.
            // Break any speed effects so they cannot give the runner car pace.
            EndSpin(r);
            r.Running = true;
            r.Find = r.StoredFind;
            if (explode) Detonate(r, false);
            if (r.Down) return;
            r.Reversing = false;
            r.BaseSpeed = RunSpeed;
            r.Speed = Math.Min(r.Speed * .56f, RunSpeed * .72f);
            r.Boost = r.Turbo = r.Draft = r.Charge = r.DriftYaw = r.Shove = 0;
            r.Level = r.Slide = 0;
            r.JumpTicks = r.JumpLevel = 0;
            Say(r, explode ? "Rocket out! Backup in 7s" : "Carjacked! Run!", 1.65f);
        }

        void VehicleEvents(SimKart r)
        {
            if (r.Down)
            {
                if (Tick >= r.ReviveTick) Revive(r);
                return;
            }
            if (r.Walking)
            {
                if (r.ReturnAt >= 0 ? Time >= r.ReturnAt : r.CPU)
                {
                    bool exploring = r.Exploring;
                    Board(r);
                    if (r.CPU) Reset(r);
                    else r.Exploring = exploring;
                    Say(r, "Wheels back!");
                }
            }
            else if (r.Running)
            {
                if (Time < Math.Max(r.ExplodedAt,r.StolenAt) + TheftDuration) return;
                r.Running = r.PadAiming = false;
                r.AimPitch = r.Strafe = 0;
                r.StoredFind = r.Find;
                r.Find = -1;
                r.BaseSpeed = r.Setup.TopSpeed(r.Vehicle);
                if (r.Distance >= 3 * Length) Reset(r);
                Say(r, "Wheels back!");
            }
            else if (!rocketFailed && r.Chassis == rocketSeat && r.RaceDistance >= rocketDistance)
                LoseVehicle(r, true);
        }

        void Boost(SimKart r, float target, float seconds, float impulse = 0)
        {
            float cap = r.TopSpeed + (target - 39) * (r.Running ? .55f : r.ClassScale);
            r.Speed = Math.Max(r.Speed, Math.Min(cap, r.Speed + impulse + 1.2f + 0.22f * (target - 39)));
            if (r.Boost <= Time) r.Boosts.Clear();
            r.Boosts.Add((cap, Time + seconds));
            r.Boost = Math.Max(r.Boost, Time + seconds);
            RefreshBoost(r);
        }

        // Each speed cap expires on its own clock. A small bonus can't
        // prolong a gold turbo, or inherit the remaining life of a shield.
        void RefreshBoost(SimKart r)
        {
            r.BoostSpeed = 0;
            for (int i = r.Boosts.Count - 1; i >= 0; i--)
            {
                var effect = r.Boosts[i];
                if (effect.Until <= Time) r.Boosts.RemoveAt(i);
                else r.BoostSpeed = Math.Max(r.BoostSpeed, effect.Speed);
            }
        }

        void Reset(SimKart r, bool recover = true)
        {
            // Rejoin this ribbon of road. Jumping sideways to the main route
            // halfway along a shortcut could move the kart an entire block.
            if (recover && r.MissedGate)
            {
                r.Distance = r.GateDistance;
                r.Cut = r.GateCut;
                r.MissedGate = false;
            }
            EndSpin(r);
            r.EntryLocked = false;
            r.GateStreak = 0;
            r.NextGate = -1;
            r.GateAt = -100;
            r.Lane = 0;
            SimPose p = Sample(r.Distance, 0, r.Cut);
            Place(r, p);
            r.Y = p.Y;
            r.Heading = r.Motion = r.RoadYaw = p.Yaw;
            r.RoadRoll = p.Roll;
            r.Pitch = p.Pitch;
            r.Speed = Math.Min(8, r.Speed);
            r.Air = r.Height = r.VerticalSpeed = r.SteerRate = r.Shove = r.Turn = r.Bank = r.DriftYaw = 0;
            r.Grind = r.ChristPose = 0;
            r.Hopping = r.Rail = r.OnRamp = r.FromWall = r.Offroad = r.Braking = false;
            r.Reversing = r.Exploring = r.PadAiming = false;
            r.Ceiling = 0;
            r.AimPitch = r.Strafe = 0;
            r.Level = r.Slide = r.Chain = r.SideHop = r.Wall = r.QueuedTrick = r.Preload = 0;
            r.JumpTicks = r.JumpLevel = r.TrickScore = r.LastTrickScore = r.LastChain = 0;
            r.TrickProgress = 0;
            r.Trick = r.LastCombo = "";
            r.PreloadExpiry = -1;
            r.Boost = r.Turbo = r.Charge = r.WallPower = r.ResetTimer = r.BeyondShoulder = r.Draft = 0;
            Say(r, "Back on track");
        }

        float SteeringHelp(SimKart r, SimPose road, float steer, bool boosting, ref float cap)
        {
            // Light catches a wandering heading after release without pulling
            // the kart to the middle of a lane. Guided also anticipates bends.
            bool guided = r.Setup.Assist == 1;
            float free = 1 - Math.Max(Math.Abs(steer), Math.Abs(r.Turn));
            if (!guided && (free <= 0 || Math.Abs(r.Lane) > Pavement - 1)) return 0;
            float look = 7 + r.GroundSpeed * .29f;
            float curve = Angle(Sample(r.Distance + look).Yaw - road.Yaw);
            float target = road.Yaw + curve * (guided ? .79f : EngineCC == 200 ? .63f : .56f);
            if (guided)
            {
                target -= Clamp(r.Lane / look, -.29f, .29f);
                float bend = Math.Abs(Angle(Sample(r.Distance + look * 2).Yaw - road.Yaw));
                if (!boosting && bend > .42f && free > .25f)
                    cap = Math.Min(cap, Math.Max(34, look * 2 * 1.45f / bend));
            }
            float error = Angle(target - r.Heading);
            float gain = guided ? 6.2f : 4.1f;
            float limit = guided ? 1.1f : EngineCC == 200 ? .72f : .56f;
            return Clamp(error * gain, -limit, limit) * free * Smooth((r.Speed - 14) / 22);
        }

        void Drive(SimKart r, int input)
        {
            if (r.Down)
            {
                bool forward = r.CPU || (input & 1) != 0;
                float turn = r.CPU ? Clamp(Angle(r.RoadYaw - r.Heading), -1, 1) :
                    (input & 4) != 0 ? -1 : (input & 8) != 0 ? 1 : 0;
                Walk(r, forward, !r.CPU && (input & 2) != 0, turn, 0, false);
                return;
            }
            // A remote seat can be handed to a CPU while outside the circuit.
            if (r.CPU && (r.Exploring || r.MissedGate)) Reset(r);
            if (r.CPU && r.ReverseEntry) r.Heading = r.Motion;
            SimPose road = Underfoot(r);
            bool brake, gas, held = false;
            float steer;
            int edges = 0;
            if (r.CPU)
            {
                r.Reversing = false;
                AutoDrive(r, road, out gas, out brake, out steer);
                if (!r.Running && r.Item >= 0 && Time >= r.UseAt && (r.Item != Chaser || r.Place > 1))
                    Use(r);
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
            if ((edges & 128) != 0)
            {
                if (r.Walking && r.ReturnAt < 0) Board(r);
                Reset(r);
                return;
            }
            if (r.Running && !r.CPU)
            {
                Walk(r, gas, brake, steer, edges, held);
                return;
            }
            bool stunt = StuntDrive(r, road, input, gas, brake, held, steer);
            if (!stunt) HandleJump(r, road, edges, held, steer);
            // An on-foot action can be delivered with or just after a
            // remount. Do not treat a held trigger as the kart's item key.
            if ((edges & (64 | 32 | 8)) == 64 && (input >> 23) == 0)
            {
                float rolling = r.Speed;
                Use(r);
                if (r.Burnout) r.Speed = rolling;
            }

            if (r.Hit > Time) { steer = 0; held = false; }
            r.Braking = brake;
            if (!stunt) DriveWheels(r, road, steer, held, gas, brake);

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
                r.Shove = Ease(r.Shove, 0, 6);
                float shift = r.Shove * Dt;
                if (r.Hopping && r.SideHop != 0)
                {
                    float t = Clamp((Time - r.JumpTime) / HopDuration, 0, 1);
                    float next = Math.Min(1, t + Dt / HopDuration);
                    shift += r.SideHop * (held ? 1.26f : 1.82f) * (Cos(t * Pi) - Cos(next * Pi));
                }
                float distance = r.Reversing ? -travel : travel;
                float startX = r.X, startZ = r.Z;
                travel = MoveBody(r,Sin(r.Motion) * distance + road.DZ * shift,
                    Cos(r.Motion) * distance - road.DX * shift);
                road = r.CPU ? Locate(r, old) : FollowGround(r, old, travel, startX, startZ);
                if (!r.Exploring) WallContact(r, road);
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
                r.Grind = Clamp((r.Distance-r.RampStart-6)/Math.Max(1, r.RailEnd-r.RampStart-6), 0, 1);
                if (r.Distance >= r.RailEnd || r.Speed < 3)
                {
                    int move = r.QueuedTrick;
                    Takeoff(r, road, false);
                    if (move != 0 || r.Grind >= 1) Trick(r, move != 0 ? move : TreFlip);
                }
            }
            else if (r.OnRamp)
            {
                r.Height = Clamp((r.Distance - r.RampStart) * 0.16f, 0, 1.02f);
                if (r.Distance - r.RampStart >= 6)
                {
                    int queued = r.QueuedTrick;
                    r.OnRamp = false;
                    if (r.GrabRail)
                    {
                        r.Rail = true;
                        r.Grind = 0;
                        r.Slide = r.Level = 0;
                        r.Charge = r.DriftYaw = 0;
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
            SurfaceContact(r,ref road);
            if (r.Air > 0) Flight(r, road, held, steer);
            r.Offroad = r.Air <= 0 && r.Wall == 0 && !r.Rail && !r.OnRoad;
            if (r.CPU)
            {
                float outside = Math.Abs(r.Lane) - (r.Cut < 0 ? Shoulder : CutShoulder);
                r.BeyondShoulder = r.Offroad && outside > 0 ? r.BeyondShoulder + Dt : 0;
                if (r.BeyondShoulder > .72f || (r.Offroad && outside > 4.5f)) { Reset(r); return; }
            }
            else if (Rescue(r)) return;
            r.Y = road.Y + r.Height;
            r.RoadYaw = road.Yaw;
            r.RoadRoll = road.Roll;
            r.Pitch = road.Pitch;
        }

        void DriveWheels(SimKart r, SimPose road, float steer, bool held, bool gas, bool brake)
        {
            // Wind in lock gradually at speed. Clear the previous direction
            // on reversal so a correction doesn't spend a beat steering away.
            bool steering = !r.CPU && !r.Running && r.Slide == 0 && r.Air <= 0;
            bool unwind = steering && (steer == 0 || r.Turn * steer < 0);
            float pace = Smooth((r.Speed - 22) / 53);
            if (unwind && steer != 0) r.Turn = r.SteerRate = 0;
            r.Turn = Ease(r.Turn, steer, r.Slide != 0 ? 12 : r.Running ? 18 :
                !steering ? 28 : unwind ? 56 : (18 - 6.5f * pace) * r.Setup.Response);
            Drift(r, held, steer, road);

            bool protectedKart = r.Shield > Time;
            bool boosting = r.Boost > Time;
            float cap = r.TopSpeed + 1.4f * r.Level;
            if (r.CPU) cap = Math.Min(cap, r.Pace * r.SpeedFactor + 1.3f * Sin(Time * 0.66f + r.Seat));
            if (boosting) cap = Math.Max(cap, r.BoostSpeed);
            // A jump from pavement can clear a verge. Hopping in deep grass
            // retains the dirt speed limit until the kart reaches pavement.
            bool rough = !protectedKart && (r.Air <= 0 ? r.Offroad :
                (r.Hopping || r.JumpLevel > 0) && r.JumpFromDirt && !r.OnRoad);
            float severity = rough ? ShoulderDepth(r) : 0;
            // Keep coin and boost gains on dirt. A tyre over the line
            // barely costs speed, even on the least forgiving chassis.
            if (rough)
            {
                float baseLoss = r.Vehicle == 0 ? .07f : r.Vehicle == 15 ? .08f : r.Vehicle == 13 || r.Vehicle == 14 ? .10f : r.Vehicle == 7 ? .12f : .15f;
                float loss = baseLoss * r.Setup.DirtLoss;
                cap = Math.Min(cap, r.TopSpeed * (1 - loss * severity) +
                    (boosting ? Math.Max(0,r.BoostSpeed-r.TopSpeed) : 0));
            }
            bool guide = steering && r.OnRoad && r.Setup.Assist != 2 && r.Slide == 0 && r.Speed > 14 &&
                r.Hit <= Time && !r.Reversing && r.Cut < 0 && !r.OnRamp && !r.MissedGate &&
                Math.Abs(Angle(road.Yaw - r.Heading)) < .73f;
            float nudge = guide ? SteeringHelp(r, road, steer, boosting, ref cap) : 0;
            if (r.Hit > Time) cap = 11;
            if (r.Wall != 0 || r.Rail) cap = Math.Max(cap, r.TopSpeed + 3 + 10*r.Grind);
            float pull = (r.Running ? 20 : Accel[r.Vehicle]) * (1 + 0.005f * r.Coins) + (r.Slide == 0 ? 0 : 2.5f + 1.5f * r.Level);
            if (!r.Running) pull *= ClassLaunch(EngineCC) * (r.Setup.Gears == 0 ? 1 : r.Setup.Pull(r.Gear));
            if (boosting) pull = Math.Max(pull, 30 + 1.35f * (r.BoostSpeed - r.TopSpeed));
            float acceleration = brake ? -(r.Running ? 55 : Brakes[r.Vehicle] * (EngineCC == 200 ? 1.16f : 1)) : gas || boosting ? pull : -4 - r.Speed * 0.091f;
            if (r.Rail && !brake) acceleration = Math.Max(35, acceleration);
            acceleration -= 9.81f * road.Grade;
            // Brake to a stop on any surface, then keep holding it to back
            // out of a dead end. Auto-gas must never pin a kart to a wall.
            bool canBack = !r.Running && !r.CPU && r.Air<=0 && !r.OnRamp && Time>=r.SeizedAt+GrabDuration &&
                r.Wall==0 && !r.Rail && r.Hit<=Time;
            if (canBack && brake && (r.Reversing || r.Speed == 0))
            {
                r.Reversing = true;
                r.Boost = r.Turbo = 0;
                r.Speed = Math.Min(12, r.Speed + 18*Dt);
            }
            else if (r.Reversing)
            {
                r.Speed = Math.Max(0, r.Speed - 48*Dt);
                if (r.Speed==0 || !canBack) { r.Speed=0; r.Reversing=false; }
            }
            else if (r.Air <= 0 || r.Hopping || r.JumpLevel > 0)
                r.Speed = Clamp(r.Speed + acceleration * Dt, 0, Math.Max(cap, r.Speed - (rough ? 6 + 9 * severity : 29) * Dt));

            if (r.Wall != 0 || r.Rail) return;
            // Velocity trails the nose slightly. Catch the rear sooner after
            // a correction, while preserving the long slide during a drift.
            // A rail launch can carry a kart well into the next bend.
            // Give drivers more control of the landing as speed increases.
            bool inFlight = !r.Running && (!r.CPU || EngineCC == 200) && r.Air > 0 && !r.Hopping;
            float airGrip = EngineCC == 200 ? 10.3f : 8.5f;
            float grip = inFlight ? airGrip : r.Air > 0 ? 3.8f : r.Running ? 17 : steering ? 22 - 5 * severity : 12;
            float rate = (r.Running ? 2.22f : 0.92f + Steering[r.Vehicle] * 0.029f) *
                Math.Min(1, r.Speed / 7) * (brake ? 1.24f : 1);
            // Rivals at 200cc use the same extra steering lock on pavement.
            if (r.CPU && !r.Running && EngineCC == 200 && !inFlight) rate *= 1 + .18f * pace;
            if (steering)
            {
                // Extra lock out of slow corners. At speed keep the full
                // turn available but soften small corrections and taps.
                float corner = r.Setup.Corner(pace, severity);
                rate *= (1.21f - .22f * pace) * corner;
                if (EngineCC == 200) rate *= 1 + .18f * pace;
                // Help a committed turn reach the apex if the kart is
                // already running wide. Avoid changing straight-line
                // steering, the inside line, or a driver's countersteer.
                if (guide && steer != 0)
                {
                    float direction = Math.Sign(steer);
                    float bend = direction * Angle(Sample(r.Distance + 8 + .32f * r.GroundSpeed).Yaw - road.Yaw);
                    float wide = direction * Angle(road.Yaw - r.Heading) - direction * r.Lane * .032f;
                    rate *= 1 + (EngineCC == 200 ? 1.16f : .8f) * Smooth((bend - .16f) / .55f) * Smooth((wide + .02f) / .28f);
                }
                grip *= corner;
            }
            float wheel = r.Reversing ? -r.Turn : r.Turn;
            if (r.Slide != 0)
            {
                // Keep the rear stepped out to the same side. Feathering the
                // stick opens the arc, and full countersteer straightens it.
                float into = r.Turn * r.Slide;
                float arc = into < 0 ? Math.Max(0, .255f + into * .64f)
                                     : .255f + into * (1.15f - .08f * into);
                wheel = r.Slide * arc * .80f;
                grip = into < 0 ? 11 : 6.9f;
            }
            else if (!r.Running && r.Air <= 0)
                wheel *= 1.12f * (steering ? .69f + .31f * Math.Abs(wheel) : 1);
            if (!rough && !r.Running && r.Air <= 0 && Track.Surfaces != null &&
                r.OnRoad && r.Cut < 0)
            {
                float station = Wrap(r.Distance);
                foreach (var patch in Track.Surfaces)
                    if (station >= patch.Start && station < patch.End) { grip *= patch.Grip; break; }
            }
            if (r.Air > 0 && !r.Hopping)
            {
                wheel *= inFlight ? (EngineCC == 200 ? .98f : .8f) : .42f;
                if (inFlight && r.Setup.Assist != 2 && r.OnRoad && r.Cut < 0 &&
                    r.Hit <= Time && Math.Abs(Angle(road.Yaw-r.Heading)) < .83f)
                {
                    float bend = Angle(Sample(r.Distance + 8 + r.GroundSpeed*.22f).Yaw - road.Yaw);
                    float target = road.Yaw + .56f*bend - Clamp(r.Lane/42f, -.15f, .15f);
                    float correction = Clamp(Angle(target - r.Heading)*3.4f, -.63f, .63f);
                    nudge = correction * (1 - .8f*Math.Abs(steer)) * (EngineCC == 200 ? 1.76f : 1.44f);
                }
            }
            r.SteerRate = Ease(r.SteerRate, rate * wheel, r.Slide != 0 ? 10 : r.Running ? 17 : unwind ? 68 : steering ? 42 : 24);
            r.Heading = Angle(r.Heading + (r.SteerRate + nudge) * Dt);
            r.Motion = Angle(r.Motion + Angle(r.Heading - r.Motion) * (1 - (float)Math.Exp(-grip * Dt)));
        }

        static float ShoulderDepth(SimKart r)
        {
            if (r.Exploring) return 1;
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
                    r.Trick = "";
                    r.TrickScore = 0;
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
                    Impact(r, r.GroundSpeed * blow);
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
            bool grip = r.Speed >= 7 && !r.Reversing && r.Air <= 0 && !r.Rail && !r.OnRamp && r.Wall == 0 && r.Hit <= Time;
            if (!held || !grip)
            {
                // A quick left-right weave can't refresh an active turbo.
                // A longer drift can still chain into the next corner.
                if (!held && grip && r.Level > 0 && (r.Level > 1 || r.Turbo <= Time))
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
                float bend = r.Exploring ? 0 : Angle(Sample(r.Distance + 5, 0, r.Cut).Yaw - road.Yaw) * r.Slide;
                // Countersteering can hold an earned tier, but driving
                // straight with the slide latched shouldn't build sparks.
                float arc = Clamp(r.SteerRate * r.Slide / .22f, 0, 1);
                r.Charge += Dt * arc * (0.91f + 0.09f * steer * r.Slide) * (1 + Clamp(bend * 4.5f, 0, 0.65f));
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

        void HandleJump(SimKart r, SimPose ground, int edges, bool held, float steer)
        {
            // A directional press always leaves the ground on this tick.
            // Only a straight held press arms the spring. Count simulation
            // ticks, including the first one, so packet pairs behave identically
            // to local input. Holding through auto-launch cannot arm it again.
            if (r.CPU || r.Hit > Time || r.Slide != 0)
            {
                if (r.ChargingJump) r.JumpTicks = r.JumpLevel = 0;
                return;
            }
            bool pressed = (edges & 7) != 0;
            int side = (edges & 6) == 2 ? -1 : (edges & 6) == 4 ? 1 : Math.Sign(steer);
            if (r.OnRamp || r.Rail || r.Wall != 0 || r.Air > 0)
            {
                if (r.ChargingJump) r.JumpTicks = r.JumpLevel = 0;
                if (!pressed) return;
                int move = (edges & 256) != 0 && !r.Running ? (side == 0 ? ChristAir : TreFlip)
                    : Command(side, (edges & 16) != 0);
                if (r.OnRamp) { r.QueuedTrick = move; return; }
                if (r.Wall != 0 || r.Rail) Takeoff(r, ground, false);
                Trick(r, move);
                return;
            }
            if (!pressed && !r.ChargingJump) return;
            if (held && (side == 0 || r.JumpLevel > 0))
            {
                r.JumpTicks++;
                r.JumpLevel = Math.Min(3, r.JumpTicks / JumpTierTicks);
                if (r.JumpTicks < MaxJumpTicks) return;
            }
            int tier = r.JumpLevel;
            if (tier > 0) side = 0;
            r.SideHop = side;
            r.Preload = side;
            r.PreloadExpiry = -1;
            if (r.Turn * side < 0) r.Turn = 0;
            if (r.SteerRate * side < 0) r.SteerRate = 0;
            Takeoff(r, ground, tier == 0, tier);
        }

        void Takeoff(SimKart r, SimPose road, bool hop, int tier = 0)
        {
            if (!r.Rail) r.Grind = 0;
            r.FromWall = r.Wall != 0;
            if (r.FromWall)
            {
                r.Shove = -r.Wall * 13;
                r.Heading = road.Yaw - r.Wall * 0.14f;
            }
            r.Rail = r.OnRamp = false;
            r.Hopping = hop;
            r.JumpFromDirt = !r.OnRoad;
            r.JumpReward = r.Speed >= 7 && !r.Reversing && Time >= r.NextJumpReward;
            r.Wall = r.Chain = r.QueuedTrick = r.Slide = r.Level = 0;
            r.Charge = r.Bank = 0;
            r.JumpTicks = r.TrickScore = 0;
            r.JumpLevel = tier;
            r.TrickProgress = 0;
            r.Trick = "";
            r.Lift = hop || tier > 0 ? 0 : Math.Max(0.96f, r.Height);
            r.LaunchFloor = road.Y;
            r.Slope = road.Grade * r.GroundSpeed;
            r.JumpTime = Time;
            r.Air = hop ? HopDuration : tier > 0 ? JumpDuration[tier] : .84f + .26f*r.Grind;
            r.Kick = Gravity(r) * r.Air / 2 - r.Lift / r.Air;
            r.VerticalSpeed = r.Kick;
        }

        static float Gravity(SimKart r) => r.Hopping ? HopGravity : r.JumpLevel > 0 ? JumpGravity : 38;

        const int Spin = 1, Flip = 2, Kickflip = 3, Heelflip = 4,
            Corkscrew = 5, Rodeo = 6, BigSpin = 7, DoubleSpin = 8, Hardflip = 9, Grab = 10,
            TreFlip = 11, ChristAir = 12;
        static readonly string[] StuntNames = { "", "360", "Backflip", "Kickflip", "Heelflip",
            "Corkscrew", "Rodeo", "Big Spin", "720", "Hardflip", "Nose Grab", "360 Flip", "Christ Air" };
        static readonly int[] StuntPoints = { 0, 125, 200, 175, 175, 325, 350, 300, 325, 300, 70, 375, 400 };

        static int Command(int side, bool brake)
        {
            if (brake) return side < 0 ? Corkscrew : side > 0 ? Rodeo : Flip;
            return side < 0 ? Kickflip : side > 0 ? Heelflip : Spin;
        }

        void Trick(SimKart r, int move)
        {
            if (r.Hopping)
            {
                if (r.Chain > 0 || r.Air < 0.11f) return;
                move = Grab;
            }
            else if (r.Chain >= 3 || r.Air < .18f || (r.Chain > 0 && Time - r.LastTrick < .11f)) return;

            // Repeating an input links a new move. Deliberately mixing
            // directions is worth a little more than mashing one button.
            bool repeat = Array.IndexOf(r.Tricks, move, 0, r.Chain) >= 0;
            if (repeat)
            {
                if (r.Chain == 1) move = move == Spin ? Kickflip : Spin;
                else move = move == Spin ? BigSpin : move == Flip ? DoubleSpin : Hardflip;
            }
            r.Tricks[r.Chain++] = move;
            r.LastTrick = Time;
            r.Trick = StuntNames[move];
            int value = StuntPoints[move];
            r.TrickScore += (r.Chain == 1 ? (int)(250*r.Grind) : 0) + (repeat ? value * 3 / 4 : value) + 50 * (r.Chain - 1);
        }

        void Flight(SimKart r, SimPose road, bool held, float steer)
        {
            float t = Time - r.JumpTime, gravity = Gravity(r);
            float relief = (r.Exploring ? 1f : .42f) * (r.LaunchFloor + r.Slope * t - road.Y);
            r.Height = Math.Max(0, r.Lift + (r.Kick - 0.5f * gravity * t) * t + relief);
            float vy = r.VerticalSpeed = r.Kick - gravity * t + 0.42f * (r.Slope - road.Grade * r.GroundSpeed);
            if (r.Ceiling > 0 && r.Height>r.Ceiling && vy>0)
            {
                Fall(r,road.Y,r.Ceiling);
                return;
            }
            if (t <= 0 || r.Height > 0.00001f || vy >= 0)
            {
                r.Air = Math.Max(0.001f, (vy + (float)Math.Sqrt(vy * vy + 2 * gravity * r.Height)) / gravity);
                return;
            }
            r.LastChain = r.Chain;
            r.LastTrickScore = r.TrickScore;
            r.LastCombo = r.Chain == 0 ? "" : StuntNames[r.Tricks[0]];
            for (int i = 1; i < r.Chain; i++) r.LastCombo += " + " + StuntNames[r.Tricks[i]];
            bool manual = r.Hopping || r.JumpLevel > 0;
            if ((r.Chain > 0 || r.FromWall) && r.Hit <= Time && (!manual || r.JumpReward))
            {
                if (manual) r.NextJumpReward = Time + 1;
                float wallBonus = r.FromWall ? .36f + 1.14f * r.WallPower : 0;
                float duration = wallBonus + TrickTime[r.Chain] + .00062f * r.TrickScore;
                Boost(r, 40 + 2 * r.Chain + 4 * wallBonus + .005f * r.TrickScore, duration, .0025f * r.TrickScore);
                if (r.Chain == 0) Say(r, "Wall boost!");
            }
            if (held && r.Hit <= Time && r.Speed >= 7)
            {
                int intent = r.Hopping && r.Preload != 0 ? r.Preload : Math.Sign(steer);
                if (intent != 0) CommitSlide(r, intent);
                else r.PreloadExpiry = Time + .13f;
            }
            r.Landed = Time;
            r.Chain = r.SideHop = r.Preload = 0;
            r.JumpLevel = r.TrickScore = 0;
            r.TrickProgress = 0;
            r.Grind = r.WallPower = r.Height = r.VerticalSpeed = r.Air = 0;
            r.FromWall = r.Hopping = false;
            r.Trick = "";
        }

        void Animate(SimKart r)
        {
            if (r.Burnout || r.ReverseEntry) ResolveSpin(r);
            r.ChristPose = 0;
            r.Yaw = r.Heading + r.DriftYaw;
            r.Roll = r.RoadRoll + r.Bank * 1.09f - r.Turn * 0.056f;
            if (r.Offroad && !r.Walking && r.Shield <= Time)
            {
                float rumble = (.35f + ShoulderDepth(r) * .65f) * Math.Min(1, r.Speed / 24);
                r.Roll += .037f * rumble * Sin(r.Travel * 1.65f);
                r.Pitch += .023f * rumble * Sin(r.Travel * 2.12f);
            }
            if (r.Hit > Time && r.StunnedUntil <= Time) r.Yaw += Tau * Smooth((Time - r.LastHit) / (r.Hit - r.LastHit));
            if (r.Air <= 0) return;
            if (r.Hopping)
            {
                r.Roll -= (r.Chain > 0 ? 0.4f : 0.16f) * (r.SideHop == 0 ? 1 : r.SideHop) * Sin(Pi * (Time - r.JumpTime) / HopDuration);
                if (r.Chain > 0) r.Pitch += .29f * Sin(Pi * Smooth((Time - r.LastTrick) / Math.Max(.01f, Time - r.LastTrick + r.Air)));
                return;
            }
            r.Pitch -= r.VerticalSpeed * .012f * Clamp(r.Air * 9, 0, 1);
            // Serialize the moves instead of rotating around every axis
            // simultaneously. Re-time the unfinished portion as the ground
            // approaches so the wheels always come down first on a slope.
            if (r.TrickProgress >= r.Chain) return;
            float remaining = r.Chain - r.TrickProgress;
            float rate = Math.Max(r.Tricks[(int)r.TrickProgress] == ChristAir ? 1.28f : 2.52f, remaining / Math.Max(Dt, r.Air - .04f));
            r.TrickProgress = Math.Min(r.Chain, r.TrickProgress + Dt * rate);
            int j = (int)r.TrickProgress;
            if (j >= r.Chain) return;
            float u = r.TrickProgress - j;
            float turn = Tau * (.30f * u + .70f * Smooth(u));
            float tuck = Sin(Pi * u);
            switch (r.Tricks[j])
            {
                case Spin: r.Yaw += turn; r.Roll -= .35f * tuck; break;
                case Flip: r.Pitch -= turn; r.Yaw += .22f * tuck; break;
                case Kickflip: r.Roll += turn; r.Pitch -= .31f * tuck; break;
                case Heelflip: r.Roll -= turn; r.Pitch -= .31f * tuck; break;
                case Corkscrew: r.Yaw -= turn; r.Roll += turn; r.Pitch -= .44f * tuck; break;
                case Rodeo: r.Yaw += turn; r.Pitch -= turn; r.Roll -= .64f * tuck; break;
                case ChristAir: r.ChristPose = Smooth(Math.Min(1, tuck * 1.4f)); break;
                case TreFlip: r.Yaw += turn; r.Roll += turn; r.Pitch -= .48f*tuck; break;
                case BigSpin: r.Yaw += turn; r.Roll -= turn; r.Pitch += .53f * tuck; break;
                case DoubleSpin: r.Yaw -= turn * 2; r.Roll += .48f * tuck; break;
                case Hardflip: r.Pitch += turn; r.Roll += turn; r.Yaw -= .48f * tuck; break;
            }
        }
    }
}
