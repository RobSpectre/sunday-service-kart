using System;
using System.Collections.Generic;
using System.Linq;
using SundayServiceKart;

// Goals for each course and the prizes for everybody.
static partial class SimulationTests
{
    static void Dares()
    {
        var all = new HashSet<string>();
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var three = Enumerable.Range(0,SimDares.PerCourse).Select(n => SimDares.Text(id,n)).ToArray();
            Check(three.Distinct().Count() == 3,$"Course {id} repeats a dare: "+string.Join(", ",three));
            foreach (var t in three) all.Add(t);
            // Whoever wants to fly needs something to fly in.
            if (three.Contains("Fly for 20 seconds"))
                Check(new SimRace(Track(id),new[] { 0 },7).Aircraft.Length > 0,"Nothing to fly on course "+id);
            if (three.Contains("Don't touch a single animal")) Check(SimRace.Farmland(id),"No animals on course "+id);
            if (three.Contains("Get washed by a window washer")) Check(SimRace.BigCity(id),"No washers on course "+id);
        }
        Check(all.Count >= 18,"Only "+all.Count+" different dares are in use");

        // Watching changes nothing, and the counts are right.
        var plain = new SimRace(Track(3),new[] { 0,4 },91);
        var watched = new SimRace(Track(3),new[] { 0,4 },91);
        var dares = new SimDares(watched,watched.Karts.Take(2).ToArray());
        int[] keys = { 1,1 };
        for (int i = 0; i < 60*75; i++)
        {
            int extra = i%240 == 60 ? 16|8|(1<<5) : i%240 > 60 && i%240 < 170 ? 16|8 : 0;
            keys[0] = 1|extra|(i%90 == 0 ? 64<<5 : 0);
            plain.Step(keys); watched.Step(keys);
            dares.Watch();
        }
        for (int i = 0; i < plain.Karts.Length; i++)
            Check(plain.Karts[i].X == watched.Karts[i].X && plain.Karts[i].Z == watched.Karts[i].Z && plain.Karts[i].Coins == watched.Karts[i].Coins,"Watching a race changed it");
        var t0 = dares.Tallies[0];
        Check(t0.MostCoins <= SimKart.CoinLimit && t0.MostCoins >= watched.Karts[0].Coins,"Lost count of the coins");
        Check(t0.Sliding > 0,"No slide was seen");

        // Coins, animals, washing and knocks one at a time.
        var race = new SimRace(Track(0),new[] { 0 },7);
        var k = race.Karts[0];
        dares = new SimDares(race,new[] { k });
        int[] gas = { 1 };
        while (race.Time < .5f) { race.Step(gas); dares.Watch(); }
        k.Coins = 14; race.Step(gas); dares.Watch();
        race.LoseCoins(k,3,1,0); dares.Watch();
        Check(dares.Tallies[0].CoinsLost == 3,"Counted "+dares.Tallies[0].CoinsLost+" lost coins");
        k.FeathersAt = race.Time; k.SudsAt = race.Time; k.DeerAt = race.Time;
        dares.Watch(); dares.Watch();
        Check(dares.Tallies[0].Feathers == 1 && dares.Tallies[0].Washes == 1 && dares.Tallies[0].Deer == 1,"Company was counted twice");
        // Settled at the line: an animal was hit, so that one is gone.
        k.Place = 1; k.Finished = race.Time;
        dares.Watch();
        for (int n = 0; n < 3; n++)
            if (SimDares.Text(0,n) == "Don't touch a single animal") Check((dares.Done & (1<<n)) == 0,"A hen was forgiven");

        // Everybody gets a title of their own.
        race = new SimRace(Track(3),new[] { 0,1,2,3 },7);
        dares = new SimDares(race,race.Karts.Take(4).ToArray());
        for (int i = 0; i < 4; i++) { dares.Tallies[i].Sliding = 40-i; dares.Tallies[i].Crawling = i; dares.Tallies[i].Items = 5; }
        race.Karts[2].PaintTags = 30;
        var prizes = dares.Awards();
        Check(prizes.Length == 4 && prizes.All(p => !string.IsNullOrEmpty(p.Title) && !string.IsNullOrEmpty(p.Note)),"A driver went without a prize");
        Check(prizes[2].Title == "Sharpshooter" && prizes[0].Title == "Slide star","Wrong prizes: "+string.Join(", ",prizes.Select(p => p.Title)));
        Check(prizes.Where(p => p.Title != "Sunday driver").Select(p => p.Title).Distinct().Count() == prizes.Count(p => p.Title != "Sunday driver"),"Two drivers share a prize");
        Console.WriteLine("Three dares on every course and prizes for all passed.");
    }
}
