using System;
using System.Collections.Generic;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    const int TrickHold = 16, TapNone = 1 << 5, TapLeft = 2 << 5, TapRight = 4 << 5, TrickMod = 16 << 5;

    // One kart that has just left a ramp on a long straight.
    static SimRace OffRamp(out SimKart k, int id = 3, int cc = 100, float speed = 35, int kind = 1, int bits = 1, float at = 30)
    {
        var track = Runway();
        track.Pads = new[] { new SimPad { Type = kind, D = at, X = 0, Size = 37 } };
        var sim = Trial(track,id,-1,cc);
        k = sim.Karts[0];
        Warp(sim,k,at-.2f,0,speed);
        for (int i = 0; i < 30 && !k.Rail && k.Air <= 0; i++) Step(sim,bits);
        Check(kind == 2 ? k.Rail : k.Air > .6f,"Missed the pad");
        return sim;
    }

    static void Fly(SimRace sim, SimKart k, int bits = 1)
    {
        for (int i = 0; i < 200 && k.Air > 0; i++) Step(sim,bits);
        Check(k.Air <= 0,"Never came down");
    }

    static void Rest(SimRace sim, SimKart k)
    {
        for (int i = 0; i < 120 && k.ComboLive; i++) Step(sim,1);
        Check(!k.ComboLive,"The combo never ended");
    }

    static bool Level(SimKart k) => Math.Abs(k.Roll) + Math.Abs(k.Pitch) + Math.Abs(k.Yaw-k.Heading) < .06f;

    static void TrickBook()
    {
        FlipsAndFollowUps();
        GrabsAndLandings();
        RailMoves();
        ManualsAndLinks();
        BanksAndBails();
        StarMoves();
        StarCue();
        BiggerAir();
        EveryRamp();
        HurriedHands();
        SeatChanges();
        VariedField();
        Console.WriteLine("Flips, grabs, grinds, manuals, combos, star moves, ramp air and computer tricks passed.");
    }

    static void FlipsAndFollowUps()
    {
        int[] press = { TapNone, TapLeft, TapRight, TapNone|TrickMod, TapLeft|TrickMod, TapRight|TrickMod };
        string[] basic = { "Shove-It", "Kickflip", "Heelflip", "Backflip", "Corkscrew", "Rodeo" };
        int[] points = { 125, 175, 175, 200, 325, 350 };
        for (int i = 0; i < 6; i++)
        {
            var sim = OffRamp(out var k);
            Step(sim,1 | press[i]);
            Step(sim,1,2);
            Check(k.LastCombo == basic[i] && k.ComboPoints == points[i] && k.ComboTricks == 1,"Flip "+basic[i]+" became "+k.LastCombo);
            Fly(sim,k);
            Check(Level(k),"Landed crooked after "+basic[i]);
        }

        // Every pair of presses gives a known move, and enough of them are special.
        var names = new HashSet<string>();
        var wanted = new Dictionary<string,string> {
            { "11", "Double Kickflip" }, { "01", "360 Flip" }, { "02", "Laser Flip" },
            { "20", "Varial Heel" }, { "12", "Hardflip" }, { "33", "Double Backflip" }, { "22", "Double Heelflip" },
            { "00", "Big Spin" }, { "44", "Double Cork" }, { "55", "Double Rodeo" }
        };
        for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++)
        {
            var sim = OffRamp(out var k);
            Step(sim,1 | press[a]); Step(sim,1,9);
            Step(sim,1 | press[b]); Step(sim,1,2);
            string second = k.LastCombo.Substring(k.LastCombo.IndexOf(" + ",StringComparison.Ordinal)+3);
            Check(k.Chain == 2,"Second flip refused after "+basic[a]);
            if (wanted.TryGetValue(""+a+b,out var name)) Check(second == name,basic[a]+" then "+b+" gave "+second);
            if (Array.IndexOf(basic,second) < 0) names.Add(second);
            Fly(sim,k);
            Check(Level(k),"Landed crooked after "+k.LastCombo);
        }
        Check(names.Count >= 12,"Only "+names.Count+" follow-ups");

        // The wheel and the brake work as well as the flags on the press.
        var wheel = OffRamp(out var w);
        Step(wheel,1 | 4 | TapNone); Step(wheel,1 | 4,2);
        Check(w.LastCombo == "Kickflip","Steering did not pick the flip");
        var brake = OffRamp(out var b2);
        Step(brake,2 | TapNone); Step(brake,2,2);
        Check(b2.LastCombo == "Backflip","Brake did not pick the flip");

        // Hands off, the ramp does one by itself, late enough to be first.
        var lazy = OffRamp(out var l);
        Step(lazy,1,12);
        Check(l.Chain == 0,"The automatic flip came before the player could press");
        Step(lazy,1,10);
        Check(l.Chain == 1,"No automatic flip");
        Fly(lazy,l);
        Check(l.Boost > lazy.Time,"The automatic flip paid nothing");
    }

    static void GrabsAndLandings()
    {
        string[] names = { "Nose Grab", "Melon", "Indy", "Tail Grab", "Method", "Stalefish" };
        int[] first = { 100, 100, 100, 125, 175, 175 };
        for (int i = 0; i < 6; i++)
        {
            int press = i%3 == 1 ? TapLeft : i%3 == 2 ? TapRight : TapNone;
            if (i > 2) press |= TrickMod;
            var sim = OffRamp(out var k);
            Step(sim,1 | TrickHold | press);
            Step(sim,1 | TrickHold,9);
            Check(k.LastCombo == names[i] && k.GrabKind == SimRace.NoseGrab+i,"Grab "+names[i]+" became "+k.LastCombo);
            int early = k.ComboPoints;
            Step(sim,1 | TrickHold,24);
            Check(early >= first[i] && k.ComboPoints >= early+60,"A held grab did not count up");
            Check(k.GrabPose > .99f && k.Rise > .4f,"The driver stayed in the seat");
            Step(sim,1,10);
            Check(k.GrabPose <= 0 && k.Rise <= 0 && k.Air > 0,"The driver did not get back in");
            float boost = k.Boost;
            Fly(sim,k);
            Check(k.SketchyAt < 0 && k.Boost > boost && Level(k),"A clean grab paid nothing");
            Rest(sim,k);
            Check(k.BankedScore >= first[i]+60,"A clean grab was not banked");
        }

        // Held into the ground. No bonus and no harm.
        var late = OffRamp(out var s);
        Step(late,1 | TrickHold | TapNone);
        for (int i = 0; i < 200 && s.Air > 0; i++) Step(late,1 | TrickHold);
        Check(s.SketchyAt > 0 && s.Boost == 0 && s.BestCombo == 0 && s.BailedAt < 0,"A late grab was not just sketchy");
        Check(s.Hit <= late.Time && s.Speed > 20 && s.Recoveries == 0,"A late grab hurt the driver");
        Step(late,1,60);
        Check(!s.ComboLive && s.Rise == 0,"A sketchy landing left something running");

        // A flip before it still counts, one time over.
        var mixed = OffRamp(out var m);
        Step(mixed,1 | TapLeft); Step(mixed,1,8);
        Step(mixed,1 | TrickHold | TapNone);
        for (int i = 0; i < 200 && m.Air > 0; i++) Step(mixed,1 | TrickHold);
        Check(m.SketchyAt > 0 && m.BankedScore == 175 && m.LastCombo == "Kickflip","Sketchy landing kept "+m.BankedScore+" "+m.LastCombo);
    }

    static void RailMoves()
    {
        int[] steer = { 1, 1|4, 1|8, 2 };
        int[] kind = { SimRace.FiftyFifty, SimRace.Boardslide, SimRace.SmithGrind, SimRace.Nosegrind };
        for (int i = 0; i < 4; i++)
        {
            var sim = OffRamp(out var k,kind:2,bits:steer[i]);
            Check(k.GrindKind == kind[i],"Grind "+i+" became "+SimRace.TrickName(k.GrindKind));
            int points = k.ComboPoints;
            Step(sim,1,20);
            Check(k.Rail && k.ComboPoints > points+30 && k.GrindPose == 1,"The grind did not count");
            // One change of mind, however hard the wheel is thrown about.
            for (int j = 0; j < 4 && k.Rail; j++) { Step(sim,1 | (j%2 == 0 ? 4 : 8),3); Step(sim,1,2); }
            int grinds = k.LastCombo.Split('+').Count(n => n.Contains("rind") || n.Contains("50") || n.Contains("slide"));
            Check(grinds == 2,"Changed the grind "+(grinds-1)+" times "+k.LastCombo);
            for (int j = 0; j < 100 && k.Rail; j++) Step(sim,1);
            Fly(sim,k);
            Check(Level(k),"Left the rail crooked");
        }
        // Jump during the grind leaves early with the flip that was asked for.
        var early = OffRamp(out var e,kind:2);
        Step(early,1,10);
        Step(early,1 | TapLeft); Step(early,1,3);
        Check(!e.Rail && e.Air > 0 && e.LastCombo == "50-50 + Kickflip","Jump off the rail gave "+e.LastCombo);
    }

    // A flip, then the button again just before the wheels touch.
    static SimRace IntoManual(out SimKart k)
    {
        var sim = OffRamp(out k);
        Step(sim,1 | TapLeft);
        for (int i = 0; i < 200 && k.Air > .2f; i++) Step(sim,1);
        Step(sim,1 | TrickHold | TapNone);
        for (int i = 0; i < 60 && k.Air > 0; i++) Step(sim,1 | TrickHold);
        Check(k.Manual && k.SketchyAt < 0 && k.LastCombo == "Kickflip","No manual but "+k.LastCombo);
        // It counts once the front wheels have been up for a moment.
        return sim;
    }

    static void ManualsAndLinks()
    {
        var sim = IntoManual(out var k);
        Step(sim,1 | TrickHold,10);
        Check(k.LastCombo == "Kickflip","A manual counted at once");
        Step(sim,1 | TrickHold);
        Check(k.LastCombo == "Kickflip + Manual","A manual did not count, "+k.LastCombo);
        Step(sim,1 | TrickHold,29);
        Check(k.Manual && k.ComboLive && k.JumpLevel == 3 && k.Wheelie < -.4f,"The wheelie dropped early");
        Step(sim,1);
        Check(k.Air > 0 && !k.Manual,"Letting go did not jump");
        Step(sim,1 | TapRight); Step(sim,1,3);
        Check(k.LastCombo == "Kickflip + Manual + Heelflip" && k.ComboTricks == 3,"The jump did not go on, "+k.LastCombo);
        Fly(sim,k); Rest(sim,k);
        Check(k.BankedScore >= 3*(175+100+175),"The linked combo banked "+k.BankedScore);

        // A wheelie cannot be held for ever, and a hold on the way out is
        // not a new one.
        var forever = IntoManual(out var f);
        int ticks = 0;
        while (f.Manual && ticks < 300) { Step(forever,1 | TrickHold); ticks++; }
        Check(ticks <= SimRace.MaxManualTicks,"A manual lasted "+ticks+" ticks");
        for (int i = 0; i < 600; i++) Step(forever,1 | TrickHold);
        Check(!f.ComboLive,"Holding the button kept a combo alive for ten seconds");

        // Steering turns it into an ordinary slide.
        var slide = IntoManual(out var d);
        Step(slide,1 | TrickHold | 4,24);
        Check(!d.Manual && d.Slide != 0 && d.ComboLive,"Steering did not start a slide");
        Step(slide,1 | TrickHold | 4,20);
        Check(d.LastCombo.EndsWith("Power Slide"),"The slide did not count, "+d.LastCombo);
        for (int i = 0; i < 900 && d.ComboLive; i++) Step(slide,1);
        Check(!d.ComboLive,"The slide never banked");

        // Rolling along for .6 s ends the line, .4 s does not.
        foreach (int gap in new[] { 24, 40 })
        {
            var link = OffRamp(out var g);
            Step(link,1 | TapLeft);
            Fly(link,g);
            Step(link,1,gap);
            Check(g.ComboLive == gap < 36,"The combo gap is wrong at "+gap);
        }
        // Hopping on and on with the same grab scores, and still ends.
        var hops = OffRamp(out var h);
        Step(hops,1 | TapLeft);
        Fly(hops,h);
        int links = 0;
        while (h.ComboLive && links < 40)
        {
            Step(hops,1 | TapNone); Step(hops,1,4);
            Step(hops,1 | TapNone); Step(hops,1,3);
            Fly(hops,h);
            Step(hops,1,3);
            links++;
        }
        Check(links > 2 && links < 25 && h.LastCombo.EndsWith("Nose Grab"),"The combo lived on "+links+" hops, "+h.LastCombo);
        // Twice the same is half the points and no multiplier.
        var again = OffRamp(out var a);
        Step(again,1 | TapNone); Step(again,1,8);
        Step(again,1 | TapLeft); Step(again,1,8);
        Step(again,1 | TapNone); Step(again,1,3);
        Check(a.LastCombo == "Shove-It + 360 Flip + Shove-It" && a.ComboPoints == 125+375+62 && a.ComboTricks == 2,
            "A repeat scored "+a.ComboPoints+" x "+a.ComboTricks+" "+a.LastCombo);
    }

    static void BanksAndBails()
    {
        float before = -1;
        foreach (int score in new[] { 100, 500, 2000, 8000, 12000, 1000000 })
        {
            float s = SimRace.ComboSeconds(score);
            Check(s >= before && s <= 1.6f,"Combo boost "+score+" is "+s);
            before = s;
        }
        // Points on the way down are gone after a hit, the banked ones stay.
        var sim = OffRamp(out var k);
        Step(sim,1 | TapLeft); Fly(sim,k); Rest(sim,k);
        int best = k.BestCombo, stars = k.StarPoints;
        Check(best == 175 && stars == 175 && k.BankedAt > 0,"Nothing was banked");
        Warp(sim,k,29.8f,0,35);
        for (int i = 0; i < 30 && k.Air <= 0; i++) Step(sim,1);
        Step(sim,1 | TapRight); Step(sim,1,8);
        k.Hit = sim.Time + .8f;
        Step(sim,1,2);
        Check(!k.ComboLive && k.BailedAt > 0 && k.BestCombo == best && k.StarPoints == stars,"A hit kept the combo");
        Check(k.Move == 0 && k.Rise == 0,"A hit left the driver posing");
        // Nothing to lose, nothing to laugh at.
        float bail = k.BailedAt;
        Step(sim,1,200);
        k.Hit = sim.Time + .8f;
        Step(sim,1,3);
        Check(k.BailedAt == bail,"Bail without a combo");

        // The finish line banks it without a kick.
        var race = OffRamp(out var f);
        Step(race,1 | TapLeft); Step(race,1,4);
        f.Finished = race.Time;
        float boost = f.Boost;
        Step(race,1,2);
        Check(!f.ComboLive && f.BankedScore == 175 && f.BestCombo == 175 && f.Boost == boost && f.BailedAt < 0,"The finish line lost the combo");
        for (int i = 0; i < 120; i++) Step(race,1);
        Check(f.Air <= 0 && Level(f) && f.Rise == 0,"Crossed the line and stayed upside down");
    }

    static void StarMoves()
    {
        var names = new HashSet<string>();
        for (int id = 0; id < SimRace.DriverCount; id++)
        {
            var sim = OffRamp(out var k,id);
            k.StarPoints = SimRace.StarMeter;
            Check(k.StarReady && k.StarPower == 1,"The meter is full but not ready");
            Step(sim,1 | TapNone | TrickMod);
            Check(k.LastCombo == SimRace.TrickName(SimRace.Signature+id) && k.StarPower == 0,"Racer "+id+" did "+k.LastCombo);
            names.Add(k.LastCombo);
            float turned = 0, last = 0;
            for (int i = 0; i < 200 && k.Air > 0; i++)
            {
                float pose = Math.Abs(k.Roll)+Math.Abs(k.Pitch)+Math.Abs(k.Yaw-k.Heading);
                turned = Math.Max(turned,pose);
                Check(!float.IsNaN(pose) && k.Rise >= 0 && k.Rise <= k.Height*.5f+.001f,"The driver reached through the road, racer "+id);
                last = k.MoveTime;
                Step(sim,1);
            }
            Check(turned > 1.2f && Level(k) && k.Rise == 0,"Racer "+id+" ended in the wrong pose");
            Rest(sim,k);
            Check(k.BankedScore == 1000,"A star move banked "+k.BankedScore);
        }
        Check(names.Count == 12,"Two racers share a star move");

        // Brake and jump without a full meter is only a backflip.
        var plain = OffRamp(out var p);
        p.StarPoints = SimRace.StarMeter-1;
        Step(plain,1 | TapNone | TrickMod);
        Step(plain,1,2);
        Check(p.LastCombo == "Backflip" && p.StarPoints == SimRace.StarMeter-1,"An empty meter gave "+p.LastCombo);
        // No combo fills more than a third of it.
        var rich = OffRamp(out var r);
        Step(rich,1 | TapLeft); Step(rich,1,2);
        r.ComboPoints = 90000;
        Fly(rich,r); Rest(rich,r);
        Check(r.StarPoints == SimRace.StarShare,"One combo filled "+r.StarPoints);
    }

    // The display names the two buttons at the very ticks where they work.
    static void StarCue()
    {
        for (int way = 0; way < 4; way++)
        {
            int open = 0, longest = 0;
            for (int wait = 0; wait < 100; wait++)
            {
                // A ramp, a ramp with a flip first, a charged jump and a hop.
                var sim = way < 2 ? OffRamp(out var k) : Trial(Runway(),3,-1,100);
                k = sim.Karts[0];
                if (way >= 2)
                {
                    Warp(sim,k,30,0,35);
                    if (way == 2) { Step(sim,1 | TapNone | TrickHold); Step(sim,1 | TrickHold,37); }
                    Step(sim,way == 2 ? 1 : 1 | TapLeft);
                    Check(k.Air > 0,"Did not leave the road");
                }
                k.StarPoints = SimRace.StarMeter;
                if (way == 1) Step(sim,1 | TapLeft);
                for (int i = 0; i < wait; i++) Step(sim,1);
                bool said = SimRace.StarOpen(k), full = k.StarReady;
                if (said) { open++; longest = wait; }
                Step(sim,1 | TapNone | TrickMod);
                bool did = full && !k.StarReady;
                Check(said == did,"Way "+way+", tick "+wait+": the prompt said "+said+" and the move "+did);
            }
            Check(way == 3 ? open == 0 : open >= 10 && longest < 60,"Way "+way+" showed the prompt for "+open+" ticks");
        }

        // Never on the road, whatever the speed.
        foreach (float speed in new[] { 0f, 20, 50 })
        {
            var sim = Trial(Runway(),3,-1,100);
            var k = sim.Karts[0];
            Warp(sim,k,30,0,speed);
            k.StarPoints = SimRace.StarMeter;
            Check(!SimRace.StarOpen(k),"Told a child on the road to brake");
            Step(sim,1 | TapNone | TrickMod);
            Check(k.StarReady && !SimRace.StarOpen(k),"A little hop started a star move");
        }
    }

    static void BiggerAir()
    {
        foreach (int cc in new[] { 50, 100, 200 })
        {
            float speed = 35*SimRace.ClassSpeed(cc);
            var sim = OffRamp(out var k,cc:cc,speed:speed);
            float air = k.Air, top = 0;
            for (int i = 0; i < 200 && k.Air > 0; i++) { top = Math.Max(top,k.Height); Step(sim,1); }
            // The flight used to last .84 s and to reach 3.9 m.
            float hang = SimRace.Hang(k.Vehicle);
            Check(air >= 1.05f*hang && air <= 1.2f*hang && top > 4.2f*hang && top < 5.6f*hang,
                "Ramp at "+cc+" flies "+air+" s and "+top+" m");
        }
        // A bend straight after the lip keeps the old, short flight.
        var track = Runway();
        track.Pads = new[] { new SimPad { Type = 1, D = 784, X = 0, Size = 7 } };
        var bend = Trial(track);
        var b = bend.Karts[0];
        Warp(bend,b,783.8f,0,38);
        for (int i = 0; i < 30 && b.Air <= 0; i++) Step(bend,1);
        Check(b.Air > .5f && b.Air < .9f*SimRace.Hang(b.Vehicle),"Flew "+b.Air+" s towards a corner");
    }

    // Every real ramp and rail, over bridges, beside water and on both levels
    // of the crossing, with a different busy driver each time.
    static void EveryRamp()
    {
        int flights = 0;
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var track = Track(id);
            foreach (int cc in new[] { 50, 100, 200 }) foreach (bool help in new[] { false, true })
            {
                var sim = Trial(track,3,-1,cc);
                var k = sim.Karts[0];
                k.SteeringAssist = help;
                foreach (var pad in track.Pads)
                {
                    if (pad.Type != 1 && pad.Type != 2) continue;
                    Warp(sim,k,pad.D-3,pad.X,k.TopSpeed*.9f);
                    k.Height = k.Air = k.VerticalSpeed = 0;
                    k.Rail = k.OnRamp = k.Hopping = false;
                    int before = k.Recoveries, mode = flights++%4;
                    if (mode == 3) k.StarPoints = SimRace.StarMeter;
                    int press = mode == 0 ? TapLeft : mode == 1 ? TrickHold | TapRight : mode == 2 ? TapNone : TapNone | TrickMod;
                    string where = "course "+id+" at "+pad.D+", "+cc+"cc, help "+help;
                    int tick = 0, air = 0;
                    for (; tick < 400 && (k.Air > 0 || k.Rail || k.OnRamp || tick < 20); tick++)
                    {
                        bool up = k.Air > 0 && !k.Rail;
                        if (up) air++;
                        Step(sim,up && air == 2 ? 1 | press : up && mode == 1 && air < 30 ? 1 | TrickHold : 1);
                        Check(!float.IsNaN(k.X+k.Y+k.Z) && k.Rise <= k.Height*.5f+.56f,"Broken flight on "+where);
                    }
                    Check(tick < 400 && k.Air <= 0,"Never landed on "+where);
                    Check(k.Recoveries == before,"Rescued after "+where);
                    // Without help or steering a kart may run wide on a bend,
                    // which is free driving. With help it lands on the road.
                    if (!help) continue;
                    var road = sim.Sample(k.Distance,k.Lane,k.Cut);
                    Check(Math.Abs(k.Lane) < 8 && Math.Abs(k.Y-road.Y) < 1.5f,
                        "Landed off the road on "+where+": lane "+k.Lane+", "+(k.Y-road.Y)+" m above it");
                }
            }
        }
        Check(flights > 500,"Only "+flights+" flights");
    }

    static void HurriedHands()
    {
        // A child leaning on every button. It must stay fair, finite and safe.
        foreach (int cc in new[] { 50, 100, 200 }) foreach (int seed in new[] { 1, 2, 3 })
        foreach (bool help in new[] { false, true })
        {
            var track = Runway();
            track.Pads = Enumerable.Range(0,7).Select(i => new SimPad {
                Type = 1+i%2, D = 40+i*100, X = 0, Size = i%2 == 0 ? 7 : 37 }).ToArray();
            var sim = Trial(track,3,-1,cc);
            var k = sim.Karts[0];
            k.SteeringAssist = help;
            var random = new Random(seed);
            int held = 1;
            for (int i = 0; i < 1500; i++)
            {
                if (random.Next(6) == 0) held = 1 | (random.Next(2)*TrickHold) | (random.Next(4) == 0 ? 2 : 0) | (random.Next(3) == 0 ? 4 : random.Next(3) == 0 ? 8 : 0);
                int tap = random.Next(3) == 0 ? (1 << random.Next(3)) << 5 : 0;
                if (random.Next(5) == 0) tap |= TrickMod;
                if (Math.Abs(k.Lane) > 4) Warp(sim,k,k.Distance,0,Math.Max(20,k.Speed));
                Step(sim,held | tap);
                Check(!float.IsNaN(k.X+k.Y+k.Z+k.Roll+k.Pitch+k.Yaw+k.Rise) && k.Rise >= 0 && k.Height >= 0,"Mashing broke the pose");
                Check(k.ComboTricks >= 0 && k.ComboPoints >= 0 && k.ComboTricks <= 30,"Mashing broke the score");
                Check(k.Chain <= 8 && k.Air < 2,"Mashing kept the kart in the air");
                Check(k.LastCombo.Length < 400,"Mashing grew the line for ever");
            }
            // On clear road after the last pad, everything winds down.
            sim.Track.Pads = new SimPad[0];
            Step(sim,1,200);
            Check(!k.ComboLive && !k.Manual && k.Rise == 0,"Mashing left a combo running");
        }
    }

    static void SeatChanges()
    {
        // A computer driver takes the seat in the middle of a grab, a grind
        // or a wheelie, and has to land it.
        for (int kind = 0; kind < 3; kind++)
        {
            SimKart k;
            SimRace sim;
            if (kind == 0)
            {
                sim = OffRamp(out k);
                Step(sim,1 | TrickHold | TapNone); Step(sim,1 | TrickHold,20);
                Check(k.GrabPose > .9f,"No grab to take over");
            }
            else if (kind == 1) { sim = OffRamp(out k,kind:2); Step(sim,1,8); }
            else { sim = IntoManual(out k); Step(sim,1 | TrickHold,8); }
            Step(sim,-1,240);
            Check(k.Air <= 0 && !k.Rail && !k.Manual && k.Rise == 0 && k.SketchyAt < 0 && k.Recoveries == 0 && k.Speed > 15,
                "A computer driver could not finish the move "+kind);
            Step(sim,1,120);
            Check(!k.ComboLive && !k.Manual,"The seat came back with a combo stuck "+kind);
        }
        // Stepping out keeps the points.
        var walk = OffRamp(out var w);
        Step(walk,1 | TapLeft); Fly(walk,w);
        w.Speed = 0;
        Step(walk,SimRace.BoardBit);
        Step(walk,0,3);
        if (w.Running) Check(!w.ComboLive && w.BankedScore == 175 && w.BailedAt < 0,"Stepping out lost the combo");
    }

    static void VariedField()
    {
        foreach (int cc in new[] { 50, 200 })
        {
            var names = new HashSet<string>();
            int stars = 0;
            var prints = new List<long>();
            for (int run = 0; run < 2; run++)
            {
                var race = new SimRace(Track(0),Array.Empty<int>(),27,engineCC:cc);
                long print = 17;
                var steps = new int[SimRace.GridSize];
                for (int i = 0; i < 60*75; i++)
                {
                    race.Step(Array.Empty<int>());
                    foreach (var k in race.Karts)
                    {
                        unchecked { print = print*31 + k.ComboPoints + k.ComboStep*7 + (long)(k.Rise*1000) + (long)(k.Height*1000); }
                        if (run > 0 || k.ComboStep == steps[k.Seat]) continue;
                        steps[k.Seat] = k.ComboStep;
                        foreach (var name in k.LastCombo.Split(new[]{" + "},StringSplitOptions.None)) names.Add(name);
                        if (k.Move >= SimRace.Signature) stars++;
                    }
                }
                prints.Add(print);
            }
            Check(prints[0] == prints[1],"The same race did different tricks");
            Check(names.Count >= 20,"The field only knows "+names.Count+" tricks at "+cc);
        }
    }
}
