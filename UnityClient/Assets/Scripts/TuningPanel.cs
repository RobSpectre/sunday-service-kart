#if SSK_TUNING
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    // The sliders behind the pause button of a tuning build. They write
    // straight into the race that is waiting behind them, so the very next
    // tick drives on the new values.
    public sealed partial class ServiceKart
    {
        // Its own build with its own saves. A lap driven on other values must
        // never end up among the family's records.
        static string TuningFile=>Path.Combine(Application.persistentDataPath,"tuning.json");
        static string TuningFolder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal),"Sunday Service Kart tuning");

        SimTuning tuning;
        // 0 drives on the sliders, 1 on this version's values, 2 on 0.25.1's.
        int tuningSet, tuningTab, tuningHeld, tuningDrag=-1;
        bool tuningDirty;
        float tuningToast=-100;
        string tuningNote="";
        readonly List<int> tuningRows=new List<int>();
        static readonly string[] tuningSets={"Your sliders","New default","Version 0.25.1"};
        static readonly string[] tuningButtons={"Drive","Same bend again","Compare","Reset this tab","Save for Claude","More"};
        bool Tunable=>room==null;

        void LoadTuning()
        {
            tuning=new SimTuning();
            try{if(File.Exists(TuningFile))tuning.Read(File.ReadAllText(TuningFile));}
            catch(Exception ex){Debug.LogWarning("Could not read the last tuning. "+ex.Message);}
            // Someone who tunes the handling wants to feel all of it.
            if(!PlayerPrefs.HasKey(EngineKey))PlayerPrefs.SetInt(EngineKey,200);
            if(!PlayerPrefs.HasKey(AssistKey(0))){assist[0]=false;PlayerPrefs.SetInt(AssistKey(0),0);}
        }
        SimTuning TuningInUse=>tuningSet==0?tuning:tuningSet==1?SimTuning.Shipped:SimTuning.Classic;
        void ApplyTuning()
        {
            if(sim!=null && Tunable)sim.Retune(TuningInUse);
        }
        void KeepTuning()
        {
            if(!tuningDirty)return;
            tuningDirty=false;
            try{File.WriteAllText(TuningFile,tuning.Write(TuningNotes()));}
            catch(Exception ex){Debug.LogWarning("Could not keep the tuning. "+ex.Message);}
        }
        Dictionary<string,string> TuningNotes()
        {
            var k=locals!=null && locals.Length>0?locals[0]:null;
            var notes=new Dictionary<string,string>{
                {"version",Application.version},{"saved",DateTime.Now.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture)},
                {"engine",engineCC+"cc"},{"course",roster.Courses[course].Name}};
            if(k!=null)
            {
                notes.Add("driver",roster.Drivers[k.Id].Name);
                notes.Add("kart",vehicleNames[k.Vehicle]);
                notes.Add("steeringAssist",k.SteeringAssist?"on":"off");
                notes.Add("controls",input.ActiveDevice[0]>0?"controller":"keyboard");
            }
            return notes;
        }
        void SaveTuning()
        {
            string text=tuning.Write(TuningNotes());
            GUIUtility.systemCopyBuffer=text;
            tuningDirty=true;KeepTuning();
            try
            {
                Directory.CreateDirectory(TuningFolder);
                string path=Path.Combine(TuningFolder,"tuning-"+DateTime.Now.ToString("yyyy-MM-dd-HHmmss",CultureInfo.InvariantCulture)+".json");
                File.WriteAllText(path,text);
                tuningNote="Saved and copied: "+Path.GetFileName(path);
                Debug.Log("Tuning saved to "+path);
            }
            catch(Exception ex){tuningNote="Copied, but not saved to a file. "+ex.Message;}
            tuningToast=Time.unscaledTime;
        }

        // A spot every quarter of a second, for another go at the same bend.
        const int SpotTicks=15, SpotCount=80, CleanSpots=10;
        readonly SimSpot[,] spots=new SimSpot[4,SpotCount];
        int spotted;
        void RecordSpots()
        {
            if(sim.Tick<180){spotted=0;return;}
            if(sim.Tick%SpotTicks!=0)return;
            for(int i=0;i<locals.Length;i++)spots[i,spotted%SpotCount]=sim.Spot(locals[i]);
            spotted++;
        }
        bool SameBend(float seconds)
        {
            bool any=false;
            for(int i=0;i<locals.Length;i++)
            {
                // Back to before it went wrong, with a good two seconds of
                // road left to do it better. Right after the start there may
                // not be that much, so then as far as there is.
                int pick=-1,clean=0;
                for(int n=0;n<Math.Min(spotted,SpotCount);n++)
                {
                    var at=spots[i,(spotted-1-n)%SpotCount];
                    if(!at.Usable || at.Lap!=locals[i].Lap){clean=0;continue;}
                    pick=n;
                    if(++clean>CleanSpots && n*SpotTicks>=seconds*60)break;
                }
                if(pick>=0)any|=sim.PutBack(locals[i],spots[i,(spotted-1-pick)%SpotCount]);
            }
            if(any)spotted=0;
            return any;
        }

        void OpenTuning(){tuningDrag=-1;Go(Page.Tune,tuningRows.Count>0?Math.Min(tuningFocus,tuningRows.Count):0);FillTuning();focus=Math.Min(tuningFocus,tuningRows.Count);}
        int tuningFocus;
        void FillTuning()
        {
            tuningRows.Clear();
            for(int i=0;i<SimTuning.Table.Length;i++)if(SimTuning.Table[i].Group==SimTuning.Groups[tuningTab])tuningRows.Add(i);
        }
        void TuningTab(int tab)
        {
            tuningTab=Mod(tab,SimTuning.Groups.Length);
            bool buttons=focus>=tuningRows.Count;
            int button=focus-tuningRows.Count;
            FillTuning();
            focus=buttons?tuningRows.Count+button:Math.Min(focus,tuningRows.Count-1);
            sound.Tone(1);
        }
        void Slide(int row,float value)
        {
            var e=SimTuning.Table[tuningRows[row]];
            value=Mathf.Round(value/e.Step)*e.Step;
            // Touching a slider always means your own set.
            if(tuningSet!=0){tuningSet=0;ApplyTuning();}
            if(Mathf.Abs(tuning[e.Knob]-Mathf.Clamp(value,e.Min,e.Max))<1e-6f)return;
            tuning[e.Knob]=value;
            tuningDirty=true;
            ApplyTuning();
        }
        void CompareTuning(int step=1)
        {
            tuningSet=Mod(tuningSet+step,tuningSets.Length);
            ApplyTuning();
            tuningNote="Driving on: "+tuningSets[tuningSet];
            tuningToast=Time.unscaledTime;
            sound.Tone(4);
        }
        void TuningButton(int id)
        {
            sound.Tone(4);
            switch(id)
            {
                case 0:Resume();break;
                case 1:
                    if(SameBend(6))Resume();
                    else{tuningNote="Not just now. Drive for a moment first.";tuningToast=Time.unscaledTime;}
                    break;
                case 2:CompareTuning();break;
                case 3:
                    if(tuningSet!=0)tuningSet=0;
                    tuning.Reset(SimTuning.Groups[tuningTab]);tuningDirty=true;ApplyTuning();
                    break;
                case 4:SaveTuning();break;
                default:Go(Page.Pause);break;
            }
        }
        // While driving, F2 changes set and F3 goes back to the bend.
        void TuningKeys()
        {
            var k=Keyboard.current;
            if(k==null)return;
            if(k.f2Key.wasPressedThisFrame)CompareTuning();
            if(k.f3Key.wasPressedThisFrame)SameBend(6);
        }
        void TuningInput()
        {
            var k=Keyboard.current;
            int tab=0;
            bool reset=false, compare=false, save=false;
            if(k!=null)
            {
                if(k.tabKey.wasPressedThisFrame)tab=k.shiftKey.isPressed?-1:1;
                if(k.qKey.wasPressedThisFrame)tab=-1;
                if(k.eKey.wasPressedThisFrame)tab=1;
                reset=k.deleteKey.wasPressedThisFrame||k.backspaceKey.wasPressedThisFrame;
                compare=k.f2Key.wasPressedThisFrame||k.cKey.wasPressedThisFrame;
                save=k.f5Key.wasPressedThisFrame;
                if(k.f3Key.wasPressedThisFrame){TuningButton(1);return;}
            }
            foreach(var pad in Gamepad.all)
            {
                if(pad.leftShoulder.wasPressedThisFrame)tab=-1;
                if(pad.rightShoulder.wasPressedThisFrame)tab=1;
                reset|=pad.buttonWest.wasPressedThisFrame;
                compare|=pad.buttonNorth.wasPressedThisFrame;
            }
            if(tab!=0)TuningTab(tuningTab+tab);
            if(compare)CompareTuning();
            if(save)SaveTuning();
            int rows=tuningRows.Count;
            if(reset && focus<rows)Slide(focus,SimTuning.Table[tuningRows[focus]].Default);
            if(pendingChoice>=0)
            {
                int hit=pendingChoice;pendingChoice=-1;
                if(hit>=100)TuningTab(hit-100);
                else if(hit>=rows){focus=hit;TuningButton(hit-rows);return;}
                else focus=hit;
            }
            if(input.Y!=0)
            {
                // The buttons under the sliders are one row to the way down.
                if(focus>=rows)focus=input.Y>0?0:rows-1;
                else focus=focus+input.Y>=rows||focus+input.Y<0?rows:focus+input.Y;
                sound.Tone(1);
            }
            if(input.X!=0)
            {
                if(focus>=rows)focus=rows+Mod(focus-rows+input.X,tuningButtons.Length);
                else
                {
                    // Held down it picks up speed.
                    tuningHeld=Time.unscaledTime-tuningMoved<.2f?tuningHeld+1:0;
                    var e=SimTuning.Table[tuningRows[focus]];
                    Slide(focus,tuning[e.Knob]+input.X*e.Step*(tuningHeld>14?10:tuningHeld>5?5:1));
                    tuningMoved=Time.unscaledTime;
                }
            }
            if(input.Accept && focus>=rows){TuningButton(focus-rows);return;}
            tuningFocus=focus;
            if(tuningDrag<0)KeepTuning();
        }
        float tuningMoved;

        Rect TuningTrack(float x,float y)=>new Rect(x+236,y+15,262,12);
        void TuningScreen(Rect full)
        {
            var ev=Event.current;
            const float w=640;
            float x=full.xMax-w-22, y=full.y+18, high=full.height-36;
            int rows=tuningRows.Count;
            const float row=41;
            float first=y+138;
            // A slider follows the pointer until the button comes up, also
            // when it wanders off the row.
            if(ev.type==EventType.MouseUp)tuningDrag=-1;
            for(int i=0;i<rows;i++)
            {
                var r=new Rect(x+14,first+i*row,w-28,row-3);
                var track=TuningTrack(x+14,first+i*row);
                if(ev.type==EventType.MouseDown && ev.button==0 && r.Contains(ev.mousePosition))
                {
                    pendingChoice=i;
                    if(ev.mousePosition.x>track.x-12 && ev.mousePosition.x<track.xMax+12)tuningDrag=i;
                    ev.Use();
                }
                if(tuningDrag==i && (ev.type==EventType.MouseDown || ev.type==EventType.MouseDrag || ev.type==EventType.Used || Drawing))
                {
                    var e=SimTuning.Table[tuningRows[i]];
                    float to=Mathf.Lerp(e.Min,e.Max,Mathf.InverseLerp(track.x,track.xMax,ev.mousePosition.x));
                    if(Mathf.Abs(to-e.Default)<(e.Max-e.Min)*.012f)to=e.Default;
                    Slide(i,to);
                }
            }
            float tabs=(w-28)/SimTuning.Groups.Length;
            for(int i=0;i<SimTuning.Groups.Length;i++)Hit(100+i,new Rect(x+14+i*tabs,y+84,tabs-5,42));
            float below=first+Math.Max(rows,12)*row+68;
            float cell=(w-28)/3;
            Rect Button(int i)=>new Rect(x+14+i%3*cell,below+i/3*56,cell-7,48);
            for(int i=0;i<tuningButtons.Length;i++)Hit(rows+i,Button(i));
            if(!Drawing)return;

            Box(new Rect(x,y,w,Math.Min(high,below+124-y)),Panel,20);
            Text("Tuning",new Rect(x+20,y+8,220,66),52,Sun,display,TextAnchor.MiddleLeft);
            var me=locals[0];
            Text(vehicleNames[me.Vehicle]+"   /   "+engineCC+"cc   /   assist "+(me.SteeringAssist?"on":"off"),new Rect(x+236,y+12,w-256,30),24,Teal,body,TextAnchor.MiddleRight);
            int changes=tuning.Changes;
            Text(tuningSet==0?changes==0?"All at the new default":changes+(changes==1?" change":" changes")+" of your own":"Comparing: "+tuningSets[tuningSet],
                new Rect(x+236,y+42,w-256,30),24,tuningSet==0?Foam:Sun,body,TextAnchor.MiddleRight);
            for(int i=0;i<SimTuning.Groups.Length;i++)
            {
                bool on=i==tuningTab, touched=false;
                foreach(var e in SimTuning.Table)touched|=e.Group==SimTuning.Groups[i] && tuning.Changed(e.Knob);
                var r=new Rect(x+14+i*tabs,y+84,tabs-5,42);
                Box(r,on?Sun:Tile,10);
                Text(SimTuning.Groups[i],new Rect(r.x+4,r.y,r.width-8,r.height),25,on?Ink:Foam);
                if(touched)Box(new Rect(r.xMax-13,r.y+4,9,9),on?Ink:Sun,5);
            }
            var shown=TuningInUse;
            for(int i=0;i<rows;i++)
            {
                var e=SimTuning.Table[tuningRows[i]];
                bool on=i==focus;
                float top=first+i*row, v=shown[e.Knob];
                if(on)Box(new Rect(x+10,top,w-20,row-3),Tile,10);
                bool changed=tuning.Changed(e.Knob);
                Text(e.Name,new Rect(x+24,top,218,row-3),26,on?Sun:Foam,body,TextAnchor.MiddleLeft);
                var track=TuningTrack(x+14,top);
                Box(track,Ink,6);
                float at=Mathf.InverseLerp(e.Min,e.Max,v), home=Mathf.InverseLerp(e.Min,e.Max,e.Default);
                float a=Mathf.Min(at,home), b=Mathf.Max(at,home);
                Box(new Rect(track.x+a*track.width,track.y,Mathf.Max(2,(b-a)*track.width),track.height),changed?Sun:Teal,3);
                Box(new Rect(track.x+home*track.width-2,track.y-5,4,track.height+10),Frost,2);
                float knob=on?26:22;
                Box(new Rect(track.x+at*track.width-knob/2,track.center.y-knob/2,knob,knob),Ink,knob/2);
                Box(new Rect(track.x+at*track.width-knob/2+3,track.center.y-knob/2+3,knob-6,knob-6),on?Sun:Foam,knob/2);
                Text(e.Show(v),new Rect(track.xMax+16,top,w-track.xMax+x-34,row-3),26,changed?Sun:Foam,body,TextAnchor.MiddleRight);
            }
            float hint=below-62;
            bool toast=Time.unscaledTime-tuningToast<6;
            string words=toast?tuningNote:focus<rows?SimTuning.Table[tuningRows[focus]].Hint:
                focus-rows==1?"Puts you six seconds back, before the bend. F3 while driving.":
                focus-rows==2?"Yours, the new default, then 0.25.1. F2 while driving.":
                focus-rows==4?"Writes a file and copies the values to the clipboard.":"";
            Text(words,new Rect(x+18,hint,w-36,30),25,toast?Sun:Frost,body);
            Text("LEFT / RIGHT  SLIDE     LB / RB OR TAB  PAGE     X / DEL  RESET     Y / C  COMPARE",new Rect(x+18,hint+29,w-36,22),15,Teal,block);
            for(int i=0;i<tuningButtons.Length;i++)
            {
                var r=Button(i);bool on=focus==rows+i;
                Box(new Rect(r.x,r.y+4,r.width,r.height),on?Paint(0xe7801a):Ink,11);
                Box(r,on?Sun:i==0?Paint(0x126df0):Tile,11);
                Text(tuningButtons[i],new Rect(r.x+8,r.y,r.width-16,r.height),29,on?Ink:Foam);
            }
        }
        // A short note while driving after F2, and which set is in use when
        // it isn't your own.
        void TuningBadge()
        {
            if(!Tunable || !Drawing)return;
            bool toast=Time.unscaledTime-tuningToast<2.5f;
            if(!toast && tuningSet==0)return;
            var r=new Rect(width/2-170,846,340,40);
            Box(r,Panel,14);
            Text("TUNING: "+tuningSets[tuningSet],r,20,tuningSet==0?Teal:Sun,block);
        }
    }
}
#endif
