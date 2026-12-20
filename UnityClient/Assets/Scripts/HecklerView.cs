using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    // All contacts are resolved by SimRace. These rigs just perform the throw.
    sealed class HecklerView : IDisposable
    {
        const int Red=0xe21c32,White=0xfff7dc,Ink=0x22132e,Skin=0xffb273,Blue=0x2cbfff,Tin=0xdfefff;
        readonly Dictionary<int,Material> paint=new Dictionary<int,Material>();
        readonly Font font=Resources.Load<Font>("UI/bungee");
        sealed class Rig
        {
            public Transform Root,Arm,FreeArm,Head,Mouth,Can;
            public readonly Transform[] Legs=new Transform[2];
            public Transform[] Drops=new Transform[6];
            public int Seen;
        }
        readonly Rig[] rigs;
        readonly KartSound sound;
        int voice;
        static Transform Bone(Transform p,Vector3 v)
        {
            var t=new GameObject("Pivot").transform;t.SetParent(p,false);t.localPosition=v;return t;
        }
        Transform Part(Transform parent,PrimitiveType type,int c,float x,float y,float z,float sx,float sy,float sz)
        {
            var g=GameObject.CreatePrimitive(type);
            Object.Destroy(g.GetComponent<Collider>());
            var t=g.transform;t.SetParent(parent,false);t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(sx,sy,sz);
            if(!paint.TryGetValue(c,out var m))
            {
                m=new Material(Resources.Load<Shader>("KartArt"));
                m.color=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                m.SetFloat("_Solid",1);
                m.SetFloat("_Gloss",c==Tin?.82f:.28f);
                paint.Add(c,m);
            }
            g.GetComponent<Renderer>().sharedMaterial=m;
            return t;
        }
        Transform Ball(Transform t,int c,float x,float y,float z,float w,float h,float d)
            =>Part(t,PrimitiveType.Sphere,c,x,y,z,w,h,d);
        void Label(Transform parent,string word,Color color,Vector3 pos,float height)
        {
            var t=Bone(parent,pos);t.localRotation=Quaternion.Euler(0,180,0);
            var tm=t.gameObject.AddComponent<TextMesh>();tm.font=font;tm.fontSize=72;
            tm.characterSize=height*10/72;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;
            tm.text=word;tm.color=color;t.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        }
        public GameObject Beer(Transform parent)
        {
            var can=Bone(parent,Vector3.zero);can.name="Prairie beer";
            Part(can,PrimitiveType.Cylinder,0xe88918,0,0,0,.36f,.281f,.36f);
            for(int i=-1;i<=1;i+=2)
            {
                Part(can,PrimitiveType.Cylinder,Tin,0,i*.29f,0,.37f,.022f,.37f);
                Part(can,PrimitiveType.Cylinder,Ink,0,i*.222f,0,.361f,.017f,.361f);
            }
            Ball(can,White,0,0,.145f,.365f,.27f,.1f);
            Label(can,"BEER",new Color(.2f,.08f,.05f),new Vector3(0,0,.204f),.103f);
            return can.gameObject;
        }

        void Sheriff(Rig rig)
        {
            var p=rig.Root;
            p.name="Sun City sheriff";
            const int Gold=0xffc126, Leather=0x7c351e;
            Ball(p,Leather,0,1.3f,0,1.3f,1.52f,1);
            Ball(p,White,0,1.42f,.33f,.72f,1,.4f);
            Ball(p,Ink,0,.89f,0,1.32f,.31f,1.05f);
            Ball(p,Red,0,1.78f,0,1.32f,.34f,1.1f);
            for(int s=-1;s<=1;s+=2)
            {
                Ball(p,Ink,s*.32f,.61f,0,.52f,.93f,.61f);
                Ball(p,Leather,s*.34f,.18f,.11f,.65f,.42f,.84f);
            }
            var head=rig.Head=Bone(p,new Vector3(0,2.41f,0));
            Ball(head,Skin,0,0,0,1.57f,1.51f,1.44f);
            Ball(head,Leather,0,.46f,0,2.6f,.19f,2.19f);
            Ball(head,0xe5a248,0,.75f,0,1.58f,.99f,1.47f);
            Ball(head,Ink,0,.61f,0,1.67f,.24f,1.53f);
            for(int s=-1;s<=1;s+=2)
            {
                Ball(head,White,s*.26f,.09f,.63f,.41f,.41f,.18f);
                Ball(head,Ink,s*.23f,.07f,.72f,.16f,.22f,.048f);
                Ball(head,Ink,s*.26f,.29f,.72f,.5f,.1f,.072f).localEulerAngles=new Vector3(0,0,s*17);
                Ball(head,Leather,s*.31f,-.28f,.72f,.78f,.28f,.19f).localEulerAngles=new Vector3(0,0,-s*18);
            }
            Ball(head,0xff945c,0,-.12f,.73f,.36f,.29f,.25f);
            for(int j=0;j<5;j++)
                Part(head,PrimitiveType.Cube,Gold,0,.69f,.79f,.105f,.46f,.06f).localEulerAngles=new Vector3(0,0,j*72);
            var arm=rig.Arm=Bone(p,new Vector3(.31f,1.44f,.46f));
            Ball(arm,Leather,0,0,.32f,.54f,.52f,1.15f);
            Ball(arm,Skin,-.5f,0,.48f,.52f,.48f,.54f);
            for(int s=-1;s<=1;s+=2)
                Part(arm,PrimitiveType.Cylinder,Ink,-.29f+s*.16f,.18f,.85f,.31f,.78f,.31f).localEulerAngles=Vector3.right*90;
            rig.Can=Ball(arm,Gold,-.29f,.18f,1.76f,1,1,1);
            for(int j=0;j<6;j++)rig.Drops[j]=Ball(p,j%2==0?Gold:White,0,0,0,.25f,.25f,.25f);
        }

        void DrawSheriff(SimRace sim,SimHeckler h,Rig rig,float age,float nearest)
        {
            float pop=Mathf.Clamp01(1-age*4);
            rig.Root.localPosition=new Vector3(h.X,h.Y,h.Z);
            rig.Root.localRotation=Quaternion.Euler(0,Mathf.LerpAngle(h.Yaw* Mathf.Rad2Deg,
                h.Retreat.Facing*Mathf.Rad2Deg,h.Retreat.Run),0);
            rig.Head.localRotation=Quaternion.Euler(9*h.Windup,18*Mathf.Sin(sim.Time*3)*(1-h.Windup),0);
            rig.Arm.localRotation=Quaternion.Euler(26*(1-h.Windup)*(1-pop)-19*pop,0,0);
            rig.Can.localScale=Vector3.one*(1.35f*pop);
            if(h.Throws!=rig.Seen && nearest<75*75 && age<.35f)sound.Breakaway(false,.95f);
            rig.Seen=h.Throws;
            var target=sim.Sample(h.Distance,h.Aim);
            for(int j=0;j<6;j++)
            {
                var spark=rig.Drops[j];
                float angle=j*Mathf.PI/3;
                var end=new Vector3(target.X,.18f+target.Y,target.Z)+
                    Quaternion.Euler(0,target.Yaw*Mathf.Rad2Deg,0)*new Vector3(2.75f*Mathf.Cos(angle),0,6*Mathf.Sin(angle));
                spark.position=Vector3.Lerp(end,rig.Can.position,pop);
                spark.localScale=Vector3.one*(pop*.72f+h.Windup*.46f);
            }
        }

        public HecklerView(Transform root,SimRace sim,KartSound audio)
        {
            // CrossingView provides the plant-specific uniforms and wrench animation.
            rigs=new Rig[sim.Track.Id==8?0:sim.Hecklers.Length];sound=audio;
            if(System.Array.Exists(sim.Hecklers,h=>!h.Sheriff) && rigs.Length>0)
                for(int i=0;i<8;i++)KartSound.PrepareClip("Hecklers/"+i);
            voice=sim.Track.Id;
            for(int i=0;i<rigs.Length;i++)
            {
                var h=sim.Hecklers[i];
                var rig=rigs[i]=new Rig();
                var p=rig.Root=Bone(root,new Vector3(h.X,h.Y,h.Z));
                p.name="The bleachers • "+(i+1);
                p.localRotation=Quaternion.Euler(0,h.Yaw*Mathf.Rad2Deg-h.Side*22,0);
                if(h.Sheriff){Sheriff(rig);continue;}
                int denim=0x23396a, shirt=i%2==0?0x205dc6:0x932542;
                Ball(p,shirt,0,1.22f,0,1.21f,1.22f,.93f);
                Ball(p,denim,0,.82f,0,1,.49f,.8f);
                for(int s=-1;s<=1;s+=2)
                {
                    var leg=rig.Legs[(s+1)/2]=Bone(p,new Vector3(s*.24f,.823f,0));
                    Ball(leg,denim,0,-.333f,0,.45f,.95f,.54f);
                    Ball(leg,Ink,s*.03f,-.673f,.1f,.52f,.31f,.74f);
                }
                var head=rig.Head=Bone(p,new Vector3(0,2.11f,.08f));
                Ball(head,Skin,0,0,0,1.38f,1.35f,1.28f);
                Ball(head,Red,0,.45f,-.03f,1.55f,1,1.53f);
                Ball(head,Red,0,.3f,.52f,1.62f,.13f,1.06f);
                Ball(head,Red,0,.95f,0,.18f,.11f,.18f);
                Label(head,"MAGA",Color.white,new Vector3(0,.6f,.75f),.28f);
                for(int s=-1;s<=1;s+=2)
                {
                    Ball(head,Skin,s*.64f,-.09f,0,.24f,.35f,.29f);
                    Ball(head,White,s*.255f,.06f,.552f,.35f,.35f,.17f);
                    Ball(head,Ink,s*.23f,.033f,.64f,.15f,.19f,.053f);
                    Ball(head,Ink,s*.26f,.227f,.63f,.4f,.084f,.09f).localEulerAngles=new Vector3(0,0,-s*23);
                    Ball(head,0xf05d57,s*.407f,-.14f,.52f,.235f,.132f,.05f);
                }
                rig.Mouth=Ball(head,Ink,0,-.251f,.57f,.51f,.32f,.15f);
                Ball(head,0xf96766,0,-.32f,.627f,.32f,.12f,.052f);
                Ball(head,0xff9264,0,-.057f,.642f,.25f,.18f,.24f);
                for(int j=0;j<rig.Drops.Length;j++)rig.Drops[j]=Ball(head,Blue,0,0,0,.093f,.18f,.089f);
                var free=rig.FreeArm=Bone(p,new Vector3(-.56f,1.52f,0));
                Ball(free,shirt,0,.19f,0,.35f,.69f,.44f);
                Ball(free,Skin,0,.60f,.09f,.43f,.48f,.42f);
                var arm=rig.Arm=Bone(p,new Vector3(.6f,1.52f,0));
                Ball(arm,shirt,0,.23f,0,.42f,.6f,.45f);
                Ball(arm,Skin,0,.56f,0,.35f,.53f,.34f);
                rig.Can=Beer(arm).transform;rig.Can.localPosition=new Vector3(0,.9f,.14f);
                Ball(arm,Skin,0,.78f,0,.41f,.4f,.35f);
            }
        }
        public void Draw(SimRace sim,SimKart[] local)
        {
            float t=sim.Time;
            for(int i=0;i<rigs.Length;i++)
            {
                var h=sim.Hecklers[i];var rig=rigs[i];
                float nearest=float.PositiveInfinity;
                foreach(var k in local)nearest=Mathf.Min(nearest,(h.X-k.X)*(h.X-k.X)+(h.Z-k.Z)*(h.Z-k.Z));
                bool near=nearest<150*150;
                rig.Root.gameObject.SetActive(near);
                if(!near)continue;
                float age=t-h.ThrowTime;
                if(h.Sheriff){DrawSheriff(sim,h,rig,age,nearest);continue;}
                float wail=Mathf.Sin(16*t+i);
                float look=CrossingView.LookAtField(sim,rig.Root,out float rush);
                float beat=Mathf.Sin((h.Startled?16:7)*t+i*1.61f);
                float follow=Mathf.Clamp01(1-age*2);
                rig.Root.localPosition=new Vector3(h.X,h.Y+.15f*beat*beat,h.Z);
                rig.Root.localRotation=Quaternion.Euler(14*follow-11*h.Windup+13*h.Retreat.Run,
                    Mathf.LerpAngle(h.Yaw*Mathf.Rad2Deg-h.Side*22,h.Retreat.Facing*Mathf.Rad2Deg,h.Retreat.Run),beat*5);
                rig.Head.localRotation=Quaternion.Euler(-6-10*h.Windup,7*wail+look*35,wail*6);
                rig.FreeArm.localRotation=Quaternion.Euler(48+39*h.Windup,0,87+54*beat-24*rush);
                for(int j=0;j<2;j++)
                    rig.Legs[j].localRotation=Quaternion.Euler((1-2*j)*beat*(15+20*rush+29*h.Retreat.Run),0,0);
                rig.Mouth.localScale=new Vector3(.49f,.29f+wail*.115f,.14f);
                float wind=age<.46f?Mathf.Lerp(113,23,age/.46f):Mathf.Lerp(25+9*wail,-95,h.Windup);
                rig.Arm.localRotation=Quaternion.Euler(wind,0,-18);
                rig.Can.gameObject.SetActive(age>.88f);
                for(int j=0;j<6;j++)
                {
                    float u=Mathf.Repeat(t*2.1f+j/6f,1);
                    rig.Drops[j].localPosition=new Vector3((j%2==0?1:-1)*(.26f+u*.36f),-.07f-u*u*.81f,.654f+u*.14f);
                    rig.Drops[j].localScale=Vector3.one*(.11f*(1-u*.75f))+Vector3.up*.067f;
                }
                if(!h.Startled && h.Throws!=rig.Seen && age<.65f && nearest<75*75 && sound.Voice("Hecklers/"+(voice%8)))voice+=3;
                rig.Seen=h.Throws;
            }
        }
        public void Dispose(){ foreach(var m in paint.Values)Object.Destroy(m); }
    }
}
