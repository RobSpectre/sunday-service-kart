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
            foreach(var pad in Gamepad.all)toggle|=pad.selectButton.wasPressedThisFrame;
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
            float y=298+43*row,x=left+58;
            if(row%2==0)Box(new Rect(x-12,y,1308,42),Tile,9);
            Text(action,new Rect(x,y,345,42),30,Foam,display,TextAnchor.MiddleLeft);
            Text(one,new Rect(x+352,y,247,42),30,Frost,body);
            Text(two,new Rect(x+614,y,259,42),30,Frost,body);
            Text(pad,new Rect(x+887,y,385,42),30,Teal,body);
        }

        void HelpScreen(Rect full)
        {
            if(Drawing)GUI.DrawTexture(full,skyPicture,ScaleMode.ScaleAndCrop);
            Box(full,Paint(0x03122e,222));
            int p=input.Layout;
            Banner("How to race","Xbox   /   "+Pads[p]);
            Text("One lap! Steer through a blaster to pick it up.",new Rect(left+45,139,1308,58),43,Sun);
            Text("Drive through a blaster to collect it. Hold Paint to tag racers and pop balloons. Pick up another to switch.",
                new Rect(left+45,191,1308,48),30,Foam,body);
            float x=left+58;
            Text("ACTION",new Rect(x,248,335,50),23,Sun,block,TextAnchor.MiddleLeft);
            Text("WASD",new Rect(x+352,248,247,50),23,Sun,block);
            Text("ARROWS",new Rect(x+614,248,259,50),23,Sun,block);
            Text("XBOX",new Rect(x+887,248,385,50),23,Sun,block);
            GuideRow(0,"Steer / move","A / D","Left / Right","Left stick / D-pad");
            GuideRow(1,"Paint","F","Enter",Item[p]);
            GuideRow(2,"Go / run forward","W","Up",Gas[p]);
            GuideRow(3,"Brake / run back","S","Down",Brake[p]);
            GuideRow(4,"Exit / take kart","E","Right Ctrl","Click right stick (R3)");
            GuideRow(5,"Reset / call kart","R","Backspace","View");
            GuideRow(6,"Hop","Space","Right Shift",Drift[p]);
            GuideRow(7,"Look back","Q","Slash","D-pad up");
            GuideRow(8,"Pause","Esc","Esc","Menu");
            Box(new Rect(left+46,694,1308,127),Panel,21);
            Text("On foot? Run up to a kart and press Take to hop in. Far from a kart? The same button calls yours.",
                new Rect(left+70,698,1260,39),29,Teal,body);
            Text("Paint lowers driver and kart HP. If either hits zero, take a quick break and jump back in!",
                new Rect(left+70,738,1260,39),29,Foam,body);
            Text("In Block Party, take ramps, pop balloons and race through gates for stars.",
                new Rect(left+70,778,1260,39),29,Foam,body);
            Box(new Rect(0,836,width,64),Panel);
            var close=new Rect(left+950,835,402,64);
            if(ClickHelp(close)){ToggleHelp();return;}
            Text("ESC / A    CLOSE",close,25,Sun,block,TextAnchor.MiddleRight);
        }
    }
}
