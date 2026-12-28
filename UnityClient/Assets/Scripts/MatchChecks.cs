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
            Go(Page.Title,2);
            yield return Capture("guide-title");
            OpenItemGuide();
            int countPages=0;
            foreach(var section in guide.sections)countPages+=section.Pages;
            for(int i=0;i<countPages;i++)
            {
                var entries=CurrentSection.entries;
                for(int j=0;j<entries.Length;j++)
                {
                    var card=entries[j];
                    if(!guideIcons[guideSection][j] || string.IsNullOrWhiteSpace(card.description))
                        throw new InvalidOperationException("Missing guide entry "+card.name);
                    string label=guideSection==0 ? SimRace.ItemNames[card.id] :
                        guideSection==1 ? SimRace.GunName(card.id) : card.name;
                    if(!string.Equals(label,card.name,StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Wrong guide picture for "+card.name);
                }
                yield return Capture("guide-"+i);
                TurnGuide(1);
            }
            if(guideSection!=0 || guidePage!=0)throw new InvalidOperationException("Guide did not wrap");
            TurnGuide(-1);
            if(guideSection!=guide.sections.Length-1)throw new InvalidOperationException("Guide back");
            CloseItemGuide();
            if(page!=Page.Title || focus!=2 || itemsOpen)throw new InvalidOperationException("Guide lost menu focus");
            Go(Page.Join,3);
            joinCode="123";
            if(!AllowsHelp || !GuideShortcut)throw new InvalidOperationException("Missing web entry guide");
            OpenItemGuide();
            CloseItemGuide();
            if(page!=Page.Join || focus!=3 || joinCode!="123")throw new InvalidOperationException("Guide changed the room code");
            yield return Capture("guide-join");
            joinCode="";
            Go(Page.Title);
            Debug.Log("PASS item guide");
            foreach(var order in garageOrder)
                for(int kart=0;kart<SimRace.VehicleCount;kart++)
                    if(Array.IndexOf(order,kart)<0)throw new InvalidOperationException("Missing featured kart");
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
                if(pass==0)
                {
                    Pause();
                    yield return Capture("guide-pause");
                    OpenItemGuide();
                    yield return Capture("guide-battle");
                    CheckTarget(ItemGuide.Blasters,SimRace.SMG);
                    CloseItemGuide();
                    if(page!=Page.Pause)throw new InvalidOperationException("Guide resumed play");
                    Resume();
                }
                if(pass==1 || pass==5 || pass==6)
                {
                    Pause();
                    var first=locals[0];
                    var second=locals[1];
                    int previousGun=second.Gun;
                    if(pass==5)
                    {
                        // Every ID first appears in the HUD after the reel stops.
                        first.Ready=sim.Time;
                        first.ReserveItem=6;
                        foreach(int type in SimRace.Deck)
                        {
                            first.Item=type;
                            OpenItemGuide();
                            CheckTarget(ItemGuide.Prizes,type);
                            CloseItemGuide();
                        }
                        first.Item=SimRace.Chaser;
                        OpenItemGuide();
                        CheckTarget(ItemGuide.Prizes,SimRace.Chaser);
                        yield return Capture("guide-held-prize");
                        CloseItemGuide();
                        first.Ready=sim.Time+1;
                        OpenItemGuide();
                        if(guidePage!=0 || heldEntry!=null)throw new InvalidOperationException("Guide revealed spinning prize");
                        CloseItemGuide();
                        first.Item=first.ReserveItem=-1;
                        first.Ready=0;
                        var walker=new SimKart{Running=true,Gun=SimRace.Lever,Item=SimRace.Mallet,Ready=sim.Time};
                        if(ItemGuide.Equipped(sim,walker)!=(ItemGuide.Blasters,SimRace.Lever))
                            throw new InvalidOperationException("Wrong walking blaster");
                        walker.Gun=0;
                        if(ItemGuide.Equipped(sim,walker)!=(ItemGuide.Prizes,SimRace.Mallet))
                            throw new InvalidOperationException("Missing walking prize");
                        walker.Aircraft=0;
                        foreach(int kind in new[]{SimAircraft.Biplane,SimAircraft.Gyrocopter})
                        {
                            walker.AircraftKind=kind;
                            int expected=kind==SimAircraft.Biplane?SimRace.Laser:SimRace.Beam;
                            if(ItemGuide.Equipped(sim,walker)!=(ItemGuide.Special,expected))
                                throw new InvalidOperationException("Wrong aircraft guide");
                        }
                    }
                    else
                    {
                        // For paired crews both seats use the rear player's active weapon.
                        second.Gun=SimRace.Plasma;
                        second.BackupGun=SimRace.SMG;
                        OpenItemGuide(pass==1?GuideSeat(Controls.Arrows):0);
                        CheckTarget(ItemGuide.Blasters,SimRace.Plasma);
                        yield return Capture(pass==1?"guide-held-split":"guide-held-crew");
                        CloseItemGuide();
                        OpenItemGuide(pass==1?0:1);
                        CheckTarget(ItemGuide.Blasters,pass==1?SimRace.SMG:SimRace.Plasma);
                        CloseItemGuide();
                        second.Gun=previousGun;
                        second.BackupGun=0;
                    }
                    Resume();
                }
                int boarded=-1;
                Vector3 fixedLook=Vector3.zero;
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
                    if(pass==6 && t>=190)
                    {
                        packet[0]=t<235?1:11;
                        packet[1]=64<<5;
                    }
                    Step(packet);
                    if(pass==6 && t>=205 && t%10==5)
                    {
                        race.Render(.02f);
                        var aim=race.View(1).transform.forward;
                        if(t==205)fixedLook=aim;
                        else if(Vector3.Angle(fixedLook,aim)>.1f)
                            throw new InvalidOperationException("Steering rotated gunner view");
                    }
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
            OpenItemGuide();
            if(heldEntry!=null || guideSection!=0 || guidePage!=0)
                throw new InvalidOperationException("Stale held item in title guide");
            CloseItemGuide();
            Debug.Log("PASS held items, hidden rolls, player seats, crew weapons and aircraft guide");
            Debug.Log("PASS match views");
            Application.Quit(0);

            void CheckTarget(int section,int id)
            {
                int index=Array.IndexOf(CurrentSection.entries,heldEntry);
                if(guideSection!=section || index<0 || heldEntry.id!=id || guidePage!=index/ItemGuide.PageSize)
                    throw new InvalidOperationException("Guide missed section "+section+" ID "+id);
            }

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
