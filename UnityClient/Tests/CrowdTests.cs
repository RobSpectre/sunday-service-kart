using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static SimRace CrowdGrid(int id)
    {
        var sim = new SimRace(Track(id),new[]{0,1,2,3,4,5},73);
        var packet = new int[6];
        for (int i=0;i<181;i++) sim.Step(packet);
        return sim;
    }

    static int[] SignalCrowd(SimRace sim, float station)
    {
        var k = sim.Karts[3];
        Warp(sim,k,station-11,0,0);
        var packet = new int[6];
        packet[3] = ToggleCar;
        sim.Step(packet);
        k.Find = 1;
        packet[3] = SimRace.PackAim(0,0) | (64 << 5);
        sim.Step(packet);
        Check(k.PulseAt==sim.Time,"Crowd test never emitted a pulse");
        return packet;
    }

    static void CrowdReactions()
    {
        var idle = new int[6];
        var sim = CrowdGrid(0);
        var rally = Array.Find(sim.Actors, a=>a.Type==0);
        Warp(sim,sim.Karts[0],rally.Home-2*40*SimRace.PaceScale,0,40);
        for(int i=0;i<83;i++) sim.Step(idle);
        Check(rally.Active && Math.Abs(rally.Lane)<3,"Test rally missing");
        var repeat = SignalCrowd(sim,rally.Home);
        Check(rally.Startled && rally.Warning==0,"Pulse did not interrupt rally");
        Check(!Array.Exists(sim.Actors,a=>a!=rally && a.Startled),"Distant event interrupted");
        Warp(sim,sim.Karts[1],rally.Home-.4f,rally.Lane,35);
        sim.Step(idle);
        Check(sim.Karts[1].Hit<=sim.Time,"Dispersing crowd blocked a kart");
        for(int i=0;i<360;i++) sim.Step(repeat);
        Check(rally.Startled && Math.Abs(rally.Lane)>SimRace.Pavement &&
            sim.DryLand(rally.X,rally.Z) && !sim.SolidAt(rally.X,rally.Y,rally.Z,.45f),
            "Repeated pulses rewound the crowd or sent it into scenery");
        for(int i=0;i<360;i++) sim.Step(idle);
        Check(!rally.Startled && !rally.Active,"Rally did not regroup");
        Warp(sim,sim.Karts[0],rally.Home-2*40*SimRace.PaceScale,0,40);
        sim.Step(idle);
        Check(rally.Active && rally.Warning>1,"Rally failed to restart normally");

        sim = CrowdGrid(8);
        var mechanic = sim.Hecklers[0];
        float x=mechanic.X, z=mechanic.Z;
        mechanic.Start=sim.Time;
        SignalCrowd(sim,mechanic.Distance);
        for(int i=0;i<115;i++) sim.Step(idle);
        Check(mechanic.Startled && mechanic.Windup==0 && mechanic.Throws==0 &&
            Math.Abs(mechanic.X-x)+Math.Abs(mechanic.Z-z)>.3f,"Crew windup continued");
        for(int i=0;i<245;i++) sim.Step(idle);
        Check(!mechanic.Startled && mechanic.X==x && mechanic.Z==z,"Crew never came home");

        sim = CrowdGrid(2);
        var thief = Array.Find(sim.Actors,a=>a.Type==SimActor.Thief);
        Warp(sim,sim.Karts[0],thief.Home-31*1.5f*SimRace.PaceScale,0,31);
        sim.Step(idle);
        Check(thief.Phase==GrabPhase.Approach,"Test intercept missing");
        SignalCrowd(sim,thief.Home);
        Check(thief.Startled && thief.Warning==0 && thief.TargetSeat<0 && thief.Phase!=GrabPhase.Approach,
            "Stale intercept after a pulse");

        sim = CrowdGrid(3);
        var march = Array.Find(sim.Actors,a=>a.Type==SimActor.March);
        SignalCrowd(sim,march.Home);
        Check(march.Startled && !Array.Exists(sim.Actors,a=>a.Type==12 && a.Startled),
            "Waiting marchers or traffic reacted incorrectly");
        Console.WriteLine("Roadside retreats, repeated pulses, safe regrouping and interrupted hazards passed.");
    }
}
