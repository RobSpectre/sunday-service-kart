using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Keep the current seat and focus when returning to the menu.
        bool helpOpen;
        bool AllowsHelp=>Selecting||page==Page.Garage||page==Page.Title||page==Page.Pause||page==Page.Settings;

        void ToggleHelp()
        {
            helpOpen=!helpOpen;
            pendingChoice=-1;
            holdFrames=1;
            sound.Tone(helpOpen?4:1);
        }

        bool HandleHelp()
        {
            var k=Keyboard.current;
            bool toggle=k!=null&&(k.f1Key.wasPressedThisFrame||k.slashKey.wasPressedThisFrame);
            foreach(var pad in Gamepad.all)toggle|=pad.selectButton.wasPressedThisFrame && input.MovesMenu(pad.deviceId);
            if(toggle){ToggleHelp();return true;}
            if(!helpOpen)return false;
            if(input.Back || input.Pause || input.Accept || k?.backspaceKey.wasPressedThisFrame==true)
                ToggleHelp();
            return true;
        }

        bool ClickHelp(Rect r)
        {
            if(Drawing||Event.current.button!=0||!r.Contains(Event.current.mousePosition))return false;
            Event.current.Use();return true;
        }
        void HelpPrompt()
        {
            Rect r=page==Page.Title?new Rect(29,24,218,48):
                new Rect(width/2-109,page==Page.Pause?670:845,218,46);
            if(ClickHelp(r)){ToggleHelp();return;}
            Box(r,Ink,24);
            Box(new Rect(r.x+4,r.y+4,38,38),Sun,20);
            Text("?",new Rect(r.x+3,r.y+1,40,42),31,Ink,block);
            Text("Controls",new Rect(r.x+45,r.y,119,r.height),28,Foam);
            Text(Gamepad.all.Count>0?"VIEW":"F1",new Rect(r.x+165,r.y,43,r.height),16,Teal,block);
        }
        void GuideRow(int row,string action,string one,string two,string pad)
        {
            float y=286+31*row,x=left+58;
            if(row%2==0)Box(new Rect(x-12,y,1308,31),Tile,9);
            Text(action,new Rect(x,y,345,31),26,Foam,display,TextAnchor.MiddleLeft);
            Text(one,new Rect(x+352,y,247,31),26,Frost,body);
            Text(two,new Rect(x+614,y,259,31),26,Frost,body);
            Text(pad,new Rect(x+887,y,385,31),26,Teal,body);
        }
        void GuideTip(int row,string words,Color color)=>
            Text(words,new Rect(left+70,638+27*row,1260,27),25,color,body);

        void HelpScreen(Rect full)
        {
            if(Drawing)GUI.DrawTexture(full,skyPicture,ScaleMode.ScaleAndCrop);
            Box(full,Paint(0x03122e,222));
            int p=input.Layout;
            Banner("How to race","Xbox   /   "+Pads[p]);
            Text(SimRace.Laps+" laps   /   "+GasHint,new Rect(left+45,139,1308,58),40,Sun);
            Text("Collect two items from ? blocks. Tap Item to use one. On foot, grab a blaster and more ? boxes from the roadside. Aim with the mouse or right stick.",
                new Rect(left+45,191,1308,48),30,Foam,body);
            float x=left+58;
            Text("ACTION",new Rect(x,245,335,46),23,Sun,block,TextAnchor.MiddleLeft);
            Text("WASD",new Rect(x+352,245,247,46),23,Sun,block);
            Text("ARROWS",new Rect(x+614,245,259,46),23,Sun,block);
            Text("XBOX",new Rect(x+887,245,385,46),23,Sun,block);
            GuideRow(0,"Steer / move","A / D","Left / Right","Left stick / D-pad");
            GuideRow(1,"Item / paint on foot","F / left click","Enter",Item[p]+" • RT on foot");
            GuideRow(2,"Hold gas / run","W","Up",Gas[p]+" in kart • stick up on foot");
            GuideRow(3,"Brake / run back","S","Down",Brake[p]+" / stick down");
            GuideRow(4,"Exit / take kart","E","Right Ctrl","Click right stick (R3)");
            GuideRow(5,"Reset / call kart","R","Backspace","View");
            GuideRow(6,"Jump / tricks","Space","Right Shift",Drift[p]+(p==2?"":" • A or RB on foot"));
            GuideRow(7,"Slide on foot","C","' or Insert","X");
            GuideRow(8,"Roll on foot","G","[ or comma",p==2?"LT":"B");
            GuideRow(9,"Look back","Q","Slash","D-pad up / Y on foot");
            GuideRow(10,"Pause","Esc","Esc","Menu");
            Box(new Rect(left+46,634,1308,196),Panel,21);
            GuideTip(0,"In the air, tap Jump to flip or hold it to grab. Steer or brake to pick the trick. Let go before you land!",Sun);
            GuideTip(1,"On foot, keep going to run faster. Hold Jump to leap higher. Slide under paint or into a kart. Roll to dodge.",Sun);
            // Aloft the kart's gas and brake come first, so some of the pad's
            // other buttons are not the ones above.
            GuideTip(2,"Walk to a parked biplane or gyrocopter and press Take. Gas flies, hold Jump ("+(p==2?"A / RB":"RB")+") to climb, brake to dive.",Sun);
            GuideTip(3,"Flying, Paint ("+(p==2?"B":"LT / RT")+") shoots and G, Delete or LB drops a balloon. Steer + Jump rolls, brake + Jump loops a biplane. Take floats you down.",Sun);
            GuideTip(4,"Hit by an item? Tap Jump once as you land to save it. Zero HP? Run back to your kart and press Take.",Foam);
            GuideTip(5,"Drop a kart item with G, Delete or D-pad up + LB. On foot, X, Delete or LB throws it and Paint sprays.",Teal);
            GuideTip(6,"In Block Party, take ramps, pop balloons and race through gates for stars.",Foam);
            Box(new Rect(0,836,width,64),Panel);
            if(Selecting && CanPickClass)
                Text(page==Page.Courses?"To change your engine, close help and choose Back to engine.":
                    "After Kart, click an engine or use arrows / stick. Confirm with Enter or B.",
                    new Rect(left+46,835,865,64),27,Teal,body,TextAnchor.MiddleLeft);
            var close=new Rect(left+950,835,402,64);
            if(ClickHelp(close)){ToggleHelp();return;}
            Text("ESC / A    CLOSE",close,25,Sun,block,TextAnchor.MiddleRight);
        }
    }
}
