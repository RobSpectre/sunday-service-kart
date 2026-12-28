using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        MatchMode match;
        int arena;
        bool playersOnly;
        string RaceBots=>playersOnly?"Off":"On";
        bool ArenaGame=>match==MatchMode.Battle || match==MatchMode.Crown || match==MatchMode.TeamBattle;
        bool Paired=>match==MatchMode.Teams || match==MatchMode.TeamBattle;
        static readonly string[] MatchNames={"Race","Team race","Crown chase","Paint battle","Team battle"};
        static readonly string[] Rules={
            "Three laps. Use prizes and grab a blaster on foot.",
            "Six pairs. The first seat drives and the second shoots.",
            "Drive with the crown for 30 seconds to win.",
            "Fight on foot or grab a ride. First to 10 KOs wins.",
            "Human crews only. First crew to 10 KOs wins."
        };
        static readonly string[] Details={
            "Classic or Block Party, as set in the Clubhouse.",
            "P1 + P2, P3 + P4 and so on. The second player shoots.",
            "Aim straight. Hit the carrier to steal it. Parking drops it.",
            "Players only. Collect blasters at the colored stands.",
            "Pairs share a ride. An unpaired player drives and fires."
        };
        static readonly int[] ArenaSkies={1,0,18,20};
        readonly SimArena[] plans=new SimArena[SimArena.Names.Length];
        string Venue=>ArenaGame?SimArena.Names[arena]:roster.Courses[course].Name;

        void ChooseMatch()
        {
            Banner("Choose a game",ChoosingRoom?"Share code    "+lobby.code:online?"ONLINE":count==1?"SOLO":"SPLIT SCREEN");
            for(int i=0;i<RowCount();i++)
            {
                float x=left+51,y=139+i*(online?96:112);
                if(i==RowCount()-1)
                {
                    Bar(i,new Rect(x,y,1296,online?87:98),"Race bots",RaceBots);
                    continue;
                }
                bool cup=i==MatchNames.Length;
                bool on=i==focus;
                var r=new Rect(x,y,1296,online?89:103);
                Hit(i,r);
                Box(r,on?Sun:Panel,19);
                Box(new Rect(x+9,y+9,373,r.height-18),on?Ink:Tile,14);
                Text(cup?"Circuit":MatchNames[i],new Rect(x+18,y+9,355,r.height-18),47,on?Sun:Foam);
                Text(cup?"Race every track in a cup and earn points.":Rules[i],new Rect(x+412,y+5,852,49),34,on?Ink:Foam,display,TextAnchor.MiddleLeft);
                Text(cup?"Choose a cup after picking your kart. Rounds start automatically.":Details[i],new Rect(x+412,y+48,852,38),27,on?Ink:Teal,body,TextAnchor.MiddleLeft);
            }
            Footer("Up / down    Choose game      Enter / B    Pick drivers");
        }

        void Plan(int index,float x,float y,float size)
        {
            var a=plans[index]??(plans[index]=new SimArena(index));
            float side=size/SimArena.Side;
            Box(new Rect(x,y,size,size),Ink,10);
            for(int i=0;i<SimArena.Count;i++)
            {
                if(a.Wall(i))continue;
                Color tint=Color.Lerp(Paint(0x2960a6),Teal,.12f+.17f*a.Top(i));
                if(a.Roof(i))tint=Paint(0xcf83fc);
                if(i==SimArena.Center && match==MatchMode.Crown)tint=Sun;
                if(match==MatchMode.Battle)
                    for(int pad=0;pad<SimRace.PadCount;pad++)if(i==a.KartPad(pad))tint=pad<4?Sun:Foam;
                Box(new Rect(x+i%SimArena.Side*side,y+(SimArena.Side-1-i/SimArena.Side)*side,side+.25f,side+.25f),tint);
            }
        }

        void Arenas()
        {
            float x=left+50;
            Box(new Rect(x,149,640,652),Panel,20);
            Plan(arena,x+81,172,478);
            Text(SimArena.Names[arena],new Rect(x+8,650,624,77),51,Sun);
            Text(SimArena.Tips[arena],new Rect(x+20,727,600,49),28,Foam,body);
            x+=664;
            for(int i=0;i<SimArena.Names.Length;i++)
            {
                var r=new Rect(x,149+130*i,628,115);
                Box(r,arena==i?Sun:Tile,16);
                Plan(i,x+16,r.y+9,97);
                Text(SimArena.Names[i],new Rect(x+135,r.y,470,115),41,arena==i?Ink:Foam,display,TextAnchor.MiddleLeft);
                Hit(10+i,r);
            }
            SelectionButton(BackButton,new Rect(x,698,208,100),"<   Back");
            SelectionButton(NextButton,new Rect(x+230,698,398,100),online?"Ready":"Start match",true);
            Footer("Purple = overhead cover    /    Hold jump to charge, release to launch");
        }

        void MatchResults()
        {
            float x=width-590;
            Box(new Rect(x-18,41,584,800),Panel,22);
            Text(MatchNames[(int)match],new Rect(x,48,540,68),54,Sun);
            int stride=sim.Teams?2:1;
            for(int i=0;i<sim.Order.Length;i++)
            {
                var k=sim.Karts[sim.Order[i]];
                if(k.Gunner)continue;
                var other=sim.Teams && k.Seat+1<sim.Karts.Length?sim.Karts[k.Seat+1]:null;
                float y=123+44*(k.Place-1)*stride,h=44*stride-4;
                bool mine=System.Array.IndexOf(locals,k)>=0 || other!=null && System.Array.IndexOf(locals,other)>=0;
                if(mine)Box(new Rect(x,y,536,h),Tile,9);
                Text(k.Place.ToString(),new Rect(x,y,54,h),28,i==0?Sun:Foam,block);
                Picture(portraits[k.Id],x+77,y+h/2,43);
                string Name(SimKart driver)=>roster.Drivers[driver.Id].Name+(sim.IsBot(driver)?" [BOT]":"");
                string name=Name(k);
                if(other!=null)name+=" + "+Name(other);
                Text(name,new Rect(x+108,y,258,h),32,mine?Teal:Foam,display,TextAnchor.MiddleLeft);
                string score=sim.Arena==null?(k.Finished<0?"—":Clock(k.Finished)):
                    sim.Crown?(k.Score/60f).ToString("0.00")+" s":k.Score+(k.Score==1?" KO":" KOs");
                Text(score,new Rect(x+363,y,152,h),30,i==0?Sun:Foam,body,TextAnchor.MiddleRight);
            }
            Text(Venue,new Rect(x,647,540,42),28,Teal);
            if(Continuous)Text(NextRaceLabel(),new Rect(x+8,696,521,58),39,Teal);
            else Bar(0,new Rect(x+8,696,521,58),room!=null?"Back to room":"Play again",null,true);
            if(room!=null)Bar(1,new Rect(x+8,767,521,56),"Main menu");
            else
            {
                Bar(1,new Rect(x+8,767,294,56),sim.Arena==null?"Next course":"Next arena");
                Bar(2,new Rect(x+319,767,210,56),"Menu");
            }
        }
    }
}
