using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    [Serializable] public sealed class SimBluff
    {
        public int sides;
        public float[] xyz, matrices;
    }

    public sealed partial class SimRace
    {
        // Background bluffs are added after the base terrain grid. Use
        // their visible triangles as a second height field, with no joins
        // between neighbouring courses or any dependence on Unity raycasts.
        internal struct BankFace
        {
            public float X,Y,Z, UX,UZ, VX,VZ, DY1,DY2;
        }
        // Store a triangle once, even when its bounds span many cells.
        // Loaded meshes are immutable and shared by races on one track.
        internal sealed class BankIndex
        {
            internal readonly Dictionary<long,List<int>> Cells;
            internal readonly List<BankFace> Faces = new List<BankFace>();
            internal readonly BankIndex Source;
            internal readonly int Base;

            internal BankIndex(BankIndex source = null)
            {
                Source = source;
                Base = source?.Faces.Count ?? 0;
                Cells = source==null ? new Dictionary<long,List<int>>() :
                    new Dictionary<long,List<int>>(source.Cells);
            }

            internal BankFace Face(int index) => index<Base ? Source.Faces[index] : Faces[index-Base];
        }
        BankIndex hills = new BankIndex();
        const int BankStep = 8;
        static int BankCell(float x) => (int)Math.Floor(x/BankStep);

        void LoadBluffs(SimScenery scenery)
        {
            var meshes=scenery.bluffs;
            if (meshes==null || meshes.Length==0) return;
            if (scenery.relief!=null) { hills=scenery.relief; return; }
            int total=0;
            foreach (var mesh in meshes)
            {
                if (mesh.sides<3 || mesh.xyz.Length%(3*mesh.sides)!=0 || mesh.matrices.Length%12!=0)
                    throw new ArgumentException("Bad bluff mesh");
                total+=2*Math.Max(0,mesh.xyz.Length/3-mesh.sides)*(mesh.matrices.Length/12);
            }
            hills.Faces.Capacity=total;
            foreach (var mesh in meshes)
            {
                // Reuse the exact loft winding, ring profiles and shear of
                // the rendered mesas, including the little toes at the base.
                int n=mesh.sides;
                float[] xyz=mesh.xyz, m=mesh.matrices;
                var p=new SimPose[xyz.Length/3];
                for (int k=0;k<m.Length;k+=12)
                {
                    for (int i=0;i<p.Length;i++)
                    {
                        float x=xyz[3*i], y=xyz[3*i+1], z=xyz[3*i+2];
                        p[i].X=x*m[k]+y*m[k+1]+z*m[k+2]+m[k+3];
                        p[i].Y=x*m[k+4]+y*m[k+5]+z*m[k+6]+m[k+7];
                        p[i].Z=x*m[k+8]+y*m[k+9]+z*m[k+10]+m[k+11];
                    }
                    for (int i=n;i<p.Length;i++)
                    {
                        int j=(i+1)%n==0?i+1-n:i+1;
                        AddBank(p[i-n],p[i],p[j]);
                        AddBank(p[i-n],p[j],p[j-n]);
                    }
                }
            }
            // The immutable index is reusable across restarts. Cliffs added
            // at runtime belong only to their own race (copy touched cells).
            scenery.relief=hills;
        }

        internal void AddBank(SimPose a, SimPose b, SimPose c)
        {
            float x1=b.X-a.X, z1=b.Z-a.Z, x2=c.X-a.X,z2=c.Z-a.Z;
            float det=x1*z2-z1*x2;
            if (Math.Abs(det)<.00001f) return;
            var shared=Track.Scenery?.relief;
            if (shared==hills) hills=new BankIndex(shared);
            var face=new BankFace { X=a.X,Y=a.Y,Z=a.Z, UX=z2/det, UZ=-x2/det,
                VX=-z1/det,VZ=x1/det,DY1=b.Y-a.Y,DY2=c.Y-a.Y };
            int right=BankCell(Math.Max(a.X,Math.Max(b.X,c.X)));
            int end=BankCell(Math.Max(a.Z,Math.Max(b.Z,c.Z)));
            int left=BankCell(Math.Min(a.X,Math.Min(b.X,c.X)));
            int start=BankCell(Math.Min(a.Z,Math.Min(b.Z,c.Z)));
            int id=(hills.Base+hills.Faces.Count)<<2;
            hills.Faces.Add(face);
            for (int x=left;x<=right;x++)
                for (int z=start;z<=end;z++)
                {
                    long key=Key(x,z);
                    if (!hills.Cells.TryGetValue(key,out var faces)) hills.Cells[key]=faces=new List<int>();
                    else if (shared!=null && shared.Cells.TryGetValue(key,out var baked) && faces==baked)
                        hills.Cells[key]=faces=new List<int>(baked);
                    // Low bits mark copies also present in the previous column or row.
                    faces.Add(id | (x>left ? 1 : 0) | (z>start ? 2 : 0));
                }
        }

        float BankHeight(float x,float z,float height)
        {
            if (!hills.Cells.TryGetValue(Key(BankCell(x),BankCell(z)),out var faces)) return height;
            foreach (int entry in faces)
            {
                var f=hills.Face(entry>>2);
                float dx=x-f.X,dz=z-f.Z;
                float u=dx*f.UX+dz*f.UZ,v=dx*f.VX+dz*f.VZ;
                if (u>=-.00001f && v>=-.00001f && u+v<=1.00001f)
                    height=Math.Max(height,f.Y+f.DY1*u+f.DY2*v);
            }
            return height;
        }

        // Clip a segment against a nonnegative half space. In the horizontal
        // plane a triangle has three barycentric half spaces. The fourth is
        // the earth underneath its visible surface.
        static bool AboveZero(float a,float change,ref float lo,ref float hi)
        {
            if (Math.Abs(change)<1e-7f) return a>=0;
            float t=-a/change;
            if (change>0) lo=Math.Max(lo,t);
            else hi=Math.Min(hi,t);
            return lo<=hi;
        }

        float SweepBank(SimPose from,SimPose to,float limit,bool body,ref float nx,ref float nz)
        {
            if (hills.Cells.Count==0) return limit;
            int right=BankCell(Math.Max(from.X,to.X)),end=BankCell(Math.Max(from.Z,to.Z));
            float dx=to.X-from.X,dz=to.Z-from.Z,dy=to.Y-from.Y;
            int left=BankCell(Math.Min(from.X,to.X)),start=BankCell(Math.Min(from.Z,to.Z));
            for (int i=left;i<=right;i++)
                for (int j=start;j<=end;j++)
                {
                    if (!hills.Cells.TryGetValue(Key(i,j),out var cell)) continue;
                    // Keep the first occurrence of each triangle in the swept
                    // rectangle. The clipping limit can only shrink thereafter.
                    int seen=(i>left ? 1 : 0) | (j>start ? 2 : 0);
                    foreach (int entry in cell)
                    {
                        if ((entry & seen)!=0) continue;
                        var f=hills.Face(entry>>2);
                        float x=from.X-f.X,z=from.Z-f.Z;
                        float u=x*f.UX+z*f.UZ,v=x*f.VX+z*f.VZ;
                        float du=dx*f.UX+dz*f.UZ,dv=dx*f.VX+dz*f.VZ;
                        float lo=0,hi=limit;
                        if (!AboveZero(u,du,ref lo,ref hi) || !AboveZero(v,dv,ref lo,ref hi) ||
                            !AboveZero(1-u-v,-du-dv,ref lo,ref hi) ||
                            !AboveZero(f.Y+f.DY1*u+f.DY2*v-from.Y,f.DY1*du+f.DY2*dv-dy,ref lo,ref hi) ||
                            lo>=limit) continue;
                        if (body)
                        {
                            float gx=f.UX*f.DY1+f.VX*f.DY2,gz=f.UZ*f.DY1+f.VZ*f.DY2;
                            float slope=gx*gx+gz*gz;
                            // Scramble up a hillside, but slide along a cliff.
                            // Always allow a downward or separating movement.
                            if (slope<.92f || gx*dx+gz*dz<=1e-5f) continue;
                            float inv=-1/(float)Math.Sqrt(slope);
                            nx=gx*inv; nz=gz*inv;
                        }
                        limit=lo;
                        if (limit<=0) return 0;
                    }
                }
            return limit;
        }

        float CliffContact(SimPose a,SimPose b,float radius,float length,float yaw,float limit,ref float nx,ref float nz)
        {
            if (hills.Cells.Count==0) return limit;
            float dx=b.X-a.X,dz=b.Z-a.Z;
            float travel=(float)Math.Sqrt(dx*dx+dz*dz);
            if (travel<.000001f) return limit;
            dx/=travel; dz/=travel;
            // Test both the axle and the nose. A swept nose alone could miss
            // an outcrop when a kart pivots next to it and then accelerates.
            a.Y+=.22f; b.Y+=.22f;
            limit=SweepBank(a,b,limit,true,ref nx,ref nz);
            float reach=radius+length*Math.Abs(dx*Sin(yaw)+dz*Cos(yaw));
            a.X+=dx*reach; b.X+=dx*reach;
            a.Z+=dz*reach; b.Z+=dz*reach;
            return SweepBank(a,b,limit,true,ref nx,ref nz);
        }

        float ClearBank(SimPose from,SimPose to,float radius,float limit)
        {
            // For matches Trace has already checked the arena's walls and
            // decks. Its sky course can have hills at unrelated elevations.
            if (Arena!=null) return limit;
            from.Y-=radius; to.Y-=radius;
            float nx=0,nz=0;
            limit=SweepBank(from,to,limit,false,ref nx,ref nz);
            if (Track.Terrain==null) return limit;
            // The main height field also occludes shots across a blind crest.
            float dx=to.X-from.X,dz=to.Z-from.Z,dy=to.Y-from.Y;
            int count=1+(int)(limit*Math.Sqrt(dx*dx+dz*dz));
            for (int i=1;i<count;i++)
            {
                float t=limit*i/count;
                if (Track.Ground(from.X+dx*t,from.Z+dz*t)-.16f>from.Y+dy*t)
                    return limit*(i-1)/count;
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
            // The projected road may be several metres below a roof or a
            // rail deck. Keep supporting a landing until the driver leaves it.
            if (k.OnRamp || k.Rail || (k.OnRoad && k.Air<=0 && k.Y-ground.Y<.18f)) return;
            float ceiling=float.MaxValue, deck=ground.Y;
            if (blockCells.TryGetValue(Key(CellOf(k.X),CellOf(k.Z)),out var cell))
            {
                foreach (int n in cell)
                {
                    Solid b=blocks[n];
                    if (b.Gone) continue;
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
            if (k.Air<=0 && k.Y-deck>.85f)
                Fall(k,deck,k.Y-deck);
        }
    }
}
