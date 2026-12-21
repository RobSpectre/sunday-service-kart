using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public int Id, Vehicle, Place, Lap = 1, Item = -1, Level, Chain, Coins, Slide, Cut = -1, Peppers;
        public float X, Y, Z, Yaw, Pitch, Roll, Speed, Turn, Height, Distance, Lane, Air, Charge, Draft;
        public float RoadYaw, Heading, VerticalSpeed, Travel, Landed = -10;
        public const int CoinLimit = 20;
        public float SpeedFactor => Running ? 1 : ClassScale * (1 + CoinBonus(Coins));
        // The first ten coins are worth twice as much as the last ten.
        public static float CoinBonus(int n) => .0018f * (Math.Min(n, 10) + Math.Min(n, CoinLimit));
        public float ClassScale { get; internal set; } = 1;
        public float TopSpeed => BaseSpeed * SpeedFactor;
        internal float BaseSpeed;
        // Absolute race-clock times. Air, unlike these timers, is remaining flight time.
        public float Boost, Hit, Shield, Ready, Finished = -1, Magnet, Turbo, MessageUntil;
        public float ExplodedAt = -100, StolenAt = -100;
        public bool Running, Reversing;
        public SimParked Parked;
        public bool Walking => Running && Parked != null;
        public float HijackedAt = -100, ReturnAt = -1;
        internal int Chassis;
        internal float ProtectedUntil;
        public bool Exploring, MissedGate;
        internal int GateCut;
        internal float GateDistance;
        public float DriftMeters;
        public float RaceDistance => Down ? 0 : MissedGate ? GateDistance : Distance;
        public bool OnRoad => !Exploring && Math.Abs(Lane) <= (Cut < 0 ? SimRace.Pavement : SimRace.CutPavement);
        public float SeizedAt = -100, TossedAt = -100;
        public int PulledBy = -1, GrabSide;
        public float GrabX, GrabY, GrabZ;
        public int Find = -1, Damage;
        internal int StoredFind = -1;
        public float BumpedAt = -100, BumpForce;
        public float PulseAt = -100, TaggedAt = -100, FoundAt = -100;
        public int PulseType, PulseTarget = -1;
        public float PulseX, PulseY, PulseZ;
        public SimPose PulseEnd;
        // Multiple pellets or several impacts can arrive between two renders.
        // Keep the strongest confirmation until each local view has seen it.
        internal int GunHitTick = -100, ArmorBreakTick = -100, FinishHitTick = -100;
        internal bool EjectedDriver;
        internal int FeedbackSince(int tick) => FinishHitTick > tick ? 3 : ArmorBreakTick > tick ? 2 :
            GunHitTick > tick ? 1 : 0;
        public bool PadAiming;
        public float AimPitch;
        internal float Strafe, Ceiling;
        internal int LastPulseTick = -1000;
        public float GroundSpeed { get { return Speed * (Running ? SimRace.FootScale : SimRace.PaceScale); } }
        public int TurboLevel;
        internal float TurboDuration;
        public int JumpLevel, TrickScore, LastTrickScore, LastChain;
        public bool ChargingJump => JumpTicks != 0;
        public float JumpCharge => Math.Min(1f, JumpTicks / (3f * SimRace.JumpTierTicks));
        public string LastCombo = "";
        public float Grind, ChristPose;
        public bool Rail, Hopping, Braking, Armed, Offroad;
        public string Message = "", Trick = "";

        internal int Seat, SideHop, Preload, QueuedTrick, JumpTicks;
        internal int BagLeft, DrawCount, Last = -1;
        internal int[] Bag = new int[SimRace.Deck.Length];
        internal float BoostSpeed, Motion, SteerRate, Shove, DriftYaw, Pace, UseAt;
        internal readonly List<(float Speed, float Until)> Boosts = new List<(float, float)>(4);
        internal float NextJumpReward;
        internal bool JumpReward, JumpFromDirt;
        internal float LaunchFloor, Slope, JumpTime, Kick, Lift, PreloadExpiry = -1, LastTrick;
        internal float RampStart, RampLane, RailEnd, LastHit;
        internal float ResetTimer, RivalStation, BeyondShoulder, RoadRoll;
        internal bool OnRamp, GrabRail, GasDown, CPU;
        internal readonly int[] Tricks = new int[3];
        internal float TrickProgress;
    }

    public sealed partial class SimRace
    {
        public const float Dt = 1f / 60f, MpsPerMph = 0.44704f;
        // Preserve the speedometer and vehicle ratings. One metre of travel
        // on the dial covers less ground, giving more time to read bends.
        public const float PaceScale = .612f;
        internal const float FootScale = .68f;
        public const float Pavement = 9, Shoulder = 13, CutPavement = 4.25f, CutShoulder = 6.5f;
        public const float TheftDuration = 7;
        public const float TossDuration = 1f, GrabDuration = .82f;
        const float RunSpeed = 29;
        public readonly SimKart[] Karts;
        public readonly int[] Order;
        public readonly int Humans;
        public readonly bool Trial;
        public int Tick { get; private set; }
        public float Time { get; private set; }
        public float Deadline { get; private set; }
        public bool Complete { get; private set; }

        // Grid order is stable from countdown to podium. Ranking is a separate
        // list of seat indices, never a permutation of the network input slots.
        public const int DriverCount = 6, CourseCount = 20, Tokyo = 19, DriftGoal = 60;
        public const int NewGlenn = 6, FunkWagon = 22, Granada = 23, Delta88 = 24, VehicleCount = 25;
        public readonly int EngineCC;
        public static int NormalizeClass(int cc) => cc == 50 || cc == 200 ? cc : 100;
        public static float ClassSpeed(int cc) => cc == 50 ? .68f : cc == 200 ? 1.20f : 1;
        public static float ClassLaunch(int cc) => cc == 50 ? .75f : cc == 200 ? 1.14f : 1;
        // Arcade ratings. Faster cars trade launch or corner speed for their
        // advantage on straights. Preserve vehicle IDs in saves and ghosts.
        // The G20 pulls hard off the line and on dirt, the Granada is nimble,
        // and the longer Delta 88 trades turn-in for speed and braking.
        internal static readonly int[] Mph = new int[VehicleCount] {
            181,181,186,180,184,182,185,181,182,183,186,181,182,180,180,182,181,184,180,182,186,183,180,181,185 };
        internal static readonly int[] Accel = new int[VehicleCount] {
            22,22,19,24,23,23,22,22,26,21,21,21,25,21,22,23,23,22,23,22,21,23,24,22,20 };
        internal static readonly int[] Steering = new int[VehicleCount] {
            13,15,12,16,12,14,11,14,13,14,11,16,13,16,15,13,14,12,17,13,16,15,14,16,13 };
        internal static readonly int[] Brakes = new int[VehicleCount] {
            46,44,41,45,41,46,40,48,41,44,40,43,40,42,45,44,43,42,45,46,46,44,47,45,48 };
        static readonly float[] DirtPenalty = new float[VehicleCount] {
            .063f,.102f,.15f,.14f,.15f,.117f,.144f,.088f,.139f,.15f,.147f,.142f,.138f,.096f,.088f,.072f,
            .087f,.096f,.148f,.088f,.15f,.132f,.079f,.101f,.137f };
        readonly uint seed;
        readonly int rocketSeat;
        readonly float rocketDistance;
        bool rocketFailed;

        public SimRace(SimTrack track, int[] humanDriverIds, uint seed, bool trial = false,
            int[] vehicles = null, int rocketSeat = -1, int[] setups = null, int engineCC = 100)
            : this(track, humanDriverIds, unchecked((int)seed), trial, vehicles, rocketSeat, setups, engineCC) { }

        public SimRace(SimTrack track, int[] humanDriverIds, int seed = 42, bool trial = false,
            int[] vehicles = null, int rocketSeat = -1, int[] setups = null, int engineCC = 100)
        {
            if (track == null) throw new ArgumentNullException("track");
            if (humanDriverIds == null || humanDriverIds.Length > 6 || (trial && humanDriverIds.Length != 1))
                throw new ArgumentException("Provide one driver for a trial, or up to six distinct drivers for a race.");
            Track = track;
            Trial = trial;
            EngineCC = NormalizeClass(engineCC);
            this.seed = unchecked((uint)seed);
            Humans = humanDriverIds.Length;
            if (vehicles != null && vehicles.Length < Humans)
                throw new ArgumentException("Provide a vehicle for each driver on the human grid.");
            this.rocketSeat = !trial && rocketSeat >= 0 && rocketSeat < Humans ? rocketSeat : -1;
            // The late failure triggers a temporary loss of the kart. It is tied
            // to distance, not wall time, and never consumes a CPU/item draw.
            rocketDistance = 3 * Length - Math.Min(Length * .45f, 520 + Next(this.seed) % 241);
            Time = -3;
            Deadline = float.PositiveInfinity;
            if (track.Cuts == null) track.Cuts = new SimCut[0];
            if (track.Pads == null) track.Pads = new SimPad[0];
            lines = new Line[1 + track.Cuts.Length];
            lines[0] = new Line(track.Path, 0, Length, true);
            for (int k = 0; k < track.Cuts.Length; k++)
            {
                SimCut c = track.Cuts[k];
                lines[k + 1] = new Line(c.Path, c.Start, c.End - c.Start, false);
            }
            Karts = new SimKart[trial ? 1 : DriverCount];
            Order = new int[Karts.Length];
            int used = 0;
            uint rng = this.seed;
            for (int i = 0; i < Karts.Length; i++)
            {
                int id = i < Humans ? humanDriverIds[i] : 0;
                if (i >= Humans) while ((used & (1 << id)) != 0) id++;
                if (id < 0 || id >= DriverCount || (used & (1 << id)) != 0)
                    throw new ArgumentException("Invalid or duplicate driver ID.");
                used |= 1 << id;
                int vehicle = i < Humans && vehicles != null ? vehicles[i] : id;
                // Rotate two guest chassis through actual grids without consuming
                // the race RNG or changing the driver and seat assignments.
                if (!trial && i >= Humans && i >= 4 && track.CrossSlope)
                    vehicle = 6 + (int)((this.seed % (VehicleCount-6) + (uint)(track.Id*3 + (i-4)*5)) % (VehicleCount-6));
                if (vehicle < 0 || vehicle >= Mph.Length) throw new ArgumentException("Invalid vehicle ID.");
                var setup = new SimSetup(i < Humans && setups != null && i < setups.Length ? setups[i] : 0);
                var r = new SimKart {
                    Id = id, Vehicle = vehicle, Seat = i, Chassis = i, ClassScale = ClassSpeed(EngineCC),
                    Setup = setup, BaseSpeed = setup.TopSpeed(vehicle),
                    Distance = -15 + 6 * (i / 2), Lane = trial ? 0 : i % 2 == 0 ? -2.6f : 2.6f,
                    Item = trial ? 3 : -1, Peppers = trial ? 3 : 0
                };
                rng = Next(rng);
                r.Pace = r.BaseSpeed * (0.78f + 0.065f * (rng / 4294967296f));
                SimPose road = Sample(r.Distance,r.Lane);
                r.X = road.X; r.Z = road.Z;
                r.Motion = r.Heading = r.RoadYaw = r.Yaw = road.Yaw;
                r.Roll = r.RoadRoll = road.Roll;
                r.Pitch = road.Pitch;
                r.Y = road.Y;
                Karts[i] = r;
                Order[i] = i;
            }
            Rank();
            BuildCoins();
            BuildGates();
            crateReady = new int[track.Pads.Length * 3];
            BuildActors();
            LoadSolids();
            BuildFinds();
            AddShelters();
        }

        static uint Next(uint x) { return unchecked(1664525u * x + 1013904223u); }

        void Say(SimKart r, string message, float seconds = 0.84f)
        {
            r.Message = message;
            r.MessageUntil = Time + seconds;
        }

        bool Ahead(SimKart a, SimKart b)
        {
            if (Complete && a.Running != b.Running) return !a.Running;
            if (a.Finished < 0 && b.Finished < 0) return a.RaceDistance > b.RaceDistance;
            return a.Finished >= 0 && (b.Finished < 0 || a.Finished < b.Finished);
        }

        void Rank()
        {
            for (int i = 1; i < Order.Length; i++)
            {
                int j = i, seat = Order[i];
                while (j > 0 && Ahead(Karts[seat], Karts[Order[j - 1]]))
                {
                    Order[j] = Order[j - 1];
                    j--;
                }
                Order[j] = seat;
            }
            for (int i = 0; i < Order.Length; i++) Karts[Order[i]].Place = i + 1;
        }

        int Read(int[] controls, int seat)
        {
            return seat < Humans && controls != null && seat < controls.Length ? controls[seat] : -1;
        }

        // One fixed tick, no frame-rate or wall-clock input. As in rooms.mjs,
        // held keys occupy bits 0..4, one-shot actions 5..13,
        // the on-foot badge or manual two-pedal hold 14, pressure 15..22,
        // and held on-foot right-stick axes occupy the high byte (23..30).
        // Each 60 Hz command is consumed once, including all action edges.
        public void Step(int[] controls)
        {
            if (Complete) return;
            Tick++;
            while (Pulses.Count > 0 && Tick - Pulses[0].Tick >= 54) Pulses.RemoveAt(0);
            Time = (Tick - 180) / 60f;
            if (Tick <= 180)
            {
                foreach (SimKart r in Karts)
                {
                    int bits = Read(controls, r.Seat);
                    bool gas = bits >= 0 && (bits & 1) != 0;
                    if (!gas) r.Armed = false;
                    if (Time >= -1 && Time < 0 && gas && !r.GasDown) r.Armed = true;
                    r.GasDown = gas;
                    if (Time == 0 && r.Armed && !r.Running)
                    {
                        Boost(r, 49, 1.27f);
                        Say(r, "Rocket start!");
                    }
                }
                if (Time < 0) return;
            }

            foreach (SimKart r in Karts)
            {
                int bits = Read(controls, r.Seat);
                r.CPU = bits < 0 || r.Finished >= 0;
                if (r.Boosts.Count > 1 && r.Boost > Time) RefreshBoost(r);
                if (r.MessageUntil <= Time) r.Message = "";
                VehicleEvents(r);
            }
            // Resolve the whole grid before anybody moves. A packet that
            // contains two grabs for one chassis has a stable seat-order tie.
            if (!Trial) { VehicleActions(controls); UpdatePaddock(); UpdateFinds(controls); }
            foreach (SimKart r in Karts)
            {
                float old = r.Distance;
                bool roaming = r.Exploring, pending = r.MissedGate;
                int branch = r.Cut;
                if (Time >= r.TossedAt + TossDuration)
                {
                    // A grab is resolved in seat order. Brake through the pull,
                    // then give control back as the new driver settles in.
                    bool grabbing = Time < r.SeizedAt + GrabDuration;
                    Drive(r, grabbing ? 2 : Read(controls, r.Seat));
                }
                ResolveImpact(r);
                if (r.Down) continue;
                CheckGate(r);
                if (r.Distance > old && r.Finished < 0)
                {
                    // Recovering to a gate can advance the station without
                    // driving through the intervening pickups or ramps.
                    if (!pending && !roaming && !r.Exploring && branch == r.Cut && Time >= r.SeizedAt + GrabDuration)
                        Collect(r, old);
                    if (r.MissedGate || pending) continue;
                    if (Track.Id == Tokyo && !r.Running && r.Slide != 0 && r.OnRoad && r.Air <= 0 &&
                        r.SteerRate * r.Slide > .16f && r.Speed >= 7 && r.Hit <= Time && branch == r.Cut)
                    {
                        // Only count metres actually driven. A gate reset or a lane projection cannot earn distance.
                        float before = r.DriftMeters;
                        r.DriftMeters = Math.Min(DriftGoal, before + Math.Min(r.GroundSpeed * Dt, (r.Distance-old)/Ratio(r.Cut)));
                        if (before < DriftGoal && r.DriftMeters >= DriftGoal) Say(r, "Drift complete!");
                    }
                    if (r.Distance >= 3 * Length)
                    {
                        if (Track.Id == Tokyo && r.DriftMeters < DriftGoal && !r.Running)
                        {
                            // Retry the closing sequence of bends, retaining drift progress and equipment.
                            r.Distance = 3 * Length - 910;
                            r.Cut = -1;
                            Reset(r);
                            Say(r, "Drift to finish!  Hold hop + steer", 3);
                            continue;
                        }
                        if (r.Running)
                        {
                            // Keep physical movement free. Reset/recovery or
                            // returning to the approach permits a driven finish.
                            r.MissedGate = true;
                            r.GateDistance = 3 * Length - 5;
                            r.GateCut = -1;
                            r.Lap = 3;
                            Say(r, "Finish in a kart!  R / View", 2.5f);
                            continue;
                        }
                        float crossing = Time - Dt * Clamp((r.Distance - 3 * Length) / (r.Distance - old), 0, 1);
                        // The deadline can fall between two physics samples.
                        if (crossing > Deadline) continue;
                        r.Finished = crossing;
                        r.Lap = 3;
                        Say(r, "Finish!", 2);
                    }
                    else
                    {
                        int lap = Math.Max(1, 1 + (int)Math.Floor(r.Distance / Length));
                        if (lap > r.Lap) Say(r, lap == 3 ? "Final lap!" : "Lap 2!", 1.2f);
                        r.Lap = lap;
                    }
                }
            }
            UpdateActors();
            UpdateItems();
            for (int i = 0; i < Karts.Length; i++)
            {
                SimKart a = Karts[i];
                for (int j = 0; j < i; j++) Contact(a, Karts[j]);
            }
            foreach (var a in Karts)
            {
                ResolveImpact(a);
                Draft(a);
                Animate(a);
            }
            Rank();
            int participants = 0, remaining = 0;
            for (int i = 0; i < Humans; i++)
            {
                if (Read(controls, i) < 0) continue;
                participants++;
                if (Karts[i].Finished < 0 && (UsesPaddock(Karts[i]) || !Karts[i].Running || Karts[i].Down)) remaining++;
            }
            // The first crossing, including a CPU win, starts one shared clock.
            // Pure CPU benchmarks without any player slots measure the entire field.
            if (Humans > 0 && float.IsInfinity(Deadline) && Karts[Order[0]].Finished >= 0)
                Deadline = Karts[Order[0]].Finished + 20;
            // Dismounting the whole field before anyone finishes is fine.
            // A downed runner has a pending revival and still gets to finish.
            Complete = (participants > 0 ? remaining == 0 && !float.IsInfinity(Deadline)
                : Karts[Order[Order.Length - 1]].Finished >= 0) || Time >= Deadline;
            if (Complete) Rank();
        }

        void Draft(SimKart r)
        {
            if (r.Exploring || r.Running || r.Reversing || r.Speed < 14 || r.Boost > Time || r.Hit > Time || r.Air > 0 || r.Rail || r.Finished >= 0)
            {
                r.Draft = 0;
                return;
            }
            bool wake = false;
            foreach (SimKart lead in Karts)
            {
                if (lead == r || lead.Exploring || lead.Running || lead.Reversing || lead.Cut != r.Cut || lead.Speed < 15 || lead.Air > 0 || lead.Finished >= 0) continue;
                if (Cos(lead.Motion - r.Motion) < .8f || Cos(lead.Motion - lead.RoadYaw) < .5f) continue;
                float gap = (lead.Distance - r.Distance) / Ratio(r.Cut);
                if (gap > 3.1f && gap < 30 && Math.Abs(lead.Lane - r.Lane) < 1.65f + gap * 0.032f)
                {
                    wake = true;
                    break;
                }
            }
            r.Draft = Math.Max(0, r.Draft + (wake ? Dt : -2.4f * Dt));
            if (r.Draft < 1) return;
            Boost(r, 51, 1.15f);
            Say(r, "Slipstream!");
            r.Draft = 0;
        }

        // Score by driver identity. The sorted network grid can change
        // between rounds when a device leaves and CPUs fill the open seats.
        static readonly int[] Prizes = { 10, 7, 5, 3, 2, 0 };
        public void ScoreRound(int[] points, int[] ranks)
        {
            var places = new int[Prizes.Length];
            for (int i = 0; i < Prizes.Length; i++)
            {
                int id = Karts[Order[i]].Id;
                places[id] = i;
                if (!Karts[Order[i]].Running && (!LeMans || Karts[Order[i]].Finished >= 0) && (Track.Id != Tokyo || Karts[Order[i]].DriftMeters >= DriftGoal)) points[id] += Prizes[i];
            }
            Array.Sort(ranks, (a,b) => points[b] != points[a] ? points[b]-points[a] : places[a]-places[b]);
        }

        void Contact(SimKart a, SimKart b)
        {
            if (InSafeZone(a) || InSafeZone(b) || a.Exploring || b.Exploring || a.Running || b.Running || a.Cut != b.Cut || a.Shield > Time || b.Shield > Time || a.Rail || b.Rail ||
                Math.Abs(a.Y - b.Y) > 1.05f || a.Finished >= 0 || b.Finished >= 0) return;
            float gap = Gap(a.Distance - b.Distance) / Ratio(a.Cut);
            float side = a.Lane - b.Lane;
            float overlap = 1 - gap * gap / 10.63f - side * side / 4.49f;
            if (overlap <= 0) return;
            // Ignore ordinary door rubbing. Count high closing speeds, even
            // in a head-on collision where both speedometers agree.
            float av = (a.Reversing ? -a.Speed : a.Speed) * Cos(a.Motion - a.RoadYaw);
            float bv = (b.Reversing ? -b.Speed : b.Speed) * Cos(b.Motion - a.RoadYaw);
            float closing = (bv - av) * Math.Sign(gap) * PaceScale;
            if (closing > 16 && Math.Abs(gap) > 1.2f)
            {
                Impact(a, closing * .62f);
                Impact(b, closing * .62f);
            }
            int sign = side == 0 ? a.Id < b.Id ? -1 : 1 : Math.Sign(side);
            float impulse = sign * Math.Min(2.8f, 1.9f * overlap + Math.Max(0, sign * (b.Shove - a.Shove)) * 0.38f);
            a.Shove += impulse / a.Driver.Inertia;
            b.Shove -= impulse / b.Driver.Inertia;
            if (Math.Abs(gap) < 1.2f) return;
            if (a.Reversing || b.Reversing) return;
            float exchange = Math.Sign(gap) * Math.Min(1.6f, Math.Max(0, (b.Speed - a.Speed) * Math.Sign(gap)) * 0.15f);
            a.Speed += exchange;
            b.Speed -= exchange;
        }
    }
}
