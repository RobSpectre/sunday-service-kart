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
        readonly Texture2D[] standingDrivers = new Texture2D[SimRace.DriverCount], liveryIcons = new Texture2D[SimRace.DriverCount];
        // Keep stable IDs for artwork. Put the costume drivers in the first row of controls.
        static readonly int[] lineup={6,7,8,9,10,11,0,1,2,3,4,5};
        static readonly int[] starterKarts={0,1,2,3,4,5,5,1,3,2,4,0};
        // Four featured choices, then the rest of the garage. Only the
        // display order changes. Saves and network packets use vehicle IDs.
        static readonly int[][] garageOrder=BuildGarageOrder();
        static int[][] BuildGarageOrder()
        {
            int[][] picks={
                new[]{14,15,22}, new[]{13,18,17}, new[]{9,20,8},
                new[]{8,12,5}, new[]{6,12,9}, new[]{22,23,24},
                new[]{20,12,18}, new[]{6,4,17}, new[]{16,15,13},
                new[]{21,10,19}, new[]{11,7,23}, new[]{22,14,1}
            };
            for(int i=0;i<picks.Length;i++)
            {
                var order=new int[SimRace.VehicleCount];
                order[0]=starterKarts[i];
                Array.Copy(picks[i],0,order,1,3);
                int slot=4;
                for(int kart=0;kart<order.Length;kart++)
                    if(Array.IndexOf(order,kart,0,4)<0)order[slot++]=kart;
                picks[i]=order;
            }
            return picks;
        }
        const int DriverColumns=6;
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
        static readonly string[] chapters={"DRIVER","KART","ENGINE","COURSE"};
        const int NextButton=80, BackButton=81, FirstEngine=83;
        bool Selecting=>page==Page.Drivers||page==Page.Karts||page==Page.Engine||page==Page.Courses;
        string RecordKey(int id)=>"paintball-race-"+SimRace.Laps+"-"+engineCC+"-"+id+(partyEnabled?"-"+BuildCode:"");
        void LoadSelectionArt()
        {
            for(int i=0;i<kartIcons.Length;i++)kartIcons[i]=Resources.Load<Texture2D>("UI/Kart"+i);
            for(int i=0;i<liveryIcons.Length;i++)
                if(KartArt.OwnLivery(i,starterKarts[i]))liveryIcons[i]=Resources.Load<Texture2D>("UI/Livery"+i);
            for(int i=0;i<standingDrivers.Length;i++)standingDrivers[i]=Resources.Load<Texture2D>("UI/Build"+i);
        }

        Texture2D KartIcon(int driver,int kart) =>
            KartArt.OwnLivery(driver,kart) && liveryIcons[driver] ? liveryIcons[driver] : kartIcons[kart];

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

        // A joining device learns its global seat numbers in the lobby.
        bool RearSeat(int i)=>Paired && (i&1)!=0 && CanPickClass;

        void SelectionPage()
        {
            bool drivers=true,karts=true;
            for(int i=0;i<count;i++)
            {
                drivers &= stages[i]>0;
                if(RearSeat(i)) selectedKarts[i]=selectedKarts[i-1];
                else karts &= stages[i]==2;
            }
            if(CanPickClass && drivers && ArenaGame && (match==MatchMode.Battle || karts)){Go(Page.Courses);return;}
            var next=!drivers?Page.Drivers:!karts?Page.Karts:Page.Engine;
            if(next==Page.Engine && !CanPickClass){Connect();return;}
            if(page==next)return;
            Go(next);
        }

        void Pick(int i,string action,int step,int dir=0)
        {
            sound.Tone(action=="confirm"?4:1);
            if(action=="unlock")stages[i]=step;
            else if(action=="confirm")stages[i]=step+1;
            else if(action=="kart")selectedKarts[i]=dir;
            else if(step==1)
            {
                var order=garageOrder[picks[i]];
                selectedKarts[i]=order[Mod(Array.IndexOf(order,selectedKarts[i])+dir,order.Length)];
            }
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
                sound.Tone(1);
                if(ArenaGame)
                {
                    bool foot=match==MatchMode.Battle;
                    stages[0]=foot?0:1;
                    Go(foot?Page.Drivers:Page.Karts);
                }
                else Go(Page.Engine);
                return;
            }
            if(page==Page.Engine)
            {
                // Leave the other split seats locked. They can reopen their own cards.
                int seat=turnSetup?count-1:RearSeat(i)?i-1:i;
                stages[seat]=1;
                sound.Tone(1);Go(Page.Karts,seat);
                return;
            }
            if(turnSetup)
            {
                sound.Tone(1);
                if(focus==0)Go(Page.Garage,LaunchButton);
                else stages[--focus]=1;
                return;
            }
            int step=page==Page.Karts?1:0;
            if(stages[i]>step)Pick(i,"unlock",step);
            else if(step==1)Pick(i,"unlock",0);
            else if(ChoosingRoom && !CanPickClass)CancelRoom();
            else Go(CanPickClass?Page.Match:Page.Online,circuit?MatchNames.Length:CanPickClass?(int)match:1);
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
            if(click==BackButton || k?.escapeKey.wasPressedThisFrame==true){SelectionBack(0);return;}
            if(page==Page.Engine)
            {
                if(input.Back){SelectionBack(0);return;}
                int move=input.X!=0?input.X:input.Y;
                if(k?.gKey.wasPressedThisFrame==true)move=1;
                foreach(var pad in Gamepad.all)if(pad.buttonNorth.wasPressedThisFrame)move=1;
                int next=click>=FirstEngine && click<FirstEngine+Classes.Length
                    ?click-FirstEngine:Mod(focus+move,Classes.Length);
                if(next!=focus){focus=next;sound.Tone(1);}
                if(input.Accept || click==NextButton)
                {
                    SetClass(Classes[focus]);
                    sound.Tone(4);
                    if(circuit)course=roster.Cups[Cup].Tracks[0];
                    Go(Page.Courses);
                }
                return;
            }
            if(page==Page.Courses)
            {
                if(input.Back){SelectionBack(0);return;}
                if(ArenaGame)
                {
                    int nextArena=click>=10 && click<14?click-10:Mod(arena+input.X+input.Y,SimArena.Names.Length);
                    if(arena!=nextArena){arena=nextArena;sound.Tone(1);}
                    if(input.Accept||click==NextButton){if(online)Connect();else Load();}
                    return;
                }
                if(click==86 || TourPressed()){OpenTour(course>=15?course:15);return;}
                int c=Cup, index=Array.IndexOf(roster.Cups[c].Tracks,course);
                c=Mod(c+input.X,roster.Cups.Length);
                var tracks=roster.Cups[c].Tracks;
                int next=click>=10&&click<10+roster.Courses.Length?click-10:tracks[Mod(index+input.Y,tracks.Length)];
                if(circuit)
                    next=roster.Cups[click>=10 && click<10+roster.Courses.Length ? roster.Courses[next].Cup :
                        Mod(c+input.Y,roster.Cups.Length)].Tracks[0];
                if(next!=course){sound.Tone(1);course=next;}
                if(input.Accept||click==NextButton)
                {
                    sound.Tone(5);
                    if(turnSetup)
                    {
                        var group=new int[count];
                        Array.Copy(picks,group,count);
                        StartTurns(group,selectedKarts);
                    }
                    else if(online)Connect();
                    else Load();
                }
                return;
            }
            if(turnSetup){TurnKartInput(click);return;}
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
                if(stages[i]>step||input.Devices[i]==0 || step==1 && RearSeat(i))continue;
                if(ok)Pick(i,"confirm",step);
                else if(step==1 && Math.Abs(dir)==KartColumns)
                {
                    var order=garageOrder[picks[i]];
                    Pick(i,"kart",step,order[OtherKartRow(Array.IndexOf(order,selectedKarts[i]))]);
                }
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
            Bar(LaunchButton,new Rect(x,681,658,89),turnSetup?"Pick karts":"Pick drivers",null,true);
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
            Text(turnSetup?SimRace.Laps+" laps each on the same course.":"For more racers, add pads or choose Take turns.",new Rect(x+20,728,560,39),30,Foam,body);
            Footer("LEFT / RIGHT    Change       SPACE    Continue");
        }

        static readonly string[] engineTips={
            "More time to learn each turn",
            "Faster starts and straights",
            "Top speed and sharper turns"
        };

        void SelectionButton(int id,Rect r,string label,bool primary=false)
        {
            Box(new Rect(r.x,r.y+5,r.width,r.height),Ink,15);
            Box(r,primary?Sun:Tile,15);
            Text(label,r,primary?40:33,primary?Ink:Foam);
            Hit(id,r);
        }

        void Engines()
        {
            int cc=Classes[focus];
            float x=left+40;
            Text("Choose an engine",new Rect(x,128,750,87),62,Foam,display,TextAnchor.MiddleLeft);
            Text(online?"Everyone in the room uses this engine.":count>1?"All players use the same engine.":"Pick the speed that feels right.",
                new Rect(x+750,140,570,69),32,Foam,body,TextAnchor.MiddleRight);
            for(int i=0;i<Classes.Length;i++)
            {
                bool on=focus==i;
                Color tint=i==0?Teal:i==1?Paint(0x73caff):Paint(0xff9f77);
                float cx=x+446*i,y=on?221:230;
                var card=new Rect(cx,y,428,253);
                Box(new Rect(cx,y+7,428,253),Ink,20);
                Box(card,on?Sun:Tile,20);
                Box(new Rect(cx+5,y+5,418,243),on?Paint(0x15336a):Panel,16);
                // The text badge and raised edge also identify the choice without colour.
                Box(new Rect(cx+20,y+18,141,39),on?Sun:Tile,9);
                Text(on?"SELECTED":"0"+(i+1),new Rect(cx+24,y+18,133,39),20,on?Ink:Frost,block);
                for(int b=0;b<3;b++)
                    Box(new Rect(cx+299+b*37,y+45-b*11,29,12+b*11),b<=i?tint:Tile,5);
                Text(Classes[i]+"cc",new Rect(cx+16,y+61,396,84),76,tint);
                Text(ClassName(Classes[i]),new Rect(cx+14,y+141,400,56),45,Foam);
                Text(engineTips[i],new Rect(cx+16,y+196,396,41),27,Frost,body);
                Hit(FirstEngine+i,card);
            }

            // Preview every seat's actual driver and kart before committing one shared class.
            float cell=1338f/count;
            for(int i=0;i<count;i++)
            {
                float px=x+i*cell,w=cell-18;
                int kart=selectedKarts[i],driver=picks[i];
                var stats=KartStats(driver,kart,cc);
                Box(new Rect(px,512,w,183),Panel,17);
                float art=count==1?201:count==2?169:118;
                Picture(KartIcon(driver,kart),px+art*.5f+12,603,art);
                float detail=px+art+24,space=w-art-38;
                string name="P"+(i+1)+"   "+roster.Drivers[driver].Name;
                if(count==1)
                {
                    Text(name,new Rect(detail,544,300,53),38,Teal);
                    Text(vehicleNames[kart],new Rect(detail,598,300,56),33,Foam);
                    detail+=324;space-=324;
                }
                else
                {
                    Text(name,new Rect(detail,524,space,38),27,Teal);
                    Text(vehicleNames[kart],new Rect(detail,560,space,36),25,Foam);
                }
                if(count>2)
                {
                    Text(stats.mph+" mph",new Rect(detail,603,space,40),33,Sun);
                    Text("Launch  "+stats.launch+"/100",new Rect(detail,645,space,33),23,Frost,body);
                    continue;
                }
                float top=count==1?555:600;
                void Stat(int column,string label,string value)
                {
                    float sx=detail+column*space/4;
                    Text(label,new Rect(sx,top,space/4-6,35),count==1?21:16,Frost,block);
                    Text(value,new Rect(sx,top+32,space/4-6,55),count==1?38:28,Sun);
                }
                Stat(0,"SPEED",stats.mph+" mph");
                Stat(1,"LAUNCH",stats.launch+"/100");
                Stat(2,"TURN",stats.turn+"/100");
                Stat(3,"BRAKE",stats.brake+"/100");
            }
            SelectionButton(BackButton,new Rect(x,722,374,81),"<   Back to kart");
            SelectionButton(NextButton,new Rect(x+396,722,924,81),cc+"cc   /   "+(circuit?"Choose cup":"Choose course")+"   >",true);
            Footer("Arrows / stick    Choose     G / Y    Cycle");
        }

        void SelectionScreen()
        {
            int step=page==Page.Drivers?0:page==Page.Karts?1:page==Page.Engine?2:3;
            Box(new Rect(0,0,width,115),Panel);
            Box(new Rect(0,112,width,4),Sun);
            int steps=ArenaGame?(match==MatchMode.Battle?2:3):CanPickClass?chapters.Length:2;
            if(ArenaGame && page==Page.Courses)step=steps-1;
            for(int i=0;i<steps;i++)
            {
                float x=left+38+i*226;
                if(i==step)Box(new Rect(x,26,209,63),Sun,11);
                Text("0"+(i+1)+"   "+(ArenaGame && i==steps-1?"ARENA":chapters[i]),new Rect(x+8,26,193,63),24,i==step?Ink:i<step?Teal:Frost,block);
            }
            string mode=online?"Ready":turnSetup?"Take turns":count>1?"Split screen":"Solo race";
            string summary=match!=MatchMode.Race?MatchNames[(int)match]:!CanPickClass?"Host picks engine and course   /   100cc preview":
                mode+"   /   "+(page==Page.Engine?SimRace.Laps+" laps":engineCC+"cc");
            if(ChoosingRoom)summary="Room  "+lobby.code+"    /    "+(circuit?"Circuit":MatchNames[(int)match]);
            Text(summary,new Rect(left+38+steps*226,24,1322-steps*226,66),32,Teal,display,TextAnchor.MiddleRight);
            if(page==Page.Engine)Engines();
            else if(page==Page.Courses){if(ArenaGame)Arenas();else Courses();}
            else Cards(step);
        }

        string ButtonHint(int i)
        {
            int device=input.Devices[i];
            if(device<=0)return device==Controls.Wasd?"WASD    SPACE":device==Controls.Arrows?"ARROWS    ENTER":"CONNECT PAD";
            return count==1||input.SharedKeyboard(i)?"STICK  B   /   ENTER":"STICK    B";
        }

        // What this driver gets out of this kart in one engine class.
        static (int mph,int launch,int turn,int brake) KartStats(int driver,int kart,int cc)
        {
            var kit=new SimSetup(0);
            var pilot=SimDriver.For(driver);
            int Rating(float v)=>Mathf.RoundToInt(100*Mathf.Clamp01(v));
            return (
                Mathf.RoundToInt(kit.TopSpeed(kart)*SimRace.ClassSpeed(cc)/SimRace.MpsPerMph),
                Rating(SimRace.Accel[kart]*pilot.Launch*SimRace.ClassLaunch(cc)/37),
                Rating(SimRace.Steering[kart]*pilot.Turn*kit.Corner(1,0)*(cc==200?1.18f:1)/25.5f),
                Rating(SimRace.Brakes[kart]*pilot.Brake*(cc==200?1.16f:1)/61f));
        }
        static readonly Color[] ratingTints={Sun,Teal,Paint(0x57baff),Paint(0xd9a066),Paint(0xff956a),Paint(0xc9a5ff)};
        // Six bars from the worst kart to the best, so each kart shows its type at a glance.
        void KartRatings(int kart,float center,float width)
        {
            bool large=count==1;
            float x=center-width/2, gap=large?49:29;
            float name=large?172:width*.34f, score=large?119:71;
            float track=width-name-score, h=large?21:13;
            for(int row=0;row<SimRace.RatingNames.Length;row++)
            {
                float y=(large?396:524)+row*gap;
                float value=SimRace.Rating(kart,row);
                Color tint=ratingTints[row];
                Text(SimRace.RatingNames[row],new Rect(x,y,name-6,gap),large?25:count==2?19:15,Foam,block,TextAnchor.MiddleLeft);
                var bar=new Rect(x+name,y+(gap-h)/2,track,h);
                Box(bar,Tile,h*.5f);
                bar.width*=value;
                Box(bar,tint,h*.5f);
                string rating=row==0?Mathf.RoundToInt(SimRace.Mph[kart]*SimRace.ClassSpeed(CanPickClass?engineCC:100))+" mph":
                    Mathf.RoundToInt(value*10).ToString();
                Text(rating,new Rect(x+width-score,y,score,gap),large?31:21,tint,body,TextAnchor.MiddleRight);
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
                bool waiting=turnSetup && i>focus;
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
                Text(Paired?(RearSeat(i)?"GUNNER":"DRIVER"):turnSetup?p.Name:Controls.Label(input.Devices[i]),new Rect(x+104,159,w-130,50),23,Frost,block,TextAnchor.MiddleRight);
                float picSize=count==1?445:count==2?292:count==3?265:231;
                float cy=count==1?(driver?429:388):driver?352:316;
                if(!driver && RearSeat(i))
                {
                    StandingDriver(id,hero,537+bob,275);
                    Text("Rear gunner",new Rect(x+14,563,w-28,66),46,Sun);
                    Text("Riding with P"+i,new Rect(x+15,646,w-30,61),31,Foam,body);
                    Text("Back to change driver",new Rect(x+15,718,w-30,61),23,Frost,body);
                    continue;
                }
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
                    float size=count==1?98:Math.Min(64,(w-28)/DriverColumns);
                    float top=count==1?336:559;
                    for(int j=0;j<lineup.Length;j++)
                    {
                        int other=lineup[j];
                        float px=caption+(j%DriverColumns-(DriverColumns-1)*.5f)*size,py=top+(j/DriverColumns)*(size+(count==1?43:3));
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
                    var order=garageOrder[id];
                    int position=Array.IndexOf(order,kart);
                    float sy=count==1?335:478;
                    Text((position<4 && count>1?p.Name+"’s picks":SimRace.Tag(kart))+"   /   "+brands[kart],new Rect(caption-captionW/2,sy,captionW,37),count==1?37:24,Teal,body);
                    KartRatings(kart,caption,Math.Min(550,captionW-16));
                    if(count==1)
                    {
                        float pitch=624f/KartColumns;
                        for(int j=0;j<kartIcons.Length;j++)
                        {
                            int row=j/KartColumns, slots=Math.Min(KartColumns,kartIcons.Length-row*KartColumns);
                            float px=hero+(j%KartColumns-(slots-1)*.5f)*pitch,py=608+row*60;
                            var slot=new Rect(px-pitch*.5f+2,py-28,pitch-4,55);
                            int vehicle=order[j];
                            Box(slot,j==position?Sun:j<4?Paint(0x176b77):Tile,9);
                            Picture(KartIcon(id,vehicle),px,py,j==position?pitch:pitch-4);
                            if(!locked)Hit(200+vehicle,slot);
                        }
                        Text(position<4?p.Name+"’s picks    /    "+(position+1)+" OF 4":p.Name+"    /    "+(position+1).ToString("00")+" OF "+kartIcons.Length,
                            new Rect(hero-172,160,344,46),21,Frost,block);
                    }
                }
                if(!locked && !waiting)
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
                bool active=turnSetup && i==focus;
                Box(ready,locked?Teal:active?Sun:waiting?Tile:Paint(0x1465d0),12);
                string label=waiting?"Wait for your turn":locked?(driver?"Locked in":"Ready!"):
                    driver?"Pick driver":turnSetup?"Pick kart":count>1?"Ready up":CanPickClass?"Choose engine   >":"Join room";
                Text(label,new Rect(x+33,715,w-66,61),38,locked||active?Ink:waiting?Frost:Foam);
                if(!waiting)Hit(i,ready);
                Text(active?"ENTER / B    SELECT":locked||waiting?"":ButtonHint(i),new Rect(x+10,779,w-20,34),20,Foam,body);
            }
            Footer(turnSetup?"P"+(focus+1)+"    Pick a kart, then pass the controls":count>1?"Choose with your own controls":"LEFT / RIGHT    Choose      UP / DOWN    Row");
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
            "Glowing pumpkins   /   Candy floats   /   Fall festival",
            "Harbor   /   Hairpin   /   Casino hill", "Forest hills   /   Raidillon climb",
            "Snail corner   /   Lotus grandstand", "Figure eight   /   Ferris wheel",
            "Lakeside   /   Banked climb   /   Sunset"
        };

        void Courses()
        {
            float x=left+39;
            int cup=Cup;
            var track=roster.Courses[course];
            Box(new Rect(x,149,596,649),Panel,17);
            CourseArt(new Rect(x+12,161,572,296),course);
            Box(new Rect(x+12,391,572,66),Paint(0x051532,204));
            Box(new Rect(x+20,169,318,112),Paint(0x051532,204),13);
            for(int n=0;n<SimDares.PerCourse;n++)
                DareLine(course,n,new Rect(x+26,174+n*34,306,33),(courseDares[course]&(1<<n))!=0,false,Foam);
            Text(circuit?roster.Cups[cup].Name:track.Name,new Rect(x+25,391,546,66),48,Foam);
            float best=LapPace.Read(RecordKey(course));
            Text(circuit?roster.Cups[cup].Tracks.Length+" races   /   Starts at "+track.Name:courseDetails[course],new Rect(x+25,469,546,45),29,Frost,body);
            string record=count==1&&!online&&best>0?"   /   BEST  "+Clock(best):"";
            Text(engineCC+"cc   /   "+SimRace.Laps+" LAPS"+record,new Rect(x+20,524,556,41),23,Teal,block);
            if(Paired)Text(match==MatchMode.TeamBattle?"Change vehicle at spawn":"Drive + paint    /    Six teams",new Rect(x+15,580,566,55),32,Sun);
            else if(partyEnabled)
            {
                for(int i=0;i<blocks.Length;i++)Picture(blockIcons[blocks[i]],x+67+i*66,603,66);
                Picture(blockIcons[3],x+469,603,58);
                Text(courseStars[course]+" / 6",new Rect(x+495,574,75,57),25,Sun,block);
            }
            else Text("Classic race   /   Steer and splash!",new Rect(x+15,580,566,55),30,Foam,body);
            SelectionButton(BackButton,new Rect(x+18,666,230,99),"<   Back to engine");
            SelectionButton(NextButton,new Rect(x+262,666,316,99),online?"Ready":turnSetup?"Get ready":"Start race",true);
            x+=614;
            float column=716f/roster.Cups.Length, tile=column-7;
            for(int c=0;c<roster.Cups.Length;c++)
            {
                float dx=x+column*c;
                Box(new Rect(dx,149,tile,649),Panel,14);
                Text(roster.Cups[c].Name,new Rect(dx+7,158,tile-14,50),25,c==cup?Sun:Foam);
                for(int j=0;j<roster.Cups[c].Tracks.Length;j++)
                {
                    int id=roster.Cups[c].Tracks[j];
                    float step=(c==3?510f:582f)/roster.Cups[c].Tracks.Length;
                    float y=210+j*step;
                    bool selected=circuit?c==cup:id==course;
                    Rect r=new Rect(dx+4,y,tile-8,step-6);
                    Box(r,selected?Sun:Tile,9);
                    CourseArt(new Rect(dx+9,y+5,tile-18,step-44),id);
                    DarePips(id,dx+tile-55,y+17,13);
                    Text(roster.Courses[id].Name,new Rect(dx+7,y+step-40,tile-14,33),25,selected?Ink:Foam,body);
                    Hit(10+id,r);
                }
                if(c==3)TourTile(dx,tile-8);
            }
            Footer("MOVE    Pick a course");
        }
    }
}
