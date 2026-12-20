using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // The same palette ties the reel, held model, flight and impact together.
        static readonly Color32[] prizePaint = {
            new Color32(255,203,47,255), new Color32(252,153,74,255), new Color32(255,187,66,255),
            new Color32(255,90,46,255), new Color32(255,239,151,255), new Color32(64,255,179,255),
            new Color32(255,210,72,255), new Color32(249,242,81,255), new Color32(126,174,255,255),
            new Color32(255,69,40,255), new Color32(85,205,255,255), new Color32(94,250,110,255),
            new Color32(255,126,40,255), new Color32(255,203,62,255), new Color32(255,246,161,255),
            new Color32(210,228,255,255),new Color32(255,164,35,255), new Color32(55,247,255,255),
            new Color32(218,103,255,255), new Color32(89,178,255,255), new Color32(73,253,190,255),
            new Color32(255,114,28,255), new Color32(255,44,68,255)
        };
        internal static Color PrizePaint(int type)=>prizePaint[type];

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

        readonly Vector3[] boundary=new Vector3[40];

        // Cache all articulations on creation. No scene searches per frame.
        sealed class PrizeFigure
        {
            public readonly Transform root;
            readonly Transform left,right,rotor,spark,iris;
            readonly LineRenderer warning;
            readonly int type;
            int lastSpark;
            public PrizeFigure(RaceWorld race,GameObject model,int type,bool held)
            {
                this.type=type;
                root=Parent(model,race.props);
                if(type==4 || type==SimRace.Chaser)
                {
                    left=root.Find("wingL");
                    right=root.Find("wingR");
                    rotor=root.Find("rotor");
                }
                if(type==SimRace.Barrel)spark=root.Find("spark");
                if(type==SimRace.Mine)iris=root.Find("iris");
                if(held || type>=13 && type<SimRace.Mallet)return;
                if(type==SimRace.Mine || type==SimRace.Chaser || type==SimRace.Barrel || type==SimRace.Stun)
                {
                    warning=race.Ribbon(root,"Hazard boundary",race.boundary.Length);
                    warning.loop=true;
                }
                if(type==SimRace.Mine || type==1)return;

                var wake=root.gameObject.AddComponent<TrailRenderer>();
                wake.sharedMaterial=race.glow;
                wake.shadowCastingMode=ShadowCastingMode.Off;
                wake.receiveShadows=false;
                wake.time=type==SimRace.Chaser?.29f:type==SimRace.Barrel?.22f:.117f;
                wake.minVertexDistance=.19f;
                wake.startWidth=type==SimRace.Chaser?.86f:type==7?.17f:.34f;
                wake.endWidth=.016f;
                var tint=PrizePaint(type);
                wake.startColor=Color.Lerp(Color.white,tint,.62f);
                tint.a=0;
                wake.endColor=tint;
            }

            public void Animate(RaceWorld race,float age,int seat,SimItem item=null)
            {
                bool held=item==null;
                if(left && right)
                {
                    float stroke=(type==4?53:29)*Mathf.Sin(age*(held?7:23));
                    left.localRotation=Quaternion.Euler(0,0,-stroke);
                    right.localRotation=Quaternion.Euler(0,0,stroke);
                    if(rotor)rotor.localRotation=Rotation(age*(held?4.7f:16));
                }
                if(spark)
                {
                    spark.localRotation=Quaternion.Euler(0,0,age*443);
                    spark.localScale=Vector3.one*(1+.29f*Mathf.Sin(age*31));
                    if(race.sim.Tick>lastSpark+2)
                    {
                        lastSpark=race.sim.Tick;
                        race.sparks[seat].Emit(new ParticleSystem.EmitParams {
                            position=spark.position, velocity=Vector3.up*3+Rotation(age*17)*Vector3.forward*1.9f,
                            startLifetime=.215f,startSize=.13f,startColor=charges[4]
                        },2);
                    }
                }
                if(iris)
                {
                    float deployment=held?1:Mathf.Clamp01(age/SimRace.MineArming);
                    iris.localPosition=Vector3.up*(.087f+.14f*deployment+.039f*deployment*Mathf.Sin(age*18));
                    iris.localRotation=Rotation(age*3*deployment);
                }
                if(!warning)return;
                bool storm=type==SimRace.Chaser, mine=type==SimRace.Mine;
                bool active=mine || (storm ? item.Target>=0 && item.Life<1.27f : item.Life<.52f);
                warning.enabled=active;
                if(!active)return;
                float radius=mine?SimRace.MineTrigger:storm?SimRace.StormRadius:type==SimRace.Barrel?SimRace.BarrelRadius:SimRace.StunRadius;
                Vector3 center=storm?race.shown[item.Target]:root.position;
                // Project through the airborne model onto the actual ground.
                if(!storm)center.y=mine?center.y-.27f:race.sim.TerrainPose(center.x,center.z,0).Y;
                bool armed=!mine || age>=SimRace.MineArming;
                float phase=.5f+.5f*Mathf.Sin(age*(item.Ignited?48:mine?9:16));
                Color color=item.Ignited?Color.white:armed?PrizePaint(type):charges[4];
                color.a=armed?.44f+.38f*phase:.28f;
                warning.startColor=warning.endColor=color;
                warning.widthMultiplier=(mine?.078f:.168f)*(1+.56f*phase);
                if(mine)radius*=item.Ignited?Mathf.Lerp(SimRace.MineRadius/SimRace.MineTrigger,1,item.Life/.17f):
                    Mathf.Clamp01(age/SimRace.MineArming);
                // A ring of four little chevrons points into the active radius.
                var points=race.boundary;
                for(int j=0;j<points.Length;j++)
                {
                    float a=j*(Mathf.PI*2/points.Length)+age*(storm?-1.7f:.66f);
                    float r=(j%10==0?.79f:1)*radius;
                    points[j]=center+new Vector3(Mathf.Cos(a)*r,.17f,Mathf.Sin(a)*r);
                }
                warning.SetPositions(points);
            }

            public void Fly(RaceWorld race,SimItem o)
            {
                float age=o.Age, yaw=o.Yaw*Rad;
                float pitch=0,roll=0,size=1;
                var at=new Vector3(o.X,o.Y,o.Z);
                switch(type)
                {
                    case 0: pitch=age*520; roll=23*Mathf.Sin(age*12); break;
                    case 1:
                    {
                        float spread=Mathf.Clamp01(age*4);
                        root.localScale=new Vector3(spread,1+.24f*Mathf.Sin(age*9),spread);
                        root.SetPositionAndRotation(at,Rotation(o.Yaw));
                        return;
                    }
                    case 2: pitch=age*927; roll=14*Mathf.Cos(age*13); break;
                    case 4: yaw+=180; roll=9*Mathf.Sin(age*15); at.y+=.41f+.19f*Mathf.Sin(age*22); break;
                    case 7: pitch=72; roll=age*630; size=1.09f; break;
                    case 8: yaw+=age*517; at.y+=1.05f; size=1.18f; break;
                    case 11: roll=35*Mathf.Sin(age*11); break;
                    case 12: pitch=age*580; roll=13*Mathf.Cos(age*5); break;
                    case 13: pitch=age*520; roll=age*205; size=1.55f; break;
                    case SimItem.Wrench:
                        pitch=88*Mathf.Clamp01((age-o.Flight)*5);
                        yaw+=Mathf.Sin(age*9)*20; roll=age*728; break;
                    case SimRace.Stun: pitch=age*526; roll=age*166; break;
                    case SimRace.Chaser:
                        size=1.51f+.18f*Mathf.Sin(age*18);
                        roll=19*Mathf.Cos(age*7); pitch=27*Mathf.Clamp01(.65f-o.Life);
                        if(o.Target>=0)
                        {
                            var dir=race.shown[o.Target]-at;
                            yaw=180+Mathf.Atan2(dir.x,dir.z)*Rad;
                        }
                        break;
                    case SimRace.Barrel: pitch=age*359; roll=age*98; break;
                    case SimRace.Mine:
                        float deploy=Mathf.Clamp01(age*4);
                        size=.15f+.85f*deploy+.24f*Mathf.Sin(deploy*Mathf.PI);
                        yaw+=180*deploy;
                        break;
                }
                // The squash is strongest when the pumpkin hits the tarmac.
                float squash=type==12?Mathf.Clamp01(o.VY/8)*.26f:0;
                root.localScale=new Vector3(size+squash*.52f,size-squash,size+squash*.52f);
                root.SetPositionAndRotation(at,Quaternion.Euler(pitch,yaw,roll));
                Animate(race,age,o.Owner,o);
            }
        }

        readonly PrizeFigure[] satchels=new PrizeFigure[SimRace.DriverCount];
        readonly float[] uses=new float[SimRace.DriverCount], drops=new float[SimRace.DriverCount];
        readonly LineRenderer[,] orbit=new LineRenderer[SimRace.DriverCount,2];
        readonly int[] lastEmbers=new int[SimRace.DriverCount];

        void CarryPrize(SimKart k,int i,Vector3 pos)
        {
            float t=sim.Time;
            int id=!k.Running && k.Finished<0 && k.Item>=0 && t>=k.Ready?k.Item:-1;
            if(k.DroppedAt>drops[i])
            {
                drops[i]=k.DroppedAt;
                var tail=pos+Rotation(k.Heading)*new Vector3(-.8f,.78f,-2.1f);
                Scatter(tail,PrizePaint(k.DroppedItem),17,.85f);
                if(localSlot[i]>=0)audio.Tone(1);
            }
            if(heldId[i]!=id)
            {
                if(satchels[i]!=null)Object.Destroy(satchels[i].root.gameObject);
                heldId[i]=id;
                satchels[i]=id<0?null:new PrizeFigure(this,KartArt.Item(id),id,true);
                if(id>=0)
                {
                    Scatter(pos+Rotation(k.Heading)*new Vector3(-1.92f,1.56f,-.69f),PrizePaint(id),17,.75f);
                    if(localSlot[i]>=0 && t>.1f)audio.Tone(4);
                }
            }
            var mount=Rotation(k.Heading);
            if(id>=0)
            {
                float age=t-k.Ready, phase=age*4+i*.82f;
                float pop=Mathf.Clamp01(age*3.2f), lift=Mathf.Sin(pop*Mathf.PI);
                float side=1.95f+.27f*Mathf.Sin(phase*.76f);
                var at=pos+mount*new Vector3(-side,1.64f+.15f*Mathf.Sin(phase)+.79f*lift,-.56f+.52f*Mathf.Cos(phase));
                float s=id==8 || id==SimRace.Chaser?.43f:id==0?.72f:.62f;
                var figure=satchels[i];
                figure.root.localScale=Vector3.one*s*(.16f+.84f*pop+.38f*lift);
                // Present the face toward the player after a single flip.
                float yaw=id==4 || id>=16 || id==0?0:180;
                figure.root.SetPositionAndRotation(at,mount*Quaternion.Euler(6+7*Mathf.Cos(phase),
                    yaw+23*Mathf.Sin(phase*.65f)+360*Mathf.SmoothStep(0,1,pop),11*Mathf.Cos(phase*.89f)));
                figure.Animate(this,age,i);
                Twinkle(at,PrizePaint(id),.57f,i);
            }
            if(k.UsedAt>uses[i])
            {
                uses[i]=k.UsedAt;
                int type=k.UsedItem;
                ActivatePrize(k,pos,mount);
                int index=localSlot[i];
                if(index>=0)
                {
                    if(type!=SimRace.Taser && type!=SimRace.Mallet && type!=6 && type!=SimRace.Kit)
                        audio.Prize(type==SimRace.Chaser?8:type);
                    controls.Rumble(index,.27f,.078f);
                }
            }
            PowerOrbit(i,k,pos,mount);
        }

        void PowerOrbit(int i,SimKart k,Vector3 pos,Quaternion mount)
        {
            float t=sim.Time;
            bool visible=t>=0 && !k.Running && k.Finished<0;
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
            if(k.Boost<=t || (k.UsedItem!=3 && k.UsedItem!=9) || t-k.UsedAt>2.5f)return;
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
