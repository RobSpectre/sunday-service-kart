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
        // Keep stable IDs for artwork. Put the four costume drivers first in both rows of controls.
        static readonly int[] lineup={6,7,8,9,0,1,2,3,4,5};
        static readonly int[] starterKarts={0,1,2,3,4,5,5,1,3,2};
        const int DriverColumns=5;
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
        const int KartColumns=(SimRace.VehicleCount+1)/2;
        // With an odd field the lower row ends one slot early.
        static int OtherKartRow(int kart) => kart>=KartColumns ? kart-KartColumns :
            Math.Min(kart+KartColumns,SimRace.VehicleCount-1);
        static readonly string[] chapters={"DRIVER","KART","COURSE"};
        bool Selecting=>page==Page.Drivers||page==Page.Karts||page==Page.Courses;
        string RecordKey(int id)=>"paintball-lap-"+engineCC+"-"+id+(partyEnabled?"-"+BuildCode:"");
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
            var next=!drivers?Page.Drivers:!karts?Page.Karts:Page.Courses;
            if(next==Page.Courses && online && joinCode.Length>0){Connect();return;}
            if(page==next)return;
            Go(next);
        }

        void Pick(int i,string action,int step,int dir=0)
        {
            sound.Tone(action=="confirm"?4:1);
            if(action=="unlock")stages[i]=step;
            else if(action=="confirm")stages[i]=step+1;
            else if(action=="kart")selectedKarts[i]=dir;
            else if(step==1)selectedKarts[i]=Mod(selectedKarts[i]+dir,SimRace.VehicleCount);
            else for(int n=1;n<lineup.Length;n++)
            {
                int index=Array.IndexOf(lineup,picks[i]);
                int id=action=="portrait"?dir:lineup[Mod(index+dir*n,lineup.Length)];
                int other=Array.IndexOf(picks,id,0,count);
                if(other>=0 && stages[other]>0)continue;
                if(other>=0)
                {
                    picks[other]=picks[i];
                    selectedKarts[other]=starterKarts[picks[other]];
                }
                picks[i]=id;
                selectedKarts[i]=starterKarts[id];
                break;
            }
            SelectionPage();
        }

        void SelectionBack(int i)
        {
            if(page==Page.Courses)
            {
                if(turnSetup)Go(Page.Garage,LaunchButton);
                else Pick(i,"unlock",1);
                return;
            }
            int step=page==Page.Karts?1:0;
            if(stages[i]>step)Pick(i,"unlock",step);
            else if(step==1)Pick(i,"unlock",0);
            else Go(online?Page.Online:count==1?Page.Title:Page.Garage);
        }

        void SeatInput(int seat,out int dir,out bool confirm,out bool cancel)
        {
            var k=Keyboard.current;
            if(count==1)
            {
                dir=input.X!=0?input.X:input.Y*(page==Page.Drivers?DriverColumns:KartColumns);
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
                confirm=pad.buttonEast.wasPressedThisFrame;
                cancel=pad.buttonSouth.wasPressedThisFrame;
            }
            if(input.SharedKeyboard(seat))
            {
                if(k.leftArrowKey.isPressed||k.aKey.isPressed)dir=-1;
                else if(k.rightArrowKey.isPressed||k.dKey.isPressed)dir=1;
                else if(k.upArrowKey.isPressed||k.wKey.isPressed)dir=-1;
                else if(k.downArrowKey.isPressed||k.sKey.isPressed)dir=1;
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
            if(k?.escapeKey.wasPressedThisFrame==true){SelectionBack(0);return;}
            if(CanPickClass)
            {
                bool shift=k?.gKey.wasPressedThisFrame==true;
                foreach(var pad in Gamepad.all)shift|=pad.buttonNorth.wasPressedThisFrame;
                if(shift || (click>=83 && click<83+Classes.Length))
                {
                    SetClass(shift?CycleClass(1):Classes[click-83]);
                    sound.Tone(1);
                    return;
                }
            }
            if(page==Page.Courses)
            {
                if(input.Back){SelectionBack(0);return;}
                if(click==86 || TourPressed()){OpenTour(course>=15?course:15);return;}
                int c=Cup, index=Array.IndexOf(roster.Cups[c].Tracks,course);
                c=Mod(c+input.X,roster.Cups.Length);
                var tracks=roster.Cups[c].Tracks;
                int next=click>=10&&click<10+roster.Courses.Length?click-10:tracks[Mod(index+input.Y,tracks.Length)];
                if(next!=course){sound.Tone(1);course=next;}
                if(input.Accept||click==80)
                {
                    sound.Tone(5);
                    if(turnSetup)
                    {
                        var group=new int[count];
                        Array.Copy(picks,group,count);
                        StartTurns(group);
                    }
                    else if(online)Connect();
                    else Load();
                }
                return;
            }
            if(click>=100 && click<100+lineup.Length && count==1 && page==Page.Drivers)
            {
                int target=click-100;
                if(target==picks[0])Pick(0,"confirm",0);
                else Pick(0,"portrait",0,target);
                return;
            }
            if(click>=200 && click<200+SimRace.VehicleCount && count==1 && page==Page.Karts)
            {
                Pick(0,"kart",1,click-200);
                return;
            }
            var before=page;
            int step=page==Page.Drivers?0:1;
            for(int i=0;i<count && page==before;i++)
            {
                SeatInput(i,out int dir,out bool ok,out bool back);
                if(click==i){dir=pendingDirection;ok=dir==0;back=ok&&stages[i]>step;}
                if(click==30+i||click==40+i)dir=click==30+i?-1:1;
                if(back){SelectionBack(i);return;}
                if(stages[i]>step||input.Devices[i]==0)continue;
                if(ok)Pick(i,"confirm",step);
                else if(step==1 && Math.Abs(dir)==KartColumns)Pick(i,"kart",step,OtherKartRow(selectedKarts[i]));
                else if(dir!=0)Pick(i,"cycle",step,dir);
            }
        }

        void Garage()
        {
            Banner("Play together",turnSetup?"Take turns":"Split screen");
            float x=left+48;
            Box(new Rect(x-13,155,684,648),Panel,22);
            Bar(0,new Rect(x,170,658,61),"Players",count+" racers");
            Bar(1,new Rect(x,243,658,61),"Mode",turnSetup?"Take turns":"Split screen");
            Text(turnSetup?"DRIVER":"CONTROLS",new Rect(x,313,407,37),21,Teal,block);
            Text("STEERING ASSIST",new Rect(x+427,313,231,37),20,Teal,block);
            for(int i=0;i<count;i++)
            {
                float y=356+i*78;
                string label=turnSetup?roster.Drivers[picks[i]].Name:Controls.Label(input.Devices[i]);
                Bar(2+2*i,new Rect(x,y,407,63),"P"+(i+1),label);
                Bar(3+2*i,new Rect(x+427,y,231,63),AssistLabel(i));
            }
            Bar(LaunchButton,new Rect(x,681,658,89),turnSetup?"Pick course":"Pick drivers",null,true);
            x+=712;
            Box(new Rect(x,155,600,648),Panel,22);
            for(int i=0;i<4;i++)
            {
                float px=x+159+282*(i%2),py=378+255*(i/2);
                if(turnSetup&&i>=count)continue;
                int id=turnSetup?picks[i]:6+i;
                bool pair=turnSetup&&count==2;
                if(pair)py=544;
                StandingDriver(id,px,py,pair?262:Mathf.Min(210,197/SimDriver.For(id).Height));
                if(turnSetup&&pets[id]>=0)Picture(petIcons[pets[id]],px+72,py-48,78);
                Text((turnSetup?"P"+(i+1)+"   ":"")+roster.Drivers[id].Name,new Rect(px-103,py,206,38),29,Sun);
            }
            Text(turnSetup?"Pass one controller or share a keyboard.":"Two can share a keyboard.",new Rect(x+20,685,560,39),30,Foam,body);
            Text(turnSetup?"One full lap each!":"For more racers, add pads or choose Take turns.",new Rect(x+20,728,560,39),30,Foam,body);
            Footer("LEFT / RIGHT    Change       SPACE    Continue");
        }

        void EnginePicker()
        {
            if(!CanPickClass)
            {
                Text("Join room   /   Host chooses the engine",new Rect(left+713,14,645,49),32,Foam);
                Text("Kart preview at 100cc",new Rect(left+713,61,645,37),24,Teal,body);
                return;
            }
            string mode=online?"Create room":turnSetup?"Take turns":count>1?"Split screen":"Solo race";
            Text(mode,new Rect(left+708,18,199,42),29,Foam);
            Text("ENGINE   G / Y",new Rect(left+708,60,199,33),19,Teal,block);
            for(int i=0;i<Classes.Length;i++)
            {
                int cc=Classes[i];
                var slot=new Rect(left+920+i*150,17,140,79);
                bool current=engineCC==cc;
                if(current)Box(new Rect(slot.x-3,slot.y-3,slot.width+6,slot.height+6),Foam,14);
                Box(slot,current?Teal:Tile,12);
                Text(cc+"cc",new Rect(slot.x,slot.y+1,slot.width,44),34,current?Ink:Foam);
                Text(ClassName(cc),new Rect(slot.x,slot.y+41,slot.width,32),21,current?Ink:Frost,block);
                Hit(83+i,slot);
            }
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
            EnginePicker();
            if(page==Page.Courses)Courses();
            else Cards(step);
        }

        string ButtonHint(int i)
        {
            int device=input.Devices[i];
            if(device<=0)return device==Controls.Wasd?"WASD    SPACE":device==Controls.Arrows?"ARROWS    ENTER":"CONNECT PAD";
            return count==1||input.SharedKeyboard(i)?"STICK  B   /   ENTER":"STICK    B";
        }

        // Use the same stock setup and driver modifiers as the race. Scale
        // speed from 157 mph as in the original garage to show small gaps.
        void KartRatings(int driver,int kart,float center,float width)
        {
            bool large=count==1;
            float x=center-width/2, gap=large?67:42;
            var kit=new SimSetup(0);
            var pilot=SimDriver.For(driver);
            // Joiners see stock Sport figures until the room supplies its class.
            int cc=CanPickClass?engineCC:100;
            float mph=kit.TopSpeed(kart)*SimRace.ClassSpeed(cc)/SimRace.MpsPerMph;
            void Row(int index,string label,float value,Color tint)
            {
                float y=(large?400:530)+index*gap;
                float name=large?160:width*.32f;
                float score=large?119:71;
                float track=width-name-score;
                float h=large?21:13;
                value=Mathf.Clamp01(value);
                Text(label,new Rect(x,y,name-6,gap),large?25:19,Foam,block,TextAnchor.MiddleLeft);
                var bar=new Rect(x+name,y+(gap-h)/2,track,h);
                Box(bar,Tile,h*.5f);
                bar.width*=value;
                Box(bar,tint,h*.5f);
                string rating=index==0?Mathf.RoundToInt(mph)+" mph":Mathf.RoundToInt(value*100).ToString();
                Text(rating,new Rect(x+width-score,y,score,gap),large?31:21,tint,body,TextAnchor.MiddleRight);
            }
            // Compare factory launch and full-speed dry steering across all classes.
            Row(0,"SPEED",mph/230f,Sun);
            Row(1,"LAUNCH",SimRace.Accel[kart]*pilot.Launch*SimRace.ClassLaunch(cc)/32.3f,Teal);
            Row(2,"HANDLING",SimRace.Steering[kart]*pilot.Turn*kit.Corner(1,0)*(cc==200?1.18f:1)/22f,Paint(0x57baff));
            Row(3,"BRAKING",SimRace.Brakes[kart]*pilot.Brake*(cc==200?1.16f:1)/61f,Paint(0xff956a));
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
                    if(count==1)
                    {
                        string costume=id>=6?SimDriver.For(id).Name:"Sunday regular";
                        Text(costume,new Rect(hero-303,649,606,48),36,Teal,body);
                    }
                    float size=count==1?118:Math.Min(64,(w-28)/DriverColumns);
                    float top=count==1?336:559;
                    for(int j=0;j<lineup.Length;j++)
                    {
                        int other=lineup[j];
                        float px=caption+(j%DriverColumns-2)*size,py=top+(j/DriverColumns)*(size+(count==1?43:3));
                        Rect panel=new Rect(px-size*.47f,py,size*.94f,size+(count==1?29:0));
                        Box(panel,id==other?Sun:Tile,12);
                        Picture(portraits[other],px,py+size*.5f,size*.99f);
                        if(count==1)
                        {
                            Text(roster.Drivers[other].Name,new Rect(panel.x,py+size-7,panel.width,33),25,id==other?Ink:Foam);
                            Hit(100+other,panel);
                        }
                    }
                }
                else
                {
                    float sy=count==1?335:488;
                    Text(brands[kart],new Rect(caption-captionW/2,sy,captionW,37),count==1?37:24,Teal,body);
                    KartRatings(id,kart,caption,Math.Min(550,captionW-16));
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
            Footer(count>1?"Choose with your own controls":"LEFT / RIGHT    Choose      UP / DOWN    Row");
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
            "Shibuya   /   Tokyo Tower", "Toy castle   /   Balloons   /   Sky coaster",
            "Glowing pumpkins   /   Candy floats   /   Fall festival"
        };

        void Courses()
        {
            float x=left+39;
            int cup=Cup;
            var track=roster.Courses[course];
            Box(new Rect(x,149,596,649),Panel,17);
            CourseArt(new Rect(x+12,161,572,296),course);
            Box(new Rect(x+12,391,572,66),Paint(0x051532,204));
            Text(track.Name,new Rect(x+25,391,546,66),48,Foam);
            float best=LapPace.Read(RecordKey(course));
            Text(courseDetails[course],new Rect(x+25,469,546,45),29,Frost,body);
            Text(engineCC+"cc   /   "+(count==1&&!online&&best>0?"BEST   "+Clock(best):"ONE LAP"),new Rect(x+20,524,556,41),23,Teal,block);
            if(partyEnabled)
            {
                for(int i=0;i<blocks.Length;i++)Picture(blockIcons[blocks[i]],x+67+i*66,603,66);
                Picture(blockIcons[3],x+469,603,58);
                Text(courseStars[course]+" / 6",new Rect(x+495,574,75,57),25,Sun,block);
            }
            else Text("Classic lap   /   Steer and splash!",new Rect(x+15,580,566,55),30,Foam,body);
            var launch=new Rect(x+19,666,558,99);
            Box(launch,Sun,14);
            Text(online?"Create room":turnSetup?"Get ready":"Start race",launch,46,Ink);
            Hit(80,launch);
            x+=614;
            for(int c=0;c<roster.Cups.Length;c++)
            {
                float dx=x+179*c;
                Box(new Rect(dx,149,172,649),Panel,14);
                Text(roster.Cups[c].Name,new Rect(dx+7,158,158,50),25,c==cup?Sun:Foam);
                for(int j=0;j<roster.Cups[c].Tracks.Length;j++)
                {
                    int id=roster.Cups[c].Tracks[j];
                    float step=(c==3?510f:582f)/roster.Cups[c].Tracks.Length;
                    float y=210+j*step;
                    bool selected=id==course;
                    Rect r=new Rect(dx+4,y,164,step-6);
                    Box(r,selected?Sun:Tile,9);
                    CourseArt(new Rect(dx+9,y+5,154,step-44),id);
                    Text(roster.Courses[id].Name,new Rect(dx+8,y+step-40,156,33),22,selected?Ink:Foam);
                    Hit(10+id,r);
                }
                if(c==3)TourTile(dx);
            }
            Footer("MOVE    Pick a course");
        }
    }
}
