using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class PartyArt
    {
        // Same silhouettes and colours as paw-pals.js. An oval is a centre,
        // three radii and a tilt in degrees; a limb is two centres with a
        // radius each; a block is a centre, a size and its bevel.
        [Serializable] sealed class Palette { public Figure[] figures = null; public PalMoves.Move[] moves = null; }
        [Serializable] sealed class Figure { public string name = ""; public float[] at = null; public Part[] parts = null; }
        [Serializable] sealed class Part
        {
            public string color = "";
            public float[] ovals = null, limbs = null, blocks = null, poly = null;
        }

        // Eight pieces for each of the three pals, then the shared toys.
        public const int Duck=24,Ears=25,Crown=26,Print=27,Lit=28,Burst=29,Rays=30,Confetti=31;
        public readonly Mesh[] Toys = new Mesh[32];
        public readonly Vector3[] Joints = new Vector3[32];
        public PalMoves.Move[] Moves;
        void BuildPals(Builder builder)
        {
            var art=JsonUtility.FromJson<Palette>(Resources.Load<TextAsset>("PawPals").text);
            Moves=art.moves;
            if(art.figures.Length!=Toys.Length || Moves.Length!=3)throw new InvalidOperationException("Missing Paw Pals art");
            void Each(float[] a,int n,Action<int> draw)
            {
                if(a!=null)for(int j=0;j<a.Length;j+=n)draw(j);
            }
            for (int i=0;i<Toys.Length;i++)
            {
                var figure=art.figures[i];
                if(figure.at!=null && figure.at.Length==3)Joints[i]=new Vector3(figure.at[0],figure.at[1],figure.at[2]);
                foreach (var part in figure.parts)
                {
                    if (!ColorUtility.TryParseHtmlString("#"+part.color,out var tint))
                        throw new InvalidOperationException("Invalid toy colour "+part.color);
                    float[] a=part.ovals,b=part.limbs,c=part.blocks;
                    Each(a,7,j =>
                    {
                        bool big=a[j+3]>=.33f;
                        builder.Oval(new Vector3(a[j],a[j+1],a[j+2]),
                            new Vector3(a[j+3],a[j+4],a[j+5]),tint,big?24:12,big?16:8,a[j+6]);
                    });
                    Each(b,8,j => builder.Limb(new Vector3(b[j],b[j+1],b[j+2]),b[j+3],
                        new Vector3(b[j+4],b[j+5],b[j+6]),b[j+7],tint));
                    Each(c,7,j => builder.Block(new Vector3(c[j],c[j+1],c[j+2]),
                        new Vector3(c[j+3],c[j+4],c[j+5]),c[j+6],tint));
                    if(part.poly!=null && part.poly.Length>0)builder.Cutout(part.poly,tint);
                }
                Toys[i]=builder.Finish(figure.name,kit);
            }
        }

        sealed partial class Builder
        {
            // A tapered capsule, so an arm runs into its shoulder and its paw.
            public void Limb(Vector3 a,float r,Vector3 b,float s,Color32 c)
            {
                const int around=12,cap=4;
                var axis=b-a;
                var q=Quaternion.FromToRotation(Y,axis);
                for(int i=0;i<=2*cap+1;i++)
                {
                    bool end=i>cap;
                    float angle=(end?i-1-cap:i-cap)*Mathf.PI*.5f/cap;
                    float w=Mathf.Cos(angle),h=Mathf.Sin(angle);
                    for(int j=0;j<around;j++)
                    {
                        float t=j*Turn/around;
                        var n=q*new Vector3(Mathf.Sin(t)*w,h,Mathf.Cos(t)*w);
                        int v=points.Count,next=(j+1)%around-j;
                        Vertex((end?b:a)+n*(end?s:r),n,c);
                        if(i>0)Quad(v-around,v-around+next,v+next,v);
                    }
                }
            }

            // A flat badge or pennant, drawn as a fan around its middle.
            public void Cutout(float[] outline,Color32 c)
            {
                int n=outline.Length/2-1;
                var middle=Vector3.zero;
                for(int i=1;i<=n;i++)middle+=new Vector3(outline[2*i],outline[2*i+1],0)/n;
                middle.z=outline[0];
                for(int face=-1;face<=1;face+=2)
                {
                    var lift=Z*(face*outline[1]*.5f);
                    int center=points.Count;
                    Vertex(middle+lift,Z*face,c);
                    for(int i=1;i<=n;i++)
                    {
                        Vertex(new Vector3(outline[2*i],outline[2*i+1],outline[0])+lift,Z*face,c);
                        faces.Add(center);faces.Add(center+i);faces.Add(center+i%n+1);
                    }
                }
                for(int i=1;i<=n;i++)
                {
                    int j=i%n+1,v=points.Count;
                    var p=new Vector3(outline[2*i],outline[2*i+1],outline[0]);
                    var q=new Vector3(outline[2*j],outline[2*j+1],outline[0]);
                    var side=Vector3.Cross(Z,q-p).normalized;
                    var lift=Z*(outline[1]*.5f);
                    Vertex(p-lift,side,c);Vertex(q-lift,side,c);Vertex(q+lift,side,c);Vertex(p+lift,side,c);
                    Quad(v,v+1,v+2,v+3);
                }
            }
        }
    }

    sealed partial class RaceWorld
    {
        PalVisitor[,] visitors;
        Material palPaint;
        bool courseCrowned;
        Transform[,] ducklings, hats;
        float[] slapped;

        static Transform Toy(Transform parent,Mesh mesh, Material material,int layer)
        {
            var node=new GameObject(mesh.name){layer=layer};
            node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=node.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return Parent(node,parent);
        }

        void PreparePals()
        {
            var toys=partyArt.Toys;
            // A pal passes close by the camera on its way back.
            palPaint=new Material(partyPaint);
            palPaint.SetFloat("_Dissolve",2.6f);
            visitors=new PalVisitor[local.Length,sim.Pals.Length];
            ducklings=new Transform[local.Length,3];
            hats=new Transform[local.Length,3];
            slapped=new float[local.Length];
            for(int seat=0;seat<local.Length;seat++)
            {
                int layer=27+seat;
                slapped[seat]=local[seat].FiveAt;
                for(int j=0;j<sim.Pals.Length;j++)
                    visitors[seat,j]=new PalVisitor(sim,j,partyArt,props,palPaint,partyRoad,ellipse,glow,layer,courseCrowned);
                for (int i=0;i<3;i++)
                {
                    var duck=ducklings[seat,i]=Toy(world.transform,toys[PartyArt.Duck],partyRoad,layer);
                    hats[seat,i]=Toy(duck,toys[PartyArt.Crown],partyRoad,layer);
                    duck.gameObject.SetActive(false);
                }
            }
        }

        void DrawPals()
        {
            for (int seat=0;seat<local.Length;seat++)
            {
                var k=local[seat];
                // Follow the kart as it is drawn, between two ticks of the race.
                var slip=shown[k.Seat]-Position(k);
                float late=Vector3.Dot(slip,Rotation(k.RoadYaw)*Vector3.forward);
                if(Math.Abs(late)>4)late=0;
                float t=sim.Time+Mathf.Clamp(late/Mathf.Max(1,k.Speed),-SimRace.Dt,0), distance=k.Distance+late;
                var glove=shown[k.Seat]+Vector3.up*2.4f;
                var rig=k.Running?riders[k.Seat]:bodies[k.KartId];
                if(rig.HasDriver && !k.Flying && !k.Aloft && k.Rise<=0 && !(k.Running && k.Gun>0))
                {
                    int side=PalMoves.Driver(sim,k,distance,t,out float reach,out float outward,out float up);
                    if(side!=0 && reach>0)glove=rig.HighFive(side,reach,outward,up);
                }
                for (int j=0;j<sim.Pals.Length;j++)
                {
                    var pal=visitors[seat,j];
                    pal.Draw(sim,k,distance,t,controls.Rear[seat],glove);
                    if(pal.Flying && emitTwinkle)
                        Fleck(starShine[seat],pal.Heart+Rotation(prizeStep*2.4f)*Vector3.forward*.7f,
                            Rotation(k.Motion)*Vector3.forward*(k.GroundSpeed*.55f),
                            prizeStep%2==0?PartyArt.Gold:PartyArt.Mint,.8f,.42f,prizeStep);
                }
                if (k.FiveAt>slapped[seat])
                {
                    slapped[seat]=k.FiveAt;
                    if (sim.Time-k.FiveAt<.45f)
                    {
                        controls.Rumble(seat,.42f,.09f);
                        audio.Breakaway(false,.42f);
                        audio.JumpTone(2);
                        var forward=Rotation(k.Motion)*Vector3.forward;
                        for (int n=0;n<(RaceGraphics.Fast?10:20);n++)
                        {
                            float angle=n*2.4f;
                            Vector3 v=new Vector3(Mathf.Sin(angle),.4f+n%4*.27f,Mathf.Cos(angle));
                            Fleck(starBits[seat],glove+v*.4f,
                                forward*(k.GroundSpeed*.91f)+v*6,n%2==0?PartyArt.Mint:PartyArt.Gold,.5f,.55f,n);
                        }
                    }
                }
                if(k.HighFives==3)DrawDucks(seat,sim.Time,false);
            }
        }

        // A short nudge toward the slap, on top of the ordinary chase camera.
        void KickFive(int seat,SimKart k)
        {
            float age=sim.Time-k.FiveAt;
            if(age<0 || age>=.5f || k.PalIndex==0 || sim.Pals.Length==0)return;
            float shake=Mathf.Exp(-age*9)*Mathf.Sin(age*38+.6f);
            cameras[seat].transform.Rotate(.57f*shake,0,-Math.Sign(sim.Pals[k.PalIndex-1].Lane)*1.2f*shake);
        }

        void DrawDucks(int seat,float t,bool parade)
        {
            var k=local[seat];
            var parent=vehicles[k.Seat].transform;
            for (int i=0;i<3;i++)
            {
                var duck=ducklings[seat,i];
                if(!duck.gameObject.activeSelf)duck.gameObject.SetActive(true);
                var hat=hats[seat,i].gameObject;
                if(hat.activeSelf!=k.WonCrown)hat.SetActive(k.WonCrown);
                if(parade)duck.gameObject.layer=hat.layer=0;
                float angle=parade?t*2+i*2.094f:.64f+i*.94f;
                float phase=t*5.8f-i*.94f;
                var offset=new Vector3(-Mathf.Sin(angle)*2.64f,1.18f+.28f*Mathf.Sin(phase),Mathf.Cos(angle)*2.16f);
                duck.SetPositionAndRotation(parent.position+parent.rotation*offset,
                    parent.rotation*Quaternion.Euler(0,(parade?0:180)+15*Mathf.Sin(phase),13*Mathf.Cos(phase)));
                duck.localScale=Vector3.one*(.43f*(parade?1:Mathf.SmoothStep(0,1,(t-k.FiveAt-i*.13f)/.45f)));
            }
        }

        void ParadePals(float age)
        {
            if(ducklings==null)return;
            for(int i=0;i<local.Length;i++)
                if(local[i].HighFives==3)DrawDucks(i,age,true);
        }
    }
}
