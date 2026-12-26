using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Everything a driver can grab after hopping out. Blaster stands never
    // run out. A prize box is shared, and refills like the road crates.
    public sealed partial class SimRace
    {
        public sealed class Pickup
        {
            public readonly float Distance, Lane;
            public readonly int Cut;
            // Zero for a prize box.
            public int Gun { get; internal set; }
            public readonly SimPose At;
            internal int Ready;
            internal Pickup(float distance, float lane, int cut, SimPose at)
            {
                Distance = distance;
                Lane = lane;
                Cut = cut;
                At = at;
            }
        }

        public readonly List<Pickup> GunPickups = new List<Pickup>(), PrizeBoxes = new List<Pickup>();
        public const int PickupRefill = 3*60;
        public int BoxAge(Pickup box) => Tick - box.Ready;
        public bool BoxAvailable(Pickup box) => !Trial && BoxAge(box) >= 0;
        const float VergeLane = 17.35f, KerbLane = 12.9f, CutVerge = 7.6f;
        const int RowGap = 32;
        SimPose[] crateAt;

        // Each row has a blaster on one side and a prize on the other, then
        // swaps. Both sides get one of each every 64 m. Extra rows wait at the
        // start and on the approach to a balloon challenge.
        void BuildGunPickups()
        {
            var rows = new List<(float D, int Index)>();
            for (int i = 0; i < 5; i++) rows.Add((9+6*i,i));
            foreach (var station in Stations)
                if (station.Type == SimStation.Pop)
                    for (int i = 0; i < 3; i++) rows.Add((station.D-44+7*i,i));
            int special = rows.Count, n = 0;
            for (float d = 9+4*6+RowGap*.75f; d < Length-24; d += RowGap, n++)
            {
                bool near = false;
                for (int i = 0; i < special; i++) near |= Math.Abs(rows[i].D-d) < RowGap*.5f;
                if (!near) rows.Add((d,n));
            }
            foreach (var row in rows)
                for (int side = -1; side <= 1; side += 2)
                    Place((row.Index%2 == 0) == (side > 0) ? GunPickups : PrizeBoxes,row.D,side,-1);

            // A shortcut can run far from the main road.
            for (int cut = 0; cut < Track.Cuts.Length; cut++)
            {
                var branch = Track.Cuts[cut];
                float step = 15*Ratio(cut);
                int side = 1;
                for (float d = branch.Start+step; d < branch.End; d += step)
                    foreach (var list in new[] { GunPickups,PrizeBoxes })
                    {
                        var p = Sample(d,0,cut);
                        if (Nearest(list,p.X,p.Z) < 26*26) continue;
                        if (Place(list,d,side,cut) || Place(list,d,-side,cut)) side = -side;
                    }
            }
            Comparison<Pickup> order = (a,b) => a.Distance != b.Distance ?
                a.Distance.CompareTo(b.Distance) : a.At.X.CompareTo(b.At.X);
            GunPickups.Sort(order);
            PrizeBoxes.Sort(order);
            // Neighbouring stands always hold different blasters.
            int[] types = { SMG, Shotgun, Carbine, Rifle, Plasma, Gatling, Sniper, Cannon, RPG, Lever };
            for (int i = 0; i < GunPickups.Count; i++) GunPickups[i].Gun = types[i%types.Length];

            crateAt = new SimPose[3*Track.Pads.Length];
            for (int i = 0; i < crateAt.Length; i++) crateAt[i] = Sample(Track.Pads[i/3].D,4*(i%3-1));
        }

        static float Nearest(List<Pickup> list, float x, float z)
        {
            float best = float.PositiveInfinity;
            foreach (var p in list) best = Math.Min(best,(p.At.X-x)*(p.At.X-x)+(p.At.Z-z)*(p.At.Z-z));
            return best;
        }

        // Neither bonus course has open grass. One floats, the other is fenced.
        bool Verges => Track.Id != CloudCarnival && Track.Id != PumpkinParade;

        // Search either way along the grass. A bridge or a tunnel has none,
        // so fall back to the kerb, outside the driving line.
        bool Place(List<Pickup> list, float stop, int side, int cut)
        {
            float scale = Ratio(cut);
            foreach (float lane in cut >= 0 ? new[] { CutVerge } : Verges ? new[] { VergeLane,KerbLane } : new[] { KerbLane,VergeLane })
                for (int i = 0; i <= 24; i++)
                {
                    float d = stop + (i%2 == 0 ? 1 : -1)*((i+1)/2)*scale;
                    if (d < 6 || d > Length-6 || Crowded(d,side*lane,cut) ||
                        !StandClear(d,side*lane,cut,out var at)) continue;
                    if (Math.Min(Nearest(GunPickups,at.X,at.Z),Nearest(PrizeBoxes,at.X,at.Z)) < 5*5) continue;
                    list.Add(new Pickup(d,side*lane,cut,at));
                    return true;
                }
            return false;
        }

        // Leave room around hoops, gates, balloons and high-five friends.
        bool Crowded(float d, float lane, int cut)
        {
            if (cut >= 0) return false;
            foreach (var s in Stations)
                if (Math.Abs(s.D-d) < 5 || (s.Type == SimStation.Ramp && Math.Abs(s.D+HoopOffset-d) < 5)) return true;
            foreach (var p in Pals)
                if (Math.Abs(p.D-d) < 7 && p.Lane*lane > 0) return true;
            return false;
        }

        bool StandClear(float d, float lane, int cut, out SimPose at)
        {
            var end = Sample(d,lane,cut);
            at = TerrainPose(end.X,end.Z,end.Yaw,end.Y);
            // Check the full rendered ribbon, including bridges, both arms
            // of a hairpin and every shortcut, not just this sample's lane.
            // Under a bridge, the deck above rules a stand out as well.
            bool kerb = cut < 0 && Math.Abs(lane) < VergeLane;
            if ((kerb ? OnTarmac(at.X,at.Z) : RoadEdge(At(at.X,at.Z),at.X,at.Z,out _,float.MaxValue) < 2) ||
                SolidAt(at.X,at.Y,at.Z,1.5f)) return false;
            var start = Sample(d,0,cut);
            var from = FootGround(start.X,start.Z,start.Yaw,start.Y);
            for (int i = 1; i <= 20; i++)
            {
                var p = Between(start,at,i/20f);
                var to = FootGround(p.X,p.Z,start.Yaw,from.Y);
                if (!ClearStep(from,to)) return false;
                from = to;
            }
            return true;
        }

        bool OnTarmac(float x, float z)
        {
            var cell = At(x,z);
            if (cell == null) return false;
            foreach (var edge in cell.Roads)
            {
                float reach = edge.Line == 0 ? 12 : 6.9f;
                if (SegmentDistance(edge,x,z,out _,out _,out _) < reach*reach) return true;
            }
            return false;
        }

        bool Touching(SimKart k, SimPose at, float reach)
        {
            float x = at.X-k.X, z = at.Z-k.Z;
            return x*x+z*z <= reach*reach && Math.Abs(k.Y-at.Y) <= 2.5f && ClearReach(k,at);
        }

        // Stands, prize boxes, road crates and coins, all by touch.
        void Forage(SimKart k)
        {
            if (!k.Running || k.Flying || k.Height > 1.7f || k.Hit > Time) return;
            foreach (var p in GunPickups)
            {
                if (p.Gun == k.Gun || !Touching(k,p.At,2)) continue;
                k.Gun = p.Gun;
                k.BurstLeft = 0;
                Say(k, GunName(k.Gun) + "!");
                break;
            }
            // A farm magnet reaches for coins from the verge.
            float reach = k.Magnet > Time ? 14 : 1.7f;
            foreach (var c in Coins)
                if (c.Active && Math.Abs(c.X-k.X) < reach && Math.Abs(c.Z-k.Z) < reach && Math.Abs(c.Y-k.Y) < 4)
                    TakeCoin(k,c);
            if (Trial) return;
            foreach (var p in PrizeBoxes)
            {
                if (k.ReserveItem >= 0) return;
                if (!BoxAvailable(p) || !Touching(k,p.At,2)) continue;
                p.Ready = Tick + PickupRefill;
                RollItem(k,k.Item >= 0);
            }
            for (int i = 0; i < crateAt.Length && k.ReserveItem < 0; i++)
            {
                if (Track.Pads[i/3].Type != 0 || !CrateAvailable(i/3,i%3) || !Touching(k,crateAt[i],2)) continue;
                crateReady[i] = Tick + PickupRefill;
                RollItem(k,k.Item >= 0);
            }
        }

        // A boost turns into quick feet. All the toys, splashes and shields
        // work just as they do from a kart, aimed where the driver looks.
        bool SpeedShoes(SimKart k, int type)
        {
            float seconds = type == 3 ? 5 : type == 5 ? 4 : type == 9 ? 1.8f : type == 10 ? 8 : 0;
            if (seconds == 0) return false;
            k.SprintPace = type == 9 ? 2.2f : type == 10 ? 1.4f : 1.9f;
            k.Sprint = Time + seconds;
            if (type == 5) k.Shield = Time + 5;
            if (type == 10) k.Magnet = Time + 8;
            if (k.Item == 9) k.UseAt = Time + 1.9f;
            return true;
        }
    }
}
