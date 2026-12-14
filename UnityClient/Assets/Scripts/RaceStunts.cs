using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        HideoutView hideouts;
        sealed class Burst
        {
            public LineRenderer Arc;
            public Transform Prop;
            public int Equipped=-1;
            public Vector3 End;
            public float Found=-100, Fired=-100, Stung=-100, Snatched=-100, Released=-100;
        }
        Burst[] bursts;
        static float Curve(float start,float end,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
        static Vector3 Hips(SimKart k)=>Position(k)+Vector3.up*1.957f;
        internal static readonly Color[] BadgePaint={
            new Color32(255,249,233,255),new Color32(36,199,255,255),
            new Color32(255,139,38,255),new Color32(179,104,255,255)};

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
            var runner=runners[i].GetComponent<KartArtInstance>();
            runner.Stunt(hip,Quaternion.Slerp(seat.rotation,Rotation(k.Heading),u)*turn,tug>.5f||u>.04f,0,
                Mathf.Max(tug*(1-u),wave));
            // The contact shadow follows the tumbling driver to the ground.
            shadow[i].transform.position=new Vector3(hip.x,k.Y+.095f,hip.z);
            if(u>.01f&&bursts[i].Released!=k.TossedAt)
            {
                bursts[i].Released=k.TossedAt;
                Rosette(i,hip,charges[4],17);
                if(System.Array.IndexOf(local,k)>=0||grab&&System.Array.IndexOf(local,sim.Karts[k.PulledBy])>=0)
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

        void Pulse(int i,SimKart k,Color tint)
        {
            Vector3 origin=new Vector3(k.PulseX,k.PulseY+1.6f,k.PulseZ);
            if(k.PulseType==0) { Rosette(i,origin+Rotation(k.Heading)*Vector3.forward,tint,12);return; }
            // The burst and its reticle use the same sampled endpoint,
            // including a free-aim miss with no rival.
            Vector3 end=new Vector3(k.PulseEnd.X,k.PulseEnd.Y,k.PulseEnd.Z);
            bursts[i].End=end;
            Vector3 across=Vector3.Cross((end-origin).normalized,Vector3.up);
            int n=k.PulseType==1?15:k.PulseType==2?36:27;
            for(int j=0;j<n;j++)
            {
                float t=(float)j/n, a=t*14+sim.Time*8;
                float spread=Mathf.Sin(Mathf.PI*t)*(k.PulseType==2?.74f:.095f);
                var p=Vector3.Lerp(origin,end,t)+spread*(Mathf.Sin(a)*across+(1+Mathf.Cos(a))*Vector3.up);
                sparks[i].Emit(new ParticleSystem.EmitParams{
                    position=p,velocity=Vector3.up*.7f,startLifetime=.06f+.13f*t,
                    startSize=j%3==0?.31f:.18f,startColor=j%3==0?tint:Color.Lerp(tint,Color.white,.45f)
                },1);
            }
            bool hit=k.PulseTarget>=0;
            Rosette(i,end,hit?Color.Lerp(tint,Color.white,.5f):tint,hit?24:6);
            if(hit)Rosette(i,end+Vector3.up*.4f,new Color(1,.78f,.13f),12);
        }

        // Drive the main arc from the race clock. Unity's particle time can
        // advance by a whole effect lifetime on a slow display or room catch-up.
        void Ribbon(SimKart k,Burst b,float elapsed)
        {
            const int segments=24;
            float duration=k.PulseType==2?.22f:k.PulseType==1?.1f:.08f;
            if(k.PulseType==0||elapsed>=duration)
            {
                if(b.Arc&&b.Arc.enabled)b.Arc.enabled=false;
                return;
            }
            if(!b.Arc)
            {
                b.Arc=Parent(new GameObject("Comet"),props).gameObject.AddComponent<LineRenderer>();
                b.Arc.useWorldSpace=true;
                b.Arc.positionCount=segments+1;
                b.Arc.sharedMaterial=glow;
                b.Arc.numCornerVertices=2;
                b.Arc.numCapVertices=3;
                b.Arc.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.55f,.4f),
                    new Keyframe(.94f,1),new Keyframe(1,0));
            }
            float u=elapsed/duration;
            b.Arc.enabled=true;
            var color=BadgePaint[k.PulseType];
            b.Arc.startColor=new Color(color.r,color.g,color.b,.67f);
            b.Arc.endColor=Color.Lerp(color,Color.white,.7f);
            b.Arc.widthMultiplier=(k.PulseType==2?.45f:.29f)*(1-Curve(.57f,1,u));
            var p=new Vector3(k.PulseX,k.PulseY+1.65f,k.PulseZ);
            var end=b.End;
            Vector3 side=Vector3.Cross((end-p).normalized,Vector3.up);
            p-=side*.6f;
            float tail=Curve(.05f,1,u),head=.33f+.67f*Curve(0,.48f,u);
            for(int j=0;j<=segments;j++)
            {
                float t=Mathf.Lerp(tail,head,(float)j/segments);
                float angle=15*t-9*u;
                Vector3 bend=side*(.045f*Mathf.Sin(angle));
                b.Arc.SetPosition(j,Vector3.Lerp(p,end,t)+Mathf.Sin(Mathf.PI*t)*bend);
            }
        }

        void DrawStunts()
        {
            for(int i=0;i<sim.Karts.Length;i++)
            {
                var k=sim.Karts[i];var b=bursts[i];
                float t=sim.Time;
                if(!k.Running&&t-k.SeizedAt<SimRace.GrabDuration)Snatch(i,k,t-k.SeizedAt);
                if(k.Walking&&t-k.TossedAt<SimRace.TossDuration)Eject(i,k,t-k.TossedAt);
                int equipped=k.Running && t-k.TossedAt>=SimRace.TossDuration ? k.Find : -1;
                if(equipped!=b.Equipped)
                {
                    if(b.Prop)Object.Destroy(b.Prop.gameObject);
                    b.Equipped=equipped;
                    if(equipped>=0)
                    {
                        b.Prop=hideouts.Equip(equipped,runners[i].transform);
                        b.Prop.localScale=Vector3.one*.73f;
                    }
                }
                if(equipped>=0)
                    runners[i].GetComponent<KartArtInstance>().Carry(b.Prop,k.AimPitch*Rad,
                        Mathf.Clamp01(1-(t-k.PulseAt)*18));
                int seat=System.Array.IndexOf(local,k);
                if(b.Snatched!=k.SeizedAt)
                {
                    b.Snatched=k.SeizedAt;
                    if(seat>=0){audio.Clang();controls.Rumble(seat,.7f,.16f);}
                }
                if(b.Found!=k.FoundAt)
                {
                    b.Found=k.FoundAt;
                    if(k.Find>=0)Rosette(i,Hips(k),BadgePaint[k.Find],30);
                    if(seat>=0){audio.Tone(7);controls.Rumble(seat,.32f,.16f);}
                }
                if(b.Fired!=k.PulseAt)
                {
                    b.Fired=k.PulseAt;
                    Pulse(i,k,BadgePaint[k.PulseType]);
                    if(seat>=0)
                    {
                        bool hit=k.PulseType!=0 && k.PulseTarget>=0;
                        audio.Tone(hit?6:k.PulseType+1);
                        controls.Rumble(seat,hit?.46f:.16f,hit?.075f:.035f);
                    }
                }
                Ribbon(k,b,t-k.PulseAt);
                if(b.Stung!=k.TaggedAt)
                {
                    b.Stung=k.TaggedAt;
                    if(seat>=0){audio.Tone(0);controls.Rumble(seat,.55f,.15f);}
                }
            }
        }
    }
}
