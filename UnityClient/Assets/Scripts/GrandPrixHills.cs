using System;
using UnityEngine;

namespace SundayServiceKart
{
    // Wooded horizons for the forest and garden circuits, on the same band and
    // with the same bearings as the Riviera: west, north, east, then south.
    public sealed partial class KartSky
    {
        sealed class Hills
        {
            public readonly Color32[] Pixels=new Color32[Width*Height];
            readonly System.Random rand;
            readonly Color32 haze;
            public Hills(System.Random rand,int haze){this.rand=rand;this.haze=RGB(haze);}

            public void Fill(int x,int y,int w,int h,Color32 color)
            {
                for(int j=Math.Max(0,y);j<Math.Min(Height,y+h);j++)
                    for(int i=x;i<x+w;i++)Pixels[j*Width+(i&(Width-1))]=color;
            }
            // Whole waves only, so the ridge meets itself behind the player.
            public static float Swell(int x,float seed)
            {
                float a=x*2*Mathf.PI/Width;
                return .5f+.22f*Mathf.Sin(3*a+seed)+.15f*Mathf.Sin(7*a+seed*2.3f)+.09f*Mathf.Sin(13*a+seed*4.1f)+.04f*Mathf.Sin(29*a+seed);
            }
            // Mist gathers in the valley at the foot of every ridge.
            public void Ridge(Func<int,float> top,int color,float mist)
            {
                Color32 face=RGB(color);
                for(int x=0;x<Width;x++)
                {
                    int h=(int)top(x);
                    for(int y=0;y<h;y++)
                    {
                        float v=(float)y/h;
                        Fill(x,69+y,1,1,Color.Lerp(face,haze,mist*(1-v)*(1-v)+.06f));
                    }
                }
            }
            // Pointed firs, or round crowns, stand along the crest.
            public void Trees(Func<int,float> top,int color,int size,float conifers)
            {
                Color32 near=RGB(color),lit=Color.Lerp(near,RGB(0xe9f2b8),.16f);
                for(int x=0;x<Width;)
                {
                    int w=rand.Next(size,size*2),y=69+(int)top(x);
                    bool fir=rand.NextDouble()<conifers;
                    int h=fir?w*3/2+rand.Next(size):w*2/3;
                    if(top(x)>4)for(int i=0;i<w;i++)
                    {
                        float u=Mathf.Abs(2f*i/w-1);
                        int rise=(int)(h*(fir?1-u:Mathf.Sqrt(1-u*u)));
                        Fill(x+i,y-4,1,rise+4,i<w/2?lit:near);
                    }
                    x+=Math.Max(3,w*2/3);
                }
            }
        }

        static Texture2D Ardennes(System.Random rand)
        {
            var land=new Hills(rand,0xdfe9ea);
            land.Fill(0,0,Width,69,RGB(0x5d8768));
            (float seed,int foot,int lift,int color,int size,float mist)[] ridges={
                (1.1f,34,62,0xb4cbcd,0,.75f),(2.7f,24,56,0x92b3ae,5,.7f),(4.4f,14,48,0x6d9886,7,.62f),(5.9f,4,40,0x4b7c62,9,.45f)};
            foreach(var (seed,foot,lift,color,size,mist) in ridges)
            {
                float Top(int x)=>foot+lift*Hills.Swell(x,seed);
                land.Ridge(Top,color,mist);
                if(size>0)land.Trees(Top,color,size,.86f);
            }
            return Band("Ardennes",land.Pixels);
        }

        // Blue mountains inland, wooded hills north and south, and the open
        // bay to the east with a faint far shore.
        static Texture2D IseBay(System.Random rand)
        {
            var land=new Hills(rand,0xd6ecf8);
            land.Fill(0,0,Width,69,RGB(0x7fb573));
            float Inland(int x)=>.5f+.5f*Mathf.Cos(x*2*Mathf.PI/Width);
            float Bay(int x)=>1-Mathf.SmoothStep(0,1,(640-Mathf.Abs(x-2048))/240f);
            for(int x=1500;x<2600;x++)
            {
                float open=1-Bay(x);
                if(open>.02f)land.Fill(x,69-(int)(34*open),1,(int)(34*open),Color.Lerp(RGB(0x5aa9d6),RGB(0xb9def0),.35f));
            }
            float Peaks(int x)
            {
                float a=x*2*Mathf.PI/Width;
                float crag=Mathf.Abs(Mathf.Sin(9*a+.7f))*.45f+Mathf.Abs(Mathf.Sin(23*a))*.2f+Mathf.Abs(Mathf.Sin(41*a+1))*.09f;
                return 8+(26+84*Inland(x))*(.42f+crag);
            }
            land.Ridge(Peaks,0xa3c3dc,.7f);
            float Foothills(int x)=>(6+62*Hills.Swell(x,3.3f)*(.35f+.65f*Inland(x)))*(.12f+.88f*Bay(x));
            land.Ridge(Foothills,0x86b1bb,.6f);
            land.Trees(Foothills,0x86b1bb,6,.25f);
            float Woods(int x)=>(6+40*Hills.Swell(x,1.9f))*Bay(x);
            land.Ridge(Woods,0x6fa77a,.4f);
            land.Trees(Woods,0x6fa77a,9,.2f);
            // Blossom shows as pale pink drifts among the nearer woods.
            for(int i=0;i<150;i++)
            {
                int x=rand.Next(Width),r=rand.Next(5,12);
                if(Bay(x)<.9f)continue;
                int y=69+(int)(Woods(x)*(.25f+.6f*(float)rand.NextDouble()));
                Color32 petal=RGB(i%3==0?0xf5c9d8:0xeab0c6);
                for(int u=-r;u<=r;u++)
                {
                    int h=(int)(r*.6f*Mathf.Sqrt(1-(float)u*u/(r*r)));
                    land.Fill(x+u,y-h/2,1,h+1,petal);
                }
            }
            for(int i=0;i<16;i++)
            {
                int x=1700+rand.Next(700),size=rand.Next(5,12);
                for(int y=0;y<size;y++)land.Fill(x,62+y,(size-y)*2/3+1,1,RGB(i%4==0?0xffb4a2:0xffffff));
            }
            return Band("Ise Bay",land.Pixels);
        }
    }
}
