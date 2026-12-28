using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public int Id, Vehicle, Place, Lap = 1, Level, Chain, Coins, Slide, Cut = -1;
        // Seats and driver scores never move. KartId follows the chassis,
        // including when two drivers chose the very same vehicle model.
        public int KartId, DriverHP = 100, KartHP = 100, Gun;
        public bool Running;
        public float ParkedDistance, ParkedLane;
        public int ParkedCut = -1;
        internal int ReturnTick, BoardLock, BurstLeft;
        public float X, Y, Z, Yaw, Pitch, Roll, Speed, Turn, Height, Distance, Lane, Air, Charge, Draft;
        public float RoadYaw, Heading, VerticalSpeed, Travel, Landed = -10;
        public const int CoinLimit = 20;
        public float SpeedFactor => ClassScale * (1 + CoinBonus(Coins));
        // The first ten coins do most of the work.
        public float CoinBonus(int n) => Tune[Knob.CoinFirst] * Math.Min(n, 10) +
            Tune[Knob.CoinRest] * Math.Max(0, Math.Min(n, CoinLimit) - 10);
        public float ClassScale { get; internal set; } = 1;
        public float TopSpeed => BaseSpeed * SpeedFactor * Tune[Knob.TopSpeed] * PaintDrag;
        internal float BaseSpeed;
        // Absolute race-clock times. Air, unlike these timers, is remaining flight time.
        public float Boost, Hit, Shield, Finished = -1, Magnet, Turbo, MessageUntil;
        public bool Exploring;
        // Went over the line on the grass from far back in the lap. It counts
        // once the road past the line is reached.
        internal bool PastLine;
        // Distance stays in course coordinates for terrain, branches, pickups
        // and cameras. Only an actual stripe crossing changes the lap offset.
        internal float CircuitLength;
        public float RaceDistance => (Lap-1)*CircuitLength + Math.Min(Distance,CircuitLength);
        public float LapStartedAt { get; internal set; }
        public float LastLapTime { get; internal set; }
        public float BestLapTime { get; internal set; }
        public bool OnRoad => !Exploring && Math.Abs(Lane) <= (Cut < 0 ? SimRace.Pavement : SimRace.CutPavement);
        public float BumpedAt = -100, BumpForce;
        public float TaggedAt = -100;
        internal float Ceiling;
        internal int LastPulseTick = -1000;
        public float GroundSpeed { get { return Speed * SimRace.PaceScale; } }
        public bool SteeringAssist { get; set; } = true;
        public int TurboLevel;
        internal float TurboDuration;
        public int JumpLevel, TrickScore, LastTrickScore, LastChain;
        public bool ChargingJump => JumpTicks != 0;
        public float JumpCharge => Math.Min(1f, JumpTicks / (3f * SimRace.JumpTierTicks));
        public float Grind;
        public bool Rail, Hopping, Braking, Offroad;
        public string Message = "", Trick = "";

        internal int Seat, Strategy, SideHop, QueuedTrick, JumpTicks;
        internal int DrawCount;
        internal float BoostSpeed, Motion, SteerRate, Shove, DriftYaw, Pace, Tread, KeyWheel;
        // Held after a hop to start a slide, and a slide the driver began.
        internal bool SlideReady, OwnSlide;
        internal int LastSlideContact;
        internal readonly List<(float Speed, float Until)> Boosts = new List<(float, float)>(4);
        internal float NextJumpReward;
        internal bool JumpReward, JumpFromDirt;
        internal float LaunchFloor, Slope, JumpTime, Kick, Lift, LastTrick;
        internal float RampStart, RampLane, RailEnd;
        internal float GuideLane, ResetTimer, LastStation, BeyondShoulder, RoadRoll;
        internal bool OnRamp, GrabRail, CPU;
        internal bool GasDown, RocketReady;
        internal int Recoveries;
        internal float TrickProgress;
    }

    public sealed partial class SimRace
    {
        public const float Dt = 1f / 60f, MpsPerMph = 0.44704f;
        // Preserve the speedometer and vehicle ratings. One metre of travel
        // on the dial covers less ground, giving more time to read bends.
        public const float PaceScale = .612f;
        public const float Pavement = 9, Shoulder = 13, CutPavement = 4.25f, CutShoulder = 6.5f;
        public readonly SimKart[] Karts;
        public readonly int[] Order;
        public readonly int Humans;
        public readonly bool PlayersOnly;
        public bool IsBot(SimKart k)=>k.Seat>=Humans || (!PlayersOnly && k.CPU && k.Finished<0);
        public readonly bool Trial;
        public int Tick { get; private set; }
        public float Time { get; private set; }
        public bool Complete { get; private set; }

        // Grid order is stable from countdown to podium. Ranking is a separate
        // list of seat indices. Driver IDs also index the full roster.
        public const int DriverCount = 12, GridSize = 12, Laps = 3;
        public float RaceLength => Laps*Length;
        const int FirstCostume = 6;
        public const int CourseCount = 27, Tokyo = 19, CloudCarnival = 20, PumpkinParade = 21;
        public const int NewGlenn = 6, FunkWagon = 22, Granada = 23, Delta88 = 24, VehicleCount = 25;
        public readonly int EngineCC;
        public static int NormalizeClass(int cc) => cc == 50 || cc == 200 ? cc : 100;
        public static float ClassSpeed(int cc) => cc == 50 ? .578f : cc == 200 ? 1.02f : .85f;
        public static float ClassLaunch(int cc) => cc == 50 ? .75f : cc == 200 ? 1.14f : 1;
        readonly uint seed;

        public SimRace(SimTrack track, int[] humanDriverIds, uint seed, bool trial = false,
            int[] vehicles = null, int[] setups = null, int engineCC = 100, int[] partyLayout = null,
            MatchMode mode = MatchMode.Race, int arena = 0, bool playersOnly = false)
            : this(track, humanDriverIds, unchecked((int)seed), trial, vehicles, setups, engineCC, partyLayout, mode, arena, playersOnly) { }

        public SimRace(SimTrack track, int[] humanDriverIds, int seed = 42, bool trial = false,
            int[] vehicles = null, int[] setups = null, int engineCC = 100, int[] partyLayout = null,
            MatchMode mode = MatchMode.Race, int arena = 0, bool playersOnly = false)
        {
            if (track == null) throw new ArgumentNullException("track");
            if (humanDriverIds == null || humanDriverIds.Length > GridSize || (trial && humanDriverIds.Length != 1))
                throw new ArgumentException("Provide one driver for a trial, or up to twelve distinct drivers for a race.");
            if (trial && mode != MatchMode.Race) throw new ArgumentException("Select a race for a time trial.");
            Mode = mode;
            if (Crown || Battle || CrewBattle) Arena = new SimArena(arena);
            if (Battle) repairUntil = new int[BattleModels.Length];
            Track = track;
            Trial = trial;
            EngineCC = NormalizeClass(engineCC);
            this.seed = unchecked((uint)seed);
            Humans = humanDriverIds.Length;
            if (vehicles != null && vehicles.Length < Humans)
                throw new ArgumentException("Provide a vehicle for each driver on the human grid.");
            Time = -3;
            if (track.Cuts == null) track.Cuts = new SimCut[0];
            if (track.Pads == null) track.Pads = new SimPad[0];
            lines = new Line[1 + track.Cuts.Length];
            lines[0] = new Line(track.Path, 0, Length, true);
            for (int k = 0; k < track.Cuts.Length; k++)
            {
                SimCut c = track.Cuts[k];
                lines[k + 1] = new Line(c.Path, c.Start, c.End - c.Start, false);
            }
            PlayersOnly=Arena!=null || playersOnly;
            if (PlayersOnly && Humans==0) throw new ArgumentException("Add at least one human driver.");
            Karts = new SimKart[PlayersOnly ? Humans : trial ? 1 : GridSize];
            // Empty vehicle pads are separate from players, scores and targeting.
            Fleet=Battle && Humans<PadCount ? new SimKart[PadCount] : Karts;
            Order = new int[Karts.Length];
            // Keep the costume friends together near the back row. Rotate the
            // visiting racers and their preferred lines with the race seed,
            // shared by everyone in a Take turns round.
            int used = 0;
            int guest = (int)(this.seed % FirstCostume);
            uint rng = this.seed;
            for (int i = 0; i < Karts.Length; i++)
            {
                // Fill the grid with the other costumed drivers first.
                int id = i < Humans ? humanDriverIds[i] : FirstCostume;
                if (i >= Humans)
                {
                    while (id<DriverCount && (used & (1 << id))!=0) id++;
                    if (id==DriverCount)
                    {
                        while ((used & (1 << guest))!=0) guest=(guest+1)%FirstCostume;
                        id=guest;
                    }
                }
                if (id < 0 || id >= DriverCount || (used & (1 << id)) != 0)
                    throw new ArgumentException("Invalid or duplicate driver ID.");
                used |= 1 << id;
                int vehicle = i >= Humans ? SimDriver.HomeKart(id) : vehicles != null ? vehicles[i] : id;
                // Rotate two guest chassis through actual grids without consuming
                // the race RNG or changing the driver and seat assignments.
                if (!trial && i >= Humans && i >= 4 && track.CrossSlope)
                    vehicle = 6 + (int)((this.seed % (VehicleCount-6) + (uint)(track.Id*3 + (i-4)*5)) % (VehicleCount-6));
                if (Battle && i<BattleModels.Length) vehicle=BattleModels[i<4 ? (i+arena)%4 : i];
                if (vehicle < 0 || vehicle >= Mph.Length) throw new ArgumentException("Invalid vehicle ID.");
                var setup = new SimSetup(i < Humans && setups != null && i < setups.Length ? setups[i] : 0);
                SimGrid.Slot(Teams ? i/2 : i, Teams ? (Karts.Length+1)/2 : Karts.Length,out float start,out float lane);
                if (trial) { start = -15; lane = 0; }
                var r = new SimKart {
                    Id = id, Vehicle = vehicle, Seat = i, KartId = i, ClassScale = ClassSpeed(EngineCC),
                    Setup = setup, BaseSpeed = setup.TopSpeed(vehicle),
                    Item = trial ? 3 : -1, Peppers = trial ? 3 : 0,
                    CircuitLength = Length, Distance = start, Lane = lane, GuideLane = lane
                };
                rng = Next(rng);
                r.Strategy=(i+(int)((this.seed>>4)%GridSize))%GridSize;
                float tempo = rng / 4294967296f;
                r.Pace = r.BaseSpeed * SimGrid.Pace(i,Humans,Karts.Length,tempo);
                SimPose road = Sample(r.Distance,r.Lane);
                r.X = road.X; r.Z = road.Z;
                r.Motion = r.Heading = r.RoadYaw = r.Yaw = road.Yaw;
                r.Roll = r.RoadRoll = road.Roll;
                r.Pitch = road.Pitch;
                r.Y = road.Y;
                Fleet[i]=Karts[i] = r;
                Order[i] = i;
            }
            if (Mode==MatchMode.Teams) SeatGunners(null);
            if (Arena != null)
            {
                Coins = Array.Empty<SimCoin>();
                crateReady = Array.Empty<int>();
                Peanuts = Array.Empty<SimPeanut>();
                StartArena();
                Rank();
                return;
            }
            Rank();
            BuildCoins();
            crateReady = new int[track.Pads.Length * 3];
            LoadSolids();
            if (partyLayout == null) BuildGates();
            else { BuildStations(partyLayout); BuildPals(); }
            if (!Teams) { BuildGunPickups(); BuildAircraft(); }
            Peanuts = HasPeanuts ? new[] {
                new SimPeanut(PeanutDistance - 19,-2.55f),
                new SimPeanut(PeanutDistance - 15,0),
                new SimPeanut(PeanutDistance - 11,2.55f)
            } : Array.Empty<SimPeanut>();
            BuildCritters();
        }

        static uint Next(uint x) { return unchecked(1664525u * x + 1013904223u); }

        void Say(SimKart r, string message, float seconds = 0.84f)
        {
            r.Message = message;
            r.MessageUntil = Time + seconds;
        }

        bool Ahead(SimKart a, SimKart b)
        {
            if (Arena != null)
            {
                if (a.Score != b.Score) return a.Score > b.Score;
                int hitsA=a.PaintTags, hitsB=b.PaintTags;
                if (CrewBattle)
                {
                    if((a.Seat^1)<Humans)hitsA+=Karts[a.Seat^1].PaintTags;
                    if((b.Seat^1)<Humans)hitsB+=Karts[b.Seat^1].PaintTags;
                }
                if (hitsA!=hitsB) return hitsA>hitsB;
                return a.Seat < b.Seat;
            }
            if (a.Finished == b.Finished)
                return a.Finished < 0 && a.RaceDistance != b.RaceDistance
                    ? a.RaceDistance > b.RaceDistance : a.Seat < b.Seat;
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
            for (int i = 0; i < Order.Length; i++) Karts[Order[i]].Place = Teams ? i/2+1 : i+1;
            if(CrewBattle)
            {
                int place=0;
                foreach(int seat in Order)
                {
                    if(!Karts[seat].Gunner)place++;
                    Karts[seat].Place=place;
                }
            }
        }

        int Read(int[] controls, int seat)
        {
            int bits=seat < Humans && controls != null && seat < controls.Length ? controls[seat] : -1;
            return PlayersOnly && Arena==null ? Math.Max(0,bits) : bits;
        }

        internal bool RocketWindow => Time >= -2 && Time < -1;

        // Resolve boarding in seat order before anyone has moved this tick.
        // A change of chassis is never a crossing of a scoring or finish gate.
        public void Step(int[] controls)
        {
            if (Complete) return;
            Tick++;
            Time = (Tick - 180) / 60f;
            if (Arena != null) { ArenaStep(controls); return; }
            if (Time <= 0)
            {
                // Read held input on simulation ticks so split and network
                // seats get the same press window as the displayed 2.
                for (int i = 0; i < Humans; i++)
                {
                    SimKart r = Karts[i];
                    if (r.Gunner) continue;
                    int bits = Read(controls,i);
                    bool gas = bits >= 0 && (bits & GasBit) != 0;
                    if (!gas || (bits & 2) != 0) r.RocketReady = false;
                    else if (!r.GasDown && RocketWindow) r.RocketReady = true;
                    r.GasDown = gas;
                    if (Time == 0 && r.RocketReady && !r.Running)
                    {
                        Boost(r,49,1.27f);
                        Say(r,"Rocket start!",1.6f);
                    }
                }
                if (Time < 0) return;
            }

            foreach (SimKart r in Karts)
            {
                int bits = Read(controls,r.Seat);
                r.CPU = bits < 0 || r.Finished >= 0;
                if (r.Gunner) continue;
                if (r.Boosts.Count > 1 && r.Boost > Time) RefreshBoost(r);
                if (r.MessageUntil <= Time) r.Message = "";
                Drip(r);
                UpdateHealth(r);
            }
            if (!Teams) { UpdateAircraft(); VehicleActions(controls); }
            foreach (SimKart r in Karts)
            {
                int bits = Read(controls,r.Seat);
                if (r.Gunner) continue;
                if (r.WreckFlying)
                {
                    Tumble(r.Wreck,-1);
                    ParkWreck(r);
                    foreach (var other in Karts) BowlOver(r.Wreck,other);
                }
                if (r.Crashing)
                {
                    ItemInput(r,bits);
                    Tumble(r,bits);
                    // Nothing was driven through, so nothing is swept.
                    if (Stations.Length != 0) UpdateStation(r,r.Distance);
                    continue;
                }
                if (r.Finished >= 0) { RollOut(r); continue; }
                if (r.Aloft)
                {
                    // A trigger still held on landing never uses up a prize.
                    r.ActionHeld = bits >= 0 && (bits & (64 << 5)) != 0;
                    if (r.Piloting) Fly(r,bits);
                    else Parachute(r,bits);
                    continue;
                }
                if (r.AirGoal >= 0) { RunToAircraft(r); continue; }
                LateSave(r,ref bits);
                ItemInput(r,bits);
                if (r.Flying) { PlanLanding(r,bits); continue; }
                if (r.Hit > Time) continue;
                float old = r.Distance, startX = r.X, startZ = r.Z;
                bool rejoining = r.Exploring;
                if (!rejoining) r.PastLine = false;
                int branch = r.Cut, recoveries = r.Recoveries;
                if (r.Running)
                {
                    Walk(r,bits);
                    Forage(r);
                    if (r.MustReturn) continue;
                }
                else Drive(r,bits);
                if (recoveries != r.Recoveries) continue;
                if (r.Exploring) { CrossFlag(r,old,startX,startZ,rejoining); continue; }
                if ((rejoining || (r.Cut < 0 && branch < 0)) && CrossFlag(r,old,startX,startZ,rejoining)) continue;
                // A rejoin changes the standing immediately. Only actual
                // road travel can collect anything between two stations.
                bool sameRoad = !rejoining && branch == r.Cut && r.Distance-old <= 4*Ratio(r.Cut);
                if (Stations.Length != 0 && r.Finished < 0)
                {
                    float from = sameRoad ? old : r.Distance;
                    UpdateStation(r, from);
                    if (!r.Running) MeetPal(r, from);
                }
                // Backing up collects too, but a recall never sweeps the road.
                if (r.Distance == old || r.Distance < old-4 || r.Finished >= 0) continue;
                if (sameRoad && !r.Running) Collect(r,old);
            }
            UpdateItems();
            if (Teams) SeatGunners(controls);
            UpdatePaint(controls);
            if (Spills.Count > 0) UpdateSpills();
            if (herds.Length > 0) UpdateCritters();
            if (HasPeanuts) UpdatePeanuts();
            for (int i = 0; i < Karts.Length; i++)
            {
                SimKart a = Karts[i];
                for (int j = 0; j < i; j++) Contact(a, Karts[j]);
            }
            foreach (var a in Karts)
            {
                if (a.Gunner) continue;
                if (a.Aloft) { AnimateAircraft(a); continue; }
                UpdateTricks(a);
                Draft(a);
                // A crash sets the whole attitude itself.
                if (a.Crashing) continue;
                Animate(a);
                RockBody(a);
            }
            Rank();
            UpdateFinish(controls);
        }

        void Draft(SimKart r)
        {
            if (r.Exploring || r.Running || r.Speed < 14 || r.Boost > Time || r.Air > 0 || r.Rail || r.Finished >= 0)
            {
                r.Draft = 0;
                return;
            }
            bool wake = false;
            foreach (SimKart lead in Karts)
            {
                if (lead == r || lead.Exploring || lead.Running || lead.Cut != r.Cut || lead.Speed < 15 || lead.Air > 0 || lead.Finished >= 0) continue;
                if (Cos(lead.Motion - r.Motion) < .8f || Math.Abs(Cos(lead.Motion - lead.RoadYaw)) < .5f) continue;
                float gap = Way(r) * Gap(lead.Distance - r.Distance) / Ratio(r.Cut);
                if (gap > 3.1f && gap < 30 && Math.Abs(lead.Lane - r.Lane) < 1.65f + gap * 0.032f)
                {
                    wake = true;
                    break;
                }
            }
            r.Draft = Math.Max(0, r.Draft + (wake ? Dt : -2.4f * Dt));
            if (r.Draft < 1) return;
            Boost(r, 39 + 12*Tune[Knob.Draft], 1.15f);
            Say(r, "Slipstream!");
            r.Draft = 0;
        }

        void Contact(SimKart a, SimKart b)
        {
            if (a.Running != b.Running)
            {
                RunOver(a.Running ? b : a, a.Running ? a : b);
                return;
            }
            if (Bowl(a,b)) return;
            if (a.Exploring || b.Exploring || a.Running || b.Running || a.Hit > Time || b.Hit > Time ||
                a.Cut != b.Cut || a.Shield > Time || b.Shield > Time || a.Rail || b.Rail ||
                Math.Abs(a.Y - b.Y) > 1.05f || a.Finished >= 0 || b.Finished >= 0) return;
            float gap = Gap(a.Distance - b.Distance) / Ratio(a.Cut);
            float side = a.Lane - b.Lane;
            float overlap = 1 - gap * gap / 10.63f - side * side / 4.49f;
            if (overlap <= 0 || Ram(a,b)) return;
            int sign = side == 0 ? a.Id < b.Id ? -1 : 1 : Math.Sign(side);
            float impulse = sign * Math.Min(2.8f, 1.9f * overlap + Math.Max(0, sign * (b.Shove - a.Shove)) * 0.38f);
            float yield = Yield(a,b);
            // The more uneven the pair, the harder the light one is thrown.
            impulse *= 1 + 1.2f * Math.Abs(yield-1);
            a.Shove += impulse * yield;
            b.Shove -= impulse * (2-yield);
            if (Math.Abs(gap) < 1.2f) return;
            float exchange = Math.Sign(gap) * Math.Min(1.6f, Math.Max(0, (Along(b) - Along(a)) * Math.Sign(gap)) * 0.15f);
            a.Speed = Math.Max(0, a.Speed + Way(a) * exchange * yield);
            b.Speed = Math.Max(0, b.Speed - Way(b) * exchange * (2-yield));
        }
    }
}
