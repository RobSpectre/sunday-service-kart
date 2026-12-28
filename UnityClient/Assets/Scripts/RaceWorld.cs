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
        internal Transform Racer(int seat)=>vehicles[seat].transform;
        float[] direction,surge,rise,prevBoost;
        // Each view trails its own kart's speed and leans with its corners.
        struct Lens { public float Speed, Lean, Low; }
        Lens[] lenses;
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
            scene=Parent(sim.Arena==null?KartArt.Course(id):new GameObject(sim.Arena.Name),world.transform);
            if(sim.Arena==null)breakables=new BreakawayScenery(scene,sim,local,audio);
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
            scenery=sim.Arena==null?CourseScenery.ForRace(world.transform,sim,scene):new CourseScenery(world.transform,sim);
            glow=new Material(Resources.Load<Shader>("RaceGlow"));
            // Show each player's exit markers through their own tire smoke.
            guidePaint=new Material(glow){renderQueue=3003};
            ellipse=ContactShadow();
            if(sim.Arena==null)zelda=new TrackDog(n,props,ellipse,glow);
            if(sim.Arena==null && (id==3 || id==9 || id==10 || id==11 || id==14))
                ada=new TrackDog(n,props,ellipse,glow,true);
            BuildSigns();
            prints=new TirePrints(props,glow);
            PrepareSmoke();
            PrepareItemParticles();
            PreparePaint(roster);
            PrepareRoadLife();
            PrepareItemShow();
            PrepareStations();
            if(sim.HasPeanuts)toasty=new Toasty(sim,props,ellipse,glow);
            vehicles=new GameObject[k];shadow=new GameObject[k];
            bodies=new KartArtInstance[sim.Fleet.Length];riders=new KartArtInstance[k];onDirt=new bool[k];
            nextRattle=new float[n];prevBump=new float[n];cameraReach=new float[n];
            sparks=new ParticleSystem[k];trails=new TrailRenderer[k][];
            for(int i=0;i<k;i++)
            {
                var seat=sim.Karts[i];
                localSlot[i]=Array.IndexOf(local,seat);
                var kart=vehicles[i]=new GameObject("Racer "+seat.Id);Parent(kart,world.transform);
                var car=KartArt.BuildVehicle(-1,seat.Vehicle,lightModels,seat.Id);
                Parent(car,kart.transform);
                var body=bodies[seat.KartId]=car.GetComponent<KartArtInstance>();
                body.Fit(seat.Vehicle,seat.Setup);
                if(sim.Battle || sim.CrewBattle)CaptureChassis(i,body);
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
            for(int i=k;i<sim.Fleet.Length;i++)
            {
                var slot=sim.Fleet[i];
                var car=KartArt.BuildVehicle(-1,slot.Vehicle,lightModels,0);
                Parent(car,ParkingSpot(i));
                var body=bodies[i]=car.GetComponent<KartArtInstance>();
                body.Fit(slot.Vehicle,slot.Setup);
                CaptureChassis(i,body);
            }
            if(sim.Arena!=null || sim.Teams)BuildMatch();
            PrepareCoats();
            PrepareCrashes();
            PrepareAircraft();
            cameras=new Camera[n];direction=new float[n];surge=new float[n];rise=new float[n];lenses=new Lens[n];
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
                cameras[i].allowHDR=false;direction[i]=local[i].RoadYaw;
                if(buddies!=null && i<buddies.Length && buddies[i]>=0)
                    companions[i]=new BuddyView(world.transform,buddies[i],i);
            }
            coins=new GameObject[sim.Coins.Length];
            for(int i=0;i<coins.Length;i++)
            {
                var c=sim.Coins[i];coins[i]=KartArt.Item(15);
                var t=Parent(coins[i],props);t.position=new Vector3(c.X,c.Y,c.Z);
            }
            if(!sim.Trial && sim.Arena==null)for(int i=0;i<sim.Track.Pads.Length;i++)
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
                var turn=Rotation(k.Motion);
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
            body.Roll(k,k.Finished>=0?1:k.Chain>0?.72f:0,dt);
        }

        // Both pipes share one state. Avoid repeatedly submitting unchanged
        // gradients and widths to Unity, especially during ordinary driving.
        void DrawExhaust(int i,SimKart k,float t,float dt)
        {
            ref var prev=ref exhaust[i];
            bool hot=t>=0&&k.Boost>t,shield=t>=0&&k.Shield>t;
            int tier=Mathf.Min(3,Mathf.Max(k.JumpLevel,k.Chain));
            bool active=hot||shield||k.Rail||k.Manual||k.Level>0||tier>0;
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
            if(dt>0 && k.Rail)GrindSparks(i,k,dt);
            else if(dt>0 && active)
                sparks[i].Emit(Mathf.Clamp(Mathf.RoundToInt(dt*(60+20*k.Level)),1,6));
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
            ArrangeViews(Preview>=0?1:local.Length);
            for(int i=1;i<cameras.Length;i++)cameras[i].enabled=Preview<0;
            ItemClock();
            between=fraction;
            float t=sim.Time;
            ThinSmoke(dt);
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
                if(k.Running && !k.Gunner && !teleport && !k.Aloft)StepRunner(i,k,pos-shown[i],dt);
                shown[i]=pos;
                if(!k.Running)pos=k.Crashing?Hub(pos,attitude):
                    pos+TrickOffset(k,attitude)+Vector3.up*TippedUp(k,(1-fraction)*SimRace.Dt);
                if(k.Gunner)
                {
                    var deck=vehicles[i-1].transform;
                    pos=shown[i]=deck.TransformPoint(new Vector3(0,1.35f,-1.68f));
                    attitude=Rotation(k.Heading);
                }
                vehicle.transform.SetPositionAndRotation(pos,attitude);
                pos=shown[i];
                float grade=sim.Arena!=null?0:k.Exploring || k.Piloting?sim.TerrainPose(k.X,k.Z,k.Heading,k.Y-k.Height).Grade:sim.Sample(k.Distance,k.Lane,k.Cut).Grade;
                var ground=Quaternion.Euler(-Mathf.Atan(grade)*Rad,
                    k.RoadYaw*Rad,k.RoadRoll*Rad);
                shadow[i].transform.SetPositionAndRotation(pos+Vector3.up*(.094f-k.Height),ground);
                if(sim.Arena!=null)
                {
                    bool visible=k.Respawn==0;
                    if(vehicle.activeSelf!=visible){vehicle.SetActive(visible);shadow[i].SetActive(visible && !k.Gunner);}
                }
                Dress(i,k,dt);
                if(k.Running)DrawWreck(i,k,fraction,dt);
                else
                {
                    DrawCrash(i,k,vehicle.transform,dt);
                    var body=bodies[k.KartId];
                    var axle=body.RearAxle;
                    var footprints=ground*Rotation(k.Yaw-k.RoadYaw);
                    // A kart in the air clears the previous tire wake.
                    // Smoke from the far side of the course is never seen.
                    if(k.Chopper || (k.Crashing && k.Air>0) || !NearPlayer(pos,130))wakes[i]=default;
                    else SmokeTires(k,pos,footprints,axle,dt);
                    if(!k.Chopper)prints.Trace(k,pos,footprints,axle,t,wakes[i].pressure);
                    body.Perform(k,t);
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
                RestShadows(i,k,pos);
                ShowPrizes(k,i,pos,dt);
            }
            // Only animate pickups within the union of the local views.
            // Availability and collection still advance on the race clock.
            float detail=RaceGraphics.Fast?170:242;
            toasty?.Draw(this);
            DrawPickups(RaceGraphics.Fast?130:190);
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
            DrawAircraft(dt,fraction);
            AnimateSigns(t);
            DrawStations();
            prints.Draw(t);
            DrawPaint(fraction);
            DrawCoats(sim.Time-(1-fraction)*SimRace.Dt);
            ShedPaint(sim.Time);
            DrawPrizes(dt);
            DrawRoadLife(dt,fraction);
            DrawSpills(fraction);
            if(crown)ShowCrown(t);
            if(sim.Battle || sim.CrewBattle)ShowFleet(t);
            breakables?.Draw();
            if(Preview>=0){Panorama();return;}
            scenery?.Draw(local,t);
            for(int i=0;i<local.Length;i++)
            {
                var k=local[i];Follow(i,k,dt);EaseView(i,k,dt);KickFive(i,k);
                zelda?.Draw(sim,k,i,cameras[i]);
                ada?.Draw(sim,k,i,cameras[i]);
                companions[i]?.Update(vehicles[k.Seat].transform,k,t,k.Stars,false,cameras[i]);
                int pickups=sim.Trial?k.Coins:k.CollectedCoins;
                guides[i].Draw(sim,k,sim.Arena!=null || k.Running || k.Exploring || controls.Rear[i]);
                if(t>=0)
                {
                    if(onDirt[k.Seat]&&t>=nextRattle[i]&&k.Hit<=t)
                    {controls.Rumble(i,.14f,.064f);nextRattle[i]=t+.17f;}
                    HearCrash(i,k);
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
                    {controls.Rumble(i,.21f+.1f*Mathf.Min(3,k.Chain),.07f);audio.JumpTone(Mathf.Min(3,k.Chain));}
                    if(k.Boost>t&&prevBoost[i]<=t&&k.Air<=0)
                    {controls.Rumble(i,.52f,.19f);audio.Tone(6);}
                    if(pickups>prevCoins[i])audio.Tone(7);
                }
                prevBoost[i]=k.Boost;prevLevel[i]=k.Level;prevCoins[i]=pickups;
                prevJump[i]=k.JumpLevel;prevChain[i]=k.Chain;launched[i]=k.Air>0;
            }
            AimSmoke();
            DrawPrizeEffects(fraction);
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

        // While the lights count down: from the front of the kart, round its
        // side and into place behind it in time for the last one.
        void SwoopIn(Camera camera,Vector3 at,Vector3 forward,Vector3 right)
        {
            float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-3,-1.05f,sim.Time));
            if(t>=1)return;
            // Over the heads of the row in front, which is only a few metres off.
            float turn=Mathf.PI*.8f*(1-t),reach=Mathf.Lerp(7.2f,9.6f,t);
            var eye=at-forward*(Mathf.Cos(turn)*reach)+right*(Mathf.Sin(turn)*reach)+Vector3.up*(5.1f+1.1f*Mathf.Sin(t*Mathf.PI));
            var look=Quaternion.LookRotation(at+Vector3.up*1.7f-eye);
            // The last part belongs to the usual view.
            float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,1,t));
            camera.transform.SetPositionAndRotation(Vector3.Lerp(eye,camera.transform.position,settle),Quaternion.Slerp(look,camera.transform.rotation,settle));
            camera.fieldOfView=Mathf.Lerp(52,camera.fieldOfView,settle);
        }

        void Follow(int i,SimKart k,float dt)
        {
            var camera=cameras[i];
            if(sim.Teams && !k.Gunner && !k.Running && !controls.Rear[i] && sim.Time>=0 &&
                controls.DriverView(i,out var angles))
            {
                var focus=shown[k.Seat]+Vector3.up*(sim.CrewBattle?3.55f:2.45f);
                var orbit=Quaternion.Euler(-angles.y,angles.x,0);
                var eye=focus-orbit*Vector3.forward*10;
                eye.y=Mathf.Max(eye.y,shown[k.Seat].y+1.2f);
                var from=CameraEye(i,focus,eye,dt);
                camera.transform.SetPositionAndRotation(from,Quaternion.LookRotation(focus+orbit*Vector3.forward*45-from));
                camera.fieldOfView=72;
                return;
            }
            if(sim.Arena!=null && !k.Running)
            {
                var turn=Rotation(k.Heading+(controls.Rear[i]?Mathf.PI:0));
                var anchorPos=shown[k.Seat]+Vector3.up*(sim.CrewBattle?4.2f:3.1f);
                var eye=anchorPos+turn*new Vector3(sim.CrewBattle?1.9f:0,k.Chopper?5.4f:3.4f,-10);
                var chase=CameraEye(i,anchorPos,eye,dt);
                // Lift over the gunner when the wall shortens the boom.
                chase.y+=Mathf.Max(0,(sim.CrewBattle?3:1.9f)-5*cameraReach[i]);
                camera.transform.position=chase;
                camera.transform.LookAt(anchorPos+turn*new Vector3(0,k.Chopper?-6:sim.CrewBattle?-2.65f:-1.65f,11));
                camera.fieldOfView=72;
                return;
            }
            if(k.Gunner)
            {
                // Shorten the arm against walls without changing the optical
                // axis. The seat moves with the vehicle, the aim does not.
                var sight=shown[k.Seat]+Vector3.up*SimRace.SightHeight;
                var turn=Quaternion.Euler(-k.AimPitch*Rad,k.Heading*Rad+(controls.Rear[i]?180:0),0);
                var shoulder=turn*new Vector3(1.35f,1.22f,controls.Zoom[i]==2?-3:-6);
                var eye=CameraEye(i,sight,sight+shoulder,dt);
                camera.transform.SetPositionAndRotation(eye,turn);
                camera.fieldOfView=controls.Zoom[i]==2?44:67;
                return;
            }
            if(k.Aloft){FollowFlight(i,k,dt);return;}
            if(k.Running && !k.Crawling && (k.ManualAim || k.Gun>0) && !k.Flying && !controls.Rear[i])
            {
                direction[i]=k.Heading;
                var view=Quaternion.Euler(-k.AimPitch*Rad,direction[i]*Rad,0);
                // Orbit the launch height. A strafe or a wall shortening
                // the camera arm must never steer the paintball.
                var sight=shown[k.Seat]+Vector3.up*SimRace.SightHeight;
                float arm=controls.Zoom[i]==1?11.11f:controls.Zoom[i]==2?7.88f:8.95f;
                var offset=view*new Vector3(3.04f,2.63f,-arm-(camera.aspect<1?1.1f:0));
                offset.y=Mathf.Max(offset.y,-.61f);
                var boom=CameraEye(i,sight,sight+offset,dt);
                // When backed up to cover, lift the lens clear of the head.
                if(sim.Arena!=null)
                {
                    boom.y+=Mathf.Max(0,1.55f-5*cameraReach[i]);
                    // Look down over the deck lip just after a drop.
                    if(sim.Battle || sim.CrewBattle)
                    {
                        float top=sim.Arena.Floor(boom.x,boom.z);
                        if(top<7)boom.y=Mathf.Max(boom.y,top+2.15f);
                    }
                }
                camera.transform.position=boom;
                bool longRange=k.Gun==SimRace.Sniper;
                camera.transform.LookAt(sight+view*Vector3.forward*(longRange?230:65));
                camera.fieldOfView=longRange && controls.Zoom[i]==2 ? (camera.aspect<1?22:16) : (camera.aspect<1?69:61)+3.5f*feet[k.Seat].sprint;
                return;
            }
            float speed=k.Running?.45f*feet[k.Seat].sprint:Mathf.Clamp01(k.Speed/81);
            direction[i]=sim.ChaseYaw(k,direction[i],controls.Rear[i],dt);
            surge[i]=Mathf.Lerp(surge[i],!k.Running && sim.Time>=0 && k.Boost>sim.Time?1:0,1-Mathf.Exp(-dt*10));
            rise[i]=Mathf.Lerp(rise[i],k.Height,1-Mathf.Exp(-dt*14));
            ref var lens=ref lenses[i];
            float lag=dt==0?1:1-Mathf.Exp(-dt*4.2f);
            lens.Speed=Mathf.Lerp(lens.Speed,speed,lag);
            // Fall back as the kart pulls away and close up under braking.
            float stretch=Mathf.Clamp((speed-lens.Speed)*6.5f,-1.1f,1.5f);
            float corner=k.Running||k.Air>0?0:Mathf.Clamp(k.SteerRate*k.GroundSpeed/52,-1,1);
            lens.Lean=Mathf.Lerp(lens.Lean,corner,dt==0?1:1-Mathf.Exp(-dt*5.5f));
            speed=lens.Speed;
            float sign=controls.Rear[i]?-1:1;
            var rotation=Quaternion.Euler(0,direction[i]*Rad,0);
            var f=rotation*Vector3.forward;var right=rotation*Vector3.right;
            float zoom=controls.Zoom[i]==0?0:controls.Zoom[i]==1?2.7f:-1.34f;
            // Preserve headroom in the high New Shepard and combine seats,
            // even when a wall shortens the boom or a jump rises quickly.
            float tall=k.Running?.52f:Mathf.Max(0,bodies[k.KartId].Seat.localPosition.y+
                riders[k.Seat].transform.localPosition.y-1.72f);
            // Low and close behind somebody on hands and knees.
            lens.Low=Mathf.MoveTowards(lens.Low,k.Crawling?1:0,dt==0?1:dt*1.8f);
            float down=Mathf.SmoothStep(0,1,lens.Low);
            var tune=k.Tune;
            float back=((k.Running?10.6f-2.3f*down:8.45f)*tune[Knob.CameraBack]+(k.Running?0:tall))+zoom+(camera.aspect<1?1.2f:0)+surge[i]*.38f+speed*.55f+stretch+CrashRoom(i,k,dt);
            float alignment=Mathf.Cos(direction[i]-k.RoadYaw);
            float slope=k.Exploring?sim.TerrainPose(k.X,k.Z,k.Heading,k.Y-k.Height).Grade:sim.Sample(k.Distance,k.Lane,k.Cut).Grade*alignment;
            float kick=sim.Time-k.Landed;
            float bob=kick>0&&kick<.38f?.21f*Mathf.Sin(kick*19)*Mathf.Exp(-kick*8):0;
            Vector3 pos=shown[k.Seat]+Vector3.up*Mathf.Max(-.45f,rise[i]*CrashFollow(i)-k.Height);
            camera.transform.position=pos-f*(back*sign)+Vector3.up*((5.35f*tune[Knob.CameraHigh]-1.75f*down+tall*1.55f)-speed*.62f+.35f*zoom-slope*sign*back-bob)
                -right*(lens.Lean*.5f*sign);
            if(sim.Teams && !k.Gunner)camera.transform.position+=Vector3.up*1.25f-f*sign;
            var anchor=shown[k.Seat]+Vector3.up*(3.45f+tall+k.Rise);
            const float look=6;
            float skyline=sim.Track.Id>=15 && sign>0 ? .84f : 0;
            camera.transform.LookAt(pos+f*(sign*look)+Vector3.up*(.92f+skyline+slope*sign*look)-right*(k.Running||k.Exploring?0:k.Lane*.13f*alignment)
                +right*(lens.Lean*1.35f*sign));
            if(!k.Running)camera.transform.Rotate(0,0,-lens.Lean*sign*1.7f*tune[Knob.CameraLean]);
            Shake(i,camera.transform);
            camera.fieldOfView=Mathf.Min(110,tune[Knob.CameraWide]+(camera.aspect<1?9:0)+(speed*speed*10+surge[i]*7)*tune[Knob.CameraRush]);
            if(sim.Time<-1.05f && !controls.Rear[i])SwoopIn(camera,pos,f,right);
            // A fully obstructed view must end above the driver, never inside the head.
            camera.transform.position=CameraEye(i,anchor,camera.transform.position,dt);
        }

        public void Finish()
        {
            coatsAt=coatClock;
            GroundAircraft();
            // A final tick can change who crossed the line in which kart.
            foreach(var k in sim.Karts)
            {
                if(RideChanged(k))AssignRide(k);
                vehicles[k.Seat].SetActive(true);
                shadow[k.Seat].SetActive(!k.Gunner);
                StandUp(k);
            }
            if(sim.Arena!=null)Toy(scene,PartyArt.WinnerStage(prizeModels),deckPaint,0);
            props.gameObject.SetActive(false);
            foreach(var s in sparks)s.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach(var pair in trails)foreach(var t in pair){t.emitting=false;t.Clear();}
            for(int i=1;i<cameras.Length;i++)cameras[i].enabled=false;
            cameras[0].fieldOfView=55;
            victory=Particles(world.transform,true);
            Parade(0);
        }
        // The podium three lead a widening arrow. Everybody else follows in
        // rows of four that fit between the kerbs without hiding a face.
        internal static Vector2 ParadeSlot(int place)
        {
            if(place<5)
            {
                int wing=(place+1)/2;
                return new Vector2(wing*(place%2==1?-3.05f:3.05f),wing*3.9f);
            }
            int back=place-5, column=back%4;
            float offset=back/4%2==0?0:.8f;
            return new Vector2(((column%2==0?-1:1)*(column<2?1.6f:4.8f)+offset)*1.05f,11.8f+back/4*4.4f);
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
                int place=sim.Teams?j/2:j;
                var slot=ParadeSlot(place);
                CastShadows(i,true);
                Simplify(i,0);
                var p=sim.Arena==null?sim.Sample(d-slot.y,slot.x+.24f*Mathf.Sin(age*2+j)):
                    new SimPose{X=slot.x,Y=12,Z=-slot.y};
                var rot=Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,0);
                v.transform.SetPositionAndRotation(Point(p),rot);
                shadow[i].transform.SetPositionAndRotation(Point(p)+Vector3.up*.1f,rot);
                var k=sim.Karts[i];
                if(k.Gunner)
                {
                    var deck=vehicles[i-1].transform;
                    v.transform.SetPositionAndRotation(deck.TransformPoint(new Vector3(0,1.35f,-1.68f)),deck.rotation);
                }
                float cheer=place==0?1:.33f;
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
            // The podium drips on where the race left off.
            DrawCoats(coatsAt+age);
            var lead=sim.Arena==null?sim.Sample(d):new SimPose{Y=12};var here=Point(lead);
            var camera=cameras[0];
            // Centre the formation in the space left by the results board,
            // without swinging the lens away from the racers.
            var frame=Matrix4x4.Perspective(camera.fieldOfView,camera.aspect,
                camera.nearClipPlane,camera.farClipPlane);
            frame.m02=Mathf.Min(.42f,600/(900*camera.aspect));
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
            scenery?.PutAway();sky?.Dispose();
            // Unity can destroy the world before the game controller on application exit.
            if(world){world.SetActive(false);Object.Destroy(world);}
            foreach(var line in guides)line?.Dispose();
            prints?.Dispose();
            DisposeAircraft();
            DisposeStations();
            DisposePaint();
            DisposeRoadLife();
            DisposeItemShow();
            if(glintPaint)Object.Destroy(glintPaint);
            if(chipPaint)Object.Destroy(chipPaint);
            if(prizeMesh)Object.Destroy(prizeMesh);
            foreach(var model in prizeModels)Object.Destroy(model);
            if(deckPaint)Object.Destroy(deckPaint);
            if(toyPaint)Object.Destroy(toyPaint);
            if(smokePaint)Object.Destroy(smokePaint);
            if(plume)Object.Destroy(plume);
            if(signs!=null)foreach(var sign in signs)Object.Destroy(sign);
            if(guidePaint)Object.Destroy(guidePaint);
            if(glow)Object.Destroy(glow);if(ellipse)Object.Destroy(ellipse);
        }
    }
}
