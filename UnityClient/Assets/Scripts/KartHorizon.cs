using System;
using UnityEngine;

namespace SundayServiceKart
{
    // Recognisable silhouettes painted over the generic hills and towers.
    // A pixel is about .09 degrees both ways. The random stream is separate,
    // so the clouds behind each course keep their places.
    static class KartHorizon
    {
        const int Width=4096,Height=256;

        internal static void Paint(Color32[] pixels,int course,Color32 pale,Color32 deep,Color32 light)
        {
            void Fill(int x,int y,int w,int h,Color32 c)
            {
                for(int j=Math.Max(0,y);j<Math.Min(Height,y+h);j++)
                    for(int i=x;i<x+w;i++)pixels[j*Width+(i&(Width-1))]=c;
            }
            void Taper(int x,int y,int bottom,int top,int h,Color32 c)
            {
                for(int j=0;j<h;j++)
                {
                    int half=Mathf.RoundToInt(Mathf.Lerp(bottom,top,j/(float)h));
                    Fill(x-half,y+j,2*half+1,1,c);
                }
            }
            void Dome(int x,int y,int r,int h,Color32 c)
            {
                for(int j=0;j<h;j++)
                {
                    int half=(int)(r*Mathf.Sqrt(1-(float)j*j/(h*h)));
                    Fill(x-half,y+j,2*half+1,1,c);
                }
            }
            void Disc(int x,int y,int r,Color32 c)
            {
                for(int j=-r;j<=r;j++){int half=(int)Mathf.Sqrt(r*r-j*j);Fill(x-half,y+j,2*half+1,1,c);}
            }
            void Line(int x0,int y0,int x1,int y1,Color32 c,int w=1)
            {
                int n=Math.Max(Math.Abs(x1-x0),Math.Abs(y1-y0));
                for(int j=0;j<=n;j++)Fill(x0+(x1-x0)*j/n,y0+(y1-y0)*j/n,w,w,c);
            }
            Color32 Mist(float t)=>Color32.Lerp(deep,pale,t);
            var rand=new System.Random(course*131+7);
            bool night=course==3||course==7||course==10||course==13||course==18||course==19;

            if(course==0||course==4||course==8)
            {
                // Bins, steeples, windpumps and shelter belts along the ridge.
                for(int x=60;x<Width;x+=rand.Next(140,270))
                {
                    int y=52+rand.Next(6);var c=Mist(.2f+.32f*(float)rand.NextDouble());
                    var side=Color32.Lerp(c,light,.24f);
                    switch(rand.Next(6))
                    {
                        case 0:
                            int bins=rand.Next(4,7);
                            for(int j=0;j<bins;j++){Fill(x+j*6,20,6,y,c);Fill(x+j*6,20,2,y,side);}
                            Fill(x+3,y+17,bins*6-8,5,c);Fill(x-6,20,7,y+13,c);Fill(x-6,20,2,y+13,side);break;
                        case 1:
                            Fill(x-7,20,14,y-10,c);Taper(x,y+10,9,0,8,c);Fill(x+8,20,6,y-4,c);Taper(x+11,y+16,3,0,18,c);break;
                        case 2:
                            Line(x-5,20,x-1,y+20,c);Line(x+5,20,x+1,y+20,c);
                            for(int j=0;j<8;j++){float a=j*Mathf.PI/4;Line(x,y+21,x+(int)(7*Mathf.Cos(a)),y+21+(int)(7*Mathf.Sin(a)),side,2);}break;
                        case 3:
                            Line(x-5,20,x-3,y+12,c,2);Line(x+5,20,x+3,y+12,c,2);Line(x,20,x,y+12,c);Disc(x,y+17,7,c);Fill(x-6,y+16,13,1,side);break;
                        case 4:
                            Fill(x-10,20,20,y-12,c);Taper(x,y+8,12,7,4,c);Taper(x,y+12,7,0,4,c);Fill(x+12,20,6,y-2,side);Dome(x+15,y+18,3,3,side);break;
                        default:
                            for(int j=0;j<13;j++)Dome(x+j*6-rand.Next(4),y-18,rand.Next(5,9),rand.Next(20,31),c);break;
                    }
                }
                return;
            }
            if(course==1||course==5||course==12)
            {
                // Needles, a natural arch and capped chimneys of red rock.
                for(int x=90;x<Width;x+=rand.Next(170,330))
                {
                    var c=Mist(.2f+.3f*(float)rand.NextDouble());var cap=Color32.Lerp(c,light,.42f);
                    int h=rand.Next(74,118);
                    switch(rand.Next(4))
                    {
                        case 0:
                            for(int j=0;j<3;j++){int t=h-j*17;Taper(x+j*17,0,9-j,5-j,t,c);Fill(x+j*17-7+j,t,14-2*j,4,cap);Fill(x+j*17-6,t/2,11,2,cap);}break;
                        case 1:
                            Taper(x,0,46,30,h-22,c);Fill(x-33,h-22,66,6,cap);Taper(x,h-16,27,24,14,c);Fill(x-25,h-2,50,4,cap);
                            for(int j=0;j<4;j++)Fill(x-40+j*3,h/5*(j+1),80-j*6,2,cap);break;
                        case 2:
                            Fill(x-38,0,18,h-20,c);Fill(x+20,0,20,h-20,c);
                            for(int j=0;j<30;j++){float t=j/29f-.5f;Fill(x-38+j*78/30,h-24+(int)(10*(1-4*t*t)),4,13,c);Fill(x-38+j*78/30,h-12+(int)(10*(1-4*t*t)),4,3,cap);}break;
                        default:
                            Taper(x,0,17,8,h-14,c);Fill(x-13,h-14,27,7,cap);Fill(x-9,h-7,18,4,c);break;
                    }
                }
                return;
            }
            void Tower(int x,int w,int h,Color32 c,Color32 side){Fill(x-w,0,2*w,h,c);Fill(x-w,0,w*2/3,h,side);}
            void Lights(int x,int w,int y,int h,Color32 c)
            {
                if(!night)return;
                for(int j=0;j<h;j+=5)for(int i=-w+2;i<w-2;i+=4)if(rand.Next(5)<3)Fill(x+i,y+j,2,2,c);
            }
            void Empire(int x)
            {
                var c=Mist(.1f);var s=Color32.Lerp(c,light,.25f);
                Tower(x,27,104,c,s);Tower(x,20,142,c,s);Tower(x,14,163,c,s);Tower(x,8,172,c,s);Taper(x,172,4,2,14,c);Fill(x,186,1,20,c);
                Lights(x,18,74,86,light);if(night)Fill(x-13,157,26,4,new Color32(255,120,190,255));
            }
            void Chrysler(int x)
            {
                var c=Mist(.2f);var s=Color32.Lerp(c,light,.3f);
                Tower(x,15,142,c,s);for(int j=0;j<5;j++)Dome(x,142+j*7,13-j*2,12,j%2==0?s:c);Taper(x,176,3,0,24,s);
                Lights(x,13,74,64,light);
            }
            void Freedom(int x)
            {
                var c=Mist(.15f);var s=Color32.Lerp(c,light,.35f);
                Fill(x-19,0,38,86,c);Taper(x,86,19,11,84,c);Taper(x-6,86,12,3,84,s);Fill(x-3,170,6,5,c);Fill(x,175,2,31,c);Lights(x,13,80,80,light);
            }
            void Span(int x)
            {
                var c=Mist(.05f);
                foreach(int s in new[]{-1,1})
                {
                    int p=x+s*90;Fill(p-7,0,4,146,c);Fill(p+4,0,4,146,c);Fill(p-7,142,15,6,c);Fill(p-7,112,15,4,c);
                    for(int j=0;j<=90;j++)
                    {
                        float t=j/90f;Fill(x+s*(90-j),92+(int)(50*(1-t)*(1-t)),1,2,c);
                        if(j%7==0)Fill(x+s*(90-j),88,1,4+(int)(50*(1-t)*(1-t)),c);
                        Fill(x+s*(90+j),92+(int)(50*(1-t)),1,2,c);if(j%7==0)Fill(x+s*(90+j),88,1,4+(int)(50*(1-t)),c);
                        if(night&&j%9==0)Fill(x+s*(90-j),93+(int)(50*(1-t)*(1-t)),2,2,light);
                    }
                }
                Fill(x-184,84,368,5,c);
            }
            if(course==3||course==9||course==10||course==11||course==14)
            {
                for(int k=0;k<3;k++)
                {
                    int x=k*1365+rand.Next(60);
                    Empire(x+260);Chrysler(x+420);Freedom(x+980);
                    if(course!=10)Span(x+700);
                }
                return;
            }
            if(course==18)
            {
                for(int k=0;k<3;k++)
                {
                    int x=k*1365+90;var hill=Mist(.55f);
                    for(int i=0;i<520;i+=2)Fill(x+i,0,2,96+(int)(34*Mathf.Sin(i*.0121f)+9*Mathf.Sin(i*.05f)),hill);
                    var c=Mist(.1f);var s=Color32.Lerp(c,light,.3f);
                    Fill(x+240,0,36,150,c);Taper(x+258,150,17,3,42,c);Fill(x+257,192,2,26,s);Fill(x+242,0,6,152,s);Fill(x+268,0,5,152,s);Lights(x+258,15,74,76,light);
                    Fill(x+720,0,30,126,c);Dome(x+735,126,15,32,c);Fill(x+722,0,6,132,s);Lights(x+735,13,74,60,light);
                    Fill(x+1010,0,22,132,c);Taper(x+1021,132,11,1,18,s);Lights(x+1021,10,74,56,light);
                }
                return;
            }
            if(course==19)
            {
                for(int k=0;k<2;k++)
                {
                    // Fuji over the west, then the two broadcast towers.
                    int x=k*2048+560;var far=Mist(.62f);var snow=Color32.Lerp(light,far,.35f);
                    for(int i=-270;i<=270;i++)
                    {
                        float t=Mathf.Abs(i)/270f;int h=(int)(100*Mathf.Pow(1-t,1.55f))+66;h=Math.Min(h,152);
                        Fill(x+i,0,1,h,far);int line=128+(int)(6*Mathf.Sin(i*.31f)+4*Mathf.Sin(i*.13f));if(h>line)Fill(x+i,line,1,h-line,snow);
                    }
                    var c=Mist(.2f);var s=Color32.Lerp(c,light,.5f);
                    x+=640;Taper(x,0,17,5,150,c);Fill(x-9,142,18,7,s);Fill(x-6,163,12,5,s);Taper(x,150,5,3,30,c);Fill(x,180,2,34,s);
                    x+=520;var red=Color32.Lerp(c,new Color32(255,96,60,255),.6f);
                    Taper(x,0,32,5,130,red);for(int j=0;j<130;j+=9)Fill(x-32+j/5,j,64-j*2/5,2,s);Fill(x-9,104,18,7,s);Fill(x-1,130,3,44,red);
                }
                return;
            }
            // Wichita, the river and Hutchinson share the prairie skyline.
            int floor=course==6?26:0;
            for(int k=0;k<3;k++)
            {
                int x=k*1365+150;var c=Mist(.1f);var s=Color32.Lerp(c,light,.3f);
                Fill(x-19,0,38,132+floor,c);for(int j=0;j<20;j++)Fill(x-19+j,132+floor+j,38-j,1,s);Fill(x-19,0,7,132+floor,s);Lights(x,16,74,66,light);
                x+=330;Fill(x-46,0,92,92+floor,c);Dome(x,92+floor,46,19,s);Fill(x,110+floor,2,13,c);
                x+=370;for(int j=0;j<9;j++){Fill(x+j*13,0,12,118+floor,c);Fill(x+j*13,0,4,118+floor,s);}Fill(x+10,118+floor,92,8,c);Fill(x-13,0,15,136+floor,c);
                if(night)Fill(x-6,140+floor,2,2,light);
                x+=350;Line(x-7,60,x-4,112+floor,c,2);Line(x+7,60,x+4,112+floor,c,2);Disc(x,122+floor,13,c);Fill(x-12,120+floor,24,3,s);
            }
        }
    }
}
