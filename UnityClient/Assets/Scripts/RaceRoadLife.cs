using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    // Animals and window washers, the coins somebody just lost, and lasers.
    // The race says where they are. This only draws and voices them.
    sealed partial class RaceWorld
    {
        sealed class Walker
        {
            internal Transform Root;
            internal MeshFilter Body;
            internal Transform Shade;
        }
        readonly List<Walker> walkers=new List<Walker>();
        Vector3[] critterAt=new Vector3[0];
        float[] critterYaw=new float[0], critterTurn=new float[0], critterScare=new float[0], critterVoice=new float[0];
        readonly List<(GameObject sign,Vector3 at)> crossings=new List<(GameObject,Vector3)>();
        ParticleSystem feathers, bubbles;
        Material critterPaint;
        readonly float[] sudsy=new float[SimRace.GridSize], featherSeen=new float[SimRace.GridSize];

        // Baked once for the whole session, by kind and coat.
        static readonly Mesh[][] critterKit=new Mesh[12][];
        static readonly List<Mesh> critterMeshes=new List<Mesh>();
        static Mesh[] CritterKit(int kind,int coat)
        {
            if(kind==SimCritter.Guinea || kind==SimCritter.Deer)coat=0;
            int i=kind*3+coat;
            if(critterKit[i]==null || !critterKit[i][0])critterKit[i]=PartyArt.Critter(kind,coat,critterMeshes);
            return critterKit[i];
        }

        void PrepareRoadLife()
        {
            if(!toyPaint)toyPaint=new Material(Resources.Load<Shader>("PartyPlastic"));
            critterPaint=new Material(toyPaint);
            // Nobody should run through the lens as a cloud of dots.
            critterPaint.SetFloat("_Dissolve",2.6f);
            feathers=ItemLayer(chipPaint,false);
            feathers.name="Feathers";
            var light=feathers.main;light.gravityModifier=.16f;
            bubbles=ItemLayer(ballPaint,false);
            bubbles.name="Suds";
            var rise=bubbles.main;rise.gravityModifier=-.07f;
            var all=sim.Critters;
            critterAt=new Vector3[all.Length];
            critterYaw=new float[all.Length];critterTurn=new float[all.Length];
            critterScare=new float[all.Length];critterVoice=new float[all.Length];
            Mesh sign=null;
            for(int i=0;i<all.Length;i++)
            {
                var c=all[i];
                var p=sim.Sample(c.Distance,0);
                critterAt[i]=Point(p);
                critterYaw[i]=p.Yaw*Rad;
                critterTurn[i]=float.NaN;
                critterScare[i]=c.ScaredAt;
                CritterKit(c.Kind,c.Member%3);
                if(c.Member!=0 || c.Kind!=SimCritter.Deer && c.Kind!=SimCritter.Washer)continue;
                // Fair warning, on the verge the first one walks out from.
                bool city=c.Kind==SimCritter.Washer;
                if(!sign)sign=PartyArt.CritterSign(city,prizeModels);
                float ahead=city?24:58;
                for(int side=0;side<2;side++)
                {
                    float lane=(side==0?1:-1)*(c.Home>0?1:-1)*9.9f;
                    var spot=sim.Sample(c.Distance-ahead,lane);
                    var ground=sim.TerrainPose(spot.X,spot.Z,0,spot.Y);
                    if(Mathf.Abs(ground.Y-spot.Y)>1.4f || sim.SolidAt(spot.X,ground.Y,spot.Z,.8f))continue;
                    var post=Parent(new GameObject(city?"Wet street":"Deer crossing"),props);
                    post.gameObject.AddComponent<MeshFilter>().sharedMesh=sign;
                    var skin=post.gameObject.AddComponent<MeshRenderer>();
                    skin.sharedMaterial=toyPaint;
                    skin.shadowCastingMode=ShadowCastingMode.Off;
                    var at=new Vector3(spot.X,ground.Y,spot.Z);
                    post.SetPositionAndRotation(at,Quaternion.Euler(0,spot.Yaw*Rad+(lane>0?-9:9),0));
                    crossings.Add((post.gameObject,at));
                    break;
                }
            }
        }

        Walker NextWalker(int n)
        {
            if(n<walkers.Count)return walkers[n];
            var root=Parent(new GameObject("Critter"),props);
            var body=Parent(new GameObject("Body"),root);
            var skin=body.gameObject.AddComponent<MeshRenderer>();
            skin.sharedMaterial=critterPaint;
            skin.shadowCastingMode=ShadowCastingMode.Off;
            var shade=Parent(new GameObject("Shade"),root);
            shade.gameObject.AddComponent<MeshFilter>().sharedMesh=ellipse;
            var dark=shade.gameObject.AddComponent<MeshRenderer>();
            dark.sharedMaterial=glow;
            dark.shadowCastingMode=ShadowCastingMode.Off;
            var w=new Walker{Root=root,Body=body.gameObject.AddComponent<MeshFilter>(),Shade=shade};
            walkers.Add(w);
            return w;
        }

        void DrawRoadLife(float dt,float fraction)
        {
            float time=sim.Time-(1-fraction)*SimRace.Dt;
            float reach=RaceGraphics.Fast?105:local.Length>2?125:165;
            int used=0;
            var all=sim.Critters;
            for(int i=0;i<all.Length;i++)
            {
                if(!NearPlayer(critterAt[i],reach)){critterTurn[i]=float.NaN;critterScare[i]=all[i].ScaredAt;continue;}
                var c=all[i];
                var s=sim.Stroll(c,time);
                var p=sim.Sample(c.Distance,s.Lane);
                float ground=Mathf.Abs(s.Lane)>8?sim.TerrainPose(p.X,p.Z,0,p.Y).Y:p.Y;
                float yaw=critterYaw[i]+s.Facing*Rad;
                // A washer at work faces whoever is coming.
                if(s.Busy && c.Kind==SimCritter.Washer)yaw=critterYaw[i]+180;
                bool scared=c.Scared(time);
                if(scared)yaw=critterYaw[i]+(c.ScaredWay>0?90:-90);
                critterTurn[i]=float.IsNaN(critterTurn[i]) || dt==0?yaw:Mathf.MoveTowardsAngle(critterTurn[i],yaw,dt*620);
                int pose;
                float hop=0, beat=time+c.Phase;
                if(scared)pose=(int)(beat*13)%2==0 || c.Kind>=SimCritter.Deer?PartyArt.FlapUp:PartyArt.FlapDown;
                else if(s.Pace>0)
                {
                    float stride=c.Kind==SimCritter.Hen?1.25f:c.Kind==SimCritter.Guinea?1.3f:c.Kind==SimCritter.Deer?3.9f:1.55f;
                    float u=Mathf.Repeat(beat*s.Pace/stride,1);
                    pose=(int)(u*PartyArt.Steps)%PartyArt.Steps;
                    if(c.Kind==SimCritter.Deer)hop=.5f*Mathf.Max(0,Mathf.Sin(u*Mathf.PI*2));
                }
                else if(s.Busy && c.Kind==SimCritter.Washer)
                    pose=(int)(beat*3.4f)%2==0?PartyArt.Rest:PartyArt.Peck;
                else pose=s.Busy || c.Kind==SimCritter.Washer?PartyArt.Rest:Mathf.Repeat(beat*1.7f+c.Member*.37f,1)<.45f?PartyArt.Peck:PartyArt.Rest;

                var w=NextWalker(used++);
                if(!w.Root.gameObject.activeSelf)w.Root.gameObject.SetActive(true);
                var mesh=CritterKit(c.Kind,c.Member%3)[pose];
                if(w.Body.sharedMesh!=mesh)w.Body.sharedMesh=mesh;
                var at=new Vector3(p.X,ground,p.Z);
                w.Root.SetPositionAndRotation(at,Quaternion.Euler(0,critterTurn[i],0));
                float size=c.Kind==SimCritter.Hen?1.18f:c.Kind==SimCritter.Guinea?1.14f:c.Kind==SimCritter.Deer?1.1f:1.24f;
                w.Body.transform.localPosition=Vector3.up*(s.Height+hop);
                w.Body.transform.localRotation=scared && c.Kind!=SimCritter.Deer?Quaternion.Euler(0,(time-c.ScaredAt)*260,0):Quaternion.identity;
                w.Body.transform.localScale=Vector3.one*size;
                float wide=c.Kind==SimCritter.Deer?.56f:c.Kind==SimCritter.Washer?.38f:.3f;
                wide*=1-.5f*Mathf.Clamp01(s.Height/4);
                w.Shade.localPosition=Vector3.up*.09f;
                w.Shade.localScale=new Vector3(wide*.72f,1,wide);

                if(dt<=0 || sim.Time<0)continue;
                if(c.ScaredAt>critterScare[i])
                {
                    critterScare[i]=c.ScaredAt;
                    Startle(c,at+Vector3.up);
                    critterVoice[i]=time+2.5f;
                }
                else Chatter(i,c,s,at,time);
                // Working up a lather.
                if(s.Busy && c.Kind==SimCritter.Washer && emitWake && NearPlayer(at,70))
                    Fleck(bubbles,at+Rotation(critterTurn[i]/Rad)*new Vector3(Mathf.Sin(beat*10)*.7f,2.1f,.9f),
                        new Vector3(Mathf.Sin(beat*7),1.4f,Mathf.Cos(beat*9)),Foam,.2f+.12f*(prizeStep%3),.9f,prizeStep);
            }
            for(int i=used;i<walkers.Count;i++)
                if(walkers[i].Root.gameObject.activeSelf)walkers[i].Root.gameObject.SetActive(false);
            foreach(var post in crossings)
            {
                bool near=NearPlayer(post.at,190);
                if(post.sign.activeSelf!=near)post.sign.SetActive(near);
            }
            if(dt<=0 || sim.Time<0)return;
            foreach(var k in sim.Karts)WearSuds(k);
        }
        static readonly Color Foam=new Color(.86f,.97f,1,.86f);
        static readonly Color[][] Plumage={
            new[]{Color.white,new Color(1,.86f,.6f),new Color(.86f,.42f,.2f)},
            new[]{new Color(.3f,.36f,.5f),new Color(.86f,.9f,1),new Color(.18f,.22f,.34f)}};

        // How loud something is for the nearest player.
        float Earshot(Vector3 at,float radius)
        {
            float best=float.MaxValue;
            foreach(var k in local)best=Mathf.Min(best,(Position(k)-at).sqrMagnitude);
            return Mathf.Clamp01(1-Mathf.Sqrt(best)/radius);
        }

        void Chatter(int i,SimCritter c,SimStroll s,Vector3 at,float time)
        {
            if(time<critterVoice[i] || c.Kind>=SimCritter.Deer || s.Pace<=0)return;
            critterVoice[i]=time+1.3f+.31f*(c.Member*7%5);
            float near=Earshot(at,46);
            if(near>0)audio.Play(c.Kind==SimCritter.Hen?Cue.Hen:Cue.Guinea,.42f*near*near,.32f);
        }

        void Startle(SimCritter c,Vector3 at)
        {
            float near=Earshot(at,60);
            if(near<=0)return;
            audio.Play(c.Kind==SimCritter.Hen?Cue.Hen:c.Kind==SimCritter.Guinea?Cue.Guinea:c.Kind==SimCritter.Deer?Cue.Deer:Cue.Suds,.3f+.7f*near,.12f);
            if(c.Kind<=SimCritter.Guinea)
            {
                Feathers(at,Plumage[c.Kind],20);
                Shout(c.Kind==SimCritter.Hen?"BAWK!":"BUCK-WHEAT!",at+Vector3.up*1.4f,charges[4]);
            }
            else if(c.Kind==SimCritter.Deer)
            {
                Scatter(at,new Color(1,.86f,.58f),18,1.2f);
                Shout("OH, DEER!",at+Vector3.up*2,charges[2]);
            }
            else
            {
                Bubbles(at,26);
                Shout("SQUEAK!",at+Vector3.up*2,Aqua);
            }
        }

        void Feathers(Vector3 at,Color[] colors,int count)
        {
            if(RaceGraphics.Fast)count/=2;
            for(int n=0;n<count;n++)
            {
                float a=n*2.39996f;
                Fleck(feathers,at,new Vector3(Mathf.Sin(a)*(1.6f+n%4),2.4f+n%5*.9f,Mathf.Cos(a)*(1.6f+n%4)),
                    colors[n%colors.Length],.3f+.1f*(n%3),1.05f+.12f*(n%6),n+sim.Tick);
            }
        }

        void Bubbles(Vector3 at,int count)
        {
            if(RaceGraphics.Fast)count/=2;
            for(int n=0;n<count;n++)
            {
                float a=n*2.39996f;
                Fleck(bubbles,at,new Vector3(Mathf.Sin(a)*(1.2f+n%5),1.2f+n%6*.7f,Mathf.Cos(a)*(1.2f+n%5)),
                    Foam,.24f+.13f*(n%4),.7f+.13f*(n%6),n+sim.Tick);
            }
        }

        // Foam on the bonnet until it has blown away, and clean bodywork.
        void WearSuds(SimKart k)
        {
            int i=k.Seat;
            if(k.WashedAt>sudsy[i])
            {
                sudsy[i]=k.WashedAt;
                WashCoats(k);
            }
            if(k.SudsUntil<=sim.Time || !emitWake || !NearPlayer(shown[i],80))return;
            float left=(k.SudsUntil-sim.Time)/SimRace.Suds;
            var mount=Rotation(k.Heading);
            for(int n=0;n<(left>.5f?3:1);n++)
            {
                float a=(prizeStep*3+n)*2.39996f;
                Fleck(bubbles,shown[i]+mount*new Vector3(Mathf.Sin(a)*1.05f,1.15f+.2f*(n%2),1.3f*Mathf.Cos(a)),
                    mount*new Vector3(Mathf.Sin(a)*.6f,1.1f,-3)+Rotation(k.Motion)*Vector3.forward*(k.GroundSpeed*.72f),
                    Foam,.24f+.12f*(n%3),.55f,prizeStep+n);
            }
        }

        // --- Coins on the loose ----------------------------------------------

        readonly List<GameObject> spilled=new List<GameObject>();
        readonly float[] coinsLost=new float[SimRace.GridSize];

        void DrawSpills(float fraction)
        {
            int used=0;
            foreach(var c in sim.Spills)
            {
                float age=(sim.Tick-1+fraction-c.Born)/60f, left=SimRace.SpillSeconds-age;
                var p=c.At(age);
                var at=new Vector3(p.X,p.Y,p.Z);
                if(!NearPlayer(at,110))continue;
                if(used==spilled.Count)spilled.Add(Parent(KartArt.Item(15),props).gameObject);
                var coin=spilled[used++];
                // They blink before they go.
                bool on=left>2 || Mathf.Repeat(left*7,1)>.38f;
                if(coin.activeSelf!=on)coin.SetActive(on);
                float bob=age>SimRace.SpillAir?.12f*Mathf.Sin(age*4+c.Number):0;
                coin.transform.SetPositionAndRotation(at+Vector3.up*bob,
                    age<SimRace.SpillAir?Quaternion.Euler(age*900,c.Number*47,age*500):Rotation(sim.Time*4+c.Number));
                coin.transform.localScale=Vector3.one*.86f;
                Twinkle(at,charges[4],.5f,c.Number);
            }
            for(int i=used;i<spilled.Count;i++)if(spilled[i].activeSelf)spilled[i].SetActive(false);
            foreach(var k in sim.Karts)
            {
                int i=k.Seat;
                if(k.CoinsLostAt<=coinsLost[i])continue;
                coinsLost[i]=k.CoinsLostAt;
                int seat=localSlot[i];
                if(seat>=0)
                {
                    audio.Play(Cue.Spill,.8f,.16f);
                    controls.Rumble(seat,.3f,.1f);
                }
                if(NearPlayer(shown[i],70))
                    for(int n=0;n<8;n++)
                        Fleck(glints,shown[i]+Vector3.up*1.4f,Rotation(n*.785f)*Vector3.forward*4+Vector3.up*(3+n%3),charges[4],.8f,.4f,n);
            }
        }

        // --- Lasers ----------------------------------------------------------

        Mesh laserMesh;
        Material laserPaint;
        readonly List<Vector3> beamPoints=new List<Vector3>();
        readonly List<Color32> beamColors=new List<Color32>();
        readonly List<int> beamFaces=new List<int>();

        // Bright whatever the driver's colour is.
        static Color Laserish(Color tint)
        {
            Color.RGBToHSV(tint,out float hue,out float rich,out _);
            return rich<.12f?new Color(.45f,.93f,1):Color.HSVToRGB(hue,Mathf.Max(.82f,rich),1);
        }

        void DrawLasers(float fraction)
        {
            beamPoints.Clear();beamColors.Clear();beamFaces.Clear();
            foreach(var ball in sim.Rounds)
            {
                if(!SimRace.IsLaser(ball.Gun) || ball.Ended==0)continue;
                var k=sim.Karts[ball.Seat];
                var tint=Laserish(paintColors[k.Id]);
                float age=(sim.Tick-ball.Ended-1+fraction)*SimRace.Dt;
                var to=Point(ball.At);
                bool aboard=k.Piloting && cockpit[ball.Seat]>0;
                var plane=aboard?hangars[cockpit[ball.Seat]-1].Plane:null;
                if(ball.Gun==SimRace.Beam)
                {
                    // One steady beam, always from where the lamp is now.
                    if(!aboard || k.LastPulseTick!=ball.Fired || age>.09f)continue;
                    float flutter=1+.2f*Mathf.Sin(sim.Tick*2.4f);
                    LaserLine(tips[ball.Seat],to,tint,1.5f*flutter,.26f,1);
                    continue;
                }
                const float life=9/60f;
                if(age>=life)continue;
                // Whole at first. Then its tail leaves the wing and catches
                // up with the head. It starts where the wing is now.
                var from=Point(ball.From);
                if(aboard)
                {
                    var left=plane.Root.TransformPoint(plane.Muzzle(0));var right=plane.Root.TransformPoint(plane.Muzzle(1));
                    var was=Rotation(-k.Heading)*(from-shown[ball.Seat]);
                    from=was.x<0?left:right;
                }
                float u=Mathf.Max(0,age)/life, gone=Mathf.InverseLerp(.4f,1,u);
                LaserLine(Vector3.Lerp(from,to,gone*gone),to,tint,1.12f*(1-.4f*u),.2f,1-gone*.8f);
            }
            if(beamPoints.Count==0 && (!laserMesh || laserMesh.vertexCount==0))return;
            if(!laserMesh)
            {
                laserMesh=new Mesh{name="Laser beams"};
                laserMesh.MarkDynamic();
                laserPaint=new Material(Resources.Load<Shader>("LaserLight"));
                var node=Parent(new GameObject("Laser beams"),props).gameObject;
                node.AddComponent<MeshFilter>().sharedMesh=laserMesh;
                var renderer=node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=laserPaint;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            laserMesh.Clear();
            if(beamPoints.Count==0)return;
            laserMesh.SetVertices(beamPoints);
            laserMesh.SetColors(beamColors);
            laserMesh.SetTriangles(beamFaces,0);
        }

        void Sheet(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 front,Color32 back)
        {
            int i=beamPoints.Count;
            beamPoints.Add(a);beamPoints.Add(b);beamPoints.Add(c);beamPoints.Add(d);
            beamColors.Add(front);beamColors.Add(front);beamColors.Add(back);beamColors.Add(back);
            beamFaces.Add(i);beamFaces.Add(i+1);beamFaces.Add(i+2);
            beamFaces.Add(i);beamFaces.Add(i+2);beamFaces.Add(i+3);
        }

        void LaserLine(Vector3 from,Vector3 to,Color tint,float width,float core,float strength)
        {
            if(!VisibleEffect((from+to)*.5f,(to-from).magnitude*.5f+2))return;
            var way=(to-from).normalized;
            if(way==Vector3.zero)return;
            // One view gets a ribbon turned to its lens. Several share a
            // cross, which has a face for everybody.
            bool alone=cameras.Length==1;
            var eye=alone?cameras[0].transform.position:Vector3.zero;
            var side=alone?Vector3.Cross(way,eye-Vector3.Lerp(from,to,.12f)).normalized:Vector3.Cross(way,Vector3.up).normalized;
            if(side==Vector3.zero)side=Vector3.right;
            // Wider in the distance, or it would thin out to nothing on
            // its way to whoever it is for.
            float end=1+(to-from).magnitude*.012f;
            for(int pass=0;pass<(alone?1:2);pass++)
            {
                if(pass==1)side=Vector3.Cross(way,side);
                var halo=tint;halo.a=.8f*strength;
                var rim=halo;rim.a=0;
                var hot=Color.Lerp(tint,Color.white,.3f);hot.a=strength;
                var warm=tint;warm.a=.42f*strength;
                var white=new Color(1,1,1,strength);
                for(int s=-1;s<=1;s+=2)
                {
                    var w=side*s;
                    Sheet(from,to,to+w*(width*end),from+w*width,halo,rim);
                    Sheet(from,to,to+w*(core*2.1f*end),from+w*(core*2.1f),hot,warm);
                }
                Sheet(from-side*(core*.55f),to-side*(core*.55f*end),to+side*(core*.55f*end),from+side*(core*.55f),white,white);
            }
        }

        void LaserHit(SimRound ball,Color tint)
        {
            var at=Point(ball.At);
            if(!NearPlayer(at,140))return;
            bool someone=ball.Hit;
            tint=Laserish(tint);
            Fleck(glints,at,Vector3.zero,Color.white,someone?3.4f:1.9f,.11f,ball.Fired);
            Fleck(glints,at,Vector3.up,tint,someone?4.6f:2.5f,.19f,ball.Fired+1);
            int count=RaceGraphics.Fast?4:someone?12:6;
            for(int n=0;n<count;n++)
            {
                float a=ball.Fired+n*2.39996f;
                Fleck(fragments,at,new Vector3(Mathf.Cos(a)*(3+n%4),2.5f+n%5,Mathf.Sin(a)*(3+n%4)),n%3==0?Color.white:tint,.16f+.05f*(n%3),.34f,n);
            }
            if(someone)Wave(at,2.6f,.24f,tint);
            else if(ball.Gun==SimRace.Laser || ball.Fired%9==0)Smoke(at,Vector3.up*1.5f,Color.Lerp(tint,Color.white,.55f),1.3f,.5f);
        }

        void DisposeRoadLife()
        {
            if(critterPaint)Object.Destroy(critterPaint);
            if(laserPaint)Object.Destroy(laserPaint);
            if(laserMesh)Object.Destroy(laserMesh);
        }
    }
}
