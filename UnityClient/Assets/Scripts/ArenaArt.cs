using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // Build around the same streets, markets, mine equipment, boats and
    // foliage used on the circuits. SimArena owns all playable dimensions.
    sealed partial class CourseScenery
    {
        static readonly int[] Neighbour={SimArena.Side,1,-SimArena.Side,-1};
        void BuildArenaDistrict()
        {
            var a=sim.Arena;
            dice=new System.Random(510+a.Index);
            const float w=SimArena.Tile;
            int theme=a.Index;
            bool salt=theme==0, park=theme==1, town=theme==2;
            int trim=salt?Gold:park?Red:town?Aqua:White;
            int baseColor=salt?0x895140:park?0x466a59:town?0x302954:0x206980;
            origin=Vector3.zero;bearing=Quaternion.identity;
            Box(salt?0xc87f51:park?0x75aa44:town?Tar:0x209dbb,0,-2,0,600,2,600);
            Bake("Horizon");
            ArenaSkyline(theme);
            for(int row=0;row<SimArena.Side;row++)
            {
                for(int col=0;col<SimArena.Side;col++)
                {
                    int i=row*SimArena.Side+col;
                    float high=a.Top(i);
                    origin=V(a.X(i),0,a.Z(i));
                    bearing=Quaternion.identity;
                    if(a.Edge(i))
                    {
                        // A low parapet keeps the actual skyline in view.
                        Box(baseColor,0,high*.5f-1,0,w,high+2,w);
                        Box(trim,0,high-.14f,0,w+.01f,.28f,w+.01f);
                        if(col==0 || col==16)bearing=Quaternion.Euler(0,90,0);
                        if(salt)At(0,0,0,()=>{if(i%3==1)Tractor(Red);else Boulders(i,0xc06a46);},high);
                        else if(park)At(0,0,0,()=>{if(i%4==0)Lanterns(10,i);else Cherry(0,0,9+i%6);},high);
                        else if(town)
                        {
                            if(i%4==1)At(0,0,0,()=>DoubleDecker(Red),high);
                            else if(i%4==3)At(0,0,0,()=>Tram(Gold,White),high);
                            else At(0,0,0,()=>NeonSign(i),high);
                        }
                        else At(0,0,0,()=>{if(i%3==0)Parasol(Any(Bright,i));else if(i%3==1)Fan(0,0,i,true);else Crates(i);},high);
                        continue;
                    }
                    if(a.Wall(i))
                    {
                        ArenaBlock(a,i,theme);
                        continue;
                    }
                    int ground=salt?(high>3?0xd99157:0xc9a180):park?(high>0?0xb3d355:0x90c759):
                        town?0x46476a:high>0?0xdea768:0x4faeba;
                    Box(baseColor,0,high*.5f-1,0,w,high+2,w);
                    origin+=Vector3.up*high;
                    Box(Shade(ground,1+.012f*(i%3)),0,-.09f,0,w,.18f,w);
                    if(salt)
                    {
                        // Rail ties in the cut, copper strata on each cliff.
                        if(high==0 && (col==4 || col==12))
                        {
                            for(int j=-3;j<=3;j++)Box(Bark,0,.01f,j*1.65f,3.8f,.025f,.29f);
                            foreach(int side in Both)Box(Steel,side*1.4f,.045f,0,.15f,.05f,w);
                        }
                        else for(int j=0;j<4;j++)Box(0xe6b177,R(-4,4),.008f,R(-5,5),R(.4f,2.2f),.018f,.22f,0,0,R(-18,18));
                    }
                    else if(park)
                    {
                        // Winding pale paths with grass shoulders and petals.
                        for(int f=0;f<4;f++)
                        {
                            if(a.Wall(i+Neighbour[f]))continue;
                            bearing=Quaternion.Euler(0,f*90,0);
                            Box(0xf5d39a,0,.005f+f*.004f,3,6.5f,.025f,6);
                        }
                        bearing=Quaternion.identity;
                        Ring(0xf5d39a,0,.012f,0,3.26f,3.26f,.025f,1,16);
                        for(int j=0;j<9;j++)Oval(j%3==0?White:0xffb6cb,R(-5,5),.04f,R(-5,5),.18f,.015f,.095f,6,3);
                    }
                    else if(town)
                    {
                        bool tram=col==5 || col==12;
                        if(row%4==0 && !tram)bearing=Quaternion.Euler(0,90,0);
                        if(tram || row%4==0 || col%4==0)
                        {
                            foreach(int side in Both)Box(tram?Steel:Gold,side*(tram?1.22f:.21f),.012f,0,.13f,.026f,w);
                            if(!tram)for(int j=-1;j<=1;j++)Box(White,4,.01f,4*j,.17f,.022f,2);
                            if(tram && row%4==0)for(int j=-3;j<=3;j++)Box(White,j*1.67f,.03f,0,.92f,.022f,3);
                        }
                        bearing=Quaternion.identity;
                    }
                    else
                    {
                        if(high>0 || row%4==0)
                            for(int j=-5;j<=5;j++)Box(j%3==0?0xeeba7f:0xdca56a,0,.012f,j*1.09f,w,.026f,1.05f);
                        else for(int j=0;j<5;j++)Box(0x9fe4d8,R(-4,4),.014f,R(-5,5),R(.4f,2.8f),.03f,.13f);
                    }
                    for(int f=0;f<4;f++)
                    {
                        float drop=high-a.Top(i+Neighbour[f]);
                        if(drop<.1f)continue;
                        bearing=Quaternion.Euler(0,90*f,0);
                        Box(trim,0,-.23f,6,12,.21f,.09f);
                        if(drop>1)
                        {
                            for(int j=-3;j<=3;j++)Box(White,j*1.6f,.035f,5.51f,1,.03f,.35f);
                            for(float h=1;h<drop;h+=.84f)Box(salt?0xba6748:Steel,0,-h,6,12,.24f,.05f);
                        }
                    }
                    bearing=Quaternion.identity;
                    if(a.Roof(i))
                    {
                        float y=SimArena.RoofY;
                        Box(baseColor,0,y+.2f,0,w,.4f,w);
                        for(int j=-5;j<=5;j++)
                            Box(park?(j%2==0?Red:Paper):j%2==0?trim:baseColor,j*1.09f,y+.41f,0,1.08f,.05f,w);
                        foreach(int sign in Both)
                        {
                            Box(0xc58aff,sign*5.96f,y+.12f,0,.13f,.25f,w);
                            Box(0xc58aff,0,y+.12f,sign*5.96f,w,.25f,.13f);
                            Box(White,sign*4.4f,y,0,.24f,.08f,10);
                        }
                    }
                    if(i==SimArena.Center)
                    {
                        for(int j=0;j<20;j++)
                        {
                            float angle=j*Tau/20;
                            Box(j%2==0?White:Gold,4.6f*Mathf.Sin(angle),.08f,4.6f*Mathf.Cos(angle),1.3f,.06f,.56f,0,0,j*18);
                        }
                    }
                }
                BakeDressing(a.Name+" / "+row);
            }
        }

        void ArenaBlock(SimArena a,int i,int theme)
        {
            // Face shop doors and loading bays toward the nearest open lane.
            for(int j=0;j<4;j++)
            {
                int side=(i+j)%4;
                if(a.Wall(i+Neighbour[side]))continue;
                bearing=Quaternion.Euler(0,90*side,0);
                break;
            }
            if(theme==0)
            {
                if(i%3==0)Barn(i%2==0?Rust:0xd55c39,12,12);
                else
                {
                    Box(0xa94d36,0,3.33f,0,12,7.32f,12);
                    for(int h=0;h<5;h++)Box(h%2==0?0xcd663b:0xe58d54,0,1.28f*h+.91f,0,12.02f,.52f+h*.12f,12.02f);
                    Box(Sand,0,6.76f,0,12.1f,.48f,12.1f);
                    if(i%2==0)At(0,0,0,()=>Boulders(i,Sand),7);
                }
            }
            else if(theme==1)
            {
                Shop(i,11.8f,6,11.8f,i%2==0?Paper:0xffca88,Red,0x314a6c);
                if(i%3==1)At(0,0,0,()=>Lanterns(9,i),2.4f);
            }
            else if(theme==2)
            {
                Shop(i,11.9f,6.6f,11.9f,i%2==0?0x54437a:0x354976,i%3==0?Pink:Aqua,Navy);
                At(0,5.97f,0,()=>Hoarding(i,9,2.35f,3.88f,0));
            }
            else
            {
                Box(0x2e6f95,0,3.25f,0,12,6.5f,12);
                Box(White,0,6.74f,0,12,.5f,12);
                for(int face=0;face<4;face++)
                {
                    bearing=Quaternion.Euler(0,90*face,0);
                    Box(0xfaf0da,0,3,6,12,3.2f,.08f);
                    for(int j=-2;j<=2;j++)
                    {
                        Box(0x267da2,j*2.25f,3,6.04f,1.7f,2.24f,.1f);
                        Box(0x9ae7ee,j*2.25f,3.35f,6.1f,1.46f,1.22f,.05f);
                    }
                    Box(i%2==0?Coral:Gold,0,4.9f,5.92f,12,.22f,.48f,0,12);
                }
            }
        }

        void ArenaSkyline(int theme)
        {
            // Tall landmarks live outside the flight boundary. Each compass
            // direction has its own silhouette even from the low chase camera.
            for(int side=0;side<4;side++)
            {
                bearing=Quaternion.Euler(0,side*90,0);
                origin=bearing*V(0,0,-108);
                for(int j=-4;j<=4;j++)
                {
                    int n=side*9+j+4;
                    At(j*22,0,0,()=>
                    {
                        switch(theme)
                        {
                            case 0:
                                At(0,-30,0,()=>Butte(15,R(18,46),n));
                                if(j==0)Headframe(n);
                                else if(n%4==0)PumpJack(n);
                                else if(n%4==1)Silo(0,0,13+n%9);
                                else if(n%4==2)WaterTank(0,0,0,true);
                                else SaltHeap(n);
                                break;
                            case 1:
                                Tree(0,-18,16+n%9,0x448a58);
                                if(j==0)Torii(3.7f);
                                else if(n%3==1)Shop(n,17,9,12,Cream,Red,Navy);
                                else {Cherry(0,0,13+n%6);Lanterns(12,n);}
                                if(j==-2)Balloon(n,32+side*7);
                                break;
                            case 2:
                                Building(0,-24,20,30+12*(n%5),19,0x393769,n%2==0?Aqua:Pink,true);
                                Shop(n,20,12+3*(n%3),14,n%2==0?0x654782:0x455c8a,n%2==0?Pink:Aqua,Tar);
                                if(j%2==0)At(0,6,0,()=>Billboard(n),15);
                                if(j==1)At(0,-15,0,()=>Airship(n),40);
                                break;
                            case 3:
                                if(j==0)At(0,-38,0,()=>Ferry(side%2==0?White:Coral),-1);
                                else if(n%3==0)At(0,-9,0,()=>Sailboat(n),-1);
                                else if(n%3==1)At(0,-3,0,()=>Containers(n));
                                else At(0,-10,0,()=>WaterTank(0,0,0,false));
                                break;
                        }
                    },theme==0?4:0);
                }
                BakeDressing("Skyline "+side);
            }
        }
    }

    sealed partial class PartyArt
    {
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
