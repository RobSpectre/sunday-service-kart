using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        // Everything linked since the last clean stretch on four wheels.
        public bool ComboLive { get; internal set; }
        public int ComboPoints { get; internal set; }
        public int ComboTricks { get; internal set; }
        public int ComboScore => ComboPoints * ComboTricks;
        // Counts up with every new name, so the HUD only rebuilds its line then.
        public int ComboStep { get; internal set; }
        public float BankedAt { get; internal set; } = -100;
        public float BailedAt { get; internal set; } = -100;
        public float SketchyAt { get; internal set; } = -100;
        public int BankedScore { get; internal set; }
        public int BestCombo { get; internal set; }
        public int BestTricks { get; internal set; }
        // Banked points fill the star meter. A full one unlocks the driver's own move.
        public float StarPower => Math.Min(1f, StarPoints / (float)SimRace.StarMeter);
        public bool StarReady => StarPoints >= SimRace.StarMeter;

        // The move being shown, how far it has got, and the driver's pose.
        public int Move { get; internal set; }
        public float MoveTime { get; internal set; }
        public int GrabKind { get; internal set; }
        public float GrabPose { get; internal set; }
        public int GrindKind { get; internal set; }
        public float GrindPose { get; internal set; }
        public bool Manual { get; internal set; }
        public float ManualPose { get; internal set; }
        // How far the driver has climbed out of the seat, for the camera and the pals.
        public float Rise { get; internal set; }
        // How far a manual or a grind tips the kart, nose down when positive.
        public float Wheelie { get; internal set; }

        internal readonly int[] ComboMoves = new int[16];
        internal int ComboLength, StarPoints, Stunts;
        internal ulong ComboSeen;
        internal float ComboGap, ComboPaid, TrickBoost;
        // A press in the air: 1 while it is still held, 2 once it was let go.
        internal int PressTick, PressSide, SlideTicks, ManualTicks, HeldTicks, GrabPoints;
        internal bool PressHard, PressLate, Grabbing, GrabFresh, GrabRepeat, GrindRepeat, ManualRepeat, Switched;
        internal bool FromRamp;
        internal int LastFlip, QueueLength, GrindSide, WheelSide;
        internal readonly int[] Queue = new int[8];
        internal float Wheel, ManualUntil, GrabUntil;
        internal uint Plan;

        public string LastCombo => ComboLine(ComboMoves.Length);

        // The newest names of the combo, the oldest first.
        public string ComboLine(int most)
        {
            int n = Math.Min(most, Math.Min(ComboLength, ComboMoves.Length));
            if (n == 0) return "";
            int from = Math.Min(ComboLength, ComboMoves.Length) - n;
            var line = new System.Text.StringBuilder(n < ComboLength ? "... " : "");
            for (int i = 0; i < n; i++)
            {
                if (i > 0) line.Append(" + ");
                line.Append(SimRace.TrickName(ComboMoves[from + i]));
            }
            return line.ToString();
        }
    }

    public sealed partial class SimRace
    {
        const float HopDuration = .28f, HopGravity = 72;
        public const int JumpTierTicks = 12, MaxJumpTicks = 45, MaxManualTicks = 75;
        const float JumpGravity = 56, FallGravity = 38, RampGravity = 31;
        static readonly float[] JumpDuration = { 0, .52f, .74f, .96f };
        // The shorter flight is the one that fits every bend on the map.
        const float ShortRamp = .84f, LongRamp = 1.10f, RailAir = .26f;

        // The trick book. The browser game carries the same numbers and names.
        const int ShoveIt = 1, Kickflip = 2, Heelflip = 3, Backflip = 4, Corkscrew = 5, Rodeo = 6,
            DoubleKick = 7, TripleKick = 8, DoubleHeel = 9, TripleHeel = 10, BigSpin = 11, MonsterSpin = 12,
            TreFlip = 13, LaserFlip = 14, VarialFlip = 15, VarialHeel = 16, Hardflip = 17, InwardHeel = 18,
            DoubleBack = 19, TripleBack = 20, DoubleCork = 21, DoubleRodeo = 22, Flair = 23,
            RollLeft = 24, RollRight = 25, NightmareFlip = 26, DoubleLaser = 27;
        public const int NoseGrab = 30, Melon = 31, Indy = 32, TailGrab = 33, Method = 34, Stalefish = 35;
        public const int FiftyFifty = 40, Boardslide = 41, SmithGrind = 42, Nosegrind = 43;
        public const int ManualMove = 50, PowerSlide = 51, Signature = 60;
        public const int StarMeter = 6000, StarShare = 2000;
        const int SignaturePoints = 1000, HoldTicks = 8, ComboBeat = 6;
        const float ComboRest = .6f, LatePress = .35f, FlipRoom = .25f, SignatureAir = .55f, AutoTrick = .28f;

        // Whole turns of the body about each axis, then how far it dips and
        // leans on the way round, and how long the move likes to take.
        struct Stunt
        {
            public string Name;
            public int Points;
            public float Yaw, Pitch, Roll, Dip, Lean, Swing, Span;
        }

        static readonly Stunt[] Book = MakeBook();
        static Stunt[] MakeBook()
        {
            var book = new Stunt[Signature];
            void Add(int id, string name, int points, float yaw = 0, float pitch = 0, float roll = 0,
                float dip = 0, float lean = 0, float swing = 0, float span = .40f)
                => book[id] = new Stunt { Name=name, Points=points, Yaw=yaw, Pitch=pitch, Roll=roll,
                    Dip=dip, Lean=lean, Swing=swing, Span=span };
            Add(ShoveIt,"Shove-It",125,yaw:1,lean:-.35f);
            Add(Kickflip,"Kickflip",175,roll:1,dip:-.31f);
            Add(Heelflip,"Heelflip",175,roll:-1,dip:-.31f);
            Add(Backflip,"Backflip",200,pitch:-1,swing:.22f,span:.46f);
            Add(Corkscrew,"Corkscrew",325,yaw:-1,roll:1,dip:-.44f,span:.50f);
            Add(Rodeo,"Rodeo",350,yaw:1,pitch:-1,lean:-.64f,span:.52f);
            Add(DoubleKick,"Double Kickflip",300,roll:2,dip:-.36f,span:.54f);
            Add(TripleKick,"Triple Kickflip",450,roll:3,dip:-.42f,span:.70f);
            Add(DoubleHeel,"Double Heelflip",300,roll:-2,dip:-.36f,span:.54f);
            Add(TripleHeel,"Triple Heelflip",450,roll:-3,dip:-.42f,span:.70f);
            Add(BigSpin,"Big Spin",250,yaw:2,lean:.40f,span:.56f);
            Add(MonsterSpin,"Monster Spin",400,yaw:3,lean:.52f,dip:.2f,span:.72f);
            Add(TreFlip,"360 Flip",375,yaw:1,roll:1,dip:-.48f,span:.52f);
            Add(LaserFlip,"Laser Flip",375,yaw:-1,roll:-1,dip:-.48f,span:.52f);
            Add(VarialFlip,"Varial Flip",300,roll:1,swing:Pi,dip:-.2f,span:.50f);
            Add(VarialHeel,"Varial Heel",300,roll:-1,swing:-Pi,dip:-.2f,span:.50f);
            Add(Hardflip,"Hardflip",325,pitch:1,roll:1,swing:-.48f,span:.52f);
            Add(InwardHeel,"Inward Heel",325,pitch:1,roll:-1,swing:.48f,span:.52f);
            Add(DoubleBack,"Double Backflip",450,pitch:-2,lean:.2f,span:.66f);
            Add(TripleBack,"Triple Backflip",650,pitch:-3,lean:.26f,span:.86f);
            Add(DoubleCork,"Double Cork",525,yaw:-2,roll:2,dip:-.5f,span:.72f);
            Add(DoubleRodeo,"Double Rodeo",550,yaw:2,pitch:-2,lean:-.7f,span:.74f);
            Add(Flair,"Flair",350,pitch:-1,swing:Tau*.5f,lean:.5f,span:.54f);
            Add(RollLeft,"Barrel Roll Left",225,roll:1);
            Add(RollRight,"Barrel Roll Right",225,roll:-1);
            Add(NightmareFlip,"Nightmare Flip",425,yaw:1,roll:2,dip:-.4f,span:.66f);
            Add(DoubleLaser,"Double Laser",500,yaw:-2,roll:-2,dip:-.5f,span:.72f);
            Add(NoseGrab,"Nose Grab",100);
            Add(Melon,"Melon",100);
            Add(Indy,"Indy",100);
            Add(TailGrab,"Tail Grab",125);
            Add(Method,"Method",175);
            Add(Stalefish,"Stalefish",175);
            Add(FiftyFifty,"50-50",100);
            Add(Boardslide,"Boardslide",150);
            Add(SmithGrind,"Smith Grind",150);
            Add(Nosegrind,"Nosegrind",175);
            Add(ManualMove,"Manual",100);
            Add(PowerSlide,"Power Slide",100);
            return book;
        }

        // What the same button does right after another flip: the flip before,
        // brake, side, and what it turns into.
        static readonly int[,] FollowUps = {
            { Kickflip,0,-1,DoubleKick }, { DoubleKick,0,-1,TripleKick },
            { Heelflip,0,1,DoubleHeel }, { DoubleHeel,0,1,TripleHeel },
            { ShoveIt,0,0,BigSpin }, { BigSpin,0,0,MonsterSpin },
            { ShoveIt,0,-1,TreFlip }, { ShoveIt,0,1,LaserFlip },
            { Kickflip,0,0,VarialFlip }, { Heelflip,0,0,VarialHeel },
            { Kickflip,0,1,Hardflip }, { Heelflip,0,-1,InwardHeel },
            { Backflip,1,0,DoubleBack }, { DoubleBack,1,0,TripleBack },
            { Corkscrew,1,-1,DoubleCork }, { Rodeo,1,1,DoubleRodeo },
            { Backflip,0,0,Flair }, { VarialFlip,0,-1,NightmareFlip }, { LaserFlip,0,1,DoubleLaser }
        };

        // One for each driver, in roster order.
        static readonly string[] SignatureNames = {
            "Hay Maker", "Mud Flapper", "Sunday Driver", "Power Nap", "Escape Pod",
            "Curly Fries", "Pixel Glide", "Broom Broom", "Leaf Tornado", "Robot Dance",
            "Zoomies", "Belly Rub"
        };
        static int OwnMove(SimKart k) => Signature + k.Id;
        public static string TrickName(int move) =>
            move >= Signature ? SignatureNames[move - Signature] : Book[move].Name;
        internal static int TrickPoints(int move) => move >= Signature ? SignaturePoints : Book[move].Points;
        static float TrickSpan(int move) => move >= Signature ? 1.1f : Book[move].Span;

        static int BaseFlip(int side, bool hard)
        {
            if (hard) return side < 0 ? Corkscrew : side > 0 ? Rodeo : Backflip;
            return side < 0 ? Kickflip : side > 0 ? Heelflip : ShoveIt;
        }

        internal static int NextFlip(int last, int side, bool hard)
        {
            for (int i = 0; i < FollowUps.GetLength(0); i++)
                if (FollowUps[i,0] == last && FollowUps[i,1] == (hard ? 1 : 0) && FollowUps[i,2] == side)
                    return FollowUps[i,3];
            return BaseFlip(side,hard);
        }

        static int GrabFor(int side, bool hard) => (hard ? TailGrab : NoseGrab) + (side < 0 ? 1 : side > 0 ? 2 : 0);
        static int GrindFor(int side, bool hard) =>
            hard ? Nosegrind : side < 0 ? Boardslide : side > 0 ? SmithGrind : FiftyFifty;

        // Points and names

        // A new trick keeps the combo alive and adds one to the multiplier.
        // The same one again is worth half, and in a small hop it cannot hold
        // a combo open for a whole lap. Returns whether it was a repeat.
        bool Score(SimKart k, int move, bool small = false)
        {
            if (!k.ComboLive)
            {
                k.ComboLive = true;
                k.ComboPoints = k.ComboTricks = k.ComboLength = 0;
                k.ComboSeen = 0;
                k.ComboPaid = 0;
            }
            ulong bit = 1UL << Math.Min(move,Signature);
            bool repeat = (k.ComboSeen & bit) != 0;
            if (!repeat) { k.ComboSeen |= bit; k.ComboTricks++; }
            if (k.ComboLength >= k.ComboMoves.Length)
                Array.Copy(k.ComboMoves,1,k.ComboMoves,0,k.ComboMoves.Length-1);
            k.ComboMoves[Math.Min(k.ComboLength,k.ComboMoves.Length-1)] = move;
            k.ComboLength++;
            k.ComboStep++;
            if (!small || !repeat) k.ComboGap = 0;
            k.Trick = TrickName(move);
            Points(k,TrickPoints(move),repeat);
            return repeat;
        }

        static void Points(SimKart k, int points, bool repeat)
        {
            if (repeat) points /= 2;
            k.ComboPoints += points;
            k.TrickScore += points;
        }

        // The kick grows with the square root of the score, so one huge combo
        // is a thrill for the driver and still leaves the race open.
        internal static float ComboSeconds(int score) =>
            score <= 0 ? 0 : Math.Min(1.6f,.20f + .0135f*(float)Math.Sqrt(score));

        void PayCombo(SimKart k, int score, bool boost)
        {
            float seconds = ComboSeconds(score) - k.ComboPaid;
            if (seconds <= 0) return;
            k.ComboPaid += seconds;
            if (!boost || seconds < .04f || k.Finished >= 0) return;
            float root = (float)Math.Sqrt(score);
            // A grab in a little hop is a nudge. Doing nothing else all the
            // way round shouldn't beat the ramps.
            if (k.Hopping) Boost(k,41,seconds);
            else Boost(k,Math.Min(52,42 + .16f*root),seconds,Math.Min(2.5f,.04f*root));
            k.TrickBoost += seconds;
        }

        void BankCombo(SimKart k, bool boost, bool sketchy = false)
        {
            if (!k.ComboLive) return;
            int score = sketchy ? k.ComboPoints : k.ComboScore;
            k.ComboLive = false;
            if (score <= 0) return;
            k.BankedScore = score;
            k.BankedAt = Time;
            k.StarPoints = Math.Min(StarMeter,k.StarPoints + Math.Min(score,StarShare));
            if (score > k.BestCombo) { k.BestCombo = score; k.BestTricks = k.ComboLength; }
            PayCombo(k,score,boost);
        }

        // A crash takes the points that were not banked yet.
        void LoseCombo(SimKart k)
        {
            if (k.ComboLive && k.ComboPoints > 0) k.BailedAt = Time;
            k.ComboLive = false;
            StopTricks(k);
        }

        // Forget the moves in progress, without touching the score.
        static void StopTricks(SimKart k)
        {
            k.Chain = k.QueueLength = k.LastFlip = k.QueuedTrick = k.TrickScore = 0;
            k.TrickProgress = k.Rise = k.GrabPose = k.GrindPose = k.ManualPose = k.MoveTime = 0;
            k.Move = k.GrabKind = k.GrindKind = k.SlideTicks = 0;
            k.Grabbing = k.Manual = k.FromRamp = false;
            k.Trick = "";
        }

        // Buttons

        void HandleJump(SimKart r, SimPose ground, int edges, bool held, float steer, bool stop)
        {
            // A directional press always leaves the ground on this tick.
            // Only a straight held press arms the spring. Count simulation
            // ticks from the first press. Holding through auto-launch cannot arm it again.
            r.Wheel = steer;
            if (r.CPU)
            {
                if (r.ChargingJump) r.JumpTicks = r.JumpLevel = 0;
                r.QueuedTrick = 0;
                // A driver who just left the seat was holding a wheelie.
                if (r.Manual && r.ManualUntil == 0) r.ManualUntil = Time + .2f;
                if (r.Air > 0 && !r.Hopping) Perform(r);
                return;
            }
            bool pressed = (edges & 7) != 0;
            int side = (edges & 6) == 2 ? -1 : (edges & 6) == 4 ? 1 : Math.Sign(steer);
            if (r.OnRamp || r.Rail || r.Air > 0)
            {
                if (r.ChargingJump) r.JumpTicks = r.JumpLevel = 0;
                r.Manual = false;
                if (pressed)
                {
                    r.QueuedTrick = 1;
                    r.PressTick = Tick;
                    r.PressSide = side;
                    r.PressHard = (edges & 16) != 0 || stop;
                    r.PressLate = r.Air > 0 && r.Air <= LatePress;
                    if (r.Rail) Takeoff(r,ground,false);
                }
                ReadPress(r,held,steer,stop);
                if (r.Rail) SwitchGrind(r,steer);
                // A held direction just after release also counts. Keep
                // explicit combo taps and ordinary drift hops independent.
                if (!pressed && r.JumpLevel > 0 && r.Chain == 0 && r.QueuedTrick == 0 &&
                    Time-r.JumpTime <= .21f && Math.Abs(steer) >= .35f)
                    Trick(r,steer < 0 ? RollLeft : RollRight);
                // Ramps give everyone a trick. Wait near the top of the
                // flight so a player who has a plan always gets in first.
                if (r.Air > 0 && !r.Hopping && r.JumpLevel == 0 && r.Chain == 0 && r.QueuedTrick == 0 &&
                    Time-r.JumpTime > AutoTrick)
                    Trick(r,r.StarReady && r.Air >= SignatureAir ? OwnMove(r) : ShoveIt + (r.Id + r.Stunts)%6);
                return;
            }
            r.QueuedTrick = 0;
            if (r.Manual)
            {
                // Steering early on turns the wheelie into a power slide.
                bool turn = held && r.JumpLevel == 0 && Math.Abs(steer) >= .35f;
                if (turn || r.Speed < 5 || !r.OnRoad)
                {
                    r.SlideReady = turn;
                    r.Manual = false;
                    r.JumpTicks = r.JumpLevel = 0;
                    return;
                }
                side = 0;
            }
            if (!pressed && !r.ChargingJump) return;
            if (held && (side == 0 || r.JumpLevel > 0))
            {
                r.JumpTicks++;
                r.JumpLevel = Math.Min(3,r.JumpTicks/JumpTierTicks);
                if (r.JumpTicks < (r.Manual ? MaxManualTicks : MaxJumpTicks)) return;
            }
            int tier = r.JumpLevel;
            if (tier > 0) side = 0;
            r.SideHop = side;
            r.SlideReady = held && tier == 0;
            if (r.Turn*side < 0) r.Turn = 0;
            if (r.SteerRate*side < 0) r.SteerRate = 0;
            Takeoff(r,ground,tier == 0,tier);
            if (tier > 0 && Math.Abs(steer) >= .35f)
                Trick(r,steer < 0 ? RollLeft : RollRight);
            else if (tier == 0 && side != 0 && r.Speed >= 7 && r.Boost > Time)
            {
                // A turbo side hop rolls without extending the turbo.
                r.JumpReward = false;
                Trick(r,side < 0 ? RollLeft : RollRight);
            }
        }

        // Letting go quickly is a flip, holding on is a grab. The wheel and
        // the brake may arrive a moment after the button.
        void ReadPress(SimKart r, bool held, float steer, bool stop)
        {
            if (r.QueuedTrick == 0)
            {
                if (r.Grabbing && !held && r.GrabUntil == 0) EndGrab(r);
                return;
            }
            if (r.QueuedTrick == 1)
            {
                if (r.PressSide == 0 && Math.Abs(steer) >= .35f) r.PressSide = Math.Sign(steer);
                r.PressHard |= stop;
                if (!held) r.QueuedTrick = 2;
            }
            if (r.OnRamp || r.Rail) return;
            FirePress(r);
        }

        void FirePress(SimKart r)
        {
            if (r.QueuedTrick == 0 || r.Air <= 0) return;
            if (r.Hopping)
            {
                // Too short for a flip. One quick grab, then keep holding to
                // land in a manual.
                if (r.Chain == 0 && r.Air >= .11f)
                {
                    StartGrab(r,GrabFor(r.PressSide,r.PressHard));
                    r.GrabUntil = Time + Math.Max(.05f,r.Air-.09f);
                }
                if (r.QueuedTrick == 2) r.QueuedTrick = 0;
                return;
            }
            if (r.PressHard && r.StarReady && r.Air >= SignatureAir && Room(r))
            {
                r.QueuedTrick = 0;
                Trick(r,OwnMove(r));
                return;
            }
            if (r.QueuedTrick == 2)
            {
                r.QueuedTrick = 0;
                Trick(r,NextFlip(r.LastFlip,r.PressSide,r.PressHard));
            }
            else if (!r.PressLate && Tick-r.PressTick >= HoldTicks)
            {
                r.QueuedTrick = 0;
                StartGrab(r,GrabFor(r.PressSide,r.PressHard));
            }
        }

        // The rail remembers how the kart came on. A fresh push to the other
        // side changes the grind once.
        void SwitchGrind(SimKart r, float steer)
        {
            int side = Math.Abs(steer) >= .35f ? Math.Sign(steer) : 0;
            if (side != 0 && side != r.WheelSide && side != r.GrindSide && !r.Switched)
            {
                r.Switched = true;
                StartGrind(r,side,false);
            }
            r.WheelSide = side;
        }

        void StartGrind(SimKart r, int side, bool hard)
        {
            r.GrindSide = side;
            r.WheelSide = side;
            r.GrindKind = GrindFor(side,hard);
            r.HeldTicks = 0;
            r.GrindRepeat = Score(r,r.GrindKind);
        }

        void CatchRail(SimKart r, bool stop)
        {
            r.Rail = true;
            r.Grind = 0;
            r.Slide = r.Level = 0;
            r.Charge = r.DriftYaw = 0;
            r.Speed = Math.Min(r.TopSpeed + 7,r.Speed + 2.5f);
            r.Switched = false;
            r.TrickScore = 0;
            r.Stunts++;
            uint plan = TrickPlan(r);
            int side = r.CPU ? (int)(plan%3)-1 : Math.Abs(r.Wheel) >= .35f ? Math.Sign(r.Wheel) : 0;
            StartGrind(r,side,r.CPU ? (plan>>4)%4 == 0 : stop);
        }

        void LeaveRail(SimKart r, SimPose road)
        {
            Takeoff(r,road,false);
            // Riding the whole rail earns a flourish off the end of it.
            if (r.QueuedTrick == 2) FirePress(r);
            else if (r.QueuedTrick == 0 && r.Grind >= 1 && !r.CPU) Trick(r,TreFlip);
        }

        // Moves in the air

        static bool Room(SimKart r) => r.Air >= .18f && r.QueueLength < r.Queue.Length &&
            (r.QueueLength-r.TrickProgress+1)*FlipRoom <= r.Air;

        void Trick(SimKart r, int move)
        {
            if (r.Hopping ? r.Air < .11f || r.Chain > 0 : !Room(r)) return;
            if (r.Grabbing) EndGrab(r);
            r.Queue[r.QueueLength++] = move;
            r.LastFlip = move;
            r.Chain++;
            r.LastTrick = Time;
            if (move >= Signature) { r.StarPoints = 0; Say(r,TrickName(move)+"!",1.1f); }
            Score(r,move,r.Hopping);
        }

        void StartGrab(SimKart r, int kind)
        {
            r.Grabbing = true;
            r.GrabKind = kind;
            r.GrabUntil = 0;
            r.HeldTicks = 0;
            r.LastFlip = 0;
            r.Chain++;
            int before = r.ComboPoints, tricks = r.ComboTricks;
            if (!r.ComboLive) before = tricks = 0;
            r.GrabRepeat = Score(r,kind,r.Hopping);
            r.GrabFresh = r.ComboTricks > tricks;
            r.GrabPoints = r.ComboPoints-before;
        }

        static void EndGrab(SimKart r) { r.Grabbing = false; r.GrabUntil = 0; }

        // Whoever still hangs out of the kart at touchdown gets no bonus.
        void Sketchy(SimKart r)
        {
            EndGrab(r);
            r.SketchyAt = Time;
            r.ComboPoints -= r.GrabPoints;
            if (r.GrabFresh) r.ComboTricks--;
            r.ComboLength--;
            r.ComboStep++;
            BankCombo(r,false,true);
        }

        // Mix the seed, the seat and the number of the jump. The race's own
        // random stream decides prizes and must not notice a trick.
        uint TrickPlan(SimKart k)
        {
            unchecked
            {
                uint x = seed ^ ((uint)(k.Seat+1)*0x9e3779b9u) ^ ((uint)k.Stunts*0x85ebca6bu);
                x = (x^(x>>15))*0xc2b2ae35u;
                x = (x^(x>>13))*0x27d4eb2fu;
                return x^(x>>16);
            }
        }

        // Computer drivers follow a small plan for every flight.
        void Perform(SimKart r)
        {
            if (r.Grabbing)
            {
                if (r.Air < .24f) EndGrab(r);
                return;
            }
            if (r.JumpLevel > 0) return;
            float t = Time-r.JumpTime;
            uint plan = r.Plan;
            if (r.Chain == 0)
            {
                if (t < .12f) return;
                if (r.StarReady && r.Air >= SignatureAir) Trick(r,OwnMove(r));
                else if (plan%5 == 0) StartGrab(r,NoseGrab + (int)((plan>>5)%6));
                else Trick(r,ShoveIt + (int)((plan>>5)%6));
                return;
            }
            int wanted = plan%5 == 1 ? 3 : plan%5 == 2 ? 2 : 1;
            if (r.Chain >= wanted || r.Queue[0] >= Signature || t < .12f + .28f*r.Chain) return;
            int bits = (int)(plan >> (8 + 3*r.Chain));
            Trick(r,NextFlip(r.LastFlip,(bits&3)%3-1,(bits&4) != 0));
        }

        // Leaving the ground

        void Takeoff(SimKart r, SimPose road, bool hop, int tier = 0)
        {
            bool rail = r.Rail;
            if (!rail) { r.Grind = 0; r.TrickScore = 0; }
            r.Rail = r.OnRamp = false;
            r.Hopping = hop;
            r.FromRamp = !hop && tier == 0;
            r.Manual = false;
            r.JumpFromDirt = !r.OnRoad;
            r.JumpReward = r.Speed >= 7 && Time >= r.NextJumpReward;
            r.Chain = r.QueueLength = r.LastFlip = r.Slide = r.Level = 0;
            if (hop || tier > 0) r.QueuedTrick = 0;
            r.Grabbing = false;
            r.Charge = 0;
            r.JumpTicks = 0;
            r.JumpLevel = tier;
            r.TrickProgress = r.MoveTime = 0;
            r.Move = 0;
            r.Lift = hop || tier > 0 ? 0 : Math.Max(0.96f,r.Height);
            r.LaunchFloor = road.Y;
            r.Slope = Way(r,road)*road.Grade*r.GroundSpeed;
            r.JumpTime = Time;
            r.Air = hop ? HopDuration : tier > 0 ? JumpDuration[tier]*Hang(r.Vehicle) : RampAir(r);
            r.Kick = Gravity(r)*r.Air/2 - r.Lift/r.Air;
            r.VerticalSpeed = r.Kick;
            if (r.FromRamp && !rail) r.Stunts++;
            r.Plan = TrickPlan(r);
        }

        static float Gravity(SimKart r) => r.Hopping ? HopGravity :
            r.JumpLevel > 0 ? JumpGravity/Hang(r.Vehicle) : r.FromRamp ? RampGravity/Hang(r.Vehicle) : FallGravity;

        // A ramp gives as much air as the road ahead allows. Follow the
        // straight line of the flight and shorten it if it would leave the
        // middle of the road or bump into something overhead.
        float RampAir(SimKart r)
        {
            float full = (LongRamp + RailAir*r.Grind)*Hang(r.Vehicle);
            float least = Math.Min(full,ShortRamp + RailAir*r.Grind);
            for (int i = 0; i < 4; i++)
            {
                float air = full + (least-full)*i/4;
                if (!OverStarRamp(r,air) && ClearFlight(r,air)) return air;
            }
            return least;
        }

        // A fast kart off a trick ramp must come down before the next star
        // ramp, or it would sail over the ramp and under the hoop.
        static bool OverStarRamp(SimKart r, float air)
        {
            if (r.UpcomingStation < 0 || r.StationGap <= 0 || !r.RampAhead) return false;
            return r.GroundSpeed*air > r.StationGap-3 && r.StationGap < 90;
        }

        bool ClearFlight(SimKart r, float air)
        {
            const int steps = 8;
            float dx = Sin(r.Motion), dz = Cos(r.Motion), gravity = Gravity(r);
            float kick = gravity*air/2 - r.Lift/air;
            int way = Way(r);
            var from = new SimPose { X = r.X, Y = r.LaunchFloor + r.Lift + 1.1f, Z = r.Z };
            for (int i = 1; i <= steps; i++)
            {
                float t = air*i/steps, d = r.GroundSpeed*t;
                float x = r.X+dx*d, z = r.Z+dz*d;
                var p = Sample(r.Distance + way*d*Ratio(r.Cut),0,r.Cut);
                float lane = (x-p.X)*p.DZ - (z-p.Z)*p.DX;
                float along = (x-p.X)*p.DX + (z-p.Z)*p.DZ;
                if (i >= steps/2 && (Math.Abs(lane) > 5.5f || Math.Abs(along) > 9)) return false;
                float height = Math.Max(0,r.Lift + (kick - .5f*gravity*t)*t + .42f*(r.LaunchFloor + r.Slope*t - p.Y));
                var to = new SimPose { X = x, Y = p.Y + height + 1.1f, Z = z };
                if (ClearFraction(from,to,.9f) < 1) return false;
                from = to;
            }
            return true;
        }

        void Flight(SimKart r, SimPose road)
        {
            float t = Time - r.JumpTime, gravity = Gravity(r);
            float relief = .42f*(r.LaunchFloor + r.Slope*t - road.Y);
            r.Height = Math.Max(0,r.Lift + (r.Kick - 0.5f*gravity*t)*t + relief);
            float vy = r.VerticalSpeed = r.Kick - gravity*t + 0.42f*(r.Slope - Way(r,road)*road.Grade*r.GroundSpeed);
            if (r.Ceiling > 0 && r.Height > r.Ceiling && vy > 0)
            {
                Fall(r,road.Y,r.Ceiling);
                return;
            }
            if (t <= 0 || r.Height > 0.00001f || vy >= 0)
            {
                r.Air = Math.Max(0.001f,(vy + (float)Math.Sqrt(vy*vy + 2*gravity*r.Height))/gravity);
                return;
            }
            Touchdown(r);
        }

        void Touchdown(SimKart r)
        {
            r.LastChain = r.Chain;
            r.LastTrickScore = r.TrickScore;
            if (r.Grabbing && r.GrabUntil == 0) Sketchy(r);
            else if (r.Chain > 0 && r.ComboLive)
            {
                bool own = r.Hopping || r.JumpLevel > 0, paid = !own || r.JumpReward;
                if (own && paid) r.NextJumpReward = Time + 1;
                PayCombo(r,r.ComboPoints,paid);
            }
            r.Landed = Time;
            r.Chain = r.SideHop = r.QueueLength = r.LastFlip = r.Move = 0;
            r.JumpLevel = r.TrickScore = 0;
            r.TrickProgress = r.MoveTime = 0;
            r.Grind = r.Height = r.VerticalSpeed = r.Air = 0;
            r.Hopping = r.FromRamp = r.Grabbing = false;
            r.Trick = "";
            // The button held through touchdown carries the combo on.
            bool hold = r.QueuedTrick == 1 && !r.CPU && r.Finished < 0 && r.Speed >= 7 && r.OnRoad;
            r.QueuedTrick = 0;
            if (hold && Math.Abs(r.Wheel) >= .35f) r.SlideReady = true;
            else if (hold) StartManual(r,1,0);
            else if (r.CPU && r.ComboLive && r.OnRoad && r.Speed >= 20 && r.Plan%7 == 3)
                StartManual(r,0,Time + .5f);
        }

        void StartManual(SimKart r, int spring, float until)
        {
            r.Manual = true;
            r.ManualTicks = 0;
            r.ManualUntil = until;
            r.JumpTicks = spring;
            r.JumpLevel = 0;
        }

        // Runs for every racer at the end of the tick, whatever moved them.
        void UpdateTricks(SimKart k)
        {
            if (k.Running)
            {
                // Stepping out keeps the points. Being thrown out does not.
                if (k.MustReturn) LoseCombo(k);
                else if (k.ComboLive) BankCombo(k,false);
                StopTricks(k);
                return;
            }
            if (k.Finished >= 0)
            {
                if (k.ComboLive) BankCombo(k,false);
                k.Grabbing = k.Manual = false;
                k.QueuedTrick = 0;
            }
            else if (k.Hit > Time || k.Crashing) { LoseCombo(k); return; }

            if (k.Grabbing)
            {
                k.HeldTicks++;
                if (k.GrabUntil > 0) { if (Time >= k.GrabUntil) EndGrab(k); }
                else if (k.HeldTicks%ComboBeat == 0)
                {
                    int before = k.ComboPoints;
                    Points(k,20,k.GrabRepeat);
                    k.GrabPoints += k.ComboPoints-before;
                }
            }
            if (k.Rail && ++k.HeldTicks%ComboBeat == 0) Points(k,15,k.GrindRepeat);
            if (k.Manual)
            {
                // A wobble on the way into a slide or a jump is no manual yet.
                if (++k.ManualTicks == JumpTierTicks) k.ManualRepeat = Score(k,ManualMove);
                else if (k.ManualTicks > JumpTierTicks && k.ManualTicks%ComboBeat == 0) Points(k,10,k.ManualRepeat);
                if (k.ManualUntil > 0 && (Time >= k.ManualUntil || !k.OnRoad || k.Slide != 0)) k.Manual = false;
            }
            bool sliding = k.OwnSlide && k.Air <= 0;
            k.SlideTicks = sliding ? k.SlideTicks+1 : 0;
            if (k.SlideTicks == 18 && k.ComboLive) Score(k,PowerSlide);
            if (k.ComboLive && k.Air <= 0 && !k.Rail && !k.OnRamp && !k.Manual && !sliding &&
                (k.ComboGap += Dt) >= ComboRest) BankCombo(k,true);

            // Poses ease in and out, and the driver is back in the seat by
            // the time the wheels are down.
            float reach = k.Grabbing ? 1 : 0;
            k.GrabPose = Glide(k.GrabPose,reach,k.Grabbing ? Dt/.15f : Dt/.13f);
            if (k.GrabPose <= 0 && !k.Grabbing) k.GrabKind = 0;
            k.GrindPose = Glide(k.GrindPose,k.Rail ? 1 : 0,Dt/.12f);
            if (k.GrindPose <= 0) k.GrindKind = 0;
            k.ManualPose = Glide(k.ManualPose,k.Manual ? 1 : 0,k.Manual ? Dt/.16f : Dt/.13f);
        }

        static float Glide(float value, float target, float step) =>
            value < target ? Math.Min(target,value+step) : Math.Max(target,value-step);

        // Drawing poses. They follow from the state above and never feed back.

        void Animate(SimKart r)
        {
            r.Yaw = r.Heading + r.DriftYaw;
            r.WatchDirection();
            // The springs lean the body. The tyres stay on the road.
            r.Roll = r.RoadRoll - r.Turn*0.014f;
            if (r.Offroad && r.Shield <= Time)
            {
                float rumble = (.35f + ShoulderDepth(r)*.65f)*Math.Min(1,r.Speed/24);
                r.Roll += .037f*rumble*Sin(r.Travel*1.65f);
                r.Pitch += .023f*rumble*Sin(r.Travel*2.12f);
            }
            r.Rise = r.Wheelie = 0;
            if (r.Running)
            {
                if (r.Air > 0) r.Pitch -= r.VerticalSpeed*.012f*Clamp(r.Air*9,0,1);
                return;
            }
            float ease = Smooth(r.GrabPose);
            r.Rise = .55f*ease;
            GrabLean(r,ease);
            if (r.ManualPose > 0)
            {
                float up = Smooth(r.ManualPose);
                r.Wheelie = -up*(.50f + .045f*Sin(Time*9));
                r.Roll += up*.05f*Sin(Time*6.3f);
            }
            if (r.GrindPose > 0) GrindLean(r,Smooth(r.GrindPose));
            r.Pitch += r.Wheelie;
            if (r.Air <= 0) return;
            if (r.Hopping && r.QueueLength == 0)
            {
                r.Roll -= (r.Chain > 0 ? 0.3f : 0.16f)*(r.SideHop == 0 ? 1 : r.SideHop)*Sin(Pi*(Time - r.JumpTime)/HopDuration);
                return;
            }
            r.Pitch -= r.VerticalSpeed*.012f*Clamp(r.Air*9,0,1);
            // Show the moves one after another instead of rotating around
            // every axis at once. Hurry the unfinished ones along as the
            // ground comes up, so the wheels are always down first.
            r.Move = 0;
            if (r.TrickProgress >= r.QueueLength) return;
            int j = (int)r.TrickProgress;
            float left = (1-(r.TrickProgress-j))*TrickSpan(r.Queue[j]);
            for (int i = j+1; i < r.QueueLength; i++) left += TrickSpan(r.Queue[i]);
            float hurry = Math.Max(1,left/Math.Max(Dt,r.Air-.04f));
            r.TrickProgress = Math.Min(r.QueueLength,r.TrickProgress + Dt*hurry/TrickSpan(r.Queue[j]));
            j = (int)r.TrickProgress;
            if (j >= r.QueueLength) return;
            r.Move = r.Queue[j];
            r.MoveTime = r.TrickProgress-j;
            if (r.Move >= Signature) Showpiece(r,r.Move-Signature,r.MoveTime);
            else
            {
                var s = Book[r.Move];
                float u = r.MoveTime, turn = Tau*Swoop(u), tuck = Sin(Pi*u);
                r.Yaw += s.Yaw*turn + s.Swing*tuck;
                r.Pitch += s.Pitch*turn + s.Dip*tuck;
                r.Roll += s.Roll*turn + s.Lean*tuck;
            }
        }

        static float Swoop(float u) => .30f*u + .70f*Smooth(u);

        static void GrabLean(SimKart r, float pose)
        {
            if (pose <= 0) return;
            switch (r.GrabKind)
            {
                case NoseGrab: r.Pitch -= .34f*pose; break;
                case Melon: r.Roll += .42f*pose; r.Pitch -= .16f*pose; break;
                case Indy: r.Roll -= .42f*pose; r.Pitch -= .16f*pose; break;
                case TailGrab: r.Pitch -= .72f*pose; break;
                case Method: r.Roll += .95f*pose; r.Yaw += .42f*pose; r.Pitch -= .30f*pose; break;
                case Stalefish: r.Roll -= .85f*pose; r.Yaw -= .50f*pose; r.Pitch -= .24f*pose; break;
            }
        }

        void GrindLean(SimKart r, float pose)
        {
            float shake = .02f*Sin(Time*47);
            switch (r.GrindKind)
            {
                case FiftyFifty: r.Roll += pose*(shake + .05f*Sin(Time*8)); break;
                case Boardslide: r.Yaw += 1.42f*pose; r.Pitch += pose*(shake + .07f*Sin(Time*7)); break;
                case SmithGrind: r.Wheelie = .34f*pose; r.Yaw -= .30f*pose; r.Roll -= pose*(.22f+shake); break;
                case Nosegrind: r.Wheelie = pose*(.46f + .05f*Sin(Time*8)); r.Roll += shake*pose; break;
            }
        }

        // One hold, then a quick move to the next, like a machine or an old game.
        static readonly float[] SignatureRise = { .7f, .8f, .12f, 1.1f, 2.5f, 1.9f, 1.3f, .8f, 1.05f, .75f, .55f, .9f };
        static float Click(float x) { float n = (float)Math.Floor(x); return n + Smooth((x-n-.62f)/.38f); }

        // The kart's half of each driver's own move. The driver's half is
        // drawn by the rig.
        void Showpiece(SimKart r, int person, float u)
        {
            float turn = Tau*Swoop(u), tuck = Sin(Pi*u), hold = Smooth(u*5)*Smooth((1-u)*5);
            // Climb only as far as there is room below an upside-down kart.
            r.Rise = Math.Min(SignatureRise[person]*(person == 4 ? tuck : hold),r.Height*.5f);
            switch (person)
            {
                case 0: r.Pitch += 2*turn; r.Roll += .3f*tuck; break;
                case 1:
                    r.Yaw += u < .58f ? .95f*Sin(u/.58f*Pi*4) : Tau*Smooth((u-.58f)/.42f);
                    r.Roll += .32f*hold*Sin(u*Pi*7+.7f);
                    r.Pitch += .25f*tuck;
                    break;
                case 2: r.Roll += Tau*Smooth(u); r.Pitch -= .26f*tuck; break;
                case 3: r.Yaw += Tau*2*Smooth(u); r.Roll += .42f*hold*Sin(u*Pi*4); r.Pitch += .2f*hold*Cos(u*Pi*4); break;
                case 4: r.Pitch -= 1.42f*hold; r.Roll += Tau*2*Smooth((u-.12f)/.76f); break;
                case 5: r.Roll += 2*turn; r.Yaw -= 2*turn; break;
                case 6:
                    float step = Math.Min(8,u*8.7f);
                    r.Yaw += Tau*.25f*Click(Math.Min(4,step));
                    r.Roll += Tau*.25f*Click(Clamp(step-4,0,4));
                    break;
                case 7:
                    r.Yaw += Tau*Smooth((u-.3f)/.6f);
                    r.Pitch -= hold*(.42f + .34f*Sin(u*Pi*6));
                    r.Roll += .62f*tuck*Smooth((u-.25f)*4);
                    break;
                case 8: r.Yaw += 3*turn; r.Roll += .22f*hold*Sin(u*Pi*9); break;
                case 9:
                    float beat = Math.Min(9,u*9.7f);
                    float lean = beat < 5 ? .66f*(((int)beat&1) == 0 ? 1 : -1)*Smooth((beat-(int)beat)*3.2f) : 0;
                    r.Roll += lean;
                    r.Pitch -= beat < 5 ? .18f*Smooth(beat) : 0;
                    if (beat >= 5) r.Roll += Tau*.25f*Click(beat-5);
                    break;
                case 10:
                    // Round and round after its own tail, faster every time.
                    float chase = Math.Min(1,u*1.07f);
                    r.Yaw += Tau*5*chase*chase;
                    r.Roll += .38f*hold;
                    r.Pitch += .12f*hold*Sin(u*Pi*10);
                    break;
                case 11:
                    // Roll over, stay there for a good wriggle, roll back up.
                    float scratch = Smooth((u-.26f)*8)*Smooth((.76f-u)*8);
                    r.Roll += Pi*(Smooth(u/.34f) + Smooth((u-.68f)/.28f)) + .30f*scratch*Sin(u*Pi*15);
                    r.Yaw += .42f*scratch*Sin(u*Pi*11);
                    break;
            }
        }
    }
}
