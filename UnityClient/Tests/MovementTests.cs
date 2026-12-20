using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static SimRace MovementGrid()
    {
        var sim = StartedGrid(Runway());
        var k = sim.Karts[0];
        Warp(sim, k, 300, 0, 0);
        sim.Step(new[] { ToggleCar,0,0,0,0,0 });
        Check(k.Running && k.Parked != null, "On-foot movement setup");
        Warp(sim, k, 300, 0, 0);
        return sim;
    }

    static void MovementTests()
    {
        var sim = MovementGrid();
        var k = sim.Karts[0];
        var packet = new int[6];
        void Move(int mask, int ticks = 1)
        {
            packet[0] = mask;
            for (int i=0; i<ticks; ++i) sim.Step(packet);
        }

        Move(1, 50);
        float pace = k.Speed;
        Move(SimRace.SprintInput, 30);
        Check(k.Sprinting && !k.Reversing && k.Speed > pace*1.25f, "Sprint failed to accelerate");
        Move(1, 24);
        Check(!k.Sprinting && Math.Abs(k.Speed-pace)<.01f, "Sprint did not release");
        Move(1 | SimRace.SlideInput);
        int slideAt = sim.Tick;
        float start = k.Distance, initial = k.Speed;
        Check(k.Sliding && !k.Sprinting && !k.Rolling && k.Air==0, "Slide became a jump");
        Move(2 | SimRace.DodgeInput);
        Check(k.Sliding && !k.Rolling && k.Speed<initial, "Roll cancelled a committed slide");
        Move(0, SimRace.SlideTicks-2);
        Check(k.Sliding && k.Distance>start+5 && k.Speed<initial*.3f, "Slide motion or friction");
        Move(1 | SimRace.SlideInput);
        Check(!k.Sliding && k.Air==0 && k.SlideReadyTick==slideAt+SimRace.SlideCooldown,
            "Slide cooldown became a second slide or a hop");
        Move(1, k.SlideReadyTick-sim.Tick-1);
        Move(1 | SimRace.SlideInput);
        Check(k.Sliding, "Slide did not recharge");
        Move(RecoverCar);
        Check(!k.Sliding && k.Running && k.SlideReadyTick>sim.Tick, "Reset bypassed slide recovery");

        // Fire the same level shot at the same moving target. A feet-first
        // slide lowers the body enough for that shot to pass overhead.
        foreach (bool slide in new[] { false, true })
        {
            var lane = ToolLane(SimRace.Sniper);
            int[] keys = { SimRace.PackAim(0,0) | SimRace.MouseAimBit | FireTool,
                1 | (slide ? SimRace.SlideInput : 0), 0, 0, 0, 0 };
            lane.Step(keys);
            keys[0] = keys[1] = 0;
            for (int i=0; i<8; ++i) lane.Step(keys);
            Check((lane.Karts[1].Health == SimKart.MaxHealth) == slide,
                "High shot should miss only the sliding runner");
        }

        sim = MovementGrid();
        k = sim.Karts[0];
        k.Find = SimRace.Gatling;
        int aim = SimRace.PackAim(0, 0);
        Move(aim | (512 << 5) | SimRace.DodgeInput | 8);
        int dodgeAt = sim.Tick;
        Check(k.Rolling && !k.Sprinting && !k.Sliding && k.LastPulseTick<sim.Tick &&
            sim.Rounds.Count==0 && !sim.CanRemount(k), "Roll fired a weapon or permitted a remount");
        Move(ToggleCar, SimRace.RollGuardTicks-1);
        sim.Hurt(k, 10, 0);
        Check(k.Rolling && k.Running && k.Health==SimKart.MaxHealth && k.X>1, "Early dodge protection");
        Move(0);
        sim.Hurt(k, 10, 0);
        Check(k.Rolling && k.Health==SimKart.MaxHealth-10, "Dodge protection outlasted its window");
        Move(0, SimRace.RollTicks-SimRace.RollGuardTicks);
        Check(!k.Rolling && k.X>7 && Math.Abs(k.Distance-300)<.1f && k.DodgeReadyTick==dodgeAt+SimRace.DodgeCooldown,
            "Directional roll changed course station or lasted too long");
        Move(SimRace.DodgeInput);
        Check(!k.Rolling && k.Air==0, "Dodge repeated before recharge");
        Move(0, k.DodgeReadyTick-sim.Tick-1);
        Move(SimRace.DodgeInput | 4);
        Check(k.Rolling, "Dodge did not recharge");
        Move(RecoverCar);
        Check(!k.Rolling && k.Shield<=sim.Time && k.DodgeReadyTick>sim.Tick, "Reset kept dodge guard");

        foreach (int mode in new[] { SimRace.SlideInput, SimRace.DodgeInput, SimRace.SprintInput })
        {
            sim = MovementGrid();
            k = sim.Karts[0];
            sim.AddSolid(0,304,6,.08f,0,-1,3);
            Move(mode | 1);
            Move(mode==SimRace.SprintInput ? mode : 0, 38);
            Check(k.Z>302 && k.Z<303.5f && !sim.SolidAt(k.X,k.Y,k.Z,.49f), "Footwork crossed a thin wall");
        }

        sim = MovementGrid();
        k = sim.Karts[0];
        k.Find = SimRace.SpringPad;
        Move(512 << 5);
        var spring = sim.SpringPads[0];
        Check(spring!=null, "Could not deploy a pad for dodge test");
        Move(0, SimRace.ArmPad-2);
        k.Shield = sim.Time+2;
        float itemShield = k.Shield;
        Move(SimRace.DodgeInput);
        Check(k.Rolling, "Dodge before spring");
        Warp(sim,k,spring.A.Z,spring.A.X,24);
        Move(1);
        Check(!k.Rolling && k.Air>0 && k.Shield==itemShield, "Bounce failed to cancel roll or consumed unrelated shield");
        Move(1 | SimRace.SlideInput);
        Check(!k.Sliding, "Midair slide");
        k.Shield=0;
        Move(RecoverCar);
        Move(1 | SimRace.SlideInput);
        Check(k.Sliding, "Grounded slide after launch");
        sim.Hurt(k, SimKart.MaxHealth, 0);
        Move(SimRace.DodgeInput | SimRace.SprintInput, 90);
        Check(k.Down && !k.Rolling && !k.Sliding && !k.Sprinting && k.Speed<=SimRace.CrawlSpeed,
            "A downed driver escaped the crawl limit");

        sim = MovementGrid();
        k = sim.Karts[0];
        Move(1 | (1<<5));
        Check(k.Air>0 && !k.Rolling && !k.Sliding, "Foot jump was reassigned");
        Move(RecoverCar);
        Move(ToggleCar | SimRace.SprintInput | SimRace.SlideInput | SimRace.BothPedals);
        Check(!k.Running && !k.Burnout && !k.Sliding && k.Air==0, "Foot packet carried through a mount");
        Move(3 | SimRace.BothPedals);
        Check(k.Burnout && !k.Sprinting, "Kart pedals lost their normal function");

        sim = MovementGrid();
        k = sim.Karts[0];
        k.Find = SimRace.Sniper;
        Move(SimRace.FootMarker);
        Check(!k.PadAiming, "Unarmed marker changed keyboard aiming");
        Move(ToggleCar);
        Move(SimRace.FootMarker | SimRace.SprintInput, 6);
        Move(SimRace.PackAim(0,0) | SimRace.SprintInput | SimRace.BothPedals, 6);
        Move(1 | SimRace.SlideInput);
        Check(!k.Running && !k.Burnout && !k.Reversing && !k.Braking && k.Speed>0 && k.Air==0,
            "Delayed sprint, trigger or slide became reverse, burnout or hop");

        foreach (var missing in new[] { Array.Empty<int>(), null })
        {
            sim = MovementGrid();
            k = sim.Karts[0];
            Move(SimRace.DodgeInput);
            sim.Step(missing);
            Check(k.CPU && !k.Rolling && !k.Sprinting && !k.Sliding && k.Shield<=sim.Time,
                "Missing input kept dodge guard after a CPU handoff");
        }

        var replay = MovementGrid();
        sim = MovementGrid();
        k = sim.Karts[0];
        var other = replay.Karts[0];
        k.Find = other.Find = SimRace.Sniper;
        var frames = new SimInputBuffer();
        for (int t=0; t<180; ++t)
        {
            int held = SimRace.PackAim(.15f,.2f) | SimRace.SprintInput;
            int tap = t%90==10 ? SimRace.DodgeInput : t%90==50 ? SimRace.SlideInput : 0;
            Move(held | tap);
            frames.Add(2*t,new[] {held|tap,0,0,0,0,0});
            frames.Add(2*t+1,new[] {held,0,0,0,0,0});
            replay.Step(frames.Take());
            Check(k.X==other.X && k.Z==other.Z && k.Heading==other.Heading && k.AimPitch==other.AimPitch &&
                k.Rolling==other.Rolling && k.Sliding==other.Sliding && k.Sprinting==other.Sprinting,
                "Paired input changed footwork or aim");
        }
        Console.WriteLine("Sprint, slide, directional roll, guard, wall contact, KO and paired inputs passed.");
    }
}
