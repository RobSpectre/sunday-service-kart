using System;
using System.Collections.Generic;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    static void PickupTests()
    {
        PrizeOdds();
        PrizeDraws();
        FootPrizes();
        PickupCoverage();
        Console.WriteLine("Prize odds by place, on-foot prizes, refills and pickup spacing passed.");
    }

    static int Strength(int type) => type == SimRace.Chaser ? 4 :
        SimRace.Power[Array.IndexOf(SimRace.Deck,type)];

    static void PrizeOdds()
    {
        for (int racers = 2; racers <= 12; racers++)
        {
            double previous = -1;
            for (int place = 1; place <= racers; place++)
            {
                var weights = SimRace.Deck.Select((_,i) => SimRace.PrizeWeight(i,place,racers,1)).ToArray();
                Check(weights[SimRace.Cowbell] == 0,"Cowbell before lap two");
                foreach (int lap in new[] { 2,3 })
                    Check(2*SimRace.PrizeWeight(SimRace.Cowbell,place,racers,lap) == weights[3],
                        "Cowbell must have half the weight of Hot cider");
                double total = weights.Sum();
                double Share(Func<int,bool> match) => weights.Where((_,i) => match(SimRace.Power[i])).Sum()/total;
                double power = weights.Select((w,i) => w*SimRace.Power[i]).Sum()/total;
                Check(weights.All(w => w >= 0) && power > previous + .02,$"Prize power fell in place {place}/{racers}");
                previous = power;
                if (place == 1) Check(Share(p => p > 1) == 0,"Strong prize for the leader");
                if (place == racers)
                    Check(Share(p => p == 0) < .06 && Share(p => p > 2) > .7,"Weak prizes in last place");
            }
        }
    }

    // Collect through the same roll as a crate, with the standings pinned.
    static int[] Draws(SimRace race,int seat,int place,int count)
    {
        var k = race.Karts[seat];
        return Enumerable.Range(0,count).Select(_ => {
            k.Place = place;
            race.RollItem(k);
            return k.Item;
        }).ToArray();
    }

    static void PrizeDraws()
    {
        SimRace Grid(int seed) => new SimRace(Runway(),new[] { 6 },seed);
        int last = Grid(1).Karts.Length;
        double previous = -1;
        for (int place = 1; place <= last; place++)
        {
            var all = new List<int>();
            for (int seed = 0; seed < 60; seed++)
            {
                var draws = Draws(Grid(seed),seed%last,place,20);
                Check(draws.SequenceEqual(Draws(Grid(seed),seed%last,place,20)),"Prize draw is not repeatable");
                for (int i = 3; i < draws.Length; i++)
                    Check(!draws.Skip(i-3).Take(3).Contains(draws[i]),"Repeated prize");
                all.AddRange(draws);
            }
            double power = all.Average(Strength);
            Check(power > previous,"Average prize got weaker in place " + place);
            previous = power;
            Check(!all.Contains(SimRace.Cowbell),"Cowbell rolled on lap one");
            Check(all.Distinct().Count() >= 6,"No variety in place " + place);
            if (place == 1) Check(all.Max(Strength) == 1,"Leader drew a strong prize");
            if (place == last)
                Check(all.Count(n => Strength(n) == 0) < all.Count*.08 && all.Count(n => Strength(n) > 2) > all.Count*.6,
                    "Last place drew weak prizes");
        }
        // The same second roll must unlock the reserve bell only across the finish line.
        foreach (int lap in new[] { 1, 2 })
        {
            var race = Grid(30);
            var k = race.Karts[0];
            k.Place = 1;
            race.RollItem(k);
            k.Lap = lap;
            race.RollItem(k,true);
            Check(k.Item == 11 && (k.ReserveItem == SimRace.Cowbell) == (lap == 2),
                "Reserve Cowbell checked the wrong lap");
        }
        // items.test.mjs has the same hands, from the browser's table.
        string Hand(int place,int lap)
        {
            var race = Grid(42);
            race.Karts[0].Lap = lap;
            return string.Join(",",Draws(race,0,place,12).Select(n => Array.IndexOf(SimRace.Deck,n)));
        }
        Check(Enumerable.Range(0,SimRace.Deck.Length-1).Select(i=>SimRace.ReelFace(i,1))
            .SequenceEqual(SimRace.Deck.Where(id=>id!=SimRace.Cowbell)), "Lap one reel");
        Check(Hand(1,1) == "3,12,0,1,10,12,3,1,0,12,10,11" && Hand(last,1) == "7,16,4,5,9,14,4,5,3,15,8,9" &&
            Hand(1,2) == "3,12,1,6,10,12,1,3,0,12,10,11" && Hand(last,2) == "6,16,4,5,9,14,4,5,3,15,8,9",
            "The two games deal different prizes");
    }

    static void FootPrizes()
    {
        var track = Runway();
        track.Pads = new[] { new SimPad { D = 60 } };
        var race = new SimRace(track,new[] { 6,7,8,9,0,1 },5);
        var keys = Enumerable.Repeat(2,6).ToArray();
        for (int i = 0; i < 180; i++) race.Step(keys);
        var k = race.Karts[0];
        var box = race.PrizeBoxes[0];
        Warp(race,k,box.Distance,box.Lane,0);
        race.Step(keys);
        Check(k.Item < 0 && race.BoxAvailable(box),"Drive-through prize box");
        Warp(race,k,100,0,0);
        keys[0] = Board;
        race.Step(keys);
        keys[0] = 0;
        Warp(race,k,box.Distance,box.Lane,0);
        race.Step(keys);
        int taken = race.Tick;
        Check(k.Item >= 0 && k.ReserveItem < 0 && !race.BoxAvailable(box),"Walker missed a prize box");
        while (k.ReserveItem < 0 && race.Tick < taken+400) race.Step(keys);
        Check(race.Tick-taken == SimRace.PickupRefill && !race.BoxAvailable(box),"Prize box refill");
        for (int i = 0; i < 200; i++) race.Step(keys);
        Check(race.BoxAvailable(box),"A full pair of hands emptied a box");

        // Boarding keeps both prizes.
        int item = k.Item, reserve = k.ReserveItem;
        keys[0] = Board;
        race.Step(keys);
        Check(!k.Running && k.Item == item && k.ReserveItem == reserve,"Lost a prize on boarding");

        // A road crate works on foot too.
        k.StorePrize(-1,0,0,0,false);
        k.StorePrize(-1,0,0,0,true);
        race.Step(keys);
        keys[0] = 0;
        Warp(race,k,60,4,0);
        race.Step(keys);
        Check(k.Running && k.Item >= 0 && !race.CrateAvailable(0,2) && race.CrateAvailable(0,1),"Walker missed a road crate");

        foreach (int type in SimRace.Deck.Append(SimRace.Chaser))
            foreach (bool armed in new[] { false,true })
            {
                var match = ParkedGrid(out var controls);
                var walker = match.Karts[0];
                controls[0] = Board;
                match.Step(controls);
                controls[0] = 0;
                Warp(match,walker,150,0,0);
                walker.Gun = armed ? SimRace.SMG : 0;
                walker.StorePrize(type,type == 9 ? 3 : 0,0,0,false);
                match.Step(controls);
                controls[0] = armed ? SimRace.DiscardBit : Paint;
                match.Step(controls);
                Check(walker.UsedItem == type && match.Rounds.Count == 0 && walker.Running,"Dead prize on foot " + type);
                float start = walker.Z;
                controls[0] = 1;
                for (int i = 0; i < 30; i++) match.Step(controls);
                bool shoes = type == 3 || type == 5 || type == 9 || type == 10;
                // Half a second of plain running covers 5.8 m.
                Check(shoes == walker.Z-start > 6.5,"Speed shoes " + type);
                if (type == 5) Check(walker.Shield > match.Time,"No shield on foot");
                if (!shoes && type != 6 && type != SimRace.Mallet)
                    Check(match.Items.Any(o => o.Type == type && o.Owner == 0),"No toy thrown on foot " + type);
                Check((walker.Item == 9) == (type == 9),"Prize count on foot");
            }

        // A thrown toy spins out a passing kart.
        var toss = ParkedGrid(out keys);
        var thrower = toss.Karts[0]; var target = toss.Karts[1];
        keys[0] = Board;
        toss.Step(keys);
        Warp(toss,thrower,150,0,0);
        Warp(toss,target,172,0,0);
        thrower.StorePrize(0,0,0,0,false);
        keys[0] = Paint;
        for (int i = 0; i < 60 && target.Hit <= 0; i++) toss.Step(keys);
        Check(target.Hit > toss.Time,"On-foot throw missed");
    }

    // From any point on any road, a blaster and a prize are both a few
    // seconds away at walking pace.
    static void PickupCoverage()
    {
        const float reach = 9*5;
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var track = Track(id);
            foreach (var layout in new[] { null,SimRace.DefaultPartyLayout,Enumerable.Repeat(SimStation.Pop,6).ToArray() })
            {
                var race = new SimRace(track,new[] { 6 },3,partyLayout:layout);
                var all = race.GunPickups.Concat(race.PrizeBoxes).ToArray();
                foreach (var list in new[] { race.GunPickups,race.PrizeBoxes })
                {
                    void Near(float d,int cut)
                    {
                        var p = race.Sample(d,0,cut);
                        Check(list.Any(s => (s.At.X-p.X)*(s.At.X-p.X)+(s.At.Z-p.Z)*(s.At.Z-p.Z) < reach*reach),
                            $"Nothing to grab near {id}/{d}/{cut}");
                    }
                    for (float d = 0; d < race.Length; d += 6) Near(d,-1);
                    for (int c = 0; c < track.Cuts.Length; c++)
                        for (float d = track.Cuts[c].Start; d < track.Cuts[c].End; d += 6) Near(d,c);
                    Check(list.Count(p => p.Distance < 40) >= 4,"No pickups at the start " + id);
                    foreach (var s in race.Stations)
                        if (s.Type == SimStation.Pop)
                            Check(list.Count(p => p.Distance > s.D-62 && p.Distance < s.D) >= 2,"No pickups before balloons " + id);
                }
                for (int i = 0; i < all.Length; i++)
                {
                    var at = all[i].At;
                    Check(race.DryLand(at.X,at.Z) && !race.SolidAt(at.X,at.Y,at.Z,1.2f),"Blocked pickup " + id);
                    for (int j = 0; j < i; j++)
                        Check((all[j].At.X-at.X)*(all[j].At.X-at.X)+(all[j].At.Z-at.Z)*(all[j].At.Z-at.Z) > 4.4f*4.4f,"Overlapping pickups " + id);
                }
                for (int i = 1; i < race.GunPickups.Count; i++)
                    Check(race.GunPickups[i].Gun != race.GunPickups[i-1].Gun,"Same blaster twice " + id);
                Check(race.PrizeBoxes.All(p => p.Gun == 0),"Blaster in a prize box");
            }
        }
    }
}
