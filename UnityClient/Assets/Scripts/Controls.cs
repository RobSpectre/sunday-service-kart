using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SundayServiceKart
{
    // A seat keeps the Input System device ID, even if a different gamepad drops out.
    sealed class Controls
    {
        public const int Wasd = -1, Arrows = -2;
        public const int Edges = (255 << 5) | SimRace.RearThrow;
        public readonly int[] Devices = new int[4];
        public readonly List<int> Sources = new List<int>();
        public readonly bool[] Rear = new bool[4];
        readonly int[] cameraFrame = { -1, -1, -1, -1 };
        public readonly int[] Zoom = new int[4];
        public readonly int[] ActiveDevice = new int[4];
        int missing;
        public int MissingSeat
        {
            get {for(int i=0;i<4;i++)if((missing & 1<<i)!=0)return i+1;return 0;}
        }
        public bool Offline(int seat)=>(missing & 1<<seat)!=0;
        readonly bool[] looking=new bool[4];
        readonly Vector2[] bearing=new Vector2[4];
        bool teamViews,arenaControls;
        public bool DriverView(int i,out Vector2 angles)
        {
            angles=bearing[i];
            return looking[i];
        }
        public void BeginRace(bool teams=false,bool arena=false)
        {
            teamViews=teams;
            arenaControls=arena;
            Array.Clear(looking,0,looking.Length);
            missing=0;
            Array.Clear(stickAim,0,stickAim.Length);
            CaptureMouse(-1);
            Array.Clear(ActiveDevice,0,ActiveDevice.Length);
        }
        // Keep every connected device in its own seat. A pad that comes
        // back at a new OS device ID can reclaim a vacant slot on input.
        public bool LostPad(int count)
        {
            int offline=0;
            for(int i=0;i<count;i++)
            {
                int id=count==1 && ActiveDevice[i]>0?ActiveDevice[i]:Devices[i];
                if(id<=0 || Pad(id)!=null)continue;
                offline|=1<<i;
                if((missing & 1<<i)==0)continue;
                foreach(var pad in Gamepad.all)
                {
                    if(count>1 && Array.IndexOf(Devices,pad.deviceId)>=0)continue;
                    if(!pad.startButton.isPressed && !pad.buttonEast.isPressed && !pad.buttonSouth.isPressed)continue;
                    Devices[i]=ActiveDevice[i]=pad.deviceId;
                    offline&=~(1<<i);
                    break;
                }
            }
            bool changed=(offline & ~missing)!=0;
            // Claiming a seat with Start, A or B must not also resume,
            // leave or activate a highlighted pause-menu option.
            if((missing & ~offline)!=0)Accept=Back=Pause=false;
            missing=offline;
            return changed;
        }
        readonly float[] stop = new float[4];
        readonly int[] motorPad = new int[4];
        public int Layout;
        float repeatAt;
        int lastX, lastY;
        public bool Accept, Back, Pause;
        public int X, Y;
        public static string Label(int device) => device == Wasd ? "Keyboard 1" : device == Arrows ? "Keyboard 2"
            : device == 0 ? "CONNECT PAD" : "PAD " + PadNumber(device);
        static string PadNumber(int device)
        {
            for (int i=0;i<Gamepad.all.Count;i++) if(Gamepad.all[i].deviceId==device) return (i+1).ToString();
            return "OFFLINE";
        }

        public static Gamepad Pad(int id) => InputSystem.GetDeviceById(id) as Gamepad;
        public void Reset()
        {
            KeyBindings.Load();
            Layout=Mathf.Clamp(PlayerPrefs.GetInt("gamepad",0),0,2);
            Devices[0]=Devices[1]=Devices[2]=Devices[3]=0;
            Array.Clear(ActiveDevice,0,ActiveDevice.Length);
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

        // An online race goes on behind the pause menu, and so do the thumbs
        // of everyone else at this screen. Then only the device that opened
        // the menu moves it. If nobody asked for it, because a pad or the
        // window dropped out, or that device is gone, then every tap leads
        // back to the race. Start closes the menu from any seat.
        const int Nobody=int.MinValue;
        int pausedBy, menuDevice;
        public int PauseDevice=>pausedBy;
        public void OwnMenu(bool shared,bool asked=false)=>menuDevice=!shared?0:asked?pausedBy:Nobody;
        public bool MovesMenu(int device)=>menuDevice==0 || menuDevice==device;

        public void ReadMenu()
        {
            if(menuDevice>0 && Pad(menuDevice)==null)menuDevice=Nobody;
            bool nobody=menuDevice==Nobody;
            var k=Keyboard.current;
            bool keys=k!=null&&MovesMenu(Wasd);
            bool enter=k!=null&&(k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame);
            Accept=keys&&enter;
            Pause=k!=null&&(k.escapeKey.wasPressedThisFrame||k.pKey.wasPressedThisFrame);
            Back=(keys||nobody)&&k?.escapeKey.wasPressedThisFrame==true || nobody&&enter;
            if(Pause)pausedBy=Wasd;
            int x=0,y=0;
            if(keys)
            {
                x=k.leftArrowKey.isPressed||k.aKey.isPressed?-1:k.rightArrowKey.isPressed||k.dKey.isPressed?1:0;
                y=k.upArrowKey.isPressed||k.wKey.isPressed?-1:k.downArrowKey.isPressed||k.sKey.isPressed?1:0;
            }
            bool keyboardMove=x!=0||y!=0;
            foreach(var pad in Gamepad.all)
            {
                if(pad.startButton.wasPressedThisFrame){Pause=true;pausedBy=pad.deviceId;}
                if(nobody)Back|=pad.buttonEast.wasPressedThisFrame||pad.buttonSouth.wasPressedThisFrame;
                if(!MovesMenu(pad.deviceId))continue;
                var a=keyboardMove ? Vector2.zero : pad.dpad.ReadValue();
                if(!keyboardMove&&a.sqrMagnitude<0.2f) a=pad.leftStick.ReadValue();
                if(Mathf.Abs(a.x)>.44f && Mathf.Abs(a.x)>Mathf.Abs(a.y)) x=a.x<0?-1:1;
                else if(Mathf.Abs(a.y)>.44f)y=a.y>0?-1:1;
                Accept|=pad.buttonEast.wasPressedThisFrame;
                Back|=pad.buttonSouth.wasPressedThisFrame;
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

        // An unassigned keyboard remains available to P1. Never borrow a split seat.
        public bool SharedKeyboard(int seat) => seat==0 && Keyboard.current!=null &&
            Array.IndexOf(Devices,Wasd)<0 && Array.IndexOf(Devices,Arrows)<0;

        int SoloDevice(int seat)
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
                    candidate.dpad.ReadValue().sqrMagnitude>.01f||candidate.rightStick.ReadValue().sqrMagnitude>.04f||
                    candidate.dpad.left.wasPressedThisFrame)
                    return candidate.deviceId;
            int last=ActiveDevice[seat];
            return last>0 && Pad(last)!=null ? last : selected;
        }

        int mouseDriver=-1, captured=-1;
        SimKart[] players;
        readonly bool[] stickAim=new bool[4];
        Vector2 mouseRate;
        void CaptureMouse(int seat)
        {
            if(captured==seat)return;
            captured=seat;
            mouseRate=Vector2.zero;
            Cursor.lockState=seat<0?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=seat<0;
        }

        // Both local play and room play call this once before polling the seats.
        // The shared pointer follows a keyboard gunner, otherwise the primary keyboard.
        public void ReadMouse(SimKart[] local)
        {
            int owner=Array.IndexOf(Devices,Wasd,0,local.Length);
            if(owner<0)owner=Array.IndexOf(Devices,Arrows,0,local.Length);
            for(int i=0;i<local.Length;i++)if(local[i].Gunner && Devices[i]<0)owner=i;
            if(owner<0 && (local.Length==1 || SharedKeyboard(0)))owner=0;
            players=local;
            if(teamViews && Application.isFocused)
                for(int i=0;i<local.Length;i++)
                    if(!local[i].Running && !local[i].Gunner)
                        LookAround(i,local[i],local.Length==1,owner==i);
            mouseDriver=Application.isFocused?owner:-1;
            var mouse=Mouse.current;
            if(mouse==null || mouseDriver<0 || !local[owner].Running || local[owner].Flying ||
                local[owner].Finished>=0)
            {
                CaptureMouse(-1);
                return;
            }
            var delta=mouse.delta.ReadValue();
            if(delta.sqrMagnitude>1 || mouse.leftButton.wasPressedThisFrame)CaptureMouse(owner);
            if(captured!=owner)return;
            float dt=Mathf.Max(.001f,Time.unscaledDeltaTime);
            mouseRate=Vector2.Lerp(mouseRate,delta/dt,1-Mathf.Exp(-dt*60));
        }

        // A driver's camera is local and independent of the aim sent by
        // the partner. Keep the chosen bearing until the camera key resets it.
        void LookAround(int i,SimKart driver,bool solo,bool ownsMouse)
        {
            int device=solo?SoloDevice(i):Devices[i];
            Vector2 axis=Vector2.zero;
            if(device>0 && Pad(device) is Gamepad pad)
            {
                var stick=pad.rightStick.ReadValue();
                if(stick.sqrMagnitude>.025f)axis=stick;
            }
            if(Keyboard.current is Keyboard kb)
            {
                bool shared=solo||SharedKeyboard(i);
                float KeyAxis(DriveKey key)=>((shared||device==Wasd)&&KeyBindings.Pressed(kb,Wasd,key,false)) ||
                    ((shared||device==Arrows)&&KeyBindings.Pressed(kb,Arrows,key,false)) ? 1 : 0;
                axis+=new Vector2(KeyAxis(DriveKey.LookRight)-KeyAxis(DriveKey.LookLeft),
                    KeyAxis(DriveKey.LookUp)-KeyAxis(DriveKey.LookDown));
            }
            var delta=Vector2.Scale(axis,new Vector2(182,96))*Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(ownsMouse && Mouse.current is Mouse pointer && pointer.middleButton.isPressed)
                delta+=pointer.delta.ReadValue()*.16f;
            if(delta.sqrMagnitude<.00001f)return;
            if(!looking[i])bearing[i]=new Vector2(driver.Heading*Mathf.Rad2Deg,-14);
            looking[i]=true;
            bearing[i].x=Mathf.DeltaAngle(0,bearing[i].x+delta.x);
            bearing[i].y=Mathf.Clamp(bearing[i].y+delta.y,-70,65);
        }

        static float MouseAxis(float speed)
        {
            // Invert the simulation's curved stick response.
            float a=Mathf.Clamp01(Mathf.Abs(speed));
            return Mathf.Sign(speed)*(Mathf.Sqrt(.29f*.29f+2.84f*a)-.29f)/1.42f;
        }

        // The buttons of a pad that mean one thing in a kart and another on foot.
        const ulong West=1ul<<(int)GamepadButton.West, North=1ul<<(int)GamepadButton.North,
            South=1ul<<(int)GamepadButton.South, East=1ul<<(int)GamepadButton.East, Bumper=1ul<<(int)GamepadButton.RightShoulder,
            LeftTrigger=1ul<<(int)GamepadButton.LeftTrigger, RightTrigger=1ul<<(int)GamepadButton.RightTrigger;
        static readonly GamepadButton[] Shared={GamepadButton.West,GamepadButton.North,GamepadButton.South,GamepadButton.East,
            GamepadButton.RightShoulder,GamepadButton.LeftTrigger,GamepadButton.RightTrigger};
        static readonly ulong[] GasButtons={East|West,South|North,RightTrigger}, BrakeButtons={South,East,LeftTrigger};
        // Held since before the driver left the kart. Such a button is no new
        // press, and the kart's gas still means go.
        readonly ulong[] carried=new ulong[4];

        public int Read(int i,bool solo)
        {
            int device=solo?SoloDevice(i):Devices[i];
            ActiveDevice[i]=device;
            bool walk=players!=null && i<players.Length && players[i].Running && !players[i].Flying;
            // An aircraft flies on the kart's gas and brake. The rest is as on
            // foot, plus jump held to climb. Only a gyrocopter has a gun to aim.
            bool fly=walk && players[i].Aloft, feet=walk && !fly;
            bool sights=feet || fly && players[i].Piloting && players[i].AircraftKind==SimAircraft.Gyrocopter;
            if(!walk)stickAim[i]=false;
            int aim=0;
            bool discard=false;
            bool gas=false,brake=false,hold=false,jump=false,item=false,reset=false,zoom=false,board=false;
            // Moves for the feet. In a kart their buttons drive.
            bool slide=false,roll=false;
            float steer=0, lift=0;
            Rear[i]=false;
            if(device>0 && Pad(device) is Gamepad pad)
            {
                float x=pad.leftStick.x.ReadUnprocessedValue();
                float deflection=Mathf.InverseLerp(.085f,.95f,Mathf.Abs(x));
                steer=Mathf.Sign(x)*deflection*(.70f+.30f*deflection);
                if(pad.dpad.left.isPressed)steer=-1;
                if(pad.dpad.right.isPressed)steer=1;
                var paint=Layout==2?pad.buttonEast:pad.leftTrigger;
                var hop=Layout==2?pad.buttonSouth:pad.rightTrigger;
                gas=Layout==2?pad.rightTrigger.isPressed:Layout==1?pad.buttonSouth.isPressed||
                    pad.buttonNorth.isPressed:pad.buttonEast.isPressed||pad.buttonWest.isPressed;
                brake=(Layout==2?pad.leftTrigger:Layout==1?pad.buttonEast:pad.buttonSouth).isPressed||pad.dpad.down.isPressed;
                hold=hop.isPressed||pad.rightShoulder.isPressed;
                jump=hop.wasPressedThisFrame||pad.rightShoulder.wasPressedThisFrame;
                item=paint.isPressed||paint.wasPressedThisFrame||pad.leftShoulder.isPressed||pad.leftShoulder.wasPressedThisFrame;
                Rear[i]=pad.dpad.up.isPressed||(Layout==0?pad.buttonNorth:pad.buttonWest).isPressed;
                zoom=pad.leftStickButton.wasPressedThisFrame||(Layout==2&&pad.buttonNorth.wasPressedThisFrame);
                reset=pad.selectButton.wasPressedThisFrame;
                board=pad.rightStickButton.wasPressedThisFrame;
                ulong down=0, fresh=0;
                foreach(var button in Shared)
                {
                    if(pad[button].isPressed)down|=1ul<<(int)button;
                    if(pad[button].wasPressedThisFrame)fresh|=1ul<<(int)button;
                }
                carried[i]=feet?carried[i]&down&~fresh:down;
                if(walk)
                {
                    var move=pad.leftStick.ReadValue();
                    // The youngest let go in the tumble and press the gas again.
                    // With no hand on a stick that is the way home, not a roll,
                    // a jump or a shot.
                    if(feet && players[i].MustReturn && !stickAim[i] && move.sqrMagnitude<.04f && pad.dpad.ReadValue()==Vector2.zero)
                        carried[i]|=fresh&GasButtons[Layout];
                    ulong go=(fly?down:carried[i])&GasButtons[Layout];
                    ulong taken=fly?GasButtons[Layout]|BrakeButtons[Layout]:carried[i];
                    bool Held(ulong buttons)=>(down&~taken&buttons)!=0;
                    bool Tapped(ulong buttons)=>(fresh&~taken&buttons)!=0;
                    steer=pad.dpad.left.isPressed?-1:pad.dpad.right.isPressed?1:move.x;
                    gas=go!=0 || pad.dpad.up.isPressed;
                    if(fly)
                    {
                        // Vertical stick travel sets height, even in a hover.
                        // A biplane still powers through a turn on the stick alone.
                        lift=move.y;
                        gas|=players[i].AircraftKind==SimAircraft.Biplane && !brake && Mathf.Abs(move.x)>.4f;
                    }
                    else
                    {
                        gas|=move.y>.2f;
                        brake=move.y<-.2f || pad.dpad.down.isPressed;
                    }
                    hold=Held(South|Bumper);
                    jump=Tapped(South|Bumper);
                    slide=Tapped(West);
                    // B paints in the trigger layout, so its brake rolls.
                    roll=Tapped(Layout==2?LeftTrigger:East);
                    // Y is a gas button by letters. There X looks back, as in the kart.
                    Rear[i]=(down&~go&(fly && Layout==1?West:North))!=0;
                    zoom=pad.leftStickButton.wasPressedThisFrame;
                    // The triggers paint. The left bumper throws the held item.
                    ulong shoot=RightTrigger|(Layout==2?East:LeftTrigger);
                    item=Held(shoot)||Tapped(shoot);
                    discard=pad.leftShoulder.wasPressedThisFrame;
                    var stick=pad.rightStick.ReadValue();
                    if(stick.sqrMagnitude>.015f)
                    {
                        stickAim[i]=true;
                        if(captured==i)CaptureMouse(-1);
                    }
                    if(sights && (stickAim[i] || players[i].Gun>0 && !fly))aim=SimRace.PackAim(stick.x,stick.y);
                }
                else discard=pad.dpad.up.isPressed && pad.leftShoulder.wasPressedThisFrame;
            }
            if(Keyboard.current is Keyboard k)
            {
                bool shared=solo||SharedKeyboard(i);
                bool wasd=shared||device==Wasd, arrows=shared||device==Arrows;
                bool Down(DriveKey a,bool edge=false)=>
                    (wasd&&KeyBindings.Pressed(k,Wasd,a,edge)) || (arrows&&KeyBindings.Pressed(k,Arrows,a,edge));
                bool left=Down(DriveKey.Left), right=Down(DriveKey.Right);
                if(left!=right)steer=left?-1:1;
                gas|=Down(DriveKey.Gas);
                brake|=Down(DriveKey.Brake);
                hold|=Down(DriveKey.Jump);
                jump|=Down(DriveKey.Jump,true);
                item|=Down(DriveKey.Paint)||Down(DriveKey.Paint,true);
                discard|=Down(feet?DriveKey.Throw:DriveKey.Drop,true);
                if(arenaControls && !walk && Down(DriveKey.Slide))gas=brake=true;
                if(feet && !players[i].Gunner)
                {
                    // Walking uses the same packed aim on WebGL and desktop.
                    // A centred aim still means A/D are lateral movement.
                    int horizontal=(Down(DriveKey.LookRight)?1:0)-(Down(DriveKey.LookLeft)?1:0);
                    int vertical=(Down(DriveKey.LookUp)?1:0)-(Down(DriveKey.LookDown)?1:0);
                    if(horizontal!=0 || vertical!=0 || (arenaControls && aim==0))
                        aim=SimRace.PackAim(horizontal,vertical);
                }
                if(walk)
                {
                    slide|=Down(DriveKey.Slide,true);
                    roll|=Down(DriveKey.Roll,true);
                }
                reset|=Down(DriveKey.Reset,true);
                board|=Down(DriveKey.Board,true);
                zoom|=Down(DriveKey.Zoom,true);
                Rear[i]|=Down(DriveKey.Rear);
            }
            if(mouseDriver==i && Mouse.current is Mouse pointer)
            {
                if(walk && captured==i)
                {
                    if(sights)aim=SimRace.PackAim(MouseAxis(mouseRate.x/1350),MouseAxis(mouseRate.y/820)) | SimRace.MouseAimBit;
                    ActiveDevice[i]=Devices[i]==Arrows?Arrows:Wasd;
                }
                item|=pointer.leftButton.isPressed||pointer.leftButton.wasPressedThisFrame;
                Rear[i]|=pointer.rightButton.isPressed;
                if(!teamViews || walk)zoom|=pointer.middleButton.wasPressedThisFrame;
            }
            if(zoom && cameraFrame[i]!=Time.frameCount)
            {
                if(looking[i])looking[i]=false;
                else Zoom[i]=(Zoom[i]+1)%3;
                cameraFrame[i]=Time.frameCount;
            }
            int side=steer<-.018f?-1:steer>.018f?1:0;
            int actions=(board?32:0)|(item?64:0)|(reset?128:0);
            // One move at a time on foot, and always the plain jump. Two hops
            // in one network packet must not add up to a slide.
            if(feet)actions|=jump?1:slide?SimRace.SlideInput>>5:roll?SimRace.DodgeInput>>5:0;
            else if(jump)actions|=(side<0?2:side>0?4:1)|(brake?16:0);
            // Apply stick lift after the trick buttons. A diagonal climb
            // must not roll, and stick-down plus Jump must not loop.
            int fineLift=0;
            if(fly)
            {
                aim&=~16; // This half-step of aim pitch belongs to climb.
                if(!hold && !brake && Mathf.Abs(lift)>.22f)
                {
                    hold=lift>0;
                    brake=lift<0;
                    if(Mathf.Abs(lift)<.72f)fineLift=SimRace.FineLiftBit;
                }
            }
            int pressure=side==0?0:Mathf.RoundToInt(Mathf.Clamp01(Mathf.Abs(steer))*255);
            int behind=Rear[i] && (item || discard) ? SimRace.RearThrow : 0;
            return behind|aim|fineLift|(discard?SimRace.DiscardBit:0)|(gas?SimRace.GasBit:0)|(brake?2:0)|(side<0?4:side>0?8:0)|(hold&&!feet?16:0)|
                (actions<<5)|SimRace.PackSteering(pressure,walk,hold&&feet);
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
            foreach(var pad in Gamepad.all) pad.SetMotorSpeeds(0,0);
            Array.Clear(stop,0,stop.Length);
            Array.Clear(motorPad,0,motorPad.Length);
        }
    }
}
