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
            public LineRenderer line, echo, bolt;
            public Transform prop;
        }
        readonly List<Shockwave> waves=new List<Shockwave>();
        readonly List<MeshRenderer> wornParts=new List<MeshRenderer>(64);
        // SetPositions copies the whole line into Unity in one call. Reuse
        // these buffers for every wave, including overlapping explosions.
        readonly Vector3[] wavePoints=new Vector3[65],echoPoints=new Vector3[65];
        readonly Vector3[] stunPoints=new Vector3[19],boltPoints=new Vector3[23];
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
            car.GetComponentsInChildren(true,wornParts);
            foreach(var r in wornParts)
            {
                if(!r.sharedMaterial.IsKeywordEnabled("KART_FINISH"))continue;
                r.GetPropertyBlock(wear);
                wear.SetFloat(Scuffs,1-(float)hp/SimKart.MaxHull);
                r.SetPropertyBlock(wear);
            }
            wornParts.Clear();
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
            int index=localSlot[i];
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

        // Expanding hot lobes sit under a bright core, followed by a wider
        // ground-hugging dust ring and a slower rising column of soot.
        void Explosion(Vector3 center,float radius,int seat)
        {
            radius=Mathf.Min(radius,20);
            for(int n=0;n<60;n++)
            {
                var heading=Rotation(n*2.39996f)*Vector3.forward;
                bool dust=n>=39, smoke=n>=20 && !dust;
                float spread=dust?.29f:smoke?.08f:.044f;
                float launch=(dust?1.43f:smoke?.28f:.61f)*(1+.44f*Mathf.Sin(n*2));
                var velocity=heading*launch*radius+Vector3.up*(dust?.32f:smoke?3.5f+n%5:2+n%7);
                Color hue=dust?new Color(.74f,.53f,.32f,.42f):smoke?new Color(.17f,.13f,.21f,.69f):
                    n%3==0?new Color(1,.95f,.44f,1):new Color(1,.21f,.012f,.97f);
                tireSmoke.Emit(new ParticleSystem.EmitParams{
                    position=center+heading*radius*spread,velocity=velocity,
                    startSize=radius*(dust?.15f:smoke?.26f:.32f),rotation=97*n,
                    angularVelocity=n%2==0?88:-93,startColor=hue,
                    startLifetime=dust?.47f:smoke?1.04f+.1f*(n%5):.33f+.041f*(n%4)
                },1);
            }
            for(int j=0;j<36;j++)
            {
                float speed=.74f+.45f*Mathf.Cos(j*1.19f);
                var ray=Rotation(j*2.39996f)*new Vector3(0,j%4==0?.9f:.28f,1);
                sparks[seat].Emit(new ParticleSystem.EmitParams{
                    position=center,velocity=ray*(radius*speed*2.5f),
                    startSize=.15f+.041f*(j%5),startLifetime=.41f+(j%5)*.075f,
                    startColor=j%3==0?Color.white:charges[j%2==0?2:4]
                },1);
            }
        }

        static bool Explosive(int type)=>type==SimRace.Barrel || type==SimRace.Mine || type<0;
        static Color WavePaint(SimPulse pulse)=>pulse.Type<0?charges[2]:
            pulse.Weapon>=0?BadgePaint[pulse.Weapon]:PrizePaint(pulse.Type);

        void StartWave(SimPulse pulse)
        {
            int type=pulse.Type;
            bool electric=type==SimRace.Taser, blast=Explosive(type);
            var line=Ribbon(props,"Impact",electric?stunPoints.Length:wavePoints.Length);
            var node=line.transform;
            var wave=new Shockwave{line=line,pulse=pulse};
            if(type==6 || type==SimRace.Mallet && pulse.Weapon<0)
                wave.prop=Parent(KartArt.Item(type),node);
            if(type==SimRace.Chaser)wave.bolt=Ribbon(node,"Cloud strike",boltPoints.Length);
            if(blast || type==6 || type==SimRace.Stun || type==SimRace.Chaser || electric)
                wave.echo=Ribbon(node,electric?"Arc core":"Wave front",line.positionCount);
            if(type==SimRace.Mallet && pulse.Weapon>=0)
            {
                line.startWidth=.08f;
                line.endWidth=1;
            }
            waves.Add(wave);
            var origin=Point(pulse.At);
            Scatter(origin,WavePaint(pulse),blast?62:type<13?24:39,blast?1.86f:1.24f);
            if(blast)
            {
                if(type>=0)Pop(origin-Vector3.up*1.65f);
                Explosion(origin,pulse.Radius,pulse.Seat);
            }
            foreach(var player in local)
            {
                if((Position(player)-origin).sqrMagnitude>55*55)continue;
                if(blast)
                {
                    if(type>=0 || player!=sim.Karts[pulse.Seat])audio.Impact(true);
                }
                else if(SimRace.SportsGear(pulse.Weapon))audio.SportsSwing(pulse.Weapon,pulse.Connected);
                else if(type==SimRace.Mallet && pulse.Weapon>=SimRace.Sword)audio.Clang();
                else audio.Prize(type);
                break;
            }
        }

        void Lightning(LineRenderer line,LineRenderer core,Vector3 from,Vector3 to,float width,float wobble)
        {
            line.widthMultiplier=width;
            if(core)
            {
                core.widthMultiplier=.39f*width;
                core.startColor=core.endColor=Color.white;
            }
            var points=core?stunPoints:boltPoints;
            for(int j=0;j<points.Length;j++)
            {
                float t=(float)j/(points.Length-1), phase=j*27.8f+(sim.Tick/3)*1.6f;
                var jitter=new Vector3(Mathf.Sin(phase),Mathf.Cos(phase*1.7f),Mathf.Cos(phase));
                points[j]=Vector3.Lerp(from,to,t)+jitter*(wobble*Mathf.Sin(t*Mathf.PI));
            }
            line.SetPositions(points);
            if(core)core.SetPositions(points);
        }

        void DrawWaves()
        {
            foreach(var effect in sim.Pulses)if(effect.Tick>lastPulse)StartWave(effect);
            lastPulse=sim.Tick;
            int target=-1;
            foreach(var o in sim.Items)
                if(o.Type==SimRace.Chaser && o.Target>=0 && localSlot[o.Target]>=0)
                    target=o.Target;
            if(target>=0 && target!=lastStormTarget)audio.Prize(SimRace.Chaser);
            lastStormTarget=target;

            for(int i=waves.Count-1;i>=0;i--)
            {
                var w=waves[i];var p=w.pulse;
                bool bolt=p.Type==SimRace.Taser;
                bool melee=p.Weapon>=0;
                float age=(sim.Tick-p.Tick)*SimRace.Dt;
                float u=age/(bolt?.26f:melee?Mathf.Min(.37f,SimRace.Beat(p.Weapon)*SimRace.Dt):
                    p.Type==SimRace.Mallet?.41f:Explosive(p.Type)?.78f:p.Radius<4?.26f:.56f);
                if(u>=1)
                {
                    Object.Destroy(w.line.gameObject);
                    waves.RemoveAt(i);
                    continue;
                }
                var center=Point(p.At);
                var tint=WavePaint(p);
                Color color=Color.Lerp(Color.white,tint,Mathf.Clamp01(u*4));
                color.a=1-u*u;
                w.line.startColor=w.line.endColor=color;
                float width=(p.Radius>15?1.06f:melee?.54f:p.Radius<4?.28f:.58f)*(1-.94f*u);
                w.line.widthMultiplier=width;
                if(bolt)
                {
                    Lightning(w.line,w.echo,Point(p.From),center,.27f*(1-u),.45f);
                    continue;
                }
                if(w.bolt)
                {
                    w.bolt.startColor=charges[1];
                    w.bolt.endColor=Color.white;
                    Lightning(w.bolt,null,center+Vector3.up*27,center,1.31f*Mathf.Max(0,1-1.63f*u),1.35f);
                }
                float reach=p.Radius*(1-(1-u)*(1-u));
                if(melee)reach=p.Radius*(.41f+.59f*Curve(0,.75f,u));
                if(w.echo)
                {
                    w.echo.widthMultiplier=width*.51f;
                    w.echo.startColor=w.echo.endColor=new Color(1,.95f,.84f,(1-u)*.8f);
                }
                // On-foot trails stop at the actual cone. A katana cuts on
                // the diagonal, a bo sweeps flat, the kart mallet goes around.
                float arc=melee?Mathf.Acos(SimRace.SwingCone(p.Weapon)):Mathf.PI;
                float sweep=melee?Curve(.02f,.59f,u):1;
                float tail=melee?Curve(.44f,1,u):0;
                bool echo=w.echo;
                for(int j=0;j<wavePoints.Length;j++)
                {
                    float angle=p.Yaw+arc*(1-2*Mathf.Lerp(tail,sweep,(float)j/(wavePoints.Length-1)));
                    float h=p.Weapon==SimRace.HockeyStick?-.57f:
                        p.Weapon==SimRace.GolfClub?.18f-1.12f*Mathf.Sin(angle-p.Yaw):
                        melee?(p.Weapon==SimRace.Katana?1.27f:.27f)*Mathf.Sin(angle-p.Yaw):
                        .12f*Mathf.Sin(4*angle+u*12);
                    var v=new Vector3(Mathf.Sin(angle)*reach,h,Mathf.Cos(angle)*reach);
                    wavePoints[j]=center+v;
                    if(echo)echoPoints[j]=center+v*(.92f-.25f*u)+Vector3.up*(.12f+u*.52f);
                }
                w.line.SetPositions(wavePoints);
                if(echo)w.echo.SetPositions(echoPoints);
                if(w.prop && p.Type==6)
                {
                    float lift=Mathf.Sin(u*Mathf.PI);
                    w.prop.SetPositionAndRotation(shown[p.Seat]+Vector3.up*(2.39f+.77f*lift),
                        Rotation(p.Yaw)*Quaternion.Euler(0,180,36*Mathf.Sin(u*19)));
                    w.prop.localScale=Vector3.one*(.54f+.68f*lift)*(1-Curve(.67f,1,u));
                }
                else if(w.prop)
                {
                    var rot=Rotation(p.Yaw+u*Mathf.PI*2);
                    w.prop.SetPositionAndRotation(shown[p.Seat]+rot*new Vector3(3,.98f+Mathf.Sin(u*3.14f),0),
                        rot*Quaternion.Euler(0,0,-27));
                    w.prop.localScale=Vector3.one*(.55f+.83f*Mathf.Sin(u*Mathf.PI));
                }
            }
        }
    }
}
