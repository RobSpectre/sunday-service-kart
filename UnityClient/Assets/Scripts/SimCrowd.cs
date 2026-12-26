using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        static SimPose Between(SimPose from, SimPose to, float u)
        {
            return new SimPose {
                X = from.X + u*(to.X-from.X),
                Z = from.Z + u*(to.Z-from.Z),
                Y = from.Y + u*(to.Y-from.Y)
            };
        }

        // Baked audience anchors predate the solid world. Move only those
        // caught in a footprint, preserving the platform under the band.
        internal SimPose AudienceAnchor(SimPose p, float yaw, bool stage)
        {
            if (stage)
            {
                // The stage's level collision deck spans a sloping mesh.
                if (SolidAt(p.X,p.Y,p.Z) && !SolidAt(p.X,p.Y+.36f,p.Z)) p.Y+=.36f;
                return p;
            }
            if (!SolidAt(p.X,p.Y,p.Z) && DryLand(p.X,p.Z)) return p;
            for (int ring=1; ring<=7; ring++)
                for (int direction=0; direction<12; direction++)
                {
                    float angle=yaw + direction*Tau/12;
                    var q=TerrainPose(p.X+ring*Sin(angle),p.Z+ring*Cos(angle),yaw,p.Y);
                    if (Math.Abs(q.Y-p.Y)>1.5f || !DryLand(q.X,q.Z) || SolidAt(q.X,q.Y,q.Z,.85f)) continue;
                    if (RoadEdge(At(q.X,q.Z),q.X,q.Z,out _,q.Y)>=-3.8f) return q;
                }
            return p;
        }

    }
}
