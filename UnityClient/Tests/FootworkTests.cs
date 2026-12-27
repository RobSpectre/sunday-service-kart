using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    const int HopTap = 1 << 5, HoldJump1 = SimRace.FootJumpBit;

    static void Footwork()
    {
        RunningPace();
        Leaping();
        Sliding();
        Dodging();
        ChainedMoves();
        SlideIntoKarts();
        RunHome();
        RivalsOnFoot();
        FootFinish();
        FootPackets();
        FootRampsAndBridge();
        FootSafety();
        Returns();
        Console.WriteLine("Runs, leaps, slides, rolls, slide-ins, rivals on foot, finishes and rough ground passed.");
    }

    // Out of the kart on the long straight, a few metres clear of it.
    static SimKart OnFoot(out SimRace race, float lane = 0, int cc = 100)
    {
        race = Trial(Runway(),3,-1,cc);
        var k = race.Karts[0];
        Warp(race,k,60,lane,0);
        Step(race,Board);
        Warp(race,k,90,lane,0);
        Step(race,0,2);
        Check(k.Running && !k.Rolling && !k.Sliding && k.Air == 0,"Not on foot");
        return k;
    }

    static float Pace(SimKart k) => k.GroundSpeed;

    static void RunningPace()
    {
        foreach (int cc in new[] { 50,100,200 })
        {
            var k = OnFoot(out var race,0,cc);
            Step(race,1);
            Check(Pace(k) > 9 && Pace(k) < 9.4f && !k.Sprinting,"First stride " + Pace(k));
            Step(race,1,14);
            Check(Pace(k) > 11 && Pace(k) < 12,"Half a run-up " + Pace(k));
            Step(race,1,15);
            Check(Math.Abs(Pace(k)-14) < .02f && k.Sprinting,"Full run " + Pace(k));
            float z = k.Z;
            Step(race,1,60);
            Check(Math.Abs(k.Z-z-14) < .02f,"A second at full pace");
            Step(race,1 | 8,1);
            Check(Pace(k) > 11,"Veering cost the whole run-up");
            Step(race,8,1);
            Step(race,4,1);
            Check(Pace(k) < 9.5f,"Turned round at full pace " + Pace(k));
            Step(race,0,1);
            Check(Pace(k) == 0,"Slid to a halt");
            Step(race,2,60);
            Check(Math.Abs(Pace(k)-10.5f) < .02f && !k.Sprinting,"Backpedal " + Pace(k));
        }
        // A light touch on the stick is a walk and never becomes a run.
        var walker = OnFoot(out var stroll);
        Step(stroll,8 | SimRace.PackSteering(100,true),60);
        Check(Pace(walker) > 2 && Pace(walker) < 4.5f,"Gentle strafe " + Pace(walker));
    }

    static (float height,float along,int ticks) Leap(int run, int held, int press = HopTap)
    {
        var k = OnFoot(out var race);
        Step(race,1,run);
        float z = k.Z, top = 0;
        int move = run > 0 ? 1 : 0, n = 0;
        Step(race,move | press | (held > 0 ? HoldJump1 : 0));
        Check(k.Air > 0,"No leap");
        while (k.Air > 0 && ++n < 200)
        {
            top = Math.Max(top,k.Height);
            Step(race,move | (n < held ? HoldJump1 : 0));
            Check(Math.Abs(k.Y-k.Height) < .001f,"Body and shadow came apart");
        }
        Check(k.Height == 0 && k.VerticalSpeed == 0 && k.Landed == race.Time,"Untidy landing");
        return (top,k.Z-z,n);
    }

    static void Leaping()
    {
        var tap = Leap(40,0);
        var quick = Leap(40,5);
        var full = Leap(40,60);
        var still = Leap(0,60);
        Console.WriteLine($"Hop {tap.height:F2} m, short press {quick.height:F2} m, held {full.height:F2} m and {full.along:F1} m long in {full.ticks/60f:F2} s");
        Check(tap.height > .45f && tap.height < .8f && tap.ticks < 24,"Tap height");
        Check(quick.height > tap.height+.3f && quick.height < 1.6f,"Short press height");
        Check(full.height > 2.25f && full.height < 2.55f && full.ticks < 54,"Held height");
        Check(Math.Abs(still.along) < .001f && Math.Abs(still.height-full.height) < .001f,"Standing leap");
        Check(full.along > 9 && full.along < 12.5f,"Running leap length");
        // The kart's own hold bit works too when nobody is aiming.
        var plain = OnFoot(out var track);
        Step(track,HopTap | 16);
        float peak = 0;
        for (int i = 0; i < 60 && plain.Air > 0; i++) { peak = Math.Max(peak,plain.Height); Step(track,16); }
        Check(Math.Abs(peak-full.height) < .001f,"Held jump without aiming");
        // Holding on never bounces, and pressing again in mid-air does nothing.
        Step(track,16,30);
        Check(plain.Air == 0,"Pogo stick");

        // Steer in the air, and turn right round from a run.
        var k = OnFoot(out var race);
        Step(race,1,40);
        Step(race,1 | HopTap | HoldJump1);
        float x = k.X;
        for (int i = 0; i < 90 && k.Air > 0; i++) Step(race,8 | HoldJump1);
        Check(k.X > x+2.5f,"No steering in the air " + (k.X-x));
        Step(race,1,40);
        Step(race,1 | HopTap | HoldJump1);
        float z = k.Z;
        for (int i = 0; i < 90 && k.Air > 0; i++) Step(race,2 | HoldJump1);
        Check(k.Z > z+1 && k.Z < z+4 && k.WalkVZ < 0,"Could not pull back a leap " + (k.Z-z));

        // Up and over a parked kart, nose to tail, with room to spare.
        var grid = ParkedGrid(out var keys);
        var runner = grid.Karts[0];
        Warp(grid,grid.Karts[1],110,0,0);
        keys[0] = Board;
        grid.Step(keys);
        Warp(grid,runner,100,0,0);
        keys[0] = 1;
        while (runner.Z < 104) grid.Step(keys);
        keys[0] = 1 | HopTap | HoldJump1;
        grid.Step(keys);
        keys[0] = 1 | HoldJump1;
        float lowest = 9;
        while (runner.Z < 113)
        {
            grid.Step(keys);
            if (Math.Abs(runner.Z-110) < 2.2f) lowest = Math.Min(lowest,runner.Height);
        }
        Check(lowest > 1.6f && grid.Karts[1].Seat == grid.Karts[1].KartId,"Clipped a parked kart at " + lowest);

        // A low roof stops the head and never the run.
        var tunnel = OnFoot(out var under);
        under.AddSolid(tunnel.X,tunnel.Z+20,6,12,0,3,9);
        Step(under,1,25);
        while (tunnel.Z < 104) Step(under,1);
        Step(under,1 | HopTap | HoldJump1);
        for (int i = 0; i < 60 && tunnel.Air > 0; i++)
        {
            Step(under,1 | HoldJump1);
            Check(tunnel.Height < 1.05f,"Head through the roof " + tunnel.Height);
        }
        Check(tunnel.Z > 108,"The roof stopped the run");
    }

    static void Sliding()
    {
        var k = OnFoot(out var race);
        Step(race,1,40);
        float z = k.Z, fastest = 0, last = 99;
        Step(race,1 | SimRace.SlideInput);
        Check(k.Sliding && !k.Rolling && !k.Dodging && k.Air == 0,"No slide");
        int ticks = 1;
        for (; ticks < 100 && k.Sliding; ticks++)
        {
            fastest = Math.Max(fastest,Pace(k));
            Check(Pace(k) <= last+.001f,"Slide sped up on the flat");
            last = Pace(k);
            // Turning the wheel never bends a slide.
            Step(race,8);
        }
        Console.WriteLine($"Slide {k.Z-z:F1} m in {(ticks-1)/60f:F2} s, {fastest:F1} down to {last:F1} m/s");
        Check(ticks-1 == SimRace.SlideTicks && fastest > 18 && last < 8 && k.Z-z > 6 && k.Z-z < 9 && Math.Abs(k.X) < .3f,"Slide shape");
        // Straight back into the run.
        Step(race,1,40);
        Check(Pace(k) > 13.9f,"No run after a slide");
        // From a standstill it goes the way the driver faces.
        Step(race,0,2);
        while (race.Tick < k.SlideReadyTick) Step(race,0);
        z = k.Z;
        Step(race,SimRace.SlideInput);
        Step(race,0,50);
        Check(k.Z-z > 3.5f && k.Z-z < 6.5f && !k.Sliding,"Standing slide " + (k.Z-z));

        // The meter empties, refills, and is ready again when it says so.
        while (race.Tick < k.SlideReadyTick) Step(race,0);
        Step(race,1 | SimRace.SlideInput);
        float before = 1;
        int start = race.Tick;
        for (int i = 0; i < SimRace.SlideCooldown; i++)
        {
            float full = k.SlideCharge(race.Tick);
            Check(full >= 0 && full < 1 && (i < SimRace.SlideTicks ? full <= before : full >= before || i == SimRace.SlideTicks),"Slide meter");
            before = full;
            Step(race,1);
        }
        Check(k.SlideCharge(race.Tick) == 1 && race.Tick == start+SimRace.SlideCooldown,"Slide refill");

        // A shot at the chest passes over. The same shot hits a runner.
        foreach (bool low in new[] { false,true })
        {
            var match = Shootout(out var keys,out var shooter,out var target);
            keys[0] = SimRace.PackAim(0,0) | SimRace.MouseAimBit;
            keys[1] = low ? 4 | SimRace.SlideInput : 4;
            match.Step(keys);
            keys[1] = 4;
            Warp(match,target,target.Distance,0,0);
            keys[0] |= Paint;
            match.Step(keys);
            keys[0] &= ~Paint;
            // Hold the target on the line of fire.
            for (int i = 0; i < 8; i++) { Warp(match,target,target.Distance,0,0); match.Step(keys); }
            Check(low ? target.DriverHP == 100 : target.DriverHP < 100,low ? "Shot hit a slider in the chest" : "Missed a runner");
        }
        // Aim low and it lands.
        var close = Shootout(out var pad,out var marksman,out var slider);
        pad[1] = 1 | SimRace.SlideInput;
        close.Step(pad);
        marksman.AimPitch = -.045f;
        pad[0] = SimRace.PackAim(0,0) | SimRace.MouseAimBit | Paint;
        for (int i = 0; i < 20 && slider.DriverHP == 100; i++) { close.Step(pad); pad[1] = 0; }
        Check(slider.DriverHP < 100,"Nothing can touch a slide");
    }

    // Two people on foot, 25 m apart on the straight.
    static SimRace Shootout(out int[] keys, out SimKart shooter, out SimKart target, int gun = SimRace.Rifle, int seed = 42)
    {
        var race = ParkedGrid(out keys,seed);
        shooter = race.Karts[0];
        target = race.Karts[1];
        keys[0] = keys[1] = Board;
        race.Step(keys);
        keys[0] = keys[1] = 0;
        Warp(race,shooter,120,0,0);
        Warp(race,target,145,0,0);
        for (int i = 2; i < race.Karts.Length; i++) Warp(race,race.Karts[i],600+20*i,0,0);
        shooter.Gun = gun;
        race.Step(keys);
        return race;
    }

    static void Dodging()
    {
        foreach (int way in new[] { 0,1,2,4,8,1 | 4,1 | 8 })
        {
            var k = OnFoot(out var race);
            float x = k.X, z = k.Z;
            Step(race,way | SimRace.DodgeInput);
            int rolled = 0, safe = 0;
            for (; rolled < 100 && k.Rolling; rolled++)
            {
                if (k.Dodging) safe++;
                Check(!k.Sliding && k.Air == 0 && k.Dodging == rolled < SimRace.DodgeTicks,"Roll state");
                Step(race,0);
            }
            float gone = (float)Math.Sqrt((k.X-x)*(k.X-x)+(k.Z-z)*(k.Z-z));
            if (way == 1) Console.WriteLine($"Roll {gone:F1} m in {rolled/60f:F2} s, safe for {safe/60f:F2} s, ready after {SimRace.DodgeCooldown/60f:F2} s");
            Check(rolled == SimRace.RollTicks && safe == SimRace.DodgeTicks && gone > 6 && gone < 7,"Roll length " + gone);
            float dx = (way & 4) != 0 ? -1 : (way & 8) != 0 ? 1 : 0, dz = (way & 2) != 0 ? -1 : (way & 12) != 0 && (way & 1) == 0 ? 0 : 1;
            Check(Math.Abs((k.X-x)*dz-(k.Z-z)*dx) < .01f && (k.X-x)*dx+(k.Z-z)*dz > 6,"Rolled the wrong way " + way);
            // Mashing the button only rolls again once the meter is full.
            int first = k.MoveTick;
            for (int i = 0; i < 200 && k.MoveTick == first; i++) Step(race,SimRace.DodgeInput);
            Check(k.MoveTick-first == SimRace.DodgeCooldown,"Roll refill " + (k.MoveTick-first));
        }

        // Paint goes straight past for the first third of a second.
        foreach (int gun in new[] { SimRace.Rifle,SimRace.Sniper,SimRace.RPG,SimRace.Plasma,SimRace.Shotgun })
        {
            var match = Shootout(out var keys,out var shooter,out var target,gun);
            keys[0] = SimRace.PackAim(0,0) | Paint;
            keys[1] = 0;
            for (int i = 0; i < 40 && target.DriverHP == 100; i++) match.Step(keys);
            Check(target.DriverHP < 100,"Fixture never hits with " + gun);
            match = Shootout(out keys,out shooter,out target,gun);
            keys[0] = SimRace.PackAim(0,0) | Paint;
            keys[1] = SimRace.DodgeInput | 1;
            match.Step(keys);
            keys[1] = 0;
            for (int i = 0; i < SimRace.DodgeTicks-1; i++)
            {
                Check(target.Dodging && target.DriverHP == 100 && target.TaggedAt < 0,"Hit in the middle of a dodge by " + gun);
                match.Step(keys);
            }
            // The big balloon is slower and only gets there afterwards.
            Check(gun == SimRace.RPG || (target.EvadedTick > target.MoveTick && target.Message == "Dodged!"),"Nobody noticed a dodge from " + gun);
            for (int i = 0; i < 120 && target.DriverHP == 100; i++) match.Step(keys);
            Check(target.DriverHP < 100,"A roll protected for too long from " + gun);
        }
        // A blaster stays quiet through a roll and goes on afterwards.
        var quiet = Shootout(out var hold,out var roller,out _);
        hold[0] = SimRace.PackAim(0,0) | Paint | SimRace.DodgeInput;
        for (int i = 0; i < 10; i++) quiet.Step(hold);
        Check(roller.Rolling && roller.LastPulseTick < roller.MoveTick,"Fired upside down");
        hold[0] &= ~SimRace.DodgeInput;
        for (int i = 0; i < 30; i++) quiet.Step(hold);
        Check(!roller.Rolling && roller.LastPulseTick > roller.MoveTick+SimRace.RollTicks-1,"Lost the trigger after a roll");
    }

    static void ChainedMoves()
    {
        // A jump cuts a slide short and takes its speed along.
        var k = OnFoot(out var race);
        Step(race,1,40);
        Step(race,1 | SimRace.SlideInput);
        Step(race,1,5);
        float z = k.Z;
        Step(race,1 | HopTap | HoldJump1);
        Check(k.Air > 0 && !k.Sliding && Pace(k) > 15,"Slide jump");
        for (int i = 0; i < 90 && k.Air > 0; i++) Step(race,1 | HoldJump1);
        Check(k.Z-z > 11.5f && k.Z-z < 16,"Slide jump length " + (k.Z-z));

        // Pressed just before touchdown, a roll or slide starts on landing.
        foreach (int move in new[] { SimRace.DodgeInput,SimRace.SlideInput })
        {
            var runner = OnFoot(out var road);
            Step(road,1,40);
            Step(road,1 | HopTap);
            while (runner.VerticalSpeed > 0 || runner.Air > .12f) Step(road,1);
            Step(road,1 | move);
            Check(runner.Air > 0 && !runner.Rolling && !runner.Sliding,"Moved in mid-air");
            for (int i = 0; i < 12 && runner.Air > 0; i++) Step(road,1);
            Step(road,1);
            Check(move == SimRace.DodgeInput ? runner.Rolling : runner.Sliding,"Missed a landing move");
        }
        // Early in a leap it is forgotten rather than surprising anyone.
        var early = OnFoot(out var field);
        Step(field,HopTap | HoldJump1);
        Step(field,SimRace.DodgeInput | HoldJump1);
        for (int i = 0; i < 90; i++) { Step(field,HoldJump1); Check(!early.Rolling,"A roll from long ago"); }

        // A jump during a roll waits for the feet. Roll and jump in one
        // packet is a jump, whichever kart button it came from.
        var mash = OnFoot(out var lawn);
        Step(lawn,1 | SimRace.DodgeInput);
        Step(lawn,1,20);
        Step(lawn,1 | HopTap | HoldJump1);
        Check(mash.Rolling && mash.Air == 0,"Jumped out of a roll");
        Step(lawn,1 | HoldJump1,10);
        Check(mash.Air > 0 && !mash.Rolling,"Lost a jump after a roll");
        var both = OnFoot(out var yard);
        Step(yard,1 | SimRace.DodgeInput | HopTap);
        Check(both.Air > 0 && !both.Rolling,"Roll and jump together");

        // Every button at once, for a minute.
        var wild = OnFoot(out var zoo);
        var rng = new Random(5);
        for (int i = 0; i < 3600 && wild.Finished < 0; i++)
        {
            int bits = rng.Next(16) | (rng.Next(3) == 0 ? SimRace.DodgeInput : 0) | (rng.Next(3) == 0 ? SimRace.SlideInput : 0) |
                (rng.Next(3) == 0 ? HopTap : 0) | (rng.Next(2) == 0 ? HoldJump1 : 0);
            Step(zoo,bits);
            Check((wild.Rolling ? 1 : 0)+(wild.Sliding ? 1 : 0)+(wild.Air > 0 ? 1 : 0) <= 1 && (wild.Rolling || !wild.Dodging) &&
                Pace(wild) < 21,"Two moves at once");
        }
    }

    static void SlideIntoKarts()
    {
        // Back into your own kart. Hopping out and sliding off never
        // takes you straight back in.
        var race = Trial(Runway());
        var k = race.Karts[0];
        Warp(race,k,200,-3,0);
        Step(race,Board);
        float side = k.X-k.ParkedPose.X;
        Step(race,1 | SimRace.SlideInput,1);
        Step(race,0,45);
        Check(k.Running && !k.Sliding && Math.Abs(side) > 1.5f,"Slid straight back in");
        while (race.Tick < k.SlideReadyTick) Step(race,0);
        Warp(race,k,193,-3,0);
        Step(race,1,12);
        Step(race,1 | SimRace.SlideInput);
        for (int i = 0; i < 40 && k.Running; i++) Step(race,1);
        Check(!k.Running && !k.Sliding && Math.Abs(k.Distance-200) < 3 && k.KartId == 0,"Did not slide home");
        Check(k.Pitch == 0 && k.Height == 0,"Boarded sideways");

        // Into a parked rival's kart, and one with somebody in it.
        foreach (bool occupied in new[] { false,true })
        {
            var grid = ParkedGrid(out var keys);
            var thief = grid.Karts[0]; var other = grid.Karts[1];
            for (int i = 2; i < grid.Karts.Length; i++) Warp(grid,grid.Karts[i],600+20*i,0,0);
            Warp(grid,thief,60,0,0);
            Warp(grid,other,150,0,0);
            keys[0] = Board;
            if (!occupied) keys[1] = Board;
            grid.Step(keys);
            keys[1] = 3;
            if (!occupied) { keys[1] = 0; Warp(grid,other,300,0,0); }
            Warp(grid,thief,142,0,0);
            keys[0] = 1;
            for (int i = 0; i < 8; i++) grid.Step(keys);
            keys[0] = 1 | SimRace.SlideInput;
            grid.Step(keys);
            keys[0] = 1;
            for (int i = 0; i < 40 && thief.Running; i++) grid.Step(keys);
            Check(!thief.Running && thief.KartId == 1 && other.KartId == 0 && other.Running,"Slide boarding, occupied " + occupied);
            Check(Math.Abs(thief.Distance-148) < 3,"Slide boarding moved a driver up the road to " + thief.Distance);
            Check(grid.Karts.Select(n => n.KartId).Distinct().Count() == SimRace.GridSize,"Lost a kart");
        }

        // Ask for a kart in mid-air and the driver lands in it.
        foreach (int early in new[] { 6,24,44 })
        {
            var park = ParkedGrid(out var press);
            var jumper = park.Karts[0]; var target = park.Karts[1];
            for (int i = 2; i < park.Karts.Length; i++) Warp(park,park.Karts[i],600+20*i,0,0);
            Warp(park,jumper,60,0,0);
            Warp(park,target,150,0,0);
            press[0] = press[1] = Board;
            park.Step(press);
            Warp(park,target,300,0,0);
            Warp(park,jumper,138,0,0);
            press[1] = 0;
            press[0] = 1;
            for (int i = 0; i < 6; i++) park.Step(press);
            press[0] = 1 | HopTap | HoldJump1;
            park.Step(press);
            for (int i = 1; i < 60 && jumper.Running; i++)
            {
                press[0] = 1 | HoldJump1 | (i == early ? Board : 0);
                park.Step(press);
                Check(!jumper.Running || jumper.Air > 0 || i > 40,"Landed short");
            }
            // Too early is forgotten, and never calls a kart by surprise.
            Check(early < 20 ? jumper.Running && jumper.ReturnTick <= 0 : !jumper.Running && jumper.KartId == 1 && jumper.Air == 0,
                "Asked for a kart in mid-air at " + early);
        }

        // A slide past a shielded kart, or away from one, takes nothing.
        var still = ParkedGrid(out var pads);
        var slider = still.Karts[0]; var safe = still.Karts[1];
        for (int i = 2; i < still.Karts.Length; i++) Warp(still,still.Karts[i],600+20*i,0,0);
        Warp(still,slider,60,0,0);
        Warp(still,safe,150,0,0);
        safe.Shield = still.Time+9;
        pads[0] = Board;
        still.Step(pads);
        Warp(still,slider,144,0,0);
        pads[0] = 1 | SimRace.SlideInput;
        still.Step(pads);
        pads[0] = 1;
        for (int i = 0; i < 45; i++) still.Step(pads);
        Check(slider.Running && slider.KartId == 0 && slider.Distance > 149,"Slid into a shield");
    }

    // Thrown out, then every way of getting back sooner.
    // A knockout puts the driver on hands and knees. No button stands them up
    // before the kart, but tapping any of the moves scrambles there sooner.
    static void RunHome()
    {
        float lazy = 0;
        foreach (int move in new[] { 0,HopTap | HoldJump1,SimRace.DodgeInput,SimRace.SlideInput })
        {
            var race = ParkedGrid(out var keys);
            var k = race.Karts[0];
            Warp(race,k,110,0,40);
            k.DriverHP = 0;
            keys[0] = 0;
            race.Step(keys);
            for (int i = 0; i < 400 && k.Flying; i++) race.Step(keys);
            Check(k.MustReturn && !k.Flying && !race.AtKart(k),"Never landed");
            keys[0] = 1;
            for (int i = 0; i < 4; i++) race.Step(keys);
            // The empty kart rolled a little way down the road and waits there.
            float d = k.ParkedDistance;
            Check(d >= 110 && d < 135,"The empty kart ended up at " + d);
            float from = k.Travel, fastest = 0;
            int ticks = 0;
            for (; ticks < 580 && k.Running; ticks++)
            {
                keys[0] = race.AtKart(k) ? 1 | Board : 1 | (ticks%14 == 0 ? move : 0);
                race.Step(keys);
                if (!k.Running) break;
                Check(k.Crawling && k.Air <= 0 && !k.Rolling && !k.Sliding && !k.Sprinting,"Stood up on the way back with " + move);
                fastest = Math.Max(fastest,Pace(k));
            }
            float pace = (k.Travel-from)*60/Math.Max(1,ticks);
            Check(!k.Running && !k.MustReturn && k.KartId == 0 && Math.Abs(k.Distance-d) < .01f,"Did not get home with " + move + ", " + k.Running + " " + k.Distance);
            Check(fastest < SimRace.JogSpeed+.5f,"Crawled at " + fastest);
            if (move == 0) { lazy = pace; Check(pace > 2.5f && pace < 4.5f,"Crawled home at " + pace); }
            else Check(pace > 1.35f*lazy,$"Tapping {move} crawled at {pace}, no faster than {lazy}");
        }
        // Paint flies over someone that low, and blasters stay down.
        var match = Shootout(out var pad,out var shooter,out var target,SimRace.Rifle);
        target.Running = target.MustReturn = true;
        target.Gun = SimRace.Rifle;
        target.ParkedPose = new SimPose { X = target.X+60, Y = target.Y, Z = target.Z };
        target.AbandonTick = int.MaxValue;
        pad[0] = 0;
        pad[1] = Paint | SimRace.PackAim(1,0);
        for (int i = 0; i < 60; i++) match.Step(pad);
        Check(match.Rounds.Count == 0 && !target.ManualAim,"Fired a blaster on hands and knees");
    }

    static void RivalsOnFoot()
    {
        // A computer driver crawls home like anybody else.
        var race = ParkedGrid(out var keys);
        var k = race.Karts[1];
        Warp(race,k,100,0,42);
        k.DriverHP = 0;
        keys[1] = -1;
        float best = 0;
        for (int i = 0; i < 700; i++)
        {
            race.Step(keys);
            if (k.Crawling) best = Math.Max(best,Pace(k));
        }
        Check(best > 3 && best < SimRace.JogSpeed && !k.Running && k.Distance > 100,"Rival crawled home at " + best);

        // They roll at some shots, not all, and it is never a certain escape.
        int dodged = 0, hit = 0;
        const int trials = 160;
        for (int n = 0; n < trials; n++)
        {
            var match = Shootout(out var pad,out var shooter,out var target,SimRace.Sniper,n);
            Warp(match,target,145,0,0);
            target.ParkedPose = new SimPose { X = target.X+(n%2 == 0 ? 60 : -60), Y = target.Y, Z = target.Z };
            target.ReturnTick = int.MaxValue;
            shooter.Heading = 0;
            pad[0] = SimRace.PackAim(0,0) | Paint;
            pad[1] = -1;
            match.Step(pad);
            pad[0] = 0;
            for (int i = 0; i < 12; i++) match.Step(pad);
            if (target.DriverHP < 100) hit++;
            else if (target.MoveTick > 0 && target.DodgeReadyTick > match.Tick) dodged++;
        }
        Console.WriteLine($"Rivals rolled away from {dodged} of {trials} shots and {hit} hit");
        Check(dodged > trials/5 && dodged < trials*2/3 && hit > trials/4,"Rival dodges");

        // A seat the computer takes over in the middle of a move finishes it.
        foreach (int move in new[] { SimRace.DodgeInput,SimRace.SlideInput,HopTap | HoldJump1 })
        {
            var room = ParkedGrid(out var pads);
            var gone = room.Karts[0];
            Warp(room,gone,150,0,0);
            pads[0] = Board;
            room.Step(pads);
            pads[0] = 1;
            for (int i = 0; i < 30; i++) room.Step(pads);
            pads[0] = 1 | move;
            room.Step(pads);
            pads[0] = -1;
            for (int i = 0; i < 240; i++) room.Step(pads);
            Check(!gone.Rolling && !gone.Sliding && gone.Air == 0 && !gone.Running && gone.Distance > 150,"Takeover left a driver behind " + move);
        }
    }

    static void FootFinish()
    {
        foreach (int move in new[] { 0,HopTap | HoldJump1,SimRace.DodgeInput,SimRace.SlideInput })
        {
            var race = Trial(Runway());
            var k = race.Karts[0];
            Warp(race,k,60,0,0);
            Step(race,Board);
            for (int lap = 1; lap <= SimRace.Laps; lap++)
            {
                k.Exploring = false;
                Warp(race,k,race.Length-5,0,0);
                while (race.Tick < k.DodgeReadyTick || race.Tick < k.SlideReadyTick) { Step(race,0); }
                Step(race,1,6);
                Step(race,1 | move);
                for (int i = 0; i < 60 && k.Lap == lap && k.Finished < 0; i++) Step(race,1 | (move == 0 ? 0 : HoldJump1));
                Check(lap < SimRace.Laps ? k.Lap == lap+1 && k.Finished < 0 : k.Finished > 0,"Lap " + lap + " lost in a move " + move);
                Check(k.Distance < 5 || k.Finished > 0,"Flung past the line");
            }
            float x = k.X;
            Step(race,1 | move,90);
            Check(!k.Rolling && !k.Sliding && !k.Dodging && k.Air == 0 && k.Height == 0 && k.Running && Math.Abs(k.X-x) < 9,"Moves after the flag " + move);
        }
        // Going back over the line and rolling across again is one lap.
        var twice = Trial(Runway());
        var cheat = twice.Karts[0];
        Warp(twice,cheat,twice.Length-5,0,0);
        Step(twice,Board);
        Step(twice,1,40);
        Check(cheat.Lap == 2,"No lap");
        for (int i = 0; i < 6; i++) { Step(twice,2 | SimRace.DodgeInput); Step(twice,2,90); Step(twice,1 | SimRace.SlideInput); Step(twice,1,90); }
        Check(cheat.Lap == 2,"Rolled up extra laps");
    }

    // The relay keeps held bits and ORs one-tick presses together.
    static void FootPackets()
    {
        const int relayEdges = 1023 << 5;
        int aim = SimRace.PackAim(.4f,-.3f) | SimRace.MouseAimBit;
        int run = aim | 1 | 8 | SimRace.PackSteering(255,true,true);
        Check((SimRace.PackSteering(255,true) & (SimRace.FootJumpBit | SimRace.MouseAimBit)) == 0 &&
            (SimRace.PackSteering(0,true,true) & ~SimRace.FootJumpBit) == 0 && (run & relayEdges) == 0 && (run & (1 << 23)) == 0,
            "Held jump shares a bit");
        Check((SimRace.DodgeInput & SimRace.SlideInput) == 0 && ((SimRace.DodgeInput | SimRace.SlideInput) & relayEdges & ~(SimRace.DodgeInput | SimRace.SlideInput)) == 0 &&
            ((SimRace.DodgeInput | SimRace.SlideInput) & (Board | Paint | SimRace.DiscardBit | (128 << 5))) == 0,"A move presses another button");
        // Holding jump never changes the aim, pressing it never walks.
        var a = OnFoot(out var one); var b = OnFoot(out var two);
        Step(one,run,20);
        Step(two,run & ~SimRace.FootJumpBit,20);
        Check(a.Heading == b.Heading && a.AimPitch == b.AimPitch && a.X == b.X && a.Z == b.Z,"Held jump moved the sight");

        // Steering help is for karts. It never bends a walk or a leap.
        var help = OnFoot(out var on); var free = OnFoot(out var off);
        for (int i = 0; i < 90; i++)
        {
            int bits = 1 | 8 | SimRace.PackSteering(180,true,true) | (i == 40 ? HopTap : 0);
            Step(on,bits);
            Step(off,bits | (1 << 23));
            Check(help.X == free.X && help.Y == free.Y && help.Z == free.Z,"Steering help reached the feet");
        }

        // Two copies of a race fed by the relay stay in step.
        var first = ParkedGrid(out var keys); var second = ParkedGrid(out _);
        var rng = new Random(11);
        var held = new int[keys.Length];
        for (int i = 0; i < 4; i++) keys[i] = Board;
        first.Step(keys); second.Step(keys);
        for (int tick = 0; tick < 1500; tick++)
        {
            for (int i = 0; i < 4; i++)
            {
                if (rng.Next(9) == 0) held[i] = rng.Next(16) | (rng.Next(2) == 0 ? SimRace.PackAim((float)rng.NextDouble()*2-1,0) : 0) | (rng.Next(2) == 0 ? SimRace.FootJumpBit : 0);
                int tap = rng.Next(20) == 0 ? new[] { HopTap,SimRace.DodgeInput,SimRace.SlideInput,Paint,SimRace.SlideInput | HopTap }[rng.Next(5)] : 0;
                keys[i] = i == 3 && tick > 700 ? -1 : held[i] | tap;
            }
            first.Step(keys); second.Step((int[])keys.Clone());
            for (int i = 0; i < 4; i++)
            {
                var x = first.Karts[i]; var y = second.Karts[i];
                Check(x.X == y.X && x.Y == y.Y && x.Z == y.Z && x.MoveYaw == y.MoveYaw && x.Rolling == y.Rolling && x.Sliding == y.Sliding &&
                    x.Dodging == y.Dodging && x.Air == y.Air && x.RunUp == y.RunUp && x.DriverHP == y.DriverHP,"Footwork diverged between two computers");
            }
        }
    }

    static void FootRampsAndBridge()
    {
        // Run up the ramp and off the end, leap from its lip, or slide off.
        float plain = 0, leap = 0;
        foreach (int move in new[] { 0,HopTap | HoldJump1,SimRace.SlideInput })
        {
            var track = Runway();
            track.Pads = new[] { new SimPad { D = 140,Type = 1,Size = 7 } };
            var race = new SimRace(track,new[] { 3 },23);
            for (int i = 0; i < 180; i++) race.Step(new[] { 0 });
            var k = race.Karts[0];
            Warp(race,k,110,0,0);
            race.Step(new[] { Board });
            Warp(race,k,120,0,0);
            float top = 0; bool walked = false, moved = false;
            for (int i = 0; i < 260 && k.Distance < 165; i++)
            {
                bool now = !moved && k.Distance > (move == SimRace.SlideInput ? 140.5f : 144.5f);
                moved |= now;
                race.Step(new[] { 1 | (now ? move : 0) | (move == 0 ? 0 : HoldJump1) });
                if (k.Air <= 0 && k.Distance > 141 && k.Distance < 145)
                    walked |= Math.Abs(k.Y-(k.Distance-140)*.16f) < .02f;
                top = Math.Max(top,k.Y);
            }
            Check(walked && k.Air <= 0 && Math.Abs(k.Y) < .01f && !k.Sliding && k.Lap == 1,"Ramp on foot " + move);
            if (move == 0) plain = top; else if (move == SimRace.SlideInput) Check(top > .9f && top < 1.8f,"Slid through a ramp " + top);
            else leap = top;
        }
        Check(plain > .95f && plain < 1.4f && leap > 3.2f && leap < 4.6f,$"Ramp heights {plain:F2} {leap:F2}");
        // From behind the tall end is no wall, and nobody pops up on top.
        var back = Runway();
        back.Pads = new[] { new SimPad { D = 140,Type = 1,Size = 7 } };
        var other = new SimRace(back,new[] { 3 },23);
        for (int i = 0; i < 180; i++) other.Step(new[] { 0 });
        var runner = other.Karts[0];
        Warp(other,runner,160,0,0);
        other.Step(new[] { Board });
        Warp(other,runner,150,0,0);
        for (int i = 0; i < 20; i++) { other.Step(new[] { 2 }); Check(runner.Y < .5f,"Popped up through a ramp"); }

        // Where Suzuka crosses itself, every move stays on its own road.
        var suzuka = new SimRace(Track(SimRace.Suzuka),new[] { 6 },trial:true);
        Step(suzuka,3,181);
        var s = suzuka.Karts[0];
        Step(suzuka,Board);
        float deck = suzuka.Track.DeckCenter, under = 0, nearest = 1e9f;
        var middle = suzuka.Sample(deck);
        for (float d = 0; d < suzuka.Length; d += 1)
        {
            if (Math.Abs(d-deck) < 100) continue;
            var p = suzuka.Sample(d);
            float gap = (p.X-middle.X)*(p.X-middle.X)+(p.Z-middle.Z)*(p.Z-middle.Z);
            if (gap < nearest) { nearest = gap; under = d; }
        }
        foreach (float place in new[] { deck,under })
            foreach (int move in new[] { HopTap | HoldJump1,SimRace.DodgeInput,SimRace.SlideInput })
            {
                Warp(suzuka,s,place-14,0,0);
                s.StopFootwork();
                s.Air = s.Height = s.VerticalSpeed = 0;
                Step(suzuka,1,30);
                Step(suzuka,1 | move | HoldJump1);
                for (int i = 0; i < 90; i++)
                {
                    Step(suzuka,1 | HoldJump1 | (i%30 == 0 ? move : 0));
                    float road = suzuka.Sample(s.Distance,s.Lane).Y;
                    Check(Math.Abs(s.Y-s.Height-road) < .8f && Math.Abs(s.Distance-place) < 60,$"Left the road at the crossing, {s.Y-s.Height-road:F1} m");
                }
            }
    }

    // A hurried child with every button down, on every course. Never in the
    // water, inside a wall, off the map or through a bridge.
    static void FootSafety()
    {
        int wet = 0, count = 0;
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var race = new SimRace(Track(id),new[] { 6 },trial:true);
            Step(race,3,181);
            var k = race.Karts[0];
            var rng = new Random(id);
            Step(race,Board);
            for (int place = 0; place < 9; place++)
            {
                int cut = place < 7 || race.Track.Cuts.Length == 0 ? -1 : place%race.Track.Cuts.Length;
                float d = cut < 0 ? 60+(race.Length-120)*(place+(float)rng.NextDouble())/7 % (race.Length-120) : (race.Track.Cuts[cut].Start+race.Track.Cuts[cut].End)/2;
                k.Exploring = false;
                Warp(race,k,d,cut < 0 ? rng.Next(-8,9) : 0,0,cut);
                k.StopFootwork();
                k.Air = k.Height = k.VerticalSpeed = 0;
                k.Lap = 1;
                float yaw = 0;
                for (int i = 0; i < 260; i++)
                {
                    if (i%45 == 0) yaw = (float)rng.NextDouble()*2-1;
                    int bits = 1 | SimRace.PackAim(i%45 < 14 ? yaw : 0,0) | (rng.Next(2) == 0 ? SimRace.FootJumpBit : 0) |
                        (rng.Next(12) == 0 ? new[] { HopTap,SimRace.DodgeInput,SimRace.SlideInput }[rng.Next(3)] : 0);
                    float x = k.X, z = k.Z, floor = k.Y-k.Height;
                    Step(race,bits);
                    count++;
                    if (!race.DryLand(k.X,k.Z)) wet++;
                    Check(float.IsFinite(k.X+k.Y+k.Z+k.Speed+k.Heading) && k.Height >= 0 && k.Height < 5,$"Lost a runner on {id} at {k.Distance:F0}, {k.Height:F2} m up, floor {k.Y-k.Height:F2} was {floor:F2}");
                    Check(Math.Abs(k.Y-k.Height-floor) < 1.2f && (k.X-x)*(k.X-x)+(k.Z-z)*(k.Z-z) < .2f,
                        $"Fell through or jumped {id} at {k.Distance:F0}: {k.Y-k.Height-floor:F2}");
                    Check(!race.SolidAt(k.X,k.Y-k.Height,k.Z,.4f),"Inside a wall " + id);
                }
            }
        }
        Check(wet == 0,"Ended up in the water " + wet);
        Console.WriteLine($"{count} ticks of wild footwork on all courses stayed on dry ground.");
    }
}
