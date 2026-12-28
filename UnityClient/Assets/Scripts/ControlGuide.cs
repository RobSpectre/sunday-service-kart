using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Keep the current seat and focus when returning to the menu.
        bool helpOpen;
        bool OnlineGuide=>page==Page.Online || page==Page.Join || page==Page.Lobby;
        bool GuideShortcut=>page==Page.Title || page==Page.Pause || OnlineGuide;
        bool AllowsHelp=>GuideShortcut || Selecting || page==Page.Garage || page==Page.Settings;

        void ToggleHelp()
        {
            helpOpen=!helpOpen;
            itemsOpen=false;
            pendingChoice=-1;
            holdFrames=1;
            sound.Tone(helpOpen?4:1);
        }

        bool HandleHelp()
        {
            var k=Keyboard.current;
            if(itemsOpen)return GuideInput();
            if(GuideShortcut || helpOpen)
            {
                if(input.MovesMenu(Controls.Wasd) && k?.iKey.wasPressedThisFrame==true)
                {OpenItemGuide();return true;}
                foreach(var pad in Gamepad.all)
                    if(input.MovesMenu(pad.deviceId) && pad.buttonNorth.wasPressedThisFrame)
                    {OpenItemGuide(GuideSeat(pad.deviceId));return true;}
            }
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
            if(GuideShortcut)
            {
                var guide=page==Page.Title?new Rect(29,82,237,50):
                    new Rect(width/2+(page==Page.Pause?8:-118),page==Page.Pause?668:843,237,50);
                GuidePrompt(guide);
                if(OnlineGuide)return;
            }
            Rect r=page==Page.Title?new Rect(29,24,218,48):
                new Rect(width/2-(page==Page.Pause?228:109),page==Page.Pause?670:845,218,46);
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
            Text("Hold Look back and use Item to throw behind you. In battle, Take enters or exits a kart. Collect blasters at stands. Drop swaps to your backup.",
                new Rect(left+45,191,1308,48),30,Foam,body);
            float x=left+58;
            Text("ACTION",new Rect(x,245,335,46),23,Sun,block,TextAnchor.MiddleLeft);
            Text("KEYBOARD 1",new Rect(x+352,245,247,46),23,Sun,block);
            Text("KEYBOARD 2",new Rect(x+614,245,259,46),23,Sun,block);
            Text("XBOX",new Rect(x+887,245,385,46),23,Sun,block);
            string One(DriveKey a)=>KeyBindings.Label(Controls.Wasd,a);
            string Two(DriveKey a)=>KeyBindings.Label(Controls.Arrows,a);
            GuideRow(0,"Steer / move",One(DriveKey.Left)+ " / "+One(DriveKey.Right),Two(DriveKey.Left)+ " / "+Two(DriveKey.Right),"Left stick / D-pad");
            GuideRow(1,"Item / paint on foot",One(DriveKey.Paint)+ " / click",Two(DriveKey.Paint),Item[p]+" • RT on foot");
            GuideRow(2,"Hold gas / run",One(DriveKey.Gas),Two(DriveKey.Gas),Gas[p]+" in kart • stick up on foot");
            GuideRow(3,"Brake / run back",One(DriveKey.Brake),Two(DriveKey.Brake),Brake[p]+" / stick down");
            GuideRow(4,"Exit / take kart",One(DriveKey.Board),Two(DriveKey.Board),"Click right stick (R3)");
            GuideRow(5,"Reset / call kart",One(DriveKey.Reset),Two(DriveKey.Reset),"View");
            GuideRow(6,"Jump / tricks",One(DriveKey.Jump),Two(DriveKey.Jump),Drift[p]+(p==2?"":" • A or RB on foot"));
            GuideRow(7,"Slide on foot",One(DriveKey.Slide),Two(DriveKey.Slide),"X");
            GuideRow(8,"Roll on foot",One(DriveKey.Roll),Two(DriveKey.Roll),p==2?"LT":"B");
            GuideRow(9,"Look back",One(DriveKey.Rear),Two(DriveKey.Rear),"D-pad up / Y on foot");
            GuideRow(10,"Pause","Esc","Esc","Menu");
            Box(new Rect(left+46,634,1308,196),Panel,21);
            GuideTip(0,"Hold Jump in a turn to drift. Steer back to widen it. Release to boost! In the air, tap Jump to flip or hold to grab.",Sun);
            GuideTip(1,"Battle on foot: strafe with Left / Right. Aim with mouse or Look. Hold Jump for a boost. In a vehicle, gas + brake burns rubber. Turn to drift.",Sun);
            // Aloft the kart's gas and brake come first, so some of the pad's
            // other buttons are not the ones above.
            GuideTip(2,"Walk to an aircraft and press Take. Tilt the left stick up or down to change height. Jump (RB) climbs, brake dives.",Sun);
            GuideTip(3,"Flying, Paint ("+(p==2?"B":"LT / RT")+") shoots and "+One(DriveKey.Drop)+", "+Two(DriveKey.Drop)+" or LB drops a balloon. Steer + Jump rolls, brake + Jump loops a biplane. Take floats you down.",Sun);
            GuideTip(4,"Hit by an item? Tap Jump once as you land to save it. Zero HP? Run back to your kart and press Take.",Foam);
            GuideTip(5,"Drop a kart item with X, Delete or D-pad up + LB. On foot, X, Delete or LB throws it and Paint sprays.",Teal);
            GuideTip(6,"In Block Party, take ramps, pop balloons and race through gates for stars.",Foam);
            Box(new Rect(0,836,width,64),Panel);
            GuidePrompt(new Rect(left+40,843,237,50));
            if(Selecting && CanPickClass)
                Text(page==Page.Courses?"To change your engine, close help and choose Back to engine.":
                    "After Kart, click an engine or use arrows / stick. Confirm with Enter or B.",
                    new Rect(left+292,835,706,64),27,Teal,body,TextAnchor.MiddleLeft);
            var close=new Rect(left+950,835,402,64);
            if(ClickHelp(close)){ToggleHelp();return;}
            Text("ESC / A    CLOSE",close,25,Sun,block,TextAnchor.MiddleRight);
        }
    }
}
