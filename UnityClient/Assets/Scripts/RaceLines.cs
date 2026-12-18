using UnityEngine;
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

            void Chevron(int n,Vector3 center,Vector3 front,Vector3 right,Color paint)
            {
                for(int j=-1;j<=1;j++)
                {
                    int v=n*6+(j+1)*2;
                    var tip=center+right*j*.91f+front*(j==0?.56f:-.27f);
                    points[v]=tip;points[v+1]=tip-front*.39f;
                    colors[v]=colors[v+1]=paint;
                }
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
                    Chevron(n,center+front*(start+n*1.32f),front*1.24f,right*1.36f,color);
                }
                System.Array.Clear(points,18,points.Length-18);
            }

            public void Draw(SimRace sim,SimKart k,bool rear,Vector3 position,float view)
            {
                bool showLine=k.Setup.Line!=0 && !k.Running && !k.Exploring && k.Cut<0 && !k.Reversing &&
                    k.Finished<0 && !k.MissedGate && !k.Rail && k.Wall==0;
                bool visible=!rear && (k.Burnout||showLine);
                if(visible!=root.activeSelf)root.SetActive(visible);
                if(!visible)return;
                if(k.Burnout)Launch(sim,k,position,view);
                else Line(sim,k);
                mesh.vertices=points;mesh.colors32=colors;
                mesh.RecalculateBounds();
            }

            void Line(SimRace sim, SimKart k)
            {
                float start=Mathf.Ceil((k.Distance+6)/5)*5;
                for(int n=0;n<Count;n++)
                {
                    float d=start+n*5;
                    var p=sim.Sample(d);
                    var ahead=sim.Sample(d+23);
                    float turn=Mathf.Abs(Mathf.DeltaAngle(p.Yaw*Rad,ahead.Yaw*Rad))/Rad;
                    float demand=turn*k.GroundSpeed/23;
                    Color paint=Color.Lerp(new Color(.18f,1,.8f),new Color(1,.69f,.06f),
                        Mathf.InverseLerp(.65f,1.33f,demand));
                    paint=Color.Lerp(paint,new Color(1,.15f,.05f),Mathf.InverseLerp(1.33f,1.76f,demand));
                    float distance=d-k.Distance;
                    paint.a=Mathf.Min(Mathf.InverseLerp(6,15,distance),Mathf.InverseLerp(76,48,distance))*.68f;
                    if(k.Setup.Line==2)paint.a*=Mathf.InverseLerp(.77f,1.09f,demand);
                    var center=Point(p)+Vector3.up*.124f;
                    var front=new Vector3(p.DX,p.Grade,p.DZ);
                    var right=new Vector3(p.DZ,Mathf.Tan(p.Roll),-p.DX);
                    Chevron(n,center,front,right,paint);
                }
            }
            public void Dispose()=>Object.Destroy(mesh);
        }

        // Bounded paired tyre prints. Joining consecutive contact patches
        // follows the actual slide and never draws a line across a reset.
        sealed class TirePrints
        {
            const int Count=768;
            readonly Mesh mesh;
            readonly MeshRenderer marks;
            readonly Vector3[] points=new Vector3[Count*8];
            readonly Color32[] colors=new Color32[Count*8];
            readonly float[] times=new float[Count], stamp=new float[SimRace.DriverCount];
            readonly bool[] hot=new bool[Count];
            readonly Vector3[] lastWidth=new Vector3[2*SimRace.DriverCount];
            readonly Vector3[] last=new Vector3[SimRace.DriverCount], side=new Vector3[SimRace.DriverCount];
            readonly bool[] touching=new bool[SimRace.DriverCount];
            int cursor,size;
            bool changed;
            float lastFade;

            public TirePrints(Transform parent,Material paint)
            {
                var root=new GameObject("Skid marks");
                root.transform.SetParent(parent,false);
                mesh=new Mesh{name="Rubber"};
                mesh.MarkDynamic();
                mesh.vertices=points;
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
                marks.sharedMaterial=paint;
                marks.enabled=false;
            }

            public void Trace(SimKart k,Vector3 position,Quaternion body,Vector2 axle,float time)
            {
                int i=k.Seat;
                bool spin=k.Burnout||k.ReverseEntry;
                if(k.Running||(!k.OnRoad&&!spin)||(!spin&&k.Speed<12)||k.Air>0||k.Reversing||k.OnRamp||
                    k.Rail||k.Wall!=0||!(spin||k.Braking||k.Slide!=0||k.Hit>time))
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
                        points[v]=before-previous;points[v+1]=before+previous;
                        points[v+2]=foot+axis;points[v+3]=foot-axis;
                        lastWidth[tire]=axis;
                    }
                    times[cursor]=time;
                    hot[cursor]=spin;
                    cursor=(cursor+1)%Count;
                    size=Mathf.Min(size+1,Count);
                    changed=true;
                }
                else lastWidth[i*2]=lastWidth[i*2+1]=Vector3.zero;
                touching[i]=true;last[i]=centre;side[i]=right;
            }

            public void Draw(float time)
            {
                if(size==0||(!changed&&time-lastFade<.12f))return;
                if(changed)
                {
                    mesh.vertices=points;
                    mesh.RecalculateBounds();
                    marks.enabled=true;changed=false;
                }
                lastFade=time;
                bool live=false;
                for(int i=0;i<size;i++)
                {
                    float age=time-times[i];
                    float fade=Mathf.Clamp01(((hot[i]?11:6)-age)*.45f);
                    float heat=hot[i]?Mathf.Clamp01(1-age*3.6f):0;
                    var color=new Color32((byte)(22+182*heat),(byte)(17+48*heat),30,(byte)(fade*(hot[i]?191:112)));
                    live|=fade>0;
                    for(int j=0;j<8;j++)colors[i*8+j]=color;
                }
                if(!live){size=cursor=0;marks.enabled=false;return;}
                mesh.colors32=colors;
            }
            public void Dispose()=>Object.Destroy(mesh);
        }
        readonly LineGuide[] guides=new LineGuide[4];
        TirePrints prints;
    }
}
