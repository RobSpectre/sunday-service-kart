using SundayServiceKart;
using System;
using System.Linq;

static partial class SimulationTests
{
    static void GrandPrixTests()
    {
        for (int id = SimRace.Monaco; id <= SimRace.Interlagos; id++) CircuitRace(id);
        Overpass();
        Console.WriteLine("Grand Prix circuits passed.");
    }

    // Suzuka's two roads share the same spot on the map. Whoever is above
    // stays above, and whoever is below never notices the bridge.
    static void Overpass()
    {
        var track = Track(SimRace.Suzuka);
        var sim = Trial(track);
        var k = sim.Karts[0];
        float over = track.DeckCenter, under = 0, best = float.MaxValue;
        var top = sim.Sample(over);
        for (float d = 1800; d < 2800; d++)
        {
            var p = sim.Sample(d);
            float gap = (p.X-top.X)*(p.X-top.X)+(p.Z-top.Z)*(p.Z-top.Z);
            if (gap < best) { best = gap; under = d; }
        }
        var low = sim.Sample(under);
        Check(best < 9 && top.Y-low.Y > 8 && track.DeckHalf > 40, "Suzuka crossover clearance");
        Check(Math.Abs(sim.TerrainPose(top.X,top.Z,0,top.Y).Y-top.Y) < .3f, "Lost the deck from above");
        Check(Math.Abs(sim.TerrainPose(top.X,top.Z,0,low.Y).Y-low.Y) < .6f, "Climbed the deck from below");
        Check(Math.Abs(sim.TerrainPose(top.X,top.Z,0).Y-low.Y) < .6f, "Land under the deck");
        Check(sim.ClearFraction(new SimPose { X=low.X,Y=low.Y+1,Z=low.Z },
            new SimPose { X=low.X,Y=top.Y+2,Z=low.Z }) < 1, "Paint passes through the deck");

        // Hold a turn into either parapet, on wheels, without leaving the deck.
        foreach (int turn in new[] { 4, 8 })
        {
            Warp(sim,k,over-30,0,28);
            float limit = over+track.DeckHalf-15;
            for (int tick = 0; tick < 240 && k.Distance < limit; tick++)
            {
                Step(sim,1|turn|(255<<15));
                Check(k.Y > low.Y+8, $"Fell off the crossover at {k.Distance:F1}, lane {k.Lane:F1}");
            }
        }
        // Pass beneath in every lane and stay on the lower road's lap.
        foreach (float lane in new[] { -7f, 0, 7 })
        {
            Warp(sim,k,under-40,lane,28);
            for (int tick = 0; tick < 240 && k.Distance < under+40; tick++)
            {
                Step(sim,1);
                Check(k.Y < top.Y-7 && k.Distance > under-45 && k.Distance < under+60, "Pulled up to the bridge");
            }
            Check(k.Distance >= under+40, "Blocked under the bridge in lane "+lane);
        }
        // Step out on the deck and wander. Nobody drops to the road below.
        for (int direction = 0; direction < 4; direction++)
        {
            Warp(sim,k,over-6,direction < 2 ? -4 : 4,0);
            Step(sim,0,30);
            Step(sim,SimRace.BoardBit);
            Step(sim,0,30);
            Check(k.Running, "Could not step out on the deck");
            for (int tick = 0; tick < 150; tick++)
            {
                Step(sim,1<<direction);
                Check(k.Y > low.Y+7.5f, $"Walked off the crossover at lane {k.Lane:F1}");
            }
            Step(sim,SimRace.BoardBit);
            Step(sim,128<<5);
            Step(sim,0,120);
        }
        Console.WriteLine($"Crossover: {top.Y-low.Y:F1} m between roads, {over:F0} over {under:F0}.");
    }

    // Every rival keeps moving round the lap in order. A road next door,
    // or one directly overhead, never lends anyone its distance or height.
    static void CircuitRace(int id)
    {
        var race = new SimRace(Track(id), new[] { 6 }, 23);
        var last = race.Karts.Select(k => k.Distance).ToArray();
        var still = new int[race.Karts.Length];
        while (!race.Complete && race.Time < RaceBudget(226))
        {
            race.Step(null);
            foreach (var k in race.Karts)
            {
                float gain = k.Distance-last[k.Seat];
                if (gain < -race.Length/2) gain += race.Length;
                last[k.Seat] = k.Distance;
                if (k.Finished >= 0) continue;
                Check(Math.Abs(gain) < 6, $"Jumped {gain:F0} m on {id} at {k.Distance:F0}");
                still[k.Seat] = race.Time > 5 && gain < .02f ? still[k.Seat]+1 : 0;
                Check(still[k.Seat] < 300, $"Jammed on {id} at {race.Wrap(k.Distance):F0}, lane {k.Lane:F1}, speed {k.Speed:F0}, height {k.Y:F1}, explore {k.Exploring}");
            }
        }
        Check(race.Complete, "Unfinished Grand Prix " + id);
        Console.WriteLine($"Circuit {id}: {race.Length:F0} m, best lap about {race.Karts.Min(k => k.Finished)/SimRace.Laps:F1}s.");
    }
}
