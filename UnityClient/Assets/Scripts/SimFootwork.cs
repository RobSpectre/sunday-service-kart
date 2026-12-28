using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        // Full stretch, tumbling and feet first. At most one is true.
        public bool Sprinting, Rolling, Sliding;
        // The first part of a roll, when paint and items miss.
        public bool Dodging;
        // Ticks at which each move began and can be used again.
        public int MoveTick, DodgeReadyTick, SlideReadyTick;
        // When a roll or slide last let a shot go by.
        public int EvadedTick = -1;
        // A roll or slide keeps the course it started on.
        public float MoveYaw;
        // Zero at a jog, one at a full run.
        public float RunUp;
        internal float SlideSpeed, LeapX, LeapZ, RampHeight, RampRise;
        internal bool LeapHeld;
        // A press just before touchdown, or just before a refill, still counts.
        internal int NextMove, NextMoveUntil;
        // The last button that asked for a kart in the middle of a leap.
        internal int Take, TakeUntil;

        internal void StopFootwork()
        {
            Sprinting = Rolling = Sliding = Dodging = LeapHeld = false;
            RunUp = SlideSpeed = LeapX = LeapZ = RampHeight = RampRise = 0;
            WalkVX = WalkVZ = 0;
            NextMove = Take = BoardUntil = 0;
        }

        // How full the roll and slide meters are.
        public float DodgeCharge(int tick) => Refill(DodgeReadyTick-tick,SimRace.DodgeCooldown,SimRace.RollTicks);
        public float SlideCharge(int tick) => Refill(SlideReadyTick-tick,SimRace.SlideCooldown,SimRace.SlideTicks);
        // The meter empties as the move runs and then fills up again.
        static float Refill(int left,int cooldown,int move)
        {
            if (left <= 0) return 1;
            int rest = cooldown-move;
            return left > rest ? (left-rest)/(float)move*.999f : 1-left/(float)rest;
        }
    }

    public sealed partial class SimRace
    {
        // On foot only. A trick modifier without a jump is a roll. Nobody can
        // hop left and right at once, so both together are a slide.
        public const int DodgeInput = 16 << 5, SlideInput = 6 << 5;
        const int AnyJump = 7 << 5;
        // Aiming needs the charge bit for pitch. The lowest strafe bit says
        // whether jump is still down, which leaves six for the stick.
        public const int FootJumpBit = 1 << 16;

        public const float JogSpeed = 9, RunSpeed = 14, BackpedalSpeed = 10.5f;
        // A slide or leap carries the speed of the run and a little more,
        // however many of them follow each other.
        const float SlideSpeedLimit = 19, CarrySpeed = 2;
        const float RunUpTime = .5f;
        public const int RollTicks = 28, SlideTicks = 36, DodgeTicks = 21;
        public const int DodgeCooldown = 84, SlideCooldown = 60;
        const int MoveBuffer = 12;

        // A tap clears a kerb. Holding jump floats up over a parked kart.
        const float LeapSpeed = 11.3f, LeapRise = 26, LeapCut = 130, FootGravity = 38, AirSteer = 30;

        static bool Pressed(int bits, int move) => move == DodgeInput ? (bits & (23 << 5)) == DodgeInput :
            move == SlideInput ? (bits & SlideInput) == SlideInput :
            (bits & AnyJump) != 0 && (bits & SlideInput) != SlideInput;

        // The direction a player pushes, in the world. Strafing is analog.
        static float Push(SimKart k, int bits, out float x, out float z)
        {
            float forward = ((bits & 1) != 0 ? 1 : 0) - ((bits & 2) != 0 ? 1 : 0);
            float side = (bits & 4) != 0 ? -1 : (bits & 8) != 0 ? 1 : 0;
            k.Turn = side;
            int pressure = (bits >> 17) & 63;
            if (pressure > 0) side *= pressure/63f;
            float size = (float)Math.Sqrt(forward*forward+side*side), scale = 1/Math.Max(1,size);
            x = (Sin(k.Heading)*forward+Cos(k.Heading)*side)*scale;
            z = (Cos(k.Heading)*forward-Sin(k.Heading)*side)*scale;
            return Math.Min(1,size);
        }

        // One tick of legs. Returns the velocity across the ground before any
        // wall has had its say.
        void Footwork(SimKart k, int bits, out float vx, out float vz)
        {
            if (k.Crawling) { Crawl(k,bits,out vx,out vz); return; }
            Remember(k,bits,MoveBuffer);
            float push = Push(k,bits,out float x,out float z);
            if ((k.Rolling && Tick-k.MoveTick >= RollTicks) || (k.Sliding && Tick-k.MoveTick >= SlideTicks)) EndMove(k);
            if (k.NextMove != 0 && Tick <= k.NextMoveUntil) StartMove(k,x,z,push);
            else k.NextMove = 0;

            k.Sprinting = false;
            float shoes = Shoes(k);
            if (k.Air > 0)
            {
                // Keep the speed of the run-up and lean on it to steer.
                float pace = Math.Max(JogSpeed*shoes,Length2(k.LeapX,k.LeapZ));
                if (push > 0) Approach(ref k.LeapX,ref k.LeapZ,x*pace,z*pace,AirSteer*Dt);
                k.LeapHeld &= HoldsJump(k,bits);
                vx = k.LeapX;
                vz = k.LeapZ;
                return;
            }
            if (k.Rolling)
            {
                // Push off, carry over the shoulder and come up running.
                float speed = (10.4f+6*Sin(Pi*(Tick-k.MoveTick)/(RollTicks-1)))*shoes;
                k.Dodging = Tick-k.MoveTick < DodgeTicks;
                vx = Sin(k.MoveYaw)*speed;
                vz = Cos(k.MoveYaw)*speed;
                return;
            }
            if (k.Sliding)
            {
                vx = Sin(k.MoveYaw)*k.SlideSpeed;
                vz = Cos(k.MoveYaw)*k.SlideSpeed;
                return;
            }
            Stride(k,bits,push,x,z,shoes,out vx,out vz);
        }

        // Knocked out of the seat, so it's hands and knees back to the kart.
        // Forward always leads there. Tapping jump scrambles along faster.
        void Crawl(SimKart k, int bits, out float vx, out float vz)
        {
            EndMove(k);
            k.Sprinting = false;
            k.RunUp = k.NextMove = 0;
            k.Heading = k.Motion = Angle(k.Heading+Clamp(Angle(
                Bearing(k.ParkedPose.X-k.X,k.ParkedPose.Z-k.Z)-k.Heading),-4*Dt,4*Dt));
            float push = Push(k,bits,out float x,out float z);
            if (k.CPU) k.Scramble = .4f;
            else if (Pressed(bits,Moves[2]) || Pressed(bits,DodgeInput) || Pressed(bits,SlideInput)) k.Scramble = Math.Min(1,k.Scramble+.36f);
            k.Scramble = Math.Max(0,k.Scramble-1.2f*Dt);
            float pace = Tune[Knob.CrawlSpeed]*(1+1.15f*Tune[Knob.CrawlScramble]*k.Scramble);
            // Each reach of an arm pulls the body along.
            pace *= .78f+.44f*Math.Abs(Sin(k.Travel*2.1f));
            if (push <= 0) pace = 0;
            vx = x*pace;
            vz = z*pace;
        }

        // Quick shoes add to the run, or nobody could steer them. Paint
        // weighs a runner down as it does a kart.
        float Shoes(SimKart k) => (k.Sprint > Time ? 1+.6f*(k.SprintPace-1) : 1)*k.PaintDrag;

        static readonly int[] Moves = { SlideInput,DodgeInput,1 << 5 };

        void Remember(SimKart k, int bits, int ticks)
        {
            foreach (int move in Moves)
                if (Pressed(bits,move))
                {
                    k.NextMove = move;
                    k.NextMoveUntil = Tick+ticks;
                    return;
                }
        }

        // A driver who was thrown out can come down rolling, sliding or springing up.
        void PlanLanding(SimKart k, int bits)
        {
            if (bits >= 0 && !k.CPU) Remember(k,bits,2*MoveBuffer);
        }

        static bool HoldsJump(SimKart k, int bits) =>
            (bits & FootJumpBit) != 0 || (!k.ManualAim && (bits & 16) != 0);

        static float Length2(float x, float z) => (float)Math.Sqrt(x*x+z*z);

        static void Approach(ref float x, ref float z, float toX, float toZ, float step)
        {
            float dx = toX-x, dz = toZ-z, gap = Length2(dx,dz);
            float t = gap <= step ? 1 : step/gap;
            x += dx*t;
            z += dz*t;
        }

        // A jog straight away, then a full run after half a second on one
        // course. A sharp turn or a wall costs some of it.
        void Stride(SimKart k, int bits, float push, float x, float z, float shoes, out float vx, out float vz)
        {
            vx = vz = 0;
            if (push <= 0)
            {
                k.RunUp = Math.Max(0,k.RunUp-6*Dt);
                return;
            }
            float before = Length2(k.WalkVX,k.WalkVZ);
            if (before > 1) k.RunUp *= Clamp((k.WalkVX*x+k.WalkVZ*z)/(before*Length2(x,z)),0,1);
            k.RunUp = push < .7f ? Math.Max(0,k.RunUp-3*Dt) : Math.Min(1,k.RunUp+Dt/RunUpTime);
            float full = (bits & 3) == 2 ? BackpedalSpeed : RunSpeed;
            float pace = (JogSpeed+(full-JogSpeed)*k.RunUp)*shoes;
            k.Sprinting = k.RunUp > .55f && full == RunSpeed;
            vx = x*pace;
            vz = z*pace;
        }

        void StartMove(SimKart k, float x, float z, float push)
        {
            if (k.Air > 0 || k.Flying || k.Finished >= 0 || k.Hit > Time) return;
            int move = k.NextMove;
            float speed = Length2(k.WalkVX,k.WalkVZ);
            // Along the stick, or straight on for a runner with no direction.
            float yaw = push > 0 ? Bearing(x,z) : move == SlideInput && speed > 1 ? Bearing(k.WalkVX,k.WalkVZ) : k.Heading;
            if (move == DodgeInput)
            {
                if (k.Rolling || Tick < k.DodgeReadyTick) return;
                Roll(k,yaw);
            }
            else if (move == SlideInput)
            {
                if (k.Rolling || k.Sliding || Tick < k.SlideReadyTick) return;
                Skid(k,yaw,speed);
            }
            else
            {
                // A roll has to finish first. A slide springs up and away.
                if (k.Rolling) return;
                Spring(k,LeapSpeed+k.RampRise,true);
            }
        }

        void Spring(SimKart k, float rise, bool held)
        {
            EndMove(k);
            k.NextMove = 0;
            float scale = Math.Min(1,(RunSpeed*Shoes(k)+CarrySpeed)/Math.Max(1,Length2(k.WalkVX,k.WalkVZ)));
            k.LeapX = k.WalkVX*scale;
            k.LeapZ = k.WalkVZ*scale;
            k.LeapHeld = held;
            k.VerticalSpeed = rise;
            k.Hopping = true;
            k.JumpTime = Time;
            k.Air = .001f;
        }

        void Roll(SimKart k, float yaw)
        {
            EndMove(k);
            k.NextMove = 0;
            k.MoveYaw = yaw;
            k.MoveTick = Tick;
            k.DodgeReadyTick = Tick+DodgeCooldown;
            k.Rolling = k.Dodging = true;
            k.RunUp = 1;
        }

        void Skid(SimKart k, float yaw, float speed)
        {
            EndMove(k);
            k.NextMove = 0;
            k.MoveYaw = yaw;
            k.MoveTick = Tick;
            k.SlideReadyTick = Tick+SlideCooldown;
            k.Sliding = true;
            k.SlideSpeed = Clamp(speed+4.8f,14.5f,Math.Max(SlideSpeedLimit,RunSpeed*Shoes(k)+CarrySpeed));
            k.RunUp = .4f;
        }

        static void EndMove(SimKart k)
        {
            k.Rolling = k.Sliding = k.Dodging = false;
            k.SlideSpeed = 0;
        }

        // Where each ramp starts and half its width. A runner who was thrown
        // out makes no lap progress, so these go by place and not distance.
        List<(SimPose at,float half)> footRamps;
        const float RampLength = 6, RampSlope = .16f, RampStep = .45f;

        List<(SimPose at,float half)> FootRamps()
        {
            var ramps = new List<(SimPose,float)>();
            if (!Trial) foreach (var pad in Track.Pads)
                if (pad.Type != 0) ramps.Add((Sample(pad.D,pad.X),pad.Type == 2 ? 1.5f : 2.75f));
            foreach (var station in Stations)
                if (station.Type == SimStation.Ramp) ramps.Add((Sample(station.D),6.5f));
            return ramps;
        }

        // Run up a ramp from the front. The tall end is no step, so anyone
        // coming from behind passes under it.
        float RampUnder(SimPose ground, float feet)
        {
            if (footRamps == null) footRamps = FootRamps();
            foreach (var (at,half) in footRamps)
            {
                float x = ground.X-at.X, z = ground.Z-at.Z;
                if (x*x+z*z > 100 || Math.Abs(ground.Y-at.Y) > 2.5f) continue;
                float along = x*Sin(at.Yaw)+z*Cos(at.Yaw), across = x*Cos(at.Yaw)-z*Sin(at.Yaw);
                if (along < 0 || along > RampLength || Math.Abs(across) > half) continue;
                float height = along*RampSlope;
                if (feet-ground.Y > height-RampStep) return height;
            }
            return 0;
        }

        // Raises the ground by the ramp under it. Off the end of one the
        // runner flies on.
        SimPose Ramp(SimKart k, SimPose ground)
        {
            float ramp = RampUnder(ground,k.Y);
            if (k.Air <= 0 && ramp < k.RampHeight-.25f) Spring(k,k.RampRise,false);
            k.RampRise = k.Air > 0 ? 0 : Math.Max(0,ramp-k.RampHeight)/Dt;
            k.RampHeight = ramp;
            ground.Y += ramp;
            return ground;
        }

        // The body after the feet have moved to the ground below them.
        void Land(SimKart k, SimPose ground)
        {
            if (k.Sliding)
            {
                // Shoes scrub off speed. A hill gives some of it back.
                float along = Sin(k.MoveYaw)*k.WalkVX+Cos(k.MoveYaw)*k.WalkVZ;
                float grade = FootGrade(k,ground);
                k.SlideSpeed = Math.Max(4.5f,Math.Min(k.SlideSpeed,along+2)-(22+9*grade)*Dt);
                if (along < 2.5f) EndMove(k);
            }
            if (k.Air <= 0) return;
            float gravity = Arena!=null || k.VerticalSpeed <= 0 ? FootGravity : k.LeapHeld ? LeapRise : LeapCut;
            float y = k.Y+(k.VerticalSpeed-.5f*gravity*Dt)*Dt;
            k.VerticalSpeed -= gravity*Dt;
            if(Arena!=null && Arena.Roof(Arena.Cell(ground.X,ground.Z)))
            {
                float ceiling=SimArena.RoofY-(k.Running?2.2f:CrewBattle?3.8f:3);
                if(y>ceiling){y=ceiling;k.VerticalSpeed=Math.Min(0,k.VerticalSpeed);}
            }
            // Mind your head under a bridge or an awning.
            if (k.VerticalSpeed > 0 && y > ground.Y+.1f && SolidAt(ground.X,y,ground.Z,.4f))
            {
                k.VerticalSpeed = 0;
                y = Math.Max(k.Y,ground.Y);
            }
            // Don't bank speed against a wall in mid-air.
            if (Length2(k.LeapX-k.WalkVX,k.LeapZ-k.WalkVZ) > .5f) { k.LeapX = k.WalkVX; k.LeapZ = k.WalkVZ; }
            k.Height = Math.Max(0,y-ground.Y);
            if (k.Height > 0 || k.VerticalSpeed > 0)
            {
                k.Air = Math.Max(.001f,FallTime(k.VerticalSpeed,k.Height,FootGravity));
                return;
            }
            FeetDown(k);
        }

        static float FallTime(float rise, float height, float gravity) =>
            (rise+(float)Math.Sqrt(rise*rise+2*gravity*height))/gravity;

        void FeetDown(SimKart k)
        {
            k.Air = k.Height = k.VerticalSpeed = 0;
            k.Hopping = k.LeapHeld = false;
            k.Landed = Time;
        }

        float FootGrade(SimKart k, SimPose ground)
        {
            float x = Sin(k.MoveYaw), z = Cos(k.MoveYaw);
            return Clamp(FootGround(ground.X+x*.5f,ground.Z+z*.5f,k.MoveYaw,ground.Y).Y-
                FootGround(ground.X-x*.5f,ground.Z-z*.5f,k.MoveYaw,ground.Y).Y,-.6f,.6f);
        }

        // A driver who crosses the line finishes the leap and then jogs on.
        void FinishOnFoot(SimKart k, SimPose ground)
        {
            float speed = k.VerticalSpeed;
            k.StopFootwork();
            if (k.Air <= 0) return;
            float y = k.Y+(speed-.5f*FootGravity*Dt)*Dt;
            k.VerticalSpeed = speed-FootGravity*Dt;
            k.Height = Math.Max(0,y-ground.Y);
            if (k.Height > 0 || k.VerticalSpeed > 0) k.Air = Math.Max(.001f,FallTime(k.VerticalSpeed,k.Height,FootGravity));
            else FeetDown(k);
        }

        // Asking for a kart in the middle of a leap counts on landing.
        void TakeOnLanding(SimKart k, ref int bits)
        {
            if (!k.Running || k.Flying || k.Aloft || k.CPU) return;
            if (k.Air > 0)
            {
                int take = bits & (BoardBit | (128 << 5));
                if (take == 0) return;
                k.Take = take;
                k.TakeUntil = Tick+30;
                return;
            }
            if (Tick <= k.TakeUntil) bits |= k.Take;
            k.Take = 0;
        }

        // Feet first into a kart and you're in the seat. The slide has to be
        // heading for it, so nobody hops out and slides straight back in.
        const float SlideReach = 2.5f;
        static bool SlidesInto(SimKart k, SimPose p)
        {
            float x = p.X-k.X, z = p.Z-k.Z, along = Sin(k.MoveYaw)*x+Cos(k.MoveYaw)*z;
            return k.Sliding && x*x+z*z <= SlideReach*SlideReach && along > .4f*Length2(x,z);
        }

        // Low enough for a shot at the chest to pass over.
        static float Duck(SimKart k) => k.Running && (k.Sliding || k.Crawling) ? .64f : 0;

        // Say so when a shot goes by that would have hit a runner. Once for
        // each move is enough.
        void Evade(SimKart k, SimPose a, SimPose b, SimPose prev, SimPose body, float limit)
        {
            if (!(k.Dodging || k.Sliding) || k.EvadedTick >= k.MoveTick || Entry(a,b,prev,body,.87f) >= limit) return;
            Evaded(k);
        }

        void Evaded(SimKart k)
        {
            k.EvadedTick = Tick;
            Say(k,k.Rolling ? "Dodged!" : "Slid under!",.8f);
        }

        // A computer driver without a kart sometimes rolls clear of paint.
        // One who was knocked out crawls straight home.
        int RivalFeet(SimKart k)
        {
            if (k.MustReturn) return 1;
            if (k.ReturnTick > 0 && k.Air <= 0 && !k.Rolling && !k.Sliding &&
                Tick >= k.DodgeReadyTick && Incoming(k,out float yaw)) Roll(k,yaw);
            return 0;
        }

        // One decision for each occasion, from the race seed, so a long burst
        // is one choice and not twenty. It leaves the race's own random
        // numbers alone.
        bool Whim(SimKart k, int occasion, float chance)
        {
            uint x = Next(seed ^ unchecked((uint)occasion*0x9e3779b9u) ^ (uint)(k.Seat*7919+1));
            x = Next(x ^ (x >> 15));
            return (x >> 8)/16777216f < chance;
        }

        bool Incoming(SimKart k, out float yaw)
        {
            yaw = 0;
            foreach (var ball in Rounds)
            {
                if (ball.Ended != 0 || ball.Seat == k.Seat || ball.AimStation >= 0) continue;
                float x = k.X-ball.At.X, y = k.Y+1.1f-ball.At.Y, z = k.Z-ball.At.Z;
                float speed2 = ball.VX*ball.VX+ball.VY*ball.VY+ball.VZ*ball.VZ;
                float t = (x*ball.VX+y*ball.VY+z*ball.VZ)/Math.Max(1,speed2);
                if (t <= 0 || t > .45f) continue;
                x -= ball.VX*t; y -= ball.VY*t; z -= ball.VZ*t;
                // A splash reaches further than a bead.
                float reach = ball.Gun == RPG || ball.Gun == Plasma ? 4 : 1.7f;
                if (x*x+y*y+z*z > reach*reach) continue;
                if (!Whim(k,1000+ball.Fired/40*GridSize+ball.Seat,.45f)) continue;
                // Across the shot, on the side nearer to where they're going.
                float shot = Bearing(ball.VX,ball.VZ), home = Bearing(k.ParkedPose.X-k.X,k.ParkedPose.Z-k.Z);
                float side = Sin(home-shot) < 0 ? -1 : 1;
                for (int i = 0; i < 2; i++, side = -side)
                {
                    yaw = Angle(shot+side*Pi*.5f);
                    if (OpenGround(k,yaw,5)) return true;
                }
                return false;
            }
            return false;
        }

        bool OpenGround(SimKart k, float yaw, int metres)
        {
            var from = FootGround(k.X,k.Z,k.RoadYaw,Level(k));
            for (int i = 1; i <= metres; i++)
            {
                var to = FootGround(k.X+Sin(yaw)*i,k.Z+Cos(yaw)*i,k.RoadYaw,from.Y);
                if (!ClearStep(from,to)) return false;
                from = to;
            }
            return true;
        }
    }
}
