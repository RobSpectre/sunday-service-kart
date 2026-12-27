using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // Hens, guineas, deer and window washers. Each is a handful of baked
    // poses, one mesh to a pose, so a whole flock costs one draw a head.
    sealed partial class PartyArt
    {
        internal const int Steps=8;
        // Poses after the eight steps.
        internal const int Rest=8, Peck=9, FlapUp=10, FlapDown=11, Poses=12;

        internal static Mesh[] Critter(int kind,int coat,List<Mesh> owned)
        {
            var set=new Mesh[Poses];
            var b=new Builder();
            for(int i=0;i<Poses;i++)
            {
                switch(kind)
                {
                    case SimCritter.Deer:Deer(b,i);break;
                    case SimCritter.Washer:Washer(b,i,coat);break;
                    default:Bird(b,i,kind==SimCritter.Guinea,coat);break;
                }
                set[i]=b.Finish(SimCritter.Names[kind]+" "+i,owned);
            }
            return set;
        }

        static void Bird(Builder b,int pose,bool guinea,int coat)
        {
            float a=pose<Steps?pose*Mathf.PI*2/Steps:0;
            bool fly=pose==FlapUp||pose==FlapDown, peck=pose==Peck, walk=pose<Steps;
            Color32 body=guinea?Tint(0x3a4560):coat==0?Tint(0xfff3d8):coat==1?Tint(0xc7562a):Tint(0x2f2b35),
                wing=guinea?Tint(0x252e45):coat==0?Tint(0xf0c47a):coat==1?Tint(0x8d3518):Tint(0x4b4456),
                leg=guinea?Tint(0x6a4632):Tint(0xf09a1c), skin=guinea?Tint(0x62b8e6):Red;
            float bob=walk?.05f*Mathf.Abs(Mathf.Sin(a)):0, nod=walk?.09f*Mathf.Sin(a*2):0;
            var at=new Vector3(0,.86f+bob+(fly?.1f:0),0);
            b.Ball(at,new Vector3(.4f,guinea?.45f:.4f,.56f),Quaternion.Euler(fly?-14:guinea?4:-12,0,0),body,14,9);
            if(guinea)
                for(int i=0;i<30;i++)
                {
                    // Pearls.
                    float y=-.6f+i*.05f,t=i*2.39996f,r=Mathf.Sqrt(1-y*y);
                    b.Oval(at+new Vector3(Mathf.Sin(t)*r*.4f,y*.44f,Mathf.Cos(t)*r*.555f),Vector3.one*.032f,Snow,5,4);
                }
            // Tail: a fan for a hen, a droop for a guinea.
            for(int i=-1;i<=1;i++)
                b.Ball(at+new Vector3(i*.11f,guinea?-.02f:.3f,-.56f),new Vector3(.09f,.11f,guinea?.25f:.34f),
                    Quaternion.Euler(guinea?-24:48,i*13,0),i==0?wing:body,7,5);
            for(int side=-1;side<=1;side+=2)
            {
                if(fly)
                {
                    float lift=pose==FlapUp?52:-26;
                    b.Ball(at+new Vector3(side*.68f,pose==FlapUp?.42f:-.1f,-.05f),new Vector3(.52f,.06f,.3f),Quaternion.Euler(0,side*-8,side*lift),wing,9,5);
                    for(int f=0;f<3;f++)
                        b.Ball(at+new Vector3(side*(.9f+.13f*f),pose==FlapUp?.7f+.13f*f:-.24f-.09f*f,-.22f),new Vector3(.16f,.035f,.26f),Quaternion.Euler(0,side*12,side*lift),body,6,4);
                }
                else b.Ball(at+new Vector3(side*.37f,.04f,-.06f),new Vector3(.1f,.27f,.4f),Quaternion.Euler(-10,0,side*6),wing,9,6);
                // Legs swing from the hip. The foot on its way forward lifts.
                float s=walk?Mathf.Sin(a+(side<0?Mathf.PI:0)):0, up=walk?Mathf.Max(0,Mathf.Cos(a+(side<0?Mathf.PI:0)))*.17f:0;
                var hip=at+new Vector3(side*.17f,-.3f,0);
                var knee=fly?hip+new Vector3(0,-.12f,-.2f):hip+new Vector3(0,-.22f+up*.3f,.12f*s);
                var foot=fly?hip+new Vector3(0,-.3f,-.45f):new Vector3(side*.17f,.05f+up,.32f*s);
                b.Limb(hip,knee,.085f,.055f,body,6);
                b.Limb(knee,foot,.042f,.036f,leg,6);
                for(int toe=-1;toe<=1;toe++)
                    b.Limb(foot,foot+Quaternion.Euler(0,toe*32,0)*new Vector3(0,-.02f,.19f),.034f,.016f,leg,5);
            }
            // Neck and head. A guinea has a bare blue neck and a helmet.
            var neck=at+new Vector3(0,.22f,.4f);
            var head=peck?new Vector3(0,.36f,.98f):at+new Vector3(0,guinea?.74f:.62f,.56f+nod+(fly?.12f:0));
            b.Limb(neck,head,guinea?.15f:.23f,guinea?.09f:.16f,guinea?skin:body,9);
            b.Oval(head,Vector3.one*(guinea?.135f:.18f),guinea?Snow:body,10,7);
            var ahead=peck?new Vector3(0,-.85f,.5f):new Vector3(0,-.1f,1);
            b.Cone(head+ahead*.12f,head+ahead*.33f,.075f,guinea?Tint(0xd8602c):Gold,7);
            if(guinea)
            {
                b.Cone(head+new Vector3(0,.09f,-.02f),head+new Vector3(0,.3f,-.09f),.075f,Tint(0xc98a4a),7);
                for(int side=-1;side<=1;side+=2)b.Oval(head+new Vector3(side*.09f,-.12f,.08f),new Vector3(.04f,.08f,.05f),Red,6,5);
            }
            else
            {
                for(int i=0;i<3;i++)b.Oval(head+new Vector3(0,.19f-.02f*i,.09f-.1f*i),new Vector3(.045f,.1f,.075f),Red,7,5);
                b.Oval(head+ahead*.12f+new Vector3(0,-.16f,0),new Vector3(.05f,.1f,.05f),Red,6,5);
            }
            for(int side=-1;side<=1;side+=2)
            {
                b.Oval(head+new Vector3(side*(guinea?.105f:.145f),.035f,.075f),Vector3.one*.052f,Snow,7,5);
                b.Oval(head+new Vector3(side*(guinea?.128f:.168f),.035f,.098f),Vector3.one*.034f,Black,6,4);
            }
        }

        static void Deer(Builder b,int pose)
        {
            Color32 coat=Tint(0xb9753c),belly=Tint(0xf3dfc0),hoof=Tint(0x3a261b),horn=Tint(0xd9bd8e);
            float a=pose*Mathf.PI*2/Steps;
            bool run=pose<Steps, leap=pose==FlapUp||pose==FlapDown;
            // A gallop: gathered under the body, then stretched right out.
            float stretch=leap?1:run?Mathf.Sin(a):0, tip=run?9*Mathf.Cos(a):leap?-12:0;
            float up=run?.16f*Mathf.Max(0,Mathf.Sin(a)):leap?.2f:0;
            var tilt=Quaternion.Euler(tip,0,0);
            var mid=new Vector3(0,1.42f+up,0);
            Vector3 At(float x,float y,float z)=>mid+tilt*new Vector3(x,y,z);
            b.Ball(At(0,0,-.42f),new Vector3(.4f,.43f,.62f),tilt,coat,14,9);
            b.Ball(At(0,.03f,.42f),new Vector3(.38f,.46f,.56f),tilt,coat,14,9);
            b.Ball(At(0,-.2f,0),new Vector3(.29f,.29f,.84f),tilt,belly,12,7);
            for(int i=0;i<10;i++)
                b.Oval(At((i%2==0?1:-1)*(.22f+.07f*(i%3)),.3f-.06f*(i%3),-.75f+i*.12f),new Vector3(.06f,.04f,.06f),belly,6,4);
            // The white flag goes up when it runs.
            b.Ball(At(0,run||leap?.42f:.1f,-1.06f),new Vector3(.13f,.27f,.1f),tilt*Quaternion.Euler(run||leap?-32:18,0,0),Snow,8,6);
            for(int side=-1;side<=1;side+=2)
            for(int end=-1;end<=1;end+=2)
            {
                float swing=stretch*end*.78f+(run?side*.09f:0);
                var hip=At(side*.24f,-.2f,end*.6f);
                float reach=1.12f+up*.4f;
                var foot=leap?hip+tilt*new Vector3(0,-.42f,end*.92f):
                    run?new Vector3(side*.21f,Mathf.Max(.09f,.09f+.55f*up+(Mathf.Abs(stretch)>.6f?.16f:.02f)),hip.z+swing*.9f):
                    new Vector3(side*.22f,.09f,hip.z+.02f);
                var knee=Vector3.Lerp(hip,foot,.5f)+new Vector3(0,.03f,end>0?.1f*Mathf.Max(0,1-reach+.3f)-.04f:-.13f);
                b.Limb(hip,knee,.17f,.085f,coat,8);
                b.Limb(knee,foot,.08f,.05f,coat,7);
                b.Limb(foot,foot+new Vector3(0,-.07f,.05f),.066f,.055f,hoof,7);
            }
            bool graze=pose==Peck;
            var chest=At(0,.26f,.82f);
            var head=graze?new Vector3(0,.5f,1.72f):At(0,1.02f,1.28f+.1f*stretch);
            b.Limb(chest,head,.25f,.15f,coat,10);
            b.Limb(chest+new Vector3(0,-.1f,.12f),head+new Vector3(0,-.12f,.02f),.15f,.08f,belly,8);
            var nose=graze?new Vector3(0,-.38f,.24f):tilt*new Vector3(0,-.12f,.46f);
            b.Limb(head,head+nose,.19f,.105f,coat,10);
            b.Oval(head+nose*1.16f,new Vector3(.085f,.07f,.07f),Black,8,5);
            for(int side=-1;side<=1;side+=2)
            {
                b.Ball(head+new Vector3(side*.3f,.14f,-.06f),new Vector3(.21f,.075f,.09f),Quaternion.Euler(0,side*-14,side*24),coat,8,5);
                b.Oval(head+new Vector3(side*.155f,.055f,.11f),new Vector3(.065f,.085f,.075f),Snow,8,6);
                b.Oval(head+new Vector3(side*.19f,.055f,.135f),new Vector3(.045f,.062f,.052f),Black,7,5);
                // Antlers with three points a side.
                var root=head+new Vector3(side*.08f,.17f,-.03f);
                var bend=root+new Vector3(side*.27f,.31f,-.12f);
                var top=bend+new Vector3(side*.09f,.36f,.14f);
                b.Limb(root,bend,.05f,.043f,horn,6);b.Limb(bend,top,.043f,.018f,horn,6);
                b.Limb(bend,bend+new Vector3(side*.2f,.16f,.03f),.037f,.014f,horn,5);
                b.Limb(Vector3.Lerp(root,bend,.4f),Vector3.Lerp(root,bend,.4f)+new Vector3(0,.2f,.17f),.034f,.013f,horn,5);
            }
        }

        // Overalls, cap, bucket and a squeegee on a pole. The poses after the
        // walk are at work on the windscreen of whoever is coming.
        static void Washer(Builder b,int pose,int coat)
        {
            Color32 cloth=coat==0?Tint(0x2d6cdf):coat==1?Tint(0xf08a1d):Tint(0x2aa06a), shirt=coat==1?Tint(0x2b3f66):Tint(0xffe9c7),
                skin=coat==0?Tint(0xc98a5c):coat==1?Tint(0xf1c49b):Tint(0x7a4a2e), boot=Tint(0x33363f);
            bool walk=pose<Steps, leap=pose==FlapUp||pose==FlapDown;
            float a=pose*Mathf.PI*2/Steps, bob=walk?.05f*Mathf.Abs(Mathf.Sin(a)):0;
            float wipe=pose==Rest?-1:pose==Peck?1:0;
            var hip=new Vector3(0,1.03f+bob+(leap?.1f:0),0);
            for(int side=-1;side<=1;side+=2)
            {
                float s=walk?Mathf.Sin(a+(side<0?Mathf.PI:0)):0, up=walk?.2f*Mathf.Max(0,Mathf.Cos(a+(side<0?Mathf.PI:0))):0;
                var top=hip+new Vector3(side*.16f,0,0);
                var foot=leap?hip+new Vector3(side*.42f,-.62f,side*.34f-.2f):new Vector3(side*(walk?.16f:.24f),.14f+up,.46f*s);
                var knee=Vector3.Lerp(top,foot,.5f)+new Vector3(0,.02f,.1f+up*.5f);
                b.Limb(top,knee,.17f,.13f,cloth,9);b.Limb(knee,foot,.13f,.11f,cloth,9);
                b.Ball(foot+new Vector3(0,-.04f,.08f),new Vector3(.13f,.1f,.22f),Quaternion.identity,boot,9,6);
            }
            var chest=hip+new Vector3(0,.55f,.03f);
            b.Limb(hip+new Vector3(0,.02f,0),chest,.27f,.3f,cloth,12);
            b.Limb(chest+new Vector3(0,.02f,0),chest+new Vector3(0,.15f,0),.29f,.2f,shirt,12);
            for(int side=-1;side<=1;side+=2)
            {
                b.Limb(chest+new Vector3(side*.15f,-.1f,.27f),chest+new Vector3(side*.17f,.26f,.08f),.045f,.045f,cloth,6);
                b.Oval(chest+new Vector3(side*.15f,-.1f,.3f),Vector3.one*.045f,Gold,6,4);
            }
            var head=chest+new Vector3(0,.5f,.04f);
            b.Limb(chest+new Vector3(0,.2f,.01f),head,.1f,.1f,skin,8);
            b.Oval(head,new Vector3(.24f,.27f,.25f),skin,13,9);
            b.Oval(head+new Vector3(0,.13f,-.01f),new Vector3(.262f,.16f,.27f),cloth,13,7);
            b.Ball(head+new Vector3(0,.12f,.29f),new Vector3(.2f,.03f,.15f),Quaternion.Euler(9,0,0),cloth,9,5);
            b.Oval(head+new Vector3(0,-.02f,.26f),new Vector3(.05f,.06f,.05f),skin,7,5);
            for(int side=-1;side<=1;side+=2)
            {
                b.Oval(head+new Vector3(side*.09f,.03f,.225f),new Vector3(.04f,.055f,.03f),Black,7,5);
                b.Ball(head+new Vector3(side*.07f,-.1f,.235f),new Vector3(.07f,.028f,.03f),Quaternion.Euler(0,0,side*-20),boot,7,4);
            }
            // Bucket in one hand, sloshing over.
            var shoulder=chest+new Vector3(-.31f,.1f,0);
            float swing=walk?.18f*Mathf.Sin(a):0;
            var hand=leap?shoulder+new Vector3(-.4f,.5f,.1f):shoulder+new Vector3(-.1f,-.62f,.06f+swing);
            b.Limb(shoulder,Vector3.Lerp(shoulder,hand,.5f)+new Vector3(-.05f,0,-.04f),.11f,.09f,shirt,8);
            b.Limb(Vector3.Lerp(shoulder,hand,.5f)+new Vector3(-.05f,0,-.04f),hand,.085f,.07f,skin,8);
            b.Oval(hand,Vector3.one*.09f,skin,8,6);
            var pail=hand+new Vector3(-.02f,leap?.2f:-.36f,.02f);
            b.Hoop(pail+new Vector3(0,.16f,0),Vector3.forward,.18f,.02f,Steel,14);
            b.Limb(pail+new Vector3(0,-.16f,0),pail+new Vector3(0,.14f,0),.15f,.21f,Tint(0xf23b3b),12);
            for(int i=0;i<7;i++)
                b.Oval(pail+new Vector3(.12f*Mathf.Sin(i*2.4f),.2f+.035f*(i%3)+(leap?.12f*(i%4):0),.12f*Mathf.Cos(i*2.4f)),Vector3.one*(.075f+.02f*(i%3)),i%3==0?Tint(0xd9f4ff):Snow,7,5);
            // Squeegee in the other, sweeping an arc.
            shoulder=chest+new Vector3(.31f,.1f,0);
            hand=leap?shoulder+new Vector3(.42f,.42f,.1f):walk?shoulder+new Vector3(.12f,-.2f,.34f):shoulder+new Vector3(.02f+.28f*wipe,.12f,.5f);
            b.Limb(shoulder,Vector3.Lerp(shoulder,hand,.5f)+new Vector3(.06f,-.07f,0),.11f,.09f,shirt,8);
            b.Limb(Vector3.Lerp(shoulder,hand,.5f)+new Vector3(.06f,-.07f,0),hand,.085f,.07f,skin,8);
            b.Oval(hand,Vector3.one*.09f,skin,8,6);
            var pole=leap?new Vector3(.3f,.9f,.1f):walk?new Vector3(.05f,1,-.18f):new Vector3(.62f*wipe,.72f,.5f);
            pole.Normalize();
            var tip=hand+pole*1.02f;
            b.Limb(hand-pole*.42f,tip,.032f,.032f,Straw,7);
            var bar=Vector3.Cross(pole,Vector3.forward).normalized;
            b.Limb(tip-bar*.36f,tip+bar*.36f,.05f,.05f,Steel,7);
            b.Limb(tip-bar*.36f+pole*.07f,tip+bar*.36f+pole*.07f,.032f,.032f,Black,6);
        }

        // A warning a good way before the spot, on the right-hand verge.
        internal static Mesh CritterSign(bool city,List<Mesh> owned)
        {
            var b=new Builder();
            Color32 yellow=Tint(0xffc814);
            if(city)
            {
                // A folding board: wet street.
                for(int side=-1;side<=1;side+=2)
                {
                    b.Limb(new Vector3(-.5f,.05f,side*.42f),new Vector3(-.36f,1.6f,side*.06f),.06f,.05f,yellow,6);
                    b.Limb(new Vector3(.5f,.05f,side*.42f),new Vector3(.36f,1.6f,side*.06f),.06f,.05f,yellow,6);
                    b.Ball(new Vector3(0,.95f,side*.22f),new Vector3(.45f,.62f,.05f),Quaternion.Euler(side*-13,0,0),yellow,12,8);
                    b.Ball(new Vector3(0,.86f,side*.29f),new Vector3(.17f,.2f,.03f),Quaternion.Euler(side*-13,0,0),Blue,9,6);
                    b.Cone(new Vector3(0,.98f,side*.27f),new Vector3(0,1.3f,side*.19f),.13f,Blue,8);
                }
                return b.Finish("Wet street board",owned);
            }
            b.Limb(new Vector3(0,0,0),new Vector3(0,2.1f,0),.07f,.07f,Steel,7);
            b.Block(new Vector3(0,2.85f,0),new Vector3(1.55f,1.55f,.1f),.045f,Black,45);
            b.Block(new Vector3(0,2.85f,-.02f),new Vector3(1.4f,1.4f,.1f),.045f,yellow,45);
            // The leaping deer.
            float z=-.1f;
            b.Limb(new Vector3(-.3f,2.86f,z),new Vector3(.2f,3f,z),.12f,.1f,Black,8);
            b.Limb(new Vector3(.2f,3.02f,z),new Vector3(.38f,3.26f,z),.075f,.05f,Black,7);
            b.Limb(new Vector3(.36f,3.27f,z),new Vector3(.52f,3.2f,z),.055f,.03f,Black,7);
            b.Limb(new Vector3(.34f,3.3f,z),new Vector3(.24f,3.5f,z),.025f,.015f,Black,5);
            b.Limb(new Vector3(.38f,3.3f,z),new Vector3(.4f,3.52f,z),.025f,.015f,Black,5);
            b.Limb(new Vector3(.18f,2.94f,z),new Vector3(.46f,2.76f,z),.045f,.028f,Black,6);
            b.Limb(new Vector3(.12f,2.92f,z),new Vector3(.34f,2.64f,z),.045f,.028f,Black,6);
            b.Limb(new Vector3(-.3f,2.82f,z),new Vector3(-.58f,2.56f,z),.055f,.028f,Black,6);
            b.Limb(new Vector3(-.24f,2.8f,z),new Vector3(-.4f,2.46f,z),.055f,.028f,Black,6);
            return b.Finish("Deer crossing",owned);
        }
    }
}
