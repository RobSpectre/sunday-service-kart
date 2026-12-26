using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // --benchmark-paint keeps every kart coated in three colours, for a
        // worst case next to an ordinary --benchmark-race.
        bool benchmarkPaint;
        void CoatField()
        {
            if(!benchmarkPaint || sim.Tick%150!=0)return;
            foreach(var k in sim.Karts)
                for(int i=1;i<4;i++)
                    sim.Stain(k,sim.Karts[(k.Seat+i)%sim.Karts.Length],new SimPose{X=k.X+i-2,Y=k.Y+1.5f,Z=k.Z-1.5f},5);
        }

        // --paint-photo <dir> keeps one frame of it, for split-screen.
        IEnumerator PhotographPaint()
        {
            var args=System.Environment.GetCommandLineArgs();
            int at=System.Array.IndexOf(args,"--paint-photo");
            if(at<0 || at+1>=args.Length)yield break;
            Directory.CreateDirectory(args[at+1]);
            yield return new WaitForEndOfFrame();
            SavePlayerView(args[at+1],"painted-"+count);
        }

        // --test-paint-coat <dir>: splats in several colours on the field,
        // photographed while they drip off, from the chase camera, from
        // beside each kart and on foot.
        IEnumerator TestPaintCoat(string directory)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            course=2;count=1;
            packet=new int[1];
            input.Devices[0]=0;input.ActiveDevice[0]=Controls.Wasd;
            var track=ReadCourse(course);
            sim=new SimRace(track,new[]{6},23,vehicles:new[]{starterKarts[6]},engineCC:50,partyLayout:SimRace.DefaultPartyLayout);
            locals=new[]{sim.Karts[0]};
            race=new RaceWorld();
            race.Open(sim,locals,roster,input,sound,new[]{0});
            MapBuild(track);
            backdrop.enabled=false;
            Go(Page.Race);
            var shooters=new SimKart[SimRace.DriverCount];
            for(int i=0;i<shooters.Length;i++)shooters[i]=new SimKart{Id=i};

            // Right, up and forward of the kart's centre, in metres.
            void Hit(SimKart k,int by,int marks,float x,float y,float z)
            {
                var at=RaceWorld.BodyPose(k)*new Vector3(x,0,z)+new Vector3(k.X,k.Y+y,k.Z);
                sim.Stain(k,shooters[by],new SimPose{X=at.x,Y=at.y,Z=at.z},marks);
            }
            void Advance(float seconds,int bits)
            {
                packet[0]=bits;
                for(int i=Mathf.RoundToInt(seconds*60);i>0;i--)
                {
                    Step(packet);
                    if(i%3==0)race.Render(SimRace.Dt*3);
                }
            }
            // Drops and spots run on the player's clock, so let some pass.
            IEnumerator Live(float seconds,int bits)
            {
                packet[0]=bits;
                float due=0;
                for(float t=0;t<seconds;t+=Time.unscaledDeltaTime)
                {
                    yield return null;
                    float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
                    for(due+=dt;due>=SimRace.Dt;due-=SimRace.Dt)Step(packet);
                    race.Render(dt);
                }
            }
            IEnumerator Capture(string name,SimKart k=null,float side=0,float up=0,float back=0)
            {
                race.Render(.001f);
                if(k!=null)
                {
                    var from=race.Racer(k.Seat);
                    var view=race.View(0);
                    view.transform.position=from.TransformPoint(new Vector3(side,up,back));
                    view.transform.LookAt(from.TransformPoint(new Vector3(0,k.Running?1.5f:1.05f,0)));
                    view.fieldOfView=k.Running?40:46;
                }
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
            }

            race.Render(0);
            yield return null;
            // Every driver in another driver's colour, on the grid.
            Advance(1.5f,0);
            var grid=sim.Karts;
            foreach(var k in grid)for(int n=0;n<2;n++)Hit(k,(k.Id+5)%grid.Length,4,.3f*(n*2-1),1.6f,-1.4f);
            Advance(.4f,0);
            yield return Capture("grid-chase");
            yield return Capture("grid-back",grid[0],-7,6.5f,-7);
            yield return Capture("grid-side",grid[4],-11,4,3);
            yield return Capture("grid-front",grid[11],3,4.4f,12);
            Advance(3.6f,1);
            var me=locals[0];
            Hit(me,7,2,.2f,1.5f,-1.6f);
            Hit(sim.Karts[1],8,3,0,1.7f,-1.6f);Hit(sim.Karts[1],8,4,0,1.7f,-1.6f);Hit(sim.Karts[1],8,4,-.2f,1.7f,-1.6f);
            Hit(sim.Karts[2],9,4,-1,1.6f,-1.2f);Hit(sim.Karts[2],6,2,-1.6f,1.5f,.4f);
            Hit(sim.Karts[3],1,1,-1.6f,1.7f,-.4f);
            Advance(.35f,1);
            for(int age=0;age<=12;age+=3)
            {
                yield return Capture("chase-"+age.ToString("00"));
                for(int i=1;i<4;i++)yield return Capture("rival"+i+"-"+age.ToString("00"),sim.Karts[i],-3.4f,2.3f,-3.3f);
                if(age<12){Advance(2,1);yield return Live(1,1);}
            }
            while(!me.Running)Advance(SimRace.Dt,me.GroundSpeed<1?SimRace.BoardBit:2);
            Advance(.5f,0);
            Hit(me,9,4,.2f,1.7f,-.9f);Hit(me,6,2,-.9f,1.6f,0);
            Advance(.35f,0);
            for(int age=0;age<=12;age+=3)
            {
                yield return Capture("foot-"+age.ToString("00"),me,-2.2f,2.4f,-3.4f);
                if(age==0)yield return Capture("foot-face",me,1.3f,2.2f,3.6f);
                if(age<12){Advance(1,0);yield return Live(2,0);}
            }
            Debug.Log("PASS paint coat views");
            Application.Quit(0);
        }
    }
}
