using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceHUD
    {
        // Jump, slide and roll with their buttons. A meter runs down with
        // the move and fills again until the button lights up.
        void FootMoves(SimRace sim,SimKart k,int index,float right,float bottom,float s)
        {
            int device=Device(index);
            bool pad=device>0;
            float x=right-334*s, y=bottom-194*s;
            Move(x,122*s,pad?"A":KeyBindings.Label(device,DriveKey.Jump),"Jump",1,k.Air>0);
            Move(x+127*s,105*s,pad?"X":KeyBindings.Label(device,DriveKey.Slide),"Slide",k.SlideCharge(sim.Tick),k.Sliding);
            Move(x+237*s,97*s,pad?(controls.Layout==2?"LT":"B"):KeyBindings.Label(device,DriveKey.Roll),"Roll",k.DodgeCharge(sim.Tick),k.Rolling);

            void Move(float left,float width,string key,string name,float ready,bool now)
            {
                bool wide=key.Length>2, full=ready>=1;
                float cap=(wide?59:38)*s;
                Box(left,y,width,54*s,Ink,15*s);
                Box(left+5*s,y+5*s,cap,32*s,now?White:full?Mint:Navy,10*s);
                Label(block,key,left+5*s+cap*.5f,y+20*s,(wide?15:key.Length==2?17:21)*s,now||full?Ink:Mint);
                Label(condensed,name,left+(width+cap+5*s)*.5f,y+20*s,24*s,now?Gold:White,0,width-cap-9*s);
                Box(left+8*s,y+42*s,width-16*s,6*s,Navy,3*s);
                if(ready>0)Box(left+8*s,y+42*s,(width-16*s)*ready,6*s,full?Mint:Gold,3*s);
            }
        }
    }
}
