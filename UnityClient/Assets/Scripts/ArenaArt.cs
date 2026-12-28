using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class PartyArt
    {
        // Per-row meshes keep the whole courtyard to fifteen static draws.
        // All visible deck tops and cover end at the simulation's elevations.
        public static Mesh ArenaRow(SimArena arena,int row,List<Mesh> kit)
        {
            var b=new Builder();
            int theme=arena.Index;
            bool forge=theme==0, grove=theme==1, yard=theme==2;
            Color32 floor=Tint(forge?0x665975:grove?0x97cb56:yard?0x47538b:0x3caebb);
            Color32 wall=Tint(forge?0x392f52:grove?0x9c542e:yard?0x25244d:0x17738a);
            Color32 stripe=forge?Orange:grove?Gold:yard?Pink:Mint;
            for(int col=0;col<SimArena.Side;col++)
            {
                int i=row*SimArena.Side+col;
                float y=arena.Top(i);
                var p=new Vector3(arena.X(i),y,arena.Z(i));
                bool edge=arena.Edge(i), solid=arena.Wall(i);
                var accent=(row+col)%2==0?stripe:forge?Gold:grove?Lemon:yard?Cyan:Cream;
                float width=SimArena.Tile;
                void Slab(float down,float depth,float size,Color32 color)
                {
                    b.Block(p-Vector3.up*(down+depth*.5f),new Vector3(size,depth,size),Mathf.Min(.10f,depth*.4f),color);
                }
                if(!solid)
                {
                    var top=Color32.Lerp(floor,Cream,Mathf.Min(.48f,.07f*y+.03f*((row+col)%2)));
                    Slab(.25f,y+1,width,wall);
                    Slab(.13f,.12f,width,accent);
                    Slab(0,.13f,width,top);
                    if(i==SimArena.Center)
                    {
                        for(int j=0;j<4;j++)
                        {
                            b.Spin=Quaternion.Euler(0,90*j,0);
                            b.BlockAt(p+b.Spin*new Vector3(0,.01f,2.85f),new Vector3(4,.035f,.28f),.012f,Gold);
                        }
                        b.Spin=Quaternion.identity;
                    }
                    else if(y>0 || yard)
                        for(int s=-1;s<=1;s+=2)b.Block(p+new Vector3(3.23f*s,.01f,0),new Vector3(.10f,.025f,6.56f),.01f,accent);
                    continue;
                }

                Slab(0,y+1,width,wall);
                Slab(0,.25f,width+.09f,accent);
                Slab(y-.41f,.31f,width+.08f,accent);
                if(edge)
                {
                    Slab(1.15f,.6f,width+.05f,accent);
                    if(i%3==0)
                        b.Block(p+Vector3.up*1.3f,new Vector3(1.15f,2.6f,1.15f),.14f,accent);
                }
                else if(grove)
                {
                    // Planters stand flush against the old orchard fence.
                    Slab(.45f,1.1f,width+.08f,Leaf);
                    b.Oval(p+Vector3.up*2.5f,new Vector3(4.6f,4,4.6f),Leaf,12,8);
                    b.Oval(p+Vector3.up*5,new Vector3(3,3,3),Tint(0x8cce36));
                    for(int j=0;j<8;j++)
                    {
                        float a=j*Mathf.PI*.25f;
                        b.Oval(p+new Vector3(4.4f*Mathf.Sin(a),1.7f+j%2,4.4f*Mathf.Cos(a)),Vector3.one*.51f,j%3==0?Gold:Red);
                    }
                }
                else if(yard)
                {
                    Slab(.28f,3,width+.02f,accent);
                    Slab(3.44f,3,width+.02f,(i%3==0?Violet:Orange));
                    for(int j=-3;j<=3;j++)
                    {
                        b.Block(p+new Vector3(j,-3.35f,0),new Vector3(.18f,6.15f,width+.12f),.06f,wall);
                        b.Block(p+new Vector3(0,-3.35f,j),new Vector3(width+.12f,6.15f,.18f),.06f,wall);
                    }
                }
                else if(forge)
                {
                    for(int j=0;j<3;j++)Slab(1.1f+j*.6f,.24f,width+.04f,Orange);
                    b.Limb(p,p+Vector3.up*(3+i%7),1.75f,1.25f,wall,12);
                    b.Limb(p+Vector3.up*(3+i%7),p+Vector3.up*(3.4f+i%7),1.32f,1.32f,Orange,12);
                }
                else
                {
                    for(int j=0;j<5;j++)Slab(1+j,.4f,width+.08f,j%2==0?Cream:Mint);
                    b.Oval(p+Vector3.up*1.2f,Vector3.one*1.65f,Gold);
                    b.Oval(p+Vector3.up*3,Vector3.one*.62f,Cream);
                }
            }
            return b.Finish(arena.Name+" / "+row,kit);
        }

        public static Mesh WinnerStage(List<Mesh> kit)
        {
            var b=new Builder();
            b.Block(new Vector3(0,11.5f,-6),new Vector3(23,1,25),.18f,Navy);
            for(int i=-5;i<=5;i++)
            {
                b.Block(new Vector3(i*2,12,3),new Vector3(1.96f,.05f,2),.02f,i%2==0?Mint:Cream);
                b.Block(new Vector3(i*2,12,5),new Vector3(1.96f,.05f,2),.02f,i%2==0?Cream:Mint);
            }
            b.Block(new Vector3(0,12,1.65f),new Vector3(22,.06f,.3f),.02f,Gold);
            return b.Finish("Victory stage",kit);
        }

        public static Mesh MatchCrown(List<Mesh> kit)
        {
            var b=new Builder();
            for(int i=0;i<12;i++)
            {
                b.Spin=Quaternion.Euler(0,i*30,0);
                b.Block(new Vector3(0,0,1),new Vector3(.59f,.66f,.23f),.08f,Gold);
                b.Block(new Vector3(0,-.25f,1),new Vector3(.59f,.15f,.33f),.05f,Orange);
                if(i%2==0)
                {
                    var at=b.Spin*Vector3.forward;
                    b.Cone(at,at*1.25f+Vector3.up*1.24f,.55f,Gold);
                    b.Oval(at*1.25f+Vector3.up*1.24f,Vector3.one*.19f,Lemon);
                    b.Oval(at*1.14f+Vector3.up*.12f,Vector3.one*.22f,i%4==0?Pink:Cyan);
                }
            }
            return b.Finish("Crown chase",kit);
        }

        public static Mesh RearPlatform(List<Mesh> kit)
        {
            var b=new Builder();
            b.Block(new Vector3(0,1.22f,-1.68f),new Vector3(1.83f,.24f,1.55f),.08f,Navy);
            b.Block(new Vector3(0,1.24f,-2.45f),new Vector3(1.79f,.14f,.1f),.04f,Gold);
            for(int s=-1;s<=1;s+=2)
                b.Limb(new Vector3(s*.6f,.42f,-1),new Vector3(s*.6f,1.18f,-2.15f),.12f,.12f,Steel);
            return b.Finish("Rear paint deck",kit);
        }
    }

    sealed partial class RaceWorld
    {
        Material deckPaint;
        Transform crown;
        void BuildMatch()
        {
            deckPaint=new Material(toyPaint);
            deckPaint.SetFloat("_Dissolve",-1);
            if(sim.Teams)
            {
                var deck=PartyArt.RearPlatform(prizeModels);
                for(int i=0;i<vehicles.Length;i+=2)Toy(vehicles[i].transform,deck,deckPaint,0);
                if(!sim.CrewBattle)return;
            }
            if(!sim.Crown)BuildFleet();
            for(int i=0;i<SimArena.Side;i++)Toy(scene,PartyArt.ArenaRow(sim.Arena,i,prizeModels),deckPaint,0);
            if(sim.Crown)crown=Toy(props,PartyArt.MatchCrown(prizeModels),deckPaint,0);
        }

        void ShowCrown(float time)
        {
            var pos=sim.Carrier<0?Point(sim.CrownAt)+Vector3.up*1.9f:shown[sim.Carrier]+Vector3.up*4.6f;
            crown.SetPositionAndRotation(pos+Vector3.up*(.21f*Mathf.Sin(time*4)),Quaternion.Euler(0,time*80,0));
            Twinkle(pos,Color.yellow,1.85f,4);
        }
    }
}
