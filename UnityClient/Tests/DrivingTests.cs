using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    static void DrivingControls()
    {
        Check(SimRace.GasBit == 1, "Held gas packet changed");
        foreach (bool assist in new[] {true,false})
        {
            var race = Trial(Runway());
            var k = race.Karts[0];
            k.SteeringAssist = assist;
            float x = k.X, z = k.Z;
            Step(race,0,180);
            Step(race,8,20);
            Check(k.Speed == 0 && k.Travel == 0 && k.X == x && k.Z == z, "Idle or steering applied gas");
            Step(race,1,45);
            float speed = k.Speed;
            Step(race,0,15);
            Check(k.Speed > 0 && k.Speed < speed, "Release must coast");
            Step(race,3,60);
            Step(race,0,60);
            Check(k.Speed == 0, "Brake must win over gas and stay stopped on release");
        }

        // Test the first and last tick of 2, both adjacent counts, a
        // release on GO, a dropped network seat and a normal CPU rival.
        // The other six seats stay free to fill with computer drivers.
        var grid = new SimRace(Runway(),new[] {0,1,2,3,4,5});
        for (int tick = 1; tick <= 180; tick++)
        {
            grid.Step(new[] {tick >= 60 ? 1 : 0, tick >= 119 ? 1 : 0,
                tick >= 59 ? 1 : 0, tick >= 120 ? 1 : 0,
                tick >= 60 && tick < 180 ? 1 : 0, tick >= 120 ? -1 : tick >= 60 ? 1 : 0});
            if (tick < 180) Check(grid.Karts.All(k => k.Speed == 0 && k.Boost == 0), "Moved before GO");
        }
        Check(grid.Karts.Take(2).All(k => k.Boost == 1.27f && k.Speed > 3) &&
            grid.Karts.Skip(2).All(k => k.Boost == 0), "Wrong seat or countdown window for rocket start");
        Check(grid.Karts[2].Speed > 0 && grid.Karts[3].Speed > 0 && grid.Karts[4].Speed == 0 &&
            grid.Karts[5].CPU && grid.Karts[5].Speed > 0, "Ordinary GO or CPU takeover");
        var mixed = new SimRace(Runway(),new[] {0,1});
        for (int tick = 1; tick <= 240; tick++)
            mixed.Step(new[] {0,tick < 60 || tick == 130 ? 0 : 1});
        Check(mixed.Karts[0].Travel == 0 && mixed.Karts[1].Speed > 0 && mixed.Karts[1].Boost == 0 &&
            mixed.Karts.Skip(2).All(k => k.CPU && k.Travel > 0), "Idle, broken hold or CPU driving");

        ReverseCamera();
        ReverseTests();
        Console.WriteLine("Manual throttle, split starts, CPU takeover and reverse camera passed.");
    }

    static void ReverseCamera()
    {
        var race = Trial(Runway());
        var k = race.Karts[0];
        Warp(race,k,300,0,18);
        k.SteeringAssist = false;
        float yaw = (float)Math.PI;
        for (int tick = 0; tick < 120; tick++)
        {
            // Keep the kart moving backwards down the straight, crossing
            // the signed-angle seam every frame. Toggle look-back mid-run.
            k.Heading = k.Motion = (tick % 2 == 0 ? 1 : -1) * ((float)Math.PI - .003f);
            Step(race,1);
            float next = race.ChaseYaw(k,yaw,tick >= 40 && tick < 80,SimRace.Dt);
            Check(Math.Abs(next-yaw) < .002f && Math.Cos(next) < -.999f, "Reverse camera jumped");
            yaw = next;
        }
        Check(k.Distance < 290, "Reverse camera test failed to drive against traffic");
        k.Heading = k.Motion = .3f;
        k.Exploring = true;
        Check(race.ChaseYaw(k,0,false,0) == k.Heading, "Free drive pulled toward an unrelated road");
        k.Exploring = false;
        float forward = race.ChaseYaw(k,0,false,0);
        Check(forward > .22f && forward < .25f, "Lost forward camera's road guidance");
    }

    // Put only the wheels on new pavement. Let the simulation work out
    // which branch and station they reached from their last road position.
    static void RejoinAt(SimRace race, SimKart k, float station, int cut = -1)
    {
        var p = race.Sample(station,0,cut);
        k.X = p.X; k.Z = p.Z; k.Y = p.Y;
        k.Motion = k.Heading = p.Yaw;
        k.Speed = 30;
        k.Exploring = true;
        float expected = (k.Lap-1)*race.Length + station;
        Step(race,1);
        Check(k.OnRoad && k.Cut == cut && Math.Abs(k.RaceDistance-expected)<1.5f &&
            Math.Abs(k.X-p.X)+Math.Abs(k.Z-p.Z)<1 && k.Recoveries==0,
            $"Rejoin {race.Track.Id}/{cut} at {station} became {k.Cut} at {k.Distance}");
    }

    static void ShortcutRejoins(SimTrack track)
    {
        for (int i=0;i<track.Cuts.Length;i++)
        {
            var c = track.Cuts[i];
            var race = Trial(track);
            var k = race.Karts[0];
            Warp(race,k,40,0);
            float mid = (c.Start+c.End)*.5f;
            // Drive diagonally from outside the pavement into the middle
            // of the cut, bypassing the normal entrance at c.Start.
            int side = Math.Sign(c.Lane);
            var edge = race.Sample(mid,side*(SimRace.CutPavement+.55f),i);
            k.X = edge.X; k.Z = edge.Z; k.Y = edge.Y;
            k.Motion = k.Heading = edge.Yaw-side*.65f;
            k.Exploring = true;
            for (int tick=0;tick<15 && k.Exploring;tick++) Step(race,1);
            Check(k.OnRoad && k.Cut==i && k.RaceDistance>mid && k.RaceDistance<mid+6 && k.Coins==0,
                $"Side entry {track.Id}/{i} got branch {k.Cut} at {k.Distance}");
            for (int tick=0;tick<600 && k.Cut==i;tick++)
            {
                float x=k.X,z=k.Z;
                Step(race,1);
                Check(Math.Abs(k.X-x)+Math.Abs(k.Z-z)<2.5f && k.Recoveries==0,
                    $"Jump while driving shortcut {track.Id}/{i}");
            }
            Check(k.Cut<0 && !k.Exploring && k.RaceDistance>=c.End-1,
                $"Shortcut exit {track.Id}/{i} stuck at {k.Distance}, expected {c.End}");
            Step(race,1,15);
            Check(k.RaceDistance>c.End+2,"No progress beyond merge "+track.Id);
            RejoinAt(race,k,mid,i);
            RejoinAt(race,k,c.End+25);
            Check(k.RaceDistance>c.End+25 && k.Finished<0,"Main road rejoin "+track.Id);
        }
        var lap = Trial(track);
        var driver = lap.Karts[0];
        Step(lap,1,120);
        Check(driver.Distance>0 && driver.Finished<0,"Finished at launch "+track.Id);
        for (int n=1;n<=SimRace.Laps;n++)
        {
            Warp(lap,driver,lap.Length*.5f,0);
            RejoinAt(lap,driver,lap.Length-12);
            Check(driver.Finished<0 && driver.Lap==n && driver.RaceDistance>n*lap.Length-13,
                "Projection scored a finish or lost a lap "+track.Id);
            Step(lap,1,60);
        }
        Check(driver.Finished>0 && driver.Place==1,"Finish after long shortcut "+track.Id);
    }

    static void ThreeLapRace()
    {
        var race = new SimRace(Runway(),Everyone,partyLayout:SimRace.DefaultPartyLayout);
        var k = race.Karts[0];
        int[] controls = Hold(3);
        controls[0] = 1;
        for (int i=0;i<300;i++) race.Step(controls);
        Check(SimRace.Laps==3 && race.RaceLength==3*race.Length && k.Lap==1 && k.Finished<0,
            "Expected three laps after crossing the grid");
        var coin = race.Coins.First(c=>c.Cut<0);
        float splits=0;
        for (int lap=1;lap<=3;lap++)
        {
            // A quick kart is still in the air behind the balloon ramp.
            k.Air = k.Height = 0;
            Warp(race,k,coin.Distance-.1f,coin.Lane,36);
            race.Step(controls);
            Check(k.CollectedCoins==lap && !coin.Active,"Coin missing on lap "+lap);
            Warp(race,k,race.Stations[2].D-.1f,0,38);
            race.Step(controls);
            Check(k.Stars==1 && k.Boost>race.Time,"Duplicate star or missing turbo on lap "+lap);
            Warp(race,k,race.Length-.15f,-2,44);
            Warp(race,race.Karts[1],race.Length-18,4,0);
            float before = k.RaceDistance, z = k.Z;
            race.Step(controls);
            splits += k.LastLapTime;
            Check(k.Place==1 && k.RaceDistance>before && k.RaceDistance-before<1 &&
                k.Z>z && k.Z-z<1 && k.Speed>40 && k.LastLapTime>0 && k.Recoveries==0,
                "Discontinuity at the stripe on lap "+lap);
            if (lap==3) break;
            Check(k.Lap==lap+1 && k.Distance>0 && k.Distance<1 && k.Finished<0 &&
                float.IsInfinity(race.Deadline) && !race.Complete && k.Boost>race.Time &&
                k.UpcomingStation==0 && k.Message==(lap==1?"Lap 2!":"Final lap!"),
                "Early finish or missing lap cue on lap "+lap);
            // Keep a lapped opponent near the line while the coin returns.
            for(int i=0;i<250;i++) race.Step(controls);
            Check(k.Place==1 && coin.Active,"Lost the lead or coin did not respawn");
        }
        Check(k.Lap==3 && k.Finished>0 && Math.Abs(splits-k.Finished)<.001f &&
            k.RaceDistance==race.RaceLength && race.WaitingForDrivers,
            "Only the final crossing should lock the total time");
    }

    static void FreeDrivingAndFinish()
    {
        ThreeLapRace();
        const int recall = 128 << 5;
        var solo = Trial(Runway());
        var k = solo.Karts[0];
        k.SteeringAssist = false;
        Warp(solo,k,90,12.9f,30);
        k.Heading = k.Motion = (float)Math.PI/2;
        Step(solo,1,110);
        Check(k.Exploring && k.X > 40 && k.Recoveries == 0 && Math.Abs(k.RaceDistance-90)<1,
            "Leaving the shoulder reset the car or credited the field");
        k.X = 8; k.Z = 250;
        k.Heading = k.Motion = 0;
        Step(solo,1,12);
        Check(k.OnRoad && k.RaceDistance > 250 && k.Recoveries == 0,
            "Distant rejoin did not count");
        float joined = k.Distance;
        Step(solo,recall);
        Check(k.Recoveries == 1 && k.OnRoad && k.Distance == joined && k.Lane == 0,
            "Recall moved the player back to the old road");
        var fork = Trial(Track(0));
        var cut = fork.Track.Cuts[0];
        float mid = (cut.Start+cut.End)*.5f;
        var driver = fork.Karts[0];
        Warp(fork,driver,mid,8,0,0);
        Step(fork,3);
        Check(driver.Exploring && driver.Recoveries == 0,"Shortcut edge snapped the kart");
        Step(fork,recall);
        Check(driver.Cut == 0 && Math.Abs(driver.Distance-mid)<.1f && driver.Lane == 0,
            "Recovery jumped from the shortcut to the main road");

        Warp(solo,k,solo.Length-.1f,11,40);
        Step(solo,1);
        Check(k.Lap==2 && k.Finished < 0 && k.Distance < 2 && k.Recoveries==1,"Passing beside the arch lost a lap or reset");
        k.Lap = 1;
        Warp(solo,k,solo.Length+.1f,0,40);
        Step(solo,1);
        Check(k.Finished < 0,"Movement already past the line counted");
        k.Heading = k.Motion = (float)Math.PI;
        Step(solo,1,4);
        Check(k.Finished < 0,"Reverse crossing counted");
        Warp(solo,k,solo.Length-.1f,0,40);
        Step(solo,1);
        Check(k.Lap==2 && k.Finished<0 && k.Recoveries==1,"Legal retry required a reset");

        var launch = Trial(Runway());
        var starter = launch.Karts[0];
        RejoinAt(launch,starter,-2);
        Step(launch,1,15);
        Check(starter.Distance>0 && starter.Finished<0,"Off-road launch scored a phantom finish");
        Warp(launch,starter,400,0);
        RejoinAt(launch,starter,launch.Length-.1f);
        Check(starter.Lap==2 && starter.Finished<0,"Physical crossing on the rejoin tick did not count");

        var sim = new SimRace(Runway(),Everyone);
        int[] keys = Hold(3);
        for (int i=0;i<240;i++) sim.Step(keys);
        for (int i=0;i<3;i++) sim.Karts[i].Lap=SimRace.Laps;
        Warp(sim,sim.Karts[0],sim.Length-.32f,-3,50);
        // Two airborne karts coast at exactly the same speed.
        for (int i=1;i<=2;i++)
        {
            var airborne = sim.Karts[i];
            Warp(sim,airborne,sim.Length-.06f,(2-i)*3,50);
            airborne.Air = .5f;
            airborne.JumpTime = sim.Time;
            airborne.Kick = 10;
            keys[i] = 1;
        }
        Warp(sim,sim.Karts[3],410,0,0);
        Warp(sim,sim.Karts[4],600,0,0);
        var cutter = sim.Karts[5];
        Warp(sim,cutter,80,0,0);
        cutter.Exploring = true;
        cutter.Z = 520;
        sim.Step(keys);
        Check(cutter.Place==5 && cutter.RaceDistance==520 && cutter.Coins==0 && cutter.Recoveries==0,
            "Shortcut did not change standings immediately or awarded skipped pickups");
        var winner = sim.Karts[1];
        float stamp = winner.Finished;
        Check(stamp > sim.Time-SimRace.Dt && stamp == sim.Karts[2].Finished && stamp < sim.Karts[0].Finished &&
            winner.Place == 1 && sim.Karts[2].Place == 2 && sim.Karts[0].Place == 3,
            $"Photo finish order or interpolated time {sim.Karts[0].Finished}, {stamp}, {sim.Karts[2].Finished}");
        keys[1] |= recall | SimRace.BoardBit;
        for(int i=0;i<170;i++) sim.Step(keys);
        Check(!sim.Complete && sim.WaitingForDrivers && winner.Distance > sim.Length+30 &&
            winner.Finished == stamp && winner.Place == 1 && !winner.Running && winner.Recoveries == 0,
            "Winner took input, stopped, or ended a shared race early");
        for(int i=0;i<1100 && !sim.Complete;i++) sim.Step(keys);
        Check(sim.Complete && Math.Abs(sim.Time-stamp-20)<.02f &&
            sim.Karts[4].Finished < 0 && sim.Karts[4].Place == 4 && cutter.Place==5 && sim.Karts[3].Place==6,
            "Grace period or unfinished standings");
        int tick = sim.Tick;
        sim.Step(keys);
        Check(sim.Tick == tick,"Results kept simulating");
        var child = new SimRace(Runway(),new[]{6});
        Step(child,3,200);
        child.Karts[0].Lap=child.Karts[1].Lap=SimRace.Laps;
        Warp(child,child.Karts[1],child.Length-.1f,0,40);
        Step(child,3,20);
        Check(child.Karts[1].Finished >= 0 && float.IsInfinity(child.Deadline),"CPU timed out a solo driver");
        Warp(child,child.Karts[0],child.Length-.1f,0,40);
        Step(child,1);
        Check(!child.Complete && child.Karts[0].Finished > 0,"Skipped the finish celebration");
        Step(child,3,155);
        Check(child.Complete && child.Time-child.Karts[0].Finished < 2.53f,"Waited for CPUs");
        // The first finish fixes the countdown. A slower class needs time to catch up.
        void CheckClock(int cc, int first, float speed, float grace)
        {
            var family = new SimRace(Runway(),new[]{6,7},engineCC:cc,playersOnly:true);
            var held = new[]{0,0};
            family.Step(held,180+60*first);
            family.Karts[0].Lap = family.Karts[1].Lap = SimRace.Laps;
            Warp(family,family.Karts[0],family.Length-.1f,0,40);
            Warp(family,family.Karts[1],300,0,speed);
            family.Step(held);
            float deadline = family.Deadline;
            Check(Math.Abs(deadline-first-grace)<.02f,$"{cc}cc deadline at {first}s: {deadline}");
            Warp(family,family.Karts[1],300,0,0);
            family.Step(held);
            Check(family.Deadline==deadline,"Stopping a driver changed the clock");
        }
        CheckClock(50,260,35,65);
        CheckClock(50,420,35,100);
        CheckClock(50,420,0,30);
        CheckClock(100,260,35,57.2f);
        CheckClock(200,420,35,80);
        LapsOnTheGrass();
        FinishInTheAir();
        Console.WriteLine("Free driving, legal shortcuts, finish sweep, places, rollout and grace period passed.");
    }

    // A driver who misses the arch still gets the lap, once, and turning back
    // for the arch or circling on the grass never adds another.
    static void LapsOnTheGrass()
    {
        int beside = 0, wandered = 0, stopped = 0, wide = 0;
        // No course depends on another, so take them side by side.
        System.Threading.Tasks.Parallel.For(0,SimRace.CourseCount,new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 },id =>
        {
            foreach (bool foot in new[] { false,true })
            foreach (float lane in new[] { -45f,-30,-16,-11,11,16,30,45 })
            {
                var race = Trial(Track(id));
                var k = race.Karts[0];
                float length = race.Length;
                k.SteeringAssist = false;
                string where = $" at lane {lane} on course {id}"+(foot ? " on foot" : "");
                Warp(race,k,length-20,0,0);
                if (foot) { Step(race,SimRace.BoardBit); Check(k.Running,"Did not hop out"+where); }
                if (!OnGrass(race,k,-3,lane,false)) continue;
                System.Threading.Interlocked.Increment(ref beside);
                Check(k.Lap == 2 && k.Finished < 0 && k.LastLapTime > 0 && k.RaceDistance > length-25 && k.RaceDistance < length+5,$"Lap {k.Lap}, {k.RaceDistance:F1} m"+where);
                // Around again on the grass, then back through the arch.
                float counted = k.LastLapTime;
                OnGrass(race,k,-3,lane,false);
                Check(k.Lap == 2 && k.LastLapTime == counted,"Circling earned a lap"+where);
                foreach (float back in new[] { .1f,20,60,140 })
                {
                    ToRoad(race,k,length-back);
                    Check(k.Lap == 2 && k.Distance < 1.5f && Math.Abs(k.RaceDistance-(length-back)) < 2,$"Turning back {back:F0} m became {k.RaceDistance:F1}"+where);
                    Warp(race,k,-.2f,0,20);
                    Step(race,1,12);
                    Check(k.Lap == 2 && k.Distance > 0,"The arch counted the same lap again"+where);
                    // Off the road again, just past the line.
                    OnGrass(race,k,-3,lane,false);
                    Check(k.Lap == 2,"Leaving after the arch earned a lap"+where);
                }
                // Leaving the road on the way there is still a lap, however
                // wide the driver goes round. So is a shortcut home.
                foreach (float home in new[] { 5f,length*.2f })
                {
                    ToRoad(race,k,length*.6f);
                    ToRoad(race,k,length-30);
                    ToRoad(race,k,home);
                    Check(k.Lap == 3 && Math.Abs(k.Distance-home) < 2,$"Lap {k.Lap} after going far round"+where);
                    k.Lap = 2;
                }
                // Over the line and back to where the road was left, or a
                // little before it, is no way round. From the last stretch it
                // is a lap on the clock, from farther back it is not even that.
                float grassLane = Math.Abs(lane) > SimRace.Shoulder ? lane : 22;
                foreach (float left in new[] { length*.3f,length*.5f,length*.78f,length-460,length-440,length-70 })
                foreach (float back in new[] { 0f,60,140 })
                {
                    ToRoad(race,k,length*.2f);
                    k.Lap = 2;
                    ToRoad(race,k,left);
                    float before = k.RaceDistance;
                    if (!OnGrass(race,k,-3,grassLane,false)) break;
                    int laps = left > length-450 ? 3 : 2;
                    Check(k.Lap == laps && k.RaceDistance < before+1,$"Left at {left}: lap {k.Lap}, {before:F0} m became {k.RaceDistance:F0}"+where);
                    ToRoad(race,k,left-back);
                    Check(k.Lap == laps && Math.Abs(k.RaceDistance-before+back) < 2,$"Back {back:F0} m before {left}: {before:F0} m became {k.RaceDistance:F0}"+where);
                    if (laps == 2) continue;
                    Warp(race,k,-.2f,0,20);
                    Step(race,1,12);
                    Check(k.Lap == 3 && k.Finished < 0 && k.Distance > 0,"The arch counted that lap again"+where);
                    k.Lap = 2;
                }
                // A shortcut from far back counts on the road past the line,
                // once, unless the driver turned back over the line or was
                // put back on the road first.
                foreach (float left in new[] { length*.5f,length*.7f,length-460 })
                foreach (int turn in new[] { 0,1,2 })
                {
                    ToRoad(race,k,length*.2f);
                    k.Lap = 2;
                    ToRoad(race,k,left);
                    if (!OnGrass(race,k,-3,grassLane,false)) break;
                    if (turn == 1 && !OnGrass(race,k,3,grassLane,true)) continue;
                    if (turn == 2) { Step(race,128<<5); Check(!k.Exploring && Math.Abs(k.Distance-left) < 2,"Not put back"+where); Step(race,0); }
                    Check(k.Lap == 2,"Counted on the grass"+where);
                    ToRoad(race,k,40);
                    int laps = turn == 0 ? 3 : 2;
                    Check(k.Lap == laps && Math.Abs(k.Distance-40) < 2,$"Lap {k.Lap} at {k.Distance:F0} m after a shortcut from {left:F0}, turn {turn}"+where);
                    ToRoad(race,k,60);
                    Check(k.Lap == laps && k.Finished < 0,"A shortcut counted twice"+where);
                }
                // Two stretches side by side far from the line are no lap.
                ToRoad(race,k,length*.2f);
                // The recall brought the kart along.
                if (foot && !k.Running) Step(race,SimRace.BoardBit);
                Check(k.Running == foot,"Did not hop out again"+where);
                k.Lap = 2;
                ToRoad(race,k,length*.86f);
                if (length*.14f > 450)
                {
                    ToRoad(race,k,length*.32f);
                    Check(k.Lap == 2,"Hopped to another stretch for a lap"+where);
                }
                // Driving the wrong way over the line is worth nothing.
                ToRoad(race,k,length*.2f);
                k.Lap = 2;
                ToRoad(race,k,length*.6f);
                OnGrass(race,k,3,lane,true);
                Check(k.Lap == 2,"Backwards over the line became a lap"+where);
                ToRoad(race,k,length*.6f);
                Check(k.Lap == 2 && Math.Abs(k.Distance-length*.6f) < 2,"Lost the way round"+where);
                ToRoad(race,k,length-100);
                Check(OnGrass(race,k,-3,lane,false) && k.Lap == 3,"The next lap did not count"+where);
                ToRoad(race,k,length*.2f);
                ToRoad(race,k,length*.6f);
                ToRoad(race,k,length-100);
                OnGrass(race,k,-3,lane,false);
                Check(k.Finished > 0 && k.Lap == SimRace.Laps && k.LastLapTime > 0,"No finish"+where);
                // From the shoulder a kart rolls on along the road. Farther
                // out it comes to rest where it is, on dry ground.
                float stamp = k.Finished, x = k.X, z = k.Z;
                for (int i = 0; i < 148; i++)
                {
                    float fromX = k.X, fromZ = k.Z;
                    Step(race,1|4|SimRace.BoardBit|(128<<5));
                    Check(Math.Abs(k.X-fromX)+Math.Abs(k.Z-fromZ) < 1.6f && !float.IsNaN(k.Y) && race.DryLand(k.X,k.Z),"Jumped after the finish"+where);
                }
                float rolled = (float)Math.Sqrt((k.X-x)*(k.X-x)+(k.Z-z)*(k.Z-z));
                bool road = Math.Abs(lane) <= SimRace.Shoulder;
                Check(k.Finished == stamp && k.Running == foot && (road ? k.OnRoad && rolled > 5 : k.Exploring && k.Speed < 8 && rolled < 45),
                    $"Finished, then rolled {rolled:F1} m at {k.Speed:F1}"+where);
                if (!road) System.Threading.Interlocked.Increment(ref stopped);
                Step(race,1,10);
                Check(race.Complete,"The race went on"+where);
            }

            // Wander about the line with the gas down. However it goes, one
            // trip over the line is one lap and the rest are none, until the
            // driver gets well on their way.
            for (int seed = 0; seed < 12; seed++)
            {
                var race = Trial(Track(id));
                var k = race.Karts[0];
                var random = new Random(97*id+seed);
                k.SteeringAssist = false;
                Warp(race,k,race.Length-25-random.Next(40),0,14);
                k.Motion = k.Heading += (float)(random.NextDouble()-.5)*1.4f;
                if (seed%4 == 3) Step(race,SimRace.BoardBit);
                bool over = false, past = false;
                int keys = 1;
                for (int i = 0; i < 2400; i++)
                {
                    if (i%24 == 0) keys = random.Next(8) == 0 ? 2 : 1 | new[] { 0,4,8,8 }[random.Next(4)];
                    if (seed%2 == 1 && i%24 == 0 && i > 200) keys = 1 | (seed%4 == 1 ? 4 : 8);
                    if (over && k.Distance > 145) break;
                    float before = Along(race,k,out _);
                    int recoveries = k.Recoveries;
                    bool away = k.Exploring, close = k.Distance >= race.Length-450;
                    Step(race,keys);
                    float after = Along(race,k,out float across);
                    if (before < 0 && after >= 0 && after < 3 && Math.Abs(across) < (k.Lap == 2 ? 61 : 59) && k.Recoveries == recoveries)
                    {
                        if (close || !k.Exploring) over = true;
                        else past = true;
                    }
                    else if (before >= 0 && after < 0) past = false;
                    // More than sixty metres wide, or from far back in the
                    // lap, it counts back on the road.
                    if (!over && away && !k.Exploring && (close || past) && k.Distance > 0 && k.Distance < race.Length*(close ? .45f : .25f) && k.Recoveries == recoveries) { over = true; System.Threading.Interlocked.Increment(ref wide); }
                    if (!k.Exploring) past = false;
                    Check(k.Lap == (over ? 2 : 1),$"Lap {k.Lap} after {i} ticks of wandering, seed {seed}, course {id}, lane {across:F1}, {k.Distance:F1} m, exploring {k.Exploring}");
                }
                if (over) System.Threading.Interlocked.Increment(ref wandered);
            }
        });
        Check(beside > 200 && wandered > 100 && stopped > 100,$"Too few tries: {beside}, {wandered}, {stopped}");
        Console.WriteLine($"Crossed the line beside the arch {beside} times and wandered over it {wandered} times, {wide} of them far out: one lap each.");
    }

    // Over the line in mid-leap, a kart and a runner come down farther on.
    static void FinishInTheAir()
    {
        foreach (bool foot in new[] { false,true })
        {
            var race = Trial(Runway());
            var k = race.Karts[0];
            k.SteeringAssist = false;
            Warp(race,k,race.Length-60,0,0);
            if (foot) Step(race,SimRace.BoardBit);
            var start = race.Sample(race.Length-(foot ? 12 : 6));
            k.X = start.X+start.DZ*25; k.Z = start.Z-start.DX*25; k.Y = start.Y;
            k.Heading = k.Motion = start.Yaw;
            k.Exploring = true;
            k.Lap = SimRace.Laps;
            if (!foot) k.Speed = 40;
            while (foot && Along(race,k,out _) < -2) Step(race,1);
            Step(race,foot ? 1|(1<<5) : 1|16|(1<<5));
            for (int i = 0; i < 60 && k.Finished < 0; i++) Step(race,1);
            Check(k.Finished > 0 && k.Air > 0 && k.Exploring,$"No finish in the air, foot {foot}, {k.Finished}, air {k.Air}, {Along(race,k,out _):F1} m");
            float from = Along(race,k,out _);
            for (int air = 0; k.Air > 0; air++)
            {
                float was = Along(race,k,out _);
                Step(race,0);
                Check(air < 120 && Along(race,k,out _)-was > .02f,$"Hung in the air at the finish, foot {foot}, tick {air}");
            }
            Check(k.Height == 0 && Along(race,k,out _)-from > .5f,$"Never came down after the finish, foot {foot}, height {k.Height}");
        }
    }

    static float Along(SimRace race, SimKart k, out float across)
    {
        var flag = race.Sample(0);
        across = (k.X-flag.X)*flag.DZ-(k.Z-flag.Z)*flag.DX;
        return (k.X-flag.X)*flag.DX+(k.Z-flag.Z)*flag.DZ;
    }

    // Put a driver down on the grass and take them over the line, or say that
    // a wall or water is in the way there.
    static bool OnGrass(SimRace race, SimKart k, float along, float lane, bool backwards)
    {
        var flag = race.Sample(0);
        k.X = flag.X+flag.DX*along+flag.DZ*lane;
        k.Z = flag.Z+flag.DZ*along-flag.DX*lane;
        k.Heading = k.Motion = flag.Yaw+(backwards ? (float)Math.PI : 0);
        k.Speed = 24;
        k.Exploring = Math.Abs(lane) > SimRace.Shoulder;
        if (!k.Exploring && k.Distance > race.Length*.25f) k.Distance = race.Length+along;
        if (!k.Exploring && k.Distance < 60) k.Distance = along;
        if (!k.Exploring) k.Lane = k.GuideLane = lane;
        k.Air = k.Height = k.Hit = 0;
        k.Y = race.TerrainPose(k.X,k.Z,flag.Yaw).Y;
        if (!race.DryLand(k.X,k.Z) || race.SolidAt(k.X,k.Y+1,k.Z,1.5f)) return false;
        float from = Along(race,k,out _);
        for (int i = 0; i < 90; i++)
        {
            Step(race,1);
            float now = Along(race,k,out _);
            if (from < 0 != now < 0) return true;
        }
        return false;
    }

    static void ToRoad(SimRace race, SimKart k, float station)
    {
        var p = race.Sample(station);
        k.X = p.X; k.Y = p.Y; k.Z = p.Z;
        k.Heading = k.Motion = p.Yaw;
        k.Speed = 0;
        k.Air = k.Height = k.Hit = 0;
        k.Exploring = true;
        Step(race,0);
        Check(!k.Exploring,"Did not get back on the road");
    }

    // Replay the same starting grids for each driving style. Count how much
    // of a lap the player can actually see an opponent or reach one with paint.
    static void DrivingTests()
    {
        var tracks = Enumerable.Range(0,SimRace.CourseCount).Select(Track).ToArray();
        var vehicles = new[]{5,1,3,2};
        int missed=0;
        foreach(var track in tracks)
        {
            int id=track.Id%4;
            var lap=new SimRace(track,new[]{id+6},23+track.Id,vehicles:new[]{vehicles[id]},
                engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
            Check(lap.Pals.Length==3 && lap.Pals.Select(p=>p.Friend).Distinct().Count()==3,"Missing friends "+track.Id);
            var k=lap.Karts[0];
            var keys=new[]{Paint | 1};
            float prompted=-1;
            while(!lap.Complete && lap.Time<RaceBudget(226,50))
            {
                var n=k.PalIndex;
                keys[0]=Paint | 1;
                if(n<3 && k.Cut<0 && lap.Pals[n].D-k.Distance<=125 && lap.Time-k.StarAt>=.22f &&
                    (k.UpcomingStation<0 || lap.Pals[n].D<lap.Stations[k.UpcomingStation].D))
                {
                    if(prompted<0)prompted=lap.Time;
                    if(lap.Time-prompted>=.28f)keys[0]|=lap.Pals[n].Lane<0?4:8;
                }
                int before=k.HighFives;
                lap.Step(keys);
                if(n==k.PalIndex)continue;
                if(n<3 && k.Lap==1 && before==k.HighFives)
                {
                    Console.WriteLine($"Missed {track.Id} #{n} at {lap.Pals[n].D}, response {lap.Time-prompted:F2}s, lane {k.Lane:F1}, height {k.Height:F1}");
                    missed++;
                }
                prompted=-1;
            }
            Check(lap.Complete && k.Lap==3 && k.HighFives==3 && k.PalIndex==3,"Incomplete high five race "+track.Id);
        }
        Console.WriteLine($"Reached {tracks.Length*3} unique high fives with keyboard steering, {missed} on a later lap");
        for(int style=0;style<3;style++)
        {
            int led=0,near=0,total=0,wins=0,recovered=0,tags=0,podiums=0,passes=0;
            float seconds=0;
            foreach(var track in tracks)
            {
                int driver=track.Id%4;
                var sim=new SimRace(track,new[]{driver+6},23+track.Id,vehicles:new[]{vehicles[driver]},
                    engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
                var k=sim.Karts[0];
                var keys=new[]{style==0?1:Paint|1};
                int previous=SimRace.GridSize;
                while(!sim.Complete && sim.Time<RaceBudget(226,50))
                {
                    // Use a standing start, held action, then timed jump taps.
                    if(style==2) keys[0]=1 | (sim.Tick%147==0 ? 32 : 0);
                    sim.Step(keys);
                    if(sim.Time<2)continue;
                    if(k.Place==1)led++;
                    bool close=false;
                    foreach(var other in sim.Karts)
                        if(other!=k && other.Cut==k.Cut && other.Finished<0 &&
                            Math.Abs(other.Distance-k.Distance)<32)close=true;
                    if(close)near++;
                    if(k.Place<previous)passes+=previous-k.Place;
                    previous=k.Place;
                    total++;
                }
                Check(sim.Complete && k.Finished>0,"Unfinished drive on "+track.Id);
                if(k.Place<=3)podiums++;
                if(k.Place==1)wins++;
                recovered+=k.Recoveries;
                tags+=k.PaintTags;
                seconds+=k.Finished;
            }
            Console.WriteLine($"Style {style} over {tracks.Length} races. Wins {wins}, podiums {podiums}, passes {passes}, " +
                $"led {100*led/total}%, within 32m {100*near/total}%, recoveries {recovered}, tags {tags}, time {seconds:F1}s");
        }
    }
}
