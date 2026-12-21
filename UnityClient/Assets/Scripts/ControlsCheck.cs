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

        // Sample clear starting grids after the paddock closes. Old Town
        // has a solo gunner and Sharon includes a runner without a weapon.
        internal static IEnumerator CheckFootViews(RaceWorld world, Controls input, SimKart[] players)
        {
            var previous=(FootView[])input.FootDistance.Clone();
            var notices=(float[])input.DistanceNoticeUntil.Clone();
            var normal=new float[players.Length];
            try
            {
                foreach(var view in new[] { FootView.Standard, FootView.Far, FootView.Close })
                {
                    for(int i=0;i<players.Length;i++)
                    {
                        input.FootDistance[i]=view;
                        input.DistanceNoticeUntil[i]=Time.unscaledTime+1;
                    }
                    world.Render(0); // Sample the endpoint without a frame rate dependency.
                    for(int i=0;i<players.Length;i++)
                    {
                        var k=players[i];
                        var camera=world.View(i);
                        bool armed=k.Find>=0;
                        var focus=new Vector3(k.X,k.Y+(armed?1.6f:1.84f),k.Z);
                        var driver=camera.WorldToViewportPoint(focus);
                        if(!k.Running || driver.z<=0 || driver.x<0 || driver.x>1 || driver.y<0 || driver.y>1)
                            throw new InvalidOperationException($"P{i+1} outside the {view} foot view");
                        float distance=Vector3.Distance(focus,camera.transform.position);
                        if(view==FootView.Standard)normal[i]=distance;
                        float ratio=view==FootView.Far?1.45f:view==FootView.Close?.65f:1;
                        if(distance<3 || Mathf.Abs(distance-normal[i]*ratio)>.05f)
                            throw new InvalidOperationException($"P{i+1} {view} camera at {distance} m from a {normal[i]} m baseline");
                        if(armed)
                        {
                            var aim=Quaternion.Euler(-k.AimPitch*Mathf.Rad2Deg,k.Heading*Mathf.Rad2Deg,0);
                            var target=camera.WorldToViewportPoint(focus+aim*Vector3.forward*(k.Find==SimRace.Sniper?230:65));
                            if(target.z<=0 || Mathf.Abs(target.x-.5f)>.002f || Mathf.Abs(target.y-.5f)>.002f)
                                throw new InvalidOperationException($"P{i+1} {view} camera shifted off aim");
                        }
                        Debug.Log($"Foot view {view} • P{i+1} • {(armed?"armed":"unarmed")} • {distance:F2} m");
                    }
                    yield return null;
                }
            }
            finally
            {
                previous.CopyTo(input.FootDistance,0);
                notices.CopyTo(input.DistanceNoticeUntil,0);
                world.Render(0);
            }
            Debug.Log("PASS on-foot views");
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
                    Check(Read()==idle && controls.FootDistance[1]==FootView.Far &&
                        controls.FootDistance[0]==FootView.Standard && !controls.LeftShoulder[1] &&
                        controls.DistanceNoticeUntil[1]>Time.unscaledTime, "per-seat armed distance");
                    Check(Read()==idle && controls.FootDistance[1]==FootView.Far, "duplicate read");
                    controls.ReadMenu();
                    Check(controls.X==-1, "menu left");
                    yield return Send(neutral, GamepadButton.DpadLeft);
                    Check(Read()==idle && controls.FootDistance[1]==FootView.Far, "held distance");
                    Check((Read(false)&12)==0 && (Read(false,false)&12)==4, "foot and kart steering");
                    yield return Send(neutral, GamepadButton.North);
                    Check(Read()==idle && controls.LeftShoulder[1] && !controls.LeftShoulder[0] &&
                        controls.FootDistance[1]==FootView.Far, "Y swap");
                    yield return Send(aim);
                    int strafe = Read();
                    yield return Send(aim, GamepadButton.DpadLeft, GamepadButton.North);
                    Check((strafe&12)==8 && Read()==strafe && !controls.LeftShoulder[1] &&
                        controls.FootDistance[1]==FootView.Close && !controls.Rear[1] &&
                        controls.Zoom[1]==0, "simultaneous distance, swap, strafe and aim");
                    yield return Send(neutral);
                    int unarmed = Read(false);
                    yield return Send(neutral, GamepadButton.DpadLeft);
                    Check(Read(false)==unarmed && controls.FootDistance[1]==FootView.Standard, "unarmed distance cycle");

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
                    yield return Send(neutral, GamepadButton.DpadLeft);
                    Check((Read(false,false)&12)==4 && controls.FootDistance[1]==FootView.Standard, "kart left");
                    yield return Send(neutral);
                    Read();
                    yield return Send(neutral, GamepadButton.DpadLeft);
                    Check(Read()==idle && controls.FootDistance[1]==FootView.Far && controls.Zoom[1]==2,
                        "distance preserves scope");
                    Debug.Log("PASS gamepad layout " + layout);
                }
            }
            finally { if (pad.added) InputSystem.RemoveDevice(pad); }

            var keys = InputSystem.AddDevice<Keyboard>();
            try
            {
                var controls = new Controls();
                controls.Devices[0]=Controls.Wasd;
                controls.Devices[1]=Controls.Arrows;
                int Read(int seat) => controls.Read(seat, false, false, true, seat==1);
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null;
                int first=Read(0), second=Read(1);
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Z));
                yield return null;
                if(Read(0)!=first || Read(1)!=second || controls.FootDistance[0]!=FootView.Far ||
                    controls.FootDistance[1]!=FootView.Standard)
                    throw new InvalidOperationException("Keyboard Z changed movement or another player's camera");
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Home, Key.Slash));
                yield return null;
                if(Read(0)!=first || Read(1)!=second || controls.FootDistance[0]!=FootView.Far ||
                    controls.FootDistance[1]!=FootView.Far || !controls.LeftShoulder[1])
                    throw new InvalidOperationException("Home distance and Slash swap must work together");
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.UpArrow, Key.Z));
                yield return null;
                if(controls.Read(0,false,true,true)!=(first|1) || controls.FootDistance[0]!=FootView.Close)
                    throw new InvalidOperationException("Camera input interrupted a solo runner");
                Debug.Log("PASS keyboard camera distance");
            }
            finally { if (keys.added) InputSystem.RemoveDevice(keys); }
        }
    }
}
