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
                var forward = new GamepadState { leftStick = Vector2.up };
                var aim = new GamepadState { leftStick = Vector2.right, rightStick = new Vector2(.7f, -.6f) };
                for (int layout=0; layout<3; layout++)
                {
                    var controls = new Controls { Layout = layout };
                    controls.Devices[1] = pad.deviceId;
                    int Read(bool armed=true, bool foot=true) => controls.Read(1, false, false, foot, armed);
                    void Check(bool passed, string step)
                    {
                        if (!passed) throw new InvalidOperationException($"Gamepad layout {layout} failed {step}");
                    }
                    yield return Send(neutral);
                    int idle = Read();
                    yield return Send(neutral, GamepadButton.DpadLeft);
                    Check(Read()==idle && controls.LeftShoulder[1] && !controls.LeftShoulder[0], "D-pad shoulder swap");
                    Check(Read()==idle && controls.LeftShoulder[1], "duplicate read");
                    controls.ReadMenu();
                    Check(controls.X==-1, "menu left");
                    yield return Send(neutral, GamepadButton.DpadLeft);
                    Check(Read()==idle && controls.LeftShoulder[1], "held swap");
                    Check((Read(false)&12)==4 && (Read(false,false)&12)==4, "unarmed and kart steering");
                    yield return Send(neutral, GamepadButton.North);
                    Check(Read()==idle && !controls.LeftShoulder[1], "Y swap");
                    yield return Send(aim);
                    int strafe = Read();
                    yield return Send(aim, GamepadButton.DpadLeft, GamepadButton.North);
                    Check((strafe&12)==8 && Read()==strafe && controls.LeftShoulder[1] &&
                        !controls.Rear[1] && controls.Zoom[1]==0, "simultaneous swap, strafe and aim");

                    yield return Send(forward, GamepadButton.LeftStick);
                    Check(Read(false)==(SimRace.FootMarker|SimRace.SprintInput) && controls.Zoom[1]==0, "L3 sprint");
                    yield return Send(forward);
                    Check((Read(false)&3)==3, "sprint latch");
                    yield return Send(neutral);
                    Read(false);
                    yield return Send(forward, GamepadButton.West);
                    Check(Read()==(idle|1|SimRace.SlideInput), "X slide");
                    yield return Send(new GamepadState { leftStick=Vector2.down }, GamepadButton.South);
                    Check(Read()==(idle|2|SimRace.DodgeInput), "A backwards roll");
                    yield return Send(forward, GamepadButton.RightShoulder);
                    Check((Read()&(23<<5))==(1<<5), "RB jump");
                    yield return Send(neutral, GamepadButton.DpadDown);
                    Check(Read()==idle && controls.Zoom[1]==1, "D-pad zoom");
                    yield return Send(neutral, GamepadButton.LeftStick);
                    Check(Read(false,false)==0 && controls.Zoom[1]==2, "kart L3 zoom");
                    Debug.Log("PASS gamepad layout " + layout);
                }
            }
            finally { if (pad.added) InputSystem.RemoveDevice(pad); }
        }
    }
}
