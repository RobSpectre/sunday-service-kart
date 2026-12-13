using System;
using System.IO;
using System.Text.Json;
using SundayServiceKart;

static class SimulationTests
{
    static void Check(bool ok, string issue)
    {
        if (!ok) throw new Exception(issue);
    }

    static SimTrack Track(int id)
    {
        string path = Path.Combine("UnityClient", "Assets", "StreamingAssets", "Routes", id + ".json");
        return JsonSerializer.Deserialize<SimTrack>(File.ReadAllText(path), new JsonSerializerOptions { IncludeFields = true });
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

    static SimRace Trial(SimTrack track, int id = 3)
    {
        var sim = new SimRace(track, new[] { id }, 23, true);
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
            Step(drift, 1 | 4 | 16 | (95 << 15));
            levels |= 1 << k.Level;
        }
        Check((levels & 30) == 30, "Four spark levels");
        float speed = k.Speed;
        Step(drift, 1);
        Check(k.Turbo > drift.Time + 2 && k.Slide == 0 && k.Speed > speed, "Gold mini turbo");
        Check(k.TurboLevel == 4 && k.Turbo == drift.Time + k.TurboDuration, "Turbo gauge lost released level");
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
            Step(sim, 1, 13);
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
        var wallTrack = Runway();
        wallTrack.Walls = new[] { new SimWall { Start = 20, End = 180, Side = 1 } };
        var wall = Trial(wallTrack);
        var k = wall.Karts[0];
        Warp(wall, k, 30, 5.6f, 41);
        Step(wall, 1 | (4 << 5)); Step(wall, 1, 70);
        Check(k.Wall == 1 && k.WallPower > 0.5f && k.Height > 1.4f, "Wall ride");
        Step(wall, 1 | (1 << 5));
        Check(k.Wall == 0 && k.Air > 0 && k.Chain == 1, "Trick off wall");
        Step(wall, 1, 53);
        Check(k.Air == 0 && k.Boost > wall.Time + 1 && k.Lane < 6, "Wall trick boost");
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
        var seen = new bool[13];
        seen[first] = true;
        for (int i = 1; i < seen.Length; i++)
        {
            sim.RollItem(a);
            Check(!seen[a.Item], "Repeated item in a bag");
            seen[a.Item] = true;
        }
        Warp(sim, a, 150, 0);
        Warp(sim, b, 139, -2); b.Shield = sim.Time + 4;
        Warp(sim, c, 131, 3);
        a.Item = 11; a.Ready = 0;
        sim.Step(mask);
        Check(sim.Items.Count == 1 && sim.Items[0].Lane > 0 && sim.Items[0].Distance < 150, "Rear targeting and shield");
        a.Item = 12;
        sim.Step(mask);
        Check(sim.Items.Count == 2, "Pumpkin");
        sim.Items[1].Lane = 6.35f;
        sim.Items[1].Side = 1;
        mask[0] = 0;
        sim.Step(mask);
        Check(sim.Items[1].Side == -1 && sim.Items[1].Lane < 6.4f, "Bounce");
        a.Item = 6; mask[0] = 64 << 5;
        sim.Step(mask);
        Check(b.Hit == 0 && c.Hit > sim.Time && sim.Items.Count == 0, "Cowbell");
        a.Item = 5;
        sim.Step(mask);
        Check(a.Shield > sim.Time + 4.9f && a.Boost > sim.Time, "Lucky shoe");
        mask[0] = 0;
        Warp(sim, a, 107.8f, 4);
        a.Magnet = sim.Time + 6;
        sim.Step(mask);
        Check(a.Coins == 1 && !sim.Coins[0].Active, "Magnet");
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

    static void Windup()
    {
        var sim = new SimRace(Track(0), new[] { 0, 1, 2, 3, 4, 5 });
        var inputs = new int[6];
        for (int j = 0; j < 180; j++) sim.Step(inputs);
        SimHeckler h = sim.Hecklers[0];
        Warp(sim, sim.Karts[0], h.Distance - 36, -2, 32);
        sim.Step(inputs);
        for (int j = 0; j < 10; j++) sim.Step(inputs);
        Check(h.Windup > 0 && h.ThrowTime < 0, "Missing throw cue");
        float committed = h.Aim;
        Warp(sim, sim.Karts[0], h.Distance - 100, 3, 0);
        for (int j = 0; j < 18; j++) sim.Step(inputs);
        Check(h.Throws == 1 && sim.Items.Count == 1, "Toss release");
        SimItem can = sim.Items[0];
        Check(can.Type == 13 && can.Owner == -1 && can.Lane == committed && Math.Abs(committed + 2) < 0.05f, "Can target changed after windup");
        float release = can.Y;
        for (int j = 0; j < 18; j++) sim.Step(inputs);
        Check(can.Y > release + 0.65f, "Can has no launch arc");
        for (int j = 0; j < 30; j++) sim.Step(inputs);
        SimPose goal = sim.Sample(h.Distance, committed);
        Check(Math.Abs(can.X - goal.X) + Math.Abs(can.Z - goal.Z) < 0.01f && can.Y < release, "Can landing");
        Warp(sim, sim.Karts[0], h.Distance - 0.1f, -2, 9);
        sim.Step(inputs);
        Check(sim.Karts[0].Hit > sim.Time && sim.Items.Count == 0, "Can contact");
        Check(h.Throws == 1, "Repeated windup during cooldown");
    }

    static void Deadline()
    {
        var sim = new SimRace(Runway(), new[] { 1, 2 });
        var controls = new[] { 0, 0 };
        for (int i = 0; i < 180; i++) sim.Step(controls);
        Warp(sim, sim.Karts[0], sim.Length * 3 - 0.2f, 0, 45);
        sim.Step(controls);
        Check(!sim.Complete && sim.Karts[0].Finished > 0 && sim.Deadline >= 30, "Premature race end");
        for (int i = 0; i < 1801; i++) sim.Step(controls);
        Check(sim.Complete && sim.Order[0] == 0 && sim.Karts[1].Finished < 0, "Deadline");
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
        for (int i = 0; i < track.Cuts.Length; i++)
        {
            SimCut c = track.Cuts[i];
            var sim = Trial(track);
            SimKart r = sim.Karts[0];
            Warp(sim, r, sim.Length + c.Start - 0.15f, c.Lane, 45);
            Step(sim, 1);
            Check(r.Cut == i && Math.Abs(r.Lane) < 0.1f, "Shortcut entrance " + id);
            Warp(sim, r, sim.Length + c.End - 0.15f, 0, 45, i);
            Step(sim, 1);
            Check(r.Cut == -1 && Math.Abs(r.Lane - c.Lane) < 0.15f, "Shortcut exit " + id);
            Check(r.Distance > sim.Length + c.End + 0.4f, "Shortcut join lost overshoot");
        }

        // Drive a full solo trial with packed human inputs. This controller
        // never writes a world position, presses reset or calls the CPU logic.
        var trial = Trial(track, id % 6);
        var human = trial.Karts[0];
        int[] buttons = { 1 };
        while (!trial.Complete && trial.Time < 430)
        {
            SimPose point = trial.Sample(human.Distance + 9 + 0.25f * human.Speed, 0, human.Cut);
            double aim = Math.Atan2(point.X - human.X, point.Z - human.Z) - human.Heading;
            aim = Math.Atan2(Math.Sin(aim), Math.Cos(aim));
            int pressure = (int)Math.Min(255, Math.Abs(aim) * 900);
            buttons[0] = Math.Abs(aim) > 0.38 && human.Speed > 18 ? 2 : 1;
            if (pressure > 3) buttons[0] |= (aim > 0 ? 8 : 4) | (pressure << 15);
            trial.Step(buttons);
        }
        Check(trial.Complete && human.Finished > 0 && human.Lap == 3, "Human trial " + id);
    }

    static void Race(int id)
    {
        var sim = new SimRace(Track(id), new int[0], 27);
        int cuts = 0, jumps = 0, hits = 0, tosses = 0;
        var cut = new int[6];
        for (int i = 0; i < 6; i++) cut[i] = -1;
        while (!sim.Complete && sim.Time < 420)
        {
            sim.Step(null);
            for (int i = 0; i < sim.Karts.Length; i++)
            {
                SimKart r = sim.Karts[i];
                Check(float.IsFinite(r.X + r.Y + r.Z + r.Speed + r.Pitch + r.Yaw + r.Roll), "Invalid kart pose");
                if (cut[i] < 0 && r.Cut >= 0) cuts++;
                if (r.Landed == sim.Time) jumps++;
                if (r.Hit > sim.Time && r.LastHit == sim.Time) hits++;
                cut[i] = r.Cut;
            }
        }
        foreach (SimHeckler h in sim.Hecklers) tosses += h.Throws;
        Console.WriteLine("Course {0,2}   {1,6:F1}–{2,6:F1}s   {3} cuts   {4} jumps   {5} hits   {6} cans", id,
            sim.Karts[sim.Order[0]].Finished, sim.Time, cuts, jumps, hits, tosses);
        foreach (SimKart r in sim.Karts)
        {
            if (r.Finished < 0) Console.WriteLine("DNF " + r.Id + " d " + r.Distance + " speed " + r.Speed + " cut " + r.Cut + " lane " + r.Lane);
        }
        Check(sim.Complete, "Incomplete CPU race on " + id);
        Check((id < 9 && id != 3) == (tosses > 0), "Wrong heckler region");
        Check(cuts > 0 && jumps > 0 && hits > 0, "Missing activities");
        for (int i = 0; i < 6; i++)
        {
            var r = sim.Karts[sim.Order[i]];
            Check(r.Place == i + 1 && r.Lap == 3 && r.Finished > 0, "Standings");
            if (i > 0) Check(r.Finished >= sim.Karts[sim.Order[i - 1]].Finished, "Finish order");
        }
    }

    static void Main()
    {
        Drive();
        Stunts();
        Pickups();
        Replay();
        Windup();
        DraftAndContact();
        SplitRace();
        Deadline();
        for (int id = 0; id < 12; id++)
        {
            Routes(id);
            Race(id);
        }
        Console.WriteLine("All 12 packed-input trials and 72 CPU finishes passed.");
    }
}
