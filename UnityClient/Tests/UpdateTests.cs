using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void HandlingAndFinish()
    {
        for(int id=0;id<SimRace.VehicleCount;id++)
        {
            var sim=Trial(Runway(),id%SimRace.DriverCount,id);
            var car=sim.Karts[0];
            Warp(sim,car,45,23,car.TopSpeed);
            Step(sim,1,150);
            Check(car.Exploring && car.Speed>=car.TopSpeed*.84f && car.Speed<car.TopSpeed,
                "Deep grass pace "+id);
            float grass=car.Speed;
            Step(sim,1|(64<<5),25);
            Check(car.Boost>sim.Time && car.Speed>grass+5,"Boost on grass");
            sim=Trial(Runway(),id%SimRace.DriverCount,id);
            car=sim.Karts[0];
            Warp(sim,car,100,0,car.TopSpeed);
            Step(sim,9,4);
            Step(sim,1,8);
            Check(car.Heading>.01f && car.Heading<.075f && Math.Abs(car.SteerRate)<.01f,"Short tap overshoot");
            Step(sim,9,11);
            Step(sim,5,3);
            Check(car.SteerRate<0,"Late countersteering");
        }
        var race=new SimRace(Runway(),new[]{0,1,2});
        int[] keys={0,0,0};
        for(int i=0;i<180;i++)race.Step(keys);
        var runner=race.Karts[1];
        Warp(race,runner,3*race.Length-1,0,0);
        keys[1]=ToggleCar;
        race.Step(keys);
        keys[1]=1;
        for(int i=0;i<40;i++)race.Step(keys);
        Check(runner.Walking && runner.Finished<0 && runner.MissedGate && !race.Complete,"On-foot finish");
        Warp(race,race.Karts[0],3*race.Length-.1f,-4,40);
        race.Step(keys);
        Check(!race.Complete,"Active driver lost their chance to finish");
        Warp(race,race.Karts[2],3*race.Length-.1f,4,40);
        race.Step(keys);
        var points=new int[6];
        race.ScoreRound(points,new[]{0,1,2,3,4,5});
        Check(race.Complete && runner.Finished<0 && runner.Place==6 && points[1]==0 &&
            points[0]==10 && points[2]==7,"Runner delayed the finish or scored");
        var solo=new SimRace(Runway(),new[]{0});
        Step(solo,0,180);
        Warp(solo,solo.Karts[0],3*solo.Length-1,0,0);
        Step(solo,ToggleCar);
        Step(solo,1,45);
        Check(!solo.Complete && solo.Karts[0].Finished<0,"All on foot ended the race");
        Step(solo,RecoverCar);
        Step(solo,1,100);
        Check(solo.Complete && !solo.Karts[0].Running && solo.Karts[0].Finished>0,"Finishing after recovery");
        Console.WriteLine($"{SimRace.VehicleCount} handling profiles, dirt boosts, countersteering and kart-only race endings passed.");
    }

    static void WorldItems()
    {
        var race=WalkingGrid();
        int[] keys=new int[6];
        var driver=race.Karts[0];
        Warp(race,driver,90,28,0);
        race.Step(keys);
        driver.Item=0;
        driver.Motion=driver.Heading=(float)Math.PI/2;
        keys[0]=64<<5;
        race.Step(keys);
        var item=race.Items[0];
        Check(driver.Exploring && driver.Item<0 && item.X>28 && Math.Abs(item.Z-90)<.01f,"Off-road item origin");
        keys[0]=0;
        race.AddSolid(34,90,.1f,8,(float)Math.PI/4,0,4);
        for(int i=0;i<10;i++)race.Step(keys);
        Check(item.VZ>48 && item.VX<12 && item.Z>94,"Angled wall reflection");
        Warp(race,race.Karts[1],item.Z+3,item.X,0);
        for(int i=0;i<4;i++)race.Step(keys);
        Check(race.Karts[1].Hit>race.Time && race.Items.Count==0,"Off-road world contact");
        var trial=Trial(Runway());
        trial.AddSolid(9.5f,90,.17f,10,0,0,5);
        driver=trial.Karts[0];
        Warp(trial,driver,90,0,0);
        driver.Heading=driver.Motion=(float)Math.PI/2;
        driver.Item=0;
        Step(trial,64<<5);
        Step(trial,0,10);
        Check(trial.Items[0].VX<0 && trial.Items[0].X<8,"Failed to rebound from concrete barrier");
        race=WalkingGrid();
        keys[0]=ToggleCar;
        race.Step(keys);
        var k=race.Karts;
        k[0].Find=SimRace.RPG;
        Warp(race,k[1],55,0,0);
        Warp(race,k[2],55,-4,0);
        Warp(race,k[3],55,4,0);
        Warp(race,k[4],59,0,0);
        Warp(race,k[5],65,0,0);
        k[4].Shield=5;
        race.AddSolid(2,55,.1f,2,0,0,6);
        keys[0]=512<<5;
        race.Step(keys);
        keys[0]=0;
        for(int i=0; i<30 && !k[1].Walking; i++) race.Step(keys);
        Check(k[1].Walking && k[2].Walking && !k[3].Running && !k[4].Running && !k[5].Running,
            "RPG direct hit, splash, wall, shield or distance");
        Console.WriteLine("Off-road launch, scenery bounce, grass collision and RPG area effect passed.");
    }

    static void UpdateTests()
    {
        HandlingAndFinish();
        WorldItems();
        // Simulate a 120 Hz display with six input packets arriving in
        // a batch every 50 ms. Guard both halves, analog holds, and CPU takeover.
        var queue = new SimInputBuffer();
        int step=0, frame=0;
        for (int i=0;i<360;i++)
        {
            if(i==0 || i%6==0)
                for(int j=0;j<(i==0?6:3);j++)
                {
                    Check(queue.Add(frame++,new[]{32|1,32}), "First input sample");
                    Check(queue.Add(frame++,new[]{64|8|((frame/2)<<15),-1}), "Second input sample");
                }
            int due=queue.Due(1.0/120);
            Check(due==(i%2==0?1:0) && Math.Abs(queue.Fraction-(i%2)*.5f)<.001f, "Uneven 120 Hz display");
            if(due==1)
            {
                int[] command=queue.Take();
                Check(command[0]==(32|64|8|(++step<<15)) && command[1]==-1, "Lost edge or CPU takeover");
            }
        }
        Check(step==180 && queue.Stalls==0 && !queue.Add(frame+1,null), "Ordered simulation clock");
        while(queue.Count>0)if(queue.Due(1.0/60)==1)queue.Take();
        Check(queue.Due(.1)==0 && queue.Stalls==1, "Missed network stall");

        queue = new SimInputBuffer();
        for(int i=0;i<8;i++)queue.Add(i,new[]{0});
        Check(queue.Due(1.0/60)==1,"Buffer failed to start");
        queue.Take();
        for(int i=0;i<30;i++)
        {
            for(int n=0;n<40;n++)queue.Add(queue.Received,new[]{0});
            int due=queue.Due(1.0/3);
            Check(due==20,"Slow display fell behind the room clock");
            while(due-->0)queue.Take();
        }
        Check(queue.Count==3 && queue.Stalls==0,"Unbounded input delay");

        // The same finishes on differently ordered grids must produce
        // identical points, with the latest finishing order breaking ties.
        var totals=new int[6];
        var order=new[]{0,1,2,3,4,5};
        for(int round=0;round<4;round++)
        {
            var grid=round%2==0?new[]{4,2,5,0,3,1}:new[]{2,4,5,0,3,1};
            var race=new SimRace(Runway(),grid);
            for(int i=0;i<6;i++)race.Order[i]=i;
            race.ScoreRound(totals,order);
        }
        Check(string.Join(",",totals)=="12,0,34,8,34,20" && string.Join(",",order)=="2,4,5,0,3,1","Cup standings");

        var shove=WalkingGrid();
        var buttons=new int[6];
        buttons[0]=ToggleCar;
        shove.Step(buttons);
        shove.Karts[0].Find=3;
        var rival=shove.Karts[1];
        Warp(shove,rival,62,0,35);
        buttons[0]=64<<5;
        shove.Step(buttons);
        buttons[0]=0;
        for(int i=0;i<10 && rival.Damage==0;i++)shove.Step(buttons);
        Check(rival.BumpedAt==shove.Time && rival.BumpForce==1 && rival.Damage==2, "Missing badge impact");
        buttons[0]=0;
        for(int i=0;i<32;i++)shove.Step(buttons);
        Check(!rival.OnRoad && Math.Abs(rival.Lane)>SimRace.Pavement,"Moving kart stayed on pavement");

        var sim = Trial(Runway());
        var k = sim.Karts[0];
        Warp(sim,k,100,0,8);
        Step(sim,3,80);
        Check(k.Reversing && k.Distance < 99, "Brake through zero with auto gas on pavement");
        Step(sim,1,50);
        Check(!k.Reversing && k.Speed > 0, "Forward after reverse");

        sim = Trial(Runway());
        k = sim.Karts[0];
        Warp(sim,k,42,16,24);
        sim.AddSolid(16,46,5,5,0,-1,12);
        Step(sim,1,65);
        Check(k.Z < 42.1f, "Embedded driver crossed the building");
        Step(sim,3,170);
        Check(k.Z < 40, "Could not back out through nearest face");
        sim = Trial(Runway());
        k = sim.Karts[0];
        Warp(sim,k,42,12,24);
        k.Heading=k.Motion=(float)Math.PI/2;
        sim.AddSolid(15.38f,42,.22f,3.06f,0,-1,4,4);
        Step(sim,1,31);
        Check(k.X < 15, "Exited barn through siding");
        Warp(sim,k,42,20,24);
        k.Heading=k.Motion=-(float)Math.PI/2;
        Step(sim,1,31);
        Check(k.X > 15.6f, "Entered barn through siding");
        Step(sim,3,150);
        Check(k.X > 18, "Unable to reverse away from barn");

        sim = WalkingGrid(withCrate:true);
        k = sim.Karts[0];
        sim.Track.Pads[0].D = 30;
        Warp(sim,k,29.9f,0);
        Warp(sim,sim.Karts[1],29.9f,0);
        Warp(sim,sim.Karts[2],29.9f,-4);
        var keys = new int[6];
        sim.Step(keys);
        Check(k.Item >= 0 && sim.Karts[1].Item < 0 && sim.Karts[2].Item >= 0 &&
            !sim.CrateAvailable(0,1) && sim.CrateAvailable(0,2), "One item per box across seats");
        for (int tick=0; tick<179; tick++) sim.Step(keys);
        Check(!sim.CrateAvailable(0,1), "Early crate");
        sim.Step(keys);
        Check(sim.CrateAvailable(0,1), "Missing crate after 180 ticks");

        sim = Trial(Runway());
        k = sim.Karts[0];
        float baseline = k.TopSpeed;
        for (int n=1; n<=21; n++)
        {
            Warp(sim,k,50,0);
            var coin=sim.Coins[0];
            coin.Active=true; coin.Distance=50.1f; coin.Lane=0;
            Step(sim,1);
            int expected=Math.Min(n,20);
            Check(k.Coins==expected && Math.Abs(k.TopSpeed-baseline*(1+.0018f*(expected+Math.Min(10,expected))))<.001f, "Coin "+n);
        }

        Combo("360 Flip", 256|2);
        foreach (int command in new[] { 0, 2, 20, 257 })
        {
            var track=Runway();
            track.Pads=new[] { new SimPad { Type=2, D=30, X=4, Size=69 } };
            sim=Trial(track);
            k=sim.Karts[0];
            Warp(sim,k,29.9f,1.7f,50);
            Step(sim,1);
            Step(sim,1|(command<<5));
            Step(sim,1,13);
            Check(k.Rail && k.Grind>0, "Rail catch or queued move");
            for (int i=0; i<140 && k.Rail; i++) Step(sim,1);
            Check(k.Air>0 && k.TrickScore>=400 && k.Trick==(command==0?"360 Flip":
                command==2?"Kickflip":command==20?"Rodeo":"Christ Air"), "Rail combo");
            Step(sim,1,20);
            if(command==257)Check(k.ChristPose>.9f,"Driver did not rise from seat");
            Step(sim,1,55);
            Check(k.Air==0 && k.ChristPose==0 && k.Boost>sim.Time, "Grind landing");
        }

        sim=new SimRace(Track(5),new[]{0,1,2,3,4,5},17);
        for(int i=0;i<180;i++)sim.Step(keys);
        var sheriff=Array.Find(sim.Hecklers,h=>h.Sheriff);
        Check(sheriff!=null,"Sun City sheriff");
        // Start just outside the sheriff's .85 s warning window at any pace.
        float approach=sheriff.Distance-.91f*50*SimRace.PaceScale;
        Warp(sim,sim.Karts[0],approach,0,50);
        Warp(sim,sim.Karts[1],approach,5,50);
        Warp(sim,sim.Karts[2],approach,-2,50);
        sim.Karts[2].Shield=5;
        for(int tick=0;tick<51;tick++)sim.Step(keys);
        Check(sheriff.Throws==1 && sim.Karts[0].Hit>sim.Time && sim.Karts[1].Hit<=sim.Time &&
            sim.Karts[2].Hit<=sim.Time, "Sheriff timing, lane dodge or shield");
        Console.WriteLine("Relay pacing, reverse, solid walls, shared boxes, coin caps, grinds and sheriff passed.");
    }
}
