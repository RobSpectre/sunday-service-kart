using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Opt-in picture check for the tricks. One kart jumps the same ramp
        // again and again with a scripted button, photographed from close by,
        // then the display is photographed in one to four views.
        IEnumerator TestTrickViews(string directory,string only)
        {
            testingPartyViews=testingTurns=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=false;
            yield return null;
            const int held=16, jump=1<<5, left=2<<5, right=4<<5, hard=16<<5;

            void Open(int id,int[] drivers,bool trial)
            {
                course=id;
                int seats=count=drivers.Length;
                var cars=new int[seats];
                packet=new int[seats];
                for(int i=0;i<seats;i++)
                {
                    picks[i]=drivers[i];
                    cars[i]=starterKarts[drivers[i]];
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:Controls.Arrows;
                }
                var track=ReadCourse(id);
                sim=new SimRace(track,drivers,23,trial,cars,engineCC:100);
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                race.Render(0);
                // Let the start signal leave the screen.
                while(sim.Time<2)Step(new int[seats]);
            }
            void Leave(){DisposeWorld();Go(Page.Title);}
            void Place(SimKart k,float d,float lane,float speed)
            {
                var p=sim.Sample(d,lane);
                k.X=p.X;k.Y=p.Y;k.Z=p.Z;
                k.Distance=d;k.Lane=k.GuideLane=lane;k.Cut=-1;
                k.Heading=k.Motion=k.Yaw=k.RoadYaw=p.Yaw;
                k.Speed=speed;k.Height=k.Air=k.Boost=k.VerticalSpeed=0;
                k.Rail=k.OnRamp=k.Hopping=k.Manual=k.Exploring=false;
            }
            float Pad(int type,int skip)
            {
                foreach(var pad in sim.Track.Pads)
                    if(pad.Type==type && skip--==0)return pad.D;
                throw new InvalidOperationException("No pad of type "+type);
            }
            float Lane(float d)
            {
                foreach(var pad in sim.Track.Pads)if(pad.D==d)return pad.X;
                return 0;
            }
            // Close to the kart, level with the road, and off to one side.
            IEnumerator Close(string name,SimKart k,float yaw,float back,float eye)
            {
                race.Render(0);
                var view=race.View(0).transform;
                var at=race.Racer(k.Seat).position;
                view.position=at+Quaternion.Euler(0,k.RoadYaw*Mathf.Rad2Deg+yaw,0)*Vector3.forward*back+Vector3.up*(eye+.4f);
                view.LookAt(at+Vector3.up*eye);
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
                yield return null;
            }
            void Run(int ticks,int bits,int first=0)
            {
                for(int i=0;i<ticks;i++)
                {
                    packet[0]=bits|(i==0?first:0);
                    for(int j=1;j<packet.Length;j++)packet[j]=1;
                    Step(packet);
                    race.Render(SimRace.Dt);
                }
            }
            // Frames spread over one flight. The button script gives the tick
            // after the lip and what is pressed or held from then on.
            IEnumerator Flight(string name,int driver,int[][] script,int frames,int gap,float yaw,bool star=false,float back=6.4f,int start=2)
            {
                Open(0,new[]{driver},true);
                var k=locals[0];
                float d=Pad(1,0);
                Place(k,d-3,Lane(d),58);
                while(k.Air<=0)Run(1,1);
                if(star)k.StarPoints=SimRace.StarMeter;
                int tick=0,next=0,bits=1,shot=0;
                while(shot<frames)
                {
                    int first=0;
                    if(next<script.Length && script[next][0]<=tick){bits=1|script[next][1];first=script[next][2];next++;}
                    Run(1,bits,first);
                    if(tick>=start && (tick-start)%gap==0)
                    {
                        // Every other picture is what the player sees.
                        if((shot&1)==0)yield return Close(name+"-"+shot.ToString("00"),k,yaw,back,1.1f);
                        else
                        {
                            yield return new WaitForEndOfFrame();
                            SavePlayerView(directory,name+"-"+shot.ToString("00"));
                            yield return null;
                        }
                        shot++;
                    }
                    tick++;
                }
                Debug.Log($"TRICK {name} {k.LastCombo} points={k.ComboPoints} x{k.ComboTricks} sketchy={k.SketchyAt>0}");
                Leave();
            }
            bool Wanted(string part)=>only==null || only.Contains(part);

            if(Wanted("grab"))
            {
                int[] sides={1,left/jump,right/jump};
                string[] names={"nose","melon","indy","tail","method","stalefish"};
                for(int i=0;i<6;i++)
                {
                    int press=sides[i%3]<<5, steer=0;
                    yield return Flight("grab-"+i+"-"+names[i],new[]{6,7,8,9,2,4}[i],
                        new[]{new[]{2,held|steer,press|(i>2?hard:0)},new[]{44,0,0}},8,8,i%3==1?-118:i%3==2?118:-62);
                }
            }
            if(Wanted("flip"))
            {
                int[][][] lines={
                    new[]{new[]{1,0,jump},new[]{16,0,left},new[]{32,0,jump}},
                    new[]{new[]{1,0,left},new[]{16,0,left},new[]{32,0,left}},
                    new[]{new[]{1,0,right},new[]{16,0,jump},new[]{32,0,right}},
                    new[]{new[]{1,0,jump|hard},new[]{16,0,jump|hard},new[]{36,0,jump}},
                    new[]{new[]{1,0,left|hard},new[]{18,0,left|hard}},
                    new[]{new[]{1,0,right|hard},new[]{18,0,right|hard}}
                };
                for(int i=0;i<lines.Length;i++)
                    yield return Flight("flip-"+i,new[]{6,1,8,3,7,5}[i],lines[i],12,5,-52);
            }
            if(Wanted("combo"))
            {
                // The rest of the follow-ups. Two or three taps each.
                int[][] taps={
                    new[]{jump,jump,jump},new[]{jump,right,right},new[]{left,jump,left},new[]{left,right},
                    new[]{right,right,right},new[]{right,left},new[]{jump|hard,jump|hard,jump|hard},new[]{jump|hard,jump}
                };
                for(int i=0;i<taps.Length;i++)
                {
                    var script=new int[taps[i].Length][];
                    for(int j=0;j<script.Length;j++)script[j]=new[]{1+13*j,0,taps[i][j]};
                    yield return Flight("combo-"+i,i,script,12,5,-52);
                }
            }
            if(Wanted("star"))
                for(int person=0;person<SimRace.DriverCount;person++)
                    yield return Flight("star-"+person,person,new[]{new[]{1,0,jump|hard}},12,5,-48,true,person==4?8.4f:6.6f);
            if(Wanted("grind"))
                for(int i=0;i<4;i++)
                {
                    Open(0,new[]{new[]{6,7,8,9}[i]},true);
                    var k=locals[0];
                    float d=Pad(2,0);
                    Place(k,d-3,Lane(d),58);
                    int bits=1|(i==1?4:i==2?8:i==3?2:0);
                    while(!k.Rail && k.Air<=0)Run(1,bits);
                    for(int shot=0;shot<8;shot++)
                    {
                        Run(shot==0?14:6,1);
                        yield return Close("grind-"+i+"-"+shot.ToString("00"),k,shot<4?-52:-128,6.4f,1.1f);
                    }
                    Debug.Log($"GRIND {i} {k.LastCombo} points={k.ComboPoints}");
                    Leave();
                }
            if(Wanted("manual"))
            {
                Open(0,new[]{7},true);
                var k=locals[0];
                float d=Pad(1,0);
                Place(k,d-3,Lane(d),58);
                while(k.Air<=0)Run(1,1);
                Run(1,1,left);
                while(k.Air>.2f)Run(1,1);
                Run(1,1|held,jump);
                for(int shot=0;shot<8;shot++)
                {
                    Run(shot==0?16:7,1|held);
                    yield return Close("manual-"+shot.ToString("00"),k,shot<4?-70:-128,6.2f,1.1f);
                }
                Debug.Log($"MANUAL {k.LastCombo} points={k.ComboPoints} manual={k.Manual}");
                Leave();
            }
            if(Wanted("hud"))
                for(int seats=1;seats<=4;seats++)
                {
                    var drivers=new int[seats];
                    for(int i=0;i<seats;i++)drivers[i]=6+i;
                    Open(seats==1?0:3,drivers,false);
                    var k=locals[0];
                    IEnumerator Shot(string name)
                    {
                        race.Render(0);
                        yield return new WaitForEndOfFrame();
                        SavePlayerView(directory,"hud-"+seats+"-"+name);
                        yield return null;
                    }
                    Run(200,1);
                    float d=Pad(1,0);
                    Place(k,d-12,Lane(d),58);
                    while(k.Air<=0)Run(1,1);
                    Run(1,1,jump);Run(12,1);
                    yield return Shot("1-one");
                    Run(1,1,left);Run(16,1);
                    yield return Shot("2-two");
                    Run(1,1|held,right|hard);Run(20,1|held);
                    yield return Shot("3-grab");
                    while(k.Air>.2f)Run(1,1);
                    Run(1,1|held,jump);
                    Run(34,1|held);
                    yield return Shot("4-manual");
                    while(k.Air<=0)Run(1,1);
                    Run(1,1,left);
                    while(k.Air>0)Run(1,1);
                    while(k.ComboLive)Run(1,1);
                    Run(7,1);
                    Debug.Log($"BANK {seats} {k.LastCombo} banked={k.BankedScore} best={k.BestCombo} bailed={k.BailedAt:F2} time={sim.Time:F2} {k.Message}");
                    yield return Shot("5-bank");
                    Run(20,1);
                    yield return Shot("6-bank-later");
                    k.StarPoints=SimRace.StarMeter;
                    Place(k,d-12,Lane(d),58);
                    yield return Shot("7-star-on-the-road");
                    while(k.Air<=0)Run(1,1);
                    yield return Shot("7-star-in-the-air");
                    Run(1,1,jump|hard);Run(28,1);
                    yield return Shot("7-own-move");
                    sim.Topple(k,SimRace.Burst,1,0);
                    Run(9,1);
                    yield return Shot("8-bail");
                    Run(30,1);
                    yield return Shot("9-bail-later");
                    while(k.Air>0 || k.Hit>sim.Time)Run(1,1);
                    Place(k,d-12,Lane(d),58);
                    while(k.Air<=0)Run(1,1);
                    Run(1,1|held,jump);
                    while(k.Air>0)Run(1,1|held);
                    Run(8,1);
                    yield return Shot("10-sketchy");
                    k.StarPoints=SimRace.StarMeter;
                    Run(80,1);
                    yield return Shot("11-star-ready");
                    if(seats!=2)
                    {
                        while(!sim.Complete && sim.Time<250*SimRace.Laps)
                        {
                            for(int j=0;j<seats;j++)packet[j]=1;
                            Step(packet);
                        }
                        race.Render(0);race.Finish();
                        Go(Page.Finish);
                        opened=Time.unscaledTime-2;
                        race.Parade(2);
                        yield return new WaitForEndOfFrame();
                        SavePlayerView(directory,"hud-"+seats+"-12-results");
                        yield return null;
                    }
                    Leave();
                    yield return null;
                }
            if(Wanted("crowded"))
                // Everything at its widest in every view at once: long names
                // beside a waiting item, and a warning beside a full purse.
                for(int seats=1;seats<=4;seats++)
                {
                    var drivers=new int[seats];
                    for(int i=0;i<seats;i++)drivers[i]=6+i;
                    Open(seats==1?0:3,drivers,false);
                    Run(200,1);
                    IEnumerator Shot(string name,int age,params int[] moves)
                    {
                        foreach(var k in locals)
                        {
                            k.CollectedCoins=28;
                            k.Item=4;k.ReserveItem=22;
                            k.Ready=k.ReserveReady=0;
                            k.ComboLive=true;
                            k.ComboLength=k.ComboTricks=moves.Length;
                            k.ComboPoints=2450*moves.Length;
                            Array.Copy(moves,k.ComboMoves,moves.Length);
                            k.ComboStep++;
                            k.StarPoints=SimRace.StarMeter;
                            k.WarnedTick=sim.Tick-age;
                            k.WarnedKind=moves.Length>2?SimAircraft.Gyrocopter:SimAircraft.Biplane;
                        }
                        race.Render(0);
                        yield return new WaitForEndOfFrame();
                        SavePlayerView(directory,"crowded-"+seats+"-"+name);
                        yield return null;
                    }
                    yield return Shot("1-long",0,12,10,20,26);
                    yield return Shot("2-long-later",40,12,10,20,26);
                    foreach(var k in locals)k.Air=.7f;
                    yield return Shot("3-short-in-the-air",0,2,33);
                    Leave();
                    yield return null;
                }
            if(Wanted("hud"))
            {
                helpOpen=true;
                yield return null;
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,"hud-0-controls");
                helpOpen=false;
            }
            Debug.Log("PASS trick views");
            Application.logMessageReceived-=CheckCourseLog;
            Application.Quit(0);
        }
    }
}
