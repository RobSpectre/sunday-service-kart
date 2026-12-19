using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void RecoveryTests()
    {
        CrawlFinishGrace();
        StormOvertake();
        ReverseImpact();
        StolenBoost();
        AirborneRunner();
        Console.WriteLine("Finish grace, final-dive targeting, reverse impact, CPU boosts and airborne evasion passed.");
    }

    static void CrawlFinishGrace()
    {
        foreach (bool wreck in new[] { false, true })
        {
            var sim = new SimRace(Runway(), new[] { 0, 1 });
            var keys = new int[2];
            for (int i = 0; i < 180; i++) sim.Step(keys);
            var winner = sim.Karts[0];
            var runner = sim.Karts[1];
            Warp(sim, winner, 3 * sim.Length - .2f, -4, 42);
            Warp(sim, runner, 3 * sim.Length - 20, 0, 34);
            sim.Hurt(runner, wreck ? 0 : SimKart.MaxHealth, wreck ? SimKart.MaxHull : 0);
            sim.Step(keys);
            Check(winner.Finished > 0 && runner.Down && !sim.Complete && sim.Deadline >= 20 && sim.Deadline < 21,
                "A pending revival was treated as a voluntary dismount");
            for (int i = 1; i < SimRace.CrawlTicks; i++) sim.Step(keys);
            Check(!runner.Down && runner.Running && runner.Lap==1 && !sim.Complete && sim.InSafeZone(runner),
                "Lost the finish window or kept the old lap during recovery");
            keys[1] = 1;
            for (int i = 0; i < 900 && !sim.Complete; i++) sim.Step(keys);
            Check(sim.Complete && runner.Finished < 0 && runner.Lap == 1 &&
                sim.Time >= sim.Deadline && sim.Time < sim.Deadline + SimRace.Dt,
                "Respawn credited a finish or changed the remaining race time");
        }
    }

    static void StormOvertake()
    {
        var sim = WalkingGrid();
        var leader = sim.Karts[5];
        var challenger = sim.Karts[4];
        // Opposite lanes put the old leader beyond the strike radius.
        Warp(sim, leader, 300, -7, 0);
        Warp(sim, challenger, 299.8f, 7, 0);
        var keys = new int[6];
        sim.Step(keys);
        sim.Karts[0].Item = SimRace.Chaser;
        keys[0] = UseItem;
        sim.Step(keys);
        keys[0] = 0;
        var storm = sim.Items.Find(o => o.Type == SimRace.Chaser);
        Check(storm != null && storm.Target == leader.Seat, "Storm did not acquire the leader");
        // Cover the 20 cm gap in two ticks from a rolling start. A launch
        // from rest would make the pass depend on this driver's exact tune.
        for (int i = 0; i < 180 && storm.Life > 2 * SimRace.Dt; i++) sim.Step(keys);
        challenger.Speed = 11;
        keys[challenger.Seat] = 1;
        sim.Step(keys);
        Check(leader.Place == 1 && challenger.Distance < leader.Distance &&
            storm.Target == leader.Seat && storm.Life > 0 && storm.Life <= SimRace.Dt,
            "Overtake must start on the very last tick of the dive");
        sim.Step(keys);
        Check(challenger.Place == 1 && challenger.Health == 58 && leader.Health == SimKart.MaxHealth &&
            !sim.Items.Contains(storm), "Storm struck the previous tick's leader");
    }

    static void ReverseImpact()
    {
        var sim = WalkingGrid();
        var a = sim.Karts[0];
        var b = sim.Karts[1];
        var keys = new[] { 0, 2, 0, 0, 0, 0 };
        for (int i = 0; i < 50; i++) sim.Step(keys);
        Check(b.Reversing && b.Speed == 12, "Lead kart failed to back up");
        Warp(sim, a, b.Distance - 3.4f, 0, 27);
        sim.Step(keys);
        Check(a.Hull < SimKart.MaxHull && b.Hull < SimKart.MaxHull,
            "Reverse contact subtracted the approaching kart's speed");
    }

    static void StolenBoost()
    {
        var sim = WalkingGrid();
        var k = sim.Karts[1];
        sim.Hurt(k, 45, 101);
        k.Item = 3;
        sim.LoseVehicle(k, false);
        var keys = new[] { 0, -1, 0, 0, 0, 0 };
        sim.Step(keys);
        Check(k.CPU && k.Running && k.Item == 3 && k.Health == 55 && k.Hull == 119,
            "CPU spent a boost while waiting for a stolen kart");
        for (int i = 0; i < 480 && k.Running; i++) sim.Step(keys);
        Check(!k.Running && k.Item < 0 && k.Health == 55 && k.Hull == 119 && k.Boost > sim.Time,
            "CPU failed to use the saved boost on return");
    }

    static void AirborneRunner()
    {
        var sim = WalkingGrid();
        var k = sim.Karts;
        Warp(sim, k[1], 34, 0, 0);
        Warp(sim, k[2], 45, 0, 0);
        sim.Step(new[] { ToggleCar, ToggleCar, ToggleCar, 0, 0, 0 });
        sim.Step(new[] { 0, 32, 0, 0, 0, 0 });
        k[0].Find = SimRace.Zap;
        Check(k[1].Walking && k[1].Air > 0 && sim.ArcTarget(k[0]) == k[2],
            "Airborne runner intercepted the lock on a grounded rival");
        sim.Step(new[] { UseItem, 0, 0, 0, 0, 0 });
        Check(k[1].Health == SimKart.MaxHealth && k[2].StunnedUntil > sim.Time && k[0].Item < 0,
            "Airborne runner absorbed the taser charge");
    }
}
