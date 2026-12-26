using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        public const int GasBit = 1;
        const float HopDuration = .28f, HopGravity = 72;
        public const int JumpTierTicks = 12, MaxJumpTicks = 45;
        const float JumpGravity = 56;
        static readonly float[] JumpDuration = { 0, .52f, .74f, .96f };
        static readonly float[] Sparks = { 0, .10f, .38f, .71f, 1.08f };
        internal static float SparkThreshold(int level) => Sparks[level];
        static readonly float[] TurboTime = { 0, 0.72f, 1.08f, 1.54f, 2.12f };
        static readonly float[] TurboGain = { 0, 9, 13, 16.5f, 20 };
        static readonly float[] TrickTime = { 0, .27f, .49f, .76f };

        public float Deadline { get; private set; } = float.PositiveInfinity;
        public float ResultsAt { get; private set; } = float.PositiveInfinity;
        public bool WaitingForDrivers { get; private set; }

        // The nearest segment can round to the start before the kart has
        // passed the arch. Sweep the actual motion across its finite width.
        bool CrossFlag(SimKart k,float old,float x,float z,bool rejoining)
        {
            float finish = Length;
            // Negative stations belong to the grid. A driver may also come
            // straight in from the grass, or loop around after passing wide.
            if (rejoining ? old <= 0 : old < finish-5) return false;
            if (Math.Abs(Gap(k.Distance)) > 5) return false;
            var flag = Sample(0);
            float before = (x-flag.X)*flag.DX + (z-flag.Z)*flag.DZ;
            float after = (k.X-flag.X)*flag.DX + (k.Z-flag.Z)*flag.DZ;
            if (before < 0 && after >= 0)
            {
                float t = -before/(after-before);
                float lane = (x+t*(k.X-x)-flag.X)*flag.DZ - (z+t*(k.Z-z)-flag.Z)*flag.DX;
                if (Math.Abs(lane) > Pavement || after-before > 4) return false;
                float crossing = Math.Max(0,Time-Dt*(1-t));
                if (crossing > Deadline) return true;
                k.LastLapTime = crossing-k.LapStartedAt;
                if (k.Lap < Laps)
                {
                    k.Lap++;
                    k.LapStartedAt = crossing;
                    // Carry the sub-tick overshoot through the line. No
                    // placement, braking, throttle or animation reset.
                    k.Distance = after;
                    // A runner may have left their kart just behind the
                    // stripe. Remounting it must not award another lap.
                    if (k.Running && k.ParkedDistance>=Length-SimGrid.Depth)
                        k.ParkedDistance -= Length;
                    k.ResetTimer = 0;
                    k.GateStreak = 0;
                    k.NextGate = -1;
                    k.PalIndex = 0;
                    k.FiveAt = -100;
                    k.BoostedStations = 0;
                    if (Stations.Length != 0) UpdateStation(k,after);
                    Say(k,k.Lap == Laps ? "Final lap!" : "Lap " + k.Lap + "!",1.5f);
                    return true;
                }
                k.Finished = crossing;
                k.Distance = finish+after;
                k.Boost = k.Turbo = k.Draft = k.Charge = k.Shove = 0;
                k.JumpTicks = k.Level = k.Slide = 0;
                k.Braking = false;
                k.Park();
                Say(k,"Finish!",2);
                return true;
            }
            if (after < 0 && (k.Distance >= finish || k.Distance == 0)) k.Distance = finish-.001f;
            return false;
        }

        // A finish is final. Keep the wheels turning and the rider waving,
        // without re-entering the item, ramp, steering or contact loops.
        void RollOut(SimKart k)
        {
            float lane = SimGrid.FinishLane(k.Seat);
            k.Speed = Ease(k.Speed,k.Running ? 9/PaceScale : 32,1.6f);
            k.Distance += k.GroundSpeed*Dt;
            k.Travel += k.GroundSpeed*Dt;
            k.Lane += Clamp((lane-k.Lane)*1.8f,-5,5)*Dt;
            k.DriftYaw = Ease(k.DriftYaw,0,8);
            k.Turn = Ease(k.Turn,0,8);
            var p = Sample(k.Distance,k.Lane);
            k.X = p.X; k.Z = p.Z;
            k.RoadYaw = p.Yaw; k.RoadRoll = p.Roll; k.Pitch = p.Pitch;
            k.Motion = k.Heading = Angle(p.Yaw+Ease(Angle(k.Heading-p.Yaw),0,9));
            if (k.Air > 0) Flight(k,p);
            k.Y = p.Y+k.Height;
        }

        void UpdateFinish(int[] controls)
        {
            int humans = 0, pending = 0;
            float first = float.PositiveInfinity, last = 0;
            bool racingFinalLap = false;
            for (int i = 0; i < Humans; i++)
            {
                if (Read(controls,i) < 0) continue;
                humans++;
                float crossed = Karts[i].Finished;
                if (crossed < 0)
                {
                    pending++;
                    if (Karts[i].Lap==Laps && (Karts[i].Speed>0 || Karts[i].Running)) racingFinalLap = true;
                    continue;
                }
                first = Math.Min(first,crossed);
                last = Math.Max(last,crossed);
            }
            // A fast CPU never starts the grace period for a family.
            if (float.IsInfinity(Deadline) && !float.IsInfinity(first))
            {
                // Spread grows over three laps in a field of twelve. Set one
                // fixed clock at the first human finish, long enough for the
                // rest of the family on every course.
                float grace = EngineCC==50 ? 30 : 20;
                if (racingFinalLap) grace = Clamp(first*.22f,grace+20,80);
                Deadline = first+grace;
            }
            WaitingForDrivers = pending > 0 && !float.IsInfinity(Deadline);
            ResultsAt = humans > 0 && pending == 0 ? last+2.5f : Deadline;
            Complete = Time >= ResultsAt || (humans == 0 && Karts[Order[Order.Length-1]].Finished >= 0);
        }

        void Boost(SimKart r, float target, float seconds, float impulse = 0)
        {
            float cap = r.TopSpeed + (target - 39) * r.ClassScale;
            // A tag while parked should not pull the kart out from under
            // a player holding the brake. The reward clock still starts.
            if (!r.Braking) r.Speed = Math.Max(r.Speed, Math.Min(cap, r.Speed + impulse + 1.2f + 0.22f * (target - 39)));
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

        void Reset(SimKart r)
        {
            r.Exploring = false;
            r.Park();
            r.Recoveries++;
            r.GateStreak = 0;
            r.NextGate = -1;
            r.GateAt = -100;
            r.GuideLane = r.Lane = 0;
            SimPose p = Sample(r.Distance, 0, r.Cut);
            Place(r, p);
            r.Y = p.Y;
            r.Heading = r.Motion = r.RoadYaw = p.Yaw;
            r.RoadRoll = p.Roll;
            r.Pitch = p.Pitch;
            r.Speed = Math.Min(8, r.Speed);
            r.ContactTick = -100;
            r.Air = r.Height = r.VerticalSpeed = r.SteerRate = r.Shove = r.Turn = r.DriftYaw = 0;
            r.Grind = r.ChristPose = 0;
            r.Hopping = r.Rail = r.OnRamp = r.Offroad = r.Braking = false;
            r.Ceiling = 0;
            r.Level = r.Slide = r.Chain = r.SideHop = r.QueuedTrick = 0;
            r.JumpTicks = r.JumpLevel = r.TrickScore = r.LastTrickScore = r.LastChain = 0;
            r.TrickProgress = 0;
            r.Trick = r.LastCombo = "";
            r.Boost = r.Turbo = r.Charge = r.ResetTimer = r.BeyondShoulder = r.Draft = 0;
            Say(r, "Back on track");
        }

        void Drive(SimKart r, int input)
        {
            if (r.CPU && r.Exploring) { Reset(r); return; }
            if (r.CPU) input = 0;
            int edges = (input >> 5) & 1023;
            if ((edges & 128) != 0) { Reset(r); return; }

            float direction = (input & 4) != 0 ? -1 : (input & 8) != 0 ? 1 : 0;
            int pressure = (input >> 15) & 255;
            if (pressure != 0) direction *= pressure / 255f;
            SimPose road = r.Exploring ? TerrainPose(r.X,r.Z,r.Heading,Level(r)) : Sample(r.Distance,r.Lane,r.Cut);
            Pedals(r,(input & GasBit) != 0,(input & 2) != 0,out bool power,out bool brake);
            bool slow;
            float steer;
            if (r.CPU) Guide(r,road,out slow,out steer);
            else Steer(r,road,direction,out slow,out steer);
            int way = Way(r,road);

            // Ramps give everyone a trick. Players can also hop or hold
            // the same button for a bigger jump, with no required combo.
            HandleJump(r, road, edges, (input & 16) != 0, direction);
            if (r.Air > 0 && !r.Hopping && r.JumpLevel == 0 && Time - r.JumpTime > .12f && r.Chain == 0)
                Trick(r, 1 + r.Id % 3);
            r.Braking = brake || slow;
            Drift(r,road,(input & 16) != 0,direction,way);
            DriveWheels(r,road,steer,power,brake,slow);

            float old = r.Distance;
            float travel = r.GroundSpeed * Dt / (float)Math.Sqrt(1 + road.Grade * road.Grade);
            // The tread rolls backwards too. A slide drags the tyres sideways.
            r.Travel += r.Gait * r.GroundSpeed * Dt;
            if (r.Rail)
            {
                r.Distance += travel;
                road = Sample(r.Distance);
                r.Motion = r.Heading = road.Yaw;
                r.SteerRate = r.Shove = 0;
                r.Lane = Ease(r.Lane, r.RampLane, 22);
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
                    // Holding on for a slide keeps the hop close to its line.
                    shift += way * r.SideHop * (r.SlideReady ? .8f : 1.82f) * (Cos(t * Pi) - Cos(next * Pi));
                }
                // A hop or item shove can outlast the steering preview.
                // With help enabled, ease out of outward motion at the
                // painted edge. Manual steering is free to cross it.
                if (r.Help > 0 && !r.CPU && !r.Exploring)
                {
                    float width = Verge(r,way);
                    float edge = r.Help*Smooth((Math.Abs(r.Lane)/width-.71f)/.28f);
                    if (edge > 0)
                    {
                        if (shift*r.Lane > 0) shift *= 1-edge;
                        float yaw = road.Yaw+(way < 0 ? Pi : 0);
                        float angle = Angle(r.Motion-yaw);
                        if (way*angle*r.Lane > 0)
                        {
                            // Tyres on full lock can still run wide in a fast
                            // bend. The help never lets that become a drive
                            // through the fields: it turns in at the verge.
                            float far = r.Help*Smooth((Math.Abs(r.Lane)-width-.4f)/(r.Cut < 0 ? 2.6f : .85f));
                            r.Motion = Angle(r.Motion-angle*edge*.24f);
                            r.Motion = Angle(r.Motion-(Angle(r.Motion-yaw)+way*Math.Sign(r.Lane)*.07f)*far);
                            r.Heading = Angle(r.Heading-Angle(r.Course-yaw)*edge*.13f);
                        }
                    }
                }
                float startX = r.X, startZ = r.Z;
                MoveBody(r, Sin(r.Motion) * travel + road.DZ * shift, Cos(r.Motion) * travel - road.DX * shift);
                road = r.CPU ? Locate(r,old) : DrivingSurface(r,old,startX,startZ);
            }

            road.Y += CrossRise(road, r.Lane, r.Cut);
            if (r.Rail)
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
            if (r.Air > 0) Flight(r, road);
            r.Offroad = r.Air <= 0 && !r.Rail && !r.OnRoad;
            if (r.CPU)
            {
                float outside = Math.Abs(r.Lane) - (r.Cut < 0 ? Shoulder : CutShoulder);
                r.BeyondShoulder = r.Offroad && outside > 0 ? r.BeyondShoulder + Dt : 0;
                if (r.BeyondShoulder > .72f || outside > 4.5f) { Reset(r); return; }
                if (Rescue(r)) return;
            }
            else if (Wedged(r,power)) { Reset(r); return; }
            r.Y = road.Y + r.Height;
            r.RoadYaw = road.Yaw;
            r.RoadRoll = road.Roll;
            r.Pitch = road.Pitch;
        }

        void DriveWheels(SimKart r, SimPose road, float steer, bool gas, bool brake, bool slow)
        {
            // The wheel takes a moment to wind on, longer at speed, and comes
            // back sooner than it went. The help corrects at full rate.
            bool steering = !r.CPU && r.Air <= 0;
            bool unwind = steering && (steer == 0 || r.Turn * steer < -.02f);
            float pace = Smooth((r.Speed - 22) / 53);
            r.Turn = Ease(r.Turn, steer, !steering ? 28 : (unwind ? 26 : 19 - 6*pace) * r.Setup.Response);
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
                float loss = DirtPenalty[r.Vehicle] * r.Setup.DirtLoss;
                cap = Math.Min(cap, r.TopSpeed * (1 - loss * severity) +
                    (boosting ? Math.Max(0,r.BoostSpeed-r.TopSpeed) : 0));
            }
            float surface = 1;
            if (!rough && r.Air <= 0 && r.OnRoad && r.Cut < 0 && Track.Surfaces != null)
            {
                float station = Wrap(r.Distance);
                foreach (var patch in Track.Surfaces)
                    if (station >= patch.Start && station < patch.End) { surface = patch.Grip; break; }
            }
            if (r.Air <= 0 && !boosting && !rough)
            {
                // Rolling resistance on uneven pavement favours all-terrain
                // chassis. Scrub comes from actual steering lock, never from
                // the shape of the road or an anticipated corner.
                float rolling = (1-surface) * (DirtPenalty[r.Vehicle]-.05f) * 4f
                    * (r.Setup.Tires == 2 ? .73f : r.Setup.Tires == 1 ? 1.19f : 1);
                float loaded = Math.Min(1, Math.Abs(r.SteerRate) / r.ClassScale);
                float scrub = loaded * (.026f + (EngineCC == 50 ? .0165f : .014f)*(17-Steering[r.Vehicle]));
                if (r.Slide!=0) scrub *= .28f;
                // A small child leans on the wheel all the way round. In the
                // gentlest class the help forgives most of that.
                else if (!r.CPU) scrub *= r.SteeringAssist && EngineCC == 50 ? .4f : .72f;
                // Balance quicker launches with better corner exit speed for
                // high-grip drivers, including at the slower assisted pace.
                float gripWeight = EngineCC == 50 ? 1.3f : EngineCC == 200 ? 1.5f : .95f;
                float loss = (rolling + scrub) * (1 - (r.Driver.Grip-1)*gripWeight);
                cap = Math.Min(cap, r.TopSpeed * (1-loss) + 1.4f*r.Level);
            }
            if (r.Rail) cap = Math.Max(cap, r.TopSpeed + 3 + 10*r.Grind);
            float pull = Accel[r.Vehicle] * Punch(r.RoadFraction) * r.Driver.Launch * (1 + .0015f * r.Coins) + (r.Slide == 0 ? 0 : 2.5f + 1.5f * r.Level);
            pull *= ClassLaunch(EngineCC) * (r.Setup.Gears == 0 ? 1 : r.Setup.Pull(r.Gear));
            if (boosting) pull = Math.Max(pull, 30 + 1.35f * (r.BoostSpeed - r.TopSpeed));
            // Help eases off for a bend, well short of standing on the pedal.
            float acceleration = brake || slow ? -Brakes[r.Vehicle] * r.Driver.Brake * (EngineCC == 200 ? 1.16f : 1) * (brake || r.CPU ? 1 : .8f)
                : gas || boosting ? pull : -4 - r.Speed * .091f;
            if (r.Rail && !brake && !slow) acceleration = Math.Max(35, acceleration);
            // Keep a parked kart still even on a steep downhill grid.
            if (gas || boosting || r.Speed > 0) acceleration -= 9.81f * road.Grade * Cos(r.Motion-road.Yaw);
            if (r.Air <= 0 || r.Hopping || r.JumpLevel > 0 || (!r.CPU && (brake || slow)))
                r.Speed = Clamp(r.Speed + acceleration * Dt, 0, Math.Max(cap, r.Speed - (rough ? 6 + 9 * severity : 29) * Dt));

            if (r.Rail) return;
            // Velocity trails the nose. The tyres hold a small slip angle,
            // give way as it grows, and take hold again over a few tenths.
            // A rail launch can carry a kart well into the next bend.
            // Give drivers more control of the landing as speed increases.
            bool inFlight = r.Air > 0 && !r.Hopping;
            float airGrip = r.CPU ? 10.3f : EngineCC == 200 ? 16 : 13;
            float grip = inFlight ? airGrip : r.Air > 0 ? 3.8f : 12;
            if (steering)
            {
                float slip = Math.Abs(Angle(r.Course-r.Motion));
                float bite = r.OwnSlide ? 6.4f : (19-5*pace)*(1-.36f*Smooth((slip-.09f)/.30f))*(1-.22f*severity);
                r.Tread = r.Tread <= 0 ? bite : Ease(r.Tread,bite,r.OwnSlide ? 16 : 7);
                grip = r.Tread;
            }
            float rate = (0.92f + Steering[r.Vehicle] * 0.029f) *
                Math.Min(1, r.Speed / 7) * (brake || slow ? 1.24f : 1);
            rate *= r.Driver.Turn;
            grip *= r.Driver.Grip;
            // Rivals at 200cc use the same extra steering lock on pavement.
            if (r.CPU && EngineCC == 200 && !inFlight) rate *= 1 + .18f * pace;
            if (steering)
            {
                // Extra lock out of slow corners. At speed keep the full
                // turn available but soften small corrections and taps.
                float corner = r.Setup.Corner(pace, severity);
                rate *= (1.34f - .16f * pace) * corner;
                if (EngineCC == 200) rate *= 1 + .18f * pace;
                grip *= corner;
            }
            // A deliberate brake-and-turn loads the front tires, even on
            // landing. Extra lock scales with the input, never with the road.
            if (!r.CPU && (brake || slow)) rate *= 1 + .17f * pace;
            // A slide keeps turning by itself. Leaning in tightens it and
            // steering the other way opens it out, without ending it.
            float wheel = r.OwnSlide ? .64f*r.Slide + .52f*r.Turn : r.Turn;
            if (r.Air <= 0)
                wheel *= 1.12f * (steering ? .84f + .16f * Math.Abs(wheel) : 1);
            grip *= surface;
            if (r.Air > 0 && !r.Hopping)
            {
                wheel *= !inFlight ? .42f : r.CPU ? .98f : EngineCC == 200 ? 1.30f : 1.06f;
            }
            // Throttle against a solid face can leave the speedometer at
            // zero every tick. Keep steering authority briefly under power.
            if (r.Air<=0 && r.Speed<7 && steer!=0 && gas && !brake && Tick-r.ContactTick<=8)
                rate=Math.Max(rate,2.45f);
            r.SteerRate = Ease(r.SteerRate, rate * wheel, unwind ? 27 : steering ? 21 - 5*pace : 24);
            r.Heading = Angle(r.Heading + r.SteerRate * Dt);
            r.Motion = Angle(r.Motion + Angle(r.Course - r.Motion) * (1 - (float)Math.Exp(-grip * Dt)));
        }

        // Keep the camera on the kart's side of the angle wrap. Blending
        // from the road toward a kart facing backwards picks opposite arcs
        // on consecutive frames as its heading wobbles across 180 degrees.
        internal float ChaseYaw(SimKart k, float current, bool rear, float dt)
        {
            float half = k.Reverse != k.Backing ? Pi : 0, course = k.Motion + half;
            float target = k.Running ? k.Heading : k.Heading + (k.Backing ? Pi : 0);
            if (!k.Running && !k.Exploring)
            {
                int way = Cos(k.RoadYaw - course) < 0 ? -1 : 1;
                float yaw = k.RoadYaw + (way < 0 ? Pi : 0), road = Angle(yaw - course);
                float forward = Smooth(Cos(road));
                float nose = target;
                target = course + .28f * forward * road;
                target += .21f * Angle(nose - target);
                if (forward > 0 && k.OnRoad && k.Cut < 0 && !rear)
                {
                    float ahead = CourseYaw(k.Distance + way*(8 + .38f * k.GroundSpeed),-1);
                    const float limit = 13 * Pi / 180;
                    target += Clamp(.36f * Angle(ahead - k.RoadYaw), -limit, limit)
                        * forward * Clamp(k.Speed / 60, 0, 1);
                }
            }
            if (dt == 0) return target;
            // Trail a turn slightly. A change of gear is a steady half circle.
            float gap = Angle(target - current);
            float step = gap * (1 - (float)Math.Exp(-9 * dt)), most = 6.4f * dt;
            return current + Clamp(step,-most,most);
        }

        static float ShoulderDepth(SimKart r)
        {
            if (r.Exploring) return 1;
            float infield = r.Cut < 0 ? Pavement : CutPavement;
            float outer = r.Cut < 0 ? Shoulder : CutShoulder;
            return Clamp((Math.Abs(r.Lane) - infield) / (outer - infield), 0, 1);
        }

        // Hop with the wheel turned and keep holding to slide. Rivals and
        // assisted drivers also spark through real bends without the button.
        void Drift(SimKart r, SimPose road, bool held, float steer, int way)
        {
            bool grounded = r.OnRoad && r.Air <= 0 && !r.Rail && !r.OnRamp;
            if (!held) r.SlideReady = false;
            int side = 0;
            if (r.OwnSlide && held && grounded && r.Speed >= 11) side = r.Slide;
            else if (r.SlideReady && grounded && r.Speed >= 13 && Math.Abs(steer) > .22f)
            {
                side = Math.Sign(steer);
                r.OwnSlide = true;
                r.SlideReady = false;
            }
            bool own = r.OwnSlide && side != 0;
            if (side == 0 && (r.CPU || r.SteeringAssist) && !r.SlideReady && grounded && r.Speed >= 18)
            {
                float bend = Angle(CourseYaw(r.Distance + way * 10 * Ratio(r.Cut), r.Cut) - road.Yaw);
                if (Math.Abs(bend) > .07f && r.SteerRate * Math.Sign(bend) > .18f) side = Math.Sign(bend);
            }
            if (side != r.Slide || own != r.OwnSlide)
            {
                bool release = !r.OwnSlide || (!held && grounded);
                if (r.Level > 0 && r.Turbo <= Time && release)
                {
                    Boost(r,39 + TurboGain[r.Level],TurboTime[r.Level],(r.OwnSlide ? 1.8f : .75f)*r.Level);
                    r.TurboLevel = r.Level;
                    r.TurboDuration = TurboTime[r.Level];
                    r.Turbo = Time + r.TurboDuration;
                    Say(r,r.Level == 4 ? "Gold turbo!" : "Mini turbo!");
                }
                r.Slide = side;
                r.Level = 0;
                r.Charge = 0;
                r.OwnSlide = own;
            }
            if (side != 0)
            {
                r.Charge += own ? Dt*(.78f + .3f*steer*side) : Dt;
                while (r.Level < 4 && r.Charge >= SparkThreshold(r.Level + 1)) r.Level++;
            }
            r.DriftYaw = Ease(r.DriftYaw, side * (own ? .30f + .1f*steer*side : r.CPU ? .24f : .12f), own ? 9 : 7);
        }

        void HandleJump(SimKart r, SimPose ground, int edges, bool held, float steer)
        {
            // A directional press always leaves the ground on this tick.
            // Only a straight held press arms the spring. Count simulation
            // ticks from the first press. Holding through auto-launch cannot arm it again.
            if (r.CPU)
            {
                if (r.ChargingJump) r.JumpTicks = r.JumpLevel = 0;
                return;
            }
            bool pressed = (edges & 7) != 0;
            int side = (edges & 6) == 2 ? -1 : (edges & 6) == 4 ? 1 : Math.Sign(steer);
            if (r.OnRamp || r.Rail || r.Air > 0)
            {
                if (r.ChargingJump) r.JumpTicks = r.JumpLevel = 0;
                if (!pressed)
                {
                    // A held direction just after release also counts. Keep
                    // explicit combo taps and ordinary drift hops independent.
                    if (r.JumpLevel > 0 && r.Chain == 0 && Time-r.JumpTime <= .21f && Math.Abs(steer) >= .35f)
                        Trick(r, steer < 0 ? RollLeft : RollRight);
                    return;
                }
                int move = Command(side, (edges & 16) != 0);
                if (r.OnRamp) { r.QueuedTrick = move; return; }
                if (r.Rail) Takeoff(r, ground, false);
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
            r.SlideReady = held && tier == 0;
            if (r.Turn * side < 0) r.Turn = 0;
            if (r.SteerRate * side < 0) r.SteerRate = 0;
            Takeoff(r, ground, tier == 0, tier);
            if (tier > 0 && Math.Abs(steer) >= .35f)
                Trick(r, steer < 0 ? RollLeft : RollRight);
            else if (tier == 0 && side != 0 && r.Speed >= 7 && r.Boost > Time)
            {
                // A turbo side hop rolls without extending the turbo.
                r.JumpReward = false;
                Trick(r, side < 0 ? RollLeft : RollRight);
            }
        }

        void Takeoff(SimKart r, SimPose road, bool hop, int tier = 0)
        {
            if (!r.Rail) r.Grind = 0;
            r.Rail = r.OnRamp = false;
            r.Hopping = hop;
            r.JumpFromDirt = !r.OnRoad;
            r.JumpReward = r.Speed >= 7 && Time >= r.NextJumpReward;
            r.Chain = r.QueuedTrick = r.Slide = r.Level = 0;
            r.Charge = 0;
            r.JumpTicks = r.TrickScore = 0;
            r.JumpLevel = tier;
            r.TrickProgress = 0;
            r.Trick = "";
            r.Lift = hop || tier > 0 ? 0 : Math.Max(0.96f, r.Height);
            r.LaunchFloor = road.Y;
            r.Slope = Way(r,road) * road.Grade * r.GroundSpeed;
            r.JumpTime = Time;
            r.Air = hop ? HopDuration : tier > 0 ? JumpDuration[tier] : .84f + .26f*r.Grind;
            r.Kick = Gravity(r) * r.Air / 2 - r.Lift / r.Air;
            r.VerticalSpeed = r.Kick;
        }

        static float Gravity(SimKart r) => r.Hopping ? HopGravity : r.JumpLevel > 0 ? JumpGravity : 38;

        const int Spin = 1, Flip = 2, Kickflip = 3, Heelflip = 4,
            Corkscrew = 5, Rodeo = 6, BigSpin = 7, DoubleSpin = 8, Hardflip = 9, Grab = 10,
            TreFlip = 11, ChristAir = 12, RollLeft = 13, RollRight = 14;
        static readonly string[] StuntNames = { "", "360", "Backflip", "Kickflip", "Heelflip",
            "Corkscrew", "Rodeo", "Big Spin", "720", "Hardflip", "Nose Grab", "360 Flip", "Christ Air",
            "Barrel Roll Left", "Barrel Roll Right" };
        static readonly int[] StuntPoints = { 0, 125, 200, 175, 175, 325, 350, 300, 325, 300, 70, 375, 400, 225, 225 };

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
                if (move != RollLeft && move != RollRight) move = Grab;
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

        void Flight(SimKart r, SimPose road)
        {
            float t = Time - r.JumpTime, gravity = Gravity(r);
            float relief = .42f * (r.LaunchFloor + r.Slope * t - road.Y);
            r.Height = Math.Max(0, r.Lift + (r.Kick - 0.5f * gravity * t) * t + relief);
            float vy = r.VerticalSpeed = r.Kick - gravity * t + 0.42f * (r.Slope - Way(r,road) * road.Grade * r.GroundSpeed);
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
            if (r.Chain > 0 && (!manual || r.JumpReward))
            {
                if (manual) r.NextJumpReward = Time + 1;
                float duration = TrickTime[r.Chain] + .00062f * r.TrickScore;
                Boost(r, 40 + 2 * r.Chain + .005f * r.TrickScore, duration, .0025f * r.TrickScore);
            }
            r.Landed = Time;
            r.Chain = r.SideHop = 0;
            r.JumpLevel = r.TrickScore = 0;
            r.TrickProgress = 0;
            r.Grind = r.Height = r.VerticalSpeed = r.Air = 0;
            r.Hopping = false;
            r.Trick = "";
        }

        void Animate(SimKart r)
        {
            r.ChristPose = 0;
            r.Yaw = r.Heading + r.DriftYaw;
            r.WatchDirection();
            // The springs lean the body. The tyres stay on the road.
            r.Roll = r.RoadRoll - r.Turn * 0.014f;
            if (r.Offroad && r.Shield <= Time)
            {
                float rumble = (.35f + ShoulderDepth(r) * .65f) * Math.Min(1, r.Speed / 24);
                r.Roll += .037f * rumble * Sin(r.Travel * 1.65f);
                r.Pitch += .023f * rumble * Sin(r.Travel * 2.12f);
            }
            if (r.Air <= 0) return;
            if (r.Hopping && (r.Chain == 0 || r.Tricks[0] == Grab))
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
                case RollLeft: r.Roll += turn; break;
                case RollRight: r.Roll -= turn; break;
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
