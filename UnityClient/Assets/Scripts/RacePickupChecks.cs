using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Walk up to roadside blasters and prize boxes in the real player,
        // then use a prize of each kind. Pass a folder for the pictures.
        IEnumerator TestPickups(string directory)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            foreach(int id in new[]{2,SimRace.CloudCarnival,SimRace.PumpkinParade,6})
            {
                count=1;course=id;
                packet=new int[1];
                input.Devices[0]=0;
                input.ActiveDevice[0]=Controls.Wasd;
                var track=ReadCourse(course);
                sim=new SimRace(track,new[]{6},23,vehicles:new[]{starterKarts[6]},partyLayout:SimRace.DefaultPartyLayout);
                locals=new[]{sim.Karts[0]};
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                var k=locals[0];

                IEnumerator Capture(string label)
                {
                    race.Render(0);
                    yield return null;
                    race.Render(.14f);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,id+"-"+label);
                    Debug.Log($"PICKUPS {id}/{label} at {k.Distance:F1} gun={k.Gun} item={k.Item}");
                }
                void Hold(int mask,int ticks)
                {
                    for(int i=0;i<ticks;i++){packet[0]=mask;Step(packet);race.Render(SimRace.Dt);}
                }
                IEnumerator WalkTo(SimRace.Pickup stand,float stop)
                {
                    for(int i=0;i<900;i++)
                    {
                        float x=stand.At.X-k.X,z=stand.At.Z-k.Z;
                        if(x*x+z*z<stop*stop)break;
                        double f=x*Math.Sin(k.Heading)+z*Math.Cos(k.Heading);
                        double side=x*Math.Cos(k.Heading)-z*Math.Sin(k.Heading);
                        Hold((f>.2?1:f<-.2?2:0)|(side>.2?8:side<-.2?4:0),1);
                        if(i%12==0)yield return null;
                    }
                }
                SimRace.Pickup Near(System.Collections.Generic.List<SimRace.Pickup> list)
                {
                    SimRace.Pickup best=null;
                    foreach(var p in list)
                        if(best==null || Math.Abs(p.Distance-k.Distance-14)<Math.Abs(best.Distance-k.Distance-14))best=p;
                    return best;
                }

                Hold(2,120);
                yield return Capture("grid");
                Hold(1,300);
                yield return Capture("drive");
                while(k.Distance<330)Hold(1,1);
                yield return Capture("verge");
                // Nobody climbs out in mid-air or while turning over.
                while(k.Speed>1 || k.Air>0 || k.OnRamp || k.Crashing)Hold(k.Speed>1?2:3,1);
                Hold(SimRace.BoardBit,1);
                Hold(0,20);
                yield return Capture("hop-out");
                yield return WalkTo(Near(sim.GunPickups),6.5f);
                yield return Capture("blaster");
                yield return WalkTo(Near(sim.GunPickups),1);
                if(k.Gun==0)throw new InvalidOperationException("Walked past a blaster");
                Hold(0,20);
                yield return WalkTo(Near(sim.PrizeBoxes),7);
                yield return Capture("prize-box");
                yield return WalkTo(Near(sim.PrizeBoxes),1);
                if(k.Item<0)throw new InvalidOperationException("Walked past a prize");
                yield return Capture("empty-box");
                Hold(0,75);
                yield return Capture("prize");
                Hold(SimRace.DiscardBit,1);
                Hold(1,14);
                if(k.UsedAt<0)throw new InvalidOperationException("Unused prize");
                yield return Capture("used");
                Debug.Log("PASS pickups "+id);
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            Application.Quit(0);
        }
    }
}
