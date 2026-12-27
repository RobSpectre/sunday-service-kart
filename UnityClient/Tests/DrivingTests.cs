using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    static void DrivingControls()
    {
        Check(SimRace.GasBit == 1, "Held gas packet changed");
        foreach (bool assist in new[] {true,false})
        {
            var race = Trial(Runway());
            var k = race.Karts[0];
            k.SteeringAssist = assist;
            float x = k.X, z = k.Z;
            Step(race,0,180);
            Step(race,8,20);
            Check(k.Speed == 0 && k.Travel == 0 && k.X == x && k.Z == z, "Idle or steering applied gas");
            Step(race,1,45);
            float speed = k.Speed;
            Step(race,0,15);
            Check(k.Speed > 0 && k.Speed < speed, "Release must coast");
            Step(race,3,60);
            Step(race,0,60);
            Check(k.Speed == 0, "Brake must win over gas and stay stopped on release");
        }

        // Test the first and last tick of 2, both adjacent counts, a
        // release on GO, a dropped network seat and a normal CPU rival.
        // The other six seats stay free to fill with computer drivers.
        var grid = new SimRace(Runway(),new[] {0,1,2,3,4,5});
        for (int tick = 1; tick <= 180; tick++)
        {
            grid.Step(new[] {tick >= 60 ? 1 : 0, tick >= 119 ? 1 : 0,
                tick >= 59 ? 1 : 0, tick >= 120 ? 1 : 0,
                tick >= 60 && tick < 180 ? 1 : 0, tick >= 120 ? -1 : tick >= 60 ? 1 : 0});
            if (tick < 180) Check(grid.Karts.All(k => k.Speed == 0 && k.Boost == 0), "Moved before GO");
        }
        Check(grid.Karts.Take(2).All(k => k.Boost == 1.27f && k.Speed > 3) &&
            grid.Karts.Skip(2).All(k => k.Boost == 0), "Wrong seat or countdown window for rocket start");
        Check(grid.Karts[2].Speed > 0 && grid.Karts[3].Speed > 0 && grid.Karts[4].Speed == 0 &&
            grid.Karts[5].CPU && grid.Karts[5].Speed > 0, "Ordinary GO or CPU takeover");
        var mixed = new SimRace(Runway(),new[] {0,1});
        for (int tick = 1; tick <= 240; tick++)
            mixed.Step(new[] {0,tick < 60 || tick == 130 ? 0 : 1});
        Check(mixed.Karts[0].Travel == 0 && mixed.Karts[1].Speed > 0 && mixed.Karts[1].Boost == 0 &&
            mixed.Karts.Skip(2).All(k => k.CPU && k.Travel > 0), "Idle, broken hold or CPU driving");

        ReverseCamera();
        ReverseTests();
        Console.WriteLine("Manual throttle, split starts, CPU takeover and reverse camera passed.");
    }

    static void ReverseCamera()
    {
        var race = Trial(Runway());
        var k = race.Karts[0];
        Warp(race,k,300,0,18);
        k.SteeringAssist = false;
        float yaw = (float)Math.PI;
        for (int tick = 0; tick < 120; tick++)
        {
            // Keep the kart moving backwards down the straight, crossing
            // the signed-angle seam every frame. Toggle look-back mid-run.
            k.Heading = k.Motion = (tick % 2 == 0 ? 1 : -1) * ((float)Math.PI - .003f);
            Step(race,1);
            float next = race.ChaseYaw(k,yaw,tick >= 40 && tick < 80,SimRace.Dt);
            Check(Math.Abs(next-yaw) < .002f && Math.Cos(next) < -.999f, "Reverse camera jumped");
            yaw = next;
        }
        Check(k.Distance < 290, "Reverse camera test failed to drive against traffic");
        k.Heading = k.Motion = .3f;
        k.Exploring = true;
        Check(race.ChaseYaw(k,0,false,0) == k.Heading, "Free drive pulled toward an unrelated road");
        k.Exploring = false;
        float forward = race.ChaseYaw(k,0,false,0);
        Check(forward > .22f && forward < .25f, "Lost forward camera's road guidance");
    }

    // Put only the wheels on new pavement. Let the simulation work out
    // which branch and station they reached from their last road position.
    static void RejoinAt(SimRace race, SimKart k, float station, int cut = -1)
    {
        var p = race.Sample(station,0,cut);
        k.X = p.X; k.Z = p.Z; k.Y = p.Y;
        k.Motion = k.Heading = p.Yaw;
        k.Speed = 30;
        k.Exploring = true;
        float expected = (k.Lap-1)*race.Length + station;
        Step(race,1);
        Check(k.OnRoad && k.Cut == cut && Math.Abs(k.RaceDistance-expected)<1.5f &&
            Math.Abs(k.X-p.X)+Math.Abs(k.Z-p.Z)<1 && k.Recoveries==0,
            $"Rejoin {race.Track.Id}/{cut} at {station} became {k.Cut} at {k.Distance}");
    }

    static void ShortcutRejoins(SimTrack track)
    {
        for (int i=0;i<track.Cuts.Length;i++)
        {
            var c = track.Cuts[i];
            var race = Trial(track);
            var k = race.Karts[0];
            Warp(race,k,40,0);
            float mid = (c.Start+c.End)*.5f;
            // Drive diagonally from outside the pavement into the middle
            // of the cut, bypassing the normal entrance at c.Start.
            int side = Math.Sign(c.Lane);
            var edge = race.Sample(mid,side*(SimRace.CutPavement+.55f),i);
            k.X = edge.X; k.Z = edge.Z; k.Y = edge.Y;
            k.Motion = k.Heading = edge.Yaw-side*.65f;
            k.Exploring = true;
            for (int tick=0;tick<15 && k.Exploring;tick++) Step(race,1);
            Check(k.OnRoad && k.Cut==i && k.RaceDistance>mid && k.RaceDistance<mid+6 && k.Coins==0,
                $"Side entry {track.Id}/{i} got branch {k.Cut} at {k.Distance}");
            for (int tick=0;tick<600 && k.Cut==i;tick++)
            {
                float x=k.X,z=k.Z;
                Step(race,1);
                Check(Math.Abs(k.X-x)+Math.Abs(k.Z-z)<2.5f && k.Recoveries==0,
                    $"Jump while driving shortcut {track.Id}/{i}");
            }
            Check(k.Cut<0 && !k.Exploring && k.RaceDistance>=c.End-1,
                $"Shortcut exit {track.Id}/{i} stuck at {k.Distance}, expected {c.End}");
            Step(race,1,15);
            Check(k.RaceDistance>c.End+2,"No progress beyond merge "+track.Id);
            RejoinAt(race,k,mid,i);
            RejoinAt(race,k,c.End+25);
            Check(k.RaceDistance>c.End+25 && k.Finished<0,"Main road rejoin "+track.Id);
        }
        var lap = Trial(track);
        var driver = lap.Karts[0];
        Step(lap,1,120);
        Check(driver.Distance>0 && driver.Finished<0,"Finished at launch "+track.Id);
        for (int n=1;n<=SimRace.Laps;n++)
        {
            RejoinAt(lap,driver,lap.Length-12);
            Check(driver.Finished<0 && driver.Lap==n && driver.RaceDistance>n*lap.Length-13,
                "Projection scored a finish or lost a lap "+track.Id);
            Step(lap,1,60);
        }
        Check(driver.Finished>0 && driver.Place==1,"Finish after long shortcut "+track.Id);
    }

    static void ThreeLapRace()
    {
        var race = new SimRace(Runway(),Everyone,partyLayout:SimRace.DefaultPartyLayout);
        var k = race.Karts[0];
        int[] controls = Hold(3);
        controls[0] = 1;
        for (int i=0;i<300;i++) race.Step(controls);
        Check(SimRace.Laps==3 && race.RaceLength==3*race.Length && k.Lap==1 && k.Finished<0,
            "Expected three laps after crossing the grid");
        var coin = race.Coins.First(c=>c.Cut<0);
        float splits=0;
        for (int lap=1;lap<=3;lap++)
        {
            // A quick kart is still in the air behind the balloon ramp.
            k.Air = k.Height = 0;
            Warp(race,k,coin.Distance-.1f,coin.Lane,36);
            race.Step(controls);
            Check(k.CollectedCoins==lap && !coin.Active,"Coin missing on lap "+lap);
            Warp(race,k,race.Stations[2].D-.1f,0,38);
            race.Step(controls);
            Check(k.Stars==1 && k.Boost>race.Time,"Duplicate star or missing turbo on lap "+lap);
            Warp(race,k,race.Length-.15f,-2,44);
            Warp(race,race.Karts[1],race.Length-18,4,0);
            float before = k.RaceDistance, z = k.Z;
            race.Step(controls);
            splits += k.LastLapTime;
            Check(k.Place==1 && k.RaceDistance>before && k.RaceDistance-before<1 &&
                k.Z>z && k.Z-z<1 && k.Speed>40 && k.LastLapTime>0 && k.Recoveries==0,
                "Discontinuity at the stripe on lap "+lap);
            if (lap==3) break;
            Check(k.Lap==lap+1 && k.Distance>0 && k.Distance<1 && k.Finished<0 &&
                float.IsInfinity(race.Deadline) && !race.Complete && k.Boost>race.Time &&
                k.UpcomingStation==0 && k.Message==(lap==1?"Lap 2!":"Final lap!"),
                "Early finish or missing lap cue on lap "+lap);
            // Keep a lapped opponent near the line while the coin returns.
            for(int i=0;i<250;i++) race.Step(controls);
            Check(k.Place==1 && coin.Active,"Lost the lead or coin did not respawn");
        }
        Check(k.Lap==3 && k.Finished>0 && Math.Abs(splits-k.Finished)<.001f &&
            k.RaceDistance==race.RaceLength && race.WaitingForDrivers,
            "Only the final crossing should lock the total time");
    }

    static void FreeDrivingAndFinish()
    {
        ThreeLapRace();
        const int recall = 128 << 5;
        var solo = Trial(Runway());
        var k = solo.Karts[0];
        k.SteeringAssist = false;
        Warp(solo,k,90,12.9f,30);
        k.Heading = k.Motion = (float)Math.PI/2;
        Step(solo,1,110);
        Check(k.Exploring && k.X > 40 && k.Recoveries == 0 && Math.Abs(k.RaceDistance-90)<1,
            "Leaving the shoulder reset the car or credited the field");
        k.X = 8; k.Z = 250;
        k.Heading = k.Motion = 0;
        Step(solo,1,12);
        Check(k.OnRoad && k.RaceDistance > 250 && k.Recoveries == 0,
            "Distant rejoin did not count");
        float joined = k.Distance;
        Step(solo,recall);
        Check(k.Recoveries == 1 && k.OnRoad && k.Distance == joined && k.Lane == 0,
            "Recall moved the player back to the old road");
        var fork = Trial(Track(0));
        var cut = fork.Track.Cuts[0];
        float mid = (cut.Start+cut.End)*.5f;
        var driver = fork.Karts[0];
        Warp(fork,driver,mid,8,0,0);
        Step(fork,3);
        Check(driver.Exploring && driver.Recoveries == 0,"Shortcut edge snapped the kart");
        Step(fork,recall);
        Check(driver.Cut == 0 && Math.Abs(driver.Distance-mid)<.1f && driver.Lane == 0,
            "Recovery jumped from the shortcut to the main road");

        Warp(solo,k,solo.Length-.1f,11,40);
        Step(solo,1);
        Check(k.Finished < 0 && k.Distance > solo.Length,"Passing beside the arch counted or reset");
        Warp(solo,k,solo.Length+.1f,0,40);
        Step(solo,1);
        Check(k.Finished < 0,"Movement already past the line counted");
        k.Heading = k.Motion = (float)Math.PI;
        Step(solo,1,4);
        Check(k.Finished < 0,"Reverse crossing counted");
        Warp(solo,k,solo.Length-.1f,0,40);
        Step(solo,1);
        Check(k.Lap==2 && k.Finished<0 && k.Recoveries==1,"Legal retry required a reset");

        var launch = Trial(Runway());
        var starter = launch.Karts[0];
        RejoinAt(launch,starter,-2);
        Step(launch,1,15);
        Check(starter.Distance>0 && starter.Finished<0,"Off-road launch scored a phantom finish");
        Warp(launch,starter,100,0);
        RejoinAt(launch,starter,launch.Length-.1f);
        Check(starter.Lap==2 && starter.Finished<0,"Physical crossing on the rejoin tick did not count");

        var sim = new SimRace(Runway(),Everyone);
        int[] keys = Hold(3);
        for (int i=0;i<240;i++) sim.Step(keys);
        for (int i=0;i<3;i++) sim.Karts[i].Lap=SimRace.Laps;
        Warp(sim,sim.Karts[0],sim.Length-.32f,-3,50);
        // Two airborne karts coast at exactly the same speed.
        for (int i=1;i<=2;i++)
        {
            var airborne = sim.Karts[i];
            Warp(sim,airborne,sim.Length-.06f,(2-i)*3,50);
            airborne.Air = .5f;
            airborne.JumpTime = sim.Time;
            airborne.Kick = 10;
            keys[i] = 1;
        }
        Warp(sim,sim.Karts[3],410,0,0);
        Warp(sim,sim.Karts[4],600,0,0);
        var cutter = sim.Karts[5];
        Warp(sim,cutter,80,0,0);
        cutter.Exploring = true;
        cutter.Z = 520;
        sim.Step(keys);
        Check(cutter.Place==5 && cutter.RaceDistance==520 && cutter.Coins==0 && cutter.Recoveries==0,
            "Shortcut did not change standings immediately or awarded skipped pickups");
        var winner = sim.Karts[1];
        float stamp = winner.Finished;
        Check(stamp > sim.Time-SimRace.Dt && stamp == sim.Karts[2].Finished && stamp < sim.Karts[0].Finished &&
            winner.Place == 1 && sim.Karts[2].Place == 2 && sim.Karts[0].Place == 3,
            $"Photo finish order or interpolated time {sim.Karts[0].Finished}, {stamp}, {sim.Karts[2].Finished}");
        keys[1] |= recall | SimRace.BoardBit;
        for(int i=0;i<170;i++) sim.Step(keys);
        Check(!sim.Complete && sim.WaitingForDrivers && winner.Distance > sim.Length+30 &&
            winner.Finished == stamp && winner.Place == 1 && !winner.Running && winner.Recoveries == 0,
            "Winner took input, stopped, or ended a shared race early");
        for(int i=0;i<1100 && !sim.Complete;i++) sim.Step(keys);
        Check(sim.Complete && Math.Abs(sim.Time-stamp-20)<.02f &&
            sim.Karts[4].Finished < 0 && sim.Karts[4].Place == 4 && cutter.Place==5 && sim.Karts[3].Place==6,
            "Grace period or unfinished standings");
        int tick = sim.Tick;
        sim.Step(keys);
        Check(sim.Tick == tick,"Results kept simulating");
        var child = new SimRace(Runway(),new[]{6});
        Step(child,3,200);
        child.Karts[0].Lap=child.Karts[1].Lap=SimRace.Laps;
        Warp(child,child.Karts[1],child.Length-.1f,0,40);
        Step(child,3,20);
        Check(child.Karts[1].Finished >= 0 && float.IsInfinity(child.Deadline),"CPU timed out a solo driver");
        Warp(child,child.Karts[0],child.Length-.1f,0,40);
        Step(child,1);
        Check(!child.Complete && child.Karts[0].Finished > 0,"Skipped the finish celebration");
        Step(child,3,155);
        Check(child.Complete && child.Time-child.Karts[0].Finished < 2.53f,"Waited for CPUs");
        Console.WriteLine("Free driving, legal shortcuts, finish sweep, places, rollout and grace period passed.");
    }

    // Replay the same starting grids for each driving style. Count how much
    // of a lap the player can actually see an opponent or reach one with paint.
    static void DrivingTests()
    {
        var tracks = Enumerable.Range(0,SimRace.CourseCount).Select(Track).ToArray();
        var vehicles = new[]{5,1,3,2};
        int missed=0;
        foreach(var track in tracks)
        {
            int id=track.Id%4;
            var lap=new SimRace(track,new[]{id+6},23+track.Id,vehicles:new[]{vehicles[id]},
                engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
            Check(lap.Pals.Length==3 && lap.Pals.Select(p=>p.Friend).Distinct().Count()==3,"Missing friends "+track.Id);
            var k=lap.Karts[0];
            var keys=new[]{Paint | 1};
            float prompted=-1;
            while(!lap.Complete && lap.Time<RaceBudget(226,50))
            {
                var n=k.PalIndex;
                keys[0]=Paint | 1;
                if(n<3 && k.Cut<0 && lap.Pals[n].D-k.Distance<=125 && lap.Time-k.StarAt>=.22f &&
                    (k.UpcomingStation<0 || lap.Pals[n].D<lap.Stations[k.UpcomingStation].D))
                {
                    if(prompted<0)prompted=lap.Time;
                    if(lap.Time-prompted>=.28f)keys[0]|=lap.Pals[n].Lane<0?4:8;
                }
                int before=k.HighFives;
                lap.Step(keys);
                if(n==k.PalIndex)continue;
                if(n<3 && k.Lap==1 && before==k.HighFives)
                {
                    Console.WriteLine($"Missed {track.Id} #{n} at {lap.Pals[n].D}, response {lap.Time-prompted:F2}s, lane {k.Lane:F1}, height {k.Height:F1}");
                    missed++;
                }
                prompted=-1;
            }
            Check(lap.Complete && k.Lap==3 && k.HighFives==3 && k.PalIndex==3,"Incomplete high five race "+track.Id);
        }
        Console.WriteLine($"Reached {tracks.Length*3} unique high fives with keyboard steering, {missed} on a later lap");
        for(int style=0;style<3;style++)
        {
            int led=0,near=0,total=0,wins=0,recovered=0,tags=0,podiums=0,passes=0;
            float seconds=0;
            foreach(var track in tracks)
            {
                int driver=track.Id%4;
                var sim=new SimRace(track,new[]{driver+6},23+track.Id,vehicles:new[]{vehicles[driver]},
                    engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
                var k=sim.Karts[0];
                var keys=new[]{style==0?1:Paint|1};
                int previous=SimRace.GridSize;
                while(!sim.Complete && sim.Time<RaceBudget(226,50))
                {
                    // Use a standing start, held action, then timed jump taps.
                    if(style==2) keys[0]=1 | (sim.Tick%147==0 ? 32 : 0);
                    sim.Step(keys);
                    if(sim.Time<2)continue;
                    if(k.Place==1)led++;
                    bool close=false;
                    foreach(var other in sim.Karts)
                        if(other!=k && other.Cut==k.Cut && other.Finished<0 &&
                            Math.Abs(other.Distance-k.Distance)<32)close=true;
                    if(close)near++;
                    if(k.Place<previous)passes+=previous-k.Place;
                    previous=k.Place;
                    total++;
                }
                Check(sim.Complete && k.Finished>0,"Unfinished drive on "+track.Id);
                if(k.Place<=3)podiums++;
                if(k.Place==1)wins++;
                recovered+=k.Recoveries;
                tags+=k.PaintTags;
                seconds+=k.Finished;
            }
            Console.WriteLine($"Style {style} over {tracks.Length} races. Wins {wins}, podiums {podiums}, passes {passes}, " +
                $"led {100*led/total}%, within 32m {100*near/total}%, recoveries {recovered}, tags {tags}, time {seconds:F1}s");
        }
    }
}
