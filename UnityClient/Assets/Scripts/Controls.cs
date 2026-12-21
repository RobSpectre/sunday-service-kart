using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    enum FootView { Standard, Far, Close }

    // A seat keeps the Input System device ID, even if a different gamepad drops out.
    sealed class Controls
    {
        public const int Wasd = -1, Arrows = -2;
        public static int Edges(int packet) => (packet >> 23 > 0 ? 255 : 511) << 5;
        public readonly int[] Devices = new int[4];
        public readonly List<int> Sources = new List<int>();
        public readonly bool[] Rear = new bool[4];
        public readonly bool[] LeftShoulder = new bool[4];
        public readonly FootView[] FootDistance = new FootView[4];
        public readonly float[] DistanceNoticeUntil = new float[4];
        readonly bool[] padSprint = new bool[4];
        readonly int[] cameraFrame = { -1, -1, -1, -1 };
        public readonly int[] Zoom = new int[4];
        public readonly int[] ActiveDevice = new int[4];
        readonly float[] stop = new float[4];
        readonly int[] motorPad = new int[4];
        public int Layout;
        float repeatAt;
        int lastX, lastY;
        public bool Accept, Back, Pause;
        public int X, Y;
        public static string Label(int device) => device == Wasd ? "WASD" : device == Arrows ? "ARROWS"
            : device == 0 ? "CONNECT PAD" : "PAD " + PadNumber(device);
        static string PadNumber(int device)
        {
            for (int i=0;i<Gamepad.all.Count;i++) if(Gamepad.all[i].deviceId==device) return (i+1).ToString();
            return "OFFLINE";
        }

        public static Gamepad Pad(int id) => InputSystem.GetDeviceById(id) as Gamepad;
        public void Reset()
        {
            Layout=Mathf.Clamp(PlayerPrefs.GetInt("gamepad",0),0,2);
            Devices[0]=Devices[1]=Devices[2]=Devices[3]=0;
            Array.Clear(ActiveDevice,0,ActiveDevice.Length);
            Array.Clear(LeftShoulder,0,LeftShoulder.Length);
            Array.Clear(FootDistance,0,FootDistance.Length);
            Array.Clear(DistanceNoticeUntil,0,DistanceNoticeUntil.Length);
            Array.Clear(padSprint,0,padSprint.Length);
            Refresh(4);
        }
        bool keyboardFirst;
        public void PreferMenuDevice()
        {
            var k=Keyboard.current;
            keyboardFirst=k!=null&&(k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame);
            Array.Clear(Devices,0,Devices.Length);
            foreach(var pad in Gamepad.all)
                if(pad.buttonEast.wasPressedThisFrame){Devices[0]=pad.deviceId;break;}
        }
        public void Refresh(int count)
        {
            Sources.Clear();
            if(!keyboardFirst)foreach(var pad in Gamepad.all) Sources.Add(pad.deviceId);
            if(Keyboard.current!=null){ Sources.Add(Wasd); Sources.Add(Arrows); }
            if(keyboardFirst)foreach(var pad in Gamepad.all) Sources.Add(pad.deviceId);
            for (int i=count;i<4;i++) Devices[i]=0;
            for (int i=0;i<count;i++)
            {
                if (Sources.Contains(Devices[i])) continue;
                Devices[i]=0;
                foreach(int id in Sources) if(Array.IndexOf(Devices,id)<0){ Devices[i]=id;break; }
            }
        }
        public void Swap(int i,int dir)
        {
            if(Sources.Count==0)return;
            int next=Sources[(Sources.IndexOf(Devices[i])+Sources.Count+dir)%Sources.Count];
            int other=Array.IndexOf(Devices,next);
            if(other>=0) Devices[other]=Devices[i];
            Devices[i]=next;
        }

        public void ReadMenu()
        {
            var k=Keyboard.current;
            Accept=k!=null&&(k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame);
            Back=k!=null&&k.escapeKey.wasPressedThisFrame;
            Pause=Back||(k!=null&&k.pKey.wasPressedThisFrame);
            int x=0,y=0;
            if(k!=null)
            {
                x=k.leftArrowKey.isPressed||k.aKey.isPressed?-1:k.rightArrowKey.isPressed||k.dKey.isPressed?1:0;
                y=k.upArrowKey.isPressed||k.wKey.isPressed?-1:k.downArrowKey.isPressed||k.sKey.isPressed?1:0;
            }
            bool keyboardMove=x!=0||y!=0;
            foreach(var pad in Gamepad.all)
            {
                var a=keyboardMove ? Vector2.zero : pad.dpad.ReadValue();
                if(!keyboardMove&&a.sqrMagnitude<0.2f) a=pad.leftStick.ReadValue();
                if(Mathf.Abs(a.x)>.44f && Mathf.Abs(a.x)>Mathf.Abs(a.y)) x=a.x<0?-1:1;
                else if(Mathf.Abs(a.y)>.44f)y=a.y>0?-1:1;
                Accept|=pad.buttonEast.wasPressedThisFrame;
                Back|=pad.buttonSouth.wasPressedThisFrame;
                Pause|=pad.startButton.wasPressedThisFrame;
            }
            // A solo seat can borrow a pad while assigned to the keyboard.
            // Stop the physical device we started, even after reassignment.
            for(int i=0;i<motorPad.Length;i++)
                if(motorPad[i]>0 && Time.unscaledTime>=stop[i])StopMotors(i);
            bool changed=x!=lastX||y!=lastY;
            X=Y=0;
            if(changed||Time.unscaledTime>=repeatAt)
            {
                X=x;Y=y;
                repeatAt=Time.unscaledTime+(changed?.28f:.13f);
            }
            lastX=x;lastY=y;
        }

        // An unassigned keyboard remains available to P1, including
        // a single local seat in an online room. Never borrow a split seat.
        public bool SharedKeyboard(int seat) => seat==0 && Keyboard.current!=null &&
            Array.IndexOf(Devices,Wasd)<0 && Array.IndexOf(Devices,Arrows)<0;

        static int KeyboardLayout(bool walking)
        {
            if(Keyboard.current is Keyboard keys)
            {
                if(keys.wKey.isPressed||keys.aKey.isPressed||keys.sKey.isPressed||keys.dKey.isPressed||
                    keys.spaceKey.isPressed||keys.fKey.isPressed||keys.gKey.isPressed||keys.rKey.isPressed||keys.qKey.isPressed||keys.vKey.isPressed||
                    keys.eKey.isPressed||keys.leftCtrlKey.isPressed||keys.gKey.wasPressedThisFrame||
                    (walking&&(keys.leftShiftKey.isPressed||keys.cKey.isPressed||keys.cKey.wasPressedThisFrame)))
                    return Wasd;
                else if(keys.upArrowKey.isPressed||keys.downArrowKey.isPressed||keys.leftArrowKey.isPressed||
                    keys.rightArrowKey.isPressed||keys.rightShiftKey.isPressed||keys.enterKey.isPressed||keys.commaKey.isPressed||
                    keys.backspaceKey.isPressed||keys.periodKey.isPressed||keys.slashKey.isPressed||
                    keys.deleteKey.isPressed||keys.rightCtrlKey.isPressed||keys.commaKey.wasPressedThisFrame||
                    (walking&&(keys.endKey.isPressed||keys.insertKey.isPressed||keys.insertKey.wasPressedThisFrame)))
                    return Arrows;
            }
            return 0;
        }

        int SoloDevice(int seat,bool badge)
        {
            int selected=Devices[seat];
            if(selected>0 && Pad(selected)!=null)return selected;
            foreach(var candidate in Gamepad.all)
                if(candidate.rightTrigger.isPressed||candidate.leftTrigger.isPressed||
                    candidate.buttonEast.isPressed||candidate.buttonSouth.isPressed||
                    candidate.buttonSouth.wasPressedThisFrame||candidate.buttonWest.wasPressedThisFrame||
                    candidate.buttonNorth.isPressed||candidate.buttonNorth.wasPressedThisFrame||candidate.buttonWest.isPressed||
                    candidate.rightShoulder.isPressed||candidate.leftShoulder.isPressed||
                    candidate.rightStickButton.wasPressedThisFrame||candidate.leftStickButton.wasPressedThisFrame||
                    candidate.selectButton.wasPressedThisFrame||candidate.leftStick.ReadValue().sqrMagnitude>.01f||
                    candidate.dpad.ReadValue().sqrMagnitude>.01f||
                    candidate.dpad.left.wasPressedThisFrame||(badge&&candidate.rightStick.ReadValue().sqrMagnitude>.01f))
                    return candidate.deviceId;
            int last=ActiveDevice[seat];
            return last>0 && Pad(last)!=null ? last : selected;
        }

        int mouseSeat=-1,mouseDriver=-1;
        Vector2 mouseRate;
        public bool MouseAiming(int seat) => mouseSeat==seat;
        void CaptureMouse(int seat)
        {
            if(seat==mouseSeat)return;
            mouseSeat=seat;
            mouseRate=Vector2.zero;
            Cursor.lockState=seat<0?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=seat<0;
        }
        // Only one local seat owns the pointer. WASD takes precedence over
        // arrows when two players share the keyboard.
        public void ReadMouse(SimKart[] local)
        {
            var mouse=Mouse.current;
            int owner=Array.IndexOf(Devices,Wasd,0,local.Length);
            if(owner<0)owner=Array.IndexOf(Devices,Arrows,0,local.Length);
            if(owner<0 && (local.Length==1 || SharedKeyboard(0)))owner=0;
            mouseDriver=mouse!=null && Application.isFocused && owner>=0 && !local[owner].Running &&
                local[owner].Finished<0 ? owner : -1;
            if(mouse==null || owner<0 || !local[owner].Running || local[owner].Down || local[owner].Find<0 ||
                local[owner].Finished>=0 || !Application.isFocused)
            {
                CaptureMouse(-1);
                return;
            }
            var delta=mouse.delta.ReadValue();
            if(mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || delta.sqrMagnitude>1)
                CaptureMouse(owner);
            else if(mouseSeat!=owner || (Devices[owner]>0 && Pad(Devices[owner]) is Gamepad pad &&
                pad.rightStick.ReadValue().sqrMagnitude>.04f)) CaptureMouse(-1);
            if(mouseSeat<0)return;
            // Send angular velocity through the right-stick channel. Smooth
            // across a simulation tick so high-refresh frames retain small moves.
            float dt=Mathf.Max(.001f,Time.unscaledDeltaTime);
            mouseRate=Vector2.Lerp(mouseRate,delta/dt,1-Mathf.Exp(-dt*60));
        }
        static float MouseAxis(float speed)
        {
            // Invert the simulation's curved stick response.
            float a=Mathf.Clamp01(Mathf.Abs(speed));
            return Mathf.Sign(speed)*(Mathf.Sqrt(.29f*.29f+2.84f*a)-.29f)/1.42f;
        }

        public int Read(int i,bool autoGas,bool solo,bool walking=false,bool badge=false)
        {
            int device=solo?SoloDevice(i,badge):Devices[i];
            int aim=0;
            bool special=false,gas=false,brake=false,hold=false,jump=false,item=false,reset=false,zoom=false,exit=false,take=false,flip=false;
            bool sprint=false,slide=false,dodge=false,distance=false;
            if(!walking || device!=ActiveDevice[i])padSprint[i]=false;
            ActiveDevice[i]=device;
            float steer=0;
            Rear[i]=false;
            if(device>0 && Pad(device) is Gamepad pad)
            {
                // Read the unprocessed horizontal axis once. The default radial
                // stick deadzone followed by a second threshold erased fine turns.
                float x=pad.leftStick.x.ReadUnprocessedValue();
                float deflection=Mathf.InverseLerp(.085f,.95f,Mathf.Abs(x));
                steer=Mathf.Sign(x)*deflection*(.70f+.30f*deflection);
                // The distance control is local. Leave the stick's full
                // movement intact, whether the runner has a weapon or not.
                if(!walking && pad.dpad.left.isPressed)steer=-1;
                if(pad.dpad.right.isPressed)steer=1;
                if(Layout==2)
                {
                    gas=pad.rightTrigger.isPressed; brake=pad.leftTrigger.isPressed;
                    hold=pad.buttonSouth.isPressed||pad.rightShoulder.isPressed;
                    jump=pad.buttonSouth.wasPressedThisFrame||pad.rightShoulder.wasPressedThisFrame;
                    item=pad.buttonEast.wasPressedThisFrame;
                    Rear[i]=pad.buttonWest.isPressed;
                }
                else
                {
                    gas=Layout==1?pad.buttonSouth.isPressed||pad.buttonNorth.isPressed:
                        pad.buttonEast.isPressed||pad.buttonWest.isPressed;
                    brake=(Layout==1?pad.buttonEast:pad.buttonSouth).isPressed;
                    hold=pad.rightShoulder.isPressed||pad.rightTrigger.isPressed;
                    jump=pad.rightShoulder.wasPressedThisFrame||pad.rightTrigger.wasPressedThisFrame;
                    item=pad.leftTrigger.wasPressedThisFrame;
                    Rear[i]=Layout==1 ? pad.buttonWest.isPressed : !badge && pad.buttonNorth.isPressed;
                }
                brake|=pad.dpad.down.isPressed;
                special=pad.rightStick.y.ReadValue()>.5f;
                Rear[i]|=pad.dpad.up.isPressed;
                flip=badge && pad.buttonNorth.wasPressedThisFrame;
                distance=walking && pad.dpad.left.wasPressedThisFrame;
                zoom=pad.leftStickButton.wasPressedThisFrame||(!badge&&Layout==2&&pad.buttonNorth.wasPressedThisFrame);
                exit=pad.rightStickButton.wasPressedThisFrame;
                if(!walking && !badge)take=pad.leftShoulder.wasPressedThisFrame;
                if(walking || badge)
                {
                    // RT is reserved for badges on foot, even in the driving
                    // layout that assigns acceleration to the same trigger.
                    hold=pad.rightShoulder.isPressed;
                    jump=pad.rightShoulder.wasPressedThisFrame;
                    float y=pad.leftStick.y.ReadValue();
                    gas=y>.19f;
                    brake=y<-.19f;
                    if(!gas)padSprint[i]=false;
                    else if(pad.leftStickButton.wasPressedThisFrame)padSprint[i]=!padSprint[i];
                    sprint=padSprint[i];
                    dodge=pad.buttonSouth.wasPressedThisFrame;
                    slide=pad.buttonWest.wasPressedThisFrame;
                    Rear[i]=pad.dpad.up.isPressed;
                    zoom=pad.dpad.down.wasPressedThisFrame;
                    take=walking && pad.buttonEast.wasPressedThisFrame;
                    if(Layout==2)item=pad.leftShoulder.wasPressedThisFrame;
                    if(badge)
                    {
                        Vector2 stick=pad.rightStick.ReadValue();
                        aim=SimRace.PackAim(stick.x,stick.y);
                        item=pad.rightTrigger.isPressed||pad.rightTrigger.wasPressedThisFrame||
                            pad.leftShoulder.isPressed||pad.leftShoulder.wasPressedThisFrame||
                            (Layout!=2 && (pad.leftTrigger.isPressed||pad.leftTrigger.wasPressedThisFrame));
                    }
                }
                reset=pad.selectButton.wasPressedThisFrame;
            }
            bool shared=solo||SharedKeyboard(i);
            int layout=shared?KeyboardLayout(walking):device;
            if(walking && shared && Keyboard.current is Keyboard keysDown)
            {
                // Read these independently of KeyboardLayout so a camera
                // command can never steal an active movement key from P1.
                distance|=keysDown.zKey.wasPressedThisFrame||keysDown.homeKey.wasPressedThisFrame;
                if(badge)flip|=keysDown.qKey.wasPressedThisFrame||keysDown.slashKey.wasPressedThisFrame;
            }
            if(layout<0 && Keyboard.current!=null)
            {
                var k=Keyboard.current;
                ActiveDevice[i]=layout;
                bool arrows=layout==Arrows;
                if(walking)
                {
                    if(!shared)distance|=(arrows?k.homeKey:k.zKey).wasPressedThisFrame;
                    sprint|=(arrows?k.endKey:k.leftShiftKey).isPressed;
                    dodge|=(arrows?k.commaKey:k.gKey).wasPressedThisFrame;
                    slide|=(arrows?k.insertKey:k.cKey).wasPressedThisFrame;
                }
                gas|=(arrows?k.upArrowKey:k.wKey).isPressed;
                brake|=(arrows?k.downArrowKey:k.sKey).isPressed;
                float keys=((arrows?k.rightArrowKey:k.dKey).isPressed?1:0)-((arrows?k.leftArrowKey:k.aKey).isPressed?1:0);
                if(keys!=0)steer=keys;
                var hop=arrows?k.rightShiftKey:k.spaceKey;
                hold|=hop.isPressed;jump|=hop.wasPressedThisFrame;
                var use=arrows?k.enterKey:k.fKey;
                item|=use.wasPressedThisFrame||(badge&&use.isPressed);
                reset|=(arrows?k.backspaceKey:k.rKey).wasPressedThisFrame;
                zoom|=(arrows?k.periodKey:k.vKey).wasPressedThisFrame;
                exit|=(arrows?k.deleteKey:k.eKey).wasPressedThisFrame;
                special|=(arrows?k.rightCtrlKey:k.leftCtrlKey).isPressed;
                take|=walking?(arrows?k.rightCtrlKey:k.leftCtrlKey).wasPressedThisFrame:
                    (arrows?k.commaKey:k.gKey).wasPressedThisFrame;
                var view=arrows?k.slashKey:k.qKey;
                if(badge)flip|=view.wasPressedThisFrame;
                else Rear[i]|=view.isPressed;
            }
            if(mouseSeat==i && badge && Mouse.current is Mouse mouse)
            {
                aim=SimRace.PackAim(MouseAxis(mouseRate.x/1350),MouseAxis(mouseRate.y/820)) | SimRace.MouseAimBit;
                item|=mouse.leftButton.isPressed||mouse.leftButton.wasPressedThisFrame;
                ActiveDevice[i]=Devices[i]==Arrows?Arrows:Wasd;
            }
            if(mouseDriver==i && Mouse.current is Mouse pointer)
            {
                item|=pointer.leftButton.wasPressedThisFrame;
                Rear[i]|=pointer.rightButton.isPressed;
                zoom|=pointer.middleButton.wasPressedThisFrame;
            }
            // Re-reading this frame for another simulation step must not
            // advance the local camera twice. All three controls can combine.
            if((flip||distance||zoom) && cameraFrame[i]!=Time.frameCount)
            {
                if(flip)LeftShoulder[i]=!LeftShoulder[i];
                if(zoom)Zoom[i]=(Zoom[i]+1)%3;
                if(distance)
                {
                    FootDistance[i]=FootDistance[i]==FootView.Standard?FootView.Far:
                        FootDistance[i]==FootView.Far?FootView.Close:FootView.Standard;
                    DistanceNoticeUntil[i]=Time.unscaledTime+1.35f;
                }
                cameraFrame[i]=Time.frameCount;
            }
            int side=steer<-.018f?-1:steer>.018f?1:0;
            int actions=(exit?8:0)|(take?32:0)|(item?(badge?512:64):0)|(reset?128:0);
            // Reserve the held bit in a car for physical two-pedal input. Auto gas plus brake still reverses.
            if(gas && brake && !walking && !badge && !exit)actions|=SimRace.BothPedals>>5;
            if(walking && !reset && !exit && !take && (dodge || slide))
                actions|=(dodge?SimRace.DodgeInput:SimRace.SlideInput)>>5;
            else if(jump)actions|=(side<0?2:side>0?4:1)|(brake?16:0)|(special&&!walking?256:0);
            // Reserve both direction bits together exclusively for sprinting
            // while on foot. Pressing real forward and reverse still brakes.
            if(walking && brake)gas=false;
            else if(walking && sprint && gas && !exit && !take)brake=true;
            if(walking && aim==0)aim=SimRace.FootMarker;
            return ((gas||(autoGas&&!walking&&!badge&&!exit))?1:0)|(brake?2:0)|(side<0?4:side>0?8:0)|(hold?16:0)|
                (actions<<5)|((side==0?0:Mathf.RoundToInt(Mathf.Clamp01(Mathf.Abs(steer))*255))<<15)|aim;
        }
        void StopMotors(int seat)
        {
            if(motorPad[seat]>0)Pad(motorPad[seat])?.SetMotorSpeeds(0,0);
            motorPad[seat]=0;
            stop[seat]=0;
        }

        public void Motors(int seat,float low,float high,float duration)
        {
            if(seat<0 || seat>=Devices.Length)return;
            int id=ActiveDevice[seat]==0?Devices[seat]:ActiveDevice[seat];
            if(id!=motorPad[seat])StopMotors(seat);
            if(!(duration>0) || float.IsInfinity(duration) || !(low>0 || high>0))
            {
                StopMotors(seat);
                return;
            }
            if(id<=0 || !(Pad(id) is Gamepad pad))return;
            // One timer per physical pad, even if two seats swap devices.
            for(int i=0;i<motorPad.Length;i++)
                if(i!=seat && motorPad[i]==id)motorPad[i]=0;
            motorPad[seat]=id;
            stop[seat]=Time.unscaledTime+duration;
            pad.SetMotorSpeeds(Mathf.Clamp01(low),Mathf.Clamp01(high));
        }

        public void Rumble(int seat,float strength,float duration)
            => Motors(seat,strength,strength*.64f,duration);

        public void Quiet()
        {
            CaptureMouse(-1);
            Array.Clear(padSprint,0,padSprint.Length);
            foreach(var pad in Gamepad.all) pad.SetMotorSpeeds(0,0);
            Array.Clear(stop,0,stop.Length);
            Array.Clear(motorPad,0,motorPad.Length);
        }
    }
}
