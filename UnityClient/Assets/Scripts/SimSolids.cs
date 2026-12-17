using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Interleaved X,Z,half width/depth,yaw,base,top,kind from the mesh export.
    [Serializable] public sealed class SimScenery
    {
        public float[] boxes;
    }

    public sealed partial class SimRace
    {
        // The fixed-step world owns these volumes, including on a remote seat.
        // No Unity trigger callbacks, render ordering or camera visibility tests.
        struct Solid
        {
            public float X, Z, W, D, C, S, Bottom, Top;
            public int Kind, ExitSide;
        }
        readonly List<Solid> blocks = new List<Solid>();
        readonly Dictionary<long,List<int>> blockCells = new Dictionary<long,List<int>>();
        const int ItemWall = -1;
        int itemWallCount;
        public int SolidCount => blocks.Count-itemWallCount;

        void LoadSolids()
        {
            var b = Track.Scenery?.boxes;
            if (b == null) return;
            if (b.Length % 8 != 0) throw new ArgumentException("Incomplete scenery footprint");
            for (int i=0; i<b.Length; i+=8)
                AddSolid(b[i],b[i+1],b[i+2],b[i+3],b[i+4],b[i+5],b[i+6],(int)b[i+7]);
        }

        internal void AddSolid(float x,float z,float w,float d,float yaw,float bottom,float top,int kind=1,int exitSide=0)
        {
            if (w<=0 || d<=0 || top<=bottom) throw new ArgumentException("Invalid scenery dimensions");
            float c=Cos(yaw), s=Sin(yaw);
            int index=blocks.Count;
            blocks.Add(new Solid { X=x,Z=z,W=w,D=d,C=c,S=s,Bottom=bottom,Top=top,Kind=kind,ExitSide=exitSide });
            float rx=Math.Abs(c)*w+Math.Abs(s)*d, rz=Math.Abs(s)*w+Math.Abs(c)*d;
            int right=CellOf(x+rx), end=CellOf(z+rz);
            for (int i=CellOf(x-rx);i<=right;i++)
                for (int j=CellOf(z-rz);j<=end;j++)
                {
                    long key=Key(i,j);
                    if (!blockCells.TryGetValue(key,out var cell)) blockCells[key]=cell=new List<int>();
                    cell.Add(index);
                }
        }

        void AddShelters()
        {
            foreach (var f in Finds)
            {
                if (!f.Indoor) continue;
                // Match the two siding meshes and canopy in HideoutView.
                // Leave both the front and the rear doorway unobstructed.
                for (int side=-1;side<=1;side+=2)
                    AddSolid(f.X+side*3.38f*Cos(f.Yaw),f.Z-side*3.38f*Sin(f.Yaw),
                        .22f,3.06f,f.Yaw,f.Y-.7f,f.Y+4.35f,4,side);
                AddSolid(f.X,f.Z,3.67f,3.3f,f.Yaw,f.Y+3.65f,f.Y+4.82f,4);
            }
        }

        public bool SolidAt(float x,float y,float z,float radius=.55f)
        {
            for (int i=CellOf(x-radius);i<=CellOf(x+radius);i++)
                for (int j=CellOf(z-radius);j<=CellOf(z+radius);j++)
                {
                    if (!blockCells.TryGetValue(Key(i,j),out var cell)) continue;
                    foreach (int n in cell)
                    {
                        Solid b=blocks[n];
                        if (b.Kind==ItemWall || y+2.05f<=b.Bottom || y+.12f>=b.Top) continue;
                        float dx=x-b.X, dz=z-b.Z;
                        if (Math.Abs(dx*b.C-dz*b.S)<=b.W+radius && Math.Abs(dx*b.S+dz*b.C)<=b.D+radius) return true;
                    }
                }
            return false;
        }

        // Clip this segment against each pair of planes in box-local space.
        // The leading plane supplies the world-space normal for wall sliding.
        static bool Slab(float p,float v,float half,float ax,float az,
            ref float lo,ref float hi,ref float nx,ref float nz)
        {
            if (Math.Abs(v)<.000001f) return Math.Abs(p)<half;
            float sign=v>0 ? -1 : 1;
            float enter=(sign*half-p)/v, leave=(-sign*half-p)/v;
            if (enter>lo) { lo=enter; nx=ax*sign; nz=az*sign; }
            hi=Math.Min(hi,leave);
            return lo<=hi;
        }

        float Trace(SimPose a,SimPose end,float radius,float above,float below,float length,
            float heading,bool camera,out float nx,out float nz,bool item=false)
        {
            float dx=end.X-a.X,dy=end.Y-a.Y,dz=end.Z-a.Z;
            float fx=length==0 ? 0 : Sin(heading)*length, fz=length==0 ? 0 : Cos(heading)*length;
            float pad=radius+length, best=1;
            nx=nz=0;
            int lastX=CellOf(Math.Max(a.X,end.X)+pad),lastZ=CellOf(Math.Max(a.Z,end.Z)+pad);
            for (int i=CellOf(Math.Min(a.X,end.X)-pad);i<=lastX;i++)
                for (int j=CellOf(Math.Min(a.Z,end.Z)-pad);j<=lastZ;j++)
                {
                    if (!blockCells.TryGetValue(Key(i,j),out var cell)) continue;
                    foreach (int n in cell)
                    {
                        Solid b=blocks[n];
                        // Shelter meshes already cut away for the player's view.
                        if ((camera && b.Kind==4) || (!item && b.Kind==ItemWall)) continue;
                        float lower=b.Bottom-above, upper=b.Top+below;
                        if (Math.Max(a.Y,end.Y)<=lower || Math.Min(a.Y,end.Y)>=upper) continue;
                        float w=b.W+radius+Math.Abs(fx*b.C-fz*b.S);
                        float d=b.D+radius+Math.Abs(fx*b.S+fz*b.C);
                        float x=a.X-b.X,z=a.Z-b.Z;
                        float u=x*b.C-z*b.S,v=x*b.S+z*b.C;
                        // Only movement can exit a barn through the inside face.
                        // Camera and visibility queries still see both sides.
                        bool body=below<0;
                        if (body && b.ExitSide!=0 && u*b.ExitSide<=0 && (dx*b.C-dz*b.S)*b.ExitSide>0) continue;
                        float t=-float.MaxValue, far=best, hitX=0,hitZ=0;
                        if (!Slab(u,dx*b.C-dz*b.S,w,b.C,-b.S,ref t,ref far,ref hitX,ref hitZ) ||
                            !Slab(v,dx*b.S+dz*b.C,d,b.S,b.C,ref t,ref far,ref hitX,ref hitZ) ||
                            !Slab(a.Y-(upper+lower)*.5f,dy,(upper-lower)*.5f,0,0,ref t,ref far,ref hitX,ref hitZ) ||
                            far<=0 || t>=best) continue;
                        if (t<0)
                        {
                            if (!body) return 0;
                            // A body already inside the real footprint may leave
                            // by any face. Keep the guard on exterior padding so
                            // rotating next to a wall cannot push through it.
                            if (Math.Abs(u)<b.W && Math.Abs(v)<b.D) continue;
                            // Rotation or an ejection can start us just inside the
                            // expanded face. Always permit a move back out.
                            if (w-Math.Abs(u)<d-Math.Abs(v))
                            { hitX=b.C*Math.Sign(u); hitZ=-b.S*Math.Sign(u); }
                            else { hitX=b.S*Math.Sign(v); hitZ=b.C*Math.Sign(v); }
                            if (hitX*dx+hitZ*dz>=-.000001f) continue;
                            t=0;
                        }
                        best=t; nx=hitX; nz=hitZ;
                    }
                }
            return best;
        }

        public float ClearFraction(SimPose from,SimPose to,float radius=0)
        {
            float limit=Trace(from,to,radius,radius,radius,0,0,false,out _,out _);
            return ClearBank(from,to,radius,limit);
        }

        public float CameraFraction(SimPose from,SimPose to)
        {
            float limit=Trace(from,to,.24f,.24f,.24f,0,0,true,out _,out _);
            return ClearBank(from,to,.24f,limit);
        }

        bool Reachable(SimKart k,float x,float y,float z)
        {
            return ClearFraction(new SimPose { X=k.X,Y=k.Y+1,Z=k.Z },
                new SimPose { X=x,Y=y+1,Z=z },.18f)>=1;
        }

        // Sweep before projecting onto the nearest route. Keep the tangential
        // remainder of this tick and test it again against the next wall.
        float MoveBody(SimKart k,float dx,float dz)
        {
            bool feet=k.Running;
            float radius=feet?.51f:k.Vehicle==0?1.27f:1.02f;
            float length=feet?0:k.Vehicle==0?.99f:.81f;
            var a=new SimPose { X=k.X,Y=k.Y,Z=k.Z };
            for (int pass=0;pass<3;pass++)
            {
                float step2=dx*dx+dz*dz;
                if (step2<.000000001f) break;
                var b=new SimPose { X=a.X+dx,Y=a.Y,Z=a.Z+dz };
                float t=Trace(a,b,radius,feet?1.88f:1.95f,-.18f,length,k.Heading,false,out float nx,out float nz);
                if (t>=1) { a=b; break; }
                float speed=(float)Math.Sqrt(step2);
                float safe=Math.Max(0,t-.009f/speed);
                a.X+=dx*safe; a.Z+=dz*safe;
                float dot=dx*nx+dz*nz;
                dx=(dx-dot*nx)*(1-t); dz=(dz-dot*nz)*(1-t);
                if (feet) continue;
                Impact(k, -dot / Dt);
                float impact=Math.Max(0,-dot/speed);
                if (impact>.2f && speed*impact>Dt*5 && Time-k.BumpedAt>.35f)
                {
                    k.BumpedAt=Time;
                    k.BumpForce=Clamp(-dot/(Dt*33),.15f,1);
                }
                k.Shove=0;
                if (impact>.67f) { k.Boost=k.Turbo=k.Draft=0; k.Slide=k.Level=0; k.Charge=0; }
                k.Speed*=Math.Max(0,1-impact*impact);
                // Scrape along the face instead of repeatedly grinding to a halt.
                if (impact>.08f && impact<.995f && dx*dx+dz*dz>.000001f)
                {
                    float tangent=Bearing(dx,dz)+(k.Reversing?Pi:0);
                    k.Motion=Angle(tangent);
                    k.Heading=Angle(k.Heading+Angle(tangent-k.Heading)*.64f);
                }
            }
            float movedX=a.X-k.X, movedZ=a.Z-k.Z;
            k.X=a.X; k.Z=a.Z;
            return (float)Math.Sqrt(movedX*movedX+movedZ*movedZ);
        }
    }
}
