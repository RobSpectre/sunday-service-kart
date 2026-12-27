using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        bool testingPartyViews;

        // Exercise the same on-foot pickup, paint and re-entry inputs as
        // the player. P4 remains seated to check private balloon layers.
        static int BalloonCheckInput(SimRace race,SimKart k)
        {
            if(k.Finished>=0)return 0;
            bool pop=k.UpcomingStation>=0 && race.Stations[k.UpcomingStation].Type==SimStation.Pop;
            if(!pop)return k.Running ? (128<<5)|1 : 1;
            if(!k.Running)return k.StationGap<=38 ? SimRace.BoardBit|1 : 1;
            if(k.Gun!=0)return 64<<5;
            SimRace.Pickup stand=null;
            foreach(var p in race.GunPickups)
                if(stand==null || Math.Abs(p.Distance-k.Distance)<Math.Abs(stand.Distance-k.Distance))stand=p;
            if(stand==null)throw new InvalidOperationException("No paint stands");
            float x=stand.At.X-k.X,z=stand.At.Z-k.Z;
            double f=x*Math.Sin(k.Heading)+z*Math.Cos(k.Heading);
            double side=x*Math.Cos(k.Heading)-z*Math.Sin(k.Heading);
            return (f>.2?1:f<-.2?2:0) | (side>.2?8:side<-.2?4:0);
        }

        void CheckZelda()
        {
            Transform dog=null;
            foreach(Transform child in race.View(0).transform.parent.Find("Pickups"))
            {
                if(child.name!="Zelda")continue;
                if(dog!=null)throw new InvalidOperationException("Duplicate Labrador");
                dog=child;
            }
            if(dog==null)throw new InvalidOperationException("Missing Labrador");
            for(int i=0;i<locals.Length;i++)
            {
                float left=sim.Length-locals[i].Distance;
                bool approach=locals[i].Cut<0 && left>=0 && left<=125;
                bool shown=dog.gameObject.activeInHierarchy &&
                    (race.View(i).cullingMask & (1<<dog.gameObject.layer))!=0;
                if(approach!=shown)throw new InvalidOperationException("Wrong Labrador visibility for P"+(i+1));
            }
        }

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

        // Use a disposable record and leave the family's profile alone.
        // Launch on a 1920×1080 (or larger) screen.
        IEnumerator TestReplay(string directory)
        {
            testingPartyViews=testingTurns=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            string key="test-race-checkpoints-"+SimRace.Laps;
            void Check(bool ok,string message)
            {
                if(!ok)throw new InvalidOperationException(message);
            }
            IEnumerator Capture(string name)
            {
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
            }
            IEnumerator Resize(int dir,int target)
            {
                int tick=sim.Tick;
                OpenSettings();focus=6;Choose(dir,false);
                for(int i=0;i<100 && Screen.width!=target;i++)yield return null;
                Check(Screen.width==target && !Screen.fullScreen,"Window did not reach "+target);
                Check(sim.Tick==tick,"Resizing advanced the race");
                yield return Capture("options-"+target);
                Back();Resume();race.Render(0);
                yield return null;
            }
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            for(int i=0;i<100 && Screen.width!=1280;i++)yield return null;
            yield return null;
            count=1;course=SimRace.CloudCarnival;
            selectedKarts[0]=starterKarts[picks[0]];
            partyEnabled=assist[0]=true;
            PlayerPrefs.DeleteKey(key);
            Load(23);
            for(int lap=1;lap<=2;lap++)
            {
                Launch();
                Check(page==Page.Race && sim.Track.Id==course,"Wrong course on rematch");
                raceHUD.Pace=new LapPace(key);
                packet[0]=(64<<5)|1;
                bool cue=false,meter=false,approach=false;
                while(!sim.Complete && sim.Time<240*SimRace.Laps)
                {
                    Step(packet);
                    if(lap==1 && !approach && locals[0].Lap==SimRace.Laps && locals[0].Distance>=sim.Length-32)
                    {
                        approach=true;
                        race.Render(SimRace.Dt);
                        CheckZelda();
                        yield return Capture("zelda");
                    }
                    if(lap==1 && sim.Tick==420)
                    {
                        Pause();
                        yield return Resize(-1,960);
                        yield return Capture("small");
                        Pause();
                        yield return Resize(1,1280);
                        packet[0]=(64<<5)|1;
                    }
                    if(lap==2 && !cue && raceHUD.Pace.Cue(sim.Time)!=null)
                    {
                        cue=true;
                        race.Render(0);
                        yield return Capture("checkpoint");
                    }
                    if(!meter && locals[0].Level>0)
                    {
                        meter=true;
                        race.Render(0);
                        yield return Capture("drift-"+lap);
                    }
                }
                Check(sim.Complete && locals[0].Lap==SimRace.Laps && locals[0].Finished>0 &&
                    (lap==1 ? approach : cue),"Missing finish approach or saved splits on rematch");
                race.Render(0);Finish();
                opened=Time.unscaledTime-1;
                race.Parade(1);
                yield return Capture("result-"+lap);
                Check(LapPace.Read(key)>0 && RowCount()==3,"Missing record or podium action");
                focus=lap-1;Choose(1,true);
                Check(page==Page.Loading && launchPending,"No follow-up race");
                Check((course==SimRace.CloudCarnival)==(lap==1),"Unexpected next course");
                yield return null;
            }
            int next=course;
            Launch();
            Check(page==Page.Race && sim.Track.Id==next && locals[0].Id==picks[0],"Lost the driver on course change");
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(key+"-pace");
            for(int i=0;i<3;i++)PlayerPrefs.DeleteKey(key+"-pace"+i);
            PlayerPrefs.Save();
            Debug.Log("PASS window resize, saved pace, race again and next course");
            Application.Quit(0);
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
            bool highFive=Array.IndexOf(Environment.GetCommandLineArgs(),"--test-pals")>=0;
            bool peanut=Array.IndexOf(Environment.GetCommandLineArgs(),"--test-peanuts")>=0;
            var tour=peanut ? new[]{0,10,SimRace.PumpkinParade} :
                highFive ? new[]{SimRace.CloudCarnival,SimRace.PumpkinParade} :
                new[]{2,3,SimRace.CloudCarnival,SimRace.PumpkinParade};
            foreach(int id in tour)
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
                    partyLayout:highFive && carnival ? new[]{0,2,0,2,0,2} : SimRace.DefaultPartyLayout);
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3},crowned:highFive && harvest);
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);

                var lead=locals[0];
                race.Render(0);
                CheckZelda();
                void Advance()
                {
                    if(sim.Complete || sim.Time>250*SimRace.Laps)
                        throw new InvalidOperationException("Party check timed out on lap "+lead.Lap+" at "+lead.Distance);
                    for(int i=0;i<seats;i++)
                    {
                        var k=locals[i];
                        packet[i]=i!=3 && !highFive && !peanut ? BalloonCheckInput(sim,k) : 1;
                        if(highFive)
                        {
                            float aim=0;
                            if(k.PalIndex<sim.Pals.Length && sim.Pals[k.PalIndex].D-k.Distance<125)
                                aim=sim.Pals[k.PalIndex].Lane;
                            if(Math.Abs(k.GuideLane-aim)>.13f)packet[i]|=k.GuideLane<aim?8:4;
                        }
                    }
                    Step(packet);
                }

                bool lookBack=false;
                IEnumerator Capture(string label,float paradeAge=0)
                {
                    if(paradeAge==0)race.Render(0);
                    yield return null;
                    input.Rear[0]=lookBack;
                    if(paradeAge>0)race.Parade(paradeAge);
                    else race.Render(.14f);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,prefix+"-"+label);
                    Debug.Log($"PARTY {prefix}/{label} tick={sim.Tick} distance={lead.Distance:F1} stars={lead.Stars}");
                }

                if(peanut)
                {
                    var voice=Resources.Load<AudioClip>("Toasty");
                    if(!voice || voice.length<1.9f || !sim.HasPeanuts)
                        throw new InvalidOperationException("Missing roadside throw or voice");
                    prefix="toasty-"+id;
                    while(sim.PeanutCall==0)Advance();
                    yield return Capture("call");
                    while(sim.Peanuts[0].Progress<.5f)Advance();
                    yield return Capture("throw");
                    while(lead.Distance<sim.PeanutDistance-25)Advance();
                    yield return Capture("dodge");
                    while(lead.Distance<sim.PeanutDistance+45)Advance();
                    if(sim.PeanutCall!=1)throw new InvalidOperationException("Repeated peanut call");
                    while(!sim.Complete)Advance();
                    if(sim.PeanutCall!=SimRace.Laps || lead.Lap!=SimRace.Laps || lead.Finished<0)
                        throw new InvalidOperationException("Missing peanut volley or finish");
                    Debug.Log("PASS peanut cameo "+id);
                    DisposeWorld();
                    Go(Page.Title);
                    yield return null;
                    continue;
                }
                if(highFive)
                {
                    foreach(var pal in sim.Pals)
                    {
                        // The run-up, the slap and the lap of honour.
                        while(lead.Distance<pal.D-60)Advance();
                        yield return Capture("pal-"+pal.Friend+"-spot");
                        while(lead.Distance<pal.D-13)Advance();
                        yield return Capture("pal-"+pal.Friend);
                        int five=lead.HighFives;
                        while(lead.HighFives==five)
                        {
                            if(lead.Distance>pal.D+4)throw new InvalidOperationException("Missed "+pal.Friend);
                            Advance();
                        }
                        foreach(int tick in new[]{2,7,16,30,48,66})
                        {
                            while(sim.Time-lead.FiveAt<tick*SimRace.Dt)Advance();
                            yield return Capture("pal-"+pal.Friend+"-"+tick.ToString("00"));
                            if(tick!=30)continue;
                            lookBack=true;
                            yield return Capture("pal-"+pal.Friend+"-behind");
                            lookBack=false;
                        }
                    }
                    while(lead.Distance<sim.Pals[2].D+43)Advance();
                    if(lead.HighFives!=3)throw new InvalidOperationException("Missed a high five");
                    yield return Capture("ducklings");
                }
                else if(carnival || harvest)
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
                        float gap=station.Type==SimStation.Ramp?8:station.Type==SimStation.Pop?44:14;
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

                if(seats>1)
                {
                    while(lead.RaceDistance<sim.RaceLength-32)Advance();
                    race.Render(0);
                    CheckZelda();
                }
                while(!sim.Complete)Advance();
                for(int i=0;i<seats;i++)
                {
                    // P4 and the high-five tour stay seated. The carnival
                    // high-five layout has only ramps and turbo lanes.
                    int expectedStars=i==3 || highFive && harvest ? 4 : SimRace.PartyCount;
                    if(locals[i].Stars!=expectedStars || locals[i].Lap!=SimRace.Laps || locals[i].Finished<0)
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
