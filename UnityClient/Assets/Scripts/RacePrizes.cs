using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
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
        readonly List<MeshFilter> toys=new List<MeshFilter>();
        Material toyPaint;

        readonly float[] uses=new float[SimRace.GridSize], lastGate=new float[SimRace.GridSize];
        readonly LineRenderer[,] orbit=new LineRenderer[SimRace.GridSize,2];
        readonly int[] lastEmbers=new int[SimRace.GridSize];

        void ShowPrizes(SimKart k,int i,Vector3 pos,float dt)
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
            HoldPrize(i,k,pos,mount,dt);
            ShowOff(i,k,pos,mount);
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
            if(k.Boost<=t || k.UsedItem!=3 && k.UsedItem!=9 || t-k.UsedAt>2.5f)return;
            for(int j=0;j<2;j++)
            {
                float side=j==0?-1:1;
                var jet=pos+mount*new Vector3(.91f*side,.52f,-1.35f);
                if(emitWake && NearPlayer(jet,85))
                    Fleck(glints,jet,mount*new Vector3(side,1,-13),PrizeTint(k.UsedItem),1.49f,.27f,prizeStep);
                for(int particle=0;particle<3;particle++)
                    sparks[i].Emit(new ParticleSystem.EmitParams {
                        position=jet,
                        velocity=mount*new Vector3(.7f*side,1.8f*Mathf.Sin(t*27+j),-12-particle*5),
                        startSize=.33f+.13f*Mathf.Sin(t*29+j),startLifetime=.077f+particle*.013f,
                        startColor=particle==0?Color.white:particle==1?charges[4]:PrizeTint(k.UsedItem)
                    },1);
            }
        }
    }
}
