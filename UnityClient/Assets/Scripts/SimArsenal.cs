using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Short-lived, world-space cues read independently by every local camera.
    // Their lifetimes depend only on ticks, even when a display skips a frame.
    public sealed class SimPulse
    {
        public int Type, Tick, Seat;
        public float Radius, Yaw;
        public SimPose From, At;
    }

    public sealed partial class SimRace
    {
        public const int Slugger = 5, Hammer = 6, Zap = 7;
        public const int Mallet = 16, Taser = 17, Stun = 18, Chaser = 19, Kit = 20;
        public const float StunRadius = 12, StormRadius = 10;
        public static readonly int[] Deck = {
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, Mallet, Taser, Stun, Chaser, Kit
        };
        public readonly List<SimPulse> Pulses = new List<SimPulse>();

        void Signal(SimKart k, int type, SimPose point, float radius)
        {
            Pulses.Add(new SimPulse {
                Seat = k.Seat, Type = type, Tick = Tick, At = point, From = PulseOrigin(k),
                Yaw = k.Heading, Radius = radius
            });
        }

        bool CanTag(SimKart owner, SimKart rival)
        {
            if (owner == rival || rival.Down || rival.Finished >= 0 || rival.ProtectedUntil > Time ||
                rival.Hit > Time || rival.Shield > Time || Time < rival.TossedAt + TossDuration ||
                Time < rival.SeizedAt + GrabDuration) return false;
            return rival.Running ? rival.Air <= 0 : InVehicle(rival);
        }

        static float Reach(int kind) => kind == Slugger ? 5.6f : kind == Hammer ? 4.7f : kind == Zap ? 19 : 48;

        public SimKart ArcTarget(SimKart k)
        {
            SimKart target = null;
            float best = 26 * 26;
            foreach (var r in Karts)
            {
                float dx = r.X - k.X, dz = r.Z - k.Z, ahead = Sin(k.Heading)*dx + Cos(k.Heading)*dz;
                float d = dx*dx + dz*dz;
                if (d >= best || ahead < 0 || ahead*ahead < .52f*d || Math.Abs(k.Y-r.Y) > 3.5f ||
                    !CanTag(k,r) || !Reachable(k,r.X,r.Y,r.Z)) continue;
                target = r;
                best = d;
            }
            return target;
        }

        void Shock(SimKart attacker, SimKart target, SimPose end)
        {
            Signal(attacker,Taser,end,0);
            if (target == null || !Hit(target,"Zapped!",1.34f,.18f,true)) return;
            target.StunnedUntil = target.Hit;
            Hurt(target,22,9);
        }

        void Swing(SimKart k, bool kart)
        {
            bool big = kart || k.Find == Hammer;
            float radius = kart ? 7.6f : Reach(k.Find);
            var at = PulseOrigin(k);
            at.Y -= .58f;
            Signal(k, Mallet, at, radius);
            k.PulseTarget = -1;
            foreach (var r in Karts)
            {
                if (!CanTag(k,r) || !Nearby(r,k.X,k.Y,k.Z,radius) || !Reachable(k,r.X,r.Y,r.Z)) continue;
                float dx = r.X - k.X, dz = r.Z - k.Z;
                // The kart swings a full circle. On foot the bat has more reach,
                // while the mallet sweeps a wider arc and hits harder.
                float front = Sin(k.Heading)*dx + Cos(k.Heading)*dz;
                if (!kart && (front < 0 || (!big && front*front < .24f*(dx*dx+dz*dz)))) continue;
                if (!Hit(r,big ? "Hammered!" : "Home run!",big ? .86f : .49f,.35f,true)) continue;
                k.PulseTarget = r.Seat;
                r.Shove = (dx*Cos(r.Heading)-dz*Sin(r.Heading) < 0 ? -1 : 1)*(big ? 28 : 18);
                Hurt(r, big ? 38 : 25, big ? 34 : 17);
            }
        }

        void Special(SimKart k, int type)
        {
            switch (type)
            {
                case Mallet: Swing(k,true); break;
                case Taser:
                    var rival = ArcTarget(k);
                    var end = AimPoint(k,rival);
                    if (rival == null)
                    {
                        var start = PulseOrigin(k);
                        end.X = start.X + (end.X - start.X)*.5f;
                        end.Z = start.Z + (end.Z - start.Z)*.5f;
                    }
                    Shock(k,rival,end);
                    break;
                case Kit:
                    Service(k,45,90);
                    Boost(k,46,1.35f);
                    break;
                case Stun:
                    float speed = k.GroundSpeed + 19;
                    Items.Add(new SimItem {
                        Type = Stun, Owner = k.Seat, Life = .92f, X = k.X, Y = k.Y + 1.25f, Z = k.Z,
                        VX = Sin(k.Heading)*speed, VZ = Cos(k.Heading)*speed, VY = 6.1f
                    });
                    break;
                case Chaser:
                    Items.Add(new SimItem {
                        Type = Chaser, Owner = k.Seat, Life = 2.85f, StartX = k.X, StartY = k.Y + 2,
                        StartZ = k.Z, X = k.X, Y = k.Y + 2, Z = k.Z
                    });
                    break;
            }
        }

        void BurstItem(SimItem o, float radius)
        {
            bool stun = o.Type == Stun;
            var at = new SimPose { X = o.X, Y = o.Y, Z = o.Z };
            Signal(Karts[o.Owner],o.Type,at,radius);
            o.Life = 0;
            foreach (var k in Karts)
            {
                if ((stun && k.Seat == o.Owner) || !Nearby(k,o.X,o.Y,o.Z,radius) ||
                    ClearFraction(at,PulseOrigin(k)) < 1) continue;
                if (!Hit(k,stun ? "Stunned!" : "Storm strike!",stun ? 1.22f : 1.7f,stun ? .25f : .1f,true)) continue;
                if (stun) k.StunnedUntil = k.Hit;
                Hurt(k,stun ? 14 : 42,stun ? 6 : 46);
            }
        }

        void Grenade(SimItem o)
        {
            bool expired = o.Life <= 0;
            if (!expired)
            {
                FlyItem(o);
                if (o.Life <= 0) return;
            }
            foreach (var k in Karts)
            {
                if (k.Seat == o.Owner || k.Down || k.Finished >= 0 ||
                    !Nearby(k,o.X,o.Y-.8f,o.Z,2.7f)) continue;
                expired = true;
                break;
            }
            if (expired) BurstItem(o,StunRadius);
        }

        // A winged storm cell tracks the fastest unfinished racer. Position
        // follows the standings through shortcuts, lead changes and lap wraps.
        // Jump, shield or ring a cowbell in the final dive to escape the strike.
        void Chase(SimItem o)
        {
            SimKart leader = null;
            foreach (int i in Order)
            {
                var k = Karts[i];
                // Order is the last published ranking. A pass on this tick
                // must count even if the storm is already in its final dive.
                if (k.Finished < 0 && !k.Down && (leader == null || k.RaceDistance > leader.RaceDistance))
                    leader = k;
            }
            if (leader == null) { o.Life = 0; return; }
            float t = Smooth(o.Age/1.72f), orbit = o.Age*6;
            float dive = Smooth(o.Life/.51f);
            o.Target = leader.Seat;
            o.X = o.StartX+(leader.X-o.StartX)*t + Cos(orbit)*dive*3.7f;
            o.Z = o.StartZ+(leader.Z-o.StartZ)*t + Sin(orbit)*dive*3.7f;
            o.Y = o.StartY+(leader.Y+.93f-o.StartY)*t + (5.1f+14*Sin(t*Pi))*dive;
            o.Yaw = -orbit;
            if (o.Life <= 0) BurstItem(o,StormRadius);
        }
    }
}
