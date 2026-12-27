using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceHUD
    {
        // One set of strings per view, rebuilt only when the numbers change.
        sealed class TrickText
        {
            int step=-1, points=-1, tricks=-1, bank=-1;
            float room;
            public string Line="", Total="", Bank="";
            public float Bumped=-1;

            public void Read(SimKart k,float time,GUIStyle style,float wide)
            {
                bool fresh=k.ComboStep!=step;
                if(fresh)Bumped=time;
                if(fresh || wide!=room)
                {
                    step=k.ComboStep;
                    room=wide;
                    // The trick just done is the one to read, so the oldest
                    // names go first until the rest fits at a fair size.
                    int most=4;
                    style.fontSize=52;
                    do Line=k.ComboLine(most);
                    while(--most>0 && style.CalcSize(new GUIContent(Line)).x*TrickSize/52>room);
                }
                if(k.ComboPoints!=points || k.ComboTricks!=tricks)
                {
                    points=k.ComboPoints;
                    tricks=k.ComboTricks;
                    Total=Thousands(points)+" x "+Number(tricks);
                }
                if(k.BankedScore!=bank)
                {
                    bank=k.BankedScore;
                    Bank="+"+Thousands(bank);
                }
            }
        }
        // The smallest a line of several names may get.
        const float TrickSize=25;
        readonly TrickText[] tricks={new TrickText(),new TrickText(),new TrickText(),new TrickText()};

        internal static string Thousands(int n)=>n.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture);
        static string Praise(int score)=>score>=20000?"Legendary!":score>=9000?"Super!":score>=4000?"Sweet!":score>=1500?"Nice!":null;

        // The running combo sits over the lap strip, close to the kart. It
        // grows with every trick, pops when it is banked and drops away when
        // it is lost.
        void Combo(SimRace sim,SimKart k,int index,float x,float right,float bottom,float s)
        {
            float time=sim.Time, bank=time-k.BankedAt, bail=time-k.BailedAt, sketchy=time-k.SketchyAt;
            if(!k.ComboLive && bank>1.5f && bail>1.5f && sketchy>1.2f)return;
            var text=tricks[index];
            // In a narrow view the box with the next item reaches in from the
            // right at this height.
            float room=k.ReserveItem<0?700:Mathf.Min(700,2*((right-x)/s-336));
            text.Read(k,time,race,room);
            float y=bottom-146*s;
            if(k.ComboLive)
            {
                float pop=Mathf.Exp(-9*Mathf.Max(0,time-text.Bumped));
                float heat=Mathf.Clamp01(k.ComboTricks/6f);
                Label(race,text.Line,x,y,(31+5*pop)*s,White,3*s,room*s);
                Label(block,text.Total,x,y-41*s,(29+9*heat+9*pop)*s,Color.Lerp(Gold,Spark[3],heat*.8f),3*s,Mathf.Min(420,room)*s);
                return;
            }
            if(bail>=0 && bail<1.5f && bail<=bank)
            {
                // Gone before the points reach the lap strip.
                float drop=Mathf.Max(0,bail-.32f), shrink=Mathf.Clamp01((.92f-bail)*5);
                if(shrink>.05f)
                {
                    var at=new Vector2(x+26*s*Mathf.Sin(bail*46)*Mathf.Exp(-bail*7),y+(230*drop*drop-41)*s);
                    var level=Rotate(shrink,0,at);
                    Label(block,text.Total,at.x,at.y,34*s,RGB(0xa9b8d6),3*s,420*s);
                    GUI.matrix=level;
                }
                // Scale with the matrix. A new font size on every frame would
                // make the font draw all its letters again.
                float tilt=.16f*Mathf.Sin(bail*9)*Mathf.Exp(-bail*2.4f)-.05f;
                float size=Mathf.Min(1,bail*9)*(1+.35f*Mathf.Exp(-bail*8))*Mathf.Clamp01((1.5f-bail)*5);
                if(size<.08f)return;
                var old=Rotate(size*Mathf.Cos(tilt),size*Mathf.Sin(tilt),new Vector2(x,y-96*s));
                Label(race,"Bail!",x,y-96*s,66*s,RGB(0xff905d),5*s);
                GUI.matrix=old;
                return;
            }
            if(sketchy>=0 && sketchy<1.2f)
            {
                float shake=7*Mathf.Sin(sketchy*40)*Mathf.Exp(-sketchy*5);
                Label(race,"Sketchy!",x+shake*s,y-48*s,44*s,RGB(0xffb27a),4*s);
                if(bank>1.5f)return;
                y+=6*s;
            }
            if(bank<0 || bank>=1.5f)return;
            // Rise, swell, shrink away.
            float swell=1+.55f*Mathf.Exp(-bank*7)*Mathf.Cos(bank*17), leave=Mathf.Clamp01((1.5f-bank)*5);
            float lift=34*Mathf.SmoothStep(0,1,bank*1.4f);
            float scale=swell*leave;
            if(scale<.05f)return;
            string word=Praise(k.BankedScore);
            var matrix=Rotate(scale,0,new Vector2(x,y-(lift+20)*s));
            Label(block,text.Bank,x,y-(lift+6)*s,(word==null?36:45)*s,Gold,4*s);
            if(word!=null && sketchy>1.2f)
                Label(race,word,x,y-(lift+60)*s,46*s,k.BankedScore>=9000?Spark[3]:Mint,4*s);
            GUI.matrix=matrix;
        }

        // Fills with every banked combo. When it is full the next brake and
        // jump in the air is the driver's own move. Name the buttons only
        // while they do it. On the road a quiet mark says that it is ready.
        void StarMeter(SimRace sim,SimKart k,float x,float y,float s)
        {
            // Nobody can do it without a kart.
            bool ready=k.StarReady && !k.Running, open=SimRace.StarOpen(k);
            float pulse=open?.5f+.5f*Mathf.Sin(sim.Time*7):0;
            Box(x,y,346*s,46*s,open?Color.Lerp(Navy,RGB(0x7b4a00),pulse*.6f):Ink,19*s);
            if(!stars)stars=BakeStars();
            Star(ready?2:1,x+29*s,y+23*s,(36+6*pulse)*s);
            if(ready)
            {
                Label(race,open?"Star move! Brake + Jump":"Star move ready",x+196*s,y+22*s,27*s,Color.Lerp(Gold,White,pulse*.5f),0,280*s);
                return;
            }
            Box(x+56*s,y+15*s,272*s,16*s,Navy,7*s);
            float fill=272*k.StarPower*s;
            if(fill>1)Box(x+56*s,y+15*s,Mathf.Max(fill,12*s),16*s,Gold,7*s);
        }
    }
}
