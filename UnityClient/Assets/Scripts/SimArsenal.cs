using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Short-lived, world-space cues read independently by every local camera.
    // Their lifetimes depend only on ticks, even when a display skips a frame.
    public sealed class SimPulse
    {
        public int Type, Tick, Seat, Weapon = -1;
        public bool Connected;
        public float Radius, Yaw;
        public SimPose From, At;
    }

    public sealed partial class SimRace
    {
        public const int Slugger = 5, Hammer = 6, Zap = 7, Sword = 8, Katana = 9, Nunchucks = 10, Bo = 11;
        public const int Sniper = 12, Gatling = 13, Cannon = 14, Carbine = 15;
        public const int Lever = 16, Plasma = 17, Portal = 18, Spikes = 19;
        public const int GolfClub = 20, HockeyStick = 21, WireBat = 22;
        public const int SnapHook = 23, Grapple = 24, SmokeGrenade = 25, Claymore = 26, SpringPad = 27;
        public const int WeaponCount = SpringPad + 1;
        public static bool FieldTool(int kind) => kind >= SnapHook && kind <= SpringPad;
        public static bool Deployable(int kind) => kind == Portal || kind == Spikes || FieldTool(kind);
        public static bool SportsGear(int kind) => kind == GolfClub || kind == HockeyStick || kind == WireBat;
        public static bool Melee(int kind) => (kind >= Slugger && kind <= Bo && kind != Zap) || SportsGear(kind);
        public const int Mallet = 16, Taser = 17, Stun = 18, Chaser = 19, Kit = 20;
        public const float StunRadius = 12, StormRadius = 10;
        public static readonly int[] Deck = {
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, Mallet, Stun, Barrel, Mine
        };
        public readonly List<SimPulse> Pulses = new List<SimPulse>();

        SimPulse Signal(SimKart k, int type, SimPose point, float radius, int weapon = -1)
        {
            var pulse = new SimPulse {
                Seat = k.Seat, Type = type, Tick = Tick, At = point, From = PulseOrigin(k),
                Yaw = k.Heading, Radius = radius, Weapon = weapon
            };
            Pulses.Add(pulse);
            return pulse;
        }

        bool CanTag(SimKart owner, SimKart rival)
        {
            if (InSafeZone(owner) || InSafeZone(rival) || owner == rival || rival.Down || rival.Finished >= 0 || rival.ProtectedUntil > Time ||
                rival.Hit > Time || rival.Shield > Time || Time < rival.TossedAt + TossDuration ||
                Time < rival.SeizedAt + GrabDuration) return false;
            return rival.Running ? rival.Air <= 0 : InVehicle(rival);
        }

        public static float Reach(int kind) => kind == Slugger ? 5.6f : kind == Hammer ? 4.7f :
            kind == Sword ? 5.2f : kind == Katana ? 6.2f : kind == Nunchucks ? 3.8f :
            kind == Bo ? 6.9f : kind == Zap ? 19 : kind == Sniper ? 550 : kind == Gatling ? 210 :
            kind == Cannon ? 240 : kind == Carbine ? 320 : kind == Lever ? 430 : kind == Plasma ? 165 :
            kind == Portal ? 54 : kind == Spikes ? 2 :
            kind == SnapHook ? 24 : kind == Grapple ? 32 : kind == SmokeGrenade ? 24 :
            kind == Claymore ? ClaymoreReach : kind == SpringPad ? 3 :
            kind == GolfClub ? 6 : kind == HockeyStick ? 7.4f : kind == WireBat ? 4.4f :
            kind == 1 ? 160 : kind == 2 ? 90 : kind == 3 ? 280 : kind == RPG ? 180 : 48;

        // Cosine of each weapon's half-arc, shared by the reticle and the hit test.
        public static float SwingCone(int kind) => kind == Slugger ? .49f : kind == Katana ? .83f :
            kind == Sword ? .31f : kind == Nunchucks ? .21f :
            kind == GolfClub ? .8f : kind == HockeyStick ? .12f : kind == WireBat ? .53f : 0;
        bool InSwing(SimKart k, SimKart r)
        {
            float x = r.X - k.X, z = r.Z - k.Z;
            float dot = Sin(k.Heading)*x + Cos(k.Heading)*z;
            float cone = SwingCone(k.Find);
            return dot >= 0 && dot*dot >= cone*cone*(x*x+z*z) &&
                Nearby(r,k.X,k.Y,k.Z,Reach(k.Find)) && Reachable(k,r.X,r.Y,r.Z);
        }

        public SimKart ArcTarget(SimKart k) => k.Find == Zap ? BadgeTarget(k) : null;

        void Shock(SimKart attacker, SimKart target, SimPose end)
        {
            Signal(attacker,Taser,end,0);
            if (target == null || !Hit(target,"Zapped!",1.34f,.18f,true)) return;
            attacker.ConfirmedAt = Time;
            target.StunnedUntil = target.Hit;
            Hurt(target,22,9);
        }

        void Swing(SimKart k, bool kart)
        {
            int kind = kart ? -1 : k.Find;
            float radius = kart ? 7.6f : Reach(kind);
            var at = PulseOrigin(k);
            at.Y -= .58f;
            var pulse = Signal(k, Mallet, at, radius, kind);
            k.PulseTarget = -1;
            if (kind == Sword) k.Shield = Math.Max(k.Shield, Time + .37f);
            // Quick nunchuck taps leave a window to escape. A katana trades
            // width for damage. The bo clears a lane with a two-handed shove.
            int hp = 38, hull = 34;
            float stun = .79f, push = 24;
            string text = "Hammered!";
            switch (kind)
            {
                case Slugger: hp=25; hull=17; stun=.45f; push=18; text="Home run!"; break;
                case Sword: hp=29; hull=21; stun=.48f; push=14; text="Sword strike!"; break;
                case Katana: hp=35; hull=27; stun=.4f; push=10; text="Katana!"; break;
                case Nunchucks: hp=13; hull=10; stun=.13f; push=5; text="Nunchucks!"; break;
                case Bo: hp=19; hull=15; stun=.41f; push=31; text="Bo sweep!"; break;
                case GolfClub: hp=24; hull=16; stun=.38f; push=39; text="Fore!"; break;
                case HockeyStick: hp=17; hull=12; stun=.32f; push=21; text="Stick check!"; break;
                case WireBat: hp=46; hull=30; stun=.56f; push=15; text="Barbed wire!"; break;
            }
            foreach (var r in Karts)
            {
                if (!CanTag(k,r)) continue;
                if (kart ? !Nearby(r,k.X,k.Y,k.Z,radius) || !Reachable(k,r.X,r.Y,r.Z) : !InSwing(k,r)) continue;
                if (!Hit(r,text,stun,.43f,true)) continue;
                pulse.Connected = true;
                k.ConfirmedAt = Time;
                k.PulseTarget = r.Seat;
                r.BumpedAt = Time;
                Blowback(r,at,push);
                Hurt(r,hp,hull);
            }
        }

        void Special(SimKart k, int type)
        {
            switch (type)
            {
                case Mallet: Swing(k,true); break;
                case Mine:
                    Drop(k,true);
                    break;
                case Barrel:
                case Stun:
                    float speed = k.GroundSpeed + (type == Barrel ? 25 : 19);
                    Items.Add(new SimItem {
                        Type = type, Owner = k.Seat, Life = type == Barrel ? 1.04f : .92f, X = k.X, Y = k.Y + 1.25f, Z = k.Z,
                        VX = Sin(k.Heading)*speed, VZ = Cos(k.Heading)*speed, VY = 6.1f
                    });
                    break;
                case Chaser:
                    StormsFired++;
                    nextStorm = Tick + 45*60;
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
                if (!Hit(k,stun ? "Stunned!" : "Storm strike!",stun ? .92f : 1.28f,stun ? .32f : .16f,true)) continue;
                if (stun) k.StunnedUntil = k.Hit;
                if (!stun) Blowback(k,at,16);
                Hurt(k,stun ? 14 : 42,stun ? 6 : 46);
            }
            if (!stun) BlastArea(at,radius,42);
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
