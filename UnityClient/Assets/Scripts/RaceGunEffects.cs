using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        ParticleSystem brass;

        // An attempt consumes the cooldown even when the placement is
        // blocked. Only release the prop if this pulse made a deployment.
        bool FailedTool(SimKart k)
        {
            int i=k.Seat, tick=k.LastPulseTick;
            switch(k.PulseType)
            {
                case SimRace.Portal:return sim.Portals[i]?.Created!=tick;
                case SimRace.Spikes:return sim.Strips[i]?.Created!=tick;
                case SimRace.SnapHook:
                case SimRace.Grapple:return sim.Hooks[i]?.Created!=tick;
                case SimRace.SmokeGrenade:return sim.Smokes[i]?.Created!=tick;
                case SimRace.Claymore:return sim.Claymores[i]?.Created!=tick;
                case SimRace.SpringPad:return sim.SpringPads[i]?.Created!=tick;
                default:return false;
            }
        }

        // Start the impulse on the first presented frame of a shot, so a
        // slow GPU never skips the recoil. Simulation aim remains untouched.
        float Kick(SimKart k)
        {
            int kind=k.Find;
            if(kind!=k.PulseType || kind<0 || SimRace.Melee(kind) || kind==SimRace.Zap)return 0;
            if(SimRace.FieldTool(kind) && kind!=SimRace.SnapHook && kind!=SimRace.Grapple)return 0;
            if(SimRace.Deployable(kind) && FailedTool(k))return 0;
            float elapsed=sim.Time-bursts[k.Seat].KickAt;
            float recovery=kind==SimRace.Sniper?.36f:kind==2?.23f:kind==SimRace.RPG?.29f:
                kind==SimRace.Lever?.27f:kind==SimRace.Plasma?.18f:kind==SimRace.Portal?.28f:
                kind==SimRace.Cannon?.31f:kind==SimRace.Carbine?.096f:.078f;
            float strength=kind==SimRace.Sniper?2.12f:kind==2?1.65f:kind==SimRace.RPG?1.42f:
                kind==SimRace.Lever?1.81f:kind==SimRace.Plasma?.69f:kind==SimRace.Portal?.34f:kind==SimRace.Spikes?0:
                kind==SimRace.Cannon?1.97f:kind==SimRace.Carbine?.52f:
                kind==0?.14f:kind==SimRace.Gatling?.44f:kind==1?.36f:.63f;
            float age=Mathf.Clamp01(elapsed/recovery);
            return strength*(1-age)*(1-age);
        }

        void KickCamera(Camera camera,SimKart k,bool scope)
        {
            float impulse=Kick(k)*(scope?.26f:1);
            float lateral=Mathf.Sin(k.LastPulseTick*1.43f)*impulse;
            camera.transform.Rotate(-.78f*impulse,.19f*lateral,.32f*lateral,Space.Self);
            camera.fieldOfView+=.94f*impulse;
        }

        // The rotor coasts down when the trigger is released. Advance from
        // the race clock so replay and pause don't spin an idle weapon.
        void AimGun(int i,SimKart k,Burst b)
        {
            int kind=b.Equipped;
            float age=kind==k.PulseType?sim.Time-b.KickAt:100;
            float pitch=k.AimPitch*Rad;
            bool throwSmoke=kind==SimRace.SmokeGrenade;
            bool place=kind==SimRace.Claymore || kind==SimRace.SpringPad;
            if((throwSmoke || place || kind==SimRace.Spikes) && FailedTool(k))age=100;
            if(kind==SimRace.Spikes || place)pitch=-17-42*(1-Curve(0,.42f,age));
            if(throwSmoke)pitch=14+31*(1-Curve(0,.36f,age));
            runnerRigs[i].Carry(b.Prop,pitch,Kick(k));
            if(kind==SimRace.SnapHook || kind==SimRace.Grapple)
            {
                var hook=sim.Hooks[i];
                bool attached=hook==null || hook.Kind!=kind || sim.Tick>=hook.Expires;
                var tip=b.Prop.GetChild(0).gameObject;
                if(tip.activeSelf!=attached)tip.SetActive(attached);
            }
            else if(throwSmoke || place)
            {
                // Let go on release and draw the next tool during recovery.
                float size=throwSmoke?.7f:.81f;
                b.Prop.localScale=Vector3.one*(size*Curve(.29f,.51f,age));
            }
            else if(kind==SimRace.Gatling)
            {
                float elapsed=Mathf.Clamp(sim.Time-b.SpunAt,0,.1f);
                b.Angle=(b.Angle+elapsed*865*(1-Curve(.095f,.68f,age)))%360;
                b.SpunAt=sim.Time;
                b.Prop.GetChild(0).localRotation=Quaternion.AngleAxis(b.Angle,Vector3.right);
            }
            else if(kind==SimRace.Lever)
            {
                float cycle=Curve(.13f,.29f,age)*(1-Curve(.35f,.49f,age));
                b.Prop.GetChild(0).localRotation=Quaternion.AngleAxis(68*cycle,Vector3.forward);
            }
        }

        void EjectBrass(int kind,Vector3 breech,Vector3 side,int tick)
        {
            if(!brass)
            {
                brass=Particles(props,false);
                brass.name="Ejected shells";
                brass.Stop();
                var shape=brass.shape;shape.enabled=false;
                var main=brass.main;
                main.startSize3D=true;
                main.maxParticles=64;
                main.gravityModifier=1.75f;
                brass.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.Billboard;
                brass.Play();
            }
            float size=kind==2||kind==SimRace.Sniper||kind==SimRace.Lever?.102f:.074f;
            brass.Emit(new ParticleSystem.EmitParams{
                position=breech,velocity=side*(2+tick%5*.37f)+Vector3.up*(2.4f+tick%4*.58f),
                rotation=tick*19%360,angularVelocity=640+tick%7*114,
                startSize3D=new Vector3(size,size*2.4f,size),startLifetime=.69f,
                startColor=kind==2?new Color(.95f,.12f,.04f):new Color(1,.73f,.18f)
            },1);
        }

        void Haze(Vector3 at,Vector3 velocity,float size,float life,Color tint)
        {
            tireSmoke.Emit(new ParticleSystem.EmitParams{
                position=at,velocity=velocity,startSize=size,startLifetime=life,
                rotation=sim.Tick*107%360,angularVelocity=123,startColor=tint
            },1);
        }

        void FireGun(int i,SimKart k,Burst b,int seat)
        {
            int kind=k.PulseType;
            bool sniper=kind==SimRace.Sniper,rocket=kind==SimRace.RPG;
            bool cannon=kind==SimRace.Cannon,carbine=kind==SimRace.Carbine;
            bool heavy=sniper||rocket||kind==2||cannon||kind==SimRace.Lever;
            if(FailedTool(k))
            {
                if(seat>=0)audio.Tone(0);
                return;
            }
            Vector3 muzzle=new Vector3(k.PulseX,k.PulseY+1.6f,k.PulseZ);
            Vector3 forward=(Point(k.PulseEnd)-muzzle).normalized;
            Vector3 side=Rotation(k.Heading)*Vector3.right;
            if(kind==b.Equipped)
                muzzle=b.Prop.TransformPoint(HideoutView.Muzzle(kind));
            else muzzle+=forward;
            b.Launch=k.LastPulseTick;
            b.Muzzle=muzzle;
            if(seat<0&&!NearPlayer(muzzle,100))return;
            // If a slow frame spans multiple carbine shots, count only real
            // launches from this burst. Swaps and safe zones can interrupt it.
            int shots=1;
            if(carbine && sim.Tick-lastRoundTick>SimRace.BurstGap)
                foreach(var shot in sim.Rounds)
                    if(shot.Kind==kind && shot.Seat==i && shot.Fired>lastRoundTick &&
                        shot.Fired<k.LastPulseTick && k.LastPulseTick-shot.Fired<=2*SimRace.BurstGap)
                        shots++;
            audio.Gunshot(kind,seat>=0?1:NearPlayer(muzzle,25)?.52f:.19f,i,k.LastPulseTick,sim.Tick-lastRoundTick,shots);
            if(seat>=0)
            {
                if(heavy)controls.Motors(seat,sniper?.93f:.84f,rocket?.38f:.73f,sniper?.15f:.11f);
                else if(kind==SimRace.Plasma||kind==SimRace.Portal)controls.Motors(seat,.24f,.65f,.12f);
                else if(kind==SimRace.Gatling)controls.Motors(seat,.4f,.23f+.21f*(k.LastPulseTick&1),.053f);
                else if(kind==0)controls.Motors(seat,0,.17f,.032f);
                else controls.Motors(seat,kind==1?.15f:.29f,.48f,.038f);
            }
            if(SimRace.FieldTool(kind))
            {
                if(kind==SimRace.SnapHook || kind==SimRace.Grapple)
                    Fleck(glints,muzzle,forward*5,BadgePaint[kind],1.55f,.16f,sim.Tick);
                return;
            }
            if(kind==SimRace.Spikes)return;
            if(kind==SimRace.Plasma || kind==SimRace.Portal)
            {
                var color=BadgePaint[kind];
                Fleck(glints,muzzle,forward*4,color,2.73f,.14f,sim.Tick);
                Fleck(glints,muzzle,forward*6,Color.white,1.3f,.074f,sim.Tick);
                Haze(muzzle,forward*2,.9f,.2f,color);
                return;
            }
            if(kind==0)
            {
                Haze(muzzle,forward*3,.33f,.24f,new Color(1,1,1,.72f));
                return;
            }
            // The white centre burns out first. Stretched streaks form a
            // radial burst in the plane perpendicular to the shot.
            float power=heavy?1.28f:kind==1?.71f:.91f;
            Vector3 up=Vector3.Cross(forward,side);
            var flame=rocket?new Color(.54f,1,.53f):sniper?new Color(.72f,.94f,1):
                cannon||carbine||kind==SimRace.Lever?Color.Lerp(BadgePaint[kind],Color.white,.24f):new Color(1,.61f,.13f);
            Fleck(glints,muzzle,forward*4,flame,2.55f*power,.085f,sim.Tick);
            Fleck(glints,muzzle+forward*(.52f*power),forward*9,Color.white,1.88f*power,.051f,sim.Tick+1);
            if(heavy)Fleck(glints,muzzle+forward,forward*13,flame,1.43f,.079f,sim.Tick+2);
            Haze(muzzle,forward*3.5f,.99f*power,.073f,new Color(1,.87f,.45f,1));
            Haze(muzzle,forward*2+Vector3.up,.53f*power,.35f,new Color(.78f,.78f,.89f,.43f));
            int count=RaceGraphics.Fast?5:9;
            for(int j=0;j<count;j++)
            {
                float a=sim.Tick*.89f+j*2*Mathf.PI/count;
                Vector3 spoke=side*Mathf.Cos(a)+up*Mathf.Sin(a);
                sparks[i].Emit(new ParticleSystem.EmitParams {
                    position=muzzle,velocity=(forward*8+spoke*(6+j%3*3))*power,
                    startLifetime=.064f+j%3*.012f,startSize=.129f*power,
                    startColor=j%2==0?new Color(1,.96f,.74f):new Color(1,.46f,.041f)
                },1);
            }
            if(!rocket&&!cannon)EjectBrass(kind,muzzle-forward*(heavy?1.16f:.84f)+side*.19f,side,sim.Tick);
        }

        void BulletImpact(SimRound shot,Vector3 end)
        {
            Vector3 bounce=(Point(shot.From)-end).normalized;
            bool heavy=shot.Kind==SimRace.Sniper||shot.Kind==SimRace.Lever;
            Fleck(glints,end,bounce*3,shot.Hit?BadgePaint[shot.Kind]:Color.white,
                heavy?2.8f:1.77f,.13f,sim.Tick);
            int count=(shot.Hit?17:9)+(heavy?6:0);
            if(RaceGraphics.Fast)count/=2;
            for(int j=0;j<count;j++)
            {
                Vector3 dir=Rotation(j*2.4f+sim.Tick)*new Vector3(0,(j%5)*.39f,1);
                sparks[shot.Seat].Emit(new ParticleSystem.EmitParams{
                    position=end,velocity=(dir+bounce*.77f)*(4+j%7),
                    startLifetime=.15f+j%5*.045f,startSize=heavy?.125f:.086f,
                    startColor=j%3==0?Color.white:shot.Hit?BadgePaint[shot.Kind]:new Color(1,.61f,.11f)
                },1);
            }
            Haze(end,bounce*2+Vector3.up,heavy?1.34f:.81f,.43f,
                shot.Hit?new Color(.24f,.29f,.38f,.63f):new Color(.72f,.58f,.41f,.61f));
        }
    }
}
