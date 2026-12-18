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
            new Color32(255,139,38,255),new Color32(179,104,255,255),new Color32(73,248,140,255),
            new Color32(255,113,168,255),new Color32(255,132,64,255),new Color32(87,227,255,255),
            new Color32(64,255,196,255),new Color32(255,104,146,255),
            new Color32(199,147,255,255),new Color32(255,194,60,255)};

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
            if(k.PulseType==SimRace.RPG)
            {
                Pop(end-Vector3.up*1.65f);
                for(int j=0;j<48;j++)
                {
                    float angle=j*Mathf.PI/24;
                    sparks[i].Emit(new ParticleSystem.EmitParams{
                        position=end, velocity=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*SimRace.BlastRadius/.32f,
                        startLifetime=.32f,startColor=tint,startSize=.43f
                    },1);
                }
                audio.Impact(true);
            }
            Rosette(i,origin+Rotation(k.Heading)*Vector3.forward,tint,5);
            if(k.PulseTarget>=0)Rosette(i,end,Color.Lerp(tint,Color.white,.6f),k.PulseType==SimRace.RPG?48:12);
        }

        // Short, straight streak with a bright tip. Only the visual moves:
        // the hit and cover checks use the same snapshot on every machine.
        void Tracer(SimKart k,Burst b,float elapsed)
        {
            bool heavy=k.PulseType==SimRace.RPG;
            float duration=heavy?.16f:k.PulseType==3?.05f:.065f;
            if(k.PulseType==0||k.PulseType>=SimRace.Slugger||elapsed>=duration)
            {
                if(b.Arc)b.Arc.enabled=false;
                return;
            }
            if(!b.Arc)
            {
                b.Arc=Parent(new GameObject("Tracer"),props).gameObject.AddComponent<LineRenderer>();
                b.Arc.useWorldSpace=true;
                b.Arc.positionCount=2;
                b.Arc.sharedMaterial=glow;
                b.Arc.numCapVertices=4;
            }
            var start=new Vector3(k.PulseX,k.PulseY+1.6f,k.PulseZ);
            var travel=b.End-start;
            float head=Mathf.Lerp(.16f,1,elapsed/duration);
            float tail=Mathf.Max(0,head-(heavy?2.6f:1.65f)/Mathf.Max(.01f,travel.magnitude));
            b.Arc.enabled=true;
            b.Arc.startColor=BadgePaint[k.PulseType];
            b.Arc.endColor=new Color(1,.96f,.64f);
            b.Arc.startWidth=heavy?.14f:.032f;
            b.Arc.endWidth=heavy?.46f:.115f;
            b.Arc.SetPosition(0,start+travel*tail);
            b.Arc.SetPosition(1,start+travel*head);
        }

        void DrawStunts()
        {
            for(int i=0;i<sim.Karts.Length;i++)
            {
                var k=sim.Karts[i];var b=bursts[i];
                float t=sim.Time;
                if(!k.Running&&t-k.SeizedAt<SimRace.GrabDuration)Snatch(i,k,t-k.SeizedAt);
                if(k.Walking&&t-k.TossedAt<SimRace.TossDuration)Eject(i,k,t-k.TossedAt);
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
                if(equipped>=SimRace.Sword)
                {
                    float phase=k.PulseType==equipped?Mathf.Clamp01((t-k.PulseAt)/(SimRace.Beat(equipped)*SimRace.Dt)):1;
                    runners[i].GetComponent<KartArtInstance>().MartialPose(b.Prop,equipped,phase,k.Shield>t);
                }
                else if(equipped==SimRace.Slugger||equipped==SimRace.Hammer)
                {
                    bool heavy=equipped==SimRace.Hammer;
                    float phase=k.PulseType==equipped?Mathf.Clamp01((t-k.PulseAt)/(heavy?.75f:.48f)):1;
                    runners[i].GetComponent<KartArtInstance>().Swing(b.Prop,phase,heavy);
                }
                else if(equipped>=0)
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
                    if(k.PulseType<SimRace.Slugger)Pulse(i,k,BadgePaint[k.PulseType]);
                    if(seat>=0)
                    {
                        bool hit=k.PulseType!=0 && k.PulseTarget>=0;
                        audio.Tone(hit?6:Mathf.Min(k.PulseType+1,7));
                        controls.Rumble(seat,hit?.46f:.16f,hit?.075f:.035f);
                    }
                }
                Tracer(k,b,t-k.PulseAt);
                if(b.Stung!=k.TaggedAt)
                {
                    b.Stung=k.TaggedAt;
                    if(seat>=0){audio.Tone(0);controls.Rumble(seat,.55f,.15f);}
                }
            }
        }
    }
}
