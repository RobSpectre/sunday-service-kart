using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        HideoutView hideouts;
        sealed class Burst
        {
            public Transform Prop;
            public int Equipped=-1, Launch=-1;
            public Vector3 Muzzle;
            public float Angle, SpunAt, KickAt=-100;
            public float Found=-100, Fired=-100, Stung=-100, Snatched=-100, Released=-100;
        }
        Burst[] bursts;
        static float Curve(float start,float end,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
        static Vector3 Hips(SimKart k)=>Position(k)+Vector3.up*1.957f;
        internal static readonly Color[] BadgePaint=new Color[SimRace.WeaponCount] {
            new Color32(255,249,233,255),new Color32(36,199,255,255),
            new Color32(255,139,38,255),new Color32(179,104,255,255),new Color32(73,248,140,255),
            new Color32(255,113,168,255),new Color32(255,132,64,255),new Color32(87,227,255,255),
            new Color32(64,255,196,255),new Color32(255,104,146,255),
            new Color32(199,147,255,255),new Color32(255,194,60,255),
            new Color32(66,255,208,255),new Color32(255,92,38,255),
            new Color32(255,57,142,255),new Color32(209,255,54,255),
            new Color32(255,203,96,255),new Color32(52,234,255,255),
            new Color32(161,88,255,255),new Color32(255,114,0,255),
            new Color32(141,239,67,255),new Color32(80,188,255,255),new Color32(255,89,99,255),
            new Color32(255,157,53,255),new Color32(55,246,227,255),new Color32(189,194,255,255),
            new Color32(255,87,55,255),new Color32(255,220,36,255)};

        void Snatch(int i,SimKart k,float t)
        {
            var rig=bodies[i];
            Transform seat=rig.Seat;
            float grab=Curve(0,.21f,t), tug=Curve(.23f,.43f,t), vault=Curve(.39f,SimRace.GrabDuration,t);
            float side=k.GrabSide;
            var start=new Vector3(k.GrabX,k.GrabY+1.957f,k.GrabZ);
            // Plant a foot on the sill, reach in, pull back, then vault
            // behind the departing rival and drop into the empty seat.
            Vector3 ledge=seat.position+seat.rotation*new Vector3(side*(1.22f+.58f*tug),
                .2f+.31f*tug,-.17f-.94f*tug);
            Vector3 hip=Vector3.Lerp(Vector3.Lerp(start,ledge,grab),seat.position,vault);
            hip.y+=.44f*Mathf.Sin(grab*Mathf.PI)+1.14f*Mathf.Sin(vault*Mathf.PI);
            Quaternion face=seat.rotation*Quaternion.Euler(23*grab-46*tug,-side*(87-43*tug),-side*13*tug);
            rig.Stunt(hip,Quaternion.Slerp(face,seat.rotation,vault),vault<.68f,
                Curve(0,.13f,t)*(1-Curve(.39f,.68f,t)),0);
        }

        void Eject(int i,SimKart k,float t)
        {
            bool grab=k.PulledBy>=0;
            Transform seat=grab?bodies[k.PulledBy].Seat:parked[i].transform.Find("seat");
            if(!seat)return;
            float side=k.GrabSide;
            float tug=grab?Curve(.19f,.42f,t):0;
            float u=Mathf.InverseLerp(grab?.37f:0,SimRace.TossDuration,t);
            float wave=Mathf.Sin(u*Mathf.PI);
            Vector3 lifted=seat.position+seat.rotation*new Vector3(side*.95f*tug,.73f*tug,.33f*tug);
            Vector3 hip=Vector3.Lerp(lifted,Hips(k),u)+Vector3.up*(wave*(grab?2.05f:2.95f))
                +seat.right*(wave*side*1.03f);
            float spin=Curve(.01f,.96f,u);
            Quaternion turn=Quaternion.Euler(-14*wave,-side*48*tug*(1-u),side*(350*spin+10*spin*spin-25*tug*(1-u)));
            var runner=runnerRigs[i];
            runner.Stunt(hip,Quaternion.Slerp(seat.rotation,Rotation(k.Heading),u)*turn,tug>.5f||u>.04f,0,
                Mathf.Max(tug*(1-u),wave));
            // The contact shadow follows the tumbling driver to the ground.
            shadow[i].transform.position=new Vector3(hip.x,k.Y+.095f,hip.z);
            if(u>.01f&&bursts[i].Released!=k.TossedAt)
            {
                bursts[i].Released=k.TossedAt;
                Rosette(i,hip,charges[4],17);
                if(localSlot[i]>=0||grab&&localSlot[k.PulledBy]>=0)
                    audio.JumpTone(2);
            }
        }

        void StuntCamera(SimKart k,Camera cam,Vector3 forward,Vector3 right,float sign)
        {
            float toss=sim.Time-k.TossedAt, grab=sim.Time-k.SeizedAt;
            if(toss>=SimRace.TossDuration && grab>=SimRace.GrabDuration)return;
            bool flying=toss<grab;
            float t=flying?toss:grab;
            float duration=flying?SimRace.TossDuration:SimRace.GrabDuration;
            float arc=Curve(0,.19f,t)*(1-Curve(duration-.32f,duration,t));
            Vector3 point=Position(k);
            if(flying && k.PulledBy>=0)point=Vector3.Lerp(point,Position(sim.Karts[k.PulledBy]),.6f);
            else if(!flying)
            {
                Vector3 from=new Vector3(k.GrabX,k.GrabY,k.GrabZ);
                cam.transform.position+=(from-point)*(1-Curve(0,.21f,t));
            }
            Vector3 eye=point-forward*(8.1f*sign)-right*(k.GrabSide*5.35f)+Vector3.up*4.22f;
            Vector3 focus=point+Vector3.up*2.24f+right*(k.GrabSide*.98f);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position,eye,arc),
                Quaternion.Slerp(cam.transform.rotation,Quaternion.LookRotation(focus-eye),arc));
            cam.fieldOfView+=7*arc;
        }

        // Shared world-space particles for colored flashes and impacts.
        void Rosette(int i,Vector3 at,Color tint,int points)
        {
            for(int j=0;j<points;j++)
            {
                float angle=j*(Mathf.PI*2/points);
                Vector3 v=new Vector3(Mathf.Sin(angle),.39f+.6f*(j%2),Mathf.Cos(angle));
                sparks[i].Emit(new ParticleSystem.EmitParams {
                    position=at,velocity=v*(4+j%4),startLifetime=.19f+.035f*(j%5),
                    startSize=.16f+.07f*(j%3),startColor=j%3==0?Color.white:tint
                },1);
            }
        }

        // Projectiles can overlap, including several pellets from one
        // shotgun blast. Reuse streaks instead of allocating at the fire rate.
        readonly System.Collections.Generic.List<LineRenderer> streaks =
            new System.Collections.Generic.List<LineRenderer>();
        int lastRoundTick = -1;
        int activeStreaks;

        void PlasmaFlash(Vector3 point)
        {
            var cyan=BadgePaint[SimRace.Plasma];
            Fleck(glints,point,Vector3.zero,cyan,5.2f,.27f,sim.Tick);
            Fleck(glints,point,Vector3.zero,Color.white,2.7f,.15f,sim.Tick);
            int count=RaceGraphics.Fast?12:20;
            for(int j=0;j<count;j++)
            {
                var outwards=Rotation(j*2*Mathf.PI/count)*Vector3.forward;
                Fleck(glints,point,outwards*(SimRace.PlasmaRadius/.25f),cyan,.77f,.25f,j);
            }
        }

        void DrawRounds()
        {
            if(lastRoundTick==sim.Tick)return;
            int used=0;
            foreach(var shot in sim.Rounds)
            {
                bool rocket=shot.Kind==SimRace.RPG;
                bool plasma=shot.Kind==SimRace.Plasma;
                var end=Point(shot.At);
                if(shot.PiercedSeat>=0 && shot.PierceTick>lastRoundTick)
                    Scatter(Position(sim.Karts[shot.PiercedSeat])+Vector3.up*1.5f,BadgePaint[shot.Kind],16);
                if(shot.Ended>lastRoundTick && shot.Ended!=0)
                {
                    if(plasma) PlasmaFlash(end);
                    else if(rocket)
                    {
                        Explosion(end,SimRace.BlastRadius,shot.Seat);
                        Scatter(end,BadgePaint[shot.Kind],44,1.5f);
                        if(NearPlayer(end,90))audio.Impact(true);
                    }
                    else if(shot.Contact) BulletImpact(shot,end);
                }
                if(shot.Fired==sim.Tick) continue;
                if(plasma && shot.Ended==0 && sim.Tick!=lastRoundTick)
                {
                    Fleck(glints,end,Vector3.zero,BadgePaint[shot.Kind],1.65f,.089f,sim.Tick);
                    Fleck(glints,end,Vector3.zero,Color.white,.72f,.058f,sim.Tick);
                }
                if(rocket && shot.Ended==0 && sim.Tick!=lastRoundTick)
                {
                    Haze(end,Vector3.up,.63f,.51f,new Color(.48f,.46f,.53f,.71f));
                    Haze(end,Vector3.zero,.52f,.095f,new Color(1,.56f,.08f));
                }
                if(used==streaks.Count)
                {
                    var arc=Parent(new GameObject("Tracer"),props).gameObject.AddComponent<LineRenderer>();
                    arc.useWorldSpace=true;
                    arc.positionCount=2;
                    arc.sharedMaterial=glow;
                    arc.numCapVertices=2;
                    streaks.Add(arc);
                }
                var line=streaks[used++];
                if(used>activeStreaks)line.enabled=true;
                float strength=shot.Ended==0 ? 1 : Mathf.Clamp01(1-(sim.Tick-shot.Ended)/(float)SimRace.TrailTicks);
                float width=rocket?.39f:plasma?.47f:shot.Kind==SimRace.Sniper?.16f:
                    shot.Kind==SimRace.Cannon||shot.Kind==SimRace.Lever?.14f:shot.Kind==2?.069f:.094f;
                // Retain a bright core at distance. The tail fades and retracts on impact.
                if(!rocket&&!plasma)width*=1+Mathf.Min(2.5f,(SimRace.Reach(shot.Kind)-shot.Remaining)*.009f);
                Color tail=BadgePaint[shot.Kind];tail.a=.13f*strength;
                line.startColor=tail;
                line.endColor=new Color(1,.96f,.71f,strength);
                line.startWidth=width*.21f*strength;
                line.endWidth=width*strength;
                // Attach the first three ticks to the launch muzzle, then
                // draw a short trailing line behind the projectile.
                var burst=bursts[shot.Seat];
                int step=(shot.Ended==0?sim.Tick:shot.Ended)-shot.Fired;
                var start=Point(shot.From);
                if(!rocket)
                {
                    if(step<=3 && burst.Launch==shot.Fired)start=burst.Muzzle;
                    else if(step>1)start+=(start-end)*Mathf.Min(step-1,2);
                }
                line.SetPosition(0,Vector3.Lerp(end,start,strength));
                line.SetPosition(1,end);
            }
            for(int j=used;j<activeStreaks;j++)streaks[j].enabled=false;
            activeStreaks=used;
            lastRoundTick=sim.Tick;
        }

        void DrawStunts()
        {
            for(int i=0;i<sim.Karts.Length;i++)
            {
                var k=sim.Karts[i];var b=bursts[i];
                float t=sim.Time;
                if(!k.Running&&t-k.SeizedAt<SimRace.GrabDuration)Snatch(i,k,t-k.SeizedAt);
                if(k.Running&&(k.PulledBy>=0||k.Walking)&&t-k.TossedAt<SimRace.TossDuration)Eject(i,k,t-k.TossedAt);
                int equipped=k.Running && !k.Down && t-k.TossedAt>=SimRace.TossDuration ? k.Find : -1;
                if(equipped!=b.Equipped)
                {
                    if(b.Prop)Object.Destroy(b.Prop.gameObject);
                    b.Equipped=equipped;
                    if(equipped>=0)
                    {
                        b.Prop=hideouts.Equip(equipped,runners[i].transform);
                        b.Prop.localScale=Vector3.one*(equipped>=SimRace.Slugger?.95f:.73f);
                    }
                }
                if(b.Fired!=k.PulseAt)b.KickAt=t;
                if(equipped>=0)
                {
                    if(b.Prop.gameObject.activeSelf==k.Rolling)b.Prop.gameObject.SetActive(!k.Rolling);
                    if(k.Rolling)equipped=-1;
                }
                if(equipped>=SimRace.Sword && equipped<=SimRace.Bo)
                {
                    float phase=k.PulseType==equipped?Mathf.Clamp01((t-k.PulseAt)/(SimRace.Beat(equipped)*SimRace.Dt)):1;
                    runnerRigs[i].MartialPose(b.Prop,equipped,phase,k.Shield>t);
                }
                else if(SimRace.Melee(equipped))
                {
                    float duration=equipped==SimRace.Hammer?.75f:equipped==SimRace.Slugger?.48f:SimRace.Beat(equipped)*SimRace.Dt;
                    float phase=k.PulseType==equipped?Mathf.Clamp01((t-k.PulseAt)/duration):1;
                    runnerRigs[i].Swing(b.Prop,phase,equipped);
                }
                else if(equipped>=0)
                    AimGun(i,k,b);
                int seat=localSlot[i];
                if(b.Snatched!=k.SeizedAt)
                {
                    b.Snatched=k.SeizedAt;
                    if(seat>=0){audio.Clang();controls.Rumble(seat,.7f,.16f);}
                }
                if(b.Found!=k.FoundAt)
                {
                    b.Found=k.FoundAt;
                    if(k.Find>=0)Scatter(Hips(k),BadgePaint[k.Find],30);
                    if(seat>=0){audio.Tone(7);controls.Rumble(seat,.32f,.16f);}
                }
                if(b.Fired!=k.PulseAt)
                {
                    b.Fired=k.PulseAt;
                    if(!SimRace.Melee(k.PulseType) && k.PulseType!=SimRace.Zap)
                        FireGun(i,k,b,seat);
                    else if(seat>=0)
                    {
                        bool hit=k.PulseType!=0 && k.PulseTarget>=0;
                        if(!SimRace.SportsGear(k.PulseType))audio.Tone(hit?6:Mathf.Min(k.PulseType+1,7));
                        bool slam=hit && k.PulseType==SimRace.WireBat;
                        controls.Rumble(seat,slam?.8f:hit?.46f:.16f,slam?.13f:hit?.075f:.035f);
                    }
                }
                int feedback=k.FeedbackSince(lastRoundTick);
                if(seat>=0 && feedback>0)
                {
                    audio.GunHit(feedback);
                    controls.Motors(seat,feedback==3?.86f:.2f,feedback==1?.69f:1,feedback==3?.14f:.058f);
                }
                if(b.Stung!=k.TaggedAt)
                {
                    b.Stung=k.TaggedAt;
                    if(seat>=0){audio.Tone(0);controls.Rumble(seat,.55f,.15f);}
                }
            }
            DrawRounds();
        }
    }
}
