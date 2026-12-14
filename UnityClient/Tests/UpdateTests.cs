using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void UpdateTests()
    {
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
        Check(string.Join(",",totals)=="12,4,34,8,34,20" && string.Join(",",order)=="2,4,5,0,3,1","Cup standings");

        var shove=WalkingGrid();
        var buttons=new int[6];
        buttons[0]=ToggleCar;
        shove.Step(buttons);
        shove.Karts[0].Find=3;
        var rival=shove.Karts[1];
        Warp(shove,rival,62,0,35);
        buttons[0]=64<<5;
        shove.Step(buttons);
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
        Check(k.Z > 52, "Exit through far building wall");
        Step(sim,3,170);
        Check(k.Z > 51, "Re-entered solid building");
        sim = Trial(Runway());
        k = sim.Karts[0];
        Warp(sim,k,42,12,24);
        k.Heading=k.Motion=(float)Math.PI/2;
        sim.AddSolid(15.38f,42,.22f,3.06f,0,-1,4,4,1);
        Step(sim,1,31);
        Check(k.X > 17, "Could not exit barn");
        Step(sim,3,150);
        Check(k.X > 15.6f, "Re-entered barn through siding");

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
        for (int tick=0; tick<599; tick++) sim.Step(keys);
        Check(!sim.CrateAvailable(0,1), "Early crate");
        sim.Step(keys);
        Check(sim.CrateAvailable(0,1), "Missing crate after 600 ticks");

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
            Check(k.Coins==expected && Math.Abs(k.TopSpeed-baseline*(1+.01f*expected))<.001f, "Coin "+n);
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
        Warp(sim,sim.Karts[0],sheriff.Distance-31,0,50);
        Warp(sim,sim.Karts[1],sheriff.Distance-31,5,50);
        Warp(sim,sim.Karts[2],sheriff.Distance-31,-2,50);
        sim.Karts[2].Shield=5;
        for(int tick=0;tick<51;tick++)sim.Step(keys);
        Check(sheriff.Throws==1 && sim.Karts[0].Hit>sim.Time && sim.Karts[1].Hit<=sim.Time &&
            sim.Karts[2].Hit<=sim.Time, "Sheriff timing, lane dodge or shield");
        Console.WriteLine("Relay pacing, reverse, exit walls, shared boxes, coin caps, grinds and sheriff passed.");
    }
}
