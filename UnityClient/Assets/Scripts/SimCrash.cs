using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        // Thrown off the wheels. Nobody steers a kart in this state.
        public bool Crashing;
        // The item that did it, or one of the crash kinds in SimRace.
        public int CrashKind { get; internal set; } = -1;
        public int CrashBounces { get; internal set; }
        // Full turns so far, in any direction.
        public int Flips { get; internal set; }
        // Repeatable noise for sparks, bolts and loose tyres.
        public int CrashSeed { get; internal set; }
        public float CrashedAt { get; internal set; } = -100;
        public float TouchedAt { get; internal set; } = -100;
        public float RecoveredAt { get; internal set; } = -100;
        public float SavedAt { get; internal set; } = -100;
        // Pressed flat under the mallet, from zero to one.
        public float Squash { get; internal set; }
        // The attitude of the tumbling body. X and Z follow its centre of
        // mass, Y stays where the tyres would be if it were level.
        public SimTurn Body { get; internal set; } = SimTurn.None;
        // The empty chassis of a driver who was thrown out turns over on its
        // own, then waits at ParkedPose.
        public SimKart Wreck { get; private set; }
        public bool WreckFlying => Wreck != null && Wreck.Crashing;
        // A shot rocks the body on its springs. Radians, on top of the road.
        public float Rock { get; internal set; }
        public float Nod { get; internal set; }
        internal float RockRate, NodRate, StaggerX, StaggerZ, RamReady = -100, KartScratch, DriverScratch;
        internal CrashState Crash;
        // Crashes and knockouts in quick succession, after the first.
        internal int InARow;
        internal float UpAgainAt = -100;

        internal SimKart StripChassis()
        {
            var w = Wreck ?? (Wreck = new SimKart());
            w.Id = Id; w.Seat = Seat; w.KartId = KartId; w.Vehicle = Vehicle; w.Setup = Setup;
            w.ClassScale = ClassScale; w.CircuitLength = CircuitLength;
            w.X = X; w.Y = Y; w.Z = Z; w.Height = Height;
            w.Yaw = Yaw; w.Pitch = Pitch; w.Roll = Roll;
            w.Heading = Heading; w.Motion = Motion; w.RoadYaw = RoadYaw; w.RoadRoll = RoadRoll;
            w.Distance = Distance; w.Lane = Lane; w.Cut = Cut; w.Exploring = Exploring;
            w.Speed = Speed; w.Reverse = Reverse; w.Travel = Travel;
            w.Crashing = false;
            return w;
        }
    }

    // One tumbling body. Velocities are metres and radians per second.
    internal struct CrashState
    {
        internal int Phase, Since, Ticks, Early, Way;
        internal bool Saved, PassedOn;
        internal uint Rng;
        internal float PushX, PushZ, Power, Old, Keep;
        internal float VX, VY, VZ, Lift;
        // In the air the body spins about one axis while its resting
        // attitude is carried across to the slope it will land on.
        internal SimTurn Base;
        internal float SpinX, SpinY, SpinZ, Rate, Angle, CarryX, CarryY, CarryZ;
        internal float Left, SpinLeft, Turned;
        // On the ground it rocks back onto its wheels on the springs.
        internal float WX, WY, WZ;
    }

    public sealed partial class SimRace
    {
        // Crashes without an item behind them. Below these are item types.
        public const int Shot = 30, Rammed = 31, Bowled = 32, PeanutLoop = 33, Knockout = 34, Burst = 35;
        public const float CrashPivot = .8f, SaveWindow = .25f, CrashShield = 1.5f;
        // Once is funny, three times in a row is not. Everyone who goes down
        // again within a few seconds of driving off is left alone for longer.
        public const float CrashAgain = 5;

        const int Flattened = 0, Skating = 1, Flying = 2, OnRoof = 3, Settling = 4;
        const float CrashGravity = 30, HighestPop = 18.6f;
        // Two seconds and a bit from the hit until the wheels are the
        // driver's again, whatever the kart meets on the way.
        const int CrashLimit = 128;

        const int Away = 0, Forwards = 1, Sideways = 2, Around = 3, Backwards = 4, Coin = 5;

        // What a hit does to an average kart: how hard it goes up, which way
        // it turns over and how often, how far it slides across the road and
        // how untidy the whole thing is.
        struct Toss
        {
            internal float Up, Side, Wild;
            internal int Style, Turns, More;
            internal Toss(float up, int style, int turns, int more, float side, float wild)
            { Up = up; Style = style; Turns = turns; More = more; Side = side; Wild = wild; }
        }

        static Toss TossFor(int kind)
        {
            switch (kind)
            {
                case 0: return new Toss(8.8f,Away,1,1,2.6f,.35f);
                case 1: return new Toss(7.8f,Sideways,1,2,2.8f,.15f);
                case 2: return new Toss(9.2f,Sideways,1,1,4.2f,.3f);
                case 4: return new Toss(9.4f,Forwards,1,1,1.4f,.3f);
                case 6: return new Toss(9.8f,Away,1,1,2.4f,.8f);
                case 7: return new Toss(7.6f,Forwards,1,1,1.7f,.5f);
                case 8: return new Toss(11.8f,Around,2,2,4.6f,.5f);
                case 11: return new Toss(8.6f,Away,1,1,2.6f,.55f);
                case 12: return new Toss(11.4f,Backwards,1,2,1.2f,.25f);
                case Mallet: return new Toss(13.6f,Coin,2,3,1f,.16f);
                case Splash: return new Toss(13f,Away,1,2,4.2f,.3f);
                case Chaser: return new Toss(HighestPop,Around,3,3,1.2f,.2f);
                case Barrel: return new Toss(14.4f,Forwards,2,2,1.2f,.12f);
                case Puddle: return new Toss(9.8f,Sideways,2,2,3.4f,.16f);
                case Shot: return new Toss(9f,Away,1,1,2.6f,.4f);
                case Rammed: return new Toss(7.8f,Away,1,1,3.2f,.25f);
                case Bowled: return new Toss(7.6f,Away,1,1,2.6f,.4f);
                case PeanutLoop: return new Toss(12f,Backwards,1,1,.3f,.04f);
                case Knockout: return new Toss(16.8f,Away,2,3,3.2f,.3f);
                case Burst: return new Toss(10.8f,Away,1,2,3.6f,.3f);
                case DeerBump: return new Toss(8.4f,Sideways,1,1,3f,.3f);
                default: return new Toss(7.4f,Away,1,1,2f,.4f);
            }
        }

        static float Chance(ref CrashState c)
        {
            c.Rng = Next(c.Rng);
            return (c.Rng >> 8)/16777216f;
        }
        static float Spread(ref CrashState c, float size) => (2*Chance(ref c)-1)*size;

        // Off the ground it goes. The push points away from whatever hit it.
        internal bool Topple(SimKart k, int kind, float pushX, float pushZ, float power = 1)
        {
            if (k.Crashing || k.Running || k.Finished >= 0) return false;
            LoseCombo(k);
            ref var c = ref k.Crash;
            c = default(CrashState);
            unchecked
            {
                uint x = seed ^ ((uint)Tick*0x9e3779b9u) ^ ((uint)(k.Seat*31+kind+1)*0xb5297a4du);
                x = (x^(x>>16))*0x85ebca6bu;
                c.Rng = x^(x>>13);
            }
            float push = (float)Math.Sqrt(pushX*pushX+pushZ*pushZ);
            if (push < .01f)
            {
                float any = Tau*Chance(ref c);
                pushX = Sin(any); pushZ = Cos(any); push = 1;
            }
            c.PushX = pushX/push; c.PushZ = pushZ/push;
            c.Power = power;
            c.Old = k.GroundSpeed;
            c.Way = k.Exploring ? 1 : Way(k);
            c.VX = Sin(k.Motion)*c.Old; c.VZ = Cos(k.Motion)*c.Old;
            k.CrashKind = kind;
            k.CrashedAt = Time;
            k.TouchedAt = k.SavedAt = -100;
            k.CrashSeed = (int)(c.Rng >> 4);
            k.CrashBounces = k.Flips = 0;
            k.Crashing = true;
            k.Squash = 0;
            k.Body = SimTurn.Pose(k.Yaw,k.Pitch,k.Roll);
            c.Base = k.Body;
            // A kart can be caught in the middle of anything.
            k.Boosts.Clear();
            k.Boost = k.Turbo = k.Charge = k.Draft = k.Grind = 0;
            k.Slide = k.Level = k.JumpTicks = k.JumpLevel = k.SideHop = 0;
            k.OwnSlide = k.SlideReady = k.Hopping = k.Braking = k.Rail = k.OnRamp = false;
            k.Turn = k.SteerRate = k.Shove = k.DriftYaw = k.ResetTimer = 0;
            k.Rock = k.RockRate = k.Nod = k.NodRate = 0;
            k.Hit = Time+2*Dt;
            k.Air = 1;
            if (kind == Mallet) { c.Phase = Flattened; k.Squash = 1; }
            else if ((kind == Puddle || kind == 1) && c.Old > 5) StartSkate(k);
            else Launch(k);
            return true;
        }

        void Launch(SimKart k)
        {
            ref var c = ref k.Crash;
            var toss = TossFor(k.CrashKind);
            float weight = Weight(k.Vehicle);
            // A heavy kart stays low and a floaty one sails.
            float lift = Clamp((float)Math.Sqrt(Hang(k.Vehicle)/weight),.86f,1.14f);
            float up = toss.Up*(.93f+.14f*Chance(ref c))*(.7f+.3f*c.Power)*lift;
            up = Math.Min(up,HighestPop);
            float tx = Sin(k.Motion), tz = Cos(k.Motion);
            float side = c.PushX*Cos(k.RoadYaw)-c.PushZ*Sin(k.RoadYaw);
            // Dead ahead or behind still picks a side.
            if (Math.Abs(side) < .3f) side = (Chance(ref c) < .5f ? -1 : 1)*(.35f+.3f*Chance(ref c));
            float along = c.PushX*tx+c.PushZ*tz;
            c.Keep = (k.CrashKind == Knockout ? .26f : .54f)+.14f*Chance(ref c)+.07f*Math.Min(0,along);
            float time = Aim(k,ref up,c.Old*c.Keep,side*toss.Side*(.75f+.5f*Chance(ref c))/weight,out var spot);

            // Rolling along the ground in some direction turns the body
            // about the axis across it.
            float x = c.PushX, y = 0, z = c.PushZ;
            switch (toss.Style)
            {
                case Forwards: x = tz; z = -tx; break;
                case Backwards: x = -tz; z = tx; break;
                case Sideways: x = -Math.Sign(side)*tx; z = -Math.Sign(side)*tz; break;
                case Around: x = z = 0; y = side < 0 ? -1 : 1; break;
                case Coin:
                    float edge = Tau*Chance(ref c);
                    x = Sin(edge); z = Cos(edge);
                    break;
                default: x = c.PushZ; z = -c.PushX; break;
            }
            x += Spread(ref c,toss.Wild); y += Spread(ref c,toss.Wild); z += Spread(ref c,toss.Wild);
            int turns = toss.Turns+(toss.More > toss.Turns && Chance(ref c) < .5f/weight ? toss.More-toss.Turns : 0);
            turns = Math.Max(1,Math.Min(turns,(int)(time*2.9f)));
            // Now and then a long flight ends half a turn early, on the roof.
            float half = toss.Style != Around && time > .62f && time < 1.02f && Chance(ref c) < .24f ? .5f : 0;
            if (k.CrashKind == PeanutLoop)
            {
                // The tyres stay on the outside of a loop, held by a pull
                // towards its middle. It ends as fast as it began.
                half = 0;
                float rate = Tau*turns/time, pull = Math.Min(8,.8f*c.Old*c.Keep);
                c.Lift = pull*rate;
                c.VX += tx*pull; c.VZ += tz*pull;
            }
            c.VY = up;
            c.Phase = Flying;
            c.Since = 0;
            SpinUp(k,spot,time,x,y,z,turns+half,.1f+.32f*Chance(ref c));
        }

        void SpinUp(SimKart k, SimPose spot, float time, float x, float y, float z, float turns, float lean)
        {
            ref var c = ref k.Crash;
            float length = Math.Max(.001f,(float)Math.Sqrt(x*x+y*y+z*z));
            c.SpinX = x/length; c.SpinY = y/length; c.SpinZ = z/length;
            c.Base = k.Body;
            c.Angle = 0;
            c.Left = time;
            c.SpinLeft = Math.Max(.12f,time-.05f*Chance(ref c)-(k.CrashKind == Mallet && k.CrashBounces == 0 ? .05f : 0));
            c.Rate = Tau*turns/c.SpinLeft;
            // One corner comes down first, never the same way twice.
            float around = Tau*Chance(ref c);
            var landing = SimTurn.Vector(Sin(around)*lean,Spread(ref c,.2f),Cos(around)*lean)*Resting(k,spot);
            (landing*c.Base.Inverse).Shortest(out c.CarryX,out c.CarryY,out c.CarryZ);
            c.CarryX /= c.SpinLeft; c.CarryY /= c.SpinLeft; c.CarryZ /= c.SpinLeft;
        }

        // Wheels down on this spot with the nose along the road.
        static SimTurn Resting(SimKart k, SimPose spot)
        {
            float turn = k.Reverse ? Pi : 0;
            float flip = turn == 0 ? 1 : -1;
            return SimTurn.Pose(spot.Yaw+turn,flip*spot.Pitch,flip*spot.Roll);
        }

        // Where the push and the speed that is left would carry it, kept on
        // the road and clear of water, walls, the map edge and the stripe.
        float Aim(SimKart k, ref float up, float speed, float shift, out SimPose spot)
        {
            spot = default(SimPose);
            for (int low = 0; low < 4; low++)
            {
                float guess = 2*up/CrashGravity;
                for (int i = 0; i < 9; i++)
                {
                    float share = 1-.25f*(i/2), across = i%2 == 0 ? shift : -.35f*shift, time = guess;
                    // It comes down sooner uphill and later downhill, so
                    // close in on the spot.
                    for (int pass = 0; pass < 3; pass++)
                    {
                        spot = LandingSpot(k,speed*time*share,across,i);
                        time = Airtime(up,k.Y-spot.Y);
                    }
                    // The outside of a tight bend is a long way round.
                    float far = speed*time+Math.Abs(across)+1, ax = spot.X-k.X, az = spot.Z-k.Z;
                    if (time <= 0 || ax*ax+az*az > far*far || !ClearFlight(k,spot,up,time)) continue;
                    k.Crash.VX = ax/time;
                    k.Crash.VZ = az/time;
                    return time;
                }
                up *= .74f;
            }
            // Nowhere to go. Turn over on the spot, where the kart stood.
            spot = LandingSpot(k,0,0,-1);
            k.Crash.VX = k.Crash.VZ = 0;
            return Math.Max(.2f,Airtime(up,k.Y-spot.Y));
        }

        static float Airtime(float up, float drop)
        {
            float root = up*up+2*CrashGravity*drop;
            return root < 0 ? 0 : (up+(float)Math.Sqrt(root))/CrashGravity;
        }

        SimPose LandingSpot(SimKart k, float reach, float shift, int attempt)
        {
            ref var c = ref k.Crash;
            if (k.Exploring)
            {
                // Off the road only the ground itself matters. Fan out from
                // the way it was going.
                float yaw = Bearing(c.VX,c.VZ);
                if (c.VX*c.VX+c.VZ*c.VZ < .5f) yaw = k.Motion;
                float fan = attempt < 2 ? 0 : (attempt%2 == 0 ? .5f : -.5f)*(attempt/2);
                float x = k.X+Sin(yaw+fan)*reach+Cos(yaw)*shift, z = k.Z+Cos(yaw+fan)*reach-Sin(yaw)*shift;
                if (attempt < 0) { x = k.X; z = k.Z; }
                return TerrainPose(x,z,yaw,Level(k));
            }
            int cut = k.Cut;
            float ratio = Ratio(cut), d = k.Distance+c.Way*ratio*HoldBack(k,reach), lane = attempt < 0 ? k.Lane : k.Lane+shift;
            if (cut >= 0)
            {
                SimCut branch = Track.Cuts[cut];
                float over = c.Way > 0 ? (d-branch.End)/ratio : (branch.Start-d)/ratio;
                if (over > -1.5f)
                {
                    cut = -1;
                    d = (c.Way > 0 ? branch.End : branch.Start)+c.Way*Math.Max(0,over);
                    lane += branch.Lane;
                }
            }
            if (attempt >= 0)
            {
                float edge = cut < 0 ? Pavement-2.4f : CutPavement-1.7f;
                lane = Clamp(lane,-edge,edge);
                if (cut < 0) lane = BesideRamps(d,lane,edge);
            }
            var spot = Sample(d,lane,cut);
            if (c.Way < 0) { spot.Yaw = Angle(spot.Yaw+Pi); spot.Pitch = -spot.Pitch; spot.Roll = -spot.Roll; }
            return spot;
        }

        // A kart never comes down through the slope of a ramp or on a rail.
        float BesideRamps(float d, float lane, float edge)
        {
            float station = Wrap(d);
            foreach (var pad in Track.Pads)
            {
                if (pad.Type == 0 || station < pad.D-2.5f || station > pad.D+Math.Max(7,pad.Size)+3 ||
                    Math.Abs(lane-pad.X) > 3) continue;
                float left = pad.X-3.2f, right = pad.X+3.2f;
                lane = right > edge || (left >= -edge && lane < pad.X) ? left : right;
            }
            return lane;
        }

        // Metres a flight may carry a kart along its road. Laps, hoops and
        // stations have to be driven through, so the throw stops short.
        float HoldBack(SimKart k, float reach)
        {
            if (k.Exploring || k.Cut >= 0) return Math.Max(0,reach);
            float d = k.Distance;
            if (k.Crash.Way < 0) return Math.Max(0,d > 0 ? Math.Min(reach,d-3) : reach);
            reach = Math.Min(reach,(d < 0 ? -d : Length-d)-3);
            foreach (var station in Stations)
            {
                float gap = station.D-d;
                if (gap > 0) reach = Math.Min(reach,gap-(station.Type == SimStation.Ramp ? 26 : 2));
            }
            return Math.Max(0,reach);
        }

        // Only a drive or a walk over the line is timed, so it holds a
        // tumbling kart, on the grass as well.
        bool OverStripe(float x, float z, float toX, float toZ)
        {
            var flag = Sample(0);
            float before = (x-flag.X)*flag.DX+(z-flag.Z)*flag.DZ, after = (toX-flag.X)*flag.DX+(toZ-flag.Z)*flag.DZ;
            if (before < 0 == after < 0) return false;
            return Math.Abs((toX-flag.X)*flag.DZ-(toZ-flag.Z)*flag.DX) < FinishReach;
        }

        bool ClearFlight(SimKart k, SimPose spot, float up, float time)
        {
            if (k.Exploring && OverStripe(k.X,k.Z,spot.X,spot.Z)) return false;
            for (int i = 1; i <= 8; i++)
            {
                float t = i/8f, s = t*time;
                float x = k.X+(spot.X-k.X)*t, z = k.Z+(spot.Z-k.Z)*t;
                if (!OnMap(x,z) || !DryLand(x,z)) return false;
                float y = k.Y+up*s-.5f*CrashGravity*s*s;
                if (SolidAt(x,y,z,1.15f)) return false;
                // Any bounce has to find open ground too.
                if (i >= 4 && SolidAt(x,k.Y+(spot.Y-k.Y)*t,z,1.15f)) return false;
            }
            return true;
        }

        void StartSkate(SimKart k)
        {
            // The back steps out on the wet paint until the tyres bite.
            ref var c = ref k.Crash;
            c.Phase = Skating;
            float side = c.PushX*Cos(k.RoadYaw)-c.PushZ*Sin(k.RoadYaw);
            c.WY = (side < 0 ? -1 : 1)*(7.2f+2*Chance(ref c));
        }

        internal void Tumble(SimKart k, int bits)
        {
            ref var c = ref k.Crash;
            c.Ticks++;
            c.Since++;
            k.Hit = Time+2*Dt;
            WatchSave(k,bits);
            SimPose ground;
            float gx, gz, depth;
            switch (c.Phase)
            {
                case Flattened:
                    c.VX *= .955f; c.VZ *= .955f;
                    ground = CarryOn(k,out gx,out gz);
                    k.Y = ground.Y;
                    if (c.Since == 10) Launch(k);
                    break;
                case Skating:
                    c.VX *= .99f; c.VZ *= .99f;
                    ground = CarryOn(k,out gx,out gz);
                    k.Y = ground.Y;
                    // Lean into it as the tyres start to catch.
                    float catching = Smooth((c.Since-5)/11f);
                    k.Body = (SimTurn.Vector(0,c.WY*Dt,0)*k.Body).Unit();
                    k.Body = (SimTurn.Vector(-Math.Sign(c.WY)*Sin(k.Motion)*catching*.05f,0,
                        -Math.Sign(c.WY)*Cos(k.Motion)*catching*.05f)*k.Body).Unit();
                    k.Y += Math.Max(0,Reach(k,ground,gx,gz,out _,out _,out _));
                    if (c.Since == 16)
                    {
                        c.PushX = Math.Sign(c.WY)*Cos(k.RoadYaw);
                        c.PushZ = -Math.Sign(c.WY)*Sin(k.RoadYaw);
                        c.WY = 0;
                        Launch(k);
                    }
                    break;
                case Flying:
                    float vy = c.VY;
                    c.VY -= CrashGravity*Dt;
                    if (c.Lift != 0 && c.SpinLeft > 0)
                    {
                        k.Body.Turn(0,1,0,out float ux,out float uy,out float uz);
                        c.VX += ux*c.Lift*Dt; c.VY += uy*c.Lift*Dt; c.VZ += uz*c.Lift*Dt;
                    }
                    float under = k.Y;
                    k.Y += (vy+c.VY)*.5f*Dt;
                    // Awnings and arches are hard from below too.
                    if (c.VY > 0 && SolidAt(k.X,k.Y,k.Z,1.02f) && !SolidAt(k.X,under,k.Z,1.02f))
                    {
                        k.Y = under;
                        Thump(k,c.VY);
                        k.BumpedAt = Time;
                        c.VY *= -.2f;
                    }
                    // Flat off the ground first, like a coin off a thumb.
                    if (c.SpinLeft > 0 && (k.CrashKind != Mallet || k.CrashBounces > 0 || c.Since > 3))
                    {
                        float step = Math.Min(Dt,c.SpinLeft);
                        c.Angle += c.Rate*step;
                        c.Turned += c.Rate*step;
                        c.Base = (SimTurn.Vector(c.CarryX*step,c.CarryY*step,c.CarryZ*step)*c.Base).Unit();
                        c.SpinLeft -= step;
                    }
                    c.Left -= Dt;
                    k.Body = (SimTurn.Vector(c.SpinX*c.Angle,c.SpinY*c.Angle,c.SpinZ*c.Angle)*c.Base).Unit();
                    ground = CarryOn(k,out gx,out gz);
                    if (k.Ceiling > 0 && k.Y-ground.Y > k.Ceiling)
                    {
                        k.Y = ground.Y+k.Ceiling;
                        if (c.VY > 0) c.VY *= -.2f;
                    }
                    depth = Reach(k,ground,gx,gz,out float rx,out float ry,out float rz);
                    if (depth > 0)
                    {
                        k.Y += depth;
                        // Corners brush the road on the way up as well.
                        if (c.VY < 0) Impact(k,ground,gx,gz,rx,ry,rz);
                    }
                    // Over a cliff or a long hill the wheels come down first
                    // and the driver has the rest of the fall.
                    else if (c.Ticks > CrashLimit-18) StartSettle(k,0,0,0);
                    break;
                case OnRoof:
                    c.VX *= .975f; c.VZ *= .975f;
                    ground = CarryOn(k,out gx,out gz);
                    // Rock and turn on the roof, wheels in the air.
                    k.Body = (SimTurn.Vector(c.WX*Dt,c.WY*Dt,c.WZ*Dt)*k.Body).Unit();
                    k.Body.Turn(0,1,0,out float bx,out float by,out float bz);
                    c.WX += (bz*70-c.WX*7)*Dt*Math.Sign(-by);
                    c.WZ += (-bx*70-c.WZ*7)*Dt*Math.Sign(-by);
                    k.Y += Reach(k,ground,gx,gz,out _,out _,out _);
                    if (c.Since >= 12+k.CrashSeed%4 || c.Saved) KickOver(k);
                    break;
                default:
                    if (Settle(k)) { Recover(k); return; }
                    break;
            }
            Follow(k);
            if (c.Ticks >= CrashLimit) Recover(k);
        }

        // Move across the ground, off walls and past every line that has to
        // be driven. Returns the surface underneath and its slope.
        SimPose CarryOn(SimKart k, out float gx, out float gz)
        {
            ref var c = ref k.Crash;
            float dx = c.VX*Dt, dz = c.VZ*Dt, old = k.Distance;
            if (!k.Exploring)
            {
                float rx = Sin(k.RoadYaw)*c.Way, rz = Cos(k.RoadYaw)*c.Way;
                float ahead = dx*rx+dz*rz, room = HoldBack(k,ahead);
                if (ahead > room) { dx -= (ahead-room)*rx; dz -= (ahead-room)*rz; }
            }
            else if (OverStripe(k.X,k.Z,k.X+dx,k.Z+dz)) dx = dz = 0;
            if (dx*dx+dz*dz > 1e-9f)
            {
                var a = new SimPose { X = k.X, Y = k.Y, Z = k.Z };
                var b = new SimPose { X = k.X+dx, Y = k.Y, Z = k.Z+dz };
                float t = Trace(a,dx,0,dz,1.02f,1.95f,-.18f,0,0,false,out float nx,out float nz,out _);
                t = CliffContact(a,b,1.02f,0,0,t,ref nx,ref nz);
                if (t < 1)
                {
                    float into = c.VX*nx+c.VZ*nz;
                    if (into < 0) { c.VX -= 1.45f*into*nx; c.VZ -= 1.45f*into*nz; }
                    if (into < -3) Thump(k,-into);
                    t = Math.Max(0,t-.03f);
                }
                float x = k.X+dx*t, z = k.Z+dz*t;
                if (OnMap(x,z) && DryLand(x,z)) { k.X = x; k.Z = z; }
                else { c.VX *= -.3f; c.VZ *= -.3f; }
            }
            SimPose p;
            if (k.Exploring) p = TerrainPose(k.X,k.Z,k.Motion,Level(k));
            else
            {
                p = Locate(k,old);
                p.Y += CrossRise(p,k.Lane,k.Cut);
            }
            SurfaceContact(k,ref p);
            float cross = (float)Math.Tan(p.Roll);
            gx = p.Grade*p.DX+cross*p.DZ;
            gz = p.Grade*p.DZ-cross*p.DX;
            k.Height = Math.Max(0,k.Y-p.Y);
            k.RoadYaw = p.Yaw;
            k.RoadRoll = p.Roll;
            return p;
        }

        // Four tyres, two bumpers' worth of sills and the driver's cage,
        // measured from the centre of mass.
        static readonly float[] Corners = {
            .98f,-.8f,1.34f, -.98f,-.8f,1.34f, .98f,-.8f,-1.34f, -.98f,-.8f,-1.34f,
            .86f,.05f,1.5f, -.86f,.05f,1.5f, .86f,.2f,-1.5f, -.86f,.2f,-1.5f,
            .46f,1.3f,.2f, -.46f,1.3f,.2f, .46f,1.3f,-.75f, -.46f,1.3f,-.75f
        };

        // How far the lowest corner is under the road, and which it is.
        // Corners about as low share the blow.
        static float Reach(SimKart k, SimPose ground, float gx, float gz, out float rx, out float ry, out float rz)
        {
            float best = -100, weight = 0;
            rx = ry = rz = 0;
            for (int i = 0; i < Corners.Length; i += 3)
            {
                k.Body.Turn(Corners[i],Corners[i+1],Corners[i+2],out float x,out float y,out float z);
                float depth = ground.Y+gx*x+gz*z-(k.Y+CrashPivot+y);
                if (depth > best+.12f) { rx = ry = rz = weight = 0; }
                if (depth > best-.12f) { rx += x; ry += y; rz += z; weight++; }
                best = Math.Max(best,depth);
            }
            rx /= weight; ry /= weight; rz /= weight;
            return best;
        }

        static void Thump(SimKart k, float speed)
        {
            k.BumpForce = Clamp(speed/17,.2f,1);
        }

        // The corner hits the road. Bounce and grip act there, so they tip
        // the body as well as slowing it down.
        void Impact(SimKart k, SimPose ground, float gx, float gz, float rx, float ry, float rz)
        {
            ref var c = ref k.Crash;
            const float gyration = .85f, bounce = .36f, grip = .5f;
            float nl = 1/(float)Math.Sqrt(1+gx*gx+gz*gz), nx = -gx*nl, ny = nl, nz = -gz*nl;
            float wx = 0, wy = 0, wz = 0;
            if (c.SpinLeft > 0)
            {
                SimTurn.Vector(c.SpinX*c.Angle,c.SpinY*c.Angle,c.SpinZ*c.Angle)
                    .Turn(c.CarryX,c.CarryY,c.CarryZ,out wx,out wy,out wz);
                wx += c.SpinX*c.Rate; wy += c.SpinY*c.Rate; wz += c.SpinZ*c.Rate;
            }
            float px = c.VX+wy*rz-wz*ry, py = c.VY+wz*rx-wx*rz, pz = c.VZ+wx*ry-wy*rx;
            float into = px*nx+py*ny+pz*nz, fall = -c.VY;
            if (into < 0)
            {
                float ax = ry*nz-rz*ny, ay = rz*nx-rx*nz, az = rx*ny-ry*nx;
                float blow = -(1+bounce)*into/(1+(ax*ax+ay*ay+az*az)/gyration);
                Knock(ref c,ref wx,ref wy,ref wz,rx,ry,rz,nx*blow,ny*blow,nz*blow,gyration);
                float sx = px-into*nx, sy = py-into*ny, sz = pz-into*nz;
                float slip = (float)Math.Sqrt(sx*sx+sy*sy+sz*sz);
                if (slip > .01f)
                {
                    // Mostly the part that spins the body. Every scrape
                    // takes its share of the speed.
                    float drag = Math.Min(grip*blow,slip/(1+(rx*rx+ry*ry+rz*rz)/gyration))/slip;
                    float vx = c.VX, vy = c.VY, vz = c.VZ;
                    Knock(ref c,ref wx,ref wy,ref wz,rx,ry,rz,-sx*drag,-sy*drag,-sz*drag,gyration);
                    c.VX = .88f*vx+(c.VX-vx)*.1f; c.VY = vy; c.VZ = .88f*vz+(c.VZ-vz)*.1f;
                }
            }
            bool first = k.CrashBounces++ == 0;
            if (first) k.TouchedAt = Time;
            k.BumpedAt = Time;
            Thump(k,fall);
            CountFlips(k);
            c.Lift = 0;
            if (c.Saved) { StartSettle(k,wx,wy,wz); return; }

            float up = k.Body.Upright, left = (CrashLimit-c.Ticks)*Dt;
            if (up < -.3f && left > .85f)
            {
                c.Phase = OnRoof;
                c.Since = 0;
                c.WX = Clamp(wx,-3,3); c.WZ = Clamp(wz,-3,3);
                c.WY = (k.CrashSeed%2 == 0 ? 1 : -1)*(4.5f+3*Chance(ref c));
                return;
            }
            float hop = Math.Max(c.VY,.24f*fall);
            // On its side it needs the height to come round.
            if (up < .55f) hop = Math.Max(hop,up < 0 ? 6.4f : 4.4f);
            hop = Math.Min(hop,k.CrashKind == 12 ? 6.6f : 5.6f);
            if ((up < .55f || (k.CrashBounces < 3 && hop > 2)) && Airtime(hop,0) < left-.2f) Hop(k,hop,wx,wy,wz);
            else StartSettle(k,wx,wy,wz);
        }

        static void Knock(ref CrashState c, ref float wx, ref float wy, ref float wz, float rx, float ry, float rz,
            float x, float y, float z, float gyration)
        {
            c.VX += x; c.VY += y; c.VZ += z;
            wx += (ry*z-rz*y)/gyration;
            wy += (rz*x-rx*z)/gyration;
            wz += (rx*y-ry*x)/gyration;
        }

        // Another flight from the ground, with the spin the blow gave it
        // nudged so that the wheels come down first.
        void Hop(SimKart k, float up, float wx, float wy, float wz)
        {
            ref var c = ref k.Crash;
            float speed = (float)Math.Sqrt(c.VX*c.VX+c.VZ*c.VZ);
            speed = Clamp(speed,.38f*c.Old,.6f*c.Old);
            if (k.CrashKind == Knockout) speed *= .55f;
            float side = (c.VX*Cos(k.RoadYaw)-c.VZ*Sin(k.RoadYaw))*.12f;
            float time = Aim(k,ref up,speed,Clamp(side,-1.4f,1.4f),out var spot);
            c.VY = up;
            c.Phase = Flying;
            c.Since = 0;
            Respin(k,spot,time,wx,wy,wz,.12f*Chance(ref c));
        }

        void Respin(SimKart k, SimPose spot, float time, float wx, float wy, float wz, float lean)
        {
            ref var c = ref k.Crash;
            float speed = (float)Math.Sqrt(wx*wx+wy*wy+wz*wz);
            float turns = (float)Math.Round(speed*time/Tau);
            if (time < .42f || k.Body.Upright < .2f) turns = 0;
            SpinUp(k,spot,time,wx,wy,wz,Math.Min(1,turns),lean);
            if (turns > 0) return;
            // Past the half way point keep rolling the way it was going.
            float x = c.CarryX, y = c.CarryY, z = c.CarryZ;
            float angle = (float)Math.Sqrt(x*x+y*y+z*z)*c.SpinLeft;
            if (angle < 2.5f || x*wx+y*wy+z*wz >= 0) return;
            float other = -(Tau-angle)/angle;
            c.CarryX = x*other; c.CarryY = y*other; c.CarryZ = z*other;
        }

        // Upside down. One good kick and it is back on its wheels.
        void KickOver(SimKart k)
        {
            ref var c = ref k.Crash;
            k.BumpedAt = Time;
            Thump(k,7);
            float side = k.CrashSeed%3 == 0 ? 0 : k.CrashSeed%2 == 0 ? 1 : -1;
            k.Body.Turn(side == 0 ? 1 : 0,0,side,out float x,out float y,out float z);
            Hop(k,7f,x*8,y*8,z*8);
            c.Turned += Pi;
        }

        void StartSettle(SimKart k, float wx, float wy, float wz)
        {
            ref var c = ref k.Crash;
            c.Phase = Settling;
            c.Since = 0;
            c.Rate = 0;
            if (k.Height < .5f) c.VY = 0;
            float most = 7, speed = (float)Math.Sqrt(wx*wx+wy*wy+wz*wz);
            float scale = speed > most ? most/speed : 1;
            c.WX = wx*scale; c.WY = wy*scale*.5f; c.WZ = wz*scale;
        }

        // Back on the springs. The tyres pull the nose straight.
        bool Settle(SimKart k)
        {
            ref var c = ref k.Crash;
            if (k.CrashKind == Knockout) { c.VX *= .86f; c.VZ *= .86f; }
            else if (!k.Exploring)
            {
                float speed = (float)Math.Sqrt(c.VX*c.VX+c.VZ*c.VZ), yaw = k.RoadYaw+(c.Way < 0 ? Pi : 0);
                c.VX += (Sin(yaw)*speed-c.VX)*.2f; c.VZ += (Cos(yaw)*speed-c.VZ)*.2f;
            }
            var ground = CarryOn(k,out float gx,out float gz);
            if (!k.Exploring && c.Way < 0) { ground.Yaw += Pi; ground.Pitch = -ground.Pitch; ground.Roll = -ground.Roll; }
            (Resting(k,ground)*k.Body.Inverse).Shortest(out float x,out float y,out float z);
            float stiff = c.Saved ? 520 : 230, damp = c.Saved ? 40 : 21;
            c.WX += (x*stiff-c.WX*damp)*Dt; c.WY += (y*stiff-c.WY*damp)*Dt; c.WZ += (z*stiff-c.WZ*damp)*Dt;
            k.Body = (SimTurn.Vector(c.WX*Dt,c.WY*Dt,c.WZ*Dt)*k.Body).Unit();
            float depth = Reach(k,ground,gx,gz,out _,out _,out _);
            c.VY -= CrashGravity*Dt;
            if (depth > c.VY*Dt) { k.Y += depth; c.VY = 0; }
            else k.Y += c.VY*Dt;
            float off = x*x+y*y+z*z, spin = c.WX*c.WX+c.WY*c.WY+c.WZ*c.WZ;
            return (off < .004f && spin < 2.2f && (k.CrashKind != Knockout || c.VX*c.VX+c.VZ*c.VZ < 1)) || (c.Since >= 22 && k.Height < .5f);
        }

        void CountFlips(SimKart k)
        {
            k.Flips = Math.Max(k.Flips,(int)(k.Crash.Turned/Tau+.3f));
        }

        // What the views read each tick. The nose of the camera follows the
        // road, never the body.
        void Follow(SimKart k)
        {
            ref var c = ref k.Crash;
            k.Body.Angles(out k.Yaw,out k.Pitch,out k.Roll);
            float yaw = k.Exploring ? k.Motion : k.RoadYaw+(c.Way < 0 ? Pi : 0);
            k.Motion = Angle(k.Motion+Angle(yaw-k.Motion)*.12f);
            k.Heading = Angle(k.Reverse ? k.Motion+Pi : k.Motion);
            float speed = (float)Math.Sqrt(c.VX*c.VX+c.VZ*c.VZ);
            k.Speed = speed/PaceScale;
            k.Travel += k.Gait*speed*Dt;
            k.VerticalSpeed = c.VY;
            // On the ground the tyres smoke and leave marks.
            k.Air = c.Phase == Flying ? Math.Max(.001f,c.Left) : k.Height > .1f ? .001f : 0;
            k.Squash = c.Phase == Flattened ? 1 : k.Squash > .004f ? k.Squash*.84f : 0;
        }

        // Jump on the way down, or just as it lands. One press too early is
        // forgiven, hammering the button all the way is not. A corner touches
        // a little before the tyres would, so allow for that.
        void WatchSave(SimKart k, int bits)
        {
            ref var c = ref k.Crash;
            if (bits < 0 || k.CPU || c.Saved || (bits & AnyJump) == 0) return;
            bool landed = k.CrashBounces > 0;
            if (landed ? Time-k.TouchedAt > SaveWindow : c.Phase != Flying || c.Left > SaveWindow+.1f) c.Early++;
            else if (c.Early < 2)
            {
                c.Saved = true;
                k.SavedAt = Time;
                if (landed) { if (c.Phase == Flying && k.Body.Upright > .3f) StartSettle(k,0,0,0); return; }
                // Wheels first, whatever it was about to land on.
                float side = Bearing(c.VX,c.VZ);
                var spot = k.Exploring ? TerrainPose(k.X+c.VX*c.Left,k.Z+c.VZ*c.Left,side,Level(k)) :
                    LandingSpot(k,(float)Math.Sqrt(c.VX*c.VX+c.VZ*c.VZ)*c.Left,0,-1);
                Respin(k,spot,Math.Max(.05f,c.Left),c.SpinX*c.Rate,c.SpinY*c.Rate,c.SpinZ*c.Rate,0);
            }
        }

        // Some are back on their wheels before the quarter second is up. That
        // press is used up, or the kart would hop as well.
        void LateSave(SimKart k, ref int bits)
        {
            if (Time-k.TouchedAt > SaveWindow || k.SavedAt > k.CrashedAt || bits < 0 || k.CPU || k.Running ||
                (bits & AnyJump) == 0 || k.Crash.Early > 1) return;
            bits &= ~(AnyJump | 16);
            k.SavedAt = Time;
            k.Speed = Math.Max(k.Speed,.75f*k.Crash.Old/PaceScale);
            NiceSave(k);
        }

        void NiceSave(SimKart k)
        {
            Boost(k,46,.8f,2);
            Say(k,"Nice save!",1.3f);
        }

        // Seconds of peace for a driver who is back at the wheel: one and a
        // half, then three, then four and a half.
        static float Rest(SimKart k, float down, float time)
        {
            k.InARow = down-k.UpAgainAt < CrashAgain ? Math.Min(k.InARow+1,2) : 0;
            k.UpAgainAt = time;
            return CrashShield*(1+k.InARow);
        }

        void Recover(SimKart k)
        {
            ref var c = ref k.Crash;
            k.Crashing = false;
            k.Hit = k.Air = k.Height = k.VerticalSpeed = k.Squash = 0;
            k.RecoveredAt = k.Landed = Time;
            float speed = (float)Math.Sqrt(c.VX*c.VX+c.VZ*c.VZ);
            c.VX = c.VZ = 0;
            var ground = CarryOn(k,out _,out _);
            if (k.Y-ground.Y > .5f) Fall(k,ground.Y,k.Y-ground.Y);
            else { k.Height = 0; k.Y = ground.Y; }
            float keep = c.Old < .5f ? 0 : Clamp(speed/c.Old,.35f,.6f);
            if (c.Saved) keep = .75f;
            k.Speed = keep*c.Old/PaceScale;
            if (!k.Exploring) k.Motion = Angle(ground.Yaw+(c.Way < 0 ? Pi : 0));
            k.Heading = Angle(k.Reverse ? k.Motion+Pi : k.Motion);
            k.Yaw = k.Heading;
            k.Pitch = ground.Pitch; k.Roll = k.RoadRoll = ground.Roll;
            // The line the help was following stays as it was, so a crash
            // never leaves anyone running along the kerb.
            k.ResetTimer = k.BeyondShoulder = k.Tread = 0;
            k.LastStation = k.Distance;
            k.HeldX = k.X; k.HeldZ = k.Z;
            k.Offroad = !k.OnRoad;
            CountFlips(k);
            if (k.CrashKind == Knockout) return;
            k.Shield = Math.Max(k.Shield,Time+Rest(k,k.CrashedAt,Time));
            if (c.Saved) NiceSave(k);
            else if (k.Flips > 1) Say(k,(k.Flips == 2 ? "Double " : k.Flips == 3 ? "Triple " : "Mega ")+
                (TossFor(k.CrashKind).Style == Around ? "spin!" : "flip!"),1.3f);
        }

        // Someone tumbling through the pack takes one more with them, and a
        // big kart at speed bowls a little one over.
        bool Bowl(SimKart a, SimKart b)
        {
            if (!a.Crashing && !b.Crashing) return false;
            SimKart from = a.Crashing ? a : b, to = a.Crashing ? b : a;
            BowlOver(from,to);
            return true;
        }

        void BowlOver(SimKart from, SimKart to)
        {
            if (from.Crash.PassedOn || from.Crash.Since < 3 || to == from || !CanTopple(to)) return;
            float x = to.X-from.X, z = to.Z-from.Z;
            if (x*x+z*z > 2.5f*2.5f || Math.Abs(to.Y-from.Y) > 1.5f) return;
            from.Crash.PassedOn = true;
            if (!Topple(to,Bowled,x,z,.7f)) return;
            to.Crash.PassedOn = true;
            LoseCoins(to,3,x,z);
            Say(to,"Bonk!");
        }

        internal bool CanTopple(SimKart k) => !k.Running && !k.Crashing && k.Finished < 0 && k.Shield <= Time && k.Hit <= Time &&
            k.Air <= 0 && !k.Rail && !k.OnRamp && !HoopApproach(k);

        internal bool Ram(SimKart a, SimKart b)
        {
            // Let everyone get away from the crowded grid first.
            if (EngineCC == 50 || Time < 5) return false;
            if (Weight(a.Vehicle) < Weight(b.Vehicle)) { var swap = a; a = b; b = swap; }
            if (Weight(a.Vehicle) < 1.3f*Weight(b.Vehicle) || a.GroundSpeed < 14 || Time < b.RamReady || a.Air > 0 || !CanTopple(b)) return false;
            float x = b.X-a.X, z = b.Z-a.Z, gap = Math.Max(.1f,(float)Math.Sqrt(x*x+z*z));
            float closing = ((Sin(a.Motion)*a.GroundSpeed-Sin(b.Motion)*b.GroundSpeed)*x+
                (Cos(a.Motion)*a.GroundSpeed-Cos(b.Motion)*b.GroundSpeed)*z)/gap;
            if (closing < 7.5f) return false;
            b.RamReady = Time+8;
            a.Speed *= .94f;
            if (!Topple(b,Rammed,x,z,Clamp(closing/16,.4f,1))) return false;
            b.Crash.PassedOn = true;
            LoseCoins(b,3,x,z);
            Say(b,"Bonk!");
            return true;
        }

        // A hit that leaves the wheels on the road still pushes the kart
        // along the shot and rocks it on its springs.
        internal void Jolt(SimKart k, float dx, float dz, float shove)
        {
            float weight = Weight(k.Vehicle);
            float rx = Cos(k.RoadYaw), rz = -Sin(k.RoadYaw);
            float force = shove/weight, side = dx*rx+dz*rz;
            if (!k.Rail && !k.OnRamp && !HoopApproach(k)) k.Shove = Clamp(k.Shove+side*force,-13,13);
            // Along the road it only changes the speed of a rolling kart, so
            // nobody is pushed towards the flag from a standstill.
            float along = dx*Sin(k.Motion)+dz*Cos(k.Motion);
            if (k.Speed > 4 && !k.Rail) k.Speed = Clamp(k.Speed+along*force*.55f,3,Math.Max(k.Speed,k.TopSpeed));
            float bodyX = dx*Cos(k.Heading)-dz*Sin(k.Heading), bodyZ = dx*Sin(k.Heading)+dz*Cos(k.Heading);
            k.RockRate = Clamp(k.RockRate-bodyX*force*.8f,-7.5f,7.5f);
            k.NodRate = Clamp(k.NodRate+bodyZ*force*.58f,-5.5f,5.5f);
            k.BumpedAt = Time;
            k.BumpForce = Clamp(force/13,.05f,.9f);
        }

        // Runs after the driving pose for the tick is set.
        static void RockBody(SimKart k)
        {
            if (k.Rock == 0 && k.RockRate == 0 && k.Nod == 0 && k.NodRate == 0) return;
            k.RockRate -= (k.Rock*88+k.RockRate*6.2f)*Dt;
            k.NodRate -= (k.Nod*110+k.NodRate*7.5f)*Dt;
            k.Rock = Clamp(k.Rock+k.RockRate*Dt,-.62f,.62f);
            k.Nod = Clamp(k.Nod+k.NodRate*Dt,-.42f,.42f);
            if (Math.Abs(k.Rock)+Math.Abs(k.Nod) < .003f && Math.Abs(k.RockRate)+Math.Abs(k.NodRate) < .05f)
                k.Rock = k.RockRate = k.Nod = k.NodRate = 0;
            k.Roll += k.Rock;
            k.Pitch += k.Nod;
        }

        // The ground under a chassis without its driver, as a parking spot.
        void ParkWreck(SimKart k)
        {
            var w = k.Wreck;
            bool still = !w.Crashing;
            // One that stood still lands at the same point of the lap.
            if (w.Crash.Old > .5f) k.ParkedDistance = w.Distance;
            k.ParkedLane = w.Lane;
            k.ParkedCut = w.Cut;
            k.ParkedPose = new SimPose { X = w.X, Y = w.Y-w.Height, Z = w.Z, Yaw = w.Heading,
                Pitch = still ? w.Pitch : 0, Roll = still ? w.RoadRoll : 0 };
        }
    }
}
