using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    static void PeanutTests()
    {
        for (int id = 0; id < SimRace.CourseCount; id++)
        {
            bool enabled = id == 0 || id == 10 || id == 21;
            var track = Track(id);
            var race = new SimRace(track,Everyone,partyLayout:SimRace.DefaultPartyLayout);
            Check(race.HasPeanuts == enabled && race.Peanuts.Length == (enabled ? 3 : 0),
                "Unexpected Toasty placement on course " + id);
            if (!enabled) continue;

            var trial = new SimRace(track,new[] { 0 },trial:true);
            Check(!trial.HasPeanuts && trial.Peanuts.Length == 0,"Unexpected trial hazard");
            float d = race.PeanutDistance, shoulder = race.PeanutShoulder;
            var p = race.Sample(d,shoulder);
            Check(d > .42f*race.Length && d < .58f*race.Length &&
                shoulder > SimRace.Pavement && shoulder < SimRace.Shoulder &&
                race.DryLand(p.X,p.Z) && !race.SolidAt(p.X,p.Y,p.Z,2) &&
                track.Cuts.All(c => d < c.Start || d > c.End+130),"Blocked or off-course mascot " + id);
            p.Y += 2;
            for (int gap=25; gap<=130; gap+=5)
            {
                var eye = race.Sample(d-gap);
                eye.Y += 4;
                Check(race.ClearFraction(eye,p,.3f) == 1,"Blocked approach " + id + "/" + gap);
            }
            foreach (var nut in race.Peanuts)
            {
                var at = race.Sample(nut.Distance,nut.Lane);
                Check(!nut.Active && nut.Distance < d && nut.Distance > d-25 &&
                    Math.Abs(nut.Lane) < 3 && !race.SolidAt(at.X,at.Y,at.Z,1.6f) &&
                    track.Pads.All(pad => Math.Abs(pad.D-nut.Distance)>8),
                    "Unsafe landing spot " + id);
            }
            PeanutVolley(race);
            foreach (int cc in new[] { 50,100,200 }) PeanutReplay(track,cc);
            var cpu = new SimRace(track,Array.Empty<int>());
            Warp(cpu,cpu.Karts[0],d-70,0,35);
            for (int i=0;i<270;i++) cpu.Step(null);
            Check(cpu.PeanutCall == 1 && cpu.PeanutThrowTime >= 0,"No CPU-only volley");
        }
        Console.WriteLine("Toasty placement, warning, shared volley, dodging, recovery and replay passed.");
    }

    static void PeanutVolley(SimRace race)
    {
        var keys = Hold(3);
        var a = race.Karts[0];
        var b = race.Karts[1];
        float d = race.PeanutDistance;
        for (int i=0;i<180;i++) race.Step(keys);
        Warp(race,b,d-80,0,0);
        race.PeanutEnabled = false;
        for (int i=0;i<90;i++) race.Step(keys);
        Check(!race.HasPeanuts && race.PeanutCall == 0 && race.Peanuts.All(n=>!n.Active),"Legacy room hazard");
        race.PeanutEnabled = true;
        race.Step(keys);
        Check(race.PeanutCall == 1 && race.PeanutThrowTime == -100,"Missing split-seat windup");
        float call = race.Time;
        Warp(race,a,d-60,0,0);
        for (int i=0;i<36;i++) race.Step(keys);
        Check(Math.Abs(race.PeanutThrowTime-call-.6f)<.001f && race.PeanutCall == 1 &&
            race.Peanuts.All(n=>n.Active && n.Progress == 0),"Windup timing");
        var center = race.Peanuts[1];
        Warp(race,a,center.Distance,center.Lane,0);
        for (int i=0;i<20;i++) race.Step(keys);
        Check(race.Peanuts.All(n=>n.Progress > 0 && n.Progress < 1 && n.Height > 3) &&
            !Looping(a),"Premature airborne contact");
        Warp(race,a,d-35,0,0);
        for (int i=0;i<28;i++) race.Step(keys);
        Check(race.Peanuts.All(n=>n.Active && n.Progress == 1 && Math.Abs(n.Height-.4f)<.001f),
            "Peanuts didn't settle");

        Warp(race,a,center.Distance-.3f,0,50);
        keys[0] = 1;
        race.Step(keys);
        float hit = a.CrashedAt, z = a.Distance;
        Check(Looping(a) && hit == race.Time && a.DriverHP == 100 && a.KartHP == 100 && a.Coins == 0,"Loop damage");
        // Over backwards once, wheels to the outside, and on down the road.
        float highest = 0;
        bool inverted = false;
        int ticks = 0;
        for (;a.Crashing && ticks<150;ticks++)
        {
            race.Step(keys);
            highest = Math.Max(highest,a.Height);
            inverted |= a.Crashing && a.Body.Upright < -.95f;
        }
        Check(inverted && highest > 1.8f && ticks < 132 && a.Flips >= 1 && a.Speed >= 17 && a.Speed <= 32 &&
            a.Distance > z+8 && a.CrashedAt == hit,"Expected one loop and a rolling landing");
        for (int i=0;i<60;i++) race.Step(keys);
        Check(!a.Crashing && a.Speed > 45 && a.Height == 0,"Slow recovery from a loop");
        keys[0]=2;
        Warp(race,a,center.Distance,0,0);
        race.Step(keys);
        Check(a.CrashedAt == hit,"Repeated peanut loop");

        Warp(race,a,d+60,0,0);
        Warp(race,b,center.Distance,4.6f,0);
        race.Step(keys);
        Check(!Looping(b),"No room to dodge");
        var jumper = race.Karts[2];
        Warp(race,jumper,center.Distance,0,0);
        keys[2] |= 1 << 5;
        race.Step(keys);
        Check(jumper.Air > 0 && !Looping(jumper),"Hit in midair");
        keys[2] = 3;
        Warp(race,jumper,d+30,0,0);
        keys[1] = SimRace.BoardBit;
        race.Step(keys);
        keys[1] = 0;
        Warp(race,b,center.Distance,0,0);
        race.Step(keys);
        Check(b.Running && !Looping(b),"Hit on foot");
        var last = race.Karts[race.Karts.Length-1];
        Warp(race,last,center.Distance,0,0);
        race.Step(keys);
        Check(Looping(last) && race.PeanutCall == 1 &&
            race.Peanuts.All(n=>n.Active),"Lost the shared volley for a late kart");
        Warp(race,a,race.Length-.1f,0,40);
        keys[0] = 1;
        race.Step(keys);
        Check(a.Finished < 0 && a.Lap == 2 && a.CrashedAt == hit && race.PeanutCall == 1,
            "Peanuts interfered with the lap change");
        for (int lap=2;lap<=SimRace.Laps;lap++)
        {
            keys[0]=2;
            // A real lap is long enough for any rest after a crash to end.
            a.Shield=0;
            Warp(race,a,d-70,0,0);
            race.Step(keys);
            Check(race.PeanutCall==lap && race.Peanuts.All(n=>!n.Active && n.Progress==0),
                "Missing new lap windup");
            for(int tick=0;tick<90;tick++) race.Step(keys);
            Warp(race,a,center.Distance,0,0);
            race.Step(keys);
            Check(Looping(a) && race.PeanutCall==lap,"No loop on a later lap");
            while (a.Crashing) race.Step(keys);
            Warp(race,a,race.Length-.1f,0,40);
            keys[0]=1;
            race.Step(keys);
        }
        Check(a.Finished>0 && race.PeanutCall==3,"Expected three volleys and a final finish");
    }

    static bool Looping(SimKart k) => k.Crashing && k.CrashKind == SimRace.PeanutLoop;

    static void PeanutReplay(SimTrack track,int cc)
    {
        var a = new SimRace(track,new[] { 6 },27,engineCC:cc);
        var b = new SimRace(track,new[] { 6 },27,engineCC:cc);
        int[] keys = { 1 };
        var x=a.Karts[0]; var y=b.Karts[0];
        for(int i=0;i<180;i++) { a.Step(keys); b.Step(keys); }
        Warp(a,x,a.PeanutDistance-200,0,x.TopSpeed);
        Warp(b,y,b.PeanutDistance-200,0,y.TopSpeed);
        float called=-1, nearest=99;
        while (x.Distance < a.PeanutDistance+45 && a.Time<18)
        {
            a.Step(keys); b.Step(keys);
            if (a.PeanutCall == 1 && called<0) called = a.Time;
            Check(x.Distance == y.Distance && x.Speed == y.Speed && x.Yaw == y.Yaw &&
                x.CrashedAt == y.CrashedAt && x.Height == y.Height && x.Pitch == y.Pitch && a.PeanutThrowTime == b.PeanutThrowTime &&
                a.Peanuts[1].Progress == b.Peanuts[1].Progress,"Peanut replay diverged");
            // The steering help may already have drifted between two lanes.
            foreach (var nut in a.Peanuts) if (Math.Abs(x.Distance-nut.Distance) < 1.6f) nearest = Math.Min(nearest,Math.Abs(x.Lane-nut.Lane));
            if (x.Distance >= a.Peanuts[0].Distance-2)
                Check(a.Peanuts.All(n=>n.Progress==1),"Warning too late for " + cc);
        }
        Check(called>0 && a.PeanutCall == 1 && x.Distance>=a.PeanutDistance+45 &&
            ((x.CrashedAt > a.PeanutThrowTime && x.RecoveredAt > x.CrashedAt && !x.Crashing) || (x.CrashedAt < 0 && nearest > 1)),
            $"Center lane didn't trigger and recover from the challenge at {cc} on {track.Id}: called {called}, thrown {a.PeanutThrowTime}, hit {x.CrashedAt}, up {x.RecoveredAt}, lane {x.Lane}, {a.Time}");
        Console.WriteLine($"Course {track.Id} at {cc}cc: call {called:F2}, launch {a.PeanutThrowTime:F2}, loop {x.CrashedAt:F2} to {x.RecoveredAt:F2}");
    }
}
