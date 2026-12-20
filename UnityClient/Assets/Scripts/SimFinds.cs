using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed class SimFind
    {
        public float Distance, Lane, X, Y, Z, Yaw, Ready = -3;
        public bool Indoor;
        public int Kind;
        internal int Occupied;
    }

    public sealed partial class SimRace
    {
        // On-foot pickups are a separate inventory from the kart's item reel.
        // A driver keeps accumulated marks when they voluntarily change cars.
        public const int EjectAt = 6, RPG = 4;
        public const float BlastRadius = 6;
        public static readonly string[] FindNames = new string[WeaponCount] {
            "BB gun", "SMG", "Shotgun", "Assault rifle", "RPG", "Slugger", "Fair mallet", "Taser",
            "Master Sword & Shield", "Katana", "Nunchucks", "Bo", "Sniper rifle", "Gatling gun", "Hand cannon", "Burst carbine",
            ".30-06 Lever", "Plasma gun", "Portal gun", "Spike strip", "Golf club", "Hockey stick", "Barbed-wire bat",
            "Snaphook", "Grapple hook", "Smoke grenade", "Claymore", "Spring pad" };
        static readonly int[] Marks = new int[WeaponCount] { 0, 1, 1, 2, EjectAt, 0, 0, 0, 0, 0, 0, 0, 5, 1, 4, 1, 4, 3, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0 };
        // The carbine recovers for 15 ticks after the third round.
        internal const int BurstGap = 3;
        static readonly int[] BeatTicks = new int[WeaponCount] {
            9, 4, 18, 3, 60, 35, 54, 105, 52, 38, 16, 47, 90, 3, 42, 15, 48, 25, 90, 120, 39, 32, 52,
            105, 90, 390, 180, 150 };
        static readonly int[] ShoulderGear = { Slugger, Hammer, Zap, GolfClub, HockeyStick, WireBat };
        static readonly int[] FieldGear = { SnapHook, Grapple, SmokeGrenade, Spikes, Claymore, SpringPad };
        static readonly int[] BadgeOrder = {
            1, Sword, RPG, Sniper, Nunchucks, 2, Bo, 3,
            Katana, 2, 0, Gatling, 2, Sword, 1, Bo,
            3, 0, Nunchucks, Sniper, 1, RPG, Gatling, Katana
        };
        public static int Beat(int kind) => BeatTicks[kind];
        public SimFind[] Finds { get; private set; } = Array.Empty<SimFind>();

        // Each pair is a station and signed offset measured against the
        // exported course. Both ends of each shelter are open.
        static readonly float[][] Hideouts = {
            new float[] { 70, 25, 716, -24, 1427, 22, 1761, -22, 2536, -22, 3084, -22, 3602, -22, 4197, -22 },
            new float[] { 94, 26, 465, -22, 877, 22, 1153, -22, 1545, 22, 2000, -22, 2427, 22, 2853, -22 },
            new float[] { 125, 22, 470, -22, 764, 22, 994, 22, 1324, 22, 1732, 22, 1997, 21, 2242, 22 },
            new float[] { 190, 22, 572, -22, 829, -22, 943, 22, 1277, -22, 1641, 27, 1850, 22, 2193, -22 },
            new float[] { 105, 22, 514, -22, 1040, -22, 1685, 22, 2169, 22, 2603, 22, 3252, 22, 3716, 22 },
            new float[] { 104, 22, 591, -22, 848, 22, 1703, 22, 1918, 22, 2300, 22, 2879, 22, 3389, 22 },
            new float[] { 108, -26, 669, -28, 973, -22, 1264, -27, 1824, -22, 2060, -26, 2707, -22, 3133, -27 },
            new float[] { 141, 19, 640, 22, 756, -23, 1219, -22, 1803, 22, 2041, -22, 2271, 22, 2874, 22 },
            new float[] { 70, 19, 717, -20, 1435, 22, 2062, -22, 2770, 19, 3413, 19, 4142, 22, 4784, -22 },
            new float[] { 75, -21, 570, -21, 980, -22, 1388, -20, 1718, -22, 2249, 20, 2699, -20, 3203, 24 },
            new float[] { 88, -22, 446, 22, 938, 22, 1268, 22, 1741, -22, 2213, -22, 2504, -21, 3008, -22 },
            new float[] { 70, 22, 536, 27, 1118, 21, 1776, 22, 2389, -22, 2764, -20, 3330, 22, 4179, -22 },
            new float[] { 82, -22, 626, 22, 1288, -24, 1930, 21, 2260, -22, 2991, 24, 3433, -22, 4197, 22 },
            new float[] { 65, 22, 540, -22, 1004, 21, 1506, 22, 2038, -22, 2611, -22, 3500, 22, 4093, -22 },
            new float[] { 1126, -22, 1692, 22, 2176, -22, 2949, -22, 4190, 22, 4860, 21, 5320, -22, 5730, 22 },
            new float[] { 61, -22, 805, 22, 1410, 22, 1870, -22, 2814, 22, 3464, -22, 4089, 22, 4637, -22 },
            new float[] { 65, 22, 719, 22, 1388, -22, 2097, 22, 2543, -22, 3501, 22, 4163, 22, 4825, -22 },
            new float[] { 69, 22, 657, -22, 1230, -22, 1607, 22, 2233, -22, 3138, -22, 3904, -22, 4786, 22 },
            new float[] { 78, 22, 631, -22, 1367, -22, 2156, 22, 2742, 22, 3295, -22, 4040, 22, 4814, -22 },
            new float[] { 81, -22, 562, 22, 1148, -22, 1833, 22, 2398, -22, 3220, 22, 4250, -22, 4960, 22 },
        };

        void BuildFinds()
        {
            if (Trial || Track.Terrain == null || Track.Id < 0 || Track.Id >= Hideouts.Length) return;
            // Fill the gaps between authored stops. Placement never uses race
            // randomness, so every seat sees the same sites and item order.
            float[] locations = Hideouts[Track.Id];
            var sites = new List<SimFind>(BadgeOrder.Length + ShoulderGear.Length + FieldGear.Length);
            for (int group = 0; group < 3; group++)
                for (int i = 0; i < 8; i++)
                {
                    float start = locations[2*i], lane = locations[2*i+1];
                    float next = i == 7 ? Length + locations[0] : locations[2*i+2];
                    float d = start + (next - start) * group / 3;
                    // Put another prize near the grid, on the opposite side.
                    if (group == 2 && i == 7)
                    {
                        d = Track.Id == 0 ? 132 : 35;
                        lane = -locations[1];
                    }
                    bool indoor = group == 0 ? i != 2 && i != 6 : i!=7 && (i+group)%3 != 0;
                    var f = FindSite(sites,d,lane,indoor);
                    if (f == null && indoor) f = FindSite(sites,d,lane,false);
                    if (f == null) continue;
                    // Two different useful choices by the grid. Rotate the
                    // colors by course without moving the white prank here.
                    int kind = BadgeOrder[group*8+i];
                    f.Kind = kind >= Sniper ? kind : kind >= Sword ? Sword + (kind-Sword+Track.Id)%4 :
                        kind>=1 && kind<=3 ? 1 + (kind-1+Track.Id)%3 : kind;
                    sites.Add(f);
                }
            // Reserve the first 24 stops before searching the opposite
            // shoulder. Replace shelters lost to obstructions further up.
            int missing = 16;
            foreach (var site in sites) if (site.Indoor) missing--;
            for (int i=0; i<ShoulderGear.Length; i++)
            {
                float d = Length*(i+.55f)/ShoulderGear.Length;
                int side = i%2==0 ? -1 : 1;
                var f = missing > 0 ? FindSite(sites,d,side*22,true) : null;
                if (f != null) missing--;
                else f = FindSite(sites,d,side*17,false);
                if (f == null) continue;
                f.Kind = ShoulderGear[(i + Track.Id)%ShoulderGear.Length];
                sites.Add(f);
            }
            // Place tools last to preserve the original shelters and the two
            // starting choices. Search both verges between the melee stops.
            for (int i=0; i<FieldGear.Length; i++)
            {
                float d = Length*(i+.2f)/FieldGear.Length;
                var f = FindSite(sites,d,i%2==0 ? 17 : -17,false);
                if (f == null) continue;
                f.Kind = FieldGear[(i+Track.Id)%FieldGear.Length];
                sites.Add(f);
            }
            Finds = sites.ToArray();
        }

        SimFind FindSite(List<SimFind> sites,float start,float offset,bool indoor)
        {
            // Send bridge-side pickups to the adjoining parks on either bank.
            if (Track.Id==14)
            {
                start=Wrap(start);
                if (start>125 && start<1100) start=1100+start*.25f;
                if (start>3030 && start<4160) start=4140+(start-3030)*.34f;
            }
            // Prefer the original shoulder. Search nearby on both sides when
            // a building, fork, viaduct or river blocks the entrance.
            for (int n=0; n<=40; n++)
                for (int side=0; side<2; side++)
                    for (int j=0; j<2; j++)
                    {
                        float d=Wrap(start+((n+1)/2)*(n%2==0 ? 8 : -8));
                        float lane=(side==0 ? 1 : -1)*Math.Sign(offset)*
                            (j==0 ? Math.Abs(offset) : indoor ? 20 : 17);
                        var p=Sample(d,lane);
                        if (RoadEdge(At(p.X,p.Z),p.X,p.Z,out _) < (indoor ? 3.6f : 1.7f)) continue;
                        if (!Separated(sites,p)) continue;
                        float yaw=Angle(p.Yaw-Math.Sign(lane)*Pi/2);
                        var ground=TerrainPose(p.X,p.Z,yaw);
                        if (!OpenSite(ground,Math.Abs(lane),indoor)) continue;
                        return new SimFind { X=p.X, Z=p.Z, Y=ground.Y, Yaw=yaw,
                            Distance=d, Lane=lane, Indoor=indoor };
                    }
            return null;
        }

        static bool Separated(List<SimFind> sites,SimPose p)
        {
            foreach (var f in sites)
            {
                float dx=f.X-p.X, dz=f.Z-p.Z;
                if (dx*dx+dz*dz<38*38) return false;
            }
            return true;
        }

        bool OpenSite(SimPose p,float lateral,bool indoor)
        {
            if (!DryLand(p.X,p.Z) || SolidAt(p.X,p.Y,p.Z,indoor ? 5.1f : 1.65f)) return false;
            if (indoor)
            {
                for (int i=-1; i<=1; i+=2)
                    for (int j=-1; j<=1; j+=2)
                    {
                        float x=p.X+i*3.5f*p.DZ+j*3.1f*p.DX;
                        float z=p.Z-i*3.5f*p.DX+j*3.1f*p.DZ;
                        if (!DryLand(x,z) || RoadEdge(At(x,z),x,z,out _) < 0 ||
                            Math.Abs(TerrainPose(x,z,p.Yaw).Y-p.Y)>.5f) return false;
                    }
            }
            // A prize is only reachable when there's a walkable dry path
            // back to the road and the path stays off shortcut pavement.
            var previous=p;
            for (int step=1; step<=lateral-Pavement+1; step++)
            {
                float x=p.X+step*p.DX,z=p.Z+step*p.DZ;
                if (!DryLand(x,z)) return false;
                var cell=At(x,z);
                if (cell!=null)
                    foreach (var edge in cell.Roads)
                        if (edge.Line>0 && SegmentDistance(edge,x,z,out _,out _,out _) < 36)
                            return false;
                var foot=TerrainPose(x,z,p.Yaw);
                if (Math.Abs(foot.Y-previous.Y)>.58f || SolidAt(x,foot.Y,z,1.15f)) return false;
                previous=foot;
            }
            p.Y+=1;
            previous.Y+=1;
            return ClearFraction(previous,p,.75f)>=1;
        }

        // Guidance is local to a runner. Don't reveal the contents or point
        // at a stop that another racer has already emptied.
        public SimFind NearestFind(SimKart k)
        {
            if (!k.Running || k.Down || k.Find >= 0 || k.Finished >= 0 || Complete ||
                Time < k.TossedAt + TossDuration) return null;
            SimFind result = null;
            float best = float.PositiveInfinity;
            foreach (var f in Finds)
            {
                if (f.Ready > Time) continue;
                float dx = f.X-k.X, dz = f.Z-k.Z;
                float distance = dx*dx+dz*dz;
                if (distance >= best) continue;
                best = distance;
                result = f;
            }
            return result;
        }

        // Zero in the high byte means legacy keyboard steering. A centred
        // controller stick transmits 0x88, leaving the view available to track a shot.
        static int Stick(float axis) => 8 + (int)Math.Round(Clamp(axis,-1,1)*7);
        public static int PackAim(float x, float y) => (Stick(x)<<23) | (Stick(y)<<27);
        static float Response(int nibble)
        {
            float a = nibble == 0 ? 0 : (nibble-8)/7f;
            return a*(.29f+.71f*Math.Abs(a));
        }

        void ReadAim(SimKart k,int packet)
        {
            int axes = packet >> 23;
            k.PadAiming = axes > 0 && axes != (FootMarker >> 23) && k.Find >= 0;
            k.MouseAim = k.PadAiming && (packet & MouseAimBit)!=0;
            bool assist = k.PadAiming && !k.MouseAim && k.Find>0 && !Melee(k.Find) && k.Find!=Zap &&
                (!Deployable(k.Find) || k.Find==SnapHook);
            if (!assist || k.LockWeapon!=k.Find)
            {
                k.LockSeat=-1;
                k.LockWeapon=k.Find;
                k.FreeAimUntil=0;
            }
            if (!k.PadAiming) { k.AimPitch = k.Strafe = 0; return; }
            float x = Response(axes & 15), y = Response(axes>>4);
            if (assist && x*x+y*y>.045f)
            {
                // A deliberate stick movement releases instantly. Give the
                // player time to cross another racer without snapping back.
                k.LockSeat=-1;
                k.FreeAimUntil=Tick+8;
            }
            k.Heading = k.Motion = Angle(k.Heading + x*3.8f*Dt);
            k.AimPitch = Clamp(k.AimPitch + y*1.9f*Dt,-.49f,.62f);
            if (!assist || Tick<k.FreeAimUntil) return;
            var target=BadgeTarget(k);
            k.LockSeat=target==null ? -1 : target.Seat;
            // Track only while firing with a resting stick. Aiming by hand
            // always gets full input, including small corrections in a lock.
            if (target==null || x!=0 || y!=0 || (packet & ((512|64)<<5))==0) return;
            float dx=target.X-k.X, dz=target.Z-k.Z;
            float yaw=Angle(Bearing(dx,dz)-k.Heading);
            float pitch=Bearing(target.Y-k.Y-.05f,(float)Math.Sqrt(dx*dx+dz*dz))-k.AimPitch;
            k.Heading=k.Motion=Angle(k.Heading+Clamp(yaw*.28f,-.05f,.05f));
            if (Math.Abs(pitch)>.003f) k.AimPitch=Clamp(k.AimPitch+Clamp(pitch*.28f,-.025f,.025f),-.49f,.62f);
        }

        SimPose AimPoint(SimKart k,SimKart rival)
        {
            if (rival != null) return new SimPose { X=rival.X, Y=rival.Y+1.55f, Z=rival.Z };
            if ((k.Find==SmokeGrenade || k.Find==Grapple) && LandingSpot(k,out var spot)) return spot;
            float length = Reach(k.Find);
            float range = length*Cos(k.AimPitch);
            var end = new SimPose { X=k.X+Sin(k.Heading)*range, Y=k.Y+1.6f+length*Sin(k.AimPitch), Z=k.Z+Cos(k.Heading)*range };
            var origin = PulseOrigin(k);
            float t = ClearFraction(origin,end);
            if ((k.Find==RPG || k.Find==Plasma) && k.AimPitch<0)
            {
                for (int i=1;i<=length && i/length<=t;i++)
                {
                    float x=k.X+Sin(k.Heading)*range*i/length, z=k.Z+Cos(k.Heading)*range*i/length;
                    if (origin.Y+i*Sin(k.AimPitch)>TerrainPose(x,z,k.Heading).Y+.1f) continue;
                    t=i/length;
                    break;
                }
            }
            if (t>=1) return end;
            return new SimPose { X=origin.X+(end.X-origin.X)*t, Y=origin.Y+(end.Y-origin.Y)*t,
                Z=origin.Z+(end.Z-origin.Z)*t };
        }

        static SimPose PulseOrigin(SimKart k)
        {
            return new SimPose { X=k.X, Y=k.Y+1.6f, Z=k.Z };
        }

        public SimPose AimPoint(SimKart k) => Lead(k,BadgeTarget(k));

        public SimKart BadgeTarget(SimKart k)
        {
            if (!k.Running || k.Down || k.Find < 0 || (Deployable(k.Find) && k.Find!=SnapHook) ||
                k.Finished >= 0 || InSafeZone(k)) return null;
            bool projectile=k.Find>0 && !Melee(k.Find) && k.Find!=Zap && k.Find!=SnapHook;
            if ((projectile || k.Find==SnapHook) && k.PadAiming && !k.MouseAim && Tick<k.FreeAimUntil) return null;
            float fx = Sin(k.Heading), fz = Cos(k.Heading), best = float.PositiveInfinity;
            float reach=Reach(k.Find);
            SimKart target = null;
            // Check a retained lock first. Rendering only reads this state.
            int locked=k.PadAiming && !k.MouseAim && k.LockWeapon==k.Find ? k.LockSeat : -1;
            for (int i=locked>=0 ? -1 : 0;i<Karts.Length;i++)
            {
                if (i==locked) continue;
                var rival=Karts[i<0 ? locked : i];
                if (!CanTag(k,rival)) continue;
                float dx = rival.X-k.X, dz = rival.Z-k.Z, d2 = dx*dx+dz*dz;
                float ahead = fx*dx + fz*dz;
                if (d2 > reach*reach || ahead < 0) continue;
                if (Melee(k.Find))
                {
                    if (d2<best && InSwing(k,rival)) { target=rival; best=d2; }
                    continue;
                }
                if ((k.Find==Zap || k.Find==SnapHook) && (!rival.Running || ahead*ahead < .79f*d2)) continue;
                if (Obscured(PulseOrigin(k),PulseOrigin(rival))) continue;
                if (k.PadAiming)
                {
                    float dy = rival.Y - k.Y - .05f;
                    float range = ahead*Cos(k.AimPitch) + dy*Sin(k.AimPitch);
                    if (range <= 0 || d2+dy*dy > reach*reach) continue;
                    float miss = Math.Max(0, d2 + dy*dy - range*range);
                    float cone=k.Find==Sniper ? (i<0 ? .22f : .13f) : (i<0 ? .34f : .21f);
                    float body=rival.Running ? .56f : 1.13f;
                    float radius = k.MouseAim ? body : .95f + range*(projectile || k.Find==SnapHook ? cone : .068f);
                    if (miss > radius*radius) continue;
                    // Favour the near body when several racers line up.
                    float gap=Math.Max(0,(float)Math.Sqrt(miss)-body);
                    float error = gap*gap/(radius*radius) + .16f*range/reach;
                    if (error >= best || ClearFraction(PulseOrigin(k),AimPoint(k,rival)) < 1) continue;
                    if (!k.MouseAim && projectile && !Intercept(k,rival,out _)) continue;
                    if (i<0) return rival;
                    best = error;
                    target = rival;
                    continue;
                }
                if (Math.Abs(k.Y-rival.Y)>4+ahead*.12f || ahead*ahead < (k.Find==Sniper ? .98f : .27f)*d2 ||
                    ClearFraction(PulseOrigin(k),AimPoint(k,rival)) < 1) continue;
                if (projectile && !Intercept(k,rival,out _)) continue;
                // Keep the current combo on one driver even when a
                // passing kart briefly crosses the centre of the view.
                if (k.PulseTarget == rival.Seat && Time < k.PulseAt + .85f) return rival;
                float offset = fz*dx - fx*dz;
                float score = d2 + 2*offset*offset;
                if (score >= best) continue;
                best = score;
                target = rival;
            }
            return target;
        }

        void UpdateFinds(int[] controls)
        {
            UpdateRounds();
            UpdateTools();
            UpdateFieldGear();
            for (int i = 0; i < Humans; i++)
            {
                SimKart k = Karts[i];
                bool active = !k.CPU && !k.Down && k.Running && k.Finished < 0 && Time >= k.TossedAt + TossDuration;
                int seat = 1 << i;
                foreach (SimFind f in Finds)
                {
                    float dx = k.X-f.X, dz = k.Z-f.Z;
                    if (!active || Math.Abs(f.Y-k.Y)>2 || dx*dx+dz*dz>1.85f*1.85f)
                    {
                        f.Occupied &= ~seat;
                        continue;
                    }
                    // Enter a different socket to exchange badges. Neither
                    // its respawn nor another player's exit triggers a swap.
                    if (k.Height>1.6f || k.Hit>Time || (k.Find>=0 && (f.Occupied & seat)!=0)) continue;
                    f.Occupied |= seat;
                    if (Time<f.Ready || k.Find==f.Kind) continue;
                    k.Find = f.Kind;
                    k.FoundAt = Time;
                    f.Ready = Time + 16;
                    Say(k, FindNames[f.Kind] + "!", 1.1f);
                }
                if (!active || k.Rolling || k.Hit>Time || InSafeZone(k))
                {
                    k.LockSeat=-1;
                    k.BurstLeft=0;
                    continue;
                }
                int packet = Read(controls,i);
                ReadAim(k,packet);
                int edges = packet >> 5;
                // One tap starts a burst. Re-evaluate aim and cover for each
                // shot and discard any remaining rounds on a swap or remount.
                if (k.Find!=Carbine || (edges & (128|32|8))!=0) k.BurstLeft=0;
                if (k.Find < 0 || (edges & (128|32|8))!=0) continue;
                if (k.BurstLeft>0)
                {
                    if (Tick-k.LastPulseTick<BurstGap) continue;
                    k.BurstLeft--;
                }
                else
                {
                    if ((edges & (512|64))==0 || Tick-k.LastPulseTick<BeatTicks[k.Find]) continue;
                    if (k.Find==Carbine) k.BurstLeft=2;
                }
                var target = BadgeTarget(k);
                k.LastPulseTick = Tick;
                k.PulseAt = Time;
                k.PulseType = k.Find;
                k.PulseTarget = k.Find == Zap && target != null ? target.Seat : -1;
                k.PulseX = k.X; k.PulseY = k.Y; k.PulseZ = k.Z;
                if (FieldTool(k.PulseType)) { UseFieldTool(k,target); continue; }
                k.PulseEnd = Lead(k,target);
                if (k.PulseType == 0) { Say(k, "Pfft!", .32f); continue; }
                if (Melee(k.PulseType)) { Swing(k,false); continue; }
                if (k.PulseType == Zap) { Shock(k,target,k.PulseEnd); continue; }
                if (k.PulseType == Portal) { TryPortal(k); continue; }
                if (k.PulseType == Spikes) { LayStrip(k); continue; }
                FireRounds(k);
            }
            UpdateHooks();
        }

        void Mark(SimKart k, SimKart target, int kind, int strength = 0)
        {
            k.ConfirmedAt = Time;
            k.PulseTarget = target.Seat;
            // Route arcade knockback through normal road movement so
            // scenery still stops the slide. Repeated marks never stack it.
            int side = target.Lane == 0 ? (target.Id%2==0 ? -1 : 1) : Math.Sign(target.Lane);
            target.Shove = side * Math.Min(68, target.Speed * 4);
            target.BumpedAt = Time;
            target.BumpForce = 1;
            target.TaggedAt = Time;
            int marks = strength>0 ? strength : Marks[kind];
            int armor = target.Armor;
            Hurt(target, marks * (target.Running ? 16 : 9), marks * 7);
            k.GunHitTick = Tick;
            if (armor > 0 && target.Armor == 0) k.ArmorBreakTick = Tick;
            if (target.Down || (!target.Running && target.Damage + marks >= EjectAt))
            {
                k.FinishHitTick = Tick;
                k.EjectedDriver = !target.Down;
            }
            if (target.Running) return;
            target.Damage += marks;
            if (target.Damage < EjectAt) return;
            // Park the original vehicle exactly where its driver was
            // bounced out. A rival may claim it once the landing ends.
            Toss(target, new SimParked(target), -1, target.Lane > 0 ? -1 : 1);
            target.ProtectedUntil = Time + TossDuration;
            target.ReturnAt = !LeMans && target.CPU ? Time + SwapReturn : -1;
            Say(target, "Ejected!", 1.1f);
        }
    }
}
