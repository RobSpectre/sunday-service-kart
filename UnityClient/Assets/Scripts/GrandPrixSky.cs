using System;
using UnityEngine;

namespace SundayServiceKart
{
    // Distant country around the Grand Prix circuits, painted on the same band
    // as the city skylines. Column 0 looks west, a quarter turn north, then
    // east and south. Row 69 is eye level.
    public sealed partial class KartSky
    {
        static Texture2D CircuitHorizon(System.Random rand,int course) =>
            course==SimRace.Monaco ? Riviera(rand) : course==SimRace.Spa ? Ardennes(rand)
                : course==SimRace.Suzuka ? IseBay(rand) : null;

        static Texture2D Riviera(System.Random rand)
        {
            var pixels=new Color32[Width*Height];
            Color32 haze=RGB(0xcfe6f2);
            void Fill(int x,int y,int w,int h,Color32 color)
            {
                for(int j=Math.Max(0,y);j<Math.Min(Height,y+h);j++)
                    for(int i=x;i<x+w;i++)pixels[j*Width+(i&(Width-1))]=color;
            }
            // Bumps are (centre, half width, height) in columns and rows.
            float Rise(int x,(int x,int half,float high)[] bumps)
            {
                float top=0;
                foreach(var b in bumps)
                {
                    float u=Mathf.Repeat(x-b.x+Width/2,Width)-Width/2;
                    u=Mathf.Abs(u)/b.half;
                    if(u<1)top=Mathf.Max(top,b.high*(1-u*u)*(1-.35f*u));
                }
                return top;
            }
            void Ridge((int x,int half,float high)[] bumps,float rough,Color32 lit,Color32 shade)
            {
                for(int x=0;x<Width;x++)
                {
                    float a=x*2*Mathf.PI/Width,top=Rise(x,bumps);
                    if(top<=0)continue;
                    top*=1+rough*(.5f*Mathf.Sin(a*37)+.3f*Mathf.Sin(a*83+1)+.2f*Mathf.Sin(a*171));
                    float facet=.5f+.5f*Mathf.Sin(a*61+2*Mathf.Sin(a*23));
                    Color32 face=Color.Lerp(lit,shade,facet*.8f);
                    int height=(int)top;
                    for(int y=0;y<height;y++)
                        Fill(x,69+y,1,1,Color.Lerp(face,haze,.55f*(1-(float)y/Mathf.Max(1,height))));
                }
            }
            // Sea all round, hidden by the haze except over the harbour.
            Fill(0,0,Width,69,RGB(0x7fc4e2));
            Fill(0,66,Width,3,RGB(0xb4dcec));
            Ridge(new[]{(0,560,118f),(520,520,150f),(980,560,132f),(1420,420,84f),(3640,420,96f)},.12f,RGB(0xa9c5d6),RGB(0x8fb0c8));
            Ridge(new[]{(210,420,112f),(760,460,104f),(1230,360,78f),(3860,330,88f)},.16f,RGB(0x9dbc9f),RGB(0x7fa28d));
            // Tête de Chien: a flat brow over pale limestone cliffs.
            for(int x=3890;x<4330;x++)
            {
                float u=(x-3890)/440f,brow=u<.12f ? u/.12f : u>.72f ? (1-u)/.28f : 1;
                int top=(int)(128*Mathf.SmoothStep(0,1,brow)+5*Mathf.Sin(x*.09f)+4*Mathf.Sin(x*.031f));
                for(int y=0;y<top;y++)
                {
                    float v=(float)y/Mathf.Max(1,top);
                    bool cliff=v>.52f+.1f*Mathf.Sin(x*.043f) && v<.93f;
                    int strata=(y+(int)(4*Mathf.Sin(x*.05f)))/7%2;
                    Color32 rock=RGB(strata==0?0xdad3bf:0xc6bda9),scrub=RGB(x/9%3==0?0x88a886:0x7a9c7c);
                    if(cliff && x*7/11%13==0)rock=RGB(0xa9a08f);
                    Fill(x,69+y,1,1,Color.Lerp(cliff?rock:scrub,haze,.42f*(1-v)+.12f));
                }
            }
            // The town climbs from the water: pale fronts under clay roofs.
            Color32[] fronts={RGB(0xf3ead9),RGB(0xefd6ba),RGB(0xe9c3ab),RGB(0xf6f1e6),RGB(0xd9e3e6)};
            for(int row=0;row<8;row++)
            {
                float mist=.5f-.045f*row;
                for(int x=3560;x<Width+1650;)
                {
                    int w=rand.Next(9,20)+row,h=rand.Next(row%3==0?13:8,row%3==0?33:17);
                    float slope=Mathf.Clamp01(Mathf.Min(x-3560,Width+1650-x)/320f);
                    int y=69+(int)((62-row*8)*slope)+rand.Next(-3,4);
                    if(rand.NextDouble()<.8f)
                    {
                        Color32 face=Color.Lerp(fronts[rand.Next(fronts.Length)],haze,mist);
                        Fill(x,y-12,w,h+12,face);
                        Fill(x+w*3/4,y-12,w/4,h+12,Color.Lerp(face,RGB(0x8fa7ba),.28f));
                        if(h<18)Fill(x-1,y+h,w+2,3,Color.Lerp(RGB(0xcf7f5d),haze,mist));
                        for(int v=y+h-4;v>y-10;v-=5)
                            for(int u=2;u<w-2;u+=4)Fill(x+u,v,2,2,Color.Lerp(RGB(0x7f9fb6),haze,mist));
                    }
                    else Fill(x,y-8,w,14,Color.Lerp(RGB(0x5f9a63),haze,mist));
                    x+=w+rand.Next(0,5);
                }
            }
            // White sails out to sea.
            for(int i=0;i<34;i++)
            {
                int x=1780+rand.Next(1700),size=rand.Next(5,14);
                Color32 cloth=Color.Lerp(RGB(i%5==0?0xff8a6b:0xffffff),haze,.25f);
                for(int y=0;y<size;y++)Fill(x-(size-y)/3,68+y,(size-y)/3+(size-y)/2+1,1,cloth);
            }
            return Band("Riviera",pixels);
        }
    }
}
