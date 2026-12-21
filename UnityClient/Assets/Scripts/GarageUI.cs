using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        RaceHUD raceHUD;
        void MapBuild(SimTrack track) { raceHUD=new RaceHUD(track,roster,input,race); }
        int pendingChoice=-1, pendingDirection;
        float copyUntil;
        static readonly string[] Modes={"Single race","Grand Prix","Time trial","Host online","Join online"};
        static readonly string[] Titles={"Race","Online","Options","Quit"};
        static readonly string[] Pads={"Positions","Letters","Triggers"};
        static readonly string[] Gas={"B / X","A / Y","RT"};
        static readonly string[] Brake={"A","B","LT"};
        static readonly string[] Drift={"RB / RT","RB / RT","A / RB"};
        static readonly string[] Item={"LT / LB","LT / LB","B / LB"};
        int LaunchButton=>3+count;
        int RowCount()
        {
            switch(page)
            {
                case Page.Title:return 4;
                case Page.Garage:return LaunchButton+1;
                case Page.Settings:return 9;
                case Page.Pause:return 3;
                case Page.Finish:return room==null?2:1;
                default:return 1;
            }
        }
        void Back()
        {
            sound.Tone(1);
            switch(page)
            {
                case Page.Pause: Resume();break;
                case Page.Finish:if(room!=null||NextRound)Repeat();else Leave(Page.Garage);break;
                case Page.Settings: PlayerPrefs.Save();Go(optionsFrom,optionsFrom==Page.Title?2:1);break;
                case Page.Credits:Go(Page.Settings,7);break;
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
            for(int i=0;i<count;i++)if(input.Devices[i]==0){focus=3+i;sound.Tone(0);return;}
            sound.Tone(5);
            if(mode==Mode.Host)Connect(null);
            else if(mode==Mode.Join){cursor=0;Go(Page.Join);}
            else
            {
                Array.Clear(stages,0,stages.Length);
                Array.Copy(picks,selectedKarts,count);
                Go(Page.Drivers);
            }
        }
        void GarageChoice(int dir,bool press)
        {
            if(press&&(focus==0||focus==LaunchButton)){StartFromGarage();return;}
            if(focus==0)
            {
                mode=(Mode)Mod((int)mode+dir,5);
                ChangeSeats(count);
            }
            else if(focus==1)ChangeSeats(1+Mod(count-1+dir,4));
            else if(focus==2)
            {
                if(mode!=Mode.Join)SetClass(CycleClass(dir));
            }
            else if(focus<LaunchButton)input.Swap(focus-3,dir);
        }
        void CopyCode(){GUIUtility.systemCopyBuffer=lobby.code;copyUntil=Time.unscaledTime+2;}
        void Choose(int dir,bool press)
        {
            switch(page)
            {
                case Page.Title:
                    if(!press){focus=Mod(focus+dir,4);return;}
                    if(focus<=1){input.PreferMenuDevice();mode=focus==1?Mode.Host:Mode.Single;ChangeSeats(count);Go(Page.Garage);}
                    else if(focus==2)OpenSettings();
                    else Application.Quit();
                    break;
                case Page.Garage:GarageChoice(dir,press);break;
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
                    else if(focus==4){audioOutput.Cycle(dir);sound.Tone(4);}
                    else if(focus==5)RaceGraphics.Cycle(dir);
                    else if(focus==6)displayOutput.Cycle(dir);
                    else if(press){if(focus==7)Go(Page.Credits);else Back();}
                    break;
                case Page.Pause:
                    if(!press)return;
                    if(focus==0)Resume();else if(focus==1)OpenSettings();else Leave(Page.Garage);
                    break;
                case Page.Finish:
                    if(press){if(room!=null||focus==0)Repeat();else Leave(Page.Garage);}break;
                case Page.Credits:case Page.Failure:case Page.Connecting:if(press)Back();break;
            }
        }
        void JoinKeys()
        {
            var k=Keyboard.current;
            if(input.Accept||pendingChoice==code.Length){Connect(new string(code));return;}
            if(pendingChoice>=0){cursor=pendingChoice;pendingChoice=-1;return;}
            if(k!=null)
            {
                if(k.ctrlKey.isPressed&&k.vKey.wasPressedThisFrame)
                {
                    string paste=GUIUtility.systemCopyBuffer.Trim().ToUpperInvariant();
                    if(paste.Length==code.Length&&Array.TrueForAll(paste.ToCharArray(),c=>Hex.Contains(c)))
                    {paste.CopyTo(0,code,0,code.Length);cursor=code.Length-1;}
                    return;
                }
                if(k.backspaceKey.wasPressedThisFrame){cursor=Math.Max(cursor-1,0);code[cursor]='0';return;}
                foreach(char c in Hex)
                {
                    var key=c>='A'?Key.A+(c-'A'):c=='0'?Key.Digit0:Key.Digit1+(c-'1');
                    if(!k[key].wasPressedThisFrame)continue;
                    code[cursor]=c;cursor=Math.Min(code.Length-1,cursor+1);sound.Tone(2);return;
                }
            }
            cursor=Mod(cursor+input.X,code.Length);
            if(input.Y!=0)code[cursor]=Hex[Mod(Hex.IndexOf(code[cursor])-input.Y,16)];
        }

        Texture2D skyPicture,logo,atlas,finales,cosmo,tokyo;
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
            LoadSelectionArt();
            logo=Resources.Load<Texture2D>("UI/Logo");
            atlas=Resources.Load<Texture2D>("UI/Atlas");
            tokyo=Resources.Load<Texture2D>("UI/Tokyo");
            cosmo=Resources.Load<Texture2D>("UI/Cosmo");
            finales=Resources.Load<Texture2D>("UI/Finales");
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
            Text(hint,new Rect(left+46,836,530,64),28,Teal,body,TextAnchor.MiddleLeft);
            Text("ENTER / B   SELECT      ESC / A   BACK",new Rect(left+830,835,524,65),22,Foam,block,TextAnchor.MiddleRight);
        }
        static readonly int[] ParadeIds={4,5,0,3,1,2};
        static readonly float[] TitleX={.393f,.67f,.12f,.87f,.276f,.515f};
        static readonly float[] TitleSize={.26f,.28f,.38f,.39f,.43f,.51f};
        static readonly float[] TitleFloor={.60f,.61f,.69f,.71f,.81f,.86f};
        void TitleScreen()
        {
            float w=Math.Min(width,1600),t=Time.unscaledTime;
            float arrival=fromMovie?Age+2:Age;
            for(int i=0;i<6;i++)
            {
                float s=TitleSize[i]*w*.624f;
                float p=1-Mathf.SmoothStep(0,1,(arrival-.11f*i)*1.42f);
                float x=(TitleX[i]-.5f)*w;
                Picture(cars[ParadeIds[i]],width*.5f+x*(1+p*1.75f),TitleFloor[i]*900-s/2+190*p+
                    Mathf.Sin(t*3+i)*3,s*(1-.6f*p));
            }
            float bounce=1-Mathf.Exp(-5*arrival)*Mathf.Cos(9*arrival);
            Picture(logo,width/2,144+Mathf.Sin(t*2)*4-310*(1-bounce),Math.Min(w*.507f,803));
            float start=width/2-515;
            for(int i=0;i<4;i++)
                Bar(i,new Rect(start+i*260,790-(i==focus?7:0),247,69),Titles[i],null,true);
            Text("v"+Application.version,new Rect(width-204,849,176,42),24,Foam,block,TextAnchor.MiddleRight);
            ReplayPrompt();
        }
        void CourseArt(Rect r,int id)
        {
            if(!Drawing)return;
            if(id==SimRace.Tokyo){GUI.DrawTexture(r,tokyo,ScaleMode.ScaleAndCrop);return;}
            if(id>=15)
            {
                int cell=id-15;
                float height=.492f*Mathf.Min(1,1.5f*r.height/r.width);
                float w=.492f*Mathf.Min(1,r.width/(1.5f*r.height));
                GUI.DrawTextureWithTexCoords(r,cosmo,new Rect(.25f+.5f*(cell%2)-w/2,.75f-.5f*(cell/2)-height/2,w,height));
                return;
            }
            if(id>=12)
            {
                // The three new paintings share one atlas, stacked from top to bottom.
                float crop=.326f*Mathf.Min(1,2*r.height/r.width);
                GUI.DrawTextureWithTexCoords(r,finales,new Rect(.001f,(14-id+.5f)/3-crop*.5f,.998f,crop));
                return;
            }
            int category=roster.Courses[id].Cup;
            int row=Array.IndexOf(roster.Cups[category].Tracks,id);
            float h=.248f*Mathf.Min(1,2*r.height/r.width);
            GUI.DrawTextureWithTexCoords(r,atlas,new Rect(category/3f+.001f,(3-row)/4f+.125f-h/2,.3313f,h));
        }
        void CodeEntry()
        {
            Banner("Join a race");
            float x=width/2;
            Box(new Rect(x-500,228,1000,438),Panel,30);
            Text("Room code",new Rect(x-380,259,760,77),56,Foam);
            for(int i=0;i<code.Length;i++)
            {
                Rect r=new Rect(x-code.Length*69+6+i*138,360,126,133);
                Box(r,cursor==i?Sun:Tile,12);
                Text(code[i].ToString(),r,72,cursor==i?Ink:Foam,block);Hit(i,r);
            }
            Bar(code.Length,new Rect(x-210,547,420,78),"Join lobby",null,true);
            Footer("Type or paste a code     /     D-pad to change digits");
        }
        void Options()
        {
            Banner("Options");
            float x=left+55;
            string[] labels={"Music","Effects","Gamepad","Auto gas","Audio out","Graphics","Screen"};
            string[] values={Mathf.RoundToInt(100*sound.Music)+"%",Mathf.RoundToInt(100*sound.Effects)+"%",Pads[input.Layout],autoGas?"Local only":"Off",audioOutput.Label,RaceGraphics.Label,displayOutput.Label};
            for(int i=0;i<labels.Length;i++)Bar(i,new Rect(x,171+i*70,583,59),labels[i],values[i]);
            Bar(7,new Rect(x,661,583,59),"Credits");Bar(8,new Rect(x,731,583,59),"Back");
            string[] actions={"DRIVE","BRAKE","STEER","HOP","USE / DROP","REAR","CAMERA","RESET"};
            string[] keys={"W","S","A / D","Space","F / G","Q","V","R"};
            string[] alt={"Up","Down","Left / Right","Right Shift","Enter / ,","Slash","Period","Backspace"};
            int l=input.Layout;
            string[] pad={Gas[l],Brake[l],"Stick / D-pad",Drift[l],Item[l],RearKey[l],CameraKey[l],"View"};
            x+=634;
            Box(new Rect(x-8,170,684,625),Panel,20);
            for(int j=0;j<4;j++)
            {
                string[] col=j==0?actions:j==1?keys:j==2?alt:pad;
                Text(new[]{"","WASD","Arrows","Xbox"}[j],new Rect(x+166*j,193,166,54),26,Sun,block);
                for(int i=0;i<8;i++)
                    Text(col[i],new Rect(x+166*j,256+53*i,166,53),j==0?21:28,j==0?Frost:Foam,j==0?block:body);
            }
            Text(focus==5?RaceGraphics.Hint:focus==6?displayOutput.Hint:"Hold hop through a turn, then release to boost.",new Rect(x,715,665,49),29,Teal,body);
            Footer(focus==5?"New scenery detail applies next race":focus==6?displayOutput.Name:"Tap hop in midair to trick");
        }
        void Credits()
        {
            Banner("Credits");
            float x=width/2-535;
            Box(new Rect(x,154,1070,646),Panel,23);
            string[] lines={"Sunday Service Kart","Race team   /   The Sunday regulars",
                "Course maps","U.S. Census Bureau TIGER/Line 2024",
                "Voices","Synthesized with Kokoro",
                "Credits and licenses","Full attributions are included in the game folder."};
            for(int i=0;i<lines.Length;i++)
                Text(lines[i],new Rect(x+32,189+(i/2)*137+i%2*53,1006,56),i%2==0?39:28,i%2==0?Sun:Foam,i%2==0?display:body);
            Bar(0,new Rect(x+372,703,326,63),"Back");
            Footer();
        }
        void Results()
        {
            float x=width-550+550*(1-Mathf.SmoothStep(0,1,Age*1.6f));
            bool cup=GrandPrix;
            Box(new Rect(x-15,54,540,785),Panel,24);
            Text(cup?(!NextRound?"Final standings":"Grand Prix  "+(round+1)+"/"+Rounds):"Finish!",new Rect(x,77,505,92),63,Sun);
            if(mode==Mode.Trial)
            {
                Picture(kartIcons[locals[0].Vehicle],x+250,340,376);
                Picture(portraits[picks[0]],x+89,423,128);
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
                Text(roster.Drivers[k.Id].Name,new Rect(x+132,y,181,mine?36:62),32,mine?Teal:Foam,display,TextAnchor.MiddleLeft);
                if(mine)
                {
                    var wallet=wallets[Array.IndexOf(picks,k.Id,0,count)];
                    string coins=wallet.CoinCash>0?"  ($"+wallet.CoinCash+" from coins)":"";
                    Text("+$"+wallet.Prize+coins+"   /   $"+wallet.Cash,new Rect(x+132,y+34,346,26),21,Sun,body,TextAnchor.MiddleLeft);
                }
                string score=cup?(k.Finished<0?"DNF":"#"+k.Place)+"    "+points[k.Id]+" pts":k.Finished<0?(k.CPU?"-":"DNF"):Clock(k.Finished);
                Text(score,new Rect(x+313,y,165,mine?36:62),30,Foam,body,TextAnchor.MiddleRight);
            }
            if(pb!=""&&mode==Mode.Single)Text(pb,new Rect(x,588,504,41),21,Sun,block);
            Bar(0,new Rect(x+24,635,457,76),NextRound?"Next race":room!=null?"Return to room":"Race again",null,true);
            if(room==null)Bar(1,new Rect(x+24,733,457,68),NextRound?"Leave cup":"Garage");
            else Text("ROOM  "+lobby.code+"    /    "+Mathf.CeilToInt(15-Age)+"s",new Rect(x+24,733,457,68),27,Teal,block);
        }
        void Overlay()
        {
            float x=width/2-340;
            Box(new Rect(x-38,160,756,580),Panel,30);
            if(page==Page.Pause)
            {
                Text(room==null?"Pit stop":"Race still live",new Rect(x,202,680,95),69,Sun);
                Text("v"+Application.version,new Rect(x,292,680,34),22,Teal,block);
                Bar(0,new Rect(x,354,680,81),"Resume",null,true);
                Bar(1,new Rect(x,460,680,81),"Options");
                Bar(2,new Rect(x,566,680,81),room==null?"Leave race":"Leave room");
                return;
            }
            if(page==Page.Loading)
            {
                CourseArt(new Rect(x,197,680,340),course);
                var info=roster.Courses[course];
                Text(info.Name,new Rect(x,545,680,84),54,Sun);
                Text(roster.Cups[info.Cup].Name+" Cup   /   "+engineCC+"cc",new Rect(x,642,680,54),32,Foam,body);
                return;
            }
            Text(page==Page.Failure?"Pit lane":connected&&NextRound?"Next race":connected?"Regrouping":"Connecting",new Rect(x,244,680,110),65,Sun);
            Text(page==Page.Failure?error:connected&&NextRound?"Waiting for the other racers":connected?"Returning to the room":"Opening a room"+new string('.',1+(int)(Age*3)%3),
                new Rect(x,385,680,90),31,Foam,body);
            if(connected)Text("ROOM  "+lobby.code,new Rect(x,555,680,77),33,Teal,block);
            else Bar(0,new Rect(x+110,555,460,77),page==Page.Failure?"Back":"Cancel");
        }
        void OnGUI()
        {
            if(!Drawing&&Event.current.type!=EventType.MouseDown)return;
            if(Drawing)race?.Present();
            float unit=Screen.height/900f;
            width=Screen.width/unit;
            if(page==Page.Paddock)
            {
                if(Drawing) DrawPaddock();
                return;
            }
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
            if(page==Page.Tour){TourOverlay();return;}
            if(page==Page.Opening){OpeningScreen(full);return;}
            if(helpOpen){HelpScreen(full);return;}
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
                case Page.Drivers:case Page.Karts:case Page.Ready:case Page.Courses:SelectionScreen();break;
                case Page.Settings:Options();break;
                case Page.Credits:Credits();break;
                case Page.Finish:Results();break;
                default:Overlay();break;
            }
            if(AllowsHelp)HelpPrompt();
        }
    }
}
