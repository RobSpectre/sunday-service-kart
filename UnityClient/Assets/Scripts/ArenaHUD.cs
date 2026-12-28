using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceHUD
    {
        Texture2D arenaPlan;
        void ArenaMap(SimRace sim,SimKart player,float x,float y,float side)
        {
            var arena=sim.Arena;
            if(!arenaPlan)
            {
                arenaPlan=Once("Arena "+arena.Index,()=>{
                    var pixels=new Color32[SimArena.Count];
                    for(int i=0;i<pixels.Length;i++)
                        pixels[i]=arena.Wall(i)?Ink:Color.Lerp(RGB(0x365789),Mint,.11f*arena.Top(i));
                    var result=Bake(pixels,SimArena.Side,SimArena.Side);
                    result.filterMode=FilterMode.Point;
                    return result;
                });
            }
            GUI.DrawTexture(new Rect(x,y,side,side),arenaPlan);
            float scale=side/(SimArena.Tile*SimArena.Side);
            Vector2 Pin(float a,float b)=>new Vector2(x+.5f*side+a*scale,y+.5f*side-b*scale);
            void Dot(Vector2 pos,float r,Color color)
            {
                Box(pos.x-r,pos.y-r,2*r,2*r,Ink,r);
                r*=.79f;
                Box(pos.x-r,pos.y-r,2*r,2*r,color,r);
            }
            if(sim.Battle)foreach(var slot in sim.Karts)
            {
                if(!sim.ParkedInBattle(slot))continue;
                var at=Pin(slot.ParkedPose.X,slot.ParkedPose.Z);
                float r=side*.045f;
                Box(at.x-r,at.y-r,2*r,2*r,Ink,r*.3f);
                Box(at.x-.75f*r,at.y-.75f*r,1.5f*r,1.5f*r,slot.Ride==BattleRide.Kart?Gold:White,r*.22f);
            }
            foreach(var k in sim.Karts)
            {
                if(k.Gunner)continue;
                bool mine=k==player || sim.CrewBattle && player!=null && k.Seat/2==player.Seat/2;
                if(sim.LauncherActive(k))Dot(Pin(k.Launcher.X,k.Launcher.Z),side*.024f,mine?Mint:Gold);
                if(!mine && k.Respawn==0)Dot(Pin(k.X,k.Z),side*(k.Chopper?.043f:.028f),paint[k.Id]);
            }
            if(sim.Crown)Dot(Pin(sim.CrownAt.X,sim.CrownAt.Z),side*.059f,Gold);
            if(player==null)return;
            var p=Pin(player.X,player.Z);
            Dot(p,side*.036f,White);
            var dir=new Vector2(Mathf.Sin(player.Heading),-Mathf.Cos(player.Heading));
            Dot(p+dir*(side*.055f),side*.019f,White);
        }

        void ArenaPanel(SimRace sim,SimKart k,int index,bool waiting,bool rear,Rect pane,float s)
        {
            float x=pane.x+24*s,y=pane.y+23*s,right=pane.xMax-24*s,bottom=pane.yMax-24*s;
            float center=pane.center.x;
            var best=sim.Karts[sim.Order[0]];
            if(!waiting && sim.Time>0)TaggedRacers(sim,k,index,pane,s);
            Tag(x,y,349*s,62*s,Ink);
            Label(block,Players[index],x+43*s,y+31*s,29*s,Mint);
            Label(condensed,driverNames[k.Id],x+145*s,y+31*s,31*s,White);
            Label(race,sim.Crown?(k.Score/60f).ToString("0.0")+" s":Number(k.Score)+" KO",x+269*s,y+30*s,34*s,Gold,0,108*s);
            Tag(x,y+68*s,349*s,48*s,Ink);
            HealthBar(sim.CrewBattle?"Crew HP":sim.Crown?"Kart HP":"HP",!sim.Battle?k.KartHP:k.DriverHP,x+2*s,y+92*s,s,Mint);
            string key=Device(index)>0?"R3":Device(index)==Controls.Arrows?"RIGHT CTRL":"E";
            if(sim.CrewBattle)
            {
                var mate=sim.Karts[k.Seat^1];
                Tag(x,y+118*s,349*s,48*s,Ink);
                Label(block,(k.Gunner?"GUNNER":"DRIVER")+"   +   "+driverNames[mate.Id],x+174*s,y+142*s,22*s,Mint,0,320*s);
            }
            if(sim.Battle && !k.Running)
            {
                Tag(x,y+118*s,349*s,48*s,Ink);
                HealthBar("Kart HP",k.KartHP,x+2*s,y+142*s,s,Gold);
            }
            Tag(center-170*s,y,340*s,101*s,Ink);
            DrawClock(SimRace.MatchSeconds-Mathf.Max(0,sim.Time),center,y+30*s,38*s);
            string lead=sim.Crown?(sim.Carrier<0?"GET THE CROWN":sim.Carrier==k.Seat?"KEEP THE CROWN":
                "CHASE  "+driverNames[sim.Karts[sim.Carrier].Id]):driverNames[best.Id]+"   "+Number(best.Score)+" / 10";
            Label(block,lead,center,y+74*s,23*s,Gold,0,314*s);
            Flush();
            ArenaMap(sim,k,right-232*s,y,232*s);
            if(k.Respawn!=0)
            {
                Label(race,"SPLAT!",center,pane.center.y-58*s,82*s,Gold,5*s);
                Label(block,"RESPAWNING",center,pane.center.y+15*s,27*s,White,3*s);
                return;
            }
            if(sim.Time>=0 && !waiting)
            {
                if(!sim.CrewBattle || k.Gunner)
                {
                    if(!rear)PaintSight(k,index,pane,s);
                    PaintButton(sim,k,index,right,bottom,s);
                }
                if(sim.CrewBattle && k.Gunner)
                {
                    Box(right-334*s,bottom-134*s,334*s,42*s,Ink,13*s);
                    Label(block,key+"   FACE REAR",right-167*s,bottom-113*s,21*s,White,0,316*s);
                }
                if(sim.Battle && !k.Flying)
                {
                    if(k.Running)FootMoves(sim,k,index,right,bottom,s);
                    var pickup=sim.NearbyBattleKart(k);
                    bool near=pickup!=null;
                    string action=k.Chopper?(k.Landing?"CLIMB":"LAND"):!k.Running?"EXIT "+SimRace.RideName(k.Ride):
                        near?"TAKE "+SimRace.RideName(pickup.Ride):"SWITCH BLASTER";
                    Box(right-334*s,bottom-134*s,334*s,42*s,near?Gold:Ink,13*s);
                    Label(block,key+"   "+action,right-167*s,bottom-113*s,21*s,near?Ink:White,0,316*s);
                    if(near)
                    {
                        string cycle=Device(index)>0?"LB":Device(index)==Controls.Arrows?"DELETE":"X";
                        Label(block,cycle+"   SWITCH BLASTER",x+169*s,bottom-101*s,22*s,White,2*s,324*s);
                    }
                }
            }
            if(!sim.Crown && !k.Gunner && !k.Flying && !k.Chopper)
            {
                string deploy=Device(index)>0?"VIEW":Device(index)==Controls.Arrows?"BACKSPACE":"R";
                string next=k.PlacedAt==0 || k.AckAck?"SAM":"ACK-ACK";
                int wait=SimRace.ReloadTicks-(sim.Tick-k.PlacedAt);
                string hint=k.PlacedAt!=0 && wait>0?next+"   "+Number((wait+59)/60)+" s":deploy+"   DEPLOY "+next;
                float line=bottom-(sim.Battle && k.Running?164:113)*s;
                Box(x,line-21*s,338*s,42*s,Ink,13*s);
                Label(block,hint,x+169*s,line,21*s,sim.CanDeploy(k)?Mint:White,0,320*s);
            }
            if(sim.CrewBattle && !k.Gunner)
            {
                bool pick=sim.ChoosingRide(k);
                Box(right-368*s,bottom-89*s,368*s,89*s,pick?Gold:Ink,18*s);
                Label(race,SimRace.RideName(k.Ride),right-184*s,bottom-62*s,34*s,pick?Ink:Gold);
                Label(block,pick?key+"   CHANGE RIDE":"STEER   /   DRIVE",right-184*s,bottom-25*s,21*s,pick?Ink:White,0,344*s);
            }
            Tag(x,bottom-74*s,338*s,74*s,Ink);
            Label(race,sim.Crown?"Hold for 30 seconds":"First to 10 KOs",x+169*s,bottom-38*s,34*s,White,0,315*s);
            if(sim.Time<.8f || waiting)Call(sim,k,waiting,pane,s);
            else if(k.MessageUntil>sim.Time)Label(race,k.Message,center,y+150*s,37*s,Gold,3*s);
        }
    }
}
