using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Opt-in player check for the crashes. Each one becomes a strip of
        // pictures a few ticks apart, from the view a player has of it.
        IEnumerator TestCrashViews(string directory,string only)
        {
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=testingPartyViews=true;
            yield return null;
            string[] wanted=string.IsNullOrEmpty(only)||only[0]=='-'?null:only.Split(',');
            bool Wanted(string label)=>wanted==null || Array.IndexOf(wanted,label)>=0;

            IEnumerator Load(int id,int seats,int cc,int lead)
            {
                count=seats;
                course=id;
                int[] drivers={lead,2}, cars={starterKarts[lead],SimRace.FunkWagon};
                Array.Resize(ref drivers,seats);
                packet=new int[seats];
                for(int i=0;i<seats;i++)
                {
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:Controls.Arrows;
                }
                var track=ReadCourse(course);
                sim=new SimRace(track,drivers,23,vehicles:cars,engineCC:cc,partyLayout:SimRace.DefaultPartyLayout);
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                race.Render(0);
                while(sim.Time<0)Step(new int[seats]);
                yield return null;
            }

            // The computer drives the seat between crashes.
            void Roll(int ticks,int bits=-1)
            {
                for(int i=0;i<ticks;i++)
                {
                    for(int j=0;j<packet.Length;j++)packet[j]=j==0?bits:-1;
                    Step(packet);
                    race.Render(SimRace.Dt);
                }
            }

            IEnumerator Strip(string label,int pictures,int gap,int bits=-1)
            {
                for(int i=0;i<pictures;i++)
                {
                    yield return null;
                    race.Render(.0001f);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,label+"-"+i.ToString("00"));
                    Roll(gap,bits);
                }
                var k=locals[0];
                Debug.Log($"CRASH {label} flips={k.Flips} bounces={k.CrashBounces} seconds={k.RecoveredAt-k.CrashedAt:F2} speed={k.Speed:F0} saved={k.SavedAt>k.CrashedAt}");
            }

            void Clear(SimKart k)
            {
                foreach(var other in sim.Karts){other.Item=other.ReserveItem=-1;other.Shield=0;}
                sim.Items.Clear();
                k.DriverHP=k.KartHP=100;
            }

            // Up to speed on open road, with nothing else going on.
            void Settle(SimKart k)
            {
                for(int wait=0;wait<400 && (k.Air>0 || k.Rail || k.OnRamp || k.Crashing || k.Speed<60 || Mathf.Abs(k.Lane)>5 || k.Cut>=0);wait++)Roll(1);
                Roll(2);
            }

            (string name,int kind,float side,float along)[] kinds={
                ("mallet",SimRace.Mallet,1,0),("barrel",SimRace.Barrel,.2f,1),("balloon",SimRace.Splash,-1,.3f),
                ("storm",SimRace.Chaser,.5f,.5f),("puddle",SimRace.Puddle,1,0),("mud",1,-1,0),("cube",0,.4f,1),
                ("tumbleweed",2,1,.2f),("cowbell",6,-.8f,.4f),("corn",7,.2f,1),("twister",8,-1,.4f),
                ("pear",11,.6f,-1),("pumpkin",12,.2f,-1),("shot",SimRace.Shot,.9f,.4f),("rammed",SimRace.Rammed,1,.3f),
                ("peanut",SimRace.PeanutLoop,0,-1)};
            int loaded=0;
            foreach(var hit in kinds)
            {
                if(!Wanted(hit.name))continue;
                if(loaded++%3==0)
                {
                    DisposeWorld();
                    yield return Load(2,1,100,new[]{3,8,5,1,10,0}[loaded/3%6]);
                    Roll(260);
                }
                var k=locals[0];
                Clear(k);
                Settle(k);
                float s=Mathf.Sin(k.Motion),c=Mathf.Cos(k.Motion);
                sim.Topple(k,hit.kind,hit.side*c+hit.along*s,hit.along*c-hit.side*s);
                yield return Strip(hit.name,24,5);
                Roll(100);
            }
            DisposeWorld();
            yield return Load(4,1,100,3);
            Roll(300);
            if(Wanted("save"))
            {
                var k=locals[0];
                Clear(k);
                sim.Topple(k,SimRace.Barrel,0,1);
                for(int i=0;i<100 && !(k.VerticalSpeed<0 && k.Air>0 && k.Air<.2f);i++)Roll(1,1);
                yield return Strip("save",1,1,1|1<<5);
                yield return Strip("saved",12,5,1);
            }
            // Looking back sees the same thing from the other side.
            if(Wanted("rear"))
            {
                Roll(150);
                var k=locals[0];
                Clear(k);
                input.Rear[0]=true;
                Roll(20);
                sim.Topple(k,SimRace.Splash,Mathf.Cos(k.Motion),-Mathf.Sin(k.Motion));
                yield return Strip("rear",18,6);
                input.Rear[0]=false;
            }
            // Light beads tickle it, a heavy one lifts two wheels.
            if(Wanted("jolts"))
            {
                Roll(150);
                var k=locals[0];
                Settle(k);
                Clear(k);
                for(int i=0;i<6;i++)
                {
                    sim.Jolt(k,Mathf.Cos(k.Motion),-Mathf.Sin(k.Motion),1.3f);
                    yield return Strip("jolts-"+i,1,4,1);
                }
                Settle(k);
                sim.Jolt(k,-Mathf.Cos(k.Motion),Mathf.Sin(k.Motion),10);
                yield return Strip("jolts-big",12,3,1);
            }
            if(Wanted("knockout"))
            {
                Roll(120);
                var k=locals[0];
                Clear(k);
                sim.Eject(k,Mathf.Sin(k.Motion+.7f),Mathf.Cos(k.Motion+.7f));
                yield return Strip("knockout",32,5,1);
                Roll(400);
            }
            // What drawing costs with the whole field in the air at once.
            if(Wanted("cost"))
            {
                foreach(bool all in new[]{false,true,false,true})
                {
                    var watch=new System.Diagnostics.Stopwatch();
                    long garbage=0;
                    int frames=0;
                    for(int round=0;round<6;round++)
                    {
                        foreach(var k in sim.Karts){Clear(k);if(all)sim.Topple(k,kinds[round].kind,1,0);}
                        for(int i=0;i<60;i++)
                        {
                            for(int j=0;j<packet.Length;j++)packet[j]=-1;
                            Step(packet);
                            long before=GC.GetAllocatedBytesForCurrentThread();
                            watch.Start();race.Render(SimRace.Dt);watch.Stop();
                            garbage+=GC.GetAllocatedBytesForCurrentThread()-before;
                            if(++frames%10==0)yield return null;
                        }
                    }
                    Debug.Log($"CRASH cost all={all} {watch.Elapsed.TotalMilliseconds/frames:F3} ms and {garbage/frames} bytes a frame");
                }
            }
            DisposeWorld();
            Go(Page.Title);
            yield return null;
            if(Wanted("split"))
            {
                yield return Load(SimRace.Tokyo,2,200,3);
                Roll(420);
                Clear(locals[0]);Clear(locals[1]);
                sim.Topple(locals[0],SimRace.Splash,Mathf.Cos(locals[0].Motion),-Mathf.Sin(locals[0].Motion));
                sim.Eject(locals[1]);
                yield return Strip("split",20,6);
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            // The results can come up while rivals are still flat, or a wheel
            // short. In the parade everybody stands on four wheels.
            if(Wanted("parade"))
            {
                yield return Load(2,1,100,3);
                Roll(300);
                var wheels=new List<(Transform racer,Transform wheel,Vector3 home)>();
                foreach(var k in sim.Karts)
                {
                    Clear(k);
                    var racer=race.Racer(k.Seat);
                    foreach(var part in racer.GetComponentsInChildren<Transform>())
                        if(part.name=="wheel")wheels.Add((racer,part,racer.InverseTransformPoint(part.position)));
                }
                int Astray()
                {
                    int n=0;
                    foreach(var w in wheels)
                        if((w.racer.localScale-Vector3.one).sqrMagnitude>.0001f ||
                            (w.racer.InverseTransformPoint(w.wheel.position)-w.home).sqrMagnitude>.09f)n++;
                    return n;
                }
                foreach(var k in sim.Karts)
                    if(k.Seat%2==0)sim.Topple(k,SimRace.Splash,Mathf.Cos(k.Motion),-Mathf.Sin(k.Motion));
                Roll(70);
                foreach(var k in sim.Karts)
                    if(k.Seat%2==1){k.Shield=0;sim.Topple(k,SimRace.Mallet,Mathf.Cos(k.Motion),-Mathf.Sin(k.Motion));}
                Roll(8);
                int before=Astray();
                race.Finish();
                Go(Page.Finish);
                opened=Time.unscaledTime-2;
                race.Parade(2);
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,"parade");
                int after=Astray();
                Debug.Log($"CRASH parade, wheels astray: {before} of {wheels.Count} at the end of the race, {after} in the parade");
                if(wheels.Count!=4*sim.Karts.Length || before<20)throw new InvalidOperationException("Nobody was in a crash at the end");
                if(after>0)throw new InvalidOperationException("Somebody drove the parade squashed or without a wheel");
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            Debug.Log("PASS crash views");
            Application.logMessageReceived-=CheckCourseLog;
            Application.Quit();
        }
    }
}
