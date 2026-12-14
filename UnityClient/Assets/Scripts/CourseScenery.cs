using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // Additional depth behind the imported storefronts. The route, forks and
    // waterways are reserved before placing a single piece of scenery.
    sealed partial class CourseScenery : IDisposable
    {
        const int Navy=0x243458, Ice=0xc0e9ed, Cream=0xffebbd, White=0xfff9e9, Steel=0x6e8398;
        const int Rust=0xb15238, Gold=0xffbd25, Coral=0xff5d35, Bark=0x724036, Pine=0x285844;
        const int Mint=0x3dffcb, Pink=0xff389a, Aqua=0x22e9ff, Ink=0x181c3a;
        const float Tau=2*Mathf.PI;
        static readonly int[] Both={-1,1};
        readonly SimRace sim;
        readonly int id;
        readonly Transform root;
        readonly Material enamel;
        readonly System.Random rand;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Action<float>> animators=new List<Action<float>>();
        readonly Dictionary<Vector2Int,List<Vector3>> reserved=new Dictionary<Vector2Int,List<Vector3>>();
        readonly Dictionary<Vector2Int,List<Vector3>> water=new Dictionary<Vector2Int,List<Vector3>>();
        readonly List<Vector3> vertices=new List<Vector3>(), normals=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> faces=new List<int>();
        Vector3 origin;
        Quaternion bearing;
        bool Prairie=>id==0||id==1||id==4||id==5;
        bool AfterDark=>id==3||id==7||id==10;
        float R(float low,float high)=>low+(float)rand.NextDouble()*(high-low);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Color32 Tint(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        static Vector2Int Cell(float x,float z)=>new Vector2Int(Mathf.FloorToInt(x/32),Mathf.FloorToInt(z/32));
        static void Mark(Dictionary<Vector2Int,List<Vector3>> grid,float x,float z,float radius)
        {
            var key=Cell(x,z);
            if(!grid.TryGetValue(key,out var list))grid.Add(key,list=new List<Vector3>());
            list.Add(V(x,radius,z));
        }
        static bool Touches(Dictionary<Vector2Int,List<Vector3>> grid,Vector3 p,float radius)
        {
            var a=Cell(p.x-radius-18,p.z-radius-18);
            var b=Cell(p.x+radius+18,p.z+radius+18);
            for(int x=a.x;x<=b.x;x++)for(int z=a.y;z<=b.y;z++)
            {
                if(!grid.TryGetValue(new Vector2Int(x,z),out var items))continue;
                foreach(var q in items)
                {
                    float dx=q.x-p.x,dz=q.z-p.z,r=radius+q.y;
                    if(dx*dx+dz*dz<r*r)return true;
                }
            }
            return false;
        }

        // These are the lengths of the bank strips exported from track-worlds.
        int Bank(float distance)
        {
            float d=sim.Wrap(distance);
            if(id==6 && (d<1263 || d>=1512&&d<2124 || d>=2616&&d<3193 || d>3377))return 1;
            if(id==9 && (d<1624 || d>3452))return 1;
            if(id==11 && (d<1678 || d>4293))return -1;
            return 0;
        }
        void Reserve()
        {
            foreach(var f in sim.Finds)Mark(reserved,f.X,f.Z,6);
            foreach(var p in sim.Track.Path)Mark(reserved,p.X,p.Z,15.2f);
            foreach(var cut in sim.Track.Cuts)foreach(var p in cut.Path)Mark(reserved,p.X,p.Z,10);
            if(Prairie)
            {
                var bridge=sim.Sample(id==0?3920:id==1?290:id==4?2420:525);
                for(int i=-190;i<=190;i+=6)
                {
                    float bend=9*Mathf.Sin(i*.037f)+.039f*i;
                    for(int j=-20;j<=20;j+=10)
                        Mark(water,bridge.X+bridge.DZ*i+bridge.DX*(bend+j),
                            bridge.Z-bridge.DX*i+bridge.DZ*(bend+j),14);
                }
            }
            if(id!=6&&id!=9&&id!=11)return;
            for(float d=0;d<sim.Length;d+=5)
            {
                int side=Bank(d);
                if(side==0)continue;
                for(int lane=20;lane<=(id==6?115:185);lane+=10)
                {
                    var p=sim.Sample(d,lane*side);
                    Mark(water,p.X,p.Z,11);
                }
            }
        }

        // Local +Z looks back towards the course. Check the entire footprint
        // against all route samples, including the other side of a hairpin.
        bool Frame(float distance,int side,float offset,float radius,bool floating=false)
        {
            var road=sim.Sample(distance,side*offset);
            origin=V(road.X,sim.Track.Ground(road.X,road.Z),road.Z);
            if(Touches(reserved,origin,radius))return false;
            if(floating ? Bank(distance)!=side : Touches(water,origin,radius))return false;
            bearing=Quaternion.LookRotation(V(-side*road.DZ,0,side*road.DX));
            return true;
        }
        float Base(float x,float z)
        {
            var p=origin+bearing*V(x,0,z);
            return sim.Track.Ground(p.x,p.z)-origin.y;
        }

        // Small CPU-side scratch buffers, one opaque draw per strip of land.
        // The engine can independently cull these meshes for each split view.
        void Quad(int c,Vector3 a,Vector3 b,Vector3 e,Vector3 f)
        {
            int i=vertices.Count;
            Color32 tint=Tint(c);
            var n=Vector3.Cross(b-a,f-a).normalized;
            vertices.Add(a);vertices.Add(b);vertices.Add(e);vertices.Add(f);
            for(int j=0;j<4;j++){normals.Add(n);colors.Add(tint);}
            faces.Add(i);faces.Add(i+1);faces.Add(i+2);
            faces.Add(i);faces.Add(i+2);faces.Add(i+3);
        }
        void Box(int c,float x,float y,float z,float w,float h,float d,float roll=0,float pitch=0,float yaw=0)
        {
            var center=origin+bearing*V(x,y,z);
            var q=bearing*Quaternion.Euler(pitch,yaw,roll);
            var a=q*V(w*.5f,0,0);var b=q*V(0,h*.5f,0);var e=q*V(0,0,d*.5f);
            var l=center-a-b;var r=center+a-b;
            var u=center-a+b;var v=center+a+b;
            Quad(c,l+e,r+e,v+e,u+e);Quad(c,r-e,l-e,u-e,v-e);
            Quad(c,u+e,v+e,v-e,u-e);Quad(c,l-e,r-e,r+e,l+e);
            Quad(c,r+e,r-e,v-e,v+e);Quad(c,l-e,l+e,u+e,u-e);
        }
        // Emit the footprint with its actual building. This layer is built
        // once in a fixed order from the course seed, before the room is ready.
        void Solid(float x,float y,float z,float width,float height,float depth)
        {
            var p=origin+bearing*V(x,y,z);
            var axis=bearing*Vector3.forward;
            sim.AddSolid(p.x,p.z,width*.5f,depth*.5f,Mathf.Atan2(axis.x,axis.z),
                p.y-height*.5f,p.y+height*.5f);
        }
        void Structure(int color,float x,float y,float z,float w,float h,float d)
        {
            Box(color,x,y,z,w,h,d);
            Solid(x,y,z,w,h,d);
        }
        static SimPose TerrainPoint(Vector3 p)=>new SimPose{X=p.x,Y=p.y,Z=p.z};

        void Beam(int c,Vector3 a,Vector3 b,float width)
        {
            var dir=b-a;
            var m=(a+b)*.5f;
            var e=Quaternion.LookRotation(dir).eulerAngles;
            Box(c,m.x,m.y,m.z,width,width,dir.magnitude,e.z,e.x,e.y);
        }
        void Ring(int c,float x,float y,float z,float rx,float rz,float h,float taper=1,int n=10)
        {
            var center=origin+bearing*V(x,y,z);
            var top=center+Vector3.up*h;
            Vector3 v=bearing*V(rx,0,0);
            for(int j=1;j<=n;j++)
            {
                float theta=j*Tau/n;
                var w=bearing*V(rx*Mathf.Cos(theta),0,rz*Mathf.Sin(theta));
                Quad(c,center+v,top+v*taper,top+w*taper,center+w);
                if(taper>0)Quad(c,top+v*taper,top,top,top+w*taper);
                v=w;
            }
        }
        void Oval(int c,float x,float y,float z,float w,float h,float depth,int n=9,int rows=6)
        {
            Vector3 center=origin+bearing*V(x,y,z);
            var tint=Tint(c);
            for(int j=0;j<=rows;j++)
            {
                float a=Mathf.PI*(j/(float)rows-.5f),r=Mathf.Cos(a),v=Mathf.Sin(a);
                var shade=Color32.Lerp(new Color32((byte)(tint.r*.54f),(byte)(tint.g*.56f),(byte)(tint.b*.79f),255),tint,
                    Mathf.Clamp01(.68f+.61f*v));
                int k=vertices.Count;
                for(int i=0;i<n;i++)
                {
                    float u=Mathf.Cos(i*Tau/n)*r,t=Mathf.Sin(i*Tau/n)*r;
                    vertices.Add(center+bearing*V(u*w,v*h,t*depth));
                    colors.Add(shade);normals.Add(bearing*V(u/w,v/h,t/depth).normalized);
                    if(j==0)continue;
                    int m=k+i,o=k+(i+1)%n;
                    if(j<rows){faces.Add(m-n);faces.Add(m);faces.Add(o);}
                    if(j>1){faces.Add(m-n);faces.Add(o);faces.Add(o-n);}
                }
            }
        }
        Mesh FinishMesh(string name)
        {
            var mesh=new Mesh{name=name};
            if(vertices.Count>65534)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);
            mesh.SetTriangles(faces,0);
            mesh.UploadMeshData(true);
            vertices.Clear();normals.Clear();colors.Clear();faces.Clear();
            meshes.Add(mesh);
            return mesh;
        }
        Transform Bake(string name)
        {
            return vertices.Count==0?null:PlaceMesh(FinishMesh(name),root,Vector3.zero);
        }
        Transform PlaceMesh(Mesh mesh,Transform parent,Vector3 pivot)
        {
            var part=new GameObject(mesh.name);
            part.transform.SetParent(parent,false);
            part.transform.localPosition=pivot;
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=enamel;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return part.transform;
        }
        void Dynamic(string name,Vector3 pivot,Action shape,Action<Transform,float> move)
        {
            Bake("Backdrop");
            var pos=origin;var q=bearing;
            origin=Vector3.zero;bearing=Quaternion.identity;
            shape();
            var handle=Bake(name);
            handle.localPosition=pos+q*pivot;
            handle.localRotation=q;
            animators.Add(time=>move(handle,time));
            origin=pos;bearing=q;
        }

        public CourseScenery(Transform parent,SimRace simulation)
        {
            sim=simulation;id=simulation.Track.Id;
            rand=new System.Random(1009+id*101);
            root=new GameObject("Beyond the circuit").transform;
            root.SetParent(parent,false);
            enamel=new Material(Resources.Load<Shader>("KartArt")){name="District colors"};
            enamel.SetFloat("_Gloss",.08f);
            enamel.SetFloat("_Cull",0);
            Reserve();
            int count=Mathf.CeilToInt(sim.Length/96);
            float step=sim.Length/count;
            for(int i=0;i<count;i++)
            {
                float d=i*step;
                if((id==2 || id==3) && i%3==0) Garlands(d+52);
                foreach(int side in Both)
                {
                    int index=i+(side==1?19:0);
                    for(int j=0;j<6;j++)
                    {
                        float pos=d+j*step/6+R(1,5);
                        if(Bank(pos)==side)continue;
                        Verge(pos,side,index*6+j);
                    }
                    if(Bank(d+36)==side)Waterfront(d+36,side,index);
                    else if(Prairie)Farmland(d+36,side,index);
                    else if(id==8)Airfield(d+36,side,index);
                    else District(d+36,side,index);
                    Bake("District "+i);
                }
            }
            BuildAudience();
            reserved.Clear();water.Clear();
            vertices.TrimExcess();normals.TrimExcess();colors.TrimExcess();faces.TrimExcess();
        }
        public void Draw(SimKart[] local,float time)
        {
            foreach(var animate in animators)animate(time);
            AnimateAudience(local,time);
        }
        public void Dispose()
        {
            if(root)Object.Destroy(root.gameObject);
            foreach(var mesh in meshes)Object.Destroy(mesh);
            if(enamel)Object.Destroy(enamel);
        }

        void Tree(float x,float z,float h,int c,bool poplar=false)
        {
            float y=Base(x,z);
            if(h>=8)Solid(x,y+h*.25f,z,h*.091f,h*.62f,h*.091f);
            Ring(Bark,x,y-.57f,z,h*.057f,h*.057f,h*.65f,.57f,7);
            if(poplar)
            {
                Oval(c,x,y+h*.63f,z,h*.138f,h*.43f,h*.146f);
                return;
            }
            float r=h*.255f;
            Oval(c,x,y+.717f*h,z,r*1.27f,r*1.22f,r*1.19f);
            Oval(c,x-r*.86f,y+.635f*h,z+.12f*r,r*.89f,r*.833f,r*.87f);
            Oval(c,x+r*.723f,y+.61f*h,z+.52f*r,r*.861f,r*.929f,r*.91f);
        }

        void Flowers(bool sun, int color)
        {
            float h=sun?1.25f:.38f;
            for(int i=-2;i<=2;i++)
            {
                float x=i*.624f,z=R(-.45f,.41f),y=Base(x,z);
                float reach=h*R(.79f,1.26f);
                Box(0x50803a,x,y+.5f*reach-.17f,z,.062f,reach+.47f,.057f);
                if(sun)
                {
                    Box(0x77b73b,x+.11f,y+.49f*reach,z,.446f,.148f,.158f,37);
                    Oval(Gold,x,y+reach,z,.358f,.353f,.097f,9,4);
                    Oval(0x793c1d,x,y+reach,z+.089f,.203f,.202f,.057f,8,4);
                }
                else Oval(color,x,y+reach,z,.244f,.214f,.243f,6,4);
            }
        }
        void Verge(float d,int side,int i)
        {
            if(Prairie)
            {
                // Wildflower clumps at the edge of the wheat. Leave a break
                // across the wooden approach ramps and riparian banks.
                if(!Frame(d,side,18.8f,2.3f))return;
                if(i%3==0)Flowers(id==0||id==4,id==5?0xff7841:0xb690ff);
                else
                {
                    for(int n=-1;n<=1;n++)
                    {
                        float x=n*1.21f;
                        Oval(n==0?0x8db334:id==5?0xbf7130:0x668c2f,x,Base(x,0)+.14f,0,
                            1.12f,R(.39f,.91f),.846f,7,4);
                    }
                }
                return;
            }
            if(id==8)
            {
                if(!Frame(d,side,17.1f,1))return;
                // Low blue taxiway lights and twin amber guard lights.
                Ring(Navy,0,-.24f,0,.163f,.163f,.73f);
                Oval(i%5==0?Gold:0x46cbff,0,.639f,0,.221f,.32f,.221f);
                if(i%5==0)
                {
                    Box(Ink,0,1.11f,0,1.342f,.61f,.32f);
                    foreach(int s in Both)Oval(Gold,s*.33f,1.11f,.14f,.249f,.246f,.126f);
                }
                return;
            }
            if(!Frame(d,side,17.92f,2.19f))return;
            if(id==7)
            {
                // Blistered retail planters and shrouds of brittle ivy.
                Ring(0x62506e,0,-.61f,0,.906f,.904f,1.66f,1.2f);
                for(int j=0;j<7;j++)
                {
                    float a=Tau*j/7;float t=R(1.23f,2.061f);
                    var tip=V(Mathf.Cos(a)*1.24f,t,Mathf.Sin(a)*1.22f);
                    Beam(0x62867e,V(0,.82f,0),tip,.19f);
                    Beam(0x506d71,tip,tip+V(.181f,-t*.63f,0),.132f);
                }
                if(i%5==0)
                {
                    Box(Navy,0,2.8f,0,.174f,5,.16f);
                    Box(0x623878,0,5.2f,0,1.138f,1.413f,.14f,45);
                    Box(Mint,0,5.18f,.089f,.42f,.77f,.16f,45);
                }
            }
            else if(id==10 || (id==3 && i%2==0))
            {
                // Blade signs, lamps and a three-color chase down Broadway.
                int c=id==3?0xff8059:i%3==0?Aqua:i%3==1?Pink:Gold;
                float h=id==10?6.43f:4.7f;
                Box(Ink,0,h*.5f-.18f,0,.18f,h+.72f,.176f);
                Box(Ink,0,h,.2f,1.33f,2.43f,.87f,0,0,side*43);
                for(int j=-2;j<=2;j++)Box(c,0,h+j*.454f,.2f,1.384f,.175f,.955f,0,0,side*43);
                Oval(Cream,0,h+1.42f,.193f,.266f,.266f,.266f);
            }
            else if(i%3==0 && id!=2)
            {
                Tree(0,0,R(4,7.4f),id==11?0xc77638:id==6?0xd19735:id==3?0x205d60:0x66a83e,true);
            }
            else
            {
                Box(id==2?Rust:Steel,0,.133f,0,3.4f,.846f,1.179f);
                Box(Cream,0,.579f,0,3.497f,.133f,1.3f);
                for(int n=-1;n<=1;n++)
                    Oval(id==3?0x23584c:Pine,n*1.03f,.726f,0,.634f,.422f,.551f,7,4);
                for(int j=-2;j<=2;j++)
                    Oval(id==6?Gold:id==11?Coral:id==2?Cream:Pink,j*.6f,1.05f,.146f,.235f,.206f,.22f,6,4);
            }
        }

        // A ring of sloped, irregular strata. The base vertices use the
        // exported heightfield so the rim merges with hills and gullies.
        void Ridge(float width,float height,bool gypsum)
        {
            const int count=23;
            int c=id==5?0xb45134:id==4?0xc8a536:id==1?0xb97539:0x7ba735;
            float[] radii=gypsum?new[]{1f,.8f,.643f,.616f,.58f,.423f,.409f,.356f,.21f,.018f}:
                new[]{1f,.874f,.674f,.48f,.273f,.064f,.001f};
            float[] levels=gypsum?new[]{0f,.192f,.33f,.521f,.552f,.61f,.883f,.918f,.97f,1f}:
                new[]{0f,.138f,.478f,.713f,.938f,.997f,1f};
            var palette=new[]{c,0xac4c2c,0xc75c33,0xffcb91,0xc36741,0x9d3824,0xffdcad,0xe68745,0xa58738};
            var pts=new Vector3[count];
            for(int j=0;j<radii.Length;j++)
            {
                var prev=pts;
                pts=new Vector3[count];
                for(int i=0;i<count;i++)
                {
                    float phase=i*Tau/count;
                    float r=width*radii[j]*(.897f+.061f*Mathf.Sin(phase*5)+.034f*Mathf.Cos(phase*3));
                    float x=r*Mathf.Cos(phase),z=r*.716f*Mathf.Sin(phase);
                    float y=Mathf.Lerp(Base(x,z)-.85f,height,levels[j])+.51f*Mathf.Sin(phase*3)*(1-levels[j]);
                    pts[i]=origin+bearing*V(x,y,z);
                }
                if(j>0)for(int i=0;i<count;i++)
                {
                    int k=(i+1)%count;
                    var a=TerrainPoint(prev[i]);var b=TerrainPoint(prev[k]);
                    var c1=TerrainPoint(pts[k]);var d=TerrainPoint(pts[i]);
                    sim.AddBank(a,b,c1);sim.AddBank(a,c1,d);
                    Quad(gypsum?palette[j-1]:j>=5?0xacca45:c,prev[i],pts[i],pts[k],prev[k]);
                }
            }
        }

        void Turbine(bool farm)
        {
            float h=farm?18:38;
            float span=farm?4.3f:17;
            Solid(0,h*.5f,0,farm?4.8f:1.8f,h+2,farm?4.8f:1.8f);
            if(farm)
            {
                foreach(int s in Both)foreach(int p in Both)
                    Beam(0x8a5339,V(s*2.9f,-1,p*2.9f),V(s*.5f,h,p*.5f),.38f);
                for(int n=1;n<5;n++)
                {
                    float r=2.87f-n*.48f;
                    Box(Bark,0,n*h*.2f,0,r*2.18f,.25f,r*2.18f);
                }
            }
            else Ring(White,0,-2,0,1.323f,1.323f,h+2,.53f);
            Box(White,0,h,0,1.54f,1.716f,4.2f);
            var q=bearing;
            Dynamic("Wind rotor",V(0,h,2.23f),()=>
            {
                int blades=farm?12:3;
                for(int j=0;j<blades;j++)
                {
                    float a=j*360f/blades;
                    float x=-Mathf.Sin(a*Mathf.Deg2Rad),y=Mathf.Cos(a*Mathf.Deg2Rad);
                    Box(farm?Steel:White,x*span*.5f,y*span*.5f,0,farm?.764f:1.068f,span,.336f,a);
                    Box(Coral,x*span*.94f,y*span*.94f,.021f,farm?.806f:1.085f,span*.093f,.36f,a);
                }
                Oval(Coral,0,0,0,1.081f,1.081f,.797f);
            },(t,time)=>t.localRotation=q*Quaternion.Euler(0,0,time*(farm?74:31)));
        }

        void Silo(float x,float z,float h)
        {
            float y=Base(x,z);
            Solid(x,y+h*.5f,z,7.32f,h+2,4.4f);
            Solid(x,y+h*.5f,z,4.4f,h+2,7.32f);
            Ring(Ice,x,y-1,z,3.93f,3.93f,h+1,1,15);
            for(int i=1;i<5;i++)Ring(Steel,x,y+h*i/5,z,4,4,.162f,1,15);
            Ring(Navy,x,y+h,z,4.27f,4.27f,2.85f,.112f,15);
            foreach(int s in Both)Box(Steel,x+.478f*s,y+h*.5f,z+3.96f,.114f,h,.115f);
            for(float n=1;n<h;n+=1.8f)Box(Steel,x,y+n,z+3.96f,1,.09f,.154f);
        }

        void WaterTank(float x,float y,float z,bool municipal)
        {
            int baseColor=municipal?Ice:0x884c35;
            float height=municipal?21:4.24f;
            foreach(int s in Both)
            {
                foreach(int p in Both)
                    Beam(Navy,V(x+s*3.48f,y-2,z+p*3.48f),V(x+s*2.42f,y+height,z+p*2.42f),.361f);
                Beam(Navy,V(x+s*3.38f,y,z+3.415f),V(x-s*2.49f,y+height,z+2.474f),.241f);
            }
            if(municipal)Oval(White,x,y+height,z,5.275f,3.43f,5.275f);
            Ring(baseColor,x,y+height,z,5.27f,5.27f,6.79f,1,13);
            for(int j=1;j<=3;j++)Ring(municipal?Coral:Ink,x,y+height+j*1.683f,z,5.32f,5.32f,.156f,1,13);
            Ring(Steel,x,y+height+6.79f,z,5.674f,5.674f,2.26f,.112f,13);
        }

        void Farmland(float d,int side,int i)
        {
            if(Frame(d,side,R(88,107),42))
            {
                if(id==5||id==1&&i%3==0)Ridge(42,id==5?R(18,39):R(14,24),true);
                else Ridge(42,R(5,11),false);
            }
            for(int j=0;j<4;j++)
            {
                if(!Frame(d+21*j-31,side,R(37,52),11))continue;
                for(int n=-1;n<=1;n++)
                    Tree(n*5,R(-2,3),R(6,11),id==5?0x76813c:id==1?0x98983e:n==0?0x469345:0x93bf39,id==4||id==5);
            }
            if(!Frame(d+46,side,79,18))return;
            if(id==0&&i%4==0)
            {
                Silo(-5,0,15);Silo(5,0,11);
                Structure(0xc43730,0,4,-9,21,12,7);
                foreach(int s in Both)Box(Navy,0,11,-9+s*1.9f,23,.533f,5.3f,0,s*30);
            }
            else if(id==4&&i%3==0)
            {
                for(int j=-1;j<=1;j++)Silo(j*8.4f,0,19);
                Box(Steel,0,22.56f,0,22,1.096f,1.39f);
                Structure(Cream,-11,10,0,4,26,6);
            }
            else if(id==1&&i%4==0)WaterTank(0,0,0,true);
            else if(i%3==1)Turbine(id==5||id==1);
            else
            {
                for(int n=-2;n<=2;n++)Tree(n*5.62f,0,R(9,15),n%2==0?Pine:0x769c42,true);
            }
        }

        // Hangars are already present along the apron. The background is a
        // working flight line with instrument masts, radar and departures.
        void Airfield(float d,int side,int i)
        {
            if(Frame(d,side,59,8))
            {
                for(int j=0;j<7;j++)Ring(j%2==0?White:Coral,0,j*2.82f-1.5f,0,.608f,.608f,2.82f);
                if(i%4==0)
                {
                    var q=bearing;
                    Dynamic("Sweeping radar",V(0,18,0),()=>
                    {
                        Box(Steel,0,0,0,.78f,4,.84f);
                        for(int n=-4;n<=4;n++)
                        {
                            Box(White,n*1.14f,1,n*n*.086f,1.21f,3.41f,.29f,0,0,-n*9);
                            Box(Coral,n*1.14f,1.43f,n*n*.086f,1.25f,.533f,.383f,0,0,-n*9);
                        }
                        Beam(Navy,V(0,1,0),V(0,1,3.8f),.233f);
                        Oval(Gold,0,1,3.82f,.572f,.572f,.572f);
                    },(tr,t)=>tr.localRotation=q*Quaternion.Euler(0,64*t,0));
                }
                else if(i%3==1)
                {
                    var q=bearing;
                    Dynamic("Windsock",V(0,18,0),()=>
                    {
                        for(int j=0;j<6;j++)
                        {
                            float r=1.138f-j*.116f;
                            Oval(j%2==0?Coral:White,j*1.121f,-j*.161f,0,.771f,r,r);
                        }
                    },(tr,t)=>tr.localRotation=q*Quaternion.Euler(0,21*Mathf.Sin(t*1.41f),7*Mathf.Sin(5*t)));
                }
                else
                {
                    Box(Navy,0,18,0,9,.464f,.472f);
                    foreach(int s in Both)
                    {
                        Beam(Steel,V(0,14,0),V(s*4.25f,18,0),.291f);
                        for(int j=0;j<3;j++)
                        {
                            Box(Steel,s*(j+1)*1.38f,18.85f,0,1.295f,1.42f,.51f);
                            Box(Cream,s*(j+1)*1.38f,18.85f,.272f,1.206f,1.31f,.093f);
                        }
                    }
                }
            }
            if(Frame(d+21,side,122,27))
            {
                for(int n=-1;n<=1;n++)
                {
                    Structure(0x9fb3c0,n*14,6.5f,0,14,22,25);
                    Box(BlueSteel,n*14,14,0,14,1.68f,25.23f);
                    foreach(int s in Both)
                        Box(Steel,n*14+s*3.48f,18.54f,0,7.58f,1.013f,26, -s*15);
                }
                Ring(Navy,0,17,0,2.19f,2.19f,4);
                Oval(White,0,24,0,6.16f,6.16f,6.16f,14,9);
            }
            if(i%4!=2||side<0)return;
            var p=sim.Sample(d);
            origin=V(p.X,p.Y,p.Z);bearing=Quaternion.Euler(0,p.Yaw*Mathf.Rad2Deg,0);
            var start=origin;var heading=bearing;
            float phase=i*4.96f;
            Dynamic("Takeoff",V(0,54,0),()=>
            {
                Oval(White,0,0,0,13.5f,1.637f,1.693f,20,9);
                Oval(BlueSteel,0,.318f,0,13.6f,.359f,1.706f,20,8);
                for(int j=-7;j<=7;j++)Oval(Navy,j,.52f,1.513f,.245f,.232f,.215f);
                foreach(int s in Both)
                {
                    Box(Ice,-1.556f,0,s*6.355f,3.495f,.477f,13.625f,0,-s*8,s*18);
                    Box(BlueSteel,-10,1.14f,s*2.4f,1.974f,.36f,5.641f,0,-s*10,s*21);
                    Oval(BlueSteel,.498f,-.571f,s*5.64f,2.213f,1.011f,1.011f);
                    Oval(Ink,2.377f,-.557f,s*5.64f,.274f,.693f,.693f);
                }
                Box(BlueSteel,-10.723f,2.43f,0,3.069f,5.429f,.499f,22);
                Box(Coral,-11.382f,4.446f,0,3.263f,.74f,.549f,22);
            },(tr,t)=>
            {
                float x=Mathf.Repeat((t+phase)*29,510)-255;
                tr.localPosition=start+heading*V(x,62+.087f*x,0);
                tr.localRotation=heading*Quaternion.Euler(6,0,6);
            });
        }
        const int BlueSteel=0x23578b;

        // Low brick factories, setback towers and horizontal theater marquees.
        void Building(float x,float z,float w,float h,float depth,int shade,int stripe,bool stepped)
        {
            float y=Base(x,z);
            Structure(shade,x,y+h/2-4,z,w,h+8,depth);
            Box(Ink,x,y+h,z,w+.494f,.863f,depth+.43f);
            float front=z+depth*.5f+.123f;
            int rows=Mathf.Clamp(Mathf.FloorToInt((h-3)/4.8f),3,16);
            int cols=Mathf.Clamp(Mathf.FloorToInt(w/3.16f),3,8);
            for(int row=0;row<rows;row++)
            {
                float level=y+2+row*(h-2)/rows;
                Box(Navy,x,level,front,w*.93f,2.47f,.273f);
                for(int col=0;col<cols;col++)
                {
                    if(AfterDark&&rand.Next(6)<2)continue;
                    int color=AfterDark?
                        (rand.Next(4)==0?stripe:rand.Next(3)==1?Cream:0x84a9df):
                        (rand.Next(4)==1?0xb3e3ef:0x5d96ad);
                    float margin=w*.893f/cols;
                    float left=x+(col-(cols-1)*.5f)*margin;
                    var a=origin+bearing*V(left,level,front+.149f);
                    var b=bearing*V(margin*.36f,0,0);
                    var c=Vector3.up*1.02f;
                    Quad(color,a-b-c,a+b-c,a+b+c,a-b+c);
                }
                if(row%2==0)foreach(int s in Both)
                    Box(Navy,x+s*(w*.5f+.012f),level,z,.14f,1.86f,depth*.83f);
            }
            if(stepped)
            {
                for(int j=0;j<3;j++)
                {
                    float sw=w*(.817f-j*.206f),sd=depth*(.88f-j*.185f);
                    Box(shade,x,y+h+2.73f+j*5.95f,z,sw,5.95f,sd);
                    Box(stripe,x,y+h+5.64f+j*5.95f,z,sw+.327f,.575f,sd+.259f);
                }
                Ring(Ice,x,y+h+17,z,1.599f,1.599f,13.841f,.041f);
                Oval(stripe,x,y+h+31,z,.611f,.611f,.611f);
            }
            if(id==10)
            {
                foreach(int s in Both)
                {
                    Box(stripe,x+s*w*.481f,y+h*.546f,front,.64f,h*.937f,1.643f);
                    Box(stripe,x+s*w*.481f,y+h*.546f,z-depth*.484f,.619f,h*.937f,.983f);
                }
                for(int n=0;n<5;n++)Box(stripe,x,y+h-.522f-n*1.129f,front+.24f,w,.499f,.5f);
            }
        }

        // Strings of bulbs above the brick plaza and the East Village
        // night market. The wire sags under its own weight. Its entire
        // span stays above the highest stunt arc, including the pendants.
        void Garlands(float d)
        {
            if(id==3 && d>410 && d<1290) return; // Tompkins Square
            foreach(var c in sim.Track.Cuts)if(d>c.Start-40 && d<c.End+40)return;
            foreach(var p in sim.Track.Pads)if(p.Type!=0 && d>p.D-6 && d<p.D+p.Size+40)return;
            foreach(var s in Both)if(!Frame(d,s,17.44f,1.8f))return;
            var point=sim.Sample(d);
            origin=V(point.X,point.Y,point.Z);
            bearing=Quaternion.Euler(0,point.Yaw*Mathf.Rad2Deg,0);
            foreach(var s in Both)
            {
                float floor=Base(s*17.44f,0);
                Box(Navy,s*17.44f,(15+floor)/2,0,.285f,17-floor,.285f);
                Oval(Gold,s*17.44f,15.67f,0,.366f,.341f,.372f);
            }
            var q=bearing;
            Dynamic(id==2?"Market lights":"Lanterns",V(0,15.37f,0),()=>
            {
                var a=V(-17.44f,0,0);
                for(int i=1;i<=20;i++)
                {
                    float u=i*.1f-1;
                    var b=V(17.44f*u,2.72f*(u*u-1),0);
                    Beam(Ink,a,b,.09f);a=b;
                    if(i==20)continue;
                    int color=id==2?(i%2==0?Gold:Cream):(i%3==1?Coral:i%3==0?Pink:Gold);
                    Box(Ink,b.x,b.y-.215f,0,.182f,.429f,.181f);
                    if(id==2)Oval(color,b.x,b.y-.585f,0,.327f,.385f,.331f);
                    else
                    {
                        Oval(color,b.x,b.y-.818f,0,.479f,.649f,.473f);
                        Ring(Ink,b.x,b.y-1.452f,0,.242f,.242f,.21f);
                        Ring(Gold,b.x,b.y-1.852f,0,.065f,.065f,.498f);
                    }
                }
            },(tr,t)=>tr.localRotation=q*Quaternion.Euler(6*Mathf.Sin(d+t*1.7f),0,0));
        }

        // Wichita brick stacks and the rooftop tanks of the East Village.
        void District(float d,int side,int i)
        {
            bool theater=id==10,lofts=id==3||id==11;
            bool park=id==6||id==9||id==11&&(d<1678||d>4293)||id==3&&side>0&&d>409&&d<1290;
            if(park)
            {
                for(int j=-2;j<=2;j++)
                {
                    if(!Frame(d+j*18,side,R(36,41),9))continue;
                    int leaves=id==11?0xb86933:id==6?0xf3ae31:id==3?0x266659:0x5a922c;
                    Tree(0,0,R(10,15),leaves);
                    Tree(5,2,R(8,12),id==6?0xc05422:Pine,true);
                    if(j%2==0)
                        for(int n=-2;n<=2;n++)Oval(Pine,n*1.811f,0,5,1.763f,R(.9f,1.7f),1.67f);
                }
            }
            if(id==7){Arcade(d,side,i);return;}
            if(!park && Frame(d-18,side,54,17))
            {
                float h=theater?R(56,87):lofts?R(28,39):R(16,31);
                int brick=theater?0x413260:i%3==1?0xdb9363:id==3?0x75415a:Rust;
                Building(0,0,21,h,17,brick,theater?Aqua:Gold,false);
                if(lofts||id==2&&i%4==0)WaterTank(0,h,0,false);
                else if(id==2)
                {
                    Ring(Rust,3,0,-4,2.382f,2.382f,h+15,.681f);
                    Ring(Cream,3,h+13,-4,1.965f,1.965f,1.211f);
                    Ring(Navy,3,h+15,-4,1.941f,1.941f,.818f);
                }
            }
            if(id==2 && i%3==0 && Frame(d+24,side,52,15))
            {
                for(int j=-1;j<=1;j++)
                {
                    Structure(i%2==0?0x1f749b:Rust,j*8,3.98f,0,7.73f,12,10);
                    for(int k=0;k<6;k++)Box(0x713434,j*8-3.05f+k*1.2f,4,5.12f,.301f,11,.237f);
                }
                Beam(Steel,V(-12,0,4),V(12,16,4),.61f);
                foreach(int s in Both)Box(0x823d32,s*11,7,4,.71f,20,.85f);
                Box(Gold,0,16.43f,4,26,2.449f,1.1f);
                for(int j=-5;j<=5;j++)Box(Ink,j*2,16.43f,4.67f,.76f,2.47f,.185f,26);
            }
            for(int j=-1;j<=1;j++)
            {
                float a=d+j*31;
                if(!Frame(a,side,R(91,115),20))continue;
                float h=theater?R(54,113):id==3?R(36,61):id==9?R(51,89):id==2?R(19,35):R(27,53);
                int baseColor=theater?(j==0?0x284769:0x563069):
                    id==11?0x79677c:id==3?0x3d4c6d:i%2==1?0x457690:0x7797aa;
                int lit=theater?i%2==0?Pink:Mint:lofts?Coral:Gold;
                Building(0,0,R(18,26),h,R(15,23),baseColor,lit,j==0&&i%2==0);
            }
            if(theater&&i%4==1&&Frame(d+14,side,47,11))
            {
                // A faceted, slowly turning mirrored globe above the marquees.
                Box(Ink,0,20,0,1.647f,49,1.667f);
                Ring(Gold,0,43,0,3.46f,3.46f,1.451f);
                var q=bearing;
                Dynamic("Broadway globe",V(0,51,0),()=>
                {
                    Oval(0xa677ed,0,0,0,6.07f,6.07f,6.07f,16,10);
                    for(int j=-3;j<=3;j++)
                    for(int n=0;n<14;n++)
                    {
                        float a=(n+j*.5f)*Tau/14;
                        float radius=Mathf.Sqrt(36-j*j*2.25f);
                        Box((n+j)%3==0?White:n%2==0?Aqua:Pink,radius*Mathf.Sin(a),j*1.5f,radius*Mathf.Cos(a),
                            1.33f,1.22f,.33f,0,-j*14,a*Mathf.Rad2Deg);
                    }
                },(tr,t)=>tr.localRotation=q*Quaternion.Euler(0,t*34,0));
            }
        }

        void Arcade(float d,int side,int i)
        {
            if(d>1205&&d<2215)
            {
                // Bent frames and a handful of still lit, swinging pendants.
                for(int n=-2;n<=2;n++)
                {
                    if(!Frame(d+17*n,side,17.65f,1.994f))continue;
                    Structure(0x553f73,0,6,0,.513f,13,.825f);
                    Box(0xa186bd,0,11.62f,0,2.5f,.192f,2.29f,0,6);
                    for(int j=0;j<5;j++)
                    {
                        float len=R(.52f,2.28f);
                        Box(0x326361,-1+j*.51f,11.6f-len/2,.937f,.14f,len,.11f,R(-15,15));
                    }
                }
                return;
            }
            if(!Frame(d,side,55,22))return;
            // Deteriorating parking decks, with alternating dark and
            // fluorescent bays and cables hanging from the broken sign.
            for(int j=0;j<5;j++)
            {
                Structure(0x675672,0,j*4.25f,0,34,.99f,19);
                Box(j==3?0x9d527e:Navy,0,j*4.25f,9.47f,34,1.35f,.37f);
                for(int k=-3;k<=3;k++)if(rand.Next(4)==1)
                    Box(Mint,k*4.3f,j*4.25f-.583f,8,3.894f,.15f,.478f);
            }
            foreach(int s in Both)for(int n=-3;n<=3;n++)
                Structure(0x4c405e,n*5.04f,5.75f,8.41f*s,1,24,1);
            if(i%2==1)return;
            Box(0x443451,0,21.476f,0,1.699f,12,1.699f);
            Box(0x443451,0,26.232f,0,13.357f,.861f,.782f);
            var q=bearing;
            float phase=i;
            Dynamic("Hanging shopping bag",V(0,26.2f,1.3f),()=>
            {
                foreach(int s in Both)
                {
                    Beam(Steel,V(s*3,0,0),V(s*3,-2,0),.16f);
                    Beam(Mint,V(s*1.48f,-5,.29f),V(s*1.027f,-2.5f,.29f),.256f);
                }
                Box(Mint,0,-2.5f,.29f,2.248f,.23f,.18f);
                Box(Ink,0,-7,0,8,5.823f,.684f);
                foreach(int s in Both)
                {
                    Box(Pink,s*3.74f,-7,.399f,.291f,5.447f,.115f);
                    Box(Pink,0,-7+s*2.555f,.399f,7.717f,.28f,.136f);
                    Box(Mint,s*1.398f,-6.624f,.475f,.383f,1.149f,.16f,17);
                    Box(Mint,s*.605f,-8.411f,.475f,1.499f,.27f,.192f,-s*19);
                }
            },(tr,t)=>tr.localRotation=q*Quaternion.Euler(0,13,6+9*Mathf.Sin(t*1.82f+phase)));
        }

        void Waterfront(float d,int side,int i)
        {
            bool river=id==6;
            if(Bank(d-10)!=side || Bank(d+10)!=side)return;
            // Marker buoys, whitecaps and pilings in the near water.
            for(int j=0;j<4;j++)
            {
                if(!Frame(d+16*j-25,side,26,4,true))continue;
                if(j==0)
                {
                    foreach(int s in Both)
                    {
                        Ring(Bark,s*1.54f,-1,0,.42f,.42f,2.72f);
                        Ring(White,s*1.54f,1.626f,0,.513f,.513f,.397f);
                    }
                    Box(Bark,0,1.114f,0,4.45f,.371f,.364f);
                }
                else if(j==2)
                {
                    Ring(Coral,0,-.42f,0,.77f,.77f,1.563f,.55f);
                    Ring(White,0,.438f,0,.616f,.616f,.249f,.89f);
                    Ring(Navy,0,1.036f,0,.122f,.122f,.862f);
                    Oval(Gold,0,1.913f,0,.175f,.217f,.175f);
                }
                for(int n=0;n<5;n++)
                {
                    float x=R(-2.64f,2.64f),z=R(-1.845f,1.956f);
                    Box(Ice,x,Base(x,z)+.071f,z,R(.59f,2.19f),.062f,.16f);
                }
            }
            if(id==9&&d>400&&d<510&&Frame(d,side,92,20,true))
            {
                Liberty();
                return;
            }
            if(id==11&&i%3==0&&Frame(d,side,76,22,true))
            {
                // Domino's industrial gantries and a container pier.
                Box(Steel,0,-.597f,0,33,2.447f,17);
                for(int k=0;k<4;k++)
                {
                    Box(k%2==0?Rust:BlueSteel,-9+k*6,2.929f,3,5.9f,5.911f,7);
                    for(int j=-2;j<=2;j++)Box(Navy,-9+k*6+j,3,6.52f,.18f,5.39f,.255f);
                }
                foreach(int s in Both)
                    Beam(Coral,V(s*12,0,-2),V(s*4,27,-2),.972f);
                Box(Coral,0,19,-2,35,2.471f,2.756f);
                Box(Coral,0,27,-2,10,.694f,2);
                foreach(int s in Both)Beam(Navy,V(0,27,-2),V(s*16,20,-2),.269f);
                Box(Cream,10,21,-2,3,4,3);
                return;
            }
            if(!Frame(d,side,river?79:103,19,true))return;
            if(river&&i%3!=1)
            {
                Oval(0x658539,0,-1,0,16,2.087f,7);
                for(int k=-2;k<=2;k++)Tree(k*4,0,R(8,14),k%2==0?0xce762d:Pine,true);
                return;
            }
            var q=bearing;var anchor=origin;
            float phase=i;
            Dynamic(river?"River launch":"Harbor tug",Vector3.zero,()=>
            {
                int hull=id==11?0xd14b38:river?0x238b93:0xff8723;
                Oval(Navy,0,-.043f,0,10.2f,2.071f,3.889f,20,8);
                Oval(hull,0,.84f,0,10.42f,1.455f,4.012f,20,8);
                Box(Cream,0,2.046f,0,15.43f,.586f,6.174f);
                Box(White,-1.312f,3.681f,0,8.611f,3.192f,5.162f);
                for(int k=-3;k<=3;k++)Box(Navy,k*1.144f-1.315f,4,0,.761f,1.42f,5.234f);
                Box(hull,-1.312f,5.31f,0,9.152f,.403f,5.844f);
                Ring(Ink,-4,5.31f,0,1,1,2.515f);
                Ring(hull,-4,6.381f,0,1.023f,1.023f,.537f);
                Box(Steel,1.672f,7.123f,0,.192f,4.29f,.192f);
                Box(Coral,.544f,8.857f,0,2.274f,1.037f,.231f);
                foreach(int s in Both)
                {
                    Oval(White,-8.256f,.15f,s*3.951f,6.379f,.255f,.697f);
                    Oval(Ice,-4.056f,.184f,s*4.393f,6.379f,.142f,.383f);
                }
            },(tr,t)=>
            {
                float x=Mathf.Sin(t*.279f+phase)*4.281f;
                var pos=anchor+q*V(x,0,0);
                pos.y=sim.Track.Ground(pos.x,pos.z)+Mathf.Sin(t*2.58f+phase)*.113f;
                tr.localPosition=pos;
                tr.localRotation=q*Quaternion.Euler(Mathf.Sin(t*2.287f)*3,0,Mathf.Cos(t*1.2f+phase)*1.95f);
            });
        }

        void Liberty()
        {
            const int Patina=0x53b39e,Dark=0x277473;
            Ring(0x727865,0,-3,0,19,13,4,1,12);
            Ring(0xceab83,0,1,0,9,8,13,.82f,8);
            Ring(Cream,0,13,0,8,8,1.78f,1,8);
            Ring(Patina,0,14.7f,0,5.23f,4.28f,15,.59f);
            Ring(Patina,0,29,0,3.02f,2.79f,8.48f,1.48f);
            for(int j=-4;j<=4;j++)
            {
                float a=j*.347f;
                Beam(Dark,V(Mathf.Sin(a)*5.08f,15,Mathf.Cos(a)*4.169f),
                    V(Mathf.Sin(a)*2.674f,31,Mathf.Cos(a)*2.642f),.439f);
            }
            Beam(Patina,V(-3.481f,36,0),V(-6.22f,49,0),2.729f);
            Beam(Patina,V(3.625f,36,0),V(5.46f,31,3),3.45f);
            Box(Dark,4,34,3,4.722f,7.172f,1.32f,-18);
            Ring(Dark,-6.22f,48,0,1.231f,1.231f,3.78f,2);
            Ring(Gold,-6.22f,51.77f,0,2.14f,2.14f,5.222f,.081f);
            Oval(Patina,0,40,0,3.38f,4.617f,3.331f,13,9);
            Ring(Dark,0,41,0,4.126f,4.126f,1.647f);
            for(int j=-3;j<=3;j++)
            {
                float a=j*.49f;
                Beam(Patina,V(0,41,0),V(8.43f*Mathf.Sin(a),41+8.168f*Mathf.Cos(a),0),.792f);
            }
        }
    }
}
