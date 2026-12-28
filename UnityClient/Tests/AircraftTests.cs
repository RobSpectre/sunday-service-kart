using System;
using System.Linq;
using System.Threading.Tasks;
using SundayServiceKart;

static partial class SimulationTests
{
    const int Fire = 64 << 5, Leave = 32 << 5, Climb = 16, GasOn = 1;
    static readonly int[] Biplanes = { 0,1,4,5,8,12,13,16,20,23,26 };

    static ParallelOptions Threads => new ParallelOptions { MaxDegreeOfParallelism = 4 };

    // A quiet race: everyone else is parked on the grid for good.
    static SimRace Airshow(int id, int humans = 1, int cc = 100, bool help = true, bool party = false)
    {
        var race = new SimRace(Track(id),Enumerable.Range(0,humans).ToArray(),27,engineCC:cc,
            partyLayout:party ? SimRace.DefaultPartyLayout : null);
        while (race.Time < .1f) race.Step(new int[humans]);
        foreach (var k in race.Karts)
        {
            if (k.Seat >= humans) k.Finished = .1f;
            k.SteeringAssist = help;
        }
        return race;
    }

    static int[] Keys(int humans, int seat, int bits)
    {
        var keys = new int[humans];
        keys[seat] = bits;
        return keys;
    }

    // Walk the last metres and press the button, like a player would.
    static SimKart Pilot(SimRace race, int index = 0, int seat = 0)
    {
        var k = race.Karts[seat];
        var a = race.Aircraft[index];
        Warp(race,k,a.Distance,Math.Sign(a.Lane)*8,0);
        // The preceding lap can now end mid-jump at the slower class speed.
        k.Air=k.Height=k.VerticalSpeed=0;
        race.Step(Keys(race.Humans,seat,Leave));
        Check(k.Running && !k.Piloting,"Did not hop out first");
        k.X = a.Spot.X+3; k.Y = a.Spot.Y; k.Z = a.Spot.Z+3;
        race.Step(Keys(race.Humans,seat,Leave));
        Check(k.Piloting && k.Aircraft == index && a.Pilot == seat && k.Running,"Could not take the "+a.Name);
        return k;
    }

    static int Mash(ref uint state, int tick, ref int held)
    {
        if (tick%19 != 0) return held;
        state = unchecked(state*1664525u+1013904223u);
        uint v = state >> 7;
        held = (int)(v & 31);
        int press = 0;
        if ((v & 0x60) == 0x60) press |= 2 << 5;
        if ((v & 0x180) == 0x180) press |= 4 << 5;
        if ((v & 0x600) == 0x600) press |= 17 << 5;
        if ((v & 0x1800) == 0) press |= 8 << 5;
        if ((v & 0x6000) == 0) held |= Fire;
        return held | press;
    }

    static void ParkingSpots()
    {
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            var race = new SimRace(Track(id),new[] { 0 },27);
            if (id == 7) { Check(race.Aircraft.Length == 0,"New Rochelle has no aircraft"); continue; }
            int kind = Biplanes.Contains(id) ? SimAircraft.Biplane : SimAircraft.Gyrocopter;
            Check(race.Aircraft.Length == 2 && race.Aircraft.All(a=>a.Kind == kind),"Wrong aircraft on "+id);
            for (int i = 0; i < 2; i++)
            {
                var a = race.Aircraft[i];
                float part = a.Distance/race.Length;
                Check(i == 0 ? part > .07f && part < .39f : part > .52f && part < .8f,$"Spot {i} at {part:F2} on course {id}");
                Check(Math.Abs(a.Lane) < 40 && Math.Abs(a.Lane) > 19,"Not a short run beside the road on "+id);
                var other = race.Aircraft[1-i];
                race.Aircraft[1-i] = null;
                race.Aircraft[i] = null;
                Check(race.SpotClear(a.Distance,a.Lane,kind,out _),$"Spot {i} is not clear on course {id}");
                race.Aircraft[i] = a;
                race.Aircraft[1-i] = other;
            }
        }
        Check(Trial(Track(0)).Aircraft.Length == 0,"Aircraft in a time trial");
        Console.WriteLine("Two clear parking spots on each of 26 courses.");
    }

    // Never stuck, never lost, never through a wall, never off the map and
    // never faster than its own speed, whatever a child does with the pad.
    static void SafeFlights()
    {
        Parallel.For(0,2*SimRace.CourseCount,Threads,n =>
        {
            int id = n/2;
            if (id == 7) return;
            bool help = n%2 == 0;
            int cc = new[] { 50,100,200 }[(id+n)%3];
            var race = Airshow(id,1,cc,help);
            var k = Pilot(race,id%2);
            var a = race.Aircraft[id%2];
            uint state = (uint)(n*7919+5);
            int held = GasOn, stops = 0, wedged = 0;
            for (int t = 0; t < 60*50; t++)
            {
                if (!k.Piloting) { stops++; break; }
                a.Fuel = 1000;
                float x = k.X, z = k.Z, was = k.RaceDistance;
                race.Step(new[] { t < 600 ? GasOn : Mash(ref state,t,ref held) });
                if (!k.Piloting) continue;
                float moved = (float)Math.Sqrt((k.X-x)*(k.X-x)+(k.Z-z)*(k.Z-z));
                string at = $" on course {id}, {cc}cc, help {help}, tick {t}, {k.AirStation:F0} m, lane {k.AirLane:F0}";
                Check(k.RaceDistance-was < moved*1.04f+.01f && k.RaceDistance >= was-.01f,"Free distance"+at);
                Check(moved < race.FlightSpeed(a.Kind)*1.35f/60+.3f,"Jumped"+at);
                Check(!race.SolidAt(k.X,k.Y,k.Z,1.9f) && !race.SolidAt(k.X,k.Y+2,k.Z,1.9f),"Inside a wall"+at);
                Check(race.TerrainPose(k.X,k.Z,0,k.Y).Y < k.Y+.3f,"Under the ground"+at);
                Check(Math.Abs(k.AirLane) < (help ? 60 : 200) && k.Height < 95,"Lost"+at);
                Check(float.IsFinite(k.X+k.Y+k.Z+k.Roll+k.Pitch+k.Yaw),"Bad pose"+at);
                wedged = moved < .02f && k.AirSpeed > 8 ? wedged+1 : 0;
                Check(wedged < 200,"Stuck"+at);
            }
            Check(stops <= (help ? 0 : 1),"Gave up in the air on course "+id);
            if (k.Piloting) race.Step(new[] { Leave });
            BackInTheKart(race,k,"course "+id);
        });
        Console.WriteLine("Flew every course at all speeds, with and without help, without a scratch on the rules.");
    }

    // From the button to a rolling kart in at most three seconds, on dry
    // road, with no distance for the fall.
    static void BackInTheKart(SimRace race, SimKart k, string where)
    {
        Check(k.Falling && !k.Piloting,"No parachute on "+where);
        float distance = k.RaceDistance, from = race.Time;
        while (k.Falling)
        {
            race.Step(new int[race.Humans]);
            Check(!k.Falling || k.RaceDistance == distance,"Paid for falling on "+where);
        }
        Check(race.Time-from < 3 && !k.Running && k.Speed > 5,"Slow way back on "+where);
        Check(Math.Abs(k.Lane) < SimRace.Pavement && race.DryLand(k.X,k.Z) && !race.SolidAt(k.X,k.Y,k.Z),"Landed off the road on "+where);
        Check(Math.Abs(k.RaceDistance-distance) < 2.5f,"Landed somewhere else on "+where);
        race.Step(new int[race.Humans].Select(b=>GasOn).ToArray());
    }

    // A lap in the air against a lap of the middle of the field.
    static void NeverTheFastestWay()
    {
        var worst = new float[2];
        var least = new[] { 9f,9f };
        object gate = new object();
        Parallel.For(0,SimRace.CourseCount*3,Threads,n =>
        {
            int id = n/3, cc = new[] { 50,100,200 }[n%3];
            // Every course at 100cc, and the other classes in turn.
            if (id == 7 || cc != 100 && id%6 != (cc == 50 ? 0 : 3)) return;
            var field = new SimRace(Track(id),Array.Empty<int>(),27,engineCC:cc);
            foreach (var a in field.Aircraft) a.ReadyTick = int.MaxValue;
            while (field.Karts.Count(k=>k.Lap > 2) < 6) field.Step(null);
            float driving = 2*field.Length/field.Time;
            var race = Airshow(id,1,cc);
            var pilot = Pilot(race);
            var plane = race.Aircraft[0];
            float lap = 0;
            int ticks = 0;
            while (lap < field.Length)
            {
                float was = pilot.RaceDistance;
                plane.Fuel = 1000;
                race.Step(new[] { GasOn });
                lap += pilot.RaceDistance-was;
                Check(pilot.Piloting && ++ticks < 60*300,"Stuck on course "+id);
            }
            float share = field.Length/(ticks/60f)/driving;
            Check(share < 1,$"Flying beats driving on course {id} at {cc}cc: {share:F2}");
            Check(share > (plane.Kind == 0 ? .84f : .74f),$"Too slow on course {id} at {cc}cc: {share:F2}");
            lock (gate)
            {
                worst[plane.Kind] = Math.Max(worst[plane.Kind],share);
                least[plane.Kind] = Math.Min(least[plane.Kind],share);
            }
        });
        Console.WriteLine($"A lap in the air at {least[0]:P0} to {worst[0]:P0} (biplane) and {least[1]:P0} to {worst[1]:P0} (gyrocopter) of a middling kart.");
    }

    static void AltitudeControl()
    {
        foreach (int id in new[] { 0, 3 })
        foreach (bool help in new[] { true, false })
        {
            var race = Airshow(id,help:help);
            var k = Pilot(race);
            string at = race.Aircraft[0].Name+" with assist "+help;
            // Get above scenery first. Obstacle avoidance can raise a low
            // flight above the requested height even with steering help off.
            Step(race,Climb,75);
            Step(race,0,90);
            float start = k.Height, initial = k.AirHold;
            Step(race,Climb | SimRace.FineLiftBit,60);
            Check(Math.Abs(k.AirHold-initial-5.5f) < .01f && k.Height > start+1,"Fine climb failed for "+at);
            Step(race,Climb,60);
            Step(race,0,60);
            float high = k.Height;
            Check(Math.Abs(k.AirHold-initial-16.5f) < .01f && high > start+10,"Climb or hold failed for "+at);
            Step(race,2 | SimRace.FineLiftBit,60);
            Check(Math.Abs(k.AirHold-initial-11) < .01f && k.Height < high-1,"Fine descent failed for "+at);
            Step(race,2,60);
            Step(race,0,60);
            Check(k.Piloting && Math.Abs(k.AirHold-initial) < .01f && k.Height < high-10,"Dive or hold failed for "+at);
            if (k.AircraftKind == SimAircraft.Gyrocopter) Check(k.GroundSpeed < .5f,"Vertical input broke hover");
        }
        Console.WriteLine("Both aircraft climb, dive and hold height at two lift rates with assist on and off.");
    }

    static void TakingAndLeaving()
    {
        var race = Airshow(0,2);
        var a = race.Aircraft[0];
        var k = Pilot(race);
        var late = race.Karts[1];
        Warp(race,late,a.Distance,Math.Sign(a.Lane)*8,0);
        race.Step(new[] { 0,Leave });
        late.X = a.Spot.X; late.Z = a.Spot.Z; late.Y = a.Spot.Y;
        Check(race.AircraftInReach(late) == null,"Offered a taken aircraft");
        // Mashing the button cannot throw anyone straight out again.
        for (int i = 0; i < 40; i++) race.Step(new[] { GasOn | Leave,0 });
        Check(k.Piloting,"A hurried thumb left the aircraft");
        for (int i = 0; i < 200; i++) race.Step(new[] { GasOn,0 });
        Check(k.Height > 2.4f && k.Height < 12 && k.Distance > a.Distance+80,"No take-off");
        for (int i = 0; i < 60; i++) race.Step(new[] { GasOn | Climb,0 });
        float high = k.Height;
        for (int i = 0; i < 60; i++) race.Step(new[] { GasOn,0 });
        Check(high > 12 && Math.Abs(k.Height-high) < 5,"Height is not held");
        for (int i = 0; i < 180; i++) race.Step(new[] { GasOn | 2,0 });
        Check(k.Height > 1.9f && k.Height < 4.5f,"No low pass");
        // Hands off: a biplane cruises.
        for (int i = 0; i < 240; i++) race.Step(new[] { 0,0 });
        Check(k.GroundSpeed > .4f*race.FlightSpeed(0) && k.GroundSpeed < .75f*race.FlightSpeed(0),"No safe cruise");
        race.Step(new[] { Leave,0 });
        BackInTheKart(race,k,"the way down");
        Check(!race.AircraftReady(a) && a.Pilot < 0,"Aircraft back too soon");
        int left = a.LeftTick;
        while (!race.AircraftReady(a)) race.Step(new[] { GasOn,0 });
        Check(race.Tick-left == 15*60,"Not back on its spot after fifteen seconds");

        // A gyrocopter hovers, and its tank runs dry after 35 seconds.
        race = Airshow(3);
        k = Pilot(race,1);
        for (int i = 0; i < 300; i++) race.Step(new[] { GasOn });
        for (int i = 0; i < 400; i++) race.Step(new[] { 0 });
        Check(k.GroundSpeed < .5f && k.Piloting && k.Height > 2,"No hover");
        for (int i = 0; i < 40; i++) race.Step(new[] { 4 });
        Check(k.GroundSpeed < 1.5f && Math.Abs(k.AirTurn) > .8f,"Cannot turn on the spot");
        while (k.Piloting) race.Step(new[] { GasOn });
        Check(Math.Abs(race.Tick-race.Aircraft[1].TakenTick-SimAircraft.MaxFuel) < 3 && k.Falling,"Wrong tank size");
        BackInTheKart(race,k,"an empty tank");
        // Nobody who was thrown out may skip the run back.
        k.Running = k.MustReturn = true;
        k.X = race.Aircraft[0].Spot.X; k.Y = race.Aircraft[0].Spot.Y; k.Z = race.Aircraft[0].Spot.Z;
        Check(race.AircraftInReach(k) == null,"Skipped the run back");
        Console.WriteLine("Taking, flying, hovering, running dry and bailing out passed.");
    }

    // Laps count in the air, the flag never does.
    static void LapsAndTheFlag()
    {
        foreach (int id in new[] { 1,3,22,25 })
        {
            var race = Airshow(id);
            var k = Pilot(race,1);
            var a = race.Aircraft[1];
            int laps = 0;
            for (int i = 0; i < 60*600 && k.Piloting; i++)
            {
                a.Fuel = 1000;
                int lap = k.Lap;
                float was = k.Distance;
                race.Step(new[] { GasOn });
                if (k.Lap == lap) continue;
                laps++;
                Check(k.Lap == lap+1 && was > race.Length-3 && k.Distance < 3,"Lap line on course "+id);
            }
            Check(laps == 2 && k.Lap == SimRace.Laps && k.Falling,"Not set down for the finish on course "+id);
            Check(k.Distance > race.Length-352 && k.Distance < race.Length-340,"Set down in the wrong place on course "+id);
            while (k.Falling) race.Step(new[] { GasOn });
            Check(!k.Running && k.Speed > .85f*k.TopSpeed && k.Message.Contains("finish"),"Not at racing speed on course "+id);
            // No second flight this late.
            k.X = a.Spot.X; k.Y = a.Spot.Y; k.Z = a.Spot.Z; k.Running = true;
            a.ReadyTick = 0;
            Check(race.AircraftInReach(k) == null,"A flight on the last stretch");
            k.Running = false;
            Warp(race,k,race.Length-300,0,60);
            while (k.Finished < 0 && race.Time < 900) race.Step(new[] { GasOn });
            Check(k.Finished > 0 && !k.Aloft && !k.Running,"No finish on course "+id);
        }
        // Skipping a hairpin is allowed, but it does not pay.
        var free = Airshow(3,1,100,false);
        var pilot = Pilot(free);
        var other = free.Sample(free.Aircraft[0].Distance+420);
        pilot.X = other.X; pilot.Y = other.Y+8; pilot.Z = other.Z;
        pilot.Heading = other.Yaw;
        pilot.AirStation = free.Aircraft[0].Distance+420;
        float start = pilot.Distance;
        for (int i = 0; i < 60; i++) free.Step(new[] { GasOn });
        Check(pilot.Distance-start < 60,"A short cut paid out");
        Console.WriteLine("Laps in the air, the set-down before the flag and cut corners passed.");
    }

    static void DogFights()
    {
        foreach (int id in new[] { 12,24 })
        {
            // A kart on the road ahead. Both guns find it with a held button.
            var race = Airshow(id,3);
            var k = Pilot(race);
            var a = race.Aircraft[0];
            var kart = race.Karts[1];
            var walker = race.Karts[2];
            kart.SteeringAssist = true;
            for (int i = 0; i < 150; i++) race.Step(new[] { GasOn,0,0 });
            Warp(race,kart,k.Distance+90,k.AirLane*.5f,0);
            Warp(race,walker,race.Length*.5f,0,0);
            kart.Shield = walker.Shield = 0;
            int hits = kart.StainCount;
            for (int i = 0; i < 80; i++) race.Step(new[] { GasOn | Fire,0,0 });
            Check(kart.StainCount > hits && kart.TaggedAt > 0 && k.PaintTags > 0,"Missed a sitting duck on "+id);
            Check(race.Rounds.All(r=>r.Seat != 0 || r.Gun == (a.Kind == 0 ? SimRace.Laser : SimRace.Beam)),"Wrong paint");

            // A balloon straight down onto someone who drives below.
            race = Airshow(id,3);
            k = Pilot(race);
            a = race.Aircraft[0];
            kart = race.Karts[1];
            walker = race.Karts[2];
            for (int i = 0; i < 240; i++) race.Step(new[] { GasOn,0,0 });
            Warp(race,kart,k.Distance+2,k.AirLane,0);
            Warp(race,walker,k.Distance+4,k.AirLane+2,0);
            walker.Running = true;
            walker.ParkedPose = race.Sample(50);
            race.Step(new[] { GasOn | SimRace.DiscardBit,0,0 });
            Check(race.Items.Count(o=>o.Type == SimRace.Splash && o.Dropped) == 1,"No balloon");
            race.Step(new[] { GasOn | SimRace.DiscardBit,0,0 });
            Check(race.Items.Count == 1,"Two balloons at once");
            for (int i = 0; i < 90 && race.Items.Count > 0; i++) race.Step(new[] { GasOn,0,0 });
            Check(kart.StainCount > 0 && walker.StainCount > 0 && race.Items.Count == 0,"Balloon had no effect on "+id);
        }

        // Someone on the ground brings the pilot down, who lands unhurt.
        foreach (int id in new[] { 0,3 })
        {
            var race = Airshow(id,2);
            var k = Pilot(race,0);
            var a = race.Aircraft[0];
            var gunner = race.Karts[1];
            for (int i = 0; i < 200; i++) race.Step(new[] { GasOn,0 });
            int health = k.DriverHP, shots = 0;
            gunner.Gun = SimRace.Gatling;
            gunner.Running = true;
            for (int i = 0; i < 60*12 && k.Piloting; i++)
            {
                var p = race.Sample(k.AirStation-22);
                gunner.X = p.X; gunner.Y = p.Y; gunner.Z = p.Z; gunner.Distance = k.AirStation-22; gunner.Lane = 0;
                gunner.Heading = p.Yaw;
                a.Fuel = 1000;
                race.Step(new[] { GasOn,Fire });
                shots++;
            }
            Check(k.Falling && a.Popped && a.HP == 0 && a.StainCount > 5,"Never shot down on "+id);
            Check(k.DriverHP == health && !k.MustReturn && gunner.PaintTags > 5,"The pilot was hurt on "+id);
            BackInTheKart(race,k,"a popped aircraft");
            while (!race.AircraftReady(a)) race.Step(new[] { GasOn,0 });
            Check(race.Tick-a.LeftTick == SimAircraft.Rest,"Wrong rest for a popped aircraft");
            Pilot(race,0);
            Check(a.HP == SimAircraft.MaxHP && a.Fuel > SimAircraft.MaxFuel-3,"A used aircraft came back");
        }

        // One pilot can hit the other, a roll makes the paint miss, and the
        // storm chaser reaches a leader in the air.
        {
            var race = Airshow(12,2);
            var k = Pilot(race,0,0);
            var b = Pilot(race,1,1);
            for (int i = 0; i < 160; i++) race.Step(new[] { GasOn,GasOn });
            void Line(float gap)
            {
                var p = race.Sample(k.AirStation+gap,k.AirLane);
                b.X = p.X; b.Z = p.Z; b.Y = k.Y; b.Heading = p.Yaw; b.AirStation = k.AirStation+gap; b.AirLane = b.AirGuide = k.AirLane;
                b.AirHold = k.AirHold; b.AirBase = k.AirBase;
            }
            Line(45);
            for (int i = 0; i < 50; i++) race.Step(new[] { GasOn | Fire,GasOn });
            Check(race.Aircraft[1].HP < 100 && race.Aircraft[1].StainCount > 0,"No dog fight");
            for (int i = 0; i < 80; i++) race.Step(new[] { GasOn,GasOn });
            Line(45);
            int hp = race.Aircraft[1].HP;
            race.Step(new[] { GasOn | Fire,GasOn | (2 << 5) });
            Check(race.AirDodging(b),"No barrel roll");
            for (int i = 0; i < SimRace.DodgeTicks-3; i++) race.Step(new[] { GasOn | Fire,GasOn });
            Check(race.Aircraft[1].HP == hp,"Hit in the middle of a roll");

            for (int i = 0; i < 120; i++) race.Step(new[] { GasOn,GasOn });
            float before = b.Height, top = 0;
            race.Step(new[] { GasOn,GasOn | (17 << 5) });
            Check(b.LoopTick == race.Tick,"No loop the loop");
            for (int i = 0; i < SimRace.LoopTicks+20; i++) { race.Step(new[] { GasOn,GasOn }); top = Math.Max(top,b.Height); }
            Check(top > before+4 && Math.Abs(b.Height-before) < 4,"The loop does not come round");

            foreach (var other in race.Karts) if (other != b) other.Shield = float.PositiveInfinity;
            k.Distance = 10;
            b.Distance = Math.Max(b.Distance,40);
            hp = race.Aircraft[1].HP;
            race.Items.Add(new SimItem { Type=SimRace.Chaser, Owner=0, Life=2.85f, StartX=k.X, StartY=k.Y, StartZ=k.Z, X=k.X, Y=k.Y, Z=k.Z });
            for (int i = 0; i < 180; i++) race.Step(new[] { GasOn,GasOn });
            Check(race.Aircraft[1].HP < hp || b.Falling || race.Aircraft[1].Popped,"The storm lost its leader");
        }
        Console.WriteLine("Guns, balloons, rolls, loops, storm and shooting an aircraft down passed.");
    }

    static void HoopsBalloonsAndWater()
    {
        // Straight through a star hoop on the road.
        var race = Airshow(12,party:true);
        var k = Pilot(race);
        var hoop = race.Stations.First(s=>s.Type == SimStation.Ramp && s.D > k.Distance+250);
        for (int i = 0; i < 60*60 && k.Distance < hoop.D+30 && k.Piloting; i++)
        {
            race.Aircraft[0].Fuel = 1000;
            k.AirGuide = 0;
            race.Step(new[] { GasOn | (k.AirHold > 3.4f ? 2 : 0) });
        }
        Check(k.HasStar(hoop.Index),"A flight through the hoop won no star");
        // Star balloons pop from the air as they do on foot.
        race = Airshow(12,party:true);
        k = Pilot(race);
        var cluster = race.Stations.First(s=>s.Type == SimStation.Pop && s.D > k.Distance+250);
        while (k.Distance < cluster.D+5 && k.Piloting)
        {
            race.Aircraft[0].Fuel = 1000;
            race.Step(new[] { GasOn | (cluster.D-k.Distance < 140 ? Fire : 0) });
        }
        Check(k.HasStar(cluster.Index) && race.Karts.Sum(o=>o.Stars) == k.Stars,"No star for a balloon popped from the air");
        // Bail out right over the water.
        int wet = 0;
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            if (id == 7) continue;
            race = Airshow(id);
            for (float d = 60; d < race.Length-60 && wet < 40; d += 90)
                foreach (float lane in new[] { -38f,38f })
                {
                    var p = race.Sample(d,lane);
                    if (race.DryLand(p.X,p.Z)) continue;
                    race.Aircraft[0].ReadyTick = 0;
                    k = race.Karts[0];
                    k.Running = true;
                    k.Shield = 0;
                    race.BoardAircraft(k,race.Aircraft[0]);
                    k.X = p.X; k.Z = p.Z; k.Y = p.Y+12; k.AirStation = k.Distance = d; k.AirLane = lane;
                    race.Aircraft[0].TakenTick = -1000;
                    race.Step(new[] { Leave });
                    BackInTheKart(race,k,"water on course "+id);
                    wet++;
                    break;
                }
        }
        Check(wet > 10,"No water to test");
        Console.WriteLine($"A star hoop and {wet} landings from over the water passed.");
    }

    // Whole races: one machine at a time for the computer, from the back
    // half of the field, never on lap one, and everybody still finishes.
    static void ComputerPilots()
    {
        int flights = 0, tags = 0;
        Parallel.ForEach(new[] { 1,2,6,8,10,13,20,22,25 },Threads,id =>
        {
            int cc = new[] { 50,100,200 }[id%3];
            var race = new SimRace(Track(id),Array.Empty<int>(),id+5,engineCC:cc);
            while (!race.Complete && race.Time < 900)
            {
                var flying = race.Karts.Select(k=>k.Piloting).ToArray();
                race.Step(null);
                Check(race.Karts.Count(k=>k.Piloting) <= 1,"Two computer pilots on "+id);
                foreach (var k in race.Karts)
                {
                    if (!k.Piloting || flying[k.Seat]) continue;
                    Check(k.Lap > 1 && k.Place > 5,"Wrong pilot on "+id);
                    System.Threading.Interlocked.Increment(ref flights);
                }
            }
            Check(race.Complete && race.Karts.All(k=>k.Finished > 0 && !k.Aloft && !k.Running),"Unfinished race on "+id);
            System.Threading.Interlocked.Add(ref tags,race.Karts.Sum(k=>k.PaintTags));
        });
        Check(flights >= 9 && tags > 20,"Computer pilots stayed on the ground");

        // It may paint a player, but never out of the kart.
        {
            var race = new SimRace(Track(0),new[] { 0 },9);
            while (race.Time < 1) race.Step(new[] { 0 });
            var k = race.Karts[0];
            var rival = race.Karts[5];
            int hits = k.StainCount;
            Warp(race,k,900,0,30);
            for (int i = 0; i < 60*40; i++)
            {
                if (!rival.Piloting)
                {
                    rival.Running = true;
                    race.BoardAircraft(rival,race.Aircraft[0]);
                }
                race.Aircraft[0].Fuel = 1000;
                if (i%90 == 0)
                {
                    var p = race.Sample(k.Distance-50,k.Lane);
                    rival.X = p.X; rival.Y = p.Y+7; rival.Z = p.Z; rival.Heading = p.Yaw;
                    rival.AirStation = race.Wrap(k.Distance-50); rival.AirLane = rival.AirGuide = k.Lane;
                }
                foreach (var other in race.Karts) if (other != k && other != rival) other.Shield = float.PositiveInfinity;
                k.Shield = 0;
                race.Step(new[] { GasOn });
                Check(!k.Running && k.DriverHP > 0 && k.KartHP > 0,"Painted out of the race by the computer");
            }
            Check(k.StainCount > hits+5 && Math.Min(k.DriverHP,k.KartHP) < 60,"The computer never hit");
        }

        // The computer takes the seat over in mid-air, flies on and lands.
        foreach (int id in new[] { 5,22 })
        {
            var race = new SimRace(Track(id),new[] { 0,1 },9);
            while (race.Time < 1) race.Step(new[] { 0,0 });
            var k = Pilot(race,0,0);
            for (int i = 0; i < 260; i++) race.Step(new[] { GasOn | (i > 200 ? 4 : 0),1 });
            float was = k.Distance;
            for (int i = 0; i < 60*30; i++)
            {
                race.Step(new[] { -1,1 });
                Check(!k.Exploring && !k.MustReturn,"The computer lost its way on "+id);
            }
            Check(!k.Aloft && !k.Running && (k.Lap > 1 || k.Distance > was+700) && k.Recoveries == 0,"A left seat stayed in the air on "+id);
        }
        Console.WriteLine($"{flights} computer flights with {tags} tags in nine races, and seats taken over in the air.");
    }

    // Walls round both aircraft. Nobody gets in, and nobody keeps trying.
    static void OneTryALap()
    {
        int walks = 0;
        Parallel.ForEach(new[] { 1,8,13,20 },Threads,id =>
        {
            var race = new SimRace(Track(id),Array.Empty<int>(),5);
            foreach (var a in race.Aircraft) race.AddSolid(a.Spot.X,a.Spot.Z,4,4,a.Spot.Yaw,a.Spot.Y-2,a.Spot.Y+9);
            var tried = new System.Collections.Generic.HashSet<(int,int,int)>();
            var goals = race.Karts.Select(k=>k.AirGoal).ToArray();
            while (!race.Complete && race.Time < 900)
            {
                race.Step(null);
                foreach (var k in race.Karts)
                {
                    if (k.AirGoal >= 0 && goals[k.Seat] < 0)
                        Check(tried.Add((k.Seat,k.Lap,k.AirGoal)),$"Seat {k.Seat} went back to a blocked aircraft on course {id}, lap {k.Lap}");
                    goals[k.Seat] = k.AirGoal;
                    Check(!k.Piloting,"Through a wall into an aircraft on "+id);
                }
            }
            Check(race.Complete,"Stuck at a blocked aircraft on "+id);
            System.Threading.Interlocked.Add(ref walks,tried.Count);
        });
        Check(walks > 3,"Nobody set off for an aircraft");
        Console.WriteLine($"{walks} walks to blocked aircraft in four races, one a lap.");
    }

    static void SameFlightEverywhere()
    {
        foreach (int id in new[] { 0,24 })
        {
            string[] ends = new string[2];
            for (int n = 0; n < 2; n++)
            {
                var race = new SimRace(Track(id),new[] { 0,1 },77,engineCC:200);
                while (race.Time < .5f) race.Step(new[] { 0,0 });
                Pilot(race,0,0);
                Pilot(race,1,1);
                uint a = 5, b = 9;
                int x = GasOn, y = GasOn;
                for (int t = 0; t < 60*45; t++) race.Step(new[] { Mash(ref a,t,ref x),Mash(ref b,t+7,ref y) });
                ends[n] = string.Join(";",race.Karts.Select(k=>$"{k.X:R},{k.Y:R},{k.Z:R},{k.Yaw:R},{k.Distance:R},{k.PaintTags},{k.StainCount},{k.Aircraft}"))+
                    string.Join(";",race.Aircraft.Select(p=>$"{p.HP},{p.Fuel},{p.Pilot},{p.LeftTick}"));
            }
            Check(ends[0] == ends[1],"Two machines disagree about a flight on "+id);
        }
        Console.WriteLine("Flights replay exactly.");
    }

    static void AircraftTests()
    {
        ParkingSpots();
        TakingAndLeaving();
        AltitudeControl();
        LapsAndTheFlag();
        DogFights();
        HoopsBalloonsAndWater();
        ComputerPilots();
        OneTryALap();
        SameFlightEverywhere();
        SafeFlights();
        NeverTheFastestWay();
    }
}
