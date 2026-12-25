using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    // Replay the same starting grids for each driving style. Count how much
    // of a lap the player can actually see an opponent or reach one with paint.
    static void DrivingTests()
    {
        var tracks = Enumerable.Range(0,SimRace.CourseCount).Select(Track).ToArray();
        var vehicles = new[]{5,1,3,2};
        int missed=0;
        foreach(var track in tracks)
        {
            int id=track.Id%4;
            var lap=new SimRace(track,new[]{id+6},23+track.Id,vehicles:new[]{vehicles[id]},
                engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
            Check(lap.Pals.Length==3 && lap.Pals.Select(p=>p.Friend).Distinct().Count()==3,"Missing friends "+track.Id);
            var k=lap.Karts[0];
            var keys=new[]{Paint};
            float prompted=-1;
            while(!lap.Complete && lap.Time<240)
            {
                var n=k.PalIndex;
                keys[0]=Paint;
                if(n<3 && k.Cut<0 && lap.Pals[n].D-k.Distance<=125 && lap.Time-k.StarAt>=.22f &&
                    (k.UpcomingStation<0 || lap.Pals[n].D<lap.Stations[k.UpcomingStation].D))
                {
                    if(prompted<0)prompted=lap.Time;
                    if(lap.Time-prompted>=.28f)keys[0]|=lap.Pals[n].Lane<0?4:8;
                }
                int before=k.HighFives;
                lap.Step(keys);
                if(n==k.PalIndex)continue;
                if(before==k.HighFives)
                {
                    Console.WriteLine($"Missed {track.Id} #{n} at {lap.Pals[n].D}, response {lap.Time-prompted:F2}s, lane {k.Lane:F1}, height {k.Height:F1}");
                    missed++;
                }
                prompted=-1;
            }
            Check(lap.Complete && k.PalIndex==3,"Incomplete high five lap "+track.Id);
        }
        Console.WriteLine($"Reached {tracks.Length*3-missed} of {tracks.Length*3} high fives with keyboard steering");
        Check(missed==0,"A paw was out of reach after the steering prompt");
        for(int style=0;style<3;style++)
        {
            int led=0,near=0,total=0,wins=0,recovered=0,tags=0,podiums=0,passes=0;
            float seconds=0;
            foreach(var track in tracks)
            {
                int driver=track.Id%4;
                var sim=new SimRace(track,new[]{driver+6},23+track.Id,vehicles:new[]{vehicles[driver]},
                    engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
                var k=sim.Karts[0];
                var keys=new[]{style==0?0:style==1?Paint:Paint|1};
                int previous=6;
                while(!sim.Complete && sim.Time<240)
                {
                    sim.Step(keys);
                    if(sim.Time<2)continue;
                    if(k.Place==1)led++;
                    bool close=false;
                    foreach(var other in sim.Karts)
                        if(other!=k && other.Cut==k.Cut && other.Finished<0 &&
                            Math.Abs(other.Distance-k.Distance)<32)close=true;
                    if(close)near++;
                    if(k.Place<previous)passes+=previous-k.Place;
                    previous=k.Place;
                    total++;
                }
                Check(sim.Complete && k.Finished>0,"Unfinished drive on "+track.Id);
                if(k.Place<=3)podiums++;
                if(k.Place==1)wins++;
                recovered+=k.Recoveries;
                tags+=k.PaintTags;
                seconds+=k.Finished;
            }
            Console.WriteLine($"Style {style} over {tracks.Length} races. Wins {wins}, podiums {podiums}, passes {passes}, " +
                $"led {100*led/total}%, within 32m {100*near/total}%, recoveries {recovered}, tags {tags}, time {seconds:F1}s");
        }
    }
}
