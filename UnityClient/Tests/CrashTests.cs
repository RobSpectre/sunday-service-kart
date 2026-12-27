using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SundayServiceKart;

static partial class SimulationTests
{
    static readonly int[] CrashKinds = { 0,1,2,4,6,7,8,11,12,16,18,19,21,22,
        SimRace.Shot,SimRace.Rammed,SimRace.Bowled,SimRace.PeanutLoop,SimRace.Burst };
    static readonly int[] Classes = { 50,100,200 };

    static void Crashes()
    {
        TurnMaths();
        CrashLimits();
        CrashOffRoad();
        CrashVariety();
        NiceSaves();
        CrashAtTheFlag();
        CrashHandover();
        FootDown();
        CrashManners();
        PassingItOn();
        PeaceInARow();
        Ramming();
        GunBites();
        ShotShoves();
        HardToHit();
        ThrownDrivers();
        MashingRooms();
    }

    static void TurnMaths()
    {
        var random = new Random(5);
        for (int i = 0; i < 2000; i++)
        {
            float yaw = 6.2f*(float)random.NextDouble()-3.1f, pitch = 3*(float)random.NextDouble()-1.5f, roll = 6.2f*(float)random.NextDouble()-3.1f;
            var pose = SimTurn.Pose(yaw,pitch,roll);
            pose.Angles(out float y,out float p,out float r);
            (SimTurn.Pose(y,p,r)*pose.Inverse).Shortest(out float ax,out float ay,out float az);
            Check(Math.Abs(ax)+Math.Abs(ay)+Math.Abs(az) < .01f,$"Attitude {yaw} {pitch} {roll} came back as {y} {p} {r}");
        }
    }

    struct CrashLog
    {
        internal int Count, Smalls, Bigs, Roofs, Doubles;
        internal float Longest, Highest, Farthest, Small, Big, Keep, Least, Most;

        internal void Add(CrashLog other)
        {
            Count += other.Count; Smalls += other.Smalls; Bigs += other.Bigs;
            Roofs += other.Roofs; Doubles += other.Doubles;
            Small += other.Small; Big += other.Big; Keep += other.Keep;
            Longest = Math.Max(Longest,other.Longest);
            Highest = Math.Max(Highest,other.Highest);
            Farthest = Math.Max(Farthest,other.Farthest);
            Least = Count == other.Count ? other.Least : Math.Min(Least,other.Least);
            Most = Math.Max(Most,other.Most);
        }

        internal string Line => $"small {Small/Smalls:F2}s, big {Big/Bigs:F2}s, longest {Longest:F2}s, up to {Highest:F1}m high and {Farthest:F0}m along, " +
            $"keeping {100*Least:F0} to {100*Most:F0}% speed ({100*Keep/Count:F0}% on average), {Roofs} on the roof, {Doubles} turned over twice or more";
    }

    static bool BigCrash(int kind) => kind == 16 || (kind >= 18 && kind < 30) || kind == SimRace.Burst;

    // Thousands of crashes over every course and class, from every sort of
    // hit, at any speed, in cuts, on bridges, beside ramps and just short
    // of the stripe. Whatever happens, they keep to the same limits.
    static void CrashLimits()
    {
        var logs = new CrashLog[SimRace.CourseCount*Classes.Length];
        Parallel.For(0,logs.Length,new ParallelOptions { MaxDegreeOfParallelism = 6 },i =>
            logs[i] = CrashCourse(i/Classes.Length,Classes[i%Classes.Length]));
        var all = default(CrashLog);
        foreach (var log in logs) all.Add(log);
        Check(all.Count == SimRace.CourseCount*Classes.Length*72,"Lost count of the crashes");
        Check(all.Small/all.Smalls > .8f && all.Small/all.Smalls < 1.15f && all.Big/all.Bigs > 1.3f && all.Big/all.Bigs < 1.75f,
            "Typical crash length: "+all.Line);
        Check(all.Keep/all.Count > .4f && all.Roofs > all.Count/20 && all.Doubles > all.Count/5,"Crashes lost their variety: "+all.Line);
        Console.WriteLine($"{all.Count} crashes on {SimRace.CourseCount} courses: {all.Line}.");
    }

    static CrashLog CrashCourse(int id, int cc)
    {
        const int field = SimRace.GridSize;
        var log = new CrashLog { Least = 1 };
        // Half of them with the hoops, gates and ramps of a party.
        var race = new SimRace(Track(id),Array.Empty<int>(),(uint)(id*977+cc),engineCC:cc,
            partyLayout:cc == 100 ? SimRace.DefaultPartyLayout : null);
        race.PeanutEnabled = false;
        var random = new Random(id*31+cc);
        float Any(float low, float high) => low+(high-low)*(float)random.NextDouble();
        for (int i = 0; i < 181; i++) race.Step(null);
        var from = new float[field]; var speed = new float[field]; var lap = new int[field]; var landed = new int[field];
        var top = new float[field]; var roof = new bool[field]; var rescues = new int[field];
        var x = new float[field]; var y = new float[field]; var z = new float[field];
        var startX = new float[field]; var startZ = new float[field]; var was = new SimTurn[field];
        for (int round = 0; round < 6; round++)
        {
            // Spread the field over the lap, then hit everyone at once.
            float first = Any(0,race.Length/field);
            for (int i = 0; i < field; i++)
            {
                var k = race.Karts[i];
                int cut = round == 5 && race.Track.Cuts.Length > 0 ? i%race.Track.Cuts.Length : -1;
                float d = round == 4 && i < 6 ? race.Length-2-i*7 : (first+i*race.Length/field)%race.Length;
                if (cut >= 0)
                {
                    var c = race.Track.Cuts[cut];
                    d = c.Start+(c.End-c.Start)*Any(.05f,.95f);
                }
                Warp(race,k,Math.Max(1,d),cut < 0 ? Any(-8.5f,8.5f) : Any(-3.5f,3.5f),k.TopSpeed*Any(.05f,1.03f),cut);
                var ground = race.Sample(k.Distance,k.Lane,cut);
                k.Y = ground.Y; k.Pitch = ground.Pitch; k.Roll = ground.Roll; k.RoadYaw = k.Heading;
                k.Air = k.Height = k.Shield = k.Hit = 0;
                k.OnRamp = k.Rail = k.Exploring = k.Crashing = false;
                k.UpcomingStation = -1;
                k.Lap = 1+round%2;
                float a = Any(0,6.2832f);
                Check(race.Topple(k,CrashKinds[random.Next(CrashKinds.Length)],(float)Math.Sin(a),(float)Math.Cos(a)),"No crash");
                startX[i] = k.X; startZ[i] = k.Z;
                from[i] = k.Distance; speed[i] = k.GroundSpeed; lap[i] = k.Lap; rescues[i] = k.Recoveries;
                top[i] = 0; landed[i] = 0; roof[i] = false;
            }
            for (int tick = 1; tick < 300; tick++)
            {
                for (int i = 0; i < field; i++)
                {
                    var k = race.Karts[i];
                    was[i] = k.Body; x[i] = k.X; y[i] = k.Y; z[i] = k.Z;
                    k.Item = k.ReserveItem = -1;
                }
                race.Step(null);
                for (int i = 0; i < field; i++)
                {
                    var k = race.Karts[i];
                    string where = $"course {id} {cc}cc round {round} seat {i} kind {k.CrashKind} tick {tick} from {from[i]:F1} at {speed[i]:F1}";
                    if (landed[i] > 0)
                    {
                        // It drives on by itself, without being picked up.
                        Check(tick > landed[i]+90 || k.Recoveries == rescues[i],"Rescued after a crash: "+where);
                        top[i] = Math.Max(top[i],k.Speed);
                        continue;
                    }
                    float moved = Far(k.X-x[i],k.Z-z[i])*60;
                    var body = k.Crashing ? k.Body : SimTurn.Pose(k.Yaw,k.Pitch,k.Roll);
                    (body*was[i].Inverse).Shortest(out float ax,out float ay,out float az);
                    float turned = (float)Math.Sqrt(ax*ax+ay*ay+az*az);
                    Check(moved < 1.12f*speed[i]+6.5f && Math.Abs(k.Y-y[i]) < 1.05f && turned < (k.Crashing ? .8f : .3f),
                        $"Teleported in a crash: {where} {moved} {k.Y-y[i]} {turned}");
                    Check(race.DryLand(k.X,k.Z) && race.OnMap(k.X,k.Z),"Wet or off the map: "+where);
                    Check(!Inside(race,k),"Inside something: "+where);
                    if (k.Crashing)
                    {
                        Check(tick <= 131,"Still crashing: "+where);
                        Check(k.Hit > race.Time && k.Lap == lap[i] && k.Distance < Math.Max(from[i]+.1f,race.Length-2.9f),"Thrown over the stripe: "+where);
                        Check(k.Height > -.01f && k.Height < 10,"Height: "+where+" "+k.Height);
                        top[i] = Math.Max(top[i],k.Height);
                        roof[i] |= k.Body.Upright < -.7f && k.Height < 1.2f && k.CrashBounces > 0;
                        continue;
                    }
                    landed[i] = tick;
                    float ran = race.Time-k.CrashedAt, gone = Far(k.X-startX[i],k.Z-startZ[i]);
                    float keep = speed[i] < .5f ? .5f : k.GroundSpeed/speed[i];
                    Check(ran > .3f && ran <= 2.2f,$"Crash length: {where} {ran}");
                    Check(gone <= speed[i]*ran*.75f+7,$"Carried too far: {where} {gone}");
                    Check(keep > .349f && keep < .601f,$"Speed after a crash: {where} {keep}");
                    Check(k.Shield > race.Time+1.49f && k.Hit == 0 && (k.Air == 0 || k.Height > .5f) && !race.CanTopple(k),
                        "No protection: "+where);
                    log.Count++;
                    log.Longest = Math.Max(log.Longest,ran);
                    log.Highest = Math.Max(log.Highest,top[i]);
                    log.Farthest = Math.Max(log.Farthest,gone);
                    log.Least = Math.Min(log.Least,keep); log.Most = Math.Max(log.Most,keep); log.Keep += keep;
                    if (BigCrash(k.CrashKind)) { log.Bigs++; log.Big += ran; } else { log.Smalls++; log.Small += ran; }
                    if (roof[i]) log.Roofs++;
                    if (k.Flips > 1) log.Doubles++;
                    top[i] = 0;
                }
            }
            for (int i = 0; i < field; i++)
                Check(landed[i] > 0 && top[i] > 25,$"Stuck after a crash: course {id} {cc}cc round {round} seat {i} from {from[i]} at {race.Karts[i].Speed}");
        }
        return log;
    }

    // Low kerbs get driven over and high awnings driven under.
    static bool Inside(SimRace race, SimKart k) => race.SolidAt(k.X,k.Y+.3f,k.Z,.9f) && race.SolidAt(k.X,k.Y-.1f,k.Z,.9f);

    static float Far(float x, float z) => (float)Math.Sqrt(x*x+z*z);

    // Free drivers get hit in fields, car parks and gardens as well.
    static void CrashOffRoad()
    {
        var counts = new int[SimRace.CourseCount];
        Parallel.For(0,counts.Length,new ParallelOptions { MaxDegreeOfParallelism = 6 },id =>
        {
            var random = new Random(id+100);
            var race = new SimRace(Track(id),Enumerable.Range(0,SimRace.GridSize).ToArray(),(uint)id+7,engineCC:id%2 == 0 ? 100 : 200);
            race.PeanutEnabled = false;
            var keys = Hold(0);
            for (int i = 0; i < 181; i++) race.Step(keys);
            var x = new float[keys.Length]; var z = new float[keys.Length]; var d = new float[keys.Length]; var speed = new float[keys.Length];
            for (int round = 0; round < 5; round++)
            {
                for (int i = 0; i < keys.Length; i++)
                {
                    var k = race.Karts[i];
                    k.X = float.NaN;
                    for (int find = 0; find < 200 && float.IsNaN(k.X); find++)
                    {
                        float at = race.Length*(float)random.NextDouble(), lane = (random.Next(2)*2-1)*(17+45*(float)random.NextDouble());
                        var road = race.Sample(at,lane);
                        float yaw = 6.2832f*(float)random.NextDouble();
                        var p = race.TerrainPose(road.X,road.Z,yaw,road.Y);
                        if (!race.DryLand(p.X,p.Z) || !race.OnMap(p.X,p.Z) || race.SolidAt(p.X,p.Y,p.Z,1.4f) || race.SolidAt(p.X,p.Y+2,p.Z,1.4f)) continue;
                        Warp(race,k,at,lane,3+60*(float)random.NextDouble());
                        k.X = p.X; k.Y = p.Y; k.Z = p.Z; k.Pitch = p.Pitch; k.Roll = p.Roll;
                        k.Yaw = k.Heading = k.Motion = k.RoadYaw = yaw;
                    }
                    k.Exploring = true;
                    k.OnRamp = k.Rail = false;
                    k.Air = k.Height = k.Shield = k.Hit = 0;
                    float a = 6.2832f*(float)random.NextDouble();
                    race.Topple(k,CrashKinds[random.Next(CrashKinds.Length)],(float)Math.Sin(a),(float)Math.Cos(a));
                    x[i] = k.X; z[i] = k.Z; d[i] = k.RaceDistance; speed[i] = k.GroundSpeed;
                }
                for (int tick = 1; race.Karts.Any(k=>k.Crashing); tick++)
                {
                    race.Step(keys);
                    foreach (var k in race.Karts)
                    {
                        if (!k.Crashing) { if (k.RecoveredAt == race.Time) counts[id]++; continue; }
                        string where = $"course {id} round {round} seat {k.Seat} kind {k.CrashKind} tick {tick} at {k.X:F1} {k.Z:F1}";
                        Check(tick <= 131,"Still crashing off the road: "+where);
                        Check(race.DryLand(k.X,k.Z) && race.OnMap(k.X,k.Z) && !Inside(race,k),"Landed badly off the road: "+where);
                        Check(Far(k.X-x[k.Seat],k.Z-z[k.Seat]) < speed[k.Seat]*1.7f+7 && k.RaceDistance == d[k.Seat],"Credited off the road: "+where);
                    }
                }
            }
        });
        Check(counts.Sum() == SimRace.CourseCount*5*SimRace.GridSize,"Lost an off-road crash "+counts.Sum());
        Console.WriteLine(counts.Sum()+" crashes in fields and gardens stayed dry and clear.");
    }

    // The same item at the same place never does the same thing twice, but
    // the push always decides which side of the road it lands on.
    static void CrashVariety()
    {
        var race = Trial(Runway(),6);
        var k = race.Karts[0];
        foreach (int kind in CrashKinds)
        {
            var seen = new List<(float side,float along,float ax,float ay,float az)>();
            int rolled = 0;
            for (int n = 0; n < 16; n++)
            {
                k.Shield = k.Air = k.Height = 0;
                k.Exploring = false;
                Warp(race,k,300,0,60);
                k.Pitch = k.Roll = 0;
                k.RoadYaw = k.Heading;
                Step(race,1,1+n%3);
                float d = k.Distance, lane = k.Lane;
                int side = n%2 == 0 ? 1 : -1;
                Check(race.Topple(k,kind,side,.3f),"Not thrown");
                float ax = 0, ay = 0, az = 0, top = 0;
                bool over = false;
                while (k.Crashing)
                {
                    Step(race,1);
                    if (!k.Crashing) break;
                    top = Math.Max(top,k.Height);
                    over |= k.Body.Upright < .2f;
                    if (k.CrashBounces == 0) (k.Body*SimTurn.Pose(k.Motion,0,0).Inverse).Shortest(out ax,out ay,out az);
                }
                Check(kind == SimRace.PeanutLoop || (k.Lane-lane)*side > .3f,$"Kind {kind} pushed {side} went {k.Lane-lane}");
                Check(top > .8f,$"Kind {kind} only {top} up");
                if (over) rolled++;
                Check(k.Flips > 0,$"Kind {kind} never turned over");
                seen.Add((k.Lane-lane,k.Distance-d,ax,ay,az));
            }
            // A storm and a twister mostly spin it like a top.
            Check(rolled > 11 || kind == SimRace.Chaser || kind == 8,$"Kind {kind} stayed the right way up {16-rolled} times");
            for (int i = 0; i < seen.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    var a = seen[i]; var b = seen[j];
                    Check(Math.Abs(a.side-b.side)+Math.Abs(a.along-b.along)+Math.Abs(a.ax-b.ax)+Math.Abs(a.ay-b.ay)+Math.Abs(a.az-b.az) > .05f,
                        $"Kind {kind} did the same thing twice");
                }
        }

        // Heavy karts stay lower than light ones.
        var karts = Enumerable.Range(0,SimRace.VehicleCount).OrderBy(v=>SimRace.Weight(v)).ToArray();
        int light = karts.First(), heavy = karts.Last();
        if (SimRace.Weight(heavy) < 1.2f*SimRace.Weight(light)) return;
        Check(Peak(light) > 1.12f*Peak(heavy),$"A light kart flew {Peak(light)} and a heavy one {Peak(heavy)}");
    }

    static float Peak(int vehicle)
    {
        var race = Trial(Runway(),6,vehicle);
        var k = race.Karts[0];
        float sum = 0;
        for (int n = 0; n < 20; n++)
        {
            k.Shield = 0;
            Warp(race,k,300,0,50);
            race.Topple(k,SimRace.Barrel,.2f,1);
            float top = 0;
            while (k.Crashing) { Step(race,1); top = Math.Max(top,k.Height); }
            sum += top/20;
        }
        return sum;
    }

    // Throw the same kart the same way every time, with these button
    // presses counted from the first tick of the flight.
    static SimKart Thrown(int kind, Func<int,int> press, out int ticks, out int touched, bool help = true)
    {
        var race = Trial(Runway(),6);
        var k = race.Karts[0];
        k.SteeringAssist = help;
        Warp(race,k,300,0,70);
        k.Pitch = k.Roll = 0;
        k.RoadYaw = k.Heading;
        Check(race.Topple(k,kind,1,.4f),"Not thrown");
        touched = 0;
        for (ticks = 0; k.Crashing; )
        {
            Step(race,press(ticks));
            ticks++;
            if (touched == 0 && k.CrashBounces > 0) touched = ticks;
        }
        thrownSpeed = k.GroundSpeed;
        // A press can still come just after the wheels are down.
        for (int late = ticks; k.SavedAt < 0 && late < touched+14; late++) Step(race,press(late));
        thrownIn = race;
        return k;
    }
    static SimRace thrownIn;
    static float thrownSpeed;

    static void NiceSaves()
    {
        const int jump = 1 << 5, held = 16;
        foreach (int kind in CrashKinds)
        {
            var k = Thrown(kind,t=>1,out int whole,out int down);
            float old = k.Crash.Old, plain = thrownSpeed;
            Check(k.SavedAt < 0 && k.Boost <= thrownIn.Time && k.Message != "Nice save!","Saved without a press");
            bool Saved(Func<int,int> press, out int ticks)
            {
                k = Thrown(kind,press,out ticks,out _);
                bool saved = k.SavedAt > 0;
                Check(ticks <= 131 && k.Shield > thrownIn.Time+1.2f,"Press broke the crash");
                Check(!saved || (k.GroundSpeed > .749f*old && k.GroundSpeed < .96f*old && k.Boost > thrownIn.Time && k.Message == "Nice save!" && ticks <= whole+4),
                    $"Save of kind {kind}: speed {k.GroundSpeed} of {old}, {ticks} ticks instead of {whole}");
                Check(saved || (k.Message != "Nice save!" && ticks == whole && thrownSpeed == plain),$"A missed save changed crash {kind}: {ticks} ticks not {whole}, speed {thrownSpeed} not {plain}");
                return saved;
            }
            // Landing is on tick number down, so its press comes just before.
            Check(Saved(t=>t == down-1 ? 1|jump : 1,out _),"Press at touchdown ignored "+kind);
            Check(Saved(t=>t == down-12 ? 1|jump : 1,out _),"Press just before touchdown ignored "+kind);
            Check(Saved(t=>t == down+8 ? 1|jump : 1,out _),"Press just after touchdown ignored "+kind);
            Check(Saved(t=>t == down-1 ? 2<<5 : 0,out _),"Only one way of jumping saves "+kind);
            Check(!Saved(t=>t == down-26 ? 1|jump : 1,out _),"Saved far too early "+kind);
            Check(Saved(t=>t == down-26 || t == down-3 ? 1|jump : 1,out _),"One early press was the end of it "+kind);
            Check(!Saved(t=>1|held,out _),"Holding jump counts as a press "+kind);
            Check(down < 26 || !Saved(t=>t%4 == 0 ? 1|jump : 1,out _),"Hammering the button saved it "+kind);
            // It is no use to a computer driver.
            Check(!Saved(t=>-1,out _),"Computer save");
            // Help with the steering doesn't touch the physics.
            Thrown(kind,t=>1|4,out int ticks2,out _,false);
            Check(ticks2 == whole && thrownSpeed == plain,"Steering changed a crash");
        }
    }

    // Hit with the flag in sight. The lap still has to be driven, and then
    // it counts once.
    static void CrashAtTheFlag()
    {
        for (int n = 0; n < 60; n++)
        {
            var race = Trial(Runway(),6,engineCC:Classes[n%3]);
            var k = race.Karts[0];
            Warp(race,k,race.Length-3-n*.7f,n%7-3,15+n);
            k.Pitch = k.Roll = 0;
            k.RoadYaw = k.Heading;
            k.Lap = n%2 == 0 ? SimRace.Laps : 1;
            int lap = k.Lap;
            Check(race.Topple(k,CrashKinds[n%CrashKinds.Length],0,1),"Not thrown");
            while (k.Crashing)
            {
                Step(race,1|(n%5 == 0 ? 1<<5 : 0));
                Check(k.Finished < 0 && k.Lap == lap && k.Distance < race.Length,"Crashed over the line");
            }
            int ticks = 0;
            for (; ticks < 400 && k.Lap == lap && k.Finished < 0; ticks++) Step(race,1);
            Check(ticks < 400 && (lap == SimRace.Laps ? k.Finished > 0 && k.Lap == lap : k.Lap == lap+1 && k.Distance < 5),
                $"Finish after a crash {n}: lap {k.Lap}, {k.Finished} after {ticks}");
            if (k.Finished > 0) Check(!race.Topple(k,SimRace.Barrel,0,1) && !race.CanTopple(k),"Hit after the flag");
        }
        // Behind the line before the start, and going backwards.
        var start = Trial(Runway(),6);
        var s = start.Karts[0];
        Warp(start,s,-14,0,40);
        start.Topple(s,SimRace.Barrel,0,1);
        while (s.Crashing) { Step(start,1); Check(s.Distance < 0 && s.Lap == 1,"Thrown over the start"); }
        Step(start,1,200);
        Check(s.Lap == 1 && s.Distance > 5,"Start after a crash");
        for (int n = 0; n < CrashKinds.Length; n++)
        {
            Warp(start,s,60+n,0,30);
            s.Shield = 0;
            s.Heading = s.Motion = s.Yaw = Turn(s.Heading+(float)Math.PI);
            float d = s.Distance;
            start.Topple(s,CrashKinds[n],0,-1);
            while (s.Crashing) Step(start,1);
            Check(s.Distance < d && s.Distance > 0 && s.Lap == 1 && Math.Cos(s.Heading) < -.9,$"Backwards crash {n} from {d} to {s.Distance}");
        }
    }

    // A driver drops out of the room halfway through a somersault.
    static void CrashHandover()
    {
        foreach (int cc in Classes)
            foreach (int kind in CrashKinds)
            {
                var race = new SimRace(Runway(),new[] { 6 },engineCC:cc);
                var keys = new[] { 0 };
                for (int i = 0; i < 181; i++) race.Step(keys);
                var k = race.Karts[0];
                k.StorePrize(9,3,0,0,false);
                Warp(race,k,400,2,50);
                k.RoadYaw = k.Heading;
                race.Topple(k,kind,-1,.5f);
                for (int t = 0; k.Crashing; t++)
                {
                    keys[0] = t < 15 ? 1|64<<5|32<<5|128<<5|8<<5 : -1;
                    race.Step(keys);
                    Check(!k.Running && k.Item == 9 && race.Rounds.Count == 0,$"A button did something in the middle of a crash: tick {t} running {k.Running} item {k.Item}, {race.Rounds.Count} shots");
                }
                float d = k.Distance;
                for (int t = 0; t < 180; t++) race.Step(keys);
                Check(k.Distance > d+60 && k.Recoveries == 0 && !k.Crashing,$"Computer lost the kart after {kind} at {cc}: {k.Distance-d}");
            }
    }

    // Small children who only hold the gas get hit as often as anyone else.
    // They still fly through every hoop and gate and finish.
    static void FootDown()
    {
        var hits = new int[SimRace.CourseCount];
        Parallel.For(0,SimRace.CourseCount,new ParallelOptions { MaxDegreeOfParallelism = 6 },id =>
        {
            var race = new SimRace(Track(id),new[] {6,7,8,9},(uint)(123+id%3*100),engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
            int[] keys = { 1,1,1,1 };
            float crashed = -1;
            while (!race.Complete && race.Time < RaceBudget(226,50))
            {
                race.Step(keys);
                if (race.Karts[0].CrashedAt > crashed) { crashed = race.Karts[0].CrashedAt; hits[id]++; }
            }
            foreach (var k in race.Karts.Take(4))
                Check(k.Finished > 0 && k.Stars == 4,$"Course {id} seat {k.Seat} finished at {k.Finished} with {k.Stars} stars");
        });
        Check(hits.Sum() > SimRace.CourseCount,"Nobody was hit");
        Console.WriteLine($"Holding only the gas, {hits.Average():F1} crashes a race, every hoop and every flag.");
    }

    // Three coins for a toy. Nobody is hit twice in a row.
    static void CrashManners()
    {
        var race = ParkedGrid(out var keys);
        var owner = race.Karts[0]; var rival = race.Karts[1];
        foreach (int type in new[] { SimRace.Mallet,SimRace.Barrel,SimRace.Splash,0,7 })
        {
            // Every toy starts afresh, without the longer rest of the last.
            keys[0] = 0;
            while (rival.Crashing) race.Step(keys);
            Warp(race,owner,90,0,0);
            Warp(race,rival,type == SimRace.Mallet ? 95 : 107,0,0);
            rival.Shield = rival.Hit = 0;
            rival.UpAgainAt = -100;
            rival.Coins = 7;
            int hits = 0;
            float last = rival.CrashedAt, back = -100;
            for (int i = 0; i < 420; i++)
            {
                if (i%30 == 0)
                {
                    owner.StorePrize(type,0,0,0,false);
                    owner.Ready = 0;
                    if (!rival.Crashing) Warp(race,rival,type == SimRace.Mallet ? 95 : 107,0,0);
                }
                keys[0] = i%30 == 1 ? 64<<5 : 0;
                keys[1] = 0;
                bool crashing = rival.Crashing;
                int coins = rival.Coins;
                race.Step(keys);
                if (rival.CrashedAt > last)
                {
                    Check(rival.CrashedAt >= back+1.49f,$"Item {type} hit again after {rival.CrashedAt-back}");
                    last = rival.CrashedAt;
                    hits++;
                    Check(rival.Coins == Math.Max(0,coins-3),$"Item {type} left {rival.Coins} of {coins} coins");
                }
                if (crashing && !rival.Crashing) back = race.Time;
                Check(rival.DriverHP == 100 && rival.KartHP == 100 && !rival.Running,"A toy did damage");
            }
            Check(hits >= 2,$"Item {type} hit {hits} times");
        }
        rival.Shield = race.Time+5;
        Check(!race.CanTopple(rival),"Shield ignored");
        rival.Shield = 0;
        rival.Air = .5f;
        Check(!race.CanTopple(rival),"Hit in the middle of a jump");
        rival.Air = 0; rival.Rail = true;
        Check(!race.CanTopple(rival),"Hit on a rail");
        rival.Rail = false;
        Check(race.CanTopple(rival),"Never hit at all");
    }

    // One more goes down with it, and that is the end of it.
    static void PassingItOn()
    {
        int passed = 0;
        for (int n = 0; n < 40; n++)
        {
            var race = ParkedGrid(out var keys);
            var a = race.Karts[0];
            Warp(race,a,400,0,30);
            for (int i = 1; i < 6; i++) Warp(race,race.Karts[i],404+i*2.2f,i%2*1.6f-.8f,0);
            for (int i = 6; i < 12; i++) Warp(race,race.Karts[i],900+i*9,0,0);
            for (int i = 0; i < n; i++) race.Step(keys);
            foreach (var k in race.Karts) k.Shield = 0;
            Warp(race,a,400,0,30);
            race.Topple(a,CrashKinds[n%CrashKinds.Length],0,1);
            for (int i = 0; i < 200; i++) race.Step(keys);
            int down = race.Karts.Count(k=>k != a && k.CrashedAt > 0);
            Check(down < 2 && race.Karts.All(k=>k == a || k.CrashedAt < 0 || k.CrashKind == SimRace.Bowled),"Whole pack bowled over: "+down);
            passed += down;
        }
        Check(passed > 10,"Never bowled anyone over "+passed);
    }

    // Going down again and again earns a longer rest each time, up to four
    // and a half seconds. One hit much later gets the usual moment.
    static void PeaceInARow()
    {
        var race = ParkedGrid(out var keys);
        var k = race.Karts[0];
        float Rest(int wait, bool thrown = false)
        {
            for (int i = 0; i < wait; i++) race.Step(keys);
            for (int i = 0; i < race.Karts.Length; i++) Warp(race,race.Karts[i],i == 0 ? 400 : 900+9*i,0,i == 0 ? 30 : 0);
            k.Shield = 0;
            if (thrown) k.DriverHP = 0;
            else Check(race.Topple(k,SimRace.Splash,1,0),"No crash");
            keys[0] = 3;
            race.Step(keys);
            Check(k.Crashing || k.MustReturn,"Still at the wheel");
            keys[0] = thrown ? 1 : 3;
            for (int i = 0; i < 900 && (k.Crashing || k.Running); i++) race.Step(keys);
            keys[0] = 3;
            Check(!k.Running,"Never got back in");
            return k.Shield-race.Time;
        }
        void Near(float rest, float want, string when) => Check(Math.Abs(rest-want) < .03f,$"Rest of {rest:F2}s after {when}");
        Near(Rest(0),1.5f,"one crash");
        Near(Rest(120),3,"a second crash");
        Near(Rest(240),4.5f,"a third crash");
        Near(Rest(290),4.5f,"a fourth crash");
        Near(Rest(420),1.5f,"a crash much later");
        Near(Rest(120,true),3,"a knockout right after a crash");
        Near(Rest(120),4.5f,"a crash right after a knockout");
    }

    static void Ramming()
    {
        const int combine = 0, outback = 1, rocket = 4, glenn = 6, wagon = 14, light = 18, van = 22;
        bool Hit(int cc, int heavy, int small, float faster, bool shield = false, bool start = false)
        {
            var race = new SimRace(Runway(),new[] { 6,7 },vehicles:new[] { heavy,small },engineCC:cc);
            var keys = new[] { 0,0 };
            for (int i = 0; i < (start ? 240 : 481); i++) race.Step(keys);
            var a = race.Karts[0]; var b = race.Karts[1];
            Warp(race,a,300,0,(20+faster)/SimRace.PaceScale);
            Warp(race,b,303,.2f,20/SimRace.PaceScale);
            if (shield) b.Shield = race.Time+2;
            bool one = race.Ram(a,b);
            Check(one == b.Crashing && !a.Crashing,"The wrong kart fell over");
            if (!one) return false;
            Check(b.CrashKind == SimRace.Rammed,"Ram kind");
            while (b.Crashing) race.Step(keys);
            Check(race.Time-b.CrashedAt < 1.5f,"A bump became a big crash");
            b.Shield = 0;
            Warp(race,a,b.Distance-3,b.Lane,60);
            Warp(race,b,b.Distance,b.Lane,20);
            Check(!race.Ram(a,b),"Rammed twice in a row");
            return true;
        }
        Check(Hit(100,combine,light,12) && Hit(200,van,rocket,12),"A heavy kart at speed did nothing");
        Check(!Hit(50,combine,rocket,12),"Rammed at 50cc");
        Check(!Hit(100,outback,wagon,12) && !Hit(100,glenn,wagon,12),"Even karts rammed");
        Check(!Hit(100,combine,light,4),"A gentle nudge threw a kart");
        Check(!Hit(100,combine,light,12,true),"Rammed through a shield");
        Check(!Hit(100,combine,rocket,12,false,true),"Rammed on the grid");
    }

    // The table on the page: hits at close range to knock out a full kart.
    static void GunBites()
    {
        var table = new Dictionary<int,int> { { SimRace.RPG,1 },{ SimRace.Sniper,2 },{ SimRace.Cannon,2 },{ SimRace.Lever,2 },
            { SimRace.Plasma,3 },{ SimRace.Shotgun,3 },{ SimRace.Carbine,5 },{ SimRace.Rifle,7 },{ SimRace.SMG,9 },{ SimRace.Gatling,11 } };
        string line = "";
        // The table is for the blasters themselves. How hard they all hit is
        // one number in the tuning, which moves every row together.
        var plain = new SimTuning();
        plain[Knob.PaintBite] = plain[Knob.PaintPush] = 1;
        var armoury = new SimRace(Runway(),new[] { 0 });
        foreach (var gun in table)
        {
            armoury.Retune(null);
            Check(armoury.KnockoutHits(gun.Key) <= gun.Value,"Paint got weaker");
            armoury.Retune(plain);
            Check(armoury.KnockoutHits(gun.Key) == gun.Value,$"{SimRace.GunName(gun.Key)} needs {armoury.KnockoutHits(gun.Key)}");
            foreach (bool walking in new[] { false,true })
            {
                var race = ParkedGrid(out var keys);
                race.Retune(plain);
                var owner = race.Karts[0]; var target = race.Karts[1];
                for (int i = 2; i < 12; i++) Warp(race,race.Karts[i],700+i*9,0,0);
                Warp(race,target,57,0,0);
                keys[0] = Board; if (walking) keys[1] = Board;
                race.Step(keys);
                keys[0] = keys[1] = 0;
                for (int i = 0; i < 30; i++) race.Step(keys);
                Warp(race,owner,50,0,0);
                Warp(race,target,57,0,0);
                target.Coins = 9;
                owner.Gun = gun.Key;
                int shots = 0, tags = owner.PaintTags, before = 100;
                var bites = new List<int>();
                for (int i = 0; i < 1500 && !target.Flying; i++)
                {
                    // Wait for it to be back on its wheels between two hits.
                    bool ready = !target.Crashing && target.Shield <= race.Time && target.Hit <= race.Time && race.Rounds.All(r=>r.Ended > 0);
                    if (!target.Crashing && Far(target.X-owner.X,target.Z-owner.Z) > 9 && ready) Warp(race,target,57,0,0);
                    keys[0] = ready && race.Tick-owner.LastPulseTick > 40 ? Paint|SimRace.PackAim(0,0) : SimRace.PackAim(0,0);
                    int pulse = owner.LastPulseTick;
                    race.Step(keys);
                    if (owner.LastPulseTick != pulse) shots++;
                    int hp = walking ? target.DriverHP : target.KartHP;
                    if (hp < before) { bites.Add(before-hp); before = hp; }
                }
                Check(target.Flying,$"{SimRace.GunName(gun.Key)} never knocked anyone out, {owner.PaintTags} hits");
                int least = walking ? (int)Math.Ceiling(gun.Value/1.5f-.35f) : gun.Value, most = walking ? (int)Math.Ceiling(gun.Value/1.5f) : gun.Value;
                Check(shots >= least && shots <= most,$"{SimRace.GunName(gun.Key)} took {shots} shots{(walking ? " on foot" : "")}, not {most}");
                Check(target.Coins < 9 && target.PaintOn > 0 && race.Spills.Count > 0,"Paint cost no coins");
                if (!walking) line += $" {SimRace.GunName(gun.Key)} {shots}/";
                else line += shots;
            }
        }
        Console.WriteLine("Shots to knock out a kart and a runner:"+line+".");
    }

    // Every hit pushes along the shot, a heavy one throws the kart.
    static void ShotShoves()
    {
        for (int side = -1; side <= 1; side += 2)
            foreach (int gun in new[] { SimRace.SMG,SimRace.Shotgun,SimRace.Rifle,SimRace.Carbine,SimRace.Gatling,SimRace.Lever,SimRace.Sniper,SimRace.Plasma,SimRace.Cannon,SimRace.RPG })
            {
                var race = ParkedGrid(out var keys);
                var k = race.Karts[1];
                for (int i = 2; i < 12; i++) Warp(race,race.Karts[i],700+i*9,0,0);
                float Drift(bool hit)
                {
                    Warp(race,k,300,0,40);
                    k.KartHP = k.DriverHP = 100;
                    k.Shield = k.Hit = k.Shove = 0;
                    race.Step(keys);
                    if (hit)
                    {
                        var at = new SimPose { X = k.X-side*2, Y = k.Y+1, Z = k.Z };
                        var ball = new SimRound { Gun = gun, Seat = 0, Target = -1, Passed = -1, VX = side*300, At = at };
                        Check(race.Tag(ref ball,k,1,at),"Missed");
                    }
                    float tilt = 0, lift = 0;
                    bool thrown = k.Crashing || k.Flying;
                    for (int i = 0; i < 30; i++)
                    {
                        race.Step(keys);
                        tilt = Math.Max(tilt,Math.Abs(k.Rock)); lift = Math.Max(lift,k.Height);
                    }
                    if (hit) Check(thrown ? lift > .5f : tilt > .01f && tilt < .63f,$"{SimRace.GunName(gun)} didn't rock the kart: {tilt} {lift}");
                    if (hit && (gun == SimRace.RPG)) Check(k.Flying,"The balloon didn't knock it out");
                    if (hit && gun == SimRace.Cannon && SimRace.Weight(k.Vehicle) < 1.1f) Check(thrown,"A heavy shot kept it on the ground");
                    return k.Flying ? k.Wreck.Lane : k.Lane;
                }
                float straight = Drift(false), pushed = Drift(true);
                Check((pushed-straight)*side > (gun == SimRace.Gatling || gun == SimRace.SMG || gun == SimRace.Rifle ? .05f : .1f),
                    $"{SimRace.GunName(gun)} pushed {side} moved it {pushed-straight}");
            }
    }

    // Under it or out of the way of it.
    static void HardToHit()
    {
        var race = ParkedGrid(out var keys);
        var target = race.Karts[1];
        Warp(race,target,57,0,0);
        keys[1] = Board;
        race.Step(keys);
        Check(target.Running,"Not on foot");
        var a = new SimPose { X = target.X, Y = target.Y+1.6f, Z = target.Z-8 };
        var b = new SimPose { X = target.X, Y = target.Y+1.4f, Z = target.Z+8 };
        var ball = new SimRound { Gun = SimRace.Sniper, Seat = 0, Target = -1, Passed = -1, Fired = race.Tick, VZ = 600, At = a };
        int Aimed() { float limit = 1; return race.PaintTarget(ball,a,b,ref limit); }
        target.Dodging = target.Sliding = false;
        Check(Aimed() == 1,"Missed someone standing still");
        target.Sliding = true;
        Check(Aimed() < 0,"Shot at chest height hit a slide");
        a.Y -= 1.1f; b.Y -= 1.1f;
        Check(Aimed() == 1,"A low shot missed a slide");
        target.Sliding = false; target.Dodging = true;
        Check(Aimed() < 0 && !race.Tag(ref ball,target,1,a) && target.DriverHP == 100,"Paint hit a roll");
        target.Dodging = false;
    }

    // Out of paint anywhere on any course. The driver and the empty kart
    // both land somewhere dry and find each other again.
    static void ThrownDrivers()
    {
        var apart = new float[SimRace.CourseCount];
        Parallel.For(0,SimRace.CourseCount,new ParallelOptions { MaxDegreeOfParallelism = 6 },id =>
        {
            var random = new Random(id+500);
            var race = new SimRace(Track(id),Array.Empty<int>(),(uint)id+77,engineCC:Classes[id%3]);
            race.PeanutEnabled = false;
            for (int i = 0; i < 181; i++) race.Step(null);
            foreach (var k in race.Karts)
            {
                Warp(race,k,race.Length*(k.Seat+.2f+.6f*(float)random.NextDouble())/12,12*(float)random.NextDouble()-6,k.TopSpeed*(float)random.NextDouble());
                k.RoadYaw = k.Heading;
                k.UpcomingStation = -1;
                k.Shield = 0;
                float a = 6.2832f*(float)random.NextDouble();
                race.Eject(k,(float)Math.Sin(a),(float)Math.Cos(a));
                Check(k.WreckFlying && k.Flying && k.Running,"Not thrown out");
            }
            var from = race.Karts.Select(k=>k.RaceDistance).ToArray();
            for (int tick = 1; tick <= 900; tick++)
            {
                race.Step(null);
                foreach (var k in race.Karts)
                {
                    k.Item = k.ReserveItem = -1;
                    string where = $"course {id} seat {k.Seat} tick {tick}";
                    var w = k.Wreck;
                    if (w.Crashing)
                    {
                        Check(tick <= 131 && race.DryLand(w.X,w.Z) && !Inside(race,w) && w.Distance < race.Length-2.9f,"Empty kart: "+where);
                        Check(k.Running && !race.AtKart(k),"Climbed into a flying kart: "+where);
                    }
                    if (!k.Flying) continue;
                    Check(tick < 200 && race.DryLand(k.X,k.Z) && !race.SolidAt(k.X,k.Y,k.Z,.4f),"Thrown driver: "+where);
                }
                if (tick == 150) foreach (var k in race.Karts) apart[id] += Far(k.X-k.ParkedPose.X,k.Z-k.ParkedPose.Z)/12;
            }
            foreach (var k in race.Karts)
                Check(!k.Running && k.RaceDistance > from[k.Seat]+30,$"Never got going again: course {id} seat {k.Seat}, {k.RaceDistance-from[k.Seat]}");
        });
        Console.WriteLine($"Thrown drivers landed {apart.Average():F0}m from their karts, and all got back in.");
    }

    // Twelve children, every button at once, half of them with the wrong
    // sort of help, and some of them gone for a snack. Twice, to compare.
    static void MashingRooms()
    {
        // Include a fast landing into a bend and a narrow party ramp approach.
        var rooms = new[] { (3,50),(SimRace.Tokyo,100),(SimRace.Suzuka,200),(SimRace.Monaco,100),
            (10,200),(21,200),(2,200),(18,50) };
        int crashes = 0, saves = 0, knockouts = 0;
        Parallel.For(0,rooms.Length,new ParallelOptions { MaxDegreeOfParallelism = 6 },n =>
        {
            SimRace Room()
            {
                var made = new SimRace(Track(rooms[n].Item1),Enumerable.Range(0,12).ToArray(),(uint)n+3,engineCC:rooms[n].Item2,
                    partyLayout:n%2 == 1 ? SimRace.DefaultPartyLayout : null);
                foreach (var k in made.Karts) k.SteeringAssist = k.Seat%2 == 0;
                return made;
            }
            var race = Room(); var twin = Room();
            var random = new Random(n);
            var keys = new int[12];
            var crash = new int[12]; var last = new float[12]; var back = new float[12];
            for (int i = 0; i < 12; i++) last[i] = back[i] = -100;
            for (int tick = 0; tick < 60*75; tick++)
            {
                for (int i = 0; i < 12; i++)
                {
                    bool away = i > 8 && tick/600%2 == 1;
                    int bits = random.Next(8) == 0 ? random.Next(1 << 13)&~(8 << 5) : 1 | keys[i]&12;
                    if (random.Next(30) == 0) bits ^= random.Next(16);
                    if (random.Next(40) != 0) bits &= ~(32 << 5);
                    // Some never call for a kart, and stay on foot to shoot.
                    if (i%4 == 0) bits &= ~(128 << 5);
                    keys[i] = away ? -1 : bits & ~0x40000000;
                }
                if (tick%45 == 0)
                    foreach (var r in new[] { race,twin })
                    {
                        var k = r.Karts[tick/45%12];
                        k.StorePrize(CrashKinds[tick/45*7%14],0,0,0,false);
                        if (k.Gun == 0 && tick%90 == 0) k.Gun = SimRace.Gatling+tick/90%5;
                    }
                race.Step(keys); twin.Step(keys);
                for (int i = 0; i < 12; i++)
                {
                    var k = race.Karts[i]; var t = twin.Karts[i];
                    string where = $"room {n} seat {i} tick {tick} kind {k.CrashKind}";
                    Check(k.X == t.X && k.Y == t.Y && k.Z == t.Z && k.Yaw == t.Yaw && k.Pitch == t.Pitch && k.Roll == t.Roll && k.Crashing == t.Crashing &&
                        k.KartHP == t.KartHP && k.DriverHP == t.DriverHP && k.Place == t.Place,"Two copies of the race differ: "+where);
                    Check(float.IsFinite(k.X+k.Y+k.Z+k.Yaw+k.Pitch+k.Roll+k.Speed+k.Shove+k.Rock+k.Nod),"Numbers ran away: "+where);
                    crash[i] = k.Crashing ? crash[i]+1 : 0;
                    Check(crash[i] <= 131 && (!k.Crashing || (!k.Running && race.DryLand(k.X,k.Z))),"Stuck in a crash: "+where);
                    if (k.CrashedAt > last[i])
                    {
                        last[i] = k.CrashedAt;
                        Check(k.CrashedAt > k.RecoveredAt+1.48f,$"Juggled after {k.CrashedAt-k.RecoveredAt}: {where}");
                        System.Threading.Interlocked.Increment(ref crashes);
                    }
                    if (k.RecoveredAt > back[i])
                    {
                        back[i] = k.RecoveredAt;
                        if (k.SavedAt > k.CrashedAt) System.Threading.Interlocked.Increment(ref saves);
                    }
                    if (k.LaunchedAt == race.Time) System.Threading.Interlocked.Increment(ref knockouts);
                }
            }
        });
        Check(crashes > 200 && knockouts > 10,$"Too quiet: {crashes} crashes, {knockouts} knockouts");
        Console.WriteLine($"{rooms.Length} mashing rooms had {crashes} crashes, {saves} saves and {knockouts} knockouts, the same on both machines.");
    }
}
