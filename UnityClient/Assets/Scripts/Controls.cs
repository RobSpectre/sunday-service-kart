using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    // A seat keeps the Input System device ID, even if a different gamepad drops out.
    sealed class Controls
    {
        public const int Wasd = -1, Arrows = -2;
        public const int Edges = 511 << 5;
        public readonly int[] Devices = new int[4];
        public readonly List<int> Sources = new List<int>();
        public readonly bool[] Rear = new bool[4];
        public readonly int[] Zoom = new int[4];
        public readonly int[] ActiveDevice = new int[4];
        readonly float[] stop = new float[4];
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
                for(int i=0;i<4;i++)
                    if(Devices[i]==pad.deviceId&&stop[i]>0&&Time.unscaledTime>=stop[i])
                    {pad.SetMotorSpeeds(0,0);stop[i]=0;}
            }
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

        static int KeyboardLayout()
        {
            if(Keyboard.current is Keyboard keys)
            {
                if(keys.wKey.isPressed||keys.aKey.isPressed||keys.sKey.isPressed||keys.dKey.isPressed||
                    keys.spaceKey.isPressed||keys.fKey.isPressed||keys.rKey.isPressed||keys.qKey.isPressed||keys.vKey.isPressed||
                    keys.eKey.isPressed||keys.leftCtrlKey.isPressed)
                    return Wasd;
                else if(keys.upArrowKey.isPressed||keys.downArrowKey.isPressed||keys.leftArrowKey.isPressed||
                    keys.rightArrowKey.isPressed||keys.rightShiftKey.isPressed||keys.enterKey.isPressed||
                    keys.backspaceKey.isPressed||keys.periodKey.isPressed||keys.slashKey.isPressed||
                    keys.deleteKey.isPressed||keys.rightCtrlKey.isPressed)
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
                    candidate.buttonNorth.isPressed||candidate.buttonWest.isPressed||
                    candidate.rightShoulder.isPressed||candidate.leftShoulder.isPressed||
                    candidate.rightStickButton.wasPressedThisFrame||candidate.leftStickButton.wasPressedThisFrame||
                    candidate.selectButton.wasPressedThisFrame||candidate.leftStick.ReadValue().sqrMagnitude>.01f||
                    candidate.dpad.ReadValue().sqrMagnitude>.01f||(badge&&candidate.rightStick.ReadValue().sqrMagnitude>.01f))
                    return candidate.deviceId;
            int last=ActiveDevice[seat];
            return last>0 && Pad(last)!=null ? last : selected;
        }

        public int Read(int i,bool autoGas,bool solo,bool walking=false,bool badge=false)
        {
            int device=solo?SoloDevice(i,badge):Devices[i];
            int aim=0;
            bool special=false,gas=false,brake=false,hold=false,jump=false,item=false,reset=false,zoom=false,exit=false,take=false;
            ActiveDevice[i]=device;
            float steer=0;
            Rear[i]=false;
            if(device>0 && Pad(device) is Gamepad pad)
            {
                // Read the unprocessed horizontal axis once. The default radial
                // stick deadzone followed by a second threshold erased fine turns.
                float x=pad.leftStick.x.ReadUnprocessedValue();
                float deflection=Mathf.InverseLerp(.085f,.95f,Mathf.Abs(x));
                steer=Mathf.Sign(x)*Mathf.Lerp(deflection,Mathf.Sqrt(deflection),.24f);
                if(pad.dpad.left.isPressed)steer=-1;
                if(pad.dpad.right.isPressed)steer=1;
                if(Layout==2)
                {
                    gas=pad.rightTrigger.isPressed; brake=pad.leftTrigger.isPressed;
                    hold=pad.buttonSouth.isPressed||pad.rightShoulder.isPressed;
                    jump=pad.buttonSouth.wasPressedThisFrame||pad.rightShoulder.wasPressedThisFrame;
                    item=pad.buttonEast.wasPressedThisFrame||pad.leftShoulder.wasPressedThisFrame;
                    Rear[i]=pad.buttonWest.isPressed;
                }
                else
                {
                    gas=Layout==1?pad.buttonSouth.isPressed||pad.buttonNorth.isPressed:
                        pad.buttonEast.isPressed||pad.buttonWest.isPressed;
                    brake=(Layout==1?pad.buttonEast:pad.buttonSouth).isPressed;
                    hold=pad.rightShoulder.isPressed||pad.rightTrigger.isPressed;
                    jump=pad.rightShoulder.wasPressedThisFrame||pad.rightTrigger.wasPressedThisFrame;
                    item=pad.leftShoulder.wasPressedThisFrame||pad.leftTrigger.wasPressedThisFrame;
                    Rear[i]=(Layout==1?pad.buttonWest:pad.buttonNorth).isPressed;
                }
                brake|=pad.dpad.down.isPressed;
                special=pad.rightStick.y.ReadValue()>.5f;
                Rear[i]|=pad.dpad.up.isPressed;
                zoom=pad.leftStickButton.wasPressedThisFrame||(Layout==2&&pad.buttonNorth.wasPressedThisFrame);
                exit=pad.rightStickButton.wasPressedThisFrame;
                if(walking || badge)
                {
                    // RT is reserved for badges on foot, even in the driving
                    // layout that assigns acceleration to the same trigger.
                    hold=pad.rightShoulder.isPressed || (Layout==2 && pad.buttonSouth.isPressed);
                    jump=pad.rightShoulder.wasPressedThisFrame || (Layout==2 && pad.buttonSouth.wasPressedThisFrame);
                    float y=pad.leftStick.y.ReadValue();
                    gas=y>.19f;
                    brake=y<-.19f;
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
            int layout=solo||SharedKeyboard(i)?KeyboardLayout():device;
            if(layout<0 && Keyboard.current!=null)
            {
                var k=Keyboard.current;
                ActiveDevice[i]=layout;
                bool arrows=layout==Arrows;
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
                take|=walking&&(arrows?k.rightCtrlKey:k.leftCtrlKey).wasPressedThisFrame;
                Rear[i]|=(arrows?k.slashKey:k.qKey).isPressed;
            }
            if(zoom)Zoom[i]=(Zoom[i]+1)%3;
            int side=steer<-.018f?-1:steer>.018f?1:0;
            int actions=(exit?8:0)|(take?32:0)|(item?(badge?512:64):0)|(reset?128:0);
            if(jump)actions|=(side<0?2:side>0?4:1)|(brake?16:0)|(special&&!walking?256:0);
            return ((gas||(autoGas&&!walking&&!badge&&!exit))?1:0)|(brake?2:0)|(side<0?4:side>0?8:0)|(hold?16:0)|
                (actions<<5)|((side==0?0:Mathf.RoundToInt(Mathf.Clamp01(Mathf.Abs(steer))*255))<<15)|aim;
        }
        public void Rumble(int seat,float strength,float duration)
        {
            if(Devices[seat]<=0)return;
            Pad(Devices[seat])?.SetMotorSpeeds(strength,strength*.64f);
            stop[seat]=Time.unscaledTime+duration;
        }
        public void Quiet()
        {
            foreach(var pad in Gamepad.all) pad.SetMotorSpeeds(0,0);
            Array.Clear(stop,0,4);
        }
    }
}
