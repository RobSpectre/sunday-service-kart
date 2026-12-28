using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SundayServiceKart
{
    // --test-controls runs in a focused desktop player. Send each sample
    // through the Input System's normal frame update, including button edges.
    static class ControlsCheck
    {
        public static IEnumerator Run()
        {
            for (int i=0; i<10; i++) yield return null;
            foreach (var checks in new[] { CheckLayouts(), CheckPads(), ServiceKart.CheckGasOnly() })
                while (true)
                {
                    try { if (!checks.MoveNext()) break; }
                    catch (Exception error)
                    {
                        Debug.LogException(error);
                        Application.Quit(1);
                        yield break;
                    }
                    yield return null;
                }
            Debug.Log("PASS desktop controls");
            Application.Quit(0);
        }

        const int Gas=SimRace.GasBit, Brake=2, Up=16, Hop=1<<5, Leap=Hop|SimRace.FootJumpBit, Climb=Hop|Up, Loop=(17<<5)|Up|Brake,
            Slide=SimRace.SlideInput, Roll=SimRace.DodgeInput, Paint=64<<5, Drop=SimRace.DiscardBit, Take=SimRace.BoardBit, Call=128<<5;
        const GamepadButton X=GamepadButton.X, Y=GamepadButton.Y, A=GamepadButton.A, B=GamepadButton.B, LB=GamepadButton.LeftShoulder,
            RB=GamepadButton.RightShoulder, LT=GamepadButton.LeftTrigger, RT=GamepadButton.RightTrigger;

        // What each button does in the kart, on foot and in an aircraft, and
        // where it looks back (1 kart, 2 foot, 4 air). The guide prints the
        // same buttons.
        static readonly (GamepadButton[] keys,int kart,int feet,int air,int rear)[] AnyLayout={
            (new[]{RB},Climb,Leap,Climb,0),(new[]{LB},Paint,Drop,Drop,0),
            (new[]{GamepadButton.RightStick},Take,Take,Take,0),(new[]{GamepadButton.Select},Call,Call,Call,0),
            (new[]{GamepadButton.DpadUp},0,Gas,Gas,1),(new[]{GamepadButton.DpadDown},Brake,Brake,Brake,0) };
        static readonly (GamepadButton[] keys,int kart,int feet,int air,int rear)[][] Table={
            new[]{ (new[]{B},Gas,Roll,Gas,0),(new[]{X},Gas,Slide,Gas,0),(new[]{A},Brake,Leap,Brake,0),(new[]{Y},0,0,0,7),
                (new[]{LT},Paint,Paint,Paint,0),(new[]{RT},Climb,Paint,Paint,0),(new[]{A,RB},Loop,Leap,Loop,0),
                (new[]{B,RB},Gas|Climb,Leap,Gas|Climb,0),(new[]{B,LT},Gas|Paint,Roll|Paint,Gas|Paint,0) },
            new[]{ (new[]{A},Gas,Leap,Gas,0),(new[]{Y},Gas,0,Gas,2),(new[]{B},Brake,Roll,Brake,0),(new[]{X},0,Slide,0,5),
                (new[]{LT},Paint,Paint,Paint,0),(new[]{RT},Climb,Paint,Paint,0),(new[]{B,RB},Loop,Leap,Loop,0),
                (new[]{A,RB},Gas|Climb,Leap,Gas|Climb,0),(new[]{A,LT},Gas|Paint,Leap|Paint,Gas|Paint,0) },
            new[]{ (new[]{RT},Gas,Paint,Gas,0),(new[]{LT},Brake,Roll,Brake,0),(new[]{B},Paint,Paint,Paint,0),(new[]{A},Climb,Leap,Climb,0),
                (new[]{X},0,Slide,0,1),(new[]{Y},0,0,0,6),(new[]{LT,RB},Loop,Leap,Loop,0),(new[]{LT,A},Loop,Leap,Loop,0),
                (new[]{RT,A},Gas|Climb,Leap|Paint,Gas|Climb,0),(new[]{RT,B},Gas|Paint,Paint,Gas|Paint,0) } };
        static readonly GamepadButton[][] GasButtons={ new[]{B,X},new[]{A,Y},new[]{RT} };
        // The kart's other held buttons that would paint or jump on foot.
        static readonly GamepadButton[][] Others={ new[]{RT,LT,RB,A},new[]{RT,LT,RB},new[]{B,A,RB} };

        internal static GamepadState Press(params GamepadButton[] keys)
        {
            var state=new GamepadState();
            foreach(var key in keys)
                if(key==LT)state.leftTrigger=1;
                else if(key==RT)state.rightTrigger=1;
                else state=state.WithButton(key);
            return state;
        }

        // Every button in every layout, for a driver, a walker and a pilot.
        // List all that is wrong before giving up.
        static IEnumerator CheckPads()
        {
            var pad=InputSystem.AddDevice<Gamepad>();
            var wrong=new List<string>();
            try
            {
                for(int layout=0;layout<3;layout++)
                {
                    var controls=new Controls { Layout=layout };
                    controls.Devices[1]=pad.deviceId;
                    var seats=new[]{new SimKart(),new SimKart()};
                    void Expect(int bits,string when)
                    {
                        controls.ReadMouse(seats);
                        int got=controls.Read(1,false);
                        if(got!=bits)wrong.Add($"{(got&0xffffff):x} for {bits:x}, layout {layout}: {when}");
                        if(controls.Read(0,false)!=0)wrong.Add("Seat 1 moved with "+when);
                    }
                    var rows=new List<(GamepadButton[] keys,int kart,int feet,int air,int rear)>(Table[layout]);
                    rows.AddRange(AnyLayout);
                    for(int mode=0;mode<4;mode++)
                        foreach(var row in rows)
                        {
                            seats[1]=mode==0?new SimKart():mode==1?new SimKart{Running=true}:
                                new SimKart{Running=true,Aircraft=0,AircraftKind=mode-2};
                            string name=string.Join("+",row.keys)+(mode==0?" in the kart":mode==1?" on foot":" in aircraft "+(mode-2));
                            int bits=mode==0?row.kart:mode==1?row.feet:row.air;
                            InputSystem.QueueStateEvent(pad,new GamepadState());
                            yield return null;
                            Expect(0,name+" let go");
                            InputSystem.QueueStateEvent(pad,Press(row.keys));
                            yield return null;
                            Expect(bits,name);
                            if(controls.Rear[1]!=((row.rear & (1<<Math.Min(mode,2)))!=0))wrong.Add($"Look back, layout {layout}: {name}");
                            yield return null;
                            Expect(bits & ~(Controls.Edges & ~Paint),name+" held");
                        }
                    // Out of the kart with a button held, by choice or thrown.
                    // It is no new press. The gas still means go until it comes
                    // up, and any other button makes its move.
                    foreach(bool thrown in new[]{false,true})
                    {
                        string how=thrown?" after a throw":" after hopping out";
                        void Leave(bool landed)
                        {
                            seats[1].Running=true;
                            seats[1].MustReturn=thrown;
                            seats[1].Flying=thrown && !landed;
                        }
                        foreach(var gas in GasButtons[layout])
                        {
                            int move=rows.Find(row=>row.keys.Length==1 && row.keys[0]==gas).feet;
                            seats[1]=new SimKart();
                            InputSystem.QueueStateEvent(pad,new GamepadState());
                            yield return null;
                            Expect(0,gas+" let go");
                            InputSystem.QueueStateEvent(pad,Press(gas));
                            yield return null;
                            Expect(Gas,gas+" in the kart");
                            Leave(false);
                            yield return null;
                            Expect(Gas,gas+" held"+how);
                            Leave(true);
                            yield return null;
                            Expect(Gas,gas+" held on foot"+how);
                            InputSystem.QueueStateEvent(pad,Press(gas,RB));
                            yield return null;
                            Expect(Gas|Leap,gas+" held and RB"+how);
                            InputSystem.QueueStateEvent(pad,new GamepadState());
                            yield return null;
                            Expect(0,gas+" up"+how);
                            // Pressed again with no hand on the stick, it is
                            // the way home for a driver who was thrown out.
                            InputSystem.QueueStateEvent(pad,Press(gas));
                            yield return null;
                            Expect(thrown?Gas:move,gas+" again"+how);
                            InputSystem.QueueStateEvent(pad,new GamepadState());
                            yield return null;
                            Expect(0,gas+" up again"+how);
                            var run=Press(gas);
                            run.leftStick=Vector2.up;
                            InputSystem.QueueStateEvent(pad,run);
                            yield return null;
                            Expect(Gas|move,gas+" on the run"+how);
                        }
                        foreach(var other in Others[layout])
                        {
                            seats[1]=new SimKart();
                            InputSystem.QueueStateEvent(pad,new GamepadState());
                            yield return null;
                            Expect(0,other+" let go");
                            InputSystem.QueueStateEvent(pad,Press(other));
                            yield return null;
                            controls.Read(1,false);
                            Leave(true);
                            yield return null;
                            Expect(0,other+" held"+how);
                        }
                    }
                }
            }
            finally { InputSystem.RemoveDevice(pad); }
            if(wrong.Count>0)throw new InvalidOperationException(wrong.Count+" pad buttons are wrong\n"+string.Join("\n",wrong));
        }

        static IEnumerator CheckLayouts()
        {
            if (!Application.isFocused) throw new InvalidOperationException("Focus the desktop player for --test-controls");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var keys = new Controls();
                keys.Devices[0] = Controls.Wasd;
                keys.Devices[1] = Controls.Arrows;
                KeyBindings.Bind(0,Key.U);
                KeyBindings.Bind(0,Key.Enter); // already in use
                KeyBindings.Load();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.U));
                yield return null;
                int reading=keys.Read(0,false);
                if(reading!=SimRace.GasBit || KeyBindings.Get(0)!=Key.U)
                    throw new InvalidOperationException($"Remapped gas got {reading} on {KeyBindings.Get(0)}, current {Keyboard.current==keyboard}");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.F,Key.G));
                yield return null;
                if(keys.Read(0,false)!=0)throw new InvalidOperationException("Previous kart keys still active");
                KeyBindings.Reset();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.Slash));
                yield return null;
                if(keys.Read(0,false)!=SimRace.GasBit || keys.Read(1,false)!=0 || keys.Rear[0] || !keys.Rear[1])
                    throw new InvalidOperationException("W or look-back crossed keyboard seats");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.UpArrow,Key.Q));
                yield return null;
                if(keys.Read(0,false)!=0 || keys.Read(1,false)!=SimRace.GasBit || !keys.Rear[0] || keys.Rear[1])
                    throw new InvalidOperationException("Up or look-back crossed keyboard seats");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Q,Key.LeftCtrl,Key.Slash,Key.Enter));
                yield return null;
                if(keys.Read(0,false)!=(SimRace.RearThrow|(64<<5)) || keys.Read(1,false)!=(SimRace.RearThrow|(64<<5)))
                    throw new InvalidOperationException("Rear throws must follow each keyboard seat");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                if(keys.Read(0,false)!=SimRace.BoardBit || keys.Read(1,false)!=0)
                    throw new InvalidOperationException("E changed the wrong seat");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E,Key.RightCtrl));
                yield return null;
                if(keys.Read(0,false)!=0 || keys.Read(1,false)!=SimRace.BoardBit)
                    throw new InvalidOperationException("Held E repeated or right Ctrl changed the wrong seat");
                // In the air the same keys fly. Held jump climbs, a side with
                // it rolls, and the moves for the feet do nothing. The other
                // seat drives at the same time.
                for(int seat=0;seat<2;seat++)
                {
                    var racers=new[]{new SimKart(),new SimKart()};
                    racers[seat]=new SimKart{Running=true,Aircraft=0,AircraftKind=seat};
                    Key gas=seat==0?Key.W:Key.UpArrow,dive=seat==0?Key.S:Key.DownArrow,hop=seat==0?Key.Space:Key.RightShift,
                        side=seat==0?Key.A:Key.LeftArrow,fire=seat==0?Key.LeftCtrl:Key.Enter,leave=seat==0?Key.E:Key.RightCtrl;
                    foreach(var (first,second,press,held) in new[]{
                        (gas,fire,64<<5,SimRace.GasBit|(64<<5)),(hop,gas,1<<5,16|SimRace.GasBit),(hop,side,2<<5,16|4),
                        (hop,dive,17<<5,16|2),(dive,dive,0,2),(leave,leave,SimRace.BoardBit,0),
                        (seat==0?Key.X:Key.Delete,gas,SimRace.DiscardBit,SimRace.GasBit),
                        (seat==0?Key.C:Key.Quote,seat==0?Key.C:Key.LeftBracket,0,0) })
                    {
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        yield return null;
                        keys.ReadMouse(racers);
                        if(keys.Read(0,false)!=0 || keys.Read(1,false)!=0)throw new InvalidOperationException(first+" stuck in the air");
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(first,second));
                        yield return null;
                        const int buttons=(1<<15)-1;
                        if((keys.Read(seat,false)&buttons)!=(press|held) || keys.Read(1-seat,false)!=0)
                            throw new InvalidOperationException(first+" and "+second+" failed in the air");
                        yield return null;
                        if((keys.Read(seat,false)&buttons)!=held)throw new InvalidOperationException(first+" repeated in the air");
                    }
                }
                // On foot the same keys slide, roll and jump, once for each press.
                var walkers=new[]{new SimKart{Running=true},new SimKart{Running=true}};
                foreach(var (key,seat,edge,held) in new[]{
                    (Key.C,0,SimRace.SlideInput,0),(Key.G,0,SimRace.DodgeInput,0),(Key.X,0,SimRace.DiscardBit,0),
                    (Key.Space,0,1<<5,SimRace.FootJumpBit),(Key.LeftCtrl,0,64<<5,64<<5),(Key.E,0,SimRace.BoardBit,0),(Key.R,0,128<<5,0),
                    (Key.Quote,1,SimRace.SlideInput,0),(Key.Insert,1,SimRace.SlideInput,0),(Key.LeftBracket,1,SimRace.DodgeInput,0),
                    (Key.Comma,1,SimRace.DodgeInput,0),(Key.Delete,1,SimRace.DiscardBit,0),(Key.RightShift,1,1<<5,SimRace.FootJumpBit) })
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    keys.ReadMouse(walkers);
                    if(keys.Read(0,false)!=0 || keys.Read(1,false)!=0)throw new InvalidOperationException(key+" stuck on foot");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                    yield return null;
                    keys.ReadMouse(walkers);
                    if(keys.Read(seat,false)!=(edge|held) || keys.Read(1-seat,false)!=0)
                        throw new InvalidOperationException(key+" did not make its move on foot");
                    yield return null;
                    if(keys.Read(seat,false)!=held)throw new InvalidOperationException(key+" repeated on foot");
                }
                // Steering into a jump is still the plain jump, and one move at
                // a time is enough. In a kart C does nothing.
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.A,Key.S,Key.Space,Key.C,Key.G));
                yield return null;
                if((keys.Read(0,false)&(31<<5))!=1<<5)throw new InvalidOperationException("Two moves in one press");
                walkers[0].Running=false;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.C));
                yield return null;
                if(keys.Read(0,false)!=0)throw new InvalidOperationException("C slid a kart");
                keys.Quiet();
            }
            finally { InputSystem.RemoveDevice(keyboard); }
            var mouse=InputSystem.AddDevice<Mouse>();
            var pointer=new Controls();
            try
            {
                pointer.Devices[0]=Controls.Arrows;
                pointer.Devices[1]=Controls.Wasd;
                var seats=new[]{new SimKart{Running=true},new SimKart{Running=true}};
                InputSystem.QueueStateEvent(mouse,new MouseState { delta=new Vector2(140,60),buttons=1 });
                yield return null;
                pointer.ReadMouse(seats);
                int bits=pointer.Read(1,false);
                if((bits>>24)<=0 || (bits&SimRace.MouseAimBit)==0 || (bits&(64<<5))==0 || (bits&15)!=0 || pointer.Read(0,false)!=0)
                    throw new InvalidOperationException("Mouse aim or paint leaked across keyboard seats");
                seats[1].Running=false;
                pointer.ReadMouse(seats);
                if((pointer.Read(1,false)>>24)!=0 || Cursor.lockState==CursorLockMode.Locked)
                    throw new InvalidOperationException("Mouse capture persisted in a kart");
            }
            finally { pointer.Quiet(); InputSystem.RemoveDevice(mouse); }
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                var neutral = new GamepadState();
                // WithButton mutates its struct. Apply presses to a local
                // copy so the next frame starts with its own button state.
                object Send(GamepadState state, params GamepadButton[] presses)
                {
                    foreach (var button in presses) state = state.WithButton(button);
                    InputSystem.QueueStateEvent(pad, state);
                    return null;
                }
                for (int layout=0; layout<3; layout++)
                {
                    var controls = new Controls { Layout = layout };
                    controls.Devices[1] = pad.deviceId;
                    yield return Send(neutral);
                    if(controls.Read(1,false)!=0)throw new InvalidOperationException("Unexpected button");
                    var gas = layout==2 ? new GamepadState { rightTrigger=1 } :
                        new GamepadState().WithButton(layout==0 ? GamepadButton.East : GamepadButton.South);
                    yield return Send(gas,GamepadButton.DpadUp);
                    if(controls.Read(1,false)!=SimRace.GasBit || !controls.Rear[1] || controls.Read(0,false)!=0)
                        throw new InvalidOperationException($"Gas with look-back failed in layout {layout}");
                    yield return null;
                    if(controls.Read(1,false)!=SimRace.GasBit)
                        throw new InvalidOperationException($"Gas was not held in layout {layout}");
                    yield return Send(neutral);
                    if(controls.Read(1,false)!=0 || controls.Rear[1])
                        throw new InvalidOperationException($"Gas or look-back stayed on in layout {layout}");
                    yield return Send(layout==2?new GamepadState().WithButton(GamepadButton.East):new GamepadState{leftTrigger=1},GamepadButton.DpadUp);
                    if(controls.Read(1,false)!=(SimRace.RearThrow|(64<<5)))
                        throw new InvalidOperationException($"Rear throw failed in layout {layout}");
                    yield return Send(neutral);
                    yield return Send(neutral,GamepadButton.DpadLeft,GamepadButton.LeftShoulder);
                    int bits=controls.Read(1,false);
                    if((bits & (4 | (64<<5)))!=(4 | (64<<5)) || controls.Read(0,false)!=0)
                        throw new InvalidOperationException($"Paint and steer failed in layout {layout}");
                    yield return null;
                    if((controls.Read(1,false)&(64<<5))==0)
                        throw new InvalidOperationException("Held paint button was lost");
                    yield return Send(neutral);
                    if(controls.Read(1,false)!=0)throw new InvalidOperationException("Release failed");
                    yield return Send(neutral,GamepadButton.RightStick);
                    if(controls.Read(1,false)!=(32<<5) || controls.Read(0,false)!=0)
                        throw new InvalidOperationException($"Kart button failed in layout {layout}");
                    yield return null;
                    if(controls.Read(1,false)!=0)throw new InvalidOperationException("Held kart button repeated");
                    var seats=new[]{new SimKart(),new SimKart{Running=true}};
                    var sample=new GamepadState { leftStick=Vector2.left,rightStick=Vector2.up,rightTrigger=1 };
                    yield return Send(sample);
                    controls.ReadMouse(seats);
                    bits=controls.Read(1,false);
                    if((bits>>24)!=(SimRace.PackAim(0,1)>>24) || (bits&15)!=4 ||
                        (bits&(64<<5))==0 || (bits&((1<<14)|SimRace.MouseAimBit))!=0 || controls.Read(0,false)!=0)
                        throw new InvalidOperationException("Right stick changed steering, seat or reserved bit");
                    yield return Send(neutral);
                    if(controls.Read(1,false)!=SimRace.PackAim(0,0))
                        throw new InvalidOperationException("Releasing the stick lost manual aim");
                    seats[1].Running=false;
                    yield return Send(sample);
                    if((controls.Read(1,false)>>24)!=0)
                        throw new InvalidOperationException("Aim remained active in a kart");
                    // The biplane shoots where it points. Only the gyrocopter
                    // takes the right stick.
                    for(int kind=0;kind<2;kind++)
                    {
                        seats[1]=new SimKart{Running=true,Aircraft=0,AircraftKind=kind};
                        yield return Send(neutral);
                        controls.ReadMouse(seats);
                        controls.Read(1,false);
                        // The right trigger is the gas of the trigger layout, so B paints.
                        yield return Send(sample,RB,layout==2?B:RB);
                        yield return null;
                        bits=controls.Read(1,false);
                        bool turret=kind==SimAircraft.Gyrocopter;
                        if((bits&(4|16|(64<<5)))!=(4|16|(64<<5)) || (bits>>24!=0)!=turret || controls.Read(0,false)!=0)
                            throw new InvalidOperationException($"Turning, climbing or firing aircraft {kind} failed in layout {layout}");
                        if((bits&SimRace.GasBit)==0 && !turret)
                            throw new InvalidOperationException("A pushed stick did not fly the biplane on");
                        // Vertical travel alone must not start a trick or move a hovering gyro forward.
                        const int flightMask=SimRace.GasBit|2|16|SimRace.FineLiftBit|Controls.Edges;
                        foreach(float tilt in new[] {1f,.5f,.1f,0f,-.5f,-1f})
                        {
                            yield return Send(new GamepadState { leftStick=new Vector2(0,tilt) });
                            int lift=tilt>.2f?16:tilt<-.2f?2:0;
                            if(Mathf.Abs(tilt)==.5f)lift|=SimRace.FineLiftBit;
                            if((controls.Read(1,false)&flightMask)!=lift)
                                throw new InvalidOperationException($"Lift {tilt} failed for aircraft {kind} in layout {layout}");
                        }
                        var climbing=gas;
                        climbing.leftStick=new Vector2(.6f,.8f);
                        climbing.rightStick=Vector2.left;
                        yield return Send(climbing);
                        bits=controls.Read(1,false);
                        if((bits&(flightMask|12))!=(SimRace.GasBit|8|16) || (bits>>24!=0)!=turret)
                            throw new InvalidOperationException($"Climbing turn with gas failed for aircraft {kind} in layout {layout}");
                        yield return Send(new GamepadState { leftStick=Vector2.right });
                        controls.Read(1,false);
                        yield return Send(new GamepadState { leftStick=Vector2.right },RB);
                        if((controls.Read(1,false)&(1023<<5))!=4<<5)
                            throw new InvalidOperationException($"Rolling aircraft {kind} failed in layout {layout}");
                    }
                }
                var split=new Controls();
                var other=InputSystem.AddDevice<Gamepad>();
                split.Devices[0]=other.deviceId;
                split.Devices[1]=pad.deviceId;
                InputSystem.RemoveDevice(other);
                if(!split.LostPad(2) || split.MissingSeat!=1 || split.LostPad(2))
                    throw new InvalidOperationException("Expected one pause when P1 disconnected");
                yield return Send(neutral,GamepadButton.Start);
                if(split.LostPad(2) || split.MissingSeat!=1 || split.Devices[1]!=pad.deviceId)
                    throw new InvalidOperationException("P2 changed seats");
                var replacement=InputSystem.AddDevice<Gamepad>();
                try
                {
                    InputSystem.QueueStateEvent(replacement,neutral.WithButton(GamepadButton.Start));
                    yield return null;
                    split.ReadMenu();
                    if(!split.Pause)throw new InvalidOperationException("Missing replacement Start input");
                    if(split.LostPad(2) || split.MissingSeat!=0 || split.Devices[0]!=replacement.deviceId)
                        throw new InvalidOperationException("Replacement pad did not reconnect");
                    if(split.Pause || split.Accept || split.Back)
                        throw new InvalidOperationException("Reconnecting also activated a menu item");
                    // The pause menu of an online race belongs to whoever
                    // pressed Start, until that pad is gone.
                    split.OwnMenu(true,true);
                    var push=new GamepadState{leftStick=Vector2.right};
                    foreach(var (mover,owns) in new[]{(pad,false),(replacement,true)})
                    {
                        InputSystem.QueueStateEvent(pad,neutral);
                        InputSystem.QueueStateEvent(replacement,neutral);
                        yield return null;
                        split.ReadMenu();
                        InputSystem.QueueStateEvent(mover,push.WithButton(GamepadButton.East).WithButton(GamepadButton.South));
                        yield return null;
                        split.ReadMenu();
                        if(split.Accept!=owns || split.Back!=owns || (split.X==1)!=owns)
                            throw new InvalidOperationException(owns?"The owner lost the pause menu":"Another seat moved the pause menu");
                    }
                    InputSystem.RemoveDevice(replacement);
                    // Then, as when a pad drops out by itself, nobody has asked
                    // for the menu. The others still steer and press the gas.
                    // That must not pick anything, only go on with the race.
                    foreach(bool gone in new[]{true,false})
                    {
                        if(!gone)split.OwnMenu(true);
                        InputSystem.QueueStateEvent(pad,neutral);
                        yield return null;
                        split.ReadMenu();
                        yield return Send(push,GamepadButton.East);
                        split.ReadMenu();
                        if(split.X!=0 || split.Y!=0 || split.Accept)throw new InvalidOperationException("Somebody moved a menu that nobody opened");
                        if(!split.Back)throw new InvalidOperationException("Nobody can leave the pause menu");
                    }
                }
                finally {if(replacement.added)InputSystem.RemoveDevice(replacement);}
            }
            finally { InputSystem.RemoveDevice(pad); }
        }
    }

    public sealed partial class ServiceKart
    {
        // The youngest hold the gas and nothing else. Thrown out now and
        // then, they must get home and finish a solo race just as they do on
        // the keyboard. Every second time they let go and press it again.
        internal static IEnumerator CheckGasOnly()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var pad=InputSystem.AddDevice<Gamepad>();
            var gas=new[]{GamepadButton.B,GamepadButton.A,GamepadButton.RightTrigger};
            try
            {
                string typed=null;
                for(int way=-1;way<3;way++)
                {
                    var controls=new Controls { Layout=Mathf.Max(way,0) };
                    controls.Devices[0]=way<0?Controls.Wasd:pad.deviceId;
                    void Hold(bool on)
                    {
                        if(way<0)InputSystem.QueueStateEvent(keyboard,on?new KeyboardState(Key.W):new KeyboardState());
                        else InputSystem.QueueStateEvent(pad,on?ControlsCheck.Press(gas[way]):new GamepadState());
                    }
                    var race=new SimRace(ReadCourse(3),new[]{6},23,engineCC:50);
                    var child=race.Karts[0];
                    var seat=new[]{child};
                    var bits=new int[1];
                    int throws=0,left=0,down=0;
                    bool lifted=false;
                    string trips="";
                    Hold(true);
                    yield return null;
                    while(!race.Complete && race.Time<1200)
                    {
                        controls.ReadMouse(seat);
                        bits[0]=controls.Read(0,true);
                        race.Step(bits);
                        bool change=false;
                        if(child.Flying && throws%2==0 && !lifted)
                        {
                            Hold(false);
                            lifted=change=true;
                            down=0;
                        }
                        if(lifted && !child.Flying && ++down==30)
                        {
                            Hold(true);
                            change=true;
                        }
                        if(left>0 && !child.Running)
                        {
                            trips+=$" {(race.Tick-left)/60f:F1}";
                            left=0;
                            lifted=false;
                        }
                        if(left==0 && child.Finished<0 && !child.Running && child.Air<=0 && race.Time>30*(throws+1))
                        {
                            child.Shield=child.Hit=0;
                            child.DriverHP=0;
                            left=race.Tick;
                            throws++;
                        }
                        // Presses last one frame. The rest is the same held button.
                        if(change || race.Tick%600==0)yield return null;
                    }
                    Hold(false);
                    yield return null;
                    string result=$"back in{trips} s, finished at {child.Finished:F2} s in place {child.Place}";
                    Debug.Log((way<0?"W":Pads[way])+": "+result);
                    if(!race.Complete || child.Finished<0 || throws<5)
                        throw new InvalidOperationException($"Only the gas did not finish the race, layout {way}, {throws} throws");
                    if(typed==null)typed=result;
                    else if(result!=typed)throw new InvalidOperationException($"Only the gas is not as good as W in layout {way}");
                }
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
