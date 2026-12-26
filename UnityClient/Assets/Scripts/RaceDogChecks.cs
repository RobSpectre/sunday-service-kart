using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Park beside each dog and stand the driver next to her, from the
        // ordinary camera and from the side, to compare their sizes.
        IEnumerator TestDogViews(string directory)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            yield return null;
            foreach(int id in new[]{3,0})
            {
                bool start=id==3;
                string name=start?"Ada":"Zelda";
                count=1;course=id;packet=new int[1];
                input.Devices[0]=0;input.ActiveDevice[0]=Controls.Wasd;
                sim=new SimRace(ReadCourse(id),new[]{6},23,vehicles:new[]{starterKarts[6]},engineCC:50);
                locals=new[]{sim.Karts[0]};
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(sim.Track);
                backdrop.enabled=false;
                Go(Page.Race);
                var k=locals[0];
                float stop=start?3:sim.Length-14;
                void Advance(int keys)
                {
                    if(sim.Time>200)throw new InvalidOperationException("Never reached "+name+", at "+k.Distance);
                    packet[0]=keys;
                    Step(packet);
                }
                while(k.Distance<stop-22)Advance(1);
                if(!start)
                {
                    race.Render(0);
                    yield return Shot(name+"-approach",null);
                }
                while(k.Distance<stop && (k.Speed>7 || k.Distance<stop-4))Advance((k.Speed>16?2:1)|8);
                while(k.Speed>.2f)Advance(2);
                Advance(SimRace.BoardBit);
                for(int i=0;i<50;i++)Advance(8);
                Transform dog=null;
                foreach(Transform child in race.View(0).transform.parent.Find("Pickups"))
                    if(child.name==name)dog=child;
                for(int view=0;view<3;view++)
                {
                    // Wait for her to run past the driver.
                    for(int i=0;i<600;i++)
                    {
                        Advance(0);
                        race.Render(0);
                        var gap=dog.position-new Vector3(k.X,k.Y,k.Z);
                        if(i>40 && gap.magnitude<(view==0?6:4.6f))break;
                    }
                    yield return Shot(name+"-"+view,view==0?null:dog);
                }
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            Debug.Log("PASS dog views");
            Application.Quit(0);

            IEnumerator Shot(string label,Transform dog)
            {
                yield return null;
                race.Render(0);
                if(dog)
                {
                    var k=locals[0];
                    var camera=race.View(0).transform;
                    var driver=new Vector3(k.X,k.Y,k.Z);
                    var middle=(driver+dog.position)*.5f+Vector3.up*1.1f;
                    var turn=Quaternion.Euler(0,k.RoadYaw*Mathf.Rad2Deg,0);
                    camera.position=middle+turn*new Vector3(-7.6f,1.3f,-2.2f);
                    camera.LookAt(middle);
                }
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,label);
            }
        }
    }
}
