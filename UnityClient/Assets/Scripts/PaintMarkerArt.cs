using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // Toy silhouettes, enamel palettes and pickup lights adapted from the
    // original HideoutView and HideoutGuns. All players share the same baked
    // marker meshes in their hands and on the road.
    sealed class PaintMarkerArt : IDisposable
    {
        const int Ink=0x182039, Navy=0x293657, Steel=0x70869d, Silver=0xbcd4d9, Ivory=0xfff9e9;
        const int Gold=0xffc235, Rust=0x922938, Red=0xe84838, Ochre=0xbb6c35;
        const float Tau=2*Mathf.PI;
        static readonly int[] Both={-1,1};

        readonly Material enamel=Paint("Paintball enamel",.42f,.56f);
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly Dictionary<int,Mesh> models=new Dictionary<int,Mesh>();
        readonly Dictionary<int,Mesh> lights=new Dictionary<int,Mesh>(), plinths=new Dictionary<int,Mesh>();

        static (int power,int light,int shade) Palette(int kind)
        {
            switch(kind)
            {
                case SimRace.SMG:     return (0x24c7ff,0xaaefff,0x1149a5);
                case SimRace.Shotgun: return (0xff8b26,0xffde74,0xcb3e16);
                case SimRace.Rifle:   return (0xb368ff,0xf6b8ff,0x5c27ad);
                case SimRace.RPG:     return (0x49f88c,0xd8ffae,0x138150);
                case SimRace.Sniper:  return (0x42ffd0,0xcfffff,0x04655a);
                case SimRace.Gatling: return (0xff5c26,0xffe18c,0x761b39);
                case SimRace.Cannon:  return (0xff398e,0xffd5eb,0x9e164f);
                case SimRace.Carbine: return (0xd1ff36,0xf5ffc4,0x3e6336);
                case SimRace.Lever:   return (0xffcb60,0xffefb1,0x7b3425);
                case SimRace.Plasma:  return (0x34eaff,0xc3fffa,0x273391);
                default:              return (Ivory,0xffffff,0x98b4cc);
            }
        }
        internal static Color Accent(int kind)=>Tint(Palette(kind).power);

        internal Mesh Model(int kind)
        {
            if(models.TryGetValue(kind,out var model))return model;
            Blaster(kind,1,Vector3.zero);
            // A striped orange nozzle reads as a toy from either side.
            var tip=Muzzle(kind);
            Tube(Vector3.zero,1,0xff791f,tip.x-.18f,tip.x,tip.y,tip.z,.165f);
            Tube(Vector3.zero,1,Ivory,tip.x-.12f,tip.x-.075f,tip.y,tip.z,.17f);
            // Add a bright paint hopper with a striped lid, leaving the
            // model's sights, side stripes and barrel profile visible.
            float x=kind==SimRace.Sniper?.24f:-.46f;
            Box(Navy,x,.47f,0,.17f,.55f,.17f);
            Tube(Vector3.zero,1,Palette(kind).power,x-.34f,x+.34f,.82f,0,.225f);
            Tube(Vector3.zero,1,Ivory,x-.32f,x-.23f,.82f,0,.24f);
            Tube(Vector3.zero,1,Gold,x+.29f,x+.39f,.82f,0,.247f);
            return models[kind]=Bake(SimRace.GunName(kind));
        }

        internal MeshFilter Marker(Transform parent,int kind) =>
            Part(parent,Model(kind),enamel).GetComponent<MeshFilter>();

        // A striped drum under a column of light, topped with the marker.
        internal Transform Stand(Transform parent,int kind,Material beam,out Transform marker,out GameObject light)
        {
            var palette=kind>0?Palette(kind):(power:0x16dcff,light:0xfff3b0,shade:0xff8c1a);
            if(!plinths.TryGetValue(kind,out var plinth))
            {
                Drum(palette.power,palette.shade);
                plinths[kind]=plinth=Bake("Pickup stand");
                Rays(palette.power);
                lights[kind]=Bake("Pickup light");
            }
            var root=Part(parent,plinth,enamel);
            light=Part(root,lights[kind],beam).gameObject;
            marker=kind>0?Part(root,Model(kind),enamel):null;
            if(marker)marker.localScale=Vector3.one*1.42f;
            return root;
        }

        // The column of light alone, for something that brings its own stand.
        internal GameObject Beam(Transform parent,int color,Material beam)
        {
            if(!lights.TryGetValue(-color,out var column))
            {
                Rays(color);
                lights[-color]=column=Bake("Pickup light");
            }
            return Part(parent,column,beam).gameObject;
        }

        public void Dispose()
        {
            foreach(var mesh in meshes)Object.Destroy(mesh);
            Object.Destroy(enamel);
        }

        public static Vector3 Muzzle(int kind) => kind==SimRace.Sniper ? V(1.64f,.10f,0) :
            kind==SimRace.Gatling ? V(1.44f,.27f,0) : kind==SimRace.RPG ? V(1.45f,.07f,0) :
            kind==SimRace.Cannon ? V(1.03f,.19f,0) : kind==SimRace.Carbine ? V(1.34f,.15f,0) :
            kind==SimRace.Lever ? V(1.72f,.212f,0) : kind==SimRace.Plasma ? V(1.34f,.14f,0) :
            V(kind==SimRace.SMG?.91f:kind==SimRace.Shotgun?1.18f:1.30f,.18f,0);

        void Blaster(int kind,float scale,Vector3 center)
        {
            var (power,light,shade)=Palette(kind);
            void Tile(int color,float x,float y,float z,float w,float h,float d,float angle=0)
            {
                var at=center+V(x,y,z)*scale;
                Box(color,at.x,at.y,at.z,w*scale,h*scale,d*scale,angle);
            }
            if(kind==SimRace.Gatling)
            {
                Cannon(center,scale);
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
                Tube(center,scale,shade,-.92f,-.14f,.14f,0,.365f);
                Tube(center,scale,Ink,-1.03f,-.88f,.14f,0,.32f);
                Tube(center,scale,power,-.87f,-.78f,.14f,0,.38f);
                Tube(center,scale,power,-.14f,.89f,.14f,0,.24f);
                for(int n=0;n<4;n++)
                {
                    float x=.01f+.215f*n;
                    Tube(center,scale,light,x,x+.08f,.14f,0,.266f);
                }
                foreach(int s in Both)
                {
                    Tile(Ivory,.31f,.14f+s*.329f,0,1.56f,.165f,.255f);
                    Tile(shade,.37f,.14f+s*.336f,0,.83f,.091f,.265f);
                }
                Tube(center,scale,shade,.81f,1.10f,.14f,0,.405f);
                Tube(center,scale,Ink,1.1f,1.24f,.14f,0,.354f);
                Tube(center,scale,power,1.24f,1.30f,.14f,0,.262f);
                Tube(center,scale,light,1.30f,1.34f,.14f,0,.187f);
                return;
            }
            if(kind==SimRace.Cannon)
            {
                // Squat drum, oversized muzzle ring and a rose enamel grip.
                Tile(Ink,-.2f,-.18f,0,.36f,.77f,.28f,-19);
                Tile(shade,-.24f,-.29f,0,.29f,.45f,.31f,-19);
                Tile(Gold,-.32f,-.52f,0,.39f,.105f,.33f,-19);
                Tile(Ink,-.12f,.18f,0,.66f,.39f,.34f);
                Tile(Gold,-.42f,.4f,0,.19f,.13f,.14f,-32);
                Tube(center,scale,Ink,-.08f,.38f,.16f,0,.355f);
                Tube(center,scale,power,-.04f,.34f,.16f,0,.37f);
                for(int j=0;j<6;j++)
                {
                    float a=(j+.5f)*Tau/6;
                    Tube(center,scale,shade,.01f,.29f,.16f+.345f*Mathf.Cos(a),.345f*Mathf.Sin(a),.053f);
                }
                Tile(Ink,.58f,.19f,0,.55f,.43f,.34f);
                Tile(Gold,.58f,.25f,0,.54f,.083f,.36f);
                Tile(light,.75f,.46f,0,.08f,.12f,.09f);
                Tube(center,scale,Steel,.79f,1.01f,.19f,0,.25f);
                Tube(center,scale,Gold,.89f,.98f,.19f,0,.269f);
                Tube(center,scale,Ink,1.01f,1.03f,.19f,0,.177f);
                return;
            }
            if(kind==SimRace.Carbine)
            {
                // Short stock with a swept mag and three luminous side bars.
                Tile(Ink,-.78f,.09f,0,.75f,.39f,.31f);
                Tile(shade,-.68f,-.22f,0,.26f,.53f,.23f,18);
                Tile(power,-.59f,-.46f,0,.32f,.097f,.28f,18);
                Tile(Steel,-1.14f,.04f,0,.12f,.57f,.32f);
                Tile(Ink,-.17f,-.23f,0,.235f,.52f,.24f,-19);
                Tile(shade,.084f,.09f,0,1.29f,.4f,.36f);
                Tile(power,.11f,.284f,0,1.29f,.105f,.38f);
                Tile(Ink,.55f,-.09f,0,.5f,.17f,.32f,12);
                for(int j=0;j<3;j++)
                    Tile(power,.11f+j*.18f,.055f,0,.097f,.212f,.41f,-21);
                Tile(Ink,-.14f,.37f,0,.47f,.102f,.22f);
                Tube(center,scale,Ink,-.27f,.004f,.54f,0,.15f);
                Tube(center,scale,light,-.28f,.015f,.54f,0,.099f);
                Tube(center,scale,Steel,.71f,1.14f,.15f,0,.106f);
                Tube(center,scale,Ink,1.05f,1.32f,.15f,0,.151f);
                Tube(center,scale,power,1.12f,1.18f,.15f,0,.162f);
                Tube(center,scale,Silver,1.32f,1.34f,.15f,0,.082f);
                return;
            }
            if(kind==SimRace.Sniper)
            {
                // Open stock, long ported muzzle brake and twin lens optic.
                Tile(Ink,-1.16f,.05f,0,.17f,.62f,.4f);
                Tile(shade,-.86f,.19f,0,.63f,.24f,.35f);
                Tile(power,-.86f,-.11f,0,.59f,.09f,.26f,21);
                Tile(Ink,-.35f,-.24f,0,.24f,.55f,.26f,-18);
                Tile(Steel,.04f,-.23f,0,.27f,.35f,.26f,7);
                Tile(Ink,-.13f,.11f,0,1.14f,.38f,.37f);
                Tile(shade,-.1f,.11f,0,.94f,.29f,.41f);
                Tile(power,-.1f,.15f,0,.96f,.08f,.43f);
                Tube(center,scale,Steel,.44f,1.39f,.10f,0,.078f);
                Tube(center,scale,Navy,1.16f,1.59f,.10f,0,.145f);
                Tube(center,scale,power,1.56f,1.62f,.10f,0,.164f);
                Tube(center,scale,Ink,1.62f,1.64f,.10f,0,.094f);
                for(int n=0;n<3;n++)Tile(Ink,1.24f+.114f*n,.1f,0,.06f,.13f,.305f,18);
                Tile(Navy,-.29f,.37f,0,.37f,.18f,.19f);
                Tube(center,scale,Steel,-.73f,.15f,.56f,0,.118f);
                foreach(int side in Both)
                {
                    float x=-.29f+.37f*side;
                    Tube(center,scale,Ink,x-.09f,x+.09f,.56f,0,.192f);
                    Tube(center,scale,power,x-.105f,x+.105f,.56f,0,.133f);
                    Tube(center,scale,Ivory,x-.109f,x+.109f,.59f,.04f,.047f);
                }
                return;
            }
            if(kind==SimRace.RPG)
            {
                // Oversized green arcade prop with a bright chevron.
                Tile(Ink,-.18f,.07f,0,1.97f,.55f,.52f);
                Tile(shade,-.2f,.09f,0,1.7f,.48f,.56f);
                Tile(power,-.23f,.17f,0,1.68f,.26f,.57f);
                Tile(Gold,-1.12f,.07f,0,.17f,.75f,.68f);
                Tile(Navy,-.36f,-.39f,0,.34f,.56f,.31f,-12);
                Tile(Gold,.74f,.07f,0,.17f,.69f,.61f);
                Tile(power,1.09f,.07f,0,.55f,.55f,.55f,45);
                foreach(int side in Both)
                    for(int j=-1;j<=1;j+=2)
                        Tile(Ivory,.13f,j*.09f+.07f,side*.3f,.29f,.10f,.04f,-j*42);
                return;
            }
            float reach=kind==SimRace.SMG?.65f:kind==SimRace.Shotgun?.92f:1.04f;
            float deep=kind==SimRace.Shotgun?.49f:.34f;
            Tile(Ink,-.41f,-.27f,0,.35f,.87f,.32f,-17);
            Tile(shade,-.41f,-.27f,0,.26f,.7f,.34f,-17);
            Tile(Gold,-.5f,-.57f,0,.34f,.11f,.35f,-17);
            Tile(Ink,(reach-.72f)*.5f,.18f,0,reach+.72f,deep+.12f,.39f);
            Tile(power,-.23f,.2f,0,.89f,deep+.16f,.44f);
            Tile(light,-.25f,.23f+deep*.5f,0,.75f,.08f,.46f);
            Tile(shade,-.21f,.1f-deep*.5f,0,.86f,.11f,.45f);
            // Recess the dark bore inside a beveled collar. Two distinct
            // barrels and a ribbed fore-end for the pump.
            for(int n=0;n<(kind==SimRace.Shotgun?2:1);n++)
            {
                float z=kind==SimRace.Shotgun?(n*2-1)*.145f:0;
                float r=kind==SimRace.Shotgun?.134f:.166f;
                Tube(center,scale,Navy,reach-.075f,reach+.24f,.18f,z,r);
                Tube(center,scale,Gold,reach+.1f,reach+.22f,.18f,z,r+.028f);
                Tube(center,scale,Ink,reach+.24f,reach+.26f,.18f,z,r*.65f);
            }
            Tile(Ink,reach-.09f,.49f,0,.084f,.155f,.09f);
            Tile(light,reach-.09f,.565f,0,.089f,.066f,.097f);
            if(kind==SimRace.SMG)Tile(Navy,.14f,-.21f,0,.25f,.47f,.27f,11);
            if(kind==SimRace.Shotgun)
            {
                Tile(Rust,.53f,-.12f,0,.51f,.19f,.47f);
                for(int n=0;n<4;n++)Tile(Gold,.35f+n*.12f,-.13f,0,.049f,.21f,.5f);
            }
            if(kind==SimRace.Rifle)
            {
                Tile(Ink,-.81f,.09f,0,.4f,.36f,.32f,12);
                Tile(power,-.94f,.08f,0,.16f,.48f,.37f);
                Tile(Navy,.09f,-.25f,0,.28f,.53f,.31f,18);
                Tile(power,.14f,.52f,0,.61f,.16f,.23f);
            }
            foreach(int side in Both)
            {
                Tile(Navy,-.27f,.19f,.23f*side,.55f,.23f,.035f);
                for(int j=0;j<=(kind==SimRace.SMG?1:kind==SimRace.Shotgun?2:3);j++)
                    Tile(Ivory,-.46f+.125f*j,.19f,.255f*side,.068f,.15f,.03f,-16);
                Tile(power,reach*.55f,.22f,.208f*side,reach*.54f,.085f,.045f);
            }
        }

        // Cylinders run down the local X axis. Keep faces flat like the karts.
        void Tube(Vector3 center,float scale,int tint,float a,float b,float y,float z,float r)
        {
            Vector3 near=center+V(a,y,z)*scale, far=center+V(b,y,z)*scale;
            Vector3 Edge(int i)=>V(0,Mathf.Cos(i*Tau/10),Mathf.Sin(i*Tau/10))*(r*scale);
            for(int n=0;n<10;n++)
            {
                Vector3 p=Edge(n),q=Edge(n+1);
                Face(tint,near+p,near+q,far+q,far+p);
                Face(tint,near,near+q,near+p);
                Face(tint,far,far+p,far+q);
            }
        }

        void Cannon(Vector3 center,float scale)
        {
            void Tile(int color,float x,float y,float w,float h,float d,float angle=0)
            {
                var at=center+V(x,y,0)*scale;
                Box(color,at.x,at.y,at.z,w*scale,h*scale,d*scale,angle);
            }
            var palette=Palette(SimRace.Gatling);
            int accent=palette.power;
            Tube(center,scale,Ink,-1.06f,.08f,0,0,.43f);
            Tube(center,scale,palette.shade,-.88f,-.21f,0,0,.46f);
            Tube(center,scale,accent,-.21f,-.10f,0,0,.47f);
            Tile(Ink,-.38f,-.42f,.27f,.62f,.29f,-16);
            Tile(Ink,-.51f,.6f,.64f,.12f,.16f);
            foreach(int side in Both)Tile(Steel,-.51f+side*.27f,.49f,.11f,.25f,.15f);
            for(int j=0;j<5;j++)
                Tile(j==0?Ivory:Gold,-.82f+.128f*j,0,.082f,.41f,.92f,17);
            for(int n=0;n<6;n++)
            {
                float y=Mathf.Cos(n*Tau/6)*.272f,z=Mathf.Sin(n*Tau/6)*.272f;
                Tube(center,scale,n%2==0?Steel:Silver,.07f,1.32f,y,z,.092f);
                Tube(center,scale,accent,1.3f,1.42f,y,z,.113f);
                Tube(center,scale,Ink,1.42f,1.44f,y,z,.076f);
            }
            foreach(float x in new[]{.18f,1.03f})
            {
                Tube(center,scale,Ink,x-.107f,x+.107f,0,0,.396f);
                Tube(center,scale,Gold,x-.037f,x+.037f,0,0,.408f);
            }
        }

        void LeverRifle(Vector3 center,float scale)
        {
            void Tile(int color,float x,float y,float w,float h,float d,float angle=0)
            {
                var at=center+V(x,y,0)*scale;
                Box(color,at.x,at.y,at.z,w*scale,h*scale,d*scale,angle);
            }
            // Walnut, brass and a slim pair of blued metal tubes.
            int wood=Palette(SimRace.Lever).shade, brass=Palette(SimRace.Lever).power;
            Tile(wood,-.85f,.025f,.97f,.35f,.24f,7);
            Tile(Ink,-1.34f,-.035f,.105f,.45f,.258f);
            Tile(brass,-1.235f,-.022f,.056f,.37f,.25f);
            Tile(Ochre,-.398f,.078f,.58f,.225f,.204f,11);
            Tile(brass,-.029f,.121f,.611f,.302f,.248f);
            Tile(wood,-.025f,.105f,.298f,.12f,.263f);
            Tile(Ink,-.248f,.285f,.13f,.119f,.121f,-23);
            Tube(center,scale,Ink,.22f,1.70f,.212f,0,.09f);
            Tube(center,scale,Steel,.26f,1.49f,.056f,0,.075f);
            Tile(wood,.71f,.068f,.872f,.211f,.26f);
            Tile(brass,1.091f,.113f,.067f,.325f,.28f);
            Tile(brass,1.51f,.151f,.062f,.307f,.2f);
            Tile(Red,1.54f,.327f,.077f,.098f,.058f);
            Tube(center,scale,Steel,1.64f,1.71f,.212f,0,.098f);
            Tube(center,scale,Ink,1.71f,1.72f,.212f,0,.065f);
        }

        void LeverLoop(Vector3 center,float scale)
        {
            // Hinge at the hand origin. The loop swings down and forward.
            for(int i=0;i<12;i++)
            {
                Vector3 At(int n)=>V(-.194f+.234f*Mathf.Cos(n*Tau/12),-.14f+.117f*Mathf.Sin(n*Tau/12),0);
                var a=At(i);var b=At(i+1);
                var p=center+(a+b)*(.5f*scale);
                Box(Gold,p.x,p.y,p.z,((a-b).magnitude+.011f)*scale,.052f*scale,.072f*scale,
                    Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
            }
        }

        void Rays(int power)
        {
            for(int i=0;i<24;i++)
            {
                float a=i*Tau/24,b=(i+1)*Tau/24;
                // Keep the light thin around the toy and bright above it.
                void Ring(float low,float high,byte bottom,byte top) =>
                    Face(power,Radial(a,1.07f)+V(0,low,0),Radial(b,1.07f)+V(0,low,0),
                        Radial(b,1.07f)+V(0,high,0),Radial(a,1.07f)+V(0,high,0),bottom,top);
                Ring(.36f,1,150,26);
                Ring(1,2.7f,26,26);
                Ring(2.7f,3.7f,26,128);
                Ring(3.7f,8.5f,128,0);
                // A soft pool of light on the grass.
                Face(power,Radial(a,1.4f)+V(0,.1f,0),Radial(b,1.4f)+V(0,.1f,0),
                    Radial(b,2.35f)+V(0,.1f,0),Radial(a,2.35f)+V(0,.1f,0),150,0);
            }
        }

        void Drum(int power,int shade)
        {
            const int n=16;
            for(int i=0;i<n;i++)
            {
                float a=i*Tau/n,b=(i+1)*Tau/n;
                // The skirt runs into the ground so a slope never shows a gap.
                Face(i%2==0?Ivory:power,Radial(a,1.43f)-V(0,.6f,0),Radial(b,1.43f)-V(0,.6f,0),
                    Radial(b,1.34f)+V(0,.22f,0),Radial(a,1.34f)+V(0,.22f,0));
                Face(Gold,Radial(a,1.34f)+V(0,.22f,0),Radial(b,1.34f)+V(0,.22f,0),
                    Radial(b,1.12f)+V(0,.34f,0),Radial(a,1.12f)+V(0,.34f,0));
                Face(power,Radial(a,1.12f)+V(0,.34f,0),Radial(b,1.12f)+V(0,.34f,0),
                    Radial(b,.74f)+V(0,.34f,0),Radial(a,.74f)+V(0,.34f,0));
                Face(shade,Radial(a,.74f)+V(0,.34f,0),Radial(b,.74f)+V(0,.34f,0),V(0,.34f,0));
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
            var paint=new Material(Resources.Load<Shader>("KartArt")){name=name,enableInstancing=true};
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
