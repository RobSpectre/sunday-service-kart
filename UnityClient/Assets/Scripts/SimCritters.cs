using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Something with a mind of its own that keeps stepping onto the road.
    // Where it stands is worked out from the race clock, so nothing but the
    // last fright has to be remembered, online or in a replay.
    public sealed class SimCritter
    {
        public const int Hen = 0, Guinea = 1, Deer = 2, Washer = 3;
        public static readonly string[] Names = { "Hen","Guinea fowl","Deer","Window washer" };

        public readonly int Kind, Site, Member;
        public readonly float Distance;
        // Where it waits, and how far across it goes before the next rest.
        internal readonly float Home, Far, Phase;
        public float ScaredAt { get; internal set; } = -100;
        public int ScaredWay { get; internal set; } = 1;

        internal SimCritter(int kind, int site, int member, float distance, float home, float far, float phase)
        {
            Kind = kind; Site = site; Member = member;
            Distance = distance; Home = home; Far = far; Phase = phase;
        }

        public float ScaredFor => Kind == Deer ? 1.5f : Kind == Washer ? 1.2f : 1.7f;
        public bool Scared(float time) => time-ScaredAt < ScaredFor;
    }

    public struct SimStroll
    {
        // Facing is relative to the road: 0 looks along it, +90 degrees to
        // the right. Pace is on the ground, for the legs.
        public float Lane, Height, Facing, Pace;
        // A deer staring at the headlights, or a washer at work.
        public bool Busy;
    }

    public sealed partial class SimKart
    {
        public float FeathersAt { get; internal set; } = -100;
        public int FeathersKind { get; internal set; }
        public float DeerAt { get; internal set; } = -100;
        public float SudsAt { get; internal set; } = -100;
        public float SudsUntil { get; internal set; } = -100;
    }

    public sealed partial class SimRace
    {
        public const int DeerBump = 36;
        public const float Suds = 1.8f;
        const float CritterVerge = 11.4f, HeadlightRest = 1.5f, WasherShift = 4.2f;

        public SimCritter[] Critters { get; private set; } = Array.Empty<SimCritter>();
        // First critter of each group, in order along the road.
        int[] herds = Array.Empty<int>();

        static readonly int[] farmland = { 0,1,4,5,12,PumpkinParade }, bigCity = { 3,9,10,11,14 };
        public static bool Farmland(int course) => Array.IndexOf(farmland,course) >= 0;
        public static bool BigCity(int course) => Array.IndexOf(bigCity,course) >= 0;

        void BuildCritters()
        {
            bool farm = Farmland(Track.Id);
            // A time trial is against the clock alone.
            if (Trial || !(farm || BigCity(Track.Id))) return;
            var list = new List<SimCritter>();
            var first = new List<int>();
            uint dice = Next(Next((uint)(Track.Id*7919+17)));
            float step = farm ? 185 : 265;
            int site = 0;
            for (float at = 150; at < Length-90; at += step)
            {
                // Two flocks of birds, then deer.
                int kind = farm ? site%3 == 2 ? SimCritter.Deer : site%3 == 1 ? SimCritter.Guinea : SimCritter.Hen : SimCritter.Washer;
                for (int i = 0; i < 9; i++)
                {
                    float d = at+(i%2 == 0 ? 1 : -1)*((i+1)/2)*18;
                    dice = Next(dice);
                    int side = (dice >> 12)%2 == 0 ? 1 : -1;
                    if (!OpenRoad(d,kind)) continue;
                    if (!CritterGround(d,side)) side = -side;
                    if (!CritterGround(d,side)) continue;
                    float home = side*CritterVerge;
                    float far = kind == SimCritter.Washer ? side*2.6f : CritterGround(d,-side) ? -home : -side*5.2f;
                    float phase = (dice >> 16)/65536f*20;
                    int count = kind == SimCritter.Hen ? 4 : kind == SimCritter.Guinea ? 5 : 2;
                    first.Add(list.Count);
                    for (int m = 0; m < count; m++)
                    {
                        // Deer cross one after the other, birds in a bunch.
                        float gap = kind == SimCritter.Deer ? 5.5f : kind == SimCritter.Washer ? 6.5f : 1.9f;
                        float late = kind == SimCritter.Deer ? .85f : kind == SimCritter.Washer ? 2.9f : .24f;
                        float reach = kind == SimCritter.Washer && m == 1 ? -side*2.4f : far;
                        list.Add(new SimCritter(kind,site,m,d+(m-(count-1)*.5f)*gap,home,reach,phase-m*late));
                    }
                    site++;
                    break;
                }
            }
            Critters = list.ToArray();
            herds = first.ToArray();
        }

        // Nobody meets a deer in the middle of a bend, at a hoop or on the
        // way into a shortcut.
        bool OpenRoad(float d, int kind)
        {
            if (d < 90 || d > Length-60) return false;
            float yaw = Sample(d,0).Yaw;
            for (int back = 20; back <= 60; back += 20)
                if (Math.Abs(Angle(Sample(d-back,0).Yaw-yaw)) > .5f) return false;
            foreach (var s in Stations)
                if (Math.Abs(Gap(s.D-d)) < (s.Type == SimStation.Ramp ? HoopOffset+45 : 22)) return false;
            foreach (var pad in Track.Pads)
            {
                float gap = Gap(d-pad.D);
                if (pad.Type == 0 ? Math.Abs(gap) < 9 : gap > -14 && gap < (pad.Type == 2 ? pad.Size+55 : 70)) return false;
            }
            foreach (var g in Gates) if (Math.Abs(Gap(g.Distance-d)) < 14) return false;
            foreach (var c in Track.Cuts)
                if (Math.Abs(Gap(c.Start-d)) < 24 || Math.Abs(Gap(c.End-d)) < 24) return false;
            foreach (var p in Pals) if (Math.Abs(Gap(p.D-d)) < 12) return false;
            if (HasPeanuts && Math.Abs(Gap(PeanutDistance-15-d)) < 45) return false;
            return true;
        }

        bool CritterGround(float d, int side)
        {
            var road = Sample(d,side*7);
            var verge = Sample(d,side*CritterVerge);
            var ground = TerrainPose(verge.X,verge.Z,0,road.Y);
            return Math.Abs(ground.Y-road.Y) < 1.3f && DryLand(verge.X,verge.Z) && !SolidAt(verge.X,ground.Y,verge.Z,.9f) &&
                !SolidAt(road.X,road.Y,road.Z,.9f);
        }

        public SimStroll Stroll(SimCritter c) => Stroll(c,Time);

        internal SimStroll Stroll(SimCritter c, float time)
        {
            var s = Path(c,time+c.Phase+40);
            float age = time-c.ScaredAt;
            if (age >= 0 && age < c.ScaredFor)
            {
                // Up and away, then back to whatever it was doing.
                float u = age/c.ScaredFor;
                s.Height = 4*u*(1-u)*(c.Kind == SimCritter.Deer ? 3.6f : c.Kind == SimCritter.Washer ? 1.3f : 3.9f);
                s.Lane += c.ScaredWay*Sin((float)Math.PI*u)*(c.Kind == SimCritter.Washer ? 3.6f : 4.6f);
                s.Busy = false;
            }
            return s;
        }

        static SimStroll Path(SimCritter c, float t)
        {
            var s = new SimStroll();
            float way = c.Far > c.Home ? 1 : -1, span = Math.Abs(c.Far-c.Home);
            float pace = c.Kind == SimCritter.Hen ? 5.2f : c.Kind == SimCritter.Guinea ? 6.4f : c.Kind == SimCritter.Deer ? 12.5f : 3.6f;
            // Rests: on the verge, then at the other end.
            float rest = c.Kind == SimCritter.Hen ? 1.6f : c.Kind == SimCritter.Guinea ? 1.3f : c.Kind == SimCritter.Deer ? 4.2f : 2.6f;
            float end = c.Kind == SimCritter.Washer ? WasherShift : rest;
            float stare = c.Kind == SimCritter.Deer ? HeadlightRest : 0;
            float go = span/pace+stare, cycle = rest+go+end+go;
            t -= (float)Math.Floor(t/cycle)*cycle;
            bool back = t >= rest+go;
            if (back) t -= rest+go;
            float pause = back ? end : rest;
            float from = back ? c.Far : c.Home;
            if (back) way = -way;
            s.Facing = way*(float)Math.PI/2;
            if (t < pause)
            {
                s.Lane = from;
                s.Busy = back && c.Kind == SimCritter.Washer;
                return s;
            }
            t -= pause;
            // A deer runs to the middle, stops to look at the headlights and
            // then remembers where it was going.
            float mid = stare > 0 ? (Math.Abs(from)+(c.Member == 0 ? 1.6f : -2.2f))/pace : float.MaxValue;
            if (t > mid)
            {
                if (t < mid+stare)
                {
                    s.Lane = from+way*mid*pace;
                    s.Busy = true;
                    return s;
                }
                t -= stare;
            }
            s.Lane = from+way*Math.Min(span,t*pace);
            s.Pace = pace;
            return s;
        }

        void UpdateCritters()
        {
            for (int h = 0; h < herds.Length; h++)
            {
                int from = herds[h], to = h+1 < herds.Length ? herds[h+1] : Critters.Length;
                float middle = .5f*(Critters[from].Distance+Critters[to-1].Distance);
                foreach (var k in Karts)
                {
                    if (k.Finished >= 0 || k.Crashing || k.Aloft || k.Flying || Math.Abs(Gap(k.Distance-middle)) > 24) continue;
                    for (int i = from; i < to; i++)
                    {
                        var c = Critters[i];
                        if (c.Scared(Time)) continue;
                        var s = Stroll(c);
                        var at = Sample(c.Distance,s.Lane);
                        float x = k.X-at.X, z = k.Z-at.Z, near = c.Kind == SimCritter.Deer ? 1.9f : c.Kind == SimCritter.Washer ? 1.8f : 1.55f;
                        if (x*x+z*z > near*near || Math.Abs(k.Y-at.Y) > (c.Kind == SimCritter.Deer ? 1.7f : 1.2f)) continue;
                        Bump(k,c,s.Lane,x,z);
                        if (k.Crashing) break;
                    }
                }
            }
        }

        // They always get away. The kart is what comes off worse.
        void Bump(SimKart k, SimCritter c, float lane, float x, float z)
        {
            c.ScaredAt = Time;
            c.ScaredWay = lane > k.Lane ? 1 : -1;
            if (k.Running || k.Shield > Time) return;
            switch (c.Kind)
            {
                case SimCritter.Deer:
                    k.DeerAt = Time;
                    if (k.GroundSpeed > 11 && CanTopple(k) && Topple(k,DeerBump,x,z,.8f))
                        Say(k,"Oh, deer!",1.2f);
                    else k.Speed *= .5f;
                    LoseCoins(k,3,x,z);
                    break;
                case SimCritter.Washer:
                    // A bucket of suds: slow and slippery, but it takes the
                    // paint off, which may be just what a kart needs.
                    k.Speed *= .62f;
                    k.SudsAt = Time;
                    k.SudsUntil = Time+Suds;
                    LoseCoins(k,2,x,z);
                    Say(k,k.PaintOn > 0 ? "Squeaky clean!" : "Soapy!",1.1f);
                    Wash(k);
                    break;
                default:
                    k.Speed = Math.Max(k.Speed*(c.Kind == SimCritter.Hen ? .84f : .87f),Math.Min(k.Speed,17));
                    // Birds come in a bunch. Two of them cost a coin.
                    LoseCoins(k,.5f,x,z);
                    if (Time-k.FeathersAt > 1) Say(k,c.Kind == SimCritter.Hen ? "Bawk!" : "Buck-wheat!");
                    k.FeathersAt = Time;
                    k.FeathersKind = c.Kind;
                    break;
            }
        }

        // Most computer drivers look where they are going. A few never do.
        float MindCritters(SimKart r, float lane)
        {
            if (herds.Length == 0 || r.GroundSpeed < 8) return lane;
            for (int h = 0; h < herds.Length; h++)
            {
                int from = herds[h], to = h+1 < herds.Length ? herds[h+1] : Critters.Length;
                float ahead = Wrap(Critters[from].Distance-r.Distance);
                if (ahead > 48 || ahead < 3 || (r.Strategy+Critters[from].Site+r.Lap)%4 == 0) continue;
                float low = 99, high = -99;
                for (int i = from; i < to; i++)
                {
                    float when = Time+Wrap(Critters[i].Distance-r.Distance)/r.GroundSpeed;
                    float at = Stroll(Critters[i],when).Lane;
                    if (Math.Abs(at-lane) > 5.5f) continue;
                    low = Math.Min(low,at); high = Math.Max(high,at);
                }
                if (high < low || lane < low-2.4f || lane > high+2.4f) return lane;
                float left = low-3, right = high+3;
                bool goLeft = Math.Abs(left-lane) < Math.Abs(right-lane);
                if (left < -7) goLeft = false; else if (right > 7) goLeft = true;
                return Clamp(goLeft ? left : right,-7,7);
            }
            return lane;
        }
    }
}
