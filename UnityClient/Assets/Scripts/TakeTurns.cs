using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Every lap uses the solo camera, controls and parade. Only values are
        // retained across handoffs so the old race world can be released.
        struct TurnResult
        {
            public int Driver, Place, Stars, Tags;
            public float Time;
        }

        int[] turnDrivers = Array.Empty<int>();
        TurnResult[] turnResults = Array.Empty<TurnResult>();
        int turnSeed, previousCount, previousDriver, previousKart, previousZoom;
        readonly int[] previousDevices = new int[4];
        bool testingTurns;
        int TurnIndex { get; set; }
        int TurnCount => turnDrivers.Length;
        bool TakingTurns => TurnCount>0;
        bool LastTurn => TurnIndex==TurnCount-1;
        int TurnDriver => turnDrivers[TurnIndex];

        bool StartTurns(int[] drivers)
        {
            if(TakingTurns || drivers==null || drivers.Length<2 || drivers.Length>picks.Length)
                return false;
            for(int i=0;i<drivers.Length;i++)
                if(drivers[i]<0 || drivers[i]>=SimRace.DriverCount || Array.IndexOf(drivers,drivers[i])!=i)
                    return false;

            previousCount=count;
            previousDriver=picks[0];
            previousKart=selectedKarts[0];
            previousZoom=input.Zoom[0];
            input.Devices.CopyTo(previousDevices,0);
            turnDrivers=(int[])drivers.Clone();
            turnResults=new TurnResult[TurnCount];
            turnSeed=Environment.TickCount;
            count=1;
            ReadyTurn(0);
            return true;
        }

        void ReadyTurn(int index)
        {
            DisposeWorld();
            TurnIndex=index;
            picks[0]=TurnDriver;
            selectedKarts[0]=starterKarts[TurnDriver];
            Go(Page.TurnReady);
        }

        void BeginTurn()
        {
            if(!TakingTurns || page!=Page.TurnReady)return;
            input.PreferMenuDevice();
            input.Refresh(1);
            input.Zoom[0]=previousZoom;
            Load(turnSeed);
        }

        void RecordTurn()
        {
            var k=locals[0];
            turnResults[TurnIndex]=new TurnResult {
                Driver=k.Id, Place=k.Place, Stars=k.Stars, Tags=k.PaintTags, Time=k.Finished
            };
        }

        void NextTurn()
        {
            if(!TakingTurns || page!=Page.Finish)return;
            if(LastTurn)Array.Clear(turnResults,0,TurnCount);
            ReadyTurn(LastTurn ? 0 : TurnIndex+1);
        }

        void EndTurns()
        {
            if(!TakingTurns)return;
            count=previousCount;
            picks[0]=previousDriver;
            selectedKarts[0]=previousKart;
            input.Zoom[0]=previousZoom;
            previousDevices.CopyTo(input.Devices,0);
            turnDrivers=Array.Empty<int>();
            turnResults=Array.Empty<TurnResult>();
            TurnIndex=0;
        }

        // --test-turns exercises the real menus and pause/finish lifecycle
        // with a single virtual pad. Fast forward the straight driving time
        // between inputs and never persist changes to the player's profile.
        IEnumerator TestTurns()
        {
            testingTurns=true;
            var args=Environment.GetCommandLineArgs();
            int capture=Array.IndexOf(args,"--test-party-views");
            string shots=capture>=0 && capture+1<args.Length ? args[capture+1] : null;
            if(shots!=null)System.IO.Directory.CreateDirectory(shots);
            Application.logMessageReceived+=CheckCourseLog;
            AudioListener.volume=0;
            yield return null;
            var pad=InputSystem.AddDevice<Gamepad>();
            void Send(params GamepadButton[] buttons)
            {
                var state=new GamepadState();
                foreach(var button in buttons)state=state.WithButton(button);
                InputSystem.QueueStateEvent(pad,state);
            }
            void Check(bool valid,string what)
            {
                if(!valid)throw new InvalidOperationException($"Take turns P{TurnIndex+1} on {page}: {what}");
            }
            try
            {
                course=SimRace.CloudCarnival;
                partyEnabled=true;
                SimRace.DefaultPartyLayout.CopyTo(blocks,0);
                // Exercise the picker without writing to the player's saved class.
                Go(Page.Courses);
                Send();
                yield return null;
                string cruise=RecordKey(course);
                Check(engineCC==50 && CycleClass(-1)==200,"default engine and reverse wrap");
                Send(GamepadButton.North);
                yield return null;
                string sport=RecordKey(course);
                Check(page==Page.Courses && engineCC==100 && sport!=cruise,"pad engine selection");
                Send();
                pendingChoice=85;
                yield return null;
                Check(page==Page.Courses && engineCC==200 && CycleClass(1)==50 &&
                    RecordKey(course)!=sport && RecordKey(course)!=cruise,"engine button and bests");
                OpenOnline();
                Check(engineCC==200,"host initial class");
                SetClass(50);
                lobby=new NativeRoom.Message{host=false,cc=50};
                SetClass(100);
                Check(engineCC==50 && !CanPickClass,"guest class lock");
                lobby.host=true;
                Go(Page.Lobby,2);
                RoomChoice(1,false);
                Check(engineCC==100 && RowCount()==4,"host class after handoff");
                onlineRace=new NativeRoom.Message{cc=50};
                Check(engineCC==50,"start class must win");
                CloseOnline();
                Check(engineCC==200,"room overwrote local class");
                SetClass(50);
                Check(RecordKey(course)==cruise,"lost original best");
                Debug.Log("PASS engine picker, lap keys and temporary room class");
                int[] drivers={6,7,8,9};
                count=3;
                picks[0]=0;
                selectedKarts[0]=4;
                for(int i=0;i<assist.Length;i++)assist[i]=i%2==0;
                // Model two pulses from a held key without relying on frame timing.
                void RepeatDirection(int dir){Choose(dir,false);Choose(dir,false);}
                Go(Page.Garage,1);
                RepeatDirection(1);
                Check(turnSetup,"held right should select Take turns");
                RepeatDirection(-1);
                Check(!turnSetup,"held left should select split screen");
                focus=5; // P2 assist
                RepeatDirection(1);
                Check(assist[1] && assist[0],"held right should enable P2 assist");
                RepeatDirection(-1);
                Check(!assist[1] && assist[0],"held left should disable P2 assist");
                Go(Page.Settings,5);
                RepeatDirection(-1);
                Check(!assist[0],"held left should disable P1 assist in Options");
                Choose(1,true);
                Check(assist[0],"confirm should toggle assist");
                Check(!StartTurns(new[]{1,1}) && !StartTurns(new[]{-1,1}) &&
                    !StartTurns(new[]{1}) && !StartTurns(new[]{1,2,3,4,5}),"invalid lineup accepted");
                Check(StartTurns(drivers),"valid lineup rejected");
                turnSeed=23; // Replay a known race in every player build.
                for(int index=0;index<drivers.Length;index++)
                {
                    Send();
                    yield return null;
                    Check(page==Page.TurnReady && sim==null && TurnIndex==index &&
                        TurnDriver==drivers[index] && count==1,"handoff");
                    Check(AssistLabel(0)==(index%2==0?"On":"Off"),"wrong assist profile");
                    if(shots!=null)
                    {
                        yield return new WaitForEndOfFrame();
                        SavePlayerView(shots,"ready-"+index);
                    }
                    Send(GamepadButton.East);
                    yield return null;
                    Send();
                    while(launchPending)yield return null;
                    Check(page==Page.Race && sim.Humans==1 && locals.Length==1 &&
                        race.View(0).rect==new Rect(0,0,1,1) && seed==23 && sim.Track.Id==SimRace.CloudCarnival &&
                        input.Devices[0]==pad.deviceId && sim.EngineCC==50,"shared setup");
                    var player=locals[0];
                    Check(player.Id==drivers[index] && player.Vehicle==starterKarts[player.Id]
                        && player.SteeringAssist==(index%2==0),"driver profile");

                    if(index%2==1)
                    {
                        yield return new WaitForSecondsRealtime(.21f);
                        Send(GamepadButton.Start);
                        yield return null;
                        Send();
                        yield return null;
                        Check(page==Page.Pause,"pause");
                        Send(GamepadButton.DpadDown,GamepadButton.East);
                        yield return null;
                        Check(assist[index] && player.SteeringAssist && assist[0],"pause assist routing");
                        Send(GamepadButton.Start);
                        yield return null;
                        Check(page==Page.Race,"resume");
                    }

                    if(index%2==0)Send(GamepadButton.LeftShoulder);
                    else Send();
                    yield return null;
                    packet[0]=input.Read(0,true);
                    if(((packet[0]&(64<<5))!=0)!=(index%2==0))
                        throw new InvalidOperationException("Action button changed seats");
                    while(!sim.Complete && sim.Time<220)
                    {
                        packet[0]=index%2==0?BalloonCheckInput(sim,player):0;
                        Step(packet);
                    }
                    Send();
                    yield return null;
                    Check(page==Page.Finish && LastTurn==(index==3),"finish and parade");
                    var result=turnResults[index];
                    Check(result.Driver==player.Id && result.Time==player.Finished && result.Time>0 &&
                        result.Tags==player.PaintTags && result.Tags==0 &&
                        result.Place==player.Place && result.Stars==player.Stars &&
                        result.Stars==(index%2==0?6:4),"incorrect lap result");
                    Debug.Log($"PASS turn {index+1} driver={player.Id} stars={result.Stars} time={result.Time:F2}");
                    yield return null;
                    if(shots!=null)
                    {
                        yield return new WaitForSecondsRealtime(.8f);
                        yield return new WaitForEndOfFrame();
                        SavePlayerView(shots,"result-"+index);
                    }
                    Send(GamepadButton.East);
                    yield return null;
                }

                Send();
                yield return null;
                Check(page==Page.TurnReady && TurnIndex==0 && Array.TrueForAll(turnResults,t=>t.Time==0),"replay");
                Send(GamepadButton.DpadDown,GamepadButton.East);
                yield return null;
                Check(!assist[0] && assist[1] && page==Page.TurnReady,"handoff assist");
                Send(GamepadButton.South);
                yield return null;
                Check(!TakingTurns && count==3 && picks[0]==0 && selectedKarts[0]==4,"restore on back");

                partyEnabled=false;
                Check(StartTurns(new[]{3,5}),"second group");
                BeginTurn();
                Send();
                while(launchPending)yield return null;
                Check(page==Page.Race && sim.Stations.Length==0 && !locals[0].SteeringAssist,
                    "classic mode or assist after replay");
                Pause();
                focus=count+2;
                Choose(1,true);
                Check(!TakingTurns && sim==null && race==null && page==Page.Title,"leave from pause");
            }
            finally { InputSystem.RemoveDevice(pad); }
            Debug.Log("PASS take turns");
            Application.Quit(0);
        }
    }
}
