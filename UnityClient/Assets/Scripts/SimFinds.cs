using System;

namespace SundayServiceKart
{
    public sealed class SimFind
    {
        public float Distance, Lane, X, Y, Z, Yaw, Ready = -3;
        public bool Indoor;
        public int Kind;
    }

    public sealed partial class SimRace
    {
        // Star badges are a separate inventory from the kart's item reel.
        // A driver keeps accumulated marks when they voluntarily change cars.
        public const int EjectAt = 6;
        public static readonly string[] FindNames = { "BB gun", "SMG", "Shotgun", "Assault rifle" };
        static readonly int[] Energy = { 6, 16, 5, 8 };
        static readonly int[] Marks = { 0, 1, 3, 2 };
        static readonly float[] Beat = { .35f, .12f, .66f, .31f };
        static readonly int[] BadgeOrder = { 1, 2, 0, 3, 2, 0, 1, 3 };
        public SimFind[] Finds { get; private set; } = Array.Empty<SimFind>();

        // Each pair is a station and signed offset measured against the
        // exported course. Openings face the route, away from the back wall.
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
        };

        void BuildFinds()
        {
            if (Trial || Track.Terrain == null || Track.Id < 0 || Track.Id >= Hideouts.Length) return;
            float[] locations = Hideouts[Track.Id];
            Finds = new SimFind[locations.Length / 2];
            for (int i = 0; i < Finds.Length; i++)
            {
                float d = locations[2*i], lane = locations[2*i+1];
                var p = Sample(d, lane);
                float yaw = Angle(p.Yaw - Math.Sign(lane) * Pi / 2);
                Finds[i] = new SimFind {
                    X = p.X, Z = p.Z, Y = TerrainPose(p.X, p.Z, yaw).Y, Yaw = yaw,
                    Distance = d, Lane = lane, Indoor = i != 2 && i != 6,
                    Kind = BadgeOrder[(i + Track.Id) % BadgeOrder.Length]
                };
            }
        }

        // Guidance is local to a runner. Don't reveal the contents or point
        // at a stop that another racer has already emptied.
        public SimFind NearestFind(SimKart k)
        {
            if (!k.Running || k.Find >= 0 || k.Finished >= 0 || Complete ||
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
        // controller stick transmits 0x88, so releasing it holds the view.
        static int Stick(float axis) => 8 + (int)Math.Round(Clamp(axis,-1,1)*7);
        public static int PackAim(float x, float y) => (Stick(x)<<23) | (Stick(y)<<27);
        static float Response(int nibble)
        {
            float a = nibble == 0 ? 0 : (nibble-8)/7f;
            return a*(.29f+.71f*Math.Abs(a));
        }

        static void ReadAim(SimKart k,int packet)
        {
            int axes = packet >> 23;
            k.PadAiming = axes > 0 && k.Find >= 0;
            if (!k.PadAiming) { k.AimPitch = k.Strafe = 0; return; }
            k.Heading = k.Motion = Angle(k.Heading + Response(axes & 15)*3.8f*Dt);
            k.AimPitch = Clamp(k.AimPitch + Response(axes>>4)*1.9f*Dt,-.49f,.62f);
        }

        static SimPose AimPoint(SimKart k,SimKart rival)
        {
            if (rival != null) return new SimPose { X=rival.X, Y=rival.Y+1.55f, Z=rival.Z };
            float range = 48*Cos(k.AimPitch);
            return new SimPose { X=k.X+Sin(k.Heading)*range, Y=k.Y+1.6f+48*Sin(k.AimPitch), Z=k.Z+Cos(k.Heading)*range };
        }

        public SimPose AimPoint(SimKart k) => AimPoint(k,BadgeTarget(k));

        public SimKart BadgeTarget(SimKart k)
        {
            if (!k.Running || k.Find < 0 || k.Uses == 0 || k.Finished >= 0) return null;
            float fx = Sin(k.Heading), fz = Cos(k.Heading), best = float.PositiveInfinity;
            SimKart target = null;
            foreach (var rival in Karts)
            {
                if (!InVehicle(rival) || rival.ProtectedUntil > Time) continue;
                float dx = rival.X-k.X, dz = rival.Z-k.Z, d2 = dx*dx+dz*dz;
                float ahead = fx*dx + fz*dz;
                if (d2 > 48*48 || ahead < 0) continue;
                if (k.PadAiming)
                {
                    // Prefer the kart closest to the reticle. The margin
                    // grows slightly at range, with no lock on a previous hit.
                    float dy = rival.Y - k.Y - .05f;
                    float range = ahead*Cos(k.AimPitch) + dy*Sin(k.AimPitch);
                    if (range <= 0 || d2+dy*dy > 48*48) continue;
                    float miss = Math.Max(0, d2 + dy*dy - range*range);
                    float radius = 1.4f + range*.067f;
                    float error = miss/(radius*radius) + range*.001f;
                    if (miss > radius*radius || error >= best) continue;
                    best = error;
                    target = rival;
                    continue;
                }
                if (Math.Abs(k.Y-rival.Y)>4 || ahead*ahead < .27f*d2) continue;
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
            for (int i = 0; i < Humans; i++)
            {
                SimKart k = Karts[i];
                if (k.CPU || !k.Running || k.Finished >= 0 || Time < k.TossedAt + TossDuration ||
                    k.Hit > Time || k.Height > 1.6f) continue;
                foreach (SimFind f in Finds)
                {
                    if (Time < f.Ready || Math.Abs(f.Y-k.Y) > 2) continue;
                    float dx = k.X-f.X, dz = k.Z-f.Z;
                    if (dx*dx + dz*dz > 1.85f*1.85f) continue;
                    k.Find = f.Kind;
                    k.Uses = Energy[f.Kind];
                    k.FoundAt = Time;
                    f.Ready = Time + 16;
                    Say(k, FindNames[f.Kind] + "!", 1.1f);
                    break;
                }

                int packet = Read(controls,i);
                ReadAim(k,packet);
                int edges = packet >> 5;
                if (k.Find < 0 || (edges & (128|64|32|8)) != 64 || Time < k.PulseAt + Beat[k.Find]) continue;
                var target = BadgeTarget(k);
                if (target == null && !k.PadAiming && k.Find != 0) continue;
                k.PulseAt = Time;
                k.PulseType = k.Find;
                k.PulseTarget = target == null ? -1 : target.Seat;
                k.PulseX = k.X; k.PulseY = k.Y; k.PulseZ = k.Z;
                k.PulseEnd = AimPoint(k,target);
                if (--k.Uses == 0) k.Find = -1;
                if (k.PulseType == 0) { Say(k, "Pfft!", .32f); continue; }
                if (target == null) continue;
                target.TaggedAt = Time;
                target.Damage += Marks[k.PulseType];
                if (target.Damage < EjectAt) continue;
                // Park the original vehicle exactly where its driver was
                // bounced out. A rival may claim it once the landing ends.
                Toss(target, new SimParked(target), -1, target.Lane > 0 ? -1 : 1);
                target.ProtectedUntil = Time + TossDuration;
                target.ReturnAt = target.CPU ? Time + SwapReturn : -1;
                Say(target, "Ejected!", 1.1f);
                Say(k, "Pop goes the driver!", 1.2f);
            }
        }
    }
}
