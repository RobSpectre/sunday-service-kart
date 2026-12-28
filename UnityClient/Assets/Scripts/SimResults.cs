using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        public bool FollowHost;
        public int[] LiveScores()
        {
            var board=new int[2*Karts.Length];
            foreach(var k in Karts)
            {
                board[2*k.Seat]=k.Score;
                board[2*k.Seat+1]=k.PaintTags;
            }
            return board;
        }

        public void ApplyScores(int[] board,int carrier)
        {
            if(Arena==null || board==null || board.Length!=2*Karts.Length || carrier< -1 || carrier>=Karts.Length)return;
            foreach(var k in Karts)
            {
                k.Score=board[2*k.Seat];
                k.PaintTags=board[2*k.Seat+1];
            }
            if(Carrier!=carrier)
            {
                if(carrier<0 && Carrier>=0)CrownAt=TerrainPose(Karts[Carrier].X,Karts[Carrier].Z,0);
                Carrier=carrier;
            }
            Rank();
        }

        // A single ordered snapshot is published by the room. Avoid comparing
        // floating point times or breaking ties independently on each device.
        public int[] ResultRows()
        {
            var rows=new int[Order.Length*6];
            for(int i=0;i<Order.Length;i++)
            {
                var k=Karts[Order[i]];
                int at=i*6;
                rows[at]=k.Id;
                rows[at+1]=k.Finished<0 ? -1-(int)Clamp(100*k.RaceDistance/RaceLength,0,99) :
                    (int)Math.Round(k.Finished*1000);
                rows[at+2]=k.PaintTags;
                rows[at+3]=k.Stars;
                rows[at+4]=k.HighFives;
                rows[at+5]=k.Score;
            }
            return rows;
        }

        public bool AcceptResults(int[] rows)
        {
            if(rows==null || rows.Length!=6*Karts.Length)return false;
            int seen=0,crew=0;
            for(int i=0;i<Order.Length;i++)
            {
                int at=i*6,id=rows[at];
                if(id<0 || id>=DriverCount || (seen & (1<<id))!=0)return false;
                int seat=Array.FindIndex(Karts,k=>k.Id==id);
                if(seat<0)return false;
                seen|=1<<id;
                Order[i]=seat;
                var driver=Karts[seat];
                if(!driver.Gunner)crew++;
                driver.Place=Teams?crew:i+1;
                driver.Finished=rows[at+1]<0?-1:rows[at+1]/1000f;
                driver.PaintTags=rows[at+2];
                driver.Stars=rows[at+3];
                driver.HighFives=rows[at+4];
                driver.Score=rows[at+5];
            }
            Complete=true;
            return true;
        }
    }
}
