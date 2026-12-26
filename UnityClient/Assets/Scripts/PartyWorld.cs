using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // A station's meshes are immutable. Each local racer gets their own
        // transforms on the same private layer as their driving line. A pop
        // or celebration on one half of the screen never changes the other.
        sealed class PartyStage
        {
            readonly SimStation station;
            readonly GameObject root;
            readonly Transform[] pieces;
            readonly Vector3[] origins;
            readonly Quaternion[] rotations;
            float appeared;

            public PartyStage(SimRace sim,SimStation station,PartyArt kit,Transform parent,
                Material paint,Material roadPaint,int layer)
            {
                this.station=station;
                root=new GameObject("Block Party "+(station.Index+1)){layer=layer};
                root.transform.SetParent(parent,false);
                root.SetActive(false);
                int n=station.Type==SimStation.Ramp?6:station.Type==SimStation.Gate?8:3;
                pieces=new Transform[n];origins=new Vector3[n];rotations=new Quaternion[n];

                void Piece(int i,Mesh mesh,SimPose pose,float lift=0,float pitch=0)
                {
                    var node=new GameObject(mesh.name){layer=layer};
                    pieces[i]=Parent(node,root.transform);
                    origins[i]=Point(pose)+Vector3.up*lift;
                    rotations[i]=Quaternion.Euler(pose.Pitch*Rad+pitch,pose.Yaw*Rad,pose.Roll*Rad);
                    node.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var r=node.AddComponent<MeshRenderer>();
                    bool low=station.Type==SimStation.Ramp && i<4 || mesh==kit.Arrows;
                    r.sharedMaterial=low?roadPaint:paint;
                    r.shadowCastingMode=ShadowCastingMode.Off;
                    r.receiveShadows=false;
                    r.lightProbeUsage=LightProbeUsage.Off;
                    r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                }
                if (station.Type==SimStation.Ramp)
                {
                    for(int i=0;i<4;i++)
                    {
                        float d=i*1.5f+.75f;
                        Piece(i,kit.Row[i],sim.Sample(station.D+d),d*.16f+.064f,-Mathf.Atan(.16f)*Rad);
                    }
                    var p=sim.StationTarget(station);
                    Piece(4,kit.Hoop,p);
                    Piece(5,kit.Star,p);
                }
                else if (station.Type==SimStation.Pop)
                {
                    for(int i=0;i<3;i++)
                    {
                        var p=sim.StationTarget(station,i);
                        p.Pitch=0;p.Roll=0;
                        Piece(i,kit.Balloon[i],p);
                    }
                }
                else for(int side=0;side<2;side++)
                {
                    Piece(side,kit.Gate[side],sim.StationTarget(station,side));
                    for(int j=0;j<3;j++)
                    {
                        var p=sim.Sample(station.D-7+j*3,side==0?-4.2f:4.2f);
                        Piece(2+side*3+j,kit.Arrows,p);
                    }
                }
            }

            // Fast overshoot, then settle. Rows assemble in order, with
            // enough time for the last piece even at the fastest boost.
            static float Spring(float age)
            {
                float u=Mathf.Clamp01(age*2.4f)-1;
                return 1+u*u*(2.6f*u+1.6f);
            }

            public void Draw(SimKart k,float time,ParticleSystem shine,bool twinkle,int step)
            {
                float gap=station.D-k.Distance;
                bool visible=gap<122 && gap>-58 && k.Finished<0;
                if(root.activeSelf!=visible)
                {
                    root.SetActive(visible);
                    // A reset or a replay seek may enter halfway down the
                    // approach. Have the station ready in time to interact.
                    if(visible)appeared=time-Mathf.Clamp01((112-gap)/60);
                }
                if(!visible)return;
                bool won=k.HasStar(station.Index);
                float since=k.StarStation==station.Index?time-k.StarAt:10;
                float age=time-appeared;
                bool ramp=station.Type==SimStation.Ramp,pop=station.Type==SimStation.Pop;
                for(int i=0;i<pieces.Length;i++)
                {
                    var t=pieces[i];
                    float delay=(ramp?i:pop?i:Mathf.Min(2,i))*.065f;
                    float build=gap<40?1:Spring(age-delay);
                    float size=build;
                    Vector3 pos=origins[i];
                    Quaternion q=rotations[i];
                    if(ramp)
                    {
                        if(i<4)
                        {
                            pos.y+=(1-build)*2.25f;
                            q*=Quaternion.Euler((1-build)*26,0,0);
                        }
                        else if(i==5)
                        {
                            // Leave a clear opening as the kart enters.
                            size*=1.69f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-17,-6,gap));
                            if(won)size=0;
                            pos.y+=Mathf.Sin(time*3)*.17f;
                            q*=Quaternion.Euler(0,Mathf.Sin(time*2)*19,Mathf.Sin(time*2.8f)*7);
                        }
                        else if(won)size*=1+.12f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(since*2.4f));
                    }
                    else if(pop)
                    {
                        float phase=time*2.78f+i*2.2f;
                        q*=Quaternion.Euler(0,Mathf.Sin(phase)*7,Mathf.Cos(phase)*6.5f);
                        pos.y+=.15f*Mathf.Sin(phase)+(build-1)*1.8f;
                        if(won)
                        {
                            if(k.StarSlot==i)size=0;
                            else
                            {
                                pos.y+=since*since*8;
                                size*=1-Mathf.SmoothStep(0,1,since*1.28f);
                            }
                        }
                    }
                    else if(i<2)
                    {
                        pos.y+=(build-1)*2.5f;
                        if(won && i==k.StarSlot)
                            size*=1+.08f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(since*2.5f));
                    }
                    else
                    {
                        float wave=Mathf.Repeat(time*1.9f-(i-2)%3*.29f,1);
                        size*=.9f+.23f*Mathf.Sin(wave*Mathf.PI);
                    }
                    bool active=size>.001f;
                    if(t.gameObject.activeSelf!=active)t.gameObject.SetActive(active);
                    if(!active)continue;
                    t.SetPositionAndRotation(pos,q);
                    t.localScale=Vector3.one*size;
                }

                if(twinkle && !won && gap<70 && gap>-2)
                {
                    int i=ramp?5:pop?step%3:step/4%2;
                    var center=origins[i];
                    if(!pop && !ramp)center.y+=5.65f;
                    float angle=step*2.39996f;
                    var arm=new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),-.45f);
                    Fleck(shine,center+rotations[i]*arm*(pop?2.19f:1.59f),Vector3.up*1.65f,
                        PartyArt.Gold,.99f,.47f,step);
                }
            }
        }

        PartyArt partyArt;
        Material partyPaint,partyRoad;
        PartyStage[,] stages;
        ParticleSystem[] starShine,starBits;
        int[] awarded;
        static readonly int PartyClock=Shader.PropertyToID("_RaceTime");

        void PrepareStations()
        {
            if(sim.Stations.Length==0)return;
            partyArt=new PartyArt();
            partyPaint=new Material(Resources.Load<Shader>("PartyPlastic"));
            // The road and launch blocks always sit below the chase camera.
            // Keep the chevrons solid right under the wheels.
            partyRoad=new Material(partyPaint);
            partyRoad.SetFloat("_Dissolve",-1);
            stages=new PartyStage[local.Length,sim.Stations.Length];
            starShine=new ParticleSystem[local.Length];
            starBits=new ParticleSystem[local.Length];
            awarded=new int[local.Length];
            PreparePals();
            for(int i=0;i<local.Length;i++)
            {
                int layer=27+i;
                foreach(var station in sim.Stations)
                    stages[i,station.Index]=new PartyStage(sim,station,partyArt,props,partyPaint,partyRoad,layer);
                starShine[i]=ItemLayer(glintPaint,false);
                starBits[i]=ItemLayer(chipPaint,true);
                starShine[i].gameObject.layer=starBits[i].gameObject.layer=layer;
            }
        }

        void DrawStations()
        {
            if(stages==null)return;
            partyPaint.SetFloat(PartyClock,sim.Time);
            DrawPals();
            for(int i=0;i<local.Length;i++)
            {
                var k=local[i];
                foreach(var s in sim.Stations)
                    stages[i,s.Index].Draw(k,sim.Time,starShine[i],emitTwinkle,prizeStep);

                if(k.Stars<=awarded[i])continue;
                awarded[i]=k.Stars;
                if(sim.Time-k.StarAt>.5f)continue;
                var best=sim.Stations[k.StarStation];
                var target=sim.StationTarget(best,k.StarSlot);
                var at=Point(target);
                if(best.Type==SimStation.Gate)at.y+=2.8f;
                Color tint=best.Type==SimStation.Pop?PartyArt.Pop[k.StarSlot]:
                    best.Type==SimStation.Gate?PartyArt.Mint:PartyArt.Gold;
                int count=RaceGraphics.Fast?24:42;
                var turn=Rotation(target.Yaw);
                // Popped balloons burst in place. Gates and hoops stream
                // along with the racer so the stars remain in their view.
                Vector3 travel=best.Type==SimStation.Pop?Vector3.zero:
                    turn*Vector3.forward*(k.GroundSpeed*.92f);
                for(int j=0;j<count;j++)
                {
                    float a=j*2.39996f;
                    Vector3 dir=turn*new Vector3(Mathf.Cos(a),Mathf.Sin(a),.1f*(j%6));
                    Color c=j%4==0?PartyArt.Gold:j%4==1?Color.white:tint;
                    Fleck(j%4<2?starShine[i]:starBits[i],at+dir*.83f,
                        dir*(5+j%7)+Vector3.up*3.1f+travel,c,j%4<2?1.1f:.58f,.49f+.074f*(j%5),j);
                }
                audio.JumpTone(3);
                controls.Rumble(i,.35f,.12f);
            }
        }

        void DisposeStations()
        {
            partyArt?.Dispose();
            if(partyPaint)Object.Destroy(partyPaint);
            if(partyRoad)Object.Destroy(partyRoad);
            if(palPaint)Object.Destroy(palPaint);
        }
    }
}
