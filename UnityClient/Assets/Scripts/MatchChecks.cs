using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        IEnumerator CheckMatches(string directory)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            yield return null;
            Go(Page.Match,(int)MatchMode.Battle);
            yield return Capture("games");
            for(int pass=0;pass<11;pass++)
            {
                var mode=pass<4?MatchMode.Battle:pass==4?MatchMode.Crown:pass==5?MatchMode.Teams:MatchMode.TeamBattle;
                Go(Page.Match,(int)mode);
                Choose(0,true);
                arena=pass%4;
                count=pass==10?4:pass>=5?2:pass==1?4:pass==2?3:1;
                for(int i=0;i<count;i++)
                {
                    picks[i]=i==0?11:6+i;
                    selectedKarts[i]=i==0?1:4;
                    input.Devices[i]=i==0?Controls.Wasd:Controls.Arrows;
                    stages[i]=0;
                }
                for(int i=0;i<count;i++)Pick(i,"confirm",0);
                if(page==Page.Karts)
                {
                    if(pass==5)yield return Capture("crew");
                    for(int i=0;i<count;i++)if(!RearSeat(i))Pick(i,"confirm",1);
                }
                if(match!=mode || page!=(ArenaGame?Page.Courses:Page.Engine))
                    throw new InvalidOperationException("Wrong match setup page");
                if(pass==0)yield return Capture("arenas");
                course=0;
                seed=61;
                Launch();
                if(page!=Page.Race)throw new InvalidOperationException("Match launch failed");
                int boarded=-1;
                for(int t=0;t<470;t++)
                {
                    packet[0]=1|(pass==5?0:64<<5);
                    if(sim.Battle && boarded<0)
                    {
                        packet[0]=1;
                        if(sim.NearbyBattleKart(locals[0])!=null)
                        {
                            race.Render(.01f);
                            yield return Capture("parked-"+pass);
                            packet[0]=1|SimRace.BoardBit;
                            boarded=t;
                        }
                    }
                    if(sim.CrewBattle)
                    {
                        packet[0]=t>=180?1:pass!=10 && t>=140 && t<140+pass-5?SimRace.BoardBit:0;
                        if(t==183)packet[0]|=SimRace.DeployBit;
                        if(t==195 && ((int)locals[0].Ride!=(pass-5)%SimRace.RideCount || !locals[1].Gunner))
                            throw new InvalidOperationException("Crew spawn failed");
                    }
                    if(pass==3 && t==259)packet[0]=SimRace.BoardBit;
                    if(count>1)packet[1]=(64<<5)|8;
                    if(pass==10)
                    {
                        packet[2]=t>=140 && t<143?SimRace.BoardBit:1;
                        packet[3]=64<<5;
                    }
                    Step(packet);
                    if(t%8==0)race.Render(.08f);
                    if(boarded>=0 && t==boarded+12)
                    {
                        if(locals[0].Running)throw new InvalidOperationException("Could not board on "+sim.Arena.Name);
                        race.Render(.01f);
                        yield return Capture("driving-"+pass);
                    }
                    if(pass==3 && t==260)
                    {
                        if(!locals[0].Running || !sim.ParkedInBattle(locals[0]))
                            throw new InvalidOperationException("Battle dismount failed");
                        race.Render(.01f);
                        yield return Capture("dismount");
                    }
                    if(t==254 || t==415 || sim.CrewBattle && (t==159 || t==185 || t==203 || t==229))
                    {
                        race.Render(.01f);
                        yield return Capture("play-"+pass+"-"+t);
                    }
                }
                if(sim.Battle && boarded<0)throw new InvalidOperationException("No reachable kart on "+sim.Arena.Name);
                Finish();
                race.Parade(1);
                yield return Capture("result-"+pass);
                DisposeWorld();Go(Page.Title);
                yield return null;
            }
            Debug.Log("PASS match views");
            Application.Quit(0);

            IEnumerator Capture(string name)
            {
                opened=Time.unscaledTime-2;
                yield return null;
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
            }
        }
    }
}
