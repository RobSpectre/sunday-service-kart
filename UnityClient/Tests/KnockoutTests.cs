using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static SimRace StartedGrid(SimTrack track)
    {
        var sim = new SimRace(track, new[] {0,1,2,3,4,5}, 43);
        sim.StartLeMans(null,null);
        var keys = new int[6];
        for (int i=0; i<180; i++) sim.Step(keys);
        foreach (var k in sim.Karts) Warp(sim,k,k.Parked.Distance,k.Parked.Lane,0);
        sim.Step(keys);
        foreach (var k in sim.Karts) Check(!k.Running, "Could not set up a mounted grid");
        return sim;
    }

    static void KnockoutTests()
    {
        var keys = new int[6];
        foreach (bool wreck in new[] {false,true})
        {
            var sim = StartedGrid(Track(SimRace.Tokyo));
            var k = sim.Karts[0];
            var branch = sim.Track.Cuts[0];
            Warp(sim,k,2*sim.Length+(branch.Start+branch.End)*.5f,0,0,0);
            k.Lap=3;
            k.MissedGate=true;
            k.GateCut=0;
            k.GateDistance=k.Distance-30;
            k.DriftMeters=SimRace.DriftGoal;
            k.StoredFind=SimRace.Sniper;
            k.Coins=7; k.CollectedCoins=10;
            k.GateStreak=2; k.NextGate=4;
            foreach (var gate in sim.Gates)gate.Crossed[k.Seat]=3;
            sim.Hurt(k,wreck?0:SimKart.MaxHealth,wreck?SimKart.MaxHull:0);
            Check(k.Down && k.Running && k.RaceDistance==0 && k.Lap==1 && k.DriftMeters==0,
                "KO preserved race or drift progress during the crawl");
            Check((k.ExplodedAt==sim.Time)==wreck && (k.Parked==null)==wreck,
                "Only a wreck destroys the chassis immediately");
            for (int i=1; i<SimRace.CrawlTicks; i++) sim.Step(keys);
            Check(k.Down && k.Distance>2*sim.Length && !sim.Complete, "Crawl ended early");
            sim.Step(keys);
            Check(!k.Down && k.Running && k.Health==SimKart.MaxHealth && !k.GridStart && k.Parked==null &&
                k.Hull==0 && sim.InSafeZone(k) && !sim.CanRemount(k) && sim.NearestSpare(k)!=null,
                "KO did not leave the driver at the protected start on foot");
            Check(k.Cut<0 && !k.Exploring && !k.MissedGate && k.GateCut<0 && k.GateDistance==0 &&
                k.GateStreak==0 && k.NextGate<0 && Math.Abs(k.Distance)<.1f && k.Finished<0,
                "Respawn kept the old route or checkpoint");
            foreach (var gate in sim.Gates) Check(gate.Crossed[k.Seat]==0, "Old lap blocked gate rewards");
            Check(k.Find==SimRace.Sniper && k.CollectedCoins==10 && k.Coins==7,
                "Respawn removed unlooted items or earned cash");
            keys[0]=RecoverCar;
            sim.Step(keys);
            Check(k.Running && k.Parked==null && k.Lap==1 && Math.Abs(k.Distance)<.1f,
                "Manual reset restored old checkpoint or car");
            keys[0]=1;
            for(int i=0;i<90;i++)sim.Step(keys);
            Check(k.Running && k.Distance>5 && k.Distance<32, "Foot movement failed after reset");
            var spare=sim.NearestSpare(k);
            Warp(sim,k,spare.Distance,spare.Lane*.78f,0);
            keys[0]=GrabCar;
            sim.Step(keys);
            keys[0]=0;
            Check(!k.Running && k.Chassis>=SimRace.DriverCount && k.Lap==1 && k.StoredFind==SimRace.Sniper &&
                k.Hull==SimKart.MaxHull && spare.AvailableAt>sim.Tick, "Could not claim a genuine replacement");
            // Another loss after a replacement must reset again. A later lap
            // cannot be earned by boarding a rival who has already driven it.
            while (sim.Time<k.Shield)sim.Step(keys);
            Warp(sim,k,sim.Length+185,0,0);
            k.Lap=2;
            sim.Hurt(k,200,300);
            for (int i=0; i<SimRace.CrawlTicks; i++)sim.Step(keys);
            Check(k.Running && !k.Down && k.Hull==0 && k.Parked==null && k.Lap==1 && sim.InSafeZone(k),
                "Repeated KO granted a car or left the driver stranded");
            Warp(sim,k,125,0,0);
            Warp(sim,sim.Karts[1],2*sim.Length+128,0,0);
            keys[0]=GrabCar;
            sim.Step(keys);
            keys[0]=0;
            Check(!k.Running && k.Lap==1 && Math.Abs(k.Distance-128)<1 && k.Finished<0,
                "A stolen car donated its previous owner's lap");
        }

        var safe=StartedGrid(Runway());
        var a=safe.Karts[0]; var b=safe.Karts[1];
        Warp(safe,a,2*safe.Length+150,0,0);
        Warp(safe,b,2*safe.Length+157,0,0);
        a.Lap=b.Lap=3;
        keys[0]=keys[1]=ToggleCar;
        safe.Step(keys);
        a.Find=SimRace.Zap;
        keys[0]=64<<5;
        keys[1]=0;
        safe.Step(keys);
        Check(b.StunnedUntil>safe.Time && !b.Down && b.Walking && b.Lap==3 && b.Distance>2*safe.Length,
            "Ordinary dismount or temporary stun triggered a KO reset");
        keys[0]=0;
        for(int i=0;i<SimRace.CrawlTicks+1;i++)safe.Step(keys);
        Check(b.Walking && b.Lap==3 && safe.CanRemount(b), "Stun started a delayed respawn");

        // Leaving the launch area without ever boarding must not leave
        // GridStart pointing at a missing car during manual recovery.
        var grid=new SimRace(Runway(),new[]{0,1,2,3,4,5});
        grid.StartLeMans(null,null);
        for(int i=0;i<180;i++)grid.Step(keys);
        var runner=grid.Karts[0];
        Warp(grid,runner,70,0,0);
        grid.Hurt(runner,100,0);
        for(int i=0;i<SimRace.CrawlTicks;i++)grid.Step(keys);
        keys[0]=RecoverCar;
        grid.Step(keys);
        Check(!runner.Down && runner.Running && !runner.GridStart && runner.Parked==null &&
            grid.InSafeZone(runner) && grid.NearestSpare(runner)!=null, "Start stall resurrected on reset");

        // A physical crawl over the line cannot register a finish, set a
        // record, arm the clock or create a late checkpoint for reset.
        var finish=WalkingGrid();
        runner=finish.Karts[0];
        Warp(finish,runner,3*finish.Length-.25f,0,0);
        runner.Lap=3;
        finish.Hurt(runner,100,0);
        keys[0]=1;
        for(int i=0;i<60;i++)finish.Step(keys);
        Check(runner.Distance>3*finish.Length && runner.RaceDistance==0 && runner.Finished<0 &&
            !runner.MissedGate && float.IsInfinity(finish.Deadline), "Crawl counted at the finish");

        AllCourseRespawns();
        Console.WriteLine("Knockouts reset laps, shortcuts and drift credit. Replacement cars, repeat KOs and temporary stuns passed.");
    }

    static void AllCourseRespawns()
    {
        var idle=new int[6];
        for(int id=0;id<SimRace.CourseCount;id++)
        {
            var sim=StartedGrid(Track(id));
            foreach(var k in sim.Karts)
            {
                Warp(sim,k,sim.Length+120+20*k.Seat,0,0);
                k.Lap=2;
                sim.Hurt(k,100,0);
            }
            for(int i=0;i<SimRace.CrawlTicks;i++)sim.Step(idle);
            foreach(var k in sim.Karts)
                Check(!k.Down && k.Running && k.Lap==1 && Math.Abs(k.Distance)<1 &&
                    sim.InSafeZone(k) && !sim.SolidAt(k.X,k.Y,k.Z), "Blocked respawn on course "+id);

            // Hand off all six seats to CPUs at once. Each must find its own
            // ride while other drivers are claiming the nearest bays.
            var boarded=new bool[6];
            int left=6;
            for(int tick=0;tick<60*60 && left>0;tick++)
            {
                sim.Step(null);
                foreach(var k in sim.Karts)
                {
                    if(k.Running || boarded[k.Seat])continue;
                    Check(k.Lap==1 && k.Chassis>=SimRace.DriverCount,
                        "Respawn granted a lap or restored the original car on course "+id);
                    boarded[k.Seat]=true;
                    left--;
                }
            }
            Check(left==0, "Stranded after a simultaneous knockout on course "+id);
        }
    }
}
