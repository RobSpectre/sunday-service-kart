using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class HideoutView
    {
        Mesh sword, buckler, handle, flail;
        const int Jade=0x008585, Amber=0xff9b0f, Silk=0xb81e53, Pearl=0xfef6ff, Ash=0xab4c1e;

        // Gallery icons and handheld parts share the same beveled silhouettes.
        // The shield and second nunchuck have independent animation pivots.
        void MartialIcon(int kind, float scale, Vector3 center)
        {
            if(kind==SimRace.Sword)
                Shield(center+V(-.27f,.07f,-.26f)*scale,.9f*scale);
            if(kind==SimRace.Nunchucks)
            {
                Stick(center,scale,false);
                Stick(center+V(.28f,0,0)*scale,scale,true);
                return;
            }
            Blade(kind,center,scale);
        }

        Transform MartialGrip(int kind, Transform parent)
        {
            if(kind==SimRace.Sword)
            {
                if(!sword)
                {
                    Blade(kind,Vector3.zero,1); sword=Bake("Sun blade");
                    Shield(Vector3.zero,1); buckler=Bake("Sun shield");
                }
                var grip=Part(parent,sword,jewel);
                Part(grip,buckler,jewel);
                return grip;
            }
            if(!handle)
            {
                Stick(Vector3.zero,1,false); handle=Bake("Lacquer grip");
                Stick(Vector3.zero,1,true); flail=Bake("Linked baton");
            }
            var pair=Part(parent,handle,jewel);
            Part(pair,flail,jewel);
            return pair;
        }

        void Shield(Vector3 center,float scale)
        {
            const int facets=24;
            Vector3 Vertex(int n,float radius,float height)
            {
                float a=n*Tau/facets;
                return center+V(Mathf.Sin(a)*radius,Mathf.Cos(a)*radius,height)*scale;
            }
            // Raised sunburst boss with a hammered gold rim and enamel rays.
            for(int j=0;j<facets;j++)
            {
                void Band(int color,float inner,float low,float outer,float high)
                {
                    Face(color,Vertex(j,inner,low),Vertex(j+1,inner,low),
                        Vertex(j+1,outer,high),Vertex(j,outer,high));
                }
                Band(Ink,.72f,-.09f,.745f,.024f);
                Band(Gold,.745f,.024f,.693f,.079f);
                Band(Amber,.693f,.079f,.634f,.068f);
                Band(Navy,.634f,.068f,.573f,.095f);
                Band(j%2==0?Jade:0x16b5b7,.573f,.095f,.26f,.182f);
                Band(Gold,.26f,.182f,.206f,.21f);
                Face(j%2==0?Lemon:Gold,Vertex(j,.206f,.21f),Vertex(j+1,.206f,.21f),
                    Vertex(0,0,.31f));
                if(j%3==0)
                {
                    Face(Pearl,Vertex(j-1,.26f,.19f),Vertex(j+1,.26f,.19f),Vertex(j,.55f,.12f));
                    var p=Vertex(j,.67f,.082f);
                    Box(Pearl,p.x,p.y,p.z,.067f*scale,.067f*scale,.03f*scale,45);
                }
                Face(Navy,Vertex(j,.72f,-.089f),Vertex(j+1,.72f,-.089f),Vertex(0,0,.13f));
            }
        }
        const int Lemon=0xfff17a;

        void Blade(int kind,Vector3 center,float scale)
        {
            bool bo=kind==SimRace.Bo, curved=kind==SimRace.Katana;
            void Tile(int c,float x,float y,float w,float h,float d,float angle=0)
            {
                var at=center+V(x,y,0)*scale;
                Box(c,at.x,at.y,at.z,w*scale,h*scale,d*scale,angle);
            }
            if(bo)
            {
                // Dark-stained oak staff with amber caps and a braided grip.
                Tile(Ash,0,0,3.83f,.165f,.17f);
                Tile(Ochre,0,.056f,3.81f,.043f,.182f);
                foreach(int side in Both)
                {
                    Tile(Ink,side*1.73f,0,.415f,.22f,.22f);
                    Tile(Gold,side*1.895f,0,.13f,.244f,.244f);
                    for(int i=0;i<3;i++) Tile(Amber,side*(1.54f+i*.102f),0,.04f,.235f,.231f);
                    Tile(Rust,side*.58f,0,.71f,.214f,.217f);
                    for(int i=0;i<6;i++) Tile(i%2==0?Gold:Ivory,side*(.325f+i*.103f),0,.063f,.22f,.228f,18*side);
                }
                return;
            }

            Tile(Ink,-.665f,0,.84f,.202f,.204f);
            for(int i=0;i<8;i++)
                Tile(curved?Silk:Jade,-.997f+i*.098f,0,.074f,.216f,.22f,-23);
            Tile(Gold,-1.074f,0,.086f,.234f,.229f);
            Tile(Ink,-.267f,0,.131f,curved?.575f:.72f,.29f);
            Tile(Gold,-.211f,0,.076f,curved?.546f:.83f,.305f);
            if(curved)
            {
                Tile(Gold,-.123f,0,.16f,.22f,.18f);
                Tile(Silk,-1.143f,-.161f,.077f,.34f,.11f,-19);
                Tile(Silk,-1.23f,-.41f,.12f,.23f,.12f,-19);
            }
            else
            {
                Tile(Amber,-.276f,0,.413f,.413f,.314f,45);
                Tile(Mint,-.276f,0,.272f,.272f,.349f,45);
                foreach(int side in Both) Tile(Lemon,-.11f,.37f*side,.359f,.122f,.161f,side*26);
                Tile(Gold,-1.168f,0,.216f,.216f,.22f,45);
            }
            // A welded spine, fuller and bright honed edge. The katana's
            // upturn is continuous rather than a staircase of blade pieces.
            Vector3 Edge(int i,float offset,float depth)
            {
                float u=i/16f, h=curved?.104f:.173f;
                float taper=i==16?0:curved?1-u*.11f:1-u*.37f;
                float arc=curved?.32f*u*u:0;
                float tip=curved && i==16?.105f:0;
                return center+V(-.134f+u*(curved?2.25f:1.98f),arc+tip+offset*h*taper,depth*taper)*scale;
            }
            for(int j=0;j<16;j++)
            {
                foreach(int side in Both)
                {
                    Vector3 P(int i,float h,float z)=>Edge(i,h,z*side);
                    Face(curved?Silver:0x80ffff,P(j,-1,0),P(j+1,-1,0),P(j+1,-.61f,.038f),P(j,-.61f,.038f));
                    Face(Pearl,P(j,-.61f,.038f),P(j+1,-.61f,.038f),P(j+1,.14f,.066f),P(j,.14f,.066f));
                    Face(curved?0x5783af:Jade,P(j,.14f,.066f),P(j+1,.14f,.066f),P(j+1,.76f,.041f),P(j,.76f,.041f));
                    Face(curved?Ink:Mint,P(j,.76f,.041f),P(j+1,.76f,.041f),P(j+1,1,0),P(j,1,0));
                }
            }
        }

        void Stick(Vector3 center, float scale, bool loose)
        {
            void Tile(int c,float x,float y,float w,float h,float d)
            {
                var at=center+V(x,y,0)*scale;
                Box(c,at.x,at.y,at.z,w*scale,h*scale,d*scale);
            }
            float dir=loose?1:-1, origin=loose?.35f:.28f;
            Tile(Navy,dir*(origin+.48f),0,1.01f,.178f,.184f);
            Tile(0xa440fb,dir*(origin+.52f),0,.67f,.204f,.209f);
            for(int i=0;i<5;i++) Tile(i%2==0?0xff5fae:Gold,dir*(origin+.289f+i*.115f),0,.054f,.222f,.224f);
            foreach(int edge in Both)Tile(Gold,dir*(origin+.48f+edge*.43f),0,.124f,.226f,.226f);
            // Alternate planar and edge-on chain links about the hinge.
            for(int i=0;i<3;i++)
            {
                float x=dir*(.021f+.115f*i);
                foreach(int s in Both)
                {
                    Tile(Silver,x,i%2==0?.046f*s:0,.117f,.034f,i%2==0?.047f:.133f);
                    Tile(Ivory,x+.066f*s,0,.035f,.111f,.042f);
                }
            }
        }
    }
}
