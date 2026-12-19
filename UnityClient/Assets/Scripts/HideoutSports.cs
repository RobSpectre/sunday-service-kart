using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class HideoutView
    {
        // The stand, sign and handheld mesh share a local frame. Swing puts
        // the palm at x=-.64, with the striking end toward positive x.
        void SportModel(int kind,Vector3 center,float scale)
        {
            if(kind==SimRace.GolfClub) GolfIron(center,scale);
            else if(kind==SimRace.HockeyStick) RinkStick(center,scale);
            else WrappedBat(center,scale);
        }

        void GolfIron(Vector3 center,float scale)
        {
            int green=Power[SimRace.GolfClub], enamel=Shade[SimRace.GolfClub];
            Tube(center,scale,Ink,-1.17f,-.21f,0,0,.102f);
            Tube(center,scale,green,-1.22f,-1.13f,0,0,.125f);
            for(int i=0;i<6;i++)
            {
                float x=-1.05f+i*.133f;
                Tube(center,scale,i%3==0?green:enamel,x,x+.054f,0,0,.108f);
            }
            Tube(center,scale,green,-.26f,-.18f,0,0,.106f);
            Tube(center,scale,Silver,-.18f,1.13f,0,0,.057f);
            Tube(center,scale,enamel,.89f,1.05f,0,0,.073f);
            Tube(center,scale,Gold,.97f,1.01f,0,0,.079f);
            Tube(center,scale,Steel,1.05f,1.24f,0,0,.094f);

            // Beveled wedge with a grooved striking face and an inset badge
            // on the back. The toe flares away from the chrome shaft.
            var outline=new[] {
                V(1.21f,-.54f,0),V(1.33f,-.63f,0),V(1.54f,-.63f,0),
                V(1.63f,-.54f,0),V(1.64f,-.43f,0),V(1.47f,.04f,0),
                V(1.37f,.115f,0),V(1.22f,.115f,0),V(1.11f,.04f,0),V(1.11f,-.14f,0) };
            var hub=V(1.37f,-.26f,0);
            for(int i=0;i<outline.Length;i++)
            {
                Vector3 At(int j,float radius,float depth)=>
                    center+(Vector3.Lerp(hub,outline[j%outline.Length],radius)+V(0,0,depth))*scale;
                int next=i+1;
                Face(Steel,At(i,1,-.08f),At(next,1,-.08f),At(next,1,.08f),At(i,1,.08f));
                foreach(int side in Both)
                {
                    int a=side>0?i:next,b=side>0?next:i;
                    Face(Ivory,At(a,1,side*.08f),At(b,1,side*.08f),
                        At(b,.83f,side*.124f),At(a,.83f,side*.124f));
                    Face(side>0?Silver:enamel,At(a,.83f,side*.124f),At(b,.83f,side*.124f),At(a,0,side*.124f));
                }
            }
            void Inlay(int c,float x,float z,float w,float h,float roll)
            {
                var p=center+(hub+V(x,0,z))*scale;
                Box(c,p.x,p.y,p.z,w*scale,h*scale,.014f*scale,roll);
            }
            for(int i=-2;i<=2;i++)Inlay(Steel,.045f*i,.126f,.018f,.42f,14);
            Inlay(Gold,0,-.126f,.177f,.177f,45);
            Inlay(green,0,-.139f,.116f,.116f,45);
        }

        void RinkStick(Vector3 center,float scale)
        {
            int ice=Power[SimRace.HockeyStick], blue=Shade[SimRace.HockeyStick];
            void Rail(int c,float x,float w,float h,float d,float roll=0)
            {
                var p=center+V(x,0,0)*scale;
                Box(c,p.x,p.y,p.z,w*scale,h*scale,d*scale,roll);
            }
            Rail(Ink,-.08f,2.67f,.176f,.143f);
            Rail(blue,.22f,1.12f,.183f,.156f);
            Rail(ice,.22f,1.13f,.059f,.169f);
            Rail(Red,-1.4f,.132f,.25f,.207f);
            Rail(Ivory,-.86f,.96f,.193f,.16f);
            for(int i=0;i<8;i++)Rail(Silver,-1.27f+i*.116f,.037f,.202f,.17f,-18);
            for(int i=0;i<3;i++)Rail(i==2?Ivory:ice,.75f+i*.128f,.085f,.2f,.178f,-27);

            // Sweep the blade through the heel, curling the taped toe out
            // of the shaft's plane. Each tape wrap follows the bend.
            var a=center+V(1.09f,.088f,-.074f)*scale;
            var b=center+V(1.26f,.088f,-.074f)*scale;
            var c=a+V(0,0,.148f)*scale;
            var d=b+V(0,0,.148f)*scale;
            Face(Ink,a,c,d,b);
            void Course(int paint,float y,float left,float right,float curl,float half)
            {
                var l=center+V(left,y,curl-half)*scale;
                var r=center+V(right,y,curl-half)*scale;
                var u=l+V(0,0,2*half)*scale;
                var v=r+V(0,0,2*half)*scale;
                Face(paint,a,b,r,l); Face(paint,c,u,v,d);
                Face(paint,a,l,u,c); Face(paint,b,d,v,r);
                a=l;b=r;c=u;d=v;
            }
            Course(Ink,-.088f,1.09f,1.39f,0,.074f);
            Course(blue,-.22f,1.17f,1.49f,0,.068f);
            Course(ice,-.29f,1.21f,1.53f,.008f,.062f);
            Course(Ink,-.4f,1.28f,1.6f,.024f,.056f);
            Course(Ivory,-.51f,1.34f,1.66f,.044f,.063f);
            Course(Silver,-.54f,1.36f,1.68f,.05f,.063f);
            Course(Ivory,-.66f,1.42f,1.74f,.081f,.063f);
            Course(Silver,-.69f,1.43f,1.75f,.091f,.063f);
            Course(Ivory,-.78f,1.5f,1.78f,.132f,.061f);
            Course(Ink,-.86f,1.57f,1.75f,.174f,.054f);
            Course(Ink,-.89f,1.63f,1.7f,.187f,.049f);
            Face(Ink,a,b,d,c);
        }

        void WrappedBat(Vector3 center,float scale)
        {
            int red=Power[SimRace.WireBat], leather=Shade[SimRace.WireBat];
            Tube(center,scale,Ink,-1.21f,-1.09f,0,0,.177f);
            Tube(center,scale,red,-1.25f,-1.19f,0,0,.154f);
            Tube(center,scale,leather,-1.09f,-.24f,0,0,.11f);
            for(int i=0;i<7;i++)
            {
                float x=-1.04f+i*.116f;
                Tube(center,scale,red,x,x+.069f,0,0,.118f);
            }
            Tube(center,scale,Ink,-.29f,-.19f,0,0,.129f);
            // Turned maple barrel, with the grain running through the taper.
            for(int i=0;i<10;i++)
            {
                int wood=i%4==0?Ochre:i%2==0?0xffbf69:0xe99549;
                Vector3 Rim(int n,float x,float radius) =>
                    center+V(x,Mathf.Cos(n*Tau/10)*radius,Mathf.Sin(n*Tau/10)*radius)*scale;
                void Band(float x,float r,float y,float s) =>
                    Face(wood,Rim(i,x,r),Rim(i+1,x,r),Rim(i+1,y,s),Rim(i,y,s));
                Band(-.19f,.113f,.08f,.197f);
                Band(.08f,.197f,.23f,.238f);
                Band(.23f,.238f,1.32f,.238f);
                Band(1.32f,.238f,1.39f,.191f);
                Face(Ochre,Rim(i,1.39f,0),Rim(i,1.39f,.191f),Rim(i+1,1.39f,.191f));
            }
            // A continuous diamond-section coil with paired steel barbs.
            // Keep the coil and its points in the same mesh as the wood.
            const int steps=42;
            var axis=Vector3.right*scale;
            Vector3 RadialAt(int n)=>V(0,Mathf.Cos(n*Tau/12),Mathf.Sin(n*Tau/12))*scale;
            Vector3 Coil(int n)=>center+axis*(.23f+1.09f*n/steps)+RadialAt(n)*.243f;
            for(int i=0;i<steps;i++)
            {
                var start=Coil(i);var end=Coil(i+1);
                var normal=RadialAt(i);var next=RadialAt(i+1);
                foreach(int side in Both)
                {
                    var p=start+axis*(.037f*side);var q=end+axis*(.037f*side);
                    Face(side==1?Ivory:Steel,p,start+normal*.035f,end+next*.035f,q);
                    Face(Navy,q,end-normal*.035f,start-normal*.035f,p);
                }
                if(i%5!=0)continue;
                var tangent=V(0,-normal.z,normal.y);
                foreach(int side in Both)
                {
                    var tip=start+normal*.168f+(axis*.103f+tangent*.064f)*side;
                    var p=start+axis*(.054f*side);
                    var q=start-axis*(.021f*side);
                    var l=start+tangent*.05f;var r=start-tangent*.05f;
                    Face(Steel,p,l,tip); Face(Silver,l,q,tip);
                    Face(Ivory,q,r,tip); Face(Navy,r,p,tip);
                }
            }
        }
    }
}
