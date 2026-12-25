using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class PartyArt
    {
        // Same silhouettes and colours as paw-pals.js. Each row is an
        // ellipsoid's centre, three radii and the tilt in degrees.
        [Serializable] sealed class Palette { public Figure[] figures = null; }
        [Serializable] sealed class Figure { public string name = ""; public Part[] parts = null; }
        [Serializable] sealed class Part { public string color = ""; public float[] ovals = null; }

        public readonly Mesh[] Toys = new Mesh[8];
        public Mesh PawPad;
        void BuildPals(Builder builder)
        {
            var figures=JsonUtility.FromJson<Palette>(Resources.Load<TextAsset>("PawPals").text).figures;
            if(figures.Length!=Toys.Length)throw new InvalidOperationException("Missing Paw Pals art");
            for (int i=0;i<figures.Length;i++)
            {
                foreach (var part in figures[i].parts)
                {
                    if (!ColorUtility.TryParseHtmlString("#"+part.color,out var tint))
                        throw new InvalidOperationException("Invalid toy colour "+part.color);
                    var a=part.ovals;
                    for (int j=0;j<a.Length;j+=7)
                    {
                        bool big=a[j+3]>=.65f;
                        builder.Oval(new Vector3(a[j],a[j+1],a[j+2]),
                            new Vector3(a[j+3],a[j+4],a[j+5]),tint,big?16:10,big?12:7,a[j+6]);
                    }
                }
                Toys[i]=builder.Finish(figures[i].name,kit);
            }
            void Disc(float r,float y,Color32 tint)
            {
                r*=SimRace.PawRadius;
                builder.Oval(Vector3.up*y,new Vector3(r,.035f,r*1.25f),tint,28,4);
            }
            Disc(1,0,Navy);
            Disc(.92f,.045f,Mint);
            Disc(.78f,.09f,new Color32(17,96,170,255));
            PawPad=builder.Finish("High five pad",kit);
        }
    }

    sealed partial class RaceWorld
    {
        sealed class Fan
        {
            public Transform Root, Body, Left, Right, Paw, Pad;
            public float Side;
        }

        Fan[,] fans;
        bool courseCrowned;
        Transform[,] ducklings, hats;
        int[] greeted;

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
            fans=new Fan[local.Length,sim.Pals.Length];
            ducklings=new Transform[local.Length,3];
            hats=new Transform[local.Length,3];
            greeted=new int[local.Length];
            for(int seat=0;seat<local.Length;seat++)
            {
                int layer=27+seat;
                for(int j=0;j<sim.Pals.Length;j++)
                {
                    var p=sim.Pals[j];
                    var f=fans[seat,j]=new Fan{Side=Mathf.Sign(p.Lane)};
                    var pose=sim.Sample(p.D,p.Lane);
                    f.Root=Parent(new GameObject("High five "+j),props);
                    f.Root.SetPositionAndRotation(Point(pose),Rotation(pose.Yaw));
                    f.Body=Toy(f.Root,toys[p.Friend],partyPaint,layer);
                    if(sim.BunnyEars)Toy(f.Body,toys[6],partyPaint,layer);
                    else if(courseCrowned)Toy(f.Body,toys[7],partyPaint,layer);
                    Transform Arm(int sign)
                    {
                        var arm=Parent(new GameObject("Wave"),f.Body);
                        arm.localPosition=new Vector3(sign*.87f,-.58f,.11f);
                        var paw=Toy(arm,toys[4],partyPaint,layer);
                        paw.localPosition=new Vector3(sign*.46f,.49f,.50f);
                        return arm;
                    }
                    f.Left=Arm(-1);
                    f.Right=Arm(1);
                    f.Paw=Toy(f.Root,toys[5],partyPaint,layer);
                    f.Pad=Toy(f.Root,partyArt.PawPad,partyRoad,layer);
                    f.Pad.localPosition=Vector3.up*.14f;
                    f.Pad.localRotation=Quaternion.Euler(pose.Pitch*Rad,0,pose.Roll*Rad);
                    f.Root.gameObject.SetActive(false);
                }
                for (int i=0;i<3;i++)
                {
                    var duck=ducklings[seat,i]=Toy(world.transform,toys[3],partyRoad,layer);
                    hats[seat,i]=Toy(duck,toys[7],partyRoad,layer);
                    duck.gameObject.SetActive(false);
                }
            }
        }

        void DrawPals()
        {
            float t=sim.Time;
            for (int seat=0;seat<local.Length;seat++)
            {
                var k=local[seat];
                for (int j=0;j<sim.Pals.Length;j++)
                {
                    var f=fans[seat,j];
                    float gap=sim.Pals[j].D-k.Distance;
                    bool show=gap<160 && gap> -24 && k.Cut<0 && k.Finished<0;
                    if(f.Root.gameObject.activeSelf!=show)f.Root.gameObject.SetActive(show);
                    if(!show)continue;
                    bool pending=k.PalIndex<=j;
                    if(f.Paw.gameObject.activeSelf!=pending)
                    {
                        f.Paw.gameObject.SetActive(pending);
                        f.Pad.gameObject.SetActive(pending);
                    }
                    float near=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,62,Math.Abs(gap)));
                    float wave=Mathf.Sin(9*t+j);
                    f.Body.localPosition=new Vector3(3.15f*f.Side,3.4f+.25f*Mathf.Sin(4*t)+.5f*near,0);
                    f.Body.localRotation=Quaternion.Euler(0,180+15*f.Side,-f.Side*(7+4*wave+6*near));
                    f.Body.localScale=Vector3.one*(1.31f+.12f*near);
                    float a=31+24*wave+14*near;
                    f.Left.localRotation=Quaternion.Euler(0,0,-a);
                    f.Right.localRotation=Quaternion.Euler(0,0,a);
                    f.Paw.localPosition=Vector3.up*(2.5f+.18f*wave);
                    f.Paw.localRotation=Quaternion.Euler(0,180+21*Mathf.Cos(3*t),0);
                    f.Paw.localScale=Vector3.one*((1+.06f*Mathf.Sin(5*t))*Mathf.SmoothStep(0,1,gap/8));
                }
                if (k.HighFives>greeted[seat])
                {
                    greeted[seat]=k.HighFives;
                    if (t-k.FiveAt<.45f)
                    {
                        controls.Rumble(seat,.27f,.1f);
                        var forward=Rotation(k.Motion)*Vector3.forward;
                        for (int n=0;n<(RaceGraphics.Fast?12:24);n++)
                        {
                            float angle=n*2.4f;
                            Vector3 v=new Vector3(Mathf.Sin(angle),.6f+n%4*.27f,Mathf.Cos(angle));
                            Fleck(starBits[seat],Position(k)+Vector3.up+v,
                                forward*(k.GroundSpeed*.91f)+v*5,n%2==0?PartyArt.Mint:PartyArt.Gold,.55f,.63f,n);
                        }
                    }
                }
                if(k.HighFives==3)DrawDucks(seat,t,false);
            }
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
