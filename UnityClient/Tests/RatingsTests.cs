using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SundayServiceKart;

static partial class SimulationTests
{
    const int Combine = 0, Mercedes = 2, Prius = 3, Rocket = 4;

    static void KartRatings()
    {
        KartTypes();
        KartFeel();
        KartBumps();
        // One driver in one class stands in for the full --balance run.
        var fair = new Standings(new[] { 100 });
        fair.Print();
        fair.Judge();
        Console.WriteLine("Kart types, picker bars, bumps, feel and fairness passed.");
    }

    static double Ratio(IEnumerable<float> row) => row.Max() / (double)row.Min();

    static void KartTypes()
    {
        var all = Enumerable.Range(0, SimRace.VehicleCount).ToArray();
        int Best(Func<int,float> read) => all.OrderByDescending(read).First();
        Check(SimRace.Mph.Min() >= 170 && SimRace.Mph.Min() <= 176 && SimRace.Mph.Max() == 196, "Top speeds left their range");
        Check(Ratio(SimRace.Accel) >= 1.6, "Launches are too alike");
        Check(Ratio(SimRace.Steering) >= 1.5, "Handling is too alike");
        Check(Ratio(SimRace.DirtPenalty) >= 3, "Every kart feels the same on dirt");
        Check(all.Min(SimRace.Weight) == .75f && all.Max(SimRace.Weight) == 1.35f, "Weights left their range");
        Check(all.Min(SimRace.Hang) == .85f && all.Max(SimRace.Hang) == 1.2f, "Air times left their range");
        Check(Best(SimRace.Weight) == Combine && Best(i => -SimRace.DirtPenalty[i]) == Combine &&
            Best(i => -SimRace.Accel[i]) == Combine, "The combine should be heavy, slow to launch and at home on dirt");
        Check(Best(i => SimRace.Accel[i]) == Rocket && Best(SimRace.Hang) == Rocket &&
            Best(i => -SimRace.Weight(i)) == Rocket, "The rocket should launch hardest, weigh least and float");
        Check(Best(i => SimRace.Steering[i]) == Prius, "The Prius should turn best");
        Check(Best(i => SimRace.Mph[i]) == Mercedes && Best(i => SimRace.DirtPenalty[i]) == Mercedes,
            "The Mercedes should be fastest and hate dirt");

        Check(all.Select(SimRace.Tag).Distinct().Count() == all.Length, "Two karts share a tag");
        foreach (int i in all)
        {
            string tag = SimRace.Tag(i);
            Check(tag.Length <= 18 && tag.Split(' ').Length >= 2 && tag.Split(' ').Length <= 3, "Tag does not fit: " + tag);
        }
        for (int row = 0; row < SimRace.RatingNames.Length; row++)
        {
            Check(Math.Abs(all.Min(i => SimRace.Rating(i,row)) - .1f) < .001f &&
                Math.Abs(all.Max(i => SimRace.Rating(i,row)) - 1) < .001f, "A picker bar misses its full width");
        }
        // Any two karts differ visibly in at least one bar.
        foreach (int a in all) foreach (int b in all.Where(b => b > a))
            Check(!SameBars(a,b), "Same bars for karts " + a + " and " + b);
        foreach (int i in all) for (int row = 0; row < 3; row++)
            Check(Math.Abs(Bar(i,row) - SimRace.Rating(i,row)) < .001f, "The tuner reads other bars than the picker");
    }

    // The game works its bars out once. The tuner needs those of the table it
    // is trying, whose best and worst never change.
    static float Bar(int kart, int row)
    {
        float Share(float[] column) => .1f + .9f * (column[kart] - column.Min()) / (column.Max() - column.Min());
        return row == 0 ? Share(SimRace.Mph.Select(v => (float)v).ToArray()) : row == 1 ? Share(SimRace.Accel) :
            row == 2 ? Share(SimRace.Steering) : SimRace.Rating(kart,row);
    }

    static bool SameBars(int a, int b) => a != b && Enumerable.Range(0, SimRace.RatingNames.Length).All(row =>
        Math.Abs(Bar(a,row) - Bar(b,row)) <= .12f);

    // Everything here happens within ten seconds of holding the gas.
    static void KartFeel()
    {
        float Metres(int kart, int ticks)
        {
            var sim = Trial(Runway(), 4, kart);
            float from = sim.Karts[0].Distance;
            Step(sim, 1, ticks);
            return sim.Karts[0].Distance - from;
        }
        float jump = Metres(Rocket,120) - Metres(Combine,120);
        Check(jump > 8, "The rocket should leave the combine standing: " + jump);
        float chase = Metres(Mercedes,600) - Metres(Prius,600);
        Check(chase > 8, "The Mercedes should pull away on a straight: " + chase);

        float Turned(int kart)
        {
            var sim = Trial(Runway(), 4, kart);
            Warp(sim, sim.Karts[0], 300, 0, 30);
            float heading = sim.Karts[0].Heading;
            sim.Karts[0].SteeringAssist = false;
            Step(sim, 1 | 8 | 255 << 15, 30);
            return Math.Abs(sim.Karts[0].Heading - heading);
        }
        float nimble = Turned(Prius) / Turned(Mercedes);
        Check(nimble > 1.25f, "The Prius should turn in well ahead of the Mercedes: " + nimble);

        float Dirt(int kart)
        {
            var sim = Trial(Runway(), 4, kart);
            var car = sim.Karts[0];
            for (int i = 0; i < 300; i++)
            {
                if (i % 30 == 0) Warp(sim, car, 100 + i, 12, i == 0 ? 60 : car.Speed);
                Step(sim, 1);
            }
            return car.Speed / car.TopSpeed;
        }
        float field = Dirt(Combine), lost = Dirt(Mercedes);
        Check(field > .93f && field - lost > .15f, "Dirt should stop the Mercedes and not the combine: " + field + " / " + lost);
        Console.WriteLine($"After 2 s the rocket leads the combine by {jump:F1} m. After 10 s the Mercedes leads the Prius by {chase:F1} m.");
        Console.WriteLine($"The Prius turns in {nimble:F2} times as fast. Speed kept on dirt: combine {field:P0}, Mercedes {lost:P0}.");
    }

    static void KartBumps()
    {
        // Drivers of the same weight, side by side and touching.
        (float a, float b) Bump(int first, int second)
        {
            var sim = new SimRace(Runway(), new[] { 6, 7 }, 23, vehicles:new[] { first, second });
            Step2(sim, 0, 0, 180);
            var a = sim.Karts.First(k => k.Seat == 0);
            var b = sim.Karts.First(k => k.Seat == 1);
            foreach (var other in sim.Karts.Where(k => k != a && k != b)) Warp(sim, other, 900 + 12 * other.Seat, 0, 0);
            Warp(sim, a, 300, -.9f, 40);
            Warp(sim, b, 300, .9f, 40);
            Step2(sim, 1, 1, 1);
            return (Math.Abs(a.Shove), Math.Abs(b.Shove));
        }
        var even = Bump(Mercedes, Mercedes);
        Check(even.a > .1f && Math.Abs(even.a - even.b) < .05f * even.a, "An even bump should be shared: " + even);
        var odd = Bump(Combine, Rocket);
        Check(odd.b > 2.8f * odd.a && odd.b > 2 * even.b, "The combine should shove the rocket aside: " + odd);
        var turned = Bump(Rocket, Combine);
        Check(Math.Abs(turned.a - odd.b) < .05f * odd.b, "The seat should not decide a bump");
        Console.WriteLine($"Bump: even {even.a:F2} m/s each, combine {odd.a:F2} against rocket {odd.b:F2}.");
    }

    static void Step2(SimRace sim, int first, int second, int times)
    {
        var packet = new[] { first, second };
        for (int i = 0; i < times; i++) sim.Step(packet);
    }

    // Measured laps for every kart on every course, once with a driver who
    // follows the road and once with a child who only holds the gas.
    sealed class Standings
    {
        const int Karts = SimRace.VehicleCount, Courses = SimRace.CourseCount;
        readonly int[] classes;
        readonly SimTrack[] tracks = Enumerable.Range(0, Courses).Select(Track).ToArray();
        readonly double[][,] laps;
        int Rows => classes.Length * 2;

        public Standings(int[] classes)
        {
            this.classes = classes;
            laps = Enumerable.Range(0, Rows).Select(r => new double[Courses, Karts]).ToArray();
            Parallel.For(0, Rows * Courses * Karts, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i =>
                Measure(i / (Courses * Karts), i / Karts % Courses, i % Karts));
        }

        void Measure(int row, int course, int kart)
        {
            int cc = classes[row / 2];
            laps[row][course,kart] = SoloRace(tracks[course], 4, kart, cc, RaceBudget(220,cc), row % 2 == 1);
        }

        double[] Course(int row, int course) => Enumerable.Range(0, Karts).Select(k => laps[row][course,k]).ToArray();

        // Average pace against the field, courses won, and the widest course.
        (double[] pace, int[] wins, double widest) Table(int row)
        {
            var pace = new double[Karts];
            var wins = new int[Karts];
            double widest = 0;
            for (int c = 0; c < Courses; c++)
            {
                var times = Course(row, c);
                double mean = times.Average(), first = times.Min();
                for (int k = 0; k < Karts; k++) pace[k] += (times[k] / mean - 1) / Courses;
                wins[Array.IndexOf(times, first)]++;
                widest = Math.Max(widest, times.Max() / first - 1);
            }
            return (pace, wins, widest);
        }

        public void Print()
        {
            var tables = Enumerable.Range(0, Rows).Select(Table).ToArray();
            for (int k = 0; k < Karts; k++)
                Console.WriteLine($"Kart {k,2} {SimRace.Tag(k),-17}" + string.Concat(tables.Select(t => $"{100 * t.pace[k],7:F2}% {t.wins[k],2}")));
            for (int r = 0; r < Rows; r++)
                Console.WriteLine($"{classes[r / 2],3}cc {(r % 2 == 0 ? "steering" : "gas only")}: {tables[r].wins.Count(w => w > 0)} karts are best somewhere, one on {tables[r].wins.Max()} courses. " +
                    $"Average pace {100 * tables[r].pace.Min():F2}% to {100 * tables[r].pace.Max():F2}%, widest course {100 * tables[r].widest:F1}%.");
        }

        // Different, not better.
        public void Judge()
        {
            for (int r = 0; r < Rows; r++)
            {
                var t = Table(r);
                Check(t.pace.All(p => Math.Abs(p) < .03), "A kart is more than 3% off the average pace");
                Check(t.wins.Max() <= 7, "One kart is best on too many courses");
                Check(t.wins.Count(w => w > 0) >= (r % 2 == 0 ? 10 : 8), "Too few karts are best anywhere");
                // Coins are worth twice what they were, so a line that misses them costs more.
                Check(t.widest < .12, "The worst kart falls too far behind on one course");
            }
        }

        double Unfair()
        {
            double sum = 0;
            for (int r = 0; r < Rows; r++)
            {
                var t = Table(r);
                sum += t.pace.Sum(p => Math.Pow(100 * Math.Max(0, Math.Abs(p) - .008), 2) + 30 * p * p);
                sum += t.wins.Sum(w => .3 * Math.Pow(Math.Max(0, w - 4), 2)) + .6 * Math.Max(0, 14 - t.wins.Count(w => w > 0));
                sum += Math.Pow(100 * Math.Max(0, t.widest - .08), 2);
            }
            return sum;
        }

        // Change one figure of one kart, drive its laps again and keep the
        // change if the field became fairer. The best and worst of each row
        // make a kart its type, so they stay, nobody strays far and no two
        // karts end up with the same bars.
        public void Tune(int seconds)
        {
            var random = new Random(5);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            float[] speed = SimRace.Mph.Select(v => (float)v).ToArray(), launch = (float[])SimRace.Accel.Clone(), turn = (float[])SimRace.Steering.Clone();
            double now = Unfair();
            int tried = 0;
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                int k = random.Next(Karts), figure = random.Next(3);
                float[] start = figure == 0 ? speed : figure == 1 ? launch : turn;
                float step = (random.Next(2) * 2 - 1) * (figure == 0 ? 1 : .5f), limit = figure == 0 ? 3 : 1.5f;
                float old = figure == 0 ? SimRace.Mph[k] : figure == 1 ? SimRace.Accel[k] : SimRace.Steering[k];
                if (start[k] == start.Min() || start[k] == start.Max() || Math.Abs(old + step - start[k]) > limit ||
                    old + step <= start.Min() || old + step >= start.Max()) continue;
                void Set(float v)
                {
                    if (figure == 0) SimRace.Mph[k] = (int)v; else if (figure == 1) SimRace.Accel[k] = v; else SimRace.Steering[k] = v;
                }
                var before = laps.Select(row => (double[,])row.Clone()).ToArray();
                Set(old + step);
                if (Enumerable.Range(0,Karts).Any(other => SameBars(k,other))) { Set(old); continue; }
                Parallel.For(0, Rows * Courses, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => Measure(i / Courses, i % Courses, k));
                double next = Unfair();
                tried++;
                if (next < now) { now = next; continue; }
                Set(old);
                for (int r = 0; r < Rows; r++) laps[r] = before[r];
            }
            Console.WriteLine($"Tried {tried} changes with real laps.");
            for (int k = 0; k < Karts; k++)
                if (SimRace.Mph[k] != speed[k] || SimRace.Accel[k] != launch[k] || SimRace.Steering[k] != turn[k])
                    Console.WriteLine($"{SimRace.Tag(k),-17} {SimRace.Mph[k]}, {SimRace.Accel[k]}f, {SimRace.Steering[k]}f");
        }
    }

    // --kart-laps prints how the karts compare. --tune-karts also searches for
    // a fairer table for four minutes and prints the rows to copy.
    static void KartLaps(bool tune)
    {
        var now = new Standings(new[] { 50,100,200 });
        now.Print();
        if (!tune) return;
        now.Tune(240);
        now.Print();
    }
}
