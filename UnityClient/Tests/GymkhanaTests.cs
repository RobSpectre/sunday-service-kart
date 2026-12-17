using System;
using SundayServiceKart;

static partial class SimulationTests
{
    const int Pedals = 3 | SimRace.BothPedals;
    const int BrakeDrift = 2 | 16;

    static void GymkhanaTests()
    {
        foreach (var cc in new[] { 50, 100, 200 })
        {
            for (int vehicle = 0; vehicle < SimRace.VehicleCount; vehicle++)
            {
                var sim = new SimRace(Runway(), new[] { 0 }, 17, true, new[] { vehicle }, engineCC: cc);
                Step(sim, 0, 180);
                var k = sim.Karts[0];
                int turn = vehicle % 2 == 0 ? 4 : 8;
                Step(sim, Pedals, 72);
                Check(k.Burnout && k.BurnCharge == 1 && !k.Reversing && k.Speed == 0 &&
                    Math.Abs(k.Distance + 15) < .01f, "Standing burnout crept or engaged reverse");
                Step(sim, Pedals | turn, 32);
                Check(k.Speed > 10 && k.Lane * (turn == 4 ? -1 : 1) > 2, "Donut failed to turn");
                Step(sim, Pedals | turn, 63);
                Check(k.Burnout && k.DonutCount == 1 && Math.Abs(k.Distance + 15) < .65f &&
                    Math.Abs(k.Lane) < .25f, "Donut failed to close the circle");
                Step(sim, 1);
                Check(k.Boost > sim.Time && !k.Burnout && !k.Reversing && k.Speed > 20 &&
                    k.DonutCount == 0 && k.BurnCharge == 0, "Donut launch failed");
                Step(sim, RecoverCar);
                Step(sim, 0, 80);
                Warp(sim, k, 40, 0, k.TopSpeed * .82f);
                float speed = k.Speed;
                // The normal directional hop edge arrives in the same packet.
                Step(sim, BrakeDrift | turn | ((turn == 4 ? 2 : 4) << 5));
                Step(sim, BrakeDrift | turn, 26);
                float slip = k.Heading - k.Motion;
                Check(k.ReverseEntry && !k.Reversing && !k.Catching && k.Air <= 0 && k.Slide == 0 &&
                    k.EntryAngle > 120 && Math.Cos(slip) < -.5 && Math.Sin(slip) * (turn == 4 ? -1 : 1) > 0 &&
                    k.Distance > 47 && k.Speed > speed * .6f, "Entry must travel forward with rear axle leading");
                float z = k.Z;
                Step(sim, turn == 4 ? BrakeDrift | 8 : 1);
                Check(k.Catching && k.ReverseEntry && k.EntryAngle > 90, "Entry snapped to forward");
                Step(sim, 1, 22);
                Check(!k.ReverseEntry && !k.Catching && k.EntryAngle == 0 && k.Z > z && k.Boost > sim.Time &&
                    Math.Cos(k.Heading - k.Motion) > .99f, "Countersteer or brake release failed to catch");
            }
        }

        var trial = Trial(Runway());
        var car = trial.Karts[0];
        Step(trial, 3, 32);
        Check(car.Reversing && !car.Burnout, "Auto gas trapped the driver");
        Step(trial, Pedals, 16);
        Check(car.Burnout && !car.Reversing && car.Speed == 0, "Brake first trapped driver in reverse");
        Step(trial, 1, 16);
        Step(trial, Pedals, 3);
        Step(trial, 1);
        Check(!car.Burnout && car.Boost <= trial.Time, "Tapping pedals awarded free boost");
        Warp(trial, car, 55, 0, 60);
        Step(trial, BrakeDrift | 8, 6);
        Step(trial, 1, 24);
        Check(!car.ReverseEntry && car.Boost <= trial.Time, "Shallow entry earned a catch bonus");
        Warp(trial, car, 130, -5, 50);
        Step(trial, BrakeDrift | 8, 100);
        Check(!car.ReverseEntry && car.Boost <= trial.Time, "Held brake repeated an entry or earned a late bonus");
        Step(trial, RecoverCar);
        Warp(trial, car, 175, 0, 51);
        Step(trial, BrakeDrift | 4, 28);
        Step(trial, RecoverCar);
        Check(!car.ReverseEntry && !car.Catching && car.EntryAngle == 0 && car.Boost <= trial.Time,
            "Recovery retained a reverse entry");
        Step(trial, Pedals, 80);
        Step(trial, RecoverCar);
        Step(trial, 1);
        Check(!car.Burnout && car.Boost <= trial.Time, "Reset released a stored launch");

        var race = WalkingGrid();
        var kart = race.Karts[0];
        var keys = new[] { Pedals, 0, 0, 0, 0, 0 };
        for (int i = 0; i < 75; i++) race.Step(keys);
        keys[0] = ToggleCar;
        race.Step(keys);
        Check(kart.Running && !kart.Burnout && kart.BurnCharge == 0 && kart.Boost <= race.Time,
            "On-foot driver kept burnout power");
        SpinInterruptions();
        SpinCooldown();
        LaunchAim();
        FastEntries();
        Console.WriteLine("Burnouts, donuts, reverse entries, catches and reset checks passed across classes and chassis.");
    }

    static void SpinInterruptions()
    {
        var sim = WalkingGrid();
        var k = sim.Karts;
        Warp(sim, k[0], 30, 0, 63);
        sim.AddSolid(0, 46, 12, .15f, 0, -1, 8);
        var keys = new[] { BrakeDrift | 8, 0, 0, 0, 0, 0 };
        for (int i = 0; i < 16; i++) sim.Step(keys);
        Check(k[0].EntryAngle >= 95, "Entry did not turn in before the wall");
        keys[0] = 1;
        for (int i = 0; i < 25; i++) sim.Step(keys);
        Check(!k[0].ReverseEntry && k[0].Z < 46 && k[0].Hull < SimKart.MaxHull && k[0].Boost <= sim.Time,
            "Reverse entry bypassed a wall or rewarded a crash");

        sim = WalkingGrid();
        k = sim.Karts;
        Warp(sim, k[1], 35, 0, 0);
        keys[0] = Pedals;
        for (int i = 0; i < 75; i++) sim.Step(keys);
        keys[1] = ToggleCar;
        sim.Step(keys);
        keys[1] = GrabCar;
        sim.Step(keys);
        Check(k[0].Running && k[1].Vehicle == 0 && !k[0].Burnout && !k[1].Burnout &&
            k[0].BurnCharge == 0 && k[1].BurnCharge == 0, "Theft transferred or preserved a stored launch");
        keys[1] = 0;
        keys[2] = Pedals | (4 << 5) | 16 | 8 | UseItem;
        k[2].Item = SimRace.Kit;
        sim.Hurt(k[2], 50, 0);
        sim.Step(keys);
        Check(k[2].Burnout && k[2].Speed < 4 && k[2].Air == 0 && k[2].Health == 95 && k[2].Item == -1,
            "Simultaneous jump, item and both pedals triggered incompatible movement");
        sim.Hurt(k[2], 100, 0);
        Check(k[2].Down && !k[2].Burnout && k[2].BurnCharge == 0, "Knockout retained burnout state");
        sim.Step(keys);
        Check(k[2].Down && !k[2].Burnout && k[2].Air == 0 && k[2].Boost <= sim.Time, "Crawling stunt");
    }

    static void FastEntries()
    {
        // A hard flick at the top of fifth gear should still be recoverable
        // by letting go, without perfect opposite lock from a keyboard.
        foreach (int aid in new[] { 0, 1, 2 })
        foreach (int side in new[] { 4, 8 })
        {
            var setup = new SimSetup().Part(3, aid);
            var sim = new SimRace(Runway(), new[] { 1 }, 35, true, new[] { 10 }, setups: new[] { setup.Code }, engineCC: 200);
            Step(sim, 0, 180);
            var k = sim.Karts[0];
            Warp(sim, k, 40, 0, k.TopSpeed);
            Step(sim, BrakeDrift | side, aid == 1 ? 42 : 30);
            Check(k.EntryAngle > 138 && Math.Cos(k.Heading) < -.5, "High speed entry lost its angle");
            if (aid == 2) Check(Math.Abs(k.Motion) > .27f, "Manual entry got steering assistance");
            Step(sim, 1, 22);
            Check(!k.ReverseEntry && k.Boost > sim.Time, "Lost catch at speed");
            Step(sim, 1, 45);
            if (aid != 2) Check(k.OnRoad && Math.Abs(k.Lane) < (aid == 1 ? 2 : 8),
                $"Assisted exit left pavement with aid {aid}, lane {k.Lane:F2}, heading {k.Heading:F2}");
        }
    }

    static void LaunchAim()
    {
        foreach (int aid in new[] { 0, 1, 2 })
        foreach (int side in new[] { 4, 8 })
        {
            var setup = new SimSetup().Part(3, aid);
            var sim = new SimRace(Runway(), new[] { 0 }, 19, true, new[] { 10 }, setups: new[] { setup.Code }, engineCC: 200);
            Step(sim, 0, 180);
            var k = sim.Karts[0];
            Step(sim, Pedals | side, 72);
            Check(k.DonutCount == 0, "Early donut tally");
            Step(sim, Pedals | side, 23);
            float nose = k.Heading, arrow = sim.LaunchYaw(k);
            Check(k.DonutCount == 1 && Math.Abs(nose) > .55f, "Expected a full circle and a late launch");
            Check(sim.LaunchAligned(k) == (aid != 2), "Launch meter did not match the predicted exit path");
            Step(sim, 1);
            Check(Math.Abs(arrow - k.Heading) < .015f, "Arrow and actual launch disagree");
            if (aid == 2)
                Check(!sim.LaunchAligned(k) && arrow == nose, "Manual donut launch received steering correction");
            else
            {
                Check(Math.Abs(arrow) < .1f && Math.Abs(k.Yaw - nose) < .38f, "Launch missed the road or snapped the chassis");
                Step(sim, 1, 80);
                Check(k.OnRoad && Math.Abs(k.Lane) < 1, "Assisted launch drifted off course");
            }
            Step(sim, RecoverCar);
            Step(sim, Pedals | side, 50);
            Check(Math.Cos(k.Heading) < -.7f && Math.Abs(k.Heading - sim.LaunchYaw(k)) < .01f,
                "Launch aid reversed an intentional U-turn");
        }
    }

    static void SpinCooldown()
    {
        var sim = Trial(Runway());
        var k = sim.Karts[0];
        Warp(sim, k, 50, -2, 62);
        Step(sim, BrakeDrift | 8, 16);
        Step(sim, 1, 21);
        float until = k.Boost;
        Check(until > sim.Time, "First catch lost its reward");
        Step(sim, BrakeDrift | 4, 16);
        Check(k.EntryAngle > 95, "Second entry was locked out");
        Step(sim, 1, 21);
        Check(k.Boost == until && k.Boost > sim.Time, "Quick repeated catches refreshed a live boost");
        Step(sim, 1, 80);
        Warp(sim, k, 137, 0, 60);
        Step(sim, BrakeDrift | 8, 16);
        Step(sim, 1, 21);
        Check(k.Boost > sim.Time, "Later catch could not earn boost after cooldown");
    }
}
