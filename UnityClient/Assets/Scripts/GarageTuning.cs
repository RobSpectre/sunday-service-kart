using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        readonly KartPreview[] turntables=new KartPreview[4];
        readonly bool[] tuning=new bool[4], gearbox=new bool[4];
        readonly int[] tuneRow=new int[4];
        readonly SimSetup[] draft=new SimSetup[4], beforeRatios=new SimSetup[4];
        readonly SimSetup[,] setups=new SimSetup[4,SimRace.VehicleCount];
        readonly bool[,] readSetup=new bool[4,SimRace.VehicleCount];
        static readonly string[] Components={"Tires","Rear wing","Suspension","Racing line","Gearing"};
        static readonly string[][] Choices={
            new[]{"All-round","Slicks","Rally"},new[]{"Stock","Sport","High downforce"},
            new[]{"Standard","Firm","Soft"},new[]{"Off","Full","Braking"},
            new[]{"Balanced","Short","Long","Custom"}
        };
        static readonly string[] Adjustments={"1st gear","2nd gear","3rd gear","4th gear","5th gear","Final drive"};
        static readonly string[][] Advice={
            new[]{"Versatile on pavement and grass.","Turn harder on asphalt. Watch the grass.","Keep speed on dirt. Less grip on asphalt."},
            new[]{"Maximum straight-line speed.","More grip at speed with a little drag.","Tighter fast turns. More drag on straights."},
            new[]{"Balanced response and ride height.","Low and quick to turn. Harder impacts.","Raised for rough ground. Softer impacts."},
            new[]{"Clear road. You steer in every mode.","Show the line. Brake on red arrows.","Show arrows only where you need to slow."},
            new[]{"Even pull through all five gears.","Quicker launch. Lower top speed.","Longer straights. Slower launch.","Your own mix of five ratios and final drive."}
        };

        string SetupKey(int seat,int vehicle)=> "setup-v2-"+seat+"-"+vehicle;
        SimSetup SavedSetup(int seat,int vehicle)
        {
            if(!readSetup[seat,vehicle])
            {
                var previous=new SimSetup(PlayerPrefs.GetInt("setup-v1-"+seat+"-"+vehicle,0));
                var migrated=previous.Part(3,previous.Line==1?1:0);
                setups[seat,vehicle]=new SimSetup(PlayerPrefs.GetInt(SetupKey(seat,vehicle),migrated.Code));
                readSetup[seat,vehicle]=true;
            }
            return setups[seat,vehicle];
        }

        void LateUpdate()
        {
            if(page!=Page.Karts)return;
            for(int i=0;i<count;i++)
            {
                if(turntables[i]==null)turntables[i]=new KartPreview(i,count==1);
                turntables[i].Show(picks[i],selectedKarts[i],tuning[i]?draft[i]:SavedSetup(i,selectedKarts[i]),
                    tuning[i]&&!gearbox[i]?tuneRow[i]:-1);
            }
        }

        void CloseGarage()
        {
            for(int i=0;i<4;i++)
            {
                tuning[i]=gearbox[i]=false;
                turntables[i]?.Dispose();
                turntables[i]=null;
            }
        }

        void Preview(int i,float x,float y,float height)
        {
            var preview=turntables[i];
            if(preview==null)return;
            if(Drawing)GUI.DrawTexture(new Rect(x-height*2/3,y-height*.5f,height*4/3,height),preview.Image);
        }

        string TuneKey(int i)
        {
            if(count==1)return "T  /  X";
            int d=input.Devices[i];
            return d>0?"X":d==Controls.Arrows?"R SHIFT":"T";
        }
        bool TunePressed(int i)
        {
            if(count==1)foreach(var pad in Gamepad.all)if(pad.buttonWest.wasPressedThisFrame)return true;
            int device=input.Devices[i];
            if(device>0 && Controls.Pad(device)?.buttonWest.wasPressedThisFrame==true)return true;
            var k=Keyboard.current;
            if(k==null)return false;
            if(count==1||input.SharedKeyboard(i))return k.tKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame;
            if(device==Controls.Arrows)return k.rightShiftKey.wasPressedThisFrame;
            return device==Controls.Wasd&&k.tKey.wasPressedThisFrame;
        }

        void StartSetup(int i)
        {
            tuning[i]=true;gearbox[i]=false;tuneRow[i]=0;
            draft[i]=SavedSetup(i,selectedKarts[i]);
            sound.Tone(1);
        }

        void ExitSetup(int i,bool apply)
        {
            if(gearbox[i])
            {
                if(!apply)draft[i]=beforeRatios[i];
                gearbox[i]=false;
                tuneRow[i]=5;
            }
            else
            {
                if(apply)
                {
                    int kart=selectedKarts[i];
                    setups[i,kart]=draft[i];
                    PlayerPrefs.SetInt(SetupKey(i,kart),draft[i].Code);
                    PlayerPrefs.Save();
                }
                tuning[i]=false;
            }
            sound.Tone(apply?4:1);
        }

        static int PartIndex(SimSetup setup,int row)
        {
            switch(row)
            {
                case 0:return setup.Tires;
                case 1:return setup.Wing;
                case 2:return setup.Suspension;
                case 3:return setup.Line;
                default:return setup.Gears;
            }
        }

        void AdjustSetup(int i,int dir,bool ok,bool back,int click)
        {
            int row=tuneRow[i], pressed=click-200-i*10;
            if(back){ExitSetup(i,false);return;}
            if(TunePressed(i)){ExitSetup(i,true);return;}
            if(pressed>=0&&pressed<8)
            {
                row=tuneRow[i]=pressed;
                dir=pendingDirection;
                ok=dir==0;
            }
            if(Math.Abs(dir)==2)
            {
                tuneRow[i]=Mod(row+dir/2,8);
                sound.Tone(1);return;
            }
            if(!ok&&dir==0)return;
            if(dir==0)dir=1;
            SimSetup kit=draft[i];
            if(row==7)
            {
                if(ok)ExitSetup(i,true);
                return;
            }
            if(row==6)
            {
                if(!ok)return;
                draft[i]=gearbox[i]?kit.Preset(0):new SimSetup();
            }
            else if(gearbox[i])
                draft[i]=kit.Adjust(row,Mathf.Clamp(kit.Step(row)+dir,-2,2));
            else if(row==5)
            {
                beforeRatios[i]=kit;
                gearbox[i]=true;
                tuneRow[i]=0;
            }
            else if(row==4)
                draft[i]=kit.Preset(kit.Gears==3?(dir<0?2:0):Mod(kit.Gears+dir,3));
            else draft[i]=kit.Part(row,Mod(PartIndex(kit,row)+dir,3));
            sound.Tone(1);
        }

        int Rated(int kart,SimSetup kit)=>Mathf.RoundToInt(SimRace.Mph[kart]*kit.TopFactor*SimRace.ClassSpeed(engineCC));
        void Ratings(int driver,int kart,SimSetup kit,float x,float y,float w,float gap)
        {
            Meter("TOP SPEED",(SimRace.Mph[kart]*kit.TopFactor-157)/36f,x,y,w,Sun);
            Meter("LAUNCH",SimRace.Accel[kart]*SimDriver.For(driver).Launch*kit.Pull(0)/32.3f,x,y+gap,w,Teal);
            if(count==1 && page==Page.Karts && gap>36)Meter("BRAKING",SimRace.Brakes[kart]*SimDriver.For(driver).Brake/52f,x,y+gap*3,w,Paint(0xff956a));
            Meter("HANDLING",SimRace.Steering[kart]*SimDriver.For(driver).Turn*kit.Corner(1,0)/19.5f,x,y+gap*2,w,Paint(0x57baff));
        }

        // Factory-speed shift points, before coin and boost bonuses. The last
        // bar includes the final drive and the drag of the chosen wing.
        int ShiftAt(int kart,SimSetup kit,int gear) =>
            gear==4?Rated(kart,kit):Mathf.RoundToInt(SimRace.Mph[kart]*SimRace.ClassSpeed(engineCC)*kit.LimitFraction(gear));

        void ShiftChart(int i,float mid)
        {
            var kit=draft[i];
            int kart=selectedKarts[i];
            for(int g=0;g<5;g++)
            {
                float cx=mid+(g-2)*93;
                int mph=ShiftAt(kart,kit,g);
                float h=mph*.26f;
                Color hue=tuneRow[i]==g||tuneRow[i]==5?Sun:Teal;
                Box(new Rect(cx-39,677,78,70),Tile,5);
                Box(new Rect(cx-39,747-h,78,h),hue,5);
                Text(mph.ToString(),new Rect(cx-37,715-h,74,33),24,Foam,body);
                Text(g==4?"TOP":"D"+(g+1),new Rect(cx-40,751,80,33),21,hue,block);
            }
        }

        string Recommendation(int i)
        {
            int row=tuneRow[i];
            if(row==7)return gearbox[i]?"Keep ratios and return to setup.":"Save for this player and kart.";
            if(row==6)return gearbox[i]?"Restore the balanced gearbox.":"Restore factory settings.";
            if(gearbox[i])
            {
                if(row==5)return "Changes all five gears at once.";
                if(row==4)return "Longer fifth for a higher top speed.";
                if(count>1)return "Upshift at "+ShiftAt(selectedKarts[i],draft[i],row)+" MPH";
                return "Higher ratio for more pull and earlier shifts.";
            }
            if(row==5)return "Adjust individual ratios and final drive.";
            return Advice[row][PartIndex(draft[i],row)];
        }

        void TuningCard(int i,float x,float w)
        {
            int kart=selectedKarts[i];
            var kit=draft[i];
            bool solo=count==1, ratios=gearbox[i];
            float mid=x+(solo?323:w*.5f), l=solo?x+640:x+15, width=solo?w-670:w-30;
            string title=ratios?"Gear ratios":vehicleNames[kart]+" setup";
            if(solo)
            {
                Text(title,new Rect(x+35,202,576,71),58,Sun);
                Preview(i,mid,445,383);
                Text(Rated(kart,kit)+" MPH",new Rect(mid-226,616,452,57),46,Foam);
                if(ratios)ShiftChart(i,mid);
                else Ratings(picks[i],kart,kit,mid-224,682,448,32);
            }
            else
            {
                Text(title,new Rect(x+17,209,w-34,39),29,Sun);
                Preview(i,mid,314,151);
                Text(Rated(kart,kit)+" MPH",new Rect(x+19,350,w-38,33),22,Teal,body,TextAnchor.MiddleRight);
            }
            float y=solo?218:389, pitch=solo?64:46;
            for(int j=0;j<8;j++)
            {
                var rect=new Rect(l,y+j*pitch,width,pitch-(solo?8:5));
                bool dial=j<(ratios?6:5), active=tuneRow[i]==j;
                Color ink=active?Ink:Foam;
                Box(rect,active?Sun:j==7?Paint(0x1465d0):Tile,solo?10:7);
                Hit(200+i*10+j,rect,dial);
                if(dial)
                {
                    string key=ratios?Adjustments[j]:Components[j];
                    string value=ratios?kit.Ratio(j).ToString("F2"):Choices[j][PartIndex(kit,j)];
                    int size=solo?32:24;
                    Text(key,new Rect(l+width*.038f,rect.y,width*.37f,rect.height),size,active?Ink:Frost,body,TextAnchor.MiddleLeft);
                    Text("<",new Rect(l+width*.398f,rect.y,width*.08f,rect.height),size,active?Ink:Teal);
                    Text(value,new Rect(l+width*.48f,rect.y,width*.40f,rect.height),size,ink);
                    Text(">",new Rect(l+width*.89f,rect.y,width*.08f,rect.height),size,active?Ink:Teal);
                }
                else
                {
                    string value=j==5?"Edit gear ratios  >":j==6?ratios?"Reset ratios":"Reset to stock":
                        (ratios?"Done":"Save setup")+"     "+TuneKey(i);
                    Text(value,rect,solo?30:23,j==6&&!active?Frost:ink);
                }
            }
            Text(Recommendation(i),new Rect(l,solo?737:756,width,solo?49:40),solo?29:22,Teal,body);
        }
    }
}
