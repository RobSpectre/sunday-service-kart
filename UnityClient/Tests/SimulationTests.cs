using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using SundayServiceKart;

static partial class SimulationTests
{
    // The reference runs used 0.68 m of travel per speedometer metre.
    // Keep the same distance budget for slower classes and race pacing.
    // Suzuka is the longest lap, five percent beyond Shenzhen.
    static float RaceBudget(float seconds,int cc=100) =>
        1.06f*seconds*SimRace.Laps*.68f/(SimRace.PaceScale*SimRace.ClassSpeed(cc));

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
        Check(sim.Time == 0 && sim.Karts.Length == 1, "Trial grid");
        return sim;
    }

    static void Warp(SimRace sim, SimKart r, float d, float lane, float speed = 24, int cut = -1)
    {
        SimPose p = sim.Sample(d, lane, cut);
        r.X = p.X; r.Y = p.Y; r.Z = p.Z;
        r.Distance = d; r.GuideLane = r.Lane = lane; r.Speed = speed; r.Cut = cut;
        r.Yaw = r.Heading = r.Motion = p.Yaw;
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
            float hang = tier == 0 ? 1 : SimRace.Hang(car.Vehicle);
            Check(Math.Abs(peak - peaks[tier]*hang) < .04f && car.Air == 0 && car.JumpLevel == 0 &&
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
        float spin = Combo("Shove-It", 1), rodeo = Combo("Rodeo", 20);
        float triple = Combo("Shove-It + Backflip + Corkscrew", 1, 17, 18);
        Check(spin > 0 && spin < rodeo && rodeo < triple, "Trick difficulty boost");
        Combo("Heelflip", 4);
        Combo("Shove-It + Big Spin + Monster Spin", 1, 1, 1);
        Combo("Backflip + Double Backflip + Triple Backflip", 17, 17, 17);
        Combo("Kickflip + Double Kickflip + Triple Kickflip", 2, 2, 2);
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
            // A ramp flight lasts about a second. The landing kicks, and the
            // rest of the reward follows once the combo is banked.
            for (int i = 0; i < 70 && r.Air > 0; i++) Step(sim, 1);
            Check(r.Air == 0 && r.Height == 0 && r.Boost > sim.Time + 0.4f, "Combo landing");
            Step(sim, 1, 37);
            Check(!r.ComboLive && r.BankedScore >= 1500 && r.Boost > sim.Time, "Combo bank");
        }
    }

    static void CoinsAndRails()
    {
        var sim = Trial(Runway());
        var k = sim.Karts[0];
        float baseline = k.TopSpeed;
        for (int n=1; n<=21; n++)
        {
            Warp(sim,k,50,0);
            var coin=sim.Coins[0];
            coin.Active=true; coin.Distance=50.1f; coin.Lane=0;
            Step(sim,1);
            int expected=Math.Min(n,20);
            // One percent each for the first ten, a tenth of one after that.
            Check(k.Coins==expected && Math.Abs(k.TopSpeed-baseline*(1+.01f*Math.Min(10,expected)+.001f*Math.Max(0,expected-10)))<.001f, "Coin "+n);
        }

        foreach (int command in new[] { 0, 2, 20 })
        {
            var track=Runway();
            track.Pads=new[] { new SimPad { Type=2, D=30, X=4, Size=69 } };
            sim=Trial(track);
            k=sim.Karts[0];
            Warp(sim,k,29.9f,1.7f,50);
            Step(sim,1);
            Step(sim,1|(command<<5));
            Step(sim,1,13);
            Check(k.Rail && k.Grind>0, "Rail catch or queued move");
            for (int i=0; i<140 && k.Rail; i++) Step(sim,1);
            Check(k.Air>0 && k.TrickScore>=400 && k.Trick==(command==0?"360 Flip":
                command==2?"Kickflip":"Rodeo"), "Rail combo");
            for (int i=0; i<100 && k.Air>0; i++) Step(sim,1);
            Check(k.Air==0 && k.Rise==0 && k.Boost>sim.Time, "Grind landing");
        }

    }

    static void DraftAndContact()
    {
        var sim = new SimRace(Runway(), new[] { 2, 4, 0, 1, 5, 3 });
        int[] packet = {1,1,0,0,0,0};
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
            int driver = (vehicle + 2) % SimRace.DriverCount;
            var standard = new SimRace(Runway(), new[] { vehicle % SimRace.DriverCount }, 23, true, new[] { vehicle });
            Step(standard, 0, 180);
            var custom = new SimRace(Runway(), new[] { driver }, 23, true, new[] { vehicle });
            Step(custom, 0, 180);
            var a = standard.Karts[0];
            var b = custom.Karts[0];
            Check(b.Id == driver && b.Vehicle == vehicle && a.TopSpeed == b.TopSpeed, "Driver and vehicle were coupled");
            Step(standard, 1, 90); Step(custom, 1, 90);
            Step(standard, 2 | 4, 12); Step(custom, 2 | 4, 12);
            if (a.Driver.Launch != b.Driver.Launch)
                Check(a.Speed != b.Speed && a.Heading != b.Heading && a.X != b.X, "Handling ignored driver build");
            Step(custom, 128 << 5);
            Warp(custom, b, 15, 0, b.TopSpeed);
            Step(custom, 1, 60);
            Check(Math.Abs(b.Distance - 15 - b.TopSpeed * SimRace.PaceScale) < .03f &&
                b.Distance - 15 < b.TopSpeed * .8f, "Ground pace or indicated speed changed");
        }
    }

    static void Replay()
    {
        var a = new SimRace(Track(0), new[] { 3, 2, 5 }, 0xf8313165u);
        var b = new SimRace(Track(0), new[] { 3, 2, 5 }, 0xf8313165u);
        int[] controls = { 1, 1, -1 };
        for (int frame = 0; !a.Complete && a.Time<RaceBudget(226); frame++)
        {
            // Whoever is still on foot after the script walks back to a kart.
            controls[0] = frame>=1800 ? 1 | (a.Karts[0].Running && frame%60==0 ? SimRace.BoardBit : 0) : 1 | ((frame / 55) % 2 == 0 ? 4 : 8) | (124 << 15) |
                (frame % 540 == 340 || frame % 540 == 360 ? SimRace.BoardBit : 0) |
                (frame % 240 == 0 ? 1 << 5 : 0) | (frame % 47 == 0 ? 64 << 5 : 0);
            a.Step(controls);
            b.Step(controls);
            for (int i = 0; i < 6; i++)
            {
                var x = a.Karts[i];
                var y = b.Karts[i];
                Check(x.X == y.X && x.Z == y.Z && x.Yaw == y.Yaw && x.Speed == y.Speed &&
                    x.Distance == y.Distance && x.Place == y.Place && x.Lap == y.Lap && x.Finished == y.Finished &&
                    x.UsedItem == y.UsedItem && x.PaintTags == y.PaintTags &&
                    x.Gun == y.Gun && x.KartId == y.KartId && x.Running == y.Running &&
                    x.DriverHP == y.DriverHP && x.KartHP == y.KartHP && x.ParkedDistance == y.ParkedDistance,
                    "Packed input replay diverged");
            }
        }
        Check(a.Complete && b.Complete && a.Karts.Take(2).All(k=>k.Lap==SimRace.Laps && k.Finished>0),
            "Packed replay did not complete three laps");
        Check(a.Karts[2].RaceDistance > a.Length, "Vacant seat did not switch to a CPU");
    }

    static void Routes(int id)
    {
        var track = Track(id);
        Check(track.Terrain != null && track.Terrain.Length == track.GroundColumns * track.GroundRows,
            "Missing native terrain grid " + id);
        Check(track.Surfaces != null && track.Surfaces.Length >= 3, "Missing tyre profiles " + id);
        float crest = 0, dip = 0;
        for (int i = 0; i < track.Path.Length; i++)
        {
            var p = track.Path[i];
            crest = Math.Max(crest, p.Y);
            dip = Math.Min(dip, p.Y);
            // The ground belongs to the lower road beneath an overpass.
            if (Math.Abs(i*track.Length/(track.Path.Length-1)-track.DeckCenter) < track.DeckHalf) continue;
            Check(Math.Abs(track.Ground(p.X, p.Z) - p.Y) < .45f, "Scenery detached from road " + id);
        }
        bool prairie = id == 0 || id == 1 || id == 4 || id == 5;
        Check(prairie ? crest > 4 && crest - dip < 9 : crest - dip > (id == SimRace.Shanghai ? 6 : 13), "Elevation profile " + id);
        ShortcutRejoins(track);
        for (int i = 0; i < track.Cuts.Length; i++)
        {
            SimCut c = track.Cuts[i];
            var sim = Trial(track);
            SimKart r = sim.Karts[0];
            Warp(sim, r, c.Start - 0.15f, c.Lane, 45);
            float x = r.X, z = r.Z;
            Step(sim, 1);
            Check(Math.Abs(r.X-x)+Math.Abs(r.Z-z)<1.5f && r.Recoveries==0, "Jump at shortcut entry " + id);
            Check(r.Cut == i && Math.Abs(r.Lane) < 0.1f, "Shortcut entrance " + id);
            Check(Math.Abs(r.Y - sim.Sample(r.Distance,r.Lane,r.Cut).Y) < .002f, "Shortcut height " + id);
            Warp(sim, r, c.End - 0.15f, 0, 45, i);
            x = r.X; z = r.Z;
            Step(sim, 1);
            Check(Math.Abs(r.X-x)+Math.Abs(r.Z-z)<1.5f && r.Recoveries==0, "Jump at shortcut exit " + id);
            Check(r.Cut == -1 && Math.Abs(r.Lane - c.Lane) < 0.15f, "Shortcut exit " + id);
            Check(r.Distance > c.End + 0.4f * SimRace.PaceScale, "Shortcut join lost overshoot");
        }
    }

    const int Paint = 64 << 5;

    static void SteeringModes()
    {
        var sim = new SimRace(Runway(),new[] {6,7,8,9},engineCC:50);
        // With the last two aids at zero, manual means entirely manual.
        var plain = new SimTuning();
        plain[Knob.Straighten] = plain[Knob.Follow] = 0;
        sim.Retune(plain);
        Check(sim.Karts.All(k => k.SteeringAssist), "Assist should start on");
        var manual = sim.Karts[0];
        var guided = sim.Karts[1];
        manual.SteeringAssist = sim.Karts[2].SteeringAssist = sim.Karts[3].SteeringAssist = false;
        int[] input = {1,1,1 | 4,1 | 8 | (105 << 15)};
        for (int i = 0; i < 179; i++) sim.Step(input);
        for (int i = 0; i < 4; i++) Warp(sim,sim.Karts[i],50 + i*50,0,26);
        manual.Heading = manual.Motion = guided.Heading = guided.Motion = .26f;
        for (int i = 0; i < 22; i++) sim.Step(input);
        Check(manual.Speed > 26 && Math.Abs(manual.Heading - .26f) < .001f && manual.Lane > 1.3f,
            "Manual steering corrected the heading or stopped driving");
        // The softer assist should roughly halve the error before settling,
        // leaving the first few tenths of a second for a manual correction.
        Check(guided.Heading > .06f && guided.Heading < .15f,
            $"Assisted heading after 22 ticks: {guided.Heading}");
        Check(sim.Karts[2].Heading < -.4f && sim.Karts[3].Heading > .1f &&
            sim.Karts[3].Heading < -sim.Karts[2].Heading*.7f, "Independent keys and analog wheel input");
        float line = manual.Lane;
        manual.SteeringAssist = true;
        for (int i = 0; i < 240; i++) sim.Step(input);
        Check(Math.Abs(guided.Heading) < .1f, "Assisted heading failed to settle");
        // It settles where the kart's own momentum was leading, instead of
        // pulling back to the exact line at the moment of the switch.
        Check(manual.Distance > 80 && manual.Recoveries == 0 && manual.Lane - line > -.5f && manual.Lane - line < 2.2f &&
            Math.Abs(manual.Heading) < .03f, $"Assist failed to resume at {line}, lane {manual.Lane}, heading {manual.Heading}");
        manual.SteeringAssist = false;
        input[0] = 3;
        for (int i = 0; i < 105; i++) sim.Step(input);
        Check(manual.Speed == 0 && !manual.SteeringAssist, "Manual braking");

        var a = new SimRace(Runway(),Array.Empty<int>());
        var b = new SimRace(Runway(),Array.Empty<int>());
        foreach (var k in b.Karts) k.SteeringAssist = false;
        for (int i = 0; i < 420; i++) { a.Step(null); b.Step(null); }
        foreach (var k in a.Karts)
            Check(k.Heading == b.Karts[k.Seat].Heading && k.Distance == b.Karts[k.Seat].Distance,
                "The human steering toggle affected a computer driver");
        Console.WriteLine("Independent steering, mid-race switching and computer drivers passed.");
    }

    static void DriversAndControls()
    {
        for (int driver = 0; driver < SimRace.DriverCount; driver++)
        {
            var race = new SimRace(Runway(),new[] { driver });
            Check(race.Karts.Length == SimRace.GridSize && race.Karts[0].Id == driver, "Driver selection changed");
            Check(race.Karts.Select(k => k.Id).Distinct().Count() == SimRace.GridSize, "Repeated driver");
            Check(race.Karts.Count(k => k.Id >= 6) >= 4, "Missing costumed driver");
            var player = race.Karts[0];
            float start = player.Distance;
            Step(race,0,179);
            Check(player.Speed == 0 && player.Distance == start, "Seated countdown");
            Step(race,1,100);
            Check(player.Speed > 20 && player.Distance > start, "Held gas failed to accelerate");
            // Wait for the rivals to clear the grid before checking.
            Step(race,3,200);
            float stopped = player.Distance;
            Step(race,3,30);
            Check(player.Speed == 0 && Math.Abs(player.Distance-stopped)<.01f, "Hold both pedals to stop");
            Step(race,1 | (8 << 5),60);
            Check(player.Speed > 0 && player.Distance > stopped && player.Vehicle == driver && player.Id == driver, "Retired actions interfered");
        }
        // The dogs borrow a regular chassis and own its paint job.
        Check(SimDriver.HomeKart(SimDriver.Ada) == 4 && SimDriver.HomeKart(SimDriver.Zelda) == 0, "Livery chassis");
        var crew = new SimRace(Runway(),new[] { 6 }).Karts.Skip(1);
        Check(crew.All(k => k.Vehicle == SimDriver.HomeKart(k.Id)), "Computer driver left the home kart");
        var steer = Trial(Runway(),6);
        Step(steer,1 | 8,160);
        Check(steer.Karts[0].Lane > 3 && steer.Karts[0].OnRoad, "Right arrow");
        Step(steer,1 | 4,160);
        Check(steer.Karts[0].Lane < -3 && steer.Karts[0].OnRoad, "Left arrow");
        Step(steer,32);
        Check(steer.Karts[0].Air > 0,"Tap to hop");
    }

    static void Paintball()
    {
        // Use only human controls to isolate each shot from automatic throws.
        foreach (string test in new[] { "open", "wall", "shield" })
        {
            bool cover = test != "open";
            var race = new SimRace(Runway(),new[] {6,7,8,9,0,1});
            int[] controls = { 3,3,3,3,3,3 };
            for (int i = 0; i < 180; i++) race.Step(controls);
            var owner = race.Karts[0];
            var other = race.Karts[1];
            controls[0]=Board;
            race.Step(controls);
            owner.Gun=SimRace.SMG;
            Warp(race,owner,30,0,0);
            Warp(race,other,52,0,0);
            other.Coins = 6;
            if (test == "shield") other.Shield = 3;
            if (test == "wall") race.AddSolid(0,41,2,.1f,0,-1,6);
            controls[0] = Paint;
            race.Step(controls);
            Check(race.Rounds.Count == 1 && race.Rounds[0].Ended == 0 && owner.PaintTags == 0,
                "The paintball should take time to fly");
            int fired = race.Tick, cooldown = SimRace.GunCooldown(owner.Gun);
            for (int i = 1; i < cooldown; i++) race.Step(controls);
            Check(owner.LastPulseTick == fired, "Cooldown failed");
            race.Step(controls);
            Check(owner.LastPulseTick == fired + cooldown, "Repeated paint throw");
            controls[0] = 0;
            while (race.Tick < fired + 5) race.Step(controls);
            Check(owner.PaintTags == (cover ? 0 : 1) && other.Coins == (cover ? 6 : 5) && other.Vehicle == 7 &&
                other.Speed == 0 && other.Hit == 0 && (other.TaggedAt >= 0) != cover, "Paint contact or cover");
            if (!cover) Check(owner.Running && owner.ConfirmedAt > 0, "On-foot tag confirmation");
            for (int i = 0; i < 120; i++) race.Step(controls);
            Check(race.Rounds.Count == 0, "Expired paintball");
        }
    }

    static void Pickups()
    {
        var track = Runway();
        track.Pads = new[] { new SimPad { D = 35 },new SimPad { D = 85 },new SimPad { D = 135 } };
        var race = new SimRace(track,new[] {6,7,8,9,0,1});
        int[] controls = { 1,3,3,3,3,3 };
        var k = race.Karts[0];
        for (int i = 0; i < 180; i++) race.Step(controls);
        for (int i = 0; i < 3; i++)
        {
            Warp(race,k,track.Pads[i].D - .2f,0,50);
            race.Step(controls);
            Check(race.CrateAvailable(i,1)==(i==2) && race.CrateAvailable(i,2) && k.UsedAt<0,
                "Crate auto-activated or full queue consumed a block");
        }
        Check(k.Item>=0 && k.ReserveItem>=0 && k.Item!=k.ReserveItem,"Missing second item");
        int prize=k.Item, reserve=k.ReserveItem;
        controls[0]=Paint | 2;
        race.Step(controls);
        Check(k.UsedAt<0,"Used an item before the reel stopped");
        controls[0]=2;
        for(int i=0;i<65;i++)race.Step(controls);
        controls[0]=Paint | 2;
        race.Step(controls);
        Check(k.UsedItem==prize && k.UsedAt==race.Time && (prize==9?k.Peppers==2:k.Item==reserve),
            "Action button did not use the revealed prize");
        float used=k.UsedAt;
        while(race.CrateAge(1,1)<-1)race.Step(controls);
        Check(k.UsedAt==used && !race.CrateAvailable(1,1),"Held action repeated or early replenishment");
        race.Step(controls);
        Check(race.CrateAvailable(1,1),"Shared crate did not replenish");

        var draws = new int[SimRace.Deck.Length];
        for(int i=0;i<draws.Length;i++)
        {
            race.RollItem(k);
            draws[i]=k.Item;
            Check(i<1 || draws[i]!=draws[i-1],"Same prize twice in a row");
        }
        Check(draws.All(n=>SimRace.Deck.Contains(n) && SimRace.ItemNames[n].Length>0),"Unknown item");
        foreach(int type in SimRace.Deck)
        {
            var match=ParkedGrid(out var keys);
            var driver=match.Karts[0];
            Warp(match,driver,50,0,0);
            driver.StorePrize(type,type==9?3:0,0,0,false);
            keys[0]=Paint;
            match.Step(keys);
            Check(driver.UsedItem==type && match.Rounds.Count==0,"Kart prize launched a blaster");
            if(type==3||type==5||type==9||type==10)Check(driver.Boost>0,"Missing boost");
            else if(type!=6 && type!=SimRace.Mallet)
                Check(match.Items.Count==(type==7?3:1) && match.Items[0].Type==type,"Missing prize "+type);
            if(type==11 || type==12)Check(match.Items[0].VZ<0,"Rear prize launched forwards");
            if(type==9)
            {
                for(int i=0;i<2;i++)
                {
                    keys[0]=0;match.Step(keys);
                    keys[0]=Paint;match.Step(keys);
                }
                Check(driver.Item<0,"Wrong pepper count");
            }
        }
    }

    static void FamilyRace(int id, int cc, int seed = 42)
    {
        int[] vehicles = {0,4,6,24};
        var race = new SimRace(Track(id),new[] {6,7,8,9},seed,vehicles:vehicles,engineCC:cc);
        int[] controls = {1, Paint | 1, 1, 1};
        while (!race.Complete && race.Time < RaceBudget(226,cc))
        {
            controls[3] = 1 | (race.Tick / 180 % 2 == 0 ? 4 : 8) | (race.Tick % 82 == 0 ? 32 : 0);
            race.Step(controls);
        }
        foreach (var k in race.Karts)
        {
            Check(k.Lap <= SimRace.Laps && (k.Finished<0 || k.Lap==SimRace.Laps), "Unexpected lap");
            if (k.Seat >= race.Humans) continue;
            Check(k.Id == k.Seat + 6 && k.Vehicle == vehicles[k.Seat], "Kart changed");
            Check(k.Recoveries==0,$"Automatic recovery on course {id}, {cc}cc, seat {k.Seat}");
            Check(k.Finished > 0 && race.Complete,
                $"Course {id}, {cc}cc, seat {k.Seat} stuck at {k.Distance:F1}m, lane {k.Lane:F1}, cut {k.Cut}");
        }
        Check(race.Karts.All(k=>(k.PaintTags==0 || k.Flights>0) && k.Gun==0), "In-car paint on course " + id);
        Console.WriteLine($"Course {id,2} at {cc}cc, four finishes in {race.Time:F1}s, {race.Karts[1].PaintTags} tags, {race.Karts.Sum(k=>k.Recoveries)} recoveries");
    }

    static void Rivals(int id, int cc)
    {
        var race = new SimRace(Track(id),Array.Empty<int>(),27,engineCC:cc);
        while (!race.Complete && race.Time < RaceBudget(226,cc)) race.Step(null);
        Check(race.Complete, "Incomplete CPU race on " + id);
        float previous = 0;
        for (int i = 0; i < race.Order.Length; i++)
        {
            var k = race.Karts[race.Order[i]];
            Check(k.Place == i + 1 && k.Lap == SimRace.Laps && k.Finished >= previous, "CPU standings");
            Check(float.IsFinite(k.X + k.Y + k.Z + k.Speed + k.Pitch + k.Yaw + k.Roll), "Invalid kart pose");
            previous = k.Finished;
        }
        Check(race.Karts.Any(k => k.UsedAt >= 0) && race.Karts.All(k=>k.PaintTags==0 || k.Flights>0), "CPU kart item use");
    }

    static void Mechanics()
    {
        DriversAndControls();
        Pickups();
        SetupCodes();
        EngineTests();
        BalanceTests();
        VehicleChoice();
        Gearbox();
        ChargedJumps();
        Stunts();
        DraftAndContact();
        CoinsAndRails();
        SceneryContact();
    }

    static void Main(string[] args)
    {
        if (args.Contains("--matches")) { MatchTests(); return; }
        if (args.Contains("--controls")) { DrivingControls(); DriversAndControls(); SteeringModes(); Replay(); RoomTests(); return; }
        if (args.Contains("--pickups")) { PickupTests(); return; }
        if (args.Contains("--items")) { PickupTests(); PaintPartyTests(); Paintball(); Pickups(); PartyTests(); Replay(); return; }
        if (args.Contains("--peanuts")) { PeanutTests(); return; }
        if (args.Contains("--grandprix")) { GrandPrixTests(); return; }
        if (args.Contains("--karts")) { KartRatings(); return; }
        if (args.Contains("--kart-laps") || args.Contains("--tune-karts")) { KartLaps(args.Contains("--tune-karts")); return; }
        if (args.Contains("--footwork")) { Footwork(); return; }
        if (args.Contains("--tricks")) { TrickBook(); return; }
        if (args.Contains("--crash")) { Crashes(); return; }
        if (args.Contains("--together")) { Together(); return; }
        if (args.Contains("--aircraft")) { AircraftTests(); return; }
        if (args.Contains("--playtest")) { DrivingTests(); return; }
        // The rest of the full run in pieces, to run side by side.
        if (args.Contains("--load")) { PaintLoad(); return; }
        if (args.Contains("--road")) { RoadLife(); return; }
        if (args.Contains("--dares")) { Dares(); return; }
        if (args.Contains("--start")) { DrivingControls(); FreeDrivingAndFinish(); SteeringModes(); return; }
        if (args.Contains("--mechanics")) { Mechanics(); return; }
        if (args.Contains("--family"))
        {
            for (int id = int.Parse(args[Array.IndexOf(args,"--family")+1]); id < SimRace.CourseCount; id += 9)
            {
                Routes(id);
                FamilyRace(id,50);
            }
            return;
        }
        if (args.Contains("--field")) { StartingGrids(); LoneLeader(); FieldRaces(true); return; }
        if (args.Contains("--driving"))
        {
            DrivingControls();
            FreeDrivingAndFinish();
            SteeringModes();
            for (int id = 0; id < SimRace.CourseCount; id++)
            {
                Routes(id);
                if (args.Contains("--rivals"))
                    foreach (int cc in new[] { 50,100,200 }) Rivals(id,cc);
            }
            Console.WriteLine("Driving checks passed across all courses.");
            return;
        }
        if (args.Contains("--balance") || args.Contains("--balance-all"))
        {
            BalanceTests();
            foreach (int cc in args.Contains("--balance-all") ? new[] { 200,50,100 } : new[] { 100 })
                BalanceBenchmark(SimRace.CourseCount,cc);
            return;
        }
        if (args.Contains("--people")) { People(args); return; }
        if (args.Contains("--handling") || args.Contains("--classes"))
        {
            HandlingBenchmark(args.Contains("--classes"));
            return;
        }
        DrivingControls();
        MatchTests();
        FreeDrivingAndFinish();
        SteeringModes();
        PartyTests();
        PaintPartyTests();
        PaintLoad();
        RoadLife();
        Dares();
        PeanutTests();
        PickupTests();
        Paintball();
        Replay();
        RoomTests();
        if (args.Contains("--party"))
        {
            for (int id = 0; id < SimRace.CourseCount; id++) PartyCourse(id);
            Console.WriteLine("All Block Party courses passed.");
            return;
        }
        KartRatings();
        Footwork();
        TrickBook();
        Crashes();
        AircraftTests();
        StartingGrids();
        LoneLeader();
        FieldRaces();
        Mechanics();
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            Routes(id);
            FamilyRace(id,50);
            if (args.Contains("--rivals"))
            {
                foreach (int cc in new[] { 100,200 }) FamilyRace(id,cc,27);
                // This seed once ran wide of the arch on the final lap.
                if (id == 2) FamilyRace(id,200,5);
                foreach (int cc in new[] { 50,100,200 }) Rivals(id,cc);
            }
        }
        Console.WriteLine("Family race, paint, pickups, handling, replay and routes passed.");
    }
}
