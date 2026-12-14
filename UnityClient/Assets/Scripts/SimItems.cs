using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed class SimItem
    {
        public const int Wrench = 15;
        public int Type, Owner, Cut;
        public float X, Y, Z, Yaw, Life, Distance, Lane, Age;
        internal int Side, Struck;
        internal float StartX, StartY, StartZ, EndX, EndY, EndZ, Flight;
    }

    public sealed class SimCoin
    {
        public float X, Y, Z, Distance, Lane;
        public int Cut;
        public bool Active = true;
        internal float Return;
    }

    public sealed partial class SimRace
    {
        public static readonly string[] ItemNames = {
            "Idiot Cube", "Mud pail", "Tumbleweed", "Hot cider", "Rooster", "Lucky shoe",
            "Cowbell", "Corn volley", "Twister", "Fire peppers", "Farm magnet",
            "Prickly Pear", "Pumpkin Bounce", "Beer can", "Temperance token", "Wrench"
        };
        public readonly List<SimItem> Items = new List<SimItem>();
        public SimCoin[] Coins { get; private set; }

        void AddCoin(List<SimCoin> coins, float d, float lane, int cut)
        {
            SimPose p = Sample(d, lane, cut);
            coins.Add(new SimCoin { Distance = d, Lane = lane, Cut = cut, X = p.X, Y = p.Y + 1, Z = p.Z });
        }

        void BuildCoins()
        {
            var coins = new List<SimCoin>();
            int n = 0;
            for (float center = 123; center < Length - 45; center += 155, n++)
            {
                float bend = Angle(Sample(center + 18).Yaw - Sample(center - 19).Yaw);
                float lane = Math.Abs(bend) > 0.07f ? Math.Sign(bend) * 3.65f : n % 3 == 0 ? 0 : n % 3 == 1 ? -3.8f : 3.8f;
                for (int j = -1; j <= 1; j++)
                {
                    float d = center + j * 15;
                    bool blocked = false;
                    foreach (SimPad p in Track.Pads)
                        if (Math.Abs(p.D - d) < 8 || (d >= p.D && d < p.D + p.Size + 3)) { blocked = true; break; }
                    if (!blocked) AddCoin(coins, d, lane * (j == 0 ? 1 : 0.84f), -1);
                }
            }
            for (int k = 0; k < Track.Cuts.Length; k++)
            {
                SimCut c = Track.Cuts[k];
                for (int j = -1; j <= 1; j++)
                    AddCoin(coins, (c.Start + c.End) / 2 + j * Math.Min(16 * Ratio(k), (c.End - c.Start) / 4), 0, k);
            }
            Coins = coins.ToArray();
        }

        // One shared cooldown per individual question box, in simulation ticks.
        readonly int[] crateReady;
        public bool CrateAvailable(int pad, int column) => !Trial && Tick >= crateReady[3*pad+column];

        void Collect(SimKart r, float old)
        {
            if (r.Walking || r.Wall != 0 || r.Height > 1.7f) return;
            float moved = r.Distance - old;
            foreach (SimCoin coin in Coins)
            {
                if (!coin.Active || coin.Cut != r.Cut || (r.Magnet <= Time && Math.Abs(coin.Lane - r.Lane) > 1.85f)) continue;
                float gap = Wrap(coin.Distance - old);
                if (gap <= 0 || gap > moved) continue;
                coin.Active = false;
                coin.Return = Time + 4;
                r.Coins = Math.Min(SimKart.CoinLimit, r.Coins + 1);
                if (r.Magnet > Time) Boost(r, 44, 0.39f);
                if (!r.Rail && r.Hit <= Time) r.Speed = Math.Min(Math.Max(r.Speed, r.TopSpeed), r.Speed + 1.7f);
            }
            if (r.Cut >= 0 || r.Air > 0 || r.Rail || r.OnRamp) return;
            for (int i=0; i<Track.Pads.Length; i++)
            {
                SimPad pad=Track.Pads[i];
                float gap = Wrap(pad.D - old);
                if (gap <= 0 || gap > moved) continue;
                if (pad.Type == 0)
                {
                    int column = r.Lane < -2 ? 0 : r.Lane < 2 ? 1 : 2;
                    if (r.Item >= 0 || Math.Abs(r.Lane) >= 5.8f || !CrateAvailable(i,column)) continue;
                    crateReady[3*i+column] = Tick + 10*60;
                    RollItem(r);
                }
                else if (Math.Abs(r.Lane - pad.X) < (pad.Type == 2 ? 2.55f : 2.75f))
                {
                    r.OnRamp = true;
                    r.RampStart = old + gap;
                    r.RampLane = pad.X;
                    r.GrabRail = pad.Type == 2;
                    r.RailEnd = old + gap + pad.Size;
                    r.QueuedTrick = 0;
                }
            }
        }

        // Per-driver bags guarantee a fair mix, independent of the order in
        // which rivals pick up crates or enter and leave an online game.
        internal void RollItem(SimKart r)
        {
            int[] bag = r.Bag;
            if (r.BagLeft == 0)
            {
                uint state = unchecked(seed + (uint)(r.Id + 1) * 1664525u + (uint)(r.DrawCount + 1) * 1013904223u);
                for (int i = 0; i < bag.Length; i++) bag[i] = i;
                for (int i = bag.Length - 1; i > 0; i--)
                {
                    state = Next(state);
                    int j = (int)(((ulong)state * (ulong)(i + 1)) >> 32);
                    int tmp = bag[i]; bag[i] = bag[j]; bag[j] = tmp;
                }
                r.BagLeft = bag.Length;
                if (bag[bag.Length - 1] == r.Last)
                {
                    bag[bag.Length - 1] = bag[0];
                    bag[0] = r.Last;
                }
            }
            r.DrawCount++;
            r.Last = r.Item = bag[--r.BagLeft];
            r.Ready = Time + 1.05f;
            r.UseAt = Time + 1.8f + r.Seat * 0.54f;
            r.Peppers = r.Item == 9 ? 3 : 0;
        }

        void Use(SimKart r)
        {
            if (r.Running && (r.Find >= 0 || r.PulseAt == Time)) return;
            if (r.Item < 0 || Time < r.Ready || r.Finished >= 0) return;
            int type = r.Item;
            if ((!Trial && type != 9) || --r.Peppers <= 0) r.Item = -1;
            Say(r, ItemNames[type] + "!");
            switch (type)
            {
                case 3: Boost(r, 53, 2.45f); return;
                case 5: r.Shield = Time + 5; r.Hit = 0; Boost(r, 57, 5); return;
                case 6:
                    for (int i = Items.Count - 1; i >= 0; i--)
                    {
                        SimItem o = Items[i];
                        if (o.Cut == r.Cut && Math.Abs(Gap(o.Distance - r.Distance)) < 23 * Ratio(r.Cut)) Items.RemoveAt(i);
                    }
                    foreach (SimKart other in Karts)
                        if (other != r && other.Cut == r.Cut && Math.Abs(Gap(other.Distance - r.Distance)) < 23 * Ratio(r.Cut))
                            Hit(other, "Cowbell!", 0.74f, 0.57f);
                    return;
                case 9: Boost(r, 50, 0.96f); r.UseAt = Time + 1.13f; return;
                case 10: r.Magnet = Time + 7; return;
            }
            int count = type == 7 ? 1 : 0;
            for (int side = -count; side <= count; side++)
            {
                var item = new SimItem {
                    Owner = r.Seat, Type = type, Lane = r.Lane, Distance = r.Distance, Cut = r.Cut,
                    Life = type == 1 ? 23 : type == 7 ? 3.5f : 5,
                    Side = type == 12 ? r.Lane > 0 ? -1 : 1 : side
                };
                if (type == 1) MoveItem(item, -3);
                Items.Add(item);
            }
        }

        // Travel at constant physical speed across the two route metrics.
        // Rear items unwind the same branch through its entrance.
        void MoveItem(SimItem item, float distance)
        {
            if (item.Cut >= 0)
            {
                SimCut c = Track.Cuts[item.Cut];
                float toJoin = (distance < 0 ? c.Start : c.End) - Wrap(item.Distance);
                float inside = toJoin / Ratio(item.Cut);
                if (Math.Abs(distance) < Math.Abs(inside))
                {
                    item.Distance += distance * Ratio(item.Cut);
                    if (item.Type == 12) Bounce(item, Math.Abs(distance) * 0.3f, CutPavement - .25f);
                    return;
                }
                if (item.Type == 12) Bounce(item, Math.Abs(inside) * 0.3f, CutPavement - .25f);
                item.Distance += toJoin;
                item.Lane += c.Lane;
                item.Cut = -1;
                distance -= inside;
            }
            item.Distance += distance;
            if (item.Type == 12) Bounce(item, Math.Abs(distance) * 0.3f, Pavement - .25f);
        }

        static void Bounce(SimItem item, float travel, float edge)
        {
            item.Lane = Clamp(item.Lane, -edge, edge) + item.Side * travel;
            if (Math.Abs(item.Lane) < edge) return;
            item.Side = -Math.Sign(item.Lane);
            item.Lane = -item.Side * (2 * edge - Math.Abs(item.Lane));
        }

        void Guide(SimItem item)
        {
            int type = item.Type;
            int direction = type == 11 || type == 12 ? -1 : 1;
            float speed = type == 0 ? 101 : type == 4 ? 114 : type == 7 ? 117 : type == 8 ? 108 :
                type == 11 ? 47 : type == 12 ? 36 : 94;
            if (type != 1) MoveItem(item, direction * speed * PaceScale * Dt);
            float edge = (item.Cut >= 0 ? CutPavement : Pavement) - .25f;
            if (type == 8) item.Lane = edge * 0.83f * Sin(item.Age * 4.6f);
            if (type == 7) item.Lane += item.Side * Dt * 7.4f;
            if (type == 2 || type == 4 || type == 11)
            {
                float closest = type == 11 ? 165 : Length;
                float goal = item.Lane;
                foreach (SimKart other in Karts)
                {
                    if (other.Exploring || other.Seat == item.Owner || other.Cut != item.Cut || other.Finished >= 0 || other.Shield > Time) continue;
                    float gap = Wrap(direction * (other.Distance - item.Distance)) / Ratio(item.Cut);
                    if (gap >= closest) continue;
                    closest = gap;
                    goal = other.Lane;
                }
                float reach = Dt * (type == 4 ? 27 : type == 11 ? 14 : 12);
                item.Lane += Clamp(goal - item.Lane, -reach, reach);
            }
            item.Lane = Clamp(item.Lane, -edge, edge);
            SimPose p = Sample(item.Distance, item.Lane, item.Cut);
            item.X = p.X;
            item.Z = p.Z;
            item.Y = p.Y + (type == 0 ? .54f : type == 1 ? 0.04f : type == 12 ? 0.53f + 1.24f * Math.Abs(Sin(7 * item.Age)) : 0.75f);
            item.Yaw = p.Yaw + (direction < 0 ? Pi : 0);
        }

        bool Hit(SimKart r, string text, float seconds, float loss)
        {
            if (Time < r.TossedAt + TossDuration || Time < r.SeizedAt + GrabDuration || r.Exploring || r.Hit > Time || r.Shield > Time || r.Finished >= 0 || r.Wall != 0 || r.Rail || r.Air > 0) return false;
            r.Hit = Time + seconds;
            r.LastHit = Time;
            r.Boost = r.Turbo = 0;
            r.Speed *= loss;
            r.Coins = Math.Max(0, r.Coins - 2);
            r.Slide = r.Level = 0;
            r.JumpTicks = r.JumpLevel = 0;
            r.Charge = 0;
            Say(r, text);
            return true;
        }

        void UpdateItems()
        {
            foreach (SimCoin c in Coins) if (!c.Active && Time >= c.Return) c.Active = true;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                SimItem o = Items[i];
                o.Age += Dt;
                o.Life -= Dt;
                if (o.Type >= 13) TossPose(o);
                else Guide(o);
                bool mud = o.Type == 1;
                foreach (SimKart r in Karts)
                {
                    if (o.Owner == r.Seat || o.Cut != r.Cut || (o.Struck & (1 << r.Seat)) != 0) continue;
                    if (o.Type >= 13)
                    {
                        float dx = r.X - o.X, dz = r.Z - o.Z;
                        if (dx * dx + dz * dz > 3.24f || Math.Abs(r.Y + 0.8f - o.Y) > 1.1f) continue;
                    }
                    else
                    {
                        float width = o.Type == 0 ? 1.28f : mud ? 3.35f : o.Type == 8 ? 2.76f : o.Type == 7 ? 1.57f : 2.02f;
                        if (Math.Abs(Gap(r.Distance - o.Distance)) > 2.2f * Ratio(r.Cut) || Math.Abs(r.Lane - o.Lane) > width) continue;
                    }
                    float duration = mud ? 1.7f : o.Type >= 13 ? 0.66f : 1.18f;
                    if (!Hit(r, ItemNames[o.Type] + "!", duration, o.Type >= 13 ? 0.62f : 0.32f)) continue;
                    o.Struck |= 1 << r.Seat;
                    if (o.Type != 8) { o.Life = 0; break; }
                }
                if (o.Life <= 0) Items.RemoveAt(i);
            }
        }
    }
}
