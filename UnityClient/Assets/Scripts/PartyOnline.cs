using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        internal const string RoomPath="/paintball-web-v12";

        void OpenWebRoom()
        {
            var pageUrl=new Uri(Application.absoluteURL);
            // Same-origin local development. Never accept a relay from an invitation.
            if(pageUrl.IsLoopback)server=pageUrl.GetLeftPart(UriPartial.Authority);
            OpenOnline();
            var invite=System.Text.RegularExpressions.Regex.Match(pageUrl.Fragment,
                @"^#join=([0-9]{6})(?:&driver=([0-9]{1,2}))?$");
            if(invite.Success)
            {
                joinCode=invite.Groups[1].Value;
                if(int.TryParse(invite.Groups[2].Value,out int driver) && driver<SimRace.DriverCount)
                {
                    picks[0]=driver;
                    selectedKarts[0]=starterKarts[driver];
                    ReserveRoom();
                    return;
                }
            }
            Go(Page.Join,joinCode.Length==6?11:0);
        }
#else
        internal const string RoomPath="/paintball-v12";
#endif
        const int ManualSteering=1<<23;
        // Bit 14 is a reserved one-tick action ignored by older players.
        const int ReadySignal=1<<14;
        int compatibleSeats;
        float nextRaceAt;
        bool circuit;
        int[] standings;
        bool ChoosingRoom => online && lobby!=null && lobby.selecting;
        void ReserveRoom()
        {
            match=MatchMode.Race;
            circuit=false;
            ChangeSeats(count);
            for(int i=0;i<count;i++)
            {
                if(input.Devices[i]==0){Go(Page.Online,3+i);return;}
                stages[i]=0;
                selectedKarts[i]=starterKarts[picks[i]];
            }
            Connect(true);
        }
        void CancelRoom()
        {
            CloseOnline();
            TryAgain();
        }
        bool Continuous => onlineRace!=null && onlineRace.continuous;
        string NextRaceLabel()
        {
            string courseName=roster.Courses[onlineRace.next].Name;
            if(nextRaceAt==0)return "Next up   /   "+courseName;
            int seconds=Mathf.CeilToInt(nextRaceAt-Time.realtimeSinceStartup);
            return seconds>0 ? courseName+"   •   "+seconds+"s" : "Loading "+courseName+"…";
        }
        string server, joinCode="";
        bool online, awaitingSettings, rejoin;
        NativeRoom room;
        NativeRoom.Message lobby, onlineRace;
        SimInputBuffer frames;

        void OpenOnline()
        {
            turnSetup=false;
            roomCC=localEngineCC;
            online=true;
            joinCode="";
            input.PreferMenuDevice();
            ChangeSeats(1);
            Go(Page.Online);
        }

        // A full room or a wrong digit. Choose fewer drivers or correct the
        // code without starting over.
        void TryAgain()
        {
            turnSetup=false;
            roomCC=localEngineCC;
            online=true;
            Go(Page.Online,joinCode.Length>0?1:0);
        }

        void CloseOnline()
        {
            room?.Dispose();
            room=null;
            online=false;
            circuit=false;standings=null;
            awaitingSettings=false;
            lobby=onlineRace=null;
            frames=null;
        }

        void Connect(bool setup=false)
        {
            if(room!=null)
            {
                room.Ready(new ArraySegment<int>(picks,0,count).ToArray(),
                    new ArraySegment<int>(selectedKarts,0,count).ToArray(),
                    partyEnabled && match==MatchMode.Race?blocks:Array.Empty<int>(),
                    course,engineCC,(int)match,arena,circuit,playersOnly);
                Go(Page.Connecting);
                return;
            }
            room=new NativeRoom();
            Go(Page.Connecting);
            room.Connect(server,joinCode,new ArraySegment<int>(picks,0,count).ToArray(),course,engineCC,
                new ArraySegment<int>(selectedKarts,0,count).ToArray(),partyEnabled && match==MatchMode.Race?blocks:Array.Empty<int>(),(int)match,arena,setup,
                joinCode.Length==6?PlayerPrefs.GetString("last-room",""):"");
        }

        void ReturnToRoom()
        {
            room.Back();
            DisposeWorld();
            onlineRace=null;
            frames=null;
            Go(Page.Connecting);
        }

        void ReadRoom()
        {
            while(room!=null && room.TryRead(out var m))
            {
                if(m.type=="error"){Fail(m.message);return;}
                if((m.type=="lobby" || m.type=="start") && !ValidClass(m.cc))
                {
                    Fail("The room sent an unknown engine class. Please rejoin.");return;
                }
                if(m.type=="lobby")
                {
                    if(!string.IsNullOrEmpty(m.ticket) && PlayerPrefs.GetString("last-room","")!=m.ticket)
                    {
                        PlayerPrefs.SetString("last-room",m.ticket);
                        PlayerPrefs.Save();
                    }
                    if(sim!=null || launchPending)DisposeWorld();
                    sound.MenuMusic();
                    frames=null;onlineRace=null;
                    if(m.selecting)
                    {
                        // New arrivals must not reset the host's current choices.
                        bool begin=lobby==null || m.host!=lobby.host;
                        lobby=m;
                        if(begin)
                        {
                            Array.Copy(m.localIds,picks,count);
                            for(int i=0;i<count;i++)
                            {
                                stages[i]=0;
                                selectedKarts[i]=starterKarts[picks[i]];
                            }
                            Go(m.host?Page.Match:Page.Drivers);
                        }
                        continue;
                    }
                    if(page==Page.Lobby && lobby!=null && (lobby.host!=m.host || lobby.waiting!=m.waiting))focus=0;
                    circuit=m.circuit;
                    // A host can make several changes before the first echo returns.
                    // Keep the latest pair together until the relay catches up.
                    if(!awaitingSettings || !m.host || (m.where==course && m.cc==roomCC && m.arena==arena && (ArenaGame || m.playersOnly==playersOnly)))
                    {
                        match=(MatchMode)m.mode;arena=m.arena;course=m.where;roomCC=m.cc;awaitingSettings=false;
                        if(!ArenaGame)playersOnly=m.playersOnly;
                    }
                    lobby=m;
                    Array.Copy(m.localIds,picks,count);
                    bool editing=optionsFrom==Page.Lobby && (page==Page.Settings || page==Page.Keys || page==Page.Credits);
                    if(page!=Page.Lobby && !editing)Go(Page.Lobby);
                }
                else if(m.type=="host" && lobby!=null)
                {
                    if(page==Page.Lobby && lobby.host!=m.host)focus=0;
                    lobby.host=m.host;
                    lobby.hostId=m.hostId;
                    if(onlineRace!=null){onlineRace.host=m.host;onlineRace.hostId=m.hostId;}
                    if(sim!=null && sim.Arena!=null)sim.FollowHost=!m.host;
                }
                else if(m.type=="board" && onlineRace!=null && m.seed==onlineRace.seed && sim!=null && sim.FollowHost && !sim.Complete)
                {
                    sim.ApplyScores(m.rows,m.carrier);
                }
                else if(m.type=="results" && onlineRace!=null && m.seed==onlineRace.seed && sim!=null && page!=Page.Finish)
                {
                    if(!sim.AcceptResults(m.rows) || (circuit && m.points?.Length!=SimRace.DriverCount))
                    {Fail("The room sent invalid results.");return;}
                    onlineRace.rows=m.rows;
                    onlineRace.fastest=m.fastest;onlineRace.lapMs=m.lapMs;
                    nextRaceAt=Time.realtimeSinceStartup+m.seconds;
                    standings=m.points;
                    sound.Pause(false);
                    Finish();
                }
                else if(m.type=="start")
                {
                    awaitingSettings=false;
                    if(m.continuous && (m.next<0 || m.next>=roster.Courses.Length))
                    {Fail("Unknown course in this series.");return;}
                    nextRaceAt=0;
                    if(m.localIds==null || m.localIds.Length!=count){Fail("Check your driver count.");return;}
                    Array.Copy(m.localIds,picks,count);
                    if(page==Page.Keys || page==Page.Settings)PlayerPrefs.Save();
                    onlineRace=m;
                    circuit=m.circuit;standings=null;
                    compatibleSeats=0;
                    course=m.where;match=(MatchMode)m.mode;arena=m.arena;
                    frames=new SimInputBuffer();
                    Load(unchecked((int)m.seed));
                }
                else if(m.type=="history" && sim!=null && !sim.Complete)
                {
                    int size=onlineRace.grid.Length;
                    for(int offset=0;offset<m.inputs.Length;offset+=size)
                    {
                        var chunk=new int[size];
                        Array.Copy(m.inputs,offset,chunk,0,size);
                        if(!frames.Add(m.frame+offset/size,chunk)){Fail("Could not recover your seat.");return;}
                    }
                }
                else if(m.type=="tick" && sim!=null && !sim.Complete)
                {
                    if(!frames.Add(m.frame,m.inputs)){Fail("The race clock stopped. Rejoin the room.");return;}
                    if(m.frame==0)
                    {
                        for(int i=0;i<count;i++)packet[i]|=ReadySignal;
                        room.Input(packet);
                    }
                }
            }
            if(room==null || sim==null || frames==null || sim.Complete)return;
            // Replay recorded inputs without drawing past frames or replaying their effects.
            int due=frames.Count>120?Math.Min(300,frames.Count-8):frames.Due(Time.unscaledDeltaTime);
            for(int n=0;n<due && !sim.Complete;n++)
            {
                var inputs=frames.Take();
                for(int i=0;i<inputs.Length;i++)if(inputs[i]>=0)
                {
                    if(sim.Tick<480 && (inputs[i]&ReadySignal)!=0)compatibleSeats|=1<<i;
                    sim.Karts[i].SteeringAssist=(inputs[i]&ManualSteering)==0;
                    inputs[i]&=~(ManualSteering|ReadySignal);
                }
                // Older clients share the race without the new hazard. Make
                // this decision at the same tick regardless of render rate.
                if(sim.Tick==479)sim.PeanutEnabled=compatibleSeats==(1<<inputs.Length)-1;
                if(PreviewFrame())continue;
                if(frames.Count>60)sim.Step(inputs);
                else Step(inputs);
                if(sim.Arena!=null && onlineRace.host && onlineRace.gentleBots && sim.Tick%6==0)
                    room.Scores(onlineRace.seed,sim);
            }
            if(page!=Page.Race && !sim.Complete)
            {
                if(page==Page.Pause)input.LostPad(count);
                SendControls(false);
            }
            RenderGrid(Time.unscaledDeltaTime,frames.Fraction);
            if(sim.Complete)
            {
                if(onlineRace.gentleBots)
                {
                    var laps=new int[SimRace.DriverCount];
                    if(circuit)foreach(var driver in sim.Karts)laps[driver.Id]=Mathf.RoundToInt(driver.BestLapTime*1000);
                    room.Finished(onlineRace.seed,sim.ResultRows(),laps);
                }
                else {sound.Pause(false);Finish();}
            }
        }

        void SendControls(bool driving)
        {
            for(int i=0;i<count;i++)
            {
                packet[i]=(driving?input.Read(i,count==1):0) | (assist[i]?0:ManualSteering);
            }
            room.Input(packet);
        }

        int RoomOptions=>lobby.host && !lobby.waiting?(ArenaGame?2:4):0;
        void RoomChoice(int dir,bool press)
        {
            if(page==Page.Lobby)
            {
                if(focus==RoomOptions){if(press)OpenSettings();return;}
                if(focus>RoomOptions){if(press)Leave(Page.Title);return;}
                if(focus==0){if(press && lobby.pending==0)room.StartRace();return;}
                if(ArenaGame)arena=Mod(arena+dir,SimArena.Names.Length);
                else if(focus==1)course=circuit?roster.Cups[Mod(Cup+dir,roster.Cups.Length)].Tracks[0]:Mod(course+dir,SimRace.CourseCount);
                else if(focus==3)playersOnly=!playersOnly;
                else SetClass(CycleClass(dir));
                awaitingSettings=true;
                room?.Course(course,engineCC,arena,playersOnly);
                return;
            }
            if(focus==2){ChangeSeats(1+Mod(count-1+dir,4));return;}
            if(focus>=3 && focus<3+count){input.Swap(focus-3,dir);return;}
            if(!press)return;
            if(focus==0){joinCode="";ReserveRoom();}
            else if(focus==1)Go(Page.Join,joinCode.Length==6?11:0);
            else Leave(Page.Title);
        }

        void CodeInput()
        {
            var k=Keyboard.current;
            if(input.Back){Go(Page.Online,1);return;}
            int choice=pendingChoice;pendingChoice=-1;
            if(input.X!=0)focus=focus/3*3+Mod(focus%3+input.X,3);
            if(input.Y!=0)focus=Mod(focus+3*input.Y,12);
            if(input.Accept)choice=k?.enterKey.wasPressedThisFrame==true&&joinCode.Length==6?11:focus;
            if(k!=null)
            {
                for(int i=0;i<10;i++)
                    if(k[(Key)((int)Key.Digit1+(i+9)%10)].wasPressedThisFrame ||
                       k[(Key)((int)Key.Numpad0+i)].wasPressedThisFrame)
                        choice=i==0?10:i-1;
                if(k.backspaceKey.wasPressedThisFrame)choice=9;
            }
            if(choice<0)return;
            if(choice==11){if(joinCode.Length==6)ReserveRoom();return;}
            if(choice==9){if(joinCode.Length>0)joinCode=joinCode.Substring(0,joinCode.Length-1);return;}
            if(joinCode.Length<6)joinCode+=choice==10?0:choice+1;
            if(joinCode.Length==6)focus=11;
        }

        void OnlineScreen()
        {
            float x=width/2-358;
            Banner("Online",page==Page.Lobby?(circuit?"Circuit":MatchNames[(int)match]):"PRIVATE ROOM");
            Box(new Rect(x-32,143,780,670),Panel,24);
            if(page==Page.Online)
            {
                Text("Race friends with a room code",new Rect(x,156,716,68),43,Teal);
                Bar(0,new Rect(x,239,716,75),"Create room",null,true);
                Bar(1,new Rect(x,329,716,75),"Join room",null,true);
                Bar(2,new Rect(x,423,716,60),"Here",count+(count==1?" driver":" drivers"));
                for(int i=0;i<count;i++)Bar(3+i,new Rect(x,493+i*56,716,49),"Player "+(i+1),Controls.Label(input.Devices[i]));
                Bar(3+count,new Rect(x+149,724,418,59),"Back");
                Footer("Up to twelve drivers   /   No chat");return;
            }
            if(page==Page.Join)
            {
                Text("Enter the six digits from your friend",new Rect(x,175,716,60),38,Teal);
                Text(joinCode.PadRight(6,'–'),new Rect(x,235,716,96),77,Sun,block);
                for(int i=0;i<12;i++)
                    Bar(i,new Rect(x+13+i%3*235,354+i/3*105,220,88),
                        i==9?"Delete":i==11?"Continue":i==10?"0":(i+1).ToString(),null,i==11);
                Footer("Type the code or use the number pad");return;
            }
            if(page==Page.Connecting)
            {
                Text(lobby==null?"Connecting…":"Waiting for friends…",new Rect(x,330,716,96),55,Sun);
                Text(lobby==null?"The server may take a minute to wake up.":HostStatus()+" Waiting for friends.",
                     new Rect(x,437,716,60),32,Foam,body);
                Bar(0,new Rect(x+100,605,516,78),"Leave");Footer();return;
            }
            Text("ROOM CODE   /   SHARE WITH FRIENDS",new Rect(x,158,716,46),26,Teal,block);
            Text(lobby.code,new Rect(x,195,716,101),82,Sun,block);
            // One generous row for a small group, then two rows of six.
            int seats=lobby.drivers.Length, rows=seats>6?2:1, across=(seats+rows-1)/rows;
            float cell=716f/across, tall=rows==1?152:78;
            for(int i=0;i<seats;i++)
            {
                int id=lobby.drivers[i];
                bool mine=Array.IndexOf(lobby.localIds,id)>=0;
                float center=x+cell*(i%across+.5f), y=296+i/across*tall;
                Picture(portraits[id],center,y+(rows==1?54:23),rows==1?104:52);
                Text(roster.Drivers[id].Name+(Paired?(i%2==0?" • D":" • G"):""),new Rect(center-cell/2+3,y+(rows==1?103:47),cell-6,rows==1?45:26),rows==1?30:23,mine?Teal:Foam);
            }
            Text(Paired?"D drives, G shoots. Pairs follow the order above.":HostStatus()+(lobby.host && !lobby.waiting?" Start when everyone is here.":" Your drivers are in teal."),
                new Rect(x,451,716,56),30,Frost,body);
            if(lobby.waiting)
            {
                Text("Game in progress",new Rect(x,517,716,90),50,Sun);
                Text(ArenaGame?"You’re in for the next match.":"You’re in for the next race.",new Rect(x,609,716,65),34,Teal);
            }
            else if(lobby.host)
            {
                Bar(0,new Rect(x,510,716,60),lobby.pending>0?"Choosing drivers…":circuit?"Start circuit":ArenaGame?"Start match":"Start race",null,true);
                Bar(1,new Rect(x,578,716,60),ArenaGame?"Arena":circuit?"Cup":"Course",circuit?roster.Cups[Cup].Name:Venue);
                if(ArenaGame)Text(Rules[(int)match],new Rect(x,654,716,60),29,Teal,body);
                else
                {
                    Bar(2,new Rect(x,648,351,60),"Engine",engineCC+"cc");
                    Bar(3,new Rect(x+365,648,351,60),"Race bots",RaceBots);
                }
            }
            else
            {
                Text(Venue,new Rect(x,517,716,90),52,Sun);
                Text(ArenaGame?Rules[(int)match]:engineCC+"cc   /   Race bots  "+RaceBots,new Rect(x,609,716,65),37,Teal);
            }
            Bar(RoomOptions,new Rect(x,726,345,60),"Options");
            Bar(RoomOptions+1,new Rect(x+371,726,345,60),"Leave room");
            Footer(lobby.drivers.Length+" / "+SimRace.GridSize+" drivers   •   "+lobby.devices+(lobby.devices==1?" device":" devices"));
        }
        string HostStatus()=>lobby.host?"You're the host.":roster.Drivers[lobby.hostId].Name+" is hosting.";
    }
}
