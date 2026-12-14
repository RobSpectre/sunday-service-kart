using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        // Background bluffs are added after the base 12 m terrain grid. Use
        // their visible triangles as a second height field, with no joins
        // between neighbouring courses or any dependence on Unity raycasts.
        struct BankFace
        {
            public float X,Y,Z, UX,UZ, VX,VZ, DY1,DY2;
        }
        readonly Dictionary<long,List<BankFace>> hills = new Dictionary<long,List<BankFace>>();
        const int BankStep = 8;
        static int BankCell(float x) => (int)Math.Floor(x/BankStep);

        internal void AddBank(SimPose a, SimPose b, SimPose c)
        {
            float x1=b.X-a.X, z1=b.Z-a.Z, x2=c.X-a.X,z2=c.Z-a.Z;
            float det=x1*z2-z1*x2;
            if (Math.Abs(det)<.00001f) return;
            var face=new BankFace { X=a.X,Y=a.Y,Z=a.Z, UX=z2/det, UZ=-x2/det,
                VX=-z1/det,VZ=x1/det,DY1=b.Y-a.Y,DY2=c.Y-a.Y };
            int right=BankCell(Math.Max(a.X,Math.Max(b.X,c.X)));
            int end=BankCell(Math.Max(a.Z,Math.Max(b.Z,c.Z)));
            for (int x=BankCell(Math.Min(a.X,Math.Min(b.X,c.X)));x<=right;x++)
                for (int z=BankCell(Math.Min(a.Z,Math.Min(b.Z,c.Z)));z<=end;z++)
                {
                    long key=Key(x,z);
                    if (!hills.TryGetValue(key,out var faces)) hills[key]=faces=new List<BankFace>();
                    faces.Add(face);
                }
        }

        float BankHeight(float x,float z,float height)
        {
            if (!hills.TryGetValue(Key(BankCell(x),BankCell(z)),out var faces)) return height;
            foreach (var f in faces)
            {
                float dx=x-f.X,dz=z-f.Z;
                float u=dx*f.UX+dz*f.UZ,v=dx*f.VX+dz*f.VZ;
                if (u>=-.00001f && v>=-.00001f && u+v<=1.00001f)
                    height=Math.Max(height,f.Y+f.DY1*u+f.DY2*v);
            }
            return height;
        }

        float ClearBank(SimPose from,SimPose to,float radius,float limit)
        {
            if (hills.Count==0) return limit;
            float dx=to.X-from.X,dz=to.Z-from.Z,dy=to.Y-from.Y;
            int count=1+(int)(limit*Math.Sqrt(dx*dx+dz*dz));
            for (int n=1;n<=count;n++)
            {
                float u=limit*n/count;
                float y=BankHeight(from.X+dx*u,from.Z+dz*u,float.MinValue);
                if (y>from.Y+dy*u-radius) return limit*(n-1)/count;
            }
            return limit;
        }

        void Fall(SimKart k,float floor,float height)
        {
            k.Hopping=false;
            k.JumpTime=Time; k.LaunchFloor=floor;
            k.Height=k.Lift=height;
            k.Kick=k.VerticalSpeed=k.Slope=0;
            k.Air=(float)Math.Sqrt(2*height/Gravity(k));
        }

        void SurfaceContact(SimKart k,ref SimPose ground)
        {
            k.Ceiling=0;
            if (k.OnRamp || k.Wall!=0 || k.Rail || (k.OnRoad && k.Air<=0)) return;
            float ceiling=float.MaxValue, deck=ground.Y;
            if (blockCells.TryGetValue(Key(CellOf(k.X),CellOf(k.Z)),out var cell))
            {
                foreach (int n in cell)
                {
                    Solid b=blocks[n];
                    if (b.Kind==ItemWall) continue;
                    float x=k.X-b.X, z=k.Z-b.Z;
                    if (Math.Abs(x*b.C-z*b.S)>b.W || Math.Abs(x*b.S+z*b.C)>b.D) continue;
                    if (b.Top<=k.Y+.18f) deck=Math.Max(deck,b.Top);
                    if (b.Bottom>=k.Y+1.8f) ceiling=Math.Min(ceiling,b.Bottom);
                }
            }
            if (deck>ground.Y)
            {
                ground.Y=deck;
                ground.Grade=ground.Pitch=ground.Roll=0;
            }
            if (ceiling<float.MaxValue) k.Ceiling=Math.Max(.01f,ceiling-deck-1.96f);
            if (k.Exploring && k.Air<=0 && k.Y-deck>.85f)
                Fall(k,deck,k.Y-deck);
        }
    }
}
