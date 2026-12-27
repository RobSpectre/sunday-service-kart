using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        // How much of the steering help is in play. It lets go of a held
        // wheel at low speed, so anyone can turn around.
        internal float Help;
        internal float HeldX, HeldZ;
        // Seconds spent off the road or facing the wrong way.
        internal float Lost;
    }

    public sealed partial class SimRace
    {
        const float AssistStrength = .36f;

        // A held direction is the driver's own lock. With the wheel centred,
        // the help follows the road on the line the kart was settling into.
        // Near a kerb it shares the wheel, just enough to run alongside.
        // Everything is relative to the way the kart is travelling.
        void Steer(SimKart r, SimPose road, float input, out bool slow, out float steer)
        {
            steer = input;
            slow = false;
            r.Help = 0;
            int way = Way(r,road);
            float scale = r.Cut >= 0 ? .36f : 1;
            float ratio = Ratio(r.Cut), width = Verge(r,way);
            float slant = Angle(r.Motion-road.Yaw-(way < 0 ? Pi : 0));
            float drift = way*Sin(slant)*r.GroundSpeed;
            float coast = r.Lane+drift*.32f;
            if (!r.SteeringAssist || r.Exploring)
            {
                if (r.SteeringAssist && (r.Lost += Dt) > LostLimit) Home(r,out slow,out steer);
                r.GuideLane = Clamp(coast/scale,-6.2f,6.2f);
                return;
            }
            if (TurnBack(r,road,way,input))
            {
                float around = Angle(road.Yaw-r.Heading);
                steer = Math.Abs(around) > 2.4f && Math.Abs(r.Lane) > 1 ? Math.Sign(r.Lane) : Math.Sign(around);
                slow = r.Speed > 20;
                r.GuideLane = Clamp(r.Lane/scale,-5,5);
                return;
            }
            if (input != 0)
            {
                float extent = way*input*r.Lane > 0 ? 5.3f : 6.2f;
                r.GuideLane = Clamp(coast/scale,-extent,extent);
            }
            float lane = r.GuideLane;
            // The hoop is narrower than the road. With the wheel released,
            // guide the approach inside its opening without changing the
            // driver's chosen line after the jump.
            if (input == 0 && way > 0 && r.RampAhead && r.StationGap < 72)
                lane += (Clamp(lane,-3,3)-lane)*Smooth((72-r.StationGap)/42);
            if (way > 0 && r.Distance > Length-60)
                lane *= .5f+.5f*Smooth((Length-r.Distance)/60);
            lane *= scale;
            float look = 9+r.GroundSpeed*.30f;
            int targetCut = r.Cut;
            float target = r.Distance+way*look*ratio;
            if (r.Cut >= 0)
            {
                SimCut branch = Track.Cuts[r.Cut];
                float left = (way > 0 ? branch.End-Wrap(r.Distance) : Wrap(r.Distance)-branch.Start)/ratio;
                if (left < look)
                {
                    targetCut = -1;
                    target = r.Distance+way*(left*ratio+look-left);
                    lane += branch.Lane*Clamp(1-left/look,0,1);
                }
            }
            SimPose point = Sample(target,lane,targetCut);
            float error = Angle(Bearing(point.X-r.X,point.Z-r.Z)-r.Course);
            float correction = Clamp(3.35f*error-r.SteerRate*.16f,-1,1);
            float risk = Smooth((Math.Abs(coast)/width-.46f)*2);
            // Follow the bend independently of lane or heading error. The
            // chord to the guide already includes half of it.
            const float preview = .65f;
            float curve = Angle(CourseYaw(r.Distance+way*look*preview*ratio,r.Cut)-road.Yaw)/preview;
            float bend = curve*Clamp(r.GroundSpeed/(look*1.6f)-.5f,0,1.1f);
            // Straighten up like a castor, then drift gently onto the line.
            float hands = Clamp(bend*1.04f+(AssistStrength+(1-AssistStrength)*risk)*correction-.5f*slant,-1,1);
            if (input == 0)
            {
                r.Help = 1;
                steer = hands;
            }
            else
            {
                // Below about 40 mph the wheel is all the driver's, which
                // is enough to turn around. Faster, limit how far across
                // the road a held direction can point the kart.
                r.Help = Smooth((r.Speed-9)/11);
                int side = Math.Sign(input);
                float outward = way*side*(r.Lane+drift*.42f)/width;
                // The nose keeps coming round for a moment, so judge the
                // slant it is about to have. Fast karts get less of it.
                float turned = side*(slant+r.SteerRate*.2f);
                float most = .30f-.14f*Smooth((r.Speed-45)/70);
                float share = Math.Max(Smooth((outward-.26f)/.38f),Smooth((turned-most)/.22f))*r.Help;
                float own = Clamp(input+bend*.3f,-1,1);
                steer = own+(hands-own)*share;
            }
            slow = r.Boost <= Time && r.Speed > BendSpeed(r,way,r.TopSpeed)+4;
        }

        const float LostLimit = 10;

        // Anyone can turn round and drive the wrong way. The help only undoes
        // a half turn let go too soon, and after ten seconds it takes a small
        // child who has lost the way back round. Reverse gear is left alone.
        bool TurnBack(SimKart r, SimPose road, int way, float input)
        {
            if (way > 0 || r.Reverse) { r.Lost = 0; return false; }
            float before = r.Lost;
            if (r.Speed > 2) r.Lost += Dt;
            if (before < 2 && r.Lost >= 2) Say(r,"Wrong way!",1.6f);
            return r.Lost > LostLimit || (input == 0 && r.Lost < 1.5f && Cos(r.Heading-road.Yaw) > -.87f);
        }

        // Ten seconds in the fields with the help on is a child who is lost.
        // Take the wheel as far as the nearest road.
        void Home(SimKart r, out bool slow, out float steer)
        {
            var point = Sample(Project(r,150)+14*Ratio(r.Cut),0,r.Cut);
            float error = Angle(Bearing(point.X-r.X,point.Z-r.Z)-r.Course);
            steer = Clamp(3*error,-1,1);
            slow = r.Speed > (Math.Abs(error) > .8f ? 18 : 60);
        }

        // Pushing at a wall for four seconds with the help on brings the kart
        // back to the road, so a small child never has to find the button.
        static bool Wedged(SimKart r, bool power)
        {
            float x = r.X-r.HeldX, z = r.Z-r.HeldZ;
            if (!power || !r.SteeringAssist || r.Air > 0 || r.ResetTimer == 0 || x*x+z*z > 9)
            {
                r.HeldX = r.X;
                r.HeldZ = r.Z;
                r.ResetTimer = 0;
            }
            r.ResetTimer += Dt;
            return r.ResetTimer > 4 || (r.Exploring && r.Lost > 2.5f*LostLimit);
        }

        // How far out the help lets a kart run. A lap only counts under the
        // arch, so the edge comes in on the approach.
        float Verge(SimKart r, int way)
        {
            if (r.Cut >= 0) return CutPavement;
            float close = way > 0 ? Smooth((130-(Length-r.Distance))/90) : 0;
            return Pavement*(1-.42f*close);
        }

        // Read the next bend while there is still room to shed speed.
        float BendSpeed(SimKart r, int way, float speed)
        {
            float braking = Braking(r);
            float far = 20+r.Speed*r.Speed*PaceScale/(2*braking), ratio = Ratio(r.Cut);
            for (int j = 0; j < 4; j++)
            {
                float d = far*j/4;
                float a = r.Distance+way*d*ratio, b = a+way*23*ratio;
                float diff = Math.Abs(Angle(CourseYaw(b,r.Cut)-CourseYaw(a,r.Cut)));
                if (diff < .25f) continue;
                float limit = Math.Max(13,24/diff)/PaceScale;
                speed = Math.Min(speed,(float)Math.Sqrt(limit*limit+1.7f*braking*d/PaceScale));
            }
            return speed;
        }
    }
}
