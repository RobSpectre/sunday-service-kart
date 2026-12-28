using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    // What a prize looks like from the block to the bang: mixing on the
    // back bumper, held there for all to see, shown off as it is used, a
    // trail of its own in flight and an impact of its own at the end.
    sealed partial class RaceWorld
    {
        static readonly Mesh[] prizeKit=new Mesh[SimRace.ItemNames.Length];
        static readonly List<Mesh> prizeKitMeshes=new List<Mesh>();
        internal static Mesh PrizeMesh(int type)
        {
            if(!prizeKit[type])prizeKit[type]=PartyArt.Prize(type,prizeKitMeshes);
            return prizeKit[type];
        }

        readonly MeshFilter[] bumper=new MeshFilter[SimRace.GridSize], star=new MeshFilter[SimRace.GridSize];
        readonly float[] bumperPop=new float[SimRace.GridSize];
        readonly int[] bumperType=new int[SimRace.GridSize];
        readonly List<SimItem> inAir=new List<SimItem>(), stillThere=new List<SimItem>();
        readonly float[] jolt=new float[4];
        Material showPaint;

        // Main colour, second colour.
        static readonly Color[,] prizeTints=PrizeTints();
        static Color[,] PrizeTints()
        {
            Color C(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            var t=new Color[SimRace.ItemNames.Length,2];
            void Set(int type,int a,int b){t[type,0]=C(a);t[type,1]=C(b);}
            Set(0,0x2f7bff,0xf0322c);Set(1,0x97532a,0xc98d5a);Set(2,0xe8b65a,0xb87440);Set(3,0xff8a1f,0xffe066);
            Set(4,0xffc83a,0xd2562a);Set(5,0x35ffa8,0xffdc26);Set(6,0xffdc26,0xffffff);Set(7,0xffdc26,0xffffff);
            Set(8,0x9fe9ff,0xffffff);Set(9,0xff3b1f,0xffb01f);Set(10,0xff3b3b,0x19f5ff);Set(11,0x3fce63,0xff5098);
            Set(12,0xff8a1a,0xffdc26);Set(SimRace.Mallet,0xf0322c,0xffdc26);Set(SimRace.Splash,0xff5098,0x06c5ff);
            Set(SimRace.Chaser,0x8a79d6,0xfff59f);Set(SimRace.Barrel,0x06c5ff,0xff5098);Set(SimRace.Puddle,0xff5098,0x06c5ff);
            return t;
        }
        static Color PrizeTint(int type,int n=0)=>type>=0 && type<prizeTints.GetLength(0) && prizeTints[type,0].a>0?prizeTints[type,n]:n==0?charges[4]:Color.white;

        void PrepareItemShow()
        {
            if(!toyPaint)toyPaint=new Material(Resources.Load<Shader>("PartyPlastic"));
            showPaint=new Material(toyPaint);
            showPaint.SetFloat("_Dissolve",1.5f);
            // Behind the starting lights, not when the first block bursts.
            foreach(int type in SimRace.Deck)PrizeMesh(type);
            PrizeMesh(SimRace.Chaser);
            PrizeIcons.Bake();
            audio.PrepareCues();
            for(int i=0;i<bumperType.Length;i++)bumperType[i]=-1;
        }

        MeshFilter ShowPiece(string name)
        {
            var node=Parent(new GameObject(name),props).gameObject;
            var renderer=node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=showPaint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return node.AddComponent<MeshFilter>();
        }

        // --- Shockwaves, words and shakes ------------------------------------

        struct Ripple { internal Vector3 at; internal float born, radius, life; internal Color tint; }
        readonly List<Ripple> ripples=new List<Ripple>();
        void Wave(Vector3 at,float radius,float life,Color tint)
        {
            if(ripples.Count<40)ripples.Add(new Ripple{at=at,born=sim.Time,radius=radius,life=life,tint=tint});
        }

        void DrawRipples(float fraction)
        {
            float time=sim.Time-(1-fraction)*SimRace.Dt;
            for(int n=ripples.Count-1;n>=0;n--)
            {
                var r=ripples[n];
                float u=(time-r.born)/r.life;
                if(u>=1 || u<-1){ripples.RemoveAt(n);continue;}
                if(u<0 || !VisibleEffect(r.at,r.radius))continue;
                float reach=r.radius*(1-(1-u)*(1-u)), thick=r.radius*.24f*(1-u)+.08f;
                var bright=Color.Lerp(r.tint,Color.white,.35f);bright.a=.9f*(1-u*u);
                var fade=r.tint;fade.a=0;
                int steps=RaceGraphics.Fast?20:36;
                var a=Spoke(0);
                for(int j=1;j<=steps;j++)
                {
                    var b=Spoke(j*2*Mathf.PI/steps);
                    var up=Vector3.up*(.12f+thick*.5f*(1-u));
                    Quad(r.at+a*reach+up,r.at+b*reach+up,r.at+b*Mathf.Max(0,reach-thick*2),r.at+a*Mathf.Max(0,reach-thick*2),bright,fade);
                    a=b;
                }
            }
        }

        internal struct Word { internal string Text; internal Vector3 At; internal float Born; internal Color Tint; }
        internal readonly List<Word> Words=new List<Word>();
        internal const float WordLife=.95f;
        void Shout(string text,Vector3 at,Color tint)
        {
            if(!NearPlayer(at,62))return;
            for(int i=Words.Count-1;i>=0;i--)
                if(sim.Time-Words[i].Born>WordLife || sim.Time<Words[i].Born-1)Words.RemoveAt(i);
            // Nobody can read six words at once.
            if(Words.Count>=5)Words.RemoveAt(0);
            Words.Add(new Word{Text=text,At=at,Born=sim.Time,Tint=tint});
        }

        void Jolt(Vector3 at,float strength,float radius)
        {
            for(int i=0;i<local.Length && i<jolt.Length;i++)
            {
                float far=(Position(local[i])-at).magnitude/radius;
                if(far<1)jolt[i]=Mathf.Max(jolt[i],strength*(1-far));
            }
        }

        // A nudge of the lens, never so much that the road is hard to read.
        void Shake(int i,Transform camera)
        {
            if(jolt[i]<=.01f)return;
            float t=sim.Time*61+i*7, much=jolt[i]*jolt[i];
            camera.Rotate(Mathf.Sin(t)*1.1f*much,Mathf.Sin(t*1.37f+1)*.9f*much,Mathf.Sin(t*.83f+2)*1.5f*much);
        }

        // --- In flight --------------------------------------------------------

        void DrawPrizes(float dt)
        {
            for(int i=0;i<jolt.Length;i++)jolt[i]=Mathf.MoveTowards(jolt[i],0,dt*2.6f);
            float time=sim.Time;
            toyPaint.SetFloat(PartyClock,time);
            showPaint.SetFloat(PartyClock,time);
            int count=0;
            stillThere.Clear();
            foreach(var o in sim.Items)
            {
                stillThere.Add(o);
                if(dt>0 && !inAir.Contains(o))Launched(o);
                var at=new Vector3(o.X,o.Y,o.Z);
                if(!NearPlayer(at,165))continue;
                if(count==toys.Count)
                {
                    var made=ShowPiece("Kart prize");
                    made.GetComponent<MeshRenderer>().sharedMaterial=toyPaint;
                    toys.Add(made);
                }
                var toy=toys[count++];
                if(!toy.gameObject.activeSelf)toy.gameObject.SetActive(true);
                var mesh=PrizeMesh(o.Type);
                if(toy.sharedMesh!=mesh)toy.sharedMesh=mesh;
                Fly(o,toy.transform,at,time);
                if(dt>0 && emitWake && NearPlayer(at,95))Trail(o,at,time);
            }
            for(int i=count;i<toys.Count;i++)if(toys[i].gameObject.activeSelf)toys[i].gameObject.SetActive(false);
            // Whatever was there a frame ago and is not now has hit something,
            // or ran out of road.
            if(dt>0)
                foreach(var o in inAir)
                    if(!stillThere.Contains(o))Landed(o);
            inAir.Clear();
            inAir.AddRange(stillThere);
        }

        void Fly(SimItem o,Transform toy,Vector3 at,float time)
        {
            int type=o.Type;
            float yaw=o.Yaw*Rad, age=o.Age, pop=Mathf.Clamp01(age*7);
            pop=pop<1?pop*(1.7f-.7f*pop):1;
            var size=Vector3.one*pop;
            Quaternion turn;
            switch(type)
            {
                case 0:turn=Quaternion.Euler(age*430,yaw+age*210,age*170);size*=1.12f;break;
                case 1:case SimRace.Puddle:
                    // Lies along the slope and wobbles as it settles.
                    var tilt=sim.TerrainPose(o.X,o.Z,o.Yaw,o.Y);
                    turn=Quaternion.Euler(tilt.Pitch*Rad,yaw+(type==SimRace.Puddle?time*26:0),tilt.Roll*Rad);
                    float slop=.12f*Mathf.Sin(age*17)*Mathf.Exp(-age*3)+(type==SimRace.Puddle?.045f*Mathf.Sin(time*4.4f):0);
                    size=new Vector3(pop*(1+slop),1,pop*(1-slop));
                    break;
                case 2:turn=Quaternion.Euler(age*560,yaw,25*Mathf.Sin(age*6));at.y+=.32f*Mathf.Abs(Mathf.Sin(age*9));size*=1.2f;break;
                case 4:
                    // Beating its wings all the way.
                    float beat=Mathf.Sin(age*46);
                    turn=Quaternion.Euler(8*beat,yaw,11*Mathf.Sin(age*9));
                    size=new Vector3(1+.24f*beat,1-.1f*beat,1)*(pop*1.16f);
                    at.y+=.16f*Mathf.Sin(age*23);
                    break;
                case 7:turn=Quaternion.Euler(0,yaw,age*1150);size*=1.5f;break;
                case 8:turn=Quaternion.Euler(7*Mathf.Sin(age*5),yaw+age*880,7*Mathf.Cos(age*4.3f));at.y-=.5f;
                    size*=1.12f+.08f*Mathf.Sin(age*13);break;
                case 11:turn=Quaternion.Euler(age*-240,yaw,age*70);size*=1.24f;break;
                case 12:
                    // Squashes as it lands and stretches on the way up.
                    float bend=Mathf.Clamp(o.Lift*.026f,-.24f,.24f);
                    turn=Quaternion.Euler(14*Mathf.Sin(age*8),yaw+180,16*Mathf.Sin(age*6));
                    size=new Vector3(1-bend,1+bend,1-bend)*(pop*1.3f);
                    break;
                case SimRace.Splash:
                    float jelly=.13f*Mathf.Sin(age*24);
                    turn=Quaternion.Euler(age*140,yaw,age*90);
                    size=new Vector3(1+jelly,1-jelly,1+jelly)*(pop*(o.Dropped?1.9f:1.3f));
                    break;
                case SimRace.Barrel:turn=Quaternion.Euler(age*520,yaw,78);size*=1.16f;break;
                case SimRace.Chaser:turn=Quaternion.Euler(0,cameras.Length>0?cameras[0].transform.eulerAngles.y:yaw,5*Mathf.Sin(age*9));
                    size*=1.15f+.12f*Mathf.Sin(age*21);break;
                default:turn=Quaternion.Euler(0,yaw,0);break;
            }
            toy.SetPositionAndRotation(at,turn);
            toy.localScale=size;
        }

        void Trail(SimItem o,Vector3 at,float time)
        {
            int type=o.Type, n=prizeStep;
            var a=PrizeTint(type);var b=PrizeTint(type,1);
            float swirl=n*2.39996f;
            var round=new Vector3(Mathf.Sin(swirl),0,Mathf.Cos(swirl));
            switch(type)
            {
                case 0:
                    Fleck(fragments,at,round*2+Vector3.up*2,n%3==0?a:n%3==1?b:charges[4],.26f,.4f,n);
                    Fleck(glints,at,Vector3.zero,a,1.5f,.2f,n);
                    break;
                case 1:
                    if(n%7==0)Fleck(bubbles,at+round*1.4f+Vector3.up*.15f,Vector3.up*.5f,b,.34f,.7f,n);
                    break;
                case 2:
                    Smoke(at+Vector3.down*.4f,round+Vector3.up*.7f,Soil,1.5f,.5f);
                    Fleck(fragments,at,round*3+Vector3.up*3,a,.2f,.5f,n);
                    break;
                case 4:
                    Fleck(feathers,at,round*1.5f+Vector3.up*.8f,n%2==0?a:b,.32f,.8f,n);
                    break;
                case 7:
                    // The kernels pop as it goes.
                    Fleck(fragments,at,round*2.6f+Vector3.up*3.4f,n%2==0?Color.white:a,.24f,.42f,n);
                    Fleck(glints,at,Vector3.zero,a,.95f,.16f,n);
                    break;
                case 8:
                    for(int j=0;j<3;j++)
                    {
                        float up=j*1.2f, angle=time*17+j*2.1f;
                        var ring=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                        Fleck(j==1?fragments:glints,at+ring*(.7f+up*.5f)+Vector3.up*up,Vector3.Cross(Vector3.up,ring)*9+Vector3.up*3,j==0?Soil:a,j==1?.22f:.95f,.3f,n+j);
                    }
                    Smoke(at+Vector3.down*.4f,round*2,new Color(.8f,.93f,1),1.8f,.45f);
                    break;
                case 11:Fleck(fragments,at,round*2+Vector3.up*2,n%2==0?a:b,.2f,.4f,n);break;
                case 12:
                    Fleck(glints,at,round,n%2==0?a:b,1.35f,.26f,n);
                    break;
                case SimRace.Splash:case SimRace.Barrel:
                    Fleck(drops,at,round*1.8f+Vector3.up,n%2==0?a:b,.36f,.5f,n);
                    break;
                case SimRace.Chaser:
                    Smoke(at+round*.8f,Vector3.up*.6f,new Color(.36f,.3f,.6f),3,.7f);
                    if(n%5==0)audio.Play(Cue.Thunder,.18f*Earshot(at,60),.6f);
                    break;
                case SimRace.Puddle:
                    if(n%5==0)Fleck(glints,at+round*1.7f,Vector3.up*1.7f,n%2==0?a:b,.9f,.6f,n);
                    break;
            }
        }

        // Between two ragged points, a new shape every few ticks.
        void Bolt(Vector3 from,Vector3 to,Color tint,float width,int salt)
        {
            var last=from;
            var side=cameras.Length==1?cameras[0].transform.right:Vector3.right;
            const int joints=7;
            for(int j=1;j<=joints;j++)
            {
                float stray=(Scattered(j*3.1f+salt)*2-1)*(j==joints?0:1.5f), off=(Scattered(j*5.7f+salt)*2-1)*(j==joints?0:1.1f);
                var next=Vector3.Lerp(from,to,j/(float)joints)+side*stray+Vector3.up*off;
                var pale=Color.Lerp(tint,Color.white,.8f);
                var rim=tint;rim.a=0;
                foreach(int s in bothSides)
                {
                    Quad(last,next,next+side*(s*width),last+side*(s*width),tint,rim);
                    Quad(last,next,next+side*(s*width*.24f),last+side*(s*width*.24f),pale,pale);
                }
                last=next;
            }
        }
        static readonly int[] bothSides={-1,1};

        struct Strike { internal Vector3 from, to; internal float born; }
        readonly List<Strike> strikes=new List<Strike>();

        void DrawStorms()
        {
            float time=sim.Time;
            foreach(var o in sim.Items)
                if(o.Type==SimRace.Chaser && sim.Tick/3%3!=0)
                {
                    var at=new Vector3(o.X,o.Y,o.Z);
                    float ground=sim.TerrainPose(o.X,o.Z,0,o.Y).Y;
                    Bolt(at+Vector3.down*.4f,Vector3.Lerp(at,new Vector3(at.x,ground,at.z),.6f),PrizeTint(SimRace.Chaser,1),.34f,sim.Tick/3);
                }
            for(int n=strikes.Count-1;n>=0;n--)
            {
                float age=time-strikes[n].born;
                if(age>.34f || age<0){strikes.RemoveAt(n);continue;}
                if(sim.Tick/2%4==3)continue;
                for(int j=0;j<3;j++)Bolt(strikes[n].from+Vector3.right*(j-1)*2,strikes[n].to,PrizeTint(SimRace.Chaser,1),1.05f*(1-age*2),sim.Tick/2+j*17);
            }
        }

        // --- First and last moments ------------------------------------------

        void Launched(SimItem o)
        {
            if(o.Age>.2f)return;
            var at=new Vector3(o.X,o.Y,o.Z);
            float near=Earshot(at,75);
            if(near<=0)return;
            var cue=o.Type==4?Cue.Rooster:o.Type==7?Cue.Corn:o.Type==8?Cue.Twirl:o.Type==12?Cue.Boing:o.Type==SimRace.Chaser?Cue.Thunder:
                o.Type==1 || o.Type==SimRace.Puddle?Cue.Pour:Cue.Throw;
            audio.Play(cue,.75f*near,.12f);
            Scatter(at,PrizeTint(o.Type),10,.8f);
            if(o.Type==4)Shout("COCK-A-DOODLE!",at+Vector3.up*1.6f,PrizeTint(4));
        }

        void Landed(SimItem o)
        {
            var at=new Vector3(o.X,o.Y,o.Z);
            int type=o.Type;
            bool area=type>=SimRace.Splash;
            // Ran out by itself.
            if(o.Life<0 && (!area || type==SimRace.Puddle))
            {
                Scatter(at,PrizeTint(type),8,.6f);
                return;
            }
            float near=Earshot(at,95);
            if(near<=0)return;
            var a=PrizeTint(type);var b=PrizeTint(type,1);
            Scatter(at,a,area?30:18,area?1.7f:1.2f);
            Scatter(at,b,area?20:12,area?1.35f:1);
            Fleck(glints,at,Vector3.zero,Color.white,area?7:4,.14f,1);
            var word=at+Vector3.up*2.1f;
            switch(type)
            {
                case 0:
                    // It comes apart, of course.
                    for(int n=0;n<16;n++)
                    {
                        float q=n*2.39996f;
                        Fleck(fragments,at,new Vector3(Mathf.Sin(q)*(3+n%4),4+n%5,Mathf.Cos(q)*(3+n%4)),n%4==0?a:n%4==1?b:n%4==2?charges[4]:Lime,.42f,.75f,n);
                    }
                    Hit("CLUNK!",Cue.Splat,.5f,4);break;
                case 1:case SimRace.Puddle:
                    Blot(at,a,type==1?5:8.5f);
                    Hit(type==1?"SPLURT!":"SPLASH!",Cue.Splat,type==1?.35f:.8f,type==1?4:16);break;
                case 2:
                    for(int n=0;n<7;n++)Smoke(at,Spoke(n*.9f)*3+Vector3.up,Soil,2.6f,.6f);
                    Hit("THWUMP!",Cue.Throw,.5f,5);break;
                case 4:Feathers(at,Plumage[0],26);Hit("PECK!",Cue.Hen,.5f,4);break;
                case 7:
                    for(int n=0;n<12;n++)Fleck(drops,at,Spoke(n*2.39996f)*(2+n%4)+Vector3.up*(4+n%4),Color.white,.42f,.7f,n);
                    Hit("POP!",Cue.Corn,.4f,3.4f);break;
                case 8:Hit("WHOOSH!",Cue.Twirl,.6f,6);break;
                case 11:Hit("YOWCH!",Cue.Boing,.45f,4);break;
                case 12:Hit("BOING!",Cue.Boing,.55f,5);break;
                case SimRace.Splash:Blot(at,a,7);Blot(at+Vector3.up*.02f,b,4);Hit("SPLASH!",Cue.Splat,.85f,12);break;
                case SimRace.Barrel:Blot(at,a,9);Blot(at+Vector3.up*.02f,b,5.6f);Hit("KABLOOSH!",Cue.Splat,1,14);break;
                case SimRace.Chaser:
                    strikes.Add(new Strike{from=at+Vector3.up*46,to=at,born=sim.Time});
                    Hit("KRAKOOM!",Cue.Thunder,1.15f,10);break;
                default:Hit("BONK!",Cue.Boing,.5f,4);break;
            }

            void Hit(string text,Cue cue,float shake,float radius)
            {
                audio.Play(cue,.35f+.65f*near,.1f);
                Shout(text,word,b.maxColorComponent>.95f && b!=Color.white?b:a);
                Wave(new Vector3(at.x,o.Y-.4f,at.z),radius,.3f+radius*.017f,a);
                Jolt(at,shake,34);
            }
        }

        // Paint thrown flat on the road, and up into the air.
        void Blot(Vector3 at,Color tint,float size)
        {
            float ground=sim.TerrainPose(at.x,at.z,0,at.y).Y+.12f;
            spots.Emit(new ParticleSystem.EmitParams{
                position=new Vector3(at.x,ground,at.z),velocity=Vector3.zero,startColor=tint,startLifetime=5,
                startSize=size,rotation=sim.Tick*37%360,angularVelocity=0
            },1);
            int count=RaceGraphics.Fast?10:24;
            for(int n=0;n<count;n++)
            {
                float a=n*2.39996f;
                Fleck(drops,at,new Vector3(Mathf.Sin(a)*(size*.6f+n%4),5+n%6,Mathf.Cos(a)*(size*.6f+n%4)),tint,.3f+.13f*(n%4),.75f+.05f*(n%5),n);
            }
        }

        // --- On the kart ------------------------------------------------------

        // Everyone can see what is coming: the prize rides on a spring on
        // the back bumper, and flickers through the deck while it mixes.
        void HoldPrize(int i,SimKart k,Vector3 pos,Quaternion mount,float dt)
        {
            var piece=bumper[i];
            int type=k.Item;
            bool rolling=type>=0 && k.Ready>sim.Time;
            if(rolling)type=SimRace.ReelFace(sim.Tick/5+i*3,k.Lap);
            bool visible=type>=0 && k.Finished<0 && !k.Crashing && !k.Aloft && !k.Running && sim.Time>=0 && NearPlayer(pos,RaceGraphics.Fast?42:64);
            if(!visible)
            {
                if(piece && piece.gameObject.activeSelf)piece.gameObject.SetActive(false);
                if(type<0)bumperType[i]=-1;
                return;
            }
            if(!piece)piece=bumper[i]=ShowPiece("Held prize");
            if(!piece.gameObject.activeSelf)piece.gameObject.SetActive(true);
            var mesh=PrizeMesh(type);
            if(piece.sharedMesh!=mesh)piece.sharedMesh=mesh;
            if(!rolling && bumperType[i]!=type){bumperType[i]=type;bumperPop[i]=1;}
            bumperPop[i]=Mathf.MoveTowards(bumperPop[i],0,dt*2.8f);
            float t=sim.Time+i, swing=bumperPop[i];
            float size=PrizeIcons.Fit(type)*.62f*(1+.55f*Mathf.Sin(swing*Mathf.PI)*swing)*(rolling?.8f:1);
            // Leans out of a bend and bobs over the bumps.
            var lean=Quaternion.Euler(9*Mathf.Sin(t*5.3f),rolling?t*620:t*74,-17*Mathf.Clamp(k.SteerRate,-1,1));
            piece.transform.SetPositionAndRotation(pos+vehicles[i].transform.rotation*new Vector3(0,1.02f+.07f*Mathf.Sin(t*6.1f),-2.42f)-
                (type==8?Vector3.up*.6f:Vector3.zero),mount*lean);
            piece.transform.localScale=Vector3.one*size;
        }

        // The prize itself, big, for as long as it does its work.
        void ShowOff(int i,SimKart k,Vector3 pos,Quaternion mount)
        {
            float age=sim.Time-k.UsedAt;
            int type=k.UsedItem;
            float span=type==3?.95f:type==9?.7f:type==6?1.15f:type==SimRace.Mallet?.62f:0;
            if(k.Shield>sim.Time && type!=6 && type!=SimRace.Mallet){type=5;span=100;}
            else if(k.Magnet>sim.Time && type!=6 && type!=SimRace.Mallet){type=10;span=100;}
            var piece=star[i];
            if(span<=0 || age<0 || age>=span || k.Finished>=0 || k.Aloft || !NearPlayer(pos,RaceGraphics.Fast?60:95))
            {
                if(piece && piece.gameObject.activeSelf)piece.gameObject.SetActive(false);
                return;
            }
            if(!piece)piece=star[i]=ShowPiece("Prize in use");
            if(!piece.gameObject.activeSelf)piece.gameObject.SetActive(true);
            var mesh=PrizeMesh(type);
            if(piece.sharedMesh!=mesh)piece.sharedMesh=mesh;
            float u=age/span, t=sim.Time, grow=Mathf.Clamp01(age*8);
            grow*=1.25f-.25f*grow;
            Vector3 at;Quaternion turn;float size;
            switch(type)
            {
                case 5:
                    // Flickers when the luck is about to run out.
                    float luck=k.Shield-t;
                    at=pos+Vector3.up*(4.35f+.14f*Mathf.Sin(t*4));turn=Quaternion.Euler(0,t*150,0);
                    size=.86f*(luck<1 && Mathf.Repeat(luck*6,1)<.4f?.55f:1);
                    break;
                case 10:
                    at=pos+mount*new Vector3(0,1.35f,2.75f);turn=mount*Quaternion.Euler(-90+5*Mathf.Sin(t*31),0,4*Mathf.Sin(t*27));
                    size=1.15f*Mathf.Clamp01((k.Magnet-t)*4);
                    break;
                case 6:
                    float swing=52*Mathf.Cos(age*17)*Mathf.Exp(-age*1.6f);
                    at=pos+Vector3.up*4.7f;turn=mount*Quaternion.Euler(0,0,swing);
                    at+=turn*Vector3.down*1.3f;size=1.95f*(1-Mathf.Pow(u,6));
                    break;
                case SimRace.Mallet:
                    // Twice round the kart at arm's length.
                    float spin=720*(1-(1-u)*(1-u));
                    turn=mount*Quaternion.Euler(0,spin,0)*Quaternion.Euler(78,0,0);
                    size=2.75f*(1-Mathf.Pow(u,5));at=pos+Vector3.up*1.5f+turn*Vector3.up*(1.25f*size);
                    break;
                case 9:
                    at=pos+Vector3.up*(3.5f+1.3f*u);turn=Quaternion.Euler(0,age*700,0);size=1.15f*(1-u*u*u);
                    break;
                default:
                    // Down in one.
                    at=pos+Vector3.up*(3.9f+.3f*Mathf.Sin(u*Mathf.PI));turn=mount*Quaternion.Euler(-105*Mathf.SmoothStep(0,1,u*2.2f),0,0);size=1.2f*(1-Mathf.Pow(u,5));
                    break;
            }
            piece.transform.SetPositionAndRotation(at,turn);
            piece.transform.localScale=Vector3.one*(size*Mathf.Min(1.2f,grow));
        }

        void ActivatePrize(SimKart k,Vector3 at,Quaternion mount)
        {
            int type=k.UsedItem;
            float near=Earshot(at,80);
            if(near<=0)return;
            Color a=PrizeTint(type), b=PrizeTint(type,1);
            float loud=(localSlot[k.Seat]>=0?1:.7f)*near;
            switch(type)
            {
                case 3:case 9:
                    audio.Play(Cue.Flames,loud,.15f);
                    for(int sign=-1;sign<=1;sign+=2)
                        Scatter(at+mount*new Vector3(sign*.91f,.55f,-1.6f),sign<0?a:b,16);
                    Wave(at+mount*Vector3.back*1.4f,type==3?5:3.6f,.32f,a);
                    break;
                case 5:
                    audio.Play(Cue.Shield,loud,.15f);
                    Ring(at,a,10,1.1f);Ring(at,b,6,1.1f);
                    Wave(at,6,.42f,a);
                    break;
                case 6:
                    // It reaches as far as the last ring.
                    audio.Play(Cue.Bell,loud,.15f);
                    for(int n=0;n<4;n++)Wave(at,23*(.4f+.2f*n),.34f+.13f*n,n%2==0?a:b);
                    Ring(at,a,17,1.4f);
                    Shout("CLANG!",at+Vector3.up*3.4f,a);
                    Jolt(at,.75f,40);
                    break;
                case 10:
                    audio.Play(Cue.Magnet,loud,.15f);
                    Ring(at,b,-8,4.8f);Ring(at,a,-6,3.4f);
                    break;
                case SimRace.Mallet:
                    audio.Play(Cue.Boing,loud,.15f);audio.Play(Cue.Whoosh,loud*.8f,.15f);
                    Wave(at,7.6f,.4f,a);Ring(at,b,12,1.6f);
                    Shout("BONK!",at+Vector3.up*3,b);
                    Jolt(at,.7f,26);
                    break;
                case SimRace.Chaser:
                    audio.Play(Cue.Thunder,loud,.2f);
                    Wave(at,8,.5f,a);
                    break;
                default:
                    Ring(at,a,5,.9f);
                    break;
            }
        }

        void Ring(Vector3 at,Color tint,float speed,float from)
        {
            int count=RaceGraphics.Fast?12:24;
            for(int j=0;j<count;j++)
            {
                var d=Spoke(j*Mathf.PI*2/count);
                Fleck(glints,at+Vector3.up+d*from,d*speed+Vector3.up*(j%3),tint,1.04f,.53f,j);
            }
        }

        void DisposeItemShow()
        {
            if(showPaint)Object.Destroy(showPaint);
        }
    }

    // A picture of each prize for the item button, taken from its own model.
    static class PrizeIcons
    {
        const int Size=192;
        static readonly Texture2D[] pictures=new Texture2D[SimRace.ItemNames.Length];
        internal static Texture2D Of(int type)
        {
            if(type<0 || type>=pictures.Length)return null;
            if(!pictures[type])Bake();
            return pictures[type];
        }

        // Every prize fills the same space, whatever it was built to.
        internal static float Fit(int type)
        {
            var e=RaceWorld.PrizeMesh(type).bounds.extents;
            return 1/Mathf.Max(.2f,Mathf.Max(e.x,Mathf.Max(e.y,e.z)));
        }

        internal static void Bake()
        {
            if(pictures[0])return;
            BakePortraits(pictures, type=>SimRace.ItemNames[type].Length==0 ? null : RaceWorld.PrizeMesh(type), type=>{
                bool flat=type==1 || type==SimRace.Puddle;
                // Every model has its best side towards -Z.
                return Quaternion.Euler(flat?-48:-14,type==4?208:type==7?118:type==0?33:type==10 || type==5?-16:22,
                    type==SimRace.Mallet?-33:type==7?24:type==10?14:0);
            });
        }

        // The guide uses the same lighting and framing as the in-race prize reel.
        internal static void BakePortraits(Texture2D[] output, System.Func<int,Mesh> model,
            System.Func<int,Quaternion> angle)
        {
            const int layer=31;
            var far=new Vector3(0,-5000,0);
            var stand=new GameObject("Prize portrait");
            stand.layer=layer;
            var filter=stand.AddComponent<MeshFilter>();
            var paint=new Material(Resources.Load<Shader>("PartyPlastic"));
            paint.SetFloat("_Dissolve",-2);
            // A moment when every little light is on.
            paint.SetFloat("_RaceTime",.43f);
            var renderer=stand.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=paint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            var lens=new GameObject("Prize lens").AddComponent<Camera>();
            lens.enabled=false;
            lens.cullingMask=1<<layer;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=new Color(0,0,0,0);
            lens.orthographic=true;
            lens.allowHDR=false;
            lens.nearClipPlane=.1f;lens.farClipPlane=60;
            var target=new RenderTexture(Size,Size,24,RenderTextureFormat.ARGB32){antiAliasing=8};
            lens.targetTexture=target;
            var before=RenderTexture.active;
            for(int type=0;type<output.Length;type++)
            {
                var mesh=model(type);
                if(!mesh)continue;
                filter.sharedMesh=mesh;
                stand.transform.rotation=angle(type);
                stand.transform.position=Vector3.zero;
                stand.transform.position=far-renderer.bounds.center;
                float reach=Mathf.Max(renderer.bounds.extents.x,renderer.bounds.extents.y);
                lens.orthographicSize=reach*1.06f;
                lens.transform.position=far+Vector3.back*25;
                lens.transform.rotation=Quaternion.identity;
                lens.Render();
                RenderTexture.active=target;
                var picture=new Texture2D(Size,Size,TextureFormat.RGBA32,true){name=mesh.name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
                picture.ReadPixels(new Rect(0,0,Size,Size),0,0,true);
                picture.Apply(true,true);
                output[type]=picture;
            }
            RenderTexture.active=before;
            lens.targetTexture=null;
            target.Release();
            Object.Destroy(target);Object.Destroy(lens.gameObject);Object.Destroy(stand);Object.Destroy(paint);
        }
    }
}
