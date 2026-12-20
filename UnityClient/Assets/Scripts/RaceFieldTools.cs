using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // A seat can have one of each deployment. Keep the props for reuse
        // and share their meshes with the paddock and roadside pickups.
        readonly LineRenderer[] cables=new LineRenderer[SimRace.DriverCount];
        readonly Vector3[] cablePoints=new Vector3[9];
        readonly Transform[,] tips=new Transform[SimRace.DriverCount,2];
        readonly Transform[] canisters=new Transform[SimRace.DriverCount];
        readonly Transform[] claymores=new Transform[SimRace.DriverCount];
        readonly Transform[] cones=new Transform[SimRace.DriverCount];
        readonly Transform[] springs=new Transform[SimRace.DriverCount];
        Mesh coneMesh;

        static void Visible(Transform t,bool show)
        {
            if(t && t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
        }

        void DrawHook(int i,SimTool hook)
        {
            var cable=cables[i];
            if(sim.Tick>=hook.Expires)
            {
                if(cable)Visible(cable.transform,false);
                return;
            }
            var b=bursts[i];
            var start=b.Equipped==hook.Kind ? b.Prop.TransformPoint(HideoutView.Muzzle(hook.Kind)) :
                shown[i]+Vector3.up*1.6f;
            var anchor=hook.Target>=0 ? shown[hook.Target]+Vector3.up*1.65f : Point(hook.B);
            var span=anchor-start;
            float length=span.magnitude;
            if(length<.18f || !NearPlayer(start,RaceGraphics.Fast?130:205))
            {
                if(cable)Visible(cable.transform,false);
                return;
            }
            if(!cable)
            {
                cable=cables[i]=Ribbon(props,"Retracting cable",cablePoints.Length);
                cable.startWidth=.092f;cable.endWidth=.059f;
            }
            Visible(cable.transform,true);
            var paint=BadgePaint[hook.Kind];
            cable.startColor=Color.Lerp(paint,Color.white,.47f);
            cable.endColor=paint;
            int index=hook.Kind==SimRace.SnapHook?0:1;
            var tip=tips[i,index];
            if(!tip)tip=tips[i,index]=hideouts.HookTip(hook.Kind,cable.transform);
            Visible(tip,true);Visible(tips[i,1-index],false);
            // Take up the slack in the first few ticks. Both ends follow
            // the interpolated runner poses, including jumps on the line.
            float age=sim.Tick-hook.Created;
            float sag=Mathf.Min(1,length*.074f)*(.06f+.81f*(1-Curve(0,10,age)));
            var direction=span/length;
            var end=anchor-direction*Mathf.Min(.34f,length*.25f);
            tip.SetPositionAndRotation(end,Quaternion.FromToRotation(Vector3.right,direction));
            for(int j=0;j<=8;j++)
                cablePoints[j]=Vector3.Lerp(start,end,j*.125f)-Vector3.up*(sag*j*(8-j)/16);
            cable.SetPositions(cablePoints);
            if(hook.Created>toolsDrawn)Scatter(anchor,paint,11,.86f);
            if(emitWake)
                Fleck(glints,Vector3.Lerp(end,start,age%13/13f),-direction*5,paint,.63f,.14f,i);
        }

        sealed partial class Beacon
        {
            public Mesh TripCone()
            {
                var warning=BadgePaint[SimRace.Claymore];
                var veil=warning;veil.a=.11f;
                var dim=warning;dim.a=.015f;
                // A faint sector and dashed perimeter leave the road visible.
                var foot=Vector3.up*.082f;
                Vector3 Edge(int n)=>foot+Quaternion.Euler(0,-50+5*n,0)*Vector3.forward*SimRace.ClaymoreReach;
                for(int j=0;j<20;j++)
                {
                    Tile(foot,foot,Edge(j),Edge(j+1),veil,dim);
                    if(j%2==0)Stroke(Edge(j),Edge(j+1),.083f,warning,warning,true);
                }
                Stroke(foot,Edge(0),.062f,warning,veil,true);
                Stroke(foot,Edge(20),.062f,warning,veil,true);
                return Finish("Claymore warning arc");
            }
        }

        void DrawTrap(int i,SimTool tool,bool mine)
        {
            int kind=mine?SimRace.Claymore:SimRace.SpringPad;
            var at=Point(tool.A);
            bool fired=tool.Triggered>toolsDrawn;
            bool nearby=NearPlayer(at,RaceGraphics.Fast?105:165);
            var models=mine?claymores:springs;
            var model=models[i];
            var paint=BadgePaint[kind];
            if(fired && nearby)
            {
                audio.FieldImpact(kind,NearPlayer(at,25)?.92f:.27f);
                // A directional shower for the mine, a crown of vertical
                // stars for a pad. A trigger may arrive after the last draw.
                int count=RaceGraphics.Fast?9:17;
                for(int j=0;j<count;j++)
                {
                    float angle=mine?Mathf.Lerp(-50,50,j/(count-1f)):360f*j/count;
                    var ray=Rotation(tool.A.Yaw+angle*Mathf.Deg2Rad)*Vector3.forward;
                    var velocity=mine?ray*(11+j%5*3)+Vector3.up*(1+j%4):Vector3.up*(7+j%5)+ray*2;
                    Fleck(glints,at+Vector3.up*.45f+ray*(mine?.36f:1.22f),velocity,
                        j%3==1?Color.white:paint,mine?1.36f:1.12f,.4f,j);
                }
                if(mine)Haze(at+Vector3.up,Vector3.up*1.6f,3,.56f,new Color(.5f,.39f,.31f,.68f));
            }
            // The pad is consumed on contact. Let it extend under the
            // launching driver before shrinking the spent spring away.
            float t=sim.Tick-tool.Triggered;
            bool spent=!mine && tool.Triggered>=0 && t<18;
            if(!nearby || (sim.Tick>=tool.Expires && !spent))
            {
                Visible(model,false);
                if(mine)Visible(cones[i],false);
                return;
            }
            if(!model)model=models[i]=hideouts.Equip(kind,props);
            Visible(model,true);
            var rot=Quaternion.Euler(tool.A.Pitch*Rad,tool.A.Yaw*Rad,tool.A.Roll*Rad);
            var up=rot*Vector3.up;
            float age=sim.Tick-tool.Created;
            if(mine)
            {
                if(!coneMesh)coneMesh=new Beacon().TripCone();
                if(!cones[i])cones[i]=PutSign(coneMesh,tool.A);
                var cone=cones[i];
                Visible(cone,true);
                cone.SetPositionAndRotation(at,rot);
                float ready=Curve(0,SimRace.ArmClaymore,age);
                cone.localScale=new Vector3(ready,1,ready);
                model.SetPositionAndRotation(at+up*.49f,rot);
                model.localScale=Vector3.one*.76f;
                if(emitTwinkle)Fleck(glints,at+up*.62f,up*.2f,ready>=1?paint:Color.white,.87f,.26f,i);
            }
            else
            {
                float radius=SimRace.PadRadius/.8f;
                float bounce=spent?(1-Curve(2,18,t))*Mathf.Sin(.41f*t):0;
                float height=.51f+.81f*bounce;
                float size=spent?1-Curve(7,18,t):.38f+.62f*Curve(0,SimRace.ArmPad,age);
                model.SetPositionAndRotation(at+up*(.04f+.47f*height),rot);
                model.localScale=new Vector3(radius,height,radius)*size;
                if(!spent)Twinkle(at+up*.53f,paint,1.16f,i);
            }
        }

        ParticleSystem cloudLayer;
        ParticleSystem.Particle[] clouds;
        int cloudCount;

        void DrawCanister(int i,SimTool smoke)
        {
            var model=canisters[i];
            if(sim.Tick>=smoke.Expires || !NearPlayer(Point(smoke.A),SimRace.Reach(SimRace.Sniper)+32))
            {
                Visible(model,false);
                return;
            }
            var pos=Point(sim.SmokePosition(smoke));
            if(!model)model=canisters[i]=hideouts.Equip(SimRace.SmokeGrenade,props);
            Visible(model,true);
            float age=sim.Tick-smoke.Created;
            float plumeAge=age-SimRace.SmokeFlight;
            bool flying=plumeAge<0;
            var spin=Quaternion.Euler(flying?age*19:0,smoke.A.Yaw*Rad,70);
            model.SetPositionAndRotation(flying?pos:pos+Vector3.up*.25f,spin);
            model.localScale=Vector3.one*.61f;
            var paint=BadgePaint[SimRace.SmokeGrenade];
            if(flying)
            {
                if(emitWake)Fleck(glints,pos,Vector3.up*.27f,paint,.93f,.29f,i);
                return;
            }
            if(smoke.Created+SimRace.SmokeFlight>toolsDrawn && NearPlayer(pos,65))
            {
                audio.FieldImpact(SimRace.SmokeGrenade,NearPlayer(pos,23)?.8f:.25f);
                Scatter(pos,paint,13);
            }
            // Fixed, per-seat billows share one draw and the tire texture.
            // Sampling them by tick keeps the lock obstruction visible at
            // sniper range, even when tire smoke saturates its own pool.
            if(!cloudLayer)
            {
                clouds=new ParticleSystem.Particle[SimRace.DriverCount*12];
                cloudLayer=Particles(props,false);
                cloudLayer.name="Smoke screens";
                var renderer=cloudLayer.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial=smokePaint;
                renderer.renderMode=ParticleSystemRenderMode.Billboard;
                renderer.maxParticleSize=1.6f;
                cloudLayer.Pause();
            }
            float radius=SimRace.SmokeRadius*(.55f+.45f*Curve(0,9,plumeAge));
            int ring=RaceGraphics.Fast?6:9;
            float density=.62f+.38f*Curve(0,18,smoke.Expires-sim.Tick);
            for(int n=0;n<ring+3;n++)
            {
                float angle=n*6.283185f/ring+.003f*plumeAge+i;
                float rise=Mathf.Sin(n*3.91f+age*.039f);
                var offset=n<ring?new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*.55f:Vector3.zero;
                offset.y=n<ring?.27f+.08f*rise:.12f+.23f*(n-ring);
                var tint=Color.Lerp(paint,Color.white,.28f+rise*.23f);
                tint.a=density*(n<ring?.83f:.96f);
                clouds[cloudCount++]=new ParticleSystem.Particle{
                    position=pos+offset*radius,startSize=radius*(n<ring?1.08f:1.44f),
                    startColor=tint,rotation=n*137+plumeAge*(n%2==0?.31f:-.37f),
                    startLifetime=1,remainingLifetime=1
                };
            }
        }
    }
}
