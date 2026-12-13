using System;

namespace SundayServiceKart
{
    // One draw for the entire field. A protected race never consumes RNG.
    // Only human selections are passed in. Trials and non-rocket starts are exempt.
    public static class SimRocketChance
    {
        public static int Pick(int[] vehicles, int rest, Random random)
        {
            if(rest>0 || Array.IndexOf(vehicles,4)<0 || random.Next(5)!=0)return -1;
            int slot=random.Next(Array.FindAll(vehicles,id=>id==4).Length);
            for(int i=0;i<vehicles.Length;i++)
                if(vehicles[i]==4 && slot--==0)return i;
            return -1;
        }
        public static int AfterRace(int rest,int scheduled) => scheduled>=0?4:Math.Max(0,rest-1);
    }
}
