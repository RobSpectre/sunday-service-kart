using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static readonly int[] BadgeStock = { 6, 16, 5, 8 };

    static void FindLocations()
    {
        for (int id = 0; id < 12; id++)
        {
            var track = Track(id);
            Check(Trial(track).Finds.Length == 0, "Finds on a solo time trial");
            int inside = 0;
            var kinds = new int[4];
            for (int i = 0; i < 8; i++)
            {
                string where = "Course " + id + " find " + i;
                var sim = new SimRace(track, new[] {0,1,2,3,4,5}, 72);
                var packet = new int[6];
                for (int tick = 0; tick < 180; tick++) sim.Step(packet);
                Check(sim.Finds.Length == 8, where + " count");
                var f = sim.Finds[i];
                if (f.Indoor) inside++;
                kinds[f.Kind]++;
                Check(sim.DryLand(f.X, f.Z) && f.Distance > 0 && f.Distance < sim.Length, where + " placement");

                // A vehicle in the centre of the socket must leave the
                // pickup available for the driver approaching on foot.
                var parked = sim.Karts[1];
                Warp(sim, parked, f.Distance, f.Lane, 0);
                parked.Exploring = true;
                parked.Y = f.Y;
                sim.Step(packet);
                Check(!parked.Running && parked.Find < 0 && sim.NearestFind(parked) == null && f.Ready <= sim.Time, where + " accepted a kart");

                // Park at the edge of the pavement, dismount, face outwards
                // and actually walk across the shoulder and into the opening.
                var k = sim.Karts[0];
                Warp(sim, k, f.Distance, Math.Sign(f.Lane) * (SimRace.Pavement - 1), 0);
                packet[0] = ToggleCar;
                sim.Step(packet);
                Check(k.Walking && k.Find == -1, where + " parking");
                Check(sim.NearestFind(k) == f, where + " missing pickup guide");
                f.Ready = sim.Time + 1;
                Check(sim.NearestFind(k) != null && sim.NearestFind(k) != f, where + " pointed at empty spot");
                f.Ready = sim.Time;
                k.Motion = k.Heading = f.Yaw + (float)Math.PI;
                packet[0] = 1;
                for (int tick = 0; tick < 125 && k.Find < 0; tick++) sim.Step(packet);
                Check(k.Walking && k.Exploring && k.Find == f.Kind && k.FoundAt == sim.Time,
                    where + " inaccessible from the road");
                Check(sim.NearestFind(k) == null, where + " marker hid collected item");
                Check(k.Uses == BadgeStock[f.Kind] && f.Ready == sim.Time + 16, where + " award");
                // Eight paths to caches actually walk over a fork. These
                // acquire the fork's station, still within the walk's length.
                float allowed = k.Cut < 0 ? 1 : Math.Min(12, k.Travel + 1);
                Check(!k.MissedGate && Math.Abs(k.RaceDistance - f.Distance) < allowed,
                    where + " gave free course progress");
                if (id == 0 && i == 0)
                {
                    // Remain in the socket and test both sides of its timer.
                    float first = k.FoundAt;
                    k.Speed = 0;
                    packet[0] = 0;
                    for (int tick = 0; tick < 959; tick++) sim.Step(packet);
                    Check(k.FoundAt == first, "Pickup respawned early");
                    sim.Step(packet);
                    Check(k.FoundAt == sim.Time && f.Ready == sim.Time + 16, "Pickup failed to respawn");
                }
            }
            var grid = new SimRace(track, new[] {0}, 72);
            Step(grid, 0, 181);
            Step(grid, ToggleCar);
            var walker = grid.Karts[0];
            var nearest = grid.NearestFind(walker);
            Check(nearest != null, "Missing guidance at grid " + id);
            if (id == 0)
                Check(nearest == grid.Finds[0] && nearest.Distance == 70 && nearest.Lane == 25,
                    "Sharon starting grid points to wrong barn");
            foreach (var site in grid.Finds) site.Ready = grid.Time + 1;
            Check(grid.NearestFind(walker) == null, "No active site at grid " + id);
            Check(inside == 6 && Array.TrueForAll(kinds, n => n == 2), "Unbalanced hideouts on " + id);
        }
    }

    static void BadgeReplay(int kind)
    {
        // The two machines have distinct seats and objects. Feed identical
        // packed events, then clear each one for the second simulation tick.
        var a = WalkingGrid();
        var b = WalkingGrid();
        var packet = new int[6];
        Action<int,int> tick = (player, rival) =>
        {
            packet[0] = player; packet[1] = rival;
            a.Step(packet); b.Step(packet);
            for (int i = 0; i < 2; i++)
            {
                var x = a.Karts[i]; var y = b.Karts[i];
                Check(x.Find == y.Find && x.Uses == y.Uses && x.Damage == y.Damage &&
                    x.PulseAt == y.PulseAt && x.PulseTarget == y.PulseTarget && x.TaggedAt == y.TaggedAt &&
                    x.Walking == y.Walking && x.TossedAt == y.TossedAt && x.X == y.X && x.Z == y.Z,
                    "Badge replay diverged on " + kind + " at " + a.Tick);
            }
        };
        tick(ToggleCar, 0);
        var runner = a.Karts[0];
        var rider = a.Karts[1];
        foreach (var race in new[]{a,b})
        {
            var k = race.Karts[0];
            k.Find = kind;
            k.Uses = BadgeStock[kind];
            race.Karts[1].Shield = race.Time + .4f;
        }
        const int Pulse = 64 << 5;
        tick(Pulse, 0);
        Check(rider.Damage == 0 && (kind == 0 || runner.Uses == BadgeStock[kind]), "Shield ignored");
        for (int n = 0; n < 60; n++) tick(0, 0);
        int marks = new[] {0,1,3,2}[kind];
        Check(a.BadgeTarget(runner) == rider, "Rival missing from badge preview");
        if (kind == 0)
        {
            tick(Pulse, 0);
            Check(runner.Uses == BadgeStock[0]-2 && rider.Damage == 0 && rider.TaggedAt < 0 &&
                !rider.Walking && runner.PulseAt == a.Time, "Dud affected a rival");
            for (int i = 2; i < BadgeStock[0]; i++)
            {
                for (int n = 0; n < 30; n++) tick(0, 0);
                tick(Pulse, 0);
            }
            Check(runner.Find < 0 && runner.Uses == 0 && rider.Damage == 0, "Spent badge retained");
            return;
        }
        for (int total = marks; total <= SimRace.EjectAt; total += marks)
        {
            int before = runner.Uses;
            tick(Pulse, 0);
            Check(runner.PulseType == kind && runner.PulseTarget == 1 && rider.TaggedAt == a.Time &&
                runner.Uses == before - 1 && runner.PulseAt == a.Time, "Pulse feedback missing");
            if (total == SimRace.EjectAt) break;
            Check(rider.Damage == total && !rider.Running, "Wrong damage meter or premature ejection");
            tick(0, 0);
            tick(Pulse, 0);
            Check(rider.Damage == total && runner.Uses == before - 1, "Ignored pulse cooldown");
            for (int n = 0; n < 57; n++) tick(0, 0);
        }
        Check(rider.Walking && rider.Damage == 0 && rider.TossedAt == a.Time &&
            rider.Parked.Vehicle == 1 && !a.CanRemount(rider), "Missing ejection and parked kart");
        for (int n = 0; n < 59; n++) tick(0, 0);
        Check(!a.CanRemount(rider), "Reboarded in the air");
        tick(0, 0);
        Check(a.CanRemount(rider), "Could not reach ejected kart");
        tick(ToggleCar, ToggleCar);
        Check(!rider.Running && rider.Vehicle == 1 && !runner.Running && runner.Find == -1 &&
            runner.Uses == 0, "Reboarding kept badge or lost kart");
    }

    static void KeepRival()
    {
        var sim = WalkingGrid();
        var k = sim.Karts[0];
        var first = sim.Karts[1];
        var passing = sim.Karts[2];
        var keys = new int[6];
        keys[0] = ToggleCar;
        sim.Step(keys);
        k.Find = 1; k.Uses = 10;
        keys[0] = 64 << 5;
        sim.Step(keys);
        Check(k.PulseTarget == 1 && first.Damage == 1, "Unclear initial selection");
        Warp(sim, passing, k.Distance+12, k.Lane, 0);
        for (int i = 0; i < 8; i++) sim.Step(keys);
        Check(first.Damage == 2 && passing.Damage == 0, "Closer racer intercepted combo");
        Warp(sim, first, k.Distance-1, k.Lane, 0);
        for (int i = 0; i < 8; i++) sim.Step(keys);
        Check(passing.Damage == 1, "Selection stuck behind player");
        passing.Damage = SimRace.EjectAt-1;
        keys[2] = -1;
        for (int i = 0; i < 8; i++) sim.Step(keys);
        Check(passing.CPU && passing.Walking && passing.ReturnAt > sim.Time, "CPU not ejected");
        keys[0] = 0;
        for (int i = 0; i < 310; i++) sim.Step(keys);
        Check(!passing.Running && passing.Parked == null, "CPU stranded by ejection");
    }

    static void StickAim()
    {
        int centre = SimRace.PackAim(0,0), fire = 64 << 5;
        Check((centre >> 23)==0x88 && (SimRace.PackAim(1,1)>>23)==255 &&
            (SimRace.PackAim(-1,-1)>>23)==17, "Aim packing");
        var sim = WalkingGrid();
        var keys = new int[6];
        var player = sim.Karts[0];
        var rival = sim.Karts[1];
        keys[0] = ToggleCar;
        sim.Step(keys);
        player.Find = 1;
        player.Uses = 16;
        keys[0] = centre;
        sim.Step(keys);
        Check(player.PadAiming && sim.BadgeTarget(player)==rival,"No centred reticle");
        keys[0] = centre | fire;
        sim.Step(keys);
        Check(player.Uses==15 && player.PulseTarget==1 && rival.Damage==1 && !player.ChargingJump, "Trigger mapped to hop");
        keys[0] = SimRace.PackAim(1,1);
        for (int i=0;i<9;i++) sim.Step(keys);
        var right = sim.AimPoint(player);
        Check(sim.BadgeTarget(player)==null && right.X>player.X+12 && right.Y>player.Y+7,"Right stick stuck on previous rival");
        keys[0] = centre | fire;
        sim.Step(keys);
        Check(player.Uses==14 && player.PulseTarget==-1 && rival.Damage==1 && player.PulseEnd.Y==right.Y,
            "Free pulse retargeted unrelated kart");
        float angle=player.Heading, height=player.AimPitch;
        float x=player.X;
        keys[0] = centre | 4;
        for (int i=0;i<16;i++) sim.Step(keys);
        Check(player.X<x-2 && Math.Abs(angle-player.Heading)<.0001f && height==player.AimPitch,
            "Strafing turned the view");
        keys[0]=SimRace.PackAim(-1,-1);
        for (int i=0;i<9;i++)sim.Step(keys);
        Check(Math.Abs(player.Heading)<.001f && Math.Abs(player.AimPitch)<.001f,"Aim cannot reverse");
        keys[0]=RecoverCar;
        sim.Step(keys);
        Check(!player.PadAiming && !player.Running && player.Find<0,"Aim left active in kart");
        // A held trigger can arrive in the same packet as R3, and again
        // while a remote seat is waiting to see the remount.
        sim=WalkingGrid();
        player=sim.Karts[0];
        player.Item=3;
        player.Ready=0;
        keys[0]=ToggleCar;
        sim.Step(keys);
        player.Find=1;
        player.Uses=16;
        keys[0]=centre | fire | ToggleCar;
        sim.Step(keys);
        Check(!player.Running && player.Item==3,"Remount spent saved kart item");
        keys[0]=centre | fire;
        sim.Step(keys);
        Check(player.Item==3,"Late on-foot input spent saved kart item");
        keys[0]=fire;
        sim.Step(keys);
        Check(player.Item<0,"Kart item stayed locked after remount");
        Console.WriteLine("Packed right-stick aim, reticle, strafe, pulse hit and miss, recover and remount passed.");
    }

    static void Finds()
    {
        FindLocations();
        KeepRival();
        StickAim();
        for (int i = 0; i < 4; i++) BadgeReplay(i);
        Console.WriteLine("96 walk-in pickups, cooldowns, badge replays, ejection and reboarding passed.");
    }
}
