using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SundayServiceKart;

// Tricks, crashes, footwork, kart ratings and aircraft in the same race. Each
// has its own suite. These are the moments where two of them meet.
static partial class SimulationTests
{
    static void Together()
    {
        CrashInAnyTrick();
        ItemInACombo();
        KnockedOutOfAStarMove();
        SavedAndStraightOn();
        RollOutOfAThrow();
        SwapsAndCrashes();
        HitInReverse();
        LowAndQuickUnderFire();
        ShotOnARamp();
        KartsInTheAir();
        ThrownPastShortcuts();
        RivalsPickThemselvesUp();
        Mixed();
        WildRooms();
        Console.WriteLine("Crashes in tricks, saves, rolls out of a throw, swaps, slides under fire and wild rooms passed.");
    }

    // Nothing of the move is left on the driver or the kart.
    static bool Untangled(SimKart k) => k.Move == 0 && k.GrabKind == 0 && k.GrindKind == 0 && k.GrabPose == 0 && k.GrindPose == 0 &&
        k.ManualPose == 0 && k.Rise == 0 && !k.Manual && !k.Grabbing && k.Chain == 0 && k.QueuedTrick == 0 && k.Trick == "" && !k.Rail && !k.OnRamp;

    // Every way of being busy with a trick, half a second after the first
    // points of the combo.
    static readonly string[] Busy = { "flip","grab","grind","manual","slide","between two tricks","star move" };
    static SimRace InTheMiddle(int state, out SimKart k, int id = 3)
    {
        SimRace sim;
        switch (state)
        {
            case 0:
                sim = OffRamp(out k,id);
                Step(sim,1 | TapLeft); Step(sim,1,9);
                Check(k.Move != 0,"No flip");
                break;
            case 1:
                sim = OffRamp(out k,id);
                Step(sim,1 | TrickHold | TapRight); Step(sim,1 | TrickHold,20);
                Check(k.GrabPose == 1 && k.Rise > .5f,"No grab");
                break;
            case 2:
                sim = OffRamp(out k,id,kind:2,bits:1 | 4);
                Step(sim,1,16);
                Check(k.Rail && k.GrindPose == 1,"No grind");
                break;
            case 3:
                sim = IntoManual(out k);
                Step(sim,1 | TrickHold,24);
                Check(k.Manual && k.ManualPose == 1,"No manual");
                break;
            case 4:
                sim = IntoManual(out k);
                Step(sim,1 | TrickHold | 4,30);
                Check(k.Slide != 0,"No slide");
                break;
            case 5:
                sim = OffRamp(out k,id);
                Step(sim,1 | TapLeft);
                Fly(sim,k);
                Step(sim,1,8);
                break;
            default:
                sim = OffRamp(out k,id);
                k.StarPoints = SimRace.StarMeter;
                Step(sim,1 | TapNone | TrickMod); Step(sim,1,22);
                Check(k.Move >= SimRace.Signature,"No star move");
                break;
        }
        Check(k.ComboLive && k.ComboPoints > 0,"No combo in the "+Busy[state]);
        return sim;
    }

    // Whatever the driver was doing, a crash takes the combo, lets go of the
    // kart, and leaves nothing behind that a later trick could trip over.
    static void CrashInAnyTrick()
    {
        for (int state = 0; state < Busy.Length; state++)
            foreach (int kind in new[] { SimRace.Mallet,SimRace.Puddle,SimRace.Barrel,SimRace.Burst })
            {
                var sim = InTheMiddle(state,out var k);
                int best = k.BestCombo, stars = k.StarPoints;
                string where = Busy[state]+" hit by "+kind;
                Check(sim.Topple(k,kind,1,.3f) && k.Crashing,"No crash in the "+where);
                Step(sim,1 | TrickHold);
                Check(!k.ComboLive && k.BailedAt > 0 && k.BankedAt < 0 && k.BestCombo == best && k.StarPoints == stars,"Points kept in the "+where);
                Check(Untangled(k),"Still busy after the "+where);
                float bailed = k.BailedAt;
                int ticks = 0;
                for (; k.Crashing && ticks < 140; ticks++) Step(sim,1 | TrickHold | (ticks%7 == 0 ? TapLeft | TrickMod : 0));
                Check(ticks < 131 && Untangled(k) && !k.ComboLive && k.BailedAt == bailed && k.SavedAt < 0,"Did not get over the "+where);
                Step(sim,1,40);
                Check(!k.Crashing && k.Air <= 0 && Level(k) && k.Speed > 5,"Not driving after the "+where);
                // The next combo starts from nothing.
                Warp(sim,k,29.8f,0,35);
                for (int i = 0; i < 30 && k.Air <= 0 && !k.Rail; i++) Step(sim,1);
                if (state != 2) { Step(sim,1 | TapRight); Step(sim,1,3); }
                Check(k.ComboLive && k.ComboTricks == 1 && k.ComboPoints == (state == 2 ? 100 : 175),"A new combo began with "+k.ComboPoints+" x "+k.ComboTricks+" after the "+where);
            }
    }

    // The same through the front door: a real mallet, a real balloon and a
    // real peanut on a kart that is rolling along with a combo.
    static void ItemInACombo()
    {
        foreach (int state in new[] { 3,4,5 })
        {
            var race = new SimRace(Runway(),new[] { 6,7 },engineCC:100);
            var keys = new[] { 3,3 };
            for (int i = 0; i < 181; i++) race.Step(keys);
            var k = race.Karts[0]; var other = race.Karts[1];
            Warp(race,k,1300,0,40); Warp(race,other,1296,2,40);
            k.Coins = 5;
            keys[0] = 1 | TrickHold | TapNone; keys[1] = 1;
            race.Step(keys);
            keys[0] = 1 | TrickHold;
            for (int i = 0; i < 14; i++) race.Step(keys);
            keys[0] = 1;
            race.Step(keys);
            keys[0] = 1 | TapLeft;
            race.Step(keys);
            keys[0] = 1;
            for (int i = 0; i < 90 && k.Air > .2f; i++) race.Step(keys);
            if (state != 5) { keys[0] = 1 | TrickHold | TapNone; race.Step(keys); keys[0] = 1 | TrickHold; }
            for (int i = 0; i < 90 && k.Air > 0; i++) race.Step(keys);
            if (state == 4) keys[0] |= 4;
            for (int i = 0; i < (state == 5 ? 6 : 16); i++) race.Step(keys);
            Check(k.ComboLive && (state != 3 || k.Manual) && (state != 4 || k.Slide != 0),"No combo on the ground for "+Busy[state]);
            Warp(race,other,k.Distance-3,k.Lane+1.5f,k.Speed);
            other.StorePrize(SimRace.Mallet,1,0,0,false);
            keys[1] = 1 | Paint;
            for (int i = 0; i < 50 && !k.Crashing; i++) { race.Step(keys); keys[1] = 1; }
            Check(k.Crashing && k.CrashKind == SimRace.Mallet && k.Coins == 3,"The mallet missed the "+Busy[state]);
            Check(!k.ComboLive && k.BailedAt == race.Time && Untangled(k),"The mallet spared the combo of the "+Busy[state]);
        }
    }

    // Paint reaches people in the air as well. Halfway through any star
    // move the driver goes one way and the kart the other.
    static void KnockedOutOfAStarMove()
    {
        for (int id = 0; id < SimRace.DriverCount; id++)
        {
            var sim = InTheMiddle(6,out var k,id);
            float height = k.Height, head = k.Y+k.Rise;
            k.DriverHP = 0;
            sim.Eject(k,1,.2f);
            Check(Math.Abs(k.Y-head-.5f) < .01f,"Racer "+id+" was thrown from the seat");
            Step(sim,1);
            Check(k.Flying && k.WreckFlying && !k.ComboLive && k.BailedAt > 0 && Untangled(k),"Racer "+id+" kept posing without a kart");
            Check(Math.Abs(k.Wreck.Height-height) < 1.5f,"The kart of racer "+id+" jumped to "+k.Wreck.Height+" from "+height);
            for (int i = 0; i < 200 && (k.Flying || k.WreckFlying); i++) Step(sim,1);
            Check(!k.Flying && !k.WreckFlying && k.MustReturn && k.Air <= 0,"Racer "+id+" never landed");
            for (int i = 0; i < 400 && k.Running; i++) Step(sim,1 | (sim.AtKart(k) ? Board : 0));
            Check(!k.Running && k.StarPower == 0,"Racer "+id+" never got back");
        }
    }

    // One press, one job. The press that saves a crash does not hop as well,
    // and a combo can start right after it.
    static void SavedAndStraightOn()
    {
        int saved = 0;
        for (int late = 0; late < 15; late++)
        {
            var sim = OffRamp(out var k);
            Step(sim,1 | TapLeft); Fly(sim,k);
            sim.Topple(k,SimRace.Barrel,1,1);
            for (int i = 0; i < 200 && k.CrashBounces == 0; i++) Step(sim,1);
            Step(sim,1,late);
            bool down = !k.Crashing;
            Step(sim,1 | TapNone);
            if (k.SavedAt < 0) continue;
            saved++;
            Check(!down || (k.Air <= 0 && !k.ChargingJump && k.Chain == 0),"A save hopped as well");
            while (k.Crashing) Step(sim,1);
            Check(k.Speed > .7f*35 && k.Boost > sim.Time && !k.ComboLive,"The save got lost");
            Step(sim,1 | TapNone);
            Step(sim,1);
            Check(k.Air > 0,"Could not hop after a save");
        }
        Check(saved > 10,"Only "+saved+" of the late presses saved it");
    }

    // Thrown out, a press just before the ground turns the landing into a
    // roll or a slide, and both get home sooner than lying there.
    static void RollOutOfAThrow()
    {
        foreach (int move in new[] { SimRace.DodgeInput,SimRace.SlideInput,HopTap })
        {
            var race = ParkedGrid(out var keys);
            var k = race.Karts[0];
            Warp(race,k,110,0,40);
            keys[0] = 1;
            k.DriverHP = 0;
            race.Step(keys);
            while (k.Flying && !(k.Bounces > 1 && k.Air < .12f)) race.Step(keys);
            keys[0] = 1 | move;
            race.Step(keys);
            keys[0] = 1;
            for (int i = 0; i < 12 && k.Flying; i++) race.Step(keys);
            race.Step(keys);
            Check(!k.Flying && (move == SimRace.DodgeInput ? k.Rolling && k.Dodging : move == SimRace.SlideInput ? k.Sliding : k.Air > 0),
                "The landing forgot move "+move);
            for (int i = 0; i < 400 && k.Running; i++) { keys[0] = 1 | (race.AtKart(k) ? Board : 0); race.Step(keys); }
            Check(!k.Running && k.DriverHP == 100,"Never got home after move "+move);
        }
        // A press long before is not remembered, and nobody rolls in the air.
        var early = ParkedGrid(out var pad);
        var one = early.Karts[0];
        Warp(early,one,110,0,40);
        one.DriverHP = 0;
        early.Step(pad);
        pad[0] = SimRace.DodgeInput; early.Step(pad); pad[0] = 0;
        while (one.Flying) { Check(!one.Rolling && !one.Dodging && !one.Sliding,"Rolled in mid-air"); early.Step(pad); }
        early.Step(pad,1);
        Check(!one.Rolling,"A roll from two seconds ago");
    }

    static void Step(this SimRace race, int[] keys, int times) { for (int i = 0; i < times; i++) race.Step(keys); }

    // Taking a kart, being tossed out of one, and either in a crash.
    static void SwapsAndCrashes()
    {
        var race = ParkedGrid(out var keys);
        var thief = race.Karts[0]; var victim = race.Karts[1];
        Warp(race,thief,300,0,0); Warp(race,victim,303,0,0);
        for (int i = 2; i < 12; i++) Warp(race,race.Karts[i],600+20*i,0,0);
        keys[0] = Board; race.Step(keys); keys[0] = 0;
        Warp(race,thief,303.5f,3,0);
        race.Topple(victim,SimRace.Barrel,1,0);
        int own = thief.KartId, theirs = victim.KartId;
        keys[0] = Board; race.Step(keys); keys[0] = 0;
        // A tumbling kart cannot be taken. The thief gets the own one back.
        Check(victim.Crashing && victim.KartId == theirs && thief.KartId == own && !thief.Running,"Took a kart in mid-air");
        while (victim.Crashing) race.Step(keys);
        Check(!victim.Running && victim.KartHP == 100,"The crash lost the victim");

        // Swapped in the middle of a manual: the points are banked, the
        // wheels come down and both karts drive on.
        race = ParkedGrid(out keys);
        thief = race.Karts[0]; victim = race.Karts[1];
        for (int i = 2; i < 12; i++) Warp(race,race.Karts[i],1600+20*i,0,0);
        Warp(race,thief,330,3.2f,0);
        keys[0] = Board; race.Step(keys); keys[0] = 0;
        Warp(race,victim,200,0,40);
        keys[1] = 1 | TapNone; race.Step(keys);
        keys[1] = 1 | TrickHold | TapNone; race.Step(keys);
        keys[1] = 1 | TrickHold;
        for (int i = 0; i < 40 && !victim.Manual; i++) race.Step(keys);
        for (int i = 0; i < 16; i++) race.Step(keys);
        Check(victim.Manual && victim.ComboLive,"No manual to interrupt");
        Warp(race,thief,victim.Distance,3.2f,0);
        theirs = victim.KartId;
        keys[0] = Board; race.Step(keys); keys[0] = 1;
        Check(thief.KartId == theirs && !thief.Running && victim.Running && !victim.MustReturn,"No swap");
        Check(!victim.ComboLive && victim.BankedAt > 0 && victim.BailedAt < 0 && Untangled(victim) && Untangled(thief),"A swap lost the combo or kept the wheelie");
        // Straight into a crash on the very next tick.
        race.Topple(thief,SimRace.Chaser,0,1);
        for (int i = 0; i < 140; i++) race.Step(keys);
        Check(!thief.Crashing && thief.KartId == theirs && thief.Speed > 5,"The new driver never recovered");
        Check(!victim.Running && !victim.Crashing,"The old driver never got a spare");

        // Someone else's empty kart still turning over belongs to its owner.
        race = ParkedGrid(out keys);
        thief = race.Karts[0]; victim = race.Karts[1];
        for (int i = 2; i < 12; i++) Warp(race,race.Karts[i],1600+20*i,0,0);
        Warp(race,victim,300,0,0); Warp(race,thief,304,2,0);
        keys[0] = Board; race.Step(keys); keys[0] = 0;
        theirs = victim.KartId;
        victim.DriverHP = 0;
        race.Step(keys);
        for (int i = 0; i < 40; i++)
        {
            keys[0] = i%5 == 0 && thief.Running ? Board | SimRace.SlideInput : 1;
            race.Step(keys);
            Check(victim.KartId == theirs,"Took a knocked out driver's kart");
        }
    }

    // Hit while backing up. It lands on its wheels, and gas goes forwards.
    static void HitInReverse()
    {
        foreach (int kind in new[] { SimRace.Mallet,SimRace.Barrel,SimRace.Chaser,SimRace.Shot })
        {
            var sim = Trial(Runway());
            var k = sim.Karts[0];
            Warp(sim,k,400,0,0);
            Step(sim,2,150);
            Check(k.Reverse && k.Speed > 5 && k.Distance < 398,"Not backing up");
            float from = k.Distance;
            Check(sim.Topple(k,kind,0,1),"No crash in reverse");
            Step(sim,2,130);
            Check(!k.Crashing && Math.Abs(k.Distance-from) < 60 && !float.IsNaN(k.X),"Lost in reverse at "+k.Distance);
            Step(sim,1,150);
            float at = k.Distance;
            Step(sim,1,60);
            Check(!k.Reverse && k.Distance > at+10 && Level(k),$"Gas after a crash in reverse went from {at} to {k.Distance}");
        }
    }

    // Shots at chest height pass over a slide whatever they weigh, a blast
    // beside a roll does nothing, and both hurt once the move is over.
    static void LowAndQuickUnderFire()
    {
        foreach (int gun in new[] { SimRace.SMG,SimRace.Shotgun,SimRace.Rifle,SimRace.Sniper,SimRace.Cannon,SimRace.Lever,SimRace.Gatling,SimRace.Carbine })
            foreach (bool slide in new[] { false,true })
            {
                var race = Shootout(out var keys,out var shooter,out var target,gun);
                Warp(race,shooter,130,0,0);
                keys[0] = SimRace.PackAim(0,0) | Paint;
                keys[1] = 1;
                for (int i = 0; i < 6; i++) { keys[0] &= ~Paint; race.Step(keys); }
                keys[1] = 1 | (slide ? SimRace.SlideInput : 0);
                race.Step(keys);
                keys[1] = 1; keys[0] |= Paint;
                for (int i = 0; i < 14; i++) race.Step(keys);
                Check(slide == target.Sliding,"Not sliding");
                int bite = 100-target.DriverHP;
                Check(slide ? bite == 0 && target.Message == "Slid under!" && target.EvadedTick > target.MoveTick : bite > 0,
                    $"{SimRace.GunName(gun)} took {bite} from someone {(slide ? "sliding" : "running")}, said {target.Message}");
            }
        foreach (int gun in new[] { SimRace.RPG,SimRace.Plasma })
            foreach (bool roll in new[] { false,true })
            {
                // At their feet, so that it goes off beside them.
                var race = Shootout(out var keys,out var shooter,out var target,gun);
                Warp(race,shooter,137,0,0);
                Warp(race,target,145,1.4f,0);
                race.AddSolid(0,146.5f,3,.2f,0,-1,6);
                keys[0] = SimRace.PackAim(0,0) | Paint;
                race.Step(keys);
                keys[0] = 0;
                int hurt = 0;
                bool dodged = false;
                for (int i = 0; i < 40; i++)
                {
                    keys[1] = roll && race.Rounds.Count > 0 && race.Rounds[0].Ended == 0 && race.Rounds[0].At.Z > 141.5f && target.MoveTick == 0 ? SimRace.DodgeInput | 8 : 0;
                    race.Step(keys);
                    hurt = Math.Max(hurt,100-target.DriverHP);
                    dodged |= target.Message == "Dodged!";
                }
                Check(roll ? hurt == 0 && dodged : hurt > 0 && !dodged,$"{SimRace.GunName(gun)} beside a {(roll ? "roll" : "stand")} took {hurt}, dodged {dodged}");
            }
        // Knocked along in a leap, never through a fence.
        var leap = Shootout(out var pad,out var gunner,out var jumper,SimRace.Cannon);
        Warp(leap,gunner,130,0,0);
        pad[1] = HopTap | HoldJump1; leap.Step(pad); pad[1] = HoldJump1;
        for (int i = 0; i < 6; i++) leap.Step(pad);
        float z = jumper.Z;
        pad[0] = SimRace.PackAim(0,.15f) | Paint;
        leap.Step(pad,30);
        Check(jumper.DriverHP < 100 && jumper.Z > z+1.5f,$"A shot in the air moved a jumper {jumper.Z-z} m, HP {jumper.DriverHP}");
    }

    // Being shot on a ramp pushes a runner along it and not through it.
    static void ShotOnARamp()
    {
        var track = Runway();
        track.Pads = new[] { new SimPad { D = 140,Type = 1,Size = 7 } };
        var race = new SimRace(track,new[] { 3 },23);
        for (int i = 0; i < 180; i++) race.Step(new[] { 0 });
        var k = race.Karts[0];
        Warp(race,k,110,0,0);
        race.Step(new[] { Board });
        Warp(race,k,136,0,0);
        for (int i = 0; i < 100 && k.Distance < 144.5f; i++) race.Step(new[] { 1 });
        Check(k.Y > .6f && k.Air <= 0,"Not up on the ramp");
        k.StaggerX = 2; k.StaggerZ = -2;
        for (int i = 0; i < 20; i++)
        {
            race.Step(new[] { 0 });
            Check(k.Air > 0 || Math.Abs(k.Y-Math.Max(0,k.Distance-140)*.16f) < .06f,"Fell through the ramp to "+k.Y+" at "+k.Distance);
        }
    }

    // Floaty karts jump higher and crash higher, heavy ones do neither and
    // push the others about.
    static void KartsInTheAir()
    {
        const int rocket = 4, combine = 0, average = 14;
        float Jump(int vehicle)
        {
            var track = Runway();
            track.Pads = new[] { new SimPad { Type = 1, D = 30, X = 0, Size = 37 } };
            var sim = Trial(track,3,vehicle);
            var k = sim.Karts[0];
            Warp(sim,k,29.8f,0,35);
            float top = 0;
            for (int i = 0; i < 200; i++) { Step(sim,1); top = Math.Max(top,k.Height); if (top > 1 && k.Air <= 0) break; }
            return top;
        }
        float a = Jump(rocket), b = Jump(average), c = Jump(combine);
        float x = Peak(rocket), y = Peak(average), z = Peak(combine);
        Check(a > 1.02f*b && b > 1.1f*c,$"Ramps threw them {a:F2}, {b:F2} and {c:F2} m");
        Check(x > 1.02f*y && y > 1.1f*z,$"Crashes threw them {x:F2}, {y:F2} and {z:F2} m");
        Console.WriteLine($"Rocket, wagon and combine off a ramp: {a:F1}, {b:F1} and {c:F1} m. Hit by a barrel: {x:F1}, {y:F1} and {z:F1} m.");
    }

    // A kart thrown across the mouth of a shortcut comes down on the road it
    // was on, and is not measured from the shortcut and put back.
    static void ThrownPastShortcuts()
    {
        int flights = 0;
        Parallel.For(0,SimRace.CourseCount,new ParallelOptions { MaxDegreeOfParallelism = 6 },id =>
        {
            var track = Track(id);
            foreach (var cut in track.Cuts)
                for (int n = 0; n < 48; n++)
                {
                    var sim = Trial(track,(n%3+1)*2,n%SimRace.VehicleCount);
                    var k = sim.Karts[0];
                    // From either side, so many of them fly over the mouth.
                    float lane = Math.Sign(cut.Lane)*(n%6-1.5f)*1.4f;
                    Warp(sim,k,cut.Start-3-n%8*4,lane,30+n%5*6);
                    if (k.Distance < 5 || !sim.CanTopple(k)) continue;
                    sim.Topple(k,CrashKinds[n%14],(float)Math.Sin(n),(float)Math.Cos(n));
                    int back = k.Recoveries;
                    for (int i = 0; i < 150 && k.Crashing; i++)
                    {
                        Step(sim,1);
                        Check(k.Cut < 0,$"Course {id} threw a kart into the shortcut at {cut.Start:F0}");
                    }
                    Check(!k.Crashing && Math.Abs(k.Lane) < SimRace.Pavement && k.Recoveries == back,
                        $"Course {id} left a kart {k.Lane:F1} m off the road at {k.Distance:F0}");
                    System.Threading.Interlocked.Increment(ref flights);
                }
        });
        Check(flights > 500,"Only "+flights+" crashes beside a shortcut");
        Console.WriteLine($"{flights} karts thrown past the mouth of a shortcut stayed on their road.");
    }

    // A crash in the middle of their tricks costs computer karts the combo
    // and nothing else. They drive on without being put back on the road.
    static void RivalsPickThemselvesUp()
    {
        int hits = 0, bails = 0, mid = 0;
        Parallel.For(0,SimRace.CourseCount,new ParallelOptions { MaxDegreeOfParallelism = 6 },id =>
        {
            var race = new SimRace(Track(id),Array.Empty<int>(),(uint)id+5,engineCC:Classes[id%3]);
            race.PeanutEnabled = false;
            for (int i = 0; i < 60*20; i++) race.Step(null);
            var rescued = race.Karts.Select(k=>k.Recoveries).ToArray();
            var free = new int[race.Karts.Length];
            for (int tick = 0; tick < 60*40; tick++)
            {
                foreach (var k in race.Karts)
                {
                    // Only on the ground, like any item, and well apart.
                    if (tick < free[k.Seat] || !k.ComboLive || k.Exploring || k.Cut >= 0 || !race.CanTopple(k)) continue;
                    free[k.Seat] = tick+900;
                    bool manual = k.Manual;
                    float bail = k.BailedAt;
                    rescued[k.Seat] = k.Recoveries;
                    Check(race.Topple(k,CrashKinds[(tick+k.Seat)%14],(float)Math.Sin(tick),(float)Math.Cos(tick)),"No crash");
                    Check(!k.ComboLive && k.BailedAt > bail && Untangled(k),$"Course {id} seat {k.Seat} kept the combo");
                    System.Threading.Interlocked.Increment(ref hits);
                    if (manual) System.Threading.Interlocked.Increment(ref mid);
                }
                race.Step(null);
                foreach (var k in race.Karts)
                    if (tick < free[k.Seat]-660) Check(k.Recoveries == rescued[k.Seat],$"Course {id} seat {k.Seat} had to be put back after a crash at {k.Distance:F0}");
            }
            System.Threading.Interlocked.Add(ref bails,race.Karts.Count(k=>k.BailedAt > 0));
        });
        Check(hits > 400 && mid > 5,$"Only {hits} crashes, {mid} of them in a manual");
        Console.WriteLine($"{hits} computer karts were hit in a combo, {mid} of them on two wheels, and drove on.");
    }

    // Twelve people press everything at once, in and out of their karts and
    // both aircraft, with blasters, prizes and full star meters. The relay
    // repeats held bits and merges presses, seats come and go, and two
    // computers must agree on every number.
    static void WildRooms()
    {
        var rooms = new[] { (3,50),(SimRace.Suzuka,100),(SimRace.Monaco,200),(2,200),(18,100),(20,100) };
        int crashes = 0, bails = 0, banks = 0, outs = 0, rolls = 0, boards = 0, flights = 0, pops = 0, jumps = 0;
        var fields = typeof(SimKart).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Where(f=>f.FieldType == typeof(float) || f.FieldType == typeof(int) || f.FieldType == typeof(bool)).ToArray();
        Parallel.For(0,rooms.Length,new ParallelOptions { MaxDegreeOfParallelism = 6 },n =>
        {
            SimRace Room()
            {
                var made = new SimRace(Track(rooms[n].Item1),Enumerable.Range(0,12).ToArray(),(uint)n+77,engineCC:rooms[n].Item2,
                    vehicles:Enumerable.Range(0,12).Select(i=>(i*7+n*5)%SimRace.VehicleCount).ToArray(),
                    partyLayout:n%2 == 0 ? SimRace.DefaultPartyLayout : null);
                foreach (var k in made.Karts) k.SteeringAssist = k.Seat%3 != 0;
                return made;
            }
            var race = Room(); var twin = Room();
            var random = new Random(n+40);
            var held = new int[12]; var keys = new int[12]; var walked = new bool[12];
            var last = new float[12];
            var left = race.Aircraft.Select(a=>a.LeftTick).ToArray();
            for (int tick = 0; tick < 60*60; tick++)
            {
                for (int i = 0; i < 12; i++)
                {
                    var k = race.Karts[i];
                    if (random.Next(14) == 0)
                        held[i] = (random.Next(5) == 0 ? random.Next(4) : 1) | new[] { 0,0,4,8 }[random.Next(4)] | (random.Next(3) == 0 ? 16 : 0) |
                            (k.Running ? random.Next(2)*SimRace.FootJumpBit | (random.Next(2) == 0 ? SimRace.PackAim((float)random.NextDouble()-.5f,0) : 0) : 0);
                    int tap = random.Next(12) == 0 ? new[] { TapNone,TapLeft,TapRight,TapNone | TrickMod,TapLeft | TrickMod,SimRace.DodgeInput,SimRace.SlideInput,Paint }[random.Next(8)] : 0;
                    if (k.Gun > 0 && k.Running && random.Next(4) == 0) tap |= Paint;
                    if (random.Next(k.Aloft ? 900 : k.Running ? 40 : 400) == 0) tap |= Board;
                    if (k.Piloting && random.Next(4) == 0) tap |= random.Next(3) == 0 ? SimRace.DiscardBit : Paint;
                    keys[i] = i > 8 && tick/900%2 == 1 ? -1 : held[i] | tap;
                }
                // It is a long way to an aircraft, so bring one of the runners.
                foreach (var r in new[] { race,twin })
                    foreach (var a in r.Aircraft)
                    {
                        var k = r.Karts[(tick/7+a.Index*5)%12];
                        if (tick%7 != 0 || !r.AircraftReady(a) || !k.Running || k.Aloft || k.MustReturn || k.Air > 0) continue;
                        k.X = a.Spot.X+3; k.Y = a.Spot.Y; k.Z = a.Spot.Z+2;
                        keys[k.Seat] = Board | (tick%2 == 0 ? SimRace.SlideInput : 0);
                    }
                if (tick%20 == 0)
                    foreach (var r in new[] { race,twin })
                    {
                        int turn = tick/20;
                        var k = r.Karts[turn*5%12];
                        k.StorePrize(CrashKinds[turn*5%14],0,0,0,false);
                        if (turn%2 == 0) k.Gun = new[] { SimRace.RPG,SimRace.Cannon,SimRace.Gatling,SimRace.Plasma,SimRace.Shotgun }[turn/2%5];
                        if (turn%5 == 0) k.DriverHP = Math.Min(k.DriverHP,5);
                        if (turn%20 == 0) k.StarPoints = SimRace.StarMeter;
                        // The field soon spreads out, so some hits come from nowhere.
                        var hit = r.Karts[turn*7%12];
                        if (turn%2 == 1 && r.CanTopple(hit)) r.Topple(hit,CrashKinds[turn%14],turn%3-1,1);
                        if (turn%9 == 0)
                            foreach (var a in r.Aircraft)
                                if (a.Pilot >= 0) r.HurtAircraft(r.Karts[a.Pilot],hit,hit.ParkedPose,3,60);
                    }
                race.Step(keys); twin.Step((int[])keys.Clone());
                for (int i = 0; i < 12; i++)
                {
                    var k = race.Karts[i]; var t = twin.Karts[i];
                    string where = $"room {n} seat {i} tick {tick} kind {k.CrashKind}";
                    foreach (var f in fields)
                        if (!f.GetValue(k).Equals(f.GetValue(t))) throw new Exception($"Two computers disagree on {f.Name}: {where}");
                    Check(float.IsFinite(k.X+k.Y+k.Z+k.Yaw+k.Pitch+k.Roll+k.Speed+k.Height+k.Lane+k.ComboGap),"Numbers ran away: "+where);
                    Check((k.Running ? 1 : 0)+(k.Crashing ? 1 : 0) < 2 && (!k.Crashing || Untangled(k)),"Crashing and something else: "+where);
                    Check(!k.Running || (!k.ComboLive && Untangled(k)),"Doing tricks without a kart: "+where);
                    Check(k.Running || !(k.Rolling || k.Sliding || k.Dodging || k.Sprinting),"Footwork in the seat: "+where);
                    Check(!k.Flying || !(k.Rolling || k.Sliding || k.Dodging),"Footwork in a throw: "+where);
                    Check(!k.Aloft || (k.Running && Seated(k)),"Flying and something else: "+where);
                    // Hits from outside come between two ticks.
                    if (k.CrashedAt > last[i]) { last[i] = k.CrashedAt; System.Threading.Interlocked.Increment(ref crashes); }
                    if (k.BailedAt == race.Time) System.Threading.Interlocked.Increment(ref bails);
                    if (k.BankedAt == race.Time) System.Threading.Interlocked.Increment(ref banks);
                    if (k.LaunchedAt == race.Time) System.Threading.Interlocked.Increment(ref outs);
                    if (k.Rolling && k.MoveTick == race.Tick) System.Threading.Interlocked.Increment(ref rolls);
                    if (walked[i] && !k.Running) System.Threading.Interlocked.Increment(ref boards);
                    walked[i] = k.Running;
                    if (k.Piloting && race.Aircraft[k.Aircraft].TakenTick == race.Tick) System.Threading.Interlocked.Increment(ref flights);
                }
                for (int i = 0; i < race.Aircraft.Length; i++)
                {
                    var a = race.Aircraft[i]; var b = twin.Aircraft[i];
                    Check(a.HP == b.HP && a.Fuel == b.Fuel && a.Pilot == b.Pilot && a.LeftTick == b.LeftTick && a.StainCount == b.StainCount,
                        $"Two computers disagree on an aircraft: room {n} tick {tick}");
                    Check(a.Pilot < 0 || race.Karts[a.Pilot].Aircraft == i,$"Nobody at the controls: room {n} tick {tick}");
                    if (a.LeftTick == left[i]) continue;
                    left[i] = a.LeftTick;
                    System.Threading.Interlocked.Increment(ref jumps);
                    if (a.Popped) System.Threading.Interlocked.Increment(ref pops);
                }
            }
        });
        Check(crashes > 200 && bails > 30 && banks > 100 && outs > 20 && rolls > 20 && boards > 100 && flights > 12 && jumps > 12 && pops > 3,
            $"Too quiet: {crashes} crashes, {bails} bails, {banks} banks, {outs} knockouts, {rolls} rolls, {boards} boardings, {flights} flights, {jumps} parachutes, {pops} pops");
        Console.WriteLine($"Six wild rooms agreed on {crashes} crashes, {bails} bails, {banks} banked combos, {outs} knockouts, {rolls} rolls, {boards} boardings, {flights} flights and {pops} popped aircraft.");
    }
}
