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
        static readonly string[] GuideTabs={"Racing","Tricks","On foot","Survival","Setup","Menus","Gymkhana","Weapons","Tools","Free inputs"};
        static readonly string[] RearKey={"Y / D-pad up","X / D-pad up","X / D-pad up"};
        static readonly string[] CameraKey={"L3","L3","Y / L3"};
        static readonly string[] RaceActions={"Accelerate","Brake / reverse","Steer","Jump / drift / trick","Use / drop item","Look back","Exit / get in","Camera","Recover","Pause","Music"};
        static readonly string[] WasdKeys={"W","S","A / D","Space","F / G","Q","E","V","R","Esc / P","M"};
        static readonly string[] ArrowKeys={"Up","Down","Left / Right","Right Shift","Enter / Comma","Slash","Delete","Period","Backspace","Esc / P","M"};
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
            GuideRow(10,"Kart setup / save","T","Right Shift","X");
        }
        void Tip(int row,string key,string move,Color c)
        {
            float y=220+68*row;
            Box(new Rect(left+48,y,1304,64),row%2==0?Tile:Panel,12);
            Text(key,new Rect(left+72,y,383,64),34,c,display,TextAnchor.MiddleLeft);
            Text(move,new Rect(left+468,y,847,64),31,Foam,body,TextAnchor.MiddleLeft);
        }
        void TrickGuide()
        {
            Tip(0,"Jump button","Space     /     Right Shift     /     Xbox  "+Drift[input.Layout],Teal);
            Tip(1,"Charge jump","Hold left or right on a turbo hop or charged jump to barrel roll.",Sun);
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
            Tip(0,"Get out / back in","Tap R3, E or Delete beside a car. Cross the finish in a kart.",Sun);
            Tip(1,"Run / jump","Left stick, WASD or arrows. Jump with RB, Space or Right Shift.",Teal);
            Tip(2,"Sprint","Tap L3 while running to sprint until you stop. Hold Left Shift or End.",Sun);
            Tip(3,"Slide","Move and tap X, C or Insert to slide feet first.",Teal);
            Tip(4,"Dodge roll","Aim your movement and tap A, G or Comma for a brief guard.",Sun);
            Tip(5,"Carjack a rival","Get close, then tap B, Left Ctrl or Right Ctrl on the arrow layout.",Teal);
            Tip(6,"Pick up / swap","Follow the gun icon. Walk over another color to swap.",Sun);
            Tip(7,"Use equipment","Aim with mouse or right stick. Fire with left click, RT, LB, F or Enter.",Teal);
            Tip(8,"Back to the road","Water and map edges reset you. Press View, R or Backspace to recover.",Frost);
        }
        void SurvivalGuide()
        {
            Tip(0,"Knockout or wreck","Crawl for six seconds, then restart lap 1 on foot at the grid.",Teal);
            Tip(1,"Loot on foot","Near a crawler, tap Ctrl or Xbox B to take coins and gear.",Sun);
            Tip(2,"Find a ride","Follow the spare arrow. Press E or R3 to take a car.",Teal);
            Tip(3,"New Glenn","A wreck sends a shock wave out to 34 metres.",Sun);
            Tip(4,"Storm Chaser","It follows first place. Jump, shield or use the cowbell.",Sun);
            Tip(5,"Close encounters","Buy armor before each race. It absorbs hits before HP.",Teal);
            Tip(6,"Repairs","Stop for 1.5s on the left just past the finish line.",Teal);
            Tip(8,"Two item slots","LB, G or comma drops the front item. The second moves up.",Sun);
            Tip(7,"Stunt gates","Thread the gold rings in the air. Chain blue gates for a turbo.",Sun);
        }
        void WeaponGuide()
        {
            Tip(0,"Taser","On foot only. Face a single runner outside the safe zone.",Teal);
            Tip(1,"Master Sword & Shield","Pick it up on foot. Your shield guards you as you swing.",Sun);
            Tip(2,"Katana / Nunchucks","Aim the blade precisely. Tap nunchucks for rapid hits.",Teal);
            Tip(3,"Bo / Hockey stick","Sweep a wide arc. The stick reaches 7.4 metres.",Sun);
            Tip(4,"Golf club / Wire bat","Drive rivals back with the club. Swing the bat up close for 46 damage.",Teal);
            Tip(5,"Boom barrel","Fire ahead. Impacts throw everyone within 14 m, including you.",Sun);
            Tip(6,"Land mine","Drop behind you. It arms in 0.6 s. Jump it or stay 16 m clear.",Teal);
            Tip(7,"Cover","A wall blocks a blast. A weak shop or freight car may break.",Sun);
            Tip(8,"Ranged fire","Swap shoulders with D-pad left, Y, Q or Slash. Zoom with D-pad down, V or Period.",Teal);
        }
        void ToolGuide()
        {
            Tip(0,"Use on foot","Leave the safe zone. Tap RT, left click, F or Enter.",Teal);
            Tip(1,"Snaphook","Pull a runner up to 24 m away toward you. Roll to escape.",Sun);
            Tip(2,"Grapple hook","Pull yourself up to 32 m. Aim lower for a shorter pull.",Teal);
            Tip(3,"Smoke grenade","Lob a cloud to break aim locks for 5 s. Bullets still pass through.",Sun);
            Tip(4,"Claymore","Face the threat. The mine hits runners in the marked arc.",Teal);
            Tip(5,"Spike strip","Lay it on the main road. It catches the first vulnerable kart.",Sun);
            Tip(6,"Spring pad","Set it ahead of you. The first runner or kart gets a jump.",Teal);
            Tip(7,"Portal gun","Link two points along a clear stretch of the main road.",Sun);
            Tip(8,"Find more gear","Buy in the paddock or walk over a roadside pickup to swap.",Teal);
        }
        void SetupGuide()
        {
            Tip(0,"Optional setup","On the kart screen press T, Right Shift or Xbox X. Press again to save.",Sun);
            Tip(1,"Adjust a part","Up or down selects. Left or right adjusts. Back cancels your changes.",Teal);
            Tip(2,"Tires","Try slicks for asphalt or rally tires if you like cutting across grass.",Teal);
            Tip(3,"Rear wing","More downforce helps in fast turns and costs straight-line speed.",Teal);
            Tip(4,"Suspension","Firm reacts quickly. Soft rides higher and cushions hard hits.",Teal);
            Tip(5,"Manual steering","You control every turn. Release the stick to hold your heading.",Sun);
            Tip(6,"Racing line","Optional arrows only. Lift for amber and brake for red.",Sun);
            Tip(7,"Gearing","Short pulls harder. Long adds top speed. Edit ratios to tune each shift.",Teal);
        }
        void GymkhanaGuide()
        {
            int p=input.Layout;
            Tip(0,"Burnout","At a stop, hold both pedals. On auto gas, press the throttle too.",Sun);
            Tip(1,"Both pedals","W + S     /     Up + Down     /     Xbox  ("+Gas[p]+") + "+Brake[p],Teal);
            Tip(2,"Donuts","Steer during a burnout. Use the stick to vary the circle.",Sun);
            Tip(3,"Launch","Point the nose at your exit. Hold gas and release the brake.",Teal);
            Tip(4,"Reverse entry","At 60 MPH or more, turn and hold brake + drift together.",Sun);
            Tip(5,"Brake + drift","S + Space     /     Down + Right Shift     /     Xbox  "+Brake[p]+" + ("+Drift[p]+")",Teal);
            Tip(6,"Catch the slide","At 95 degrees, release brake or countersteer for a boost.",Sun);
            Tip(7,"Timing","Catch it before 1.15 seconds. Wait too long and the boost is gone.",Teal);
            Tip(8,"Speed classes","Change engine class in Race setup or press G / Xbox Y on Courses.",Frost);
        }
        void Unused()
        {
            Tip(0,"Xbox in all race layouts","Right stick tilt is free in the kart and aims a blaster on foot.",Teal);
            Tip(1,"Left stick","Click L3 for kart camera or sprint. D-pad up looks back on foot.",Teal);
            Tip(2,"Right stick","Click (R3) to get out or get in. With a blaster, strafe on the left stick.",Frost);
            Tip(3,"View / Select","Opens this guide in menus. Recovers your kart during a race.",Frost);
            Tip(4,"Free race letters","B   H   I   J   K   L   N   O   T   U   X   Y   Z",Sun);
            Tip(5,"Free across all screens","H   I   J   K   N   O   U   X   Y   Z",Sun);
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
                var tab=new Rect(left+45+i*131,142,125,60);
                if(ClickHelp(tab)){helpPage=i;sound.Tone(1);return;}
                Box(tab,i==helpPage?Sun:Tile,13);
                Text(GuideTabs[i],tab,24,i==helpPage?Ink:Foam);
            }
            if(helpPage==1)TrickGuide();
            else if(helpPage==2)FootGuide();
            else if(helpPage==3)SurvivalGuide();
            else if(helpPage==4)SetupGuide();
            else if(helpPage==6)GymkhanaGuide();
            else if(helpPage==7)WeaponGuide();
            else if(helpPage==8)ToolGuide();
            else if(helpPage==9)Unused();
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
