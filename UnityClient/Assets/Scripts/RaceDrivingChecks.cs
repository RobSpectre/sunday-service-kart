using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Opt-in player check for the parts of the handling that only show
        // on screen. Drive one kart from a fixed script, rendering each tick
        // so the springs and the camera move as they would for a player.
        IEnumerator TestDrivingViews(string directory)
        {
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            const int slide=4<<5, held=16;
            foreach(int id in new[]{2,3})
            {
                int seats=count=id==3?2:1;
                course=id;
                string prefix=seats==1?"solo":"split";
                int[] drivers={6,7}, cars={starterKarts[6],starterKarts[7]};
                Array.Resize(ref drivers,seats);
                packet=new int[seats];
                for(int i=0;i<seats;i++)
                {
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:Controls.Arrows;
                }
                var track=ReadCourse(course);
                sim=new SimRace(track,drivers,23,vehicles:cars,engineCC:100,partyLayout:SimRace.DefaultPartyLayout);
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                race.Render(0);
                while(sim.Time<0)Step(new int[seats]);

                IEnumerator Run(string label,int mask,int ticks,int first=0)
                {
                    for(int i=0;i<ticks;i++)
                    {
                        packet[0]=mask | (i==0?first:0);
                        if(seats>1)packet[1]=1;
                        Step(packet);
                        race.Render(SimRace.Dt);
                        // Nothing is drawn between the captured frames.
                    }
                    if(label==null)yield break;
                    yield return null;
                    race.Render(0.0001f);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,prefix+"-"+label);
                    var k=locals[0];
                    Debug.Log($"DRIVING {prefix}/{label} speed={k.Speed:F1} reverse={k.Reverse} backing={k.Backing} lane={k.Lane:F1} distance={k.Distance:F1} slide={k.Slide}/{k.Level}");
                }
                yield return Run("1-launch",1,24);
                yield return Run("2-cruise",1,210);
                yield return Run("3-turn-in",1|4,16);
                yield return Run("4-turn-held",1|8,30);
                yield return Run(null,1,50);
                yield return Run("5-slide",1|8|held,34,slide);
                yield return Run("6-release",1,8);
                yield return Run("7-settled",1,40);
                yield return Run("8-braking",2,24);
                yield return Run("9-backing-up",2,125);
                yield return Run("10-swinging",2,18);
                yield return Run("11-reverse",2,110);
                yield return Run("12-reverse-left",2|4,24);
                yield return Run("13-forward-again",1,220);
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            Debug.Log("PASS driving views");
            Application.logMessageReceived-=CheckCourseLog;
            Application.Quit();
        }
    }
}
