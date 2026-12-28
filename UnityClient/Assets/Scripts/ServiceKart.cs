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
        enum Page { Title, Clubhouse, Garage, Match, Drivers, Karts, Engine, Courses, TurnReady, Loading, Race, Pause, Finish, Settings, Keys, Credits, Failure, Tour, Opening, Online, Join, Connecting, Lobby, Tune }
        Page page, optionsFrom;
        int focus, count=1, course=SimRace.CloudCarnival, holdFrames;
        const string EngineKey="paintball-engine-cc";
        static readonly int[] Classes={50,100,200};
        int localEngineCC=50, roomCC=50;
        // Room choices are temporary, even for the host. Start is authoritative.
        int engineCC=>onlineRace?.cc ?? (online?roomCC:localEngineCC);
        bool CanPickClass=>!online || (lobby?.host ?? (joinCode.Length==0));
        static bool ValidClass(int cc)=>Array.IndexOf(Classes,cc)>=0;
        static string ClassName(int cc)=>cc==50?"Cruise":cc==100?"Sport":"Expert";
        int CycleClass(int dir)=>Classes[Mod(Array.IndexOf(Classes,engineCC)+dir,Classes.Length)];

        void SetClass(int cc)
        {
            if(!CanPickClass || !ValidClass(cc) || cc==engineCC)return;
            if(online)
            {
                roomCC=cc;
                return;
            }
            localEngineCC=cc;
            if(testingTurns || testingCourseLoads)return;
            PlayerPrefs.SetInt(EngineKey,cc);
            PlayerPrefs.Save();
        }
        readonly int[] picks={6,7,8,9};
        readonly Controls input=new Controls();
        int[] packet;
        int seed;
        float rest, opened;
        bool launchPending;
        string error="", pb="";
        Roster roster;
        Camera backdrop;
        SimRace sim;
        SimKart[] locals;
        RaceWorld race;
        KartSound sound;
        AudioOutput audioOutput;
        readonly DisplayOutput displayOutput = new DisplayOutput();
        float Age => Time.unscaledTime-opened;
        int Cup => roster.Courses[course].Cup;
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
#if UNITY_WEBGL && !UNITY_EDITOR
            server="wss://sunday-service-kart.onrender.com";
#else
            var args=Environment.GetCommandLineArgs();
            server=Environment.GetEnvironmentVariable("SSK_SERVER")??"wss://sunday-service-kart.onrender.com";
            int host=Array.IndexOf(args,"--server");
            if(host>=0 && host+1<args.Length)server=args[host+1];
#endif
            sound=new KartSound(gameObject);
            input.Reset();
            LoadUI();
            LoadPartyProfile();
            LoadDares();
#if SSK_TUNING
            LoadTuning();
#endif
            var data=Resources.Load<TextAsset>("Ported/Catalog");
            if(!data){Fail("Missing assets. Run npm run unity:prepare from the repository.");return;}
            roster=JsonUtility.FromJson<Roster>(data.text);
            if(roster?.Drivers?.Length!=SimRace.DriverCount || roster.Courses?.Length!=SimRace.CourseCount)
            {Fail("Rebuild the course and driver catalog with npm run unity:prepare.");return;}
#if UNITY_WEBGL && !UNITY_EDITOR
            OpenWebRoom();
#else
            int matches=Array.IndexOf(args,"--test-matches");
            if(matches>=0 && matches+1<args.Length){StartCoroutine(CheckMatches(args[matches+1]));return;}
            if(Array.IndexOf(args,"--test-controls")>=0)
            {
                enabled=false; // Keep virtual pad input out of the menus.
                StartCoroutine(ControlsCheck.Run());
                return;
            }
            if(Array.IndexOf(args,"--test-turns")>=0)
            {
                StartCoroutine(TestTurns());
                return;
            }
            int capture=Array.IndexOf(args,"--test-party-views");
            int replay=Array.IndexOf(args,"--test-replay");
            int walk=Array.IndexOf(args,"--test-pickups");
            if(walk>=0 && walk+1<args.Length)
            {
                StartCoroutine(TestPickups(args[walk+1]));
                return;
            }
            int moves=Array.IndexOf(args,"--test-footwork");
            if(moves>=0 && moves+1<args.Length)
            {
                StartCoroutine(TestFootwork(args[moves+1]));
                return;
            }
            if(replay>=0 && replay+1<args.Length)
            {
                StartCoroutine(TestReplay(args[replay+1]));
                return;
            }
            if(capture>=0 && capture+1<args.Length)
            {
                StartCoroutine(TestPartyViews(args[capture+1]));
                return;
            }
            int tour=Array.IndexOf(args,"--test-scenery");
            if(tour>=0 && tour+1<args.Length)
            {
                StartCoroutine(TestSceneryViews(args[tour+1],tour+2<args.Length?args[tour+2]:null));
                return;
            }
            int field=Array.IndexOf(args,"--test-field");
            if(field>=0 && field+1<args.Length)
            {
                StartCoroutine(TestField(args[field+1]));
                return;
            }
            int handling=Array.IndexOf(args,"--test-driving-views");
            if(handling>=0 && handling+1<args.Length)
            {
                StartCoroutine(TestDrivingViews(args[handling+1]));
                return;
            }
            int tricks=Array.IndexOf(args,"--test-tricks");
            if(tricks>=0 && tricks+1<args.Length)
            {
                StartCoroutine(TestTrickViews(args[tricks+1],tricks+2<args.Length && !args[tricks+2].StartsWith("-")?args[tricks+2]:null));
                return;
            }
            int wild=Array.IndexOf(args,"--test-crash");
            if(wild>=0 && wild+1<args.Length)
            {
                StartCoroutine(TestCrashViews(args[wild+1],wild+2<args.Length?args[wild+2]:null));
                return;
            }
            int together=Array.IndexOf(args,"--test-together");
            if(together>=0 && together+1<args.Length)
            {
                StartCoroutine(TestTogetherViews(args[together+1],together+2<args.Length && !args[together+2].StartsWith("-")?args[together+2]:null));
                return;
            }
            int rooms=Array.IndexOf(args,"--test-online");
            if(rooms>=0 && rooms+1<args.Length)
            {
                var options=new string[args.Length-rooms-2];
                Array.Copy(args,rooms+2,options,0,options.Length);
                StartCoroutine(TestOnline(args[rooms+1],options));
                return;
            }
            int people=Array.IndexOf(args,"--test-roster");
            if(people>=0 && people+1<args.Length)
            {
                StartCoroutine(TestRoster(args[people+1]));
                return;
            }
            int coat=Array.IndexOf(args,"--test-paint-coat");
            if(coat>=0 && coat+1<args.Length)
            {
                StartCoroutine(TestPaintCoat(args[coat+1]));
                return;
            }
            int flight=Array.IndexOf(args,"--test-aircraft");
            if(flight>=0 && flight+1<args.Length)
            {
                var rest=new string[args.Length-flight-2];
                Array.Copy(args,flight+2,rest,0,rest.Length);
                StartCoroutine(TestAircraft(args[flight+1],rest));
                return;
            }
            int planes=Array.IndexOf(args,"--test-aircraft-art");
            if(planes>=0 && planes+1<args.Length)
            {
                StartCoroutine(TestAircraftArt(args[planes+1]));
                return;
            }
            int dogs=Array.IndexOf(args,"--test-dogs");
            if(dogs>=0 && dogs+1<args.Length)
            {
                StartCoroutine(TestDogViews(args[dogs+1]));
                return;
            }
            int shine=Array.IndexOf(args,"--test-glow");
            if(shine>=0 && shine+1<args.Length)
            {
                int end=shine+2;
                while(end<args.Length && !args[end].StartsWith("-"))end++;
                var parts=new string[end-shine-2];
                Array.Copy(args,shine+2,parts,0,parts.Length);
                StartCoroutine(TestGlow(args[shine+1],parts));
                return;
            }
            if(BeginBenchmark(args) || BeginCourseViews(args) || BeginKartViews(args))return;
            if(Array.IndexOf(args,"--test-course-loads")>=0)
            {
                StartCoroutine(TestCourseLoads());
                return;
            }
            int savedCC=PlayerPrefs.GetInt(EngineKey,50);
            if(ValidClass(savedCC))localEngineCC=savedCC;
            displayOutput.Restore(args);
            if(Array.IndexOf(args,"--skip-intro")>=0)Go(Page.Title);
            else StartOpening();
#endif
        }
        void Go(Page next,int select=0)
        {
            if(next==Page.Title)match=MatchMode.Race;
            if(next==Page.Title || next==Page.TurnReady || (next==Page.Garage && race==null))
                sound.MenuMusic();
            if(page==Page.Karts&&next!=Page.Karts)CloseGarage();
            if(next!=Page.Pause && next!=Page.Settings && next!=Page.Keys && next!=Page.Credits && next!=Page.Tune)input.OwnMenu(false);
            if(page!=next){cameFrom=page;itemsOpen=false;}
            page=next;focus=next==Page.Engine?Array.IndexOf(Classes,engineCC):select;
            pendingChoice=-1;opened=Time.unscaledTime;holdFrames=1;
            if(!AllowsHelp)helpOpen=false;
        }
        void DisposeWorld()
        {
            raceHUD?.Dispose();raceHUD=null;
            race?.Dispose();race=null; sim=null; dares=null; awards=null;
            input.Quiet();sound.Stop();backdrop.enabled=true;
            launchPending=false;
        }
        void Leave(Page next)
        {
            CloseOnline();DisposeWorld();EndTurns();Go(next);
        }
        void Fail(string why)
        {
            Debug.LogWarning("Session ended: "+why);
            // Not in the room yet: the code and the players are worth keeping.
            rejoin=room!=null && lobby==null;
            error=why;Leave(Page.Failure);
        }
        void OnDestroy(){ReleaseGuide();openingRide?.Dispose();CloseOnline();CloseTour();CloseGarage();raceHUD?.Dispose();race?.Dispose();input.Quiet();}
        void OnApplicationFocus(bool focused)
        {
            if(!focused&&page==Page.Race)Pause();
        }
        void Pause()
        {
            // Menu inputs can later change PauseDevice, e.g. Escape in Options.
            pausedGuideSeat=input.Pause?GuideSeat(input.PauseDevice):0;
            input.Quiet();
            Array.Clear(packet,0,packet.Length);
            if(room==null)sound.Pause(true);else SendControls(false);
            input.OwnMenu(room!=null && count>1,input.Pause);
#if SSK_TUNING
            if(Tunable && input.MissingSeat==0){OpenTuning();return;}
#endif
            Go(Page.Pause);
        }
        void Resume()
        {
#if SSK_TUNING
            KeepTuning();
#endif
            if(room==null)sound.Pause(false);
            Go(Page.Race);
        }
        void OpenSettings()
        {
            audioOutput.Refresh();
            displayOutput.Refresh();
            optionsFrom=page;Go(Page.Settings);
        }
        void Load(int? raceSeed=null)
        {
            DisposeWorld();
            seed=raceSeed??Environment.TickCount;
            launchPending=true;
            Go(Page.Loading);
        }
        static SimTrack ReadCourse(int id)
        {
            var path=Path.Combine(KartFiles.Root,"Routes",id+".json");
            var track=JsonUtility.FromJson<SimTrack>(KartFiles.ReadAllText(path));
            var solids=Path.Combine(KartFiles.Root,"KartArt","solids"+id+".json");
            track.Scenery=JsonUtility.FromJson<SimScenery>(KartFiles.ReadAllText(solids));
            if(track.Scenery?.boxes==null || track.Scenery.boxes.Length==0)
                throw new InvalidDataException("Missing course collision data.");
            return track;
        }
        void Launch()
        {
            launchPending=false;
            try
            {
                RaceWorld.PrepareRaceCode();
                var track=ReadCourse(ArenaGame?ArenaSkies[arena]:course);
                var grid=new int[count];
                var vehicles=new int[count];
                Array.Copy(picks,grid,count);
                Array.Copy(selectedKarts,vehicles,count);
                int[] layout=partyEnabled && match==MatchMode.Race?blocks:null;
                if(onlineRace!=null)
                {
                    grid=onlineRace.grid;vehicles=onlineRace.vehicles;
                    layout=onlineRace.layout.Length==0?null:onlineRace.layout;
                }
                sim=new SimRace(track,grid,seed,vehicles:vehicles,engineCC:engineCC,partyLayout:layout,mode:match,arena:arena,playersOnly:onlineRace?.playersOnly??playersOnly);
                sim.FollowHost=ArenaGame && onlineRace!=null && onlineRace.gentleBots && !onlineRace.host;
                sim.GentleBots = room==null || onlineRace.gentleBots;
                packet=new int[count];
                locals=new SimKart[count];
                for(int i=0;i<count;i++)
                {
                    locals[i]=sim.Karts[Array.IndexOf(grid,picks[i])];
                    if(room==null)locals[i].SteeringAssist=assist[ProfileSeat(i)];
                }
                Array.Clear(input.Rear,0,input.Rear.Length);
                input.BeginRace(sim.Teams,ArenaGame);
                rest=0;pb="";
#if SSK_TUNING
                ApplyTuning();
#endif
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,match==MatchMode.Race?Array.ConvertAll(locals,k=>pets[k.Id]):null,courseCrowns[course]);
                sound.QueueRace(track.Id);
                MapBuild(track);
                if(match==MatchMode.Race && count==1 && !testingTurns && room==null)raceHUD.Pace=new LapPace(RecordKey(course));
                dares=match==MatchMode.Race?new SimDares(sim,locals):null;
                awards=null;newDares=0;
                raceHUD.Dares=dares;raceHUD.DaresWon=courseDares[course];raceHUD.Engine=engineCC;
                previewLeft=ArenaGame || testingCourseLoads || testingPartyViews?0:PreviewFrames;
                RenderGrid(0,0);
                backdrop.enabled=false;
                room?.Loaded(onlineRace.seed);
                Go(Page.Race);
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);Fail("Could not load "+roster.Courses[course].Name+". "+ex.Message);
            }
        }
        void Step(int[] packed)
        {
            if(sim.Complete)return;
            race.CapturePose();
            int lastCall=sim.PeanutCall;
            sim.Step(packed);
            dares?.Watch();
#if SSK_TUNING
            if(tuning!=null)RecordSpots();
#endif
            stepped?.Invoke();
            if(sim.PeanutCall!=lastCall)
            {
                sound.ShoutPeanut();
                raceHUD.PeanutCaptionUntil=sim.Time+2.05f;
            }
            raceHUD.Pace?.Check(locals[0].RaceDistance,sim.RaceLength,sim.Time);
            if(sim.Tick==60||sim.Tick==120)sound.Tone(2);
            if(sim.Tick==180){sound.Tone(6);sound.StartMusic();}
        }
        void Drive()
        {
            input.ReadMouse(locals);
            for(int i=0;i<count;i++)
                packet[i]=input.Read(i,count==1)|(packet[i]&Controls.Edges);
            rest+=Mathf.Min(Time.unscaledDeltaTime,.24f);
            // At high refresh rates buffer taps until a physics tick. At low
            // refresh rates carry held paint across all ticks, but hop/reset once.
            if(rest<SimRace.Dt)return;
            while(rest>=SimRace.Dt&&!sim.Complete)
            {
                if(!PreviewFrame())Step(packet);
                for(int i=0;i<count;i++)packet[i]&=~(Controls.Edges & ~(64<<5));
                rest-=SimRace.Dt;
            }
            for(int i=0;i<count;i++)packet[i]&=~Controls.Edges;
        }
        void Finish()
        {
            sound.Stop();input.Quiet();
            sound.Victory(sim.Track.Id,roster.Courses[sim.Track.Id].Cup);
            if(match!=MatchMode.Race){race.Finish();Go(Page.Finish);return;}
            if(TakingTurns)RecordTurn();
            if(raceHUD.Pace!=null)pb=raceHUD.Pace.Finish(locals[0].Finished);
            if(!testingTurns)RememberStars();
            KeepDares();
            race.Finish();Go(Page.Finish);
        }
        void Update()
        {
            if(testingPartyViews)return;
            if(benchmark!=null){RunBenchmark();return;}
            if(page!=Page.Keys && Keyboard.current?.mKey.wasPressedThisFrame==true)
            {
                sound.Music=sound.Music>0?0:PlayerPrefs.GetFloat("last-music",.50f);
                sound.Apply();
            }
            sound.UpdateMusic();
            displayOutput.Update(page==Page.Settings);
            input.ReadMenu();
            if(page==Page.Opening){UpdateOpening();return;}
            if(room!=null)ReadRoom();
            if(page==Page.Tour){TourInput();return;}
            if(AllowsHelp && HandleHelp())return;
            if(launchPending&&Time.frameCount>0&&Age>.1f){Launch();return;}
            if(page==Page.Garage||page==Page.Online||Selecting)input.Refresh(count);
            if(page==Page.Race)
            {
                // The course test supplies every tick, including the green light.
                if(testingCourseLoads)return;
                if(input.LostPad(count) || input.Pause&&Age>.18f){Pause();return;}
                if(room!=null){input.ReadMouse(locals);SendControls(true);return;}
#if SSK_TUNING
                if(Tunable)TuningKeys();
#endif
                Drive();
                RenderGrid(Time.unscaledDeltaTime,rest/SimRace.Dt);
                if(sim.Complete)Finish();
                return;
            }
            if((page==Page.Pause||page==Page.Tune) && room==null)input.LostPad(count);
            if(page==Page.Finish)race.Parade(Age);
            if(holdFrames>0){holdFrames--;return;}
            if(page==Page.Loading)return;
            if(page==Page.Keys){KeyInput();return;}
            if(page==Page.Join){CodeInput();return;}
            // Online nobody waits for the one who is looking through the options.
            // Escape is the way back there as well.
            if(input.Pause && (page==Page.Pause || room!=null && sim!=null && !input.Back && (page==Page.Settings || page==Page.Credits)))
            {Resume();return;}
#if SSK_TUNING
            if(page==Page.Tune)
            {
                if(input.Back || input.Pause){Resume();return;}
                TuningInput();
                // The camera sliders show at once on the waiting race.
                if(page==Page.Tune)race.Render(0);
                return;
            }
#endif
            if(page==Page.Clubhouse){ClubInput();return;}
            if(Selecting){SelectionInput();return;}
            if(input.Back){Back();return;}
            if(page==Page.Garage&&Keyboard.current?.spaceKey.wasPressedThisFrame==true)
            {StartFromGarage();return;}
            // Online the gas button is still being tapped when the results come
            // up. Twice in a row would leave the room.
            bool late=room!=null && Age<1.5f && (page==Page.Finish || page==Page.Connecting || page==Page.Lobby);
            bool press=input.Accept && !late;int direction=input.X;
            int vertical=input.Y;
            if(page==Page.Match||page==Page.Pause||page==Page.Finish||page==Page.TurnReady||page==Page.Title||page==Page.Connecting)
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
