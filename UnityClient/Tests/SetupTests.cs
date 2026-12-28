using System;
using SundayServiceKart;

static partial class SimulationTests
{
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
            Check(shifted == 31 && k.Setup.Code == custom.Code && Math.Abs(k.Speed - custom.TopSpeed(vehicle)*SimRace.ClassSpeed(sim.EngineCC)) < .01f,
                "Chassis missed a shift or ran with the wrong speed cap");
        }
    }

}
