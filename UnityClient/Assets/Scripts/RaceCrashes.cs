using UnityEngine;

namespace SundayServiceKart
{
    // Everything a crash looks like. The race sends the body flying, this
    // adds the loose driver, the sparks and the tyre that rolls off.
    sealed partial class RaceWorld
    {
        struct CrashView
        {
            public float Started, Landed, Saved;
            public int Bounces, KartId, WreckTick;
            public Vector3 WreckAt, WreckFrom;
            public Quaternion WreckTurn, WreckTurnFrom;
            public bool Loose, Wrecked;
        }
        readonly CrashView[] crashes=new CrashView[SimRace.GridSize];
        readonly float[] heard=new float[4];
        readonly float[] crashBack=new float[SimRace.GridSize];
        // How long the driver takes to find the wheel again.
        const float Composed=.3f;
        static readonly Color Metal=new Color(.78f,.83f,.93f), Dust=new Color(.93f,.86f,.74f,.6f);

        void PrepareCrashes()
        {
            for(int i=0;i<heard.Length;i++)heard[i]=-100;
            for(int i=0;i<crashes.Length;i++)
                crashes[i]=new CrashView{Started=-100,Landed=-100,Saved=-100,KartId=-1};
        }

        // A springy boing on the way up, the thumps come with the bounces.
        void HearCrash(int i,SimKart k)
        {
            float from=k.Flying?k.LaunchedAt:k.CrashedAt;
            if(from<=heard[i])return;
            heard[i]=from;
            if(sim.Time-from>.2f)return;
            controls.Rumble(i,.85f,.2f);
            audio.JumpTone(0);
        }

        // The body turns about its middle. Its place on the road is where
        // the tyres would be if it were level.
        static Vector3 Hub(Vector3 at,Quaternion turn)
        {
            var pivot=Vector3.up*SimRace.CrashPivot;
            return at+pivot-turn*pivot;
        }

        // A kart rocked by a shot tips over its outer tyres, so the others
        // leave the road and none of them sink into it.
        static float TippedUp(SimKart k,float ago)
        {
            if(k.Rock==0 && k.Nod==0)return 0;
            return Mathf.Abs(Mathf.Sin(k.Rock-k.RockRate*ago))*.95f+Mathf.Abs(Mathf.Sin(k.Nod-k.NodRate*ago))*1.25f;
        }

        static Vector3 CrashDrift(SimKart k)=>Rotation(k.Motion)*Vector3.forward*k.GroundSpeed+Vector3.up*k.VerticalSpeed;

        // Pressed flat under the mallet, then stretched as it pops out.
        static Vector3 Squashed(SimKart k,float time)
        {
            float flat=k.Squash;
            if(flat<=0)return Vector3.one;
            float age=time-k.CrashedAt;
            float pop=flat<1?Mathf.Sin(flat*Mathf.PI)*.34f:0;
            flat=flat<1?flat*flat*flat:Mathf.SmoothStep(0,1,age/.045f)*(1-.12f*Mathf.Sin(age*52));
            return new Vector3(1+.42f*flat-.3f*pop,1-.74f*flat+pop,1+.34f*flat-.3f*pop);
        }

        void DrawCrash(int i,SimKart k,Transform car,float dt)
        {
            ref var view=ref crashes[i];
            float t=sim.Time, since=t-k.RecoveredAt;
            bool near=k.Crashing || since<Composed;
            if(!near)
            {
                if(!view.Loose)return;
                view.Loose=false;
                car.localScale=Vector3.one;
                bodies[k.KartId].TidyDriver();
                return;
            }
            if(k.CrashKind==SimRace.Knockout && !k.Crashing)return;
            var body=bodies[k.KartId];
            view.Loose=true;
            car.localScale=Squashed(k,t);
            float amount=k.Crashing?Mathf.Clamp01((t-k.CrashedAt)*9+.2f):1-Mathf.SmoothStep(0,1,since/Composed);
            if(k.Squash>=1)amount*=.35f;
            float floor=shown[i].y-k.Height;
            if(NearPlayer(shown[i],RaceGraphics.Fast?80:140))
                body.FlailSeated(CrashDrift(k),amount,floor,dt);
            CrashEffects(ref view,k,shown[i],body,dt);
            RollingTyre(k,body,floor,dt);
        }

        // The results can come up in the middle of a crash, and nothing draws
        // the rest of it. Give back the shape and all four wheels.
        void StandUp(SimKart k)
        {
            var body=bodies[k.KartId];
            crashes[k.Seat].Loose=false;
            vehicles[k.Seat].transform.localScale=Vector3.one;
            body.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            body.RestWheels();
        }

        void CrashEffects(ref CrashView view,SimKart k,Vector3 at,KartArtInstance body,float dt)
        {
            float floor=at.y-k.Height;
            if(k.CrashedAt!=view.Started)
            {
                view.Started=k.CrashedAt;
                view.Bounces=0;
                if(sim.Time-k.CrashedAt<.3f)
                {
                    body.TidyDriver();
                    Burst(at+Vector3.up*.7f,k,k.CrashKind>=SimRace.Shot?paintColors[k.Id]:PrizePaint(Mathf.Clamp(k.CrashKind,0,22)),
                        k.CrashKind==SimRace.Rammed || k.CrashKind==SimRace.Bowled?10:22);
                }
            }
            var ground=new Vector3(at.x,floor,at.z);
            if(k.CrashBounces>view.Bounces)
            {
                view.Bounces=k.CrashBounces;
                Thud(ground,k,k.BumpForce);
            }
            if(k.SavedAt>view.Saved)
            {
                view.Saved=k.SavedAt;
                Scatter(at+Vector3.up,charges[4],26,1.2f);
            }
            if(k.RecoveredAt>view.Landed)
            {
                view.Landed=k.RecoveredAt;
                Thud(ground,k,.45f);
                if(k.SavedAt>k.CrashedAt)Scatter(at+Vector3.up*.6f,charges[4],22,1.3f);
            }
            // Bodywork on the road throws sparks for as long as it slides.
            if(dt<=0 || !k.Crashing || !NearPlayer(at,RaceGraphics.Fast?60:110))return;
            if(k.Height>1.3f || k.CrashBounces==0 || k.Body.Upright>.62f)return;
            var back=Rotation(k.Motion)*Vector3.back;
            for(int j=0;j<(RaceGraphics.Fast?2:4);j++)
            {
                int seed=sim.Tick*4+j;
                var out_=back*(3+seed*7%6)+new Vector3(Mathf.Sin(seed*2.4f)*3.4f,2.2f+seed*3%4,Mathf.Cos(seed*2.4f)*3.4f);
                Fleck(fragments,ground+out_*.06f,out_,j%2==0?charges[4]:charges[2],.15f+.06f*(seed%3),.34f,seed);
            }
        }

        // Paint, and a few bolts nobody will miss.
        void Burst(Vector3 at,SimKart k,Color tint,int count)
        {
            Scatter(at,tint,count,1.35f);
            if(!NearPlayer(at,RaceGraphics.Fast?60:110))return;
            for(int j=0;j<(RaceGraphics.Fast?4:8);j++)
            {
                int seed=k.CrashSeed%997+j*61;
                float a=seed*2.39996f;
                var v=new Vector3(Mathf.Cos(a)*(2.4f+seed%3),6+seed%5,Mathf.Sin(a)*(2.4f+seed%3))+CrashDrift(k)*.5f;
                Fleck(fragments,at,v,Metal,.2f+.05f*(seed%3),.95f,seed);
            }
        }

        // A ring of dust off the road, and sparks where metal met it.
        void Thud(Vector3 ground,SimKart k,float force)
        {
            if(!NearPlayer(ground,RaceGraphics.Fast?70:130))return;
            int count=Mathf.RoundToInt((RaceGraphics.Fast?5:9)*(.5f+force));
            var tint=k.OnRoad?Dust:new Color(.75f,.55f,.33f,.62f);
            var drift=Rotation(k.Motion)*Vector3.forward*(k.GroundSpeed*.3f);
            for(int j=0;j<count;j++)
            {
                float a=j*2.39996f+k.CrashSeed%7;
                var way=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                tireSmoke.Emit(new ParticleSystem.EmitParams{
                    position=ground+way*.7f+Vector3.up*.25f,velocity=way*(3.4f+j%3)+drift+Vector3.up*(.9f+j%2),
                    startSize=1.5f+force+.25f*(j%3),startLifetime=.55f+.07f*(j%4),
                    rotation=a*Rad,angularVelocity=60*(j%2==0?1:-1),startColor=tint
                },1);
            }
            for(int j=0;j<count;j++)
            {
                float a=j*2.39996f+1;
                var v=new Vector3(Mathf.Cos(a)*4,3.2f+j%3*1.6f,Mathf.Sin(a)*4)*(.7f+force*.6f)+drift;
                Fleck(fragments,ground+Vector3.up*.15f,v,j%3==0?Color.white:charges[4],.13f+.04f*(j%3),.4f,j+sim.Tick);
            }
        }

        // One wheel comes off on the first bounce of a big one, takes the
        // scenic way round and hops back on as the kart gets going.
        void RollingTyre(SimKart k,KartArtInstance body,float floor,float dt)
        {
            bool big=k.CrashKind==SimRace.Mallet || (k.CrashKind>=SimRace.Splash && k.CrashKind<SimRace.Shot && k.CrashKind!=SimRace.Chaser) ||
                k.CrashKind==SimRace.Knockout;
            if(!big || k.TouchedAt<k.CrashedAt || k.SavedAt>k.CrashedAt || k.CrashSeed%5==0)return;
            RollTyre(k,body,Hub(shown[k.Seat],Quaternion.identity),floor);
        }

        void RollTyre(SimKart k,KartArtInstance body,Vector3 at,float floor)
        {
            float t=sim.Time, end=k.Crashing?t+.35f:k.RecoveredAt+Composed;
            float u=(t-k.TouchedAt)/Mathf.Max(.45f,end-k.TouchedAt);
            if(u<=0 || u>=1)return;
            int wheel=k.CrashSeed/7%4;
            float side=wheel%2==0?1:-1, radius=body.WheelRadius(wheel);
            // Its own path beside the kart, then home to the hub.
            float age=t-k.TouchedAt;
            var road=Rotation(k.RoadYaw);
            float bounce=Mathf.Abs(Mathf.Sin(age*7.5f))*1.5f*Mathf.Exp(-age*1.6f);
            var away=new Vector3(at.x,floor,at.z)+road*new Vector3(side*(1.7f+1.6f*Mathf.Sin(Mathf.Min(1,age*1.3f)*Mathf.PI*.5f)),
                radius+bounce,1.6f+1.2f*Mathf.Sin(age*2.6f));
            float home=k.Crashing?0:Mathf.SmoothStep(0,1,(t-k.RecoveredAt)/Composed), leave=Mathf.Clamp01(age*8);
            var hub=body.WheelHome(wheel);
            var spot=Vector3.Lerp(Vector3.Lerp(hub,away,leave),hub+Vector3.up*(Mathf.Sin(home*Mathf.PI)*1.1f),home);
            var turn=road*Quaternion.Euler(age*1000,Mathf.Sin(age*5)*24,side*Mathf.Sin(age*9)*13);
            body.PlaceWheel(wheel,spot,Quaternion.Slerp(turn,body.transform.rotation,home*home));
        }

        // The empty kart carries on without its driver, drawn on its own.
        bool DrawWreck(int i,SimKart k,float fraction,float dt)
        {
            ref var view=ref crashes[i];
            var body=bodies[k.KartId];
            var ring=parkingRing[k.KartId];
            if(!k.WreckFlying)
            {
                if(!view.Wrecked)return false;
                view.Wrecked=false;
                view.KartId=-1;
                ring.enabled=true;
                body.transform.localScale=Vector3.one;
                body.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                body.RestWheels();
                Thud(Point(k.ParkedPose),k.Wreck,.5f);
                return false;
            }
            var w=k.Wreck;
            var here=Position(w);
            var turn=BodyPose(w);
            if(!view.Wrecked || view.KartId!=k.KartId)
            {
                view.Wrecked=true;
                view.KartId=k.KartId;
                view.Bounces=0;
                view.WreckFrom=view.WreckAt=here;
                view.WreckTurnFrom=view.WreckTurn=turn;
                view.WreckTick=sim.Tick;
                Burst(here+Vector3.up*.8f,w,paintColors[k.Id],30);
            }
            // Between the last two ticks, like every other body.
            if(view.WreckTick!=sim.Tick)
            {
                view.WreckTick=sim.Tick;
                view.WreckFrom=view.WreckAt;
                view.WreckTurnFrom=view.WreckTurn;
                view.WreckAt=here;
                view.WreckTurn=turn;
            }
            var at=Vector3.Lerp(view.WreckFrom,here,fraction);
            var pose=Quaternion.Slerp(view.WreckTurnFrom,turn,fraction);
            var ground=new Vector3(at.x,at.y-w.Height,at.z);
            parking[k.KartId].SetPositionAndRotation(ground,Quaternion.Euler(0,w.RoadYaw*Rad,w.RoadRoll*Rad));
            ring.enabled=false;
            body.transform.SetPositionAndRotation(Hub(at,pose),pose);
            body.RestWheels();
            if(w.CrashBounces>view.Bounces)
            {
                view.Bounces=w.CrashBounces;
                Thud(ground,w,w.BumpForce);
            }
            if(w.TouchedAt>=w.CrashedAt)RollTyre(w,body,at,ground.y);
            return true;
        }

        // Let it fly up the picture instead of keeping it in the middle.
        float CrashFollow(int i)=>.8f-.42f*Mathf.Min(1,crashBack[i]/2.3f);

        // Give a tumbling kart some room in the picture. The view itself
        // stays level and never turns with the body.
        float CrashRoom(int i,SimKart k,float dt)
        {
            float room=k.Crashing?2.3f+.25f*Mathf.Min(4,k.Height):k.Flying?2:0;
            return crashBack[i]=dt==0?room:Mathf.Lerp(crashBack[i],room,1-Mathf.Exp(-dt*(room>crashBack[i]?6.5f:2.6f)));
        }
    }
}
