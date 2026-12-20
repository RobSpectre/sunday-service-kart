using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // All split views share a single transparent mesh. The cuts and chips
        // have world-space thickness so a side camera also sees the effect.
        Mesh prizeMesh;
        readonly List<Vector3> fxVertices=new List<Vector3>(2048);
        readonly List<Color32> fxColors=new List<Color32>(2048);
        readonly List<int> fxIndices=new List<int>(3072);
        readonly Plane[] effectPlanes=new Plane[6];
        bool planesReady;

        // Every ribbon is reconstructed from simulation time, so skipping a
        // hidden ribbon never leaves a gap when the player looks back.
        bool VisibleEffect(Vector3 center,float radius)
        {
            if(cameras.Length!=1)return true;
            if(!planesReady)
            {
                GeometryUtility.CalculateFrustumPlanes(cameras[0],effectPlanes);
                planesReady=true;
            }
            return GeometryUtility.TestPlanesAABB(effectPlanes,new Bounds(center,Vector3.one*(radius*2)));
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 front,Color32 back)
        {
            int i=fxVertices.Count;
            if(i>=65530)return;
            fxVertices.Add(a);fxVertices.Add(b);fxVertices.Add(c);fxVertices.Add(d);
            fxColors.Add(front);fxColors.Add(front);fxColors.Add(back);fxColors.Add(back);
            // Every quad uses the same winding. Grow the index list only
            // when this frame has more effects than any previous one.
            if(i/4*6<fxIndices.Count)return;
            fxIndices.Add(i);fxIndices.Add(i+1);fxIndices.Add(i+2);
            fxIndices.Add(i);fxIndices.Add(i+2);fxIndices.Add(i+3);
        }

        void Streak(Vector3 at,Vector3 axis,float width,Color tip,Color baseColor)
        {
            var across=Vector3.Cross(axis,Mathf.Abs(axis.y)>.7f*axis.magnitude?Vector3.right:Vector3.up).normalized;
            var edge=Vector3.Cross(axis,across).normalized*width;
            across*=width;
            var tail=at-axis;
            Quad(at+across,at-across,tail-across,tail+across,tip,baseColor);
            Quad(at+edge,at-edge,tail-edge,tail+edge,tip,baseColor);
        }

        static Vector3 Spoke(float a)=>new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
        static Color Fade(Color c,float alpha){c.a=alpha;return c;}

        void Star(Vector3 at,Vector3 side,float height,Color c)
        {
            var y=Vector3.up*height;
            var x=side*(height*.79f);
            Quad(at+y,at+x*.21f,at-y,at-x*.21f,Color.white,c);
            Quad(at+x,at-y*.21f,at-x,at+y*.21f,c,Color.white);
        }

        void DrawCoin(int i,float t)
        {
            var c=sim.Coins[i];
            var obj=coins[i];
            float elapsed=t-c.Return+4;
            bool pulled=!c.Active && c.PulledBy>=0 && elapsed<.29f;
            if(!pulled && !c.Active)
            {
                if(obj.activeSelf)
                {
                    if(elapsed<.56f)Scatter(obj.transform.position,charges[4],15,.73f);
                    obj.SetActive(false);
                }
                return;
            }
            if(!obj.activeSelf)obj.SetActive(true);
            var at=new Vector3(c.X,c.Y,c.Z);
            if(pulled)
            {
                // Bend collected coins up and over the kart instead of
                // teleporting to the original lane when the magnet expires.
                float u=elapsed/.29f;
                var goal=shown[c.PulledBy]+Vector3.up*1.21f;
                at=Vector3.Lerp(at,goal,1-(1-u)*(1-u))+Vector3.up*(6*u*(1-u));
                obj.transform.localScale=Vector3.one*(1-u*u*u);
            }
            else if(c.PulledBy>=0)obj.transform.localScale=Vector3.one;
            Twinkle(at,charges[4],.67f,i);
            obj.transform.SetPositionAndRotation(at,Rotation(t*(pulled?24:3)+i*.13f));
        }

        void TrailMarks(SimItem o,Vector3 at)
        {
            // The longest feather starts 5.1 m back, plus swirl and tip.
            if(!VisibleEffect(at,9))return;
            float age=o.Age;
            if(o.Type==8)
            {
                // Two bands of wind climb the funnel with a widening pitch.
                for(int hand=0;hand<2;hand++)
                {
                    var c=hand==0?Aqua:PrizePaint(SimRace.Stun);
                    var prev=at;
                    for(int j=0;j<=32;j++)
                    {
                        float t=j/32f;
                        var point=at+Vector3.up*(t*3.6f-1.31f)+
                            Spoke(hand*Mathf.PI+t*8-age*14)*(.46f+t*1.72f);
                        var rim=Vector3.up*(.19f*Mathf.Sin(t*Mathf.PI));
                        if(j>0)Quad(point,point+rim,prev+rim,prev,Fade(c,.85f),Fade(c,.71f));
                        prev=point;
                    }
                }
                return;
            }
            if(o.Type==1)
            {
                // Small eruptions show where the dark mud meets the road.
                for(int j=0;j<7;j++)
                {
                    float u=Mathf.Repeat(age*1.47f+j*.391f,1);
                    var dir=Spoke(j*2.39996f);
                    var drop=at+dir*(.94f+j*.17f)+Vector3.up*(.1f+u*(1-u)*1.83f);
                    Streak(drop,Vector3.up*.16f,.093f*(1-u*u),new Color(1,.69f,.24f),new Color(.32f,.13f,.06f));
                }
                return;
            }
            if(o.Type!=0 && o.Type!=2 && o.Type!=4 && o.Type!=7 && o.Type!=11 && o.Type!=12)return;
            var tint=PrizePaint(o.Type);
            var forward=Spoke(o.Yaw);
            for(int j=0;j<6;j++)
            {
                float u=Mathf.Repeat(age*4+j*.16667f,1);
                if(u*.25f>age)continue;
                var ray=Spoke(j*2.39996f+age*4);
                var start=at-forward*(u*5.1f)+ray*(u+.39f)+Vector3.up*(.43f+u*Mathf.Sin(j*4+age*18));
                var accent=j%2==0?Color.white:tint;
                if(o.Type==4)
                {
                    // Split feather tips peel off behind the rooster's wings.
                    var feather=forward*.46f+ray*.32f+Vector3.up*.23f;
                    var end=start+feather;
                    var side=Vector3.Cross(feather,Vector3.up).normalized*.18f;
                    Quad(start,start+feather*.6f-side,end,start+feather*.67f+side,
                        Fade(tint,1-u),Fade(Color.white,1-u));
                }
                else if(o.Type==11)Star(start,ray,.18f*(1-u),j%2==0?tint:charges[3]);
                else
                {
                    var size=o.Type==7?.14f:o.Type==12?.36f:o.Type==2?.46f:.72f;
                    Streak(start,forward*size+ray*.1f,.087f*(1-u),accent,Fade(tint,.17f));
                }
            }
        }

        void Scatter(SimPulse p)
        {
            int type=p.Type;
            if(type<0 || type>12 && type!=SimRace.Stun)return;
            float u=(sim.Tick-p.Tick)*SimRace.Dt/(p.Radius<4?.26f:.56f);
            var center=Point(p.At);
            var c=PrizePaint(type);
            for(int j=0;j<16;j++)
            {
                float a=j*2.399963f;
                var outwards=Spoke(a);
                var side=Spoke(a+Mathf.PI*.5f);
                float h=(.68f+.16f*(j%5))*u*(1-u);
                var at=center+outwards*(p.Radius*u*(1.74f+.09f*(j%4)))+Vector3.up*(h*7);
                var glint=Color.Lerp(Color.white,c,u);
                float scale=1-u*u;
                switch(type)
                {
                    case 1: // Mud droplets follow staggered, falling arcs.
                        Streak(at,Vector3.up*(-.52f+u*1.13f),.21f*scale,c,new Color(.33f,.12f,.06f));
                        break;
                    case 4: case 7: case 12:
                        // Feathers, flying kernels and pumpkin seeds.
                        var wide=side*scale*(type==7?.21f:.31f);
                        var tall=(Vector3.up*Mathf.Cos(u*7+j)+outwards*Mathf.Sin(u*7+j))*scale*(type==7?.22f:.57f);
                        Quad(at+tall,at+wide,at-tall,at-wide,c,glint);
                        break;
                    case 6:
                        // Alternating sound pulses inside the bell's range.
                        if((j&1)!=0)break;
                        at=center+outwards*(p.Radius*(1-(1-u)*(1-u))*.72f);
                        Streak(at+Vector3.up*1.46f,Vector3.up*1.46f,.14f*scale,c,Fade(c,0));
                        break;
                    case SimRace.Stun:
                        Star(center+outwards*(p.Radius*(.38f+.52f*u))+Vector3.up*(.46f+6*h),side,scale,c);
                        break;
                    case 11:Star(at,side,.51f*scale,j%3==0?charges[3]:c);break;
                    default:
                        // Cut straw and tumbling stems.
                        Streak(at,(outwards+side*Mathf.Sin(j+u*9))*.83f,.085f*scale,glint,c);
                        break;
                }
            }
        }

        void PowerMarks(SimKart k,float time)
        {
            if(k.Down || k.Finished>=0)return;
            var pos=shown[k.Seat];
            if(k.Boost<=time && k.Shield<=time && k.StunnedUntil<=time &&
                (k.Running || time-k.RepairedAt>=1.12f))return;
            if(!VisibleEffect(pos,8))return;
            var mount=Rotation(k.Heading);
            if(!k.Running && time-k.RepairedAt<1.12f)
                for(int j=0;j<7;j++)
                {
                    float u=(time-k.RepairedAt-j*.082f)/.62f;
                    if(u<=0 || u>=1)continue;
                    var center=pos+Spoke(j*2.39996f)*1.63f+Vector3.up*(.31f+u*2.47f);
                    float w=.39f*Mathf.Sin(u*Mathf.PI);
                    var x=mount*Vector3.right*w;
                    var y=Vector3.up*w;
                    Quad(center-y-x*.31f,center-y+x*.31f,center+y+x*.31f,center+y-x*.31f,Lime,Color.white);
                    Quad(center-x+y*.31f,center-x-y*.31f,center+x-y*.31f,center+x+y*.31f,Lime,Lime);
                }
            if(k.Shield>time || k.StunnedUntil>time)
            {
                bool dizzy=k.StunnedUntil>time;
                for(int j=0;j<5;j++)
                {
                    float a=time*(dizzy?9:3)+j*1.256637f;
                    var center=pos+Spoke(a)*(dizzy?.88f:2.18f)+Vector3.up*((dizzy?2.65f:1.4f)+Mathf.Sin(a*2)*.37f);
                    Star(center,Spoke(a+1.571f),.31f+.18f*Mathf.Sin(a*5),dizzy?charges[4]:Lime);
                }
            }
            if(k.Boost<=time || (k.UsedItem!=9 && k.UsedItem!=3) || time-k.UsedAt>(k.UsedItem==9?.96f:2.45f))return;
            for(int j=0;j<12;j++)
            {
                float u=Mathf.Repeat(time*5+j*.083333f,1);
                var at=pos+mount*new Vector3((j%2==0?-1:1)*(1+.62f*u),.63f+u*Mathf.Cos(j*6.7f),-1.36f-u*4.31f);
                if(k.UsedItem==3)Star(at,mount*Vector3.right,.25f*(1-u),charges[4]);
                else Streak(at,mount*Vector3.forward*(.8f+u),.089f*(1-u),charges[4],Fade(charges[2],0));
            }
        }

        void DrawPrizeEffects()
        {
            if(!prizeMesh)
            {
                var node=Parent(new GameObject("Power-up effects"),props).gameObject;
                prizeMesh=new Mesh{name="Prize trail and impact mesh"};
                prizeMesh.MarkDynamic();
                node.AddComponent<MeshFilter>().sharedMesh=prizeMesh;
                var renderer=node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=glow;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            fxVertices.Clear();
            fxColors.Clear();
            planesReady=false;
            foreach(var pair in projectiles)TrailMarks(pair.Key,pair.Value.root.position);
            foreach(var w in waves)Scatter(w.pulse);
            if(sim.Time>=0)foreach(var k in sim.Karts)PowerMarks(k,sim.Time);
            if(fxVertices.Count==0 && prizeMesh.vertexCount==0)return;
            prizeMesh.Clear();
            if(fxVertices.Count==0)return;
            prizeMesh.SetVertices(fxVertices);
            prizeMesh.SetColors(fxColors);
            prizeMesh.SetTriangles(fxIndices,0,fxVertices.Count/4*6,0);
        }
    }
}
