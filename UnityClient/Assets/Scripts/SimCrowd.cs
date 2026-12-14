using System;

namespace SundayServiceKart
{
    // The same race clock drives the retreat and the return. Repeated
    // pulses extend the quiet period without rewinding anyone's run.
    internal struct CrowdRetreat
    {
        public SimPose From, Shelter, Home;
        public float Start, Until, Duration, Run, Spread, Facing;
        public bool Active;
    }

    public sealed partial class SimRace
    {
        // A nearby pop or a star passing by startles the crowd. Different
        // floors of an overpass are kept separate. This never damages a fan.
        internal static bool Startles(SimKart k, SimPose p)
        {
            float x = p.X-k.PulseX, y = p.Y-k.PulseY, z = p.Z-k.PulseZ;
            if (x*x + z*z < 31*31 && Math.Abs(y) < 7) return true;
            float dx = k.PulseEnd.X-k.PulseX, dz = k.PulseEnd.Z-k.PulseZ;
            float u = Clamp((x*dx + z*dz) / Math.Max(.01f, dx*dx + dz*dz), 0, 1);
            x -= u*dx;
            z -= u*dz;
            y -= u*(k.PulseEnd.Y-k.PulseY-1.55f);
            return x*x + z*z < 10*10 && Math.Abs(y) < 5;
        }

        static SimPose Between(SimPose from, SimPose to, float u)
        {
            return new SimPose {
                X = from.X + u*(to.X-from.X),
                Z = from.Z + u*(to.Z-from.Z),
                Y = from.Y + u*(to.Y-from.Y)
            };
        }

        // Test the route once, when the crowd reacts. Don't let the group
        // take a shortcut through a wall or dive off the edge of the map.
        bool OpenPath(SimPose p, SimPose q)
        {
            float dx = q.X-p.X, dz = q.Z-p.Z;
            int steps = 1 + (int)(Math.Sqrt(dx*dx+dz*dz)*1.5);
            for (int i=1; i<=steps; i++)
            {
                SimPose m = Between(p,q,(float)i/steps);
                if (!DryLand(m.X,m.Z) || SolidAt(m.X,m.Y,m.Z,.52f)) return false;
            }
            return true;
        }

        // Baked audience anchors predate the solid world. Move only those
        // caught in a footprint, preserving the platform under the band.
        internal SimPose AudienceAnchor(SimPose p, float yaw, bool stage)
        {
            if (stage)
            {
                // The stage's level collision deck spans a sloping mesh.
                if (SolidAt(p.X,p.Y,p.Z) && !SolidAt(p.X,p.Y+.36f,p.Z)) p.Y+=.36f;
                return p;
            }
            if (!SolidAt(p.X,p.Y,p.Z) && DryLand(p.X,p.Z)) return p;
            for (int ring=1; ring<=7; ring++)
                for (int direction=0; direction<12; direction++)
                {
                    float angle=yaw + direction*Tau/12;
                    var q=TerrainPose(p.X+ring*Sin(angle),p.Z+ring*Cos(angle),yaw);
                    if (Math.Abs(q.Y-p.Y)>1.5f || !DryLand(q.X,q.Z) || SolidAt(q.X,q.Y,q.Z,.85f)) continue;
                    if (RoadEdge(At(q.X,q.Z),q.X,q.Z,out _)>=-3.8f) return q;
                }
            return p;
        }

        // Home is the nearest safe shoulder, never the middle of a crossing.
        // Try both directions along it before shortening the retreat.
        internal void Scatter(ref CrowdRetreat path, SimPose from, SimPose home, float outward, float seed, bool stage = false)
        {
            float variation = Sin(seed*1.73f);
            float until = Time + 3.85f + .45f*variation;
            if (path.Active && Time <= path.Until) { path.Until = until; return; }
            var destination = home;
            float dx = Sin(outward), dz = Cos(outward);
            for (int j = 0; j < 10; j++)
            {
                float across = (stage ? 1.55f : 5.9f + 1.7f*variation) * (j<2 ? 1 : j<4 ? .5f : .1f);
                float along = (stage ? 1.15f : 4.3f) * Cos(seed*2.38f) * (j%2==0 ? 1 : -1);
                // In a narrow shopfront alcove, sidestep along the kerb.
                if (j>=6) { across=0; along=(j<8 ? 1.75f : .8f)*(j%2==0 ? 1 : -1); }
                var q = home;
                q.X += dx*across + dz*along;
                q.Z += dz*across - dx*along;
                if (!stage)
                {
                    q.Y = TerrainPose(q.X,q.Z,outward).Y;
                    if (Math.Abs(q.Y-home.Y) > 1.9f) continue;
                }
                if (!OpenPath(from,q) || !OpenPath(home,q)) continue;
                destination = q;
                break;
            }
            float x = destination.X-from.X, z = destination.Z-from.Z;
            path = new CrowdRetreat {
                Active = true, From = from, Home = home, Shelter = destination,
                Start = Time + .085f*(1+variation), Until = until,
                Duration = Clamp((float)Math.Sqrt(x*x + z*z)*.102f,.46f,1.83f),
                Facing = Bearing(x,z), Spread = path.Spread
            };
        }

        internal SimPose RetreatPose(ref CrowdRetreat path)
        {
            bool returning = Time > path.Until;
            float u = returning ? (Time-path.Until)/1.43f : (Time-path.Start)/path.Duration;
            if (returning && u>=1)
            {
                path.Active = false;
                path.Spread = path.Run = 0;
                return path.Home;
            }
            path.Run = 4*Clamp(u,0,1)*(1-Clamp(u,0,1));
            path.Spread = returning ? 1-Smooth(u) : Math.Max(path.Spread, Smooth(u));
            if (returning)
                path.Facing = Bearing(path.Home.X-path.Shelter.X,path.Home.Z-path.Shelter.Z);
            return returning ? Between(path.Shelter,path.Home,Smooth(u)) : Between(path.From,path.Shelter,Smooth(u));
        }

        static bool Pedestrian(SimActor a)
        {
            return a.Type == 0 || a.Type == 1 || a.Type == 3 ||
                (a.Type >= SimActor.Thief && a.Type <= SimActor.Picket);
        }

        void Alarm(SimHeckler h, SimKart k)
        {
            var a = h as SimActor;
            if (a != null && (!Pedestrian(a) || a.Phase==GrabPhase.Escape)) return;
            bool rally = a != null && (a.Type == 0 || a.Type == SimActor.Picket);
            int side = h.Side;
            var here = new SimPose { X=h.X, Y=h.Y, Z=h.Z };
            if (a != null && !a.Active && !a.Startled)
            {
                if (!rally && a.Type != SimActor.March) return;
                if (a.Type==0) side = -side;
                here = Sample(a.Home, side*(Pavement+(rally ? 1.8f : 2.5f)));
            }
            if (!Startles(k,here) && !(h.Startled &&
                (Startles(k,h.Retreat.Home) || Startles(k,h.Retreat.From)))) return;
            if (h.Startled)
            {
                Scatter(ref h.Retreat,here,h.Retreat.Home,h.Retreat.Home.Yaw+h.Side*Pi*.5f,h.Distance);
                return;
            }
            // Preserve completed throws, cancel only unreleased windups.
            h.Windup = 0;
            h.Start = -100;
            float lane = Pavement+1.85f;
            if (a != null)
            {
                if (a.Type==SimActor.Thief)
                {
                    if (a.TargetSeat>=0)
                    {
                        var target = Karts[a.TargetSeat];
                        if (target.Message.StartsWith("Thief!",StringComparison.Ordinal)) target.Message="";
                    }
                    a.Phase=GrabPhase.Watching;
                    a.TargetSeat=-1;
                    lane = Pavement+1.42f;
                }
                else if (rally) lane = Pavement+1.8f;
                else if (a.Type==1) lane = Pavement+2;
                else if (a.Type!=SimActor.Worker)
                {
                    if (Math.Abs(a.Lane)>.01f && a.Active) side = Math.Sign(a.Lane);
                    lane = Pavement+2.5f;
                }
                if (!a.Active)
                {
                    a.Pose = 0;
                    a.Yaw = here.Yaw+side*Pi*.5f;
                }
                a.Active = true;
                a.Warning = a.Spill = 0;
                a.Side = side;
            }
            var home = Sample(h.Distance,side*lane);
            Scatter(ref h.Retreat,here,home,home.Yaw+side*Pi*.5f,h.Distance);
        }

        bool Retreat(SimHeckler h)
        {
            if (!h.Startled) return false;
            var p = RetreatPose(ref h.Retreat);
            h.X=p.X; h.Y=p.Y; h.Z=p.Z;
            if (!(h is SimActor a)) return true;
            var road = Sample(a.Distance);
            a.Lane = (a.X-road.X)*road.DZ - (a.Z-road.Z)*road.DX;
            if (h.Startled)
            {
                // Someone who turned back halfway through a crossing returns
                // to the queue, rather than reopening the line mid-retreat.
                if (a.Retreat.Spread>=1) a.Pose=0;
                return true;
            }
            if (a.Type == SimActor.Thief)
            {
                Position(a,a.Lane,-a.Side*2.33f);
                return true;
            }
            if (a.Type == 1 || a.Type == SimActor.Worker) return true;
            a.Active = false;
            a.Pose = 0;
            a.Start = Time;
            if (a.Type==0)
            {
                a.Rewarded = 0;
                a.Side = -a.Side;
                a.Start = Time-8;
            }
            return true;
        }
    }
}
