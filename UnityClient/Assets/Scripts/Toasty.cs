using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        Toasty toasty;

        // A single roadside performer, volley and set of landing marks for the
        // whole grid. The race owns timing, placement, contacts and steering.
        sealed class Toasty
        {
            const int Ink=0x291739, Cocoa=0x81401f, Cream=0xfff5cf, White=0xfffdf8;
            const int Teal=0x00bbac, Pine=0x006874, Mint=0x68ffcf, Red=0xf23340;
            const float Tau=2*Mathf.PI;
            readonly Material finish;
            readonly Transform root, body, eyes, mouth, tails, handful;
            readonly Transform[] arms=new Transform[2], sleeves=new Transform[2], mitts=new Transform[2];
            readonly Transform[] brows=new Transform[2];
            readonly List<Mesh> kit=new List<Mesh>();
            readonly Mesh nut, warning;
            readonly Vector3 shoulder;
            readonly float[] spins=new float[SimRace.GridSize];
            float callTime=-100;
            int lastCall;
            struct Toss
            {
                public Transform shell, target, shade;
                public bool landed;
            }
            Toss[] volley;
            static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
            static Color32 Tint(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            static Quaternion Road(SimPose p)=>Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,p.Roll*Rad);

            // One mesh per moving part. A pinched profile and two opposing
            // spirals give the shell a raised diamond lattice around both lobes.
            sealed class Sculpt
            {
                readonly List<Vector3> points=new List<Vector3>();
                readonly List<Color32> paint=new List<Color32>();
                readonly List<int> faces=new List<int>();

                void Quad(int a,int b,int c,int d)
                {
                    faces.Add(a);faces.Add(b);faces.Add(c);
                    faces.Add(c);faces.Add(d);faces.Add(a);
                }
                void Row(Vector3 p,Color32 color,int i,int j,int count)
                {
                    int n=points.Count;
                    points.Add(p);paint.Add(color);
                    int next=n+(j+1)%count-j;
                    if(i>0)Quad(n-count,n,next,next-count);
                }
                public Mesh Bake(string name,List<Mesh> kit)
                {
                    var mesh=new Mesh{name=name};
                    mesh.SetVertices(points);mesh.SetColors(paint);mesh.SetTriangles(faces,0);
                    mesh.RecalculateNormals();mesh.UploadMeshData(true);
                    kit.Add(mesh);
                    points.Clear();paint.Clear();faces.Clear();
                    return mesh;
                }

                public void Oval(int c,Vector3 at,Vector3 size,float roll=0,int count=12,int rows=8)
                {
                    var q=Quaternion.Euler(0,0,roll);
                    for(int i=0;i<=rows;i++)
                    {
                        float t=Mathf.PI*((float)i/rows-.5f),r=Mathf.Cos(t);
                        for(int j=0;j<count;j++)
                        {
                            float a=j*Tau/count;
                            var p=V(r*Mathf.Sin(a),Mathf.Sin(t),-r*Mathf.Cos(a));
                            Row(at+q*Vector3.Scale(p,size),Tint(c),i,j,count);
                        }
                    }
                }

                static float Radius(float y)=>1.31f*Mathf.Sqrt(Mathf.Max(0,1-y*y))*
                    (1-.36f*Mathf.Exp(-14*y*y))*(1-.066f*y);

                public void Shell(bool mascot)
                {
                    int count=mascot?96:40,rows=mascot?80:32;
                    for(int i=0;i<=rows;i++)
                    {
                        float t=Mathf.PI*((float)i/rows-.5f),y=Mathf.Sin(t);
                        for(int j=0;j<count;j++)
                        {
                            float a=j*Tau/count, u=a*(mascot?10:6),v=t*(mascot?22:14);
                            float grain=Mathf.Max(Mathf.Cos(u+v),Mathf.Cos(u-v));
                            float ridge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.98f,grain));
                            float radius=Radius(y)*(1+.041f*ridge);
                            Color baseColor=Color.Lerp(Tint(0x9b4822),Tint(0xe08a3e),.54f+.35f*y);
                            Color shade=Color.Lerp(baseColor,Tint(0xffbd63),ridge*.83f);
                            Row(V(radius*Mathf.Sin(a),1.91f*y,-.86f*radius*Mathf.Cos(a)),shade,i,j,count);
                        }
                    }
                    if(!mascot)return;
                    // The sweatband follows the crown, with a stitched edge.
                    for(int i=0;i<=10;i++)
                    for(int j=0;j<count;j++)
                    {
                        float a=j*Tau/count,y=.617f+.018f*i+.027f*Mathf.Sin(a);
                        float radius=Radius(y)+.081f;
                        int c=i==0||i==10?Pine:i==2||i==9?Mint:Teal;
                        Row(V(radius*Mathf.Sin(a),1.91f*y,-.86f*radius*Mathf.Cos(a)),Tint(c),i,j,count);
                    }
                }

                public void Target()
                {
                    // Wide dark outline, alternating amber/cream bands and
                    // four inward arrows read even on strongly lit pavement.
                    Vector3 At(float a,float r)=>V(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r);
                    void Tile(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color)
                    {
                        int n=points.Count;
                        points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                        for(int i=0;i<4;i++)paint.Add(Tint(color));
                        Quad(n,n+1,n+2,n+3);
                    }
                    for(int j=0;j<64;j++)
                    {
                        float a=Tau*j/64,b=Tau*(j+1)/64;
                        void Band(float inner,float outer,int c)=>
                            Tile(At(a,inner),At(a,outer),At(b,outer),At(b,inner),c);
                        Band(.79f,.86f,Ink);
                        Band(.86f,1.07f,j/4%2==0?0xff7920:0xffed65);
                        Band(1.07f,1.14f,Ink);
                        if(j%16==0)
                            Tile(At(a,.42f),At(a-.36f,.76f),At(a,.67f),At(a+.36f,.76f),White);
                    }
                }
            }

            public Toasty(SimRace sim,Transform parent,Mesh ellipse,Material glow)
            {
                var b=new Sculpt();
                finish=new Material(Resources.Load<Shader>("PartyPlastic"));
                finish.SetFloat("_Dissolve",1.4f);
                root=Parent(new GameObject("Toasty"),parent);
                var road=sim.Sample(sim.PeanutDistance,sim.PeanutShoulder);
                shoulder=Point(road);
                var stage=Parent(new GameObject("Throw"),root);
                stage.SetPositionAndRotation(shoulder,Road(road)*Quaternion.Euler(0,26,0));
                stage.localScale=Vector3.one*1.22f;
                var shade=Toy(stage,ellipse,glow,0);
                shade.localPosition=Vector3.up*.09f;shade.localScale=V(1.18f,1,.67f);
                Transform Part(Transform pivot,string name,Vector3 p)
                {
                    var node=Toy(pivot,b.Bake(name,kit),finish,0);
                    node.localPosition=p;
                    return node;
                }

                for(int s=-1;s<=1;s+=2)
                {
                    float x=.62f*s;
                    b.Oval(Cocoa,V(.52f*s,.95f,0),V(.2f,.68f,.21f),s*10);
                    b.Oval(White,V(x,.64f,0),V(.24f,.24f,.25f));
                    b.Oval(Teal,V(x,.76f,0),V(.252f,.054f,.254f));
                    b.Oval(Ink,V(x,.145f,-.2f),V(.508f,.143f,.76f));
                    b.Oval(White,V(x,.22f,-.2f),V(.524f,.156f,.778f));
                    b.Oval(Red,V(x,.406f,-.195f),V(.487f,.297f,.716f));
                    b.Oval(Cream,V(x,.35f,-.68f),V(.4f,.223f,.278f));
                    for(int n=0;n<3;n++)
                        b.Oval(White,V(x,.692f-.028f*n,-.22f-.12f*n),V(.251f,.038f,.048f),s*6);
                }
                Part(stage,"Red lace-ups",Vector3.zero);
                b.Shell(true);
                for(int s=-1;s<=1;s+=2)
                {
                    b.Oval(0xeb673d,V(.698f*s,.184f,-.532f),V(.176f,.105f,.123f),s*12);
                    b.Oval(Cream,V(.69f*s,.2f,-.64f),V(.053f,.024f,.025f));
                }
                b.Oval(Pine,V(1.02f,1.29f,.12f),V(.23f,.226f,.21f));
                body=Part(stage,"Waffle shell",Vector3.up*2.88f);
                b.Oval(Pine,V(.526f,.12f,.15f),V(.73f,.154f,.081f),15);
                b.Oval(Teal,V(.54f,.16f,.091f),V(.71f,.125f,.064f),15);
                b.Oval(Teal,V(.4f,-.233f,.17f),V(.56f,.13f,.088f),-28);
                b.Oval(Mint,V(.82f,.282f,.02f),V(.048f,.116f,.04f),15);
                tails=Part(body,"Flying headband tails",V(1.02f,1.29f,.12f));

                for(int s=-1;s<=1;s+=2)
                {
                    float x=.34f*s;
                    b.Oval(Ink,V(x,0,0),V(.337f,.426f,.224f),s*7,20,14);
                    b.Oval(White,V(x,-.012f,-.031f),V(.313f,.392f,.231f),s*7,20,14);
                    b.Oval(Pine,V(x-.057f,-.035f,-.207f),V(.186f,.244f,.095f));
                    b.Oval(Ink,V(x-.065f,-.024f,-.241f),V(.148f,.211f,.085f));
                    b.Oval(White,V(x-.118f,.075f,-.323f),V(.066f,.077f,.034f));
                    b.Oval(Mint,V(x+.01f,-.126f,-.315f),V(.031f,.037f,.025f));
                }
                eyes=Part(body,"Bright eyes",V(0,.638f,-.837f));
                b.Oval(Ink,Vector3.zero,V(.362f,.319f,.14f));
                b.Oval(0xff6372,V(0,-.143f,-.113f),V(.204f,.115f,.052f));
                b.Oval(White,V(0,.166f,-.109f),V(.25f,.086f,.067f));
                mouth=Part(body,"Shout",V(0,-.108f,-.751f));
                b.Oval(Ink,Vector3.zero,V(.237f,.067f,.082f));
                var brow=b.Bake("Brow",kit);
                b.Oval(Cocoa,Vector3.zero,V(.136f,.55f,.136f));
                var limb=b.Bake("Arm",kit);
                for(int i=0;i<2;i++)
                {
                    int s=2*i-1;
                    brows[i]=Toy(body,brow,finish,0);
                    arms[i]=Toy(body,limb,finish,0);
                    sleeves[i]=Toy(body,limb,finish,0);
                    b.Oval(Pine,V(0,-.225f,0),V(.34f,.18f,.28f));
                    b.Oval(Teal,V(0,-.18f,0),V(.349f,.159f,.296f));
                    b.Oval(White,V(0,.094f,0),V(.383f,.373f,.3f));
                    for(int n=-1;n<=1;n++)
                        b.Oval(White,V(.193f*n,.289f-.041f*n*n,0),V(.172f,.222f,.255f));
                    b.Oval(Cream,V(-s*.307f,.115f,-.17f),V(.184f,.244f,.182f),s*38);
                    mitts[i]=Part(body,"Oven mitt",Vector3.zero);
                }
                b.Shell(false);nut=b.Bake("Toasted peanut",kit);
                b.Target();warning=b.Bake("Landing stripes",kit);
                handful=Toy(mitts[1],nut,finish,0);
                handful.localPosition=V(0,.54f,-.13f);
                handful.localScale=Vector3.one*.31f;
                handful.localRotation=Quaternion.Euler(0,0,68);
                root.gameObject.SetActive(false);
            }

            static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

            static void Bone(Transform link,Vector3 from,Vector3 to)
            {
                var axis=to-from;
                link.SetLocalPositionAndRotation((from+to)*.5f,Quaternion.FromToRotation(Vector3.up,axis));
                link.localScale=V(1,axis.magnitude+.09f,1);
            }

            void Arm(int i,Vector3 elbow,Vector3 wrist)
            {
                Bone(arms[i],V(i==0?-.71f:.71f,-.08f,0),elbow);
                Bone(sleeves[i],elbow,wrist);
                var direction=(wrist-elbow).normalized;
                mitts[i].SetLocalPositionAndRotation(wrist+direction*.22f,
                    Quaternion.FromToRotation(Vector3.up,direction));
            }

            void Perform(float time,float age)
            {
                // Negative age is anticipation, zero is release. The feet
                // stay planted as the shell crouches and unwinds over them.
                float ready=Ease(-.60f,-.25f,age);
                float snap=Ease(-.22f,0,age);
                float wind=ready*(1-snap);
                float follow=snap*(1-Ease(.16f,.77f,age));
                float shout=Ease(-.57f,-.41f,age)*(1-Ease(.26f,.68f,age));
                float bounce=Mathf.Sin(time*4);
                float cheer=Ease(.43f,.86f,age)*(1-Ease(1.2f,1.88f,age));
                body.SetLocalPositionAndRotation(
                    V(.19f*wind-.18f*follow,2.88f+.052f*bounce-.22f*wind+.12f*follow,-.14f*follow),
                    Quaternion.Euler(6*wind-13*follow,18*wind-9*follow,2*bounce-9*wind+11*follow));
                tails.localRotation=Quaternion.Euler(0,9*Mathf.Cos(time*6),12*Mathf.Sin(time*7)+23*follow);
                float blink=1-.94f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(time*2.22f)),150)*(1-shout);
                eyes.localScale=V(1,blink*(1+.074f*shout-.13f*wind),1);
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1;
                    brows[i].SetLocalPositionAndRotation(V(.39f*s,1.056f+.072f*shout+.052f*s*wind,-.836f),
                        Quaternion.Euler(0,0,s*(-9+26*wind+7*follow)));
                }
                mouth.localScale=V(1.04f-.24f*shout,.32f+shout*(.72f+.20f*Mathf.Sin(31*time))+.19f*cheer,1);
                var elbow=V(1.34f,-.49f,.09f);
                var wrist=V(1.61f,.27f,-.44f);
                elbow=Vector3.Lerp(elbow,V(1.58f,.33f,.38f),wind);
                wrist=Vector3.Lerp(wrist,V(1.52f,1.23f,.76f),wind);
                // Lead with the elbow and let the glove travel over the top.
                float arc=Mathf.Sin(snap*Mathf.PI);
                float sweep=Ease(0,.18f,age);
                elbow=Vector3.Lerp(elbow,V(1.09f,.19f,-.54f),follow)+Vector3.up*(.58f*arc);
                wrist=Vector3.Lerp(wrist,V(.24f-.44f*sweep,.33f-.69f*sweep,-1.13f),follow)
                    +V(.23f,1.25f,-.31f)*arc;
                Arm(1,elbow,wrist+Vector3.up*(.082f*bounce+.73f*cheer));
                Arm(0,V(-1.24f-.32f*wind,-.49f+.57f*wind,.17f*follow),
                    V(-1.57f-.46f*wind,.19f+.29f*bounce+.68f*wind+.75f*cheer,-.42f-.44f*wind+.63f*follow));
                if(handful.gameObject.activeSelf!=(age<0))handful.gameObject.SetActive(age<0);
            }

            void PrepareVolley(RaceWorld world)
            {
                var sim=world.sim;
                volley=new Toss[sim.Peanuts.Length];
                for(int i=0;i<volley.Length;i++)
                {
                    var p=sim.Peanuts[i];
                    var road=sim.Sample(p.Distance,p.Lane);
                    ref var t=ref volley[i];
                    t.target=Toy(root,warning,finish,0);
                    t.target.SetPositionAndRotation(Point(road)+Vector3.up*.106f,Road(road));
                    t.shell=Toy(root,nut,finish,0);
                    t.shell.localScale=Vector3.one*.38f;
                    t.shade=Toy(root,world.ellipse,world.glow,0);
                }
            }

            void DrawVolley(RaceWorld world)
            {
                var sim=world.sim;
                if(volley==null)PrepareVolley(world);
                for(int i=0;i<volley.Length;i++)
                {
                    var p=sim.Peanuts[i];
                    ref var t=ref volley[i];
                    bool live=p.Active;
                    bool warn=live || sim.PeanutThrowTime<0;
                    if(t.target.gameObject.activeSelf!=warn)t.target.gameObject.SetActive(warn);
                    if(t.shell.gameObject.activeSelf!=live)
                    {
                        t.shell.gameObject.SetActive(live);
                        t.shade.gameObject.SetActive(live);
                    }
                    float pulse=p.Progress<1?1+.09f*Mathf.Sin(12*sim.Time-i):1;
                    t.target.localScale=V(1.18f*pulse,1,1.40f*pulse);
                    if(!live)continue;

                    // Sample the curved, banked road throughout the flight.
                    // The simulation already supplies the complete height arc.
                    float u=p.Progress;
                    var road=sim.Sample(Mathf.Lerp(sim.PeanutDistance,p.Distance,u),
                        Mathf.Lerp(sim.PeanutShoulder,p.Lane,u));
                    var ground=Point(road);
                    var q=Road(road);
                    var tumble=Quaternion.Euler(360*(u-1),i*31-27,90+(u-1)*540);
                    t.shell.SetPositionAndRotation(ground+Vector3.up*p.Height,q*tumble);
                    t.shade.SetPositionAndRotation(ground+Vector3.up*.084f,q);
                    t.shade.localScale=V(.55f,1,.29f)*(1-.088f*p.Height);
                    if(!t.landed && u>=1)
                    {
                        t.landed=true;
                        if(sim.Time-sim.PeanutThrowTime<1)
                            world.Scatter(ground+Vector3.up*.29f,PartyArt.Gold,9,.52f);
                    }
                }
                foreach(var k in sim.Karts)
                {
                    if(k.Running || k.Finished>=0 || k.PeanutSpinUntil<=sim.Time ||
                        k.PeanutSpinUntil<=spins[k.Seat])continue;
                    spins[k.Seat]=k.PeanutSpinUntil;
                    // One small pop of stars. SimRace has already posed yaw.
                    world.Scatter(world.shown[k.Seat]+Vector3.up*.85f,PartyArt.Gold,24);
                }
            }

            public void Draw(RaceWorld world)
            {
                var sim=world.sim;
                bool visible=sim.HasPeanuts && world.NearPlayer(shoulder,210);
                if(root.gameObject.activeSelf!=visible)root.gameObject.SetActive(visible);
                if(!visible)return;
                if(sim.PeanutCall!=lastCall)
                {
                    lastCall=sim.PeanutCall;
                    callTime=sim.Time;
                }
                float age=sim.PeanutThrowTime>=0?sim.Time-sim.PeanutThrowTime:
                    lastCall==0?-1:Mathf.Min(-.001f,sim.Time-callTime-.6f);
                Perform(sim.Time,age);
                if(lastCall>0 || sim.PeanutThrowTime>=0)DrawVolley(world);
            }

            public void Dispose()
            {
                foreach(var mesh in kit)Object.Destroy(mesh);
                Object.Destroy(finish);
            }
        }
    }
}
