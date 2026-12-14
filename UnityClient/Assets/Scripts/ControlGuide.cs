using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // The guide sits on top of the existing page. Leave seat selection,
        // lobby membership, the pause state and each menu's focus intact.
        bool helpOpen;
        int helpPage;
        static readonly string[] GuideTabs={"Racing","Tricks","On foot","Menus","Free inputs"};
        static readonly string[] RearKey={"Y / D-pad up","X / D-pad up","X / D-pad up"};
        static readonly string[] CameraKey={"L3","L3","Y / L3"};
        static readonly string[] RaceActions={"Accelerate","Brake / reverse","Steer","Jump / drift / trick","Use item","Look back","Exit / get in","Camera","Recover","Pause","Music"};
        static readonly string[] WasdKeys={"W","S","A / D","Space","F","Q","E","V","R","Esc / P","M"};
        static readonly string[] ArrowKeys={"Up","Down","Left / Right","Right Shift","Enter","Slash","Delete","Period","Backspace","Esc / P","M"};
        bool AllowsHelp=>Selecting||page==Page.Garage||page==Page.Title||page==Page.Pause||page==Page.Settings||page==Page.Join;

        void ToggleHelp()
        {
            helpOpen=!helpOpen;
            helpPage=0;pendingChoice=-1;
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
            if(input.Back||input.Pause||k?.backspaceKey.wasPressedThisFrame==true||k?.qKey.wasPressedThisFrame==true)
            {ToggleHelp();return true;}
            int delta=input.X!=0?input.X:input.Y;
            foreach(var pad in Gamepad.all)
            {
                if(pad.leftShoulder.wasPressedThisFrame)delta=-1;
                if(pad.rightShoulder.wasPressedThisFrame)delta=1;
            }
            if(input.Accept)delta=1;
            if(delta!=0){helpPage=Mod(helpPage+delta,GuideTabs.Length);sound.Tone(1);}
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
            float y=264+49*row,x=left+58;
            if(row%2==0)Box(new Rect(x-12,y,1308,50),Tile,9);
            Text(action,new Rect(x,y,345,48),31,Foam,display,TextAnchor.MiddleLeft);
            Text(one,new Rect(x+352,y,247,48),30,Frost,body);
            Text(two,new Rect(x+614,y,259,48),30,Frost,body);
            Text(pad,new Rect(x+887,y,385,48),30,Teal,body);
        }
        void Mapping()
        {
            int p=input.Layout;
            string[] xbox={Gas[p],Brake[p]+" / D-pad down","Left stick / D-pad",Drift[p],Item[p],RearKey[p],"R3",CameraKey[p],"View","Menu","Pause > Options"};
            for(int i=0;i<RaceActions.Length;i++)GuideRow(i,RaceActions[i],WasdKeys[i],ArrowKeys[i],xbox[i]);
        }
        void MenuMap()
        {
            GuideRow(0,"Move","W A S D","Arrows","Left stick / D-pad");
            GuideRow(1,"Select / ready","Space","Enter","B");
            GuideRow(2,"Back","Esc","Esc","A");
            GuideRow(3,"Unlock your pick","Q","Backspace","A");
            GuideRow(4,"Skip opening","Esc / Space","Esc / Enter","A / B / Menu");
            GuideRow(5,"Replay on title","R","R","X");
            GuideRow(6,"Copy code / leave room","C  /  L","C  /  L","Keyboard / mouse only");
            GuideRow(7,"Type / paste code","0-9   A-F   Ctrl+V","Backspace to erase","D-pad to edit, B to join");
            GuideRow(8,"Controls guide","F1   /   ?","F1   /   ?","View / Select");
            GuideRow(9,"Change help page","A / D","Left / Right","LB / RB or D-pad");
        }
        void Tip(int row,string key,string move,Color c)
        {
            float y=228+74*row;
            Box(new Rect(left+48,y,1304,68),row%2==0?Tile:Panel,12);
            Text(key,new Rect(left+72,y,383,66),34,c,display,TextAnchor.MiddleLeft);
            Text(move,new Rect(left+468,y,847,66),31,Foam,body,TextAnchor.MiddleLeft);
        }
        void TrickGuide()
        {
            Tip(0,"Jump button","Space     /     Right Shift     /     Xbox  "+Drift[input.Layout],Teal);
            Tip(1,"Charge jump","Hold straight. Release on blue, pink or gold for more height.",Sun);
            Tip(2,"Hop into a drift","Steer as you press jump. Hold through the turn, then release.",Sun);
            Tip(3,"360   /   Nose Grab","Tap jump in the air. Short hops give a grab.",Teal);
            Tip(4,"Kickflip   /   Heelflip","Tap jump with left or right in the air.",Teal);
            Tip(5,"Backflip","Hold brake and tap jump in the air.",Teal);
            Tip(6,"Corkscrew   /   Rodeo","Add left or right to a backflip.",Teal);
            Tip(7,"Christ Air","Ctrl or right stick up + jump in the air. Add a turn for 360 Flip.",Sun);
            Tip(8,"Rail grind","Blue ramps lock on. Jump off or ride to the end for a 360 Flip.",Sun);
        }
        void FootGuide()
        {
            Tip(0,"Jump out","Click the right stick (R3), press E or press Delete on the arrow layout.",Sun);
            Tip(1,"Walk / jump","Left stick, WASD or arrows. Jump with RB, Space or Right Shift.",Teal);
            Tip(2,"Get back in","Walk to your parked kart and click R3 or press the exit key again.",Teal);
            Tip(3,"Carjack a rival","Get close, then tap B, Left Ctrl or Right Ctrl on the arrow layout.",Sun);
            Tip(4,"Pick up / swap","Follow the gun icon. Walk over another color to swap. Keep it between karts.",Teal);
            Tip(5,"Unlimited shots","Aim with the right stick. Hold RT, LB, F or Enter to fire.",Sun);
            Tip(6,"Six marks","Ejected? Get back in after landing. Stolen rides return in five seconds.",Teal);
            Tip(7,"Roam freely","Water and map edges reset you. View, R or Backspace returns to the road.",Frost);
        }
        void Unused()
        {
            Tip(0,"Xbox in all race layouts","Right stick tilt is free in the kart and aims a blaster on foot.",Teal);
            Tip(1,"Left stick","Click (L3) changes camera. Up and down move you on foot.",Teal);
            Tip(2,"Right stick","Click (R3) to get out or get in. With a blaster, strafe on the left stick.",Frost);
            Tip(3,"View / Select","Opens this guide in menus. Recovers your kart during a race.",Frost);
            Tip(4,"Free race letters","B   C   G   H   I   J   K   L   N   O   T   U   X   Y   Z",Sun);
            Tip(5,"Free across all screens","G   H   I   J   K   N   O   T   U   X   Y   Z",Sun);
            Tip(6,"Number row","0 through 9 are free in races. The lobby uses them for room codes.",Frost);
            Tip(7,"Online courses","Tab or X switches between Single race and Grand Prix for the host.",Teal);
        }
        void HelpScreen(Rect full)
        {
            if(Drawing)GUI.DrawTexture(full,skyPicture,ScaleMode.ScaleAndCrop);
            Box(full,Paint(0x03122e,222));
            Banner("Controls",room!=null&&sim!=null?"RACE STILL LIVE":"XBOX   /   "+Pads[input.Layout].ToUpperInvariant());
            for(int i=0;i<GuideTabs.Length;i++)
            {
                var tab=new Rect(left+45+i*264,142,254,60);
                if(ClickHelp(tab)){helpPage=i;sound.Tone(1);return;}
                Box(tab,i==helpPage?Sun:Tile,13);
                Text(GuideTabs[i],tab,34,i==helpPage?Ink:Foam);
            }
            if(helpPage==1)TrickGuide();
            else if(helpPage==2)FootGuide();
            else if(helpPage==4)Unused();
            else
            {
                float x=left+58;
                Text("ACTION",new Rect(x,212,335,50),23,Sun,block,TextAnchor.MiddleLeft);
                Text("WASD",new Rect(x+352,212,247,50),23,Sun,block);
                Text("ARROWS",new Rect(x+614,212,259,50),23,Sun,block);
                Text("XBOX",new Rect(x+887,212,385,50),23,Sun,block);
                if(helpPage==0)Mapping();else MenuMap();
            }
            Box(new Rect(0,836,width,64),Panel);
            Text("LEFT / RIGHT      LB / RB      CHANGE PAGE",new Rect(left+48,836,737,64),23,Teal,block,TextAnchor.MiddleLeft);
            var close=new Rect(left+950,835,402,64);
            if(ClickHelp(close)){ToggleHelp();return;}
            Text("ESC / A    CLOSE",close,25,Sun,block,TextAnchor.MiddleRight);
        }
    }
}
