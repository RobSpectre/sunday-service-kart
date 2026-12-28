using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        // Skip the last three prizes, whoever is in front.
        internal readonly int[] Recent = { -1,-1,-1 };
        // On foot, cider and peppers are speed shoes.
        public float Sprint;
        internal float SprintPace = 1;
    }

    public sealed partial class SimRace
    {
        // Power of each prize in Deck order, from a peel to drop behind you
        // (0) to the comeback prizes (4). The storm chaser is a 4 as well.
        // The browser has the same two tables in pickups.js. Change both.
        internal static readonly int[] Power = {
            1, // Puzzle cube
            0, // Mud pail
            2, // Tumbleweed
            1, // Hot cider
            3, // Rooster
            4, // Lucky shoe
            1, // Cowbell
            3, // Corn volley
            3, // Twister
            4, // Fire peppers
            0, // Farm magnet
            0, // Prickly pear
            0, // Pumpkin bounce
            2, // Bouncy mallet
            2, // Paint balloon
            3, // Paint barrel
            2  // Splash pad
        };
        // Chance of each prize at the front, the middle and the back of the
        // field, by power. Places in between blend the two nearest rows.
        internal static readonly int[,] Odds = {
            { 10, 6, 0, 0,  0 },
            {  5, 6, 8, 5,  2 },
            {  1, 1, 4, 9, 16 }
        };

        // Whole numbers only, so both games and every machine agree.
        internal const int Cowbell = 6;

        // Skip the bell in the first-lap animation as well as both prize slots.
        public static int ReelFace(int frame, int lap)
        {
            if (lap >= 2) return Deck[frame % Deck.Length];
            int i = frame % (Deck.Length - 1);
            return Deck[i < Cowbell ? i : i + 1];
        }

        internal static int PrizeWeight(int item, int place, int racers, int lap)
        {
            int power = Power[item], span = racers-1, at = 2*(place-1);
            if (span <= 0) span = at = 1;
            int weight = at <= span ? Odds[0,power]*(span-at) + Odds[1,power]*at
                : Odds[1,power]*(2*span-at) + Odds[2,power]*(at-span);
            // Double the other weights to halve the bell without rounding.
            if (Deck[item] == Cowbell) return lap >= 2 ? weight : 0;
            return weight * 2;
        }

        // Mix the seed, driver and draw number. The order in which rivals
        // reach the crates never changes anybody else's prize.
        int DrawPrize(SimKart k)
        {
            int total = 0;
            for (int i = 0; i < Deck.Length; i++)
                if (Array.IndexOf(k.Recent,Deck[i]) < 0) total += PrizeWeight(i,k.Place,Karts.Length,k.Lap);
            int roll = (int)((ulong)PrizeKey(k,-2-k.DrawCount) * (ulong)total >> 32);
            for (int i = 0; ; i++)
            {
                if (Array.IndexOf(k.Recent,Deck[i]) >= 0) continue;
                roll -= PrizeWeight(i,k.Place,Karts.Length,k.Lap);
                if (roll < 0) return Deck[i];
            }
        }

        internal void RollItem(SimKart r, bool reserve = false)
        {
            int type = DrawStorm(r) ? Chaser : DrawPrize(r);
            r.Recent[r.DrawCount++ % r.Recent.Length] = type;
            float ready = Time + 1.05f;
            float useAt = ready + .24f + .013f*(PrizeKey(r,r.DrawCount)%49);
            r.StorePrize(type, type == 9 ? 3 : 0, ready, useAt, reserve);
        }
    }
}
