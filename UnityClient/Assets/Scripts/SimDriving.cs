using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        public const int GasBit = 1;
        static readonly float[] Sparks = { 0, .10f, .38f, .71f, 1.08f };
        internal static float SparkThreshold(int level) => Sparks[level];
        static readonly float[] TurboTime = { 0, 0.72f, 1.08f, 1.54f, 2.12f };
        static readonly float[] TurboGain = { 0, 9, 13, 16.5f, 20 };

        public float Deadline { get; private set; } = float.PositiveInfinity;
        public float ResultsAt { get; private set; } = float.PositiveInfinity;
        public bool WaitingForDrivers { get; private set; }

        // How far to either side of the arch the finish line still counts.
        // No other stretch of road comes this close on any course.
        const float FinishReach = 60;
        // Leave the road this close to the line and going over it is a lap at
        // once. On some courses an earlier stretch runs by just beyond the
        // grass, and a driver from there may only be turning round.
        const float LastStretch = 450;
        // Leave the road this soon after the line, come back this close before
        // it, and you have only been around the arch. Coming back this far
        // behind the place you left is no way round either.
        const float Doorstep = 150;

        // The nearest segment can round to the start before the kart has
        // passed the arch. Sweep the actual motion across the whole line, over
        // the grass beside the arch as well.
        bool CrossFlag(SimKart k,float old,float x,float z,bool rejoining)
        {
            float finish = Length;
            bool grass = k.Exploring;
            // Negative stations belong to the grid. A driver may also come
            // straight in from the grass. Out there the station waits where
            // the road was left, so circling the arch never adds up to a lap.
            if (old < (grass ? finish/4 : rejoining ? Doorstep : finish-5)) return false;
            var flag = Sample(0);
            float before = (x-flag.X)*flag.DX + (z-flag.Z)*flag.DZ;
            float after = (k.X-flag.X)*flag.DX + (k.Z-flag.Z)*flag.DZ;
            float t = 1, lane = 0;
            bool near = !grass && k.Cut < 0 && Math.Abs(Gap(k.Distance)) <= 5;
            bool crossed = before < 0 && after >= 0 && after-before <= 4 && (grass || near);
            if (crossed)
            {
                t = -before/(after-before);
                lane = (x+t*(k.X-x)-flag.X)*flag.DZ - (z+t*(k.Z-z)-flag.Z)*flag.DX;
                crossed = Math.Abs(lane) <= FinishReach;
            }
            bool close = old >= finish-LastStretch;
            if (grass)
            {
                if (crossed && !close) { k.PastLine = true; crossed = false; }
                else if (before >= 0 && after < 0) k.PastLine = false;
            }
            // Even farther out, the lap counts on the way back to the road, if
            // the line is on the shorter way round to there. So does a line
            // crossed on the grass from far back.
            else if (!crossed && rejoining && (close ? k.Distance < old-finish/2
                : k.PastLine && k.Distance < Math.Min(old-finish/4,finish/4)))
            {
                crossed = true;
                after = k.Distance;
            }
            if (crossed)
            {
                float crossing = Math.Max(0,Time-Dt*(1-t));
                if (crossing > Deadline) return true;
                float elapsed=crossing-k.LapStartedAt;
                if(elapsed>0 && (k.BestLapTime<=0 || elapsed<k.BestLapTime)) k.BestLapTime=elapsed;
                if (k.Lap < Laps)
                {
                    // On the grass the place on the road stays where it was
                    // left, now so far before the line. Going back there gains
                    // nothing, and the road ahead starts the new lap.
                    NextLap(k,crossing,grass ? old-finish : after);
                    return true;
                }
                // Off the main road there is no lane to roll out in.
                if (k.Cut >= 0) { k.Exploring = true; k.Cut = -1; }
                k.LastLapTime = crossing-k.LapStartedAt;
                k.Finished = crossing;
                k.Distance = finish+after;
                k.Boost = k.Turbo = k.Draft = k.Charge = k.Shove = 0;
                k.JumpTicks = k.Level = k.Slide = 0;
                k.Braking = false;
                k.Park();
                Say(k,"Finish!",2);
                return true;
            }
            if (near && after < 0 && (k.Distance >= finish || k.Distance == 0)) k.Distance = finish-.001f;
            return false;
        }

        void NextLap(SimKart k,float crossing,float after)
        {
            k.LastLapTime = crossing-k.LapStartedAt;
            k.Lap++;
            k.LapStartedAt = crossing;
            // Carry the sub-tick overshoot through the line. No
            // placement, braking, throttle or animation reset.
            k.Distance = after;
            // The kart of a runner is still behind the stripe, however
            // far. Remounting it must not award another lap.
            if (k.Running && k.ParkedDistance > 0)
                k.ParkedDistance -= Length;
            k.ResetTimer = 0;
            k.GateStreak = 0;
            k.NextGate = -1;
            k.PalIndex = 0;
            k.FiveAt = -100;
            k.BoostedStations = 0;
            if (Stations.Length != 0) UpdateStation(k,after);
            Say(k,k.Lap == Laps ? "Final lap!" : "Lap " + k.Lap + "!",1.5f);
        }

        // A finish is final. Keep the wheels turning and the rider waving,
        // without re-entering the item, ramp, steering or contact loops.
        void RollOut(SimKart k)
        {
            if (k.Exploring) { Coast(k); return; }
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
            if (k.Running) FinishOnFoot(k,p);
            else if (k.Air > 0) Flight(k,p);
            k.Y = p.Y+k.Height;
        }

        // Finished on the grass. Roll to a stop there instead of sliding
        // sideways through the scenery to the road.
        void Coast(SimKart k)
        {
            // A leap on foot carries on to where it comes down.
            if (k.Running && Length2(k.WalkVX,k.WalkVZ) > .5f) k.Motion = Bearing(k.WalkVX,k.WalkVZ);
            k.Speed = Ease(k.Speed,0,!k.Running ? 1.3f : k.Air > 0 ? .5f : 7);
            if (k.Speed < .3f) k.Speed = 0;
            float x = k.X, z = k.Z, travel = k.GroundSpeed*Dt;
            float dx = Sin(k.Motion)*travel, dz = Cos(k.Motion)*travel;
            bool stuck = false;
            if (k.Running)
            {
                float level = Level(k);
                k.X += dx; k.Z += dz;
                stuck = !ClearStep(FootGround(x,z,k.RoadYaw,level),FootGround(k.X,k.Z,k.RoadYaw,level));
            }
            else
            {
                if (travel > 0) MoveBody(k,dx,dz);
                stuck = !OnMap(k.X,k.Z) || (k.Air <= 0 && !DryLand(k.X,k.Z));
            }
            if (stuck) { k.X = x; k.Z = z; k.Speed = 0; }
            // Down in the water, with no recall button left to press.
            if (!k.Running && k.Air <= 0 && !DryLand(k.X,k.Z)) { Reset(k); return; }
            k.Travel += k.Gait*k.GroundSpeed*Dt;
            k.DriftYaw = Ease(k.DriftYaw,0,8);
            k.Turn = Ease(k.Turn,0,8);
            var p = TerrainPose(k.X,k.Z,k.Heading,Level(k));
            if (!k.Running) SurfaceContact(k,ref p);
            k.RoadYaw = p.Yaw; k.RoadRoll = p.Roll; k.Pitch = p.Pitch;
            if (k.Running) FinishOnFoot(k,p);
            else if (k.Air > 0) Flight(k,p);
            k.Y = p.Y+k.Height;
        }

        void UpdateFinish(int[] controls)
        {
            int humans = 0, pending = 0;
            float first = float.PositiveInfinity, last = 0;
            bool racingFinalLap = false;
            for (int i = 0; i < Humans; i++)
            {
                if (Read(controls,i) < 0 || (PlayersOnly && controls!=null && i<controls.Length && controls[i]<0)) continue;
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
                // At 50cc the longest courses can spread moving finishers by over 90 seconds.
                if (racingFinalLap)
                    grace = EngineCC==50 ? Clamp(first*.25f,50,100) : Clamp(first*.22f,40,80);
                Deadline = first+grace;
            }
            WaitingForDrivers = pending > 0 && !float.IsInfinity(Deadline);
            ResultsAt = humans > 0 && pending == 0 ? last+2.5f : Deadline;
            Complete = Time >= ResultsAt || (humans == 0 && Karts[Order[Order.Length-1]].Finished >= 0);
        }

        void Boost(SimKart r, float target, float seconds, float impulse = 0)
        {
            float cap = r.TopSpeed + (target - 39) * r.ClassScale * Kick(r);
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
            r.Grind = 0;
            r.Hopping = r.Rail = r.OnRamp = r.Offroad = r.Braking = false;
            r.Ceiling = 0;
            r.Level = r.Slide = r.SideHop = 0;
            r.JumpTicks = r.JumpLevel = r.LastTrickScore = r.LastChain = 0;
            LoseCombo(r);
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
            else Steer(r,road,pressure == 0 ? KeySteer(r,direction) : direction,out slow,out steer);
            int way = Way(r,road);

            // Ramps give everyone a trick. Players can also hop or hold
            // the same button for a bigger jump, with no required combo.
            HandleJump(r, road, edges, (input & 16) != 0, direction, (input & 2) != 0);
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
                // Leave rivals' racing lines alone until a boost or a
                // landing actually carries them beyond the pavement.
                float help = r.CPU ? Smooth(Math.Abs(r.Lane)-(r.Cut < 0 ? Pavement : CutPavement)) : r.Help;
                if (help > 0 && !r.Exploring)
                {
                    float width = Verge(r,way);
                    float edge = help*Smooth((Math.Abs(r.Lane)/width-.71f)/.28f);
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
                            float far = help*Smooth((Math.Abs(r.Lane)-width-.4f)/(r.Cut < 0 ? 2.6f : .85f));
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
                    LeaveRail(r, road);
            }
            else if (r.OnRamp)
            {
                r.Height = Clamp((r.Distance - r.RampStart) * 0.16f, 0, 1.02f);
                if (r.Distance - r.RampStart >= 6)
                {
                    r.OnRamp = false;
                    if (r.GrabRail) CatchRail(r, (input & 2) != 0);
                    else
                    {
                        Takeoff(r, road, false);
                        if (r.QueuedTrick == 2) FirePress(r);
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

        // A key is all or nothing, so a tap would be a jerk of the wheel.
        // Wind it on over a moment instead, longer at speed. A tap is then a
        // nudge and a held key still reaches full lock. A stick, which says
        // how far it is over, skips this, and so does the steering help.
        float KeySteer(SimKart r, float direction)
        {
            float wind = Tune[Knob.KeyWind]*(.45f+.55f*Smooth((r.Speed-15)/60));
            if (r.SteeringAssist || wind <= Dt || direction == 0) return r.KeyWheel = direction;
            // The other key starts again from the middle.
            float from = r.KeyWheel*direction > 0 ? Math.Abs(r.KeyWheel) : .25f;
            return r.KeyWheel = direction*Math.Min(1,from+Dt/wind);
        }

        void DriveWheels(SimKart r, SimPose road, float steer, bool gas, bool brake, bool slow)
        {
            // The wheel takes a moment to wind on, longer at speed, and comes
            // back sooner than it went. The help corrects at full rate.
            bool steering = !r.CPU && r.Air <= 0;
            bool unwind = steering && (steer == 0 || r.Turn * steer < -.02f);
            float pace = Smooth((r.Speed - 22) / 53);
            var tune = Tune;
            // How quickly the hands and then the nose follow the wheel.
            float hands = unwind ? tune[Knob.Centre] : tune[Knob.Response];
            r.Turn = Ease(r.Turn, steer, !steering ? 28 : (unwind ? 26 : 19 - 6*pace) * hands * r.Setup.Response);
            bool protectedKart = r.Shield > Time;
            bool boosting = r.Boost > Time;
            float cap = r.TopSpeed + 1.4f * r.Level;
            if (r.CPU)
            {
                cap = Math.Min(cap, RivalPace(r) + 1.3f * Sin(Time * 0.66f + r.Seat));
                if (GentleBots) cap *= .90f;
            }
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
                float loss = Math.Min(.8f, DirtPenalty[r.Vehicle] * r.Setup.DirtLoss * tune[Knob.Dirt]);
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
            if (r.Air <= 0 && !rough)
            {
                // Rolling resistance on uneven pavement favours all-terrain
                // chassis. Scrub comes from actual steering lock, never from
                // the shape of the road or an anticipated corner.
                float rolling = boosting ? 0 : (1-surface) * (DirtPenalty[r.Vehicle]-.02f) * 4.5f
                    * (r.Setup.Tires == 2 ? .73f : r.Setup.Tires == 1 ? 1.19f : 1);
                float scrub = Load(r) * Scrub(r.Vehicle,EngineCC) * tune[Knob.CornerLoss];
                // A slide the driver started keeps the most speed.
                if (r.Slide!=0) scrub *= r.OwnSlide ? .28f * tune[Knob.SlideLoss] : .6f;
                // A small child leans on the wheel all the way round. In the
                // gentlest class the help forgives most of that.
                else scrub *= !r.CPU && r.SteeringAssist && EngineCC == 50 ? .23f : .43f;
                // Balance quicker launches with better corner exit speed for
                // high-grip drivers, including at the slower assisted pace.
                float gripWeight = EngineCC == 50 ? 1.3f : EngineCC == 200 ? 1.5f : .95f;
                float loss = (rolling + scrub) * (1 - (r.Driver.Grip-1)*gripWeight);
                float ceiling = boosting ? Math.Max(r.BoostSpeed, r.TopSpeed) : r.TopSpeed;
                cap = Math.Min(cap, ceiling * (1-loss) + 1.4f*r.Level);
            }
            if (r.Rail) cap = Math.Max(cap, r.TopSpeed + 3 + 10*r.Grind);
            float pull = Accel[r.Vehicle] * Punch(r.RoadFraction) * r.Driver.Launch * (1 + .0015f * r.Coins) + (r.Slide == 0 ? 0 : 2.5f + 1.5f * r.Level);
            pull *= ClassLaunch(EngineCC) * tune[Knob.Launch] * (r.Setup.Gears == 0 ? 1 : r.Setup.Pull(r.Gear));
            if (boosting) pull = Math.Max(pull, 30 + 1.35f * (r.BoostSpeed - r.TopSpeed));
            // Help eases off for a bend, well short of standing on the pedal.
            float acceleration = brake || slow ? -Braking(r) * (brake || r.CPU ? 1 : .8f)
                : gas || boosting ? pull : (-4 - r.Speed * .091f) * tune[Knob.Coast];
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
                float bite = r.OwnSlide ? 6.4f*tune[Knob.SlideGrip] : (19-5*pace)*tune[Knob.Grip]*
                    (1-Math.Min(.9f,.36f*tune[Knob.Loosen])*Smooth((slip-.09f)/.30f))*(1-.22f*severity);
                if (r.SudsUntil > Time) bite *= .45f;
                r.Tread = r.Tread <= 0 ? bite : Ease(r.Tread,bite,r.OwnSlide ? 10 : 7);
                grip = r.Tread;
            }
            float loaded = brake || slow ? r.CPU ? 1 : tune[Knob.BrakeTurn] : 0;
            float rate = TurnRate(r) *
                Math.Min(1, r.Speed / 7) * (1 + .24f*loaded);
            rate *= r.Driver.Turn;
            grip *= r.Driver.Grip;
            // Rivals at 200cc use the same extra steering lock on pavement.
            if (r.CPU && EngineCC == 200 && !inFlight) rate *= 1 + .18f * pace;
            if (steering)
            {
                // Extra lock out of slow corners. At speed keep the full
                // turn available but soften small corrections and taps.
                float corner = r.Setup.Corner(pace, severity);
                rate *= (1.34f - .16f * pace) * corner * tune[Knob.Turn] * Alike(r,tune[Knob.Alike]) * (1 + (tune[Knob.FastTurn]-1) * pace);
                if (EngineCC == 200) rate *= 1 + .18f * pace;
                grip *= corner;
            }
            // A deliberate brake-and-turn loads the front tires, even on
            // landing. Extra lock scales with the input, never with the road.
            if (!r.CPU) rate *= 1 + .17f * pace * loaded;
            float wheel = r.Turn;
            if (r.OwnSlide)
            {
                // Opposite lock progressively cancels the turn from the slide.
                // At full lock the wheel can turn us back across the bend.
                // Keep the original drift side and its charge until release.
                float counter = Math.Max(0, -r.Turn*r.Slide);
                wheel = .64f*tune[Knob.SlideTurn]*r.Slide*(1-counter) + .52f*tune[Knob.SlideSteer]*r.Turn;
            }
            if (r.Air <= 0)
                wheel *= 1.12f * (steering ? 1 - tune[Knob.Gentle] * (1 - Math.Abs(wheel)) : 1);
            grip *= surface;
            if (r.Air > 0 && !r.Hopping)
            {
                wheel *= !inFlight ? .42f : r.CPU ? .98f : (EngineCC == 200 ? 1.30f : 1.06f) * tune[Knob.AirTurn];
            }
            // Throttle against a solid face can leave the speedometer at
            // zero every tick. Keep steering authority briefly under power.
            if (r.Air<=0 && r.Speed<7 && steer!=0 && gas && !brake && Tick-r.ContactTick<=8)
                rate=Math.Max(rate,2.45f);
            r.SteerRate = Ease(r.SteerRate, rate * wheel + Lead(r,road,steer), !steering ? 24 : (unwind ? 27 : 21 - 5*pace) * hands);
            r.Heading = Angle(r.Heading + r.SteerRate * Dt);
            r.Motion = Angle(r.Motion + Angle(r.Course - r.Motion) * (1 - (float)Math.Exp(-grip * Dt)));
        }

        internal float Braking(SimKart r) =>
            Brakes[r.Vehicle] * r.Driver.Brake * (EngineCC == 200 ? 1.16f : 1) * Tune[Knob.Brakes];

        // What the road does for a player who has the steering help off. The
        // kart takes part of each bend by itself, so the wheel only has to do
        // the rest, and with the wheel let go the nose comes back in line. It
        // reads the way the kart is going, so it never turns anyone round.
        float Lead(SimKart r, SimPose road, float steer)
        {
            if (r.CPU || r.SteeringAssist || r.Exploring || r.Air > 0 || r.Slide != 0) return 0;
            float follow = Tune[Knob.Follow], straighten = Tune[Knob.Straighten];
            if (follow <= 0 && straighten <= 0) return 0;
            int way = Way(r,road);
            float slant = Angle(r.Heading-road.Yaw-(way < 0 ? Pi : 0));
            float along = Smooth((Cos(slant)-.6f)/.3f) * Clamp((r.Speed-12)/14,0,1);
            if (along <= 0) return 0;
            float ahead = 3 + r.GroundSpeed*.12f;
            float bend = Angle(CourseYaw(r.Distance+way*ahead*Ratio(r.Cut),r.Cut)-road.Yaw)/ahead*r.GroundSpeed;
            // Steering against the bend is a choice. Leave that alone.
            if (steer*bend < 0) follow *= 1-Math.Abs(steer);
            return along*(follow*Clamp(bend,-1.6f,1.6f)-3.2f*straighten*(1-Math.Min(1,Math.Abs(steer)*1.5f))*slant);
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
                    float look = Tune[Knob.CameraBend], limit = 13 * Pi / 180 * Math.Max(1,look);
                    target += Clamp(.36f * look * Angle(ahead - k.RoadYaw), -limit, limit)
                        * forward * Clamp(k.Speed / 60, 0, 1);
                }
            }
            if (dt == 0) return target;
            // Trail a turn slightly. A change of gear is a steady half circle.
            float gap = Angle(target - current);
            float step = gap * (1 - (float)Math.Exp(-9 * Tune[Knob.CameraSwing] * dt)), most = 6.4f * dt;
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
            // A kerb or a small bump should not reset a held slide. Keep
            // its direction without charging sparks away from the pavement.
            if (grounded) r.LastSlideContact = Tick;
            bool recover = Tick - r.LastSlideContact <= 12 && !r.Rail && !r.OnRamp && r.Air < .20f;
            if (r.OwnSlide && held && (grounded || recover) && r.Speed >= 8) side = r.Slide;
            else if (r.SlideReady && grounded && r.Speed >= 11 && Math.Abs(steer) > .16f)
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
                    r.TurboLevel = r.Level;
                    r.TurboDuration = TurboTime[r.Level]*Tune[Knob.TurboTime];
                    Boost(r,39 + TurboGain[r.Level]*Tune[Knob.Turbo],r.TurboDuration,(r.OwnSlide ? 1.8f : .75f)*r.Level*Tune[Knob.Turbo]);
                    r.Turbo = Time + r.TurboDuration;
                    Say(r,r.Level == 4 ? "Gold turbo!" : "Mini turbo!");
                }
                r.Slide = side;
                r.Level = 0;
                r.Charge = 0;
                r.OwnSlide = own;
            }
            if (side != 0 && grounded)
            {
                r.Charge += own ? Dt*(.78f + .3f*steer*side)*Tune[Knob.SlideCharge] : Dt;
                while (r.Level < 4 && r.Charge >= SparkThreshold(r.Level + 1)) r.Level++;
            }
            r.DriftYaw = Ease(r.DriftYaw, side * (own ? .38f + .12f*r.Turn*side : r.CPU ? .24f : .12f), own ? 9 : 7);
        }
    }
}
