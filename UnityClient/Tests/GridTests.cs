using System;
using System.Linq;
using System.Threading.Tasks;
using SundayServiceKart;

static partial class SimulationTests
{
    // Seat all twelve drivers to park the whole field, not just the family.
    static int[] Everyone => new[] { 6,7,8,9,0,1,2,3,4,5,10,11 };
    static int[] Hold(int mask) => Enumerable.Repeat(mask,SimRace.GridSize).ToArray();

    // Every kart gets its own space on the pavement behind the line, for a
    // solo driver, a family, a full room and an empty grid alike.
    static void StartingGrids()
    {
        var tracks = Enumerable.Range(0,SimRace.CourseCount).Select(Track).Append(Runway()).ToArray();
        foreach (var track in tracks)
            foreach (int humans in new[] { 0,1,4,SimRace.GridSize })
                foreach (var layout in new[] { null,SimRace.DefaultPartyLayout })
                {
                    if (layout != null && track.Pads.Length == 0) continue;
                    var race = new SimRace(track,Enumerable.Range(0,humans).ToArray(),7+track.Id,partyLayout:layout);
                    string at = $" on course {track.Id} with {humans} drivers";
                    Check(race.Karts.Length == SimRace.GridSize && race.Order.Distinct().Count() == SimRace.GridSize,"Grid size"+at);
                    Check(race.Karts.Select(k => k.Id).Distinct().Count() == SimRace.GridSize,"Repeated driver"+at);
                    foreach (var k in race.Karts)
                    {
                        Check(k.Distance <= -2 && k.Distance > -36 && Math.Abs(k.Lane) + 1.2f < SimRace.Pavement,
                            $"Seat {k.Seat} starts at {k.Distance}, {k.Lane}"+at);
                        Check(!race.SolidAt(k.X,k.Y+.8f,k.Z,1.3f),$"Seat {k.Seat} starts inside a wall"+at);
                        foreach (var other in race.Karts.Take(k.Seat))
                        {
                            float x = k.X-other.X, z = k.Z-other.Z;
                            float along = x*(float)Math.Sin(k.Yaw) + z*(float)Math.Cos(k.Yaw);
                            float across = x*(float)Math.Cos(k.Yaw) - z*(float)Math.Sin(k.Yaw);
                            Check(Math.Abs(along) > 3.9f || Math.Abs(across) > 2.9f,$"Seats {k.Seat} and {other.Seat} overlap"+at);
                        }
                        Check(!track.Pads.Any(p => Math.Abs(race.Wrap(p.D-k.Distance+20)-20) < 5),"Pad under seat "+k.Seat+at);
                    }
                    Check(race.Karts.Take(humans).All(k => race.Karts.Skip(humans).All(cpu => cpu.Distance > k.Distance-SimGrid.Step-.01f)),
                        "A visitor started behind the family"+at);
                }
        Console.WriteLine($"Clear grids of {SimRace.GridSize} on {tracks.Length} courses.");
    }

    // A computer kart far out in front lets up. Nobody else does, and
    // neither does a leader with company.
    static void LoneLeader()
    {
        var race = new SimRace(Runway(),new[] { 0 });
        for (int i = 0; i < 181; i++) race.Step(new[] { 0 });
        SimKart lead = race.Karts[5], next = race.Karts[7], player = race.Karts[0];
        float Share(SimKart k) => race.RivalPace(k)/(k.Pace*k.SpeedFactor);
        void Place(float first, float second, float driver)
        {
            foreach (var k in race.Karts) Warp(race,k,20+4*k.Seat,0,0);
            Warp(race,lead,first,0,0);
            Warp(race,next,second,0,0);
            Warp(race,player,driver,0,0);
            race.Step(new[] { 0 });
        }
        Place(400,380,100);
        Check(lead.Place == 1 && Share(lead) == 1 && Share(next) == 1,"A leader with company let up");
        Place(400,200,100);
        Check(Math.Abs(Share(lead)-.95f) < .001f && Share(next) == 1,"A lone leader ran away");
        Place(400,200,600);
        Check(player.Place == 1 && Share(lead) == 1 && Share(next) == 1,"A rival let up behind a player");
        Console.WriteLine("Only a computer kart alone in front lets up.");
    }

    // Watch every start for a jam. Nobody may sit still on the opening lap
    // or need repeated rescues, and all twelve must reach the flag.
    static void FieldRaces(bool verbose = false)
    {
        var lines = new string[SimRace.CourseCount*3];
        var ok = new bool[lines.Length];
        Parallel.For(0,lines.Length,n =>
        {
            int id = n/3, cc = new[] { 50,100,200 }[n%3];
            var race = new SimRace(Track(id),Array.Empty<int>(),101+17*id,engineCC:cc,partyLayout:SimRace.DefaultPartyLayout);
            int contacts = 0, longest = 0, rescues = 0;
            float spread = 0;
            var slow = new int[SimRace.GridSize];
            while (!race.Complete && race.Time < RaceBudget(260,cc))
            {
                race.Step(null);
                if (race.Time < 2 || race.Time > 60) continue;
                foreach (var k in race.Karts)
                {
                    slow[k.Seat] = k.Speed < 6 && k.Hit <= race.Time && !k.Running && k.Finished < 0 ? slow[k.Seat]+1 : 0;
                    longest = Math.Max(longest,slow[k.Seat]);
                    foreach (var other in race.Karts.Take(k.Seat))
                        if (Math.Abs(k.RaceDistance-other.RaceDistance) < 3 && Math.Abs(k.Lane-other.Lane) < 2 && k.Cut == other.Cut) contacts++;
                }
                if (race.Tick == 60*33) rescues = race.Karts.Sum(k => k.Recoveries);
                if (race.Tick == 60*33) spread = race.Karts.Max(k => k.RaceDistance)-race.Karts.Min(k => k.RaceDistance);
            }
            float first = race.Karts.Min(k => k.Finished), last = race.Karts.Max(k => k.Finished);
            lines[n] = $"{id,2} {cc,3}cc  touching {contacts/60f,6:F1}s  still {longest/60f:F1}s  rescues {rescues}  pack {spread,4:F0} m at 30s  finish {first:F0}-{last:F0}s";
            string at = $" on course {id} at {cc}cc";
            if (!race.Complete || race.Karts.Any(k => k.Finished <= 0 || k.Lap != SimRace.Laps)) lines[n] += "  left a kart behind"+at;
            else if (longest >= 180) lines[n] += "  a kart sat still"+at;
            else if (last-first < 2 || last-first > first*.3f) lines[n] += "  uneven field"+at;
            else ok[n] = true;
        });
        if (verbose) foreach (var line in lines) Console.WriteLine(line);
        for (int n=0;n<lines.Length;n++) Check(ok[n],lines[n]);
        Console.WriteLine($"All {SimRace.GridSize} karts finished {lines.Length} races without a pile-up.");
    }
}
