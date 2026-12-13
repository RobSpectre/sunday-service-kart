using System;
using System.IO;
using System.Text.Json;
using SundayServiceKart;

static class TheftTests
{
    static readonly int[] Everyone = { 0, 1, 2, 3, 4, 5 };
    static readonly int[] Idle = new int[6];
    static void Check(bool value, string explanation)
    {
        if (!value) throw new Exception(explanation);
    }

    static SimRace Race(int id, bool trial = false)
    {
        string file = Path.Combine(AppContext.BaseDirectory, "Routes", id + ".json");
        var track = JsonSerializer.Deserialize<SimTrack>(File.ReadAllText(file),
            new JsonSerializerOptions { IncludeFields = true });
        var race = new SimRace(track, trial ? new[] { 0 } : Everyone, 29, trial, new[] { 3, 0, 1, 2, 4, 5 });
        for (int i = 0; i < 192; i++) race.Step(Idle);
        return race;
    }

    static void Place(SimRace race, float distance, float lane, float speed)
    {
        var r = race.Karts[0];
        var p = race.Sample(distance, lane);
        r.Distance = distance; r.Lane = lane; r.Speed = speed;
        r.X = p.X; r.Y = p.Y; r.Z = p.Z; r.Cut = -1;
        r.Yaw = r.Motion = r.Heading = p.Yaw;
    }

    static void Attempt(bool dodge, bool shield)
    {
        var sim = Race(2);
        var a = Array.Find(sim.Actors, p => p.Type == SimActor.Thief);
        var r = sim.Karts[0];
        // Drive a known line at a fixed ground speed. Vary only the avoidance
        // choice after the warning, so interception cannot pass by retargeting.
        float aim = 0;
        for (int j = 0; j < 108 && !r.Running; j++)
        {
            float d = a.Home + (j - 97) * 31 * SimRace.PaceScale * SimRace.Dt;
            Place(sim, d, dodge && j > 34 ? 4 : 0, 31);
            if (shield && j == 45) r.Shield = sim.Time + 2;
            sim.Step(Idle);
            if (j == 0)
            {
                Check(a.TargetSeat == 0 && a.Warning > 1.3f, "Missing advance theft cue");
                aim = a.AimLane;
            }
            if (j < 85) Check(a.AimLane == aim && !r.Running, "Early or homing theft");
        }
        if (dodge || shield)
        {
            Check(!r.Running && r.StolenAt < 0 && a.Phase == GrabPhase.Miss, "Dodge or invincibility failed");
            return;
        }
        Check(r.Running && a.TakenVehicle == 3 && a.Phase == GrabPhase.Escape, "Stolen vehicle mismatch");
        Check(r.ExplodedAt < 0 && r.StolenAt >= 0 && !sim.Karts[1].Running, "Theft hit the wrong seat");
        float stolen = r.StolenAt;
        for (int j = 0; j < 35; j++) sim.Step(Idle);
        Check(a.Distance > a.Home + 8 && r.Running, "No visible getaway");
        while (sim.Time < stolen + SimRace.TheftDuration + .1f) sim.Step(Idle);
        Check(!r.Running && r.Vehicle == 3, "The stolen kart never returned");
    }

    public static void Run()
    {
        foreach (int id in new[] { 2, 6, 7, 8 })
        {
            var sim = Race(id);
            var thieves = Array.FindAll(sim.Actors, p => p.Type == SimActor.Thief);
            Check(thieves.Length == 1 && Math.Abs(thieves[0].Lane) > SimRace.Pavement, "Air Capitol placement");
            Check(sim.Hecklers.Length > 0 && Race(id, true).Actors.Length == 0, "Kansas crowd or trial isolation");
        }
        foreach (int id in new[] { 3, 9, 10, 11 })
        {
            var sim = Race(id);
            foreach (int type in new[] { SimActor.March, SimActor.SantaCon, SimActor.Busker })
                Check(Array.FindAll(sim.Actors, a => a.Type == type).Length == 1, "Missing New York street event");
            Check(sim.Hecklers.Length == 0 && !Array.Exists(sim.Actors, a => a.Type == SimActor.Thief),
                "Kansas crowd on New York route");
        }
        Attempt(true, false);
        Attempt(false, true);
        Attempt(false, false);
        Console.WriteLine("New York street events and Air Capitol theft, dodge, shield and recovery passed.");
    }
}
