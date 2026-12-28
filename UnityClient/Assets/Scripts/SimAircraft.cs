using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // A biplane or a gyrocopter that waits beside the road. In flight its
    // pilot's seat carries the position, so ranking, map and camera agree.
    public sealed class SimAircraft
    {
        public const int Biplane = 0, Gyrocopter = 1, MaxHP = 100, MaxFuel = 35*60, Rest = 15*60;
        public static readonly string[] Names = { "biplane", "gyrocopter" };
        public readonly int Index, Kind;
        public readonly float Distance, Lane;
        public readonly SimPose Spot;
        public int Pilot { get; internal set; } = -1;
        public int HP { get; internal set; } = MaxHP;
        // Ticks of full throttle left in the tank.
        public int Fuel { get; internal set; } = MaxFuel;
        internal float Scratch;
        // From this tick on it stands on its spot again.
        public int ReadyTick { get; internal set; }
        public int TakenTick { get; internal set; } = -1000;
        // Where the last pilot let go, for the empty machine in the view.
        public int LeftTick { get; internal set; } = -100000;
        public bool Popped { get; internal set; }
        public SimPose Left { get; internal set; }
        public float LeftSpeed { get; internal set; }
        public int ShotTick { get; internal set; } = -1000;
        public int ShotSide { get; internal set; }
        // How hot the gyrocopter's beam is, and whether it has to cool first.
        public float Heat { get; internal set; }
        public bool TooHot { get; internal set; }
        public int DropTick { get; internal set; } = -1000;
        public int HitTick { get; internal set; } = -1000;
        public int BumpTick { get; internal set; } = -1000;
        // Washable paint on the machine itself, a ring like the one on a kart.
        public readonly SimStain[] Stains = new SimStain[8];
        public int StainCount { get; internal set; }
        public string Name => Names[Kind];

        internal SimAircraft(int index, int kind, float distance, float lane, SimPose spot)
        {
            Index = index;
            Kind = kind;
            Distance = distance;
            Lane = lane;
            Spot = spot;
        }
    }

    public sealed partial class SimKart
    {
        // The machine this driver is flying, or -1. A pilot counts as out of
        // the kart, so Running stays true and the kart stays parked. Flying is
        // something else: the tumble after a paint knockout.
        public int Aircraft { get; internal set; } = -1;
        public bool Piloting => Aircraft >= 0;
        // Biplane or Gyrocopter, also while its last pilot is falling.
        public int AircraftKind { get; internal set; }
        // Under the parachute, on the way back to the kart.
        public bool Falling { get; internal set; }
        public bool Aloft => Aircraft >= 0 || Falling;
        // Take-offs in this race.
        public int Flights { get; internal set; }
        public float FellAt { get; internal set; } = -100;
        public float FallTime { get; internal set; } = 1;
        // The chin gun, relative to the nose.
        public float Turret { get; internal set; }
        public float Bank { get; internal set; }
        public int DodgeTick { get; internal set; } = -1000;
        public int DodgeSide { get; internal set; }
        public int LoopTick { get; internal set; } = -1000;
        // Someone in an aircraft is close enough to paint this driver.
        public int WarnedTick { get; internal set; } = -100000;
        public int WarnedKind { get; internal set; }
        public bool AirLocked { get; internal set; }
        internal float AirSpeed, AirTurn, AirHold, AirBase, AirStation, AirLane, AirGuide, AirMoved;
        internal float FallX, FallY, FallZ, FallLane, FallYaw;
        internal bool FallFast, Indoors;
        internal int AirBits, AirGoal = -1, AirGoalTick, EvadeTick = -1000, EvadeSide, StuckTicks;
        // The aircraft this computer driver last set off for, and in which lap.
        internal int AirTried = -1, AirTriedLap;
    }

    public sealed partial class SimRace
    {
        // Kind and pace of each course, then where its two spots are. The
        // pace is what a middling kart averages there, in dial miles an hour
        // at 100cc. The spots come from a search that keeps clear of roads,
        // water, scenery, stands and pickups. SpotClear checks them again. It
        // cannot see the trees and walls of a course that have no footprint.
        // The player finds those with --test-aircraft <folder> spots.
        struct Airfield
        {
            internal readonly int Kind, Pace;
            internal readonly float D1, Lane1, D2, Lane2;
            internal Airfield(int kind, int pace, float d1, float lane1, float d2, float lane2)
            {
                Kind = kind; Pace = pace; D1 = d1; Lane1 = lane1; D2 = d2; Lane2 = lane2;
            }
        }
        static readonly Airfield[] Airfields = {
            new Airfield(0,81, 1129,-21, 3112,-21),
            new Airfield(0,81, 591,22, 2078,31),
            new Airfield(1,78, 464,-21, 1737,21),
            new Airfield(1,82, 584,-21, 1730,21),
            new Airfield(0,81, 330,23, 2595,28),
            new Airfield(0,81, 583,23, 2295,35),
            new Airfield(1,80, 937,-30, 2310,27),
            new Airfield(-1,81, 0,0,0,0),
            new Airfield(0,80, 997,-21, 3432,-21),
            new Airfield(1,80, 623,-21, 2481,21),
            new Airfield(1,80, 444,25, 1988,-21),
            new Airfield(1,79, 331,21, 3203,21),
            new Airfield(0,80, 842,-23, 3070,35),
            new Airfield(0,80, 893,38, 2665,21),
            new Airfield(1,81, 1070,21, 3983,-21),
            new Airfield(1,81, 1119,23, 3201,-21),
            new Airfield(0,82, 1002,-21, 3496,-21),
            new Airfield(1,80, 1041,-21, 3525,21),
            new Airfield(1,82, 1097,21, 3628,-21),
            new Airfield(1,80, 974,21, 3494,21),
            new Airfield(0,77, 1133,25, 2286,27),
            new Airfield(1,79, 1084,31, 2124,21),
            new Airfield(1,71, 1115,26, 3328,27),
            new Airfield(0,75, 1736,38, 3082,21),
            new Airfield(1,74, 1362,-21, 3245,21),
            new Airfield(1,77, 1288,26, 3728,-27),
            new Airfield(0,77, 620,21, 3554,21),
        };

        // Gantries, footbridges and roofs across the road that karts never
        // touch, so they are not in the solids: first metre, last metre, then
        // the lowest and highest point above the road. Measured from the
        // course models. Every course has the banner over the finish line.
        static readonly short[][] Gantries = {
            new short[] { 0,6,5,8, 3882,3960,8,11 },
            new short[] { 0,6,5,8 },
            new short[] { 0,6,5,8, 570,576,8,10, 1332,1344,6,13 },
            new short[] { 0,6,5,8 },
            new short[] { 0,6,5,8, 2400,2436,10,12 },
            new short[] { 0,6,5,8, 480,486,6,9, 564,570,6,9, 1764,1788,9,22 },
            new short[] { 0,6,5,8, 402,414,9,13, 1434,1452,22,31, 3216,3228,9,13 },
            new short[] { 0,6,5,8 },
            new short[] { 0,6,5,8, 1380,1392,7,15, 1668,1692,20,27, 2562,2574,12,16, 2604,2616,12,16, 2646,2658,12,16,
                2688,2700,12,16, 2730,2742,12,16, 2772,2790,12,16, 2814,2832,12,16, 2856,2874,12,16 },
            new short[] { 0,6,5,8 },
            new short[] { 0,6,5,8, 1104,1110,8,11, 1254,1266,8,11 },
            new short[] { 0,6,5,8, 72,90,13,23, 3204,3216,6,8 },
            new short[] { 0,6,5,8 },
            new short[] { 0,6,5,8 },
            new short[] { 0,6,5,8, 366,390,13,49, 792,816,35,49, 3348,3366,16,46, 3762,3780,16,46, 4098,4110,25,34 },
            new short[] { 0,6,5,8, 270,294,14,41, 390,414,14,41 },
            new short[] { 0,6,5,8 },
            new short[] { 0,6,5,8, 456,474,18,60, 1344,1362,18,60 },
            new short[] { 0,6,5,8, 66,174,14,15, 348,396,13,37, 4536,4608,11,24, 5076,5184,14,15 },
            new short[] { 0,6,5,8 },
            new short[] { 0,6,5,11, 84,90,7,9, 486,492,7,9, 1272,1278,7,9, 1824,1830,7,9, 2334,2340,7,9, 2604,2616,11,13,
                2634,2640,11,13, 2760,2766,7,9, 3084,3090,7,9, 3108,3114,7,9, 3240,3246,7,9, 3306,3318,7,13 },
            new short[] { 0,6,5,12, 2808,2818,8,11 },
            new short[] { 0,6,5,8, 24,30,4,9, 1938,2436,10,20, 2790,2796,32,36, 3144,3156,7,11, 3696,3702,7,10 },
            new short[] { 0,6,5,8, 24,30,4,9, 1014,1026,7,11, 2658,2664,7,11, 4404,4416,7,11, 5376,5388,28,34 },
            new short[] { 0,6,5,8, 24,30,4,9, 84,132,38,59, 936,948,6,10, 960,966,6,10, 984,990,6,10, 1002,1014,6,10,
                1152,1164,7,18, 2580,2592,7,18, 2688,2700,6,10, 2712,2718,6,10, 2736,2742,6,10, 2754,2766,6,10,
                2778,2784,6,10, 3408,3414,6,10, 3426,3438,6,10, 3450,3456,6,10, 3474,3480,6,10, 3492,3504,6,10,
                3714,3732,7,18, 3840,3852,6,10, 3864,3870,6,10, 3888,3894,6,10, 3906,3918,6,10, 3930,3936,6,10,
                4086,4092,6,10, 4110,4116,6,10, 4128,4140,6,10, 4152,4158,6,10, 4878,4890,7,18, 5304,5352,38,59 },
            new short[] { 0,6,5,8, 24,30,4,9, 1542,1554,8,13, 1956,1968,7,11, 3174,3186,7,11 },
            new short[] { 0,6,5,8, 24,30,4,9 },
        };

        public const float FlightLow = 2.5f, FlightHigh = 40;
        // The held foot-jump bit is free in flight. A small stick tilt uses
        // it for fine altitude control without taking bits from turret aim.
        public const int FineLiftBit = 1 << 16;
        // Progress only counts this close to the road.
        public const float FlightCorridor = 45;
        const float FlightLeash = 105, FinishRun = 350, WingRadius = 2.3f, BoardAircraftRange = 7.5f;
        public const int BarrelTicks = 34, LoopTicks = 74, BalloonTicks = 150;
        // Height over the wheels, nose to nose with the models.
        static readonly float[] Tall = { 4.2f, 4.7f };
        // Right, up and forward of the wheels: two guns, or one under the chin.
        static readonly float[] MuzzleX = { 2.45f, 0 }, MuzzleY = { 1.06f, .58f }, MuzzleZ = { 2.5f, 2.9f };
        // Share of a middling kart's average pace.
        static readonly float[] FlightPace = { .95f, .85f };

        public SimAircraft[] Aircraft { get; private set; } = Array.Empty<SimAircraft>();
        public bool AircraftReady(SimAircraft a) => a.Pilot < 0 && Tick >= a.ReadyTick;
        int nextRaid;

        // --- Parking spots -------------------------------------------------

        void BuildAircraft()
        {
            if (Trial || Track.Terrain == null || Track.Id < 0 || Track.Id >= Airfields.Length) return;
            var field = Airfields[Track.Id];
            if (field.Kind < 0) return;
            Aircraft = new SimAircraft[2];
            for (int i = 0; i < 2; i++)
            {
                float d = i == 0 ? field.D1 : field.D2, lane = i == 0 ? field.Lane1 : field.Lane2;
                Aircraft[i] = FindSpot(i,field.Kind,d,lane);
            }
            nextRaid = 180+60*20;
        }

        // Start from the chosen place. If the course has changed since, take
        // the nearest one that is still clear.
        SimAircraft FindSpot(int index, int kind, float d, float lane)
        {
            for (int i = 0; i <= 80; i++)
                for (int j = 0; j < 12; j++)
                {
                    float at = d + (i%2 == 0 ? 1 : -1)*((i+1)/2)*6;
                    float side = (j%2 == 0 ? 1 : -1)*(lane+(j/2)*2.5f*Math.Sign(lane));
                    if (SpotClear(at,side,kind,out var spot)) return new SimAircraft(index,kind,at,side,spot);
                }
            throw new InvalidOperationException("No room for an aircraft on course "+Track.Id);
        }

        static readonly float[] SpotViews = { 60,30,8 };
        internal static float FieldWidth(int kind) => kind == SimAircraft.Biplane ? 4.9f : 5.1f;
        internal static float FieldLength(int kind) => kind == SimAircraft.Biplane ? 11 : 5.1f;

        // Room for the strip or the pad, level enough to stand on, in sight of
        // the road, with an open path on foot and an open sky to take off.
        internal bool SpotClear(float d, float lane, int kind, out SimPose spot)
        {
            var end = Sample(d,lane);
            spot = TerrainPose(end.X,end.Z,end.Yaw,end.Y);
            if (d < 90 || d > Length-90 || Math.Abs(spot.Y-Sample(d).Y) > 4) return false;
            float sx = Sin(spot.Yaw), sz = Cos(spot.Yaw), wide = FieldWidth(kind), half = FieldLength(kind);
            for (int i = -2; i <= 2; i++)
                for (int j = -4; j <= 4; j++)
                {
                    float u = wide*i/2, v = half*j/4;
                    float x = spot.X+sz*u+sx*v, z = spot.Z-sx*u+sz*v;
                    if (!DryLand(x,z) || RoadEdge(At(x,z),x,z,out _) < .8f) return false;
                    float y = FlightGround(x,z,spot.Y), flat = spot.Y+spot.Grade*v+(float)Math.Tan(spot.Roll)*u;
                    if (Math.Abs(y-flat) > .55f || Math.Abs(y-spot.Y) > 1.5f) return false;
                    if (SolidAt(x,y,z,1.2f) || SolidAt(x,y+3,z,1.2f)) return false;
                }
            float clear = half+3;
            if (Nearest(GunPickups,spot.X,spot.Z) < clear*clear || Nearest(PrizeBoxes,spot.X,spot.Z) < clear*clear) return false;
            foreach (var other in Aircraft)
                if (other != null && Math.Abs(Gap(other.Distance-d)) < Length*.2f) return false;
            // Seen from the road on the way in.
            var body = new SimPose { X=spot.X, Y=spot.Y+2.2f, Z=spot.Z };
            foreach (float back in SpotViews)
            {
                var eye = Sample(d-back);
                eye.Y += 2.4f;
                if (ClearFraction(eye,body,.2f) < 1) return false;
            }
            // Walk there from the kerb.
            var start = Sample(d,Math.Sign(lane)*Pavement);
            var from = FootGround(start.X,start.Z,start.Yaw,start.Y);
            for (int i = 1; i <= 24; i++)
            {
                var p = Between(start,spot,i/24f);
                var to = FootGround(p.X,p.Z,start.Yaw,from.Y);
                if (!ClearStep(from,to)) return false;
                from = to;
            }
            // Climb out over the verge and join the road.
            body.Y = spot.Y+3;
            for (int i = 1; i <= 4; i++)
            {
                var next = Sample(d+18*i,TakeOffLane(lane,18*i));
                next.Y = Math.Max(next.Y,body.Y-3)+3+i*1.2f;
                if (ClearFraction(body,next,3) < 1) return false;
                body = next;
            }
            return true;
        }

        // On the way up it swings from its spot to the edge of the road.
        static float TakeOffLane(float lane, float ahead) =>
            lane+(Math.Sign(lane)*7-lane)*Math.Min(1,ahead/54);

        // The ground SpotClear has looked at, as circles. The view adds its
        // scenery after the spots are chosen and has to leave this empty: the
        // pad and the walk to it, and for anything tall also the view from the
        // road and the climb.
        internal List<(float X, float Z, float Radius)> Clearing(SimAircraft a, bool tall)
        {
            var list = new List<(float X, float Z, float Radius)>();
            float wide = FieldWidth(a.Kind), rest = FieldLength(a.Kind)-wide, sx = Sin(a.Spot.Yaw), sz = Cos(a.Spot.Yaw);
            for (int i = -2; i <= 2; i++) list.Add((a.Spot.X+sx*rest*i/2,a.Spot.Z+sz*rest*i/2,wide*1.42f+1.2f));
            void Line(SimPose from, float radius)
            {
                float x = a.Spot.X-from.X, z = a.Spot.Z-from.Z;
                int steps = (int)Math.Ceiling(Math.Sqrt(x*x+z*z)/3);
                for (int i = 0; i < steps; i++) list.Add((from.X+x*i/steps,from.Z+z*i/steps,radius));
            }
            Line(Sample(a.Distance,Math.Sign(a.Lane)*Pavement),2.5f);
            if (!tall) return list;
            foreach (float back in SpotViews) Line(Sample(a.Distance-back),1.2f);
            for (int ahead = 6; ahead <= 54; ahead += 6)
            {
                var p = Sample(a.Distance+ahead,TakeOffLane(a.Lane,ahead));
                list.Add((p.X,p.Z,wide+1));
                // Without steering help it goes straight on, also in a bend.
                if (ahead <= 36) list.Add((a.Spot.X+sx*ahead,a.Spot.Z+sz*ahead,wide+1));
            }
            return list;
        }

        // --- Getting in and out --------------------------------------------

        // The aircraft in reach of a driver on foot, or null. Never on the
        // last stretch: the race has to be finished in a kart.
        public SimAircraft AircraftInReach(SimKart k)
        {
            if (!k.Running || k.Flying || k.MustReturn || k.Aloft || k.Finished >= 0 || Time <= 0 ||
                (k.Lap == Laps && k.Distance > Length-2*FinishRun)) return null;
            foreach (var a in Aircraft)
            {
                float x = a.Spot.X-k.X, z = a.Spot.Z-k.Z;
                if (AircraftReady(a) && x*x+z*z < BoardAircraftRange*BoardAircraftRange && Math.Abs(a.Spot.Y-k.Y) < 3) return a;
            }
            return null;
        }

        // True when the press, or the whole tick, belongs to an aircraft.
        bool AircraftAction(SimKart k, int bits)
        {
            if (k.Falling) return true;
            if (k.Piloting)
            {
                // A second press right after getting in is a hurried thumb.
                bool leave = (bits & (BoardBit | (128 << 5))) != 0 && Tick-Aircraft[k.Aircraft].TakenTick > 45;
                if (leave) LeaveAircraft(k,"Back to your kart!");
                return true;
            }
            if (k.AirGoal >= 0) return true;
            if (((bits & BoardBit) == 0 && !k.Sliding) || (bits & (128 << 5)) != 0 || k.ReturnTick > Tick) return false;
            // Feet first works as well as the button, like into a kart.
            var a = AircraftInReach(k);
            if (a == null || ((bits & BoardBit) == 0 && !SlidesInto(k,a.Spot))) return false;
            BoardAircraft(k,a);
            return true;
        }

        internal void BoardAircraft(SimKart k, SimAircraft a)
        {
            // Whatever the feet were doing ends here, a stagger included.
            k.StopFootwork();
            k.StaggerX = k.StaggerZ = k.Rock = k.RockRate = k.Nod = k.NodRate = 0;
            a.Pilot = k.Seat;
            a.HP = SimAircraft.MaxHP;
            a.Scratch = 0;
            a.Fuel = SimAircraft.MaxFuel;
            a.TakenTick = Tick;
            a.Heat = 0;
            a.TooHot = false;
            a.ShotTick = a.DropTick = Tick;
            a.StainCount = 0;
            k.Aircraft = a.Index;
            k.AircraftKind = a.Kind;
            k.Flights++;
            k.AirGoal = -1;
            k.ReturnTick = 0;
            k.Exploring = k.ManualAim = k.MouseAim = false;
            k.Cut = -1;
            k.LockSeat = -1;
            k.Air = k.Height = k.VerticalSpeed = k.AimPitch = k.Turret = k.Bank = 0;
            k.X = a.Spot.X; k.Y = a.Spot.Y; k.Z = a.Spot.Z;
            k.Heading = k.Motion = a.Spot.Yaw;
            k.AirStation = Wrap(a.Distance);
            k.AirLane = a.Lane;
            k.AirGuide = Math.Sign(a.Lane)*9;
            k.AirBase = a.Spot.Y;
            k.AirHold = 7;
            k.AirSpeed = a.Kind == SimAircraft.Biplane ? 9 : 2;
            k.AirTurn = k.AirMoved = 0;
            k.StuckTicks = 0;
            k.DodgeTick = k.LoopTick = -1000;
            k.Travel = 0;
            Say(k,a.Kind == SimAircraft.Biplane ? "Up, up and away!" : "Chopper time!",1.6f);
        }

        // Bail out. The kart is brought to the road below and the parachute
        // does the rest, so nobody is ever more than three seconds from driving.
        void LeaveAircraft(SimKart k, string message, bool popped = false, bool fast = false)
        {
            var a = Aircraft[k.Aircraft];
            a.Pilot = -1;
            a.Popped = popped;
            a.LeftTick = Tick;
            a.ReadyTick = Tick+SimAircraft.Rest;
            a.Left = new SimPose { X=k.X, Y=k.Y, Z=k.Z, Yaw=k.Heading, Pitch=k.Pitch, Roll=k.Roll };
            a.LeftSpeed = k.AirSpeed;
            nextRaid = Math.Max(nextRaid,Tick+60*25);
            k.Aircraft = -1;
            k.Falling = true;
            k.FallFast = fast;
            k.FellAt = Time;
            k.FallTime = fast ? .9f : Clamp(.95f+k.Height/26,1.1f,2.3f);
            k.FallX = k.X; k.FallY = k.Y+2; k.FallZ = k.Z;
            k.FallYaw = k.Heading;
            k.FallLane = Clamp(Math.Abs(k.AirLane) < 14 ? k.AirLane : 0,-5,5);
            k.AirLocked = k.ManualAim = false;
            k.Exploring = false;
            var road = Sample(k.Distance,k.FallLane);
            if (SolidAt(road.X,road.Y,road.Z,1.3f)) { k.FallLane = 0; road = Sample(k.Distance); }
            k.ParkedPose = road;
            k.ParkedDistance = k.Distance;
            k.ParkedLane = k.FallLane;
            k.ParkedCut = -1;
            k.ParkedOffTrack = false;
            Say(k,message,1.6f);
        }

        void Parachute(SimKart k, int bits)
        {
            float t = Clamp((Time-k.FellAt)/k.FallTime,0,1);
            float steer = k.CPU ? 0 : (bits & 4) != 0 ? -1 : (bits & 8) != 0 ? 1 : 0;
            k.FallLane = Clamp(k.FallLane+steer*6*Dt,-6,6);
            var road = Sample(k.Distance,k.FallLane);
            float u = Smooth(t*1.1f), down = 1-(float)Math.Pow(1-t,1.45);
            float x = k.X, z = k.Z;
            k.X = k.FallX+(road.X-k.FallX)*u;
            k.Z = k.FallZ+(road.Z-k.FallZ)*u;
            float y = k.FallY+(road.Y-k.FallY)*down;
            k.VerticalSpeed = (y-k.Y)/Dt;
            k.Y = y;
            k.WalkVX = (k.X-x)/Dt; k.WalkVZ = (k.Z-z)/Dt;
            k.Height = Math.Max(0,k.Y-road.Y);
            k.Speed = 0;
            k.Heading = k.Motion = Angle(k.FallYaw+Angle(road.Yaw-k.FallYaw)*u);
            k.RoadYaw = road.Yaw;
            k.Lane = k.FallLane;
            k.ParkedPose = road;
            k.ParkedLane = k.FallLane;
            if (t < 1) return;
            bool fast = k.FallFast;
            k.Falling = false;
            k.Height = k.VerticalSpeed = 0;
            Board(k,k.FallLane);
            k.Speed = k.TopSpeed*(fast ? .94f : .62f);
            k.Shield = Math.Max(k.Shield,Time+1.5f);
            k.Landed = Time;
            if (fast) Say(k,"Back in your kart for the finish!",2);
        }

        // --- Flying ---------------------------------------------------------

        public float FlightSpeed(int kind) => Airfields[Track.Id].Pace*FlightPace[kind]*ClassSpeed(EngineCC)*PaceScale;

        float FlightGround(float x, float z, float y) => TerrainPose(x,z,0,y).Y;

        // One held direction is enough to get everywhere, so the machine looks
        // after its own height, keeps off buildings and comes back from the edge.
        void Fly(SimKart k, int bits)
        {
            var a = Aircraft[k.Aircraft];
            if (k.CPU) bits = PilotBits(k,a);
            k.AirBits = bits;
            if (--a.Fuel <= 0) { LeaveAircraft(k,"Out of fuel!"); return; }
            if (k.Lap == Laps && k.Distance >= Length-FinishRun)
            {
                LeaveAircraft(k,"Back in your kart for the finish!",false,true);
                return;
            }
            bool biplane = a.Kind == SimAircraft.Biplane;
            bool gas = (bits & GasBit) != 0, down = (bits & 2) != 0, up = !down && (bits & 16) != 0;
            float steer = (bits & 4) != 0 ? -1 : (bits & 8) != 0 ? 1 : 0;
            int pressure = (bits >> 17) & 63;
            if (pressure > 0) steer *= pressure/63f;
            bool help = k.SteeringAssist || k.CPU;
            StartDodge(k,a,bits,steer);

            // Full speed, or a pace that never stalls. A gyrocopter hovers.
            float full = FlightSpeed(a.Kind);
            float want = gas ? full : !biplane ? 0 : down ? .5f*full : .6f*full;
            want *= 1+.09f*Clamp(-k.VerticalSpeed/9,0,1);
            if (a.Fuel < 180) want *= .84f+.12f*Sin(a.Fuel*.35f);
            bool wall = k.EvadeTick > Tick;
            if (wall) want = Math.Min(want,.62f*full);
            k.AirSpeed = Ease(k.AirSpeed,want,want > k.AirSpeed ? 1.7f : wall ? 3.2f : 1.3f);
            float loop = Tick-k.LoopTick < LoopTicks ? Tau*(Tick-k.LoopTick)/LoopTicks : 0;
            float v = k.AirSpeed*(loop > 0 ? .62f+.38f*Cos(loop) : 1);

            // Climb and descend by moving the height it holds.
            float lift = (bits & FineLiftBit) != 0 ? 5.5f : 11f;
            if (up) k.AirHold += lift*Dt;
            if (down) k.AirHold -= lift*Dt;
            k.AirHold = Clamp(k.AirHold,FlightLow,FlightHigh);
            var road = Sample(k.AirStation);
            float slant = Angle(k.Heading-road.Yaw);
            if (help) k.AirGuide = Clamp(k.AirGuide+steer*19*Dt,
                Math.Min(k.AirLane-9,-6),Math.Max(k.AirLane+9,6));
            k.AirGuide = Clamp(k.AirGuide,-26,26);
            // Hands off, it settles over the middle of the road.
            if (help && steer == 0 && Math.Abs(k.AirGuide) > 6) k.AirGuide = Ease(k.AirGuide,Math.Sign(k.AirGuide)*6,.8f);

            UpdateTunnel(k,road.Y);
            LookAhead(k,a,v,slant,help,out float lowest,out float highest,out float ground,out float lead,out bool blocked);
            float rate = Course(k,v,steer,help,slant,biplane,blocked,ground);
            k.AirTurn = Ease(k.AirTurn,rate,help ? 10 : 6);
            k.Heading = k.Motion = Angle(k.Heading+k.AirTurn*Dt);

            k.AirBase = Ease(k.AirBase,lead,k.AirBase < lead ? 6 : 3);
            float goal = Math.Max(Math.Max(k.AirBase+k.AirHold,ground+FlightLow),lowest);
            if (goal > highest) goal = Math.Max(highest,ground+2.1f);
            if (k.StuckTicks > 15) goal = Math.Max(goal,k.Y+7);
            bool urgent = lowest > k.Y || highest < k.Y;
            if (loop > 0) goal = k.Y+1;
            float climb = Clamp((goal-k.Y)*3,urgent ? -19 : -13,urgent ? 24 : 13);
            // Leaving the ground takes a moment to build up.
            float age = (Tick-a.TakenTick)*Dt;
            if (age < 1.2f && !urgent) climb = Math.Min(climb,2+9*age);
            float step = (urgent ? 95 : 46)*Dt;
            k.VerticalSpeed += Clamp(climb-k.VerticalSpeed,-step,step);

            float dodge = (Tick-k.DodgeTick)/(float)BarrelTicks, slide = 0;
            if (dodge < 1) slide = k.DodgeSide*(biplane ? 13 : 8)*Sin(dodge*Pi)*Dt;
            float sx = Sin(k.Heading), sz = Cos(k.Heading), startX = k.X, startZ = k.Z;
            MoveAircraft(k,a,sx*v*Dt+sz*slide,(k.VerticalSpeed+(loop > 0 ? 19*Sin(loop) : 0))*Dt,sz*v*Dt-sx*slide,ground);
            float dx = k.X-startX, dz = k.Z-startZ, moved = (float)Math.Sqrt(dx*dx+dz*dz);
            k.WalkVX = dx/Dt; k.WalkVZ = dz/Dt;
            k.AirMoved = moved;
            k.Travel += moved;
            k.Speed = moved/(Dt*PaceScale);

            // Wedged between two things it would rather not touch: rise out
            // of there, and after three seconds call it a day.
            k.StuckTicks = v > 6 && moved < v*Dt*.3f ? k.StuckTicks+1 : Math.Max(0,k.StuckTicks-2);
            if (k.StuckTicks > 180) { LeaveAircraft(k,"Back to your kart!"); return; }
            FlightProgress(k,moved);
        }

        // How the nose turns. With help it chases a point up the road, in the
        // lane the player leans towards. Without it the stick is the turn.
        float Course(SimKart k, float v, float steer, bool help, float slant, bool biplane, bool blocked, float ground)
        {
            float sx = Sin(k.Heading), sz = Cos(k.Heading), reach = v*1.05f+14;
            // Come round before the edge of the world, or too far from the road.
            if (!OnMap(k.X+sx*reach,k.Z+sz*reach) || !OnMap(k.X+sx*reach*.5f,k.Z+sz*reach*.5f) ||
                Math.Abs(k.AirLane) > FlightLeash)
            {
                var home = Sample(k.AirStation+40);
                return Clamp(3*Angle(Bearing(home.X-k.X,home.Z-k.Z)-k.Heading),-2.5f,2.5f);
            }
            if (k.EvadeTick > Tick) return k.EvadeSide*2.5f;
            if (blocked && !help || k.StuckTicks > 20)
            {
                // Something tall is in the way. Turn towards the open side.
                float best = -1;
                int side = k.EvadeSide == 0 ? 1 : k.EvadeSide;
                for (int s = -1; s <= 1; s += 2)
                {
                    float open = 0;
                    foreach (float turn in new[] { .6f,1.2f,2 })
                    {
                        float yaw = k.Heading+s*turn;
                        var from = new SimPose { X=k.X, Y=k.Y+2, Z=k.Z };
                        var to = new SimPose { X=k.X+Sin(yaw)*reach, Y=k.Y+2, Z=k.Z+Cos(yaw)*reach };
                        open += ClearFraction(from,to,WingRadius);
                    }
                    if (open > best+.05f) { best = open; side = s; }
                }
                k.EvadeSide = side;
                k.EvadeTick = Tick+(k.StuckTicks > 20 ? 40 : 14);
                return side*2.5f;
            }
            float free = steer*(biplane ? 1.45f : 1.9f);
            if (!help) return free;
            if (blocked) k.AirGuide = Ease(k.AirGuide,Clamp(k.AirGuide,-5,5),7);
            float look = 8+.46f*v;
            var point = Sample(k.AirStation+look,k.AirGuide);
            float error = Angle(Bearing(point.X-k.X,point.Z-k.Z)-k.Heading);
            float follow = Clamp(3.6f*error,-3.3f,3.3f);
            float moving = Smooth((v-2)/9);
            return free*(1-moving)+follow*moving;
        }

        // Probe the path of the next two seconds. Report the height that
        // clears it from above or below, and whether neither will do.
        void LookAhead(SimKart k, SimAircraft a, float v, float slant, bool help, out float lowest, out float highest,
            out float ground, out float lead, out bool blocked)
        {
            lowest = float.NegativeInfinity;
            highest = float.PositiveInfinity;
            blocked = false;
            ground = lead = FlightGround(k.X,k.Z,k.Y);
            float along = Cos(slant), across = Sin(slant), roadY = Sample(k.AirStation).Y;
            for (int i = 0; i <= 8; i++)
            {
                float t = i*.25f, x, z, station = k.AirStation+v*t*along, lane = k.AirLane+v*t*across, level = roadY;
                if (help && v > 5 && along > .3f)
                {
                    lane = k.AirLane+(k.AirGuide-k.AirLane)*Math.Min(1,t*1.1f);
                    var p = Sample(station,lane);
                    x = p.X; z = p.Z; level = p.Y;
                }
                else
                {
                    float yaw = k.Heading+k.AirTurn*t*.5f;
                    x = k.X+Sin(yaw)*v*t; z = k.Z+Cos(yaw)*v*t;
                    if (Math.Abs(lane) < 20) level = Sample(station).Y;
                }
                if (k.Indoors) lane = Clamp(lane,-TunnelLane,TunnelLane);
                float floor = i == 0 ? ground : FlightGround(x,z,Math.Max(k.Y,lead));
                if (i <= 4) lead = Math.Max(lead,floor-(i > 2 ? 1 : 0));
                float at = Math.Max(k.Y,floor+1.6f);
                if (Room(a.Kind,x,z,at,station,lane,level,out float under,out float over))
                {
                    // Stay clear of a roof it is already passing over.
                    if (floor+1.6f > k.Y+15*t+2) blocked = true;
                    continue;
                }
                bool above = over-floor <= FlightHigh+14 && over-k.Y <= 17*t+4;
                bool below = under >= floor+2 && k.Y-under <= 18*t+3;
                if (below && (!above || k.Y-under < over-k.Y)) highest = Math.Min(highest,under);
                else if (above) lowest = Math.Max(lowest,over);
                else if (t < 1.3f) blocked = true;
            }
            // Between two storeys the way out is up.
            if (lowest > highest) highest = float.PositiveInfinity;
        }

        // The nearest free heights above and below y for the whole machine.
        bool Room(int kind, float x, float z, float y, float station, float lane, float road, out float under, out float over)
        {
            under = over = y;
            for (int i = 0; i < 8 && Obstacle(kind,x,z,station,lane,road,true,ref over); i++) { }
            if (over == y) return true;
            for (int i = 0; i < 8 && Obstacle(kind,x,z,station,lane,road,false,ref under); i++) { }
            return false;
        }

        bool Obstacle(int kind, float x, float z, float station, float lane, float road, bool up, ref float y)
        {
            const float radius = WingRadius+.9f, gap = .8f;
            float low = y-gap+.01f, high = y+Tall[kind]+gap-.01f, next = y;
            for (int i = CellOf(x-radius); i <= CellOf(x+radius); i++)
                for (int j = CellOf(z-radius); j <= CellOf(z+radius); j++)
                {
                    if (!blockCells.TryGetValue(Key(i,j),out var cell)) continue;
                    foreach (int n in cell)
                    {
                        Solid b = blocks[n];
                        if (b.Gone || high <= b.Bottom || low >= b.Top) continue;
                        float dx = x-b.X, dz = z-b.Z;
                        if (Math.Abs(dx*b.C-dz*b.S) > b.W+radius || Math.Abs(dx*b.S+dz*b.C) > b.D+radius) continue;
                        next = up ? Math.Max(next,b.Top+gap) : Math.Min(next,b.Bottom-gap-Tall[kind]);
                    }
                }
            if (GantryAt(station,lane,out float bottom,out float top) && high > road+bottom && low < road+top)
                next = up ? Math.Max(next,road+top+gap) : Math.Min(next,road+bottom-gap-Tall[kind]);
            if (next == y) return false;
            y = next;
            return true;
        }

        bool GantryAt(float station, float lane, out float bottom, out float top)
        {
            bottom = top = 0;
            if (Math.Abs(lane) > 17) return false;
            var gates = Gantries[Track.Id];
            for (int i = 0; i < gates.Length; i += 4)
            {
                float half = (gates[i+1]-gates[i])*.5f;
                if (Math.Abs(Gap(station-gates[i]-half)) > half+4) continue;
                // A tunnel has walls as well as a roof.
                bool tunnel = half > 100;
                if (!tunnel && Math.Abs(lane) > 15.5f) continue;
                bottom = tunnel && Math.Abs(lane) > 10.4f ? -4 : gates[i+2];
                top = gates[i+3];
                return true;
            }
            return false;
        }

        // The lowest roof over a pilot and the stretch around it, for a camera
        // that has to follow underneath. Infinite in the open.
        internal float FlightRoof(SimKart k, float behind, float ahead)
        {
            float roof = float.PositiveInfinity;
            if (Math.Abs(k.AirLane) > 17) return roof;
            for (float d = -behind; d <= ahead; d += 5)
            {
                if (!GantryAt(k.AirStation+d,0,out float bottom,out _)) continue;
                float under = Sample(k.AirStation+d).Y+bottom;
                if (under > k.Y+2) roof = Math.Min(roof,under);
            }
            return roof;
        }

        // Inside a tunnel the walls keep the machine over the road.
        const float TunnelLane = 7.6f;
        void UpdateTunnel(SimKart k, float road)
        {
            k.Indoors = GantryAt(k.AirStation,0,out float bottom,out _) && bottom == TunnelHeight(k.AirStation) &&
                k.Y+2 < road+bottom && Math.Abs(k.AirLane) < 13;
            if (k.Indoors) k.AirGuide = Clamp(k.AirGuide,-TunnelLane,TunnelLane);
        }

        float TunnelHeight(float station)
        {
            var gates = Gantries[Track.Id];
            for (int i = 0; i < gates.Length; i += 4)
                if (gates[i+1]-gates[i] > 200 && station > gates[i]-4 && station < gates[i+1]+4) return gates[i+2];
            return -1;
        }

        // Sweep the hull through the solids and keep the sideways rest of the
        // step, so a brush with a wall turns into a slide along it.
        void MoveAircraft(SimKart k, SimAircraft a, float dx, float dy, float dz, float ground)
        {
            var p = new SimPose { X=k.X, Y=k.Y, Z=k.Z };
            float hit = 0;
            for (int pass = 0; pass < 5; pass++)
            {
                float length = (float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
                if (length < .00001f) break;
                float t = Trace(p,dx,dy,dz,WingRadius,Tall[a.Kind],-.05f,0,0,false,out float nx,out float nz,out _);
                float cliff = CliffContact(p,new SimPose { X=p.X+dx, Y=p.Y, Z=p.Z+dz },WingRadius,0,0,t,ref nx,ref nz);
                if (cliff < t) t = cliff;
                float safe = t >= 1 ? 1 : Math.Max(0,t-.01f/length);
                p.X += dx*safe; p.Y += dy*safe; p.Z += dz*safe;
                if (t >= 1) break;
                dx *= 1-t; dy *= 1-t; dz *= 1-t;
                if (nx == 0 && nz == 0)
                {
                    if (k.VerticalSpeed*dy > 0) k.VerticalSpeed *= -.2f;
                    dy = 0;
                    continue;
                }
                float into = dx*nx+dz*nz;
                hit = Math.Max(hit,-into/length);
                dx -= into*nx; dz -= into*nz;
                // Turn along the wall, never into it.
                float slide = Bearing(dx,dz);
                if (dx*dx+dz*dz > .000001f && k.AirSpeed > 3) k.Heading = k.Motion = Angle(k.Heading+Clamp(Angle(slide-k.Heading)*.5f,-.2f,.2f));
                if (hit > .7f) k.VerticalSpeed = Math.Max(k.VerticalSpeed,9);
            }
            if (k.Indoors)
            {
                var road = Sample(k.AirStation);
                float lane = (p.X-road.X)*road.DZ-(p.Z-road.Z)*road.DX, over = Math.Abs(lane)-TunnelLane-1;
                if (over > 0)
                {
                    float back = Math.Sign(lane)*Math.Min(over,14*Dt);
                    p.X -= road.DZ*back; p.Z += road.DX*back;
                    k.Heading = k.Motion = Angle(k.Heading+Clamp(Angle(road.Yaw-Math.Sign(lane)*.08f-k.Heading),-.12f,.12f));
                }
            }
            // Never leave the world, and never dive under a hillside.
            float floor = FlightGround(p.X,p.Z,p.Y);
            if (!OnMap(p.X,p.Z) || floor > p.Y+1.6f)
            {
                if (floor > p.Y+1.6f) { hit = 1; k.VerticalSpeed = Math.Max(k.VerticalSpeed,12); }
                p.X = k.X; p.Z = k.Z;
                p.Y = Math.Max(p.Y,k.Y+k.VerticalSpeed*Dt);
                floor = ground;
                k.AirSpeed *= .97f;
            }
            float least = floor+(Tick-a.TakenTick < 40 ? 0 : 1.2f);
            if (p.Y < least)
            {
                if (k.VerticalSpeed < -6) hit = Math.Max(hit,.3f);
                // Never let the climb-rate limit leave us inside rising ground.
                p.Y = Math.Max(floor,Math.Min(least,p.Y+14*Dt));
                k.VerticalSpeed = Math.Max(k.VerticalSpeed,0);
            }
            k.X = p.X; k.Y = p.Y; k.Z = p.Z;
            k.Height = Math.Max(0,p.Y-floor);
            if (hit <= .12f || Tick-a.BumpTick < 30) return;
            // A little scuff. Only paint can bring a machine down.
            a.BumpTick = Tick;
            a.HP = Math.Max(5,a.HP-(int)(3+6*hit));
            k.BumpedAt = Time;
            k.BumpForce = Clamp(hit,.2f,1);
            k.AirSpeed *= 1-.35f*hit;
        }

        // --- Progress --------------------------------------------------------

        // Follow the road below from the last station outwards, so the far
        // side of a hairpin cannot claim a pilot. Only when that stretch is
        // out of reach does a nearer piece of road take over.
        void FlightStation(SimKart k)
        {
            var line = lines[0];
            float local = Wrap(k.AirStation), best = float.MaxValue, along = local;
            int center = (int)(local/line.Step);
            for (int n = center-5; n <= center+5; n++)
            {
                int j = (n+line.Count)%line.Count;
                float d2 = SegmentDistance(new Edge { Line=0, Start=j },k.X,k.Z,out float d,out _,out _);
                if (d2 >= best) continue;
                best = d2;
                along = d;
            }
            if (best > 26*26)
            {
                var cell = At(k.X,k.Z);
                float nearest = 16*16;
                if (cell != null) foreach (var edge in cell.Roads)
                {
                    if (edge.Line != 0) continue;
                    float d2 = SegmentDistance(edge,k.X,k.Z,out float d,out _,out _);
                    if (d2 >= nearest) continue;
                    nearest = d2;
                    along = d;
                }
            }
            k.AirStation = Wrap(along);
            var road = Sample(k.AirStation);
            k.AirLane = (k.X-road.X)*road.DZ-(k.Z-road.Z)*road.DX;
            k.RoadYaw = road.Yaw;
        }

        // Earned distance runs after the machine, never faster than it flies.
        // Cutting a corner gains nothing: the missing road is still counted
        // out at flying speed before the pilot gets any further.
        void FlightProgress(SimKart k, float moved)
        {
            FlightStation(k);
            k.Lane = k.GuideLane = k.AirLane;
            float old = k.Distance, ahead = Gap(k.AirStation-Wrap(old));
            if (Math.Abs(k.AirLane) > FlightCorridor || ahead <= 0 || ahead > Length*.42f) return;
            float gain = Math.Min(ahead,moved*1.03f);
            k.Distance = old+gain;
            if (old < Length && k.Distance >= Length)
            {
                float after = k.Distance-Length, crossing = Math.Max(0,Time-Dt*after/Math.Max(.001f,gain));
                if (crossing > Deadline || k.Lap >= Laps) { k.Distance = Length-.001f; return; }
                NextLap(k,crossing,after);
                return;
            }
            if (Stations.Length != 0) UpdateStation(k,old);
        }

        // --- Tricks and the view of the hull ---------------------------------

        public bool AirDodging(SimKart k) => k.Piloting &&
            (Tick-k.DodgeTick < DodgeTicks || (Tick-k.LoopTick >= 12 && Tick-k.LoopTick < 12+DodgeTicks));

        void StartDodge(SimKart k, SimAircraft a, int bits, float steer)
        {
            int press = (bits >> 5) & 7;
            if (press == 0 || Tick-a.TakenTick < 50 || Tick-k.LoopTick < LoopTicks+50 || Tick-k.DodgeTick < BarrelTicks+18) return;
            if ((bits & (16 << 5)) != 0 && a.Kind == SimAircraft.Biplane)
            {
                // A loop needs an open sky in front of it.
                bool open = true;
                for (int i = 0; i <= 3; i++)
                    for (float high = 0; high <= 12; high += 4)
                    {
                        float x = k.X+Sin(k.Heading)*i*10, z = k.Z+Cos(k.Heading)*i*10;
                        open &= Room(a.Kind,x,z,k.Y+high,k.AirStation+i*10,k.AirLane,Sample(k.AirStation).Y,out _,out _);
                    }
                if (open)
                {
                    k.LoopTick = Tick;
                    Say(k,"Loop the loop!",1.2f);
                    return;
                }
            }
            int side = (press & 2) != 0 ? -1 : (press & 4) != 0 ? 1 : 0;
            if (side == 0) return;
            k.DodgeTick = Tick;
            k.DodgeSide = side;
            Say(k,a.Kind == SimAircraft.Biplane ? "Barrel roll!" : "Pirouette!");
        }

        // The machine leans into its turns. The camera reads Heading instead.
        void AnimateAircraft(SimKart k)
        {
            k.Yaw = k.Heading;
            if (k.Falling) { k.Roll = k.Pitch = 0; return; }
            var a = Aircraft[k.Aircraft];
            float v = Math.Max(12,k.AirSpeed);
            k.Bank = Ease(k.Bank,Clamp(k.AirTurn*(a.Kind == SimAircraft.Biplane ? .42f : .3f),-.95f,.95f),7);
            k.Roll = -k.Bank;
            k.Pitch = -.75f*(float)Math.Atan(k.VerticalSpeed/v);
            if (a.Kind == SimAircraft.Gyrocopter) k.Pitch += .13f*Clamp(k.AirSpeed/FlightSpeed(a.Kind),0,1);
            if (Tick-k.LoopTick < LoopTicks) k.Pitch -= Tau*Smooth((Tick-k.LoopTick)/(float)LoopTicks);
            float t = (Tick-k.DodgeTick)/(float)BarrelTicks;
            if (t >= 1) return;
            if (a.Kind == SimAircraft.Biplane) k.Roll -= k.DodgeSide*Tau*Smooth(t);
            else k.Yaw += k.DodgeSide*Tau*Smooth(t);
        }

        // --- Guns, balloons and damage ---------------------------------------

        public SimPose Muzzle(SimKart k, int side)
        {
            int kind = Aircraft[k.Aircraft].Kind;
            float s = Sin(k.Heading), c = Cos(k.Heading), u = MuzzleX[kind]*(side == 0 ? -1 : 1), v = MuzzleZ[kind];
            return new SimPose { X=k.X+c*u+s*v, Y=k.Y+MuzzleY[kind], Z=k.Z-s*u+c*v };
        }

        void AirFire(SimKart k)
        {
            var a = Aircraft[k.Aircraft];
            int bits = k.AirBits, gun = a.Kind == SimAircraft.Biplane ? Laser : Beam;
            bool biplane = gun == Laser;
            if (biplane) k.ManualAim = false;
            else AimTurret(k,bits);
            if ((bits & DiscardBit) != 0) DropBalloon(k,a);
            var spec = Markers[gun];
            bool trigger = (bits & (64 << 5)) != 0 && Tick-a.TakenTick > 30;
            // The biplane fires pairs of pulses. The gyrocopter sweeps one
            // steady beam until its lamp runs hot, then has to let it cool.
            if (!biplane)
            {
                if (trigger && !a.TooHot) a.Heat += Dt/BeamSeconds;
                else a.Heat = Math.Max(0,a.Heat-Dt/BeamRest);
                if (a.Heat >= 1) a.TooHot = true;
                else if (a.Heat <= .3f) a.TooHot = false;
            }
            bool fire = trigger && !(a.TooHot && !biplane) && Tick-a.ShotTick >= spec.Delay;
            if (k.CPU && !fire) return;
            // The stream meets the road well ahead of a machine in level flight.
            float yaw = k.Heading+k.Turret;
            float pitch = biplane ? .5f*(float)Math.Atan(k.VerticalSpeed/Math.Max(12,k.AirSpeed))-.085f : k.AimPitch;
            var from = Muzzle(k,a.ShotSide);
            var ball = new SimRound {
                Seat=k.Seat, Fired=Tick, From=from, At=from, Target=-1, Gun=gun, Remaining=spec.Range,
                Passed=-1, AimStation=-1, Station=-1, Slot=-1, Gentle=k.CPU,
                VX=Sin(yaw)*Cos(pitch)*spec.Speed, VZ=Cos(yaw)*Cos(pitch)*spec.Speed, VY=Sin(pitch)*spec.Speed
            };
            int target = -1;
            if (!AimBalloon(k,ref ball,spec.Speed) && !k.MouseAim)
                target = AimFromAir(k,ref ball,spec.Speed,yaw,pitch,biplane ? .19f : k.ManualAim ? .2f : 1,
                    biplane ? .62f : k.ManualAim ? .3f : 1.2f);
            if (!k.CPU)
            {
                k.PaintSight = PreviewPaint(ref ball,out int hit);
                k.AirLocked = ball.AimStation >= 0 || hit >= 0;
            }
            if (!fire) return;
            a.ShotTick = k.LastPulseTick = Tick;
            // A little scatter for everyone, a lot for a rival in the gentle class.
            float spread = biplane ? .006f : .002f;
            if (k.CPU) spread += EngineCC == 50 ? .055f : EngineCC == 200 ? .018f : .032f;
            uint state = Next(seed ^ unchecked((uint)Tick*0x9e3779b9u) ^ (uint)(k.Seat+31));
            float angle = Tau*((state >> 8)/16777216f);
            state = Next(state);
            float size = spread*spec.Speed*(float)Math.Sqrt((state >> 8)/16777216f);
            ball.VX += Cos(yaw)*Cos(angle)*size;
            ball.VZ -= Sin(yaw)*Cos(angle)*size;
            ball.VY += Sin(angle)*size;
            var end = Shine(ball);
            if (!biplane) return;
            // The other wing meets the first beam where it ended.
            from = Muzzle(k,a.ShotSide^1);
            float dx = end.X-from.X, dy = end.Y-from.Y, dz = end.Z-from.Z;
            float scale = spec.Speed/Math.Max(1,(float)Math.Sqrt(dx*dx+dy*dy+dz*dz));
            ball.From = ball.At = from;
            ball.VX = dx*scale; ball.VY = dy*scale; ball.VZ = dz*scale;
            Shine(ball);
        }

        // How long the gyrocopter's beam lasts and how long it needs to cool.
        const float BeamSeconds = 1.9f, BeamRest = 1.5f;

        // Fly a laser to its end in the tick it was fired, with the same
        // cover, dodges and balloons as paint. The round then only stays to
        // be drawn while it fades.
        SimPose Shine(SimRound ball)
        {
            var from = ball.From;
            while (ball.Ended == 0) AdvancePaint(ref ball);
            ball.From = from;
            Rounds.Add(ball);
            return ball.At;
        }

        // The same stick, mouse and automatic aim as on foot, but on a swivel.
        void AimTurret(SimKart k, int bits)
        {
            int axes = (bits >> 24) & 127;
            k.ManualAim = !k.CPU && axes != 0;
            k.MouseAim = k.ManualAim && (bits & MouseAimBit) != 0;
            if (!k.ManualAim)
            {
                k.Turret = Ease(k.Turret,0,4);
                k.AimPitch = Ease(k.AimPitch,-.12f,4);
                return;
            }
            // The jump bit climbs, so the pitch axis has whole steps only.
            float x = AimResponse(axes & 15,7), y = AimResponse((axes >> 4) << 1,6);
            k.Turret = Clamp(k.Turret+x*3.4f*Dt,-1.7f,1.7f);
            k.AimPitch = Clamp(k.AimPitch+y*1.9f*Dt,-1.15f,.45f);
        }

        // Pull a shot onto someone near the line of the barrel. Down is wide,
        // since a pilot always shoots from above.
        int AimFromAir(SimKart k, ref SimRound ball, float speed, float yaw, float pitch, float cone, float drop)
        {
            var from = ball.From;
            float best = 1.5f;
            int seat = -1;
            foreach (var other in Karts)
            {
                if (other == k || other.Finished >= 0 || other.Shield > Time || other.Hit > Time || other.Dodging || other.Falling ||
                    HoopApproach(other)) continue;
                float x = other.X-from.X, z = other.Z-from.Z, y = other.Y+1.1f-from.Y;
                float flat = (float)Math.Sqrt(x*x+z*z);
                if (flat < 1 || flat > ball.Remaining*.8f) continue;
                float side = Math.Abs(Angle(Bearing(x,z)-yaw))/(cone+2.2f/flat);
                float tilt = pitch-(float)Math.Atan2(y,flat);
                float fall = tilt > 0 ? tilt/drop : -tilt/.2f;
                if (side > 1 || fall > 1) continue;
                float score = side+.3f*fall+.5f*flat/ball.Remaining;
                var body = new SimPose { X=other.X, Y=other.Y+1.1f, Z=other.Z };
                if (score >= best || ClearFraction(from,body,PaintRadius) < 1 || !Intercept(ball,other,speed,out var to)) continue;
                x = to.X-from.X; y = to.Y-from.Y; z = to.Z-from.Z;
                float scale = speed/(float)Math.Sqrt(x*x+y*y+z*z);
                ball.VX = x*scale; ball.VY = y*scale; ball.VZ = z*scale;
                best = score;
                seat = other.Seat;
            }
            return seat;
        }

        void DropBalloon(SimKart k, SimAircraft a)
        {
            if (Tick-a.DropTick < BalloonTicks) return;
            a.DropTick = Tick;
            float fall = Math.Max(.5f,k.Height-.4f);
            Items.Add(new SimItem {
                Type=Splash, Owner=k.Seat, Dropped=true, X=k.X, Y=k.Y+.2f, Z=k.Z, Yaw=k.Heading, VY=-5,
                Life=((float)Math.Sqrt(25+50*fall)-5)/25
            });
            Say(k,"Splash away!");
        }

        // A balloon from the air also reaches people on foot and low pilots.
        // It goes over the heads of those who slide, unless it bursts close by.
        internal void SplashPeople(SimItem o, SimPose center, float radius)
        {
            foreach (var k in Karts)
            {
                if (k.Seat == o.Owner || !k.Running || k.Flying || k.Falling || k.Finished >= 0 || k.Shield > Time ||
                    !Nearby(k,o.X,o.Y,o.Z,radius) || ClearFraction(center,PulseOrigin(k)) < 1) continue;
                if (k.Dodging || (k.Sliding && !Nearby(k,o.X,o.Y,o.Z,radius*.5f)))
                {
                    if (k.EvadedTick < k.MoveTick) Evaded(k);
                    continue;
                }
                var ball = new SimRound { Seat=o.Owner, At=center, Gun=Cannon, Target=-1, Passed=-1, Gentle=Karts[o.Owner].CPU };
                Tag(ref ball,k,.5f,center);
            }
        }

        // What a blaster does to a kart would bring an aircraft down in two
        // splats. This share keeps a pilot up long enough to learn to dodge.
        const float Armour = .28f;

        bool TagAircraft(ref SimRound ball, SimKart target, float share)
        {
            if (AirDodging(target)) return false;
            var owner = Karts[ball.Seat];
            ball.Hit = true;
            ball.Target = target.Seat;
            target.TaggedAt = owner.ConfirmedAt = Time;
            owner.PaintTags++;
            var spec = Markers[ball.Gun];
            LoseCoins(target,CoinCost(ball.Gun)*.5f,ball.VX,ball.VZ);
            HurtAircraft(target,owner,ball.At,(int)Math.Ceiling(spec.Marks*share),Bite(ball.Gun)*share*Armour);
            return true;
        }

        internal void HurtAircraft(SimKart target, SimKart owner, SimPose at, int marks, float damage)
        {
            var a = Aircraft[target.Aircraft];
            float x = at.X-target.X, y = at.Y-target.Y-2, z = at.Z-target.Z, s = Sin(target.Heading), c = Cos(target.Heading);
            float side = x*c-z*s, front = x*s+z*c, length = (float)Math.Sqrt(side*side+y*y+front*front);
            if (length < .05f) { side = 0; y = 1; front = 0; length = 1; }
            a.Stains[a.StainCount++%a.Stains.Length] = new SimStain {
                Paint=owner.Id, KartId=a.Index, Time=Time, Dose=PaintCoat.Dose(marks), X=side/length, Y=y/length, Z=front/length
            };
            a.HitTick = Tick;
            a.HP = Wear(a.HP,damage,ref a.Scratch);
            if (a.HP > 0) return;
            LeaveAircraft(target,"Whoops! Parachute!",true);
            Say(owner,a.Kind == SimAircraft.Biplane ? "Biplane popped!" : "Gyrocopter popped!",1.6f);
        }

        // --- Computer pilots -------------------------------------------------

        // Now and then someone off the pace stops for an aircraft. One at a
        // time, never on the first lap, and never on the way to the flag.
        void UpdateAircraft()
        {
            if (Aircraft.Length == 0) return;
            bool busy = false;
            foreach (var k in Karts)
            {
                if (k.CPU && k.Finished < 0 && (k.Piloting || k.AirGoal >= 0)) busy = true;
                if (k.Piloting) WarnBelow(k);
            }
            if (busy || Tick < nextRaid) return;
            foreach (var k in Karts)
            {
                if (!k.CPU || k.Seat < Humans || k.Lap < 2 || k.Finished >= 0 || k.Running || k.Hit > Time || k.Air > 0 || k.Rail ||
                    k.OnRamp || k.Exploring || k.Cut >= 0 || 2*k.Place < Karts.Length) continue;
                foreach (var a in Aircraft)
                {
                    float gap = Gap(a.Distance-k.Distance);
                    if (!AircraftReady(a) || gap < 0 || gap > 4 || (k.Lap == Laps && a.Distance > Length*.5f)) continue;
                    // Look for a player to visit first. After a while any time will do.
                    if (Tick < nextRaid+60*30 && !PlayerAhead(k)) continue;
                    // Skip some chances, by the seed and the lap.
                    if (PrizeKey(k,900+k.Lap*7+a.Index)%3 == 0) continue;
                    // One try a lap. Whatever stopped it is probably still there.
                    if (k.AirTried == a.Index && k.AirTriedLap == k.Lap) continue;
                    SendToAircraft(k,a);
                    return;
                }
            }
        }

        internal void SendToAircraft(SimKart k, SimAircraft a)
        {
            Park(k);
            LeaveKart(k);
            k.AirGoal = k.AirTried = a.Index;
            k.AirTriedLap = k.Lap;
            k.AirGoalTick = Tick;
            Say(k,"On foot!");
        }

        bool PlayerAhead(SimKart k)
        {
            foreach (var other in Karts)
            {
                float gap = Gap(other.Distance-k.Distance);
                if (!other.CPU && other.Finished < 0 && gap > -90 && gap < 170) return true;
            }
            return false;
        }

        // The search for the spot has already walked this path, and the
        // scenery stays off it.
        void RunToAircraft(SimKart k)
        {
            var a = Aircraft[k.AirGoal];
            float x = a.Spot.X-k.X, z = a.Spot.Z-k.Z, left = (float)Math.Sqrt(x*x+z*z);
            if (!k.CPU || !AircraftReady(a) || Tick-k.AirGoalTick > 420)
            {
                k.AirGoal = -1;
                return;
            }
            if (left < 3.5f) { BoardAircraft(k,a); return; }
            k.RunUp = Math.Min(1,k.RunUp+Dt/RunUpTime);
            k.Sprinting = k.RunUp > .55f;
            float level = Level(k), step = Math.Min(left,(JogSpeed+(RunSpeed-JogSpeed)*k.RunUp)*Dt);
            var from = FootGround(k.X,k.Z,k.RoadYaw,level);
            var to = FootGround(k.X+x/left*step,k.Z+z/left*step,k.RoadYaw,level);
            if (!ClearStep(from,to)) { k.AirGoal = -1; return; }
            k.WalkVX = (to.X-k.X)/Dt; k.WalkVZ = (to.Z-k.Z)/Dt;
            k.X = to.X; k.Y = to.Y; k.Z = to.Z;
            k.Heading = k.Motion = Bearing(x,z);
            k.Travel += step;
            k.Speed = step/(Dt*PaceScale);
            k.Height = 0;
        }

        // A driver with this little left is safe from computer pilots.
        const int SparedHP = 25;

        // The buttons a computer pilot presses. It flies like a player with
        // steering help, swoops at whoever leads and misses plenty.
        int PilotBits(SimKart k, SimAircraft a)
        {
            SimKart prey = null;
            float best = float.MaxValue, range = 0;
            bool under = false;
            foreach (var other in Karts)
            {
                if (other == k || other.Finished >= 0 || other.Falling || other.Shield > Time) continue;
                float gap = Gap(other.Distance-k.AirStation);
                if (gap > -3 && gap < 5 && Math.Abs(other.Lane-k.AirLane) < 4 && !other.Aloft) under = true;
                if (gap < 14 || gap > 115) continue;
                if (!other.Piloting && Math.Min(other.DriverHP,other.KartHP) <= SparedHP+12) continue;
                float score = other.Place*9+gap*.2f;
                if (score >= best) continue;
                best = score;
                prey = other;
                range = gap;
            }
            int age = Tick-a.TakenTick;
            // Home before the tank is dry, on a straight piece of road.
            if (age > 60*(13+(int)(PrizeKey(k,700+k.Lap)%9)) && k.Height < 16 &&
                Math.Abs(Angle(CourseYaw(k.AirStation+45,-1)-k.RoadYaw)) < .2f)
                a.Fuel = 1;
            float lane = prey != null ? Clamp(prey.Lane,-8,8) : 6*Sin(Time*.45f+k.Seat);
            float off = lane-k.AirGuide, hold = prey != null && range > 34 ? 6.5f+2.5f*Sin(Time*.8f+k.Seat) : 10;
            int bits = GasBit;
            if (Math.Abs(off) > 1) bits |= (off < 0 ? 4 : 8) | ((int)Clamp(Math.Abs(off)*8,10,63) << 17);
            if (k.AirHold < hold-.6f) bits |= 16;
            else if (k.AirHold > hold+.6f) bits |= 2;
            // Short bursts with a pause to swing the nose round.
            int beat = (Tick+k.Seat*17)%(EngineCC == 50 ? 170 : 130);
            if (prey != null && range < 95 && age > 80 && beat < (EngineCC == 50 ? 34 : 50)) bits |= 64 << 5;
            if (under && age > 120 && PrizeKey(k,Tick/BalloonTicks+400)%2 == 0) bits |= DiscardBit;
            return bits;
        }

        // The shadow is on the road anyway. Say it once for good measure.
        void WarnBelow(SimKart pilot)
        {
            var a = Aircraft[pilot.Aircraft];
            foreach (var k in Karts)
            {
                if (k == pilot || k.CPU || k.Aloft || k.Finished >= 0 || Tick-k.WarnedTick < 9*60) continue;
                float gap = Gap(k.Distance-pilot.AirStation);
                if (gap < -6 || gap > 75 || Math.Abs(k.Lane-pilot.AirLane) > 24 || Tick-a.TakenTick < 60) continue;
                k.WarnedTick = Tick;
                k.WarnedKind = a.Kind;
            }
        }
    }
}
