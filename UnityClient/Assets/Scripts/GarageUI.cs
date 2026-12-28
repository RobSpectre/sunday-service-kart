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
        static readonly string[] Titles={"Play solo","Play together","Clubhouse","Options","Online","Quit"};
        static readonly string[] Pads={"Positions","Letters","Triggers"};
        static readonly string[] Gas={"B / X","A / Y","RT"};
        string GasHint=>"Hold "+KeyBindings.Label(Controls.Wasd,DriveKey.Gas)+", "+KeyBindings.Label(Controls.Arrows,DriveKey.Gas)+" or "+Gas[input.Layout]+" on the controller to drive.";
        static readonly string[] Brake={"A","B","LT"};
        static readonly string[] Drift={"RB / RT","RB / RT","A / RB"};
        static readonly string[] Item={"LT / LB","LT / LB","B / LB"};
        bool turnSetup;
        int LaunchButton=>2+2*count;
        // Resume, one switch per player, options, perhaps a fresh start, leave.
        // Nobody restarts a race that others are in, or takes a turn twice.
        bool CanRestart=>room==null && !TakingTurns;
        int LeaveRow=>CanRestart?count+3:count+2;
        int RowCount()
        {
            switch(page)
            {
                case Page.Title:return Titles.Length;
                case Page.TurnReady:return 3;
                case Page.Match:return MatchNames.Length+(online?2:1);
                case Page.Garage:return LaunchButton+1;
                case Page.Settings:return 11;
                case Page.Pause:return LeaveRow+1;
                case Page.Online:return 4+count;
                case Page.Lobby:return RoomOptions+2;
                case Page.Finish:return TakingTurns||room!=null?2:3;
                default:return 1;
            }
        }
        void Back()
        {
            sound.Tone(1);
            switch(page)
            {
                case Page.Match:if(ChoosingRoom){CancelRoom();break;}Go(online?Page.Online:count==1?Page.Title:Page.Garage);break;
                case Page.Pause: Resume();break;
                case Page.Settings: PlayerPrefs.Save();Go(optionsFrom,optionsFrom==Page.Title?3:optionsFrom==Page.Lobby?RoomOptions:1+count);break;
                case Page.Credits:Go(Page.Settings,9);break;
                case Page.Title:focus=Titles.Length-1;break;
                case Page.Failure:
                    if(roster==null)Application.Quit();
                    else if(rejoin)TryAgain();
                    else Leave(Page.Title);
                    break;
                default:Leave(Page.Title);break;
            }
        }
        void ChangeSeats(int seats)
        {
            count=seats;
            for(int i=1;i<count;i++)
                while(Array.IndexOf(picks,picks[i],0,i)>=0)picks[i]=(picks[i]+1)%lineup.Length;
            input.Refresh(count);
        }
        void StartFromGarage()
        {
            ChangeSeats(count);
            if(!turnSetup)
                for(int i=0;i<count;i++)if(input.Devices[i]==0){Go(Page.Garage,2+2*i);return;}
            sound.Tone(5);
            for(int i=0;i<count;i++)
            {
                // Take turns already chose drivers in the shared garage.
                stages[i]=turnSetup?1:0;
                selectedKarts[i]=starterKarts[picks[i]];
            }
            match=MatchMode.Race;
            Go(turnSetup?Page.Karts:CanPickClass?Page.Match:Page.Drivers);
        }
        void Choose(int dir,bool press)
        {
            // A held direction repeats. Left selects Off, right selects On,
            // and confirming the switch toggles it once.
            void AdjustAssist(int seat)
            {
                if(press || assist[ProfileSeat(seat)]!=(dir>0))ToggleAssist(seat);
            }
            switch(page)
            {
                case Page.Title:
                    if(!press){focus=Mod(focus+dir,Titles.Length);return;}
                    if(focus<=1)
                    {
                        input.PreferMenuDevice();
                        ChangeSeats(focus==1?Math.Max(2,count):1);
                        if(focus==0){turnSetup=false;StartFromGarage();}else Go(Page.Garage);
                    }
                    else if(focus==2)OpenClub();
                    else if(focus==3)OpenSettings();
                    else if(focus==4)OpenOnline();
                    else Application.Quit();
                    break;
                case Page.Match:
                    if(focus==RowCount()-1){playersOnly=!playersOnly;break;}
                    if(press)
                    {
                        circuit=online && focus==MatchNames.Length;
                        match=circuit?MatchMode.Race:(MatchMode)focus;
                        Go(Page.Drivers);
                    }
                    break;
                case Page.Online:case Page.Lobby:RoomChoice(dir,press);break;
                case Page.Connecting:if(press)Leave(Page.Title);break;
                case Page.Garage:
                    if(press&&(focus==0||focus==LaunchButton))StartFromGarage();
                    else if(focus==0)ChangeSeats(2+Mod(count-2+dir,3));
                    else if(focus==1)turnSetup=press ? !turnSetup : dir>0;
                    else if(focus<LaunchButton)
                    {
                        int seat=(focus-2)/2;
                        if(focus%2==1)AdjustAssist(seat);
                        else if(turnSetup)CycleTurnDriver(seat,dir);
                        else input.Swap(seat,dir);
                    }
                    break;
                case Page.TurnReady:
                    if(!press)return;
                    if(focus==0)BeginTurn();
                    else if(focus==1)ToggleAssist(0);
                    else Leave(Page.Title);
                    break;
                case Page.Settings:
                    if(focus==0)
                    {
                        sound.Effects=Mathf.Clamp01(press&&sound.Effects>.99f?0:sound.Effects+dir*.1f);
                        sound.Apply();
                    }
                    else if(focus==1)
                    {
                        input.Layout=Mod(input.Layout+dir,3);PlayerPrefs.SetInt("gamepad",input.Layout);
                    }
                    else if(focus==2){audioOutput.Cycle(dir);sound.Tone(4);}
                    else if(focus==3)RaceGraphics.Cycle(dir);
                    else if(focus==4)displayOutput.Cycle(dir);
                    else if(focus==5)AdjustAssist(0);
                    else if(focus==6)displayOutput.CycleSize(dir);
                    else if(focus==7)
                    {
                        sound.Music=Mathf.Clamp01(press&&sound.Music>.99f?0:sound.Music+dir*.1f);
                        sound.Apply();
                    }
                    else if(press){if(focus==8)OpenKeys();else if(focus==9)Go(Page.Credits);else Back();}
                    break;
                case Page.Pause:
                    if(!press)return;
                    if(focus==0)Resume();
                    else if(focus<=count)ToggleAssist(focus-1);
                    else if(focus==count+1)OpenSettings();
                    else if(focus==LeaveRow)Leave(Page.Title);
                    else Load();
                    break;
                case Page.Finish:
                    if(!press)return;
                    if(room!=null){if(focus==0){if(!Continuous)ReturnToRoom();}else Leave(Page.Title);}
                    else if(focus==0 && TakingTurns)NextTurn();
                    else if(focus==0)Load();
                    else if(focus==1 && !TakingTurns)
                    {
                        if(ArenaGame){arena=Mod(arena+1,SimArena.Names.Length);Load();break;}
                        int cup=Cup;
                        var tracks=roster.Cups[cup].Tracks;
                        int next=Array.IndexOf(tracks,course)+1;
                        course=next<tracks.Length ? tracks[next] : roster.Cups[(cup+1)%roster.Cups.Length].Tracks[0];
                        Load();
                    }
                    else Leave(Page.Title);
                    break;
                case Page.Credits:case Page.Failure:if(press)Back();break;
            }
        }
        Texture2D skyPicture,logo,atlas,finales,cosmo,tokyo,cloudCard,pumpkinCard;
        readonly Texture2D[] grandPrixCards=new Texture2D[5];
        static readonly string[] GrandPrixArt={"Monaco","Spa","Shanghai","Suzuka","Interlagos"};
        readonly Texture2D[] portraits=new Texture2D[SimRace.DriverCount];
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
            cloudCard=Resources.Load<Texture2D>("UI/CloudCarnival");
            pumpkinCard=Resources.Load<Texture2D>("UI/PumpkinParade");
            for(int i=0;i<grandPrixCards.Length;i++)grandPrixCards[i]=Resources.Load<Texture2D>("UI/"+GrandPrixArt[i]);
            for(int i=0;i<turnPrizes.Length;i++)turnPrizes[i]=Resources.Load<Texture2D>("UI/Prize"+i);
            atlas=Resources.Load<Texture2D>("UI/Atlas");
            tokyo=Resources.Load<Texture2D>("UI/Tokyo");
            cosmo=Resources.Load<Texture2D>("UI/Cosmo");
            finales=Resources.Load<Texture2D>("UI/Finales");
            for(int i=0;i<portraits.Length;i++)
                portraits[i]=Resources.Load<Texture2D>("UI/Driver"+i);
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
        void TitleScreen()
        {
            Rays(width/2,150);
            TitleSplats();
            Picture(logo,width/2,145,770*(1+.012f*Mathf.Sin(Time.unscaledTime*1.7f)));
            Box(new Rect(width/2-227,291,454,63),Ink,31);
            Text("PAINTBALL PARTY",new Rect(width/2-205,291,410,63),34,Sun,block);
            for(int i=0;i<4;i++)
            {
                int id=6+i;
                float x=width/2+(i-1.5f)*290;
                float height=316+Mathf.Sin(Time.unscaledTime*2+i)*5;
                Box(new Rect(x-119,642,238,47),Paint(0x07112a,95),24);
                StandingDriver(id,x,675,height);
                if(pets[id]>=0)Picture(petIcons[pets[id]],x+96,597+Mathf.Sin(Age*3+i)*7,125);
                Box(new Rect(x-112,683,224,53),Ink,23);
                Text(roster.Drivers[id].Name,new Rect(x-105,683,210,53),33,Paint(roster.Drivers[id].Color));
            }
            for(int i=0;i<Titles.Length;i++)
                Bar(i,new Rect(left+40+i*222,790-(i==focus?7:0),210,69),Titles[i],null,true);
        }
        void CourseArt(Rect r,int id)
        {
            if(!Drawing)return;
            if(SimRace.GrandPrix(id)){GUI.DrawTexture(r,grandPrixCards[id-SimRace.Monaco],ScaleMode.ScaleAndCrop);return;}
            if(id==SimRace.PumpkinParade){GUI.DrawTexture(r,pumpkinCard,ScaleMode.ScaleAndCrop);return;}
            if(id==SimRace.CloudCarnival){GUI.DrawTexture(r,cloudCard,ScaleMode.ScaleAndCrop);return;}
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
        void Options()
        {
            Banner("Options");
            float x=left+55;
            string[] labels={"Effects","Gamepad","Audio out","Graphics","Screen"};
            string[] values={Mathf.RoundToInt(100*sound.Effects)+"%",Pads[input.Layout],audioOutput.Label,RaceGraphics.Label,displayOutput.Label};
            Rect Row(int i)=>new Rect(x,149+i*61,583,51);
            for(int i=0;i<labels.Length;i++)Bar(i,Row(i),labels[i],values[i]);
            Bar(5,Row(5),(optionsFrom==Page.Pause&&count>1?"P1  ":"")+"Steering assist    "+AssistLabel(0));
            Bar(6,Row(6),"Window",displayOutput.SizeLabel);
            Bar(7,Row(7),"Music",Mathf.RoundToInt(100*sound.Music)+"%");
            Bar(8,Row(8),"Rebind keys");Bar(9,Row(9),"Credits");Bar(10,Row(10),"Back");
            int l=input.Layout;
            string[][] columns={
                new[]{"","Hold gas","Steer","Item / Paint","Brake","Jump"},
                KeyboardSummary(Controls.Wasd),KeyboardSummary(Controls.Arrows),
                new[]{"Xbox",Gas[l],"Stick",Item[l],Brake[l],Drift[l]}};
            x+=634;
            Box(new Rect(x-8,170,684,625),Panel,20);
            Text("Hold the gas to drive!",new Rect(x,207,665,76),41,Sun);
            for(int j=0;j<columns.Length;j++)
                for(int i=0;i<columns[j].Length;i++)
                    Text(columns[j][i],new Rect(x+166*j,314+61*i,166,60),i==0?24:30,i==0?Teal:Foam,i==0?block:body);
            Text(focus==3?RaceGraphics.Hint:focus==4?displayOutput.Hint:focus==5?"Steering assist helps you turn. You control the gas.":
                focus==6?"Try a smaller window for smoother racing.":focus==7?"Press M to mute or restore music.":"Use items in a kart and paint on foot!",new Rect(x,676,665,49),29,Teal,body);
            Footer(focus==3?"New scenery detail applies next race":focus==4?displayOutput.Name:"");
        }
        void Credits()
        {
            Banner("Credits");
            float x=width/2-535;
            Box(new Rect(x,154,1070,646),Panel,23);
            string[] lines={"Sunday Service Kart","Race team   /   The Sunday regulars",
                "Course maps","U.S. Census Bureau TIGER/Line 2024",
                "Paintball Party","Callan   /   Gavin   /   Brian   /   Nolan",
                "Credits and licenses","Full attributions are included in the game folder."};
            for(int i=0;i<lines.Length;i++)
                Text(lines[i],new Rect(x+32,189+(i/2)*137+i%2*53,1006,56),i%2==0?39:28,i%2==0?Sun:Foam,i%2==0?display:body);
            Bar(0,new Rect(x+372,703,326,63),"Back");
            Footer();
        }
        void DrawStandings()
        {
            float x=left+32;
            Box(new Rect(x,40,510,808),Panel,24);
            bool last=onlineRace.round==onlineRace.rounds;
            Text(roster.Cups[Cup].Name,new Rect(x+18,47,474,70),48,Sun);
            Text(last?"Final standings":"Circuit points",new Rect(x+18,117,474,50),31,Teal);
            for(int i=0;i<SimRace.DriverCount;i++)
            {
                if(sim.PlayersOnly && Array.IndexOf(onlineRace.grid,i)<0 && standings[i]==0)continue;
                int row=0;
                for(int j=0;j<standings.Length;j++)
                    if(!sim.PlayersOnly || Array.IndexOf(onlineRace.grid,j)>=0 || standings[j]>0)
                    if(standings[j]>standings[i] || standings[j]==standings[i] && j<i)row++;
                float y=175+row*50;
                if(row==0)Box(new Rect(x+15,y,480,48),Tile,10);
                Text((row+1).ToString(),new Rect(x+20,y,54,48),24,Sun,block);
                Picture(portraits[i],x+106,y+24,44);
                Text(roster.Drivers[i].Name,new Rect(x+145,y,227,48),31,Array.IndexOf(picks,i,0,count)>=0?Teal:Foam,display,TextAnchor.MiddleLeft);
                Text(standings[i].ToString(),new Rect(x+387,y,91,48),29,Sun,block);
            }
            string bonus=onlineRace.lapMs>0?"Fastest lap   +1   /   "+roster.Drivers[onlineRace.fastest].Name+"   "+Clock(onlineRace.lapMs/1000f):"No completed laps";
            Text(bonus,new Rect(x+12,779,486,48),26,Sun,body);
        }

        void Results()
        {
            if(sim.Mode!=MatchMode.Race){MatchResults();return;}
            if(TakingTurns && LastTurn){DrawTurnResults();return;}
            float x=width-600+600*(1-Mathf.SmoothStep(0,1,Age*1.6f));
            Box(new Rect(x-15,40,590,808),Panel,24);
            bool hasStars=sim.Stations.Length>0;
            bool crown=false;
            foreach(var player in locals)if(player.Finished>=0 && player.WonCrown)crown=true;
            if(circuit && standings!=null)DrawStandings();
            Text(circuit?"Round "+onlineRace.round+" / "+onlineRace.rounds:crown?"Crown earned!":Array.Exists(locals,q=>q.Finished>=0 && q.Place==1)?"Winner!":"Great race!",new Rect(x,46,560,72),crown?50:54,Sun);
            float step=Mathf.Min(62,518f/sim.Order.Length), high=step-4;
            for(int i=0;i<sim.Order.Length;i++)
            {
                var k=sim.Karts[sim.Order[i]];
                bool mine=Array.IndexOf(picks,k.Id,0,count)>=0;
                float y=121+i*step,late=Mathf.Clamp01((Age-.18f-i*.045f)*4);
                if(late<=0)continue;
                float shift=(1-late)*(1-late)*180;
                x+=shift;
                if(mine)Box(new Rect(x+6,y,548,high),Tile,11);
                Text((i+1).ToString(),new Rect(x+8,y,52,high),29,i==0?Sun:mine?Teal:Frost,block);
                Picture(portraits[k.Id],x+84,y+high/2,high);
                Text(roster.Drivers[k.Id].Name,new Rect(x+112,y,132,high*.64f),27,mine?Teal:Foam,display,TextAnchor.MiddleLeft);
                Text(sim.IsBot(k)?"BOT":"HUMAN",new Rect(x+112,y+high*.56f,132,high*.44f),16,sim.IsBot(k)?Frost:Teal,block,TextAnchor.MiddleLeft);
                if((mine || onlineRace?.gentleBots==true) && k.Finished>=0)
                {
                    Text(k.PaintTags+(k.PaintTags==1?" tag":" tags"),new Rect(x+246,y,64,high),23,Sun,body);
                    if(hasStars)
                    {
                        Picture(blockIcons[3],x+328,y+high/2,31);
                        Text(k.Stars+"/6",new Rect(x+343,y,36,high),23,Sun,body);
                        Text(k.HighFives+"/3 fives",new Rect(x+383,y,66,high),23,Sun,body);
                    }
                }
                string mark=k.Finished>=0?Clock(k.Finished):
                    (onlineRace?.rows!=null?-1-onlineRace.rows[6*i+1]:Mathf.Clamp(Mathf.FloorToInt(100*k.RaceDistance/sim.RaceLength),0,99))+"% of race";
                bool narrow=(mine || onlineRace?.gentleBots==true) && k.Finished>=0;
                Text(mark,new Rect(x+(narrow?452:396),y,narrow?92:148,high),29,k.Finished>=0?Foam:Frost,body,TextAnchor.MiddleRight);
                x-=shift;
            }
            Text(engineCC+"cc   "+pb+(newStars>0?"   +"+newStars+" club star"+(newStars==1?"":"s"):""),new Rect(x,642,560,38),21,Sun,block);
            if(Continuous)Text(NextRaceLabel(),new Rect(x+24,684,512,70),40,Teal);
            else Bar(0,new Rect(x+24,684,512,70),room!=null?"Back to room":TakingTurns?"Next player":"Race again",null,true);
            if(TakingTurns||room!=null)Bar(1,new Rect(x+24,768,512,62),"Main menu");
            else
            {
                Bar(1,new Rect(x+24,768,302,62),"Next course");
                Bar(2,new Rect(x+340,768,196,62),"Menu");
            }
            if(!circuit)RacePraise();
            if(Proud)Confetti(Age-.5f);
        }

        void Overlay()
        {
            float x=width/2-340;
            Box(new Rect(x-38,160,756,580),Panel,30);
            if(page==Page.Pause)
            {
                Text("Pit stop",new Rect(x,175,680,74),62,Sun);
                string help=input.MissingSeat>0 ? "P"+input.MissingSeat+" pad offline. Reconnect or press Start on a new pad." :
                    room!=null?HostStatus()+" The game keeps going.":ArenaGame?Rules[(int)match]:GasHint;
                Text(help,new Rect(x,244,680,39),26,Teal,body);
                float step=Mathf.Min(81,359f/(LeaveRow+1));
                float y=286+(359-step*(LeaveRow+1))/2;
                Bar(0,new Rect(x,y,680,step-9),"Resume",null,true);
                for(int i=0;i<count;i++)
                    Bar(i+1,new Rect(x,y+step*(i+1),680,step-9),
                        (count>1||TakingTurns?"P"+(ProfileSeat(i)+1)+"   ":"")+"Steering assist    "+AssistLabel(i));
                Bar(count+1,new Rect(x,y+step*(count+1),680,step-9),"Options");
                if(CanRestart)Bar(count+2,new Rect(x,y+step*(count+2),680,step-9),"Start over");
                Bar(LeaveRow,new Rect(x,y+step*LeaveRow,680,step-9),"Leave race");
                return;
            }
            if(page==Page.Loading)
            {
                if(ArenaGame)
                {
                    Plan(arena,x+170,197,340);
                    Text(Venue,new Rect(x,540,680,76),52,Sun);
                    Text(Rules[(int)match],new Rect(x,625,680,60),29,Teal,body);
                    return;
                }
                CourseArt(new Rect(x,197,680,340),course);
                var info=roster.Courses[course];
                Text(info.Name,new Rect(x,545,680,84),54,Sun);
                Text(engineCC+"cc   /   "+ClassName(engineCC)+"   /   "+SimRace.Laps+" laps",new Rect(x,628,680,44),32,Teal,body);
                Text(GasHint,new Rect(x,674,680,42),27,Foam,body);
                return;
            }
            Text("Pit lane",new Rect(x,244,680,110),65,Sun);
            Text(error,new Rect(x,385,680,90),31,Foam,body);
            Bar(0,new Rect(x+117,582,446,79),"Back");
        }
        void OnGUI()
        {
            if(Screen.width<=0 || Screen.height<=0 || !Drawing&&Event.current.type!=EventType.MouseDown&&page!=Page.Tune)return;
            if(Drawing)race?.Present();
            float unit=Screen.height/900f;
            width=Screen.width/unit;
            if(page==Page.Race)
            {
                if(!Drawing)return;
                GUI.matrix=Matrix4x4.Scale(new Vector3(unit,unit,1));
                if(race.Preview>=0)
                {
                    DrawPreview();
                    if(cameFrom==Page.Loading)FlagWipe(Age,width,900);
                    return;
                }
                raceHUD.Draw(sim,locals,input.Rear,false,width);
                float remaining=sim.ResultsAt-sim.Time;
                if(remaining<.36f && !sim.WaitingForDrivers)
                    Box(new Rect(0,0,width,900),Paint(0x081738,Mathf.RoundToInt(255*Mathf.SmoothStep(1,0,remaining/.36f))));
#if SSK_TUNING
                TuningBadge();
#endif
                if(sim.Time<-1.5f && cameFrom==Page.Loading)FlagWipe(Age,width,900);
                return;
            }
            if(width<1400){unit=Screen.width/1400f;width=1400;}
            left=(width-1400)/2;
            GUI.matrix=Matrix4x4.TRS(new Vector3(0,(Screen.height-900*unit)/2,0),Quaternion.identity,new Vector3(unit,unit,1));
            Rect full=new Rect(0,(900-Screen.height/unit)/2,width,Screen.height/unit);
            if(page==Page.Opening){DrawOpening();return;}
            if(page==Page.Tour){TourOverlay();return;}
#if SSK_TUNING
            if(page==Page.Tune){TuningScreen(full);return;}
#endif
            if(itemsOpen){ItemGuideScreen(full);return;}
            if(helpOpen){HelpScreen(full);return;}
            if(page!=Page.Finish)
            {
                if(Drawing&&page!=Page.Pause)GUI.DrawTexture(full,skyPicture,ScaleMode.ScaleAndCrop);
                if(page!=Page.Title)Box(full,Paint(0x052248,160));
            }
            SlideIn();
            switch(page)
            {
                case Page.Title:TitleScreen();break;
                case Page.Online:case Page.Join:case Page.Connecting:case Page.Lobby:OnlineScreen();break;
                case Page.Clubhouse:DrawClub();break;
                case Page.TurnReady:DrawTurnReady();break;
                case Page.Match:ChooseMatch();break;
                case Page.Garage:Garage();break;
                case Page.Drivers:case Page.Karts:case Page.Engine:case Page.Courses:SelectionScreen();break;
                case Page.Settings:Options();break;
                case Page.Keys:DrawKeys();break;
                case Page.Credits:Credits();break;
                case Page.Finish:
                    Results();
                    if(Age<.45f)Box(full,Paint(0x081738,Mathf.RoundToInt(255*Mathf.SmoothStep(1,0,Age/.45f))));
                    break;
                default:Overlay();break;
            }
            if(AllowsHelp)HelpPrompt();
        }
    }
}
