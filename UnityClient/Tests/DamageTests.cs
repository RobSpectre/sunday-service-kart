using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void DamageTests()
    {
        DriverAndChassis();
        CrawlAndRecover();
        LootOnFoot();
        ImpactDamage();
        ExplosionRange();
        Console.WriteLine("Driver health, hull wear, crawling, loot, revivals and New Glenn blasts passed.");
    }

    static void DriverAndChassis()
    {
        var sim = WalkingGrid();
        var k = sim.Karts;
        foreach (var driver in k)
        {
            Check(driver.Health == SimKart.MaxHealth && driver.Hull == SimKart.MaxHull, "Missing health on the grid");
            sim.Hurt(driver, 17 + driver.Id, 41 + driver.Id);
            Check(driver.Health == 83 - driver.Id && driver.Hull == 179 - driver.Id, "Independent damage pools");
        }
        var keys = new int[6];
        Warp(sim, k[1], 35, 0, 0);
        keys[0] = ToggleCar;
        sim.Step(keys);
        keys[0] = GrabCar;
        sim.Step(keys);
        Check(k[0].Vehicle == 1 && k[1].Vehicle == 0 && k[0].Health == 83 && k[1].Health == 82 &&
            k[0].Hull == 178 && k[1].Hull == 179, "Health must follow the driver and wear must follow the chassis");
        k[2].Shield = sim.Time + 1;
        k[3].Finished = sim.Time;
        sim.Hurt(k[2], 100, 250);
        sim.Hurt(k[3], 100, 250);
        Check(k[2].Health == 81 && k[2].Hull == 177 && k[3].Health == 80 && k[3].Hull == 176,
            "Shielded or finished kart damaged");
        foreach (var safe in new[] { Trial(Runway()), new SimRace(Runway(), new[] {0}) })
        {
            safe.Hurt(safe.Karts[0], 200, 300);
            Check(!safe.Karts[0].Down && safe.Karts[0].Hull == SimKart.MaxHull, "Trial or countdown damage");
        }
    }

    static void CrawlAndRecover()
    {
        var sim = WalkingGrid();
        var runner = sim.Karts[1];
        var keys = new[] { ToggleCar, ToggleCar, 0, 0, 0, 0 };
        sim.Step(keys);
        var parked = runner.Parked;
        runner.Find = 2;
        runner.Item = 3;
        // An actual hit on foot takes the last HP. Parked bodywork is safe.
        sim.Hurt(runner, 84, 45);
        sim.Karts[0].Find = 1;
        keys[0] = 64 << 5;
        keys[1] = 0;
        sim.Step(keys);
        keys[0] = 0;
        for (int i=0;i<12 && !runner.Down;i++) sim.Step(keys);
        Check(runner.Down && runner.Walking && runner.Parked == parked && runner.Hull == SimKart.MaxHull &&
            runner.ReviveTick == sim.Tick + 360, "On-foot knockout failed");
        Check(!sim.CanRemount(runner) && sim.LootTarget(runner) == null && sim.BadgeTarget(runner) == null &&
            sim.NearestFind(runner) == null, "Downed driver offered an action");
        float start = runner.Z;
        int deadline = runner.ReviveTick;
        keys[0] = 0;
        foreach (int action in new[] { ToggleCar, GrabCar, RecoverCar, 64 << 5, 32, SimRace.PackAim(1, 1) })
        {
            keys[1] = 1 | action;
            sim.Step(keys);
        }
        keys[1] = 1;
        for (int i = 0; i < 54; i++) sim.Step(keys);
        Check(runner.Down && runner.Parked == parked && runner.Item == 3 && runner.PulseAt < 0 &&
            runner.Air == 0 && runner.Z > start+1 && runner.Z < start+2 && runner.Speed <= SimRace.CrawlSpeed,
            "Downed driver bypassed crawl restrictions");
        sim.Hurt(runner, 150, 250);
        keys[1] = -1; // Disconnect mid-crawl. The CPU must also wait for recovery.
        for (int tick = sim.Tick; tick < deadline - 1; tick++) sim.Step(keys);
        Check(runner.CPU && runner.Down && runner.Running && runner.ReviveTick == deadline, "Early or reset revival");
        sim.Step(keys);
        Check(!runner.Down && runner.Running && runner.Parked == null && runner.Health == SimKart.MaxHealth &&
            runner.Shield > sim.Time && runner.Find == 2 && sim.InSafeZone(runner),
            "Disconnected driver did not respawn on foot with unlooted equipment");
        for (int i=0; i<900 && runner.Running; i++) sim.Step(keys);
        Check(!runner.Running && runner.Chassis >= SimRace.DriverCount && runner.StoredFind == 2,
            "CPU failed to reach and board a replacement");
    }

    static void LootOnFoot()
    {
        var sim = WalkingGrid();
        var a = sim.Karts[0];
        var target = sim.Karts[1];
        var b = sim.Karts[2];
        target.Item = 3;
        target.Peppers = 2;
        target.StoredFind = 1;
        target.Coins = 12;
        a.Coins = 18;
        Warp(sim, a, 59, 0, 0);
        Warp(sim, b, 65, 0, 0);
        sim.Hurt(target, 120, 35);
        Check(target.Down && target.Walking && sim.LootTarget(a) == null, "Loot offered from the driver's seat");
        var keys = new[] { ToggleCar, 0, ToggleCar, 0, 0, 0 };
        sim.Step(keys);
        Check(sim.LootTarget(a) == target && sim.LootTarget(b) == target, "Nearby loot missing");
        // Race two simultaneous grabs. Neither runner should offer the other
        // a second valid action against a parked kart in the same tick.
        a.ProtectedUntil = b.ProtectedUntil = sim.Time + 1;
        keys[0] = keys[2] = GrabCar;
        sim.Step(keys);
        Check(target.Looted && target.Coins == 10 && target.Item < 0 && target.Peppers == 0 &&
            target.Find < 0 && target.StoredFind < 0 && a.Coins == SimKart.CoinLimit && a.Item == 3 &&
            a.Peppers == 2 && a.Find == 1 && b.Find < 0 && b.Item < 0 && b.Coins == 0, "Loot duplicated or lost");
        Check(sim.LootTarget(a) == null && sim.LootTarget(b) == null, "Downed target still lootable");
        keys[0] = keys[2] = 0;
        for (int tick = sim.Tick; tick < target.ReviveTick; tick++) sim.Step(keys);
        Check(!target.Down && !target.Looted && target.Running && target.StoredFind < 0 &&
            target.Find < 0 && target.Parked == null && target.Hull == 0,
            "Recovery restored stolen inventory or a forfeited kart");

        sim = WalkingGrid();
        a = sim.Karts[0]; target = sim.Karts[1];
        sim.Hurt(a, 40, 70);
        sim.Hurt(target, 100, 0);
        keys[0] = ToggleCar;
        sim.Step(keys);
        Check(sim.LootTarget(a) == null, "Loot out of reach");
        Warp(sim, a, 59, 1.85f, 0);
        a.Y += 3;
        Check(sim.LootTarget(a) == null, "Loot through an overpass");
        a.Y -= 3;
        keys[0] = GrabCar;
        sim.Step(keys);
        sim.Step(keys);
        Check(target.Looted && a.Health == 80 && a.Hull == 150, "Empty pack salvage or repeat loot");
        b = sim.Karts[2];
        Warp(sim, b, 62, 0, 0);
        sim.Hurt(b, 100, 0);
        Check(sim.LootTarget(a) == b, "Second downed rival missing from loot selection");
        sim.AddSolid(0, 60.5f, 6, .1f, 0, -2, 5);
        Check(sim.LootTarget(a) == null, "Loot through a solid wall");
    }

    static void ImpactDamage()
    {
        var sim = WalkingGrid();
        var a = sim.Karts[0];
        var b = sim.Karts[1];
        var idle = new int[6];
        Warp(sim, b, 33, 0, 0);
        sim.Step(idle);
        Check(a.Hull == SimKart.MaxHull && b.Hull == SimKart.MaxHull, "Door rub counted as a crash");
        Warp(sim, a, 30, 0, 64);
        sim.Step(idle);
        Check(a.Hull < SimKart.MaxHull && b.Hull < SimKart.MaxHull, "High-speed contact spared one kart");

        sim = WalkingGrid();
        a = sim.Karts[0];
        sim.AddSolid(0, 44, 9, .05f, 0, -2, 6);
        Warp(sim, a, 41.65f, 0, 10);
        sim.Step(idle);
        Check(a.Speed < 1 && a.Hull == SimKart.MaxHull, "Parking tap damaged the kart or missed the wall");
        int strikes = 0;
        while (!a.Down && strikes < 20)
        {
            Warp(sim, a, 41.65f, 0, 74);
            int before = a.Hull;
            sim.Step(idle);
            Check(a.Hull < before && before - a.Hull <= 30, "Wrong amount of damage from one solid impact");
            strikes++;
            if (a.Down) break;
            int after = a.Hull;
            Warp(sim, a, 41.65f, 0, 74);
            for (int i = 0; i < 31; i++) sim.Step(idle);
            Check(a.Hull == after && a.Health == SimKart.MaxHealth, "One crash counted twice or cost driver HP");
        }
        Check(strikes >= 8 && a.Down && a.Hull == 0 && a.Running && a.Parked == null &&
            a.ExplodedAt == sim.Time, "Repeated hard crashes did not destroy a durable kart");
        for (int i = 0; i < SimRace.CrawlTicks; i++) sim.Step(idle);
        Check(a.Hull == 0 && a.Health == SimKart.MaxHealth && a.Running && sim.InSafeZone(a),
            "Destroyed kart returned on respawn");
    }

    static void ExplosionRange()
    {
        foreach (bool heavy in new[] { false, true })
        {
            var sim = new SimRace(Runway(), new[]{0,1,2,3,4,5}, 29, false,
                new[]{heavy ? SimRace.NewGlenn : 3, 1, 2, 3, 4, 5});
            var idle = new int[6];
            for (int i = 0; i < 180; i++) sim.Step(idle);
            var k = sim.Karts;
            int[] offsets = {0,4,18,35,-5,-16};
            for (int i = 0; i < offsets.Length; i++) Warp(sim, k[i], 300+offsets[i], 0, 0);
            k[4].Shield = sim.Time+1;
            sim.AddSolid(0, 290, 9, .1f, 0, -2, 8);
            sim.Hurt(k[0], 0, 250);
            Check(k[0].Down && sim.Pulses.Count == 1 && Math.Abs(sim.Pulses[0].At.X) < .01f &&
                sim.Pulses[0].Radius == (heavy ? SimRace.GlennRadius : SimRace.WreckRadius), "Wrong blast centre or radius");
            Check(k[1].Health < k[2].Health && k[1].Hull < k[2].Hull && (k[2].Health < 100) == heavy,
                "New Glenn must reach farther than a standard wreck with damage falloff");
            for (int i = 3; i < k.Length; i++)
                Check(k[i].Health == 100 && k[i].Hull == SimKart.MaxHull, "Blast bypassed distance, shield or cover");
        }
    }
}
