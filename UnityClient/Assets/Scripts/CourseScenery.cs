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
        SimRace sim;
        readonly int id;
        bool lightCourse;
        readonly Transform root;
        readonly Material enamel;
        readonly System.Random rand;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Action<float>> animators=new List<Action<float>>(), landmarks=new List<Action<float>>();
        readonly Dictionary<Vector2Int,List<Vector3>> reserved=new Dictionary<Vector2Int,List<Vector3>>();
        readonly Dictionary<Vector2Int,List<Vector3>> water=new Dictionary<Vector2Int,List<Vector3>>();
        // What tall and what low things keep off, for the sake of an aircraft.
        readonly Dictionary<Vector2Int,List<Vector3>> airfields=new Dictionary<Vector2Int,List<Vector3>>();
        readonly Dictionary<Vector2Int,List<Vector3>> pads=new Dictionary<Vector2Int,List<Vector3>>();
        List<Vector3> vertices=new List<Vector3>(), normals=new List<Vector3>();
        List<Color32> colors=new List<Color32>();
        List<int> faces=new List<int>();
        Vector3 origin;
        Quaternion bearing;
        bool Prairie=>id==0||id==1||id==4||id==5||id==12;
        bool AfterDark=>id==3||id==7||id==10||id==18||id==19;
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
            foreach(var p in sim.Track.Path)Mark(reserved,p.X,p.Z,15.2f);
            foreach(var cut in sim.Track.Cuts)foreach(var p in cut.Path)Mark(reserved,p.X,p.Z,10);
            // Leave an uninterrupted view of the Keeper and its fire bowls
            // across the confluence, including from the approach to the bridge.
            if(id==6)for(int d=1320;d<=1445;d+=5)
                for(int lane=18;lane<=50;lane+=8)
                {
                    var p=sim.Sample(d,lane);
                    Mark(reserved,p.X,p.Z,9);
                }
            if(Prairie&&id!=12)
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

        bool Greenbelt(float d)=>id==13&&d>960&&d<2370 ||
            id==14&&(d>1820&&d<2480||d>4750&&d<5650)||
            id==15&&(d>1606&&d<1934||d>2939&&d<3196)||
            id==16&&(d>1561&&d<2337||d>3356&&d<3626)||
            id==17&&(d>2997&&d<3630||d>4718&&d<5025)||
            id==18&&d>958&&d<2273;

        // The paired bridges cross a common water strip in local Z.
        bool BridgeView(float d,float z,float radius)=>id==14&&
            (Mathf.Abs(z)<310+radius||d>150&&d<1070||d>3120&&d<4125)||
            id>=15&&id<=17&&Mathf.Abs(z)<158+radius;

        bool LandmarkView(float d,int side)
        {
            bool Near(int station)=>Mathf.Abs(d-station)<45;
            if(id==12)return side==1?Near(194)||Near(3016):Near(1320)||Near(2473)||Near(4123);
            if(id==13)return side==1?Near(1504)||Near(2627)||Near(3845):Near(368)||Near(2157)||d>780&&d<983;
            if(id==14)return Near(4104)||(side==1?Near(2603)||Near(4944):Near(2031)||Near(5518)||d>2170&&d<2330);
            if(sim.Track.Landmarks!=null)
                foreach(var m in sim.Track.Landmarks)
                {
                    if(m.Side!=0&&m.Side!=side)continue;
                    float gap=Mathf.Abs(m.D-d);
                    if(Mathf.Min(gap,sim.Length-gap)<65)return true;
                }
            return false;
        }

        // Local +Z looks back towards the course. Check the entire footprint
        // against all route samples, including the other side of a hairpin.
        bool Frame(float distance,int side,float offset,float radius,bool floating=false)
        {
            if(!Stand(distance,side,offset,radius,floating))return false;
            if(!Touches(airfields,origin,radius))return true;
            // An aircraft waits here. Go along the kerb or back from the road
            // to the nearest free place: a piece that stays away would change
            // every roll of the dice after it, and so the rest of the course.
            for(int i=3;i<=60;i+=3)
                foreach(var move in new[]{V(-i,0,0),V(i,0,0),V(0,0,i)})
                    if(Stand(distance+move.x,side,offset+move.z,radius,floating)&&!Touches(airfields,origin,radius)&&
                        !sim.SolidAt(origin.x,origin.y,origin.z,radius*.8f))return true;
            return false;
        }
        bool Stand(float distance,int side,float offset,float radius,bool floating)
        {
            var road=sim.Sample(distance,side*offset);
            if(BridgeView(distance,road.Z,radius)||LandmarkView(distance,side))return false;
            origin=V(road.X,sim.Track.Ground(road.X,road.Z),road.Z);
            if(Touches(reserved,origin,radius))return false;
            if(floating ? Bank(distance)!=side : Touches(water,origin,radius))return false;
            bearing=Quaternion.LookRotation(V(-side*road.DZ,0,side*road.DX));
            return true;
        }
        float Base(float x,float z)
        {
            if(sim.Arena!=null)return 0;
            var p=origin+bearing*V(x,0,z);
            return sim.Track.Ground(p.x,p.z)-origin.y;
        }

        // Small CPU-side scratch buffers, one opaque draw per strip of land.
        // The engine can independently cull these meshes for each split view.
        void Quad(int c,Vector3 a,Vector3 b,Vector3 e,Vector3 f)
        {
            int i=vertices.Count;
            Color32 tint=Tint(c);
            var n=Vector3.Cross(b-a,(f==a?e:f)-a).normalized;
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
            // Arena geometry is registered by the shared simulation on all
            // platforms, independent of which decorative pieces are drawn.
            if(sim.Arena!=null)return;
            var p=origin+bearing*V(x,y,z);
            var axis=bearing*Vector3.forward;
            var wall=new Wall{X=p.x,Z=p.z,Wide=width*.5f,Deep=depth*.5f,Yaw=Mathf.Atan2(axis.x,axis.z),
                Low=p.y-height*.5f,High=p.y+height*.5f};
            walls.Add(wall);
            wall.Raise(sim);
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
            if(lightCourse && n<=12)n=Mathf.Min(n,Mathf.Max(rx,rz)<.53f?6:8);
            var center=origin+bearing*V(x,y,z);
            var top=center+Vector3.up*h;
            Vector3 v=bearing*V(rx,0,0);
            // A single cap fan replaces one quad (one zero-area triangle)
            // per side. Keep the rim separate from the flat-shaded walls.
            int cap=vertices.Count,first=-1,previous=-1;
            if(lightCourse && taper>0)Bud(top,Vector3.up,Tint(c),255);
            for(int j=1;j<=n;j++)
            {
                float theta=j*Tau/n;
                var w=bearing*V(rx*Mathf.Cos(theta),0,rz*Mathf.Sin(theta));
                Quad(c,center+v,top+v*taper,top+w*taper,center+w);
                if(taper>0 && lightCourse)
                {
                    int rim=vertices.Count;
                    Bud(top+w*taper,Vector3.up,Tint(c),255);
                    if(j==1)first=rim;
                    else Triangle(previous,cap,rim);
                    if(j==n)Triangle(rim,cap,first);
                    previous=rim;
                }
                else if(taper>0)Quad(c,top+v*taper,top,top,top+w*taper);
                v=w;
            }
        }
        // Corners of an n-sided turn, shared by thousands of small ovals.
        readonly Vector2[][] turns=new Vector2[64][];
        Vector2[] Turn(int n)
        {
            var turn=n<turns.Length?turns[n]:null;
            if(turn!=null)return turn;
            turn=new Vector2[n];
            for(int i=0;i<n;i++)turn[i]=new Vector2(Mathf.Cos(i*Tau/n),Mathf.Sin(i*Tau/n));
            if(n<turns.Length)turns[n]=turn;
            return turn;
        }
        void Oval(int c,float x,float y,float z,float w,float h,float depth,int n=9,int rows=6)
        {
            // Small rounded details dominate spectator faces, rail lights and
            // storefronts. Preserve the extra rings on larger silhouettes.
            if(lightCourse && w<1 && h<1 && depth<1)
            {
                n=Mathf.Max(5,n*2/3);
                rows=Mathf.Max(4,rows*2/3);
            }
            Vector3 center=origin+bearing*V(x,y,z);
            Vector3 across=bearing*Vector3.right,up=bearing*Vector3.up,ahead=bearing*Vector3.forward;
            var turn=Turn(n);
            var tint=Tint(c);
            for(int j=0;j<=rows;j++)
            {
                float a=Mathf.PI*(j/(float)rows-.5f),r=Mathf.Cos(a),v=Mathf.Sin(a);
                var shade=Color32.Lerp(new Color32((byte)(tint.r*.54f),(byte)(tint.g*.56f),(byte)(tint.b*.79f),255),tint,
                    Mathf.Clamp01(.68f+.61f*v));
                int k=vertices.Count;
                for(int i=0;i<n;i++)
                {
                    float u=turn[i].x*r,t=turn[i].y*r;
                    vertices.Add(center+across*(u*w)+up*(v*h)+ahead*(t*depth));
                    colors.Add(shade);normals.Add((across*(u/w)+up*(v/h)+ahead*(t/depth)).normalized);
                    if(j==0)continue;
                    int m=k+i,o=k+(i+1)%n;
                    if(j<rows){faces.Add(m-n);faces.Add(m);faces.Add(o);}
                    if(j>1){faces.Add(m-n);faces.Add(o);faces.Add(o-n);}
                }
            }
        }
        Mesh FinishMesh(string name,bool keepReadable=false)
        {
            var mesh=new Mesh{name=name};
            if(vertices.Count>65534)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);
            mesh.SetTriangles(faces,0);
            if(!keepReadable)mesh.UploadMeshData(true);
            vertices.Clear();normals.Clear();colors.Clear();faces.Clear();
            meshes.Add(mesh);
            return mesh;
        }
        Transform Bake(string name)
        {
            return vertices.Count==0?null:PlaceMesh(FinishMesh(name),root,Vector3.zero);
        }
        Transform PlaceMesh(Mesh mesh,Transform parent,Vector3 pivot,Material paint=null)
        {
            var part=new GameObject(mesh.name);
            part.transform.SetParent(parent,false);
            part.transform.localPosition=pivot;
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=paint?paint:enamel;
            // Project building and tree silhouettes onto the street. Keep the
            // small individual accessories of the audience out of shadow maps.
            renderer.shadowCastingMode=parent==root?ShadowCastingMode.On:ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return part.transform;
        }
        void Dynamic(string name,Vector3 pivot,Action shape,Action<Transform,float> move)
        {
            Moving(name,pivot,shape,move);
        }

        // The exporter stores a pivot plus a world-space axle (thousandths)
        // for each moving landmark. Only the decorative part moves. Support
        // columns and other grounded structures remain on their solid hulls.
        void AnimateLandmarks(Transform course)
        {
            Transform wheel=null;
            var axle=Vector3.forward;
            var cabins=new List<(Transform cabin, Vector3 home)>();
            foreach(Transform part in course)
            {
                if(!part.name.StartsWith("Scenic ",StringComparison.Ordinal))continue;
                var tag=part.name.Split(' ');
                var axis=V(int.Parse(tag[2]),int.Parse(tag[3]),int.Parse(tag[4])).normalized;
                var home=part.localPosition;
                float phase=home.x*.27f+home.z;
                if(tag[1].StartsWith("coaster",StringComparison.Ordinal))
                {
                    // The exported pivot is the ride's origin. Its local X
                    // is reflected with the course so its model still rides
                    // the same bank of rails as the browser version.
                    float delay=int.Parse(tag[1].Substring(7))*.18f;
                    var basis=Quaternion.LookRotation(axis);
                    Vector3 Point(float t)=>basis*V(-46*Mathf.Sin(t),
                        25+16*Mathf.Sin(2*t+.2f)+5*Mathf.Cos(3*t),23*Mathf.Cos(t));
                    landmarks.Add(time=>{
                        float t=time*.62f-delay;
                        Vector3 p=Point(t);
                        part.localPosition=home+p;
                        part.localRotation=Quaternion.FromToRotation(axis,Point(t+.01f)-p);
                    });
                    continue;
                }
                switch(tag[1])
                {
                    case "wheel": wheel=part;axle=axis;break;
                    case "pod": cabins.Add((part,home));break;
                    case "balloon":
                        landmarks.Add(t=>part.localPosition=home+Vector3.up*(1.44f*Mathf.Sin(t*.93f+phase)));
                        break;
                    case "spinner":
                        landmarks.Add(t=>part.localRotation=Quaternion.AngleAxis(-48.7f*t,axis));
                        break;
                    case "carousel":
                        landmarks.Add(t=>part.localRotation=Quaternion.AngleAxis(25.2f*t,Vector3.up));
                        break;
                    case "pendulum":
                        landmarks.Add(t=>part.localRotation=Quaternion.AngleAxis(36*Mathf.Sin(t*1.7f),axis));
                        break;
                    case "kite":
                        landmarks.Add(t=>part.localRotation=Quaternion.AngleAxis(
                            11*Mathf.Sin(phase+t*1.9f)+4*Mathf.Sin(t*4),axis));
                        break;
                    case "sail":
                        landmarks.Add(t=>{
                            part.localPosition=home+axis*(18*Mathf.Sin(phase+t*.11f))+
                                Vector3.up*(.23f*Mathf.Sin(phase+t*1.73f));
                            part.localRotation=Quaternion.AngleAxis(3*Mathf.Sin(phase+t*1.3f),axis);
                        });
                        break;
                }
            }
            if(wheel)landmarks.Add(t=>{
                var rotation=Quaternion.AngleAxis((id>=SimRace.CloudCarnival?4.75f:1.5f)*t,axle);
                wheel.localRotation=rotation;
                // Orbit the spindle while the floors stay level.
                var center=wheel.localPosition;
                foreach(var pod in cabins)pod.cabin.localPosition=center+rotation*(pod.home-center);
            });
        }

        public CourseScenery(Transform parent,SimRace simulation,Transform course=null)
        {
            sim=simulation;id=simulation.Track.Id;
            lightCourse=RaceGraphics.Fast;
            rand=new System.Random(1009+id*101);
            root=new GameObject("Beyond the circuit").transform;
            root.SetParent(parent,false);
            enamel=new Material(Resources.Load<Shader>("KartArt")){name="District colors"};
            enamel.SetFloat("_Gloss",.08f);
            enamel.SetFloat("_Cull",0);
            enamel.SetFloat("_Scenic",1);
            foliage=new Material(enamel){name="Wind in the leaves"};
            foliage.EnableKeyword("KART_FOLIAGE");
            gardenRandom=new System.Random(id*739+27);
            if(sim.Arena!=null){BuildArenaDistrict();return;}
            if(id>=15&&course)AnimateLandmarks(course);
            foreach(var craft in sim.Aircraft)
            {
                foreach(var c in sim.Clearing(craft,true))Mark(airfields,c.X,c.Z,c.Radius);
                foreach(var c in sim.Clearing(craft,false))Mark(pads,c.X,c.Z,c.Radius);
            }
            // These venues already have complete hand-placed scenery. Don't
            // build a city below the clouds, over the pumpkin festival or round
            // the Grand Prix circuits.
            if(id==SimRace.CloudCarnival || id==SimRace.PumpkinParade || SimRace.GrandPrix(id)){BuildAudience();return;}
            Reserve();
            // A single island at a fixed station, independent of the length
            // and number of waterfront districts.
            if(id==9&&Frame(452,1,82,20,true))
            {
                bearing*=Quaternion.Euler(0,-36,0);
                Liberty();
                Bake("Liberty Island");
            }
            int count=Mathf.CeilToInt(sim.Length/96);
            float step=sim.Length/count;
            for(int i=0;i<count;i++)
            {
                float d=i*step;
                if((id==2 || id==3 || id==18) && i%3==0) Garlands(d+52);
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
                BakePlanting("Trees "+i);
            }
            BuildAudience();
            PlantRoadsides();
            Dress();
            reserved.Clear();water.Clear();airfields.Clear();pads.Clear();
            vertices.TrimExcess();normals.TrimExcess();colors.TrimExcess();faces.TrimExcess();
        }
        public void Draw(SimKart[] local,float time)
        {
            foreach(var animate in landmarks)animate(time);
            foreach(var animate in animators)animate(time);
            AnimateAudience(local,time);
        }
        // A race on the course we have just left gets the same scenery back.
        // Growing it again takes as long as everything else put together.
        struct Wall
        {
            public float X, Z, Wide, Deep, Yaw, Low, High;
            public void Raise(SimRace sim) => sim.AddSolid(X,Z,Wide,Deep,Yaw,Low,High);
        }
        readonly List<Wall> walls=new List<Wall>();
        readonly List<(SimPose a,SimPose b,SimPose c)> banks=new List<(SimPose,SimPose,SimPose)>();
        static CourseScenery kept;
        static string keptPlan;

        // Everything the scenery makes room for. The rest follows from the
        // course, which grows the same way every time.
        static string Plan(SimRace sim)
        {
            var plan=new System.Text.StringBuilder();
            plan.Append(sim.Track.Id).Append(RaceGraphics.Fast?" light":" full");
            void Place(SimPose p)=>plan.Append(' ').Append(p.X.ToString("R")).Append(' ').Append(p.Y.ToString("R")).Append(' ').Append(p.Z.ToString("R"));
            foreach(var craft in sim.Aircraft)
            {
                plan.Append(" |");
                foreach(var c in sim.Clearing(craft,true))plan.Append(' ').Append(c.X.ToString("R")).Append(' ').Append(c.Z.ToString("R")).Append(' ').Append(c.Radius.ToString("R"));
                foreach(var c in sim.Clearing(craft,false))plan.Append(' ').Append(c.X.ToString("R")).Append(' ').Append(c.Z.ToString("R")).Append(' ').Append(c.Radius.ToString("R"));
            }
            foreach(var stand in sim.GunPickups)Place(stand.At);
            foreach(var stand in sim.PrizeBoxes)Place(stand.At);
            return plan.ToString();
        }

        public static CourseScenery ForRace(Transform parent,SimRace sim,Transform course)
        {
            string plan=Plan(sim);
            var old=kept;
            kept=null;
            if(old!=null && old.root && keptPlan==plan)
            {
                old.Return(parent,sim,course);
                return old;
            }
            old?.Dispose();
            keptPlan=plan;
            return new CourseScenery(parent,sim,course);
        }

        void Return(Transform parent,SimRace race,Transform course)
        {
            sim=race;
            root.SetParent(parent,false);
            root.gameObject.SetActive(true);
            foreach(var wall in walls)wall.Raise(sim);
            foreach(var bank in banks)sim.AddBank(bank.a,bank.b,bank.c);
            landmarks.Clear();
            if(id>=15&&course)AnimateLandmarks(course);
            ClearAudience();
        }

        public void PutAway()
        {
            // Unity takes the world apart by itself when the game closes.
            if(!root)return;
            if(sim.Arena!=null){Dispose();return;}
            if(kept!=null && kept!=this)kept.Dispose();
            kept=this;
            root.gameObject.SetActive(false);
            root.SetParent(null,false);
        }

        public void Dispose()
        {
            if(root)Object.Destroy(root.gameObject);
            foreach(var mesh in meshes)Object.Destroy(mesh);
            if(enamel)Object.Destroy(enamel);
            if(foliage)Object.Destroy(foliage);
        }

        void Tree(float x,float z,float h,int c,bool poplar=false)
        {
            float y=Base(x,z);
            if(h>=8)Solid(x,y+h*.25f,z,h*.091f,h*.62f,h*.091f);
            Plant(poplar?Species.Poplar:Species.Cottonwood,x,y,z,h,c);
        }

        void Flowers(bool sun, int color)
        {
            float h=sun?1.25f:.38f;
            for(int i=-2;i<=2;i++)
            {
                float x=i*.624f,z=R(-.45f,.41f),y=Base(x,z);
                float reach=h*R(.79f,1.26f);
                Plant(Species.Flower,x,y-.15f,z,reach+.16f,sun?0xffcc1e:color);
            }
        }
        void Verge(float d,int side,int i)
        {
            if(Prairie)
            {
                // Wildflower clumps at the edge of the wheat. Leave a break
                // across the wooden approach ramps and riparian banks.
                if(!Frame(d,side,18.8f,2.3f))return;
                if(i%3==0)Flowers(id==0||id==4,id==12?0xffcf28:id==5?0xff7841:0xb690ff);
                else if(id==12 && i%5==0)
                    Plant(Species.Cedar,0,Base(0,0),0,R(2.3f,4.2f),0x37694e);
                else
                {
                    for(int n=-1;n<=1;n++)
                    {
                        float x=n*1.21f;
                        Plant(Species.Shrub,x,Base(x,0)-.16f,0,R(.63f,1.23f),
                            n==0?0x8db334:id==5?0xbf7130:0x668c2f);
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
                    Plant(Species.Ivy,tip.x,tip.y,tip.z,t*.84f,0x5ba78b);
                }
                if(i%5==0)
                {
                    Box(Navy,0,2.8f,0,.174f,5,.16f);
                    Box(0x623878,0,5.2f,0,1.138f,1.413f,.14f,45);
                    Box(Mint,0,5.18f,.089f,.42f,.77f,.16f,45);
                }
            }
            else if(id==10 || id==18&&!Greenbelt(d) || (id==3 && i%2==0))
            {
                // Blade signs, lamps and a three-color chase down Broadway.
                int c=id==3?0xff8059:i%3==0?Aqua:i%3==1?Pink:Gold;
                float h=id==10?6.43f:4.7f;
                Box(Ink,0,h*.5f-.18f,0,.18f,h+.72f,.176f);
                Box(Ink,0,h,.2f,1.33f,2.43f,.87f,0,0,side*43);
                for(int j=-2;j<=2;j++)Box(c,0,h+j*.454f,.2f,1.384f,.175f,.955f,0,0,side*43);
                Oval(Cream,0,h+1.42f,.193f,.266f,.266f,.266f);
                if(i%3!=0)HangingBasket(c);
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
                    Plant(Species.Shrub,n*1.03f,.6f,0,.54f,id==3?0x32765e:0x387743);
                for(int j=-3;j<=3;j++)
                    Plant(Species.Flower,j*.46f,.7f,.24f,.54f,id==6?Gold:id==11?Coral:id==2?Cream:Pink);
            }
        }

        // A ring of sloped, irregular strata. The base vertices use the
        // exported heightfield so the rim merges with hills and gullies.
        void Ridge(float width,float height,bool gypsum)
        {
            const int count=23;
            int c=id==5||id==12?0xb45134:id==4?0xc8a536:id==1?0xb97539:0x7ba735;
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
                    banks.Add((a,b,c1));banks.Add((a,c1,d));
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
                if(id==12)Ridge(42,R(12,31),true);
                else if(id==5||id==1&&i%3==0)Ridge(42,id==5?R(18,39):R(14,24),true);
                else Ridge(42,R(5,11),false);
            }
            if(id==12)
            {
                // Short cedar stands interrupt the open Gyp Hills grass.
                if(i%3!=0&&Frame(d,side,R(29,47),11))
                    for(int n=-2;n<=2;n++)
                    {
                        float x=n*3.2f,z=R(-4,3);
                        Plant(Species.Cedar,x,Base(x,z),z,R(2.4f,6.3f),n%2==0?0x3b7152:0x4b6733);
                    }
                if(i%6==2&&Frame(d+46,side,76,14))Turbine(true);
                return;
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
            else if(id==4&&i%30==6)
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
            foreach(var s in Both)if(!Stand(d,s,17.44f,1.8f,false)||Touches(airfields,origin,1.8f))return;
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
            bool theater=id==10,lofts=id==3||id==11||id==14;
            bool park=Greenbelt(d)||id==6||id==9||id==11&&(d<1678||d>4293)||id==3&&side>0&&d>409&&d<1290;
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
            // The international circuits import their own layered skylines.
            if(id>=15)return;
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
                float h=theater?R(54,113):id==3?R(36,61):id==9||id==14?R(51,89):id==2||id==13?R(19,35):R(27,53);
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
                        Plant(Species.Ivy,-1+j*.51f,11.6f,.937f,len*1.56f,0x578576);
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
            if(id==9&&d>385&&d<555)return; // leave the harbor clear around Liberty Island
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

        // The eleven-point outline of Fort Wood, Richard Morris Hunt's
        // pedestal and the copper figure share one waterfront mesh.
        // Compress the plinth to keep the flame in the low chase camera.
        void Liberty()
        {
            const int Jade=0x62c1a9,Dark=0x297574,Light=0x9cd9ba,Blue=0x204d55;
            const int Stone=0xcca77c,Trim=0xffdda5,BaseStone=0x886659;
            Ring(0x68686b,0,-2,0,20,17,3,.96f,28);
            Ring(0x71903e,0,.9f,0,19,16,1,.96f,28);
            for(int i=0;i<22;i++)
            {
                var a=Radial(i*Tau/22)*(i%2==0?16:12);
                var b=Radial((i+1)*Tau/22)*(i%2==0?12:16);
                var low=origin+Vector3.up*1.75f;
                var x=bearing*a;var z=bearing*b;var top=Vector3.up*2.4f;
                Quad(BaseStone,low+x,low+x+top,low+z+top,low+z);
                Quad(Stone,low+x+top,low+top,low+top,low+z+top);
                Beam(Trim,a+top+Vector3.up*1.75f,b+top+Vector3.up*1.75f,.29f);
            }
            Box(BaseStone,0,4.91f,0,17.2f,1.61f,17.2f);
            for(int j=0;j<9;j++)
            {
                float w=15.7f-.53f*j;
                Box(Stone,0,6.12f+j*.81f,0,w,.82f,w);
                Box(BaseStone,0,5.78f+j*.81f,0,w+.04f,.08f,w+.04f);
            }
            foreach(int s in Both)
            {
                Box(BaseStone,0,8.02f,7.53f*s,2.4f,3.8f,.88f);
                Box(Trim,0,10.08f,7.55f*s,3.22f,.46f,1.03f);
                for(int j=-2;j<=2;j++)
                {
                    Box(Blue,2*j,14.27f,5.51f*s,1.16f,1.69f,.45f);
                    Box(Blue,5.51f*s,14.27f,2*j,.45f,1.69f,1.16f);
                }
            }
            Box(Trim,0,13,0,13.25f,.74f,13.25f);
            Box(Stone,0,14.2f,0,11.13f,2.4f,11.13f);
            Box(Trim,0,15.58f,0,13.67f,.89f,13.67f);
            Box(Dark,0,16.28f,0,11.63f,.65f,11.63f);
            Ring(Jade,0,16.56f,0,5.55f,5.55f,.98f,.91f,24);

            // Slight contrapposto. Carry the folds of the robe through each
            // cross-section, rotating from the hem into the gathered waist.
            const int slices=72;
            var seam=new Vector3[slices];
            var rows=new[] {
                V(4.3f,17.46f,3.86f),V(4.15f,19,3.74f),V(3.72f,22,3.15f),
                V(3.54f,25.2f,2.89f),V(3.1f,28,2.3f),V(3.46f,30.1f,2.71f),
                V(3.75f,32,2.37f),V(3.17f,33.81f,1.95f),V(1.24f,34.8f,1.28f)
            };
            for(int row=0;row<rows.Length;row++)
            {
                var ring=rows[row];
                float shift=Mathf.Sin(row*.71f)*.39f;
                var prior=seam;
                seam=new Vector3[slices];
                for(int j=0;j<slices;j++)
                {
                    var dir=Radial(j*Tau/slices);
                    float fold=1+.079f*Mathf.Sin(j*Tau/6+row*.59f)+.032f*Mathf.Cos(j*.44f-row);
                    float drape=(row>3&&row<8?dir.x*.69f:0);
                    seam[j]=origin+bearing*V(dir.x*ring.x*fold+shift,ring.y+drape,dir.z*ring.z*fold);
                }
                if(row==0)continue;
                for(int j=0;j<slices;j++)
                {
                    int k=(j+1)%slices;
                    Quad(j%6==1?0x4daa96:Jade,prior[j],seam[j],seam[k],prior[k]);
                }
            }

            void Limb(int color,Vector3 a,Vector3 b,float from,float to,int n=12)
                =>Twig(origin+bearing*a,origin+bearing*b,from,to,Tint(color),n);
            // The raised right arm is on the viewer's left (+local X).
            Limb(Jade,V(2.41f,32,0),V(4.36f,36.24f,0),2.22f,1.68f);
            Limb(Light,V(4.36f,35.65f,0),V(5.47f,41.94f,.18f),1.25f,.84f);
            Oval(Jade,5.49f,42.35f,.22f,1.35f,1.59f,1.08f,14,9);
            for(int i=0;i<4;i++)Oval(Light,5.58f,41.72f+i*.44f,.86f,.95f,.275f,.53f);
            // Tablet tucked against the left forearm.
            Limb(Jade,V(-2.72f,32.45f,0),V(-4.55f,28.45f,.53f),1.84f,1.39f);
            Box(Dark,-3.47f,31.2f,2.35f,3.36f,5.56f,.72f,21,-6);
            Box(0x78beaa,-3.47f,31.2f,2.74f,3.12f,5.31f,.15f,21,-6);
            Limb(Light,V(-4.55f,28.45f,.53f),V(-4.04f,29.74f,3.23f),1.18f,.81f);
            Oval(Jade,-3.76f,30,3.42f,.98f,1.26f,.55f);
            for(int j=0;j<3;j++)
                Limb(Light,V(-2.79f,33-j*.84f,1.41f),V(2.65f,29.74f-j*.87f,2.05f),.39f,.57f);

            // Diadem with twenty-five openings and seven tapered rays.
            Ring(Dark,0,33.74f,0,1.22f,1.16f,2.4f);
            Oval(Jade,0,36.91f,.18f,1.73f,1.99f,1.63f,19,12);
            foreach(int side in Both)
            {
                Oval(Dark,1.45f*side,36.72f,-.62f,.74f,1.78f,1.68f);
                Oval(Blue,.61f*side,37,1.66f,.382f,.114f,.137f);
                Oval(Light,.64f*side,37.27f,1.68f,.536f,.135f,.21f);
            }
            Oval(Light,0,36.76f,1.78f,.215f,.535f,.339f);
            Oval(Dark,0,35.96f,1.61f,.49f,.092f,.134f);
            Ring(Dark,0,37.99f,0,2.26f,2.26f,.97f,1,28);
            Ring(Light,0,38.88f,0,2.43f,2.43f,.25f,.92f,28);
            Oval(Jade,0,38.85f,0,2.04f,1.02f,2.04f,16,7);
            for(int j=0;j<25;j++)
            {
                var dir=Radial(j*Tau/25)*2.25f;
                Box(Blue,dir.x,38.5f,dir.z,.32f,.59f,.18f,0,0,90-j*360f/25);
            }
            for(int j=-3;j<=3;j++)
            {
                float a=j*.53f;
                var dir=V(Mathf.Sin(a),Mathf.Cos(a),-.14f);
                var basePoint=V(0,38.74f,0);
                Limb(Light,basePoint+dir*1.49f,basePoint+dir*5.28f,.51f,.021f,7);
            }
            Ring(Dark,5.5f,40.92f,.23f,.61f,.61f,4.02f,1.4f);
            Ring(Jade,5.5f,44.47f,.23f,.89f,.89f,1.46f,2.41f,16);
            Ring(Dark,5.5f,45.79f,.23f,2.44f,2.44f,.402f,1,16);
            Oval(Gold,5.5f,47.4f,.23f,1.57f,1.81f,1.34f,15,8);
            Limb(0xffdf53,V(5.45f,47.72f,.2f),V(6.74f,50.54f,.2f),1.42f,.025f);
            Limb(0xffb516,V(4.91f,47.69f,.3f),V(4.51f,49.7f,.3f),.86f,.025f);
        }
    }
}
