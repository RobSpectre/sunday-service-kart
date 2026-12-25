using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // The dolly and the cast use metres along the same ribbon as the playable
    // Sharon circuit. The opening never ticks a race or rolls a rocket failure.
    sealed class OpeningRide : IDisposable
    {
        internal const float Reveal = 13.42f, End = 17.2f;
        const int Gavin = 0, GuestRight = 1, Callan = 2, Brian = 3, Nolan = 4, GuestLeft = 5;
        const float Deg = Mathf.Rad2Deg;
        readonly Transform root = new GameObject("Sunday • opening unit").transform;
        readonly Transform[] cars = new Transform[6], shade = new Transform[6];
        readonly KartArtInstance[] rigs = new KartArtInstance[6];
        readonly ParticleSystem[] dust = new ParticleSystem[2];
        Camera lens;
        SimRace road;
        KartSky sky;
        CourseScenery scenery;
        Mesh ellipse;
        Material glow;
        bool disposed;
        static float Ease(float t,float a,float b) => Mathf.SmoothStep(0,1,(t-a)/(b-a));
        static float Pulse(float t,float start,float up,float down,float end) =>
            Ease(t,start,up)*(1-Ease(t,down,end));
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Vector3 Point(SimPose p) => V(p.X,p.Y,p.Z);

        public void Open(TrackInfo prairie)
        {
            var path=Path.Combine(Application.streamingAssetsPath,"Routes","0.json");
            var track=JsonUtility.FromJson<SimTrack>(File.ReadAllText(path));
            road=new SimRace(track,new[]{7,1,6,8,9,0},vehicles:new[]{1,9,5,3,4,22});
            KartArt.Course(0).transform.SetParent(root,false);
            sky=new KartSky(root,0,prairie.Sky,prairie.Zenith,prairie.Sun,false);
            scenery=new CourseScenery(root,road);
            lens=new GameObject("Dolly").AddComponent<Camera>();
            lens.transform.SetParent(root,false);
            lens.allowHDR=false;
            lens.nearClipPlane=.09f;
            lens.farClipPlane=248;
            lens.clearFlags=CameraClearFlags.Skybox;
            ellipse=RaceWorld.ContactShadow();
            glow=new Material(Resources.Load<Shader>("RaceGlow"));
            for(int i=0;i<6;i++)
            {
                cars[i]=new GameObject("Picture car "+i).transform;
                cars[i].SetParent(root,false);
                var seat=road.Karts[i];
                GameObject model=KartArt.BuildVehicle(seat.Id,seat.Vehicle,RaceGraphics.Fast);
                model.transform.SetParent(cars[i],false);
                rigs[i]=model.GetComponent<KartArtInstance>();
                rigs[i].Fit(seat.Vehicle,seat.Setup);
                var shadow=new GameObject("Contact");
                shade[i]=shadow.transform;
                shade[i].SetParent(root,false);
                shadow.AddComponent<MeshFilter>().sharedMesh=ellipse;
                shadow.AddComponent<MeshRenderer>().sharedMaterial=glow;
            }
            dust[0]=Spray(Callan,false);
            dust[1]=Spray(Nolan,true);
            Frame(0,0);
        }

        ParticleSystem Spray(int id,bool rocket)
        {
            var p=new GameObject(rocket?"Contrail":"Gravel").AddComponent<ParticleSystem>();
            p.transform.SetParent(cars[id],false);
            p.transform.localPosition=V(0,rocket?1.02f:.17f,rocket?-1.95f:-1.34f);
            p.Stop();
            var main=p.main;
            main.startLifetime=rocket?.28f:.41f;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=110;
            main.startSpeed=0;
            var emission=p.emission; emission.enabled=false;
            var shape=p.shape; shape.enabled=false;
            var fade=p.colorOverLifetime; fade.enabled=true;
            var ramp=new Gradient();
            ramp.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
            fade.color=ramp;
            p.GetComponent<ParticleSystemRenderer>().sharedMaterial=glow;
            p.Play();
            return p;
        }

        void Wake(int index,float t,float dt,float intensity)
        {
            bool rocket=index==1;
            var p=dust[index];
            for(int i=0;i<Mathf.Min(16,Mathf.RoundToInt(dt*intensity*225));i++)
            {
                float phase=t*97+i*2.4f;
                float side=i%2==0?1:-1;
                float v=Mathf.Cos(phase);
                Vector3 vel=rocket?V(v,Mathf.Sin(phase),-8):V(2*v+side,2+1.6f*v,-2);
                Color color=rocket?(i%3==0?Color.white:new Color(.1f,.86f,1)) :
                    (t>6&&i%3==1?new Color(1,.82f,.11f):new Color(.98f,.7f,.43f,.5f));
                p.Emit(new ParticleSystem.EmitParams{
                    position=p.transform.TransformPoint(V(rocket?.12f*v:side*.96f,0,0)),
                    velocity=p.transform.TransformDirection(vel),
                    startColor=color, startSize=(rocket?.41f:.23f)*(1+.32f*v),rotation=phase*Deg
                },1);
            }
        }

        static float Distance(float t)
        {
            // Ease from the rolling start and ramp into slow motion for the pack shot.
            float elapsed=Mathf.Max(0,t-12.68f);
            return 17+35*t-22*(1-Mathf.Exp(-t*.78f))-30*(elapsed-.43f*(1-Mathf.Exp(-elapsed/.43f)));
        }

        public void Frame(float t,float dt)
        {
            float d=Distance(t);
            float slide=Pulse(t,5.36f,6.23f,6.88f,7.7f);
            float lead=.64f*Mathf.Sin(.9f*t)*(1-Ease(t,12.2f,14))-1.46f*slide;
            float turn=slide+.2f*Mathf.Sin(t*1.2f);
            for(int i=0;i<6;i++)
            {
                float x=lead, gap=0, high=0, roll=0, yaw=0, pitch=0, wave=0;
                float steer=turn;
                switch(i)
                {
                    case Callan:
                        yaw=22*slide;
                        wave=.45f*Pulse(t,4.1f,4.52f,5,5.58f);
                        break;
                    case Gavin:
                    case Brian:
                        bool harvester=i==Gavin;
                        float a=harvester?1:-1;
                        float near=Ease(t,harvester?5.64f:6.05f,harvester?7.62f:8.08f);
                        x=a*(5.61f-2.01f*near+.24f*Mathf.Sin(t*2));
                        gap=Mathf.Lerp(-26,harvester?-2:-1.56f,near)+.76f*Mathf.Sin(t*2+a);
                        yaw=-a*7*Mathf.Sin(near*Mathf.PI);
                        steer=yaw*.068f;
                        wave=.59f*Pulse(t,8,8.52f,9.25f,10f);
                        break;
                    case GuestLeft:
                    case GuestRight:
                        bool van=i==GuestLeft;
                        float side=van?-1:1;
                        float join=Ease(t,van?7.74f:7.3f,van?10.1f:9.62f);
                        gap=Mathf.Lerp(-38,-4.45f,join)+.82f*Mathf.Sin(t*2+side);
                        x=side*(6.78f+.35f*Mathf.Sin(t*1.6f)-1.9f*(1-join));
                        yaw=side*8*Mathf.Sin(join*Mathf.PI);
                        steer=yaw*.052f;
                        wave=.65f*Pulse(t,9.04f,9.45f,10.22f,10.6f);
                        break;
                    case Nolan:
                        float surge=Ease(t,9.38f,12.89f);
                        float arc=Mathf.Clamp01((t-10.16f)/2.7f);
                        gap=Mathf.Lerp(-28,-6.1f,surge);
                        high=5.27f*4*arc*(1-arc)+1.12f*Ease(t,11.8f,13.2f)+.16f*Mathf.Sin(t*4);
                        x=-1.88f*Mathf.Sin(surge*Mathf.PI);
                        pitch=-19*Mathf.Sin(2*Mathf.PI*arc);
                        roll=-360*Ease(t,10.76f,12.48f);
                        steer=0;
                        break;
                }
                bool visible=i==Callan || t>=(i==Nolan?10.05f:i==GuestRight||i==GuestLeft?7.6f:5.87f);
                if(cars[i].gameObject.activeSelf!=visible)
                {
                    cars[i].gameObject.SetActive(visible);shade[i].gameObject.SetActive(visible);
                }
                if(!visible)continue;
                var pose=road.Sample(d+gap,x);
                // Rotate around the centre of the vehicle during the airborne roll.
                var level=Quaternion.Euler(pose.Pitch*Deg,pose.Yaw*Deg,pose.Roll*Deg);
                var spin=Quaternion.Euler(pitch,yaw,roll-4*steer);
                Vector3 centre=Vector3.up*1.05f;
                var pos=Point(pose)+Vector3.up*high+level*(centre-spin*centre);
                cars[i].SetPositionAndRotation(pos,level*spin);
                shade[i].SetPositionAndRotation(Point(pose)+Vector3.up*.086f,level);
                shade[i].localScale=Vector3.one*(1-Mathf.Clamp01(high/10)*.5f);
                var k=road.Karts[i];
                k.Distance=d+gap;k.Travel=k.Distance;k.Turn=steer;k.Air=high;
                k.Speed=(d-Distance(t-.01f))*100/SimRace.PaceScale;
                k.Braking=i==Callan&&slide>.33f;
                rigs[i].Suspend(k,t,dt,false);
                rigs[i].Pose(steer,k.Travel*118,wave+.32f*Pulse(t,13.4f,14.2f,15.5f,16.6f),1);
            }
            Wake(0,t,dt,slide+.52f*Pulse(t,0,.34f,1.25f,2.2f));
            Wake(1,t,dt,Pulse(t,10.12f,10.75f,12.57f,13.36f));
            scenery.Draw(road.Karts,t);
            Dolly(t,d,lead);
        }

        void Dolly(float t,float d,float lead)
        {
            Vector3 eye,look;
            float fov,bank;
            if(t<3.35f)
            {
                // Ride out from the rear wheel to reveal the prairie.
                float a=Ease(t,-.42f,3.94f);
                eye=V(lead-1.84f-a*1.51f,.56f+a*5.74f,-4.28f-5.36f*a);
                look=V(lead-1.06f-.47f*a,.88f+.56f*a,1.1f+4*a);
                fov=49+8*a;bank=3-5*a;
            }
            else if(t<5.87f)
            {
                // Swing around the grille for Callan's wave.
                float a=Ease(t,2.84f,6.34f);
                float angle=Mathf.Lerp(1.37f,.22f,a);
                eye=V(lead+Mathf.Sin(angle)*6.12f,1.13f+1.57f*a,Mathf.Cos(angle)*6.12f);
                look=V(lead-1.39f*Mathf.Cos(angle),1.39f,1.39f*Mathf.Sin(angle));
                fov=45;bank=-3+6*a;
            }
            else if(t<8.38f)
            {
                float a=Ease(t,5.65f,8.5f);
                eye=V(lead+2-3.7f*a,2.21f+a*3.38f,-6.45f-a*6.92f);
                look=V(lead*.6f,1.32f,3.4f-a*3.8f);
                fov=57+4*a;bank=5-8*a;
            }
            else if(t<10.05f)
            {
                float a=Ease(t,8.12f,10.29f);
                eye=V(-4.2f+7.3f*a,2.43f+1.58f*a,8.42f+a*1.1f);
                look=V(0,1.53f,-1.73f);
                fov=48;bank=-3.4f+6*a;
            }
            else if(t<12.68f)
            {
                // A rear-facing trackside crane picks up the rocket as it clears the field.
                float a=Ease(t,10,12.84f);
                eye=V(5.65f-11.82f*a,2.2f+4.92f*a,-32+17*a);
                look=V(-1,2.55f+2.62f*Mathf.Sin(a*Mathf.PI),-17+14*a);
                fov=54+6*Mathf.Sin(a*Mathf.PI);bank=4-8*a;
            }
            else
            {
                float a=Ease(t,12.46f,14.69f),impact=Mathf.Max(0,t-Reveal-1.46f);
                float kick=Mathf.Sin(impact*25)*Mathf.Exp(-impact*8);
                eye=V(.87f*(1-a),1.18f+2.47f*a,7.64f+3.01f*a);
                look=V(0,1.59f+1.69f*a,-1.56f);
                fov=50-3*a+kick*3;bank=1.7f*(1-a)+kick;
            }
            var centre=road.Sample(d);
            var pivot=Point(centre);
            var basis=Quaternion.Euler(centre.Pitch*Deg,centre.Yaw*Deg,centre.Roll*Deg);
            lens.transform.position=pivot+basis*eye;
            lens.transform.LookAt(pivot+basis*look);
            lens.transform.Rotate(0,0,bank);
            // Retain the horizontal composition on narrower displays.
            float ratio=Mathf.Max(1,(16f/9)/lens.aspect);
            lens.fieldOfView=2*Deg*Mathf.Atan(Mathf.Tan(fov*.5f/Deg)*ratio);
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            if(root)root.gameObject.SetActive(false);
            sky?.Dispose(); scenery?.Dispose();
            if(root)Object.Destroy(root.gameObject);
            if(glow)Object.Destroy(glow);
            if(ellipse)Object.Destroy(ellipse);
        }
    }
}
