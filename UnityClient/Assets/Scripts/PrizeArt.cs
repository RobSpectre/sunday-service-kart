using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // The prizes, built from the same rounded toy parts and enamel colours as
    // the party stations. One mesh serves the road, the back bumper of
    // whoever is holding it and the picture beside the item button.
    sealed partial class PartyArt
    {
        static Color32 Tint(int hex) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        static readonly Color32 Red=Tint(0xf0322c), Brown=Tint(0x97532a), Dark=Tint(0x4b2a17), Leaf=Tint(0x2fae4e), Steel=Tint(0xc9d6e6),
            Black=Tint(0x1a1a26), Snow=Tint(0xffffff), Blue=Tint(0x2f7bff), Straw=Tint(0xe8b65a), Rubber=Tint(0x343b50);

        internal static Mesh Prize(int type,List<Mesh> owned)
        {
            var b=new Builder();
            var zero=Vector3.zero;
            var up=Vector3.up;
            switch(type)
            {
                case 0:
                    // Three layers of three, one of them caught mid-turn.
                    var faces=new[]{Red,Blue,Gold,Leaf,Orange,Snow};
                    b.Ball(zero,Vector3.one*.5f,Quaternion.identity,Black,8,5);
                    for(int y=-1;y<=1;y++)
                    {
                        var twist=Quaternion.Euler(0,y==1?27:0,0);
                        for(int x=-1;x<=1;x++)
                        for(int z=-1;z<=1;z++)
                        {
                            if(x==0 && z==0 && y==0)continue;
                            var c=faces[((x+1)*5+(y+1)*7+(z+1)*3+x*z+6)%6];
                            b.Spin=twist;
                            b.Block(new Vector3(x,y,z)*.44f,Vector3.one*.41f,.075f,c);
                        }
                        b.Spin=Quaternion.identity;
                    }
                    break;
                case 1:
                    b.Oval(zero,new Vector3(2.4f,.13f,2.2f),Brown,18,6);
                    for(int i=0;i<9;i++)
                    {
                        var at=Quaternion.Euler(0,i*40,0)*Vector3.forward*(1.8f+.3f*(i%2));
                        b.Oval(at,new Vector3(1f+.2f*(i%3),.11f,.85f),Brown);
                        b.Oval(at*.72f+up*.13f,new Vector3(.3f,.09f,.22f),i%2==0?Dark:Tint(0xb87440));
                    }
                    // The pail it came out of.
                    b.Limb(new Vector3(-.9f,.42f,.3f),new Vector3(-.1f,.6f,.5f),.34f,.46f,Steel,12);
                    b.Hoop(new Vector3(-.1f,.6f,.5f),new Vector3(.8f,.18f,.2f),.46f,.06f,Red);
                    break;
                case 2:
                    // Hoops of dry stalks round a tangle of twigs.
                    for(int i=0;i<9;i++)
                        b.Hoop(zero,Quaternion.Euler(i*41,i*67,0)*up,.62f+.1f*(i%3),.05f+.015f*(i%2),i%3==0?Straw:i%3==1?Brown:Tint(0xc98d3f),16);
                    for(int i=0;i<14;i++)
                    {
                        var d=Quaternion.Euler(i*47,i*83,0)*Vector3.forward;
                        b.Limb(d*.3f,d*(.88f+.12f*(i%3)),.045f,.012f,i%2==0?Straw:Brown,5);
                    }
                    break;
                case 3:
                    // A mug of cider with steam and a cinnamon stick.
                    b.Limb(up*-.52f,up*.42f,.46f,.5f,Red,14);
                    b.Hoop(up*.42f,up,.48f,.07f,Cream,18);
                    b.Oval(up*.4f,new Vector3(.44f,.07f,.44f),Orange,14,5);
                    b.Hoop(new Vector3(.62f,-.05f,0),Vector3.forward,.27f,.085f,Red,14);
                    b.Limb(new Vector3(-.12f,.2f,0),new Vector3(-.38f,.95f,.1f),.07f,.07f,Brown,7);
                    for(int i=0;i<3;i++)b.Oval(new Vector3(.12f*Mathf.Sin(i*2.1f)+.08f,.68f+.24f*i,0),Vector3.one*(.17f-.035f*i),Snow,8,5);
                    b.Star(new Vector3(0,-.08f,-.48f),.24f,false);
                    break;
                case 4:
                    // A rooster in full cry, wings back and feathers up.
                    b.Ball(new Vector3(0,0,-.05f),new Vector3(.5f,.52f,.68f),Quaternion.Euler(-18,0,0),Tint(0xd2562a));
                    b.Ball(new Vector3(0,.1f,.36f),new Vector3(.38f,.5f,.36f),Quaternion.Euler(-20,0,0),Gold);
                    b.Ball(new Vector3(0,.66f,.56f),Vector3.one*.27f,Quaternion.identity,Gold);
                    b.Cone(new Vector3(0,.62f,.76f),new Vector3(0,.56f,1.12f),.12f,Orange);
                    for(int i=0;i<4;i++)b.Ball(new Vector3(0,.93f-.03f*i*i*.5f,.7f-.13f*i),new Vector3(.07f,.15f,.11f),Quaternion.identity,Red,7,5);
                    b.Ball(new Vector3(0,.42f,.82f),new Vector3(.07f,.15f,.08f),Quaternion.identity,Red,7,5);
                    for(int side=-1;side<=1;side+=2)
                    {
                        b.Ball(new Vector3(.2f*side,.74f,.72f),Vector3.one*.075f,Quaternion.identity,Black,7,5);
                        for(int i=0;i<3;i++)
                            b.Ball(new Vector3(side*(.55f+.16f*i),.18f+.13f*i,-.22f-.13f*i),new Vector3(.33f,.07f,.19f),
                                Quaternion.Euler(0,side*28,side*(24+9*i)),i==0?Tint(0xd2562a):i==1?Brown:Dark,8,5);
                        b.Limb(new Vector3(side*.2f,-.4f,-.1f),new Vector3(side*.24f,-.68f,-.55f),.07f,.05f,Orange,6);
                    }
                    for(int i=0;i<5;i++)
                        b.Ball(new Vector3((i-2)*.12f,.5f+.08f*(2-Mathf.Abs(i-2)),-.86f),new Vector3(.08f,.52f,.13f),
                            Quaternion.Euler(-42,(i-2)*9,(i-2)*-9),i%2==0?Tint(0x0f7a5c):Tint(0x1b3fa0),7,6);
                    break;
                case 5:
                    b.Horseshoe(zero,.62f,.17f,Gold,Steel);
                    b.Star(new Vector3(0,-.08f,-.12f),.27f,false);
                    break;
                case 6:
                    // Folded copper, wider than it is deep, on a leather strap.
                    int start=b.Mark;
                    b.Limb(up*.4f,up*-.5f,.4f,.66f,Tint(0xe0912f),18);
                    b.Hoop(up*-.5f,up,.67f,.07f,Gold,24);
                    b.Hoop(up*.02f,up,.55f,.045f,Tint(0xf7c65c),24);
                    b.Oval(up*.44f,new Vector3(.4f,.13f,.4f),Tint(0xf7c65c),16,6);
                    b.Flatten(start,new Vector3(1,1,.66f));
                    b.Hoop(up*.64f,Vector3.forward,.25f,.085f,Brown,16);
                    b.Limb(up*-.3f,up*-.72f,.06f,.06f,Dark,6);
                    b.Oval(up*-.8f,Vector3.one*.17f,Steel,9,6);
                    for(int side=-1;side<=1;side+=2)b.Oval(new Vector3(side*.42f,.24f,-.17f),Vector3.one*.055f,Snow,6,4);
                    b.Star(new Vector3(0,-.16f,-.42f),.3f,true);
                    break;
                case 7:
                    // An ear of corn with rows of kernels and its husk open.
                    b.Ball(zero,new Vector3(.23f,.23f,.6f),Quaternion.identity,Tint(0xffc928),12,8);
                    for(int ring=0;ring<6;ring++)
                        for(int i=0;i<8;i++)
                        {
                            float z=-.32f+ring*.14f,r=.235f*Mathf.Sqrt(Mathf.Max(.1f,1-z*z/.36f));
                            float a=(i+ring%2*.5f)*Mathf.PI/4;
                            b.Ball(new Vector3(Mathf.Sin(a)*r,Mathf.Cos(a)*r,z),new Vector3(.075f,.075f,.07f),Quaternion.identity,(i+ring)%3==0?Tint(0xffe98a):Gold,5,4);
                        }
                    for(int i=0;i<4;i++)
                        b.Ball(Quaternion.Euler(0,0,i*90)*new Vector3(0,.23f,-.42f),new Vector3(.15f,.05f,.42f),Quaternion.Euler(0,0,i*90)*Quaternion.Euler(22,0,0),Leaf,7,5);
                    break;
                case 8:
                    // A funnel with swept bands and what it picked up on the way.
                    for(int i=0;i<9;i++)
                    {
                        float r=.24f+.17f*i+.012f*i*i;
                        b.Hoop(new Vector3(.2f*Mathf.Sin(i*1.1f),i*.36f,.2f*Mathf.Cos(i*1.1f)),
                            Quaternion.Euler(9*Mathf.Sin(i),0,9*Mathf.Cos(i))*up,r,.15f+.015f*i,i%3==0?Snow:i%3==1?Cyan:Steel,18);
                    }
                    for(int i=0;i<7;i++)
                    {
                        float a=i*2.1f,r=.9f+.16f*i;
                        b.Spin=Quaternion.Euler(i*50,i*33,0);
                        b.BlockAt(new Vector3(Mathf.Sin(a)*r,.7f+.38f*i,Mathf.Cos(a)*r),new Vector3(.34f,.1f,.2f),.04f,i%2==0?Brown:Red);
                        b.Spin=Quaternion.identity;
                    }
                    break;
                case 9:
                    // Three peppers on a string, curling out at the tips.
                    for(int i=0;i<3;i++)
                    {
                        var q=Quaternion.Euler(0,i*120+14,0);
                        var skin=i==1?Tint(0xff6a1a):Red;
                        var last=q*new Vector3(0,.3f,.17f);
                        float thick=.2f;
                        b.Oval(last+up*.1f,new Vector3(.19f,.09f,.19f),Leaf,9,5);
                        b.Limb(last+up*.1f,up*.68f,.045f,.035f,Leaf,6);
                        for(int j=1;j<=6;j++)
                        {
                            float u=j/6f;
                            var next=q*new Vector3(.1f*Mathf.Sin(u*3),.3f-.86f*u+.16f*u*u*u,.17f+.13f*Mathf.Sin(u*2.6f)+.34f*u*u*u);
                            float slim=Mathf.Lerp(.21f,.02f,u*u);
                            b.Limb(last,next,thick,slim,skin,10);
                            last=next;thick=slim;
                        }
                        b.Ball(q*new Vector3(.09f,.12f,.33f),new Vector3(.03f,.13f,.03f),q*Quaternion.Euler(8,0,0),Tint(0xffb0a0),6,5);
                    }
                    b.Oval(up*.7f,Vector3.one*.1f,Straw,8,5);
                    break;
                case 10:
                    // The big red kind, with steel tips.
                    b.Arc(zero,.5f,.2f,-90,90,Red,14);
                    for(int side=-1;side<=1;side+=2)
                    {
                        b.Limb(new Vector3(side*.5f,0,0),new Vector3(side*.5f,-.38f,0),.2f,.2f,Red,12);
                        b.Limb(new Vector3(side*.5f,-.38f,0),new Vector3(side*.5f,-.66f,0),.205f,.205f,Steel,12);
                    }
                    break;
                case 11:
                    // A cactus pad with flowers, and spines all over.
                    b.Oval(zero,new Vector3(.46f,.7f,.3f),Leaf,12,8);
                    b.Ball(new Vector3(-.46f,.36f,0),new Vector3(.24f,.36f,.18f),Quaternion.Euler(0,0,34),Tint(0x49c767));
                    b.Ball(new Vector3(.46f,.24f,0),new Vector3(.25f,.38f,.18f),Quaternion.Euler(0,0,-38),Tint(0x49c767));
                    foreach(var at in new[]{new Vector3(0,.72f,0),new Vector3(-.62f,.66f,0),new Vector3(.68f,.52f,0)})
                    {
                        for(int i=0;i<5;i++)b.Ball(at+Quaternion.Euler(0,i*72,0)*new Vector3(0,.04f,.11f),new Vector3(.08f,.12f,.08f),Quaternion.identity,Pink,6,4);
                        b.Oval(at+up*.1f,Vector3.one*.07f,Gold,6,4);
                    }
                    for(int i=0;i<26;i++)
                    {
                        float y=-.58f+i*.045f,a=i*2.39996f,r=Mathf.Sqrt(Mathf.Max(.02f,1-y*y/.49f));
                        var n=new Vector3(Mathf.Sin(a)*r*.46f,y,Mathf.Cos(a)*r*.3f);
                        b.Limb(n*.96f,n*1.17f+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*.1f,.022f,.006f,Cream,4);
                    }
                    break;
                case 12:
                    // A pumpkin with a carved grin and a light inside.
                    for(int i=0;i<10;i++)
                        b.Oval(Quaternion.Euler(0,36*i,0)*Vector3.forward*.36f,new Vector3(.32f,.56f,.32f),i%2==0?Orange:Tint(0xff9a2e),9,7);
                    b.Limb(up*.48f,new Vector3(.13f,.88f,0),.11f,.07f,Leaf,7);
                    b.Ball(new Vector3(.3f,.6f,.05f),new Vector3(.24f,.04f,.15f),Quaternion.Euler(0,20,-12),Leaf,7,4);
                    for(int side=-1;side<=1;side+=2)
                        b.Cone(new Vector3(side*.24f,.1f,-.62f),new Vector3(side*.24f,.34f,-.6f),.14f,Lamp(2),3);
                    for(int i=-2;i<=2;i++)
                        b.Ball(new Vector3(i*.15f,-.2f+.035f*i*i,-.67f+.018f*i*i),new Vector3(.085f,.085f+.03f*(i&1),.05f),Quaternion.identity,Lamp(2),6,4);
                    break;
                case SimRace.Mallet:
                    // Striped rubber head on a long handle.
                    b.Limb(new Vector3(0,-1.05f,0),new Vector3(0,.42f,0),.085f,.1f,Straw,9);
                    b.Limb(new Vector3(-.52f,.55f,0),new Vector3(.52f,.55f,0),.36f,.36f,Red,16);
                    for(int side=-1;side<=1;side+=2)
                    {
                        b.Hoop(new Vector3(side*.42f,.55f,0),Vector3.right,.36f,.09f,Gold,20);
                        b.Oval(new Vector3(side*.55f,.55f,0),new Vector3(.12f,.34f,.34f),Cream,14,7);
                    }
                    b.Oval(new Vector3(0,-1.05f,0),Vector3.one*.14f,Red,8,6);
                    b.Star(new Vector3(0,.55f,-.36f),.24f,true);
                    break;
                case SimRace.Splash:
                    // A fat water balloon with a knot, a shine and a swirl of paint.
                    b.Oval(zero,new Vector3(.56f,.62f,.56f),Pink,14,10);
                    b.Cone(up*.58f,up*.8f,.13f,Pink,7,true);
                    b.Hoop(up*.6f,up,.08f,.035f,Tint(0xc42a83),10);
                    b.Hoop(up*.02f,Quaternion.Euler(18,0,9)*up,.57f,.075f,Cyan,20);
                    b.Hoop(up*-.24f,Quaternion.Euler(-12,0,-7)*up,.52f,.06f,Gold,20);
                    b.Ball(new Vector3(-.24f,.3f,-.44f),new Vector3(.09f,.16f,.05f),Quaternion.Euler(-24,24,20),Snow,7,5);
                    break;
                case SimRace.Barrel:
                    b.Limb(up*-.64f,up*0,.44f,.56f,Cyan,16);
                    b.Limb(up*0,up*.64f,.56f,.44f,Cyan,16);
                    b.Hoop(up*-.42f,up,.5f,.07f,Rubber,20);b.Hoop(up*.42f,up,.5f,.07f,Rubber,20);b.Hoop(up*.02f,up,.555f,.055f,Gold,20);
                    b.Oval(up*.66f,new Vector3(.4f,.07f,.4f),Pink,14,5);
                    for(int i=0;i<5;i++)
                    {
                        // Paint that has run down from the lid.
                        var q=Quaternion.Euler(0,i*72+10,0);
                        b.Limb(q*new Vector3(0,.62f,.43f),q*new Vector3(0,.3f-.13f*(i%3),.56f),.09f,.075f,Pink,7);
                    }
                    b.Star(new Vector3(0,-.12f,-.55f),.27f,true);
                    break;
                case SimRace.Puddle:
                    b.Oval(zero,new Vector3(2.3f,.12f,2.1f),Pink,18,6);
                    for(int i=0;i<9;i++)
                    {
                        var at=Quaternion.Euler(0,i*40,0)*Vector3.forward*(1.75f+.35f*(i%2));
                        b.Oval(at,new Vector3(1.05f,.11f,.86f),i%3==0?Cyan:Pink);
                        b.Oval(at*.8f+up*.1f,new Vector3(.22f,.05f,.12f),Cream);
                    }
                    for(int i=0;i<3;i++)b.Hoop(up*.12f,up,.55f+.55f*i,.07f,i%2==0?Gold:Snow,24);
                    b.Star(new Vector3(0,.24f,0),.3f,false);
                    break;
                case SimRace.Chaser:
                    // A cross thundercloud with a bolt under it.
                    var storm=Tint(0x5b4a9e);
                    b.Oval(zero,new Vector3(1.5f,.66f,1.05f),storm,16,9);
                    b.Oval(new Vector3(-.72f,.42f,0),Vector3.one*.66f,Tint(0x7564c0),12,8);
                    b.Oval(new Vector3(.18f,.66f,.1f),Vector3.one*.82f,Tint(0x8a79d6),12,8);
                    b.Oval(new Vector3(.95f,.32f,0),Vector3.one*.6f,Tint(0x7564c0),12,8);
                    for(int side=-1;side<=1;side+=2)
                    {
                        b.Oval(new Vector3(side*.42f,.16f,-.98f),new Vector3(.22f,.26f,.12f),Snow,9,6);
                        b.Oval(new Vector3(side*.38f,.12f,-1.08f),new Vector3(.1f,.13f,.06f),Black,7,5);
                        b.Ball(new Vector3(side*.45f,.45f,-1.02f),new Vector3(.3f,.07f,.09f),Quaternion.Euler(0,0,side*24),Dark,7,5);
                    }
                    b.Limb(new Vector3(.1f,-.4f,0),new Vector3(-.28f,-1.02f,0),.13f,.12f,Lamp(4),6);
                    b.Limb(new Vector3(-.28f,-1.02f,0),new Vector3(.2f,-1.05f,0),.12f,.1f,Lamp(4),6);
                    b.Limb(new Vector3(.2f,-1.05f,0),new Vector3(-.2f,-1.85f,0),.11f,.02f,Lamp(4),6);
                    break;
                default:
                    b.Oval(zero,new Vector3(.51f,.59f,.51f),Pink);
                    b.Star(Vector3.back*.51f,.38f,false);
                    break;
            }
            return b.Finish(SimRace.ItemNames[type],owned);
        }

        // The muzzle is at the origin and points along Z.
        internal static Mesh LaserPod(bool wing)
        {
            var b=new Builder();
            Color32 shell=Tint(0xf4f7ff),band=Tint(0x23305c),glass=Tint(0x7df6ff);
            float r=wing?.17f:.24f, back=wing?-1.75f:-.55f;
            b.Limb(new Vector3(0,0,back),new Vector3(0,0,-.5f),r*1.25f,r*1.25f,shell,12);
            b.Limb(new Vector3(0,0,-.6f),new Vector3(0,0,-.06f),r*.62f,r*.5f,band,10);
            for(int i=0;i<3;i++)b.Hoop(new Vector3(0,0,-.46f+i*.15f),Vector3.forward,r*(.86f-.07f*i),.045f,i==1?Gold:glass,14);
            b.Oval(new Vector3(0,0,-.02f),Vector3.one*(r*.56f),Lemon,9,6);
            if(wing)
            {
                b.Limb(new Vector3(0,.08f,-1.5f),new Vector3(0,.34f,-1.5f),.07f,.09f,band,7);
                b.Limb(new Vector3(0,.08f,-.95f),new Vector3(0,.32f,-.95f),.07f,.09f,band,7);
                b.Cone(new Vector3(0,0,back),new Vector3(0,0,back-.42f),r*1.15f,Red,10);
            }
            return b.Finish("Laser pod",prizeless);
        }
        static readonly List<Mesh> prizeless=new List<Mesh>();

        // Alpha below full is the phase of a chase light in the toy shader.
        static Color32 Lamp(int step){var c=Gold;c.a=(byte)(step%12*20);return c;}

        sealed partial class Builder
        {
            // Turns everything Block puts down about the origin.
            internal Quaternion Spin=Quaternion.identity;

            // The part as Block draws it, spun in place and then moved.
            public void BlockAt(Vector3 at,Vector3 size,float radius,Color32 c)
            {
                int first=points.Count;
                Block(Vector3.zero,size,radius,c);
                for(int i=first;i<points.Count;i++)points[i]+=at;
            }

            internal int Mark=>points.Count;
            // Squash everything put down since a mark.
            public void Flatten(int first,Vector3 by)
            {
                for(int i=first;i<points.Count;i++)
                {
                    points[i]=Vector3.Scale(points[i],by);
                    normals[i]=new Vector3(normals[i].x/by.x,normals[i].y/by.y,normals[i].z/by.z).normalized;
                }
            }

            public void Ball(Vector3 center,Vector3 radii,Quaternion q,Color32 c,int around=10,int rows=7)
            {
                int first=points.Count;
                Oval(Vector3.zero,radii,c,around,rows);
                for(int i=first;i<points.Count;i++){points[i]=center+q*points[i];normals[i]=q*normals[i];}
            }

            // A tapered limb with round ends.
            public void Limb(Vector3 a,Vector3 b,float ra,float rb,Color32 c,int around=8)
            {
                var axis=b-a;
                float length=axis.magnitude;
                var q=length<.0001f?Quaternion.identity:Quaternion.FromToRotation(Y,axis/length);
                float slope=(ra-rb)/Mathf.Max(length,.001f);
                int first=points.Count;
                const int cap=2;
                int rows=0;
                for(int end=0;end<2;end++)
                    for(int i=0;i<=cap;i++)
                    {
                        float t=end==0?(i/(float)cap-1)*Mathf.PI/2:i/(float)cap*Mathf.PI/2;
                        float r=end==0?ra:rb;
                        var middle=end==0?a:b;
                        for(int j=0;j<around;j++)
                        {
                            float angle=j*Mathf.PI*2/around;
                            var side=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                            var n=side*Mathf.Cos(t)+Y*(Mathf.Sin(t)+slope*Mathf.Cos(t));
                            Vertex(middle+q*((side*Mathf.Cos(t)+Y*(Mathf.Sin(t)*.7f))*r),q*n.normalized,c);
                        }
                        if(rows++>0)
                            for(int j=0;j<around;j++)
                            {
                                int v=first+(rows-1)*around+j,next=first+(rows-1)*around+(j+1)%around;
                                Quad(v-around,next-around,next,v);
                            }
                    }
            }

            public void Cone(Vector3 a,Vector3 b,float r,Color32 c,int around=8,bool flare=false)
            {
                if(flare)Limb(a,b,r*.35f,r,c,around);
                else Limb(a,b,r,r*.08f,c,around);
            }

            // A ring of round stock about an axis.
            public void Hoop(Vector3 center,Vector3 axis,float radius,float thick,Color32 c,int around=18)
            {
                var q=Quaternion.FromToRotation(Y,axis.normalized);
                Tube(center,q,radius,thick,0,360,c,around,true);
            }

            // Part of a ring standing up, with 0 at the top.
            public void Arc(Vector3 center,float radius,float thick,float from,float to,Color32 c,int around=14)=>
                Tube(center,Quaternion.Euler(-90,0,0),radius,thick,from,to,c,around,false);

            void Tube(Vector3 center,Quaternion q,float radius,float thick,float from,float to,Color32 c,int around,bool closed)
            {
                const int sides=6;
                int first=points.Count, steps=closed?around:around+1;
                for(int i=0;i<steps;i++)
                {
                    float a=Mathf.Lerp(from,to,i/(float)around)*Mathf.Deg2Rad;
                    var way=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    for(int j=0;j<sides;j++)
                    {
                        float t=j*Mathf.PI*2/sides;
                        var n=way*Mathf.Cos(t)+Y*Mathf.Sin(t);
                        Vertex(center+q*(way*radius+n*thick),q*n,c);
                        if(i==0 && !closed)continue;
                        int prev=closed?(i+around-1)%around:i-1;
                        Quad(first+prev*sides+j,first+prev*sides+(j+1)%sides,first+i*sides+(j+1)%sides,first+i*sides+j);
                    }
                }
            }

            public void Horseshoe(Vector3 at,float radius,float thick,Color32 c,Color32 nail)
            {
                Arc(at,radius,thick,-140,140,c,20);
                for(int side=-1;side<=1;side+=2)
                {
                    float a=140*side*Mathf.Deg2Rad;
                    Ball(at+new Vector3(Mathf.Sin(a),Mathf.Cos(a),0)*radius,Vector3.one*thick*1.25f,Quaternion.identity,c);
                    for(int i=0;i<3;i++)
                    {
                        a=(32+34*i)*side*Mathf.Deg2Rad;
                        Ball(at+new Vector3(Mathf.Sin(a)*radius,Mathf.Cos(a)*radius,-thick*.9f),new Vector3(.055f,.055f,.04f),Quaternion.identity,nail,6,4);
                    }
                }
            }
        }
    }
}
