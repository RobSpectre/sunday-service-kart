using System;
using System.Linq;
using SundayServiceKart;

// Getting back into the kart after a knockout, laps run on foot, and presses
// that come a moment early or late.
static partial class SimulationTests
{
    const int Call = 128 << 5, Throw = SimRace.DiscardBit;

    static void Returns()
    {
        HurriedBoarding();
        LapsOnFoot();
        ShieldInTheSeat();
        ChainedSpeed();
        ForgottenRun();
        CallInMidAir();
        BoardAndThrow();
        Console.WriteLine("Hurried boarding, laps on foot, shields, chained moves and calls in mid-air passed.");
    }

    // Out of the kart by paint, down on the ground and still holding `held`.
    static SimKart Thrown(SimRace race, float d, int held = 0)
    {
        var k = race.Karts[0];
        Warp(race,k,d,0,20);
        k.Exploring = false;
        k.Shield = k.Hit = 0;
        k.DriverHP = 0;
        Step(race,held);
        for (int i = 0; i < 400 && k.Flying; i++) Step(race,held);
        Check(k.MustReturn && !k.Flying && k.Running,"Not thrown out");
        return k;
    }

    static void HurriedBoarding()
    {
        foreach (int id in new[] { 0,3,12 })
            // With the trigger held the kart takes nobody in by itself.
            foreach (int held in new[] { GasOn,GasOn | Fire })
            {
                var first = Airshow(id);
                var k = Thrown(first,first.Length*.3f,held);
                int arrival = 0;
                while (k.Running && !first.AtKart(k) && arrival < 900) { Step(first,held); arrival++; }
                Check(arrival > 30 && arrival < 600,"Never got near the kart on "+id);
                foreach (int press in new[] { -44,-28,-12,-6,-1,0,1,3,6,12,18,30,44 })
                {
                    if (held != GasOn && press > 0) continue;
                    var race = Airshow(id);
                    k = Thrown(race,race.Length*.3f,held);
                    for (int i = 0; i < arrival+press; i++) Step(race,held);
                    Step(race,held | Leave);
                    Step(race,held,90);
                    Check(!k.Running && !k.MustReturn,$"A press {press} ticks from the kart left the driver on foot on {id}, holding {held}");
                    // It is still the way out a moment later.
                    Step(race,Leave);
                    Check(k.Running,"Could not get out again");
                }
            }
        // Feet first counts as well.
        foreach (int late in new[] { 1,6,30 })
        {
            var race = Trial(Runway());
            var k = Thrown(race,110,1);
            for (int i = 0; i < 300 && k.Running; i++)
            {
                float x = k.ParkedPose.X-k.X, z = k.ParkedPose.Z-k.Z;
                Step(race,1 | (x*x+z*z < 25 ? SimRace.SlideInput : 0));
            }
            Step(race,1,late-1);
            Step(race,1 | Leave);
            Check(!k.Running,$"Slid in and hopped out {late} ticks later");
        }
    }

    // Leaves the kart so many metres before the line and runs over it.
    static SimKart OverTheLine(SimRace race, float parked)
    {
        var k = race.Karts[0];
        Warp(race,k,parked,0,0);
        Step(race,Leave);
        Check(k.Running && k.Lap == 1,"Did not hop out");
        Warp(race,k,race.Length-.4f,0,0);
        Step(race,1,6);
        Check(k.Running && k.Lap == 2 && k.Distance < 5,"No lap on foot");
        return k;
    }

    static void LapsOnFoot()
    {
        foreach (int id in new[] { 0,3,12 })
        {
            float length = Airshow(id).Length;
            // The kart is where it was, in the standings as well.
            foreach (float parked in new[] { length-20,length-60,length-300,length*.6f,length*.4f })
            {
                var race = Airshow(id);
                var k = OverTheLine(race,parked);
                k.DriverHP = 0;
                for (int i = 0; i < 1200 && k.Running; i++) Step(race,GasOn);
                Check(!k.Running && k.Lap == 2,"Never got back on "+id);
                Check(Math.Abs(k.RaceDistance-parked) < 30,
                    $"Parked at {parked:F0}, knocked out at {length:F0} and back at {k.RaceDistance:F0} on course {id}");
                // The line was crossed already. The next time round counts.
                Warp(race,k,-3,0,20);
                Step(race,GasOn,30);
                Check(k.Lap == 2 && k.Distance > 0 && k.Distance < 60,"The same lap counted twice on "+id);
                Warp(race,k,length-3,0,20);
                Step(race,GasOn,30);
                Check(k.Lap == 3,"A lap got lost on "+id);
            }
            // All the way round on foot and nearly back at the kart, that lap
            // is the runner's to keep.
            foreach (float parked in new[] { 100,length*.6f })
                foreach (float gap in new[] { -50,-15,40 })
                {
                    var race = Airshow(id);
                    var k = OverTheLine(race,parked);
                    Warp(race,k,parked+gap,0,0);
                    k.DriverHP = 0;
                    for (int i = 0; i < 1200 && k.Running; i++) Step(race,GasOn);
                    Check(!k.Running && Math.Abs(k.RaceDistance-length-parked) < 30,
                        $"A lap on foot from {parked:F0} ended at {k.RaceDistance:F0} on course {id}");
                }
        }
        // A kart on the grid is not a lap ahead of a driver who ran away from it.
        var start = Airshow(3);
        var early = start.Karts[0];
        Warp(start,early,-20,0,0);
        Step(start,Leave);
        Warp(start,early,start.Length*.7f,0,0);
        early.DriverHP = 0;
        for (int i = 0; i < 1200 && early.Running; i++) Step(start,GasOn);
        Check(!early.Running && early.Lap == 1 && early.Distance < 30,"The grid gave a lap away "+early.Distance);
    }

    static void ShieldInTheSeat()
    {
        var race = Airshow(3);
        var k = Thrown(race,race.Length*.3f,GasOn);
        for (int i = 0; i < 900 && k.Running; i++) { k.Shield = 0; Step(race,GasOn); }
        Check(!k.Running && k.Shield > race.Time+1.4f && k.Shield < race.Time+1.6f && !race.CanTopple(k),
            "Back in the seat without a shield "+(k.Shield-race.Time));
        Step(race,GasOn,100);
        Check(k.Shield <= race.Time,"The shield never ended");
        // Hopping out and back in is no shelter, on the road or off it.
        foreach (float lane in new[] { 0f,SimRace.Pavement+4 })
        {
            var solo = Trial(Runway());
            var driver = solo.Karts[0];
            Warp(solo,driver,100,lane,0);
            driver.Exploring = lane > 0;
            Step(solo,Leave);
            Check(driver.Running,"Did not hop out");
            Step(solo,0,60);
            Step(solo,Leave);
            Check(!driver.Running && driver.Shield <= solo.Time,"A shield for hopping out and in");
        }
    }

    // Slides and leaps with the best possible timing, for a minute.
    static void ChainedSpeed()
    {
        foreach (int id in new[] { 3,16 })
            foreach (int hold in new[] { 1,5 })
            {
                var race = Airshow(id);
                var k = race.Karts[0];
                Warp(race,k,200,0,0);
                Step(race,Leave);
                float from = k.Travel, fastest = 0;
                Step(race,1,40);
                for (int i = 0; i < 3600; i++)
                {
                    int bits = 1;
                    if (k.Sliding && race.Tick-k.MoveTick >= hold) bits |= HopTap | HoldJump1;
                    // Just before touchdown: a slide if the meter is full, or
                    // one more leap that carries the speed on.
                    else if (k.Air > 0) bits |= k.VerticalSpeed > 0 || k.Air > .03f ? HoldJump1 :
                        race.Tick+2 >= k.SlideReadyTick ? SimRace.SlideInput : HopTap | HoldJump1;
                    else if (!k.Sliding && race.Tick >= k.SlideReadyTick) bits |= SimRace.SlideInput;
                    Step(race,bits);
                    fastest = Math.Max(fastest,Pace(k));
                }
                Console.WriteLine($"A minute of slides and leaps on course {id}: {k.Travel-from:F0} m, {fastest:F1} m/s at most.");
                Check(fastest < 19.5f && k.Travel-from < 60*17.5f,"Slides and leaps outran the legs");
            }
    }

    // Runs one way, gets in, and is thrown out later with a move asked for
    // just before touchdown. Nothing of the old run is left.
    static void ForgottenRun()
    {
        foreach (int move in new[] { SimRace.SlideInput,HopTap })
        {
            var race = Trial(Runway());
            var k = race.Karts[0];
            Warp(race,k,200,0,0);
            Step(race,Leave);
            Step(race,2,60);
            Step(race,Leave | 2);
            Check(!k.Running,"Did not get in");
            Step(race,GasOn,60);
            k.DriverHP = 0;
            Step(race,0);
            while (k.Flying && !(k.Bounces > 1 && k.VerticalSpeed < 0 && k.Air < .1f)) Step(race,0);
            Check(k.Flying,"Missed the landing");
            Step(race,move);
            while (k.Flying) Step(race,0);
            float x = k.X, z = k.Z, toX = k.ParkedPose.X-x, toZ = k.ParkedPose.Z-z;
            Step(race,0,3);
            Check(move == HopTap ? k.Air > 0 : k.Sliding || !k.Running,"No move on landing");
            Step(race,0,40);
            float along = (k.X-x)*toX+(k.Z-z)*toZ, gone = (float)Math.Sqrt((k.X-x)*(k.X-x)+(k.Z-z)*(k.Z-z));
            Check(move == HopTap ? gone < .1f : along > 0 && gone > 1,$"An old run carried over: {gone:F1} m, {(along < 0 ? "away from" : "towards")} the kart");
        }
    }

    static void CallInMidAir()
    {
        foreach (int press in new[] { Call,Leave })
            foreach (int after in new[] { 1,25,34,44 })
            {
                var k = OnFoot(out var race);
                Step(race,HopTap | HoldJump1);
                Step(race,HoldJump1,after);
                Check(k.Air > 0,"Down already");
                Step(race,HoldJump1 | press);
                Check(k.Running,"Got a kart in mid-air");
                for (int i = 0; i < 60 && k.Air > 0 && k.Running; i++) Step(race,HoldJump1);
                Step(race,0,2);
                // As early as this it is forgotten, whichever button it was.
                Check(k.Running == after < 20 && k.Air == 0,$"Wrong answer to a call {after} ticks into a leap");
                Step(race,0,30);
                Check(k.Running == after < 20 && k.Distance > 85 && k.Distance < 95,"The call changed the race");
            }
        // On the way back from a knockout it turns to the kart, just once.
        var solo = Trial(Runway());
        var thrown = Thrown(solo,110);
        Step(solo,HopTap | HoldJump1);
        thrown.Heading += 2;
        Step(solo,HoldJump1,30);
        Step(solo,HoldJump1 | Call);
        for (int i = 0; i < 60 && thrown.Air > 0; i++) Step(solo,HoldJump1);
        Step(solo,0,2);
        float home = (float)Math.Atan2(thrown.ParkedPose.X-thrown.X,thrown.ParkedPose.Z-thrown.Z);
        Check(thrown.MustReturn && Math.Cos(thrown.Heading-home) > .99f,"Did not turn to the kart");
        thrown.Heading += 2;
        Step(solo,0,5);
        Check(Math.Cos(thrown.Heading-home) < .9f,"Kept turning to the kart");
    }

    static void BoardAndThrow()
    {
        // Next to the kart, both buttons at once, or on landing there.
        foreach (bool leap in new[] { false,true })
        {
            var k = OnFoot(out var race);
            k.Item = 9;
            k.Peppers = 3;
            if (leap)
            {
                Step(race,HopTap);
                Step(race,Leave);
                while (k.Air > 0) Step(race,0);
            }
            Step(race,(leap ? 0 : Leave) | Throw);
            Check(!k.Running && k.Item == 9,"Boarding dropped the prize");
            Step(race,Throw);
            Check(k.Item != 9,"Could not drop a prize from the seat");
        }

        // The same at a kart that just took its driver back in.
        foreach (int late in new[] { 0,1,8 })
        {
            var home = Airshow(3);
            var child = Thrown(home,home.Length*.3f,GasOn);
            child.Item = 9;
            child.Peppers = 3;
            for (int i = 0; i < 900 && !home.AtKart(child) && child.Running; i++) Step(home,GasOn);
            Step(home,GasOn,late);
            Step(home,GasOn | Leave | Throw);
            Step(home,GasOn,60);
            Check(!child.Running && child.Item == 9,$"Lost the prize {late} ticks after getting in");
        }
    }
}
