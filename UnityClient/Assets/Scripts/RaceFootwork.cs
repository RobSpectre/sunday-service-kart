using UnityEngine;

namespace SundayServiceKart
{
    // Poses, dust, sounds and shakes for anyone out of the kart. Nothing here
    // reaches the race.
    sealed partial class RaceWorld
    {
        struct Feet
        {
            public float sprint, low, top, landed, thump, dust, crawl;
            public int fall, move, evaded;
            public bool aloft;
        }
        readonly Feet[] feet=new Feet[SimRace.GridSize];
        // How far this frame is between the last two race ticks.
        float between;

        void ResetFeet(SimKart k)=>feet[k.Seat]=new Feet {
            landed=-9,move=k.MoveTick,evaded=k.EvadedTick,fall=int.MinValue
        };

        // A long stride at full speed, or the legs would blur.
        float StrideLength(int i)=>1-.27f*feet[i].sprint;

        void MoveFeet(int i,SimKart k,float dt)
        {
            ref var f=ref feet[i];
            var body=riders[i];
            var at=shown[i];
            float speed=k.GroundSpeed, t=sim.Time;
            f.sprint=Mathf.MoveTowards(f.sprint,k.Sprinting?Mathf.InverseLerp(9,14,speed):0,dt*5);
            body.RunPose(stride[i]*72,runPace[i]*(k.Air>0?.4f:1),runSide[i],k.Finished>=0?1:0,f.sprint,k.ManualAim || k.Gun>0);
            if(k.Flying)
            {
                body.TumblePose(k,CrashDrift(k),dt);
                f.aloft=false;
                return;
            }
            f.crawl=Mathf.MoveTowards(f.crawl,k.Crawling?1:0,dt>0?dt*5:1);
            if(f.crawl>0)
            {
                CrawlAlong(i,k,ref f,dt);
                if(k.Crawling){f.aloft=false;return;}
            }
            float yaw=Mathf.DeltaAngle(k.Heading*Rad,k.MoveYaw*Rad), age=sim.Tick-k.MoveTick+between;
            int seat=localSlot[i];
            bool near=dt>0 && t>=0 && NearPlayer(at,RaceGraphics.Fast?48:75);
            var foot=at+Vector3.up*(.1f-k.Height);
            var ahead=Rotation(k.MoveYaw)*Vector3.forward;

            if(k.Air>0)
            {
                if(!f.aloft)
                {
                    f.aloft=true;
                    f.top=0;
                    if(near)Puffs(foot,k,5,.75f);
                    if(seat>=0){audio.JumpTone(1);controls.Rumble(seat,.2f,.06f);}
                }
                f.top=Mathf.Max(f.top,k.Height);
                body.LeapPose(k.Id%3,Mathf.Clamp01(k.Height*1.6f),Mathf.Clamp(k.VerticalSpeed/11,-1,1));
            }
            else if(f.aloft)
            {
                f.aloft=false;
                f.landed=t;
                f.thump=Mathf.Clamp01(.25f+f.top*.32f);
                if(near)Puffs(foot,k,Mathf.RoundToInt(3+f.thump*7),.7f+.5f*f.thump);
                if(seat>=0){audio.Foot(0,.25f+.5f*f.thump);controls.Rumble(seat,.4f*f.thump,.07f);}
            }
            if((k.Rolling || k.Sliding) && k.MoveTick!=f.move)
            {
                f.move=k.MoveTick;
                f.dust=1;
                if(near)Puffs(foot,k,k.Rolling?6:4,.95f);
                if(seat>=0){audio.Foot(k.Rolling?2:1,.55f);controls.Rumble(seat,.24f,.1f);}
            }
            float give=(t-f.landed)/.22f;
            if(give<1 && k.Air<=0 && !k.Rolling && !k.Sliding)body.LandPose(Mathf.Sin(Mathf.PI*give)*f.thump*(1-.4f*f.sprint));
            f.low=Mathf.MoveTowards(f.low,k.Sliding?1:0,dt>0?dt*13:1);
            body.SlidePose(f.low,age*SimRace.Dt,yaw);
            if(k.Rolling)body.RollPose(age/SimRace.RollTicks,yaw);

            if(k.EvadedTick!=f.evaded)
            {
                f.evaded=k.EvadedTick;
                Scatter(at+Vector3.up*1.2f,charges[4],13,.8f);
                if(seat>=0){audio.Tone(5);controls.Rumble(seat,.3f,.08f);}
            }
            if(!near || k.Air>0)return;
            if(k.Sliding || k.Rolling)
            {
                // A low plume behind the shoes, thinner as the slide slows.
                f.dust+=dt*speed*(k.Sliding?1.9f:1.1f)*(RaceGraphics.Fast?.6f:1);
                for(int n=0;f.dust>=1 && n<4;n++)
                {
                    f.dust--;
                    float side=(f.fall++&1)==0?-.35f:.35f;
                    Puff(foot+ahead*(k.Sliding?.5f:0)+Vector3.Cross(Vector3.up,ahead)*side,
                        ahead*(speed*.2f)+Vector3.Cross(Vector3.up,ahead)*(side*4)+Vector3.up*1.1f,k,k.Sliding?1.55f:1.2f,.62f,.66f);
                }
                if(k.Sliding && emitWake)Fleck(fragments,foot+ahead*.8f,ahead*(speed*.35f)+Vector3.up*(2+prizeStep%3),
                    k.Offroad?Soil:Color.white,.2f,.34f,prizeStep);
                return;
            }
            // One puff each time a shoe comes down.
            int fall=Mathf.FloorToInt(stride[i]*72/180);
            if(fall==f.fall)return;
            bool first=f.fall==int.MinValue;
            f.fall=fall;
            if(!first && (f.sprint>.3f || k.Offroad && speed>5))
                Puff(foot-Rotation(k.Heading)*Vector3.forward*.3f,Vector3.up*.7f,k,.8f+.6f*f.sprint,.5f,.58f);
        }
        // Hands and knees, one at a time, in a small cloud of dust.
        void CrawlAlong(int i,SimKart k,ref Feet f,float dt)
        {
            float phase=stride[i]*4.1f;
            riders[i].CrawlPose(f.crawl,phase,Mathf.Clamp01(k.GroundSpeed/3),k.Scramble,sim.Time);
            int step=Mathf.FloorToInt(phase/Mathf.PI);
            if(dt<=0 || step==f.fall || !NearPlayer(shown[i],RaceGraphics.Fast?48:75))return;
            f.fall=step;
            var side=Rotation(k.Heading)*new Vector3(step%2==0?-.34f:.34f,.1f-k.Height,-.35f);
            Puff(shown[i]+side,Vector3.up*.6f,k,.85f+.4f*k.Scramble,.5f,.6f);
            if(localSlot[i]>=0){audio.Foot(1,.16f+.12f*k.Scramble);controls.Rumble(localSlot[i],.07f,.04f);}
        }

        static readonly Color Soil=new Color(.82f,.58f,.33f);

        void Puffs(Vector3 at,SimKart k,int count,float size)
        {
            if(RaceGraphics.Fast)count=(count+1)/2;
            for(int n=0;n<count;n++)
            {
                var way=Rotation(n*2*Mathf.PI/count+k.Heading)*Vector3.forward;
                Puff(at+way*.3f,way*3.2f+Vector3.up*.6f,k,size*1.35f,.55f,.62f);
            }
        }

        // From the tire smoke pool, so running costs no draw call of its own.
        void Puff(Vector3 at,Vector3 speed,SimKart k,float size,float life,float alpha)
        {
            var tint=k.Offroad?Soil:Color.white;
            tint.a=alpha;
            tireSmoke.Emit(new ParticleSystem.EmitParams {
                position=at+Vector3.up*(size*.46f),velocity=speed,startSize=size,startLifetime=life,
                rotation=at.x*97%360,angularVelocity=at.z%2>0?70:-70,startColor=tint
            },1);
        }
    }
}
