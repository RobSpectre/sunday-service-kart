using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        // Speed is always positive. Motion is the way the tyres are carrying
        // the kart, half a turn from the nose while it is backing up.
        public bool Reverse { get; internal set; }
        internal int Gait => Reverse ? -1 : 1;
        internal float Course => Reverse ? Heading + (float)Math.PI : Heading;
        // The camera waits for a committed change of direction. A dab of the
        // brake, or rocking against a wall, never turns the view around.
        public bool Backing { get; private set; }
        int swing;

        internal void Shift(bool reverse)
        {
            Reverse = reverse;
            Motion = Course;
            Slide = Level = 0;
            Charge = 0;
            OwnSlide = SlideReady = false;
        }

        internal void Park()
        {
            Reverse = Backing = false;
            swing = 0;
            OwnSlide = SlideReady = false;
            Tread = Lost = 0;
        }

        internal void WatchDirection()
        {
            // Count an unbroken run against the present view, under power.
            if (Running) { Backing = false; swing = 0; }
            else if (Reverse == Backing || Braking) swing = 0;
            else if (GroundSpeed > 1.8f && ++swing >= (Backing ? 12 : 24)) { Backing = Reverse; swing = 0; }
        }
    }

    public sealed partial class SimRace
    {
        // Which way along the route a kart is really travelling, whether it
        // has turned around or is backing up. Off the road, look past the nose.
        static int Way(SimKart k, SimPose road) => Cos(k.Motion-road.Yaw) < 0 ? -1 : 1;
        internal static int Way(SimKart k) => Cos(k.Motion-k.RoadYaw) < 0 ? -1 : 1;

        // Speed along the route, so nose-to-tail contact and slipstream work
        // for traffic in either direction.
        static float Along(SimKart k) => k.Speed*Cos(k.Motion-k.RoadYaw);

        // Hard off the line, then a long pull to the same top speed. The
        // average over the whole range matches a constant push.
        public static float Punch(float fraction) => 1.6f - .98f*Clamp(fraction,0,1);

        // One pedal always slows the kart, the other drives it. Which is
        // which depends on the way it is rolling. Both together hold it.
        void Pedals(SimKart k, bool gas, bool stop, out bool power, out bool brake)
        {
            if (k.CPU)
            {
                if (k.Reverse) { k.Speed = 0; k.Shift(false); }
                power = true;
                brake = false;
                return;
            }
            if (k.Speed <= 0 && gas != stop && stop != k.Reverse && k.Air <= 0 && !k.Rail)
                k.Shift(stop);
            power = !(gas && stop) && (k.Reverse ? stop : gas);
            brake = k.Reverse ? gas : stop;
        }
    }
}
