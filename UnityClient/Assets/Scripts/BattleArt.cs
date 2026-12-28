using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class PartyArt
    {
        // Toy shells share the seat rig and suspension with the race karts.
        internal static Mesh BattleBody(BattleRide kind,List<Mesh> kit)
        {
            var b=new Builder();
            void Box(float x,float y,float z,float w,float h,float l,Color32 c,float bevel=.07f)
                => b.Block(new Vector3(x,y,z),new Vector3(w,h,l),bevel,c);
            void Wheel(float x,float y,float z,float r,float w,Color32 color)
            {
                void Axle(float size,float half,Color32 c)
                {
                    b.Limb(new Vector3(x-half,y,z),new Vector3(x+half,y,z),size,size,c,16);
                }
                Axle(r,w,Navy);
                Axle(r*.68f,w+r*.29f,color);
                Axle(r*.41f,w+r*.51f,Steel);
                Axle(r*.25f,w+r*.65f,Cream);
            }
            if(kind==BattleRide.Motorcycle)
            {
                Wheel(0,.69f,1.41f,.69f,.09f,Gold);
                Wheel(0,.69f,-1.28f,.69f,.14f,Gold);
                Box(0,.85f,.12f,.72f,.63f,1.83f,Pink,.18f);
                Box(0,.60f,.15f,.89f,.51f,1.13f,Navy,.16f);
                Box(0,1.19f,-.32f,.74f,.25f,1.27f,Navy);
                Box(0,1.52f,1.10f,1.42f,.14f,.18f,Steel,.05f);
                for(int s=-1;s<=1;s+=2)
                {
                    b.Limb(new Vector3(.32f*s,.68f,1.42f),new Vector3(.32f*s,1.51f,1.09f),.085f,.11f,Gold);
                    b.Limb(new Vector3(.4f*s,.64f,-.18f),new Vector3(.46f*s,.87f,-1.42f),.12f,.18f,Steel);
                    for(int j=0;j<4;j++)Box(.44f*s,.56f+j*.082f,.12f,.08f,.049f,.62f,Steel,.02f);
                }
                b.Oval(new Vector3(0,1.55f,1.38f),new Vector3(.31f,.31f,.19f),Lemon);
                Box(0,1.36f,-1.13f,.68f,.15f,.72f,Pink);
            }
            else if(kind==BattleRide.Chopper)
            {
                b.Oval(new Vector3(0,.92f,.27f),new Vector3(1.15f,.74f,1.82f),Orange,16,8);
                b.Oval(new Vector3(0,1.18f,1.14f),new Vector3(.88f,.48f,.88f),Cyan,16,8);
                Box(0,1.08f,-1.98f,.42f,.47f,2.72f,Gold);
                Box(0,1.39f,-3.21f,.19f,1.11f,.67f,Pink);
                Box(0,1.24f,-2.9f,2,.14f,.59f,Navy);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(1.42f*s,1.14f,0,1.86f,.22f,.73f,Navy);
                    b.Oval(new Vector3(2.07f*s,1.25f,0),new Vector3(.43f,.42f,.68f),Gold);
                    b.Limb(new Vector3(.87f*s,.12f,-1.42f),new Vector3(.87f*s,.12f,1.33f),.105f,.105f,Navy);
                    for(int j=-1;j<=1;j+=2)
                        b.Limb(new Vector3(.87f*s,.12f,j*.95f),new Vector3(.62f*s,.64f,j*.69f),.075f,.09f,Steel);
                }
            }
            else
            {
                bool tank=kind==BattleRide.Tank;
                Color32 tint=tank?Mint:Violet;
                Box(0,.78f,0,2.37f,.74f,3.87f,Navy,.22f);
                Box(0,1.11f,0,2.67f,.51f,3.62f,tint,.16f);
                Box(0,1.42f,.06f,1.99f,.41f,2.45f,tint,.16f);
                for(int s=-1;s<=1;s+=2)
                {
                    if(tank)
                    {
                        Box(1.11f*s,.54f,0,.71f,1.04f,4.02f,Navy,.34f);
                        for(int j=-2;j<=2;j++)Wheel(1.36f*s,.51f,.76f*j,.36f,.04f,Gold);
                        for(int j=-5;j<=5;j++)
                            Box(1.27f*s,.97f,j*.344f,.44f,.13f,.24f,Steel,.04f);
                    }
                    else
                    {
                        for(int j=-1;j<=1;j++)Wheel(1.16f*s,.54f,1.27f*j,.54f,.09f,Cyan);
                        for(int j=-1;j<=1;j++)
                            Box(1.32f*s,1.18f,j*1.07f,.18f,.41f,.96f,j==0?Gold:Violet);
                    }
                    Box(.87f*s,1.21f,1.8f,.45f,.21f,.16f,Lemon);
                    Box(.93f*s,1.21f,-1.8f,.45f,.21f,.16f,Pink);
                    Box(.68f*s,1.48f,-1.15f,.5f,.18f,.99f,Steel);
                    for(int j=0;j<4;j++)Box(.68f*s,1.58f,-1.45f+.19f*j,.42f,.05f,.10f,Navy,.02f);
                }
                if(tank)
                {
                    Box(0,1.64f,1.19f,1.46f,.68f,.98f,Navy,.21f);
                    Box(0,1.84f,1.21f,1.39f,.34f,1.08f,Mint,.15f);
                    b.Limb(new Vector3(0,1.68f,1.43f),new Vector3(0,1.68f,2.75f),.27f,.21f,Steel,12);
                    b.Limb(new Vector3(0,1.68f,2.68f),new Vector3(0,1.68f,2.96f),.32f,.32f,Gold,12);
                    b.Oval(new Vector3(0,1.68f,3.14f),new Vector3(.2f,.2f,.08f),Navy);
                }
                else
                {
                    Box(0,1.51f,1.36f,1.94f,.49f,.65f,Navy,.12f);
                    Box(0,1.56f,1.65f,1.65f,.21f,.16f,Cyan);
                    Box(0,.85f,1.97f,1.67f,.31f,.18f,Gold);
                }
            }
            return b.Finish(SimRace.RideName(kind),kit);
        }

        internal static Mesh PaintRotor(List<Mesh> kit)
        {
            var b=new Builder();
            for(int j=0;j<3;j++)
            {
                b.Spin=Quaternion.Euler(0,j*120,0);
                b.Block(new Vector3(0,0,.72f),new Vector3(.18f,.08f,1.47f),.035f,Navy);
                b.Block(new Vector3(0,0,1.45f),new Vector3(.18f,.08f,.26f),.035f,Pink);
            }
            b.Spin=Quaternion.identity;
            b.Oval(Vector3.zero,new Vector3(.22f,.17f,.22f),Cream);
            return b.Finish("Whirligig",kit);
        }

        internal static Mesh Launcher(bool rapid,List<Mesh> kit)
        {
            var b=new Builder();
            Color32 c=rapid?Pink:Cyan;
            b.Block(new Vector3(0,-1.41f,0),new Vector3(1.73f,.36f,1.73f),.14f,Navy);
            b.Block(new Vector3(0,-1.16f,0),new Vector3(1.45f,.17f,1.45f),.07f,Gold);
            b.Limb(Vector3.down,Vector3.down*.31f,.51f,.35f,Steel);
            b.Block(new Vector3(0,-.41f,0),new Vector3(1.55f,.73f,1.03f),.21f,c);
            for(int s=-1;s<=1;s+=2)
            {
                var p=new Vector3(s*.42f,-.44f,-.5f);
                var dir=new Vector3(0,.55f,.83f);
                float r=rapid?.13f:.34f;
                b.Limb(p,p+dir*1.59f,r,r,Navy,12);
                b.Limb(p+dir*1.47f,p+dir*1.65f,r*1.13f,r*1.13f,Gold,12);
                if(!rapid)b.Cone(p+dir*1.81f,p+dir*2.34f,.23f,Pink);
            }
            return b.Finish(rapid?"Ack-ack":"SAM",kit);
        }
    }
}
