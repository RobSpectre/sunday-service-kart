using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class HideoutView
    {
        void PortalGun(Vector3 center,float scale)
        {
            void Shell(int color,float x,float y,float z,float w,float h,float d,float roll=0)
            {
                var p=center+V(x,y,z)*scale;
                Box(color,p.x,p.y,p.z,w*scale,h*scale,d*scale,roll);
            }
            int core=Power[SimRace.Portal], violet=Shade[SimRace.Portal];
            Shell(Navy,-.35f,-.33f,0,.25f,.71f,.21f,-19);
            Shell(core,-.42f,-.59f,0,.29f,.09f,.23f,-19);
            Tube(center,scale,Ink,-.94f,.18f,.11f,0,.36f);
            Tube(center,scale,core,-.99f,-.77f,.11f,0,.251f);
            Tube(center,scale,violet,-.79f,-.14f,.11f,0,.391f);
            for(int j=0;j<4;j++)
                Tube(center,scale,j==0?Mint:Silver,-.75f+.16f*j,-.68f+.16f*j,.11f,0,.413f);
            Tube(center,scale,Gold,.11f,.21f,.11f,0,.45f);
            // Open truss around a luminous spindle, with a narrow exit iris.
            Tube(center,scale,core,.22f,1.25f,.11f,0,.144f);
            for(int j=-2;j<=2;j++)
            {
                float x=.69f+.12f*j;
                Tube(center,scale,j==0?Ivory:Mint,x,x+.08f,.11f,0,.30f-.069f*Mathf.Abs(j));
            }
            foreach(int side in Both)
            {
                Shell(violet,.36f,.11f+side*.426f,0,.59f,.133f,.26f,side*12);
                Shell(Ivory,.87f,.11f+side*.427f,0,.61f,.116f,.23f,-side*9);
                Shell(core,.88f,.11f+side*.434f,0,.48f,.049f,.24f,-side*9);
            }
            Tube(center,scale,violet,1.11f,1.33f,.11f,0,.41f);
            Tube(center,scale,Ink,1.3f,1.43f,.11f,0,.339f);
            Tube(center,scale,core,1.43f,1.51f,.11f,0,.30f);
            Tube(center,scale,Mint,1.51f,1.53f,.11f,0,.169f);
        }

        void SpikeStrip(Vector3 center,float scale)
        {
            // The folded cassette uses the same steel teeth and hazard stripes
            // as the articulated road strip. A loop underneath is the grip.
            int paint=Power[SimRace.Spikes];
            void Rail(int color,float x,float y,float w,float h,float d,float angle=0)
            {
                var p=center+V(x,y,0)*scale;
                Box(color,p.x,p.y,p.z,w*scale,h*scale,d*scale,angle);
            }
            Rail(Navy,-.24f,-.339f,.72f,.129f,.18f);
            foreach(int side in Both)Rail(Ink,-.24f+side*.3f,-.19f,.129f,.35f,.18f);
            Rail(Ink,0,.096f,1.99f,.35f,.48f);
            Rail(paint,0,.12f,1.94f,.24f,.5f);
            for(int n=-3;n<=3;n++)
            {
                float x=n*.258f;
                Rail(Ink,x,.12f,.104f,.253f,.514f,-27);
                Rail(Steel,x,.31f,.203f,.091f,.28f);
                var root=center+V(x,.35f,0)*scale;
                var tip=root+V(.079f,.388f,0)*scale;
                for(int j=0;j<4;j++)
                    Face(j%2==0?Ivory:Silver,root+Radial(j*Tau/4,.10f*scale),
                        root+Radial((j+1)*Tau/4,.10f*scale),tip);
            }
            foreach(int side in Both)Rail(Gold,side, .09f,.115f,.47f,.53f);
        }
    }
}
