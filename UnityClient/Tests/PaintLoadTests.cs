using System;
using System.Linq;
using SundayServiceKart;

// Coins knocked loose, paint that slows a kart down, lasers from the air and
// the tuning table everything else reads.
static partial class SimulationTests
{
    static void PaintLoad()
    {
        TuningTable();
        TuningReach();
        SameBendAgain();
        PaintWeight();
        LooseCoins();
        Lasers();
        Console.WriteLine("Tuning files, paint weight, loose coins and lasers passed.");
    }

    // Hens, guineas and deer in Barber County, window washers in New York.
    static void RoadLife()
    {
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var race = new SimRace(Track(id),new[] { 0 },7,partyLayout:SimRace.DefaultPartyLayout);
            bool farm = SimRace.Farmland(id), city = SimRace.BigCity(id);
            int sites = race.Critters.Select(c=>c.Site).Distinct().Count();
            Check(farm || city ? sites >= 7 : sites == 0,$"Course {id} has {sites} groups on the road");
            if (sites == 0) continue;
            Check(race.Critters.All(c=>city == (c.Kind == SimCritter.Washer)),"Wrong company on course "+id);
            if (farm) for (int kind = 0; kind < 3; kind++) Check(race.Critters.Any(c=>c.Kind == kind),$"No {SimCritter.Names[kind]} on course {id}");
            Check(new SimRace(Track(id),new[] { 0 },7,trial:true).Critters.Length == 0,"Company in a time trial");
            // They keep coming out, move smoothly and never stop for good.
            var last = race.Critters.Select(c=>race.Stroll(c).Lane).ToArray();
            var on = new int[last.Length];
            const int ticks = 60*40;
            for (int t = 0; t < ticks; t++)
            {
                for (int i = 0; i < last.Length; i++)
                {
                    var s = race.Stroll(race.Critters[i],race.Time+t*SimRace.Dt);
                    Check(Math.Abs(s.Lane-last[i]) < .25f && s.Height == 0,"A critter jumped "+(s.Lane-last[i]));
                    last[i] = s.Lane;
                    if (Math.Abs(s.Lane) < 7) on[i]++;
                }
            }
            Check(on.All(n=>n > .15f*ticks && n < .8f*ticks),$"Course {id}: on the road from {on.Min()*100/ticks}% to {on.Max()*100/ticks}% of the time");
            Console.WriteLine($"Course {id}: {sites} groups, {last.Length} in all, on the road {on.Average()*100/ticks:F0}% of the time.");
        }
        foreach (int kind in new[] { SimCritter.Hen,SimCritter.Guinea,SimCritter.Deer,SimCritter.Washer })
            foreach (bool shield in new[] { false,true })
            {
                var race = new SimRace(Track(kind == SimCritter.Washer ? 3 : 0),new[] { 0 },7,partyLayout:SimRace.DefaultPartyLayout);
                var keys = new[] { 0 };
                for (int i = 0; i < 200; i++) race.Step(keys);
                var k = race.Karts[0];
                var c = race.Critters.First(o=>o.Kind == kind);
                for (int i = 0; i < 1500 && Math.Abs(race.Stroll(c).Lane) > 4; i++) { Warp(race,k,40,0,0); race.Step(keys); }
                Warp(race,k,c.Distance-.6f,race.Stroll(c).Lane,40);
                k.Coins = 9; k.PaintOn = 12; k.UpAgainAt = -100; k.Hit = 0;
                k.Shield = shield ? race.Time+5 : 0;
                race.Step(new[] { 1 });
                Check(c.Scared(race.Time),SimCritter.Names[kind]+" took no notice");
                if (shield) { Check(!k.Crashing && k.Coins == 9 && k.Speed > 38,"The shield doesn't hold off a "+SimCritter.Names[kind]); continue; }
                Check(k.Speed < 36 || k.Crashing,SimCritter.Names[kind]+" is no trouble at all");
                Check(k.Crashing == (kind == SimCritter.Deer),"Wrong crash with a "+SimCritter.Names[kind]);
                Check(k.Coins == (kind == SimCritter.Deer ? 6 : kind == SimCritter.Washer ? 7 : 9),SimCritter.Names[kind]+" left "+k.Coins+" coins");
                Check((k.PaintOn == 0) == (kind == SimCritter.Washer),"Wrong wash");
            }
        Console.WriteLine("Hens, guineas, deer and window washers passed.");
    }

    static void TuningTable()
    {
        Check(SimTuning.Table.Length == (int)Knob.Count && SimTuning.Table.Select(e=>e.Key).Distinct().Count() == SimTuning.Table.Length,"Tuning rows");
        foreach (var e in SimTuning.Table)
        {
            Check(e.Min < e.Max && e.Default >= e.Min && e.Default <= e.Max && e.Step > 0 && e.Hint.Length > 10 &&
                SimTuning.Groups.Contains(e.Group) && e.Name.Length <= 24,"Bad tuning row "+e.Key);
            Check(e.Show(e.Default).Length <= 9,"Value too long to show "+e.Show(e.Default));
        }
        var tune = new SimTuning();
        Check(tune.Changes == 0,"New tuning differs from the shipped one");
        tune[Knob.Grip] = 99; tune[Knob.Turn] = float.NaN; tune[Knob.PaintSlow] = .02f; tune[Knob.CrawlSpeed] = 5.3f;
        Check(tune[Knob.Grip] == SimTuning.Table[(int)Knob.Grip].Max && !tune.Changed(Knob.Turn) && tune.Changes == 3,"Limits");
        var notes = new System.Collections.Generic.Dictionary<string,string> { { "kart","The \"fast\" one" } };
        string text = tune.Write(notes);
        var back = new SimTuning();
        Check(back.Read(text) == (int)Knob.Count && SimTuning.Table.All(e=>Math.Abs(back[e.Knob]-tune[e.Knob]) < 1e-4f),"A saved tuning came back different");
        using (var json = System.Text.Json.JsonDocument.Parse(text))
            Check(json.RootElement.GetProperty("values").EnumerateObject().Count() == (int)Knob.Count,"Not proper JSON");
        // Hand edited, cut short or not a tuning at all.
        Check(back.Read("{ \"values\": { \"corner.grip\" :  1.5 , \"no.such\": 3, \"corner.turn\": \"fast\" } }") == 1 && back[Knob.Grip] == 1.5f && back.Changes == 1,"Partial file");
        Check(back.Read("") == 0 && back.Read(null) == 0 && back.Read("\"corner.grip\"") == 0 && back.Changes == 0,"Broken file");
        bool refused = false;
        try { SimTuning.Shipped[Knob.Grip] = 1; } catch (InvalidOperationException) { refused = true; }
        Check(refused,"The shipped tuning can be changed");
    }

    // Every slider reaches the race, and only that race.
    static void TuningReach()
    {
        float Top(Action<SimTuning> change)
        {
            var race = Trial(Runway());
            var tune = new SimTuning(); change(tune); race.Retune(tune);
            // At a fixed time a faster kart reaches more coins. Isolate the speed slider.
            foreach (var coin in race.Coins) coin.Lane = -100;
            Step(race,1,900);
            return race.Karts[0].TopSpeed;
        }
        float plain = Top(t=>{ }), fast = Top(t=>t[Knob.TopSpeed] = 1.2f), again = Top(t=>{ });
        Check(plain == again && Math.Abs(fast/plain-1.2f) < .03f,$"Top speed slider: {plain} {fast} {again}");
        float Turned(Knob knob,float value,int bits = 1|8,int ticks = 40)
        {
            var race = Trial(Runway());
            var tune = new SimTuning(); tune[knob] = value; race.Retune(tune);
            var k = race.Karts[0];
            Warp(race,k,300,0,60);
            k.SteeringAssist = false;
            Step(race,bits,ticks);
            return Math.Abs(k.Motion);
        }
        foreach (var (knob,low,high) in new[] { (Knob.Turn,.8f,1.6f),(Knob.FastTurn,.7f,1.4f),(Knob.Response,.5f,2.5f),(Knob.Grip,.4f,2f) })
            Check(Turned(knob,high) > 1.05f*Turned(knob,low),"No difference from "+knob);
        Check(Turned(Knob.KeyWind,.05f,1|8,12) > 1.1f*Turned(Knob.KeyWind,.6f,1|8,12),"Keys always wind on at once");
        Check(Turned(Knob.Gentle,0,1|8|(90<<15)) > 1.1f*Turned(Knob.Gentle,.7f,1|8|(90<<15)),"No soft centre");
        // A stick right over is the same whatever the centre feels like.
        Check(Math.Abs(Turned(Knob.Gentle,0,1|8|(255<<15))-Turned(Knob.Gentle,.7f,1|8|(255<<15))) < .1f*Turned(Knob.Gentle,0,1|8|(255<<15)),"The soft centre costs full lock");
    }

    // Someone tuning a bend asks for it again right after it went wrong.
    static void SameBendAgain()
    {
        foreach (string trouble in new[] { "none","crash","crawl" })
        {
            var race = new SimRace(Track(8),new[] { 0 },7,engineCC:200);
            var keys = new[] { 1 };
            var k = race.Karts[0];
            for (int i = 0; i < 420; i++) race.Step(keys);
            for (int i = 0; i < 300 && !race.Spot(k).Usable; i++) race.Step(keys);
            var spot = race.Spot(k);
            Check(spot.Usable,"Nowhere to go back to");
            for (int i = 0; i < 90; i++) race.Step(keys);
            if (trouble == "crash") { k.Shield = k.Hit = 0; for (int i = 0; i < 300 && !race.CanTopple(k); i++) race.Step(keys); Check(race.Topple(k,SimRace.DeerBump,1,0,1) && k.Crashing,"No crash"); race.Step(keys); }
            if (trouble == "crawl")
            {
                k.Shield = 0; k.DriverHP = 0; race.Step(keys);
                Check(k.Flying && !race.PutBack(k,spot) && k.Flying,"Pulled out of the air");
                while (k.Flying || k.WreckFlying) race.Step(new[] { 0 });
                Check(k.Crawling,"Not on hands and knees");
            }
            Check(race.PutBack(k,spot),"Not put back after "+trouble);
            Check(!k.Crashing && !k.Running && !k.MustReturn && k.Speed == spot.Speed && Math.Abs(k.Distance-spot.Distance) < .01f && k.DriverHP > 0,"Put back in a mess after "+trouble);
            for (int i = 0; i < 60; i++) race.Step(keys);
            Check(!k.Running && k.Speed > 5 && k.Distance > spot.Distance+5,$"No driving on after {trouble}: {k.Speed}");
        }
        Check(SimTuning.Classic[Knob.CameraWide] == 64 && SimTuning.Classic[Knob.Turn] == 1,"The old version is misremembered");
    }

    static void PaintWeight()
    {
        var race = ParkedGrid(out var keys);
        var k = race.Karts[1];
        float clean = k.TopSpeed;
        var by = race.Karts[0];
        for (int n = 1; n <= 12; n++)
        {
            k.PaintOn = n;
            Check(Math.Abs(k.TopSpeed/clean-(1-Math.Min(k.Tune[Knob.PaintSlowMost],k.Tune[Knob.PaintSlow]*n))) < .0005f,n+" units of paint");
        }
        k.PaintOn = SimRace.PaintFull;
        Check(k.PaintDrag >= 1-k.Tune[Knob.PaintSlowMost]-.001f,"Paint stopped a kart");
        Warp(race,k,400,0,0);
        float seconds = race.Time;
        for (int i = 0; i < 60*40 && k.PaintOn > 0; i++) race.Step(keys);
        seconds = race.Time-seconds;
        Check(Math.Abs(seconds-k.Tune[Knob.PaintDrip]) < 1.5f,"A full coat dripped off in "+seconds);
        // The shoe washes it off at once.
        k.PaintOn = 9;
        k.StorePrize(5,0,0,0,false);
        keys[1] = Paint; race.Step(keys); keys[1] = 0;
        Check(k.PaintOn == 0 && k.WashedAt == race.Time,"The shoe left paint on");
        // One mark is one unit.
        k.Shield = 0;
        var at = new SimPose { X = k.X, Y = k.Y+1, Z = k.Z-2 };
        var ball = new SimRound { Gun = SimRace.Rifle, Seat = by.Seat, Target = -1, Passed = -1, VZ = 300, At = at };
        Check(race.Tag(ref ball,k,1,at) && k.PaintOn == 2,"Grape Rush leaves two units, not "+k.PaintOn);
    }

    static void LooseCoins()
    {
        var race = ParkedGrid(out var keys);
        var k = race.Karts[1]; var next = race.Karts[2];
        Warp(race,k,400,0,0);
        k.Coins = 6;
        int total = race.Karts.Sum(o=>o.Coins);
        k.Shield = 0;
        Check(race.ItemHit(k,SimRace.Mallet,0,1),"No hit");
        Check(k.Coins == 3 && race.Spills.Count == 3 && k.CoinsLost == 3 && k.CoinsLostAt == race.Time,"A toy knocks out three coins");
        for (int i = 0; i < 45; i++) race.Step(keys);
        Check(race.Spills.Count == 3 && race.Karts.Sum(o=>o.Coins)+race.Spills.Count == total,"Coins vanished in the air");
        // Anyone can pick them up, and they are gone after a while.
        var coin = race.Spills[0];
        next.X = coin.X; next.Z = coin.Z; next.Y = coin.Y-.7f;
        next.Coins = 0;
        race.Step(keys);
        Check(next.Coins >= 1 && race.Spills.Count == 3-next.Coins,"Nobody could pick up a loose coin");
        for (int i = 0; i < 60*9; i++) race.Step(keys);
        Check(race.Spills.Count == 0,"Loose coins stayed for ever");
        // Never more than there are, never below zero, never in a pile.
        for (int i = 0; i < 40; i++)
        {
            k.Coins = 20; k.Shield = 0; k.UpAgainAt = -100;
            while (k.Crashing) race.Step(keys);
            k.UpAgainAt = -100; k.Shield = 0;
            race.ItemHit(k,SimRace.Mallet,0,1);
        }
        Check(race.Spills.Count <= SimRace.MostSpills,"Too many loose coins");
        k.Coins = 1; k.CoinDebt = 0; k.Shield = 0;
        while (k.Crashing) race.Step(keys);
        k.UpAgainAt = -100; k.Shield = 0; k.Coins = 1;
        race.ItemHit(k,SimRace.Mallet,0,1);
        Check(k.Coins == 0,"Coins below zero "+k.Coins);
    }

    static void Lasers()
    {
        foreach (int kind in new[] { SimAircraft.Biplane,SimAircraft.Gyrocopter })
        {
            var race = Enumerable.Range(0,SimRace.CourseCount).Select(id=>Airshow(id,2)).First(r=>r.Aircraft.Any(a=>a.Kind == kind));
            var k = Pilot(race,Array.FindIndex(race.Aircraft,a=>a.Kind == kind));
            race.Step(new[] { GasOn,0 },80);
            int beams = 0, longest = 0, run = 0;
            for (int i = 0; i < 400 && k.Piloting; i++)
            {
                race.Step(new[] { GasOn | Fire,0 });
                bool lit = false;
                foreach (var b in race.Rounds.Where(b=>b.Seat == 0 && b.Fired == race.Tick))
                {
                    Check(SimRace.IsLaser(b.Gun) && b.Ended == race.Tick,"A laser took its time");
                    float far = (float)Math.Sqrt((b.At.X-b.From.X)*(b.At.X-b.From.X)+(b.At.Z-b.From.Z)*(b.At.Z-b.From.Z));
                    Check(far < 320,"Beam length "+far);
                    beams++; lit = true;
                }
                run = lit || race.Tick-race.Aircraft[k.Aircraft < 0 ? 0 : k.Aircraft].ShotTick < 4 ? run+1 : 0;
                longest = Math.Max(longest,run);
            }
            Check(beams > 40,"Only "+beams+" beams from the "+SimAircraft.Names[kind]);
            // The gyrocopter's lamp needs a rest. The biplane's never does.
            if (kind == SimAircraft.Gyrocopter) Check(longest > 90 && longest < 135,"The steady beam lasted "+longest+" ticks");
        }
    }
}
