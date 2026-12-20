using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class HideoutView
    {
        Mesh housing, rotor;
        Mesh rifle, lever;

        // Cylinders run down the local X axis. Keep faces flat like the kart
        // models. The same dimensions are used on the sign and the prop.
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

        void Cannon(Vector3 center,float scale,bool frame,bool barrels)
        {
            void Tile(int color,float x,float y,float w,float h,float d,float angle=0)
            {
                var at=center+V(x,y,0)*scale;
                Box(color,at.x,at.y,at.z,w*scale,h*scale,d*scale,angle);
            }
            int accent=Power[SimRace.Gatling];
            if(frame)
            {
                Tube(center,scale,Ink,-1.06f,.08f,0,0,.43f);
                Tube(center,scale,Shade[SimRace.Gatling],-.88f,-.21f,0,0,.46f);
                Tube(center,scale,accent,-.21f,-.10f,0,0,.47f);
                Tile(Ink,-.38f,-.42f,.27f,.62f,.29f,-16);
                Tile(Ink,-.51f,.6f,.64f,.12f,.16f);
                foreach(int side in Both)Tile(Steel,-.51f+side*.27f,.49f,.11f,.25f,.15f);
                for(int j=0;j<5;j++)
                    Tile(j==0?Ivory:Gold,-.82f+.128f*j,0,.082f,.41f,.92f,17);
            }
            if(!barrels)return;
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

        Transform EquipGatling(Transform parent)
        {
            if(!housing)
            {
                Cannon(Vector3.zero,1,true,false);
                housing=Bake("Gatling housing");
                Cannon(Vector3.zero,1,false,true);
                rotor=Bake("Rotating barrel cluster");
            }
            var gun=Part(parent,housing,jewel);
            Part(gun,rotor,jewel);
            return gun;
        }

        void LeverRifle(Vector3 center,float scale)
        {
            void Tile(int color,float x,float y,float w,float h,float d,float angle=0)
            {
                var at=center+V(x,y,0)*scale;
                Box(color,at.x,at.y,at.z,w*scale,h*scale,d*scale,angle);
            }
            // Walnut, brass and a slim pair of blued metal tubes.
            int wood=Shade[SimRace.Lever], brass=Power[SimRace.Lever];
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

        Transform EquipLever(Transform parent)
        {
            if(!rifle)
            {
                LeverRifle(Vector3.zero,1);
                rifle=Bake(".30-06 rifle");
                LeverLoop(Vector3.zero,1);
                lever=Bake("Brass lever");
            }
            var gun=Part(parent,rifle,jewel);
            Part(gun,lever,jewel);
            return gun;
        }

        public static Vector3 Muzzle(int kind) => kind==SimRace.Sniper ? V(1.64f,.10f,0) :
            kind==SimRace.Gatling ? V(1.44f,.27f,0) : kind==SimRace.RPG ? V(1.45f,.07f,0) :
            kind==SimRace.Cannon ? V(1.03f,.19f,0) : kind==SimRace.Carbine ? V(1.34f,.15f,0) :
            kind==SimRace.Lever ? V(1.72f,.212f,0) : kind==SimRace.Plasma ? V(1.34f,.14f,0) :
            kind==SimRace.Portal ? V(1.53f,.11f,0) :
            kind==SimRace.SnapHook || kind==SimRace.Grapple ? V(.83f,.11f,0) :
            kind==SimRace.SmokeGrenade || kind==SimRace.Claymore || kind==SimRace.SpringPad ? Vector3.zero :
            V(kind==0?.68f:kind==1?.91f:kind==2?1.18f:1.30f,.18f,0);
    }
}
