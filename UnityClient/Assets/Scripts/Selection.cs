using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // 0 = picking a driver, 1 = driver locked, 2 = kart ready.
        // Identity remains the driver ID even when the whole field picks one kart.
        readonly int[] selectedKarts = new int[4], stages = new int[4];
        readonly float[] nextMove = new float[4];
        readonly int[] lastMove = new int[4];
        readonly Texture2D[] kartIcons = new Texture2D[SimRace.VehicleCount];
        readonly Texture2D[] standingDrivers = new Texture2D[SimRace.DriverCount];
        readonly string[] nicknames={"Traffas","Keegan","Rob","Jess","Brock","Curly"};
        static readonly string[] vehicleNames=new string[SimRace.VehicleCount] {
            "Combine","Outback","E63 AMG","Prius","New Shepard","Pacifica","New Glenn",
            "Explorer Interceptor","Model 3 Plaid","R8","Hoonicorn","Hoonipig","Hoonitron","Airslayer","Family Huckster","BRATAROO",
            "Gymkhana Cossie","S1 · Group B","BRZ","Fairlady Z 300ZX","C8 Z06","Skyline GT-R R34",
            "Funk Wagon","Granada","Delta 88 Brougham"};
        static readonly string[] brands=new string[SimRace.VehicleCount] {
            "Massey Ferguson","Subaru","Mercedes-Benz","Toyota","Blue Origin","Chrysler","Blue Origin",
            "Ford Police","Tesla · Custom","Audi","Ford Mustang","Porsche · Hoonipigasus","Audi","Subaru","Subaru","Subaru",
            "Ford Escort RS Cosworth","Audi Sport quattro","Subaru","1985 Nissan · HZ31 #23","Chevrolet Corvette","Nissan · Silver & blue",
            "1972 Chevrolet G20","1972 Ford","Oldsmobile"};
        static readonly string[] newTraits=new string[SimRace.VehicleCount-7] {
            "All-terrain patrol","Instant torque","V10 precision","Drag specialist",
            "Apex hunter","Electric launch","Rally turn-in","Gravel grip","Dirt specialist",
            "Gravel sprinter","Turbo charge","Quickest turn-in","Rally brakes","Mid-engine grip","Drift specialist",
            "Off-road launch","Agile cornering","High-speed braking"};
        const int KartColumns=(SimRace.VehicleCount+1)/2;
        // With an odd field the lower row ends one slot early.
        static int OtherKartRow(int kart) => kart>=KartColumns ? kart-KartColumns :
            Math.Min(kart+KartColumns,SimRace.VehicleCount-1);
        static readonly string[] chapters={"DRIVER","KART","COURSE"};
        bool Selecting=>page==Page.Drivers||page==Page.Karts||page==Page.Ready||page==Page.Courses;
        int formatFocus = -1; // -1 for the track grid, 0 for Single, 1 for Grand Prix
        bool CanPickCourse=>room==null||lobby.host;
        // Ghosts store absolute heights. Keep previous times and recordings together on disk.
        internal const string CourseRevision = "v12-";
        string RecordKey(int id)=>(mode==Mode.Trial?"trial-":"race-")+CourseRevision+engineCC+"-"+id;
        void LoadSelectionArt()
        {
            for(int i=0;i<kartIcons.Length;i++)kartIcons[i]=Resources.Load<Texture2D>("UI/Kart"+i);
            for(int i=0;i<standingDrivers.Length;i++)standingDrivers[i]=Resources.Load<Texture2D>("UI/Build"+i);
        }

        // Keep the shoes on one baseline at the same scale as the race models.
        // The smaller HUD and multiplayer icons still use the face closeups.
        void StandingDriver(int id,float x,float floor,float size)
        {
            if(!Drawing)return;
            var figure=standingDrivers[id];
            if(!figure){Picture(portraits[id],x,floor-size*.5f,size);return;}
            var profile=SimDriver.For(id);
            float w=size*profile.Width, h=size*profile.Height;
            GUI.DrawTexture(new Rect(x-w*.5f,floor-h,w,h),figure,ScaleMode.StretchToFill);
        }

        void SelectionPage()
        {
            bool drivers=true,karts=true;
            for(int i=0;i<count;i++){drivers &= stages[i]>0;karts &= stages[i]==2;}
            bool field=room==null||(lobby.drivers.Length>1 && Array.TrueForAll(lobby.stages,s=>s==2));
            var next=!drivers?Page.Drivers:!karts?Page.Karts:field?Page.Courses:Page.Ready;
            if(page==next)return;
            formatFocus=-1;
            if(mode==Mode.Cup&&next==Page.Courses)course=roster.Cups[Cup].Tracks[0];
            Go(next);
        }

        void Pick(int i,string action,int step,int dir=0)
        {
            sound.Tone(action=="confirm"?4:1);
            if(room!=null)
            {
                int kart=selectedKarts[i];
                room.Pick(action,i,step,dir,RocketRest>0,kart,step==1?SavedSetup(i,kart).Code:0);
                return;
            }
            if(action=="unlock")stages[i]=step;
            else if(action=="confirm")stages[i]=step+1;
            else if(action=="kart")selectedKarts[i]=dir;
            else if(step==1)selectedKarts[i]=Mod(selectedKarts[i]+dir,SimRace.VehicleCount);
            else for(int n=1;n<6;n++)
            {
                int id=Mod(picks[i]+dir*n,6);
                int other=Array.IndexOf(picks,id,0,count);
                if(other>=0 && stages[other]>0)continue;
                if(other>=0)selectedKarts[other]=picks[other]=picks[i];
                selectedKarts[i]=picks[i]=id;
                break;
            }
            SelectionPage();
        }

        void SelectionBack(int i)
        {
            if(page==Page.Courses||page==Page.Ready){Pick(i,"unlock",1);return;}
            int step=page==Page.Karts?1:0;
            if(stages[i]>step)Pick(i,"unlock",step);
            else if(step==1)Pick(i,"unlock",0);
            else if(room==null)Leave(Page.Garage);
        }

        void SeatInput(int seat,out int dir,out bool confirm,out bool cancel)
        {
            var k=Keyboard.current;
            if(count==1)
            {
                // Portraits are three across. Vertical movement swaps rows on the kart grid.
                dir=input.X!=0?input.X:input.Y*(tuning[seat]?2:page==Page.Drivers?3:KartColumns);
                confirm=input.Accept;cancel=input.Back;return;
            }
            int device=input.Devices[seat];
            confirm=cancel=false;dir=0;
            if(device>0&&Controls.Pad(device) is Gamepad pad)
            {
                Vector2 v=pad.dpad.ReadValue();
                if(v.sqrMagnitude<.2f)v=pad.leftStick.ReadValue();
                float axis=Mathf.Abs(v.x)>Mathf.Abs(v.y)?v.x:-v.y;
                dir=axis>.44f?1:axis<-.44f?-1:0;
                if(tuning[seat]&&Mathf.Abs(v.x)<=Mathf.Abs(v.y))dir*=2;
                confirm=pad.buttonEast.wasPressedThisFrame;
                cancel=pad.buttonSouth.wasPressedThisFrame;
            }
            if(input.SharedKeyboard(seat))
            {
                if(k.leftArrowKey.isPressed||k.aKey.isPressed)dir=-1;
                else if(k.rightArrowKey.isPressed||k.dKey.isPressed)dir=1;
                else if(k.upArrowKey.isPressed||k.wKey.isPressed)dir=tuning[seat]?-2:-1;
                else if(k.downArrowKey.isPressed||k.sKey.isPressed)dir=tuning[seat]?2:1;
                confirm|=k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame;
                cancel|=k.backspaceKey.wasPressedThisFrame||k.qKey.wasPressedThisFrame;
            }
            else if(device<0&&k!=null)
            {
                bool arrows=device==Controls.Arrows;
                dir=(arrows?k.leftArrowKey:k.aKey).isPressed?-1:(arrows?k.rightArrowKey:k.dKey).isPressed?1:0;
                if(dir==0)
                {
                    dir=(arrows?k.upArrowKey:k.wKey).isPressed?-1:(arrows?k.downArrowKey:k.sKey).isPressed?1:0;
                    if(tuning[seat])dir*=2;
                }
                confirm=(arrows?k.enterKey:k.spaceKey).wasPressedThisFrame;
                cancel=(arrows?k.backspaceKey:k.qKey).wasPressedThisFrame;
            }
            bool held=dir==lastMove[seat];
            lastMove[seat]=dir;
            if(held&&Time.unscaledTime<nextMove[seat])dir=0;
            else if(dir!=0)nextMove[seat]=Time.unscaledTime+(held?.15f:.34f);
        }

        void SelectionInput()
        {
            int click=pendingChoice;pendingChoice=-1;
            var k=Keyboard.current;
            if(room!=null&&(click==90||k?.cKey.wasPressedThisFrame==true)){CopyCode();return;}
            if(click==91 || (room!=null && k?.lKey.wasPressedThisFrame==true)){Leave(Page.Garage);return;}
            if(k?.escapeKey.wasPressedThisFrame==true)
            {
                for(int j=0;j<count;j++)if(tuning[j]){ExitSetup(j,false);return;}
                SelectionBack(0);return;
            }
            if(page==Page.Courses)
            {
                // Back belongs to the seat that pressed it, even after everyone readied.
                if(count>1)for(int i=0;i<count;i++)
                {
                    SeatInput(i,out _,out _,out bool back);
                    if(back){SelectionBack(i);return;}
                }
                if(input.Back){SelectionBack(0);return;}
                if(!CanPickCourse)return;
                if(room==null && (click==86 || TourPressed())){OpenTour(course>=15?course:15);return;}
                int c=Cup, index=Array.IndexOf(roster.Cups[c].Tracks,course);
                bool grand=GrandPrix;
                bool shift=k?.gKey.wasPressedThisFrame==true;
                foreach(var pad in Gamepad.all)shift|=pad.buttonNorth.wasPressedThisFrame;
                if(shift || (click>=83 && click<86))
                {
                    SetClass(shift?CycleClass(1):Classes[click-83]);
                    sound.Tone(1);
                    return;
                }
                bool choosing=false;
                if(mode!=Mode.Trial)
                {
                    bool toggle=k?.tabKey.wasPressedThisFrame==true;
                    foreach(var pad in Gamepad.all)toggle|=pad.buttonWest.wasPressedThisFrame;
                    if(click>=0)formatFocus=-1;
                    if(toggle || click==81 || click==82)
                    {
                        grand=toggle?!grand:click==82;
                        choosing=true;
                    }
                    else if(formatFocus>=0)
                    {
                        if(input.X>0){formatFocus=-1;sound.Tone(1);return;}
                        if(input.Y!=0){formatFocus=1-formatFocus;sound.Tone(1);}
                        if(!input.Accept)return;
                        grand=formatFocus==1;
                        choosing=true;
                    }
                    else if(input.X<0 && c==0)
                    {
                        formatFocus=grand?0:1;
                        sound.Tone(1);
                        return;
                    }
                }
                if(choosing)formatFocus=-1;
                else
                {
                    int previousCup=c;
                    c=Mod(c+(grand&&input.X==0?input.Y:input.X),roster.Cups.Length);
                    if(c!=previousCup)index=Math.Min(index,roster.Cups[c].Tracks.Length-1);
                    if(!grand)index=Mod(index+input.Y,roster.Cups[c].Tracks.Length);
                }
                if(click>=10&&click<10+roster.Courses.Length)
                {
                    c=roster.Courses[click-10].Cup;
                    index=Array.IndexOf(roster.Cups[c].Tracks,click-10);
                }
                int next=roster.Cups[c].Tracks[grand?0:index];
                if(next!=course||grand!=GrandPrix)
                {
                    sound.Tone(1);course=next;
                    if(room!=null)room.Course(course,grand,engineCC);
                    else if(mode!=Mode.Trial)mode=grand?Mode.Cup:Mode.Single;
                }
                if(choosing)return; // Confirming a format never launches a race.
                if(input.Accept||click==80)
                {
                    sound.Tone(5);
                    if(room!=null)room.StartRace();
                    else
                    {
                        if(mode==Mode.Cup){round=0;Array.Clear(points,0,points.Length);}
                        Load();
                    }
                }
                return;
            }
            if(click>=100 && click<106 && count==1 && page==Page.Drivers)
            {
                int target=click-100;
                if(target==picks[0])Pick(0,"confirm",0);
                else
                {
                    int delta=Mod(target-picks[0],6);
                    if(room!=null)Pick(0,"portrait",0,target);
                    else Pick(0,"cycle",0,delta);
                }
                return;
            }
            if(click>=200 && click<200+SimRace.VehicleCount && count==1 && page==Page.Karts && !tuning[0])
            {
                Pick(0,"kart",1,click-200);
                return;
            }
            var before=page;
            int step=page==Page.Drivers?0:1;
            for(int i=0;i<count && page==before;i++)
            {
                SeatInput(i,out int dir,out bool ok,out bool back);
                if(step==1&&tuning[i]){AdjustSetup(i,dir,ok,back,click);continue;}
                if(step==1&&stages[i]==1&&(click==60+i||TunePressed(i))){StartSetup(i);continue;}
                if(click==i){dir=pendingDirection;ok=dir==0;back=ok&&stages[i]>step;}
                if(click==30+i||click==40+i)dir=click==30+i?-1:1;
                if(back){SelectionBack(i);return;}
                if(stages[i]>step||input.Devices[i]==0)continue;
                if(ok)Pick(i,"confirm",step);
                else if(step==1 && Math.Abs(dir)==KartColumns)Pick(i,"kart",step,OtherKartRow(selectedKarts[i]));
                else if(Math.Abs(dir)==3)
                {
                    // Online cycle accepts one step. Use the same direct choice as
                    // a mouse click, skipping any remote driver's locked portrait.
                    int target=Mod(picks[i]+dir,6);
                    if(room==null)Pick(i,"cycle",0,3);
                    else for(int offset=0;offset<3;offset++)
                    {
                        int id=target/3*3+(target+offset)%3;
                        int slot=Array.IndexOf(lobby.drivers,id);
                        if(slot>=0&&lobby.stages[slot]!=0)continue;
                        Pick(i,"portrait",0,id);break;
                    }
                }
                else if(dir!=0)Pick(i,"cycle",step,dir);
            }
        }

        void Garage()
        {
            Banner("Race setup",Modes[(int)mode]);
            float x=left+48;
            Box(new Rect(x-13,155,684,648),Panel,22);
            Bar(0,new Rect(x,172,658,61),"Race type",Modes[(int)mode]);
            Bar(1,new Rect(x,245,658,61),"Players",mode==Mode.Trial?"Solo only":count+" local");
            string speed=engineCC==50?"Cruise":engineCC==200?"Expert":"Sport";
            Bar(2,new Rect(x,318,658,61),"Engine",mode==Mode.Join?"Host chooses":engineCC+"cc   /   "+speed);
            for(int i=0;i<count;i++)
                Bar(i+3,new Rect(x,405+i*69,658,59),"Player "+(i+1),Controls.Label(input.Devices[i]));
            Bar(LaunchButton,new Rect(x,698,658,80),mode==Mode.Join?"Enter code":mode==Mode.Host?"Create room":"Pick drivers",null,true);
            x+=712;
            Box(new Rect(x,155,600,648),Panel,22);
            bool online=mode==Mode.Join||mode==Mode.Host;
            if(online)
            {
                for(int i=0;i<6;i++)
                {
                    float px=x+115+185*(i%3),py=307+186*(i/3);
                    Picture(portraits[i],px,py+Mathf.Sin(Time.unscaledTime*3+i)*6,175);
                }
            }
            else
            {
                for(int i=0;i<roster.Cups.Length;i++)
                {
                    float dx=x+18+(i%2)*286,dy=177+(i/2)*214;
                    var cup=roster.Cups[i];
                    CourseArt(new Rect(dx,dy,277,201),cup.Tracks[0]);
                    Box(new Rect(dx,dy+148,277,53),Paint(0x061535,219));
                    Text(cup.Name+" Cup",new Rect(dx+12,dy+148,253,53),30,i==3?Sun:Foam);
                }
            }
            Text(online?"Six seats":mode==Mode.Cup?"Four cups":mode==Mode.Trial?"Beat your ghost":"One race",
                new Rect(x+20,626,560,68),52,Sun);
            Text(online?"Bring up to four players on this screen":mode==Mode.Cup?"Race for points across a whole cup":
                mode==Mode.Trial?"No items, traffic or rocket failures":"Fill the empty seats with CPU drivers",new Rect(x+20,703,560,48),28,Foam,body);
            Footer("LEFT / RIGHT    Change       SPACE    Continue");
        }

        void SelectionScreen()
        {
            int step=page==Page.Drivers?0:page==Page.Courses?2:1;
            Box(new Rect(0,0,width,115),Panel);
            Box(new Rect(0,112,width,4),Sun);
            for(int i=0;i<3;i++)
            {
                float x=left+38+i*226;
                if(i==step)Box(new Rect(x,26,209,63),Sun,11);
                Text("0"+(i+1)+"   "+chapters[i],new Rect(x+8,26,193,63),24,i==step?Ink:i<step?Teal:Frost,block);
            }
            if(room==null)
            {
                Text(engineCC+"cc    /    "+Modes[(int)mode],new Rect(left+726,20,490,78),39,Foam,display,TextAnchor.MiddleRight);
                Checkers(left+1243,44);
            }
            else
            {
                Text(engineCC+"cc",new Rect(left+715,16,127,83),31,Teal);
                Rect codeBox=new Rect(left+852,16,310,83);
                Text(Time.unscaledTime<copyUntil?"Code copied":"ROOM   "+lobby.code,codeBox,35,Sun,block);
                Hit(90,codeBox);
                Rect leave=new Rect(left+1185,29,167,58);
                Box(leave,Tile,9);Text("Leave",leave,30,Foam);Hit(91,leave);
            }
            if(page==Page.Courses)Courses();
            else if(page==Page.Ready)ReadyRoom();
            else Cards(step);
        }

        void ReadyRoom()
        {
            float x=left+102;
            int total=lobby.drivers.Length;
            int ready=Array.FindAll(lobby.stages,s=>s==2).Length;
            Text(total<2?"Waiting for racers":ready+" of "+total+" ready",new Rect(x,136,1196,102),70,Foam);
            for(int i=0;i<6;i++)
            {
                float dx=x+i%3*406,dy=268+i/3*257;
                Box(new Rect(dx,dy,384,236),Panel,16);
                if(i>=total){Text("Open seat",new Rect(dx,dy,384,236),34,Frost);continue;}
                int id=lobby.drivers[i],kart=lobby.vehicles[i],state=lobby.stages[i];
                Picture(portraits[id],dx+81,dy+87,144);
                Picture(kartIcons[kart],dx+254,dy+88,189);
                Text(nicknames[id],new Rect(dx,dy+157,176,60),32,Foam);
                Text(state<0?"ON TRACK":state==2?"READY":state==1?"PICKING KART":"DRIVER",new Rect(dx+177,dy+157,185,60),21,state==2?Teal:Sun,block);
            }
            Footer("C    Copy room code          BACK    Change kart");
        }

        string ButtonHint(int i)
        {
            int device=input.Devices[i];
            if(device<=0)return device==Controls.Wasd?"WASD    SPACE":device==Controls.Arrows?"ARROWS    ENTER":"CONNECT PAD";
            return count==1||input.SharedKeyboard(i)?"STICK  B   /   ENTER":"STICK    B";
        }

        void Meter(string name,float value,float x,float y,float w,Color hue)
        {
            Text(name,new Rect(x,y,94,25),19,Frost,body,TextAnchor.MiddleLeft);
            float per=(w-97)/10;
            for(int i=0;i<10;i++)
            {
                float fill=Mathf.Clamp01(value*10-i);
                var segment=new Rect(x+96+per*i,y+6,per-3,13);
                Box(segment,fill>=1?hue:Tile,3);
                if(fill>0&&fill<1){segment.width*=fill;Box(segment,hue,3);}
            }
        }

        void Cards(int step)
        {
            bool driver=step==0;
            float start=left+38, cell=1340f/count;
            for(int i=0;i<count;i++)
            {
                int id=picks[i],kart=selectedKarts[i];
                bool locked=stages[i]>step;
                var p=roster.Drivers[id];
                float x=start+cell*i,w=cell-16,mid=x+w*.5f;
                Color accent=locked?Teal:Sun;
                float bob=Mathf.Sin(Time.unscaledTime*2.8f+i)*5;
                float hero=count==1?x+322:mid;
                float caption=count==1?x+933:mid;
                float captionW=count==1?568:w-28;
                Box(new Rect(x,147,w,670),locked?Teal:Paint(p.Color),20);
                Box(new Rect(x+4,151,w-8,662),Panel,18);
                Box(new Rect(x+15,161,83,47),Paint(p.Color),9);
                Text("P"+(i+1),new Rect(x+15,161,83,47),27,Foam,block);
                Text(Controls.Label(input.Devices[i]),new Rect(x+104,159,w-130,50),23,Frost,block,TextAnchor.MiddleRight);
                if(!driver&&tuning[i]){TuningCard(i,x,w);continue;}
                float picSize=count==1?445:count==2?292:count==3?265:231;
                float cy=count==1?(driver?429:388):driver?352:316;
                if(!driver)
                {
                    float bx=count==1?hero+183:x+w-63;
                    float by=count==1?cy-136:242;
                    float sz=count==1?110:66;
                    Box(new Rect(bx-sz*.55f,by-sz*.55f,sz*1.1f,sz*1.1f),Paint(p.Color),sz*.55f);
                    Picture(portraits[id],bx,by,sz);
                }
                if(driver)StandingDriver(id,hero,cy+picSize*.485f+bob,picSize*.89f);
                else Preview(i,hero,cy,count==1?359:count==4?185:232);
                float desc=count==1?221:driver?490:412;
                Text(driver?p.Name:vehicleNames[kart],new Rect(caption-captionW/2,desc,captionW,count==1?103:67),
                    count==1?83:51,accent);
                if(driver)
                {
                    var pilot=SimDriver.For(id);
                    string quality=pilot.Inertia>1?"Stronger brakes  /  More stability":"Quick launch  /  Faster steering";
                    if(count==1)
                    {
                        Text(pilot.Name+"   ·   "+quality,new Rect(hero-303,649,606,48),31,Teal,body);
                        for(int j=0;j<6;j++)
                        {
                            float px=caption+(j%3-1)*181,py=413+(j/3)*163;
                            Box(new Rect(px-83,py-74,166,148),id==j?Sun:Tile,16);
                            StandingDriver(j,px,py+72,126);
                            Hit(100+j,new Rect(px-83,py-74,166,148));
                        }
                    }
                    else
                    {
                        Text(pilot.Name+"   /   "+quality,new Rect(x+15,549,w-30,35),23,Teal,body);
                        float slot=Math.Min(80,(w-28)/6);
                        for(int j=0;j<6;j++)
                        {
                            float px=mid+(j-2.5f)*slot;
                            Box(new Rect(px-slot*.46f,585,slot*.92f,slot),id==j?accent:Tile,8);
                            Picture(portraits[j],px,585+slot*.5f,slot*.95f);
                        }
                    }
                }
                else
                {
                    SimSetup kit=SavedSetup(i,kart);
                    float sy=count==1?319:474;
                    string subtitle=brands[kart]+"   /   "+Rated(kart,kit)+" MPH";
                    Text(subtitle,new Rect(caption-captionW/2,sy,captionW,37),count==1?31:24,Foam,body);
                    float barWidth=Math.Min(captionW-8,count==1?460:365);
                    float bx=caption-barWidth/2,by=sy+(count==1?82:37),gap=count==1?42:25;
                    Ratings(id,kart,kit,bx,by,barWidth,gap);
                    string trait=kart==SimRace.NewGlenn?(mode==Mode.Trial?"Heavy lift":"Huge blast radius"):
                        kart==4&&mode!=Mode.Trial?"Risk of explosion":kart>=7?newTraits[kart-7]:roster.Drivers[kart].Trait;
                    Text(trait,
                        new Rect(caption-captionW/2,count==1?539:588,captionW,count==1?64:36),count==1?39:24,kart==4||kart==SimRace.NewGlenn?Sun:Teal);
                    float setupWidth=Math.Min(captionW,468);
                    var button=new Rect(caption-setupWidth/2,631,setupWidth,58);
                    Box(button,locked?Panel:Tile,10);
                    string setting=kit.Code==0?"Setup":"Custom setup";
                    Text(locked?(kit.Code==0?"Factory setup":setting):setting+"     "+TuneKey(i),button,count==1?33:27,locked?Frost:Teal);
                    if(!locked)Hit(60+i,button);
                    if(count==1)
                    {
                        float pitch=624f/KartColumns;
                        for(int j=0;j<kartIcons.Length;j++)
                        {
                            int row=j/KartColumns, slots=Math.Min(KartColumns,kartIcons.Length-row*KartColumns);
                            float px=hero+(j%KartColumns-(slots-1)*.5f)*pitch,py=608+row*60;
                            var slot=new Rect(px-pitch*.5f+2,py-28,pitch-4,55);
                            Box(slot,j==kart?Sun:Tile,9);
                            Picture(kartIcons[j],px,py,j==kart?pitch:pitch-4);
                            if(!locked)Hit(200+j,slot);
                        }
                        Text(p.Name+"    /    "+(kart+1).ToString("00")+" OF "+kartIcons.Length,
                            new Rect(hero-172,160,344,46),21,Frost,block);
                    }
                }
                if(!locked)
                {
                    float gap=count==1?249:w*.5f-36;
                    for(int side=-1;side<=1;side+=2)
                    {
                        Rect arrow=new Rect(hero+side*gap-32,cy-45,64,90);
                        Text(side<0?"<":">",arrow,56,Sun);
                        Hit(side<0?30+i:40+i,arrow);
                    }
                }
                var ready=new Rect(x+15,712,w-30,72);
                Box(ready,locked?Teal:Paint(0x1465d0),12);
                Text(locked?(driver?"Locked in":"Ready!"):(driver?"Pick driver":"Ready up"),
                    new Rect(x+33,715,w-66,61),38,locked?Ink:Foam);
                Hit(i,ready);
                Text(locked?"":ButtonHint(i),new Rect(x+10,779,w-20,34),20,Foam,body);
            }
            Footer(Array.IndexOf(tuning,true)>=0?"UP / DOWN    Select       LEFT / RIGHT    Adjust":room!=null?"C    Copy room code":count>1?"Lock in using your own controls":
                driver?"MOVE    Choose a driver":"LEFT / RIGHT    Kart      UP / DOWN    Row");
        }

        static readonly string[] courseDetails={
            "Farm roads   /   Wheat fields   /   Grain silos", "Red bluffs   /   River crossings",
            "Brick streets   /   Rail district", "After dark   /   Block parties",
            "Prairie straights   /   Rail crossings", "Red Hills   /   Open range",
            "River paths   /   Bridges", "After hours   /   Ghosts",
            "Flight line   /   Assembly halls", "Harbor views   /   Ferry landings",
            "Neon canyons   /   Taxi traffic", "Industrial piers   /   Sunset",
            "Gypsum bluffs   /   Rolling prairie", "Cosmosphere   /   Rocket plaza",
            "Brooklyn Bridge   /   Manhattan Bridge",
            "Thames   /   Tower Bridge", "White nights   /   Palace Square",
            "Charles Bridge   /   Prague Castle", "Civic Center   /   Neon skyline",
            "Shibuya   /   Tokyo Tower"
        };

        void Courses()
        {
            float x=left+39;
            int cup=Cup;
            bool grand=GrandPrix;
            var track=roster.Courses[course];
            Box(new Rect(x,149,596,649),Panel,17);
            CourseArt(new Rect(x+12,161,572,296),course);
            Box(new Rect(x+12,391,572,66),Paint(0x051532,204));
            Text(grand?roster.Cups[cup].Name+" Cup":track.Name,new Rect(x+25,391,546,66),48,Foam);
            Text(grand?Rounds+" RACES":roster.Cups[cup].Name+" Cup",new Rect(x+23,461,550,40),24,Sun,block);
            if(grand)
            {
                for(int i=0;i<Rounds;i++)
                {
                    int id=roster.Cups[cup].Tracks[i];
                    Text((i+1)+"   "+roster.Courses[id].Name,
                        new Rect(x+37+(i%2)*269,500+(i/2)*31,254,31),24,Foam,display,TextAnchor.MiddleLeft);
                }
            }
            else
            {
                float best=PlayerPrefs.GetFloat(RecordKey(course),0);
                Text(courseDetails[course],new Rect(x+25,510,546,45),29,Frost,body);
                if(course==SimRace.Tokyo||mode==Mode.Trial||best>0&&count==1&&room==null)
                    Text(course==SimRace.Tokyo?"DRIFT 60 M TO FINISH":best>0?"BEST   "+Clock(best):"FIRST RUN",new Rect(x+20,554,556,41),23,Teal,block);
            }
            Text(CanPickCourse?"CLASS   G / Y":"ENGINE CLASS",new Rect(x+18,607,170,49),20,Frost,block);
            for(int i=0;i<Classes.Length;i++)
            {
                var slot=new Rect(x+196+i*131,606,124,50);
                bool current=engineCC==Classes[i];
                Box(slot,current?Teal:Tile,10);
                Text(Classes[i]+"cc",slot,29,current?Ink:Foam);
                if(CanPickCourse)Hit(83+i,slot);
            }
            var launch=new Rect(x+19,676,558,99);
            if(mode!=Mode.Trial)
            {
                for(int i=0;i<2;i++)
                {
                    bool active=grand==(i==1), focused=CanPickCourse&&formatFocus==i;
                    var option=new Rect(x+19,672+58*i,269,52);
                    Box(option,focused?Sun:active?Teal:Tile,10);
                    Text((focused?">  ":"")+(i==0?"Single race":"Grand Prix"),option,29,focused||active?Ink:Foam);
                    if(CanPickCourse)Hit(81+i,option);
                }
                launch=new Rect(x+296,672,281,110);
            }
            Box(launch,CanPickCourse&&formatFocus<0?Sun:Tile,14);
            Text(CanPickCourse?(grand?"Start cup":"Start race"):"Host choosing",launch,mode==Mode.Trial?43:32,CanPickCourse&&formatFocus<0?Ink:Foam);
            if(CanPickCourse)Hit(80,launch);
            x+=614;
            for(int c=0;c<roster.Cups.Length;c++)
            {
                float dx=x+179*c;
                Box(new Rect(dx,149,172,649),Panel,14);
                Text(roster.Cups[c].Name,new Rect(dx+7,158,158,50),25,c==cup?Sun:Foam);
                for(int j=0;j<roster.Cups[c].Tracks.Length;j++)
                {
                    int id=roster.Cups[c].Tracks[j];
                    float y=210+j*(c==3?102:116);
                    bool selected=grand?c==cup:id==course;
                    Rect r=new Rect(dx+4,y,164,c==3?98:110);
                    Box(r,selected?(formatFocus<0?Sun:Teal):Tile,9);
                    CourseArt(new Rect(dx+9,y+5,154,c==3?62:70),id);
                    Text(roster.Courses[id].Name,new Rect(dx+8,y+(c==3?65:75),156,33),22,selected?Ink:Foam);
                    if(CanPickCourse)Hit(10+id,r);
                }
                if(c==3 && room==null)TourTile(dx);
            }
            Footer(!CanPickCourse?"BACK    Change kart":mode==Mode.Trial?"LEFT / RIGHT    Cup        UP / DOWN    Course":
                formatFocus>=0?"UP / DOWN    Race type       ENTER / B    Select       RIGHT    Courses":
                "LEFT    Race type       TAB / X    Switch       MOVE    "+(grand?"Pick a cup":"Pick a course")+"       BACK    Change kart");
        }
    }
}
