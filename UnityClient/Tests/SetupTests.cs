using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void SetupTests()
    {
        SetupCodes();
        Gearbox();
        HandlingParts();
        ManualSteering();
        SetupTransfers();
        Console.WriteLine("Garage setup codes, gearing, acceleration, grip, manual steering and chassis swaps passed.");
    }

    static void SetupCodes()
    {
        var stock = new SimSetup(0);
        Check(new SimSetup(-1).Code == 0 && new SimSetup(SimSetup.Limit).Code == 0,
            "Invalid garage code didn't fall back to stock");
        // Round-trip the two independent groups without repeating every
        // gear combination for every trim. The highest code sets both.
        for (int code = 0; code < 81; code++)
        {
            var s = new SimSetup(code);
            var rebuilt = stock.Part(0, code % 3).Part(1, code / 3 % 3)
                .Part(2, code / 9 % 3).Part(3, code / 27);
            Check(rebuilt.Code == code && s.Tires == code % 3 && s.Wing == code / 3 % 3 &&
                s.Suspension == code / 9 % 3 && s.Line == code / 27 && s.Gears == 0,
                "Garage part changed a neighbouring setting");
        }
        int[] offset = { 0, 1, 2, -2, -1 };
        float[] ratio = { 3.10f, 2.05f, 1.48f, 1.14f, .86f, 3.70f };
        for (int group = 0; group < 15625; group++)
        {
            var s = new SimSetup(81 * group + 80);
            var rebuilt = new SimSetup(80);
            int value = group;
            for (int i = 0; i < 6; i++)
            {
                int step = offset[value % 5];
                value /= 5;
                rebuilt = rebuilt.Adjust(i, step);
                Check(s.Step(i) == step && Math.Abs(s.Ratio(i) - ratio[i] * (1 + .04f * step)) < .0001f,
                    "Wrong gear ratio or final drive after decoding");
                if (i == 5) continue;
                float threshold = s.LimitFraction(i);
                Check((i == 0 || s.Ratio(i) < s.Ratio(i - 1)) &&
                    s.Gear(threshold - .001f) == i && s.Gear(threshold) == Math.Min(4, i + 1),
                    "Skipped, reversed or unreachable gear");
            }
            Check(rebuilt.Code == s.Code && s.Tires == 2 && s.Line == 2 && s.Gear(s.TopFactor) == 4 &&
                s.TopFactor <= s.LimitFraction(4),
                "Transmission code corrupted trim or couldn't reach fifth");
            Check(s.TopFactor > .988f && s.TopFactor < 1.007f,
                "A tall final drive or short fifth gear overwhelms the other setup tradeoffs");
        }
        var custom = new SimSetup(57).Adjust(1, 2).Adjust(4, -1);
        Check(custom.Gears == 3 && custom.Adjust(1, 0).Adjust(4, 0).Code == 57, "Custom gearbox reset");
        for (int i = 0; i < 3; i++)
        {
            var preset = custom.Preset(i);
            Check(preset.Gears == i && preset.Code % 81 == 57, "Gear preset reset another part");
            for (int j = 0; j < 6; j++)
                Check(preset.Step(j) == (i == 2 ? -1 : i), "Preset didn't replace the whole gearbox");
        }
    }

    // Isolate changes in the actual fixed-step vehicle response. Keep coins
    // off the racing line so they can't mask speed or acceleration differences.
    static SimRace TestDrive(SimSetup setup, int vehicle = 3)
    {
        var sim = new SimRace(Runway(), new[] { 0 }, 91, true, new[] { vehicle }, setups: new[] { setup.Code });
        foreach (var coin in sim.Coins) coin.Lane = -8;
        Step(sim, 0, 180);
        return sim;
    }

    static float StraightSpeed(SimSetup setup, int ticks, float initial = 0, float lane = 0)
    {
        var sim = TestDrive(setup);
        SimKart k = sim.Karts[0];
        Warp(sim, k, 40, lane, initial);
        Step(sim, 1, ticks);
        Check(k.Coins == 0 && k.Offroad == (lane > SimRace.Pavement), "Test drive left its intended surface");
        return k.Speed;
    }

    static void Gearbox()
    {
        var stock = new SimSetup(0);
        var close = stock.Preset(1);
        var tall = stock.Preset(2);
        var wide = stock.Adjust(3,2).Adjust(4,-2).Adjust(5,-2);
        Check(wide.Pull(4) < wide.Adjust(3,-2).Pull(4) && wide.Pull(4) > 0,
            "Skipping the power band should cost acceleration without stalling");
        float launch = StraightSpeed(stock, 42);
        float terminal = StraightSpeed(stock, 360);
        Check(StraightSpeed(close, 42) > launch && launch > StraightSpeed(tall, 42) &&
            StraightSpeed(close, 360) < terminal && terminal < StraightSpeed(tall, 360),
            "Preset acceleration and terminal speed didn't trade off");

        // Drive within each ratio's overlap window so a shift cannot hide
        // which slider supplied the torque. Final drive should affect all five.
        float[] fraction = { .15f, .34f, .49f, .67f, .86f };
        for (int i = 0; i < 5; i++)
        {
            float start = fraction[i] * terminal;
            float normal = StraightSpeed(stock, 5, start);
            Check(StraightSpeed(stock.Adjust(i, 2), 5, start) > normal + .1f &&
                StraightSpeed(stock.Adjust(5, -2), 5, start) < normal - .1f &&
                StraightSpeed(stock.Adjust((i + 1) % 5, 2), 5, start) == normal,
                "Active gear or final drive applied to the wrong speed range");
        }
        for (int vehicle = 0; vehicle < SimRace.VehicleCount; vehicle++)
        {
            var custom = stock.Adjust(4, 2).Adjust(5, -1).Part(1, 1);
            var sim = TestDrive(custom, vehicle);
            var k = sim.Karts[0];
            int shifted = 0;
            int[] gas = { 1 };
            for (int tick = 0; tick < 480; tick++)
            {
                sim.Step(gas);
                shifted |= 1 << k.Gear;
                Check(k.Revs > 0 && k.Revs <= 1, "Invalid tachometer reading");
            }
            Check(shifted == 31 && k.Setup.Code == custom.Code && Math.Abs(k.Speed - custom.TopSpeed(vehicle)) < .01f,
                "Chassis missed a shift or ran with the wrong speed cap");
        }
    }

    static float TurnAngle(SimSetup setup, float lane = 0, float speed = 66)
    {
        var sim = TestDrive(setup);
        var k = sim.Karts[0];
        Warp(sim, k, 40, lane, speed);
        Step(sim, 1 | 8, 12);
        return k.Motion;
    }

    static int SuspensionHit(SimSetup setup)
    {
        var sim = WalkingGrid();
        var k = sim.Karts[0];
        k.Setup = setup;
        sim.AddSolid(0, 44, 9, .05f, 0, -2, 6);
        Warp(sim, k, 41.65f, 0, 55);
        sim.Step(new int[6]);
        return SimKart.MaxHull - k.Hull;
    }

    static void HandlingParts()
    {
        var stock = new SimSetup(0);
        var slick = stock.Part(0, 1);
        var rally = stock.Part(0, 2);
        var sport = stock.Part(1, 1);
        var high = stock.Part(1, 2);
        var firm = stock.Part(2, 1);
        var soft = stock.Part(2, 2);
        float road = TurnAngle(stock), dirt = TurnAngle(stock, SimRace.Shoulder);
        Check(TurnAngle(slick) > road && road > TurnAngle(rally) &&
            TurnAngle(slick, SimRace.Shoulder) < dirt && dirt < TurnAngle(rally, SimRace.Shoulder),
            "Tire grip didn't reverse between pavement and dirt");
        float rough = StraightSpeed(stock, 120, 75, SimRace.Shoulder);
        Check(StraightSpeed(slick, 120, 75, SimRace.Shoulder) < rough &&
            rough < StraightSpeed(rally, 120, 75, SimRace.Shoulder), "Dirt ignored tire choice");
        float drag = StraightSpeed(sport, 120, 75);
        Check(TurnAngle(high) > TurnAngle(sport) && TurnAngle(sport) > road &&
            TurnAngle(high, 0, 12) == TurnAngle(stock, 0, 12) &&
            StraightSpeed(high, 120, 75) < drag && drag < StraightSpeed(stock, 120, 75),
            "Rear wing needs speed-dependent downforce and drag");
        int damage = SuspensionHit(stock);
        Check(TurnAngle(firm) > road && road > TurnAngle(soft) &&
            StraightSpeed(firm, 120, 75, SimRace.Shoulder) < rough &&
            rough < StraightSpeed(soft, 120, 75, SimRace.Shoulder) &&
            SuspensionHit(firm) > damage && damage > SuspensionHit(soft),
            "Suspension didn't affect turn-in, rough ground and impact damage");
    }

    static SimKart ReleaseSteering(int display, bool bend)
    {
        var sim = TestDrive(new SimSetup(0).Part(3, display));
        var k = sim.Karts[0];
        Warp(sim, k, bend ? 777 : 50, bend ? 0 : 4, bend ? 68 : 45);
        if (!bend) k.Heading = k.Motion = .08f;
        Step(sim, 1, bend ? 12 : 35);
        return k;
    }

    static void ManualSteering()
    {
        var stock = new SimSetup(0);
        var reference = ReleaseSteering(0, true);
        foreach (int display in new[] { 0, 1, 2 })
        {
            var straight = ReleaseSteering(display, false);
            Check(Math.Abs(straight.Heading - .08f) < .0001f && straight.Lane > 4,
                "Released wheel recentered the kart");
            var turn = ReleaseSteering(display, true);
            Check(turn.Heading == 0 && turn.Speed >= 68 && turn.Lane == reference.Lane &&
                turn.Speed == reference.Speed && turn.Distance == reference.Distance,
                "Approaching a bend changed steering or applied the brake");
            Check(TurnAngle(stock.Part(3,display),4)==TurnAngle(stock,4), "Line affected a committed turn");
        }
    }

    static void SetupTransfers()
    {
        var a = new SimSetup(0).Part(0, 1).Part(1, 2).Part(2, 1).Part(3, 1).Preset(1);
        var b = new SimSetup(0).Part(0, 2).Part(1, 1).Part(2, 2).Part(3, 2).Adjust(2, -1).Adjust(5, -2);
        foreach (int model in new[] { 2, SimRace.NewGlenn, SimRace.VehicleCount - 1 })
        foreach (bool parked in new[] { false, true })
        {
            var sim = new SimRace(Runway(), new[] { 0, 1, 2, 3, 4, 5 }, 48, false,
                new[] { 2, model, 2, 3, 4, 5 }, setups: new[] { a.Code, b.Code });
            var keys = new int[6];
            for (int i = 0; i < 180; i++) sim.Step(keys);
            var driver = sim.Karts[0];
            var rival = sim.Karts[1];
            float driverPace = driver.Pace / driver.BaseSpeed;
            float rivalPace = rival.Pace / rival.BaseSpeed;
            for (int i = 0; i < 6; i++) Warp(sim, sim.Karts[i], 30 + i * 32, 0, 0);
            Warp(sim, rival, 35, 0, 0);
            Check(driver.Setup.Code == a.Code && rival.Setup.Code == b.Code && sim.Karts[2].Setup.Code == 0,
                "Garage setup assigned by model instead of grid seat");
            keys[0] = ToggleCar;
            keys[1] = parked ? ToggleCar : 0;
            sim.Step(keys);
            keys[0] = GrabCar;
            keys[1] = 0;
            sim.Step(keys);
            Check(!driver.Running && rival.Walking && driver.Chassis == 1 && rival.Chassis == 0 &&
                driver.Vehicle == model && rival.Vehicle == 2 && driver.Setup.Code == b.Part(3, a.Line).Code &&
                rival.Setup.Code == a.Part(3, b.Line).Code && driver.BaseSpeed == b.TopSpeed(model),
                "Gearbox and parts must follow the chassis while line display stays with the driver");
            keys[0] = 0;
            for (int i = 0; i < 305; i++) sim.Step(keys);
            Check(!rival.Running && rival.BaseSpeed == a.TopSpeed(2) && rival.Setup.Line == b.Line &&
                driver.Setup.Line == a.Line, "Replacement car lost its setup or changed a driver's line display");
            // A disconnect can hand either seat to a CPU. Its pace is a
            // fraction of the new hardware's speed even for two identical cars.
            Check(Math.Abs(driver.Pace / driver.BaseSpeed - driverPace) < .00001f &&
                Math.Abs(rival.Pace / rival.BaseSpeed - rivalPace) < .00001f,
                "CPU pace retained the previous chassis's gearing or wing drag");
        }
    }
}
