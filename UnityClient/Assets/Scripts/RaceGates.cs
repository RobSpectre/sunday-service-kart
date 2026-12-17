using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // One mesh per symbol, shared by every instance along the course.
        // Road marks are projected onto the camber of their own lane.
        sealed class Beacon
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

            public Mesh Arch(int step,bool pit=false,bool speed=false)
            {
                Color trim=pit?Mint:speed?Lemon:Cyan, fill=pit?Green:speed?Amber:Blue;
                float h=pit||speed?4.51f:2.35f;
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
                if(pit || speed)
                {
                    var c=Vector3.up*(h+.56f);
                    Stroke(c-Vector3.right*2.68f,c+Vector3.right*2.68f,.36f,Ink,Ink);
                    Stroke(c-Vector3.right*2.68f,c+Vector3.right*2.68f,.15f,trim,trim);
                    Tile(c-Vector3.up*1.09f,c+Vector3.right*1.09f,c+Vector3.up*1.09f,c-Vector3.right*1.09f,Ink,Ink);
                    Tile(c-Vector3.up*.96f,c+Vector3.right*.96f,c+Vector3.up*.96f,c-Vector3.right*.96f,fill,trim);
                    if(pit)
                    {
                        Stroke(c-Vector3.up*.59f,c+Vector3.up*.59f,.39f,Milk,Milk);
                        Stroke(c-Vector3.right*.59f,c+Vector3.right*.59f,.39f,Milk,Milk);
                    }
                    else for(int i=-1;i<=1;i+=2)
                    {
                        var tip=c+Vector3.up*(.18f+i*.21f);
                        for(int j=-1;j<=1;j+=2)
                            Stroke(tip,tip+new Vector3(j*.43f,-.34f,0),.18f,Milk,Milk);
                    }
                }
                if(pit)
                {
                    var c=new Vector3(0,.128f,-1.2f);
                    Stroke(c-Vector3.forward*1.91f,c+Vector3.forward*1.91f,3.87f,Green,Mint,true);
                    Stroke(c-Vector3.forward*1.42f,c+Vector3.forward*1.42f,.81f,Milk,Milk,true);
                    Stroke(c-Vector3.right*1.42f,c+Vector3.right*1.42f,.81f,Milk,Milk,true);
                }
                else for(int i=0;i<(speed?3:step+1);i++)
                {
                    var tip=new Vector3(0,.122f,.81f-i*1.52f);
                    for(int j=-1;j<=1;j+=2)
                    {
                        var corner=tip+new Vector3(j*2.04f,0,-.97f);
                        Stroke(tip,corner,.94f,Ink,Ink,true);
                        Stroke(tip,corner,.65f,Milk,trim,true);
                    }
                }
                return Finish(pit?"Service lane":speed?"Express lane":"Slalom");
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
        readonly List<(Transform t,Quaternion basis)> hoops=new List<(Transform,Quaternion)>();
        void BuildSigns()
        {
            var b=new Beacon();
            signs=new[]{b.Hoop(),b.Arch(0),b.Arch(1),b.Arch(2),b.Arch(0,true),b.Arch(0,false,true)};
            foreach(var gate in sim.Gates)
            {
                if(gate.Kind==SimGate.Air)
                {
                    var t=PutSign(signs[0],gate.Pose);
                    t.position+=Vector3.up*4.33f;
                    hoops.Add((t,t.rotation));
                }
                else if(gate.Kind==SimGate.Slalom)PutSign(signs[1+gate.Step],gate.Pose);
                else
                {
                    PutSign(signs[4],gate.Pose);
                    PutSign(signs[5],sim.Sample(gate.Distance,-gate.Lane));
                }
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
            var twist=Quaternion.AngleAxis(time*41,Vector3.forward);
            foreach(var hoop in hoops)hoop.t.localRotation=hoop.basis*twist;
        }
    }
}
