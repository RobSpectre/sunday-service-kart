using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        MatchMode match;
        int arena;
        bool ArenaGame=>match==MatchMode.Battle || match==MatchMode.Crown || match==MatchMode.TeamBattle;
        bool Paired=>match==MatchMode.Teams || match==MatchMode.TeamBattle;
        static readonly string[] MatchNames={"Race","Team race","Crown chase","Paint battle","Team battle"};
        static readonly string[] Rules={
            "Three laps. Use prizes and grab a blaster on foot.",
            "Six pairs. The first seat drives and the second shoots.",
            "Drive through the crown. Hold it for 30 seconds in total.",
            "Fight on foot or grab a ride. First to 10 KOs wins.",
            "One drives, one shoots. First crew to 10 KOs wins."
        };
        static readonly string[] Details={
            "Classic or Block Party, as set in the Clubhouse.",
            "P1 + P2, P3 + P4 and so on. A bot fills an empty seat.",
            "Shoot the carrier to knock it loose. Three minutes on the clock.",
            "Board at a square. Plant SAMs and ack-ack with R, Backspace or View.",
            "Drivers tap E, Right Ctrl or R3 at spawn to change vehicles."
        };
        static readonly int[] ArenaSkies={1,0,18,20};
        readonly SimArena[] plans=new SimArena[SimArena.Names.Length];
        string Venue=>ArenaGame?SimArena.Names[arena]:roster.Courses[course].Name;

        void ChooseMatch()
        {
            Banner("Choose a game",online?"ONLINE":count==1?"SOLO":"SPLIT SCREEN");
            for(int i=0;i<MatchNames.Length;i++)
            {
                float x=left+51,y=145+i*133;
                bool on=i==focus;
                var r=new Rect(x,y,1296,121);
                Hit(i,r);
                Box(r,on?Sun:Panel,19);
                Box(new Rect(x+9,y+9,373,103),on?Ink:Tile,14);
                Text(MatchNames[i],new Rect(x+18,y+9,355,103),47,on?Sun:Foam);
                Text(Rules[i],new Rect(x+412,y+9,852,57),34,on?Ink:Foam,display,TextAnchor.MiddleLeft);
                Text(Details[i],new Rect(x+412,y+62,852,47),27,on?Ink:Teal,body,TextAnchor.MiddleLeft);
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
            SelectionButton(NextButton,new Rect(x+230,698,398,100),online?"Create room":"Start match",true);
            Footer(Rules[(int)match]);
        }

        void MatchResults()
        {
            float x=width-590;
            Box(new Rect(x-18,41,584,800),Panel,22);
            Text(MatchNames[(int)match],new Rect(x,48,540,68),54,Sun);
            int stride=sim.Teams?2:1;
            for(int i=0;i<sim.Order.Length;i+=stride)
            {
                var k=sim.Karts[sim.Order[i]];
                var other=sim.Teams?sim.Karts[k.Seat+1]:null;
                float y=123+44*i,h=44*stride-4;
                bool mine=System.Array.IndexOf(locals,k)>=0 || other!=null && System.Array.IndexOf(locals,other)>=0;
                if(mine)Box(new Rect(x,y,536,h),Tile,9);
                Text(k.Place.ToString(),new Rect(x,y,54,h),28,i==0?Sun:Foam,block);
                Picture(portraits[k.Id],x+77,y+h/2,43);
                string name=roster.Drivers[k.Id].Name;
                if(other!=null)name+=" + "+roster.Drivers[other.Id].Name;
                Text(name,new Rect(x+108,y,258,h),32,mine?Teal:Foam,display,TextAnchor.MiddleLeft);
                string score=sim.Arena==null?(k.Finished<0?"—":Clock(k.Finished)):
                    sim.Crown?(k.Score/60f).ToString("0.00")+" s":k.Score+" KOs";
                Text(score,new Rect(x+363,y,152,h),30,i==0?Sun:Foam,body,TextAnchor.MiddleRight);
            }
            Text(Venue,new Rect(x,647,540,42),28,Teal);
            Bar(0,new Rect(x+8,696,521,58),room!=null?"Back to room":"Play again",null,true);
            if(room!=null)Bar(1,new Rect(x+8,767,521,56),"Main menu");
            else
            {
                Bar(1,new Rect(x+8,767,294,56),sim.Arena==null?"Next course":"Next arena");
                Bar(2,new Rect(x+319,767,210,56),"Menu");
            }
        }
    }
}
