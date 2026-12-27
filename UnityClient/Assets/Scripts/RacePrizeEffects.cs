using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // All split views share a single transparent mesh. Every star
        // follows the road and driver in world space.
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

        static Vector3 Spoke(float a)=>new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));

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

        void PowerMarks(SimKart k,float time)
        {
            if(k.Finished>=0 || k.Shield<=time && k.Boost<=time)return;
            var pos=shown[k.Seat];
            if(!VisibleEffect(pos,8))return;
            if(k.Shield>time)
                for(int j=0;j<5;j++)
                {
                    float a=time*3+j*1.256637f;
                    var center=pos+Spoke(a)*2.18f+Vector3.up*(1.4f+Mathf.Sin(a*2)*.37f);
                    Star(center,Spoke(a+1.571f),.31f+.18f*Mathf.Sin(a*5),Lime);
                }
            if(k.Boost<=time || k.UsedItem!=3 && k.UsedItem!=9 || time-k.UsedAt>2.45f)return;
            var mount=Rotation(k.Heading);
            for(int j=0;j<12;j++)
            {
                float u=Mathf.Repeat(time*5+j*.083333f,1);
                var at=pos+mount*new Vector3((j%2==0?-1:1)*(1+.62f*u),.63f+u*Mathf.Cos(j*6.7f),-1.36f-u*4.31f);
                Star(at,mount*Vector3.right,.25f*(1-u),charges[4]);
            }
        }

        // Round the head of somebody who has just been knocked out of a kart.
        void SeeStars(SimKart k,float time)
        {
            if(!k.Crawling || k.Finished>=0)return;
            var pos=shown[k.Seat]+Rotation(k.Heading)*Vector3.forward*.75f+Vector3.up*1.75f;
            if(!VisibleEffect(pos,2))return;
            for(int j=0;j<4;j++)
            {
                float a=time*4.4f+j*1.5708f;
                Star(pos+Spoke(a)*.72f+Vector3.up*(.1f*Mathf.Sin(a*2)),Spoke(a+1.571f),.2f,j%2==0?charges[4]:Aqua);
            }
        }

        void DrawPrizeEffects(float fraction)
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
            if(sim.Time>=0)
            {
                foreach(var k in sim.Karts){PowerMarks(k,sim.Time);SeeStars(k,sim.Time);}
                DrawLasers(fraction);
                DrawRipples(fraction);
                DrawStorms();
            }
            if(fxVertices.Count==0 && prizeMesh.vertexCount==0)return;
            prizeMesh.Clear();
            if(fxVertices.Count==0)return;
            prizeMesh.SetVertices(fxVertices);
            prizeMesh.SetColors(fxColors);
            prizeMesh.SetTriangles(fxIndices,0,fxVertices.Count/4*6,0);
        }
    }
}
