using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // One world-space pool for the whole grid and all split views. Keep
        // separate wheel histories so a turn draws two curved contact paths.
        struct WheelWake
        {
            public Vector3 left, right, sample;
            public int seed;
            public float pressure, pairs, speed;
        }
        readonly WheelWake[] wakes = new WheelWake[SimRace.GridSize];
        ParticleSystem tireSmoke;
        Material smokePaint;
        Texture2D plume;
        readonly Vector4[] lensAt=new Vector4[4], racerAt=new Vector4[4], roadAt=new Vector4[4];
        // 0 with a kart or two smoking near the players, 1 with a full pack.
        float haze;

        // Bake density and highlights once. The shader needs a single texture
        // fetch even with a full grid laying down drifting clouds simultaneously.
        static Texture2D SmokeMap()
        {
            const int size=128;
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true,true) {
                name="Rolling tire smoke",wrapMode=TextureWrapMode.Clamp
            };
            var texels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size, v=(y+.5f)/size;
                float dx=u*2-1, dy=v*2-1;
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                float billows=Mathf.PerlinNoise(u*4.7f,v*4.7f);
                float eddies=Mathf.PerlinNoise(u*11+7,v*11)+.46f*Mathf.PerlinNoise(u*28,v*28);
                float body=1-r+(billows-.5f)*.56f+(eddies-.73f)*.15f;
                float density=Mathf.SmoothStep(0,1,body*1.65f)*Mathf.Clamp01((1-r)*6);
                float light=.66f+billows*.27f+eddies*.11f;
                texels[y*size+x]=new Color(light,light,light,density);
            }
            map.SetPixels32(texels);
            map.Apply(true,true);
            return map;
        }

        void PrepareSmoke()
        {
            var root=Parent(new GameObject("Tire smoke"),props);
            tireSmoke=root.gameObject.AddComponent<ParticleSystem>();
            tireSmoke.Stop();
            var main=tireSmoke.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=960;
            main.startSpeed=0;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var shape=tireSmoke.shape;shape.enabled=false;
            var emission=tireSmoke.emission;emission.enabled=false;
            var growth=tireSmoke.sizeOverLifetime;growth.enabled=true;
            growth.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,.68f,2.3f,2.3f),new Keyframe(.3f,1.15f,.95f,.95f),new Keyframe(1,1.58f,0,0)));
            var fade=tireSmoke.colorOverLifetime;fade.enabled=true;
            var ramp=new Gradient();
            ramp.SetKeys(new[]{
                new GradientColorKey(new Color(.91f,.94f,1),0),
                new GradientColorKey(Color.white,.17f),
                new GradientColorKey(new Color(.81f,.87f,1),1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.76f,.27f),
                    new GradientAlphaKey(.31f,.6f),new GradientAlphaKey(0,1)});
            fade.color=ramp;
            var view=tireSmoke.GetComponent<ParticleSystemRenderer>();
            smokePaint=new Material(Resources.Load<Shader>("KartSmoke"));
            smokePaint.mainTexture=plume=SmokeMap();
            view.sharedMaterial=smokePaint;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.renderMode=ParticleSystemRenderMode.Billboard;
            tireSmoke.Play();
        }

        // Slip at the contact patch drives normal steering smoke as well as
        // deliberate drift. Rear-wheel spin, wheel lock, landings and launches
        // are visible even when the road is completely straight.
        float TireSlip(SimKart k,float previousSpeed,float dt)
        {
            float speed=k.GroundSpeed;
            float lateral=speed*Mathf.Abs(Mathf.Sin(k.Yaw-k.Motion));
            float slip=Mathf.InverseLerp(.85f,6,lateral)*.78f;
            float corner=Mathf.InverseLerp(7,38,speed*Mathf.Abs(k.SteerRate))*.66f;
            float load=Mathf.Max(slip,corner);
            if(k.Burnout)load=1;
            if(k.Slide!=0)load=Mathf.Max(load,.78f+.055f*k.Level);
            if(k.Braking)load=Mathf.Max(load,Mathf.InverseLerp(4,21,speed)*.8f);
            if(k.Hit>sim.Time)load=Mathf.Max(load,.78f);
            if(k.Offroad)load=Mathf.Max(load,Mathf.InverseLerp(6,24,speed)*.49f);
            if(sim.Time-k.Landed<.24f && speed>8)load=Mathf.Max(load,.78f);
            // The first few metres after a standing start or a turbo release.
            if(speed>0 && speed<15 && speed-previousSpeed>dt*6)load=Mathf.Max(load,.72f);
            if(k.Turbo>sim.Time)
                load=Mathf.Max(load,k.Turbo-sim.Time>k.TurboDuration-.29f ? .98f : .54f);
            return load;
        }

        // Twelve thick trails join up into one white wall across the road.
        // The more karts smoke at once, the thinner, lower and shorter each.
        void ThinSmoke(float dt)
        {
            int smoking=0;
            for(int i=0;i<wakes.Length;i++)if(wakes[i].pressure>0 && NearPlayer(shown[i],75))smoking++;
            haze=Mathf.Lerp(haze,Mathf.InverseLerp(1,7,smoking),1-Mathf.Exp(-dt*6));
        }

        // Tell the shader where every view looks from and whom it follows.
        void AimSmoke()
        {
            for(int i=0;i<lensAt.Length;i++)
            {
                lensAt[i]=default;
                if(i>=local.Length)continue;
                lensAt[i]=cameras[i].transform.position;
                lensAt[i].w=1;
                int seat=local[i].Seat;
                racerAt[i]=shown[seat]+Vector3.up*1.5f;
                // The contact shadow lies flat on the road below.
                var road=shadow[seat].transform;
                roadAt[i]=road.up;
                roadAt[i].w=-Vector3.Dot(road.up,road.position);
            }
            smokePaint.SetVectorArray("_Lenses",lensAt);
            smokePaint.SetVectorArray("_Racers",racerAt);
            smokePaint.SetVectorArray("_Roads",roadAt);
        }

        void SmokeTires(SimKart k,Vector3 center,Quaternion body,Vector2 axle,float dt)
        {
            if(dt<=0)return;
            ref WheelWake wake=ref wakes[k.Seat];
            if(k.Air>0 || k.Rail || k.OnRamp || k.Finished>=0 ||
               sim.Time<0 || !NearPlayer(center,RaceGraphics.Fast?102:165))
            {
                wake.pressure=wake.pairs=0;
                wake.speed=k.GroundSpeed;
                return;
            }
            var left=center+body*new Vector3(-axle.x,.22f,axle.y);
            var right=center+body*new Vector3(axle.x,.22f,axle.y);
            float travel=Vector3.Distance(wake.sample,left);
            wake.sample=left;
            bool continuous=wake.pressure>0 && travel<13;
            float pressure=TireSlip(k,wake.speed,dt);
            wake.speed=k.GroundSpeed;
            wake.pressure=continuous ? Mathf.Max(pressure,wake.pressure-dt*2.65f) : pressure;
            if(wake.pressure<.12f){wake.pressure=wake.pairs=0;return;}

            // Keep low frame rates and split screen connected by interpolating
            // along the swept axle. Never bridge a recovery.
            bool fast=RaceGraphics.Fast;
            float pairsPerSecond=(sim.Arena!=null && (k.Slide!=0 || k.Burnout)?56:38)*wake.pressure;
            float byTravel=continuous ? travel*Mathf.Lerp(.22f,.94f,wake.pressure) : 0;
            wake.pairs+=Mathf.Max(dt*pairsPerSecond,byTravel)*(fast?.66f:1)*(1-.2f*haze);
            if(!continuous)wake.pairs=Mathf.Max(1,wake.pairs);
            int count=Mathf.FloorToInt(wake.pairs);
            if(count==0)return;
            wake.pairs-=count;
            count=Mathf.Min(count,fast?5:9);
            var tint=k.Offroad ? new Color(.82f,.58f,.33f) :
                Color.Lerp(Color.white,charges[Mathf.Clamp(k.Level,0,4)],.16f);
            // Drag the newest smoke along behind the rear tires. It then
            // peels out to the sides, rises and hangs above the skid marks.
            var drift=Rotation(k.Motion)*Vector3.forward*(k.GroundSpeed*.15f);
            for(int i=0;i<count;i++)
            {
                float phase=continuous ? (i+1f)/count : 1;
                for(int hand=-1;hand<=1;hand+=2)
                {
                    var foot=hand<0 ? Vector3.Lerp(wake.left,left,phase) : Vector3.Lerp(wake.right,right,phase);
                    float angle=(wake.seed++%1024)*2.39996f;
                    float swirl=Mathf.Sin(angle), variance=Mathf.Sin(angle*1.81f);
                    // Roll out to either side so denser, longer-lived clouds
                    // frame the car instead of lingering over the bodywork.
                    var outflow=body*new Vector3(hand*(2.38f+1.27f*swirl),0,-1.75f+.93f*variance);
                    float volume=(Mathf.Lerp(1.95f,4.15f,wake.pressure)+.59f*variance)*(1-.18f*haze);
                    if(sim.Arena!=null && (k.Slide!=0 || k.Burnout))volume*=1.25f;
                    tint.a=(.26f+.43f*wake.pressure)*(fast?1.11f:1)*(1-.36f*haze);
                    tireSmoke.Emit(new ParticleSystem.EmitParams {
                        position=foot+outflow*.13f+Vector3.up*(volume*.091f),
                        velocity=outflow+drift+Vector3.up*(1.39f+.66f*swirl)*(1-.5f*haze),
                        startSize=volume,
                        startLifetime=(.77f+1.51f*wake.pressure+.23f*variance)*(fast?.72f:1)*(1-.4f*haze),
                        rotation=angle*Rad,angularVelocity=82*swirl,
                        startColor=tint
                    },1);
                }
            }
            wake.left=left;
            wake.right=right;
        }
    }
}
