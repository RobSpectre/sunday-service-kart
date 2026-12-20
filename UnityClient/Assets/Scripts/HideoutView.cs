using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // All dimensions are in metres. +Z is the open side facing the road.
    // SimRace.AddShelters owns collision and the room owns the pickup clock.
    sealed partial class HideoutView : IDisposable
    {
        const int Ink=0x182039, Navy=0x293657, Steel=0x70869d, Silver=0xbcd4d9, Ivory=0xfff9e9;
        const int Gold=0xffc235, Mint=0x34f7cf, Rust=0x922938, Red=0xe84838, Ochre=0xbb6c35;
        const float Tau=2*Mathf.PI;
        static readonly int[] Both={-1,1};
        static readonly int[] Power=new int[SimRace.WeaponCount] {
            Ivory,0x24c7ff,0xff8b26,0xb368ff,0x49f88c,0xff5995,0xff4733,0x22e6ff,
            Mint,0xff4070,0xa440fb,Amber,0x42ffd0,0xff5c26,0xff398e,0xd1ff36,
            0xffcb60,0x34eaff,0xa158ff,0xff7200,0x8def43,0x50bcff,0xff5963,
            0xff9d35,0x37f6e3,0xbdc2ff,0xff5737,0xffdc24 };
        static readonly int[] Light=new int[SimRace.WeaponCount] {
            0xffffff,0xaaefff,0xffde74,0xf6b8ff,0xd8ffae,0xffbbec,0xffe291,0xc3fcff,
            Lemon,Pearl,0xff86be,Ivory,0xcfffff,0xffe18c,0xffd5eb,0xf5ffc4,
            0xffefb1,0xc3fffa,0xeacbff,0xffcc8a,0xf2ffcb,0xdfffff,0xffddd2,
            0xffed9e,0xc3fffc,0xfff5ff,0xffd0a0,0xfffbc1 };
        static readonly int[] Shade=new int[SimRace.WeaponCount] {
            0x98b4cc,0x1149a5,0xcb3e16,0x5c27ad,0x138150,0xae1651,0xa62720,0x234acf,
            Jade,Silk,0x451f98,Ash,0x04655a,0x761b39,0x9e164f,0x3e6336,
            0x7b3425,0x273391,0x4c1286,0x9a2818,0x237648,0x1848a6,0x7b2338,
            0xb32e27,0x086484,0x51469b,0x822537,0xd53153 };
        readonly SimRace sim;
        readonly SimKart[] players;
        readonly Transform root;
        readonly Material enamel, jewel, glow;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly View[] views;
        readonly Mesh[] icons=new Mesh[SimRace.FindNames.Length];

        sealed class View
        {
            public Transform site, canopy, left, right, active, badge, rays, twinkles;
            public bool roofVisible=true,leftVisible=true,rightVisible=true,live=true;
            public float pop=1;
        }

        public HideoutView(Transform props, SimRace simulation, SimKart[] local)
        {
            sim=simulation;
            players=local;
            root=Group("Hidden stops",props);
            enamel=Paint("Workshop enamel",.12f,.15f);
            jewel=Paint("Prismatic enamel",.42f,.56f);
            glow=new Material(Resources.Load<Shader>("RaceGlow")){name="Prize lights"};
            views=new View[sim.Finds.Length];
            if(views.Length==0)return;

            int id=sim.Track.Id;
            bool barn=id==0||id==1||id==4||id==5||id==12;
            int trim=barn?Red:id==8?0x197ec8:id==7?0xaa4edd:id==3||id>=9&&id<=11||id==14?0x168486:0xec6641;
            int accent=barn?Gold:id==8?Gold:id==7?0xff57b0:id==10?0xffba42:Mint;
            // Reuse one mesh per rigid part across the whole course.
            Floor(barn,trim);
            var floor=Bake("Walk-in floor");
            Wall(barn,trim,accent,-1);
            var left=Bake("West siding");
            Wall(barn,trim,accent,1);
            var right=Bake("East siding");
            var canopies=new Mesh[SimRace.FindNames.Length];
            Plinth();
            var plinth=Bake("Prize socket");
            var glints=new Mesh[SimRace.FindNames.Length];
            var beams=new Mesh[SimRace.FindNames.Length];
            for(int i=0;i<views.Length;i++)
            {
                var p=sim.Finds[i];
                int kind=p.Kind;
                if(!icons[kind])
                {
                    Blaster(kind,1,Vector3.zero);
                    icons[kind]=Bake(SimRace.FindNames[kind]);
                    Twinkles(kind);
                    glints[kind]=Bake("Orbiting glints");
                    Rays(kind);
                    beams[kind]=Bake("Light well");
                }
                var v=views[i]=new View();
                v.site=Group("Side trip "+(i+1),root);
                v.site.SetPositionAndRotation(V(p.X,p.Y,p.Z),Quaternion.Euler(0,p.Yaw*Mathf.Rad2Deg,0));
                if(p.Indoor)
                {
                    if(!canopies[kind])
                    {
                        Shelter(barn,trim,accent,kind);
                        canopies[kind]=Bake(barn?"Prairie loft":"Service arcade");
                    }
                    Part(v.site,floor,enamel);
                    v.canopy=Part(v.site,canopies[kind],enamel);
                    v.left=Part(v.site,left,enamel);
                    v.right=Part(v.site,right,enamel);
                }
                Part(v.site,plinth,enamel);
                v.active=Group("Available",v.site);
                v.badge=Part(v.active,icons[kind],jewel);
                v.twinkles=Part(v.active,glints[kind],jewel);
                v.rays=Part(v.active,beams[kind],glow);
                v.rays.localPosition=V(0,.245f,0);
            }
            Draw(null);
        }

        public void Draw(Camera[] cameras)
        {
            for(int i=0;i<views.Length;i++)
            {
                var p=sim.Finds[i];
                var v=views[i];
                bool live=false,roof=true,left=true,right=true;
                for(int seat=0;seat<players.Length;seat++)
                {
                    var k=players[seat];
                    float dx=k.X-p.X,dz=k.Z-p.Z,range=dx*dx+dz*dz;
                    if(range<235*235 && sim.Time>=p.Ready)live=true;
                    // The yawed 17 m half-extent square fits inside 25 m.
                    // Only nearby seats need the precise wall cutaway test.
                    if(range>25*25 || !p.Indoor || cameras==null)continue;
                    var at=v.site.InverseTransformPoint(V(k.X,k.Y,k.Z));
                    if(Mathf.Abs(at.x)>17||Mathf.Abs(at.z)>17)continue;
                    var eye=v.site.InverseTransformPoint(cameras[seat].transform.position);
                    for(int j=0;j<=8;j++)
                    {
                        var q=Vector3.Lerp(at,eye,j*.125f);
                        if(Mathf.Abs(q.x)>4.25f||Mathf.Abs(q.z)>3.75f)continue;
                        roof=false;
                        if(q.x< -2.85f)left=false;
                        if(q.x>2.85f)right=false;
                    }
                }
                if(v.roofVisible!=roof)v.canopy.gameObject.SetActive(roof);
                if(v.leftVisible!=left)v.left.gameObject.SetActive(left);
                if(v.rightVisible!=right)v.right.gameObject.SetActive(right);
                if(v.live!=live)v.active.gameObject.SetActive(live);
                v.roofVisible=roof;v.leftVisible=left;v.rightVisible=right;v.live=live;
                if(!live)continue;
                float time=sim.Time+i*1.419f;
                float hop=Mathf.Sin(time*3.1f);
                float turn=1.28f*time;
                // Linger on each face, then pass quickly through the thin edge.
                float angle=(turn-.31f*Mathf.Sin(2*turn))*Mathf.Rad2Deg;
                var position=V(0,1.67f+hop*.16f,0);
                v.badge.SetLocalPositionAndRotation(position,Quaternion.Euler(4*hop,angle,Mathf.Cos(time*2.4f)*7));
                float pop=Mathf.Clamp01((sim.Time-p.Ready)*3.5f);
                if(v.pop!=pop)
                {
                    v.pop=pop;
                    v.badge.localScale=Vector3.one*(pop+.25f*Mathf.Sin(Mathf.PI*pop));
                }
                v.twinkles.SetLocalPositionAndRotation(position,Quaternion.Euler(12*hop,-time*67,9));
                v.twinkles.localScale=Vector3.one*(1+.13f*Mathf.Cos(time*4.3f));
                v.rays.localRotation=Quaternion.Euler(0,time*46,0);
                v.rays.localScale=V(1,1+hop*.12f,1);
            }
        }

        public void Dispose()
        {
            if(root)Object.Destroy(root.gameObject);
            foreach(var mesh in meshes)Object.Destroy(mesh);
            Object.Destroy(enamel);Object.Destroy(jewel);Object.Destroy(glow);
        }

        // A drive-through opening on both ends. The raised curb and painted
        // lead-in stay clear of the approach even with a low chase camera.
        void Floor(bool barn,int trim)
        {
            Box(Ink,0,-.34f,0,7,.75f,6);
            Box(barn?Ochre:Steel,0,.04f,0,6.94f,.055f,5.94f);
            if(barn)for(int j=-6;j<=6;j++)
                Box(0x80452c,j*.5f,.069f,0,.022f,.009f,5.93f);
            foreach(int s in Both)
            {
                Box(Navy,3.37f*s,.42f,0,.25f,.79f,6);
                Box(trim,3.37f*s,.85f,0,.29f,.12f,6.06f);
                Box(Ivory,2.13f*s,.075f,0,.08f,.017f,5.8f);
                for(int j=0;j<2;j++)
                    Box(Gold,.35f*s,.076f,2.23f+.38f*j,.82f,.018f,.123f,0,-s*24);
                foreach(int z in Both)
                {
                    Box(Steel,3.34f*s,.55f,2.82f*z,.44f,1.13f,.48f);
                    Box(Ink,3.34f*s,.93f,2.82f*z,.47f,.32f,.5f);
                    Box(Gold,3.34f*s,.98f,2.82f*z,.48f,.12f,.51f);
                }
            }
        }

        void Wall(bool barn,int trim,int light,int s)
        {
            int beam=barn?Ivory:Steel;
            // Ribbed sheet siding with a glazed clerestory, both sides
            // finished so the inside reads as a separate space.
            Box(barn?Rust:Navy,3.4f*s,1.66f,0,.14f,1.72f,5.68f);
            for(int i=-5;i<=5;i++)
                Box(trim,3.4f*s,1.63f,i*.505f,.24f,1.54f,.45f);
            Box(beam,3.4f*s,2.44f,0,.28f,.14f,5.7f);
            Box(0x295076,3.4f*s,3.08f,0,.08f,1.16f,5.52f);
            for(int i=-2;i<=2;i++)
            {
                Box(i%2==0?0x9ce6ee:0x77bfdb,3.4f*s,3.06f,i*1.08f,.12f,.87f,.94f);
                Box(beam,3.4f*s,3.06f,i*1.08f+.54f,.2f,1.13f,.065f);
            }
            Box(beam,3.4f*s,3.65f,0,.3f,.2f,6);
            Box(Ink,3.4f*s,4.07f,0,.36f,.63f,6.11f);
            Box(light,3.4f*s,4.07f,0,.39f,.12f,6.12f);
            foreach(int z in Both)
            {
                Box(beam,3.34f*s,2.45f,2.82f*z,.32f,2.86f,.33f);
                Box(Ink,3.34f*s,2.1f,3.01f*z,.185f,1.39f,.1f);
                Box(light,3.34f*s,2.1f,3.01f*z,.1f,1.26f,.12f);
                Box(beam,2.97f*s,3.22f,2.82f*z,.16f,1.3f,.22f,s*42);
            }
        }

        void Shelter(bool barn,int trim,int light,int kind)
        {
            int beam=barn?Ivory:Steel;
            foreach(int s in Both)
            {
                Box(Ink,0,4.08f,2.9f*s,7.35f,.87f,.42f);
                Box(trim,0,4.11f,3.12f*s,7.26f,.65f,.08f);
                Box(light,0,3.68f,3.13f*s,7.27f,.085f,.1f);
                Box(Ivory,0,3.62f,2.89f*s,4,.065f,.2f);
                if(barn)
                {
                    // Deep pitched eaves with exposed wood trusses.
                    Box(Navy,s*1.94f,5.05f,0,4.21f,.23f,6.73f,-s*21);
                    for(int j=-4;j<=4;j++)
                        Box(Steel,s*1.94f,5.18f,j*.775f,4.21f,.059f,.087f,-s*21);
                    foreach(int z in Both)
                    {
                        Box(Ivory,s*1.94f,5.05f,z*3.37f,4.21f,.19f,.16f,-s*21);
                        Box(Ochre,s*.83f,4.89f,z*2.89f,1.76f,.13f,.18f,-s*35);
                    }
                }
                else
                {
                    Box(trim,s*3.62f,4.58f,0,.17f,.4f,6.56f);
                    Box(Steel,1.93f*s,4.82f,-1.38f,1.39f,.66f,1.98f);
                    for(int j=-2;j<=2;j++)
                        Box(Ink,1.93f*s,4.83f+.095f*j,-.38f,1.14f,.052f,.06f);
                }
                for(int i=0;i<8;i++)for(int j=0;j<2;j++)
                    Box((i+j)%2==0?Ivory:Ink,s*(1.09f+i*.31f),3.96f+j*.305f,3.17f,.31f,.307f,.037f);
            }
            if(barn)
            {
                Box(Rust,0,5.83f,0,.33f,.24f,6.88f);
                foreach(int z in Both)Box(beam,0,5.04f,z*2.9f,.15f,1.38f,.23f);
            }
            else Box(Navy,0,4.45f,0,7.41f,.23f,6.55f);
            // The crest matches the pickup, so an approaching runner can
            // decide whether to swap before stepping inside.
            Box(Ink,0,4.16f,3.25f,1.49f,1.49f,.21f,45);
            Box(Gold,0,4.16f,3.37f,1.35f,1.35f,.08f,45);
            Box(Navy,0,4.16f,3.43f,1.25f,1.25f,.08f,45);
            Blaster(kind,.69f,V(0,4.16f,3.68f));
        }

        public Transform Equip(int kind,Transform parent)
        {
            if(kind==SimRace.Sword || kind==SimRace.Nunchucks) return MartialGrip(kind,parent);
            if(kind==SimRace.Gatling) return EquipGatling(parent);
            if(kind==SimRace.Lever) return EquipLever(parent);
            if(kind==SimRace.SnapHook || kind==SimRace.Grapple)return EquipHook(kind,parent);
            if(!icons[kind])
            {
                Blaster(kind,1,Vector3.zero);
                icons[kind]=Bake(SimRace.FindNames[kind]);
            }
            return Part(parent,icons[kind],jewel);
        }

        void Plinth()
        {
            Ring(Ink,1.19f,-.35f,.15f);
            Ring(Silver,1.1f,.15f,.2f);
            Ring(Navy,1.02f,.2f,.225f);
            for(int i=0;i<12;i++)
                Box(i%3==0?Gold:Ivory,0,.232f,0,.21f,.02f,.11f,0,30*i,.91f);
        }

        void Ring(int color,float r,float bottom,float top)
        {
            var center=V(0,top,0);
            for(int i=0;i<24;i++)
            {
                Vector3 a=Radial(i*Tau/24,r),b=Radial((i+1)*Tau/24,r);
                Face(color,center,center+b,center+a);
                Face(color,center+a,center+b,b+V(0,bottom,0),a+V(0,bottom,0));
            }
        }

        // Chunky toy silhouettes with luminous stripes. Reuse the same
        // artwork on the shelter sign, prize stand and runner.
        void Blaster(int kind,float scale,Vector3 center)
        {
            void Tile(int color,float x,float y,float z,float w,float h,float d,float angle=0)
            {
                var at=center+V(x,y,z)*scale;
                Box(color,at.x,at.y,at.z,w*scale,h*scale,d*scale,angle);
            }
            if(kind==SimRace.Gatling)
            {
                Cannon(center,scale,true,true);
                return;
            }
            if(kind==SimRace.Portal){PortalGun(center,scale);return;}
            if(kind==SimRace.Spikes){SpikeStrip(center,scale);return;}
            if(kind==SimRace.SnapHook || kind==SimRace.Grapple)
            {
                Winch(kind,center,scale);
                HookModel(kind,center+Muzzle(kind)*scale,scale);
                return;
            }
            if(kind==SimRace.SmokeGrenade){Canister(center,scale);return;}
            if(kind==SimRace.Claymore){Claymore(center,scale);return;}
            if(kind==SimRace.SpringPad){SpringPad(center,scale);return;}
            if(SimRace.SportsGear(kind))
            {
                SportModel(kind,center,scale);
                return;
            }
            if(kind==SimRace.Lever)
            {
                LeverRifle(center,scale);
                LeverLoop(center,scale);
                return;
            }
            if(kind==SimRace.Plasma)
            {
                // A glowing cell suspended between two insulated rails.
                Tile(Ink,-.27f,-.28f,0,.33f,.62f,.27f,-16);
                Tube(center,scale,Shade[kind],-.92f,-.14f,.14f,0,.365f);
                Tube(center,scale,Ink,-1.03f,-.88f,.14f,0,.32f);
                Tube(center,scale,Power[kind],-.87f,-.78f,.14f,0,.38f);
                Tube(center,scale,Power[kind],-.14f,.89f,.14f,0,.24f);
                for(int n=0;n<4;n++)
                {
                    float x=.01f+.215f*n;
                    Tube(center,scale,Light[kind],x,x+.08f,.14f,0,.266f);
                }
                foreach(int s in Both)
                {
                    Tile(Ivory,.31f,.14f+s*.329f,0,1.56f,.165f,.255f);
                    Tile(Shade[kind],.37f,.14f+s*.336f,0,.83f,.091f,.265f);
                }
                Tube(center,scale,Shade[kind],.81f,1.10f,.14f,0,.405f);
                Tube(center,scale,Ink,1.1f,1.24f,.14f,0,.354f);
                Tube(center,scale,Power[kind],1.24f,1.30f,.14f,0,.262f);
                Tube(center,scale,Light[kind],1.30f,1.34f,.14f,0,.187f);
                return;
            }
            if(kind==SimRace.Cannon)
            {
                // Squat drum, oversized muzzle ring and a rose enamel grip.
                Tile(Ink,-.2f,-.18f,0,.36f,.77f,.28f,-19);
                Tile(Shade[kind],-.24f,-.29f,0,.29f,.45f,.31f,-19);
                Tile(Gold,-.32f,-.52f,0,.39f,.105f,.33f,-19);
                Tile(Ink,-.12f,.18f,0,.66f,.39f,.34f);
                Tile(Gold,-.42f,.4f,0,.19f,.13f,.14f,-32);
                Tube(center,scale,Ink,-.08f,.38f,.16f,0,.355f);
                Tube(center,scale,Power[kind],-.04f,.34f,.16f,0,.37f);
                for(int j=0;j<6;j++)
                {
                    float a=(j+.5f)*Tau/6;
                    Tube(center,scale,Shade[kind],.01f,.29f,.16f+.345f*Mathf.Cos(a),.345f*Mathf.Sin(a),.053f);
                }
                Tile(Ink,.58f,.19f,0,.55f,.43f,.34f);
                Tile(Gold,.58f,.25f,0,.54f,.083f,.36f);
                Tile(Light[kind],.75f,.46f,0,.08f,.12f,.09f);
                Tube(center,scale,Steel,.79f,1.01f,.19f,0,.25f);
                Tube(center,scale,Gold,.89f,.98f,.19f,0,.269f);
                Tube(center,scale,Ink,1.01f,1.03f,.19f,0,.177f);
                return;
            }
            if(kind==SimRace.Carbine)
            {
                // Short stock with a swept mag and three luminous side bars.
                Tile(Ink,-.78f,.09f,0,.75f,.39f,.31f);
                Tile(Shade[kind],-.68f,-.22f,0,.26f,.53f,.23f,18);
                Tile(Power[kind],-.59f,-.46f,0,.32f,.097f,.28f,18);
                Tile(Steel,-1.14f,.04f,0,.12f,.57f,.32f);
                Tile(Ink,-.17f,-.23f,0,.235f,.52f,.24f,-19);
                Tile(Shade[kind],.084f,.09f,0,1.29f,.4f,.36f);
                Tile(Power[kind],.11f,.284f,0,1.29f,.105f,.38f);
                Tile(Ink,.55f,-.09f,0,.5f,.17f,.32f,12);
                for(int j=0;j<3;j++)
                    Tile(Power[kind],.11f+j*.18f,.055f,0,.097f,.212f,.41f,-21);
                Tile(Ink,-.14f,.37f,0,.47f,.102f,.22f);
                Tube(center,scale,Ink,-.27f,.004f,.54f,0,.15f);
                Tube(center,scale,Light[kind],-.28f,.015f,.54f,0,.099f);
                Tube(center,scale,Steel,.71f,1.14f,.15f,0,.106f);
                Tube(center,scale,Ink,1.05f,1.32f,.15f,0,.151f);
                Tube(center,scale,Power[kind],1.12f,1.18f,.15f,0,.162f);
                Tube(center,scale,Silver,1.32f,1.34f,.15f,0,.082f);
                return;
            }
            if(kind==SimRace.Sniper)
            {
                // Open stock, long ported muzzle brake and twin lens optic.
                Tile(Ink,-1.16f,.05f,0,.17f,.62f,.4f);
                Tile(Shade[kind],-.86f,.19f,0,.63f,.24f,.35f);
                Tile(Power[kind],-.86f,-.11f,0,.59f,.09f,.26f,21);
                Tile(Ink,-.35f,-.24f,0,.24f,.55f,.26f,-18);
                Tile(Steel,.04f,-.23f,0,.27f,.35f,.26f,7);
                Tile(Ink,-.13f,.11f,0,1.14f,.38f,.37f);
                Tile(Shade[kind],-.1f,.11f,0,.94f,.29f,.41f);
                Tile(Power[kind],-.1f,.15f,0,.96f,.08f,.43f);
                Tube(center,scale,Steel,.44f,1.39f,.10f,0,.078f);
                Tube(center,scale,Navy,1.16f,1.59f,.10f,0,.145f);
                Tube(center,scale,Power[kind],1.56f,1.62f,.10f,0,.164f);
                Tube(center,scale,Ink,1.62f,1.64f,.10f,0,.094f);
                for(int n=0;n<3;n++)Tile(Ink,1.24f+.114f*n,.1f,0,.06f,.13f,.305f,18);
                Tile(Navy,-.29f,.37f,0,.37f,.18f,.19f);
                Tube(center,scale,Steel,-.73f,.15f,.56f,0,.118f);
                foreach(int side in Both)
                {
                    float x=-.29f+.37f*side;
                    Tube(center,scale,Ink,x-.09f,x+.09f,.56f,0,.192f);
                    Tube(center,scale,Power[kind],x-.105f,x+.105f,.56f,0,.133f);
                    Tube(center,scale,Ivory,x-.109f,x+.109f,.59f,.04f,.047f);
                }
                return;
            }
            if(kind>=SimRace.Sword)
            {
                MartialIcon(kind,scale,center);
                return;
            }
            if(kind>=SimRace.Slugger)
            {
                // Prize bat, carnival mallet and the lightning wand. Their
                // grips share an origin with the animated hand.
                Tile(Ink,-.33f,0,0,1.51f,.19f,.19f);
                for(int j=0;j<6;j++)Tile(j%2==0?Gold:Shade[kind],-1+j*.1f,0,0,.085f,.228f,.23f);
                Tile(Gold,-1.093f,0,0,.12f,.3f,.3f);
                if(kind==SimRace.Slugger)
                {
                    Tile(Shade[kind],.14f,0,0,.85f,.28f,.28f);
                    Tile(Power[kind],.68f,0,0,1.11f,.41f,.41f);
                    for(int j=0;j<2;j++)Tile(Ivory,1.09f-j*.17f,0,0,.093f,.43f,.43f);
                    Tile(Gold,1.27f,0,0,.08f,.34f,.34f);
                }
                else if(kind==SimRace.Hammer)
                {
                    Tile(Red,.55f,0,0,.76f,1.34f,.65f);
                    Tile(Gold,.55f,0,0,.42f,.42f,.69f,45);
                    foreach(int s in Both)
                    {
                        Tile(Gold,.55f,s*.54f,0,.81f,.145f,.69f);
                        Tile(Navy,.55f,s*.68f,0,.78f,.14f,.71f);
                        Tile(Mint,.55f,s*.8f,0,.73f,.135f,.65f);
                    }
                }
                else
                {
                    Tile(Gold,-.15f,0,0,.224f,.52f,.51f);
                    for(int j=0;j<4;j++)Tile(Power[kind],.07f+j*.154f,0,0,.088f,.44f,.44f);
                    Tile(Shade[kind],.77f,0,0,.48f,.48f,.46f,45);
                    Tile(Light[kind],.77f,0,0,.21f,.21f,.49f,45);
                    foreach(int s in Both)Tile(Gold,.92f,.46f*s,0,.16f,.401f,.14f,-27);
                }
                return;
            }
            if(kind==SimRace.RPG)
            {
                // Oversized green arcade prop with a bright chevron.
                Tile(Ink,-.18f,.07f,0,1.97f,.55f,.52f);
                Tile(Shade[kind],-.2f,.09f,0,1.7f,.48f,.56f);
                Tile(Power[kind],-.23f,.17f,0,1.68f,.26f,.57f);
                Tile(Gold,-1.12f,.07f,0,.17f,.75f,.68f);
                Tile(Navy,-.36f,-.39f,0,.34f,.56f,.31f,-12);
                Tile(Gold,.74f,.07f,0,.17f,.69f,.61f);
                Tile(Power[kind],1.09f,.07f,0,.55f,.55f,.55f,45);
                foreach(int side in Both)
                    for(int j=-1;j<=1;j+=2)
                        Tile(Ivory,.13f,j*.09f+.07f,side*.3f,.29f,.10f,.04f,-j*42);
                return;
            }
            float reach=kind==0?.42f:kind==1?.65f:kind==2?.92f:1.04f;
            float deep=kind==2?.49f:.34f;
            Tile(Ink,-.41f,-.27f,0,.35f,.87f,.32f,-17);
            Tile(Shade[kind],-.41f,-.27f,0,.26f,.7f,.34f,-17);
            Tile(Gold,-.5f,-.57f,0,.34f,.11f,.35f,-17);
            Tile(Ink,(reach-.72f)*.5f,.18f,0,reach+.72f,deep+.12f,.39f);
            Tile(Power[kind],-.23f,.2f,0,.89f,deep+.16f,.44f);
            Tile(Light[kind],-.25f,.23f+deep*.5f,0,.75f,.08f,.46f);
            Tile(Shade[kind],-.21f,.1f-deep*.5f,0,.86f,.11f,.45f);
            // Recess the dark bore inside a beveled collar. Two distinct
            // barrels and a ribbed fore-end for the pump.
            for(int n=0;n<(kind==2?2:1);n++)
            {
                float z=kind==2?(n*2-1)*.145f:0;
                float r=kind==2?.134f:.166f;
                Tube(center,scale,Navy,reach-.075f,reach+.24f,.18f,z,r);
                Tube(center,scale,Gold,reach+.1f,reach+.22f,.18f,z,r+.028f);
                Tube(center,scale,Ink,reach+.24f,reach+.26f,.18f,z,r*.65f);
            }
            Tile(Ink,reach-.09f,.49f,0,.084f,.155f,.09f);
            Tile(Light[kind],reach-.09f,.565f,0,.089f,.066f,.097f);
            if(kind==1)Tile(Navy,.14f,-.21f,0,.25f,.47f,.27f,11);
            if(kind==2)
            {
                Tile(Rust,.53f,-.12f,0,.51f,.19f,.47f);
                for(int n=0;n<4;n++)Tile(Gold,.35f+n*.12f,-.13f,0,.049f,.21f,.5f);
            }
            if(kind==3)
            {
                Tile(Ink,-.81f,.09f,0,.4f,.36f,.32f,12);
                Tile(Power[kind],-.94f,.08f,0,.16f,.48f,.37f);
                Tile(Navy,.09f,-.25f,0,.28f,.53f,.31f,18);
                Tile(Power[kind],.14f,.52f,0,.61f,.16f,.23f);
            }
            foreach(int side in Both)
            {
                Tile(Navy,-.27f,.19f,.23f*side,.55f,.23f,.035f);
                for(int j=0;j<=kind;j++)
                    Tile(Ivory,-.46f+.125f*j,.19f,.255f*side,.068f,.15f,.03f,-16);
                Tile(Power[kind],reach*.55f,.22f,.208f*side,reach*.54f,.085f,.045f);
            }
        }

        void Twinkles(int kind)
        {
            for(int i=0;i<7;i++)
            {
                float angle=i*Tau/7;
                Vector3 center=Radial(angle,1.14f)+V(0,Mathf.Sin(angle*3)*.74f,0);
                float h=i%3==0?.202f:.13f;
                for(int j=0;j<4;j++)
                {
                    var a=center+Radial(j*Tau/4,h*.37f);
                    var b=center+Radial((j+1)*Tau/4,h*.37f);
                    Face(Ivory,a,b,center+Vector3.up*h);
                    Face(Light[kind],b,a,center-Vector3.up*h);
                }
            }
        }

        void Rays(int kind)
        {
            for(int i=0;i<32;i++)
            {
                float a=i*Tau/32,b=(i+1)*Tau/32;
                Face(Power[kind],Radial(a,.69f),Radial(b,.69f),
                    Radial(b,.769f),Radial(a,.769f),233,233);
                float h=i%5==0?2.34f:.84f;
                Face(Power[kind],Radial(a,.69f),Radial(b,.69f),
                    V(0,h,0)+Radial(b,.92f),V(0,h,0)+Radial(a,.92f),i%5==0?(byte)140:(byte)78,0);
            }
        }

        // Bake flat-shaded vertex colors once. No colliders, individual
        // detail objects or per-frame mesh updates.
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> triangles=new List<int>();
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Vector3 Radial(float a,float r)=>V(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r);
        static Color32 Tint(int c,byte alpha=255)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,alpha);
        void Face(int color,Vector3 a,Vector3 b,Vector3 c,Vector3? d=null,byte bottom=255,byte top=255)
        {
            int index=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);
            colors.Add(Tint(color,bottom));colors.Add(Tint(color,bottom));colors.Add(Tint(color,top));
            triangles.Add(index);triangles.Add(index+1);triangles.Add(index+2);
            if(!d.HasValue)return;
            vertices.Add(d.Value);colors.Add(Tint(color,top));
            triangles.Add(index);triangles.Add(index+2);triangles.Add(index+3);
        }
        void Box(int c,float x,float y,float z,float w,float h,float d,float roll=0,float yaw=0,float radius=0)
        {
            var q=Quaternion.Euler(0,yaw,roll);
            var p=V(x,y,z)+q*V(0,0,radius);
            var a=q*V(w*.5f,0,0);var b=q*V(0,h*.5f,0);var e=q*V(0,0,d*.5f);
            var l=p-a-b;var r=p+a-b;var u=p-a+b;var v=p+a+b;
            Face(c,l+e,r+e,v+e,u+e);Face(c,r-e,l-e,u-e,v-e);
            Face(c,u+e,v+e,v-e,u-e);Face(c,l-e,r-e,r+e,l+e);
            Face(c,r+e,r-e,v-e,v+e);Face(c,l-e,l+e,u+e,u-e);
        }
        Mesh Bake(string name)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.UploadMeshData(true);
            vertices.Clear();colors.Clear();triangles.Clear();
            meshes.Add(mesh);
            return mesh;
        }
        static Material Paint(string name,float gloss,float fill)
        {
            var paint=new Material(Resources.Load<Shader>("KartArt")){name=name};
            paint.SetFloat("_Gloss",gloss);paint.SetFloat("_Unlit",fill);paint.SetFloat("_Cull",0);
            return paint;
        }
        static Transform Group(string name,Transform parent)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);
            return t;
        }
        static Transform Part(Transform parent,Mesh mesh,Material material)
        {
            var node=Group(mesh.name,parent);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=node.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return node;
        }
    }
}
