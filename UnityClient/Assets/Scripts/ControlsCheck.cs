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
                for (int layout=0; layout<3; layout++)
                {
                    var controls = new Controls { Layout = layout };
                    controls.Devices[1] = pad.deviceId;
                    yield return Send(neutral);
                    if(controls.Read(1,false)!=0)throw new InvalidOperationException("Unexpected button");
                    yield return Send(neutral,GamepadButton.DpadLeft,GamepadButton.LeftShoulder);
                    int bits=controls.Read(1,false);
                    if((bits & (4 | (64<<5)))!=(4 | (64<<5)) || controls.Read(0,false)!=0)
                        throw new InvalidOperationException($"Paint and steer failed in layout {layout}");
                    yield return null;
                    if((controls.Read(1,false)&(64<<5))==0)
                        throw new InvalidOperationException("Held paint button was lost");
                    yield return Send(neutral);
                    if(controls.Read(1,false)!=0)throw new InvalidOperationException("Release failed");
                }
            }
            finally { InputSystem.RemoveDevice(pad); }
        }
    }
}
