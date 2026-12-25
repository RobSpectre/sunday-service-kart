using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    static void FreeDrivingAndFinish()
    {
        const int recall = 128 << 5;
        var solo = Trial(Runway());
        var k = solo.Karts[0];
        k.SteeringAssist = false;
        Warp(solo,k,90,12.9f,30);
        k.Heading = k.Motion = (float)Math.PI/2;
        Step(solo,1,110);
        Check(k.Exploring && k.X > 40 && k.Recoveries == 0 && Math.Abs(k.RaceDistance-90)<1,
            "Leaving the shoulder reset the car or credited the field");
        float exit = k.RaceDistance;
        k.X = 8; k.Z = 250;
        k.Heading = k.Motion = 0;
        Step(solo,1,12);
        Check(!k.Exploring && k.MissedGate && k.RaceDistance == exit && k.Distance > 250,
            "Skipped road credited after a distant rejoin");
        Step(solo,recall);
        Check(k.Recoveries == 1 && k.OnRoad && k.Distance == exit && !k.MissedGate && k.Lane == 0,
            "Recall failed to restore earned position");
        var fork = Trial(Track(0));
        var cut = fork.Track.Cuts[0];
        float mid = (cut.Start+cut.End)*.5f;
        var driver = fork.Karts[0];
        Warp(fork,driver,mid,8,0,0);
        Step(fork,2);
        Check(driver.Exploring && driver.Recoveries == 0,"Shortcut edge snapped the kart");
        Step(fork,recall);
        Check(driver.Cut == 0 && Math.Abs(driver.Distance-mid)<.1f && driver.Lane == 0,
            "Recovery jumped from the shortcut to the main road");

        Warp(solo,k,solo.Length-.1f,11,40);
        Step(solo,1);
        Check(k.MissedGate && k.Finished < 0,"Passing beside the arch counted");
        Step(solo,recall);
        Check(k.Distance < solo.Length-5,"Missed flag did not leave a run-up");
        Warp(solo,k,solo.Length+.1f,0,40);
        Step(solo,1);
        Check(k.Finished < 0,"Movement already past the line counted");
        k.Heading = k.Motion = (float)Math.PI;
        Step(solo,1,4);
        Check(k.Finished < 0,"Reverse crossing counted");

        var sim = new SimRace(Runway(),new[]{6,7,8,9,0,1});
        int[] keys = {2,2,2,2,2,2};
        for (int i=0;i<240;i++) sim.Step(keys);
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
        sim.Step(keys);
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
            sim.Karts[4].Finished < 0 && sim.Karts[4].Place == 4 && sim.Karts[3].Place == 5,
            "Grace period or unfinished standings");
        int tick = sim.Tick;
        sim.Step(keys);
        Check(sim.Tick == tick,"Results kept simulating");
        var child = new SimRace(Runway(),new[]{6});
        Step(child,2,200);
        Warp(child,child.Karts[1],child.Length-.1f,0,40);
        Step(child,2,20);
        Check(child.Karts[1].Finished >= 0 && float.IsInfinity(child.Deadline),"CPU timed out a solo driver");
        Warp(child,child.Karts[0],child.Length-.1f,0,40);
        Step(child,1);
        Check(!child.Complete && child.Karts[0].Finished > 0,"Skipped the finish celebration");
        Step(child,2,155);
        Check(child.Complete && child.Time-child.Karts[0].Finished < 2.53f,"Waited for CPUs");
        Console.WriteLine("Free driving, shortcut recovery, finish sweep, places, rollout and grace period passed.");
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
            var keys=new[]{Paint};
            float prompted=-1;
            while(!lap.Complete && lap.Time<240)
            {
                var n=k.PalIndex;
                keys[0]=Paint;
                if(n<3 && k.Cut<0 && lap.Pals[n].D-k.Distance<=125 && lap.Time-k.StarAt>=.22f &&
                    (k.UpcomingStation<0 || lap.Pals[n].D<lap.Stations[k.UpcomingStation].D))
                {
                    if(prompted<0)prompted=lap.Time;
                    if(lap.Time-prompted>=.28f)keys[0]|=lap.Pals[n].Lane<0?4:8;
                }
                int before=k.HighFives;
                lap.Step(keys);
                if(n==k.PalIndex)continue;
                if(before==k.HighFives)
                {
                    Console.WriteLine($"Missed {track.Id} #{n} at {lap.Pals[n].D}, response {lap.Time-prompted:F2}s, lane {k.Lane:F1}, height {k.Height:F1}");
                    missed++;
                }
                prompted=-1;
            }
            Check(lap.Complete && k.PalIndex==3,"Incomplete high five lap "+track.Id);
        }
        Console.WriteLine($"Reached {tracks.Length*3-missed} of {tracks.Length*3} high fives with keyboard steering");
        Check(missed==0,"A paw was out of reach after the steering prompt");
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
                var keys=new[]{style==0?0:style==1?Paint:Paint|1};
                int previous=6;
                while(!sim.Complete && sim.Time<240)
                {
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
