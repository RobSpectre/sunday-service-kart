using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // Two shared world-space systems for the whole field, including all
        // local cameras. Only the visuals use this clock, never item physics.
        ParticleSystem glints, fragments;
        Material glintPaint, chipPaint;
        int prizeStep = -1;
        bool emitWake, emitTwinkle;

        void PrepareItemParticles()
        {
            var shader=Resources.Load<Shader>("PrizeSpark");
            glintPaint=new Material(shader);
            chipPaint=new Material(shader);
            chipPaint.SetFloat("_Shape",1);
            glints=ItemLayer(glintPaint,false);
            fragments=ItemLayer(chipPaint,true);
        }

        ParticleSystem ItemLayer(Material paint,bool falling)
        {
            var node=Parent(new GameObject(falling?"Prize fragments":"Prize glints"),props);
            var system=node.gameObject.AddComponent<ParticleSystem>();
            system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=RaceGraphics.Fast?180:420;
            main.gravityModifier=falling?1.65f:0;
            var emission=system.emission;emission.enabled=false;
            var shape=system.shape;shape.enabled=false;
            var size=system.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,.59f),new Keyframe(.12f,1),new Keyframe(.46f,.85f),new Keyframe(1,0)));
            var fade=system.colorOverLifetime;fade.enabled=true;
            var color=new Gradient();
            color.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.96f,.45f),new GradientAlphaKey(0,1)});
            fade.color=color;
            var renderer=system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=paint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.renderMode=ParticleSystemRenderMode.Billboard;
            system.Play();
            return system;
        }

        void ItemClock()
        {
            int step=sim.Tick/(RaceGraphics.Fast?4:2);
            emitWake=step!=prizeStep;
            emitTwinkle=step/4!=prizeStep/4;
            prizeStep=step;
        }

        static void Fleck(ParticleSystem layer,Vector3 at,Vector3 speed,Color tint,float size,float life,int seed)
        {
            layer.Emit(new ParticleSystem.EmitParams{
                position=at,velocity=speed,startColor=tint,startLifetime=life,startSize=size,
                rotation=seed*137%360,angularVelocity=(seed%2==0?1:-1)*(157+seed%5*95)
            },1);
        }

        void Twinkle(Vector3 at,Color tint,float radius,float phase)
        {
            if(!emitTwinkle || !NearPlayer(at,RaceGraphics.Fast?45:76))return;
            var arm=Rotation(phase+prizeStep*.71f)*Vector3.forward*radius;
            Fleck(glints,at+arm,Vector3.up*1.69f,tint,radius*.78f,.48f,prizeStep);
        }

        void Scatter(Vector3 at,Color tint,int count,float speed=1)
        {
            if(!NearPlayer(at,RaceGraphics.Fast?85:150))return;
            if(RaceGraphics.Fast)count=(count+1)/2;
            for(int j=0;j<count;j++)
            {
                float angle=j*2.39996f+sim.Tick*.23f;
                var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                bool chip=j%3!=0;
                float extent=(.6f+(j*7%11)*.08f)*speed;
                var v=dir*(4.3f*extent)+Vector3.up*(chip?3.3f+j%5:1.2f+j%4);
                Fleck(chip?fragments:glints,at+dir*.2f,v,j%5==1?Color.white:tint,
                    (chip?.35f:1.08f)*extent,.36f+j%6*.061f,j);
            }
        }

        void ActivatePrize(SimKart k,Vector3 at,Quaternion mount)
        {
            int type=k.UsedItem;
            Color tint=PrizePaint(type);
            if(type==3)
            {
                for(int sign=-1;sign<=1;sign+=2)
                    Scatter(at+mount*new Vector3(sign*.91f,.55f,-1.6f),tint,14);
            }
            else
            {
                // The magnet pulls inward. The lucky shoe expands outward.
                if(!NearPlayer(at,90))return;
                int count=RaceGraphics.Fast?12:24;
                for(int j=0;j<count;j++)
                {
                    var d=Rotation(j*Mathf.PI*2/count)*Vector3.forward;
                    Fleck(glints,at+Vector3.up+d*(type==10?4.5f:1.1f),
                        d*(type==10?-8:10)+Vector3.up*(j%3),tint,1.04f,.53f,j);
                }
            }
        }
    }
}
