using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    static void PartyTests()
    {
        var layout = SimRace.DefaultPartyLayout;
        var race = new SimRace(Runway(),new[] {6},23u,true,partyLayout:layout);
        layout[0] = SimStation.Pop;
        Check(race.Stations.Select(s => s.Type).SequenceEqual(new[] {0,1,2,0,1,2}) &&
            !race.Gates.Any(), "A saved edit changed a running race");
        Check(!new SimRace(Runway(),new[] {6}).Stations.Any(), "Unexpected party in a classic race");
        foreach (var bad in new[] {new[] {0,1,2}, new[] {0,1,2,0,1,3}, new[] {-1,0,1,1,2,2}})
        {
            bool rejected = false;
            try { new SimRace(Runway(),new[] {6},partyLayout:bad); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "Invalid layout accepted");
        }

        var ramp = race.Stations[0];
        var k = race.Karts[0];
        Step(race,0,180);
        Warp(race,k,ramp.D - .1f,0,48);
        Step(race,1);
        Check(k.OnRamp && k.UpcomingStation == 0 && k.StationGap == 0, "Hands-free ramp entry");
        for (int i = 0; i < 60 && k.Stars == 0; i++) Step(race,1);
        var hoop = race.StationTarget(ramp);
        Check(k.Air > 0 && Math.Abs(k.Z - hoop.Z) < 1 && Math.Abs(k.Y + 1 - hoop.Y) < 2 &&
            k.Stars == 1 && k.HasStar(0) && k.StarAt == race.Time && k.UpcomingStation == 1,
            "Hoop credit must coincide with an airborne crossing");
        Step(race,1,60);
        var next = race.Stations[3];
        Warp(race,k,next.D + 17.9f,0,48);
        Step(race,1);
        Check(k.Stars == 1 && !k.HasStar(3), "A ground-level drive under the hoop earned a star");
        PartyGates();
        PartyPaint();
        Console.WriteLine("Block Party layout, ramp, turbo gates and independent balloon targets passed.");
    }

    static void PartyGates()
    {
        var race = new SimRace(Runway(),Everyone,partyLayout:Enumerable.Repeat(SimStation.Gate,6).ToArray());
        int[] controls = Hold(3);
        for (int i = 0; i < 4; i++) controls[i] = 1;
        for (int i = 0; i < 180; i++) race.Step(controls);
        float d = race.Stations[0].D;
        var left = race.Karts[0];
        var right = race.Karts[1];
        Warp(race,left,d - .1f,-4.2f,40);
        Warp(race,right,d - .1f,4.2f,40);
        Warp(race,race.Karts[2],d - .1f,-9,40);
        Warp(race,race.Karts[3],d - .1f,9,40);
        race.Step(controls);
        Check(left.Stars == 1 && right.Stars == 1 && left.StarSlot == 0 && right.StarSlot == 1 &&
            left.Boost > race.Time && right.Boost == left.Boost && left.Speed > 43 && right.Speed > 43,
            "Both lanes should reward simultaneous drivers");
        Check(race.Karts.Skip(2).All(k => k.Stars == 0 && k.Boost == 0), "Gate awarded to a spectator");
        float boost = left.Boost;
        Warp(race,left,d - .1f,0,40);
        race.Step(controls);
        Check(left.Stars == 1 && left.Boost == boost, "Repeated gate crossing rewarded twice");
    }

    static void PartyPaint()
    {
        var layout = Enumerable.Repeat(SimStation.Pop,6).ToArray();
        var race = new SimRace(Runway(),Everyone,partyLayout:layout);
        var station = race.Stations[0];
        var controls = Hold(3);
        for (int i = 0; i < 180; i++) race.Step(controls);
        // Two players aim through the same lane, a third and fourth each
        // take an outside balloon. Fire again before the first shots arrive.
        int[] slots = {1,1,0,2};
        var stand = race.GunPickups.First(p=>p.Gun==SimRace.SMG);
        foreach (var driver in race.Karts.Take(slots.Length))
        {
            driver.Running=true;
            controls[driver.Seat]=0;
            Warp(race,driver,stand.Distance,stand.Lane,0);
        }
        race.Step(controls);
        Check(race.Karts.Take(slots.Length).All(driver => driver.Gun == SimRace.SMG),
            "A shared stand failed to equip every nearby driver");
        for (int i = 0; i < slots.Length; i++)
        {
            race.Karts[i].Exploring=false;
            Warp(race,race.Karts[i],station.D - 50 + 5*i, (slots[i] - 1)*5.5f,0);
        }
        int pops = 0;
        for (int tick = 0; tick < 130; tick++)
        {
            for (int i = 0; i < slots.Length; i++)
                controls[i] = tick == 0 || tick == SimRace.GunCooldown(SimRace.SMG) ? Paint : 0;
            race.Step(controls);
            if (tick == 0)
                Check(race.Rounds.Count == 4 && race.Karts.All(k => k.Stars == 0), "Instant balloon score");
            foreach (var ball in race.Rounds)
            {
                if (ball.Station < 0 || ball.Ended != race.Tick) continue;
                pops++;
                var target = race.StationTarget(station,ball.Slot);
                var p = ball.At;
                double distance = Math.Sqrt(Math.Pow(p.X-target.X,2)+Math.Pow(p.Y-target.Y,2)+Math.Pow(p.Z-target.Z,2));
                Check(ball.Contact && !ball.Hit && ball.Target == -1 && ball.Station == 0 &&
                    Math.Abs(distance - 2.03) < .02, "Balloon contact outside the target");
            }
        }
        Check(pops == 4 && race.Karts.Sum(k => k.Stars) == 4 && race.Karts.All(k => k.PaintTags == 0),
            "Duplicate balloon, intercepted paint or shared star");
        foreach (var k in race.Karts.Take(4))
            Check(k.Stars == 1 && k.StarSlot == slots[k.Seat] && k.StarStation == 0 && k.UpcomingStation == 1,
                "Incorrect balloon feedback for seat " + k.Seat);

        var blocked = new SimRace(Runway(),new[] {6},trial:true,partyLayout:layout);
        Step(blocked,3,180);
        Step(blocked,Board);
        blocked.Karts[0].Gun=SimRace.SMG;
        Warp(blocked,blocked.Karts[0],station.D - 50,0,0);
        blocked.AddSolid(0,station.D - 20,10,1,0,0,15);
        Step(blocked,Paint,100);
        Check(blocked.Karts[0].Stars == 0, "Paint went through cover");
    }

    // Opt-in full course laps. Holding the action in a kart cannot pop balloons.
    static void PartyCourse(int id)
    {
        var track = Track(id);
        var race = new SimRace(track,new[] {6,7,8,9},23,engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
        var custom = new[] {2,2,1,1,0,0};
        var other = new SimRace(track,new[] {9},91u,partyLayout:custom);
        Check(race.GunPickups.Select(p => p.Gun).Distinct().Count() == 10 &&
            race.GunPickups.Concat(race.PrizeBoxes).All(p =>
                p.Distance > 0 && p.Distance < race.Length && !race.SolidAt(p.At.X,p.At.Y,p.At.Z)), "Missing or blocked paint stand on " + id);
        Check(race.Stations.Length == 6 && !race.Gates.Any() &&
            other.Stations.Select(s => s.Type).SequenceEqual(custom), "Unexpected course layout " + id);
        foreach (var s in race.Stations)
        {
            float d = s.D;
            Check(d == other.Stations[s.Index].D && (s.Index == 0 || d - race.Stations[s.Index-1].D >= 150) &&
                track.Cuts.All(c => d <= c.Start - 48 || d >= c.End + 55) &&
                track.Pads.All(p => p.Type == 0 ? d <= p.D - 25 || d >= p.D + 15 : d <= p.D - 48 || d >= p.D + p.Size + 55),
                $"Overlapping or unstable station {id}/{s.Index}");
            var target = race.StationTarget(s);
            Check(!race.SolidAt(target.X,target.Y,target.Z,1.8f), $"Scenery blocking {id}/{s.Index}");
        }
        int[] controls = {1,Paint | 1,1,Paint | 1};
        while (!race.Complete && race.Time < RaceBudget(226,50)) race.Step(controls);
        Check(race.Complete && race.Karts.Take(4).All(k => k.Finished > 0), "Unfinished party " + id);
        foreach (var k in race.Karts)
        {
            // Paint from the air pops star balloons just like paint on foot.
            Check((k.Stars == 4 || k.Flights > 0) && race.Stations.All(s => k.HasStar(s.Index) ==
                (s.Type != SimStation.Pop) || s.Type == SimStation.Pop && k.Flights > 0), $"Wrong stars on course {id}, seat {k.Seat}: {string.Join(",",race.Stations.Where(s=>!k.HasStar(s.Index)).Select(s=>s.Index))}");
        }
        Console.WriteLine($"Party {id,2}, four players and two rivals passed in {race.Time:F1}s.");
        if (id == SimRace.CloudCarnival || id == SimRace.PumpkinParade) PlaygroundSolo(track);
    }

    // A family can fill every slot with a favorite activity. Drive the
    // resulting laps holding gas, with the action button on balloon laps.
    static void PlaygroundSolo(SimTrack track)
    {
        Check(track.Landmarks.Length == 14 && track.Landmarks.Select(l => l.Name).Distinct().Count() == 14,
            "Missing bonus course sights " + track.Id);
        foreach (int type in new[] { SimStation.Ramp, SimStation.Pop, SimStation.Gate })
        {
            int[] layout = Enumerable.Repeat(type, SimRace.PartyCount).ToArray();
            var race = new SimRace(track,new[] {6},17,engineCC:50,partyLayout:layout);
            var input = new[] {type == SimStation.Pop ? Paint | 1 : 1};
            while (!race.Complete && race.Time < RaceBudget(180,50)) race.Step(input);
            var player = race.Karts[0];
            Check(player.Finished > 0 && player.Recoveries == 0 && player.Stars == (type==SimStation.Pop?0:SimRace.PartyCount),
                $"Course {track.Id} solo, activity {type}, {player.Stars} stars, {player.Recoveries} recoveries");
        }
    }
}
