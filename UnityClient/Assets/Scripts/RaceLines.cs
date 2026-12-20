using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // Each player sees their own markers. Sample the surface in
        // world space so banking, slopes and overhead crossings occlude them.
        sealed class LineGuide
        {
            const int Count=14;
            readonly GameObject root;
            readonly Mesh mesh;
            readonly Vector3[] points=new Vector3[Count*6];
            readonly Color32[] colors=new Color32[Count*6];
            readonly float[] turns=new float[Count];
            float first=float.NaN;

            public LineGuide(Transform parent,Material paint,int layer)
            {
                root=new GameObject("Corner guide"){layer=layer};
                root.transform.SetParent(parent,false);
                mesh=new Mesh{name="Driving line"};
                mesh.MarkDynamic();
                mesh.vertices=points;
                var indices=new int[Count*12];
                for(int n=0;n<Count;n++)
                {
                    // The two arms meet at a shared central edge.
                    int v=n*6;
                    for(int a=0;a<2;a++,v+=2)
                    {
                        int t=n*12+a*6;
                        indices[t]=v;indices[t+1]=v+1;indices[t+2]=v+2;
                        indices[t+3]=v+2;indices[t+4]=v+1;indices[t+5]=v+3;
                    }
                }
                mesh.triangles=indices;
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterial=paint;
            }

            void Chevron(int n,Vector3 center,Vector3 front,Vector3 right)
            {
                for(int j=-1;j<=1;j++)
                {
                    int v=n*6+(j+1)*2;
                    var tip=center+right*j*.91f+front*(j==0?.56f:-.27f);
                    points[v]=tip;points[v+1]=tip-front*.39f;
                }
            }

            void Paint(int n,Color32 tint)
            {
                for(int v=n*6;v<n*6+6;v++)colors[v]=tint;
            }

            void Launch(SimRace sim, SimKart k, Vector3 center, float view)
            {
                float yaw=sim.LaunchYaw(k);
                var plane=Quaternion.Euler(k.Pitch*Rad,k.RoadYaw*Rad,k.RoadRoll*Rad);
                var turn=plane*Rotation(yaw-k.RoadYaw);
                var front=turn*Vector3.forward;
                var right=turn*Vector3.right;
                // Project farther ahead when facing away from the camera
                // to clear the helmet even on the taller chassis.
                float forward=Mathf.Clamp01(Mathf.Cos(yaw-view*Mathf.Deg2Rad));
                float start=3.15f+forward*forward*2.38f;
                var color=sim.LaunchAligned(k)?new Color(.12f,1,.79f):new Color(1,.69f,.08f);
                center+=turn*Vector3.up*.2f;
                for(int n=0;n<3;n++)
                {
                    color.a=.52f+.31f*k.BurnCharge+.15f*Mathf.Cos(sim.Time*12-n*1.6f);
                    Chevron(n,center+front*(start+n*1.32f),front*1.24f,right*1.36f);
                    Paint(n,color);
                }
                System.Array.Clear(points,18,points.Length-18);
            }

            public void Draw(SimRace sim,SimKart k,bool rear,Vector3 position,float view)
            {
                bool showLine=k.Setup.Line!=0 && !k.Running && !k.Exploring && k.Cut<0 && !k.Reversing &&
                    k.Finished<0 && !k.MissedGate && !k.Rail;
                bool visible=!rear && (k.Burnout||showLine);
                if(visible!=root.activeSelf)root.SetActive(visible);
                if(!visible)return;
                bool moved=true;
                if(k.Burnout)
                {
                    first=float.NaN;
                    Launch(sim,k,position,view);
                }
                else moved=Line(sim,k);
                if(moved)
                {
                    mesh.vertices=points;
                    mesh.RecalculateBounds();
                }
                mesh.colors32=colors;
            }

            bool Line(SimRace sim, SimKart k)
            {
                // The road is fixed between five-metre stations. Only the
                // speed advice and the fades need to follow every frame.
                float start=Mathf.Ceil((k.Distance+6)/5)*5;
                bool moved=start!=first;
                first=start;
                for(int n=0;n<Count;n++)
                {
                    float d=start+n*5;
                    if(moved)
                    {
                        var p=sim.Sample(d);
                        var ahead=sim.Sample(d+23);
                        turns[n]=Mathf.Abs(Mathf.DeltaAngle(p.Yaw*Rad,ahead.Yaw*Rad))/Rad;
                        var center=Point(p)+Vector3.up*.124f;
                        var front=new Vector3(p.DX,p.Grade,p.DZ);
                        var right=new Vector3(p.DZ,Mathf.Tan(p.Roll),-p.DX);
                        Chevron(n,center,front,right);
                    }
                    float demand=turns[n]*k.GroundSpeed/23;
                    Color paint=Color.Lerp(new Color(.18f,1,.8f),new Color(1,.69f,.06f),
                        Mathf.InverseLerp(.65f,1.33f,demand));
                    paint=Color.Lerp(paint,new Color(1,.15f,.05f),Mathf.InverseLerp(1.33f,1.76f,demand));
                    float distance=d-k.Distance;
                    paint.a=Mathf.Min(Mathf.InverseLerp(6,15,distance),Mathf.InverseLerp(76,48,distance))*.68f;
                    if(k.Setup.Line==2)paint.a*=Mathf.InverseLerp(.77f,1.09f,demand);
                    Paint(n,paint);
                }
                return moved;
            }
            public void Dispose()=>Object.Destroy(mesh);
        }

        // Bounded paired tyre prints. Joining consecutive contact patches
        // follows the actual slide and never draws a line across a reset.
        sealed class TirePrints
        {
            const int Count=768;
            // Each patch is written once. The vertex shader ages it using
            // race time, so a pause freezes both the rubber and the heat.
            struct Print
            {
                public Vector3 position;
                public Vector2 contact;
            }
            static readonly int RaceTime=Shader.PropertyToID("_RaceTime");
            readonly Mesh mesh;
            readonly MeshRenderer marks;
            readonly Material rubber;
            readonly Print[] points=new Print[Count*8];
            readonly float[] stamp=new float[SimRace.DriverCount];
            readonly Vector3[] lastWidth=new Vector3[2*SimRace.DriverCount];
            readonly Vector3[] last=new Vector3[SimRace.DriverCount], side=new Vector3[SimRace.DriverCount];
            readonly bool[] touching=new bool[SimRace.DriverCount];
            int cursor,size,pending,drawn;
            float expires;

            public TirePrints(Transform parent,Material paint)
            {
                var root=new GameObject("Skid marks");
                root.transform.SetParent(parent,false);
                mesh=new Mesh{name="Rubber"};
                mesh.MarkDynamic();
                mesh.SetVertexBufferParams(points.Length,
                    new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                mesh.SetVertexBufferData(points,0,0,points.Length);
                var indices=new int[Count*12];
                for(int i=0;i<Count*2;i++)
                {
                    int t=i*6,v=i*4;
                    indices[t]=v;indices[t+1]=v+1;indices[t+2]=v+2;
                    indices[t+3]=v+2;indices[t+4]=v+3;indices[t+5]=v;
                }
                mesh.triangles=indices;
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                marks=root.AddComponent<MeshRenderer>();
                rubber=new Material(paint);
                rubber.EnableKeyword("KART_TIRE_PRINTS");
                marks.sharedMaterial=rubber;
                marks.enabled=false;
            }

            public void Trace(SimKart k,Vector3 position,Quaternion body,Vector2 axle,float time,float scrub)
            {
                int i=k.Seat;
                bool spin=k.Burnout||k.ReverseEntry;
                if(k.Running||(!k.OnRoad&&!spin)||(!spin&&k.Speed<7)||k.Air>0||k.Reversing||k.OnRamp||
                    k.Rail||!(scrub>.42f||spin||k.Braking||k.Slide!=0||k.Hit>time))
                {
                    touching[i]=false;
                    return;
                }
                var centre=position+body*new Vector3(0,.092f,axle.y);
                var right=body*Vector3.right*axle.x;
                float travel=(centre-last[i]).sqrMagnitude;
                bool stationary=k.Burnout&&k.Speed<.5f;
                if(touching[i]&&travel<(spin?.037f:.45f)&&(!stationary||time-stamp[i]<1))return;
                bool connect=touching[i]&&travel<16&&!stationary;
                if(connect||stationary)
                {
                    if(stationary)stamp[i]=time;
                    for(int j=0;j<2;j++)
                    {
                        int v=cursor*8+j*4,tire=i*2+j;
                        float sign=j==0?-1:1;
                        float width=(k.Setup.Tires==0?.168f:.211f)*(spin?1.34f:1);
                        var foot=centre+right*sign;
                        var before=connect?last[i]+side[i]*sign:foot+body*Vector3.back*.52f;
                        // Compute width across each wheel's path. Using the
                        // axle directly collapses a print at 90 degrees slip.
                        var axis=Vector3.Cross(body*Vector3.up,foot-before).normalized*width;
                        var previous=lastWidth[tire];
                        if(!connect||previous.sqrMagnitude<.001f)previous=axis;
                        if(Vector3.Dot(axis,previous)<0)axis=-axis;
                        points[v].position=before-previous;points[v+1].position=before+previous;
                        points[v+2].position=foot+axis;points[v+3].position=foot-axis;
                        var contact=new Vector2(time,spin?1:0);
                        for(int a=v;a<v+4;a++)points[a].contact=contact;
                        lastWidth[tire]=axis;
                    }
                    expires=Mathf.Max(expires,time+(spin?11:6));
                    cursor=(cursor+1)%Count;
                    size=Mathf.Min(size+1,Count);
                    pending++;
                }
                else lastWidth[i*2]=lastWidth[i*2+1]=Vector3.zero;
                touching[i]=true;last[i]=centre;side[i]=right;
            }

            public void Draw(float time)
            {
                if(size==0)return;
                if(time>=expires)
                {
                    size=cursor=pending=0;
                    marks.enabled=false;
                    return;
                }
                rubber.SetFloat(RaceTime,time);
                if(pending>0)
                {
                    int first=cursor-pending;
                    if(first<0)
                    {
                        int tail=(first+Count)*8;
                        mesh.SetVertexBufferData(points,tail,tail,-first*8);
                        first=0;
                    }
                    if(first<cursor)mesh.SetVertexBufferData(points,first*8,first*8,(cursor-first)*8);
                    mesh.RecalculateBounds();
                    if(size!=drawn)
                    {
                        mesh.SetSubMesh(0,new SubMeshDescriptor(0,size*12){vertexCount=size*8,bounds=mesh.bounds},
                            MeshUpdateFlags.DontRecalculateBounds);
                        drawn=size;
                    }
                    if(size==pending)marks.enabled=true;
                    pending=0;
                }
            }
            public void Dispose()
            {
                Object.Destroy(rubber);
                Object.Destroy(mesh);
            }
        }
        readonly LineGuide[] guides=new LineGuide[4];
        TirePrints prints;
    }
}
