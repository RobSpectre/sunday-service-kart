using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Opt-in art check. Photograph the driver pickers for each number of
        // seats, then the last two drivers seated, on foot and on the podium.
        IEnumerator TestRoster(string directory)
        {
            testingPartyViews=testingTurns=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            yield return null;

            IEnumerator Shot(string name)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
            }
            IEnumerator Close(string name,SimKart k,float yaw,float back,float eye)
            {
                race.Render(0);
                yield return null;
                race.Render(.05f);
                var view=race.View(0).transform;
                var at=new Vector3(k.X,k.Y,k.Z);
                float turn=k.Heading*Mathf.Rad2Deg+yaw;
                view.position=at+Quaternion.Euler(0,turn,0)*Vector3.forward*back+Vector3.up*(eye+.7f);
                view.LookAt(at+Vector3.up*eye);
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
            }

            for(int seats=1;seats<=4;seats++)
            {
                count=seats;
                for(int i=0;i<seats;i++)
                {
                    stages[i]=0;
                    input.Devices[i]=10000+i;
                    picks[i]=SimRace.DriverCount-1-i;
                    selectedKarts[i]=starterKarts[picks[i]];
                }
                Go(Page.Drivers);
                yield return Shot("drivers-"+seats);
                for(int i=0;i<seats;i++)stages[i]=1;
                Go(Page.Karts);
                yield return Shot("karts-"+seats);
            }
            online=true;
            foreach(int racers in new[]{1,6,7,SimRace.GridSize})
            {
                var party=new int[racers];
                Array.Copy(lineup,party,racers);
                count=Math.Min(racers,4);
                lobby=new NativeRoom.Message{type="lobby",code="204816",drivers=party,devices=Math.Max(1,racers-3),
                    localIds=new ArraySegment<int>(party,0,count).ToArray(),hostId=party[0],host=racers!=7,where=course,cc=roomCC};
                Go(Page.Lobby);
                yield return Shot("lobby-"+racers);
            }
            CloseOnline();
            // Every portrait must be reachable by each direction of the pad.
            count=1;stages[0]=0;picks[0]=lineup[0];Go(Page.Drivers);
            var seen=new bool[SimRace.DriverCount];
            for(int i=0;i<lineup.Length;i++){seen[picks[0]]=true;Pick(0,"cycle",0,1);}
            if(Array.IndexOf(seen,false)>=0 || picks[0]!=lineup[0])
                throw new InvalidOperationException("Driver missing from the picker");
            Pick(0,"cycle",0,DriverColumns);
            if(picks[0]!=lineup[DriverColumns])throw new InvalidOperationException("Missing second driver row");
            Pick(0,"cycle",0,DriverColumns);
            if(picks[0]!=lineup[0])throw new InvalidOperationException("Driver rows do not wrap");

            for(int id=SimRace.DriverCount-2;id<SimRace.DriverCount;id++)
            {
                count=1;course=2;
                picks[0]=id;selectedKarts[0]=starterKarts[id];
                packet=new int[1];
                var track=ReadCourse(course);
                sim=new SimRace(track,new[]{id},23,vehicles:new[]{starterKarts[id]},engineCC:50);
                locals=new[]{sim.Karts[0]};
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                var k=locals[0];
                string name=roster.Drivers[id].Name.ToLowerInvariant();
                void Run(int ticks,int bits)
                {
                    for(int i=0;i<ticks;i++){packet[0]=bits;Step(packet);race.Render(SimRace.Dt);}
                }
                yield return Close(name+"-grid",k,28,6.6f,2);
                Run(480,1);
                race.Render(0);
                yield return Shot(name+"-chase");
                yield return Close(name+"-drive",k,-32,6.6f,2);
                Run(60,1|8);
                yield return Close(name+"-turn",k,150,7,2);
                Run(1,2);
                while(k.GroundSpeed>1)Run(1,2);
                Run(1,SimRace.BoardBit);
                Run(60,0);
                if(!k.Running)throw new InvalidOperationException("Driver stayed in the kart");
                Run(34,1);
                yield return Shot(name+"-walk");
                yield return Close(name+"-front",k,24,4.2f,1.5f);
                yield return Close(name+"-back",k,197,4.2f,1.5f);
                k.Gun=1;
                Run(9,0);
                yield return Close(name+"-marker",k,42,4.2f,1.5f);
                k.DriverHP=0;
                Run(34,0);
                if(!k.Flying)throw new InvalidOperationException("Driver kept both feet on the ground");
                yield return Close(name+"-hit",k,30,6,1.6f);
                Run(26,0);
                yield return Close(name+"-tumble",k,30,6,1.6f);
                DisposeWorld();

                sim=new SimRace(track,new[]{id},23,vehicles:new[]{starterKarts[id]},engineCC:50);
                locals=new[]{sim.Karts[0]};
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                packet=new[]{1};
                MapBuild(track);
                backdrop.enabled=false;
                while(!sim.Complete && sim.Time<240*SimRace.Laps)Step(packet);
                race.Render(0);race.Finish();
                Go(Page.Finish);
                opened=Time.unscaledTime-1;
                foreach(float age in new[]{.6f,1.4f,2.4f,3.7f})
                {
                    race.Parade(age);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,name+"-podium-"+age.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture));
                    yield return null;
                }
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            Debug.Log("PASS "+SimRace.DriverCount+" driver pickers and the last two drivers");
            Application.Quit(0);
        }
    }
}
