using System;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        readonly Texture2D[] turnPrizes=new Texture2D[2];

        void CycleTurnDriver(int seat,int step)
        {
            int current=picks[seat],index=Array.IndexOf(lineup,current);
            int next=lineup[Mod(index+step,lineup.Length)];
            int other=Array.IndexOf(picks,next,0,count);
            if(other>=0)picks[other]=current;
            picks[seat]=next;
        }
        // One set of controls moves through the cards in player order.
        void TurnKartInput(int click)
        {
            if(input.Back){SelectionBack(0);return;}
            if(click>=0 && click<focus)
            {
                focus=click;
                for(int i=focus;i<count;i++)stages[i]=1;
                sound.Tone(1);
                return;
            }
            int dir=click==30+focus?-1:click==40+focus?1:input.X!=0?input.X:input.Y;
            if(input.Accept || click==focus)
            {
                Pick(focus,"confirm",1);
                if(page==Page.Karts)focus++;
            }
            else if(dir!=0)Pick(focus,"cycle",1,dir);
        }

        void DrawTurnReady()
        {
            Banner("Take turns",engineCC+"cc   /   Player "+(TurnIndex+1)+" of "+TurnCount);
            float x=left+96;
            int id=TurnDriver,pet=pets[id];
            Box(new Rect(x,175,1208,595),Panel,25);
            Box(new Rect(x+23,199,511,544),Paint(roster.Drivers[id].Color),20);
            Box(new Rect(x+88,670,375,40),Paint(0x031332,60),20);
            StandingDriver(id,x+241,688,426);
            if(pet>=0)Picture(petIcons[pet],x+422,574+Mathf.Sin(Age*3)*10,222);
            x+=562;
            Text(roster.Drivers[id].Name+"'s turn",new Rect(x,216,603,115),81,Sun);
            Text(roster.Courses[course].Name+"    /    "+SimRace.Laps+" laps",new Rect(x,322,603,56),36,Teal,body);
            Picture(KartIcon(id,selectedKarts[0]),x+84,412,100);
            Text(vehicleNames[selectedKarts[0]],new Rect(x+145,380,419,60),34,Foam);
            Bar(0,new Rect(x+20,461,563,87),"Race!",null,true);
            Bar(1,new Rect(x+20,566,563,70),"Steering assist    "+AssistLabel(0));
            Bar(2,new Rect(x+20,654,563,63),"Main menu");
            Footer(TurnIndex==0?"Pick Race when you're ready.":"Pass the controls, then pick Race.");
        }
        void DrawTurnResults()
        {
            float x=width-749+749*(1-Mathf.SmoothStep(0,1,Age*1.6f));
            Box(new Rect(x-15,54,741,785),Panel,24);
            Text("Family results",new Rect(x,71,705,90),66,Sun);
            Text(roster.Courses[course].Name+"   /   "+engineCC+"cc   /   "+TurnCount+" players",new Rect(x,163,705,56),34,Foam);
            int fastest=int.MaxValue,paint=0,stars=0;
            foreach(var result in turnResults)
            {
                fastest=Math.Min(fastest,Mathf.RoundToInt(result.Time*100));
                paint=Math.Max(paint,result.Tags);
                stars=Math.Max(stars,result.Stars);
            }
            float lap=partyEnabled?262:349,tags=partyEnabled?443:529;
            Text("Driver",new Rect(x,234,245,46),22,Teal,block);
            Text("Race time",new Rect(x+lap,234,161,46),22,Teal,block);
            Text("Tags",new Rect(x+tags,234,117,46),22,Teal,block);
            if(partyEnabled)Text("Stars",new Rect(x+573,234,118,46),22,Teal,block);
            for(int i=0;i<TurnCount;i++)
            {
                var row=turnResults[i];
                int id=row.Driver;
                float y=285+83*i;
                Box(new Rect(x+4,y,695,74),Tile,10);
                Box(new Rect(x+4,y+2,8,70),Paint(roster.Drivers[id].Color),5);
                Picture(portraits[id],x+56,y+36,80);
                Text(roster.Drivers[id].Name,new Rect(x+104,y,147,74),32,Foam,display,TextAnchor.MiddleLeft);
                if(Mathf.RoundToInt(row.Time*100)==fastest)Picture(turnPrizes[0],x+lap+28,y+37,68);
                Text(Clock(row.Time),new Rect(x+lap+61,y,104,74),30,Foam,body);
                if(row.Tags>0&&row.Tags==paint)Picture(turnPrizes[1],x+tags+26,y+37,68);
                Text(row.Tags.ToString(),new Rect(x+tags+59,y,51,74),31,Foam,body);
                if(partyEnabled)
                {
                    if(row.Stars>0&&row.Stars==stars)Picture(blockIcons[3],x+597,y+37,63);
                    Text(row.Stars+"/6",new Rect(x+626,y,66,74),30,Foam,body);
                }
            }
            Bar(0,new Rect(x+69,635,567,76),"Play again",null,true);
            Bar(1,new Rect(x+69,733,567,68),"Main menu");
        }
    }
}
