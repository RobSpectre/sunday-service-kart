using System;

namespace SundayServiceKart
{
    // Three small goals for every course, the same three each time, and what
    // to praise everybody for afterwards. This only watches a race. Nothing
    // in it is read by the simulation, so online games can't drift apart.
    public sealed class SimDares
    {
        public const int PerCourse = 3;

        // What one driver got up to.
        public sealed class Tally
        {
            public int Turbos, Golds, CoinsLost, MostCoins, Feathers, Washes, Deer, KnockedOut, Items, Shortcuts;
            public float Sliding, Flying, Crawling, Airborne, Paint;
            public bool Rocket;
            internal int Coins, Cut = -1;
            internal float Turbo, FeathersAt = -100, SudsAt = -100, DeerAt = -100, UsedAt = -100, PaintOn;
            internal bool Crawled, Finished;
            public int Animals => Feathers+Deer;
        }

        sealed class Dare
        {
            internal string Text;
            // Some can be done on the way. Others are settled at the line.
            internal bool AtFinish;
            internal int Goal = 1;
            internal Func<SimKart,Tally,float> Count;
        }

        static readonly Dare[] easy = {
            new Dare { Text="Make a rocket start", Count=(k,t)=>t.Rocket ? 1 : 0 },
            new Dare { Text="Grab 25 coins", Goal=25, Count=(k,t)=>k.CollectedCoins },
            new Dare { Text="Use 4 items", Goal=4, Count=(k,t)=>t.Items },
            new Dare { Text="Tag racers with paint 5 times", Goal=5, Count=(k,t)=>k.PaintTags },
            new Dare { Text="Slide into 5 turbos", Goal=5, Count=(k,t)=>t.Turbos }
        };
        static readonly Dare[] middling = {
            new Dare { Text="Carry 20 coins at once", Goal=SimKart.CoinLimit, Count=(k,t)=>t.MostCoins },
            new Dare { Text="Slide for 20 seconds in all", Goal=20, Count=(k,t)=>t.Sliding },
            new Dare { Text="Land a 2,000 point combo", Goal=2000, Count=(k,t)=>k.BestCombo },
            new Dare { Text="Get 2 gold turbos", Goal=2, Count=(k,t)=>t.Golds },
            new Dare { Text="Fly for 20 seconds", Goal=20, Count=(k,t)=>t.Flying },
            new Dare { Text="Finish in the top three", AtFinish=true, Count=(k,t)=>k.Place <= 3 ? 1 : 0 },
            new Dare { Text="Tag racers with paint 15 times", Goal=15, Count=(k,t)=>k.PaintTags }
        };
        static readonly Dare[] tough = {
            new Dare { Text="Win the race", AtFinish=true, Count=(k,t)=>k.Place == 1 ? 1 : 0 },
            new Dare { Text="Finish with 20 coins", AtFinish=true, Goal=SimKart.CoinLimit, Count=(k,t)=>k.Coins },
            new Dare { Text="Never crawl back to your kart", AtFinish=true, Count=(k,t)=>t.KnockedOut == 0 ? 1 : 0 },
            new Dare { Text="Land a 6,000 point combo", Goal=6000, Count=(k,t)=>k.BestCombo },
            new Dare { Text="Get 5 gold turbos", Goal=5, Count=(k,t)=>t.Golds },
            new Dare { Text="Win with a clean kart", AtFinish=true, Count=(k,t)=>k.Place == 1 && k.PaintOn < .5f ? 1 : 0 }
        };
        static readonly Dare noFeathers = new Dare { Text="Don't touch a single animal", AtFinish=true, Count=(k,t)=>t.Animals == 0 ? 1 : 0 },
            wash = new Dare { Text="Get washed by a window washer", Count=(k,t)=>t.Washes };

        static Dare Pick(int course, int n)
        {
            if (n == 0) return easy[(course*7+1)%easy.Length];
            if (n == 1) return SimRace.BigCity(course) && course%2 == 1 ? wash : middling[(course*5+2)%middling.Length];
            return SimRace.Farmland(course) && course%2 == 0 ? noFeathers : tough[(course*5+course/6)%tough.Length];
        }
        public static string Text(int course, int n) => Pick(course,n).Text;

        readonly SimRace sim;
        readonly SimKart[] drivers;
        readonly Dare[] dares = new Dare[PerCourse];
        public readonly Tally[] Tallies;
        // Bits of the dares done in this race, and when.
        public int Done { get; private set; }
        public readonly float[] DoneAt = { -100, -100, -100 };
        readonly string[] progress = new string[PerCourse];
        readonly int[] counted = new int[PerCourse];

        public SimDares(SimRace race, SimKart[] local)
        {
            sim = race;
            drivers = local;
            Tallies = new Tally[local.Length];
            for (int i = 0; i < local.Length; i++) Tallies[i] = new Tally { Coins=local[i].Coins };
            for (int n = 0; n < PerCourse; n++) dares[n] = Pick(race.Track.Id,n);
        }

        // Once after every tick.
        public void Watch()
        {
            for (int i = 0; i < drivers.Length; i++)
            {
                var k = drivers[i];
                var t = Tallies[i];
                if (t.Finished) continue;
                Note(k,t);
                t.Finished = k.Finished >= 0;
                for (int n = 0; n < PerCourse; n++)
                {
                    var d = dares[n];
                    if ((Done & (1 << n)) != 0 || d.AtFinish && !t.Finished || d.Count(k,t) < d.Goal) continue;
                    Done |= 1 << n;
                    DoneAt[n] = sim.Time;
                }
            }
        }

        void Note(SimKart k, Tally t)
        {
            if (sim.Time < 0) { t.Rocket = k.RocketReady; return; }
            const float dt = SimRace.Dt;
            if (k.Turbo > t.Turbo && k.TurboLevel > 0) { t.Turbos++; if (k.TurboLevel == 4) t.Golds++; }
            t.Turbo = k.Turbo;
            if (k.Coins < t.Coins) t.CoinsLost += t.Coins-k.Coins;
            t.Coins = k.Coins;
            t.MostCoins = Math.Max(t.MostCoins,k.Coins);
            if (k.FeathersAt > t.FeathersAt) { t.Feathers++; t.FeathersAt = k.FeathersAt; }
            if (k.SudsAt > t.SudsAt) { t.Washes++; t.SudsAt = k.SudsAt; }
            if (k.DeerAt > t.DeerAt) { t.Deer++; t.DeerAt = k.DeerAt; }
            if (k.PaintOn > t.PaintOn) t.Paint += k.PaintOn-t.PaintOn;
            t.PaintOn = k.PaintOn;
            if (k.Crawling && !t.Crawled) t.KnockedOut++;
            t.Crawled = k.Crawling;
            if (k.UsedAt > t.UsedAt) { t.Items++; t.UsedAt = k.UsedAt; }
            if (k.Cut >= 0 && t.Cut < 0) t.Shortcuts++;
            t.Cut = k.Cut;
            if (k.Crawling) t.Crawling += dt;
            else if (k.Aloft) t.Flying += dt;
            else if (!k.Running)
            {
                if (k.Slide != 0 && k.OwnSlide) t.Sliding += dt;
                if (k.Air > 0) t.Airborne += dt;
            }
        }

        // How far along the best of the local drivers is, or null for a
        // dare that is either done or not.
        public string Progress(int n)
        {
            var d = dares[n];
            if (d.Goal == 1 || (Done & (1 << n)) != 0) return null;
            float best = 0;
            for (int i = 0; i < drivers.Length; i++) best = Math.Max(best,d.Count(drivers[i],Tallies[i]));
            int now = Math.Min((int)best,d.Goal);
            if (progress[n] == null || now != counted[n]) { counted[n] = now; progress[n] = now+"/"+d.Goal; }
            return progress[n];
        }

        public struct Award { public string Title, Note; }

        // A different title for each driver, for whatever they did most of.
        public Award[] Awards()
        {
            var names = new[] { "Sharpshooter","Slide star","Sky pilot","Walking canvas","Crawl champion","Coin collector","Butterfingers",
                "Chicken chaser","Squeaky clean","Combo star","Item machine","High fiver","Deer friend","Short cut scout","Off to a flyer" };
            var score = new float[drivers.Length,names.Length];
            var note = new string[drivers.Length,names.Length];
            for (int i = 0; i < drivers.Length; i++)
            {
                var k = drivers[i];
                var t = Tallies[i];
                // Each is about 1 for a good race's worth.
                void Rate(int n, float value, float typical, string words) { score[i,n] = value/typical; note[i,n] = words; }
                Rate(0,k.PaintTags,14,Many(k.PaintTags,"paint tag"));
                Rate(1,t.Sliding,38,Seconds(t.Sliding)+" sideways");
                Rate(2,t.Flying,28,Seconds(t.Flying)+" in the air");
                Rate(3,t.Paint,70,Many((int)Math.Round(t.Paint),"splat")+" worn");
                Rate(4,t.Crawling,7,Seconds(t.Crawling)+" on all fours");
                Rate(5,k.CollectedCoins,48,Many(k.CollectedCoins,"coin")+" picked up");
                Rate(6,t.CoinsLost,18,Many(t.CoinsLost,"coin")+" dropped");
                Rate(7,t.Feathers,5,Many(t.Feathers,"bird")+" ruffled");
                Rate(8,t.Washes,2,Many(t.Washes,"free wash",t.Washes == 1 ? "" : "es"));
                Rate(9,k.BestCombo,3500,k.BestTricks+" tricks in one go");
                Rate(10,t.Items,8,Many(t.Items,"item")+" used");
                Rate(11,k.HighFives,3.4f,Many(k.HighFives,"high five"));
                Rate(12,t.Deer,1.6f,Many(t.Deer,"deer","")+" met");
                Rate(13,t.Shortcuts,4,Many(t.Shortcuts,"short cut"));
                Rate(14,t.Rocket ? .45f : 0,1,"A perfect rocket start");
            }
            var awards = new Award[drivers.Length];
            for (int round = 0; round < drivers.Length; round++)
            {
                int who = -1, what = -1;
                float best = .3f;
                for (int i = 0; i < drivers.Length; i++)
                    for (int n = 0; n < names.Length && awards[i].Title == null; n++)
                        if (score[i,n] > best) { best = score[i,n]; who = i; what = n; }
                if (who < 0) break;
                awards[who] = new Award { Title=names[what], Note=note[who,what] };
                for (int i = 0; i < drivers.Length; i++) score[i,what] = 0;
            }
            for (int i = 0; i < awards.Length; i++)
                if (awards[i].Title == null) awards[i] = new Award { Title="Sunday driver", Note="Kept it tidy" };
            return awards;
        }

        static string Many(int n, string thing, string s = null) => n+" "+thing+(s ?? (n == 1 ? "" : "s"));
        static string Seconds(float n) => (int)Math.Round(n)+" s";
    }
}
