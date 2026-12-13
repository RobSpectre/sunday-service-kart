using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        RaceHUD raceHUD;
        void MapBuild(SimTrack track) { raceHUD=new RaceHUD(track,roster); }
        int pendingChoice=-1, pendingDirection;
        float copyUntil;
        static readonly string[] Modes={"Single race","Grand Prix","Time trial","Host online","Join online"};
        static readonly string[] Titles={"Race","Online","Options","Quit"};
        static readonly string[] Pads={"Positions","Letters","Triggers"};
        static readonly string[] Gas={"B / X","A / Y","RT"};
        static readonly string[] Brake={"A","B","LT"};
        static readonly string[] Drift={"RB / RT","RB / RT","A / RB"};
        static readonly string[] Item={"LB / LT","LB / LT","B / LB"};
        int LaunchButton=>2+count*2+(mode==Mode.Join?0:1);
        int RowCount()
        {
            switch(page)
            {
                case Page.Title:return 4;
                case Page.Garage:return LaunchButton+1;
                case Page.Lobby:return count+(lobby.host?4:2);
                case Page.Settings:return 6;
                case Page.Pause:return 3;
                case Page.Finish:return 2;
                default:return 1;
            }
        }
        void Back()
        {
            sound.Tone(1);
            switch(page)
            {
                case Page.Pause: Resume();break;
                case Page.Settings: PlayerPrefs.Save();Go(optionsFrom,optionsFrom==Page.Title?2:1);break;
                case Page.Credits:Go(Page.Settings,4);break;
                case Page.Title:focus=3;break;
                case Page.Garage:Go(Page.Title,mode>=Mode.Host?1:0);break;
                case Page.Join:Go(Page.Garage);break;
                case Page.Failure:if(roster==null)Application.Quit();else Leave(Page.Garage);break;
                default:Leave(Page.Garage);break;
            }
        }
        void ChangeSeats(int seats)
        {
            count=mode==Mode.Trial?1:seats;
            for(int i=1;i<count;i++)
                while(Array.IndexOf(picks,picks[i],0,i)>=0)picks[i]=(picks[i]+1)%6;
            input.Refresh(count);
        }
        void StartFromGarage()
        {
            ChangeSeats(count);
            for(int i=0;i<count;i++)if(input.Devices[i]==0){focus=3+2*i;sound.Tone(0);return;}
            sound.Tone(5);
            if(mode==Mode.Host)Connect(null);
            else if(mode==Mode.Join){cursor=0;Go(Page.Join);}
            else
            {
                if(mode==Mode.Cup)
                {
                    round=0;Array.Clear(points,0,6);
                    course=roster.Cups[Cup].Tracks[0];
                }
                Load();
            }
        }
        void GarageChoice(int dir,bool press)
        {
            if(focus==0)
            {
                mode=(Mode)Mod((int)mode+dir,5);
                ChangeSeats(count);
                if(mode==Mode.Cup)course=roster.Cups[Cup].Tracks[0];
            }
            else if(focus==1)ChangeSeats(1+Mod(count-1+dir,4));
            else if(focus==LaunchButton){if(press)StartFromGarage();}
            else if(focus==2+2*count)course=mode==Mode.Cup?roster.Cups[Mod(Cup+dir,3)].Tracks[0]:NextCourse(dir);
            else
            {
                int seat=(focus-2)/2;
                if(focus%2==1)input.Swap(seat,dir);
                else
                {
                    int next=Mod(picks[seat]+dir,6),other=Array.IndexOf(picks,next);
                    if(other>=0)picks[other]=picks[seat];
                    picks[seat]=next;
                }
            }
        }
        int NextCourse(int dir)=>order[Mod(Array.IndexOf(order,course)+dir,order.Length)];
        void CopyCode(){GUIUtility.systemCopyBuffer=lobby.code;copyUntil=Time.unscaledTime+2;}
        void StartLobby()
        {
            if(lobby.drivers.Length>=2)room.StartRace();else sound.Tone(0);
        }
        void LobbyChoice(int dir,bool press)
        {
            if(focus<count)
            {
                int id=picks[focus];
                for(int i=0;i<5;i++)
                {
                    id=Mod(id+dir,6);
                    if(Array.IndexOf(lobby.drivers,id)<0){room.Driver(focus,id);return;}
                }
            }
            else if(lobby.host&&focus==count)room.Course(NextCourse(dir));
            else if(press)
            {
                if(focus==RowCount()-1)Leave(Page.Garage);
                else if(focus==RowCount()-2)CopyCode();
                else if(lobby.host)StartLobby();
            }
        }
        void Choose(int dir,bool press)
        {
            switch(page)
            {
                case Page.Title:
                    if(!press){focus=Mod(focus+dir,4);return;}
                    if(focus<=1){mode=focus==1?Mode.Host:Mode.Single;ChangeSeats(count);Go(Page.Garage);}
                    else if(focus==2)OpenSettings();
                    else Application.Quit();
                    break;
                case Page.Garage:GarageChoice(dir,press);break;
                case Page.Lobby:LobbyChoice(dir,press);break;
                case Page.Settings:
                    if(focus<=1)
                    {
                        float v=focus==0?sound.Music:sound.Effects;
                        v=Mathf.Clamp01(press&&v>.99f?0:v+dir*.1f);
                        if(focus==0)sound.Music=v;else sound.Effects=v;
                        sound.Apply();
                    }
                    else if(focus==2)
                    {
                        input.Layout=Mod(input.Layout+dir,3);PlayerPrefs.SetInt("gamepad",input.Layout);
                    }
                    else if(focus==3){autoGas=!autoGas;PlayerPrefs.SetInt("autoGas",autoGas?1:0);}
                    else if(press){if(focus==4)Go(Page.Credits);else Back();}
                    break;
                case Page.Pause:
                    if(!press)return;
                    if(focus==0)Resume();else if(focus==1)OpenSettings();else Leave(Page.Garage);
                    break;
                case Page.Finish:
                    if(press){if(focus==0)Repeat();else Leave(Page.Garage);}break;
                case Page.Credits:case Page.Failure:case Page.Connecting:if(press)Back();break;
            }
        }
        void JoinKeys()
        {
            var k=Keyboard.current;
            if(input.Accept||pendingChoice==6){Connect(new string(code));return;}
            if(pendingChoice>=0){cursor=pendingChoice;pendingChoice=-1;return;}
            if(k!=null)
            {
                if(k.ctrlKey.isPressed&&k.vKey.wasPressedThisFrame)
                {
                    string paste=GUIUtility.systemCopyBuffer.Trim().ToUpperInvariant();
                    if(paste.Length==6&&Array.TrueForAll(paste.ToCharArray(),c=>Hex.Contains(c)))
                    {paste.CopyTo(0,code,0,6);cursor=5;}
                    return;
                }
                if(k.backspaceKey.wasPressedThisFrame){cursor=Math.Max(cursor-1,0);code[cursor]='0';return;}
                foreach(char c in Hex)
                {
                    var key=c>='A'?Key.A+(c-'A'):c=='0'?Key.Digit0:Key.Digit1+(c-'1');
                    if(!k[key].wasPressedThisFrame)continue;
                    code[cursor]=c;cursor=Math.Min(5,cursor+1);sound.Tone(2);return;
                }
            }
            cursor=Mod(cursor+input.X,6);
            if(input.Y!=0)code[cursor]=Hex[Mod(Hex.IndexOf(code[cursor])-input.Y,16)];
        }

        Texture2D skyPicture,logo,atlas;
        readonly Texture2D[] cars=new Texture2D[6], portraits=new Texture2D[6];
        GUIStyle display,body,block;
        readonly GUIContent content=new GUIContent();
        static Color Paint(int hex,int alpha=255)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)alpha);
        static readonly Color Ink=Paint(0x0a1633), Foam=Color.white, Sun=Paint(0xffda27), Teal=Paint(0x46efd2),
            Frost=Paint(0xa8cef9), Panel=Paint(0x08193a,236), Tile=Paint(0x17396d,245);
        static GUIStyle FontFace(string name)=>new GUIStyle{
            font=Resources.Load<Font>("UI/"+name),richText=false,wordWrap=false,
            clipping=TextClipping.Overflow,alignment=TextAnchor.MiddleCenter};
        void LoadUI()
        {
            skyPicture=Resources.Load<Texture2D>("UI/Prairie");
            logo=Resources.Load<Texture2D>("UI/Logo");
            atlas=Resources.Load<Texture2D>("UI/Atlas");
            for(int i=0;i<6;i++)
            {
                cars[i]=Resources.Load<Texture2D>("UI/Car"+i);
                portraits[i]=Resources.Load<Texture2D>("UI/Driver"+i);
            }
            display=FontFace("racing-sans-one");body=FontFace("barlow-condensed");block=FontFace("bungee");
        }
        float width,left;
        bool Drawing=>Event.current.type==EventType.Repaint;
        void Box(Rect rect,Color color,float radius=0)
        {
            if(Drawing)GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        void Picture(Texture2D texture,float x,float y,float size)
        {
            if(Drawing&&texture)GUI.DrawTexture(new Rect(x-size/2,y-size/2,size,size),texture,ScaleMode.ScaleToFit);
        }
        void Text(string str,Rect rect,int size,Color color,GUIStyle face=null,TextAnchor align=TextAnchor.MiddleCenter)
        {
            if(!Drawing)return;
            var style=face??display;
            content.text=str;
            style.alignment=align;style.fontSize=size;
            float measure=style.CalcSize(content).x;
            if(measure>rect.width)style.fontSize=Math.Max(8,Mathf.FloorToInt(size*rect.width/measure));
            style.normal.textColor=color;
            GUI.Label(rect,content,style);
        }
        void Hit(int id,Rect r,bool adjust=false)
        {
            var ev=Event.current;
            if(ev.type!=EventType.MouseDown||ev.button!=0||!r.Contains(ev.mousePosition))return;
            pendingChoice=id;
            pendingDirection=adjust?(ev.mousePosition.x<r.center.x?-1:1):0;
            ev.Use();
        }
        void Bar(int id,Rect r,string title,string value=null,bool primary=false)
        {
            bool on=id==focus;
            Hit(id,r,value!=null);
            if(!Drawing)return;
            if(on){r.x-=4;r.width+=8;}
            Box(new Rect(r.x,r.y+4,r.width,r.height),on?Paint(0xe7801a):Ink,11);
            Box(r,on?Sun:primary?Paint(0x126df0):Tile,11);
            Color fg=on?Ink:Foam;
            if(value==null){Text(title,r,Math.Min(39,(int)(r.height*.67f)),fg);return;}
            Text(title,new Rect(r.x+22,r.y,r.width*.33f,r.height),23,on?Ink:Frost,block,TextAnchor.MiddleLeft);
            Text(value,new Rect(r.x+r.width*.37f,r.y,r.width*.55f,r.height),31,fg);
            if(on)
            {
                Text("<",new Rect(r.x+.31f*r.width,r.y,40,r.height),32,Ink);
                Text(">",new Rect(r.xMax-46,r.y,40,r.height),32,Ink);
            }
        }
        void Checkers(float x,float y,int cols=8)
        {
            for(int i=0;i<cols;i++)
                Box(new Rect(x+i*14,y+i%2*14,14,14),i<cols-3?Foam:Sun);
        }
        void Banner(string label,string right="")
        {
            Box(new Rect(0,0,width,121),Panel);
            Box(new Rect(0,118,width,5),Sun);
            Text(label,new Rect(left+44,7,690,99),74,Foam,display,TextAnchor.MiddleLeft);
            Text(right,new Rect(left+739,20,478,81),34,Teal,display,TextAnchor.MiddleRight);
            Checkers(left+1246,44);
        }
        void Footer(string hint="")
        {
            Box(new Rect(0,836,width,64),Panel);
            Text(hint,new Rect(left+46,836,700,64),28,Teal,body,TextAnchor.MiddleLeft);
            Text("ENTER / B   SELECT          ESC / A   BACK",new Rect(left+738,835,620,65),23,Foam,block,TextAnchor.MiddleRight);
        }
        static readonly int[] ParadeIds={4,5,0,3,1,2};
        static readonly float[] TitleX={.393f,.67f,.12f,.87f,.276f,.515f};
        static readonly float[] TitleSize={.26f,.28f,.38f,.39f,.43f,.51f};
        static readonly float[] TitleFloor={.60f,.61f,.69f,.71f,.81f,.86f};
        void TitleScreen()
        {
            float w=Math.Min(width,1600),t=Time.unscaledTime;
            for(int i=0;i<6;i++)
            {
                float s=TitleSize[i]*w*.624f;
                float p=1-Mathf.SmoothStep(0,1,(Age-.11f*i)*1.42f);
                float x=(TitleX[i]-.5f)*w;
                Picture(cars[ParadeIds[i]],width*.5f+x*(1+p*1.75f),TitleFloor[i]*900-s/2+190*p+
                    Mathf.Sin(t*3+i)*3,s*(1-.6f*p));
            }
            float bounce=1-Mathf.Exp(-5*Age)*Mathf.Cos(9*Age);
            Picture(logo,width/2,144+Mathf.Sin(t*2)*4-310*(1-bounce),Math.Min(w*.507f,803));
            float start=width/2-515;
            for(int i=0;i<4;i++)
                Bar(i,new Rect(start+i*260,790-(i==focus?7:0),247,69),Titles[i],null,true);
        }
        void CourseArt(Rect r,int id)
        {
            if(!Drawing)return;
            int category=roster.Courses[id].Cup;
            int row=Array.IndexOf(roster.Cups[category].Tracks,id);
            GUI.DrawTextureWithTexCoords(r,atlas,new Rect(category/3f+.001f,(3-row)/4f+.001f,.3313f,.248f));
        }
        void CourseCard(float x)
        {
            var info=roster.Courses[course];
            Box(new Rect(x,155,620,646),Panel,24);
            CourseArt(new Rect(x+12,167,596,298),course);
            Box(new Rect(x+12,398,596,67),Paint(0x051733,222));
            Text(info.Name,new Rect(x+23,398,574,67),49,Foam);
            Text(roster.Cups[Cup].Name+" Cup",new Rect(x+16,469,588,47),26,Sun,block);
            if(mode==Mode.Cup&&page==Page.Garage)
            {
                for(int i=0;i<4;i++)
                {
                    int next=roster.Cups[Cup].Tracks[i];
                    int dy=530+i*64;
                    CourseArt(new Rect(x+38,dy,108,54),next);
                    Text((i+1)+"    "+roster.Courses[next].Name,new Rect(x+171,dy,420,54),32,Foam,display,TextAnchor.MiddleLeft);
                }
                return;
            }
            int seat=focus>=2&&focus<2+count*2?(focus-2)/2:0;
            int id=picks[seat];PilotInfo driver=roster.Drivers[id];
            Picture(cars[id],x+153,652+Mathf.Sin(Time.unscaledTime*3)*4,280);
            Text(driver.Name,new Rect(x+310,528,290,66),50,Foam);
            Text(driver.Car,new Rect(x+310,593,290,46),30,Frost,body);
            Text(driver.Trait,new Rect(x+310,647,290,48),31,Teal);
            Text(driver.Mph+" MPH",new Rect(x+310,693,290,54),31,Sun,block);
            if(count==1&&mode<=Mode.Trial)
            {
                float pbTime=PlayerPrefs.GetFloat((mode==Mode.Trial?"trial":"race")+course,0);
                if(pbTime>0)Text("BEST  "+Clock(pbTime),new Rect(x+310,751,290,36),23,Foam,block);
            }
        }
        void Garage()
        {
            Banner("The Garage",Modes[(int)mode]);
            float x=left+52;
            Box(new Rect(x-13,155,656,646),Panel,24);
            Bar(0,new Rect(x,170,630,62),"Race type",Modes[(int)mode]);
            Bar(1,new Rect(x,244,630,62),"Players",count+" local");
            for(int i=0;i<count;i++)
            {
                int y=322+78*i;
                Picture(portraits[picks[i]],x+31,y+34,72);
                Bar(2+2*i,new Rect(x+74,y,321,61),"P"+(i+1),roster.Drivers[picks[i]].Name);
                Hit(3+2*i,new Rect(x+404,y,226,61),true);
                Bar(3+2*i,new Rect(x+404,y,226,61),Controls.Label(input.Devices[i]));
            }
            if(count<3)
            {
                int y=410+77*(count-1);
                for(int i=0;i<6;i++)
                {
                    Rect badge=new Rect(x+5+i*104,y,98,101);
                    Box(badge,Array.IndexOf(picks,i,0,count)>=0?Sun:Tile,12);
                    Picture(portraits[i],badge.center.x,y+50,98);
                }
                if(count<=2)Text(mode==Mode.Trial?"Solo run   /   Beat your best ghost":"Choose a driver and input for each seat",
                    new Rect(x,y+109,630,45),28,Frost,body);
            }
            if(mode!=Mode.Join)Bar(2+count*2,new Rect(x,636,630,62),mode==Mode.Cup?"Cup":"Course",
                mode==Mode.Cup?roster.Cups[Cup].Name:roster.Courses[course].Name);
            Bar(LaunchButton,new Rect(x,713,630,71),mode==Mode.Join?"Enter code":mode==Mode.Host?"Create lobby":"Start engines",null,true);
            CourseCard(left+738);
            Footer("LEFT / RIGHT    Change selection        SPACE    Start");
        }
        void LobbyScreen()
        {
            Banner("Room  "+lobby.code,lobby.host?"Hosting":"Guest");
            float x=left+56;
            Box(new Rect(x-16,154,668,650),Panel,18);
            for(int i=0;i<count;i++)
                Bar(i,new Rect(x,174+i*68,636,56),"P"+(i+1),roster.Drivers[picks[i]].Name);
            if(lobby.host)
            {
                Bar(count,new Rect(x,454,636,57),"Course",roster.Courses[course].Name);
                Bar(count+1,new Rect(x,530,636,71),lobby.drivers.Length>=2?"Start race":"Waiting for racers",null,true);
            }
            else Text("Waiting for the host",new Rect(x,513,636,70),39,Sun);
            Bar(RowCount()-2,new Rect(x,640,636,60),Time.unscaledTime<copyUntil?"Code copied":"Copy room code");
            Bar(RowCount()-1,new Rect(x,717,636,60),"Leave room");
            x=left+735;
            Box(new Rect(x,154,622,650),Panel,18);
            CourseArt(new Rect(x+14,168,594,297),course);
            Text(roster.Courses[course].Name,new Rect(x+10,467,602,65),43,Foam);
            for(int i=0;i<6;i++)
            {
                float dx=x+22+(i%3)*196,dy=547+i/3*120;
                if(i<lobby.drivers.Length)
                {
                    int id=lobby.drivers[i];
                    Picture(portraits[id],dx+92,dy+38,88);
                    Text(roster.Drivers[id].Name,new Rect(dx,dy+77,184,35),27,Array.IndexOf(picks,id,0,count)>=0?Sun:Foam);
                }
                else Text("CPU",new Rect(dx,dy,184,110),27,Frost,block);
            }
            Footer(lobby.drivers.Length+" / 6 racers       C    Copy code");
        }
        void CodeEntry()
        {
            Banner("Join a race");
            float x=width/2;
            Box(new Rect(x-500,228,1000,438),Panel,30);
            Text("Room code",new Rect(x-380,259,760,77),56,Foam);
            for(int i=0;i<6;i++)
            {
                Rect r=new Rect(x-408+i*138,360,126,133);
                Box(r,cursor==i?Sun:Tile,12);
                Text(code[i].ToString(),r,72,cursor==i?Ink:Foam,block);Hit(i,r);
            }
            Bar(6,new Rect(x-210,547,420,78),"Join lobby",null,true);
            Footer("Type or paste a code     /     D-pad to change digits");
        }
        void Options()
        {
            Banner("Options");
            float x=left+55;
            string[] labels={"Music","Effects","Gamepad","Auto gas"};
            string[] values={Mathf.RoundToInt(100*sound.Music)+"%",Mathf.RoundToInt(100*sound.Effects)+"%",Pads[input.Layout],autoGas?"Local only":"Off"};
            for(int i=0;i<4;i++)Bar(i,new Rect(x,195+i*101,583,75),labels[i],values[i]);
            Bar(4,new Rect(x,610,583,70),"Credits");Bar(5,new Rect(x,698,583,70),"Back");
            string[] actions={"DRIVE","BRAKE","STEER","HOP","ITEM","REAR","CAMERA","RESET"};
            string[] keys={"W","S","A / D","Space","F","Q","V","R"};
            string[] alt={"Up","Down","Left / Right","Right Shift","Enter","Slash","Period","Backspace"};
            int l=input.Layout;
            string[] pad={Gas[l],Brake[l],"Stick",Drift[l],Item[l],"D-pad up","RS","View"};
            x+=634;
            Box(new Rect(x-8,170,684,625),Panel,20);
            for(int j=0;j<4;j++)
            {
                string[] col=j==0?actions:j==1?keys:j==2?alt:pad;
                Text(new[]{"","WASD","Arrows","Xbox"}[j],new Rect(x+166*j,193,166,54),26,Sun,block);
                for(int i=0;i<8;i++)
                    Text(col[i],new Rect(x+166*j,256+53*i,166,53),j==0?21:28,j==0?Frost:Foam,j==0?block:body);
            }
            Text("Hold hop through a turn, then release to boost.",new Rect(x,715,665,49),29,Teal,body);
            Footer("Tap hop in midair to trick");
        }
        void Credits()
        {
            Banner("Credits");
            float x=width/2-535;
            Box(new Rect(x,154,1070,646),Panel,23);
            string[] lines={"Kansas   /   Aaron Traffas Band","Real Small Town   /   Red Dirt Farm   /   What’s Wrong with Me   /   Lonely Misses Me",
                "New York   /   Adventure Capitalists","MVP by James Dennis and Rob Spectre   /   Chiptune arrangements   /   CC BY 3.0 US",
                "Title & course arrangements   /   Suno","Synthetic voices by Kokoro   /   Roads derived from U.S. Census Bureau TIGER/Line 2024",
                "Sunday Service Kart","Full licenses and music credits in StreamingAssets/credits.txt"};
            for(int i=0;i<lines.Length;i++)
                Text(lines[i],new Rect(x+32,189+(i/2)*137+i%2*53,1006,56),i%2==0?39:28,i%2==0?Sun:Foam,i%2==0?display:body);
            Bar(0,new Rect(x+372,703,326,63),"Back");
            Footer();
        }
        void Results()
        {
            float x=width-550+550*(1-Mathf.SmoothStep(0,1,Age*1.6f));
            bool cup=mode==Mode.Cup;
            Box(new Rect(x-15,54,540,785),Panel,24);
            Text(cup?(round==3?"Final standings":"Grand Prix  "+(round+1)+"/4"):"Finish!",new Rect(x,77,505,92),63,Sun);
            if(mode==Mode.Trial)
            {
                Picture(cars[picks[0]],x+250,351,432);
                Text(pb+Clock(locals[0].Finished),new Rect(x+22,525,456,67),40,Teal);
            }
            else for(int i=0;i<6;i++)
            {
                var k=cup?Array.Find(sim.Karts,r=>r.Id==ranks[i]):sim.Karts[sim.Order[i]];
                bool mine=Array.IndexOf(picks,k.Id,0,count)>=0;
                float y=179+i*69;
                if(mine)Box(new Rect(x+6,y,495,62),Tile,11);
                Text((i+1).ToString(),new Rect(x,y,64,62),32,Sun,block);
                Picture(portraits[k.Id],x+91,y+31,63);
                Text(roster.Drivers[k.Id].Name,new Rect(x+132,y,181,62),32,mine?Teal:Foam,display,TextAnchor.MiddleLeft);
                string score=cup?"#"+k.Place+"    "+points[k.Id]+" pts":k.Finished<0?(k.CPU?"-":"DNF"):Clock(k.Finished);
                Text(score,new Rect(x+313,y,165,62),30,Foam,body,TextAnchor.MiddleRight);
            }
            if(pb!=""&&mode==Mode.Single)Text(pb,new Rect(x,588,504,41),21,Sun,block);
            Bar(0,new Rect(x+24,635,457,76),room!=null?"Return to room":cup&&round<3?"Next race":"Race again",null,true);
            Bar(1,new Rect(x+24,733,457,68),"Garage");
        }
        void Overlay()
        {
            float x=width/2-340;
            Box(new Rect(x-38,160,756,580),Panel,30);
            if(page==Page.Pause)
            {
                Text(room==null?"Pit stop":"Race still live",new Rect(x,202,680,95),69,Sun);
                Bar(0,new Rect(x,354,680,81),"Resume",null,true);
                Bar(1,new Rect(x,460,680,81),"Options");
                Bar(2,new Rect(x,566,680,81),"Leave race");
                return;
            }
            if(page==Page.Loading)
            {
                CourseArt(new Rect(x,197,680,340),course);
                var info=roster.Courses[course];
                Text(info.Name,new Rect(x,545,680,84),54,Sun);
                Text(info.Title+"   /   "+info.Artist,new Rect(x,642,680,54),32,Foam,body);
                return;
            }
            Text(page==Page.Failure?"Pit lane":connected?"Regrouping":"Connecting",new Rect(x,244,680,110),65,Sun);
            Text(page==Page.Failure?error:connected?"Waiting for the field to return":"Opening a room"+new string('.',1+(int)(Age*3)%3),
                new Rect(x,385,680,90),31,Foam,body);
            Bar(0,new Rect(x+110,555,460,77),page==Page.Failure?"Back":"Cancel");
        }
        void OnGUI()
        {
            if(!Drawing&&Event.current.type!=EventType.MouseDown)return;
            float unit=Screen.height/900f;
            width=Screen.width/unit;
            if(page==Page.Race)
            {
                if(!Drawing)return;
                GUI.matrix=Matrix4x4.Scale(new Vector3(unit,unit,1));
                raceHUD.Draw(sim,locals,input.Rear,room!=null&&!networkStarted,width);
                return;
            }
            if(width<1400){unit=Screen.width/1400f;width=1400;}
            left=(width-1400)/2;
            GUI.matrix=Matrix4x4.TRS(new Vector3(0,(Screen.height-900*unit)/2,0),Quaternion.identity,new Vector3(unit,unit,1));
            Rect full=new Rect(0,(900-Screen.height/unit)/2,width,Screen.height/unit);
            if(page!=Page.Finish)
            {
                if(Drawing&&page!=Page.Pause)GUI.DrawTexture(full,skyPicture,ScaleMode.ScaleAndCrop);
                if(page!=Page.Title)Box(full,Paint(0x052248,160));
            }
            switch(page)
            {
                case Page.Title:TitleScreen();break;
                case Page.Garage:Garage();break;
                case Page.Join:CodeEntry();break;
                case Page.Lobby:LobbyScreen();break;
                case Page.Settings:Options();break;
                case Page.Credits:Credits();break;
                case Page.Finish:Results();break;
                default:Overlay();break;
            }
        }
    }
}
