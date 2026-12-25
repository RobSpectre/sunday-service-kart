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
        // A pause-menu tier change takes effect next time a race loads.
        SimRace sim;
        SimKart[] local;
        readonly int[] localSlot=new int[SimRace.GridSize];
        Controls controls;
        KartSound audio;
        Transform scene, props;
        GameObject[] vehicles, coins, shadow;
        // Racers, buddies and cameras stay with the player. Only bodies and
        // parking spots are indexed by physical kart, even for identical cars.
        KartArtInstance[] bodies, riders;
        BuddyView[] companions;
        bool[] onDirt;
        float[] nextRattle, prevBump, cameraReach;
        KartSky sky;
        CourseScenery scenery;
        BreakawayScenery breakables;
        Camera[] cameras;
        internal Camera View(int seat)=>cameras[seat];
        float[] direction,surge,rise,prevBoost;
        int[] prevLevel,prevCoins,prevJump,prevChain;
        bool[] launched;
        Material glow,guidePaint;
        Mesh ellipse;
        TrailRenderer[][] trails;
        struct Exhaust
        {
            public bool active;
            public float time, width;
            public Color tint;
        }
        readonly Exhaust[] exhaust=new Exhaust[SimRace.GridSize];
        ParticleSystem[] sparks;
        ParticleSystem victory;
        readonly List<(Transform t, Vector3 start, int pad, int column)> crates=new List<(Transform,Vector3,int,int)>();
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
        // On Mono the first live tick and first paintball otherwise compile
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

        public void Open(SimRace race,SimKart[] players,Roster roster,Controls input,KartSound sound,int[] buddies=null,bool crowned=false)
        {
            sim=race;local=players;controls=input;audio=sound;
            int id=sim.Track.Id,n=local.Length,k=sim.Karts.Length;
            courseCrowned=crowned;
            RaceGraphics.SetViews(n);
            bool lightModels=RaceGraphics.Fast || (RaceGraphics.Auto && n>1);
            var info=roster.Courses[id];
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
            scenery=new CourseScenery(world.transform,sim,scene);
            glow=new Material(Resources.Load<Shader>("RaceGlow"));
            // Show each player's exit markers through their own tire smoke.
            guidePaint=new Material(glow){renderQueue=3003};
            ellipse=ContactShadow();
            zelda=new TrackDog(n,props,ellipse,glow);
            if(id==3 || id==9 || id==10 || id==11 || id==14)
                ada=new TrackDog(n,props,ellipse,glow,true);
            BuildSigns();
            prints=new TirePrints(props,glow);
            PrepareSmoke();
            PrepareItemParticles();
            PreparePaint(roster);
            PrepareStations();
            if(sim.HasPeanuts)toasty=new Toasty(sim,props,ellipse,glow);
            vehicles=new GameObject[k];shadow=new GameObject[k];
            bodies=new KartArtInstance[k];riders=new KartArtInstance[k];onDirt=new bool[k];
            nextRattle=new float[n];prevBump=new float[n];cameraReach=new float[n];
            sparks=new ParticleSystem[k];trails=new TrailRenderer[k][];
            for(int i=0;i<k;i++)
            {
                var seat=sim.Karts[i];
                localSlot[i]=Array.IndexOf(local,seat);
                var kart=vehicles[i]=new GameObject("Racer "+seat.Id);Parent(kart,world.transform);
                var car=KartArt.BuildVehicle(-1,seat.Vehicle,lightModels);
                Parent(car,kart.transform);
                var body=bodies[seat.KartId]=car.GetComponent<KartArtInstance>();
                body.Fit(seat.Vehicle,seat.Setup);
                var runner=KartArt.BuildRunner(seat.Id,lightModels);
                Parent(runner,kart.transform);
                riders[i]=runner.GetComponent<KartArtInstance>();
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
                AssignRide(seat);
            }
            cameras=new Camera[n];direction=new float[n];surge=new float[n];rise=new float[n];
            prevBoost=new float[n];prevLevel=new int[n];prevCoins=new int[n];
            prevJump=new int[n];prevChain=new int[n];launched=new bool[n];
            companions=new BuddyView[n];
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
                if(buddies!=null && i<buddies.Length && buddies[i]>=0)
                    companions[i]=new BuddyView(world.transform,buddies[i],i);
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

        void Dress(int i,SimKart k,float dt)
        {
            if(k.Running)
            {
                onDirt[i]=false;
                Run(i,k,dt);
                return;
            }
            var body=bodies[k.KartId];
            bool rough=k.Offroad&&k.Speed>2 && k.Air<=0;
            body.Suspend(k,sim.Time,dt,rough);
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
            body.Pose(Mathf.Clamp(k.Turn,-1,1),
                k.Travel*118,k.Finished>=0?1:k.Chain>0?.72f:0,1);
        }

        // Both pipes share one state. Avoid repeatedly submitting unchanged
        // gradients and widths to Unity, especially during ordinary driving.
        void DrawExhaust(int i,SimKart k,float t,float dt)
        {
            ref var prev=ref exhaust[i];
            bool hot=t>=0&&k.Boost>t,shield=t>=0&&k.Shield>t;
            int tier=Mathf.Max(k.JumpLevel,k.Chain);
            bool active=hot||shield||k.Rail||k.Level>0||tier>0;
            if(!active && !prev.active)return;
            Color tint=k.Rail?Color.Lerp(Color.cyan,charges[4],k.Grind):shield?Color.HSVToRGB(Mathf.Repeat(t*2,1),.93f,1):k.Level>0?charges[k.Level]:new Color(1,.63f,.03f);
            if(tier>0&&!shield)tint=charges[tier==1?1:tier+1];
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
            if(dt>0 && active)
                sparks[i].Emit(Mathf.Clamp(Mathf.RoundToInt(dt*(60+20*k.Level+(k.Rail?115*k.Grind:0))),1,6));
            prev=new Exhaust{active=active,time=lifetime,width=width,tint=tint};
        }
        // Snapshot the last physics step only. Rendering never changes the
        // simulation, and every split camera uses its own kart's shown pose.
        readonly Vector3[] prior = new Vector3[SimRace.GridSize], shown = new Vector3[SimRace.GridSize];
        readonly Quaternion[] priorRotation = new Quaternion[SimRace.GridSize];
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
            return Quaternion.Euler(k.Pitch*Rad,k.Yaw*Rad,k.Roll*Rad);
        }
        public void Render(float dt,float fraction=1)
        {
            if(RaceGraphics.Auto)resolution.Sample(dt);
            ArrangeViews(local.Length);
            ItemClock();
            float t=sim.Time;
            for(int i=0;i<vehicles.Length;i++)
            {
                var k=sim.Karts[i];var vehicle=vehicles[i];var pos=Position(k);
                var attitude=BodyPose(k);
                bool changed=RideChanged(k);
                if(changed)AssignRide(k);
                if(!changed && sim.Tick>0 && (pos-prior[i]).sqrMagnitude<16)
                {
                    pos=Vector3.Lerp(prior[i],pos,fraction);
                    attitude=Quaternion.Slerp(priorRotation[i],attitude,fraction);
                }
                bool teleport=changed || (shown[i]-pos).sqrMagnitude>225;
                if(k.Running && !teleport)StepRunner(i,k,pos-shown[i],dt);
                shown[i]=pos;
                // Spin around the centre of the body so a flip never swings the driver
                // through the road. Fade the offset as the wheels touch down.
                if(!k.Running && k.Chain>0)
                {
                    var pivot=Vector3.up*(1.06f*Mathf.Clamp01(k.Height*2));
                    pos+=pivot-attitude*pivot;
                }
                vehicle.transform.SetPositionAndRotation(pos,attitude);
                pos=shown[i];
                float grade=k.Exploring?sim.TerrainPose(k.X,k.Z,k.Heading).Grade:sim.Sample(k.Distance,k.Lane,k.Cut).Grade;
                var ground=Quaternion.Euler(-Mathf.Atan(grade)*Rad,
                    k.RoadYaw*Rad,k.RoadRoll*Rad);
                shadow[i].transform.SetPositionAndRotation(pos+Vector3.up*(.094f-k.Height),ground);
                Dress(i,k,dt);
                if(!k.Running)
                {
                    var body=bodies[k.KartId];
                    var axle=body.RearAxle;
                    var footprints=ground*Rotation(k.Yaw-k.RoadYaw);
                    // A prize spin clears the previous tire wake.
                    if(k.Hit>t)wakes[i]=default;
                    else SmokeTires(k,pos,footprints,axle,dt);
                    prints.Trace(k,pos,footprints,axle,t,wakes[i].pressure);
                    if(k.ChristPose>0)body.ChristAir(k.ChristPose);
                }
                EquipPaint(k);
                // On a reset, skip one emission after moving the sockets.
                // Otherwise Unity links the new point to the old street.
                if(teleport)
                {
                    exhaust[i].active=false;
                    foreach(var trail in trails[i]){trail.emitting=false;trail.Clear();}
                }
                else if(!k.Running)DrawExhaust(i,k,t,dt);
                ShowPrizes(k,i,pos);
            }
            // Only animate pickups within the union of the local views.
            // Availability and collection still advance on the race clock.
            float detail=RaceGraphics.Fast?170:242;
            toasty?.Draw(this);
            DrawGunPickups(detail);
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
            DrawStations();
            prints.Draw(t);
            DrawPaint(fraction);
            DrawPrizes();
            breakables.Draw();
            scenery.Draw(local,t);
            for(int i=0;i<local.Length;i++)
            {
                var k=local[i];Follow(i,k,dt);
                zelda.Draw(sim,k,i,cameras[i]);
                ada?.Draw(sim,k,i,cameras[i]);
                companions[i]?.Update(vehicles[k.Seat].transform,k,t,k.Stars,false,cameras[i]);
                int pickups=sim.Trial?k.Coins:k.CollectedCoins;
                guides[i].Draw(sim,k,k.Running || k.Exploring || k.MissedGate || controls.Rear[i]);
                if(t>=0)
                {
                    if(onDirt[k.Seat]&&t>=nextRattle[i]&&k.Hit<=t)
                    {controls.Rumble(i,.14f,.064f);nextRattle[i]=t+.17f;}
                    if(k.BumpedAt>prevBump[i])
                    {
                        prevBump[i]=k.BumpedAt;
                        controls.Rumble(i,.22f+.58f*k.BumpForce,.12f);
                        audio.Breakaway(true,.24f+.43f*k.BumpForce);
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
                prevBoost[i]=k.Boost;prevLevel[i]=k.Level;prevCoins[i]=pickups;
                prevJump[i]=k.JumpLevel;prevChain[i]=k.Chain;launched[i]=k.Air>0;
            }
            DrawPrizeEffects();
            float scrub=0;
            foreach(var driver in local)
                if(!driver.Offroad) scrub=Mathf.Max(scrub,wakes[driver.Seat].pressure);
            audio.Engines(local,t,scrub);
            RecordStats(dt);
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

        void Follow(int i,SimKart k,float dt)
        {
            var camera=cameras[i];
            if(k.Running && k.ManualAim && !k.Flying && !controls.Rear[i])
            {
                direction[i]=k.Heading*Rad;
                var view=Quaternion.Euler(-k.AimPitch*Rad,direction[i],0);
                var focus=shown[k.Seat]+Vector3.up*2.65f;
                float arm=controls.Zoom[i]==1?8:controls.Zoom[i]==2?4.6f:6.2f;
                var eye=focus+view*new Vector3(1.55f,1.35f,-arm);
                eye.y=Mathf.Max(eye.y,shown[k.Seat].y+.7f);
                camera.transform.position=CameraEye(i,focus,eye,dt);
                camera.transform.LookAt(shown[k.Seat]+Vector3.up*1.4f+view*Vector3.forward*28);
                camera.fieldOfView=camera.aspect<1?70:61;
                return;
            }
            float speed=k.Running?0:Mathf.Clamp01(k.Speed/81);
            float facing=Mathf.LerpAngle(k.RoadYaw*Rad,k.Motion*Rad,.72f);
            facing=Mathf.LerpAngle(facing,k.Heading*Rad,.21f);
            if(k.Running)facing=k.Heading*Rad;
            else if(k.OnRoad && k.Cut<0 && !controls.Rear[i])
            {
                // Aim a little into the approaching corner before turn-in.
                float ahead=sim.Sample(k.Distance+8+.34f*k.GroundSpeed).Yaw*Rad;
                facing+=Mathf.Clamp(Mathf.DeltaAngle(k.RoadYaw*Rad,ahead)*.23f,-8,8)*speed;
            }
            direction[i]=dt==0?facing:Mathf.LerpAngle(direction[i],facing,1-Mathf.Exp(-dt*12));
            surge[i]=Mathf.Lerp(surge[i],!k.Running && sim.Time>=0 && k.Boost>sim.Time?1:0,1-Mathf.Exp(-dt*10));
            rise[i]=Mathf.Lerp(rise[i],k.Height,1-Mathf.Exp(-dt*14));
            float sign=controls.Rear[i]?-1:1;
            var rotation=Quaternion.Euler(0,direction[i],0);
            var f=rotation*Vector3.forward;var right=rotation*Vector3.right;
            float zoom=controls.Zoom[i]==0?0:controls.Zoom[i]==1?2.7f:-1.34f;
            // Preserve headroom in the high New Shepard and combine seats,
            // even when a wall shortens the boom or a jump rises quickly.
            float tall=k.Running?.52f:Mathf.Max(0,bodies[k.KartId].Seat.localPosition.y+
                riders[k.Seat].transform.localPosition.y-1.72f);
            float back=(k.Running?10.6f:8.45f+tall)+zoom+(camera.aspect<1?1.2f:0)+surge[i]*.38f;
            float slope=k.Exploring?sim.TerrainPose(k.X,k.Z,k.Heading).Grade:sim.Sample(k.Distance,k.Lane,k.Cut).Grade;
            float kick=sim.Time-k.Landed;
            float bob=kick>0&&kick<.38f?.21f*Mathf.Sin(kick*19)*Mathf.Exp(-kick*8):0;
            Vector3 pos=shown[k.Seat]+Vector3.up*Mathf.Max(-.45f,rise[i]*.8f-k.Height);
            camera.transform.position=pos-f*(back*sign)+Vector3.up*((5.35f+tall*1.55f)-speed*.37f+.35f*zoom-slope*sign*back-bob)
                -right*(k.Turn*.55f);
            var anchor=shown[k.Seat]+Vector3.up*(3.45f+tall+1.85f*k.ChristPose);
            const float look=6;
            float skyline=sim.Track.Id>=15 && sign>0 ? .84f : 0;
            camera.transform.LookAt(pos+f*(sign*look)+Vector3.up*(.92f+skyline+slope*sign*look)-right*(k.Running||k.Exploring?0:k.Lane*.13f));
            if(!k.Running)camera.transform.Rotate(0,0,-k.Turn*.95f-k.DriftYaw*3.4f);
            camera.fieldOfView=(camera.aspect<1?74:67)+speed*5+surge[i]*6;
            // A fully obstructed view must end above the driver, never inside the head.
            camera.transform.position=CameraEye(i,anchor,camera.transform.position,dt);
        }

        public void Finish()
        {
            // A final tick can change who crossed the line in which kart.
            foreach(var k in sim.Karts)if(RideChanged(k))AssignRide(k);
            props.gameObject.SetActive(false);
            foreach(var s in sparks)s.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach(var pair in trails)foreach(var t in pair){t.emitting=false;t.Clear();}
            for(int i=1;i<cameras.Length;i++)cameras[i].enabled=false;
            cameras[0].fieldOfView=55;
            victory=Particles(world.transform,true);
            Parade(0);
        }
        public void Parade(float age)
        {
            ArrangeViews(1);
            // Roll out slowly so the opening victory moves stay framed by
            // the finish arch, before the first rail beside the starting grid.
            float d=17+age*5.8f;
            for(int j=0;j<sim.Order.Length;j++)
            {
                int i=sim.Order[j];var v=vehicles[i];
                int row=j==0?0:j<=2?1:2;
                float x=j==5?0:row*(j%2==1?-3.21f:3.21f);
                var p=sim.Sample(d-row*4.64f,x+.24f*Mathf.Sin(age*2+j));
                var rot=Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,0);
                v.transform.SetPositionAndRotation(Point(p),rot);
                shadow[i].transform.SetPositionAndRotation(Point(p)+Vector3.up*.1f,rot);
                var k=sim.Karts[i];
                float cheer=j==0?1:.33f;
                if(k.Running)riders[i].Pose(0,age*355,cheer,.81f);
                else
                {
                    var body=bodies[k.KartId];
                    body.Pose(.1f*Mathf.Sin(age*3+j),age*685,cheer,1);
                    body.Victory(k.Id,age,j==0);
                }
            }
            for(int i=0;i<local.Length;i++)
            {
                var k=local[i];
                companions[i]?.Update(vehicles[k.Seat].transform,k,sim.Time+age,k.Stars,true,paradeAge:age);
            }
            ParadePals(age);
            var lead=sim.Sample(d);var here=Point(lead);
            var camera=cameras[0];
            // Centre the formation in the space left by the results board,
            // without swinging the lens away from the racers.
            var frame=Matrix4x4.Perspective(camera.fieldOfView,camera.aspect,
                camera.nearClipPlane,camera.farClipPlane);
            frame.m02=Mathf.Min(.39f,550/(900*camera.aspect));
            camera.projectionMatrix=frame;
            float back=9.1f+Mathf.Clamp((1.56f-camera.aspect)*12,0,8);
            camera.transform.position=here+Rotation(lead.Yaw)*new Vector3(Mathf.Sin(age)*1.62f,5.22f,back);
            camera.transform.LookAt(here+Vector3.up*1.35f-Rotation(lead.Yaw)*Vector3.forward*2);
            victory.transform.position=here+Vector3.up*7.2f;
        }
        public void Dispose()
        {
            ConfigureWorkers(0);
            zelda?.Dispose();
            ada?.Dispose();
            toasty?.Dispose();
            ReleasePanels();
            RaceGraphics.SetViews(1);
            scenery?.Dispose();sky?.Dispose();
            // Unity can destroy the world before the game controller on application exit.
            if(world){world.SetActive(false);Object.Destroy(world);}
            foreach(var line in guides)line?.Dispose();
            prints?.Dispose();
            DisposeStations();
            DisposePaint();
            if(glintPaint)Object.Destroy(glintPaint);
            if(chipPaint)Object.Destroy(chipPaint);
            if(prizeMesh)Object.Destroy(prizeMesh);
            foreach(var model in prizeModels)Object.Destroy(model);
            if(toyPaint)Object.Destroy(toyPaint);
            if(smokePaint)Object.Destroy(smokePaint);
            if(plume)Object.Destroy(plume);
            if(signs!=null)foreach(var sign in signs)Object.Destroy(sign);
            if(guidePaint)Object.Destroy(guidePaint);
            if(glow)Object.Destroy(glow);if(ellipse)Object.Destroy(ellipse);
        }
    }
}
