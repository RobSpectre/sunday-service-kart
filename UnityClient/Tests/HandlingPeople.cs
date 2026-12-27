using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SundayServiceKart;

static partial class SimulationTests
{
    // The other handling benchmark steers like a machine. This one steers
    // like a person: it sees the road a moment late, holds a key for a while
    // before letting go, wobbles a stick a little and aims by eye. Hard to
    // drive shows up as corrections, time on the grass and wandering.
    struct Lapped { public double Seconds, Off, Wander, Sway; public int Corrections, Walls, Recoveries; }

    static Lapped PersonDrives(SimTrack track, int cc, int vehicle, SimTuning tune, bool stick, int seed,
        float look, float gain, bool assist = false)
    {
        var sim = new SimRace(track,new[] { seed % 12 },23,true,new[] { vehicle },engineCC: cc);
        sim.Retune(tune);
        var k = sim.Karts[0];
        k.SteeringAssist = assist;
        var dice = new Random(seed*7919+vehicle*31+track.Id);
        // About a quarter of a second from seeing to pressing.
        int delay = 14+dice.Next(4), hold = 0, direction = 0, samples = 0, off = 0;
        var seen = new Queue<double>();
        double wheel = 0, wander = 0, sway = 0, last = 0, aim = 0, slack = (.05+.02*dice.NextDouble())*2.4/gain;
        int[] packet = { 1 };
        var r = new Lapped();
        while (sim.Time < RaceBudget(170,cc) && k.Finished < 0)
        {
            // Look down the road and judge how far the kart is pointing off
            // that spot, allowing for the turn already under way.
            if (sim.Tick % 60 == 0) aim = (dice.NextDouble()-.5)*2.4;
            var point = sim.Sample(k.Distance+9+k.GroundSpeed*look,(float)aim,k.Cut);
            double error = Math.Atan2(point.X-k.X,point.Z-k.Z)-k.Heading-.16*k.SteerRate;
            seen.Enqueue(Math.Atan2(Math.Sin(error),Math.Cos(error)));
            if (seen.Count > delay) error = seen.Dequeue(); else error = 0;
            int before = direction;
            if (stick)
            {
                double want = Math.Max(-1,Math.Min(1,error*gain+(dice.NextDouble()-.5)*.10));
                wheel += Math.Max(-.12,Math.Min(.12,want-wheel));
                direction = Math.Abs(wheel) < .08 ? 0 : wheel > 0 ? 8 : 4;
            }
            else if (--hold <= 0)
            {
                int next = Math.Abs(error) < (direction == 0 ? slack+.03 : slack*.5) ? 0 : error > 0 ? 8 : 4;
                if (next != direction) { direction = next; hold = 5+dice.Next(4); }
            }
            if (before != direction && direction != 0) r.Corrections++;
            // One brakes for a tight bend, one only lets go of the gas and
            // one never lifts at all.
            bool tight = Math.Abs(error) > .55 && k.Speed > 34;
            packet[0] = (!tight || seed%3 == 2 ? 1 : seed%3 == 0 ? 2 : 0) | direction | (stick && direction != 0 ? (int)Math.Max(1,Math.Min(255,Math.Abs(wheel)*255)) << 15 : 0);
            sim.Step(packet);
            if (sim.Time <= 0) continue;
            if (!k.OnRoad) off++;
            wander += k.Lane*k.Lane > 400 ? 400 : k.Lane*k.Lane;
            sway += Math.Abs(k.SteerRate-last);
            last = k.SteerRate;
            if (sim.Tick == k.ContactTick) r.Walls++;
            samples++;
        }
        r.Seconds = sim.Time; r.Off = 100.0*off/samples; r.Wander = Math.Sqrt(wander/samples);
        r.Sway = sway*60/samples; r.Recoveries = k.Recoveries;
        return r;
    }

    // A player gets used to a kart: how far ahead to look and how firmly to
    // steer. Try a few habits and keep the one that works best here.
    static readonly (float Look,float Gain)[] Habits = {
        (.42f,1.4f), (.42f,2.4f), (.42f,3.8f), (.58f,1.4f), (.58f,2.4f), (.58f,3.8f), (.76f,1.4f), (.76f,2.4f), (.76f,3.8f)
    };

    static string Judge(SimTuning tune, int cc, bool stick, out double score, bool assist = false)
    {
        var tracks = Tracks;
        var all = new Lapped[Habits.Length,tracks.Length];
        Parallel.For(0,tracks.Length*Habits.Length,n =>
        {
            int road = n/Habits.Length, habit = n%Habits.Length;
            all[habit,road] = PersonDrives(tracks[road],cc,(road*7+3)%SimRace.VehicleCount,tune,stick,road,Habits[habit].Look,Habits[habit].Gain,assist);
        });
        score = double.PositiveInfinity;
        string best = "";
        for (int h = 0; h < Habits.Length; h++)
        {
            var runs = Enumerable.Range(0,tracks.Length).Select(n => all[h,n]).ToArray();
            double off = runs.Average(r => r.Off), wander = runs.Average(r => r.Wander), sway = runs.Average(r => r.Sway),
                time = runs.Average(r => r.Seconds), minutes = runs.Sum(r => r.Seconds)/60;
            double presses = runs.Sum(r => r.Corrections)/minutes, walls = runs.Sum(r => r.Walls)/minutes;
            // Slow laps, grass, wandering, busy hands and a twitchy nose.
            double cost = 50*(time/(cc == 200 ? 215 : cc == 100 ? 255 : 385)-1)+2*off+2*wander+.03*presses+.35*sway+walls;
            if (cost >= score) continue;
            score = cost;
            best = string.Format(CultureInfo.InvariantCulture,"{0}cc {1,-5} {2,6:F1}s  off road {3,5:F2}%  wander {4:F2}m  presses/min {5,5:F1}  walls/min {6,5:F2}  sway {7:F2}  recalls {8}  look {9} gain {10}  cost {11:F2}",
                cc,stick ? "stick" : "keys",time,off,wander,presses,walls,sway,runs.Sum(r => r.Recoveries),Habits[h].Look,Habits[h].Gain,cost);
        }
        return best;
    }

    static SimTrack[] roads;
    static SimTrack[] Tracks => roads ?? (roads = Enumerable.Range(0,SimRace.CourseCount).Select(Track).ToArray());

    // Full lock from top speed on an open plain: how long the way the kart is
    // going takes to come round, and the tightest circle it settles into.
    static string Lock(SimTuning tune, int cc, int vehicle, bool slide, bool brake = false)
    {
        var sim = Trial(Runway(),4,vehicle,cc);
        sim.Retune(tune);
        var k = sim.Karts[0];
        k.SteeringAssist = false;
        Warp(sim,k,300,0,k.TopSpeed);
        if (slide) { Step(sim,1|8|16|(1<<5)); }
        float from = k.Heading, eighth = 0, quarter = 0, start = k.TopSpeed, x = k.X, z = k.Z, course = k.Motion, radius = 0;
        for (int i = 1; i < 150; i++)
        {
            float was = k.Motion;
            Step(sim,(brake ? 2 : 1)|8|(slide ? 16 : 0));
            float turned = Math.Abs(k.Motion-course);
            if (turned > Math.PI) turned = (float)(2*Math.PI)-turned;
            if (eighth == 0 && turned > Math.PI/8) eighth = i/60f;
            if (quarter == 0 && turned > Math.PI/2) { quarter = i/60f; radius = k.GroundSpeed/Math.Max(.01f,Math.Abs(k.Motion-was)*60); break; }
        }
        return string.Format(CultureInfo.InvariantCulture,"{0,-6} 22 deg {1:F2}s  90 deg {2:F2}s  {3,3:F0} m circle  {4:P0} speed{5}",
            slide ? "slide" : brake ? "brake" : "steer",eighth,quarter,radius,k.Speed/start,k.OwnSlide ? "" : slide ? "  (no slide)" : "");
    }

    // The same people in every kart, in one line for each set of values: how
    // they do on average, in their worst kart, and how many never got home.
    static string Garage(SimTuning tune, int cc, bool assist)
    {
        var habits = Habits;
        var tracks = Tracks;
        int roads = tracks.Length, each = roads*habits.Length;
        var all = new Lapped[2,SimRace.VehicleCount,habits.Length,roads];
        Parallel.For(0,2*SimRace.VehicleCount*each,n =>
        {
            int road = n%roads, habit = n/roads%habits.Length, kart = n/each%SimRace.VehicleCount, way = n/each/SimRace.VehicleCount;
            all[way,kart,habit,road] = PersonDrives(tracks[road],cc,kart,tune,way == 1,road,habits[habit].Look,habits[habit].Gain,assist);
        });
        string line = cc+"cc";
        for (int way = 0; way < 2; way++)
        {
            double off = 0, time = 0, worst = 0; int lost = 0, last = 0;
            for (int kart = 0; kart < SimRace.VehicleCount; kart++)
            {
                double least = double.PositiveInfinity, o = 0, t = 0;
                for (int h = 0; h < habits.Length; h++)
                {
                    double a = 0, b = 0;
                    for (int r = 0; r < roads; r++) { a += all[way,kart,h,r].Off/roads; b += all[way,kart,h,r].Seconds/roads; if (all[way,kart,h,r].Seconds > RaceBudget(168,cc)) lost++; }
                    if (b+4*a < least) { least = b+4*a; o = a; t = b; }
                }
                off += o/SimRace.VehicleCount; time += t/SimRace.VehicleCount;
                if (least > worst) { worst = least; last = kart; }
            }
            line += string.Format(CultureInfo.InvariantCulture,"   {0,-5} off {1:F2}% {2:F1}s  worst kart {3} ({4:F0})  lost {5}",way == 1 ? "stick" : "keys",off,time,last,worst,lost);
        }
        return line;
    }

    // One tuning serves every kart. This shows which ones it leaves behind.
    static void Fleet(SimTuning tune, int cc, bool assist)
    {
        var roadIds = Enumerable.Range(0,SimRace.CourseCount).ToArray();
        var habits = Habits;
        var sets = new[] { SimTuning.Classic, tune };
        var all = new Lapped[SimRace.VehicleCount,2,2,habits.Length,roadIds.Length];
        var tracks = Tracks;
        int each = 4*habits.Length*roadIds.Length;
        Parallel.For(0,SimRace.VehicleCount*each,n =>
        {
            int kart = n/each, rest = n%each, road = rest%roadIds.Length, habit = rest/roadIds.Length%habits.Length, way = rest/roadIds.Length/habits.Length;
            all[kart,way/2,way%2,habit,road] = PersonDrives(tracks[roadIds[road]],cc,kart,sets[way/2],way%2 == 1,road,habits[habit].Look,habits[habit].Gain,assist);
        });
        // One bad afternoon hides in an average. Name the worst.
        Console.WriteLine("Slowest against the same kart, road and habit before:");
        foreach (var w in (from kart in Enumerable.Range(0,SimRace.VehicleCount) from way in new[] { 0,1 } from h in Enumerable.Range(0,habits.Length)
            from r in Enumerable.Range(0,roadIds.Length) let a = all[kart,0,way,h,r] let b = all[kart,1,way,h,r]
            orderby a.Seconds-b.Seconds select (kart,way,h,r,a,b)).Take(16))
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,"  kart {0,2} course {1,2} {2,-5} habit {3}: {4:F0}s off {5:F1}% walls {6} recalls {7} -> {8:F0}s off {9:F1}% walls {10} recalls {11}",
                w.kart,roadIds[w.r],w.way == 1 ? "stick" : "keys",w.h,w.a.Seconds,w.a.Off,w.a.Walls,w.a.Recoveries,w.b.Seconds,w.b.Off,w.b.Walls,w.b.Recoveries));
        Console.WriteLine($"{cc}cc            keys: off road %, seconds         stick: off road %, seconds");
        for (int kart = 0; kart < SimRace.VehicleCount; kart++)
        {
            var line = string.Format(CultureInfo.InvariantCulture,"kart {0,2}",kart);
            for (int stick = 0; stick < 2; stick++)
                for (int set = 0; set < 2; set++)
                {
                    double off = 0, time = 0, least = double.PositiveInfinity;
                    for (int h = 0; h < habits.Length; h++)
                    {
                        double o = 0, t = 0;
                        for (int r = 0; r < roadIds.Length; r++) { o += all[kart,set,stick,h,r].Off/roadIds.Length; t += all[kart,set,stick,h,r].Seconds/roadIds.Length; }
                        if (t+4*o < least) { least = t+4*o; off = o; time = t; }
                    }
                    line += string.Format(CultureInfo.InvariantCulture,set == 0 ? "   {0,5:F2} {1,5:F1}s" : " -> {0,5:F2} {1,5:F1}s",off,time);
                }
            Console.WriteLine(line);
        }
    }

    // --people [name=value ...] [file.json] [--cc 200] [--assist]
    static void People(string[] args)
    {
        var tune = new SimTuning();
        foreach (var a in args.Where(a => a.EndsWith(".json"))) Console.WriteLine("Read "+tune.Read(System.IO.File.ReadAllText(a))+" values from "+a);
        foreach (var a in args.Where(a => a.Contains("=") && a[0] != (char)43))
        {
            var e = SimTuning.Table.Single(t => t.Key == a.Split('=')[0]);
            tune[e.Knob] = float.Parse(a.Split('=')[1],CultureInfo.InvariantCulture);
        }
        int at = Array.IndexOf(args,"--cc");
        if (args.Contains("--fleet")) { Fleet(tune,at >= 0 ? int.Parse(args[at+1]) : 200,args.Contains("--assist")); return; }
        // Compare several sets, one to each argument: name=value,name=value
        if (args.Contains("--compare"))
        {
            foreach (var set in args.Where(a => a.StartsWith("+")))
            {
                var one = new SimTuning(tune);
                foreach (var pair in set.Substring(1).Split(new[] { ',' },StringSplitOptions.RemoveEmptyEntries))
                    one[SimTuning.Table.First(t => ("."+t.Key).EndsWith("."+pair.Split('=')[0])).Knob] = float.Parse(pair.Split('=')[1],CultureInfo.InvariantCulture);
                Console.WriteLine(set);
                if (args.Contains("--garage")) { Console.WriteLine("   "+Garage(one,at >= 0 ? int.Parse(args[at+1]) : 200,args.Contains("--assist"))); continue; }
                if (args.Contains("--lock"))
                {
                    foreach (int cc in new[] { 200,100 }) foreach (int kart in new[] { 3,2 })
                        Console.WriteLine($"   {cc}cc kart {kart}: {Lock(one,cc,kart,false)} | {Lock(one,cc,kart,true)} | {Lock(one,cc,kart,false,true)}");
                    continue;
                }
                foreach (int cc in at >= 0 ? new[] { int.Parse(args[at+1]) } : new[] { 200,100 })
                foreach (bool stick in new[] { false,true })
                    Console.WriteLine("   "+Judge(one,cc,stick,out _,args.Contains("--assist")));
            }
            return;
        }
        // Walk downhill from the present values for so many seconds, inside
        // limits that keep the kart lively. A suggestion, never an answer:
        // people decide what feels good.
        int seek = Array.IndexOf(args,"--seek");
        if (seek >= 0)
        {
            var range = new Dictionary<Knob,(float Low,float High)> {
                { Knob.Turn,(1.1f,1.5f) }, { Knob.FastTurn,(.75f,1.2f) }, { Knob.Response,(.9f,1.9f) }, { Knob.Centre,(1,2.2f) },
                { Knob.Gentle,(.16f,.7f) }, { Knob.KeyWind,(.08f,.4f) }, { Knob.Grip,(1,1.9f) }, { Knob.Straighten,(.1f,.9f) },
                { Knob.Follow,(0,.4f) }, { Knob.BrakeTurn,(1,1.7f) }, { Knob.CornerLoss,(.6f,1.6f) }, { Knob.Loosen,(.4f,1.2f) }
            };
            double Cost(SimTuning t)
            {
                double sum = 0;
                foreach (int cc in new[] { 200,100 })
                foreach (bool stick in new[] { false,true })
                {
                    Judge(t,cc,stick,out double c);
                    sum += c*(stick ? 1.4 : 1)*(cc == 200 ? 1 : .6);
                }
                return sum;
            }
            var dice = new Random(11);
            var best = new SimTuning(tune);
            double low = Cost(best);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double limit = double.Parse(args[seek+1],CultureInfo.InvariantCulture);
            int tries = 0;
            for (; clock.Elapsed.TotalSeconds < limit; tries++)
            {
                var next = new SimTuning(best);
                double size = .35*(1-.7*clock.Elapsed.TotalSeconds/limit);
                foreach (var r in range)
                    if (dice.Next(3) == 0)
                        next[r.Key] = Math.Max(r.Value.Low,Math.Min(r.Value.High,best[r.Key]+(float)((dice.NextDouble()*2-1)*size)*(r.Value.High-r.Value.Low)));
                double cost = Cost(next);
                if (cost >= low) continue;
                low = cost;
                best = next;
                Console.WriteLine(tries+"  "+low.ToString("F2",CultureInfo.InvariantCulture)+"  "+string.Join(",",range.Keys.Select(n =>
                    SimTuning.Table[(int)n].Key.Split('.')[1]+"="+best[n].ToString("0.##",CultureInfo.InvariantCulture))));
            }
            Console.WriteLine(tries+" sets tried");
            return;
        }
        // What each cornering knob does on its own, one step either way.
        if (args.Contains("--sweep"))
        {
            int cc = at >= 0 ? int.Parse(args[at+1]) : 200;
            foreach (var e in SimTuning.Table.Where(e => e.Group == "Cornering"))
                foreach (float v in e.Key == "corner.follow" || e.Key == "corner.straighten" ? new[] { .2f,.4f,.7f } :
                    e.Key == "corner.gentle" ? new[] { 0,.35f,.6f } : new[] { .7f,1.3f,1.7f })
                {
                    var one = new SimTuning(tune);
                    one[e.Knob] = v;
                    Judge(one,cc,false,out double keys); string line = Judge(one,cc,true,out double with);
                    Console.WriteLine("{0,-20} {1,5}  keys {2,6:F2}  stick {3,6:F2}   {4}",e.Key,v,keys,with,line);
                }
            return;
        }
        foreach (int cc in at >= 0 ? new[] { int.Parse(args[at+1]) } : new[] { 50,100,200 })
        foreach (bool stick in new[] { false,true })
            Console.WriteLine(Judge(tune,cc,stick,out _,args.Contains("--assist")));
    }
}
