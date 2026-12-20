using System;
using SundayServiceKart;

static partial class SimulationTests
{
    const int FireTool = 512 << 5;

    static SimRace ToolLane(int kind, int walkers=2)
    {
        var race = ShootingLane(kind);
        var keys = new int[6];
        for (int i=1; i<walkers; ++i) keys[i]=ToggleCar;
        race.Step(keys);
        for (int i=0; i<6; ++i) Warp(race,race.Karts[i],100+18*i,-4,0);
        return race;
    }

    static void HookTests()
    {
        foreach (int aim in new[] { 0, SimRace.PackAim(0,0) })
        {
            var sim=ToolLane(SimRace.SnapHook);
            var owner=sim.Karts[0];
            var rival=sim.Karts[1];
            var keys=new[] {aim|FireTool,0,0,0,0,0};
            sim.Step(keys);
            var hook=sim.Hooks[0];
            Check(hook!=null && hook.Target==1 && rival.Distance<118 && sim.Rounds.Count==0,
                "Snaphook did not latch onto the runner");
            keys[0]=0;
            for (int i=0;i<38;i++) sim.Step(keys);
            Check(rival.Distance>100 && rival.Distance<103 && owner.Distance==100 && rival.Health==100,
                "Snaphook destination, damage or caster movement");
            sim=ToolLane(SimRace.SnapHook);
            keys[0]=aim|FireTool;
            sim.Step(keys);
            keys[1]=SimRace.DodgeInput|1;
            sim.Step(keys);
            Check(sim.Karts[1].Rolling && sim.Hooks[0].Expires<=sim.Tick, "Could not roll out of a snaphook");
        }

        var race=ToolLane(SimRace.SnapHook,1);
        int[] fire={ FireTool,0,0,0,0,0 };
        race.Step(fire);
        Check(race.Hooks[0]==null && race.Rounds.Count==0, "Hook grabbed a chassis");
        race=ToolLane(SimRace.SnapHook);
        race.AddSolid(-4,109,4,.2f,0,-1,6);
        race.Step(fire);
        Check(race.Hooks[0]==null && race.Karts[1].Distance==118, "Hook crossed solid cover");

        race=ToolLane(SimRace.Grapple);
        var runner=race.Karts[0];
        var parked=runner.Parked;
        race.Step(fire);
        Check(race.Hooks[0]!=null && race.Hooks[0].Target<0 && runner.Distance>100 && runner.Distance<101,
            "Grapple should accelerate through the sweep");
        for (int i=0;i<45;i++) race.Step(fire);
        Check(runner.Distance>130 && runner.Distance<=132.2f && runner.Parked==parked && runner.Travel>=30 &&
            runner.Lap==1 && race.Rounds.Count==0, "Grapple progress or cooldown");
        race=ToolLane(SimRace.Grapple);
        race.AddSolid(-4,112,4,.2f,0,-1,6);
        var anchor=race.AimPoint(race.Karts[0]);
        for(int i=0;i<50;i++) race.Step(fire);
        Check(anchor.Z==race.Hooks[0].B.Z && anchor.Y==race.Hooks[0].B.Y, "Grapple sight missed anchor");
        Check(race.Karts[0].Distance>104 && race.Karts[0].Distance<112, "Grapple went through a wall or stalled");
    }

    static void SmokeTests()
    {
        var race=ToolLane(SimRace.SmokeGrenade);
        var k=race.Karts[0];
        var rival=race.Karts[1];
        Warp(race,rival,130,-4,0);
        var keys=new[] {FireTool,0,0,0,0,0};
        race.Step(keys);
        var smoke=race.Smokes[0];
        Check(smoke!=null && smoke.A.Z>111 && race.Rounds.Count==0, "Grenade failed to throw");
        keys[0]=SimRace.PackAim(0,0);
        k.Find=SimRace.Sniper;
        for (int i=0;i<SimRace.SmokeFlight/2;i++) race.Step(keys);
        Check(race.SmokePosition(smoke).Y>3 && race.BadgeTarget(k)==rival && k.LockSeat==1,
            "Smoke broke lock before landing");
        while (race.Tick<smoke.Created+SimRace.SmokeFlight) race.Step(keys);
        Check(race.BadgeTarget(k)==null && k.LockSeat==-1, "Smoke left the controller locked");
        Warp(race,rival,104,-4,0);
        Check(race.BadgeTarget(k)==rival, "Smoke behind target blocked aim");
        Warp(race,rival,130,-4,0);
        // Fire down the centre of the cloud with no target assist.
        k.LastPulseTick=-1000;
        keys[0]|=FireTool;
        race.Step(keys);
        keys[0]=SimRace.PackAim(0,0);
        for (int i=0;i<8;i++) race.Step(keys);
        Check(rival.Health<100 && k.ConfirmedAt>0, "Smoke incorrectly stopped a bullet");
        while (race.Tick<smoke.Expires) race.Step(keys);
        Check(race.BadgeTarget(k)==rival, "Aim did not recover after cloud expired");

        race=ToolLane(SimRace.SmokeGrenade);
        race.AddSolid(-4,110,5,.25f,0,-1,9);
        var landing=race.AimPoint(race.Karts[0]);
        race.Step(new[] {FireTool,0,0,0,0,0});
        Check(race.Smokes[0]!=null && race.Smokes[0].A.Z<110, "Canister crossed wall");
        Check(landing.Z==race.Smokes[0].A.Z && landing.Y==race.Smokes[0].A.Y, "Smoke sight missed landing");
    }

    static void TrapTests()
    {
        var race=ToolLane(SimRace.Claymore,5);
        var k=race.Karts;
        int[] keys={FireTool,0,0,0,0,0};
        race.Step(keys);
        keys[0]=0;
        var mine=race.Claymores[0];
        Check(mine!=null && mine.A.Z>101, "Claymore not set");
        Warp(race,k[0],106,-4,0); // Own mine
        Warp(race,k[1],100,-4,0); // Behind
        Warp(race,k[2],103,2,0);  // Side
        Warp(race,k[3],106,-4,0);
        k[3].Shield=20;
        Warp(race,k[4],106,-4,0);
        k[4].Armor=50;
        Warp(race,k[5],106,-4,0); // Car
        while(race.Tick<mine.Created+SimRace.ArmClaymore-1) race.Step(keys);
        Check(mine.Triggered<0 && k[4].Health==100,"Claymore armed too soon");
        Warp(race,k[4],120,-4,0);
        race.Step(keys);
        Check(mine.Triggered<0, "Car, shield, owner or runner outside the cone tripped a mine");
        Warp(race,k[4],106,-4,0);
        k[3].Shield=0;
        race.Step(keys);
        Check(mine.Triggered==race.Tick && k[4].Armor==0 && k[4].Health==82 && k[3].Health==32 &&
            k[5].Hull==SimKart.MaxHull && k[5].Health==100 && k[2].Health==100 && k[1].Health==100 &&
            k[0].Health==100, "Claymore direction, blast, armor or driver-only damage");
        race.Step(keys);
        Check(k[3].Health==32 && k[4].Health==82,"Claymore triggered twice");

        race=ToolLane(SimRace.Claymore);
        race.Step(new[] {FireTool,0,0,0,0,0});
        Warp(race,race.Karts[1],108,-4,0);
        race.AddSolid(-4,105,4,.4f,0,-1,8);
        for (int i=0;i<60;i++) race.Step(keys);
        Check(race.Claymores[0].Triggered<0 && race.Karts[1].Health==100, "Claymore tripped through cover");

        foreach (int walkers in new[]{1,2})
        {
            race=ToolLane(SimRace.SpringPad,walkers);
            race.Step(new[] {FireTool,0,0,0,0,0});
            var pad=race.SpringPads[0];
            var jumper=race.Karts[1];
            Warp(race,jumper,103,-4,12);
            for(int i=0;i<10;i++) race.Step(keys);
            Check(pad!=null && pad.Triggered>=pad.Created+SimRace.ArmPad && jumper.Air>0 && jumper.Height>0 &&
                jumper.Health==100 && jumper.Hull==SimKart.MaxHull, "Spring pad failed to launch "+walkers);
            for(int i=0;i<90;i++) race.Step(keys);
            Check(jumper.Air==0 && jumper.Height==0 && jumper.Lap==1,"Pad jump never landed");
        }
    }

    static void FieldGearTests()
    {
        var race=new SimRace(Runway(),new[]{0,1,2,3,4,5});
        race.StartLeMans(new[]{SimRace.SnapHook,SimRace.Grapple,SimRace.SmokeGrenade,SimRace.Claymore,
            SimRace.SpringPad,SimRace.Spikes},null);
        for(int n=0;n<195;n++) race.Step(new[]{FireTool,FireTool,FireTool,FireTool,FireTool,FireTool});
        Check(race.Hooks[0]==null && race.Hooks[1]==null && race.Smokes[2]==null && race.Claymores[3]==null &&
            race.SpringPads[4]==null && race.Strips[5]==null,"Field gear active in the starting area");
        HookTests();
        SmokeTests();
        TrapTests();
        Console.WriteLine("Hook pulls and escapes, smoke visibility and gunfire, directional claymores and spring pads passed.");
    }
}
