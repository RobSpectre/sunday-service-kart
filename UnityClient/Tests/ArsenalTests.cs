using System;
using SundayServiceKart;

static partial class SimulationTests
{
    const int UseItem = 64 << 5;

    static void ArsenalTests()
    {
        DriverBags();
        CrateClocks();
        TwoSlots();
        Swings();
        StunAndRepair();
        GrenadeBurst();
        ChaseLeader();
        GateLayouts();
        ServiceLanes();
        SlalomRuns();
        AirRings();
        Console.WriteLine("Driver bags, crate cooldowns, combat items, express lanes, slalom and air rings passed.");
    }

    static void DriverBags()
    {
        var sim = WalkingGrid();
        var reverse = new SimRace(Runway(), new[] { 5, 4, 3, 2, 1, 0 }, 48);
        int size = SimRace.Deck.Length;
        var draws = new int[6, size * 3];
        foreach (var k in sim.Karts)
        {
            int last = -1;
            for (int bag = 0; bag < 3; bag++)
            {
                int seen = 0;
                for (int i = 0; i < size; i++)
                {
                    sim.RollItem(k);
                    Check(k.Item != last && (seen & (1 << k.Item)) == 0, "Duplicate item in bag or across refill");
                    Check(k.Ready > sim.Time && k.Peppers == (k.Item == 9 ? 3 : 0), "Item stock or unlock time");
                    draws[k.Id, bag * size + i] = last = k.Item;
                    seen |= 1 << k.Item;
                }
                // Items 13–15 belong to roadside actors and cannot be drawn.
                const int original = (1 << 13) - 1;
                const int added = (1 << SimRace.Mallet) |
                    (1 << SimRace.Stun) | (1 << SimRace.Barrel) | (1 << SimRace.Mine);
                Check(seen == (original | added), "Bag must contain all 17 regular prizes without a Storm Chaser");
            }
        }
        // Interleave all six drivers in the opposite seating order.
        for (int i = 0; i < draws.GetLength(1); i++)
            foreach (var k in reverse.Karts)
            {
                reverse.RollItem(k);
                Check(k.Item == draws[k.Id, i], "Item order changed with seat or another driver's pickups");
            }
    }

    static void CrateClocks()
    {
        var sim = WalkingGrid(withCrate: true);
        var k = sim.Karts;
        var idle = new int[6];
        k[1].Item = SimRace.Stun;
        k[1].ReserveItem = 7;
        Warp(sim, k[0], 649.9f, -4);
        Warp(sim, k[1], 649.9f, 4);
        sim.Step(idle);
        Check(k[0].Item >= 0 && sim.CrateAge(0,0) == -180 && sim.CrateAvailable(0,2) &&
            k[1].Item == SimRace.Stun, "Packed slot consumed a box or empty slot missed one");
        Warp(sim, k[0], 30, 0, 0);
        Warp(sim, k[1], 62, 0, 0);
        Warp(sim, k[2], 649.9f, 4);
        sim.Step(idle);
        Check(k[2].Item >= 0 && sim.CrateAge(0,2) == -180, "Second column shared the first column's clock");
        Warp(sim, k[2], 94, 0, 0);
        for (int i = 0; i < 177; i++) sim.Step(idle);
        Warp(sim, k[3], 649.9f, -4);
        sim.Step(idle);
        Check(k[3].Item < 0 && sim.CrateAge(0,0) == -1, "Box returned before three seconds");
        Warp(sim, k[3], 649.9f, -4);
        sim.Step(idle);
        Check(k[3].Item >= 0 && sim.CrateAge(0,0) == -180 && sim.CrateAge(0,2) == -1 &&
            sim.CrateAvailable(0,1), "Another driver could not take the respawn on its first tick");
        sim.Step(idle);
        Check(sim.CrateAvailable(0,2) && !Trial(sim.Track).CrateAvailable(0,0), "Delayed respawn or active trial crate");
    }

    static void TwoSlots()
    {
        var sim = WalkingGrid(withCrate:true);
        var k = sim.Karts[0];
        var packet = new int[6];
        k.Item = 9; k.Peppers = 2;
        Warp(sim,k,649.9f,0);
        sim.Step(packet);
        int prize=k.ReserveItem;
        float ready=k.ReserveReady;
        Check(prize>=0 && k.Item==9 && k.Peppers==2 && ready>sim.Time,"Second box overwrote front stack");
        packet[0]=UseItem;
        sim.Step(packet);
        Check(k.Item==9 && k.Peppers==1 && k.ReserveItem==prize,"One pepper spent the whole stack");
        sim.Step(packet);
        Check(k.Item==prize && k.ReserveItem<0 && k.Ready==ready,"Promotion reset the second box timer");
        sim.Step(packet);
        Check(k.Item==prize && k.UsedItem==9,"Reserve fired before it finished rolling");
        k.StorePrize(SimRace.Mine,0,0,0,false);
        k.StorePrize(9,2,0,0,true);
        packet[0]=GrabCar|UseItem;
        sim.Step(packet);
        Check(k.Item==9 && k.Peppers==2 && k.ReserveItem<0 && sim.Items.Count==0 &&
            k.DroppedItem==SimRace.Mine && k.DroppedAt==sim.Time, "Drop activated a mine or consumed both slots");
        packet[0]=ToggleCar; sim.Step(packet);
        packet[0]=GrabCar; sim.Step(packet);
        Check(k.Running && k.Item==9,"On-foot grab discarded a prize");
        packet[0]=ToggleCar; sim.Step(packet);
        Check(!k.Running && k.Item==9,"Re-entry discarded a prize");
        packet[0]=GrabCar; sim.Step(packet);
        Check(k.Item<0 && k.Peppers==0 && k.ReserveItem<0,"Dropping the final stack left stale charges");
    }

    static void Swings()
    {
        SportsGear(SimRace.GolfClub, 24, 16, 6, 39);
        SportsGear(SimRace.HockeyStick, 17, 12, 7.4f, 21);
        SportsGear(SimRace.WireBat, 46, 30, 4.4f, 15);
        foreach (int type in new[] { SimRace.Mallet, SimRace.Slugger, SimRace.Hammer, SimRace.Zap })
        {
            var sim = WalkingGrid();
            var k = sim.Karts;
            if (type == SimRace.Mallet) k[0].Item = type;
            else
            {
                sim.Step(new[] { ToggleCar, type==SimRace.Zap ? ToggleCar : 0, 0, 0, 0, 0 });
                Warp(sim, k[0], 30, 0, 0);
                k[0].Find = type;
                k[0].Item = SimRace.Stun;
            }
            Warp(sim, k[1], 35.2f, 0, 0);
            Warp(sim, k[2], 31, 4, 0);
            Warp(sim, k[3], 26, 0, 0);
            Warp(sim, k[4], 30, -4, 0);
            k[4].Shield = sim.Time + 1;
            sim.Step(new[] { UseItem, 0, 0, 0, 0, 0 });
            Check(k[4].Health == 100 && k[0].Health == 100, "Swing hit shield or owner");
            if (type == SimRace.Mallet)
                Check(k[0].Item < 0 && k[1].Health == 62 && k[2].Health == 62 && k[3].Hull == 186,
                    "Kart mallet missed a side or rear target");
            else
            {
                Check(k[0].Item == SimRace.Stun && k[3].Health == 100, "On-foot swing consumed kart item or hit behind");
                Check(k[1].Health == (type == SimRace.Slugger ? 75 : type == SimRace.Zap ? 78 : 100) &&
                    k[2].Health == (type == SimRace.Hammer ? 62 : 100), "Wrong reach or arc for find " + type);
                if (type == SimRace.Zap) Check(k[1].StunnedUntil > sim.Time, "On-foot taser failed to stun");
            }
        }
    }

    static void SportsGear(int kind, int hp, int hull, float reach, int push)
    {
        var sim = WalkingGrid();
        var k = sim.Karts;
        sim.Step(new[] { ToggleCar, 0, ToggleCar, 0, 0, 0 });
        Warp(sim, k[0], 50, 0, 0);
        k[0].Find = kind;
        k[0].Item = SimRace.Mine;
        k[1].Armor = 10;
        Warp(sim, k[1], 50 + reach - .2f, 0, 0);
        Warp(sim, k[2], 51, 4, 0); // Only the stick's wide sweep reaches this runner.
        Warp(sim, k[3], 47, 0, 0);
        Warp(sim, k[4], 50 + reach + .3f, 3, 0);
        Warp(sim, k[5], 52, -1, 0);
        k[5].Shield = sim.Time + 1;
        bool sweep = kind == SimRace.HockeyStick;
        Check(SimRace.Melee(kind) && sim.BadgeTarget(k[0]) == k[sweep ? 2 : 1], "Melee preview " + kind);
        int[] fire = { 512 << 5, 0, 0, 0, 0, 0 };
        float before = k[1].Z;
        sim.Step(fire);
        Check(k[1].Health == 110-hp && k[1].Armor == 0 && k[1].Hull == SimKart.MaxHull-hull &&
            Math.Abs(k[1].Z-before-push*SimRace.Dt) < .01f, "Melee armor, hull or shove " + kind);
        Check(k[2].Health == (sweep ? 100-hp : 100) && k[2].Hull == SimKart.MaxHull &&
            k[3].Health == 100 && k[4].Health == 100 && k[5].Health == 100, "Swing extent " + kind);
        Check(k[0].Item == SimRace.Mine && k[0].ConfirmedAt == sim.Time && k[0].Find == kind &&
            sim.Rounds.Count == 0 && sim.Pulses.Count == 1 && sim.Pulses[0].Connected &&
            sim.Pulses[0].Weapon == kind, "Melee routed as gun " + kind);

        var covered = WalkingGrid();
        covered.Step(new[] { ToggleCar, 0, 0, 0, 0, 0 });
        var runner = covered.Karts[0];
        runner.Find = kind;
        Warp(covered, runner, 30, 0, 0);
        Warp(covered, covered.Karts[1], 34, 0, 0);
        covered.AddSolid(0, 32, 9, .1f, 0, -1, 8);
        covered.Step(fire);
        Check(covered.BadgeTarget(runner) == null && covered.Karts[1].Health == 100 &&
            runner.PulseTarget == -1 && runner.ConfirmedAt < 0 && !covered.Pulses[0].Connected, "Melee through a wall " + kind);

        var start = new SimRace(Runway(), new[] { 0, 1 });
        start.StartLeMans(new[] { kind, -1 }, null);
        for (int t = 0; t < 195; t++) start.Step(fire);
        Check(start.InSafeZone(start.Karts[0]) && start.Karts[0].PulseAt < 0 && start.Pulses.Count == 0,
            "Swung in safe zone " + kind);
    }

    static void StunAndRepair()
    {
        var sim = WalkingGrid();
        var k = sim.Karts;
        sim.Step(new[] { ToggleCar, ToggleCar, ToggleCar, ToggleCar, ToggleCar, 0 });
        Warp(sim, k[0], 30, 0, 0);
        Warp(sim, k[1], 36, 0, 0);
        Warp(sim, k[2], 42, 0, 0);
        Warp(sim, k[3], 46, 0, 0);
        Warp(sim, k[4], 25, 0, 0);
        k[1].Shield = sim.Time + 1;
        k[0].Find = SimRace.Zap;
        Check(sim.ArcTarget(k[0]) == k[2], "Taser lock ignored shield, facing or range order");
        sim.Step(new[] { UseItem, 0, 0, 0, 0, 0 });
        Check(k[2].Health == 78 && k[2].Hull == SimKart.MaxHull && k[2].StunnedUntil > sim.Time + 1 &&
            k[3].Health == 100, "Taser hit multiple targets or damaged an empty car");
        sim.AddSolid(0, 33, 9, .1f, 0, -1, 8);
        Check(sim.ArcTarget(k[0]) == null, "Taser locked through a wall or targeted a driver behind");
    }

    static void GrenadeBurst()
    {
        var sim = WalkingGrid();
        var k = sim.Karts;
        Warp(sim, k[1], 37, 0, 0);
        Warp(sim, k[2], 42, 0, 0);
        Warp(sim, k[3], 46, 0, 0);
        sim.AddSolid(0, 44, 9, .1f, 0, -1, 8);
        k[0].Item = SimRace.Stun;
        var idle = new int[6];
        sim.Step(new[] { UseItem, 0, 0, 0, 0, 0 });
        Check(sim.Items.Count == 1 && sim.Items[0].VY > 0, "Grenade failed to arc");
        for (int i = 0; i < 25; i++) sim.Step(idle);
        Check(sim.Items.Count == 0 && sim.Pulses.Count == 1 && sim.Pulses[0].Radius == SimRace.StunRadius &&
            k[1].Health == 86 && k[2].StunnedUntil > sim.Time && k[3].Health == 100 && k[0].Health == 100,
            "Proximity stun missed a rival or crossed cover or owner immunity");
        for (int i = 0; i < 60; i++) sim.Step(idle);
        Check(sim.Pulses.Count == 0, "Expired burst cue persisted");

        sim = WalkingGrid();
        sim.Karts[0].Item = SimRace.Stun;
        sim.Step(new[] { UseItem, 0, 0, 0, 0, 0 });
        for (int i = 0; i < 60; i++) sim.Step(idle);
        Check(sim.Items.Count == 0 && sim.Pulses.Count == 1 && sim.Pulses[0].Type == SimRace.Stun,
            "Grenade failed to detonate on an empty road");
    }

    static void ChaseLeader()
    {
        var idle = new int[6];
        foreach (bool defend in new[] { false, true })
        {
            var sim = WalkingGrid();
            var k = sim.Karts;
            sim.Step(idle);
            k[0].Item = SimRace.Chaser;
            sim.Step(new[] { UseItem, 0, 0, 0, 0, 0 });
            Check(sim.Items.Count == 1 && sim.Items[0].Target == 5, "Storm missed race leader");
            Warp(sim, k[2], 235, 0, 0);
            Warp(sim, k[3], 230, 0, 0);
            Warp(sim, k[4], 223, 0, 0);
            for (int i = 0; i < 155; i++) sim.Step(idle);
            Check(sim.Items[0].Target == 2, "Storm did not switch to new leader");
            if (defend)
            {
                k[2].Item = 6;
                sim.Step(new[] { 0, 0, UseItem, 0, 0, 0 });
            }
            for (int i = 0; i < 20; i++) sim.Step(idle);
            Check(sim.Items.Count == 0 && k[5].Health == 100, "Storm persisted or struck previous leader");
            if (defend) Check(k[2].Health == 100 && sim.Pulses.Count == 1 && sim.Pulses[0].Type==6, "Cowbell failed to stop the storm");
            else Check(k[2].Health == 58 && k[3].Hull == 174 && k[4].Health == 100 &&
                sim.Pulses.Count == 1 && sim.Pulses[0].Radius == SimRace.StormRadius, "Storm impact radius or damage");
        }
    }

    static void GateLayouts()
    {
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var sim = new SimRace(Track(id), new[] { 0 }, 23);
            var gates = sim.Gates;
            int step = 0, runs = 0;
            foreach (var g in gates)
            {
                Check(g.Distance > 0 && g.Distance < sim.Length && Math.Abs(g.Lane) < 7,
                    "Gate outside the road on course " + id);
                if (g.Kind != SimGate.Slalom) continue;
                Check(g.Step == step, "Broken gate sequence on course " + id);
                if (step == 0)
                {
                    runs++;
                    Check(!gates.Exists(other => other.Kind != SimGate.Slalom && other.Distance >= g.Distance &&
                        other.Distance <= g.Distance + 80), "Bonus gate interrupts a slalom on course " + id);
                }
                step = (step + 1) % 3;
            }
            Check(step == 0 && runs >= 3 && gates.Exists(g => g.Kind == SimGate.Air) &&
                gates.FindAll(g => g.Kind == SimGate.Express).Count == 2, "Missing gate stations on course " + id);
        }
    }

    static void ServiceLanes()
    {
        var track = Runway();
        track.CrossSlope = true;
        var sim = new SimRace(track, new[] { 0, 1, 2, 3, 4, 5 }, 48);
        var k = sim.Karts;
        var idle = new int[6];
        for (int tick = 0; tick < 180; tick++) sim.Step(idle);
        var gate = sim.Gates.Find(g => g.Kind == SimGate.Express);
        for (int i = 0; i < 3; i++)
        {
            sim.Hurt(k[i], 50, 150);
            Warp(sim, k[i], gate.Distance - .1f, (1 - i) * gate.Lane);
        }
        sim.Step(idle);
        Check(k[0].Boost > sim.Time + 1, "Express bonus missing");
        Check(k[1].Boost <= sim.Time && k[2].Boost <= sim.Time, "Express bonus in wrong lane");
        for(int i=0;i<3;i++) Check(k[i].Health==50 && k[i].Hull==70, "Drive-through repair still active");
        Warp(sim,k[0],gate.Distance-.1f,gate.Lane);
        float until=k[0].Boost;
        sim.Step(idle);
        Check(k[0].Boost==until,"Repeated express bonus");
    }

    static void SlalomRuns()
    {
        var track = Runway();
        track.CrossSlope = true;
        foreach (string mode in new[] { "clean", "miss", "skip", "reset" })
        {
            var sim = Trial(track);
            Check(!sim.Gates.Exists(g => g.Kind == SimGate.Express), "Time trial offered service lane");
            var k = sim.Karts[0];
            var run = sim.Gates.FindAll(g => g.Kind == SimGate.Slalom);
            for (int i = 0; i < 3; i++)
            {
                if (i == 1 && mode == "skip") continue;
                var g = run[i];
                Warp(sim, k, g.Distance - .1f, i == 1 && mode == "miss" ? -g.Lane : g.Lane);
                Step(sim, 1);
                if (i == 0 && mode == "reset")
                {
                    Step(sim, RecoverCar);
                    Check(k.NextGate == -1 && k.GateStreak == 0 && k.GateAt < 0, "Recovery kept the slalom alive");
                }
            }
            if (mode == "clean") Check(k.GateStreak == 3 && k.Boost > sim.Time + 2, "Clean slalom failed");
            else Check(k.GateStreak == 0 && k.Boost <= sim.Time, "Invalid slalom earned turbo after " + mode);
        }
    }

    static void AirRings()
    {
        var track = Runway();
        track.CrossSlope = true;
        track.Pads = new[] { new SimPad { D = 35, X = -2, Type = 1, Size = 7 } };
        foreach (bool trick in new[] { false, true })
        {
            var sim = Trial(track);
            var k = sim.Karts[0];
            var ring = sim.Gates.Find(g => g.Kind == SimGate.Air);
            Warp(sim, k, 34.9f, -2, 60);
            Step(sim, 1);
            Step(sim, trick ? 1 | 32 : 1);
            for (int i = 0; i < 60 && k.Distance < ring.Distance; i++) Step(sim, 1);
            Check(k.GateAt == sim.Time && k.Air > 0 && Math.Abs(k.Boost - sim.Time - (trick ? 1.65f : 1.07f)) < .01f,
                "Air ring failed to reward a " + (trick ? "trick" : "normal jump"));
        }
        var ground = Trial(track);
        Warp(ground, ground.Karts[0], 58.9f, -2);
        Step(ground, 1);
        Check(ground.Karts[0].GateAt < 0 && ground.Karts[0].Boost <= ground.Time, "Air ring paid out at ground level");
    }
}
