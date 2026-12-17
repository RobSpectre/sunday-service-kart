using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // Effects follow the fixed race clock. Pausing stops the expanding
        // rings, and no camera owns an effect visible to a split-screen rival.
        sealed class Shockwave
        {
            public SimPulse pulse;
            public LineRenderer line;
            public Transform mallet;
        }
        readonly List<Shockwave> waves=new List<Shockwave>();
        readonly float[] nextSmoke=new float[SimRace.DriverCount];
        readonly int[] lastHull=new int[SimRace.DriverCount];
        readonly float[] lastGate=new float[SimRace.DriverCount];
        readonly float[] lastRepair=new float[SimRace.DriverCount];
        readonly ParticleSystem[] smoke=new ParticleSystem[SimRace.DriverCount];
        readonly MaterialPropertyBlock wear=new MaterialPropertyBlock();
        static readonly int Scuffs=Shader.PropertyToID("_Wear");
        static readonly Color Aqua=new Color(.1f,.96f,1), Lime=new Color(.16f,1,.65f);
        int lastPulse=-1;
        int lastStormTarget=-1;

        void Worn(GameObject car,int hp)
        {
            // A chassis swap changes the renderer set. Never recolor a shared
            // material, the seated pilot, or another copy of this model.
            if(!car)return;
            foreach(var r in car.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.sharedMaterial.IsKeywordEnabled("KART_FINISH"))continue;
                r.GetPropertyBlock(wear);
                wear.SetFloat(Scuffs,1-(float)hp/SimKart.MaxHull);
                r.SetPropertyBlock(wear);
            }
        }

        void DrawWear(int i,SimKart k)
        {
            if(lastHull[i]!=k.Hull)
            {
                Worn(chassis[i],k.Hull);
                Worn(parked[i],k.Hull);
                lastHull[i]=k.Hull;
            }
            if(sim.Time<0)return;
            int index=System.Array.IndexOf(local,k);
            if(k.GateAt>lastGate[i])
            {
                lastGate[i]=k.GateAt;
                Rosette(i,shown[i]+Vector3.up,k.GateStreak>0?Aqua:charges[4],24);
                if(index>=0)audio.JumpTone(Mathf.Max(1,k.GateStreak));
            }
            if(k.RepairedAt>lastRepair[i])
            {
                lastRepair[i]=k.RepairedAt;
                Rosette(i,shown[i]+Vector3.up,Lime,37);
                if(index>=0)audio.Encore();
            }
            if(k.Running||k.Finished>=0||sim.Time<nextSmoke[i])return;
            bool critical=k.Hull<=SimKart.MaxHull/4;
            if(k.StunnedUntil>sim.Time)
            {
                nextSmoke[i]=sim.Time+.076f;
                Rosette(i,shown[i]+Vector3.up*1.65f,Aqua,13);
                return;
            }
            if(k.Hull>SimKart.MaxHull/2)return;
            nextSmoke[i]=sim.Time+(critical?.059f:.153f);
            if(!smoke[i])
            {
                var p=smoke[i]=Particles(props,false);
                p.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.Billboard;
                var main=p.main; main.gravityModifier=-.18f;
                var shape=p.shape; shape.enabled=false;
                var fade=p.colorOverLifetime;
                var g=new Gradient();
                g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.gray,1)},
                    new[]{new GradientAlphaKey(.84f,0),new GradientAlphaKey(0,1)});
                fade.color=g;fade.enabled=true;
                var growth=p.sizeOverLifetime;
                growth.enabled=true;
                growth.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.24f,1,1));
            }
            Vector3 at=shown[i]+Rotation(k.Heading)*new Vector3(-.65f,1.02f,-1.08f);
            float phase=sim.Time*17;
            smoke[i].Emit(new ParticleSystem.EmitParams{
                position=at,velocity=new Vector3(Mathf.Sin(phase),2.5f,Mathf.Cos(phase)),
                startLifetime=.91f,startSize=critical?1.47f:1.05f,rotation=phase*73,
                startColor=critical?new Color(.11f,.10f,.15f,.81f):new Color(.53f,.52f,.6f,.64f)
            },1);
            if(critical)for(int j=0;j<3;j++)
                sparks[i].Emit(new ParticleSystem.EmitParams{
                    position=at,velocity=new Vector3(3*Mathf.Sin(phase+j),4+j,2*Mathf.Cos(phase+j)),
                    startLifetime=.33f,startSize=.11f,startColor=j==1?charges[4]:charges[2]
                },1);
        }

        void StartWave(SimPulse pulse)
        {
            bool electric=pulse.Type==SimRace.Taser;
            var node=Parent(new GameObject("Impact"),props);
            var line=node.gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=true; line.sharedMaterial=glow;
            line.numCapVertices=3; line.positionCount=electric?19:65;
            var wave=new Shockwave{line=line,pulse=pulse};
            if(pulse.Type==SimRace.Mallet && !sim.Karts[pulse.Seat].Running)
                wave.mallet=Parent(KartArt.Item(SimRace.Mallet),node);
            waves.Add(wave);
            var origin=Point(pulse.At);
            Rosette(pulse.Seat,origin,electric?Aqua:pulse.Type==SimRace.Stun?charges[3]:charges[4],46);
            foreach(var player in local)
            {
                if((Position(player)-origin).sqrMagnitude>55*55)continue;
                if(pulse.Type<0)
                {
                    if(player!=sim.Karts[pulse.Seat])audio.Impact(true);
                }
                else audio.Prize(pulse.Type);
                break;
            }
        }

        void DrawWaves()
        {
            foreach(var effect in sim.Pulses)if(effect.Tick>lastPulse)StartWave(effect);
            lastPulse=sim.Tick;
            int target=-1;
            foreach(var o in sim.Items)
                if(o.Type==SimRace.Chaser && o.Target>=0 && System.Array.IndexOf(local,sim.Karts[o.Target])>=0)
                    target=o.Target;
            if(target>=0 && target!=lastStormTarget)audio.Prize(SimRace.Chaser);
            lastStormTarget=target;

            for(int i=waves.Count-1;i>=0;i--)
            {
                var w=waves[i];var p=w.pulse;
                bool bolt=p.Type==SimRace.Taser;
                float age=(sim.Tick-p.Tick)*SimRace.Dt;
                float u=age/(bolt?.30f:p.Type==SimRace.Mallet?.41f:p.Type<0?.78f:.56f);
                if(u>=1)
                {
                    Object.Destroy(w.line.gameObject);
                    waves.RemoveAt(i);
                    continue;
                }
                var center=Point(p.At);
                var tint=bolt?Aqua:p.Type==SimRace.Stun?charges[3]:p.Type==SimRace.Chaser?charges[1]:
                    p.Type==SimRace.Mallet?charges[4]:charges[2];
                Color color=Color.Lerp(Color.white,tint,Mathf.Clamp01(u*3));
                color.a=1-u*u;
                w.line.startColor=w.line.endColor=color;
                w.line.widthMultiplier=(bolt?.23f:p.Radius>15?1.63f:.58f)*(1-.94f*u);
                if(bolt)
                {
                    var start=Point(p.From);
                    for(int j=0;j<19;j++)
                    {
                        float phase=j*27.8f+sim.Tick*1.6f;
                        Vector3 wobble=new Vector3(Mathf.Sin(phase),Mathf.Cos(phase*1.7f),Mathf.Cos(phase))*.32f;
                        w.line.SetPosition(j,Vector3.Lerp(start,center,j/18f)+(j==0||j==18?Vector3.zero:wobble));
                    }
                }
                else
                {
                    float reach=p.Radius*(1-(1-u)*(1-u));
                    for(int j=0;j<=64;j++)
                    {
                        float angle=j*Mathf.PI/32;
                        var v=new Vector3(Mathf.Cos(angle)*reach,.12f*Mathf.Sin(4*angle+u*12),Mathf.Sin(angle)*reach);
                        w.line.SetPosition(j,center+v);
                    }
                    if(w.mallet)
                    {
                        var rot=Rotation(p.Yaw+u*Mathf.PI*2);
                        w.mallet.SetPositionAndRotation(shown[p.Seat]+rot*new Vector3(3,.98f+Mathf.Sin(u*3.14f),0),
                            rot*Quaternion.Euler(0,0,-27));
                        w.mallet.localScale=Vector3.one*(.55f+.83f*Mathf.Sin(u*Mathf.PI));
                    }
                }
            }
        }
    }
}
