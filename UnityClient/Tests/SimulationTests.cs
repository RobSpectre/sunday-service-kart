using System;
using System.IO;
using System.Text.Json;
using SundayServiceKart;

static partial class SimulationTests
{
    // The reference runs used 0.68 m of travel per speedometer metre.
    // Keep the same distance budget for slower classes and race pacing.
    static float RaceBudget(float seconds,int cc=100) =>
        seconds*.68f/(SimRace.PaceScale*SimRace.ClassSpeed(cc));

    static void Check(bool ok, string issue)
    {
        if (!ok) throw new Exception(issue);
    }

    static SimTrack Track(int id)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Routes", id + ".json");
        var options = new JsonSerializerOptions { IncludeFields = true };
        var track = JsonSerializer.Deserialize<SimTrack>(File.ReadAllText(path), options);
        string solids = Path.Combine(AppContext.BaseDirectory, "KartArt", "solids"+id+".json");
        track.Scenery = JsonSerializer.Deserialize<SimScenery>(File.ReadAllText(solids), options);
        return track;
    }

    // One long level straight straddles the start line, with no incidental
    // pickups or road camber to mask handling and timing regressions.
    static SimTrack Runway()
    {
        var path = new SimPoint[801];
        for (int i = 0; i < path.Length; i++)
        {
            int d = i * 3;
            path[i] = new SimPoint {
                X = d <= 800 ? 0 : d < 1000 ? d - 800 : d <= 2000 ? 200 : d < 2200 ? 2200 - d : 0,
                Z = d < 800 ? d : d <= 1000 ? 800 : d < 2000 ? 1800 - d : d < 2200 ? -200 : d - 2400
            };
        }
        return new SimTrack { Id = 3, Length = 2400, Path = path };
    }

    static void Step(SimRace race, int mask, int times = 1)
    {
        int[] inputs = { mask };
        for (int i = 0; i < times; i++) race.Step(inputs);
    }

    static SimRace Trial(SimTrack track, int id = 3, int vehicle = -1, int engineCC = 100)
    {
        var sim = new SimRace(track, new[] { id }, 23, true, vehicle < 0 ? null : new[] { vehicle }, engineCC:engineCC);
        Step(sim, 0, 180);
        Check(sim.Time == 0 && sim.Karts.Length == 1 && sim.Hecklers.Length == 0, "Trial grid");
        foreach (var a in sim.Actors) Check(a.Type >= 14, "Contact hazards in time trial");
        return sim;
    }

    static void Warp(SimRace sim, SimKart r, float d, float lane, float speed = 24, int cut = -1)
    {
        SimPose p = sim.Sample(d, lane, cut);
        r.X = p.X; r.Y = p.Y; r.Z = p.Z;
        r.Distance = d; r.Lane = lane; r.Speed = speed; r.Cut = cut;
        r.Yaw = r.Heading = r.Motion = p.Yaw;
    }

    static void Drive()
    {
        var slow = Trial(Runway(), 2);
        Step(slow, 1, 60);
        for (int i = 0; i < 6; i++)
        {
            var sim = Trial(Runway(), i);
            foreach (var coin in sim.Coins) coin.Lane = 8; // Measure the unmodified speed cap.
            var r = sim.Karts[0];
            Step(sim, 1, 60);
            if (i != 2) Check(r.Speed > slow.Karts[0].Speed && r.TopSpeed < slow.Karts[0].TopSpeed, "AMG balance");
            Step(sim, 1, 300);
            Check(Math.Abs(r.Speed - r.TopSpeed) < 0.01f, "Top speed");
            if (i == 2) Check(Math.Abs(r.Speed / SimRace.MpsPerMph - 186) < 0.01f, "186 mph");
            Step(sim, 2, 60);
            Check(r.Speed < r.TopSpeed - 30 && r.Braking, "Braking");
        }
        var launch = new SimRace(Runway(), new[] { 0 }, 42, true);
        Step(launch, 0, 134); Step(launch, 1, 46);
        Check(launch.Time == 0 && launch.Karts[0].Boost > 1, "Rocket start");
        var early = new SimRace(Runway(), new[] { 0 }, 42, true);
        Step(early, 1, 180);
        Check(early.Karts[0].Boost <= 0, "Premature start");

        var turn = Trial(Runway());
        var analog = Trial(Runway());
        Step(turn, 1, 80); Step(analog, 1, 80);
        Step(turn, 1 | 8 | 16, 14); Step(analog, 1 | 8 | (70 << 15), 14);
        SimKart a = turn.Karts[0], b = analog.Karts[0];
        Check(a.Slide == 0 && a.Lane > b.Lane && b.Lane > 0, "Pressure and jump-only drift");
        float before = a.X;
        Step(turn, 1, 9);
        Check(a.X > before + 0.3f && a.Heading > 0.14f, "Unsteered kart lost its world bearing");
        Step(turn, 128 << 5);
        Check(Math.Abs(a.Lane) < 0.01f && a.Speed <= 8, "Road reset");
        Step(turn, 64 << 5, 3);
        Check(a.Item == -1 && a.Peppers == 0 && a.Boost > turn.Time, "Trial stock");

        var drift = Trial(Runway());
        var k = drift.Karts[0];
        Warp(drift, k, 20, -3);
        Step(drift, 1 | 8 | 16 | (4 << 5));
        Step(drift, 1 | 16, 11);
        Step(drift, 1 | 8 | 16, 6);
        Check(k.Slide == 1 && !k.Hopping && k.Air == 0, "Drift on touchdown");
        int levels = 0;
        for (int j = 0; j < 94; j++)
        {
            Step(drift, 1 | 16); // Let the slide trace an arc without countersteering.
            levels |= 1 << k.Level;
        }
        Check((levels & 30) == 30, "Four spark levels");
        float speed = k.Speed;
        Step(drift, 1);
        Check(k.Turbo > drift.Time + 2 && k.Slide == 0 && k.Speed > speed, "Gold mini turbo");
        Check(k.TurboLevel == 4 && k.Turbo == drift.Time + k.TurboDuration, "Turbo gauge lost released level");
    }

    static void RewardLimits()
    {
        var sim = Trial(Runway());
        var car = sim.Karts[0];
        Warp(sim, car, 32, 0);
        float first = 0;
        for (int hop = 0; hop < 6; hop++)
        {
            Step(sim, 1 | 32);
            Step(sim, 1, 4);
            Step(sim, 1 | 32);
            Step(sim, 1, 12);
            Check(car.LastCombo == "Nose Grab" && car.Landed == sim.Time, "Lost hop trick");
            if (hop == 0) first = car.Boost;
            if (hop > 0 && hop < 5) Check(car.Boost == first, "Repeated grab refreshed turbo");
        }
        Check(first > .3f && car.Boost > sim.Time, "Trick reward failed to rearm");

        sim = Trial(Runway());
        car = sim.Karts[0];
        Warp(sim, car, 32, 0, 0);
        Step(sim, 32); Step(sim, 0, 4); Step(sim, 32); Step(sim, 0, 20);
        Check(car.Speed == 0 && car.Boost == 0, "Stationary grab launched the kart");

        sim = Trial(Runway());
        car = sim.Karts[0];
        Warp(sim, car, 32, -3);
        Step(sim, 1 | 8 | 16 | (4 << 5));
        Step(sim, 1 | 16, 17);
        Step(sim, 1 | 16 | 4, 84);
        Check(car.Slide == 1 && Math.Abs(car.Heading) < .05f && car.Level == 0, "Straight drift farmed sparks");
        Step(sim, 1);
        Check(car.Boost == 0, "Straight drift earned turbo");

        sim = Trial(Runway());
        car = sim.Karts[0];
        Warp(sim, car, 32, 23, car.TopSpeed);
        Step(sim, 1, 130);
        float dirt = car.Speed;
        for (int i = 0; i < 6; i++) { Step(sim, 1 | 32); Step(sim, 1, 17); }
        Check(car.Offroad && Math.Abs(dirt - car.Speed) < .01f, "Hops bypassed grass cap");
        Step(sim, 1 | 16 | 32); Step(sim, 1 | 16, 35); Step(sim, 1, 30);
        Check(car.JumpLevel == 3 && Math.Abs(dirt - car.Speed) < .01f, "Charged jump bypassed grass cap");

        sim = Trial(Runway());
        car = sim.Karts[0];
        foreach (var coin in sim.Coins) coin.Lane = 8;
        car.Item = 5; car.Peppers = 1;
        Step(sim, 1 | (64 << 5));
        float cap = car.BoostSpeed;
        Step(sim, 1, 63);
        car.Item = 3; car.Peppers = 1;
        Step(sim, 1 | (64 << 5));
        Check(car.BoostSpeed == cap, "Shortened the stronger boost");
        Step(sim, 1, 35);
        Check(car.Boost > sim.Time && car.BoostSpeed == car.TopSpeed + 14, "Cider prolonged lucky shoe speed");

        sim = Trial(Runway());
        car = sim.Karts[0];
        Warp(sim, car, 30, 0);
        car.MissedGate = true;
        car.GateCut = -1;
        car.GateDistance = 450;
        Step(sim, RecoverCar);
        Check(car.Distance == 450 && car.Coins == 0, "Gate recovery collected coins along the way");

        sim = Trial(Runway());
        car = sim.Karts[0];
        Warp(sim, car, 30, 0);
        float turboEnd = 0;
        for (int side = 0; side < 2; side++)
        {
            Step(sim, 1 | 16 | ((side == 0 ? 2 : 4) << 5));
            Step(sim, 1 | 16, 32);
            Step(sim, 1);
            if (side == 0) turboEnd = car.Turbo;
            Check(car.TurboLevel == 1 && car.Turbo == turboEnd && turboEnd > sim.Time, "Blue turbo chained into itself");
        }
        Console.WriteLine("Repeated grabs, straight slides, grass hops, overlapping boosts, recovery and turbo limits passed.");
    }

    static void DriftControl()
    {
        foreach (int sign in new[]{-1,1})
        foreach (int pressure in new[]{6,20,65,130,255})
        {
            int turn=sign>0?8:4, other=sign>0?4:8, hop=(sign>0?4:2)<<5;
            var race=Trial(Runway());
            var car=race.Karts[0];
            Warp(race,car,32,-3*sign);
            Step(race,1|turn|16|hop|(pressure<<15));
            Step(race,1|16,8);
            Check(car.Height > .68f && car.Height < .72f,"Hop peak");
            Step(race,1|16,8);
            Step(race,1|16|other|(5<<15)); // spring-back just as the wheels land
            Check(car.Air==0 && car.Slide==sign, "Stick rebound flipped the drift");
            Check(car.Boost==0, "Drift entry gave a free hop boost");
            Step(race,1|16|turn|(pressure<<15),12);
            Check(car.SteerRate*sign>0 && car.Level>=1 && car.Slide==sign, "Small-angle steering response");
            Step(race,1|16|other,14);
            Check(car.SteerRate*sign>=0 && car.Slide==sign, "Countersteer reversed drift");
            Step(race,1);
            Check(car.Turbo>race.Time && car.Slide==0, "Turbo release");

            var delayed=Trial(Runway());
            car=delayed.Karts[0];
            Warp(delayed,car,34,0);
            Step(delayed,1|16|32);
            Step(delayed,1|16,4);
            Step(delayed,1|16|turn|(pressure<<15));
            Check(!car.ChargingJump && car.Hopping && car.SideHop==sign,"Lost turn just after charge press");
            Step(delayed,1|16,17);
            Check(car.Slide==sign,"Cannot drift from charge press");

            delayed=Trial(Runway());
            car=delayed.Karts[0];
            Warp(delayed,car,34,0);
            // A straight tap launches on release. Re-hold just before
            // touchdown and select a side during the late steering window.
            Step(delayed,1|32);
            Step(delayed,1,14);
            Step(delayed,1|16|32);
            Step(delayed,1|16,4);
            Step(delayed,1|16|turn|(pressure<<15));
            Check(car.Slide==sign,"Lost late steering");
            var recovered=Trial(Runway());
            car=recovered.Karts[0];
            Warp(recovered,car,34,0);
            Step(recovered,1|32);
            Step(recovered,1,14);
            Step(recovered,1|16|32);
            Step(recovered,1|16,4);
            Check(car.PreloadExpiry>=recovered.Time,"Late steering window never opened");
            Step(recovered,1|16|(128<<5));
            Step(recovered,1|16|turn|(pressure<<15));
            Check(car.Slide==0,"Recovery reused a prior hop");
        }
        Console.WriteLine("Mirrored drift, stick rebound, late input, hop height and countersteer passed.");
    }

    static SimRace HoldJump(int ticks)
    {
        var sim = Trial(Runway());
        Warp(sim, sim.Karts[0], 32, 0);
        Step(sim, 1 | 16 | 32);
        Step(sim, 1 | 16, ticks - 1);
        return sim;
    }

    static float Combo(string expected, params int[] moves)
    {
        var sim = HoldJump(36);
        var car = sim.Karts[0];
        Step(sim, 1);
        int score = 0;
        for (int i = 0; i < moves.Length; i++)
        {
            Step(sim, 1 | (moves[i] << 5));
            Check(car.Chain == i + 1 && car.TrickScore > score, "No credit for " + expected);
            score = car.TrickScore;
            Step(sim, 1, 10);
            if (i == 0) Check(Math.Abs(car.Roll) + Math.Abs(car.Pitch) + Math.Abs(car.Yaw - car.Heading) > 1,
                "Missing stunt animation " + expected);
        }
        if (moves.Length == 3) Step(sim, 1 | 32);
        for (int i = 0; car.Air > 0 && i < 72; i++) Step(sim, 1);
        Check(car.Air == 0 && car.LastChain == moves.Length && car.LastCombo == expected &&
            car.LastTrickScore == score && car.Chain == 0 && car.TrickScore == 0, "Wrong landing " + expected);
        Check(Math.Abs(car.Roll) + Math.Abs(car.Pitch) + Math.Abs(car.Yaw - car.Heading) < .01f, "Bad wheels-down pose");
        return car.Boost - sim.Time;
    }

    static void ChargedJumps()
    {
        foreach (int side in new[] { -1, 1 })
        {
            var race = Trial(Runway());
            var kart = race.Karts[0];
            Warp(race, kart, 32, -3 * side);
            Step(race, 1 | ((side < 0 ? 2 : 4) << 5));
            Check(kart.SideHop == side && kart.Air > 0, "Missing side hop");
            Step(race, 1, 18);
            Check(kart.Air == 0 && kart.Boost == 0, "Side hop boosted on landing");
        }
        float[] peaks = { .7056f, 1.8928f, 3.8332f, 6.4512f };
        foreach (int ticks in new[] { 1, 11, 12, 23, 24, 35, 36, 44 })
        {
            var sim = HoldJump(ticks);
            var car = sim.Karts[0];
            int tier = ticks / 12;
            Check(car.ChargingJump && car.JumpLevel == tier && car.Air == 0 &&
                Math.Abs(car.JumpCharge - Math.Min(1, ticks / 36f)) < .001f, "Charge at " + ticks);
            Step(sim, 1);
            Check(!car.ChargingJump && car.JumpLevel == tier && car.Air > 0 && car.Hopping == (tier == 0),
                "Launch at " + ticks);
            Check(car.Boost == 0, "Jump boosted at takeoff at tier " + tier);
            float peak = 0;
            for (int i = 0; i < 72 && car.Air > 0; i++) {
                Step(sim, 1);
                peak = Math.Max(peak, car.Height);
            }
            Check(Math.Abs(peak - peaks[tier]) < .03f && car.Air == 0 && car.JumpLevel == 0 &&
                car.Boost == 0, "Peak or unboosted landing at tier " + tier);
        }
        foreach(int side in new[]{-1,1})
        foreach(int tier in new[]{1,2,3})
        {
            var roll = HoldJump(12*tier);
            var car = roll.Karts[0];
            if(tier==2)Step(roll,1,4); // late steering just after takeoff
            int steer = side<0 ? 4 : 8;
            Step(roll,1|steer,10);
            string expected = side<0 ? "Barrel Roll Left" : "Barrel Roll Right";
            Check(car.Chain==1 && car.Trick==expected && car.Roll*side < -1, "Directional roll "+expected);
            for(int i=0;i<70 && car.Air>0;i++)Step(roll,1|steer);
            Check(car.Air==0 && car.LastChain==1 && car.LastCombo==expected && Math.Abs(car.Roll)<.1f &&
                car.Boost>roll.Time,"Roll repeated or missed its landing");
        }
        foreach (int side in new[]{-1,1})
        {
            var boosted=Trial(Runway());
            var car=boosted.Karts[0];
            Warp(boosted,car,32,0);
            Step(boosted,1|UseItem);
            float ends=car.Boost;
            int direction=side<0?4:8;
            Step(boosted,1|16|direction|((side<0?2:4)<<5));
            Step(boosted,1|16|direction,6);
            Check(car.Roll*side < -1 && car.Trick.StartsWith("Barrel Roll"), "Turbo hop missing roll");
            Step(boosted,1|16,11);
            Check(car.Slide==side && car.Boost==ends && car.Air==0, "Turbo roll changed drift entry or extended boost");
        }
        var auto = HoldJump(45);
        var r = auto.Karts[0];
        Check(!r.ChargingJump && r.JumpLevel == 3 && r.Air > 0, "Missing automatic launch");
        Step(auto, 1 | 16, 120);
        Check(!r.ChargingJump && r.Air == 0 && r.JumpLevel == 0 && r.Boost == 0, "Held jump retriggered or boosted");
        var aimed = HoldJump(12);
        Step(aimed, 1 | 16 | 8, 3);
        Check(aimed.Karts[0].ChargingJump, "Aim after first tier interrupted charge");
        Step(aimed, 1 | (128 << 5));
        Step(aimed, 1);
        Check(!aimed.Karts[0].ChargingJump && aimed.Karts[0].Air == 0, "Charge survived rescue");
        var tap = HoldJump(1);
        Step(tap, 1);
        Step(tap, 1 | 32);
        Check(tap.Karts[0].Trick == "Nose Grab", "Tap hop trick");
        Step(tap, 1, 18);
        Check(tap.Karts[0].Boost > tap.Time, "Nose grab lost its landing boost");
        float spin = Combo("360", 1), rodeo = Combo("Rodeo", 20);
        float triple = Combo("360 + Backflip + Corkscrew", 1, 17, 18);
        Check(spin > 0 && spin < rodeo && rodeo < triple, "Trick difficulty boost");
        Combo("Heelflip", 4);
        Combo("360 + Kickflip + Big Spin", 1, 1, 1);
        Combo("Backflip + 360 + 720", 17, 17, 17);
        Combo("Kickflip + 360 + Hardflip", 2, 2, 2);
        Console.WriteLine("Jump charge, release, automatic launch, directional barrel rolls, tricks and combo rewards passed.");
    }

    static void Stunts()
    {
        for (int kind = 1; kind <= 2; kind++)
        {
            var track = Runway();
            track.Pads = new[] { new SimPad { Type = kind, D = 30, X = 0, Size = 37 } };
            var sim = Trial(track);
            SimKart r = sim.Karts[0];
            Warp(sim, r, 29.8f, 0, 35);
            // Begin the combo on takeoff, after crossing the six-metre ramp.
            for (int tick=0;tick<20 && !r.Rail && r.Air<=0;tick++) Step(sim,1);
            if (kind == 2) Check(r.Rail, "Missed rail");
            else Check(r.Air > 0.6f, "Missed ramp");
            for (int j = 0; j < 3; j++)
            {
                Step(sim, 1 | ((j == 0 ? 1 : j == 1 ? 17 : 4) << 5));
                Step(sim, 1, 8);
                Check(r.Chain == j + 1, "Jump button combo");
            }
            Step(sim, 1, 25);
            Check(r.Air == 0 && r.Height == 0 && r.Boost > sim.Time + 0.8f, "Combo landing");
        }
        var verge = Trial(Runway());
        var k = verge.Karts[0];
        Warp(verge, k, 30, 7.7f, 41);
        Step(verge, 1 | (4 << 5)); Step(verge, 1, 70);
        Check(k.Air == 0 && k.Height == 0 && k.Lane > 9.5f && k.Boost <= verge.Time,
            "A side hop should land on the open verge without a boost");
    }

    static void VehicleChoice()
    {
        // Use one driver on all three stock chassis to isolate the handling
        // differences from driver weight, setup parts and track conditions.
        var van = Trial(Runway(), vehicle: SimRace.FunkWagon);
        var ford = Trial(Runway(), vehicle: SimRace.Granada);
        var olds = Trial(Runway(), vehicle: SimRace.Delta88);
        foreach (var race in new[] { van, ford, olds })
        {
            foreach (var coin in race.Coins) coin.Lane = -8;
            Step(race, 1, 60);
        }
        Check(van.Karts[0].Speed > ford.Karts[0].Speed && ford.Karts[0].Speed > olds.Karts[0].Speed,
            "Funk Wagon lost its launch advantage");
        Check(olds.Karts[0].TopSpeed > ford.Karts[0].TopSpeed && olds.Karts[0].TopSpeed > van.Karts[0].TopSpeed,
            "Delta 88 lost its straight-line advantage");
        foreach (var race in new[] { van, ford, olds })
        {
            Warp(race, race.Karts[0], 100, 0, 40);
            Step(race, 1 | 8, 18);
        }
        Check(ford.Karts[0].Heading > van.Karts[0].Heading && ford.Karts[0].Heading > olds.Karts[0].Heading,
            "Granada lost its tighter turn-in");

        for (int vehicle = 0; vehicle < SimRace.VehicleCount; vehicle++)
        {
            int driver = (vehicle + 2) % 6;
            var standard = new SimRace(Runway(), new[] { vehicle % SimRace.DriverCount }, 23, true, new[] { vehicle });
            Step(standard, 0, 180);
            var custom = new SimRace(Runway(), new[] { driver }, 23, true, new[] { vehicle });
            Step(custom, 0, 180);
            var a = standard.Karts[0];
            var b = custom.Karts[0];
            Check(b.Id == driver && b.Vehicle == vehicle && a.TopSpeed == b.TopSpeed, "Driver and vehicle were coupled");
            Step(standard, 1, 90); Step(custom, 1, 90);
            Step(standard, 2 | 4, 12); Step(custom, 2 | 4, 12);
            Check(a.Speed != b.Speed && a.Heading != b.Heading && a.X != b.X, "Handling ignored driver build");
            Step(custom, 128 << 5);
            Warp(custom, b, 15, 0, b.TopSpeed);
            Step(custom, 1, 60);
            Check(Math.Abs(b.Distance - 15 - b.TopSpeed * SimRace.PaceScale) < .03f &&
                b.Distance - 15 < b.TopSpeed * .8f, "Ground pace or indicated speed changed");
        }
    }

    static void Shoulders()
    {
        var sim = Trial(Runway(), 2);
        var r = sim.Karts[0];
        Warp(sim, r, 20, 8.55f, 70);
        r.Motion = r.Heading = .1f;
        Step(sim, 1, 3);
        Check(!r.Offroad && r.Lane > 8.6f && r.Speed > 70, "Inside new asphalt width");
        Step(sim, 1, 14);
        Check(r.Offroad && r.Lane > 9.5f && r.Heading > .09f && r.Speed > 70 && r.Speed < r.TopSpeed, "Grass cost too much speed on entry");
        Step(sim, 1 | 4, 22);
        for (int i = 0; i < 35 && r.Offroad; i++) Step(sim, 1);
        Check(!r.Offroad && r.Heading < 0 && r.Lane > 7 && r.Speed > 10, "Could not steer back onto pavement");

        Warp(sim, r, 110, -11, 20);
        Step(sim, 1, 90);
        float expected = 20 + SimRace.Accel[r.Vehicle] * r.Driver.Launch * 1.5f;
        Check(r.Offroad && r.Lane < -10 && Math.Abs(r.Speed - expected) < .02f, "Shoulder changed low-speed acceleration at half depth");
        Step(sim, 128 << 5);
        Check(!r.Offroad && r.Lane == 0 && r.Speed <= 8, "Manual roadside rescue");
        Warp(sim, r, 170, SimRace.Shoulder+1, 17);
        Step(sim, 1, 18);
        Check(r.Lane > SimRace.Shoulder && r.Offroad, "No opportunity to recover outside shoulder");
        Step(sim, 1, 28);
        Check(r.Exploring && r.Offroad && r.Lane > SimRace.Shoulder && r.Speed > 10, "Forced roadside rescue");

        // A two-sided slope catches reversed bank signs and centreline-only
        // kart or projectile heights, even on the narrower shortcut.
        var track = Runway();
        track.CrossSlope = true;
        for (int i = 0; i < track.Path.Length; i++)
        {
            track.Path[i].LeftY = -1;
            track.Path[i].RightY = .6f;
        }
        var branch = new SimPoint[51];
        for (int i = 0; i < branch.Length; i++)
            branch[i] = new SimPoint { X=4, Z=50+i*3, LeftY=-.5f, RightY=.75f };
        track.Cuts = new[] { new SimCut { Start=50, End=200, Lane=4, Path=branch } };
        var sloped = Trial(track);
        var s = sloped.Karts[0];
        Check(Math.Abs(sloped.Sample(32,-SimRace.Pavement).Y + 1) < .001f &&
            Math.Abs(sloped.Sample(32,SimRace.Pavement).Y - .6f) < .001f, "Opposite road heights");
        Warp(sloped, s, 70, -4, 22, 0);
        Step(sloped, 1);
        Check(s.Cut == 0 && s.Roll > 0 && !s.Offroad && Math.Abs(s.Y + .5f * 4 / SimRace.CutPavement) < .001f, "Banked shortcut");
        Warp(sloped, s, 80, 5.25f, 35, 0); // Clear the main road at X=9 too.
        Step(sloped, 1, 7);
        Check(s.Cut == 0 && s.Offroad && s.Y > .75f && s.Lane > 4.9f && s.Speed > 36 && s.Speed < 39, "Shortcut shoulder");
        Step(sloped, 128 << 5);
        Check(s.Cut == 0 && !s.Offroad && s.Lane == 0 && s.X == 4, "Shortcut recovery jumped to main road");
    }

    static void RemountSurface()
    {
        int wrong = 0, count = 0;
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var sim = new SimRace(Track(id), new[] { 0,1,2,3,4,5 });
            var packet = new int[6];
            for (int tick = 0; tick < 180; tick++) sim.Step(packet);
            var r = sim.Karts[0];
            // Both verges. First a normal stop, then the real road and both
            // branches after a cross-country detour beyond the rejoin window.
            foreach (int side in new[] { -1,1 })
            for (int variant = 0; variant < 4; variant++)
            {
                int cut = Math.Max(-1,variant-2);
                bool roaming = variant != 0;
                float d = cut < 0 ? 315 : (sim.Track.Cuts[cut].Start + sim.Track.Cuts[cut].End) * .5f;
                Warp(sim,r,d,side*(cut < 0 ? 6 : 1),0,cut);
                r.Exploring = roaming;
                if (roaming) { r.Distance = d+200; r.Cut = -1; }
                packet[0] = 0;
                sim.Step(packet);
                packet[0] = ToggleCar;
                sim.Step(packet);
                Check(r.Walking && sim.CanRemount(r), "Cannot remount course " + id);
                var parked = r.Parked;
                bool rough = r.Offroad;
                sim.Step(packet);
                Check(!r.Running && !r.Exploring && Math.Abs(r.X-parked.X)+Math.Abs(r.Z-parked.Z)<.1f,
                    "Remount moved vehicle " + id);
                Check(Math.Abs(r.Distance-d)<1 && r.Cut == cut && !r.MissedGate,
                    "Did not reacquire branch " + cut + " on " + id + " got "+r.Cut+" at "+r.Distance+" want "+d);
                if (rough || r.Offroad) wrong++;
                count++;
            }
        }
        Check(wrong == 0, "False off-road after remount: " + wrong + " of " + count);
        Console.WriteLine("All " + count + " real-road and shortcut remounts passed on both sides.");

        foreach (int side in new[] { -1,1 })
        {
            var sim = WalkingGrid(withCrate: true);
            var r = sim.Karts[3];
            var keys = new int[6];
            Warp(sim, r, 120, side*20, 24);
            keys[3] = 1;
            for (int tick = 0; tick < 480; tick++) sim.Step(keys);
            Check(r.Offroad && r.Exploring && r.Z > 250 && r.Distance == 120, "Long drive over grass");
            r.Heading = r.Motion = -side*(float)Math.PI/2;
            for (int tick = 0; tick < 60 && Math.Abs(r.X) > 3; tick++) sim.Step(keys);
            Check(!r.Offroad && r.OnRoad && !r.MissedGate && Math.Abs(r.Distance-r.Z)<.1f && Math.Abs(r.X) < 4, "Returned to tarmac but kept grass grip");
            r.Heading = r.Motion = 0;
            keys[3] = ToggleCar;
            sim.Step(keys);
            Check(r.Walking && !r.Offroad && sim.CanRemount(r), "Walking on a distant road");
            keys[3] = 0;
            sim.Step(keys);
            keys[3] = ToggleCar;
            sim.Step(keys);
            Check(!r.Running && !r.Offroad && r.OnRoad && Math.Abs(r.Distance-r.Z)<.1f, "Remount after real detour");

            var coin = sim.Coins[0];
            coin.Distance = r.Z + 10; coin.Lane = r.X;
            sim.Track.Pads[0].D = r.Z + 14;
            keys[3] = 1;
            for (int tick = 0; tick < 150; tick++) sim.Step(keys);
            Check(r.Speed > 50 && !r.Offroad && r.Z > coin.Distance + 25 && Math.Abs(r.Distance-r.Z)<.1f &&
                !coin.Active && r.Coins > 0 && r.Item >= 0, "Asphalt speed, pickups or race credit after remount");
            float recovered = r.Distance;
            keys[3] = RecoverCar;
            sim.Step(keys);
            Check(!r.Exploring && !r.Offroad && Math.Abs(r.Z-recovered)<.1f && r.Distance == recovered, "Roadside recovery point changed");
        }
    }

    static void Exploration()
    {
        // Drive alongside the straight, then turn back in. A long detour
        // should regain its physical station as readily as a short one.
        foreach (int ticks in new[] { 72, 480 })
        {
            var sim = Trial(Runway());
            var car = sim.Karts[0];
            Warp(sim, car, 120, 20, 24);
            Step(sim, 1, ticks);
            Check(car.Exploring && car.Offroad && car.Distance == 120 && car.Z > 139, "Grass reset or free race progress");
            car.Motion = car.Heading = -(float)Math.PI / 2;
            for(int n=0;n<60 && car.X>3;n++) Step(sim,1);
            Check(car.X < SimRace.Shoulder, "Cannot drive back onto the road");
            Check(car.OnRoad && !car.MissedGate && Math.Abs(car.Distance - car.Z)<.03f, "Lost re-entry at "+ticks+" ticks "+car.X+" "+car.Z);
        }
        foreach (int side in new[]{-1,1})
        for (int lap=1;lap<=3;lap++)
        {
            var line = Trial(Runway());
            var racer = line.Karts[0];
            Warp(line, racer, lap * line.Length - 6, side*19, 24);
            Step(line, 1, 42);
            Check(racer.Exploring && !racer.MissedGate && racer.Lap==Math.Min(3,lap+1) &&
                line.Complete==(lap==3) && (racer.Finished>=0)==(lap==3), "Off-road line crossing");
            if (line.Complete) continue;
            racer.Motion = racer.Heading = -side*(float)Math.PI / 2;
            for(int n=0;n<60 && side*racer.X>3;n++) Step(line,1);
            Check(racer.OnRoad && !racer.MissedGate && racer.Lap==lap+1,"Lap lost on re-entry");
        }
        var backward=Trial(Runway());
        var back=backward.Karts[0];
        Warp(backward,back,3*backward.Length-4,21);
        back.Motion=back.Heading=(float)Math.PI;
        Step(backward,1,40);
        Check(!backward.Complete && back.Finished<0,"Reverse crossing counted");

        var skip = Trial(Runway());
        var s = skip.Karts[0];
        Warp(skip,s,1100,0,0);
        s.Distance = 110; s.Exploring = true; s.BeyondShoulder = 125;
        Step(skip,0);
        Check(s.OnRoad && !s.Offroad && s.MissedGate && s.RaceDistance==110 && Math.Abs(s.Distance-1100)<.01f,
            "Cross-map hop confused timing with physical surface");
        Step(skip,RecoverCar);
        Check(!s.MissedGate && s.Distance==110 && s.OnRoad,"Missed checkpoint did not recover");

        var levels = Runway();
        var flyover = new SimPoint[51];
        for (int i = 0; i < flyover.Length; i++)
            flyover[i] = new SimPoint { X=2, Y=9, Z=50+i*3 };
        levels.Cuts = new[] { new SimCut { Start=50, End=200, Lane=2, Path=flyover } };
        var levelsRace = Trial(levels);
        var carBelow = levelsRace.Karts[0];
        Warp(levelsRace,carBelow,90,2,0);
        carBelow.Exploring = true;
        Step(levelsRace,0);
        Check(carBelow.OnRoad && carBelow.Cut==-1 && carBelow.Y==0,"Re-entry jumped onto flyover");
        Warp(levelsRace,carBelow,90,2,0,0);
        carBelow.Exploring = true;
        Step(levelsRace,0);
        Check(carBelow.OnRoad && carBelow.Cut==0 && carBelow.Y==9,"Re-entry fell through flyover");

        var map = Runway();
        map.GroundTiles = new[] { -1,-1, 0,-1, -1,0, 0,0, -1,1 };
        map.Water = new float[] { 17,24, 35,24, 35,55, 17,55 };
        var test = Trial(map);
        Check(test.DryLand(-1,157) && !test.DryLand(1,157) && test.DryLand(36,40) &&
            !test.DryLand(19,43) && !test.DryLand(32,31), "Tile holes or wrong water triangle");
        var driver = test.Karts[0];
        Warp(test, driver, 40, 19, 0);
        Step(test, 0);
        Check(driver.X == 0 && !driver.Exploring && driver.Message == "Splash!", "Water recovery");
        Warp(test, driver, 40, 130, 0);
        Step(test, 0);
        Check(driver.X == 0 && !driver.Exploring && driver.Message == "Map edge!", "Missing tile recovery");
        Warp(test, driver, 40, 19, 0);
        Step(test, 32);
        Step(test, 0, 8);
        Check(driver.Exploring && driver.Air > 0 && driver.X > 15, "Jump over water was rescued in midair");
        Step(test, 0, 12);
        Check(!driver.Exploring && driver.X == 0, "Landing in water did not recover");

        var walk = new SimRace(map, new[] { 0,1,2,3,4,5 });
        var keys = new int[6];
        for (int i = 0; i < 180; i++) walk.Step(keys);
        var hiker = walk.Karts[0];
        Warp(walk, hiker, 40, 0, 0);
        keys[0] = ToggleCar;
        walk.Step(keys);
        keys[0] = 0;
        foreach (int side in new[] { 19, -136 })
        {
            Warp(walk, hiker, 40, side, 0);
            walk.Step(keys);
            Check(hiker.Walking && !hiker.Exploring && hiker.X == 0 && walk.CanRemount(hiker),
                "Walker not safely returned from water or tile edge");
        }

        foreach (int id in new[] { 0,1,4,5,6,9,11 })
        {
            var sim = Trial(Track(id));
            bool bridge = id < 6;
            float d = id == 0 ? 3920 : id == 1 ? 290 : id == 4 ? 2420 : id == 5 ? 525 : 250;
            var road = sim.Sample(d, bridge ? 15 : 9);
            var water = sim.Sample(d, id == 11 ? -35 : 35);
            Check(sim.DryLand(road.X,road.Z), "Water covers deck " + id);
            Check(!sim.DryLand(water.X,water.Z), "Missing exported river " + id);
            if (bridge)
            {
                var centre = sim.Sample(d);
                float x = centre.X + 35 * (centre.DZ + centre.DX);
                float z = centre.Z + 35 * (centre.DZ - centre.DX);
                float bankY = sim.TerrainPose(x,z,centre.Yaw).Y;
                Check(sim.DryLand(x,z) && bankY < sim.Track.Ground(x,z) - .35f &&
                    bankY > centre.Y - 4.3f, "Dry bank not graded toward river " + id);
                Check(Math.Abs(sim.TerrainPose(road.X,road.Z,centre.Yaw).Y - road.Y) < .15f,
                    "Fell through bridge " + id);
            }
        }
        Console.WriteLine("Free driving, long and short re-entry, timing gates, exported bridges, water and tile edges passed.");
    }

    static void RocketDraws()
    {
        int[] ground = { 3, 2, 1, 0, 5 }, mixed = { 4, 0, 4, 3, 5, 4 };
        var random = new Random(1337);
        var check = new Random(1337);
        for (int i = 0; i < 200; i++)
        {
            Check(SimRocketChance.Pick(ground, 0, random) == -1, "Non-rocket draw selected a racer");
            Check(SimRocketChance.Pick(mixed, 2, random) == -1, "Protected race selected a racer");
        }
        Check(random.Next() == check.Next(), "Exempt race consumed a draw");
        var chosen = new int[mixed.Length];
        int rest = 0, last = -5, available = 0, selected = 0;
        for (int i = 0; i < 10000; i++)
        {
            if (rest == 0) available++;
            int seat = SimRocketChance.Pick(mixed, rest, random);
            if (seat != -1)
            {
                Check(i-last >= 5 && rest == 0, "Repeated failure inside five consecutive races");
                Check(seat >= 0 && seat < mixed.Length && mixed[seat] == 4, "Picked a different vehicle");
                selected++;
                chosen[seat]++;
                last = i;
            }
            rest = SimRocketChance.AfterRace(rest, seat);
            Check(rest == Math.Max(0,4-(i-last)), "Protection period changed");
        }
        Check(selected > .17f * available && selected < .23f * available, "Expected one draw per eligible field");
        for (int i = 0; i < mixed.Length; i++)
            Check(mixed[i] == 4 ? chosen[i] > selected/4 : chosen[i] == 0, "Unreachable rocket seat");
        Console.WriteLine("Rocket draw: {0} failures from {1} eligible fields in 10000 races.", selected, available);
    }

    static void FootRace()
    {
        int[] grid = { 5, 1, 4, 3, 2, 0 };
        int[] rides = { 4, 4, 2, 3, 1, 0 };
        var sim = new SimRace(Runway(), grid, 91, false, rides, 1);
        var keys = new int[6];
        for (int i = 0; i < 180; i++) sim.Step(keys);
        var r = sim.Karts[1];
        float finish = 3 * sim.Length;
        Warp(sim, r, finish - 810, -3, 60);
        Warp(sim, sim.Karts[0], finish - 500, 3, 25);
        keys[1] = 1;
        sim.Step(keys);
        Check(!r.Running && r.ExplodedAt < 0, "Failure triggered too soon");
        for (int i = 0; i < 450 && !r.Running; i++) sim.Step(keys);
        Check(r.Running && r.ExplodedAt > 0 && r.StolenAt < 0 && r.Lap == 3 && r.Id == 1 && r.Vehicle == 4,
            "Scheduled rocket did not fail");
        Check(Array.FindAll(sim.Karts, k=>k.Running).Length == 1 && r.Speed <= r.TopSpeed && r.TopSpeed < 35,
            "Failure affected multiple seats or left car handling");
        float exploded = r.ExplodedAt;
        keys[1] = 128 << 5;
        sim.Step(keys);
        Check(r.Running && r.Speed <= 8, "Reset restored a lost rocket");
        Warp(sim, r, finish - 157, 0, 8);
        keys[1] = 1;
        for (int i = 0; i < 80; i++) sim.Step(keys);
        Check(r.Speed > 19 && r.GroundSpeed < 24 && r.Distance > finish - 145, "Foot controls");
        keys[1] |= 1 << 5;
        sim.Step(keys);
        Check(r.Hopping, "Runner cannot hop");
        keys[1] = 1;
        for (int i = 0; i < 800 && r.Finished < 0; i++) sim.Step(keys);
        Check(r.Finished > 0 && !r.Running && r.ExplodedAt == exploded && r.Finished - exploded > SimRace.TheftDuration,
            "Rocket replacement failed");

        foreach (var exempt in new[] {
            new SimRace(Runway(), new[] { 1 }, 97, true, new[] { 4 }, 0),
            new SimRace(Runway(), new[] { 4 }, 97, false, new[] { 3 }, 0),
            new SimRace(Runway(), new[] { 1 }, 97, false, new[] { 4 }, -1)
        })
        {
            Step(exempt, 0, 180);
            Warp(exempt, exempt.Karts[0], finish-100, 0);
            Step(exempt, 1, 20);
            Check(!exempt.Karts[0].Running && exempt.Karts[0].ExplodedAt < 0, "Exempt race triggered rocket event");
        }

        var vacant = new SimRace(Track(1), new[] { 3 }, 19, false, new[] { 4 }, 0);
        Step(vacant, 0, 180);
        var cpu = vacant.Karts[0];
        Warp(vacant, cpu, 3 * vacant.Length - 830, 0, 42);
        for (int i = 0; i < 4800 && cpu.Finished < 0; i++) vacant.Step(null);
        Check(cpu.CPU && !cpu.Running && cpu.Finished > 0, "Disconnected rocket racer failed to recover");
    }

    const int ToggleCar = 8 << 5, GrabCar = 32 << 5, RecoverCar = 128 << 5;

    static SimRace WalkingGrid(int rocketSeat = -1, bool withCrate = false)
    {
        var track = Runway();
        if (withCrate) track.Pads = new[] { new SimPad { D = 650 } };
        var sim = new SimRace(track, new[] { 0, 1, 2, 3, 4, 5 }, 48, false, null, rocketSeat);
        var packet = new int[6];
        for (int tick = 0; tick < 180; tick++) sim.Step(packet);
        for (int i = 0; i < 6; i++) Warp(sim, sim.Karts[i], 30 + 32 * i, 0, 0);
        return sim;
    }

    static void Walking()
    {
        var sim = WalkingGrid();
        var keys = new int[6];
        var a = sim.Karts[0];
        Warp(sim, a, 30, -2, 55);
        keys[0] = ToggleCar;
        sim.Step(keys);
        SimParked parked = a.Parked;
        Check(a.Walking && a.Running && a.ReturnAt < 0 && sim.CanRemount(a) &&
            parked.Distance == 30 && parked.Vehicle == a.Vehicle && Math.Abs(parked.X - a.X) > 1.7f,
            "Dismount and parked pose");
        keys[0] = 1;
        for (int i = 0; i < 32; i++) sim.Step(keys);
        Check(a.Distance > 35 && a.Speed > 22 && !sim.CanRemount(a) && a.Parked == parked && parked.Distance == 30,
            "Walker moved the parked car or could board it at a distance");
        keys[0] = 2;
        for (int i = 0; i < 100 && !sim.CanRemount(a); i++) sim.Step(keys);
        Check(a.Reversing && sim.CanRemount(a), "Back up to parked kart");
        keys[0] = ToggleCar;
        sim.Step(keys);
        Check(!a.Running && !a.Reversing && a.Parked == null && a.Distance == 30 && a.Lane == -2 &&
            a.TopSpeed > 70, "R3 did not restore parked vehicle");

        keys[0] = ToggleCar | 8;
        sim.Step(keys);
        keys[0] = 8;
        for (int i = 0; i < 23; i++) sim.Step(keys);
        Check(a.Speed == 0 && a.Heading > 1.3f, "Turn on the spot");
        keys[0] = 1;
        for (int i = 0; i < 100; i++) sim.Step(keys);
        Check(a.Walking && a.Exploring && a.Offroad && a.Lane > 24, "Exploration forced an automatic reset");
        float station = a.Distance;
        keys[0] = 1 | 4;
        for (int i = 0; i < 24; i++) sim.Step(keys);
        keys[0] = 1;
        for (int i = 0; i < 120; i++) sim.Step(keys);
        Check(a.Distance == station && a.Z > station + 30 && !sim.CanRemount(a) &&
            sim.HijackTarget(a) == null, "Off-course walk granted course progress");
        keys[0] = RecoverCar;
        sim.Step(keys);
        Check(!a.Walking && !a.Running && !a.Exploring && a.Lane == 0 && a.Distance == station && a.Speed <= 8,
            "Recover failed to return to last valid road position");
        keys[0] = ToggleCar;
        sim.Step(keys);
        keys[0] = -1;
        sim.Step(keys);
        Check(a.CPU && !a.Running && a.Parked == null, "Unattended driver left a duplicate vehicle");
        var trial = Trial(Runway());
        Step(trial, ToggleCar);
        Check(!trial.Karts[0].Running && trial.Karts[0].Parked == null, "Trial accepted dismount");

        var theft = WalkingGrid();
        var victim = theft.Karts[0];
        Warp(theft, theft.Karts[1], 32, 0, 0);
        theft.LoseVehicle(victim, false);
        keys[0] = ToggleCar;
        theft.Step(keys);
        keys[0] = GrabCar;
        theft.Step(keys);
        Check(victim.Running && !victim.Walking && theft.HijackTarget(victim) == null &&
            victim.Vehicle == 0 && victim.Parked == null, "Scripted theft created a second chassis");

        var field = WalkingGrid();
        var walker = field.Karts[0];
        keys[0] = ToggleCar;
        field.Step(keys);
        // Reach the same parked vehicle via the field after leaving the
        // road 25 metres farther along. Distance still marks the exit.
        walker.Exploring = true;
        walker.Distance += 25;
        Check(field.CanRemount(walker), "Cannot reboard after returning via field");
        field.Step(keys);
        Check(!walker.Running && walker.Distance == 30 && !walker.Exploring, "Field remount gave free progress");
    }

    static void CarSwaps()
    {
        MovingGrab();
        FieldParking();
        ShoulderGrab();
        foreach (bool empty in new[] { false, true })
        {
            var sim = WalkingGrid();
            var k = sim.Karts;
            var packet = new int[6];
            Warp(sim, k[0], 200, -2, 0);
            Warp(sim, k[1], 202 + sim.Length, 3, 0);
            k[0].Item = 2;
            packet[0] = ToggleCar;
            if (empty) packet[1] = ToggleCar;
            sim.Step(packet);
            SimParked abandoned = k[0].Parked;
            Check(sim.HijackTarget(k[0]) == k[1], "Missing nearby target");
            packet[0] = GrabCar; packet[1] = 0;
            sim.Step(packet);
            Check(!k[0].Running && k[0].Parked == null && k[0].Vehicle == 1 && k[0].Chassis == 1 &&
                k[0].Id == 0 && k[0].Seat == 0 && k[0].Item == 2 && k[0].Distance < 203 && k[0].Lap == 1 &&
                Math.Abs(k[0].TopSpeed / SimRace.MpsPerMph - SimRace.Mph[1]) < .01f, "Grab transferred lap, identity or wrong car");
            Check(k[1].Walking && k[1].Vehicle == 0 && k[1].Chassis == 0 && k[1].Parked == abandoned &&
                k[1].ReturnAt > sim.Time && k[1].HijackedAt == sim.Time && sim.HijackTarget(k[1]) == null,
                "Victim did not inherit the parked replacement");
            packet[0] = 0;
            packet[1] = RecoverCar;
            sim.Step(packet);
            Check(k[1].Walking, "Recover bypassed replacement timer");
            packet[1] = 0;
            for (int i = 0; i < 305; i++) sim.Step(packet);
            Check(!k[1].Running && k[1].Parked == null && k[1].Vehicle == 0 && k[1].Distance > sim.Length &&
                k[1].ReturnAt < 0 && Math.Abs(k[1].TopSpeed / SimRace.MpsPerMph - SimRace.Mph[0]) < .01f,
                "Replacement lost progress or handling");
        }
        var race = WalkingGrid(4);
        var cars = race.Karts;
        Warp(race, cars[0], 300, -3, 0);
        Warp(race, cars[1], 300, 3, 0);
        Warp(race, cars[4], 305, 0, 0);
        var keys = new int[] { ToggleCar, ToggleCar, 0, 0, 0, 0 };
        race.Step(keys);
        cars[4].Shield = race.Time + 1;
        Check(race.HijackTarget(cars[0]) == cars[1], "Shield failed to exclude driver");
        cars[4].Shield = 0;
        Warp(race, cars[4], 301, 0, 0);
        keys[0] = keys[1] = GrabCar;
        race.Step(keys);
        Check(cars[0].Vehicle == 4 && !cars[0].Running && cars[1].Walking && cars[4].Walking,
            "Simultaneous steals duplicated a car");
        int chassis = 0;
        foreach (SimKart k in cars) chassis |= 1 << k.Chassis;
        Check(chassis == 63, "Lost grid chassis");
        Warp(race, cars[0], 3 * race.Length - 120, 0, 42);
        race.Step(new int[6]);
        Check(cars[0].ExplodedAt > 0 && cars[0].Running && !cars[0].Walking && cars[4].ExplodedAt < 0,
            "Scheduled failure did not follow stolen rocket");

        var solo = new SimRace(Runway(), new[] { 3 }, 74);
        Step(solo, 0, 181);
        Warp(solo, solo.Karts[0], 296, -2, 0);
        Warp(solo, solo.Karts[1], 298, 3, 0);
        Step(solo, ToggleCar);
        Step(solo, 1, 8);
        Step(solo, GrabCar);
        Check(solo.Karts[1].CPU && solo.Karts[1].Walking && solo.Karts[0].Vehicle == 0,
            "Could not take CPU kart");
        Step(solo, 0, 305);
        Check(!solo.Karts[1].Running && solo.Karts[1].Vehicle == 3, "CPU did not resume in replacement kart");

        // A room resolves each 30 Hz packet as two 60 Hz ticks. Exercise
        // overlapping claims and repeated models with two independent replays.
        int[] seats = { 5, 2, 0, 4, 1, 3 }, garage = { 1, 1, 5, 2, 3, 3 };
        var first = new SimRace(Runway(), seats, 48, false, garage);
        var second = new SimRace(Runway(), seats, 48, false, garage);
        for (int frame = 0; frame < 260; frame++)
        {
            for (int i = 0; i < 6; i++)
                keys[i] = frame < 90 ? 0 : frame % 13 == i ? ToggleCar : frame % 7 == 1 ? GrabCar : (i % 2);
            for (int tick = 0; tick < 2; tick++)
            {
                first.Step(keys); second.Step(keys);
                chassis = 0;
                for (int i = 0; i < 6; i++)
                {
                    var a = first.Karts[i]; var b = second.Karts[i];
                    Check(a.Id == seats[i] && a.Chassis == b.Chassis && a.Vehicle == garage[a.Chassis] &&
                        a.X == b.X && a.Z == b.Z && a.Walking == b.Walking &&
                        (a.Parked == null || a.Parked.Vehicle == a.Vehicle), "Room swap replay diverged");
                    chassis |= 1 << a.Chassis;
                    keys[i] &= ~(1023 << 5);
                }
                Check(chassis == 63, "Concurrent packet assigned a chassis twice");
            }
        }
        Console.WriteLine("Parking, walking, recovery, live/empty grabs, concurrent seats, CPU and rocket transfers passed.");
    }

    static void MovingGrab()
    {
        var sim = WalkingGrid();
        var thief = sim.Karts[0];
        var rider = sim.Karts[1];
        Warp(sim, thief, 240, -3, 0);
        Warp(sim, rider, 241, 1, 68);
        int[] keys = { ToggleCar, 1, 0, 0, 0, 0 };
        sim.Step(keys);
        keys[0] = GrabCar;
        sim.Step(keys);
        Check(thief.Braking && thief.Speed < 18 && thief.Speed > 14 && thief.SeizedAt == sim.Time &&
            rider.Walking && rider.TossedAt == sim.Time && rider.PulledBy == 0,
            "Moving grab did not slow the vehicle and throw the previous driver");
        float x = rider.X, z = rider.Z, speed = thief.Speed;
        for (int i = 1; i < 60; i++)
        {
            keys[0] = i < 50 ? 1 | ToggleCar : 1;
            keys[1] = 1 | ToggleCar;
            sim.Step(keys);
            Check(rider.Walking && rider.X == x && rider.Z == z && !sim.CanRemount(rider),
                "Ejected driver moved or remounted before landing at tick " + i);
            if (i < 50) Check(!thief.Walking && thief.Braking && thief.Speed <= speed, "Grab brake interrupted");
            else Check(!thief.Braking && thief.Speed > speed, "Grab brake stuck");
            speed = thief.Speed;
        }
        keys[1] = 1;
        for (int tick = 0; tick < 4; tick++) sim.Step(keys);
        Check(rider.Walking && rider.Z > z, "Ejection held the driver after landing");
        keys[0] = ToggleCar;
        sim.Step(keys);
        Check(thief.Walking, "Could not exit after grab animation");
    }

    static void ShoulderGrab()
    {
        var sim = WalkingGrid();
        var k = sim.Karts[0];
        var rider = sim.Karts[1];
        var keys = new int[6];
        Warp(sim, k, 140, 17, 0);
        Warp(sim, rider, 140, 11, 0);
        sim.Step(keys);
        keys[0] = ToggleCar;
        sim.Step(keys);
        Check(k.Exploring && !rider.Exploring && sim.HijackTarget(k) == rider,
            "Shoulder blocked a nearby kart");
        k.Distance = 90;
        Check(sim.HijackTarget(k) == null, "Walk from distant station gave free progress");
        k.Distance = 140;
        keys[0] = GrabCar;
        sim.Step(keys);
        Check(!k.Exploring && !k.Walking && k.Vehicle == 1 && k.Distance < 141 && rider.Walking,
            "Shoulder grab did not take the seat at the same station");
    }

    static void FieldParking()
    {
        var sim = WalkingGrid();
        var k = sim.Karts[0];
        int[] keys = new int[6];
        Warp(sim, k, 140, 30, 23);
        keys[0] = 1;
        for (int i = 0; i < 210; i++) sim.Step(keys);
        float x = k.X, z = k.Z;
        Check(k.Exploring && z > 185 && k.Distance == 140, "No off-course driving");
        keys[0] = ToggleCar;
        sim.Step(keys);
        Check(k.Walking && k.Parked.Exploring && k.Parked.X == x && k.Parked.Z == z &&
            Math.Abs(k.Z-z) < .1f && sim.CanRemount(k), "Dismount snapped to road");
        sim.Step(keys);
        Check(!k.Running && k.Exploring && k.X == x && k.Z == z && k.Distance == 140, "Field remount moved car");
        sim.Step(keys);
        keys[0] = RecoverCar;
        sim.Step(keys);
        Check(!k.Running && !k.Exploring && k.X == 0 && k.Z == 140, "Recover after field parking");

        // The rival has just begun lap two and is physically nearby. The
        // car itself may change hands, but it cannot donate a timing beam.
        float finish = sim.Length * 3;
        Warp(sim, k, finish-3, -2, 0);
        Warp(sim, sim.Karts[1], sim.Length+2, 1, 0);
        keys[0] = ToggleCar;
        sim.Step(keys);
        keys[0] = GrabCar;
        sim.Step(keys);
        Check(!k.Running && k.Vehicle == 1 && k.Distance < finish && k.Finished < 0, "Grab claimed a free finish");
        keys[0] = 1;
        for (int tick = 0; tick < 90 && k.Finished < 0; tick++) sim.Step(keys);
        Check(k.Finished > k.SeizedAt + SimRace.GrabDuration, "Manual finish blocked after car change");
    }

    static void Pickups()
    {
        var track = Runway();
        track.Pads = new[] { new SimPad { Type = 0, D = 30 } };
        var sim = new SimRace(track, new[] { 0, 1, 2, 3, 4, 5 });
        var mask = new int[6];
        for (int i = 0; i < 180; i++) sim.Step(mask);
        SimKart a = sim.Karts[0], b = sim.Karts[1], c = sim.Karts[2];
        Warp(sim, a, 29.9f, 0);
        sim.Step(mask);
        Check(a.Item >= 0 && a.Ready > sim.Time + 1, "Slot pickup");
        int first = a.Item;
        mask[0] = 64 << 5;
        sim.Step(mask);
        Check(a.Item == first, "Used item while rolling");
        var seen = new bool[SimRace.ItemNames.Length];
        seen[first] = true;
        for (int i = 1; i < SimRace.Deck.Length; i++)
        {
            sim.RollItem(a);
            Check(!seen[a.Item] && Array.IndexOf(SimRace.Deck,a.Item) >= 0, "Repeated or invalid item in a bag");
            seen[a.Item] = true;
        }
        Warp(sim, a, 150, 0);
        Warp(sim, b, 139, -2); b.Shield = sim.Time + 4;
        Warp(sim, c, 131, 3);
        a.Item = 11; a.Ready = 0;
        sim.Step(mask);
        Check(sim.Items.Count == 1 && sim.Items[0].Z < 150 && sim.Items[0].VZ<0, "Rear item direction");
        a.Item = 12;
        sim.Step(mask);
        Check(sim.Items.Count == 2, "Pumpkin");
        var pumpkin=sim.Items[1];
        sim.AddSolid(0,148,1,.05f,0,0,5);
        mask[0] = 0;
        for(int i=0;i<6;i++)sim.Step(mask);
        Check(pumpkin.VZ>0 && pumpkin.Z>148 && pumpkin.Y>1,"Bounce off a thin wall");
        Warp(sim,c,154,3,0); // Open side of the pumpkin test wall.
        a.Item = 6; mask[0] = 64 << 5;
        sim.Step(mask);
        Check(b.Hit == 0 && c.Hit > sim.Time && sim.Items.Count == 0, "Cowbell");
        a.Item = 5;
        sim.Step(mask);
        Check(a.Shield > sim.Time + 3.5f && a.Shield > a.Boost && a.Boost > sim.Time, "Lucky shoe");
        mask[0] = 0;
        Warp(sim, a, 107.8f, 4);
        a.Magnet = sim.Time + 6;
        sim.Step(mask);
        Check(a.Coins == 1 && a.CollectedCoins == 1 && !sim.Coins[0].Active, "Magnet");
        for (int i = 0; i < 245; i++) sim.Step(mask);
        Check(sim.Coins[0].Active, "Coin respawn");
    }

    static void Replay()
    {
        var a = new SimRace(Track(0), new[] { 3, 2, 5 }, 0xf8313165u);
        var b = new SimRace(Track(0), new[] { 3, 2, 5 }, 0xf8313165u);
        int[] controls = { 1, 1, -1 };
        for (int frame = 0; frame < 1800; frame++)
        {
            controls[0] = 1 | ((frame / 55) % 2 == 0 ? 4 : 8) | (124 << 15) |
                (frame % 240 == 0 ? 1 << 5 : 0) | (frame % 47 == 0 ? 64 << 5 : 0);
            a.Step(controls);
            b.Step(controls);
            for (int i = 0; i < 6; i++)
            {
                var x = a.Karts[i];
                var y = b.Karts[i];
                Check(x.X == y.X && x.Z == y.Z && x.Yaw == y.Yaw && x.Speed == y.Speed &&
                    x.Distance == y.Distance && x.Place == y.Place && x.Item == y.Item && x.Hit == y.Hit,
                    "Packed input replay diverged");
            }
        }
        Check(a.Karts[2].Distance > 400, "Vacant seat did not switch to a CPU");
    }

    static void Windup(int id)
    {
        var sim = new SimRace(Track(id), new[] { 0, 1, 2, 3, 4, 5 });
        var inputs = new int[6];
        for (int j = 0; j < 180; j++) sim.Step(inputs);
        SimHeckler h = sim.Hecklers[0];
        Warp(sim, sim.Karts[0], h.Distance - 36 * SimRace.PaceScale, -2, 32);
        sim.Step(inputs);
        for (int j = 0; j < 10; j++) sim.Step(inputs);
        Check(h.Windup > 0 && h.ThrowTime < 0, "Missing throw cue");
        float committed = h.Aim;
        Warp(sim, sim.Karts[0], h.Distance - 100, 3, 0);
        for (int j = 0; j < 18; j++) sim.Step(inputs);
        Check(h.Throws == 1 && sim.Items.Count == 1, "Toss release");
        SimItem toss = sim.Items[0];
        Check(toss.Type == (id == 8 ? SimItem.Wrench : 13) && toss.Owner == -1, "Wrong roadside item");
        Check(toss.Lane == committed && Math.Abs(committed + 2) < 0.05f, "Target changed after windup");
        float release = toss.Y;
        for (int j = 0; j < 18; j++) sim.Step(inputs);
        Check(toss.Y > release + 0.65f, "Toss has no launch arc");
        for (int j = 0; j < 30; j++) sim.Step(inputs);
        SimPose goal = sim.Sample(h.Distance, committed);
        Check(Math.Abs(toss.X - goal.X) + Math.Abs(toss.Z - goal.Z) < 0.01f && toss.Y < release, "Toss landing");
        Warp(sim, sim.Karts[1], h.Distance - .1f, 4, 9);
        Warp(sim, sim.Karts[2], h.Distance - .1f, -2, 9);
        sim.Karts[2].Shield = sim.Time + 1;
        sim.Step(inputs);
        Check(sim.Items.Count == 1 && sim.Karts[1].Hit == 0 && sim.Karts[2].Hit == 0, "Cannot dodge or shield toss");
        Warp(sim, sim.Karts[0], h.Distance - 0.1f, -2, 9);
        sim.Step(inputs);
        Check(sim.Karts[0].Hit > sim.Time && sim.Items.Count == 0, "Toss contact");
        Check(h.Throws == 1, "Repeated windup during cooldown");
    }

    static void Plant()
    {
        int[] seats = { 0, 1, 2, 3, 4, 5 }, keys = new int[6];
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var race = new SimRace(Track(id), seats, 4);
            Check(Array.Exists(race.Actors, a => a.Type == SimActor.Worker) == (id == 8), "Plant worker region");
            Check(Array.FindAll(race.Actors, a => a.Type == SimActor.Picket).Length == (id == 8 ? 1 : 0), "Picket region");
        }
        var sim = new SimRace(Track(8), seats, 4);
        for (int i = 0; i < 180; i++) sim.Step(keys);
        var line = Array.Find(sim.Actors, a => a.Type == SimActor.Picket);
        var worker = Array.Find(sim.Actors, a => a.Type == SimActor.Worker);
        var k = sim.Karts;
        Check(line.Signal == 1 && line.Side == 1 && !line.Active, "Picket seed");
        float pose = worker.Pose;
        Warp(sim, k[0], worker.Distance, worker.Lane, 15);
        sim.Step(keys);
        Check(worker.Active && worker.Pose > pose && k[0].Hit == 0, "Friendly worker contact");
        Warp(sim, k[0], line.Home + sim.Length - 40 * SimRace.PaceScale * 1.93f, 0, 40);
        sim.Step(keys);
        Check(!line.Active, "Picket deployed on the wrong lap");
        Warp(sim, k[0], line.Home - 40 * SimRace.PaceScale * 1.93f, 0, 40);
        sim.Step(keys);
        Check(line.Active && line.Warning > 1 && line.Side == 1, "Missing picket cue");
        for (int i = 0; i < 82; i++) sim.Step(keys);
        Check(line.Warning == 0 && line.Throws == 1 && Math.Abs(line.Lane - 3) < .01f, "Picket size or chant count");
        Warp(sim, k[0], line.Home - .4f, 0, 25);
        Warp(sim, k[1], line.Home - .4f, -6, 25);
        Warp(sim, k[2], line.Home - .4f, 3, 25);
        Warp(sim, k[3], line.Home - .4f, 6, 25);
        k[2].Shield = sim.Time + 1;
        keys[3] = 1 << 5;
        sim.Step(keys);
        Check(k[0].Message == "Picket line!" && k[0].Speed < 14, "Missing picket contact");
        Check(k[1].Hit == 0 && k[2].Hit == 0 && k[3].Hit == 0 && k[3].Air > 0, "Picket escape path, shield or hop");
        keys[3] = 0;
        float hit = k[0].Hit;
        for (int i = 0; i < 280; i++)
        {
            Warp(sim, k[0], line.Home, 0, 0);
            sim.Step(keys);
        }
        Check(!line.Active && k[0].Hit == hit && line.Throws == 1, "Picket trapped stationary racer");
        Console.WriteLine("Boeing crew, toss, picket timing, clearance, shield, hop and dispersal passed.");
    }

    static void Demonstration()
    {
        var sim = new SimRace(Track(0), new[] { 0, 1, 2, 3, 4, 5 });
        var keys = new int[6];
        for (int i = 0; i < 180; i++) sim.Step(keys);
        var rallies = Array.FindAll(sim.Actors, a => a.Type == 0);
        var site = Array.Find(rallies, a => Math.Abs(a.Home - 2465) < 1);
        Check(site != null && rallies.Length == 3, "Missing construction site demonstration");
        var k = sim.Karts;
        Warp(sim, k[0], site.Home - 2*40*SimRace.PaceScale, 0, 40);
        sim.Step(keys);
        Check(site.Active && site.Warning > 1, "Missing advance rally cue");
        int first = site.Side;
        for (int i = 0; i < 82; i++) sim.Step(keys);
        Check(Math.Abs(site.Lane - first * 2.5f) < .01f && site.Warning == 0, "Rally line did not form");
        Warp(sim, k[0], site.Home - .4f, -first * 3.4f, 32);
        Warp(sim, k[1], site.Home - .4f, -first * 6.5f, 32);
        Warp(sim, k[2], site.Home - .4f, first * 3f, 32);
        keys[2] = 1 << 5;
        sim.Step(keys);
        Check(k[0].Hit > sim.Time + .8f && k[0].Speed < 13 && k[0].Message == "No data center!", "Rally contact");
        Check(k[1].Hit == 0 && k[2].Hit == 0 && k[2].Air > 0, "Cannot pass rally via open lane or hop");
        keys[2] = 0;
        for (int i = 0; i < 280; i++) sim.Step(keys);
        Check(!site.Active, "Crowd failed to disperse");
        Warp(sim, k[0], site.Home + sim.Length - 2*40*SimRace.PaceScale, 0, 40);
        sim.Step(keys);
        Check(site.Active && site.Side == -first, "Rally did not switch side");
    }

    static void CoinRewards()
    {
        var race = WalkingGrid();
        var keys = new int[6];
        var collector = race.Karts[1];
        var looter = race.Karts[0];
        for (int i = 0; i < 21; i++)
        {
            var coin = race.Coins[i];
            coin.Distance = 50.1f;
            coin.Lane = 0;
            Warp(race, collector, 50, 0);
            race.Step(keys);
        }
        Warp(race, collector, 50, 0);
        race.Step(keys);
        Check(collector.Coins == 20 && collector.CollectedCoins == 21, "Coin cap or inactive coin payout");

        Warp(race, collector, 62, 0, 0);
        Warp(race, looter, 59, 0, 0);
        race.Hurt(collector, 120, 35);
        keys[0] = ToggleCar;
        race.Step(keys);
        keys[0] = GrabCar;
        race.Step(keys);
        Check(looter.Coins == 5 && collector.Coins == 15 && looter.CollectedCoins == 0 &&
            collector.CollectedCoins == 21, "Loot transferred course earnings");
        var wallet = new SimWallet();
        wallet.Award(collector);
        Check(wallet.CoinCash == 210 && wallet.Prize == 210 && wallet.Cash == 1210, "DNF coin payout");
        wallet.Award(looter);
        Check(wallet.CoinCash == 0 && wallet.Prize == 0 && wallet.Cash == 1210, "Paid for stolen coins");

        var driver = race.Karts[2];
        keys[0] = 0;
        Warp(race, driver, 90, 28, 0);
        driver.Magnet = race.Time + 1;
        var nearby = race.Coins[21];
        nearby.X = 28; nearby.Y = 1; nearby.Z = 90;
        race.Step(keys);
        Check(driver.Exploring && nearby.PulledBy == driver.Seat && driver.CollectedCoins == 1,
            "Off-road magnet payout");
        driver.Finished = 1;
        driver.Place = 2;
        wallet.Award(driver);
        Check(wallet.CoinCash == 10 && wallet.Prize == 860 && wallet.Cash == 2070, "Purse plus coin payout");

        var trial = Trial(Runway());
        Warp(trial, trial.Karts[0], 107.9f, 0);
        Step(trial, 1);
        Check(trial.Karts[0].Coins == 1 && trial.Karts[0].CollectedCoins == 0, "Cash earned in time trial");
    }

    static void SessionWallets()
    {
        CoinRewards();
        var weapons = new[] { -1, SimRace.Zap, 1, 2, SimRace.Sniper, SimRace.Gatling, 3, SimRace.RPG,
            SimRace.Cannon, SimRace.Carbine, SimRace.Lever, SimRace.Plasma, SimRace.Portal, SimRace.Spikes,
            SimRace.GolfClub, SimRace.HockeyStick, SimRace.WireBat,
            SimRace.SnapHook, SimRace.Grapple, SimRace.SmokeGrenade, SimRace.Claymore, SimRace.SpringPad };
        var prices = new[] { 0, 200, 350, 450, 650, 800, 550, 950, 400, 600, 500, 700, 850, 300,
            250, 300, 400, 450, 500, 300, 450, 350 };
        var seats = new[] { new SimWallet(), new SimWallet() };
        Check(SimWallet.Choices == weapons.Length && seats[0].Cash == 1000 && seats[0].Prize == 0, "Starting wallet");
        var loadout = new SimRace(Runway(), new[] { 5, 2, 0, 4 });
        void RejectGrid(int[] kits)
        {
            bool rejected = false;
            try { loadout.EquipGrid(kits); } catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "Invalid grid order accepted");
        }
        RejectGrid(new[] { 6, 7, 8, 9 }); // No paddock yet
        loadout.StartLeMans(null, null);
        RejectGrid(null);
        RejectGrid(new[] { 8, 9 });
        RejectGrid(new[] { 8, 9, 6, 7, 0 });
        RejectGrid(new[] { 8, 9, 6, -1 });
        RejectGrid(new[] { 8, 9, 6, 3 * weapons.Length });
        Check(loadout.Karts[0].Find == -1, "Partial purchase on rejected grid");
        for (int tier = 0; tier <= 2; tier++)
        for (int gun = 0; gun < weapons.Length; gun++)
        {
            int kit = tier * weapons.Length + gun, cost = prices[gun] + tier * 250;
            Check(SimWallet.Valid(kit) && SimWallet.Weapon(kit) == weapons[gun] && SimWallet.Armor(kit) == tier * 50 &&
                SimWallet.Cost(kit) == cost && seats[0].CanBuy(kit) == (cost <= 1000), "Shop code " + kit);
            int withoutGun = tier * weapons.Length;
            Check(seats[0].Offer(kit, gun) == withoutGun && seats[0].Offer(withoutGun, gun) == kit,
                "Weapon toggle changed armor " + kit);
            int swap = (gun + 1) % weapons.Length;
            Check(seats[0].Offer(kit, swap) == withoutGun + swap, "Weapon replacement " + kit);
            int expected = tier == 0 || (tier == 1 && cost + 250 <= 1000) ? kit + weapons.Length : gun;
            Check(seats[0].Offer(kit, weapons.Length) == expected, "Armor cycle " + kit);
            loadout.EquipGrid(new[] { kit, 7, weapons.Length + 8, 9 });
            var driver = loadout.Karts[0];
            Check(driver.Find == weapons[gun] && driver.StoredFind == weapons[gun] && driver.Armor == tier * 50,
                "Grid equipment " + kit);
        }
        Check(loadout.Karts[1].Find == SimRace.RPG && loadout.Karts[2].Find == SimRace.Cannon &&
            loadout.Karts[2].Armor == 50 && loadout.Karts[3].Find == SimRace.Carbine &&
            loadout.Karts[4].Find < 0 && loadout.Karts[5].Find < 0, "Order assigned by driver instead of seat");
        loadout.Step(new int[4]);
        RejectGrid(new[] { 0, 0, 0, 0 });
        Check(loadout.Karts[2].Find == SimRace.Cannon, "Late purchase replaced grid equipment");
        foreach (int kit in new[] { -1, 3 * weapons.Length, weapons.Length + 5, weapons.Length + 7, 2 * weapons.Length + 9 })
        {
            bool rejected = false;
            try { seats[0].Buy(kit); } catch (ArgumentException) { rejected = true; }
            Check(rejected && !seats[0].CanBuy(kit) && seats[0].Cash == 1000, "Invalid or unaffordable order " + kit);
        }

        // Second seat wins. Change drivers and cars for round two and spend the winner's exact balance.
        var race = new SimRace(Runway(), new[] { 5, 3 }, vehicles: new[] { 20, 21 });
        var orders = new[] { weapons.Length + 4, 2 * weapons.Length + 3 };
        race.StartLeMans(null, null);
        race.EquipGrid(orders);
        for (int i = 0; i < seats.Length; i++) seats[i].Buy(orders[i]);
        var controls = new[] { 1, 1 };
        for (int i = 0; i < 300; i++) race.Step(controls);
        Warp(race, race.Karts[0], race.Length * 3 - .3f, -3, 40);
        Warp(race, race.Karts[1], race.Length * 3 - .1f, 3, 40);
        race.Step(controls);
        Check(race.Complete && race.Order[0] == 1, "Two-seat wallet race");
        for (int i = 0; i < seats.Length; i++) seats[i].Award(race.Karts[i]);
        Check(seats[0].Prize == 850 && seats[0].Cash == 950 && seats[1].Prize == 1000 &&
            seats[1].Cash == 1050 && !seats[0].CanBuy(weapons.Length + 5) && seats[1].CanBuy(weapons.Length + 5), "Seat earnings");
        var next = new SimRace(Runway(), new[] { 3, 5 }, vehicles: new[] { 21, 20 });
        orders = new[] { 0, weapons.Length + 5 };
        next.StartLeMans(null, null);
        next.EquipGrid(orders);
        for (int i = 0; i < seats.Length; i++) seats[i].Buy(orders[i]);
        Check(seats[0].Cash == 950 && next.Karts[0].Find == -1 && next.Karts[0].Armor == 0 &&
            seats[1].Cash == 0 && next.Karts[1].Find == SimRace.Gatling && next.Karts[1].Armor == 50,
            "Cash or equipment followed the driver");
        for (int i = 0; i < 300; i++) next.Step(controls);
        Warp(next, next.Karts[0], next.Length * 3 - .2f, 0, 45);
        controls[1] = 0;
        for (int i = 0; i < 1201; i++) next.Step(controls);
        Check(next.Complete && next.Karts[1].Finished < 0, "Second round DNF");
        seats[1].Award(next.Karts[1]);
        Check(seats[1].Prize == 0 && seats[1].Cash == 0 && seats[1].CanBuy(0), "DNF retained prize or refunded purchase");

        int[] purses = { 1000, 850, 700, 600, 500, 400 };
        for (int i = 0; i < purses.Length; i++)
        {
            seats[0].Award(new SimKart { Finished = 1, Place = i + 1 });
            Check(seats[0].Prize == purses[i], "Purse for place " + (i + 1));
        }
        for (int i = 0; i < 100; i++) seats[0].Award(race.Karts[1]);
        Check(seats[0].Cash == SimWallet.Limit && new SimWallet().Cash == 1000, "Cash cap or fresh session");
        Console.WriteLine("Shop codes, seat balances, coin payouts, purses, DNF and session reset passed.");
    }

    static void TokyoFinish()
    {
        var sim = Trial(Track(SimRace.Tokyo), vehicle: 21);
        var k = sim.Karts[0];
        float finish = 3 * sim.Length;
        Warp(sim, k, finish - .2f, 0, 45);
        Step(sim, 1);
        Check(!sim.Complete && k.Finished < 0 && float.IsInfinity(sim.Deadline) &&
            k.Distance == finish - 910 && k.DriftMeters == 0, "Tokyo straight-line finish");

        // Stop one metre short. A retry preserves progress, but the hop itself earns nothing.
        k.DriftMeters = SimRace.DriftGoal - 1;
        Warp(sim, k, finish - .2f, 0, 45);
        Step(sim, 1);
        Check(k.Finished < 0 && k.Distance == finish - 910 && k.DriftMeters == SimRace.DriftGoal - 1,
            "Incomplete drift counted or progress lost");
        Warp(sim, k, finish - 75, -3, 32);
        Step(sim, 1 | 8 | 16 | (4 << 5));
        Step(sim, 1 | 16, 12);
        Check(k.Air > 0 && k.DriftMeters == SimRace.DriftGoal - 1, "Airborne drift credit");
        Step(sim, 1 | 8 | 16, 16);
        Check(k.Slide == 1 && k.DriftMeters == SimRace.DriftGoal, "Grounded slide failed to complete drift");
        Step(sim, 1);
        Warp(sim, k, finish - .2f, 0, 45);
        Step(sim, 1);
        Check(sim.Complete && k.Finished > 0 && k.Lap == 3, "Qualified Tokyo finish");
        Console.WriteLine("Tokyo drift requirement, retries and grounded credit passed.");
    }

    static void RivalDeadline()
    {
        var sim = new SimRace(Runway(), new[] { 4 });
        sim.StartLeMans(null, null);
        Step(sim, 0, 320);
        SimKart human = sim.Karts[0], cpu = sim.Karts[1];
        Check(human.GridStart && cpu.CPU && !cpu.Running, "CPU start");
        Warp(sim, cpu, sim.Length * 3 - .2f, 0, 45);
        Step(sim, 0);
        Check(!sim.Complete && cpu.Finished > 0 && sim.Deadline == cpu.Finished + 20, "CPU win failed to start clock");
        Step(sim, 0, 599);
        Warp(sim, sim.Karts[2], sim.Length * 3 - .2f, 0, 45);
        Step(sim, 0, 600);
        Check(sim.Karts[2].Finished > cpu.Finished && sim.Deadline == cpu.Finished + 20, "Second CPU reset clock");
        Check(!sim.Complete && sim.Time < sim.Deadline, "CPU win shortened grace period");
        Step(sim, 0);
        Check(sim.Complete && sim.Time >= sim.Deadline && sim.Order[0] == cpu.Seat && human.Finished < 0,
            "CPU win left a slow human racing after 20 seconds");
        var points = new int[6];
        sim.ScoreRound(points, new[] { 0, 1, 2, 3, 4, 5 });
        Check(points[cpu.Id] == 10 && points[human.Id] == 0, "CPU winner or DNF points");
        Console.WriteLine("CPU win and 20-second grace period passed.");
    }

    static void Deadline()
    {
        var sim = new SimRace(Runway(), new[] { 1, 2, 3 });
        var controls = new[] { 0, 0, 0 };
        for (int i = 0; i < 180; i++) sim.Step(controls);
        Warp(sim, sim.Karts[0], sim.Length * 3 - 0.2f, 0, 45);
        sim.Step(controls);
        Check(!sim.Complete && sim.Karts[0].Finished > 0 && sim.Deadline >= 20 && sim.Deadline < 21, "Premature race end");
        for (int i = 0; i < 1199; i++) sim.Step(controls);
        Check(!sim.Complete, "Racer lost the full 20-second grace period");
        // On the final tick these two crossings fall on opposite sides of the exact cutoff.
        Warp(sim, sim.Karts[1], sim.Length * 3 - .4f, -3, 45);
        Warp(sim, sim.Karts[2], sim.Length * 3 - .1f, 3, 45);
        sim.Step(controls);
        Check(sim.Complete && sim.Order[0] == 0 && sim.Karts[2].Finished > 20 && sim.Karts[2].Finished <= sim.Deadline,
            "Just-in-time crossing lost");
        Check(sim.Karts[1].Finished < 0, "Late crossing counted at " + sim.Karts[1].Finished + " past " + sim.Deadline);
    }

    static void SplitRace()
    {
        // Four active seats, one departed racer and one AI. Exercise both ticks
        // of the same room frame with independent one-shot and held controls.
        var grid = new[] { 5, 3, 0, 4, 2 };
        var sim = new SimRace(Runway(), grid);
        var packet = new[] { 0, 0, 0, 0, -1 };
        for (int i = 0; i < 180; i++) sim.Step(packet);
        var k = sim.Karts;
        for (int i = 0; i < 4; i++) Warp(sim, k[i], 25 + i * 30, 0, 28);
        k[2].Item = 9; k[2].Peppers = 3;
        packet[0] = 1 | 4 | 16 | (2 << 5) | (120 << 15);
        packet[1] = 2 | 8;
        packet[2] = 64 << 5;
        packet[3] = 128 << 5;
        sim.Step(packet);
        for (int i = 0; i < 4; i++) packet[i] &= ~(1023 << 5);
        sim.Step(packet);
        Check(k[0].Hopping && k[0].Turn < 0 && k[0].Chain == 0 && k[0].Speed > 28, "Left hop edge");
        Check(!k[1].Hopping && k[1].Turn > 0 && k[1].Braking && k[1].Speed < 28, "Brake and right input");
        Check(k[2].Boost > sim.Time && k[2].Peppers == 2 && k[3].Speed <= 8, "Split item and reset edges");
        Check(k[4].CPU && k[5].CPU && !k[3].CPU, "Disconnected racer replacement");
        for (int i = 0; i < grid.Length; i++) Check(k[i].Id == grid[i], "Ranking reordered input seats");

        // Three drivers cross within the same tick, in a different order
        // from both their previous positions and their seat indices.
        float finish = sim.Length * 3;
        Warp(sim, k[1], finish-.3f, -4, 32);
        Warp(sim, k[2], finish-.15f, 0, 47);
        Warp(sim, k[3], finish-.2f, 4, 25);
        packet[0] = packet[1] = 0;
        sim.Step(packet);
        Check(!sim.Complete && sim.Order[0] == 2 && sim.Order[1] == 3 && sim.Order[2] == 1, "Photo finish order");
        Check(k[2].Finished < k[3].Finished && k[3].Finished < k[1].Finished && k[1].Finished <= sim.Time, "Finish interpolation");
        float first = k[2].Finished;
        for (int i = 0; i < 30; i++) sim.Step(packet);
        Warp(sim, k[0], finish-.1f, 0, 31);
        sim.Step(packet);
        Check(sim.Complete && k[0].Place == 4 && k[2].Finished == first, "Last local finisher");
        int tick = sim.Tick;
        sim.Step(packet);
        Check(sim.Tick == tick && k[2].Finished == first && k[2].Place == 1, "Finish results changed after race");
    }

    static void DraftAndContact()
    {
        // The lead kart has the right lane, station and speed but is
        // heading towards us. It must not prime a slipstream.
        var oncoming = WalkingGrid();
        Warp(oncoming, oncoming.Karts[0], 30, 0, 25);
        Warp(oncoming, oncoming.Karts[1], 47, 0, 25);
        oncoming.Karts[1].Motion = oncoming.Karts[1].Heading = (float)Math.PI;
        oncoming.Step(new int[6]);
        Check(oncoming.Karts[0].Draft == 0, "Oncoming kart generated a slipstream");

        var onFoot = WalkingGrid();
        Warp(onFoot, onFoot.Karts[0], 30, 0, 25);
        Warp(onFoot, onFoot.Karts[1], 47, 0, 42);
        onFoot.LoseVehicle(onFoot.Karts[1], false);
        onFoot.Step(new int[6]);
        Check(onFoot.Karts[1].Running && onFoot.Karts[1].Speed >= 15 &&
            onFoot.Karts[0].Draft == 0, "Drafted behind a runner");

        var sim = new SimRace(Runway(), new[] { 2, 4, 0, 1, 5, 3 });
        var packet = new int[6];
        for (int i = 0; i < 180; i++) sim.Step(packet);
        var follow = sim.Karts[0];
        var lead = sim.Karts[1];
        Warp(sim, follow, 40, 0, 30);
        Warp(sim, lead, 56, 0, 30);
        for (int i = 0; i < 62; i++) sim.Step(packet);
        Check(follow.Boost > sim.Time && lead.Boost < sim.Time, "Draft rewarded the wrong driver");
        Warp(sim, follow, 80, -.3f, 40);
        Warp(sim, lead, 82, .3f, 21);
        sim.Step(packet);
        Check(follow.Shove < 0 && lead.Shove > 0 && lead.Speed > 21, "Contact exchange");
    }

    static void Routes(int id)
    {
        var track = Track(id);
        Check(track.Terrain != null && track.Terrain.Length == track.GroundColumns * track.GroundRows,
            "Missing native terrain grid " + id);
        Check(track.Surfaces != null && track.Surfaces.Length >= 3, "Missing tyre profiles " + id);
        float crest = 0, dip = 0;
        foreach (var p in track.Path)
        {
            crest = Math.Max(crest, p.Y);
            dip = Math.Min(dip, p.Y);
            Check(Math.Abs(track.Ground(p.X, p.Z) - p.Y) < .45f, "Scenery detached from road " + id);
        }
        bool prairie = id == 0 || id == 1 || id == 4 || id == 5;
        Check(prairie ? crest > 4 && crest - dip < 9 : crest - dip > 13, "Elevation profile " + id);
        for (int i = 0; i < track.Cuts.Length; i++)
        {
            SimCut c = track.Cuts[i];
            var sim = Trial(track);
            SimKart r = sim.Karts[0];
            Warp(sim, r, sim.Length + c.Start - 0.15f, c.Lane, 45);
            Step(sim, 1);
            Check(r.Cut == i && Math.Abs(r.Lane) < 0.1f, "Shortcut entrance " + id);
            Check(Math.Abs(r.Y - sim.Sample(r.Distance,r.Lane,r.Cut).Y) < .002f, "Shortcut height " + id);
            Warp(sim, r, sim.Length + c.End - 0.15f, 0, 45, i);
            Step(sim, 1);
            Check(r.Cut == -1 && Math.Abs(r.Lane - c.Lane) < 0.15f, "Shortcut exit " + id);
            Check(r.Distance > sim.Length + c.End + 0.4f * SimRace.PaceScale, "Shortcut join lost overshoot");
        }

        // Drive a full solo trial with packed human inputs. This controller
        // never writes a world position, presses reset or calls the CPU logic.
        var trial = Trial(track, id % 6);
        var human = trial.Karts[0];
        int[] buttons = { 1 };
        while (!trial.Complete && trial.Time < RaceBudget(430))
        {
            SimPose point = trial.Sample(human.Distance + 9 + 0.25f * human.GroundSpeed, 0, human.Cut);
            double aim = Math.Atan2(point.X - human.X, point.Z - human.Z) - human.Heading;
            aim = Math.Atan2(Math.Sin(aim), Math.Cos(aim));
            int pressure = (int)Math.Min(255, Math.Abs(aim) * 900);
            buttons[0] = Math.Abs(aim) > 0.38 && human.Speed > 18 ? 2 : 1;
            if (pressure > 3) buttons[0] |= (aim > 0 ? 8 : 4) | (pressure << 15);
            if(id == SimRace.Tokyo && human.DriftMeters < SimRace.DriftGoal && Math.Abs(aim) > .08)
            {
                buttons[0] |= 16;
                if(human.Air <= 0 && human.Slide == 0) buttons[0] |= (aim > 0 ? 4 : 2) << 5;
            }
            trial.Step(buttons);
        }
        Check(trial.Complete && human.Finished > 0 && human.Lap == 3, "Human trial " + id);
    }

    static void Race(int id, int cc = 100, int seed = 27)
    {
        var sim = new SimRace(Track(id), Array.Empty<int>(), seed, engineCC: cc);
        sim.StartLeMans(null,null);
        int cuts = 0, jumps = 0, hits = 0, tosses = 0;
        var cut = new int[6];
        for (int i = 0; i < 6; i++) cut[i] = -1;
        // Each knockout costs a fresh three-lap run. Keep the original
        // allowance per driver and bound the entire test against repeat KOs.
        float budget = RaceBudget(420,cc);
        var attempt = new float[sim.Karts.Length];
        while (!sim.Complete && sim.Time < 4*budget)
        {
            sim.Step(null);
            for (int i = 0; i < sim.Karts.Length; i++)
            {
                SimKart r = sim.Karts[i];
                if (r.Down && r.ReviveTick == sim.Tick + SimRace.CrawlTicks) attempt[i] = sim.Time;
                if (r.Finished < 0 && sim.Time - attempt[i] >= budget)
                    throw new Exception($"Driver {r.Id} timed out on course {id} at {r.Distance:F1} m");
                Check(float.IsFinite(r.X + r.Y + r.Z + r.Speed + r.Pitch + r.Yaw + r.Roll), "Invalid kart pose");
                if (cut[i] < 0 && r.Cut >= 0) cuts++;
                if (r.Landed == sim.Time) jumps++;
                if (r.Hit > sim.Time && r.LastHit == sim.Time) hits++;
                cut[i] = r.Cut;
            }
        }
        foreach (SimHeckler h in sim.Hecklers) tosses += h.Throws;
        Console.WriteLine("Course {0,2}   {1,6:F1}–{2,6:F1}s   {3} cuts   {4} jumps   {5} hits   {6} tosses", id,
            sim.Karts[sim.Order[0]].Finished, sim.Time, cuts, jumps, hits, tosses);
        foreach (SimKart r in sim.Karts)
        {
            if (r.Finished < 0) Console.WriteLine("DNF " + r.Id + " d " + r.Distance + " speed " + r.Speed + " cut " + r.Cut + " lane " + r.Lane);
        }
        Check(sim.Complete, "Incomplete CPU race on " + id);
        Check(((id < 9 && id != 3) || id == 12 || id == 13) == (tosses > 0), "Wrong heckler region");
        Check(cuts > 0 && jumps > 0 && hits > 0, "Missing activities");
        for (int i = 0; i < 6; i++)
        {
            var r = sim.Karts[sim.Order[i]];
            Check(r.Place == i + 1 && r.Lap == 3 && r.Finished > 0, "Standings");
            if (i > 0) Check(r.Finished >= sim.Karts[sim.Order[i - 1]].Finished, "Finish order");
        }
    }

    static void Main(string[] args)
    {
        if (Array.IndexOf(args, "--session") >= 0)
        {
            SessionWallets(); TokyoFinish(); Deadline(); RivalDeadline();
            return;
        }
        if (Array.IndexOf(args, "--scenery") >= 0)
        {
            UpdateTests(); DestructionTests(); SceneryContact();
            return;
        }
        if (Array.IndexOf(args, "--foot") >= 0)
        {
            FieldGearTests(); MovementTests(); FindLocations();
            return;
        }
        if (Array.IndexOf(args, "--combat") >= 0)
        {
            DriverBags(); CrateClocks(); TwoSlots(); Swings(); StunAndRepair(); GrenadeBurst(); ChaseLeader();
            OrdnanceTests(); DamageTests(); KnockoutTests(); WorldItems(); Pickups(); UnlimitedBadges(); Ballistics();
            ToolTests(); FieldGearTests(); MovementTests();
            return;
        }
        if (Array.IndexOf(args, "--balance") >= 0 || Array.IndexOf(args, "--balance-all") >= 0)
        {
            BalanceTests();
            foreach(int cc in Array.IndexOf(args,"--balance-all") >= 0 ? new[] { 200, 50, 100 } : new[] { 100 })
                BalanceBenchmark(SimRace.CourseCount,cc);
            return;
        }
        if (Array.IndexOf(args, "--garage") >= 0)
        {
            BalanceTests(); SetupTests(); GymkhanaTests(); EngineTests(); VehicleChoice(); Drive();
            return;
        }
        if (Array.IndexOf(args, "--handling") >= 0) { HandlingBenchmark(false); return; }
        if (Array.IndexOf(args, "--classes") >= 0) { HandlingBenchmark(true); return; }
        if (Array.IndexOf(args, "--rivals") >= 0)
        {
            foreach (int cc in new[] { 50, 200 })
            foreach (int seed in new[] { 27, 108, 42, 612 })
            {
                Console.WriteLine($"Rivals {cc}cc, seed {seed}");
                for (int id = 0; id < SimRace.CourseCount; id++) Race(id, cc, seed);
            }
            return;
        }
        UpdateTests();
        DamageTests();
        KnockoutTests();
        ArsenalTests();
        OrdnanceTests();
        SetupTests();
        BalanceTests();
        GymkhanaTests();
        EngineTests();
        RecoveryTests();
        TheftTests.Run();
        VehicleChoice();
        Shoulders();
        RemountSurface();
        Exploration();
        RocketDraws();
        FootRace();
        Walking();
        CarSwaps();
        Ballistics();
        ToolTests(); FieldGearTests(); MovementTests();
        Finds();
        CrowdReactions();
        SceneryContact();
        DestructionTests();
        Drive();
        RewardLimits();
        DriftControl();
        ChargedJumps();
        Stunts();
        Pickups();
        Replay();
        Windup(0);
        Windup(8);
        Plant();
        Demonstration();
        DraftAndContact();
        SplitRace();
        SessionWallets();
        TokyoFinish();
        Deadline();
        RivalDeadline();
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            Routes(id);
            Race(id);
        }
        Console.WriteLine($"All {SimRace.CourseCount} packed-input trials and {SimRace.DriverCount * SimRace.CourseCount} CPU finishes passed.");
    }
}
