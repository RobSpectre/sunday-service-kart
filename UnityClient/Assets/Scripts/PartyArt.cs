using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // A kit of coloured toys shared by every station and every camera. Each
    // moving piece (including trim, bulbs and decals) is a single draw.
    sealed partial class PartyArt
    {
        public static readonly Color32 Pink = new Color32(255,80,152,255);
        public static readonly Color32 Cyan = new Color32(6,197,255,255);
        public static readonly Color32 Violet = new Color32(128,86,255,255);
        public static readonly Color32 Mint = new Color32(36,255,188,255);
        public static readonly Color32 Gold = new Color32(255,220,38,255);
        static readonly Color32 Orange = new Color32(255,127,19,255);
        static readonly Color32 Navy = new Color32(7,21,47,255);
        static readonly Color32 Lemon = new Color32(255,251,159,255);
        static readonly Color32 Cream = new Color32(255,255,251,255);
        public static readonly Color32[] Pop = { Pink, Cyan, Violet };

        public readonly Mesh Star, Hoop, Arrows;
        public readonly Mesh[] Row = new Mesh[4], Balloon = new Mesh[3], Gate = new Mesh[2];
        readonly List<Mesh> kit = new List<Mesh>();

        public PartyArt()
        {
            var b = new Builder();
            BuildPals(b);
            b.Star(Vector3.zero,1,true);
            Star = b.Finish("Sunshine star",kit);
            b.Hoop();
            Hoop = b.Finish("Marquee hoop",kit);
            Color32[] rainbow = { Pink, Orange, Mint, Cyan };
            for (int i=0;i<Row.Length;i++)
            {
                b.Ramp(rainbow[i]);
                Row[i] = b.Finish("Launch blocks",kit);
            }
            for (int i=0;i<Balloon.Length;i++)
            {
                b.Balloon(Pop[i]);
                Balloon[i] = b.Finish("Star balloon",kit);
            }
            for (int i=0;i<Gate.Length;i++)
            {
                b.Gate(i==0?Cyan:Violet);
                Gate[i] = b.Finish("Turbo arch",kit);
            }
            b.Arrow(2.39f,1.34f,1.08f,.115f,Navy,0);
            b.Arrow(2.25f,1.31f,.83f,.14f,Mint,0);
            Arrows = b.Finish("Speed stripe",kit);
        }

        public void Dispose()
        {
            foreach (var mesh in kit) Object.Destroy(mesh);
        }

        sealed partial class Builder
        {
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> faces = new List<int>();
            static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
            const float Turn=Mathf.PI*2;

            public Mesh Finish(string name,List<Mesh> kit)
            {
                var m=new Mesh {name=name};
                m.SetVertices(points);m.SetNormals(normals);
                m.SetColors(colors);m.SetTriangles(faces,0);
                m.UploadMeshData(true);
                points.Clear();normals.Clear();colors.Clear();faces.Clear();
                kit.Add(m);
                return m;
            }

            void Vertex(Vector3 p,Vector3 n,Color32 c)
            {
                points.Add(p); normals.Add(n); colors.Add(c);
            }

            void Quad(int a,int b,int c,int d)
            {
                faces.Add(a);faces.Add(b);faces.Add(c);
                faces.Add(c);faces.Add(d);faces.Add(a);
            }

            static Color32 Lamp(Color32 c, int step)
            {
                // Alpha is the chase-light phase. The material is opaque.
                c.a=(byte)(step%12*20);
                return c;
            }

            // Each side includes the two rounded edges and four corners.
            // Project the outer grid onto an inset box, then offset the
            // resulting normal by the bevel radius for a soft silhouette.
            public void Block(Vector3 center,Vector3 size,float radius,Color32 c,float tilt=0)
            {
                Quaternion q=Spin*Quaternion.AngleAxis(tilt,Z);
                center=Spin*center;
                Vector3 half=size*.5f, inset=half-radius*Vector3.one;
                for (int dim=0;dim<3;dim++)
                for (int sign=-1;sign<=1;sign+=2)
                {
                    int u=(dim+1)%3,v=(dim+2)%3;
                    for (int y=0;y<4;y++)
                    for (int x=0;x<4;x++)
                    {
                        var p=Vector3.zero;
                        p[dim]=sign*half[dim];
                        p[u]=x==0?-half[u]:x==1?-inset[u]:x==2?inset[u]:half[u];
                        p[v]=y==0?-half[v]:y==1?-inset[v]:y==2?inset[v]:half[v];
                        Vector3 core=Vector3.Min(inset,Vector3.Max(-inset,p));
                        Vector3 n=(p-core).normalized;
                        int index=points.Count;
                        Vertex(center+q*(core+radius*n),q*n,c);
                        if (x>0 && y>0) Quad(index-5,index-4,index,index-1);
                    }
                }
            }

            public void Oval(Vector3 center,Vector3 radii,Color32 c,int around=10,int rows=6,float tilt=0)
            {
                Quaternion q=Quaternion.AngleAxis(tilt,Z);
                for (int i=0;i<=rows;i++)
                {
                    float latitude=(i/(float)rows-.5f)*Mathf.PI;
                    float r=Mathf.Cos(latitude),h=Mathf.Sin(latitude);
                    for (int j=0;j<around;j++)
                    {
                        float a=j*Turn/around;
                        var p=new Vector3(Mathf.Sin(a)*r,h,Mathf.Cos(a)*r);
                        var n=new Vector3(p.x/radii.x,p.y/radii.y,p.z/radii.z).normalized;
                        int v=points.Count;
                        Vertex(center+q*Vector3.Scale(p,radii),q*n,c);
                        int next=(j+1)%around-j;
                        if (i>0) Quad(v-around,v-around+next,v+next,v);
                    }
                }
            }

            static Vector3 Point(int i)
            {
                float angle=Turn*i/10;
                return new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0)*(i%2==0?1:.53f);
            }

            public void Star(Vector3 at,float radius,bool face)
            {
                // A quadratic arc at each tip keeps the five points puffy.
                int center=points.Count;
                Vertex(at-Z*(.25f*radius),-Z,Gold);
                const int count=40;
                for(int i=0;i<count;i++)
                {
                    int tip=i/4;
                    var p=Point(tip);
                    float round=tip%2==0?.24f:.13f;
                    var a=Vector3.Lerp(p,Point(tip-1),round);
                    var b=Vector3.Lerp(p,Point(tip+1),round);
                    float u=(i%4)/3f;
                    Vector3 edge=Vector3.Lerp(Vector3.Lerp(a,p,u),Vector3.Lerp(p,b,u),u);
                    Vector3 n=edge.normalized;
                    int j=points.Count, other=center+1+(i+1)%count*4;
                    Vertex(at+radius*(edge*.85f-Z*.21f),(.21f*n-Z).normalized,edge.y>.13f?Lemon:Gold);
                    Vertex(at+radius*(edge-Z*.073f),(n-Z*.55f).normalized,edge.y<-.1f?Orange:Gold);
                    Vertex(at+radius*(edge+Z*.073f),n,Orange);
                    Vertex(at+radius*(edge*.85f+Z*.21f),Z,Gold);
                    faces.Add(center);faces.Add(j);faces.Add(other);
                    for(int band=0;band<3;band++)Quad(j+band,j+band+1,other+band+1,other+band);
                }
                int back=points.Count;
                Vertex(at+Z*(.22f*radius),Z,Gold);
                for(int i=0;i<count;i++)
                {
                    faces.Add(back);faces.Add(center+4+(i+1)%count*4);faces.Add(center+4+i*4);
                }
                if(!face)return;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var eye=at+new Vector3(sign*.188f,.026f,-.247f)*radius;
                    Oval(eye,new Vector3(.066f,.126f,.032f)*radius,Navy);
                    Oval(eye+new Vector3(-.016f,.051f,-.029f)*radius,Vector3.one*(.026f*radius),Cream,7,4);
                    Oval(at+new Vector3(sign*.31f,-.105f,-.234f)*radius,
                        new Vector3(.085f,.045f,.021f)*radius,Pink);
                    Block(at+new Vector3(sign*.051f,-.105f,-.259f)*radius,
                        new Vector3(.139f,.046f,.041f)*radius,.017f*radius,Navy,sign*36);
                }
                Oval(at+new Vector3(-.083f,.531f,-.218f)*radius,
                    new Vector3(.038f,.079f,.017f)*radius,Cream);
            }

            public void Hoop()
            {
                const int count=72, sides=10;
                for(int i=0;i<count;i++)
                {
                    float a=i*Turn/count;
                    var center=new Vector3(6.1f*Mathf.Sin(a),3.63f*Mathf.Cos(a),0);
                    var radial=new Vector3(3.63f*Mathf.Sin(a),6.1f*Mathf.Cos(a),0).normalized;
                    for(int j=0;j<sides;j++)
                    {
                        float b=j*Turn/sides;
                        Vector3 n=radial*Mathf.Sin(b)-Z*Mathf.Cos(b);
                        var tint=j==0||j==1||j==9?Gold:j==2||j==8?Lemon:Orange;
                        int p=points.Count, next=p+(i+1==count?1-count:1)*sides;
                        int shift=(j+1)%sides-j;
                        Vertex(center+n*.44f,n,tint);
                        Quad(p,next,next+shift,p+shift);
                    }
                }
                for(int i=0;i<24;i++)
                {
                    float a=i*Turn/24;
                    var p=new Vector3(6.1f*Mathf.Sin(a),3.63f*Mathf.Cos(a),-.43f);
                    if(i%6==0)Star(p,.67f,false);
                    else Oval(p,new Vector3(.168f,.168f,.096f),Lamp(Cream,i),8,4);
                }
            }

            public void Balloon(Color32 color)
            {
                Oval(Vector3.zero,new Vector3(1.7f,1.9f,1.7f),color,28,18);
                Star(-Z*1.6f,1.02f,false);
                // The neck, knot and ribbon share the balloon's sway.
                Oval(-Y*1.91f,new Vector3(.22f,.16f,.22f),color);
                Block(-Y*2.08f,new Vector3(.38f,.25f,.29f),.09f,color);
                Block(new Vector3(.072f,-2.47f,0),new Vector3(.071f,.72f,.071f),.026f,Cream,12);
                Block(new Vector3(.054f,-3.1f,0),new Vector3(.071f,.64f,.071f),.026f,Cream,-17);
                // White reflection dots on the upper left of the balloon.
                Oval(new Vector3(-.79f,1.02f,-1.19f),new Vector3(.25f,.3f,.16f),Cream);
                Oval(new Vector3(-1.12f,.6f,-1.16f),Vector3.one*.107f,Cream);
            }

            public void Arrow(float width,float reach,float depth,float y,Color32 c,float z)
            {
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int p=points.Count;
                    var head=new Vector3(0,y,z+(reach+depth)*.5f);
                    Vector3 wing=head+new Vector3(width*sign,0,-reach);
                    Vertex(wing,Y,c);Vertex(head,Y,c);
                    Vertex(head-Z*depth,Y,c);Vertex(wing-Z*depth,Y,c);
                    Quad(p,p+1,p+2,p+3);
                }
            }

            public void Ramp(Color32 c)
            {
                for(int i=0;i<6;i++)
                    Block(new Vector3(2*i-5,-.31f,0),new Vector3(1.98f,.62f,1.51f),.108f,c);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Block(new Vector3(sign*5.66f,.004f,0),new Vector3(.67f,.19f,1.49f),.076f,Navy);
                    Block(new Vector3(sign*5.66f,.035f,0),new Vector3(.5f,.17f,1.27f),.064f,Cream);
                }
                Arrow(2.56f,.62f,.68f,.023f,Navy,0);
                Arrow(2.43f,.61f,.51f,.042f,Cream,0);
            }

            public void Gate(Color32 c)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 foot=X*(side*3.8f);
                    Block(foot+Y*2.18f,new Vector3(.71f,5.06f,.93f),.135f,c);
                    Block(foot+Y*.42f,new Vector3(.8f,1.19f,1.34f),.125f,Navy);
                    Block(foot+Y*.92f,new Vector3(.81f,.2f,1.35f),.08f,Mint);
                    for(int i=0;i<4;i++)
                        Block(foot+Y*(1.51f+i*.78f)-Z*.465f,
                            new Vector3(.43f,.28f,.104f),.048f,Lamp(Cream,i*2));
                    Block(new Vector3(3.32f*side,4.94f,0),new Vector3(.89f,1.64f,.99f),.13f,c,side*44);
                }
                Block(Y*5.45f,new Vector3(6.28f,1.04f,1.08f),.17f,c);
                Block(Y*5.45f-Z*.544f,new Vector3(5.56f,.79f,.16f),.074f,Navy);
                for(int side=-1;side<=1;side+=2)
                for(int i=0;i<3;i++)
                for(int up=-1;up<=1;up+=2)
                {
                    var tile=new Vector3((2.33f-i*.61f)*side,5.45f+up*.123f,-.66f);
                    Block(tile,new Vector3(.43f,.145f,.088f),.033f,Lamp(Mint,i*3),up*side*42);
                }
                Star(new Vector3(0,5.65f,-.77f),1.24f,true);
            }
        }
    }
}
