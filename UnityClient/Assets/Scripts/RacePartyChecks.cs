using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        bool testingPartyViews;

        static void SavePlayerView(string directory,string name)
        {
            var picture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            string path=Path.Combine(directory,name+".png");
            try
            {
                picture.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                picture.Apply(false);
                File.WriteAllBytes(path,picture.EncodeToPNG());
            }
            finally {Destroy(picture);}
        }

        // Opt-in player check. Drive actual assisted races, then read the
        // composed framebuffer (including HUD and split-screen cameras).
        // No menu selections, records or unlocks are applied by this test.
        IEnumerator TestPartyViews(string directory)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            foreach(int id in new[]{2,3,SimRace.CloudCarnival,SimRace.PumpkinParade})
            {
                bool carnival=id==SimRace.CloudCarnival;
                bool harvest=id==SimRace.PumpkinParade;
                int seats=count=id==3?4:1;
                course=id;
                string prefix=carnival?"cloud":harvest?"pumpkin":seats==1?"solo":"split";
                int[] drivers=new int[seats],vehicles=new int[seats];
                packet=new int[seats];
                for(int i=0;i<seats;i++)
                {
                    drivers[i]=6+i;
                    vehicles[i]=starterKarts[drivers[i]];
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:i==1?Controls.Arrows:10000+i;
                }
                var track=ReadCourse(course);
                sim=new SimRace(track,drivers,23,vehicles:vehicles,engineCC:50,
                    partyLayout:SimRace.DefaultPartyLayout);
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);

                var lead=locals[0];
                void Advance()
                {
                    if(sim.Complete || sim.Time>250)
                        throw new InvalidOperationException("Party check timed out at "+lead.Distance);
                    for(int i=0;i<seats;i++)
                    {
                        var k=locals[i];
                        // Wait until the first set of balloons is close to the
                        // camera. Then hold paint. P4 never paints, and should
                        // see intact balloons even after the other three pop.
                        packet[i]=i!=3 && k.Distance>=sim.Stations[1].D-35?64<<5:0;
                    }
                    Step(packet);
                }

                IEnumerator Capture(string label,float paradeAge=0)
                {
                    if(paradeAge==0)race.Render(0);
                    yield return null;
                    if(paradeAge>0)race.Parade(paradeAge);
                    else race.Render(.14f);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,prefix+"-"+label);
                    Debug.Log($"PARTY {prefix}/{label} tick={sim.Tick} distance={lead.Distance:F1} stars={lead.Stars}");
                }

                if(carnival || harvest)
                {
                    // Inspect each animated landmark from the ordinary chase
                    // camera. The wider frames include the road and rail joins.
                    var stops = carnival
                        ? new (int D,string Name)[]{(-10,"grid"),(488,"sleepy"),(610,"coaster"),
                            (1498,"castle"),(2212,"wheel"),(2570,"rainbow")}
                        : new (int D,string Name)[]{(-10,"grid"),(30,"cottages"),(323,"king"),
                            (573,"windmill"),(1358,"carousel"),(2237,"barn")};
                    foreach(var mark in stops)
                    {
                        while(lead.Distance<mark.D)Advance();
                        yield return Capture(mark.Name);
                    }
                }
                else foreach(var station in sim.Stations)
                {
                    if(station.Index<3)
                    {
                        float gap=station.Type==SimStation.Ramp?8:station.Type==SimStation.Pop?29:14;
                        while(lead.Distance<station.D-gap)Advance();
                        yield return Capture(station.Type==SimStation.Ramp?"ramp":
                            station.Type==SimStation.Pop?"balloons":"gates");
                        if(station.Type==SimStation.Ramp && seats==1)
                        {
                            while(lead.Distance<station.D+7)Advance();
                            yield return Capture("hoop");
                        }
                    }
                    while(lead.Distance<station.D+28 && !lead.HasStar(station.Index))Advance();
                    if(!lead.HasStar(station.Index))throw new InvalidOperationException("Missed "+station.Index);
                    if(station.Index==1 || station.Index==5 || station.Index==0 && seats==1)
                    {
                        for(int tick=0;tick<9;tick++)Advance();
                        yield return Capture(station.Index==1?"pop":station.Index==5?"all-stars":"flight");
                    }
                }

                while(!sim.Complete)Advance();
                for(int i=0;i<seats;i++)
                {
                    if(locals[i].Stars!=(i==3?4:6) || locals[i].Finished<0)
                        throw new InvalidOperationException("Unexpected stars or finish for P"+(i+1));
                    Debug.Log($"PASS party {prefix} P{i+1} stars={locals[i].Stars} finish={locals[i].Finished:F2}");
                }
                // Bypass the normal record-saving path.
                race.Finish();
                Go(Page.Finish);
                opened=Time.unscaledTime-.94f;
                yield return Capture("parade",.94f);
                if(!carnival && !harvest)
                {
                    yield return Capture("parade-2",1.63f);
                    yield return Capture("parade-3",2.33f);
                }
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            Debug.Log("PASS party views");
            Application.Quit(0);
        }
    }
}
