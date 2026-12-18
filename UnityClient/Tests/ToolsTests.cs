using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void ToolTests()
    {
        const int fire = 512 << 5;
        var keys = new int[6];
        var race = ShootingLane(SimRace.Portal);
        var runner = race.Karts[0];
        var kart = race.Karts[1];
        keys[0]=fire;
        race.Step(keys);
        var pair = race.Portals[0];
        Check(pair!=null && pair.Start==54 && pair.End==104 && race.Rounds.Count==0,
            "Portal shot did not link two stations on the same road");
        keys[0]=1;
        for (int n=0;n<100 && runner.Distance<100;n++) race.Step(keys);
        Check(runner.Distance>=104 && runner.Distance<105 && runner.Running && runner.Travel<6,
            "Walking through the portal added mileage or failed to exit");
        keys[0]=0;
        Warp(race,runner,140,5,0);
        // Approach normally on lap two. Retain sector, speed and lap without
        // vacuuming up the intervening crates or granting drift credit.
        kart.Lap=2;
        Warp(race,kart,race.Length+53.2f,pair.Lane,60);
        float travel=kart.Travel;
        for (int n=0;n<4;n++) race.Step(keys);
        Check(kart.Distance>race.Length+104 && kart.Lap==2 && kart.Speed>55 &&
            kart.Travel-travel<4 && kart.DriftMeters==0 && kart.Item<0 && !kart.MissedGate,
            "Kart lost its lap, speed or progress accounting on transit");

        var reverse = race.Karts[2];
        Warp(race,reverse,105,pair.Lane,48);
        reverse.Motion=reverse.Heading=(float)Math.PI;
        for (int n=0;n<5;n++) race.Step(keys);
        Check(reverse.Distance<=54 && reverse.Distance>49, "Portal was not traversable in reverse");
        var missed=race.Karts[3];
        Warp(race,missed,53.3f,pair.Lane,48);
        missed.MissedGate=true;
        missed.GateDistance=310;
        for(int n=0;n<5;n++) race.Step(keys);
        Check(missed.MissedGate && missed.RaceDistance==310 && missed.Distance<60,
            "Portal bypassed a missed checkpoint");

        race=ShootingLane(SimRace.Portal);
        runner=race.Karts[0];
        Warp(race,runner,race.Length-60,-4,0);
        keys[0]=fire;
        race.Step(keys);
        Check(race.Portals[0]==null && runner.Message.Length>0,"Portal entered the finish area");
        race=ShootingLane(SimRace.Portal);
        race.Track.Cuts=new[]{new SimCut{Start=60,End=86,Lane=6}};
        race.Step(keys);
        Check(race.Portals[0]==null,"Portal skipped a shortcut junction");
        race=ShootingLane(SimRace.Portal);
        race.AddSolid(-6,62,4,.1f,0,-1,6);
        race.Step(keys);
        Check(race.Portals[0]==null,"Portal went through a wall");

        race=ShootingLane(SimRace.Spikes);
        runner=race.Karts[0]; kart=race.Karts[1];
        Warp(race,runner,100,1,0);
        Warp(race,kart,102,0,0);
        race.Step(keys);
        var strip=race.Strips[0];
        Check(strip!=null && strip.Start==102 && race.Rounds.Count==0 && kart.Hull==SimKart.MaxHull,
            "Strip damaged a kart during deployment");
        kart.Shield=race.Time+1;
        for(int n=0;n<40;n++)race.Step(keys);
        Check(kart.Hull==SimKart.MaxHull && strip.Triggered<0 && strip==race.Strips[0],
            "Shield or deployment cooldown ignored");
        kart.Shield=0;
        kart.Speed=64;
        race.Step(keys);
        Check(strip.Triggered==race.Tick && kart.Hull==SimKart.MaxHull-32 && kart.Speed<26 &&
            kart.Health==SimKart.MaxHealth && runner.Health==SimKart.MaxHealth,
            "Strip did not puncture rival tires cleanly");
        race.Step(keys);
        Check(kart.Hull==SimKart.MaxHull-32,"Strip counted twice");

        race=WalkingGrid();
        runner=race.Karts[0];
        Warp(race,runner,250,0,0);
        runner.StoredFind=SimRace.Spikes;
        race.Step(keys);
        Check(race.Strips[0]==null,"Strip deployable in a kart");
        keys[0]=ToggleCar;
        race.Step(keys);
        Check(runner.Find==SimRace.Spikes,"Strip lost on dismount");
        race.Step(keys);
        Check(!runner.Running && runner.Find<0 && runner.StoredFind==SimRace.Spikes,
            "Strip not stored on boarding");

        race=new SimRace(Runway(),new[]{0,1,2,3,4,5});
        race.StartLeMans(new[]{SimRace.Portal,SimRace.Spikes},null);
        keys[0]=keys[1]=fire;
        for(int n=0;n<200;n++) race.Step(keys);
        Check(race.Portals[0]==null && race.Strips[1]==null,"Tools usable in safe zone");
        Warp(race,race.Karts[0],140,4,0);
        Warp(race,race.Karts[1],210,-4,0);
        race.Step(keys);
        pair=race.Portals[0];
        strip=race.Strips[1];
        Check(pair!=null && strip!=null,"Runners outside the grid could not use their tools");
        keys[0]=keys[1]=0;
        while(race.Tick<=Math.Max(strip.Expires,pair.Expires)) race.Step(keys);
        kart=race.Karts[2];
        Warp(race,kart,kart.Parked.Distance,kart.Parked.Lane,0);
        race.Step(keys);
        Check(!kart.Running,"Expiry test driver could not board");
        Warp(race,kart,pair.Start-.5f,pair.Lane,48);
        for(int n=0;n<4;n++)race.Step(keys);
        Check(kart.Distance<pair.End && pair.Triggered<0,"Expired portal still took traffic");
        Warp(race,kart,strip.Start,strip.Lane,0);
        race.Step(keys);
        Check(kart.Hull==SimKart.MaxHull && strip.Triggered<0,"Expired strip still took tires");
        // Verify both tools against the actual artwork's solid walls and
        // junctions. Approach in road coordinates on each course.
        for(int id=0;id<SimRace.CourseCount;id++)
        {
            race=new SimRace(Track(id),new[]{0,1,2,3,4,5});
            race.StartLeMans(new[]{SimRace.Portal,SimRace.Spikes},null);
            Array.Clear(keys,0,keys.Length);
            for(int n=0;n<180;n++)race.Step(keys);
            for(int d=90;d<race.Length-60 && (race.Portals[0]==null || race.Strips[1]==null);d+=90)
            {
                Warp(race,race.Karts[0],d,-3,0);
                Warp(race,race.Karts[1],d,3,0);
                keys[0]=keys[1]=fire;
                race.Step(keys);
                keys[0]=keys[1]=0;
                if(race.Portals[0]==null || race.Strips[1]==null)
                    for(int n=0;n<120;n++)race.Step(keys);
            }
            Check(race.Portals[0]!=null && race.Strips[1]!=null,"No clear tool placement on course "+id);
        }
        Console.WriteLine("Two-way portals, checkpoints, spike strip damage and on-foot equipment passed.");
    }
}
