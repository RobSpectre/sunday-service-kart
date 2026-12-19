using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceHUD
    {
        // Bake the same slanted plates as the gauges at twice HUD size.
        // The two rows hold the filled and empty strips. Split between
        // pips to show any number of hits with at most two submissions.
        const int PipStep = 36, PipHeight = 19, StripWidth = PipStep * SimRace.EjectAt + 2;
        static Texture2D BakeDamage(Color32[] plate)
        {
            const int width = StripWidth * 2;
            var pixels = new Color32[width * PipHeight * 4];
            void Stamp(int left, int bottom, int w, int h, Color32 tint)
            {
                for (int y = 0; y < h*2; y++)
                    for (int x = 0; x < w*2; x++)
                    {
                        int px = (2*x+1)*PlateWidth/(4*w), py = (2*y+1)*PlateHeight/(4*h);
                        var tone = plate[py*PlateWidth+px];
                        if (tone.a == 0) continue;
                        pixels[(2*bottom+y)*width+2*left+x] = new Color32(
                            (byte)(tint.r*tone.r/255), (byte)(tint.g*tone.g/255), (byte)(tint.b*tone.b/255), 255);
                    }
            }
            for (int i = 0; i < SimRace.EjectAt; i++)
                for (int row = 0; row < 2; row++)
                {
                    Stamp(i*PipStep,row*PipHeight,38,PipHeight,Ink);
                    Stamp(i*PipStep+4,row*PipHeight+4,30,11,row==0 ? Red : RGB(0x475779));
                }
            return Bake(pixels,width,PipHeight*4);
        }

        void DamagePips(float x,float y,float s,int marks)
        {
            float filled = marks >= SimRace.EjectAt ? StripWidth : marks*PipStep;
            float u = filled / StripWidth;
            if (filled > 0) GUI.DrawTextureWithTexCoords(
                new Rect(x,y,filled*s,PipHeight*s),damage,new Rect(0,0,u,.5f));
            if (filled < StripWidth) GUI.DrawTextureWithTexCoords(
                new Rect(x+filled*s,y,(StripWidth-filled)*s,PipHeight*s),damage,new Rect(u,.5f,1-u,.5f));
        }

        // Stack the condition meters on the slanted speed plate. Each row
        // keeps its own number and a flash that decays after an impact.
        void Gauge(string title, int value, int max, float hurt, float heal, Color color,
            float x, float y, float s)
        {
            float fill = (float)value/max;
            Color hue = fill <= .25f ? RGB(0xff5745) : fill <= .5f ? Gold : color;
            if(hurt >= 0 && hurt < .34f) hue = Color.Lerp(White,Red,hurt/.34f);
            else if(heal >= 0 && heal < .58f) hue = Color.Lerp(White,Mint,heal/.58f);
            Tag(x,y,278*s,36*s,Ink);
            Label(condensed,title,x+43*s,y+17*s,25*s,hue);
            Tag(x+80*s,y+9*s,126*s,18*s,RGB(0x43577b));
            Tag(x+80*s,y+9*s,126*s*fill,18*s,hue);
            Label(race,Number(value),x+233*s,y+16*s,29*s,White);
        }

        void TaserLock(SimRace sim,SimKart target,int index,Rect pane,float s)
        {
            if(target==null)return;
            var screen=world.View(index).WorldToViewportPoint(new Vector3(target.X,target.Y+1.61f,target.Z));
            if(screen.z<=0 || screen.x<.085f || screen.x>.915f || screen.y<.11f || screen.y>.78f)return;
            float x=pane.x+screen.x*pane.width,y=pane.yMax-screen.y*pane.height;
            float half=s*(52+4*Mathf.Sin(8*sim.Time));
            GUI.DrawTexture(new Rect(x-half,y-half,half*2,half*2),lockSight);
            Tag(x-67*s,y-half-29*s,134*s,31*s,Ink);
            Label(block,"LOCK",x,y-half-14*s,19*s,Spark[1]);
        }

        void Condition(SimRace sim,SimKart k,SimKart inReach,int index,Rect pane,float right,float bottom,float s)
        {
            float time = sim.Time;
            Gauge("HP",k.Health,SimKart.MaxHealth,time-k.HurtAt,time-k.RepairedAt,Mint,
                right-277*s,bottom-184*s,s);
            if(k.Armor>0)Gauge("ARMOR",k.Armor,SimKart.MaxArmor,time-k.HurtAt,-1,RGB(0x60baff),
                right-269*s,bottom-222*s,s);
            if(!k.Running || k.Parked!=null)Gauge("KART",k.Hull,SimKart.MaxHull,time-k.DentedAt,time-k.RepairedAt,Spark[1],
                right-285*s,bottom-146*s,s);
            if(time <= 0 || sim.Complete) return;
            float mid = pane.center.x;
            if (!k.Down)
            {
                string warning = null;
                if(k.StunnedUntil>time) warning = "STUNNED";
                foreach(var o in sim.Items)
                {
                    if (o.Type==SimRace.Chaser && o.Target==k.Seat)
                    {
                        warning = "STORM CHASER   " + o.Life.ToString("0.0");
                        break;
                    }
                    if(warning!=null || o.Type!=SimRace.Mine || o.Age<SimRace.MineArming || k.Running)continue;
                    float x=o.X-k.X,z=o.Z-k.Z;
                    if(x*x+z*z>41*41 || Mathf.Abs(o.Y-k.Y)>3)continue;
                    float sin=Mathf.Sin(k.Motion),cos=Mathf.Cos(k.Motion);
                    if(x*sin+z*cos<0)continue;
                    float side=x*cos-z*sin;
                    if(Mathf.Abs(side)>4.8f)continue;
                    if(sim.ClearFraction(new SimPose{X=k.X,Y=k.Y+1,Z=k.Z},
                        new SimPose{X=o.X,Y=o.Y,Z=o.Z})<1)continue;
                    warning=side<-1.6f?"MINE LEFT":side>1.6f?"MINE RIGHT":"MINE AHEAD";
                }
                if(warning!=null)
                {
                    float y=pane.y+pane.height*.13f;
                    Tag(mid-164*s,y-26*s,328*s,52*s,Ink);
                    Label(block,warning,mid,y,24*s,Gold);
                }
            }
            // World pins are projected through this player's own camera.
            // Keep empty scenery and healthy distant racers uncluttered.
            var camera = world.View(index);
            foreach(var other in sim.Karts)
            {
                if(other==k || other.Finished>=0 || inReach==other) continue;
                bool loot=other.Down && !other.Looted;
                bool danger=!other.Running && other.Vehicle==SimRace.NewGlenn && other.Hull<=55;
                if(!loot && !danger && time-other.HurtAt>1.6f) continue;
                var p=camera.WorldToViewportPoint(new Vector3(other.X,other.Y+(other.Down?2.3f:4.35f),other.Z));
                if(p.z<=1 || p.z>62 || p.x<.09f || p.x>.91f || p.y<.23f || p.y>.85f)continue;
                var origin=camera.transform.position;
                var from=new SimPose{X=origin.x,Y=origin.y,Z=origin.z};
                if(sim.CameraFraction(from,new SimPose{X=other.X,Y=other.Y+1.4f,Z=other.Z})<.99f)continue;
                float x=pane.x+p.x*pane.width, y=pane.y+(1-p.y)*pane.height;
                if(loot || danger)
                {
                    Tag(x-66*s,y-19*s,132*s,37*s,Ink);
                    Label(block,loot?"LOOT":"DANGER",x,y,22*s,loot?Gold:RGB(0xff7040));
                }
                else if(!other.Down)
                {
                    Tag(x-62*s,y,124*s,17*s,Ink);
                    Tag(x-59*s,y+3*s,118*s*other.Health/SimKart.MaxHealth,11*s,Mint);
                }
            }
        }

        void CrawlStatus(SimRace sim, SimKart k, float x, float bottom, float s)
        {
            float left=(k.ReviveTick-sim.Tick)*SimRace.Dt;
            Tag(x-237*s,bottom-116*s,474*s,96*s,Ink);
            Label(race,"Respawn   /   "+left.ToString("0.0")+"s",x,bottom-84*s,36*s,Gold);
            Label(condensed,k.Looted?"Lap 1 on foot   /   Loot taken":"Lap 1 on foot   /   Crawl away from looters",x,bottom-48*s,24*s,White);
            Tag(x-209*s,bottom-27*s,418*s*(1-left/(SimRace.CrawlTicks*SimRace.Dt)),8*s,Mint);
        }
    }
}
