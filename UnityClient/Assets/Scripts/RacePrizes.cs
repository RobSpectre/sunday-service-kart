using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    // Use the same rounded toy parts and enamel colours as the party
    // stations. No extra archive or legacy equipment is needed in a race.
    sealed partial class PartyArt
    {
        internal static Mesh Prize(int type,List<Mesh> owned)
        {
            var b=new Builder();
            var zero=Vector3.zero;
            var up=Vector3.up;
            var brown=new Color32(151,83,42,255);
            switch(type)
            {
                case 0:
                    b.Block(zero,Vector3.one*1.24f,.21f,Violet);
                    b.Star(Vector3.back*.63f,.54f,true);
                    break;
                case 1:
                case SimRace.Puddle:
                    var tint=type==1?brown:Pink;
                    b.Oval(zero,new Vector3(2.4f,.11f,2.2f),tint);
                    for(int i=0;i<7;i++)
                    {
                        var at=Quaternion.Euler(0,i*51,0)*Vector3.forward*1.92f;
                        b.Oval(at,new Vector3(1.07f,.1f,.88f),tint);
                        b.Oval(at+up*.1f,new Vector3(.22f,.04f,.09f),type==1?Orange:Cream);
                    }
                    break;
                case 2:
                    for(int i=0;i<7;i++)
                        b.Oval(zero,new Vector3(.14f,.72f,.46f),i%2==0?Gold:brown,10,6,26*i);
                    break;
                case 4:
                    b.Oval(zero,new Vector3(.56f,.65f,.56f),Cream);
                    b.Oval(up*.61f,new Vector3(.14f,.28f,.39f),Pink);
                    b.Oval(Vector3.forward*.55f,new Vector3(.19f,.11f,.22f),Orange);
                    for(int i=-1;i<=1;i+=2)
                    {
                        b.Oval(new Vector3(i*.24f,.2f,.49f),Vector3.one*.075f,Navy);
                        b.Oval(new Vector3(i*.54f,0,0),new Vector3(.31f,.16f,.42f),Gold);
                    }
                    break;
                case 7:
                    b.Oval(zero,new Vector3(.21f,.23f,.52f),Gold);
                    b.Oval(Vector3.back*.25f,new Vector3(.24f,.26f,.27f),Mint);
                    break;
                case 8:
                    for(int i=0;i<6;i++)
                        b.Oval(new Vector3(.21f*Mathf.Sin(i*2),i*.45f,0),
                            new Vector3(.4f+.26f*i,.34f,.4f+.26f*i),i%2==0?Cyan:Cream);
                    break;
                case 11:
                    b.Oval(zero,new Vector3(.42f,.69f,.39f),Mint);
                    b.Oval(up*.69f,Vector3.one*.23f,Pink);
                    for(int i=-1;i<=1;i+=2)
                        b.Oval(new Vector3(i*.41f,.12f,0),new Vector3(.18f,.39f,.19f),Mint,10,6,-i*34);
                    break;
                case 12:
                    for(int i=0;i<8;i++)
                        b.Oval(Quaternion.Euler(0,45*i,0)*Vector3.forward*.33f,
                            new Vector3(.35f,.6f,.35f),i%2==0?Orange:Gold);
                    b.Block(up*.62f,new Vector3(.19f,.31f,.19f),.05f,Mint,12);
                    break;
                case SimRace.Barrel:
                    b.Block(zero,new Vector3(.95f,1.22f,.95f),.24f,Cyan);
                    for(int i=-1;i<=1;i+=2)
                        b.Block(up*(.39f*i),new Vector3(1,.16f,1),.07f,Gold);
                    break;
                case SimRace.Chaser:
                    b.Oval(zero,new Vector3(1.7f,.77f,1.15f),Violet);
                    b.Oval(up*.56f,Vector3.one*.89f,Cyan);
                    b.Star(Vector3.back*1.13f,.74f,true);
                    break;
                default:
                    b.Oval(zero,new Vector3(.51f,.59f,.51f),Pink);
                    b.Star(Vector3.back*.51f,.38f,false);
                    break;
            }
            return b.Finish(SimRace.ItemNames[type],owned);
        }
    }

    sealed partial class RaceWorld
    {
        static readonly Color Aqua=new Color(.1f,.96f,1), Lime=new Color(.16f,1,.65f);
        static Color PrizePaint(int type)=>type==10?Aqua:type==5?Lime:charges[4];

        LineRenderer Ribbon(Transform parent,string name,int count,bool worldSpace=true)
        {
            var line=Parent(new GameObject(name),parent).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial=glow;
            line.useWorldSpace=worldSpace;
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.positionCount=count;
            line.numCapVertices=3;
            return line;
        }

        LineRenderer Hoop(Transform parent,string name,int count=40)
        {
            var line=Ribbon(parent,name,count,false);
            line.loop=true;
            for(int j=0;j<count;j++)
            {
                float a=j*(2*Mathf.PI/count);
                line.SetPosition(j,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)));
            }
            return line;
        }

        readonly List<Mesh> prizeModels=new List<Mesh>();
        readonly Mesh[] prizeByType=new Mesh[SimRace.ItemNames.Length];
        readonly List<MeshFilter> toys=new List<MeshFilter>();
        Material toyPaint;

        void DrawPrizes()
        {
            int count=0;
            foreach(var o in sim.Items)
            {
                var at=new Vector3(o.X,o.Y,o.Z);
                if(!NearPlayer(at,165))continue;
                if(count==toys.Count)
                {
                    if(!toyPaint)toyPaint=new Material(Resources.Load<Shader>("PartyPlastic"));
                    var node=Parent(new GameObject("Kart prize"),props).gameObject;
                    var renderer=node.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=toyPaint;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                    toys.Add(node.AddComponent<MeshFilter>());
                }
                var toy=toys[count++];
                if(!toy.gameObject.activeSelf)toy.gameObject.SetActive(true);
                int type=o.Type;
                if(!prizeByType[type])prizeByType[type]=PartyArt.Prize(type,prizeModels);
                if(toy.sharedMesh!=prizeByType[type])toy.sharedMesh=prizeByType[type];
                bool ground=type==1 || type==SimRace.Puddle;
                var tilt=ground?sim.TerrainPose(o.X,o.Z,o.Yaw,o.Y):default;
                float spin=type==2 || type==12 || type==0?o.Age*387:0;
                toy.transform.SetPositionAndRotation(at,Quaternion.Euler(tilt.Pitch*Rad+spin,
                    o.Yaw*Rad+(type==8?o.Age*590:0),tilt.Roll*Rad));
                if(!ground)Twinkle(at,paintColors[sim.Karts[o.Owner].Id],.85f,type);
            }
            for(int i=count;i<toys.Count;i++)if(toys[i].gameObject.activeSelf)toys[i].gameObject.SetActive(false);
        }

        readonly float[] uses=new float[SimRace.GridSize], lastGate=new float[SimRace.GridSize];
        readonly LineRenderer[,] orbit=new LineRenderer[SimRace.GridSize,2];
        readonly int[] lastEmbers=new int[SimRace.GridSize];

        void ShowPrizes(SimKart k,int i,Vector3 pos)
        {
            if(sim.Time<0)return;
            var mount=Rotation(k.Heading);
            int index=localSlot[i];
            if(k.GateAt>lastGate[i])
            {
                lastGate[i]=k.GateAt;
                Scatter(pos+Vector3.up,k.GateStreak>0?Aqua:charges[4],24);
                if(index>=0)audio.JumpTone(Mathf.Clamp(k.GateStreak,1,3));
            }
            if(k.UsedAt>uses[i])
            {
                uses[i]=k.UsedAt;
                ActivatePrize(k,pos,mount);
                if(index>=0)
                {
                    audio.Tone(4);
                    controls.Rumble(index,.27f,.078f);
                }
            }
            PowerOrbit(i,k,pos,mount);
        }

        void PowerOrbit(int i,SimKart k,Vector3 pos,Quaternion mount)
        {
            float t=sim.Time;
            bool visible=k.Finished<0;
            bool shield=k.Shield>t, magnet=k.Magnet>t;
            for(int j=0;j<2;j++)
            {
                var line=orbit[i,j];
                if(!visible || (!shield && !magnet))
                {
                    if(line)line.enabled=false;
                    continue;
                }
                if(!line)line=orbit[i,j]=Hoop(props,"Power orbit");
                line.enabled=true;
                float phase=t*(shield?3.7f:6.5f)+j*Mathf.PI;
                var tint=shield?Color.Lerp(Lime,charges[4],.49f+.48f*Mathf.Sin(phase)):j==0?Aqua:charges[3];
                tint.a=.77f;
                line.startColor=line.endColor=tint;
                line.widthMultiplier=shield?.123f:.086f;
                line.transform.SetPositionAndRotation(pos+Vector3.up*(1.17f+.19f*Mathf.Sin(phase)),
                    Quaternion.Euler(0,phase*Rad,shield?27:13));
                line.transform.localScale=new Vector3(2.27f,1,2.49f);
            }
            if(visible && emitWake && (magnet || shield) && NearPlayer(pos,85))
            {
                var arm=Rotation(t*6.5f)*Vector3.forward;
                for(int sign=-1;sign<=1;sign+=2)
                    Fleck(glints,pos+Vector3.up+arm*(sign*2.29f),Vector3.up*1.7f-arm*(magnet?sign*5:0),
                        shield?Lime:Aqua,.87f,.37f,prizeStep);
            }
            if(!visible || sim.Tick<=lastEmbers[i])return;
            lastEmbers[i]=sim.Tick;
            if(k.Boost<=t || k.UsedItem!=3 || t-k.UsedAt>2.5f)return;
            for(int j=0;j<2;j++)
            {
                float side=j==0?-1:1;
                var jet=pos+mount*new Vector3(.91f*side,.52f,-1.35f);
                if(emitWake && NearPlayer(jet,85))
                    Fleck(glints,jet,mount*new Vector3(side,1,-13),PrizePaint(k.UsedItem),1.49f,.27f,prizeStep);
                for(int particle=0;particle<3;particle++)
                    sparks[i].Emit(new ParticleSystem.EmitParams {
                        position=jet,
                        velocity=mount*new Vector3(.7f*side,1.8f*Mathf.Sin(t*27+j),-12-particle*5),
                        startSize=.33f+.13f*Mathf.Sin(t*29+j),startLifetime=.077f+particle*.013f,
                        startColor=particle==0?Color.white:particle==1?charges[4]:PrizePaint(k.UsedItem)
                    },1);
            }
        }
    }
}
