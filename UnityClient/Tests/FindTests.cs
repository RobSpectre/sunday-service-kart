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
            for (int i = 0; i < 36; i++)
            {
                string where = "Course " + id + " find " + i;
                var sim = new SimRace(track, new[] {0,1,2,3,4,5}, 72);
                var packet = new int[6];
                for (int tick = 0; tick < 180; tick++) sim.Step(packet);
                Check(sim.Finds.Length == 36, where + " count " + sim.Finds.Length);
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
            Check(inside >= 15 && kinds[0]==2 && kinds[1]+kinds[2]+kinds[3]==8, "Unbalanced hideouts on " + id);
            for(int n=SimRace.RPG;n<kinds.Length;n++)
            {
                int expected = n>=SimRace.Spikes || (n>=SimRace.Slugger && n<=SimRace.Zap) ? 1 :
                    n>=SimRace.Cannon ? 0 : 2;
                Check(kinds[n]==expected,"Pickup count for "+n+" on "+id);
            }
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
            Check(runner.PulseType == kind && runner.PulseTarget == -1 &&
                runner.Find == kind && runner.PulseAt == a.Time && runner.ConfirmedAt < a.Time,
                "Pulse feedback or travel time missing");
            float before = runner.PulseAt;
            int shot = a.Tick;
            for (int n = 1; n <= 50 && rider.Damage < total && !rider.Running; n++)
            {
                tick(n == 2 ? Pulse : 0, 0);
                Check(runner.PulseAt == before, "Ignored pulse cooldown");
            }
            Check(runner.PulseTarget == 1 && rider.TaggedAt == a.Time && runner.ConfirmedAt == a.Time,
                "Missing projectile impact for " + kind);
            if (total == SimRace.EjectAt) break;
            Check(rider.Damage == total && !rider.Running, "Wrong damage meter or premature ejection");
            while (a.Tick < shot+59) tick(0, 0);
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

    static void Ballistics()
    {
        ShopGuns();
        LeverAndPlasma();
        ImpactFeedback();
        int fire = 64 << 5, aim = SimRace.PackAim(0,0);
        var sim = WalkingGrid();
        var k = sim.Karts[0];
        var first = sim.Karts[1];
        var passing = sim.Karts[2];
        var keys = new int[6];
        keys[0] = ToggleCar;
        sim.Step(keys);
        k.Find = 1;
        keys[0] = fire;
        sim.Step(keys);
        Check(k.PulseTarget == -1 && first.Damage == 0 && sim.Rounds.Count==1, "Instant bullet");
        Warp(sim, passing, k.Distance+12, k.Lane, 0);
        keys[0] = 0;
        for(int i=0;i<10;i++)sim.Step(keys);
        Check(first.Damage == 0 && passing.Damage == 1, "Crossing car failed to intercept");
        passing.Damage = SimRace.EjectAt-1;
        keys[2] = -1;
        keys[0] = fire;
        sim.Step(keys);
        keys[0] = 0;
        for (int i = 0; i < 5; i++) sim.Step(keys);
        Check(passing.CPU && passing.Walking && passing.ReturnAt > sim.Time, "CPU not ejected");
        for (int i = 0; i < 310; i++) sim.Step(keys);
        Check(!passing.Running && passing.Parked == null, "CPU stranded by ejection");

        foreach (int input in new[] { aim, aim | SimRace.MouseAimBit })
        {
            sim = WalkingGrid();
            k=sim.Karts[0]; first=sim.Karts[1];
            keys = new int[6]; keys[0]=ToggleCar;
            sim.Step(keys);
            k.Find = SimRace.Gatling;
            Warp(sim,first,62,k.Lane,38);
            first.Heading = first.Motion = (float)Math.PI/2;
            keys[0]=input|fire;
            sim.Step(keys);
            bool pad=input==aim;
            Check((k.PulseEnd.X>k.X+1)==pad, "Aim assistance on wrong device");
            keys[0]=input;
            for(int i=0;i<8;i++)sim.Step(keys);
            Check(first.Damage==(pad?1:0), "Wrong lead on moving target");
        }

        sim=WalkingGrid();
        k=sim.Karts[0]; first=sim.Karts[1];
        keys[0]=ToggleCar;
        sim.Step(keys);
        k.Find=SimRace.Sniper;
        keys[0]=aim|fire;
        sim.Step(keys);
        k.Find=SimRace.Gatling;
        keys[0]=0;
        sim.Step(keys);
        var firstShot=sim.Rounds[0];
        Check(firstShot.Ended==0 && firstShot.Kind==SimRace.Sniper && firstShot.At.Z>39,
            "In-flight loadout swap altered round");
        sim.AddSolid(0,55,6,.05f,0,-1,4);
        for(int i=0;i<5;i++)sim.Step(keys);
        var stopped=sim.Rounds[0];
        Check(stopped.Contact && !stopped.Hit && stopped.VY<firstShot.VY && stopped.At.Z<55 &&
            first.Damage==0, "A thin wall failed to stop a falling round");
        k.Find=2;
        for(int i=0;i<20;i++)sim.Step(keys);
        keys[0]=aim|fire;
        sim.Step(keys);
        Check(sim.Rounds.Count==3 && sim.Rounds[0].VX!=sim.Rounds[1].VX,
            "Shotgun pellets have no spread");
        LongShots();
        ControllerLock();
        Console.WriteLine("Ballistic travel, drop, cover, moving targets, pad lead and shotgun spread passed.");
    }

    static SimRace ShootingLane(int gun)
    {
        var sim = WalkingGrid();
        var keys = new int[6];
        keys[0]=ToggleCar;
        sim.Step(keys);
        // Keep crossing traffic off the measured straight.
        foreach(var actor in sim.Actors) actor.Home=actor.Distance=1750;
        Warp(sim,sim.Karts[0],50,-6,0);
        sim.Karts[0].Find=gun;
        for (int i=2;i<6;i++) Warp(sim,sim.Karts[i],-15*i,0,0);
        return sim;
    }

    static void ShopGuns()
    {
        const int Fire=512<<5;
        var keys=new int[6];
        int aim=SimRace.PackAim(0,0);
        var grid=new SimRace(Runway(),new[]{0,1,2,3,4,5});
        grid.StartLeMans(null,null);
        grid.EquipGrid(new[]{8,9,0,0,0,0});
        keys[0]=keys[1]=aim|Fire;
        for(int i=0;i<200;i++) grid.Step(keys);
        Check(grid.Karts[0].Find==SimRace.Cannon && grid.Karts[1].Find==SimRace.Carbine &&
            grid.Karts[0].PulseAt<0 && grid.Karts[1].PulseAt<0 && grid.Rounds.Count==0,
            "Shop guns not equipped or fired inside the safe grid");
        var runner=grid.Karts[1];
        Warp(grid,runner,40,-4,0);
        grid.Step(keys);
        Check(grid.Rounds.Count==1,"Carbine failed to start after leaving safe zone");
        Warp(grid,runner,25,-4,0);
        keys[0]=keys[1]=aim;
        grid.Step(keys);
        Warp(grid,runner,40,-4,0);
        for(int i=0;i<7;i++)grid.Step(keys);
        Check(grid.Rounds.Count==1,"Carbine resumed an interrupted burst after leaving the safe zone");
        keys[1]=0;
        foreach(int gun in new[]{SimRace.Cannon,SimRace.Carbine})
        {
            var race=ShootingLane(gun);
            var driver=race.Karts[0];
            var victim=race.Karts[1];
            Warp(race,victim,80,driver.Lane,0);
            // One tap releases a single heavy round or a timed three-shot burst.
            for(int i=0;i<18;i++)
            {
                keys[0]=aim|(i==0?Fire:0);
                race.Step(keys);
                bool expected=i==0 || (gun==SimRace.Carbine && (i==3 || i==6));
                Check((driver.PulseAt==race.Time)==expected,"Bad tap cadence for "+gun+" at "+i);
            }
            Check(victim.Damage==(gun==SimRace.Cannon?4:3),"Wrong shot strength for "+gun);
            race=ShootingLane(gun);
            driver=race.Karts[0];
            Warp(race,race.Karts[1],80,driver.Lane,0);
            race.AddSolid(driver.X,68,4,.3f,0,-1,5);
            keys[0]=aim|Fire;
            for(int i=0;i<50;i++)
            {
                race.Step(keys);
                bool expected=gun==SimRace.Cannon ? i%42==0 : i%21<=6 && i%3==0;
                Check((driver.PulseAt==race.Time)==expected,"Bad repeat cadence for "+gun+" at "+i);
            }
            Check(race.Karts[1].Damage==0 && driver.ConfirmedAt<0,"Shop gun ignored cover");
        }
        var swapped=ShootingLane(SimRace.Carbine);
        keys[0]=aim|Fire;
        swapped.Step(keys);
        swapped.Karts[0].Find=SimRace.Cannon;
        keys[0]=aim;
        for(int i=0;i<8;i++)swapped.Step(keys);
        Check(swapped.Rounds.Count==1 && swapped.Rounds[0].Kind==SimRace.Carbine,
            "Swapping weapons continued or converted a burst");
        Console.WriteLine("Hand cannon and burst carbine safe starts, taps, cadence, swaps, damage and cover passed.");
    }

    static void LeverAndPlasma()
    {
        int aim=SimRace.PackAim(0,0);
        int[] keys=new int[6];
        foreach(int tool in new[]{SimRace.Portal,SimRace.Spikes})
        {
            var lane=ShootingLane(tool);
            var runner=lane.Karts[0];
            Warp(lane,lane.Karts[1],runner.Distance+1.8f,runner.Lane,0);
            keys[0]=aim|(512<<5);
            lane.Step(keys);
            Check(lane.BadgeTarget(runner)==null && lane.Rounds.Count==0 && lane.Pulses.Count==0 &&
                runner.PulseType==tool, "Road tool locked a driver or triggered a vehicle item");
        }
        foreach(bool covered in new[]{false,true})
        {
            var sim=ShootingLane(SimRace.Lever);
            var k=sim.Karts[0];
            // Two bodies inside one sweep. Reverse the seat order so that
            // the first hit is determined by distance within the tick.
            Warp(sim,sim.Karts[2],72,-6,0);
            Warp(sim,sim.Karts[1],78,-6,0);
            Warp(sim,sim.Karts[3],86,-6,0);
            if(covered)sim.AddSolid(-6,75,4,.1f,0,-1,5);
            keys[0]=aim|(512<<5);
            sim.Step(keys);
            Check(sim.Rounds.Count==1 && sim.Rounds[0].Kind==SimRace.Lever && sim.Pulses.Count==0,
                "Lever shot confused with kart mallet");
            keys[0]=aim;
            for(int i=0;i<6;i++)sim.Step(keys);
            Check(sim.Karts[2].Damage==4 && sim.Karts[1].Damage==(covered?0:2) && sim.Karts[3].Damage==0,
                "Lever penetration order, cover or two-target cap");

            sim=ShootingLane(SimRace.Plasma);
            k=sim.Karts[0];
            Warp(sim,k,50,-4,0);
            Warp(sim,sim.Karts[1],80,-4,0);
            Warp(sim,sim.Karts[2],80,-.8f,0);
            Warp(sim,sim.Karts[3],80,3,0);
            if(covered)sim.AddSolid(-2.4f,79,.1f,4,0,-1,5);
            keys[0]=aim|(512<<5);
            sim.Step(keys);
            Check(sim.Rounds.Count==1 && sim.Rounds[0].Kind==SimRace.Plasma && sim.Pulses.Count==0,
                "Plasma shot confused with kart stun");
            float vy=sim.Rounds[0].VY;
            keys[0]=aim;
            for(int i=0;i<16;i++)sim.Step(keys);
            Check(sim.Rounds[0].VY==vy && k.ConfirmedAt<0,"Plasma orb dropped or hit instantly");
            for(int i=0;i<9;i++)sim.Step(keys);
            Check(sim.Karts[1].Damage==3 && sim.Karts[2].Damage==(covered?0:1) &&
                sim.Karts[3].Damage==0 && k.Health==100, "Plasma splash, cover or direct damage");
        }
        Console.WriteLine("Lever piercing, plasma travel, direct damage, splash and solid cover passed.");
    }

    static void ImpactFeedback()
    {
        var sim=ShootingLane(2);
        var shooter=sim.Karts[0];
        var target=sim.Karts[1];
        Warp(sim,target,shooter.Distance+12,shooter.Lane,0);
        target.Armor=16;
        int[] keys={SimRace.PackAim(0,0),0,0,0,0,0};
        int seen=sim.Tick;
        for(int volley=0;volley<2;volley++)
        {
            keys[0]|=512<<5;
            sim.Step(keys);
            Check(shooter.FeedbackSince(seen)==0,"Trigger pull reported a hit before contact");
            keys[0]=SimRace.PackAim(0,0);
            for(int t=0;t<SimRace.Beat(2);t++)sim.Step(keys);
            Check(shooter.FeedbackSince(seen)==volley+2,"Pellets masked armor break or ejection");
            seen=sim.Tick;
            Check(shooter.FeedbackSince(seen)==0,"Replayed stale confirmation");
        }
        Check(shooter.EjectedDriver && target.Running,"No ejection signal");
    }

    static void LongShots()
    {
        int[] weapons = { 1, 2, 3, SimRace.RPG, SimRace.Gatling, SimRace.Sniper, SimRace.Cannon, SimRace.Carbine,
            SimRace.Lever, SimRace.Plasma };
        float[] distances = { 120, 75, 245, 135, 155, 490, 225, 305, 410, 155 };
        int aim=SimRace.PackAim(0,0), fire=512<<5;
        var keys=new int[6];
        for(int i=0;i<weapons.Length;i++)
        {
            var sim=ShootingLane(weapons[i]);
            var k=sim.Karts[0];
            var rival=sim.Karts[1];
            Warp(sim,rival,k.Distance+SimRace.Reach(k.Find)+3,k.Lane,0);
            keys[0]=aim;
            sim.Step(keys);
            Check(sim.BadgeTarget(k)==null,"Lock beyond range "+k.Find);
            Warp(sim,rival,k.Distance+distances[i],k.Lane,0);
            keys[0]=aim|fire;
            sim.Step(keys);
            Check(sim.BadgeTarget(k)==rival && k.ConfirmedAt<0,"No long shot "+k.Find);
            keys[0]=aim;
            for(int tick=0;tick<160 && k.ConfirmedAt<0;tick++) sim.Step(keys);
            Check(k.ConfirmedAt==sim.Time && k.PulseTarget==rival.Seat,"Long shot missed "+k.Find);
            for(int j=1;j<SimRace.TrailTicks;j++) sim.Step(keys);
            Check(sim.Rounds.Count>0,"Impact disappeared before tracer faded");
        }
        foreach(float heading in new[]{0f, (float)Math.PI, .37f})
        {
            var sim=ShootingLane(SimRace.Sniper);
            var k=sim.Karts[0];
            var rival=sim.Karts[1];
            Warp(sim,rival,k.Distance+410,k.Lane,rival.TopSpeed);
            rival.Heading=rival.Motion=heading;
            float startZ=rival.Z, speed=rival.GroundSpeed;
            keys[0]=aim|fire;
            keys[1]=1;
            sim.Step(keys);
            if(heading==.37f) Check(k.PulseEnd.X>k.X+10,"Lead stopped at short range");
            else
            {
                float velocity=heading==0 ? speed : -speed;
                float expected=startZ+410*velocity/(620-velocity);
                Check(Math.Abs(k.PulseEnd.Z-expected)<.05f,"Incorrect closing speed");
            }
            keys[0]=aim;
            for(int tick=0;tick<60 && k.ConfirmedAt<0;tick++) sim.Step(keys);
            Check(k.PulseTarget==rival.Seat,"Moving target missed at 410 m, heading "+heading);
        }
    }

    static void ControllerLock()
    {
        var sim=ShootingLane(SimRace.Gatling);
        SimKart k=sim.Karts[0], rival=sim.Karts[1], passing=sim.Karts[2];
        Warp(sim,rival,200,-6,0);
        k.Heading=k.Motion=-.17f;
        int aim=SimRace.PackAim(0,0), fire=512<<5;
        int[] keys={aim,0,0,0,0,0};
        sim.Step(keys);
        Check(sim.BadgeTarget(k)==rival && Math.Abs(k.Heading+.17f)<.001f,"Lock missing or turned idle view");
        // Keep the lock even as the rival leaves the acquisition cone and
        // a closer car crosses the sight. Pulling the trigger follows the rival.
        k.Heading=k.Motion=-.26f;
        Warp(sim,passing,64,-9.7f,0);
        sim.Step(keys);
        Check(sim.BadgeTarget(k)==rival,"A passing car stole the lock");
        keys[0]=aim|fire;
        for(int i=0;i<4;i++) sim.Step(keys);
        Check(k.Heading>-.12f && k.Heading<0,"No smooth tracking while firing");
        float before=k.Heading;
        keys[0]=SimRace.PackAim(-1,0)|fire;
        sim.Step(keys);
        Check(sim.BadgeTarget(k)==null && k.Heading<before-.06f,"Trigger fought manual override");
        Warp(sim,passing,-30,0,0);
        keys[0]=aim;
        for(int i=0;i<4;i++) sim.Step(keys);
        Check(sim.BadgeTarget(k)==null,"Immediate snap back after override");
        for(int i=0;i<6;i++) sim.Step(keys);
        Check(sim.BadgeTarget(k)==rival,"Lock never rearmed");
        sim.AddSolid(-6,130,8,.1f,0,-1,8);
        sim.Step(keys);
        Check(sim.BadgeTarget(k)==null,"Lock through solid cover");

        sim=new SimRace(Runway(),new[]{0,1,2,3,4,5});
        sim.StartLeMans(null,null);
        Array.Fill(keys,1);
        for(int i=0;i<320;i++) sim.Step(keys);
        k=sim.Karts[0]; rival=sim.Karts[1];
        for(int i=0;i<6;i++) Warp(sim,sim.Karts[i],130+i*20,0,0);
        Array.Clear(keys,0,keys.Length);
        keys[0]=ToggleCar;
        sim.Step(keys);
        k.Find=SimRace.Sniper;
        k.Heading=k.Motion=(float)Math.PI;
        Warp(sim,rival,55,k.Lane,0);
        keys[0]=aim|fire;
        sim.Step(keys);
        Check(sim.BadgeTarget(k)==rival,"No lock outside safe zone");
        Warp(sim,rival,20,k.Lane,0);
        keys[0]=aim;
        for(int i=0;i<15;i++) sim.Step(keys);
        Check(sim.BadgeTarget(k)==null && rival.Damage==0 && k.ConfirmedAt<0,"Lock survived entry to safe grid");
        Console.WriteLine("Long shots, closing speed, controller retention, tracking, override and safety passed.");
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
        keys[0] = centre;
        for(int i=0;i<10;i++)sim.Step(keys);
        Check(player.Find==1 && player.PulseTarget==1 && rival.Damage==1 && !player.ChargingJump, "Trigger mapped to hop");
        float startYaw=player.Heading, startPitch=player.AimPitch;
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
        Check(Math.Abs(player.Heading-startYaw)<.001f && Math.Abs(player.AimPitch-startPitch)<.001f,"Aim cannot reverse");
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
        // Traffic laps the runway during this nine-minute test. Stay on
        // the shoulder so a passing car can't interrupt the fire cadence.
        Warp(sim,player,30,8,0);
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
                Check(count>=(1210 / SimRace.Beat(kind)) && player.Find==kind && player.PulseTarget<0 &&
                    sim.Time-player.PulseAt<SimRace.Beat(kind)*SimRace.Dt+.001f,"Sustained use expired for badge " + kind);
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
        StickAim();
        for (int i = 0; i <= SimRace.RPG; i++) BadgeReplay(i);
        Console.WriteLine($"{36*SimRace.CourseCount} accessible pickups, respawn, swapping, unlimited badges, ejection and reboarding passed.");
    }
}
