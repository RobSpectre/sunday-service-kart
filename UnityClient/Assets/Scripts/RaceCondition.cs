using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceHUD
    {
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
            Label(race,value.ToString(),x+233*s,y+16*s,29*s,White);
        }

        void Condition(SimRace sim,SimKart k,int index,Rect pane,float right,float bottom,float s)
        {
            float time = sim.Time;
            Gauge("HP",k.Health,SimKart.MaxHealth,time-k.HurtAt,time-k.RepairedAt,Mint,
                right-277*s,bottom-184*s,s);
            Gauge("KART",k.Hull,SimKart.MaxHull,time-k.DentedAt,time-k.RepairedAt,Spark[1],
                right-285*s,bottom-146*s,s);
            if(time <= 0 || sim.Complete) return;
            float mid = pane.center.x;
            if (!k.Down)
            {
                string warning = null;
                if(k.StunnedUntil>time) warning = "STUNNED";
                foreach(var o in sim.Items)
                    if (o.Type==SimRace.Chaser && o.Target==k.Seat)
                        warning = "STORM CHASER   " + o.Life.ToString("0.0");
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
            var inReach=sim.LootTarget(k);
            foreach(var other in sim.Karts)
            {
                if(other==k || other.Finished>=0 || inReach==other) continue;
                bool loot=other.Down && !other.Looted;
                bool danger=!other.Running && other.Vehicle==SimRace.NewGlenn && other.Hull<=55;
                if(!loot && !danger && time-other.HurtAt>1.6f) continue;
                var p=camera.WorldToViewportPoint(new Vector3(other.X,other.Y+(other.Down?2.3f:4.35f),other.Z));
                if(p.z<=1 || p.z>62 || p.x<.09f || p.x>.91f || p.y<.23f || p.y>.85f)continue;
                var from=new SimPose{X=camera.transform.position.x,Y=camera.transform.position.y,Z=camera.transform.position.z};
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
            Label(race,"Crawl   /   "+left.ToString("0.0")+"s",x,bottom-84*s,43*s,Gold);
            Label(condensed,k.Looted?"Loot taken":"Move to avoid being looted",x,bottom-48*s,26*s,White);
            Tag(x-209*s,bottom-27*s,418*s*(1-left/(SimRace.CrawlTicks*SimRace.Dt)),8*s,Mint);
        }
    }
}
