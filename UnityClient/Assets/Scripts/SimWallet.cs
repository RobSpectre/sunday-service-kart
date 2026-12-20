using System;

namespace SundayServiceKart
{
    // One wallet per local seat, independent of the driver and chassis.
    // Only the packed purchase enters the race. Money never affects the clock.
    public sealed class SimWallet
    {
        public const int Start = 1000, Limit = 99999, Choices = 22, CoinValue = 10;
        // Keep these wire IDs and prices in step with the v20 relay.
        static readonly int[] Gear = new int[Choices] { -1, SimRace.Zap, 1, 2, SimRace.Sniper,
            SimRace.Gatling, 3, SimRace.RPG, SimRace.Cannon, SimRace.Carbine,
            SimRace.Lever, SimRace.Plasma, SimRace.Portal, SimRace.Spikes,
            SimRace.GolfClub, SimRace.HockeyStick, SimRace.WireBat,
            SimRace.SnapHook, SimRace.Grapple, SimRace.SmokeGrenade, SimRace.Claymore, SimRace.SpringPad };
        static readonly int[] Prices = new int[Choices] { 0, 200, 350, 450, 650, 800, 550, 950, 400, 600,
            500, 700, 850, 300, 250, 300, 400, 450, 500, 300, 450, 350 };
        static readonly int[] Purses = { 1000, 850, 700, 600, 500, 400 };
        public int Cash { get; private set; } = Start;
        public int Prize { get; private set; }
        public int CoinCash { get; private set; }
        public static int Weapon(int kit) => Gear[kit % Choices];
        public static int Armor(int kit) => 50 * (kit / Choices);
        public static int Cost(int kit) => Prices[kit % Choices] + 250 * (kit / Choices);
        public static bool Valid(int kit) => kit >= 0 && kit < Choices * 3;
        public bool CanBuy(int kit) => Valid(kit) && Cost(kit) <= Cash;
        // One armor stand cycles the available tiers. Always allow removing
        // the current vest, even when upgrading it would exceed the budget.
        public int Offer(int kit, int stand)
        {
            int weapon = kit % Choices;
            if (stand == Choices)
            {
                int upgrade = kit + Choices;
                return CanBuy(upgrade) ? upgrade : kit >= Choices ? weapon : upgrade;
            }
            return kit - weapon + (stand == weapon ? 0 : stand);
        }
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
