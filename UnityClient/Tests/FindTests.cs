using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void FindLocations()
    {
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var track = Track(id);
            Check(Trial(track).Finds.Length == 0, "Finds on a solo time trial");
            int inside = 0;
            var kinds = new int[SimRace.FindNames.Length];
            for (int i = 0; i < 30; i++)
            {
                string where = "Course " + id + " find " + i;
                var sim = new SimRace(track, new[] {0,1,2,3,4,5}, 72);
                var packet = new int[6];
                for (int tick = 0; tick < 180; tick++) sim.Step(packet);
                Check(sim.Finds.Length == 30, where + " count");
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
                Check(f.Ready == sim.Time + 16, where + " award");
                Check(!k.MissedGate && k.Cut < 0 && Math.Abs(k.RaceDistance - f.Distance) < 2,
                    where + " gave free course progress");
                if (id == 0 && i == 0)
                {
                    // Remain in the socket and test both sides of its timer.
                    float first = k.FoundAt;
                    k.Speed = 0;
                    packet[0] = 0;
                    for (int tick = 0; tick < 959; tick++) sim.Step(packet);
                    Check(k.FoundAt == first && f.Ready > sim.Time, "Pickup respawned early");
                    k.Find = (f.Kind + 1) % kinds.Length;
                    sim.Step(packet);
                    Check(k.FoundAt == first && k.Find != f.Kind && f.Ready <= sim.Time,
                        "Respawn changed a stationary player's badge");
                    k.X = f.X + 3 * (float)Math.Sin(f.Yaw);
                    k.Z = f.Z + 3 * (float)Math.Cos(f.Yaw);
                    sim.Step(packet);
                    k.X = f.X; k.Z = f.Z;
                    sim.Step(packet);
                    Check(k.Find == f.Kind && f.Ready == sim.Time + 16 && k.FoundAt == sim.Time,
                        "Walking back in failed to swap badges");
                }
            }
            var grid = new SimRace(track, new[] {0}, 72);
            Step(grid, 0, 181);
            Step(grid, ToggleCar);
            var walker = grid.Karts[0];
            var nearest = grid.NearestFind(walker);
            Check(nearest != null && nearest.Kind != 0 &&
                Math.Pow(nearest.X-walker.X,2) + Math.Pow(nearest.Z-walker.Z,2) < 105*105,
                "Missing pickup at grid " + id);
            if (id == 0)
                Check(nearest == grid.Finds[0] && nearest.Distance == 70 && nearest.Lane == 25,
                    "Sharon starting grid points to wrong barn");
            foreach (var site in grid.Finds) site.Ready = grid.Time + 1;
            Check(grid.NearestFind(walker) == null, "No active site at grid " + id);
            Check(inside >= 15 && string.Join(",",kinds)=="2,4,4,4,2,2,2,2,2,2,2,2", "Unbalanced hideouts on " + id);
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
                Check(x.Find == y.Find && x.Damage == y.Damage &&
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
            race.Karts[1].Shield = race.Time + .4f;
        }
        const int Pulse = 64 << 5;
        tick(Pulse, 0);
        Check(rider.Damage == 0 && runner.PulseTarget == -1 && runner.PulseAt == a.Time, "Shield ignored");
        for (int n = 0; n < 60; n++) tick(0, 0);
        int marks = new[] {0,1,3,2,6}[kind];
        Check(a.BadgeTarget(runner) == rider, "Rival missing from badge preview");
        if (kind == 0)
        {
            tick(Pulse, 0);
            Check(runner.Find == kind && rider.Damage == 0 && rider.TaggedAt < 0 &&
                !rider.Walking && runner.PulseAt == a.Time, "Dud affected a rival");
            return;
        }
        for (int total = marks; total <= SimRace.EjectAt; total += marks)
        {
            tick(Pulse, 0);
            Check(runner.PulseType == kind && runner.PulseTarget == 1 && rider.TaggedAt == a.Time &&
                runner.Find == kind && runner.PulseAt == a.Time, "Pulse feedback missing");
            if (total == SimRace.EjectAt) break;
            Check(rider.Damage == total && !rider.Running, "Wrong damage meter or premature ejection");
            float before = runner.PulseAt;
            tick(0, 0);
            tick(Pulse, 0);
            Check(rider.Damage == total && runner.PulseAt == before, "Ignored pulse cooldown");
            for (int n = 0; n < 57; n++) tick(0, 0);
        }
        Check(rider.Walking && rider.Damage == 0 && rider.TossedAt == a.Time &&
            rider.Parked.Vehicle == 1 && !a.CanRemount(rider), "Missing ejection and parked kart");
        for (int n = 0; n < 59; n++) tick(0, 0);
        Check(!a.CanRemount(rider), "Reboarded in the air");
        tick(0, 0);
        Check(a.CanRemount(rider), "Could not reach ejected kart");
        tick(ToggleCar, ToggleCar);
        Check(!rider.Running && rider.Vehicle == 1 && !runner.Running && runner.Find == -1,
            "Reboarding left a badge active or lost the kart");
        tick(0, 0);
        tick(ToggleCar, 0);
        Check(runner.Running && runner.Find == kind, "Dismount lost the stored badge");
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
        k.Find = 1;
        keys[0] = 64 << 5;
        sim.Step(keys);
        Check(k.PulseTarget == 1 && first.Damage == 1, "Unclear initial selection");
        Warp(sim, passing, k.Distance+12, k.Lane, 0);
        for (int i = 0; i < 4; i++) sim.Step(keys);
        Check(first.Damage == 2 && passing.Damage == 0, "Closer racer intercepted combo");
        Warp(sim, first, k.Distance-1, k.Lane, 0);
        for (int i = 0; i < 4; i++) sim.Step(keys);
        Check(passing.Damage == 1, "Selection stuck behind player");
        passing.Damage = SimRace.EjectAt-1;
        keys[2] = -1;
        for (int i = 0; i < 4; i++) sim.Step(keys);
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
        keys[0] = centre;
        sim.Step(keys);
        Check(player.PadAiming && sim.BadgeTarget(player)==rival,"No centred reticle");
        keys[0] = centre | fire;
        sim.Step(keys);
        Check(player.Find==1 && player.PulseTarget==1 && rival.Damage==1 && !player.ChargingJump, "Trigger mapped to hop");
        keys[0] = SimRace.PackAim(1,1);
        for (int i=0;i<9;i++) sim.Step(keys);
        var right = sim.AimPoint(player);
        Check(sim.BadgeTarget(player)==null && right.X>player.X+12 && right.Y>player.Y+7,"Right stick stuck on previous rival");
        keys[0] = centre | fire;
        sim.Step(keys);
        Check(player.Find==1 && player.PulseTarget==-1 && rival.Damage==1 && player.PulseEnd.Y==right.Y,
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

    static void UnlimitedBadges()
    {
        // Fire off into open space on both inputs, far beyond the old stock.
        // Lack of a rival used to prevent keyboard pulses from starting.
        var sim = WalkingGrid();
        var packet = new int[6];
        packet[0] = ToggleCar;
        sim.Step(packet);
        var player = sim.Karts[0];
        player.Heading = player.Motion = (float)Math.PI;
        for (int kind=0; kind<SimRace.FindNames.Length; kind++)
        {
            player.Find=kind;
            foreach (var aim in new[]{0,SimRace.PackAim(0,0)})
            {
                packet[0] = aim | (512 << 5);
                int count=0;
                for(int i=0; i<1210; i++)
                {
                    sim.Step(packet);
                    if(player.PulseAt==sim.Time) count++;
                }
                Check(count>=new[]{134,302,67,403,20,34,22,11,23,31,75,25}[kind] && player.Find==kind && player.PulseTarget<0 &&
                    sim.Time-player.PulseAt<(kind == SimRace.Zap ? 1.75f : 1f),"Sustained use expired for badge " + kind);
            }
        }
    }

    static void BadgeCover()
    {
        foreach (int aim in new[] { 0, SimRace.PackAim(0,0) })
        {
            var sim = WalkingGrid();
            var packet = new int[6];
            packet[0] = ToggleCar;
            sim.Step(packet);
            var player = sim.Karts[0];
            var rival = sim.Karts[1];
            player.Find = 1;
            packet[0] = aim;
            sim.Step(packet);
            Check(sim.BadgeTarget(player) == rival, "No preview on the open straight");
            sim.AddSolid(0, 44, 6, .75f, 0, -1, 4);
            packet[0] |= 64 << 5;
            sim.Step(packet);
            Check(player.PulseAt == sim.Time && sim.BadgeTarget(player) == null &&
                player.PulseTarget < 0 && Math.Abs(player.PulseEnd.Z - 43.25f) < .02f &&
                rival.Damage == 0, "Solid cover failed to block the reticle or pulse");
        }
    }

    static void Finds()
    {
        FindLocations();
        UnlimitedBadges();
        BadgeCover();
        KeepRival();
        StickAim();
        for (int i = 0; i <= SimRace.RPG; i++) BadgeReplay(i);
        Console.WriteLine($"{30*SimRace.CourseCount} accessible pickups, respawn, swapping, unlimited badges, ejection and reboarding passed.");
    }
}
