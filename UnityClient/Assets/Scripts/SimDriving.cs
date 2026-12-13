using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        static readonly float[] Sparks = { 0.13f, 0.43f, 0.78f, 1.18f };
        static readonly float[] TurboTime = { 0, 0.72f, 1.08f, 1.54f, 2.12f };
        static readonly float[] TurboGain = { 0, 9, 13, 16.5f, 20 };
        static readonly float[] TrickTime = { 0.21f, 0.39f, 0.65f, 0.96f };

        void Boost(SimKart r, float target, float seconds, float impulse = 0)
        {
            float cap = target + Math.Max(0, r.TopSpeed - 39);
            r.Speed = Math.Max(r.Speed, Math.Min(cap, r.Speed + impulse + 1.2f + 0.22f * (target - 39)));
            r.BoostSpeed = r.Boost > Time ? Math.Max(r.BoostSpeed, cap) : cap;
            r.Boost = Math.Max(r.Boost, Time + seconds);
        }

        void Reset(SimKart r)
        {
            r.Cut = -1;
            r.Lane = 0;
            SimPose p = Sample(r.Distance);
            Place(r, p);
            r.Y = p.Y;
            r.Heading = r.Motion = r.RoadYaw = p.Yaw;
            r.Pitch = p.Pitch;
            r.Speed = Math.Min(8, r.Speed);
            r.Air = r.Height = r.VerticalSpeed = r.SteerRate = r.Shove = r.Turn = r.Bank = r.DriftYaw = 0;
            r.Hopping = r.Rail = r.OnRamp = r.FromWall = r.Offroad = r.Braking = false;
            r.Level = r.Slide = r.Chain = r.SideHop = r.Wall = r.QueuedTrick = r.Preload = 0;
            r.Boost = r.Turbo = r.Charge = r.WallPower = r.ResetTimer = 0;
            Say(r, "Back on track");
        }

        void Drive(SimKart r, int input)
        {
            SimPose road = Sample(r.Distance, 0, r.Cut);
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
                Jump(r, road, (edges & 2) != 0 ? -1 : (edges & 4) != 0 ? 1 : 0, (edges & 16) != 0);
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
            if (r.Offroad && !protectedKart) cap = Grass[r.Id];
            if (r.Hit > Time) cap = 11;
            if (r.Wall != 0 || r.Rail) cap = Math.Max(cap, r.TopSpeed + 3);
            float pull = Accel[r.Id] * (1 + 0.005f * r.Coins) + (r.Slide == 0 ? 0 : 2.5f + 1.5f * r.Level);
            if (boosting) pull = Math.Max(pull, 30 + 1.35f * (r.BoostSpeed - r.TopSpeed));
            float acceleration = brake ? -Brakes[r.Id] : gas || boosting ? pull : -4 - r.Speed * 0.091f;
            acceleration -= 9.81f * road.Grade;
            if (r.Air <= 0 || r.Hopping)
                r.Speed = Clamp(r.Speed + acceleration * Dt, 0, Math.Max(cap, r.Speed - 29 * Dt));

            float old = r.Distance;
            float travel = r.Speed * Dt / (float)Math.Sqrt(1 + road.Grade * road.Grade);
            r.Travel += r.Speed * Dt;
            if (r.Wall != 0 || r.Rail)
            {
                r.Distance += travel;
                road = Sample(r.Distance);
                r.Motion = r.Heading = road.Yaw;
                r.SteerRate = r.Shove = 0;
                float target = r.Wall != 0 ? 6.78f * r.Wall : r.RampLane;
                r.Lane = Ease(r.Lane, target, 22);
                Place(r, road);
            }
            else
            {
                // Turn the front wheels in world space, then let tyre grip
                // rotate the velocity vector. Releasing the stick holds the
                // current bearing. Only physical contact redirects the kart.
                float grip = r.Air > 0 ? 3.8f : r.Slide != 0 ? 4.9f : r.Offroad ? 6 : 12;
                float rate = (0.92f + Steering[r.Id] * 0.029f) * Math.Min(1, r.Speed / 7) * (brake ? 1.32f : 1);
                float wheel = r.Turn;
                if (r.Slide != 0)
                {
                    wheel = r.Slide * 0.4f + r.Turn * (steer * r.Slide < 0 ? 1.08f : 0.82f);
                    if (steer * r.Slide < 0) grip = 10;
                }
                if (r.Air > 0 && !r.Hopping) wheel *= 0.42f;
                r.SteerRate = Ease(r.SteerRate, rate * wheel, r.Slide != 0 ? 9 : 14);
                r.Heading = Angle(r.Heading + r.SteerRate * Dt);
                r.Motion = Angle(r.Motion + Angle(r.Heading - r.Motion) * (1 - (float)Math.Exp(-grip * Dt)));
                r.Shove = Ease(r.Shove, 0, 6);
                float shift = r.Shove * Dt;
                if (r.Hopping && r.SideHop != 0)
                {
                    float t = Clamp((Time - r.JumpTime) / 0.28f, 0, 1);
                    float next = Math.Min(1, t + Dt / 0.28f);
                    shift += r.SideHop * (held ? 1.26f : 1.82f) * (Cos(t * Pi) - Cos(next * Pi));
                }
                r.X += Sin(r.Motion) * travel + road.DZ * shift;
                r.Z += Cos(r.Motion) * travel - road.DX * shift;
                road = Locate(r, old);
                Boundary(r, road);
            }

            if (r.Wall != 0)
            {
                r.Bank = Ease(r.Bank, r.Wall, 13);
                r.Height = Ease(r.Height, 1.6f, 12);
                r.WallPower = Math.Min(1, r.WallPower + travel / 100);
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
            r.Offroad = r.Air <= 0 && r.Wall == 0 && !r.Rail && Math.Abs(r.Lane) > (r.Cut < 0 ? 6.65f : 3.35f);
            r.Y = road.Y + r.Height;
            r.RoadYaw = road.Yaw;
            r.Pitch = road.Pitch;
        }

        void Boundary(SimKart r, SimPose road)
        {
            int side = Math.Sign(r.Lane);
            float limit = r.Cut >= 0 ? 4 : 8.2f;
            if (r.Cut < 0 && Math.Abs(r.Lane) > 5.25f)
            {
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
                        r.Lane = side * Math.Min(6.78f, Math.Abs(r.Lane));
                        Place(r, road);
                        Say(r, "Wall ride!");
                        return;
                    }
                    limit = 6.65f;
                    break;
                }
            }
            if (Math.Abs(r.Lane) <= limit) return;
            r.Lane = limit * side;
            Place(r, road);
            float blow = Sin(r.Motion - road.Yaw) * side;
            if (blow > 0)
            {
                r.Speed *= 1 - Math.Min(0.37f, blow * 0.47f);
                r.Shove = -side * Math.Min(4, r.Speed * blow * 0.27f);
                r.Motion = road.Yaw - side * Math.Min(0.29f, blow * 0.38f);
                r.Heading = r.Motion;
                r.SteerRate = 0;
            }
        }

        void Drift(SimKart r, bool held, float steer, SimPose road)
        {
            if (r.Hopping && held && steer != 0)
            {
                r.Preload = Math.Sign(steer);
                r.PreloadExpiry = Time + 0.14f;
            }
            if (!held || Time > r.PreloadExpiry) r.Preload = 0;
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
            else if (r.Slide != 0)
            {
                float bend = Angle(Sample(r.Distance + 5, 0, r.Cut).Yaw - road.Yaw) * r.Slide;
                r.Charge += Dt * (0.91f + 0.09f * steer * r.Slide) * (1 + Clamp(bend * 4.5f, 0, 0.65f));
                while (r.Level < 4 && r.Charge >= Sparks[r.Level]) r.Level++;
            }
            r.DriftYaw = Ease(r.DriftYaw, r.Slide * 0.5f + (r.Hopping ? 0.18f * r.Preload : 0), 14);
        }

        void Jump(SimKart r, SimPose ground, int side, bool brake)
        {
            int move = brake ? 2 : side != 0 ? 3 : 1;
            if (r.OnRamp) { r.QueuedTrick = move; return; }
            if (r.Wall != 0 || r.Rail) Takeoff(r, ground, false);
            if (r.Air > 0) { Trick(r, move); return; }
            if (r.Slide != 0) return;
            r.SideHop = side;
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
            r.Slope = road.Grade * r.Speed;
            r.JumpTime = Time;
            r.Air = hop ? 0.28f : 0.84f;
            r.Kick = (hop ? 54 : 38) * r.Air / 2 - r.Lift / r.Air;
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
            float t = Time - r.JumpTime, gravity = r.Hopping ? 54 : 38;
            float relief = 0.42f * (r.LaunchFloor + r.Slope * t - road.Y);
            r.Height = Math.Max(0, r.Lift + (r.Kick - 0.5f * gravity * t) * t + relief);
            float vy = r.VerticalSpeed = r.Kick - gravity * t + 0.42f * (r.Slope - road.Grade * r.Speed);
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
                r.Slide = steer != 0 ? Math.Sign(steer) : r.Preload;
            r.Landed = Time;
            r.Chain = r.SideHop = r.Preload = 0;
            r.WallPower = r.Height = r.VerticalSpeed = r.Air = 0;
            r.FromWall = r.Hopping = false;
            r.Trick = "";
        }

        void Animate(SimKart r)
        {
            r.Yaw = r.Heading + r.DriftYaw;
            r.Roll = r.Bank * 1.09f - r.Turn * 0.056f;
            if (r.Hit > Time) r.Yaw += Tau * Smooth((Time - r.LastHit) / (r.Hit - r.LastHit));
            if (r.Air <= 0) return;
            if (r.Hopping)
            {
                r.Roll -= (r.Chain > 0 ? 0.4f : 0.16f) * (r.SideHop == 0 ? 1 : r.SideHop) * Sin(Pi * (Time - r.JumpTime) / 0.28f);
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
