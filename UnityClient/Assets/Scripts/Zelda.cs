using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // One set of meshes and joint samples for the original Labrador.
        // Each seat sees the pass nearest its kart, on its own camera layer.
        sealed class Zelda
        {
            struct Joint
            {
                public Vector3 position,scale;
                public Quaternion rotation;
            }
            readonly Material coat;
            readonly Mesh[] shapes;
            readonly Joint[,] samples;
            readonly Transform[,] parts;
            readonly Transform[] dogs, signs, shades;
            readonly int frames, count;
            readonly float fps, speed, size;

            public Zelda(int seats, Transform parent, Mesh ellipse, Material glow)
            {
                var asset=Resources.Load<TextAsset>("Ported/Zelda");
                if(!asset)throw new InvalidDataException("Run npm run unity:prepare to export Zelda");
                using(var reader=new BinaryReader(new MemoryStream(asset.bytes)))
                {
                    float F()=>reader.ReadSingle();
                    int I()=>(int)F();
                    Vector3 V()=>new Vector3(F(),F(),F());
                    count=I();frames=I();fps=F();speed=F();size=F();
                    parts=new Transform[seats,count];
                    shapes=new Mesh[count+1];
                    dogs=new Transform[seats];signs=new Transform[seats];shades=new Transform[seats];
                    coat=new Material(Resources.Load<Shader>("PartyPlastic"));
                    for(int seat=0;seat<seats;seat++)
                    {
                        dogs[seat]=Parent(new GameObject("Zelda"),parent);
                        dogs[seat].localScale=new Vector3(-size,size,size);
                        shades[seat]=Toy(parent,ellipse,glow,27+seat);
                        shades[seat].localScale=new Vector3(.69f,1,.96f);
                    }
                    for(int part=0;part<=count;part++)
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
                        var mesh=shapes[part]=new Mesh {name="Zelda "+part,vertices=positions,
                            triangles=triangles,normals=normals,colors32=colors};
                        for(int seat=0;seat<seats;seat++)
                            if(part==count)signs[seat]=Toy(parent,mesh,coat,27+seat);
                            else parts[seat,part]=Toy(link<0?dogs[seat]:parts[seat,link],mesh,coat,27+seat);
                    }
                    samples=new Joint[frames,count];
                    for(int i=0;i<frames;i++)
                        for(int j=0;j<count;j++)
                            samples[i,j]=new Joint{position=V(),rotation=new Quaternion(F(),F(),F(),F()),scale=V()};
                    if(reader.BaseStream.Position!=reader.BaseStream.Length)
                        throw new InvalidDataException("Invalid Zelda animation");
                }
            }

            static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
            static void Show(Transform node,bool visible)
            {
                if(node.gameObject.activeSelf!=visible)node.gameObject.SetActive(visible);
            }
            public void Draw(SimRace sim, SimKart k, int seat, Camera camera)
            {
                float t=sim.Time, interval=sim.Length/4, start=8-speed*t;
                int pass=Mathf.RoundToInt((k.Distance-start)/interval);
                float gap=start+pass*interval-k.Distance;
                var dog=dogs[seat];var sign=signs[seat];var shade=shades[seat];
                bool visible=k.Cut<0 && gap> -14 && gap<125;
                bool tag=visible && gap>4 && gap<76;
                Show(dog,visible);Show(shade,visible);Show(sign,tag);
                if(!visible)return;
                float x=7.64f+.135f*Mathf.Sin(t*2.12f);
                int side=pass%2==0?1:-1;
                // Step clear of the passing field. Never add a collider or
                // change a kart's path, even on a narrow bridge.
                float d=sim.Wrap(k.Distance+gap);
                foreach(var r in sim.Karts)
                {
                    if(r.Cut>=0 || r.Lane*side<5)continue;
                    float offset=sim.Wrap(d-r.Distance+sim.Length/2)-sim.Length/2;
                    x+=Math.Max(0,r.Lane*side+2.53f-x)*(1-Smooth(6,24,Math.Abs(offset)));
                }
                var road=sim.Sample(d,x*side);
                var pos=Point(road);
                var angle=Quaternion.Euler(-Mathf.Atan(road.Grade)*Rad,road.Yaw*Rad,road.Roll*Rad);
                dog.SetPositionAndRotation(pos+Vector3.up*(1.98f*Mathf.Sin(Mathf.PI*Smooth(9.03f,10.89f,x))),
                    angle*Quaternion.Euler(0,180,0));
                shade.SetPositionAndRotation(pos+Vector3.up*.07f,angle);
                float phase=Mathf.Repeat(t*fps,frames);
                int a=(int)phase,b=(a+1)%frames;
                float u=phase-a;
                for(int i=0;i<count;i++)
                {
                    var first=samples[a,i];var last=samples[b,i];
                    var part=parts[seat,i];
                    part.localPosition=Vector3.Lerp(first.position,last.position,u);
                    part.localRotation=Quaternion.Slerp(first.rotation,last.rotation,u);
                    part.localScale=Vector3.Lerp(first.scale,last.scale,u);
                }
                if(!tag)return;
                sign.position=dog.position+Vector3.up*(4.1f+.061f*Mathf.Sin(t*4.23f));
                sign.rotation=Quaternion.LookRotation(camera.transform.position-sign.position);
                float s=Smooth(4,9,gap)*(1-Smooth(57,76,gap))*(.54f+gap*.011f);
                sign.localScale=new Vector3(-s,s,s);
            }
            public void Dispose()
            {
                foreach(var mesh in shapes)Object.Destroy(mesh);
                Object.Destroy(coat);
            }
        }
        Zelda zelda;
    }
}
