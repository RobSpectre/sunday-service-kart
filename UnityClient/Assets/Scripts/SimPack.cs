using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        // A dozen rivals share the full width of the road. Each weaves about
        // its own part of the pavement instead of one racing line.
        static float RivalLine(SimKart r) =>
            1.15f*(r.Strategy%5-2) + 2.2f*Sin(r.Distance*.014f + r.Strategy*3.77f);

        // Lean away from anyone alongside, so a pass or a crowded first bend
        // spreads out before the bumpers meet. Make way for a faster player
        // coming up behind, even one who only holds the gas.
        float ElbowRoom(SimKart r, float lane)
        {
            foreach (SimKart other in Karts)
            {
                if (other == r || other.Exploring || other.Running || other.Cut >= 0 || other.Finished >= 0) continue;
                float gap = Gap(other.Distance-r.Distance);
                bool yield = gap < -4.4f && gap > -15 && !other.CPU && other.Speed*Way(other) > r.Speed+1;
                if (!yield && (gap < -4.4f || gap > 5.6f)) continue;
                float side = r.Lane-other.Lane;
                if (Math.Abs(side) > 3.1f) continue;
                bool right = side == 0 ? r.Seat > other.Seat : side > 0;
                lane = right ? Math.Max(lane,other.Lane+3.3f) : Math.Min(lane,other.Lane-3.3f);
            }
            return Clamp(lane,-6.4f,6.4f);
        }
    }
}
