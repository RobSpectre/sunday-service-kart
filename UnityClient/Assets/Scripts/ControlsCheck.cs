using System;
using System.Collections;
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
            var checks = CheckLayouts();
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

        static IEnumerator CheckLayouts()
        {
            if (!Application.isFocused) throw new InvalidOperationException("Focus the desktop player for --test-controls");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var keys = new Controls();
                keys.Devices[0] = Controls.Wasd;
                keys.Devices[1] = Controls.Arrows;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.Slash));
                yield return null;
                if(keys.Read(0,false)!=SimRace.GasBit || keys.Read(1,false)!=0 || keys.Rear[0] || !keys.Rear[1])
                    throw new InvalidOperationException("W or look-back crossed keyboard seats");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.UpArrow,Key.Q));
                yield return null;
                if(keys.Read(0,false)!=0 || keys.Read(1,false)!=SimRace.GasBit || !keys.Rear[0] || keys.Rear[1])
                    throw new InvalidOperationException("Up or look-back crossed keyboard seats");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                if(keys.Read(0,false)!=SimRace.BoardBit || keys.Read(1,false)!=0)
                    throw new InvalidOperationException("E changed the wrong seat");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E,Key.RightCtrl));
                yield return null;
                if(keys.Read(0,false)!=0 || keys.Read(1,false)!=SimRace.BoardBit)
                    throw new InvalidOperationException("Held E repeated or right Ctrl changed the wrong seat");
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
                }
                finally {InputSystem.RemoveDevice(replacement);}
            }
            finally { InputSystem.RemoveDevice(pad); }
        }
    }
}
