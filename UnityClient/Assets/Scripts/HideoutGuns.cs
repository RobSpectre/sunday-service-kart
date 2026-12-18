using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class HideoutView
    {
        Mesh housing, rotor;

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

        public static Vector3 Muzzle(int kind) => kind==SimRace.Sniper ? V(1.64f,.10f,0) :
            kind==SimRace.Gatling ? V(1.44f,.27f,0) : kind==SimRace.RPG ? V(1.45f,.07f,0) :
            V(kind==0?.68f:kind==1?.91f:kind==2?1.18f:1.30f,.18f,0);
    }
}
