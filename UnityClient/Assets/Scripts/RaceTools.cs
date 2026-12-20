using UnityEngine;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        sealed partial class Beacon
        {
            // Six helical fins wrap a beveled luminous rim. The middle stays
            // transparent so players can see oncoming traffic from either side.
            public Mesh Rift(Color light)
            {
                const int count=60;
                var haze=new Color(light.r,light.g,light.b,.035f);
                var glow=new Color(light.r,light.g,light.b,.37f);
                for(int i=0;i<count;i++)
                {
                    float a=i*2*Mathf.PI/count, b=(i+1)*2*Mathf.PI/count;
                    var front=Circle(a,2.48f,-.24f);
                    var back=Circle(b,2.48f,-.24f);
                    Tile(front,back,Circle(b,2.48f,.24f),Circle(a,2.48f,.24f),Ink,light);
                    Tile(Circle(a,.16f,0),Circle(b,.16f,0),Circle(b,2.39f,0),Circle(a,2.39f,0),haze,glow);
                    Tile(Circle(a,2.74f,0),Circle(b,2.74f,0),Circle(b,3.18f,0),Circle(a,3.18f,0),glow,haze);
                    for(int s=-1;s<=1;s+=2)
                    {
                        float z=s*.24f;
                        Tile(Circle(a,2.33f,z),Circle(b,2.33f,z),Circle(b,2.48f,z),Circle(a,2.48f,z),Milk,light);
                        Tile(Circle(a,2.48f,z),Circle(b,2.48f,z),Circle(b,2.78f,0),Circle(a,2.78f,0),light,Ink);
                        if(i%10>=8)continue;
                        float r=2.49f+.049f*(i%10);
                        Tile(Circle(a,r,z),Circle(b,r+.049f,z),Circle(b,r+.16f,1.46f*z),Circle(a,r+.11f,1.46f*z),Milk,light);
                    }
                    if(i%10<7)
                    {
                        float r=2.28f-.14f*(i%10);
                        Tile(Circle(a,r,0),Circle(b,r-.14f,0),Circle(b,r-.21f,0),Circle(a,r-.07f,0),glow,haze);
                    }
                }
                return Finish("Portal iris");
            }

            public Mesh Strip()
            {
                var steel=new Color(.33f,.46f,.56f);
                var flare=new Color(1,.22f,.02f);
                for (int i=0;i<12;i++)
                {
                    float x=(i-5.5f)*.5f;
                    var hub=new Vector3(x,.13f,0);
                    for(int side=-1;side<=1;side+=2)
                    {
                        // Two rows of sharpened teeth on a scissor linkage.
                        var arm=new Vector3(.25f,.02f,side*.36f);
                        Stroke(hub-arm,hub+arm,.18f,Ink,Ink,true);
                        Stroke(hub-arm+Vector3.up*.02f,hub+arm+Vector3.up*.02f,.081f,Amber,Lemon,true);
                        var basePoint=hub+new Vector3(.12f*side,.01f,.22f*side);
                        var tip=basePoint+new Vector3(0,.47f,.1f*side);
                        for(int j=0;j<4;j++)
                        {
                            Vector3 Foot(int n)=>basePoint+new Vector3(Mathf.Sin(n*1.571f),0,Mathf.Cos(n*1.571f))*.11f;
                            Tile(Foot(j),Foot(j+1),tip,tip,j%2==0?steel:Ink,Milk);
                        }
                        var edge=new Vector3(x,.19f,.44f*side);
                        var u=Vector3.right*.25f;
                        var t=new Vector3(.105f*side,.19f,0);
                        Tile(edge-u,edge+u,edge+u+t,edge-u+t,i%2==0?Ink:flare,i%2==0?Ink:Lemon);
                    }
                }
                return Finish("Retractable spike strip");
            }
        }

        // Up to one pair and one strip per seat. Re-firing repositions these
        // meshes. The existing race material and particle pools are shared.
        readonly Transform[] irises=new Transform[SimRace.DriverCount*2];
        readonly Transform[] teeth=new Transform[SimRace.DriverCount];
        Mesh violetIris, mintIris, stripMesh;
        int toolsDrawn;
        bool hadCloud;

        void DisposeTools()
        {
            if(violetIris)Object.Destroy(violetIris);
            if(mintIris)Object.Destroy(mintIris);
            if(stripMesh)Object.Destroy(stripMesh);
            if(coneMesh)Object.Destroy(coneMesh);
        }

        void DrawTools()
        {
            for(int i=0;i<sim.Humans;i++)
            {
                // Only the cables track interpolated poses between ticks.
                if(sim.Hooks[i]!=null)DrawHook(i,sim.Hooks[i]);
                if(sim.Tick==toolsDrawn)continue;
                var pair=sim.Portals[i];
                if(pair!=null)
                {
                    var violet=BadgePaint[SimRace.Portal];
                    var mint=new Color(.12f,1,.81f);
                    if(!violetIris)
                    {
                        var mesh=new Beacon();
                        violetIris=mesh.Rift(violet);
                        mintIris=mesh.Rift(mint);
                    }
                    DrawIris(i*2,pair,pair.A,violetIris,violet,1);
                    DrawIris(i*2+1,pair,pair.B,mintIris,mint,-1);
                    if(pair.Triggered>toolsDrawn && (NearPlayer(Point(pair.A),12)||NearPlayer(Point(pair.B),12)))
                        audio.JumpTone(2);
                }
                var strip=sim.Strips[i];
                if(strip!=null)DrawStrip(i,strip);
                if(sim.Smokes[i]!=null)DrawCanister(i,sim.Smokes[i]);
                if(sim.Claymores[i]!=null)DrawTrap(i,sim.Claymores[i],true);
                if(sim.SpringPads[i]!=null)DrawTrap(i,sim.SpringPads[i],false);
            }
            if(sim.Tick==toolsDrawn)return;
            if(cloudCount>0 || hadCloud)cloudLayer.SetParticles(clouds,cloudCount);
            hadCloud=cloudCount>0;
            cloudCount=0;
            toolsDrawn=sim.Tick;
        }

        void DrawIris(int i,SimTool link,SimPose p,Mesh mesh,Color light,int direction)
        {
            var at=Point(p)+Vector3.up*2.05f;
            bool show=sim.Tick<link.Expires && NearPlayer(at,RaceGraphics.Fast?120:190);
            var iris=irises[i];
            if(!show)
            {
                if(iris && iris.gameObject.activeSelf)iris.gameObject.SetActive(false);
                return;
            }
            if(!iris)iris=irises[i]=PutSign(mesh,p);
            if(!iris.gameObject.activeSelf)iris.gameObject.SetActive(true);
            float age=(sim.Tick-link.Created)*SimRace.Dt;
            float flash=Mathf.Clamp01(1-(sim.Tick-link.Triggered)/19f);
            var rot=Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,p.Roll*Rad)*
                Quaternion.AngleAxis(direction*(age*102+flash*53),Vector3.forward);
            float remaining=link.Expires-sim.Tick;
            float size=Curve(0,.21f,age)*(.98f+.16f*flash);
            if(remaining<90)size*=Curve(0,16,remaining)*(.91f+.09f*Mathf.Cos(remaining*.31f));
            iris.SetPositionAndRotation(at,rot);
            iris.localScale=Vector3.one*size;
            if(link.Triggered>toolsDrawn || link.Created>toolsDrawn)
            {
                int n=RaceGraphics.Fast?12:24;
                for(int j=0;j<n;j++)
                {
                    var ray=rot*Quaternion.AngleAxis(j*360f/n,Vector3.forward)*Vector3.up;
                    Fleck(glints,at+ray*1.92f,ray*2.4f+iris.forward*(direction*4),light,.8f,.39f,j);
                }
            }
            if(emitWake && NearPlayer(at,68))
            {
                var tip=iris.up*2.36f;
                Fleck(glints,at+tip,-iris.right*direction*4,light,.57f,.29f,i);
                Fleck(glints,at-tip,iris.right*direction*4,Color.white,.46f,.25f,i+1);
            }
        }

        void DrawStrip(int i,SimTool strip)
        {
            var at=Point(strip.A);
            var model=teeth[i];
            if(strip.Triggered>toolsDrawn)
            {
                Scatter(at+Vector3.up*.3f,BadgePaint[SimRace.Spikes],34,1.6f);
                if(NearPlayer(at,35))audio.Clang();
            }
            if(sim.Tick>=strip.Expires || !NearPlayer(at,RaceGraphics.Fast?94:152))
            {
                if(model && model.gameObject.activeSelf)model.gameObject.SetActive(false);
                return;
            }
            if(!stripMesh)stripMesh=new Beacon().Strip();
            if(!model)model=teeth[i]=PutSign(stripMesh,strip.A);
            if(!model.gameObject.activeSelf)model.gameObject.SetActive(true);
            model.SetPositionAndRotation(at,Quaternion.Euler(strip.A.Pitch*Rad,strip.A.Yaw*Rad,strip.A.Roll*Rad));
            float spread=Curve(0,SimRace.ArmStrip,sim.Tick-strip.Created);
            float lift=Curve(.42f,1,spread)*Curve(0,26,strip.Expires-sim.Tick);
            model.localScale=new Vector3(.16f+.84f*spread,.19f+.81f*lift,1);
            if(emitTwinkle)
                for(int s=-1;s<=1;s+=2)
                    Fleck(glints,at+model.right*(s*spread*2.86f)+Vector3.up*.48f,Vector3.up*.4f,
                        spread<1?Color.white:BadgePaint[SimRace.Spikes],.96f,.19f,i+s);
        }
    }
}
