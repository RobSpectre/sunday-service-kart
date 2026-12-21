using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    [Serializable] public class PilotInfo { public string Name, Car, Trait; public int Color; }
    [Serializable] public class TrackInfo { public string Name; public int Cup,Sky,Zenith,Sun; public bool Night; }
    [Serializable] public class CupInfo { public string Name; public int[] Tracks; }
    [Serializable] public class Roster { public PilotInfo[] Drivers; public TrackInfo[] Courses; public CupInfo[] Cups; }

    public sealed partial class ServiceKart : MonoBehaviour
    {
        enum Page { Title, Garage, Join, Connecting, Drivers, Karts, Ready, Courses, Loading, Race, Pause, Finish, Settings, Credits, Failure, Opening, Tour, Paddock }
        enum Mode { Single, Cup, Trial, Host, Join }
        Page page, optionsFrom;
        Mode mode;
        int focus, count=1, course, round, cursor, holdFrames;
        int engineCC = 100;
        static readonly int[] Classes = { 50, 100, 200 };
        int Rounds => roster.Cups[Cup].Tracks.Length;
        void SetClass(int cc)
        {
            engineCC = SimRace.NormalizeClass(cc);
            if(room!=null)room.Course(course,GrandPrix,engineCC);
            PlayerPrefs.SetInt("engine-cc",engineCC);
            PlayerPrefs.Save();
        }
        int CycleClass(int direction) => Classes[Mod(Array.IndexOf(Classes,engineCC)+direction,Classes.Length)];
        int MusicTrack => course==12 ? 5 : course==13 ? 2 : course==14 ? 9 :
            course==15 ? 8 : course==16 ? 7 : course==17 ? 6 : course==18 ? 10 : course==19 ? 3 : course;
        readonly int[] picks={0,2,3,5};
        readonly int[] points=new int[6];
        readonly int[] ranks={0,1,2,3,4,5};
        readonly Controls input=new Controls();
        readonly char[] code="0000".ToCharArray();
        int[] packet,localSeats;
        readonly int[] heldFire=new int[4];
        int[] launchGrid, launchVehicles, launchSetups;
        int rocketSeat;
        const string ProtectionKey="newShepardSafeRaces";
        int RocketRest => Mathf.Clamp(PlayerPrefs.GetInt(ProtectionKey,0),0,4);
        int seed;
        float rest, opened;
        bool autoGas, connected, launchPending, networkStarted;
        string error="", pb="", server;
        Roster roster;
        Camera backdrop;
        NativeRoom room;
        NativeRoom.Message lobby;
        SimRace sim;
        SimKart[] locals;
        RaceWorld race;
        KartSound sound;
        AudioOutput audioOutput;
        readonly DisplayOutput displayOutput = new DisplayOutput();
        Ghost ghost;
        internal const string RoomPath="/race-v21";
        public const string PublicServer="wss://sunday-service-kart.onrender.com"+RoomPath;
        SimInputBuffer frames;
        float lastReport;
        int renders, lastTick;
        const string Hex="0123456789ABCDEF";
        float Age => Time.unscaledTime-opened;
        int Cup => roster.Courses[course].Cup;
        bool GrandPrix => room==null ? mode==Mode.Cup : lobby!=null && lobby.grand;
        bool NextRound => GrandPrix && round+1<Rounds;
        static int Mod(int n,int m)=>((n%m)+m)%m;
        static string Clock(float time)
        {
            time=Mathf.Round(Mathf.Max(0,time)*100)/100;
            return ((int)time/60)+":"+(time%60).ToString("00.00",System.Globalization.CultureInfo.InvariantCulture);
        }
        void Awake()
        {
            // All menu and race UI uses explicit rectangles.
            useGUILayout=false;
            Application.runInBackground=true;
            Debug.Log("Sunday Service Kart v"+Application.version);
            QualitySettings.vSyncCount=1;
            Application.targetFrameRate=120;
            RaceGraphics.Load();
            backdrop=gameObject.AddComponent<Camera>();backdrop.clearFlags=CameraClearFlags.SolidColor;
            backdrop.backgroundColor=new Color32(12,30,69,255);backdrop.cullingMask=0;backdrop.depth=-10;
            var listener=new GameObject("Game audio");
            listener.transform.SetParent(transform,false);
            listener.AddComponent<AudioListener>();
            audioOutput=listener.AddComponent<AudioOutput>();
            server=Environment.GetEnvironmentVariable("SSK_SERVER")??PublicServer;
            var args=Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length-1;i++)if(args[i]=="--server")server=args[i+1];
            sound=new KartSound(gameObject);
            input.Reset();
            engineCC=SimRace.NormalizeClass(PlayerPrefs.GetInt("engine-cc",100));
            autoGas=PlayerPrefs.GetInt("autoGas",0)==1;
            LoadUI();
            var data=Resources.Load<TextAsset>("Ported/Catalog");
            if(!data){Fail("Missing assets. Run npm run unity:prepare from the repository.");return;}
            roster=JsonUtility.FromJson<Roster>(data.text);
            if(Array.IndexOf(args,"--test-controls")>=0)
            {
                enabled=false; // Keep virtual pad input out of the menus.
                StartCoroutine(ControlsCheck.Run());
                return;
            }
            if(BeginBenchmark(args))return;
            if(Array.IndexOf(args,"--test-course-loads")>=0)
            {
                StartCoroutine(TestCourseLoads());
                return;
            }
            displayOutput.Restore(args);
            if(Array.IndexOf(args,"--skip-intro")>=0) ShowTitle(false);
            else BeginOpening();
        }
        void Go(Page next,int select=0)
        {
            if(page==Page.Karts&&next!=Page.Karts)CloseGarage();
            page=next;focus=select;pendingChoice=-1;opened=Time.unscaledTime;holdFrames=1;
            if(!AllowsHelp)helpOpen=false;
        }
        void DisposeWorld()
        {
            raceHUD?.Dispose();raceHUD=null;
            race?.Dispose();race=null; sim=null; ghost=null; frames=null;
            input.Quiet();sound.Stop();backdrop.enabled=true;
            launchPending=false;
        }
        void Leave(Page next)
        {
            room?.Dispose();room=null;connected=false;lobby=null;
            engineCC=SimRace.NormalizeClass(PlayerPrefs.GetInt("engine-cc",100));
            DisposeWorld();sound.Song("intro");Go(next);
        }
        void Fail(string why)
        {
            Debug.LogWarning("Session ended: "+why);
            error=why;Leave(Page.Failure);
        }
        void OnDestroy(){CloseTour();CloseGarage();openingRide?.Dispose();room?.Dispose();raceHUD?.Dispose();race?.Dispose();input.Quiet();}
        void OnApplicationFocus(bool focused)
        {
            if(!focused&&page==Page.Race)Pause();
        }
        void Pause()
        {
            input.Quiet();
            Array.Clear(packet,0,packet.Length);
            if(room==null)sound.Pause(true);else room.Input(packet);
            Go(Page.Pause);
        }
        void Resume()
        {
            if(room==null)sound.Pause(false);
            Go(Page.Race);
        }
        void OpenSettings()
        {
            audioOutput.Refresh();
            displayOutput.Refresh();
            optionsFrom=page;Go(Page.Settings);
        }
        void Connect(string joinCode)
        {
            room=new NativeRoom();
            Go(Page.Connecting);
            room.Connect(server,joinCode,Selected(),course,engineCC,Balances());
        }
        int[] Selected(int[] source=null)
        {
            var selected=new int[count];Array.Copy(source??picks,selected,count);return selected;
        }
        void Network()
        {
            while(room!=null && room.TryRead(out var m))
            {
                if(m.type=="error"){Fail(m.message);return;}
                if(m.type=="lobby")
                {
                    if(connected && page==Page.Connecting)
                        Debug.Log($"Room return reply in {Age*1000:F0} ms, {m.drivers.Length} seats");
                    if(!connected||page==Page.Connecting||sim!=null||launchPending)
                    {
                        DisposeWorld();sound.Song("intro");
                    }
                    connected=true;lobby=m;count=m.localIds.Length;engineCC=SimRace.NormalizeClass(m.cc);course=m.where;
                    for(int i=0;i<count;i++)
                    {
                        picks[i]=m.localIds[i];
                        int j=Array.IndexOf(m.drivers,picks[i]);
                        // A quick Setup press can precede the server's echo of a kart change.
                        // Keep edits attached to the model shown on the turntable.
                        bool changed=selectedKarts[i]!=m.vehicles[j];
                        selectedKarts[i]=m.vehicles[j];
                        if(tuning[i]&&changed)StartSetup(i);
                        stages[i]=m.stages[j];
                    }
                    SelectionPage();
                }
                else if(m.type=="shop")
                {
                    if(page==Page.Paddock) OpenPaddock();
                }
                else if(m.type=="grid")
                {
                    if(page!=Page.Paddock){Fail("Unexpected race grid.");return;}
                    CommitGrid(m.orders);
                    if(room==null)return;
                }
                else if(m.type=="start")
                {
                    if(m.localIds==null || m.localIds.Length!=count || m.grid==null ||
                       Array.Exists(m.localIds,id=>Array.IndexOf(m.grid,id)<0))
                    {Fail("Local driver missing from the starting grid.");return;}
                    engineCC=SimRace.NormalizeClass(m.cc);course=m.where;Array.Copy(m.localIds,picks,count);
                    round=m.round;
                    lobby.grand=m.grand;
                    if(round==0)Array.Clear(points,0,points.Length);
                    Load(m.grid,unchecked((int)m.seed),m.vehicles,m.rocketSeat,m.setups);
                }
                else if(m.type=="tick"&&sim!=null&&!sim.Complete)
                {
                    if(frames==null||!frames.Add(m.frame,m.inputs)){Fail("Room clock lost. Rejoin between races.");return;}
                }
            }
            if(frames==null || sim.Complete)return;
            int due=frames.Due(Time.unscaledDeltaTime);
            if(due>0)networkStarted=true;
            for(int i=0;i<due && !sim.Complete;i++)Step(frames.Take());
            renders++;
            float elapsed=Time.unscaledTime-lastReport;
            if(elapsed>=15 || sim.Complete)
            {
                Debug.Log($"Online {sim.Tick} ticks, {renders/elapsed:F1} fps, {(sim.Tick-lastTick)/elapsed:F1} Hz, {frames.Count} queued, {frames.Stalls} stalls total");
                lastReport=Time.unscaledTime;lastTick=sim.Tick;renders=0;
            }
        }
        void Load(int[] grid=null,int? raceSeed=null,int[] vehicles=null,int scheduled=-1,int[] setups=null)
        {
            DisposeWorld();
            launchGrid=grid??Selected();seed=raceSeed??Environment.TickCount;
            launchVehicles=vehicles??Selected(selectedKarts);
            launchSetups=setups??new int[launchGrid.Length];
            if(room==null)for(int i=0;i<count;i++)launchSetups[i]=SavedSetup(i,launchVehicles[i]).Code;
            rocketSeat=mode==Mode.Trial?-1:room!=null?scheduled:
                SimRocketChance.Pick(launchVehicles,RocketRest,new System.Random(seed));
            networkStarted=false;launchPending=true;Go(Page.Loading);
        }
        static SimTrack ReadCourse(int id)
        {
            var path=Path.Combine(Application.streamingAssetsPath,"Routes",id+".json");
            var track=JsonUtility.FromJson<SimTrack>(File.ReadAllText(path));
            var solids=Path.Combine(Application.streamingAssetsPath,"KartArt","solids"+id+".json");
            track.Scenery=JsonUtility.FromJson<SimScenery>(File.ReadAllText(solids));
            if(track.Scenery?.boxes==null || track.Scenery.boxes.Length==0)
                throw new InvalidDataException("Missing course collision data.");
            return track;
        }
        void CommitGrid(int[] kits)
        {
            if(kits==null || kits.Length!=launchGrid.Length || Array.Exists(kits,kit=>!SimWallet.Valid(kit)))
            {Fail("Invalid grid orders.");return;}
            for(int i=0;i<count;i++)if(!wallets[i].CanBuy(kits[localSeats[i]]))
            {Fail("Insufficient funds for grid order.");return;}
            sim.EquipGrid(kits);
            for(int i=0;i<count;i++)wallets[i].Buy(kits[localSeats[i]]);
            if(Array.IndexOf(launchVehicles,4)>=0)
            {
                PlayerPrefs.SetInt(ProtectionKey,SimRocketChance.AfterRace(RocketRest,rocketSeat));
                PlayerPrefs.Save();
            }
            race.ClosePaddock();
            Go(Page.Race);
            if(room!=null)
            {
                frames=new SimInputBuffer();
                lastReport=Time.unscaledTime;lastTick=renders=0;
            }
        }
        void Launch()
        {
            launchPending=false;
            try
            {
                RaceWorld.PrepareRaceCode();
                var track=ReadCourse(course);
                sim=new SimRace(track,launchGrid,seed,mode==Mode.Trial,launchVehicles,rocketSeat,launchSetups,engineCC);
                if(mode!=Mode.Trial)sim.StartLeMans(null,null);
                Debug.Log($"Course {track.Id} • {mode} • {sim.Finds.Length} on-foot pickups");
                packet=new int[count];locals=new SimKart[count];localSeats=new int[count];
                rest=0;pb="";
                for(int i=0;i<count;i++)
                {
                    int seat=Array.IndexOf(launchGrid,picks[i]);
                    locals[i]=sim.Karts[seat];localSeats[i]=seat;
                    input.Rear[i]=false;
                }
                if(mode==Mode.Trial)ghost=new Ghost(course,picks[0],locals[0].Vehicle,locals[0].Setup.Code,engineCC);
                race=new RaceWorld();
                race.Open(sim,locals,roster.Courses[course],input,sound,ghost);
                sound.QueueSong("soundtrack/"+MusicTrack);
                MapBuild(track);
                race.Render(0);
                backdrop.enabled=false;
                if(mode==Mode.Trial)Go(Page.Race);
                else BeginPaddock();
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);Fail("Could not load "+roster.Courses[course].Name+". "+ex.Message);
            }
        }
        static void ClearEdges(int[] packed)
        {
            for(int i=0;i<packed.Length;i++)if(packed[i]>=0)packed[i]&=~Controls.Edges(packed[i]);
        }
        void Step(int[] packed)
        {
            if(sim.Complete)return;
            race.CapturePose();
            sim.Step(packed);
            if(sim.Tick==60||sim.Tick==120)sound.Tone(2);
            if(sim.Tick==180){ sound.Tone(6);sound.StartSong(); }
            ghost?.Sample(sim);
        }
        void Drive()
        {
            input.ReadMouse(locals);
            for(int i=0;i<count;i++)
            {
                int buttons=input.Read(i,autoGas&&room==null,count==1,locals[i].Running,locals[i].Running&&!locals[i].Down&&locals[i].Find>=0);
                // Preserve a brief click between local simulation steps.
                heldFire[i]=buttons&(512<<5);
                packet[i]=buttons|(packet[i]&(Controls.Edges(packet[i])|(room==null && locals[i].Running?512<<5:0)));
            }
            if(room!=null)
            {
                room.Input(packet);ClearEdges(packet);
            }
            else
            {
                rest+=Mathf.Min(Time.unscaledDeltaTime,.24f);
                while(rest>=SimRace.Dt&&!sim.Complete)
                {
                    Step(packet);ClearEdges(packet);
                    for(int i=0;i<count;i++)packet[i]=(packet[i]&~(512<<5))|heldFire[i];
                    rest-=SimRace.Dt;
                }
            }
        }
        void Finish()
        {
            sound.Stop();input.Quiet();
            sound.Song("soundtrack/"+(Cup==2?"ny-finish":(course==0?1:0).ToString()));
            if(GrandPrix)
            {
                sim.ScoreRound(points,ranks);
                if(!NextRound && room==null)
                {
                    string key="cup-"+engineCC+"-"+Cup;
                    PlayerPrefs.SetInt(key,Math.Min(PlayerPrefs.GetInt(key,6),Array.IndexOf(ranks,picks[0])+1));
                    PlayerPrefs.Save();
                }
            }
            else if(room==null&&count==1&&locals[0].Finished>0)
            {
                string key=RecordKey(course);
                var best=PlayerPrefs.GetFloat(key,float.MaxValue);
                if(locals[0].Finished<best)
                {
                    PlayerPrefs.SetFloat(key,locals[0].Finished);
                    ghost?.Save();pb="NEW RECORD   ";
                }
                PlayerPrefs.Save();
            }
            if(mode!=Mode.Trial)
                for(int i=0;i<count;i++)wallets[i].Award(locals[i]);
            race.Finish();Go(Page.Finish);
        }
        void Repeat()
        {
            if(room!=null)
            {
                Debug.Log($"Returning to room after {Age:F2}s on results");
                room.Back(RocketRest>0,Winnings(),CoinWinnings());Go(Page.Connecting);return;
            }
            if(mode==Mode.Cup)
            {
                round=(round+1)%Rounds;if(round==0)Array.Clear(points,0,6);
                course=roster.Cups[Cup].Tracks[round];
            }
            Load();
        }
        void Update()
        {
            if(benchmark!=null){RunBenchmark();return;}
            displayOutput.Update(page==Page.Settings);
            input.ReadMenu();
            if(page==Page.Tour){TourInput();return;}
            if(page==Page.Opening){AdvanceOpening();return;}
            if(room!=null)Network();
            if(page==Page.Paddock){UpdatePaddock();return;}
            if(AllowsHelp && HandleHelp())return;
            if(page==Page.Title && ReplayPressed()){BeginOpening();return;}
            if(launchPending&&Time.frameCount>0&&Age>.1f){Launch();return;}
            // Joining pins the chosen devices to local seat order, independent
            // of the sorted race grid and transient controller disconnects.
            if(page==Page.Garage||(Selecting&&room==null))input.Refresh(count);
            if(page==Page.Race||((page==Page.Pause||page==Page.Settings||page==Page.Credits)&&room!=null&&sim!=null))
            {
                if(page==Page.Race)
                {
                    if(input.Pause&&Age>.18f){Pause();return;}
                    if(Keyboard.current!=null&&Keyboard.current.mKey.wasPressedThisFrame)
                    {sound.Music=sound.Music>0?0:.6f;sound.Apply();}
                    Drive();
                }
                race.Render(Time.unscaledDeltaTime,frames?.Fraction ?? rest/SimRace.Dt);
                if(sim.Complete){Finish();return;}
                if(page==Page.Race)return;
            }
            if(page==Page.Finish)
            {
                race.Parade(Age);
                if(room!=null && Age>=15){Repeat();return;}
            }
            if(page==Page.Connecting && connected)return;
            if(holdFrames>0){holdFrames--;return;}
            if(page==Page.Loading)return;
            if(page==Page.Pause&&input.Pause){Resume();return;}
            if(Selecting){SelectionInput();return;}
            if(input.Back){Back();return;}
            if(page==Page.Garage&&Keyboard.current?.spaceKey.wasPressedThisFrame==true)
            {StartFromGarage();return;}
            if(page==Page.Join){JoinKeys();return;}
            bool press=input.Accept;int direction=input.X;
            int vertical=input.Y;
            if(page==Page.Pause||page==Page.Finish||page==Page.Title)
            {
                if(vertical==0)vertical=direction;
                direction=0;
            }
            if(vertical!=0){focus=Mod(focus+vertical,RowCount());sound.Tone(1);}
            if(pendingChoice>=0){focus=pendingChoice;pendingChoice=-1;direction=pendingDirection;press=direction==0;}
            if(press||direction!=0)
            {
                sound.Tone(press?4:1);
                Choose(press?1:direction,press);
            }
        }
    }
}
