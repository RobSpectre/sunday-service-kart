using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        bool capturing, confirmKeys;
        string keyTip;
        static string[] KeyboardSummary(int device)
        {
            string K(DriveKey key)=>KeyBindings.Label(device,key);
            return new[]{Controls.Label(device),K(DriveKey.Gas),K(DriveKey.Left)+" / "+K(DriveKey.Right),
                K(DriveKey.Paint),K(DriveKey.Brake),K(DriveKey.Jump)};
        }
        void OpenKeys()
        {
            capturing=confirmKeys=false;
            keyTip="";
            Go(Page.Keys);
        }
        void KeyInput()
        {
            int end=2*KeyBindings.Count;
            int click=pendingChoice;
            pendingChoice=-1;
            if(capturing && click<0)
            {
                var kb=Keyboard.current;
                if(kb?.escapeKey.wasPressedThisFrame==true || (input.Back && kb?.anyKey.wasPressedThisFrame!=true))
                {capturing=false;keyTip="";return;}
                if(kb==null)return;
                foreach(var button in kb.allKeys)
                {
                    if(!button.wasPressedThisFrame)continue;
                    Key key=button.keyCode;
                    if(!KeyBindings.Valid(key)){keyTip="Reserved key. Choose another or press Esc.";return;}
                    int slot=focus/2+focus%2*KeyBindings.Count;
                    int other=KeyBindings.Conflict(slot,key);
                    if(other>=0)
                    {
                        keyTip=KeyBindings.Name(key)+" is used for "+KeyBindings.Actions[other%KeyBindings.Count]+" on "+KeyBindings.Seat(other/KeyBindings.Count);
                        return;
                    }
                    KeyBindings.Bind(slot,key);
                    keyTip="Saved   /   "+KeyBindings.Actions[focus/2]+"   •   "+KeyBindings.Name(key);
                    capturing=false;
                    return;
                }
                return;
            }
            int before=focus;
            if(click>=0){focus=click;capturing=false;}
            else if(input.Back){Go(Page.Settings,8);return;}
            else if(input.X!=0)focus^=1;
            else if(input.Y!=0)focus=Mod(focus+2*input.Y,end+2);
            if(before!=focus){keyTip="";confirmKeys=false;}
            if(click<0 && !input.Accept)return;
            if(focus==end+1){Go(Page.Settings,8);return;}
            if(focus==end)
            {
                if(!confirmKeys){confirmKeys=true;keyTip="Select again to reset both keyboards.";return;}
                KeyBindings.Reset();confirmKeys=false;keyTip="Default keys restored.";
                return;
            }
            capturing=true;
            keyTip="Press a new key for "+KeyBindings.Actions[focus/2]+"   /   Esc cancels";
        }

        void DrawKeys()
        {
            Banner("Rebind keys","KEYBOARD");
            float x=left+138;
            Box(new Rect(x-32,137,1188,685),Panel,22);
            Text("ACTION",new Rect(x,147,420,47),24,Teal,block,TextAnchor.MiddleLeft);
            for(int c=0;c<2;c++)Text(KeyBindings.Seat(c).ToUpperInvariant(),new Rect(x+491+c*320,147,310,47),24,Teal,block);
            for(int row=0;row<KeyBindings.Count;row++)
            {
                float y=194+row*31;
                Text(KeyBindings.Actions[row],new Rect(x,y,470,27),24,focus/2==row?Sun:Foam,body,TextAnchor.MiddleLeft);
                for(int c=0;c<2;c++)
                {
                    int slot=c*KeyBindings.Count+row,id=row*2+c;
                    var r=new Rect(x+491+c*320,y,310,27);
                    bool on=focus==id;
                    Hit(id,r);
                    Box(r,on?Sun:Tile,8);
                    Text(on && capturing?"Press a key":KeyBindings.Name(KeyBindings.Get(slot)),r,21,
                        on?Ink:KeyBindings.Custom(slot)?Teal:Foam,block);
                }
            }
            int end=KeyBindings.Count*2;
            Bar(end,new Rect(x,755,539,50),confirmKeys?"Confirm reset":"Reset both keyboards");
            Bar(end+1,new Rect(x+570,755,555,50),"Done",null,true);
            Box(new Rect(0,836,width,64),Panel);
            Text(keyTip.Length>0?keyTip:"Select a key to change it.   /   Esc and P pause   •   M mutes music",new Rect(left+44,837,1312,61),29,capturing?Sun:Teal,body);
        }
    }
}
