using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld : IDisposable
    {
        const float Rad=Mathf.Rad2Deg;
        readonly GameObject world=new GameObject("Sunday race");
        // A pause-menu tier change affects the next load. Remounts, loaners
        // and runners must reuse the meshes and textures built for this grid.
        readonly bool lightModels=RaceGraphics.Fast;
        SimRace sim;
        SimKart[] local;
        readonly int[] localSlot=new int[SimRace.DriverCount];
        Controls controls;
        KartSound audio;
        Ghost ghost;
        Transform scene, props;
        GameObject[] vehicles, chassis, runners, coins, shadow;
        GameObject[] parked;
        int[] displayed;
        SimParked[] leftBehind;
        float[] dismount;
        Vector3[] exitPoint;
        KartArtInstance[] bodies,runnerRigs;
        bool[] onFoot, onDirt;
        float[] lastEncore, nextRattle, prevBump, cameraReach;
        int lastAlarm=-1;
        int[] heldId;
        KartSky sky;
        CourseScenery scenery;
        BreakawayScenery breakables;
        CrossingView crossings;
        HecklerView hecklers;
        Camera[] cameras;
        internal Camera View(int seat)=>cameras[seat];
        float[] direction,surge,rise,prevHit,prevBoost;
        int[] prevLevel,prevCoins,prevJump,prevChain;
        bool[] launched;
        Material glow,guidePaint;
        Mesh ellipse;
        TrailRenderer[][] trails;
        struct Exhaust
        {
            public bool active, spinning;
            public float time, width;
            public Color tint;
        }
        readonly Exhaust[] exhaust=new Exhaust[SimRace.DriverCount];
        ParticleSystem[] sparks;
        ParticleSystem victory, blastParticles;
        readonly Dictionary<SimItem,PrizeFigure> projectiles=new Dictionary<SimItem,PrizeFigure>();
        readonly List<SimItem> expired=new List<SimItem>();
        readonly List<Action> releasePrizes=new List<Action>();
        readonly List<(Transform t, Vector3 start, int pad, int column)> crates=new List<(Transform,Vector3,int,int)>();
        readonly string[] temperance={"arrests","booze","cup","cyclone","draft","dry","hooch","juice","root"};
        int lineIndex;
        float lastCall;
        static Vector3 Point(SimPose p)=>new Vector3(p.X,p.Y,p.Z);
        static Vector3 Position(SimKart k)=>new Vector3(k.X,k.Y,k.Z);
        bool NearPlayer(Vector3 point,float radius)
        {
            foreach(var k in local)if((Position(k)-point).sqrMagnitude<radius*radius)return true;
            return false;
        }
        static Quaternion Rotation(float yaw)=>Quaternion.Euler(0,yaw*Rad,0);
        static readonly Color[] charges={Color.white,new Color(.03f,.76f,1),new Color(1,.37f,.01f),
            new Color(1,.06f,.48f),new Color(1,.9f,.025f)};
        static Transform Parent(GameObject g,Transform parent)
        {
            g.transform.SetParent(parent,false);return g.transform;
        }
        // On Mono the first live tick and first throw otherwise compile
        // dozens of methods on the main thread. Ask for their compiled entry
        // points once, concurrently with loading the first course. No game
        // methods are invoked and no addresses are kept.
        internal static void PrepareRaceCode()
        {
#if ENABLE_MONO && UNITY_STANDALONE && !UNITY_EDITOR
            if(preparing)return;
            preparing=true;
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    Prepare(typeof(SimRace));
                    Prepare(typeof(RaceWorld));
                    Prepare(typeof(PrizeFigure));
                    Prepare(typeof(KartSound));
                    Prepare(typeof(RaceHUD));
                }
                catch(System.Exception e)
                {
                    // The runtime can still compile normally on first use.
                    Debug.LogWarning("Race code warmup skipped. "+e.Message);
                }
            });
#endif
        }

#if ENABLE_MONO && UNITY_STANDALONE && !UNITY_EDITOR
        static bool preparing;
        static void Prepare(System.Type type)
        {
            const System.Reflection.BindingFlags methods=System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
            foreach(var method in type.GetMethods(methods))
                if(!method.ContainsGenericParameters && !method.IsAbstract)
                    method.MethodHandle.GetFunctionPointer();
        }
#endif

        public void Open(SimRace race,SimKart[] players,TrackInfo info,Controls input,KartSound sound,Ghost replay)
        {
            sim=race;local=players;controls=input;audio=sound;ghost=replay;
            int id=sim.Track.Id,n=local.Length,k=sim.Karts.Length;
            scene=Parent(KartArt.Course(id),world.transform);
            breakables=new BreakawayScenery(scene,sim,local,audio);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var bounds=new Bounds(Position(local[0]),Vector3.zero);
            int close=0,tiles=0;
            foreach(var renderer in scene.GetComponentsInChildren<MeshRenderer>())
            {
                tiles++;
                if(renderer.bounds.SqrDistance(Position(local[0]))<400)close++;
                bounds.Encapsulate(renderer.bounds);
            }
            Debug.Log($"Course {id} spans {bounds}, {close} of {tiles} tiles near the start at {Position(local[0])}");
#endif
            props=Parent(new GameObject("Pickups"),world.transform);
            sky=new KartSky(world.transform,id,info.Sky,info.Zenith,info.Sun,info.Night);
            hideouts=new HideoutView(props,sim,local);
            scenery=new CourseScenery(world.transform,sim,scene);
            crossings=new CrossingView(props,sim,id);
            hecklers=new HecklerView(props,sim,audio);
            ghost?.Attach(props);
            glow=new Material(Resources.Load<Shader>("RaceGlow"));
            // Show each player's exit markers through their own tire smoke.
            guidePaint=new Material(glow){renderQueue=3003};
            ellipse=ContactShadow();
            BuildSigns();
            // Satchels, shots and impacts can all disappear between throws.
            // Retain just the race's prize models so the next throw never
            // reopens an archive or uploads its meshes during a live frame.
            if(!sim.Trial)
            {
                audio.PrepareChants(id);
                if(id==1)foreach(var key in temperance)KartSound.PrepareClip("Ported/temperance/"+key);
                foreach(int prize in SimRace.Deck)releasePrizes.Add(KartArt.HoldItem(prize));
                releasePrizes.Add(KartArt.HoldItem(SimRace.Chaser));
                releasePrizes.Add(KartArt.HoldItem(14)); // Mud puddle
            }
            prints=new TirePrints(props,glow);
            PrepareSmoke();
            PrepareItemParticles();
            vehicles=new GameObject[k];shadow=new GameObject[k];heldId=new int[k];
            bodies=new KartArtInstance[k];chassis=new GameObject[k];runners=new GameObject[k];onFoot=new bool[k];onDirt=new bool[k];
            runnerRigs=new KartArtInstance[k];
            parked=new GameObject[k];displayed=new int[k];leftBehind=new SimParked[k];
            dismount=new float[k];exitPoint=new Vector3[k];
            lastEncore=new float[n];nextRattle=new float[n];prevBump=new float[n];cameraReach=new float[n];
            bursts=new Burst[k];
            sparks=new ParticleSystem[k];trails=new TrailRenderer[k][];
            for(int i=0;i<k;i++)
            {
                var seat=sim.Karts[i];
                localSlot[i]=Array.IndexOf(local,seat);
                var kart=vehicles[i]=new GameObject("Racer "+seat.Id);Parent(kart,world.transform);
                chassis[i]=KartArt.BuildVehicle(seat.Id,seat.Vehicle,lightModels);
                displayed[i]=seat.Chassis;
                Parent(chassis[i],kart.transform);
                bodies[i]=chassis[i].GetComponent<KartArtInstance>();
                bodies[i].Fit(seat.Vehicle,seat.Setup);
                heldId[i]=-1;
                shadow[i]=new GameObject("Tyre shadow");
                Parent(shadow[i],world.transform);
                shadow[i].AddComponent<MeshFilter>().sharedMesh=ellipse;
                shadow[i].AddComponent<MeshRenderer>().sharedMaterial=glow;
                trails[i]=new TrailRenderer[2];
                for(int j=0;j<2;j++)
                {
                    var socket=Parent(new GameObject("Exhaust"),kart.transform);
                    socket.localPosition=new Vector3(j==0?-.91f:.91f,.38f,-1.12f);
                    var trail=trails[i][j]=socket.gameObject.AddComponent<TrailRenderer>();
                    trail.sharedMaterial=glow;trail.time=.14f;trail.emitting=false;
                    trail.widthMultiplier=.16f;trail.endColor=new Color(.06f,.74f,1,0);
                    trail.minVertexDistance=.14f;
                }
                sparks[i]=Particles(kart.transform,false);
                bursts[i]=new Burst();
            }
            cameras=new Camera[n];direction=new float[n];surge=new float[n];rise=new float[n];
            prevHit=new float[n];prevBoost=new float[n];prevLevel=new int[n];prevCoins=new int[n];
            prevJump=new int[n];prevChain=new int[n];launched=new bool[n];
            for(int i=0;i<n;i++)
            {
                cameras[i]=Parent(new GameObject("P"+(i+1)+" • Chase"),world.transform).gameObject.AddComponent<Camera>();
                cameraReach[i]=1;
                cameras[i].nearClipPlane=.12f;cameras[i].depth=i;
                cameras[i].clearFlags=CameraClearFlags.Skybox;
                const int layers=15<<27;
                cameras[i].cullingMask=(cameras[i].cullingMask&~layers)|(1<<(27+i));
                guides[i]=new LineGuide(props,guidePaint,27+i);
                cameras[i].allowHDR=false;direction[i]=local[i].RoadYaw*Rad;
            }
            coins=new GameObject[sim.Coins.Length];
            for(int i=0;i<coins.Length;i++)
            {
                var c=sim.Coins[i];coins[i]=KartArt.Item(15);
                var t=Parent(coins[i],props);t.position=new Vector3(c.X,c.Y,c.Z);
            }
            if(!sim.Trial)for(int i=0;i<sim.Track.Pads.Length;i++)
            {
                var pad=sim.Track.Pads[i];
                if(pad.Type!=0)continue;
                for(int x=-4;x<=4;x+=4)
                {
                    var t=Parent(KartArt.Crate(),props);var pos=Point(sim.Sample(pad.D,x))+Vector3.up*1.36f;
                    t.position=pos;crates.Add((t,pos,i,x/4+1));
                }
            }
        }

        internal static Mesh ContactShadow()
        {
            const int n=24;
            var vertices=new Vector3[n+1];var colors=new Color[n+1];var tri=new int[n*3];
            colors[0]=new Color(.02f,.01f,.07f,.8f);
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n;
                vertices[i+1]=new Vector3(Mathf.Sin(a)*1.93f,0,Mathf.Cos(a)*2.42f);
                colors[i+1]=new Color(.03f,.02f,.11f,0);
                tri[i*3+1]=i+1;tri[i*3+2]=(i+1)%n+1;
            }
            return new Mesh {vertices=vertices,colors=colors,triangles=tri};
        }
        ParticleSystem Particles(Transform root,bool confetti)
        {
            var t=Parent(new GameObject(confetti?"Confetti":"Wheel sparks"),root);
            t.localPosition=new Vector3(0,.3f,-1.16f);
            var p=t.gameObject.AddComponent<ParticleSystem>();p.Stop();
            var main=p.main;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=confetti?2.4f:.21f;main.startSpeed=confetti?1.2f:4;
            main.startSize=confetti?.175f:.095f;main.gravityModifier=confetti?.34f:1.35f;
            main.maxParticles=confetti?440:148;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=confetti?new Vector3(20,3,25):new Vector3(1.9f,.09f,.2f);
            var emission=p.emission;emission.enabled=confetti;emission.rateOverTime=145;
            var mat=p.GetComponent<ParticleSystemRenderer>();mat.sharedMaterial=glow;
            mat.renderMode=ParticleSystemRenderMode.Stretch;mat.velocityScale=confetti?.036f:.045f;
            mat.lengthScale=confetti?1.3f:1;
            if(confetti)main.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.2f,.04f),new Color(.13f,.95f,1));
            p.Play();return p;
        }

        void Pop(Vector3 origin)
        {
            // A New Glenn wreck alone launches six bursts. All share one
            // world-space pool and fade curve, including any chain reaction.
            if(!blastParticles)
            {
                var p=blastParticles=Particles(world.transform,false);
                p.name="Blast sparks";
                p.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.Billboard;
                var shape=p.shape;shape.enabled=false;
                var main=p.main;main.maxParticles=4096;main.gravityModifier=0;
                var fade=p.colorOverLifetime;fade.enabled=true;
                var gradient=new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.9f,.48f),new GradientAlphaKey(0,1)});
                fade.color=gradient;
            }
            var center=origin+Vector3.up*1.65f;
            for(int j=0;j<100;j++)
            {
                bool smoke=j>=85,core=j<23;
                float spin=j*2.39996f,dy=1-2*((j*29)%100)/99f;
                float flat=Mathf.Sqrt(Mathf.Max(0,1-dy*dy));
                Vector3 v=new Vector3(Mathf.Cos(spin)*flat,dy,Mathf.Sin(spin)*flat);
                blastParticles.Emit(new ParticleSystem.EmitParams{
                    position=center,
                    velocity=smoke?v*2+Vector3.up*3:v*(core?6:9+j%9)+Vector3.up*3,
                    startSize=smoke?1.15f:core?.93f:.10f+(j%3)*.05f,
                    startLifetime=smoke?1.22f:core?.26f:.51f+j%7*.055f,
                    rotation=spin*Rad,angularVelocity=163,
                    startColor=smoke?new Color(.17f,.11f,.16f,.54f):core?new Color(1,.94f,.46f):new Color(1,.26f+j%4*.15f,.04f)
                },1);
            }
        }
        void ChangeRide(int i,SimKart k)
        {
            // Driver/seat identity stays fixed. Rebuild just the changed model,
            // and give parked vehicles their own empty seats and contact shadows.
            if(displayed[i]!=k.Chassis && !k.Running)
            {
                chassis[i].SetActive(false);Object.Destroy(chassis[i]);
                displayed[i]=k.Chassis;
                chassis[i]=KartArt.BuildVehicle(k.Id,k.Vehicle,lightModels);
                Parent(chassis[i],vehicles[i].transform);
                bodies[i]=chassis[i].GetComponent<KartArtInstance>();
                bodies[i].Fit(k.Vehicle,k.Setup);
                lastHull[i]=-1;
                foreach(var trail in trails[i])trail.Clear();
            }
            var p=k.Parked;
            if(p==leftBehind[i])return;
            if(parked[i]){parked[i].SetActive(false);Object.Destroy(parked[i]);}
            leftBehind[i]=p;
            if(p==null)return;
            parked[i]=KartArt.BuildVehicle(-1,p.Vehicle,lightModels);
            parked[i].GetComponent<KartArtInstance>().Fit(p.Vehicle,k.Setup);
            lastHull[i]=-1;
            var car=Parent(parked[i],world.transform);
            car.SetPositionAndRotation(new Vector3(p.X,p.Y,p.Z),Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,p.Roll*Rad));
            var contact=Parent(new GameObject("Parked shadow"),car);
            contact.localPosition=Vector3.up*.092f;
            contact.gameObject.AddComponent<MeshFilter>().sharedMesh=ellipse;
            contact.gameObject.AddComponent<MeshRenderer>().sharedMaterial=glow;
        }
        void Dress(int i,SimKart k,Vector3 pos,float dt,float fraction)
        {
            ChangeRide(i,k);
            if(k.Running!=onFoot[i])
            {
                onFoot[i]=k.Running;
                if(k.Walking)
                {
                    dismount[i]=k.GridStart?-100:sim.Time;
                    var p=k.Parked;
                    exitPoint[i]=sim.Time-k.HijackedAt<.5f?pos:new Vector3(p.X,p.Y,p.Z);
                }
                chassis[i].SetActive(!k.Running);
                if(k.Running&&!runners[i])
                {
                    runners[i]=KartArt.BuildRunner(k.Id,lightModels);
                    Parent(runners[i],vehicles[i].transform);
                    runnerRigs[i]=runners[i].GetComponent<KartArtInstance>();
                }
                runners[i].SetActive(k.Running);
                shadow[i].transform.localScale=k.Running?Vector3.one*.48f:Vector3.one;
                foreach(var trail in trails[i])trail.Clear();
                bool boom=!k.Walking && k.ExplodedAt>k.StolenAt && sim.Time-k.ExplodedAt<1;
                if(k.Running&&boom)
                {
                    bool glenn=k.Vehicle==SimRace.NewGlenn;
                    foreach(var pulse in sim.Pulses)if(pulse.Type<0 && pulse.Seat==i)pos=Point(pulse.At)-Vector3.up;
                    Pop(pos);
                    if(glenn)for(int j=0;j<5;j++)
                        Pop(pos+Rotation(j*1.257f)*new Vector3(0,j%2==0?2:0,3.2f));
                }
                for(int seat=0;seat<local.Length;seat++)
                {
                    if(local[seat]!=k||k.GridStart)continue;
                    if(k.Walking&&k.ReturnAt<0&&sim.Time-k.TossedAt>=SimRace.TossDuration){audio.JumpTone(0);controls.Rumble(seat,.28f,.12f);}
                    else if(k.Running){audio.Impact(boom);controls.Rumble(seat,.94f,.45f);}
                    else audio.Tone(6);
                }
            }
            bool rough=k.Offroad&&!k.Running&&k.Speed>2 && k.Air<=0;
            if(!k.Running)bodies[i].Suspend(k,sim.Time,dt,rough);
            onDirt[i]=rough;
            if(rough&&dt>0)
            {
                var spray=sparks[i];
                var turn=Rotation(k.Heading);
                for(int j=0;j<Mathf.Min(6,1+dt*k.Speed*2);j++)
                {
                    float q=sim.Time*39+j*2.72f;
                    float swing=Mathf.Sin(q);
                    Vector3 back=turn*new Vector3(swing*1.3f,2+Mathf.Cos(q)*1.2f,-3.6f);
                    spray.Emit(new ParticleSystem.EmitParams{
                        velocity=back,startSize=.15f+.08f*swing,startLifetime=.38f,
                        startColor=new Color(.77f,.51f,.31f,.66f),applyShapeToPosition=true
                    },1);
                }
            }
            if(k.Running)
            {
                if(k.Down)
                {
                    runnerRigs[i].Crawl(k.Turn,k.Travel,
                        Mathf.Clamp01(k.Speed/SimRace.CrawlSpeed),sim.Time);
                    return;
                }
                if(k.Rolling||k.Sliding)dismount[i]=-100;
                float arc=k.Walking&&sim.Time-k.TossedAt>=SimRace.TossDuration?Mathf.Clamp01((sim.Time-dismount[i])/.36f):1;
                if(arc<1)
                {
                    Vector3 airborne=Vector3.Lerp(exitPoint[i],pos,arc)+Vector3.up*((1-arc)*.74f+4.4f*arc*(1-arc));
                    vehicles[i].transform.position=airborne;
                }
                runnerRigs[i].RunPose(k,sim.Tick-k.MoveTick+fraction,k.Finished>=0?1:1-arc);
            }
            else bodies[i].Pose(Mathf.Clamp(k.ReverseEntry&&!k.Catching?-k.Turn:k.Turn,-1,1),
                k.Travel*118,k.Finished>=0?1:k.Chain>0?.72f:0,1);
        }

        // Both pipes share one state. Avoid repeatedly submitting unchanged
        // gradients and widths to Unity, especially during ordinary driving.
        void DrawExhaust(int i,SimKart k,float t,float dt,bool spinning)
        {
            ref var prev=ref exhaust[i];
            bool hot=t>=0&&k.Boost>t,shield=t>=0&&k.Shield>t;
            int tier=Mathf.Max(k.JumpLevel,k.Chain);
            bool active=hot||shield||k.Rail||k.Level>0||tier>0;
            if(!active && !prev.active && !spinning && !prev.spinning)return;
            Color tint=k.Rail?Color.Lerp(Color.cyan,charges[4],k.Grind):shield?Color.HSVToRGB(Mathf.Repeat(t*2,1),.93f,1):k.Level>0?charges[k.Level]:new Color(1,.63f,.03f);
            if(tier>0&&!shield)tint=charges[tier==1?1:tier+1];
            if(spinning&&!shield)tint=Color.Lerp(charges[1],charges[4],k.Burnout?k.BurnCharge:Mathf.Clamp01(k.EntryAngle/120));
            float lifetime=k.Rail?.18f+.18f*k.Grind:k.Chain>0?.235f:.14f;
            float width=k.Chain>0?.25f:.16f;
            bool recolor=!tint.Equals(prev.tint);
            foreach(var trail in trails[i])
            {
                if(active!=prev.active)trail.emitting=active;
                if(lifetime!=prev.time)trail.time=lifetime;
                if(width!=prev.width)trail.widthMultiplier=width;
                if(recolor)trail.startColor=tint;
            }
            if(recolor)
            {
                var start=sparks[i].main;start.startColor=tint;
            }
            if(dt>0 && (active || spinning))
                sparks[i].Emit(Mathf.Clamp(Mathf.RoundToInt(dt*(60+20*k.Level+(k.Rail?115*k.Grind:0))),1,6));
            prev=new Exhaust{active=active,spinning=spinning,time=lifetime,width=width,tint=tint};
        }
        // Snapshot the last physics step only. Rendering never changes the
        // simulation, and every split camera uses its own kart's shown pose.
        readonly Vector3[] prior = new Vector3[6], shown = new Vector3[6];
        readonly Quaternion[] priorRotation = new Quaternion[6];
        public void CapturePose()
        {
            foreach(var k in sim.Karts)
            {
                prior[k.Seat]=Position(k);
                priorRotation[k.Seat]=BodyPose(k);
            }
        }
        internal static Quaternion BodyPose(SimKart k)
        {
            // Rotate around the normal of a banked road during a spin.
            // The slope stays in road space even as the nose swings around.
            if((k.Burnout||k.ReverseEntry)&&!k.Exploring)
                return Quaternion.Euler(k.Pitch*Rad,k.RoadYaw*Rad,k.RoadRoll*Rad)*Rotation(k.Yaw-k.RoadYaw);
            return Quaternion.Euler(k.Pitch*Rad,k.Yaw*Rad,k.Roll*Rad);
        }
        public void Render(float dt,float fraction=1)
        {
            ArrangeViews(local.Length);
            ItemClock();
            float t=sim.Time;
            for(int i=0;i<vehicles.Length;i++)
            {
                var k=sim.Karts[i];var vehicle=vehicles[i];var pos=Position(k);
                var attitude=BodyPose(k);
                if(sim.Tick>0 && (pos-prior[i]).sqrMagnitude<16 && k.Running==onFoot[i])
                {
                    pos=Vector3.Lerp(prior[i],pos,fraction);
                    attitude=Quaternion.Slerp(priorRotation[i],attitude,fraction);
                }
                shown[i]=pos;
                // Spin around the centre of the body so a flip never swings the driver
                // through the road. Fade the offset as the wheels touch down.
                if(k.Chain>0)
                {
                    var pivot=Vector3.up*(1.06f*Mathf.Clamp01(k.Height*2));
                    pos+=pivot-attitude*pivot;
                }
                vehicle.transform.SetPositionAndRotation(pos,attitude);
                pos=shown[i];
                var ground=Quaternion.Euler(k.Exploring?k.Pitch*Rad:-Mathf.Atan(sim.Sample(k.Distance,k.Lane,k.Cut).Grade)*Rad,
                    k.RoadYaw*Rad,k.RoadRoll*Rad);
                bool spinning=k.Burnout||k.ReverseEntry;
                shadow[i].transform.SetPositionAndRotation(pos+Vector3.up*(.094f-k.Height),spinning?attitude:ground);
                Dress(i,k,pos,dt,fraction);
                DrawWear(i,k);
                var axle=bodies[i].RearAxle;
                var footprints=spinning?attitude:ground*Rotation(k.Yaw-k.RoadYaw);
                SmokeTires(k,pos,footprints,axle,dt);
                prints.Trace(k,pos,footprints,axle,t,wakes[i].pressure);
                if(!k.Running && k.ChristPose>0)bodies[i].ChristAir(k.ChristPose);
                DrawExhaust(i,k,t,dt,spinning);
                CarryPrize(k,i,pos);
            }
            // Only animate pickups within the union of the local views.
            // Availability and collection still advance on the race clock.
            float detail=RaceGraphics.Fast?170:242;
            for(int i=0;i<coins.Length;i++)
            {
                var coin=sim.Coins[i];
                if(NearPlayer(new Vector3(coin.X,coin.Y,coin.Z),detail))DrawCoin(i,t);
            }
            foreach(var p in crates)
            {
                bool active=sim.CrateAvailable(p.pad,p.column);
                if(p.t.gameObject.activeSelf!=active)
                {
                    if(!active)
                    {
                        Scatter(p.start,Aqua,36,1.17f);
                    }
                    p.t.gameObject.SetActive(active);
                }
                if(!active || !NearPlayer(p.start,detail))continue;
                float d=sim.Track.Pads[p.pad].D;
                Twinkle(p.start,Aqua,1.18f,d+p.column);
                float age=sim.CrateAge(p.pad,p.column)*SimRace.Dt;
                float pop=Mathf.Clamp01(age*3.6f);
                p.t.localScale=Vector3.one*(.24f+.76f*pop+.4f*Mathf.Sin(pop*Mathf.PI));
                p.t.localPosition=p.start+Vector3.up*(.13f*Mathf.Sin(t*3+d));
                p.t.localRotation=Quaternion.Euler(8,t*55+d,6);
            }
            AnimateSigns(t);
            prints.Draw(t);
            DrawWaves();
            DrawStunts();
            DrawTools();
            DrawItems();
            breakables.Draw();
            scenery.Draw(local,t);
            crossings.Draw(sim,local);hecklers.Draw(sim,local);ghost?.Draw(t);
            for(int i=0;i<local.Length;i++)
            {
                var k=local[i];Follow(i,k,dt);
                int pickups=sim.Trial?k.Coins:k.CollectedCoins;
                guides[i].Draw(sim,k,controls.Rear[i],shown[k.Seat],direction[i]);
                if(t>=0)
                {
                    if(k.Message=="Encore!"&&k.MessageUntil>lastEncore[i])
                    {audio.Encore();lastEncore[i]=k.MessageUntil;}
                    if(onDirt[k.Seat]&&t>=nextRattle[i]&&k.Hit<=t)
                    {controls.Rumble(i,.14f,.064f);nextRattle[i]=t+.17f;}
                    if((k.Burnout||k.ReverseEntry)&&t>=nextRattle[i]&&k.Hit<=t)
                    {controls.Rumble(i,.17f+.19f*k.BurnCharge,.072f);nextRattle[i]=t+.115f;}
                    if(k.DonutCount>previousDonuts[i])
                    {controls.Rumble(i,.63f,.15f);audio.JumpTone(Mathf.Min(k.DonutCount,3));}
                    previousDonuts[i]=k.DonutCount;
                    if(k.BumpedAt>prevBump[i])
                    {
                        prevBump[i]=k.BumpedAt;
                        controls.Rumble(i,.22f+.58f*k.BumpForce,.12f);
                        audio.Breakaway(true,.24f+.43f*k.BumpForce);
                    }
                    if(k.Hit>prevHit[i])
                    {
                        controls.Rumble(i,.93f,.31f);
                        if(k.Message=="Wrench!")audio.Clang();else audio.Tone(0);
                    }
                    if(k.Level>prevLevel[i]){controls.Rumble(i,.36f,.08f);audio.Tone(3+k.Level);}
                    if(k.JumpLevel>prevJump[i])
                    {controls.Rumble(i,.13f+k.JumpLevel*.1f,.065f);audio.JumpTone(k.JumpLevel);}
                    if(k.JumpLevel>0&&k.Air>0&&!launched[i])
                    {controls.Rumble(i,.48f,.11f);audio.JumpTone(0);}
                    if(k.Chain>prevChain[i])
                    {controls.Rumble(i,.21f+.1f*k.Chain,.07f);audio.JumpTone(k.Chain);}
                    if(k.Boost>t&&prevBoost[i]<=t&&k.Air<=0)
                    {controls.Rumble(i,.52f,.19f);audio.Tone(6);}
                    if(pickups>prevCoins[i])audio.Tone(7);
                }
                prevHit[i]=k.Hit;prevBoost[i]=k.Boost;prevLevel[i]=k.Level;prevCoins[i]=pickups;
                prevJump[i]=k.JumpLevel;prevChain[i]=k.Chain;launched[i]=k.Air>0;
            }
            if(sim.Track.Id==1&&t>=lastCall)foreach(var a in sim.Actors)
            {
                if(a.Startled||a.Type!=1||t-a.ThrowTime>.55f)continue;
                foreach(var k in local)if(Mathf.Abs(k.X-a.X)+Mathf.Abs(k.Z-a.Z)<75 &&
                   audio.Voice("Ported/temperance/"+temperance[lineIndex%9])){lineIndex++;lastCall=t+30;}
            }
            if((sim.Track.Id==8||sim.Track.Id==0)&&t>=lastCall)foreach(var a in sim.Actors)
            {
                if(a.Startled||(a.Type!=SimActor.Picket&&a.Type!=0)||!a.Active||a.Pose>4.6f)continue;
                foreach(var k in local)
                {
                    float gap=sim.Wrap(a.Distance-k.Distance);
                    if(k.Exploring || k.Cut>=0 || gap>62 || k.Finished>=0)continue;
                    if(audio.Chant(a.Type==0))lastCall=t+(a.Type==0?17:8);
                    break;
                }
            }
            int alarm=-1;
            foreach(var a in sim.Actors)
                if(a.Type==SimActor.Thief&&a.Phase==GrabPhase.Approach&&a.TargetSeat>=0&&
                    localSlot[a.TargetSeat]>=0)
                    alarm=a.TargetSeat;
            if(alarm!=-1&&alarm!=lastAlarm)audio.Tone(2);
            lastAlarm=alarm;
            // Cull transient trails against the current camera after Follow.
            DrawPrizeEffects();
            hideouts.Draw(cameras);
            float scrub=0;
            foreach(var driver in local)
                if(!driver.Offroad) scrub=Mathf.Max(scrub,wakes[driver.Seat].pressure);
            audio.Engines(local,t,scrub);
            RecordStats(dt);
        }

        void DrawItems()
        {
            expired.Clear();
            foreach(var pair in projectiles)if(!sim.Items.Contains(pair.Key))
            {Object.Destroy(pair.Value.root.gameObject);expired.Add(pair.Key);}
            foreach(var item in expired)projectiles.Remove(item);
            foreach(var item in sim.Items)
            {
                if(!projectiles.TryGetValue(item,out var body))
                {
                    var model=item.Type==SimItem.Wrench?crossings.Wrench(props).gameObject:
                        item.Type==13?hecklers.Beer(props):KartArt.Item(item.Type==1?14:item.Type==14?6:item.Type);
                    model.transform.position=new Vector3(item.X,item.Y,item.Z);
                    body=new PrizeFigure(this,model,item.Type,false);
                    projectiles.Add(item,body);
                }
                body.Fly(this,item);
                ItemWake(item,body.root.position);
            }
        }

        // Pull in immediately when backing against a building, then let
        // the boom out gently. Each split pane has its own obstruction.
        Vector3 CameraEye(int i,Vector3 focus,Vector3 eye,float dt)
        {
            var start=new SimPose {X=focus.x,Y=focus.y,Z=focus.z};
            var end=new SimPose {X=eye.x,Y=eye.y,Z=eye.z};
            float limit=sim.CameraFraction(start,end);
            cameraReach[i]=dt==0?limit:Mathf.Min(limit,Mathf.Lerp(cameraReach[i],1,1-Mathf.Exp(-dt*5)));
            return Vector3.Lerp(focus,eye,cameraReach[i]);
        }

        readonly float[] shoulder = new float[4];
        readonly float[] footBoom = { 1, 1, 1, 1 };

        // Scale the whole offset about the driver so a closer view keeps
        // the same shoulder framing. Zoom and the sniper scope stay separate.
        void FollowDistance(int i,float dt)
        {
            var view=controls.FootDistance[i];
            float target=view==FootView.Far?1.45f:view==FootView.Close?.65f:1;
            footBoom[i]=dt<=0?target:Mathf.MoveTowards(footBoom[i],target,dt*3);
        }

        void Follow(int i,SimKart k,float dt)
        {
            var camera=cameras[i];
            if(k.Running)FollowDistance(i,dt);
            UpdateSight(i,k);
            float speed=Mathf.Clamp01(k.Speed/81);
            float facing=Mathf.LerpAngle(k.RoadYaw*Rad,k.Motion*Rad,.72f);
            facing=Mathf.LerpAngle(facing,k.Heading*Rad,.21f);
            if(k.Running||k.Exploring)facing=k.Heading*Rad;
            else if(k.OnRoad && k.Cut<0 && !k.Reversing && !controls.Rear[i])
            {
                // Aim a little into the approaching corner before turn-in.
                float ahead=sim.Sample(k.Distance+8+.34f*k.GroundSpeed).Yaw*Rad;
                facing+=Mathf.Clamp(Mathf.DeltaAngle(k.RoadYaw*Rad,ahead)*.23f,-8,8)*speed;
            }
            // Keep the road in view as the car rotates. Follow travel during
            // an entry, and pull up into a fixed view of a full donut.
            if(k.ReverseEntry)facing=k.Motion*Rad;
            if(k.Burnout)facing=direction[i];
            spinView[i]=Mathf.Lerp(spinView[i],k.Burnout?1:0,1-Mathf.Exp(-dt*6));
            direction[i]=dt==0?facing:Mathf.LerpAngle(direction[i],facing,1-Mathf.Exp(-dt*12));
            surge[i]=Mathf.Lerp(surge[i],sim.Time>=0 && k.Boost>sim.Time?1:0,1-Mathf.Exp(-dt*10));
            rise[i]=Mathf.Lerp(rise[i],k.Height,1-Mathf.Exp(-dt*14));
            float sign=controls.Rear[i]?-1:1;
            var rotation=Quaternion.Euler(0,direction[i],0);
            var f=rotation*Vector3.forward;var right=rotation*Vector3.right;
            float zoom=controls.Zoom[i]==0?0:controls.Zoom[i]==1?2.7f:-1.34f;
            if(k.Running && !k.Down && k.Find>=0 && sign>0)
            {
                // Follow the actual aiming frame. Keeping this independent
                // of travel makes side steps and backwards movement stable.
                direction[i]=k.Heading*Rad;
                var aim=Quaternion.Euler(-k.AimPitch*Rad,direction[i],0);
                var sight=shown[k.Seat]+Vector3.up*1.6f;
                bool sniper=k.Find==SimRace.Sniper;
                bool scope=sniper && controls.Zoom[i]==2;
                // Only the camera crosses shoulders. Keep the aim ray and
                // simulation unchanged, including in split-screen and online.
                float side=controls.LeftShoulder[i]?-1:1;
                shoulder[i]=dt<=0?side:Mathf.MoveTowards(shoulder[i],side,dt*12);
                var offset=aim*new Vector3(3.04f*shoulder[i],2.63f,-8.95f-.8f*zoom-(camera.aspect<1?1.1f:0))*footBoom[i];
                offset.y=Mathf.Max(offset.y,-.61f);
                camera.transform.position=CameraEye(i,sight,sight+offset,dt);
                camera.transform.LookAt(sight+aim*Vector3.forward*(sniper?230:65));
                camera.fieldOfView=scope?(camera.aspect<1?22:16):(camera.aspect<1?69:61);
                KickCamera(camera,k,scope);
                return;
            }
            // Preserve headroom in the high New Shepard and combine seats,
            // even when a wall shortens the boom or a jump rises quickly.
            float tall=k.Running?0:Mathf.Max(0,bodies[k.Seat].Seat.localPosition.y-1.72f);
            float back=(k.Down?8.1f:k.Running?10.85f:8.45f+tall)+zoom+(camera.aspect<1?1.2f:0)+surge[i]*.38f;
            back+=1.72f*spinView[i];
            float slope=k.Running?0:k.Exploring?sim.TerrainPose(k.X,k.Z,k.Heading).Grade:sim.Sample(k.Distance,k.Lane,k.Cut).Grade;
            float kick=sim.Time-k.Landed;
            float bob=kick>0&&kick<.38f?.21f*Mathf.Sin(kick*19)*Mathf.Exp(-kick*8):0;
            Vector3 pos=shown[k.Seat]+Vector3.up*Mathf.Max(k.Running?-3:-.45f,rise[i]*.8f-k.Height);
            if(k.Down)pos-=Vector3.up*.73f;
            else if(k.Running)
            {
                // Leave the middle of the doorway and the kart ahead in view.
                float stride=k.Walking?Mathf.Clamp01((sim.Time-dismount[k.Seat])/.36f):1;
                pos+=right*(1.27f*stride)+Vector3.up*(.45f*stride);
            }
            camera.transform.position=pos-f*(back*sign)+Vector3.up*((k.Down?4.68f:k.Running?6.16f:5.35f+tall*1.55f)-speed*.37f+.35f*zoom-slope*sign*back-bob)
                -right*(k.Turn*.55f);
            camera.transform.position+=Vector3.up*(3.25f*spinView[i]);
            // Pull the unarmed camera toward the same anchor used by the
            // obstruction test. Keep rear and driving views at their own range.
            var anchor=shown[k.Seat]+Vector3.up*(k.Down?.95f:k.Running?1.84f:3.45f+tall+1.85f*k.ChristPose);
            if(k.Running && sign>0 && footBoom[i]!=1)
                camera.transform.position=Vector3.LerpUnclamped(anchor,camera.transform.position,footBoom[i]);
            float look=6-5*spinView[i];
            float skyline=sim.Track.Id>=15 && !k.Running && sign>0 ? .84f*(1-spinView[i]) : 0;
            camera.transform.LookAt(pos+f*(sign*look)+Vector3.up*(.92f+skyline+slope*sign*look)-right*(k.Running||k.Exploring?0:k.Lane*.13f));
            camera.transform.Rotate(0,0,-k.Turn*.95f-k.DriftYaw*3.4f);
            float impact=Mathf.Clamp01(1-(sim.Time-k.ExplodedAt)*1.65f);
            float bump=k.BumpForce*Mathf.Clamp01(1-(sim.Time-k.BumpedAt)*4.1f);
            float vibration=impact*.18f+.16f*bump;
            camera.transform.position+=right*(Mathf.Sin(sim.Time*41)*vibration)+Vector3.up*(Mathf.Sin(sim.Time*54)*vibration);
            camera.fieldOfView=(k.Running?64:camera.aspect<1?74:67)+speed*5+surge[i]*6+impact*8;
            StuntCamera(k,camera,f,right,sign);
            // A fully obstructed view must end above the driver, never inside the head.
            camera.transform.position=CameraEye(i,anchor,camera.transform.position,dt);
        }

        public void Finish()
        {
            props.gameObject.SetActive(false);
            foreach(var s in sparks)s.Stop();
            for(int i=0;i<sim.Karts.Length;i++)
            {
                if(!sim.Karts[i].Running)continue;
                vehicles[i].SetActive(false);
                shadow[i].gameObject.SetActive(false);
            }
            foreach(var pair in trails)foreach(var t in pair)t.emitting=false;
            for(int i=1;i<cameras.Length;i++)cameras[i].enabled=false;
            cameras[0].fieldOfView=55;
            victory=Particles(world.transform,true);
            Parade(0);
        }
        public void Parade(float age)
        {
            ArrangeViews(1);
            float d=21+age*24;
            for(int j=0;j<sim.Order.Length;j++)
            {
                int i=sim.Order[j];var v=vehicles[i];
                if(sim.Karts[i].Running)continue;
                float x=j==0?0:(j%2==1?-3.15f:3.15f);
                var p=sim.Sample(d-((j+1)/2)*4.64f,x+.24f*Mathf.Sin(age*2+j));
                var rot=Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,0);
                v.transform.SetPositionAndRotation(Point(p),rot);
                shadow[i].transform.SetPositionAndRotation(Point(p)+Vector3.up*.1f,rot);
                KartArt.Pose(chassis[i],.1f*Mathf.Sin(age*3+j),age*2600,j==0?1:.33f);
            }
            var lead=sim.Sample(d);var here=Point(lead);
            var camera=cameras[0];
            camera.transform.position=here+Rotation(lead.Yaw)*new Vector3(Mathf.Sin(age)*2.6f,4.18f,7.8f);
            camera.transform.LookAt(here+Vector3.up*1.4f-Rotation(lead.Yaw)*Vector3.forward*2);
            victory.transform.position=here+Vector3.up*7.2f;
        }
        public void Dispose()
        {
            ConfigureWorkers(0);
            foreach(var release in releasePrizes)release();
            releasePrizes.Clear();
            ReleasePanels();
            breakables?.Dispose();
            hideouts?.Dispose();scenery?.Dispose();crossings?.Dispose();hecklers?.Dispose();ghost?.Dispose();sky?.Dispose();
            // Unity can destroy the world before the game controller on application exit.
            if(world){world.SetActive(false);Object.Destroy(world);}
            foreach(var line in guides)line?.Dispose();
            prints?.Dispose();
            DisposeTools();
            if(glintPaint)Object.Destroy(glintPaint);
            if(chipPaint)Object.Destroy(chipPaint);
            if(prizeMesh)Object.Destroy(prizeMesh);
            if(smokePaint)Object.Destroy(smokePaint);
            if(plume)Object.Destroy(plume);
            if(signs!=null)foreach(var sign in signs)Object.Destroy(sign);
            if(guidePaint)Object.Destroy(guidePaint);
            if(glow)Object.Destroy(glow);if(ellipse)Object.Destroy(ellipse);
        }
    }
}
