using System;

namespace SundayServiceKart
{
    // Road stations are local to a lap. A portal always has both ends on
    // the same uninterrupted stretch, in increasing station order.
    internal sealed class SimTool
    {
        public float Start, End, Lane;
        public SimPose A, B;
        public int Created, Expires, Triggered = -1;
        public int Kind, Target = -1;
    }

    public sealed partial class SimRace
    {
        internal const int ArmStrip = 24;
        internal readonly SimTool[] Portals = new SimTool[DriverCount], Strips = new SimTool[DriverCount];
        readonly float[] previousStation = new float[DriverCount];
        readonly int[] portalLock = new int[DriverCount];
        int toolsUntil;

        bool ToolReady(SimKart k)
        {
            if (!k.Running || k.Down || Trial || Time < 0 || k.Finished >= 0 || InSafeZone(k)) return false;
            if (!k.OnRoad || k.Cut >= 0 || k.Air > 0 || k.MissedGate)
            {
                Say(k, "Stand on the main road");
                return false;
            }
            return true;
        }

        void Activate(SimTool tool)
        {
            if (Tick>=toolsUntil)
                foreach (var k in Karts) previousStation[k.Seat]=k.Distance;
            toolsUntil=Math.Max(toolsUntil,tool.Expires);
        }

        bool ToolPath(float from, float to)
        {
            float left = Math.Min(from,to) - 5, right = Math.Max(from,to) + 5;
            // Never fold a lap boundary or a shortcut junction into a link.
            if (left <= SafeEnd || right >= Length + SafeStart) return false;
            foreach (var c in Track.Cuts)
                if ((c.Start >= left && c.Start <= right) || (c.End >= left && c.End <= right)) return false;
            return true;
        }

        void TryPortal(SimKart k)
        {
            if (!ToolReady(k)) return;
            float d = Wrap(k.Distance);
            float turn = Angle(k.Heading - Sample(d).Yaw);
            float facing = Cos(turn);
            if (Math.Abs(facing) < .7f)
            {
                Say(k, "Aim along the road");
                return;
            }
            int direction = Math.Sign(facing);
            float near = d + direction*4;
            float lane = Clamp(k.Lane + 4*Sin(turn), -6, 6);
            var entry = Sample(near,lane);
            var muzzle = PulseOrigin(k);
            // Shorten a shot in front of a bend, wall or junction. Preserve
            // room for a whole kart at both ends, even on a banked road.
            for (int reach=54; reach>=18; reach-=4)
            {
                float far = d + direction*reach;
                if (!ToolPath(d,far)) continue;
                var exit = Sample(far,lane);
                var tip = exit;
                tip.Y += 1.6f;
                if (Math.Abs(Angle(entry.Yaw-exit.Yaw)) > .78f ||
                    Math.Abs(Angle(Bearing(exit.X-k.X,exit.Z-k.Z)-k.Heading)) > .8f ||
                    SolidAt(entry.X,entry.Y,entry.Z,2.8f) || SolidAt(exit.X,exit.Y,exit.Z,2.8f) ||
                    ClearFraction(muzzle,tip,.25f) < 1) continue;
                Portals[k.Seat] = new SimTool {
                    Created=Tick, Expires=Tick+720, Lane=lane,
                    Start=Math.Min(near,far), End=Math.Max(near,far),
                    A=direction>0 ? entry : exit, B=direction>0 ? exit : entry
                };
                Activate(Portals[k.Seat]);
                k.PulseEnd = tip;
                Say(k, "Portal open • " + (reach-4) + " m", 1.2f);
                return;
            }
            Say(k, "Find a clear straight");
        }

        void LayStrip(SimKart k)
        {
            if (!ToolReady(k)) return;
            float d = Wrap(k.Distance), turn = Angle(k.Heading - Sample(d).Yaw);
            float at = d + 2*Cos(turn), lane = k.Lane + 2*Sin(turn);
            var p = Sample(at,lane);
            if (!ToolPath(d,at) || Math.Abs(lane)>6 || SolidAt(p.X,p.Y,p.Z,3))
            {
                Say(k, "Find a clear lane");
                return;
            }
            Strips[k.Seat] = new SimTool { Created=Tick, Expires=Tick+1200, Start=at, Lane=lane, A=p };
            Activate(Strips[k.Seat]);
            k.PulseEnd=p;
            Say(k, "Strip deployed");
        }

        // This runs immediately before Drive captures its old station. No
        // travel, drift metres, gates, crates or ramp rewards for skipped road.
        void UpdateTools()
        {
            if (Tick>=toolsUntil) return;
            foreach (var k in Karts)
            {
                int seat=k.Seat;
                float before=previousStation[seat], movement=k.Distance-before;
                previousStation[seat]=k.Distance;
                if (k.Down || k.Finished>=0 || k.MissedGate || !k.OnRoad || k.Cut>=0 ||
                    k.Air>0 || k.OnRamp || k.Rail || InSafeZone(k) || k.Hit>Time ||
                    Time<k.SeizedAt+GrabDuration || Time<k.TossedAt+TossDuration) continue;
                float d=Wrap(k.Distance);
                for (int owner=0; owner<Humans; owner++)
                {
                    var strip=Strips[owner];
                    if (strip!=null && Tick>=strip.Created+ArmStrip && Tick<strip.Expires &&
                        owner!=seat && !k.Running && k.Shield<=Time && k.ProtectedUntil<=Time &&
                        Math.Abs(d-strip.Start)<1.65f && Math.Abs(k.Lane-strip.Lane)<3.35f)
                    {
                        strip.Triggered=strip.Expires=Tick;
                        k.Speed*=.36f;
                        k.Boosts.Clear();
                        k.Boost=k.Turbo=k.Draft=0;
                        k.BumpedAt=Time;
                        k.BumpForce=.68f;
                        Hurt(k,0,32);
                        if (!k.Down) Say(k,"Tires punctured!");
                        var driver=Karts[owner];
                        driver.ConfirmedAt=Time;
                        driver.GunHitTick=Tick;
                        if (k.Down) driver.FinishHitTick=Tick;
                        Say(driver,"Strip hit!");
                        break;
                    }
                    var link=Portals[owner];
                    if (link==null || Tick>=link.Expires || Tick<portalLock[seat] ||
                        Math.Abs(k.Lane-link.Lane)>2.25f || movement==0 || Math.Abs(movement)>4) continue;
                    // Cross a portal plane from outside the pair. Driving out
                    // of its other end cannot immediately send you back.
                    if (movement>0 ? d<link.Start || d-movement>=link.Start :
                                     d>link.End || d-movement<=link.End) continue;
                    float shift=(link.End-link.Start)*Math.Sign(movement);
                    var p=Sample(k.Distance+shift,k.Lane);
                    if (SolidAt(p.X,p.Y,p.Z,k.Running?.55f:1.6f)) continue;
                    float yaw=Angle(p.Yaw-k.RoadYaw);
                    k.Distance+=shift;
                    k.X=p.X; k.Y=p.Y; k.Z=p.Z;
                    k.Heading=Angle(k.Heading+yaw);
                    k.Motion=Angle(k.Motion+yaw);
                    k.RoadYaw=p.Yaw; k.RoadRoll=p.Roll; k.Pitch=p.Pitch;
                    previousStation[seat]=k.Distance;
                    portalLock[seat]=Tick+45;
                    link.Triggered=Tick;
                    Say(k,"Through the portal!");
                    break;
                }
            }
        }
    }
}
