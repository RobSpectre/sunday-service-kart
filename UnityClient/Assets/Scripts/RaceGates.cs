using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // One mesh per symbol, shared by every instance along the course.
        // Road marks are projected onto the camber of their own lane.
        sealed partial class Beacon
        {
            readonly List<Vector3> points=new List<Vector3>();
            readonly List<Color> colors=new List<Color>();
            readonly List<int> faces=new List<int>();
            static readonly Color Ink=new Color(.025f,.07f,.19f,.96f), Milk=new Color(1,1,.96f);
            static readonly Color Amber=new Color(1,.45f,.04f), Lemon=new Color(1,.9f,.14f);
            static readonly Color Cyan=new Color(.22f,.97f,1), Blue=new Color(.05f,.4f,.96f);
            static readonly Color Mint=new Color(.17f,1,.72f), Green=new Color(.015f,.63f,.38f);

            void Tile(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color near, Color far)
            {
                int start=points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                colors.Add(near); colors.Add(near); colors.Add(far); colors.Add(far);
                faces.Add(start); faces.Add(start+1); faces.Add(start+2);
                faces.Add(start); faces.Add(start+2); faces.Add(start+3);
            }

            void Stroke(Vector3 a, Vector3 b, float width, Color start, Color end, bool ground=false)
            {
                var normal=Vector3.Cross(ground?Vector3.up:Vector3.forward,b-a).normalized*(width*.5f);
                Tile(a-normal,a+normal,b+normal,b-normal,start,end);
            }

            static Vector3 Circle(float angle,float r,float z)
                => new Vector3(Mathf.Sin(angle)*r,Mathf.Cos(angle)*r,z);

            public Mesh Hoop()
            {
                // A double-bevel brass hoop. Light and dark inlays remain
                // legible against prairie sky as well as illuminated billboards.
                for(int i=0;i<96;i++)
                {
                    float a=i*Mathf.PI/48,b=(i+1)*Mathf.PI/48;
                    Tile(Circle(a,2.9f,.22f),Circle(b,2.9f,.22f),Circle(b,3.51f,0),Circle(a,3.51f,0),Ink,Ink);
                    Tile(Circle(a,2.98f,-.1f),Circle(b,2.98f,-.1f),Circle(b,3.19f,-.27f),Circle(a,3.19f,-.27f),Amber,Lemon);
                    Tile(Circle(a,3.19f,-.27f),Circle(b,3.19f,-.27f),Circle(b,3.41f,-.05f),Circle(a,3.41f,-.05f),Milk,Amber);
                    if(i%12<7)continue;
                    Tile(Circle(a,3.57f,0),Circle(b,3.57f,0),Circle(b,3.69f,0),Circle(a,3.69f,0),Lemon,Milk);
                }
                for(int i=0;i<4;i++)
                {
                    var c=Circle(i*Mathf.PI*.5f,3.21f,-.35f);
                    for(int j=0;j<10;j++)
                    {
                        var a=Circle(j*Mathf.PI*.2f,j%2==0?.43f:.201f,0);
                        var b=Circle((j+1)*Mathf.PI*.2f,j%2==0?.201f:.43f,0);
                        Tile(c,c,c+a,c+b,Milk,Lemon);
                    }
                }
                return Finish("Gilt air ring");
            }

            public Mesh Arch(int step,bool speed=false)
            {
                Color trim=speed?Lemon:Cyan, fill=speed?Amber:Blue;
                float h=speed?4.51f:2.35f;
                for(int side=-1;side<=1;side+=2)
                {
                    var foot=new Vector3(2.9f*side,-.24f,0);
                    var top=new Vector3(3.07f*side,h,0);
                    var tab=top+new Vector3(-side*.53f,.56f,0);
                    Stroke(foot,top,.37f,Ink,Ink);
                    Stroke(top,tab,.39f,Ink,Ink);
                    Stroke(foot,top,.225f,fill,trim);
                    Stroke(top,tab,.225f,trim,Milk);
                    Stroke(foot+Vector3.right*side*.24f,top+Vector3.right*side*.24f,.072f,trim,trim);
                    for(int n=1;n<=3;n++)
                    {
                        var tip=Vector3.Lerp(foot,top,n*.205f);
                        Stroke(tip,tip+Vector3.up*.13f,.24f,Milk,Milk);
                    }
                    var mark=new Vector3(2.69f*side,.115f,0);
                    Stroke(mark-Vector3.forward*4,mark,.112f,new Color(trim.r,trim.g,trim.b,0),trim,true);
                    Stroke(mark,mark+Vector3.forward*1.9f,.112f,trim,new Color(trim.r,trim.g,trim.b,0),true);
                }
                if(speed)
                {
                    var c=Vector3.up*(h+.56f);
                    Stroke(c-Vector3.right*2.68f,c+Vector3.right*2.68f,.36f,Ink,Ink);
                    Stroke(c-Vector3.right*2.68f,c+Vector3.right*2.68f,.15f,trim,trim);
                    Tile(c-Vector3.up*1.09f,c+Vector3.right*1.09f,c+Vector3.up*1.09f,c-Vector3.right*1.09f,Ink,Ink);
                    Tile(c-Vector3.up*.96f,c+Vector3.right*.96f,c+Vector3.up*.96f,c-Vector3.right*.96f,fill,trim);
                    for(int i=-1;i<=1;i+=2)
                    {
                        var tip=c+Vector3.up*(.18f+i*.21f);
                        for(int j=-1;j<=1;j+=2)
                            Stroke(tip,tip+new Vector3(j*.43f,-.34f,0),.18f,Milk,Milk);
                    }
                }
                for(int i=0;i<(speed?3:step+1);i++)
                {
                    var tip=new Vector3(0,.122f,.81f-i*1.52f);
                    for(int j=-1;j<=1;j+=2)
                    {
                        var corner=tip+new Vector3(j*2.04f,0,-.97f);
                        Stroke(tip,corner,.94f,Ink,Ink,true);
                        Stroke(tip,corner,.65f,Milk,trim,true);
                    }
                }
                return Finish(speed?"Express lane":"Slalom");
            }

            // One continuous mesh for the protected grid and service box.
            // Sample both edges on the real road so banked starts work too.
            public Mesh Paddock(SimRace sim)
            {
                Vector3 At(float d,float x) => Point(sim.Sample(d,x))+Vector3.up*.115f;
                void Strip(float d,float end,float left,float right,Color color)
                {
                    for(float at=d;at<end;at+=1.5f)
                    {
                        float to=Mathf.Min(at+1.5f,end);
                        Tile(At(at,left),At(at,right),At(to,right),At(to,left),color,color);
                    }
                }
                float start=SimRace.SafeStart, end=SimRace.SafeEnd;
                foreach(float boundary in new[]{start,end})
                {
                    Strip(boundary-.22f,boundary+.22f,-9,9,Mint);
                    for(int j=0;j<18;j++)
                        Strip(boundary-.54f,boundary-.26f,-9+j,-8.45f+j,Milk);
                }
                foreach(float side in new[]{-1f,1f})
                    Strip(start,end,side*8.85f-.13f,side*8.85f+.13f,Mint);
                foreach(var k in sim.Karts)
                {
                    float d=k.Parked.Distance;
                    Strip(d-2.5f,d+2.5f,3.95f,4.07f,Milk);
                    Strip(d-2.5f,d+2.5f,7.73f,7.85f,Milk);
                    Strip(d-2.5f,d-2.37f,4,7.85f,Milk);
                    // Running lanes lead directly to the assigned seat.
                    for(int j=-4;j<4;j+=3)
                    {
                        Stroke(At(d-.69f,j),At(d,j+.7f),.25f,Mint,Milk,true);
                        Stroke(At(d+.69f,j),At(d,j+.7f),.25f,Mint,Milk,true);
                    }
                }
                float a=SimRace.PitStart,b=SimRace.PitEnd;
                Strip(a,b,SimRace.PitLeft,SimRace.PitRight,new Color(.01f,.61f,.47f,.53f));
                Strip(a,b,SimRace.PitRight-.14f,SimRace.PitRight,Milk);
                for(int n=1;n<30;n+=2)Strip(n,n+1,-4.4f,-4.12f,Mint);
                Strip(b-.35f,b,-9,-4.4f,Milk);
                foreach(float d in new[]{4f,15f,25f})
                {
                    Strip(d-.22f,d+3.4f,-8.75f,-4.65f,Ink);
                    Strip(d,d+3,-8.5f,-8.18f,Milk);
                    Strip(d+2.55f,d+3,-8.18f,-7.4f,Milk);
                    Strip(d+1.3f,d+2.55f,-7.72f,-7.4f,Milk);
                    Strip(d+1.3f,d+1.72f,-8.18f,-7.72f,Milk);
                    Strip(d,d+3,-6.97f,-6.61f,Milk);
                    Strip(d+2.55f,d+3,-6.2f,-4.91f,Milk);
                    Strip(d,d+2.55f,-5.72f,-5.4f,Milk);
                }
                return Finish("Protected start and pit lane");
            }

            public Mesh CarKey()
            {
                var head=Vector3.left*.31f;
                for(int i=0;i<24;i++)
                {
                    float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                    Tile(Circle(a,.92f,0),Circle(b,.92f,0),Circle(b,.81f,0),Circle(a,.81f,0),Milk,Lemon);
                    Tile(Circle(a,.81f,0),Circle(b,.81f,0),Vector3.zero,Vector3.zero,Ink,Ink);
                    Tile(head+Circle(a,.34f,0),head+Circle(b,.34f,0),head+Circle(b,.17f,0),head+Circle(a,.17f,0),Amber,Lemon);
                }
                Stroke(Vector3.zero,Vector3.right*.67f,.17f,Lemon,Lemon);
                foreach(float x in new[]{.32f,.58f})
                    Stroke(new Vector3(x,0,0),new Vector3(x,-.28f,0),.17f,Lemon,Amber);
                return Finish("Claim a car");
            }

            Mesh Finish(string name)
            {
                var mesh=new Mesh{name=name};
                mesh.SetVertices(points);
                mesh.SetColors(colors);
                mesh.SetTriangles(faces,0);
                mesh.UploadMeshData(true);
                points.Clear(); colors.Clear(); faces.Clear();
                return mesh;
            }
        }

        Mesh[] signs;
        // Only allocate full vehicle models for parking bays near a local
        // player. Reuse the same three model types throughout a race.
        sealed class Loaner
        {
            public int vehicle;
            public Transform model,key;
            public SimParked bay;
            public bool used;
        }
        readonly List<Loaner> loaners=new List<Loaner>();
        Loaner NewLoaner(int id)
        {
            var model=Parent(KartArt.BuildVehicle(-1,id,lightModels),props);
            var contact=Parent(new GameObject("Spare shadow"),model);
            contact.localPosition=Vector3.up*.092f;
            contact.gameObject.AddComponent<MeshFilter>().sharedMesh=ellipse;
            contact.gameObject.AddComponent<MeshRenderer>().sharedMaterial=glow;
            var slot=new Loaner { vehicle=id, model=model, key=PutSign(signs[6],default(SimPose)) };
            loaners.Add(slot);
            return slot;
        }

        readonly List<(Transform t,Quaternion basis)> hoops=new List<(Transform,Quaternion)>();
        void BuildSigns()
        {
            var b=new Beacon();
            signs=new[]{b.Hoop(),b.Arch(0),b.Arch(1),b.Arch(2),b.Arch(0,true),
                sim.LeMans?b.Paddock(sim):null,sim.LeMans?b.CarKey():null};
            if(sim.LeMans)
            {
                PutSign(signs[5],default(SimPose));
                // Warm the model cache during loading, never at racing speed.
                var models=new HashSet<int>();
                foreach(var p in sim.Spares)
                    if(models.Add(p.Vehicle)) NewLoaner(p.Vehicle);
            }
            foreach(var gate in sim.Gates)
            {
                if(gate.Kind==SimGate.Air)
                {
                    var t=PutSign(signs[0],gate.Pose);
                    t.position+=Vector3.up*4.33f;
                    hoops.Add((t,t.rotation));
                }
                else if(gate.Kind==SimGate.Slalom)PutSign(signs[1+gate.Step],gate.Pose);
                else PutSign(signs[4],gate.Pose);
            }
        }

        Transform PutSign(Mesh mesh,SimPose p)
        {
            var t=Parent(new GameObject(mesh.name),props);
            t.SetPositionAndRotation(Point(p),Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,p.Roll*Rad));
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=glow;
            return t;
        }

        void AnimateSigns(float time)
        {
            foreach(var slot in loaners)slot.used=false;
            foreach(var p in sim.Spares)
            {
                var position=new Vector3(p.X,p.Y,p.Z);
                if(p.AvailableAt>sim.Tick || !NearPlayer(position,RaceGraphics.Fast?95:155))continue;
                Loaner slot=null;
                foreach(var candidate in loaners)
                {
                    if(candidate.used || candidate.vehicle!=p.Vehicle)continue;
                    slot=candidate;
                    if(slot.bay==p)break;
                }
                if(slot==null)slot=NewLoaner(p.Vehicle);
                slot.used=true;
                if(slot.bay!=p)
                {
                    slot.bay=p;
                    slot.model.SetPositionAndRotation(position,Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,p.Roll*Rad));
                }
                slot.key.SetPositionAndRotation(position+Vector3.up*(3.48f+.15f*Mathf.Sin(3*time)),
                    Rotation(p.Yaw+.32f*Mathf.Sin(time*2.3f)));
            }
            foreach(var slot in loaners)
            {
                if(slot.used==slot.model.gameObject.activeSelf)continue;
                slot.model.gameObject.SetActive(slot.used);
                slot.key.gameObject.SetActive(slot.used);
            }
            var twist=Quaternion.AngleAxis(time*41,Vector3.forward);
            foreach(var hoop in hoops)hoop.t.localRotation=hoop.basis*twist;
        }
    }
}
