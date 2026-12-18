using System;

namespace SundayServiceKart
{
    // One wallet per local seat, independent of the driver and chassis.
    // Only the packed purchase enters the race. Money never affects the clock.
    public sealed class SimWallet
    {
        public const int Start = 1000, Limit = 99999, Choices = 6, CoinValue = 10;
        static readonly int[] Gear = { -1, SimRace.Zap, 1, 2, SimRace.Sniper, SimRace.Gatling };
        static readonly int[] Prices = { 0, 200, 350, 450, 650, 800 };
        static readonly int[] Purses = { 1000, 850, 700, 600, 500, 400 };
        public int Cash { get; private set; } = Start;
        public int Prize { get; private set; }
        public int CoinCash { get; private set; }
        public static int Weapon(int kit) => Gear[kit % Choices];
        public static int Armor(int kit) => 50 * (kit / Choices);
        public static int Cost(int kit) => Prices[kit % Choices] + 250 * (kit / Choices);
        public bool CanBuy(int kit) => kit >= 0 && kit < Choices * 3 && Cost(kit) <= Cash;
        public void Buy(int kit)
        {
            if (!CanBuy(kit)) throw new ArgumentException("Invalid loadout");
            Cash -= Cost(kit);
        }
        public void Award(SimKart k)
        {
            CoinCash = CoinValue * k.CollectedCoins;
            Prize = CoinCash + (k.Finished >= 0 ? Purses[k.Place-1] : 0);
            Cash = Math.Min(Limit, Cash+Prize);
        }
    }
}
