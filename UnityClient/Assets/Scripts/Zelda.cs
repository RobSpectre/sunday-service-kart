using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // One dog of each kind for the race. Ada and Zelda use layers 25 and 26,
        // leaving the per-seat layers 27–30 for pickups and guides.
        sealed class TrackDog
        {
            struct Joint
            {
                public Vector3 position,scale;
                public Quaternion rotation;
            }
            readonly Material coat;
            readonly Mesh[] shapes;
            readonly Joint[,] samples;
            readonly int layer;
            readonly bool greeting;
            readonly Transform[] parts;
            readonly Transform dog, shade;
            readonly int lastSeat;
            bool anyView;
            int posedTick = -1;
            readonly int frames, count;
            readonly float fps, speed, size;

            public TrackDog(int seats, Transform parent, Mesh ellipse, Material glow, bool greeting=false)
            {
                lastSeat=seats-1;
                this.greeting=greeting;
                layer=greeting ? 25 : 26;
                string name=greeting ? "Ada" : "Zelda";
                var asset=Resources.Load<TextAsset>("Ported/"+name);
                if(!asset)throw new InvalidDataException("Run npm run unity:prepare to export "+name);
                using(var reader=new BinaryReader(new MemoryStream(asset.bytes)))
                {
                    float F()=>reader.ReadSingle();
                    int I()=>(int)F();
                    Vector3 V()=>new Vector3(F(),F(),F());
                    count=I();frames=I();fps=F();speed=F();size=F();
                    parts=new Transform[count];
                    shapes=new Mesh[count];
                    coat=new Material(Resources.Load<Shader>("PartyPlastic"));
                    dog=Parent(new GameObject(name),parent);
                    dog.gameObject.layer=layer;
                    dog.localScale=new Vector3(-size,size,size);
                    shade=Toy(parent,ellipse,glow,layer);
                    shade.localScale=new Vector3(size*.5f,1,size*.7f);
                    dog.gameObject.SetActive(false);
                    shade.gameObject.SetActive(false);
                    for(int part=0;part<count;part++)
                    {
                        int link=I(),vertices=I(),length=I();
                        var positions=new Vector3[vertices];
                        var normals=new Vector3[vertices];
                        var colors=new Color32[vertices];
                        for(int j=0;j<vertices;j++)
                        {
                            positions[j]=V(); normals[j]=V();
                            colors[j]=new Color(F(),F(),F(),1);
                        }
                        var triangles=new int[length];
                        for(int j=0;j<length;j++)triangles[j]=I();
                        var mesh=shapes[part]=new Mesh {name=name+" "+part,vertices=positions,
                            triangles=triangles,normals=normals,colors32=colors};
                        parts[part]=Toy(link<0?dog:parts[link],mesh,coat,layer);
                    }
                    if(reader.BaseStream.Length-reader.BaseStream.Position!=frames*count*10*sizeof(float))
                        throw new InvalidDataException("Re-export "+name+" with npm run unity:prepare");
                    samples=new Joint[frames,count];
                    for(int i=0;i<frames;i++)
                        for(int j=0;j<count;j++)
                            samples[i,j]=new Joint{position=V(),rotation=new Quaternion(F(),F(),F(),F()),scale=V()};
                }
            }

            static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
            public void Draw(SimRace sim, SimKart k, int seat, Camera camera)
            {
                // The starting grid shares the same physical stretch of road.
                // Use unwrapped progress so it never counts as an approach.
                float left=sim.Length-k.Distance;
                bool visible=k.Cut<0 && (greeting ? Math.Abs(k.Distance-10)<110 : left>=0 && left<=125);
                int bit=1<<layer;
                int mask=camera.cullingMask;
                int next=visible ? mask|bit : mask&~bit;
                if(mask!=next)camera.cullingMask=next;
                if(seat==0)anyView=false;
                anyView|=visible;
                if(seat==lastSeat && dog.gameObject.activeSelf!=anyView)
                {
                    dog.gameObject.SetActive(anyView);
                    shade.gameObject.SetActive(anyView);
                }
                if(!visible || posedTick==sim.Tick)return;
                posedTick=sim.Tick;

                // Same two straights and semicircular turns as sharon-animals.js.
                float run=sim.Time*(greeting ? .52f : .6f);
                const float radius=1.2f, half=10+Mathf.PI*radius;
                float travel=Mathf.Repeat(run*speed,2*half);
                int side=travel<half?1:-1;
                float leg=travel%half;
                float turn=Math.Max(0,leg-10)/radius;
                float d=(greeting?10:sim.Length-12)+side*(5-Math.Min(10,leg)-radius*Mathf.Sin(turn));
                float x=7.8f-side*radius*Mathf.Cos(turn);
                foreach(var r in sim.Karts)
                {
                    if(r.Cut>=0 || r.Lane<4 || r.Lane>12)continue;
                    float offset=sim.Wrap(d-r.Distance+sim.Length/2)-sim.Length/2;
                    x+=Math.Max(0,r.Lane+2.53f-x)*(1-Smooth(6,24,Math.Abs(offset)));
                }
                var road=sim.Sample(d,x);
                var pos=Point(road);
                var angle=Quaternion.Euler(-Mathf.Atan(road.Grade)*Rad,road.Yaw*Rad,road.Roll*Rad)
                    *Quaternion.Euler(0,(side==1?180:0)-turn*Rad,0);
                dog.SetPositionAndRotation(pos+Vector3.up*(1.98f*Mathf.Sin(Mathf.PI*Smooth(9.03f,10.89f,x))),
                    angle);
                shade.SetPositionAndRotation(pos+Vector3.up*.07f,angle);
                float phase=Mathf.Repeat(run*fps,frames);
                int a=(int)phase,b=(a+1)%frames;
                float u=phase-a;
                for(int i=0;i<count;i++)
                {
                    var first=samples[a,i];var last=samples[b,i];
                    var part=parts[i];
                    part.localPosition=Vector3.Lerp(first.position,last.position,u);
                    part.localRotation=Quaternion.Slerp(first.rotation,last.rotation,u);
                    part.localScale=Vector3.Lerp(first.scale,last.scale,u);
                }
            }
            public void Dispose()
            {
                foreach(var mesh in shapes)Object.Destroy(mesh);
                Object.Destroy(coat);
            }
        }
        TrackDog zelda, ada;
    }
}
