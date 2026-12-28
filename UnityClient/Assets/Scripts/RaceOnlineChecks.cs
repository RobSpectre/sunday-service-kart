using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Called after every step of the simulation, also when one frame
        // catches up on several.
        Action stepped;

        // One of several computers in a real room. Virtual pads go through
        // the menus and race for every seat, so each press travels the whole
        // way: pad, input packet, socket, relay and back. Started by
        // tools/check-desktop-online.mjs, which compares what they write.
        // --test-online <folder> name=b [join=a] [seats=4] [people=10]
        // [courses=1,3] [cc=100] [seed=1] [frames=60] [rematch=900]
        // [fewer=2] [alike=1]
        // What goes wrong on the way, as race:tick. Whoever leaves comes back
        // with the same code for the next race.
        // [leave=0:wild,1:4000,2:results] [stay=0:6] [stall=0:2000] [unplug=0:3000]
        IEnumerator TestOnline(string directory,string[] options)
        {
            string Option(string name,string fallback)
            {
                foreach(string word in options)if(word.StartsWith(name+"="))return word.Substring(name.Length+1);
                return fallback;
            }
            int Number(string name,int fallback)=>int.Parse(Option(name,fallback.ToString()),CultureInfo.InvariantCulture);
            string Trouble(string name,int race)
            {
                foreach(string part in Option(name,"").Split(','))if(part.StartsWith(race+":"))return part.Substring(part.IndexOf(':')+1);
                return null;
            }
            int TroubleAt(string name,int race)=>int.TryParse(Trouble(name,race),out int at)?at:int.MaxValue;
            // Everyone notes the room they got into. The others read the code there.
            string me=Option("name","a"), host=Option("join",null), arrived=Path.Combine(directory,me+"-in.txt");
            int seats=Number("seats",1), people=Number("people",2), cc=Number("cc",100), rematch=Number("rematch",0), fewer=Number("fewer",0);
            bool boardTest=Number("battle",0)==1;
            var courses=Array.ConvertAll(Option("courses","1").Split(','),int.Parse);
            var random=new System.Random(Number("seed",1));
            bool create=host==null, alike=Number("alike",0)>0;
            Directory.CreateDirectory(directory);
            Application.logMessageReceivedThreaded+=(message,trace,type)=>
            {
                if(type==LogType.Log || type==LogType.Warning)return;
                lock(options)File.AppendAllText(Path.Combine(directory,me+"-errors.txt"),message+"\n"+trace+"\n");
            };
            AudioListener.volume=0;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=Number("frames",60);
            // A virtual screen has no window manager to give the focus.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var pads=new Gamepad[seats];
            for(int i=0;i<seats;i++)pads[i]=InputSystem.AddDevice<Gamepad>();

            void Quit(string why)
            {
                Debug.LogError("ONLINE "+me+" stopped: "+why+" on "+page+(error==""?"":", "+error));
                stepped=null;
                StopAllCoroutines();
                Application.Quit(1);
            }
            IEnumerator Until(Func<bool> done,float seconds,string what)
            {
                for(float end=Time.unscaledTime+seconds;!done();)
                {
                    if(Time.unscaledTime>end)Quit("waited for "+what);
                    yield return null;
                }
            }
            // What the other seats do while one is in a menu.
            Action meanwhile=null;
            int quiet=-1;
            IEnumerator Press(int seat,GamepadButton button)
            {
                InputSystem.QueueStateEvent(pads[seat],new GamepadState().WithButton(button));
                // A page ignores its first frame.
                for(int i=0;i<3;i++)
                {
                    meanwhile?.Invoke();
                    yield return null;
                    if(i==0)InputSystem.QueueStateEvent(pads[seat],new GamepadState());
                }
            }
            IEnumerator Repeat(GamepadButton button,Func<bool> done,string what)
            {
                for(int i=0;!done();i++)
                {
                    if(i>60)Quit("could not reach "+what);
                    yield return Press(0,button);
                }
            }
            IEnumerator Row(int row)=>Repeat(GamepadButton.DpadDown,()=>focus==row,"row "+row);
            IEnumerator Shot(string name)
            {
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,me+"-"+name);
            }
            // From the Online page to the room. Without a code, open one.
            IEnumerator Join(int here,string code)
            {
                yield return Until(()=>page==Page.Online,5,"the online page");
                yield return Row(2);
                yield return Repeat(GamepadButton.DpadRight,()=>count==here,here+" drivers");
                // A pad that was gone for a while sits in another seat now.
                for(int i=0;i<here;i++)pads[i]=Controls.Pad(input.Devices[i]);
                yield return Row(code==null?0:1);
                yield return Press(0,GamepadButton.East);
                if(code!=null)
                {
                    if(joinCode!=code)foreach(char digit in code)
                    {
                        int key=digit=='0'?10:digit-'1';
                        yield return Repeat(GamepadButton.DpadRight,()=>focus%3==key%3,"digit "+digit);
                        yield return Repeat(GamepadButton.DpadDown,()=>focus==key,"digit "+digit);
                        yield return Press(0,GamepadButton.East);
                    }
                    if(joinCode!=code)Quit("typed "+joinCode+" for "+code);
                    yield return Press(0,GamepadButton.East);
                }
                if(code==null)
                {
                    yield return Until(()=>page==Page.Match,25,"a room code");
                    if(boardTest)yield return Row((int)MatchMode.Battle);
                    yield return Press(0,GamepadButton.East);
                }
                else
                {
                    yield return Until(()=>page==Page.Drivers || page==Page.Failure || page==Page.Lobby,25,"room admission");
                    if(page!=Page.Drivers)yield break;
                }
                foreach(var step in new[]{Page.Drivers,Page.Karts})
                {
                    if(boardTest && step==Page.Karts)break;
                    yield return Until(()=>page==step,5,step.ToString());
                    for(int i=0;i<here;i++)
                    {
                        for(int n=step==Page.Karts?random.Next(9):alike?0:random.Next(4);n>0;n--)yield return Press(i,GamepadButton.DpadRight);
                        yield return Press(i,GamepadButton.East);
                    }
                }
                if(code!=null)yield break;
                if(boardTest)
                {
                    yield return Until(()=>page==Page.Courses,10,"the arena picker");
                    yield return Press(0,GamepadButton.East);
                    yield break;
                }
                yield return Until(()=>page==Page.Engine,5,"the engines");
                yield return Press(0,GamepadButton.East);
                yield return Press(0,GamepadButton.East);
            }

            // Knock until the others are back in the room.
            IEnumerator Return(string code)
            {
                if(page!=Page.Title || room!=null)Quit("could not leave");
                yield return Row(4);
                yield return Press(0,GamepadButton.East);
                for(float end=Time.unscaledTime+600;;)
                {
                    yield return Join(seats,code);
                    yield return Until(()=>page==Page.Failure || page==Page.Lobby,20,"an answer");
                    if(page==Page.Lobby)break;
                    if(error!="Race underway. Join when it is over." || Time.unscaledTime>end)Quit("could not come back");
                    yield return Press(0,GamepadButton.East);
                    if(page!=Page.Online || joinCode!=code || count!=seats)Quit("lost the code "+code+", has "+joinCode);
                    yield return new WaitForSecondsRealtime(4);
                }
            }

            yield return Until(()=>page==Page.Title,20,"the title");
            yield return Row(4);
            yield return Press(0,GamepadButton.East);
            if(create)yield return Join(seats,null);
            else
            {
                string note=Path.Combine(directory,host+"-in.txt");
                yield return Until(()=>File.Exists(note),90,"the room code");
                string given=File.ReadAllText(note);
                yield return Join(seats,given);
                if(fewer>0)
                {
                    // More players than open seats. The way back keeps the
                    // code, so that only the number has to change.
                    yield return Until(()=>page==Page.Failure || page==Page.Lobby,20,"an answer");
                    if(page!=Page.Failure || error!=$"Only {fewer} open seats in this room. Choose fewer drivers.")Quit("got a different answer");
                    yield return Shot("refused");
                    yield return Press(0,GamepadButton.East);
                    if(page!=Page.Online || joinCode!=given || count!=seats)Quit("lost the code "+given+", has "+joinCode);
                    yield return Shot("again");
                    seats=fewer;
                    yield return Join(seats,given);
                }
            }

            for(int number=0;number<courses.Length+(rematch>0?1:0);number++)
            {
                bool last=number==courses.Length;
                yield return Until(()=>page==Page.Lobby,30,"the room");
                if(number==0)
                {
                    File.WriteAllText(arrived+".new",lobby.code);
                    File.Move(arrived+".new",arrived);
                }
                string code=lobby.code, leave=Trouble("leave",number);
                // Whoever has been there longest, once the first host is gone.
                bool leads=lobby.host;
                if(leads && !boardTest)
                {
                    int where=courses[number%courses.Length];
                    yield return Row(1);
                    yield return Repeat(GamepadButton.DpadRight,()=>course==where,"course "+where);
                    yield return Row(2);
                    yield return Repeat(GamepadButton.DpadRight,()=>engineCC==cc,cc+"cc");
                }
                yield return Until(()=>lobby.drivers.Length==people && lobby.pending==0,240,people+" people");
                if(!leads)yield return Until(()=>page==Page.Race || lobby.where==courses[number%courses.Length] && lobby.cc==cc,60,"the course");
                yield return new WaitForSecondsRealtime(.5f);
                if(page==Page.Lobby)yield return Shot("room-"+number);
                if(leads)
                {
                    // Leave the others time for their picture.
                    yield return new WaitForSecondsRealtime(1.5f);
                    yield return Row(0);
                    yield return Press(0,GamepadButton.East);
                }
                yield return Until(()=>page==Page.Race,60,"the race");
                if(boardTest)
                {
                    // Deliberately distinct totals, independent of shot RNG.
                    yield return Until(()=>sim.Tick>260,90,"battle start");
                    sim.Karts[0].Score=3;sim.Karts[1].Score=1;
                    yield return Until(()=>sim.Tick>410,40,"shared board");
                    yield return Shot("board");
                    yield return Until(()=>sim.Tick>660,40,"browser controls");
                    sim.Karts[0].Score=10;
                    yield return Until(()=>page==Page.Finish,30,"shared battle result");
                    if(onlineRace.rows.Length!=12 || onlineRace.rows[5]!=10 || onlineRace.rows[11]!=1)
                        Quit("mismatched scores");
                    yield return new WaitForSecondsRealtime(1.3f);
                    yield return Shot("scores");
                    File.WriteAllText(Path.Combine(directory,"scores.txt"),string.Join(",",onlineRace.rows));
                    yield return new WaitForSecondsRealtime(8);
                    Application.Quit(0);
                    yield break;
                }
                if(count!=seats || engineCC!=cc || sim.Humans!=people)Quit("a race of "+sim.Humans+" at "+engineCC+"cc");
                for(int i=1;i<sim.Karts.Length;i++)
                    for(int j=0;j<i;j++)if(sim.Karts[i].Id==sim.Karts[j].Id)Quit(roster.Drivers[sim.Karts[i].Id].Name+" races twice");

                var players=new PadPlayer[seats];
                for(int i=0;i<seats;i++)players[i]=new PadPlayer(pads[i],new System.Random(random.Next()));
                var diary=new RaceDiary(sim,Path.Combine(directory,me+"-race-"+number+".txt"));
                stepped=diary.Step;
                int end=Math.Min(last?rematch:int.MaxValue,TroubleAt("leave",number)), nextShot=360, drawn=0, pause=random.Next(900,1500);
                int stall=TroubleAt("stall",number), unplug=TroubleAt("unplug",number);
                // One in the sky, one on foot and one head over heels. Whoever
                // gets an aircraft first keeps it, and the next one gets out.
                bool Wild()
                {
                    int pilot=Array.FindIndex(locals,k=>k.Piloting);
                    for(int i=0;i<seats;i++)
                    {
                        players[i].WantsSky=pilot<0 || pilot==i;
                        players[i].StaysOut=pilot>=0 && i==(pilot+1)%seats;
                    }
                    if(pilot<0 || !Array.Exists(locals,k=>k.Running && !k.Aloft && !k.Flying))return false;
                    return locals[pilot].Lap==SimRace.Laps || Array.Exists(locals,k=>k.Crashing && sim.Time-k.CrashedAt<.3f);
                }
                void Others(){for(int i=0;i<seats && sim!=null;i++)if(i!=quiet && pads[i].added)players[i].Play(sim,locals[i],page!=Page.Race);}
                // The battery of the second pad dies twice. First it comes
                // back, then somebody finds another one. The others drive on.
                IEnumerator Unplug()
                {
                    for(int round=0;round<2;round++)
                    {
                        var help=(bool[])assist.Clone();
                        InputSystem.RemoveDevice(pads[1]);
                        float driving=Time.unscaledTime;
                        for(float until=driving+4;Time.unscaledTime<until;)
                        {
                            Others();
                            yield return null;
                            if(page==Page.Race)driving=Time.unscaledTime;
                            if(room==null || Time.unscaledTime-driving>1.2f)Quit("a lost pad stopped the others");
                        }
                        for(int i=0;i<seats;i++)if(assist[i]!=help[i])Quit("somebody changed the steering help by accident");
                        yield return Shot("offline-"+round);
                        if(round==0)InputSystem.AddDevice(pads[1]);
                        else pads[1]=InputSystem.AddDevice<Gamepad>();
                        players[1].Pad=pads[1];
                        quiet=1;
                        meanwhile=Others;
                        if(round>0)yield return Press(1,GamepadButton.Start);
                        yield return Until(()=>{Others();return page==Page.Race && input.MissingSeat==0;},5,"the pad");
                        meanwhile=null;
                        quiet=-1;
                        yield return null;
                        if(input.Devices[1]!=pads[1].deviceId || input.ActiveDevice[1]!=pads[1].deviceId)Quit("the pad has no seat");
                    }
                }
                float began=Time.unscaledTime, heard=began;
                int tick=0, stalls=0;
                while(page==Page.Race)
                {
                    if(sim.Tick!=tick){tick=sim.Tick;heard=Time.unscaledTime;}
                    if(Time.unscaledTime-heard>30)Quit("the race stood still at tick "+tick);
                    stalls=frames.Stalls;
                    if(tick>=end || leave=="wild" && Wild())break;
                    if(tick>=stall)
                    {
                        // Windows looks for something on the disk.
                        stall=int.MaxValue;
                        System.Threading.Thread.Sleep(2000);
                        yield return null;
                        yield return Until(()=>frames.Count<12,2,"the race to catch up");
                        continue;
                    }
                    if(tick>=unplug)
                    {
                        unplug=int.MaxValue;
                        yield return Unplug();
                        continue;
                    }
                    if(tick>pause && !create)
                    {
                        // Somebody changes the steering help on the way. The
                        // race goes on, and the others never take their thumbs
                        // off the buttons.
                        pause=int.MaxValue;
                        quiet=0;
                        meanwhile=Others;
                        yield return Press(0,GamepadButton.Start);
                        bool help=assist[0];
                        for(float until=Time.unscaledTime+2;Time.unscaledTime<until;){meanwhile();yield return null;}
                        if(page!=Page.Pause || focus!=0 || helpOpen)Quit("somebody else moved the menu");
                        yield return Row(1);
                        yield return Press(0,GamepadButton.East);
                        if(assist[0]==help)Quit("the steering help stayed");
                        yield return Shot("pause-"+number);
                        yield return Row(0);
                        yield return Press(0,GamepadButton.East);
                        if(page!=Page.Race)Quit("could not resume");
                        meanwhile=null;
                        quiet=-1;
                        continue;
                    }
                    Others();
                    drawn++;
                    if(tick>=nextShot)
                    {
                        nextShot+=1500;
                        yield return Shot("race-"+number+"-"+tick.ToString("00000"));
                    }
                    else yield return null;
                }
                bool away=page==Page.Race && !last;
                // A crash is over before anybody finds the right button.
                if(away && leave=="wild")Leave(Page.Title);
                else if(away)
                {
                    quiet=0;
                    meanwhile=Others;
                    yield return Press(0,GamepadButton.Start);
                    yield return Press(0,GamepadButton.DpadUp);
                    yield return Press(0,GamepadButton.East);
                    meanwhile=null;
                    quiet=-1;
                }
                foreach(var pad in pads)InputSystem.QueueStateEvent(pad,new GamepadState());
                stepped=null;
                diary.Close(onlineRace);
                float seconds=Time.unscaledTime-began;
                Debug.Log($"ONLINE {me} race {number}: {tick} ticks in {seconds:F0} s, {drawn/seconds:F0} frames a second, {stalls} waits for the relay");
                if(last)break;
                if(away){yield return Return(code);continue;}
                yield return Press(seats-1,GamepadButton.East);
                if(page!=Page.Finish)Quit("the race broke off");
                yield return new WaitForSecondsRealtime(3);
                yield return Shot("finish-"+number);
                if(leave=="results")
                {
                    yield return Row(1);
                    yield return Press(0,GamepadButton.East);
                    yield return Return(code);
                    continue;
                }
                yield return new WaitForSecondsRealtime(int.Parse(Trouble("stay",number)??"0"));
                if(number<courses.Length-1 || rematch>0)
                {
                    yield return Row(0);
                    yield return Press(0,GamepadButton.East);
                    yield return Press(seats-1,GamepadButton.East);
                    if(room==null)Quit("a tap on the gas left the room");
                }
            }
            // The others go on without whoever leaves.
            Leave(Page.Title);
            yield return new WaitForSecondsRealtime(.5f);
            Debug.Log("ONLINE "+me+" done");
            Application.Quit(0);
        }

        // Somebody with a pad who wants to try everything and still get to
        // the finish: drifts, tricks, items, walks and a flight on the way.
        sealed class PadPlayer
        {
            internal Gamepad Pad;
            // Take every aircraft and keep it. Stay on foot.
            internal bool WantsSky, StaysOut;
            readonly System.Random random;
            GamepadState state;
            SimAircraft plane;
            int tick, turn, trick, walk, home, fly, passed=-1;
            bool grip, down;
            float lane, lean, look;

            internal PadPlayer(Gamepad pad,System.Random random)
            {
                Pad=pad;
                this.random=random;
                walk=random.Next(900,3000);
            }

            bool Chance(float perSecond)=>random.NextDouble()<perSecond*Time.unscaledDeltaTime;
            float Any(float most)=>(float)(random.NextDouble()*2-1)*most;
            // A press needs a frame without it before the next one.
            void Tap(GamepadButton button){if(!down)state=state.WithButton(button);}

            internal void Play(SimRace sim,SimKart k,bool stopped)
            {
                tick=sim.Tick;
                state=new GamepadState();
                down=!down;
                if(tick>=turn)
                {
                    turn=tick+random.Next(40,200);
                    lane=Any(5);lean=Any(1);look=Any(.5f);
                    grip=random.Next(3)==0;
                }
                if(k.Finished<0)
                {
                    if(k.Aloft)Fly(k);
                    else if(k.Running)Walk(sim,k);
                    else Drive(sim,k);
                }
                // Why does it not go? Press the gas again and again.
                if(stopped)state.buttons=down?state.buttons&~(1u<<(int)GamepadButton.East):state.buttons|1u<<(int)GamepadButton.East;
                InputSystem.QueueStateEvent(Pad,state);
            }

            void Drive(SimRace sim,SimKart k)
            {
                float ahead=10+k.GroundSpeed*.4f, side=lane;
                bool gas=sim.Time>-2 || random.Next(2)==0, stop=false;
                foreach(var a in sim.Aircraft)
                {
                    // Every other time somebody comes by a parked aircraft.
                    float gap=a.Distance-k.Distance;
                    int visit=k.Lap*2+a.Index;
                    if(plane==null && passed!=visit && gap>30 && gap<90 && k.Cut<0)
                    {
                        passed=visit;
                        if(sim.AircraftReady(a) && (random.Next(2)==0 || WantsSky))plane=a;
                    }
                }
                if(plane!=null)
                {
                    float gap=plane.Distance-k.Distance;
                    side=Math.Sign(plane.Lane)*6;
                    stop=gap<4+k.GroundSpeed*.9f;
                    if(gap<-60 || !sim.AircraftReady(plane) || k.Cut>=0)plane=null;
                    else if(stop && k.Speed<6)
                    {
                        Tap(GamepadButton.RightStick);
                        home=tick+900;
                    }
                }
                var p=sim.Sample(k.Distance+ahead,Mathf.Clamp(side,-3.5f,3.5f)*(k.Cut<0?1.5f:.4f),k.Cut);
                float error=Mathf.DeltaAngle(k.Heading*Mathf.Rad2Deg,Mathf.Atan2(p.X-k.X,p.Z-k.Z)*Mathf.Rad2Deg);
                state.leftStick=new Vector2(Mathf.Clamp(error/22,-1,1),0);
                if(gas && !stop)state=state.WithButton(GamepadButton.East);
                if(stop)state=state.WithButton(GamepadButton.South);
                if(k.Air>0 || k.Crashing)
                {
                    // Flips, grabs, spins and a late save, whatever comes.
                    if(tick>=trick){trick=tick+random.Next(8,30);grip=random.Next(3)==0;}
                    state.leftStick=new Vector2(lean,0);
                    if(grip || !down)state.rightTrigger=1;
                    if(random.Next(4)==0)state=state.WithButton(GamepadButton.South);
                }
                else if(grip && !stop && sim.Time>0)
                {
                    state.rightTrigger=1;
                    state.leftStick=new Vector2(Mathf.Clamp(state.leftStick.x+lean*.5f,-1,1),0);
                }
                else if(Chance(.7f))state.rightTrigger=1;
                if(k.Item>=0 && Chance(.6f))state.leftTrigger=1;
                if(k.Item>=0 && Chance(.1f)){state=state.WithButton(GamepadButton.DpadUp);Tap(GamepadButton.LeftShoulder);}
                if(Chance(.03f))state=state.WithButton(GamepadButton.North);
                // Lost behind the houses, like anybody without steering help.
                if(k.Exploring && Chance(.3f))Tap(GamepadButton.Select);
                if((tick>=walk || StaysOut) && plane==null && k.Air<=0)
                {
                    walk=tick+random.Next(1500,4500);
                    home=tick+random.Next(240,540);
                    Tap(GamepadButton.RightStick);
                }
            }

            void Walk(SimRace sim,SimKart k)
            {
                bool lost=k.MustReturn;
                state.leftStick=new Vector2(lean*.6f,1);
                if(plane!=null && !sim.AircraftReady(plane))plane=null;
                if(lost || plane!=null)
                {
                    var goal=lost?k.ParkedPose:plane.Spot;
                    float x=goal.X-k.X, z=goal.Z-k.Z, sin=Mathf.Sin(k.Heading), cos=Mathf.Cos(k.Heading);
                    state.leftStick=new Vector2(x*cos-z*sin,x*sin+z*cos).normalized;
                    if(lost?sim.AtKart(k):x*x+z*z<25)
                    {
                        if(!lost)fly=tick+random.Next(300,1500);
                        Tap(GamepadButton.RightStick);
                    }
                }
                else state.rightStick=new Vector2(look,look*.3f);
                if(Chance(.8f))Tap(new[]{GamepadButton.South,GamepadButton.West,GamepadButton.East}[random.Next(3)]);
                if(k.Gun>0 && Chance(9))state.rightTrigger=1;
                if(k.Item>=0 && Chance(.4f))Tap(GamepadButton.LeftShoulder);
                if(tick<home || StaysOut)return;
                plane=null;
                Tap(random.Next(3)==0?GamepadButton.Select:GamepadButton.RightStick);
            }

            void Fly(SimKart k)
            {
                plane=null;
                state.leftStick=new Vector2(lean,grip?-.6f:.8f);
                if(look>.1f)state=state.WithButton(GamepadButton.RightShoulder);
                else if(Chance(.6f))Tap(GamepadButton.South);
                if(Chance(6))state.leftTrigger=1;
                if(Chance(.4f))Tap(GamepadButton.LeftShoulder);
                if(k.Piloting && tick>=fly && !WantsSky)Tap(GamepadButton.RightStick);
            }
        }

        // What one computer believes happened. Every second a number for the
        // whole race and one for each value that changed, so that the first
        // difference between two computers has a name.
        sealed class RaceDiary
        {
            readonly SimRace sim;
            readonly StreamWriter file;
            readonly RaceState state=new RaceState();
            readonly bool[,] was;
            static readonly string[] Deeds={"drift","trick","grab","manual","crash","on foot","sprint","roll","slide","jump","flight","item","knockout","swap"};
            readonly int[] done=new int[Deeds.Length], karts;
            // Seats the computer took over: what they were doing, when and where.
            readonly string[] left;
            readonly float[] from;

            internal RaceDiary(SimRace sim,string path)
            {
                this.sim=sim;
                file=new StreamWriter(path);
                was=new bool[sim.Humans,Deeds.Length];
                karts=new int[sim.Humans];
                left=new string[sim.Humans];
                from=new float[sim.Humans];
                for(int i=0;i<karts.Length;i++)karts[i]=sim.Karts[i].KartId;
                state.Write(sim,file);
            }

            internal void Step()
            {
                for(int i=0;i<sim.Humans;i++)
                {
                    var k=sim.Karts[i];
                    if(k.CPU && k.Finished<0 && left[i]==null)
                    {
                        // Before this tick, as the computer drops the reins at once.
                        left[i]=(was[i,10]?"flying":was[i,4]?"crashing":was[i,5]?"walking":"driving")+" "+sim.Tick;
                        from[i]=k.RaceDistance;
                    }
                    var now=new[]{k.Slide!=0,k.Move!=0,k.Grabbing,k.Manual,k.Crashing,k.Running,k.Sprinting,k.Rolling,k.Sliding,
                        k.Running && !k.Flying && !k.Aloft && k.Air>0,k.Piloting,k.UsedAt==sim.Time,k.Flying,k.KartId!=karts[i]};
                    karts[i]=k.KartId;
                    for(int n=0;n<now.Length;n++)
                    {
                        if(now[n] && !was[i,n])done[n]++;
                        was[i,n]=now[n];
                    }
                }
                if(sim.Tick%60==0 || sim.Complete)state.Write(sim,file);
            }

            internal void Close(NativeRoom.Message race)
            {
                int tags=0;
                foreach(var k in sim.Karts)tags+=k.PaintTags;
                file.Write("DEEDS paint="+tags);
                for(int n=0;n<done.Length;n++)file.Write(","+Deeds[n]+"="+done[n]);
                file.WriteLine();
                for(int i=0;i<left.Length;i++)
                    if(left[i]!=null)file.WriteLine(FormattableString.Invariant($"LEFT {sim.Karts[i].Id} {left[i]} {from[i]:F0} {sim.Tick} {sim.Karts[i].RaceDistance:F0} {sim.Karts[i].Finished:F2}"));
                if(sim.Complete)
                {
                    file.WriteLine("HOST "+race.hostId+" "+race.host);
                    foreach(int seat in sim.Order)
                        file.WriteLine("ORDER "+sim.Karts[seat].Id+" "+sim.Karts[seat].Finished.ToString("R",CultureInfo.InvariantCulture)+" "+seat);
                }
                file.Dispose();
            }
        }
    }
}
