using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class HideoutView
    {
        // The cable starts at the socket. Bake the detachable head separately
        // so the one on the hand can disappear while the line is out.
        readonly Mesh[] winches=new Mesh[2], hooks=new Mesh[2];
        public Transform HookTip(int kind,Transform parent)
        {
            int index=kind==SimRace.SnapHook?0:1;
            if(!hooks[index])
            {
                HookModel(kind,Vector3.zero,1);
                hooks[index]=Bake(SimRace.FindNames[kind]+" head");
            }
            return Part(parent,hooks[index],jewel);
        }

        Transform EquipHook(int kind,Transform parent)
        {
            int index=kind==SimRace.SnapHook?0:1;
            if(!winches[index])
            {
                Winch(kind,Vector3.zero,1);
                winches[index]=Bake(SimRace.FindNames[kind]+" reel");
            }
            var winch=Part(parent,winches[index],jewel);
            HookTip(kind,winch).localPosition=Muzzle(kind);
            return winch;
        }

        // Flat-sided cable, tubing and spools along an arbitrary local axis.
        void Rod(int color,Vector3 start,Vector3 end,float radius,int sides=6)
        {
            var axis=(end-start).normalized;
            var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized*radius;
            var v=Vector3.Cross(axis,u);
            var a=u;
            for(int i=1;i<=sides;i++)
            {
                float angle=i*Tau/sides;
                var b=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
                Face(color,start+a,start+b,end+b,end+a);
                Face(color,start,start+b,start+a);
                Face(color,end,end+a,end+b);
                a=b;
            }
        }

        void Winch(int kind,Vector3 center,float scale)
        {
            Vector3 P(float x,float y,float z=0)=>center+V(x,y,z)*scale;
            int paint=Power[kind], trim=Shade[kind];
            Tube(center,scale,Navy,-.86f,.79f,.11f,0,.223f);
            Tube(center,scale,trim,-.74f,.18f,.11f,0,.303f);
            Tube(center,scale,paint,.18f,.59f,.11f,0,.26f);
            Tube(center,scale,Steel,.61f,.83f,.11f,0,.29f);
            Tube(center,scale,Ink,.81f,.84f,.11f,0,.178f);
            Rod(Ink,P(-.22f,0),P(-.39f,-.62f),.176f*scale);
            Rod(paint,P(-.39f,-.62f),P(-.42f,-.72f),.19f*scale);
            // Crosswise drum with bright flanges, winding handle and sights.
            Rod(Navy,P(-.45f,.16f,-.35f),P(-.45f,.16f,.35f),.37f*scale,12);
            foreach(int sign in Both)
            {
                float z=.35f*sign;
                Rod(paint,P(-.45f,.16f,z),P(-.45f,.16f,z*1.2f),.41f*scale,12);
                Rod(trim,P(-.45f,.16f,z*1.2f),P(-.45f,.16f,z*1.3f),.313f*scale,12);
                Rod(Ivory,P(-.45f,.16f,z*1.3f),P(-.45f,.16f,z*1.38f),.117f*scale);
            }
            Rod(Silver,P(-.45f,.16f,.48f),P(-.65f,.34f,.48f),.047f*scale);
            Rod(Ink,P(-.65f,.34f,.45f),P(-.65f,.34f,.63f),.082f*scale);
            Rod(paint,P(.14f,.34f),P(.14f,.53f),.075f*scale);
        }

        void HookModel(int kind,Vector3 center,float scale)
        {
            int paint=Power[kind];
            Tube(center,scale,paint,0,.26f,0,0,.133f);
            Tube(center,scale,Ink,.09f,.174f,0,0,.142f);
            if(kind==SimRace.SnapHook)
            {
                // A single hooked orange claw with a brass spring gate.
                Vector3 Arc(int i)
                {
                    float a=i*.48f;
                    return center+V(.26f+.305f*Mathf.Sin(a),.305f*(1-Mathf.Cos(a)),0)*scale;
                }
                for(int i=0;i<8;i++)Rod(i>=6?Ivory:paint,Arc(i),Arc(i+1),.094f*scale);
                Rod(Gold,center+V(.118f,0,0)*scale,Arc(8),.04f*scale);
                return;
            }
            // Three flukes point back along the cable.
            for(int i=0;i<3;i++)
            {
                var outwards=Radial(i*Tau/3,.49f);
                var elbow=center+(V(.37f,0,0)+outwards*.72f)*scale;
                var claw=center+(V(.03f,0,0)+outwards)*scale;
                Rod(paint,center+V(.19f,0,0)*scale,elbow,.106f*scale);
                Rod(Silver,elbow,claw,.087f*scale);
                Rod(paint,claw,claw-V(.15f,0,0)*scale,.11f*scale);
            }
        }

        void Canister(Vector3 center,float scale)
        {
            int powder=Power[SimRace.SmokeGrenade], purple=Shade[SimRace.SmokeGrenade];
            Vector3 P(float x,float y)=>center+V(x,y,0)*scale;
            void Band(int color,float bottom,float top,float radius)=>
                Rod(color,P(0,bottom),P(0,top),radius*scale,12);
            Band(Ink,-.56f,-.42f,.38f);
            Band(purple,-.42f,.37f,.362f);
            Band(powder,-.23f,.16f,.369f);
            Band(Silver,.37f,.48f,.392f);
            Band(Navy,.48f,.67f,.207f);
            // Folding lever, pull ring and twin white vapor trails.
            Rod(Gold,P(-.21f,.68f),P(.35f,.68f),.075f*scale);
            Rod(Gold,P(.35f,.68f),P(.508f,.02f),.075f*scale);
            for(int i=0;i<10;i++)
            {
                Vector3 RingAt(int n)=>P(-.348f+.17f*Mathf.Cos(n*Tau/10),.68f+.17f*Mathf.Sin(n*Tau/10));
                Rod(Ivory,RingAt(i),RingAt(i+1),.04f*scale,4);
            }
            foreach(int side in Both)
                foreach(int stripe in Both)
                {
                    var p=P(.093f*stripe,-.035f);
                    Box(Ivory,p.x,p.y,p.z+.36f*side*scale,.071f*scale,.31f*scale,.035f*scale,-20);
                }
        }

        void Claymore(Vector3 center,float scale)
        {
            int red=Power[SimRace.Claymore];
            void Plate(int color,float x,float y,float z,float w,float h,float d,float yaw=0)
            {
                var p=center+V(x,y,z)*scale;
                Box(color,p.x,p.y,p.z,w*scale,h*scale,d*scale,0,yaw);
            }
            // A bowed face with warning lamps. Positive Z faces the cone.
            Plate(Ink,0,.045f,0,.91f,.71f,.29f);
            Plate(red,0,.11f,0,.914f,.37f,.31f);
            Plate(Ink,0,.144f,.165f,.515f,.174f,.086f);
            Plate(Gold,0,.144f,.22f,.38f,.087f,.032f);
            foreach(int s in Both)
            {
                Plate(Navy,s*.653f,.045f,-.059f,.48f,.67f,.285f,s*15);
                Plate(red,s*.653f,.11f,-.059f,.48f,.37f,.307f,s*15);
                Plate(Silver,s*.35f,.433f,0,.114f,.097f,.18f);
                foreach(int z in Both)
                {
                    Rod(Steel,center+V(s*.42f,-.225f,0)*scale,
                        center+V(s*.571f,-.63f,z*.218f)*scale,.068f*scale);
                    var p=center+V(s*.145f,.04f,z*.179f)*scale;
                    if(z<0)Box(Gold,p.x,p.y,p.z,.089f*scale,.413f*scale,.048f*scale,-27);
                }
            }
        }

        void SpringPad(Vector3 center,float scale)
        {
            int yellow=Power[SimRace.SpringPad], rose=Shade[SimRace.SpringPad];
            void Disc(int color,float y,float h,float radius)=>
                Rod(color,center+V(0,y,0)*scale,center+V(0,y+h,0)*scale,radius*scale,16);
            Disc(Ink,-.47f,.104f,.78f);
            Disc(rose,-.366f,.082f,.75f);
            // Exposed helical spring between the two disks.
            Vector3 Coil(int i)=>center+(Radial(i*Tau/12,.479f)+V(0,-.292f+i*.0205f,0))*scale;
            for(int i=0;i<26;i++)Rod(i%12<6?Silver:Ivory,Coil(i),Coil(i+1),.074f*scale,4);
            Disc(rose,.212f,.113f,.786f);
            Disc(yellow,.325f,.115f,.8f);
            Disc(Ink,.44f,.021f,.63f);
            foreach(int s in Both)
                for(int j=0;j<2;j++)
                {
                    var p=center+V(.197f*s,.471f,j*.36f-.18f)*scale;
                    Box(j==0?Ivory:yellow,p.x,p.y,p.z,.523f*scale,.024f*scale,.149f*scale,0,s*34);
                }
        }
    }
}
