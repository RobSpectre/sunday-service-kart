using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Opt-in player check for the full field. Photograph the grid, the
        // opening bend and the results for each number of local views.
        IEnumerator TestField(string directory)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            foreach(int seats in new[]{1,2,3,4})
            {
                count=seats;
                course=new[]{SimRace.CloudCarnival,3,SimRace.PumpkinParade,2}[seats-1];
                int[] drivers=new int[seats],vehicles=new int[seats];
                packet=new int[seats];
                for(int i=0;i<seats;i++)
                {
                    picks[i]=drivers[i]=6+i;
                    vehicles[i]=starterKarts[drivers[i]];
                    packet[i]=SimRace.GasBit;
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:i==1?Controls.Arrows:10000+i;
                }
                var track=ReadCourse(course);
                sim=new SimRace(track,drivers,23,vehicles:vehicles,engineCC:100,partyLayout:SimRace.DefaultPartyLayout);
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                race.Render(0);

                IEnumerator Capture(string label,float paradeAge=0)
                {
                    if(paradeAge==0)race.Render(0);
                    yield return null;
                    if(paradeAge>0)race.Parade(paradeAge);
                    else race.Render(.14f);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,"field-"+seats+"-"+label);
                }

                while(sim.Tick<150)Step(packet);
                yield return Capture("grid");
                while(sim.Time<5)Step(packet);
                yield return Capture("start");
                while(sim.Time<14)Step(packet);
                yield return Capture("pack");
                while(!sim.Complete && sim.Time<250*SimRace.Laps)Step(packet);
                if(!sim.Complete || sim.Order.Length!=SimRace.GridSize)
                    throw new InvalidOperationException("Unfinished field with "+seats+" views");
                race.Finish();
                Go(Page.Finish);
                opened=Time.unscaledTime-.94f;
                yield return Capture("results",.94f);
                yield return Capture("results-2",2.33f);
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            Debug.Log("PASS field views");
            Application.Quit(0);
        }
    }
}
