using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public int CollectedCoins { get; internal set; }
        public float UsedAt = -100;
        public int UsedItem = -1;
    }

    public sealed class SimCoin
    {
        public float X, Y, Z, Distance, Lane;
        public int Cut, PulledBy = -1;
        public bool Active = true;
        internal float Return;
    }

    public sealed partial class SimRace
    {
        // Keep the original asset IDs so the crate effects and magnet
        // animation match the same pickup in every viewport.
        public static readonly int[] Deck = { 3, 5, 10 };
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
        public int CrateAge(int pad, int column) => Tick - crateReady[3*pad+column];
        public bool CrateAvailable(int pad, int column) => !Trial && CrateAge(pad,column) >= 0;

        void TakeCoin(SimKart k, SimCoin coin)
        {
            bool magnet = k.Magnet > Time;
            coin.Active = false;
            coin.PulledBy = magnet ? k.Seat : -1;
            coin.Return = Time + 4;
            k.Coins = Math.Min(SimKart.CoinLimit, k.Coins + 1);
            if (!Trial) k.CollectedCoins++;
            if (magnet) Boost(k, 44, .39f);
        }

        static void StartRamp(SimKart r, float at, float lane, float railLength = 0)
        {
            r.OnRamp = true;
            r.RampStart = at;
            r.RampLane = lane;
            r.GrabRail = railLength > 0;
            r.RailEnd = at + railLength;
            r.QueuedTrick = 0;
        }

        void Collect(SimKart r, float old)
        {
            PassGates(r,old);
            if (r.Height > 1.7f) return;
            float moved = r.Distance - old;
            foreach (SimCoin coin in Coins)
            {
                if (!coin.Active || coin.Cut != r.Cut || (r.Magnet <= Time && Math.Abs(coin.Lane - r.Lane) > 1.85f)) continue;
                float gap = Wrap(coin.Distance - old);
                if (gap <= 0 || gap > moved) continue;
                TakeCoin(r, coin);
                if (!r.Rail) r.Speed = Math.Min(Math.Max(r.Speed, r.TopSpeed), r.Speed + 1.7f);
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
                    if (Math.Abs(r.Lane) >= 5.8f || !CrateAvailable(i,column)) continue;
                    crateReady[3*i+column] = Tick + 3*60;
                    CollectPrize(r);
                }
                else if (Math.Abs(r.Lane - pad.X) < (pad.Type == 2 ? 2.55f : 2.75f))
                    StartRamp(r,old + gap,pad.X,pad.Type == 2 ? pad.Size : 0);
            }
        }

        // Mix the full seed before shuffling. One LCG step by itself gives
        // the same opening prize for hundreds of consecutive race seeds.
        uint PrizeKey(SimKart k, int draw)
        {
            unchecked
            {
                uint x = seed ^ ((uint)(k.Id+1)*0x9e3779b9u) ^ ((uint)draw*0xb5297a4du);
                x = (x^(x>>16))*0x85ebca6bu;
                x = (x^(x>>13))*0xc2b2ae35u;
                return x^(x>>16);
            }
        }

        // Per-driver bags guarantee a fair mix, independent of the order in
        // which rivals pick up crates.
        void CollectPrize(SimKart r)
        {
            int[] bag = r.Bag;
            if (r.BagLeft == 0)
            {
                uint state = PrizeKey(r,r.DrawCount);
                for (int i = 0; i < bag.Length; i++) bag[i] = Deck[i];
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
            r.UsedAt = Time;
            r.UsedItem = r.Last = bag[--r.BagLeft];
            switch (r.UsedItem)
            {
                case 3: Boost(r,53,2.45f,4); Say(r,"Speed boost!"); break;
                case 5: r.Shield = Time + 3.6f; Boost(r,56,1.55f); Say(r,"Lucky shoe!"); break;
                case 10: r.Magnet = Time + 8; Boost(r,45,1.15f); Say(r,"Coin magnet!"); break;
            }
        }

        void UpdateCoins()
        {
            foreach (SimCoin c in Coins)
                if (!c.Active && Time >= c.Return) c.Active = true;
        }
    }
}
