using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    // One standing start lap per course, from the same grid as a real time trial.
    // Inputs are held between decisions. Count presses and releases, and
    // report time off pavement so fewer corrections can't mask excursions.
    static void HandlingBenchmark(bool allClasses)
    {
        var tracks = Enumerable.Range(0, SimRace.CourseCount).Select(Track).ToArray();
        foreach (int cc in allClasses ? new[] { 50, 100, 200 } : new[] { 100 })
        foreach (int frames in new[] { 9, 13, 6 })
        {
            bool analog = frames == 6;
            int changes = 0, off = 0, samples = 0, recoveries = 0;
            double seconds = 0, lane = 0;
            for (int id = 0; id < tracks.Length; id++)
            for (int model = 0; model < (allClasses ? SimRace.VehicleCount : 1); model++)
            {
                int vehicle = allClasses ? model : id % SimRace.DriverCount;
                var sim = new SimRace(tracks[id], new[] { id % 6 }, 23, true, new[] { vehicle }, engineCC: cc);
                var k = sim.Karts[0];
                int[] packet = { 1 };
                int last = 0;
                while (sim.Time < 155 / SimRace.ClassSpeed(cc) && k.RaceDistance < sim.Length)
                {
                    if (sim.Tick % frames == 0)
                    {
                        var point = sim.Sample(k.Distance + 11 + k.GroundSpeed * .36f, 0, k.Cut);
                        double error = Math.Atan2(point.X - k.X, point.Z - k.Z) - k.Heading;
                        error = Math.Atan2(Math.Sin(error), Math.Cos(error));
                        int direction = Math.Abs(error) < .076 ? 0 : error > 0 ? 8 : 4;
                        if (last != direction) changes++;
                        last = direction;
                        int pressure = analog ? (int)Math.Clamp(Math.Abs(error)*640, 1, 255) : 255;
                        int pedal = Math.Abs(error) > .5 && k.Speed > 29 ? 2 : 1;
                        packet[0] = pedal | direction | (pressure << 15);
                        if (k.MissedGate || k.Exploring)
                        {
                            packet[0] = 128 << 5;
                            if(allClasses) Console.WriteLine("Recovery on {0} in kart {1} at {2:F0} m",id,vehicle,k.Distance);
                            recoveries++;
                        }
                    }
                    sim.Step(packet);
                    if (sim.Time <= 0) continue;
                    if (!k.OnRoad) off++;
                    lane += Math.Min(15, Math.Abs(k.Lane));
                    samples++;
                }
                Check(k.RaceDistance >= sim.Length, "Handling benchmark did not complete course " + id);
                seconds += sim.Time;
            }
            Console.WriteLine(cc + "cc, {0} every {1} ticks, {2:F1}s, {3} changes, {4:F2}% off road, {5:F2}m mean offset, {6} recoveries",
                analog ? "Analog" : "Keys", frames, seconds, changes, 100.0 * off / samples, lane / samples, recoveries);
        }
    }
}
