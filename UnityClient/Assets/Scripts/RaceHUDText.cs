using System;
using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceHUD
    {
        // Strings one view keeps from frame to frame.
        sealed class Captions
        {
            public string Finish;
            public Counter Shortcut;
        }

        // Cache the last rounded distance until the shortcut gets nearer.
        struct Counter
        {
            int number;
            string before, after, text;
            public string Show(int value, string prefix, string suffix = "")
            {
                if (text == null || value != number || prefix != before || suffix != after)
                {
                    number = value;
                    before = prefix;
                    after = suffix;
                    text = prefix + Number(value) + suffix;
                }
                return text;
            }
        }

        readonly Captions[] panes = new Captions[4];
        Captions captions;

        void BeginCaptions(int index)
        {
            if (panes[index] == null) panes[index] = new Captions();
            captions = panes[index];
        }

        static string[] Series(int length, Func<int, string> format)
        {
            var values = new string[length];
            for (int i = 0; i < length; i++) values[i] = format(i);
            return values;
        }

        // Repeated numeric labels share strings across every local view.
        static readonly string[] Numbers = Series(301, i => i.ToString());
        static string Number(int n) => (uint)n < Numbers.Length ? Numbers[n] : n.ToString();
        static readonly string[] Digits = Series(100, i => i.ToString("00"));
        static readonly string[] ClockSeconds = Series(60, i => ":" + Digits[i] + ".");
        static readonly string[] Players = { "P1", "P2", "P3", "P4" };
        readonly string[] driverNames = new string[SimRace.DriverCount];
        // Avoid a new IMGUI text layout for every clock, speed, color and
        // animated size. Reuse Unity's font atlas and generator, emitting
        // the outline and face from the same vertices in one pass.
        readonly TextGenerator glyphs = new TextGenerator(48);

        // Reuse layout across seats, frames, colours and outlines. The
        // vertex pool has a fixed limit even when clocks and distances
        // change constantly. Never retain UVs across a font atlas rebuild.
        readonly Dictionary<(Font font,int pixels,string text), (int start,int end,float width)> layouts =
            new Dictionary<(Font,int,string),(int,int,float)>(256);
        Vector4[] quads;
        int used,clockPixels;
        const string ClockCharacters="0123456789:.";
        readonly float[] advances=new float[ClockCharacters.Length];
        // Seven characters plus any extra minute digits fit in 12 slots.
        readonly Vector4[] clockQuads=new Vector4[12*4];

        void ClearLayouts(Font font)
        {
            layouts.Clear();
            // Or it would hand back its last label with the old positions.
            glyphs.Invalidate();
            used=0;
            if(font)rebuilds++;
        }

        bool LayoutGlyphs(Font font,int pixels,string text,out (int start,int end,float width) run)
        {
            var key=(font,pixels,text);
            bool digits=text==ClockCharacters;
            if(layouts.TryGetValue(key,out run))
            {
                if(!digits || pixels==clockPixels)return true;
                // A resize can return to an earlier raster size. Its UVs
                // may be cached, but the advances belong to the latest size.
                layouts.Remove(key);
            }
            var settings = new TextGenerationSettings {
                font=font, fontSize=pixels, color=Color.white, scaleFactor=1, lineSpacing=1,
                textAnchor=TextAnchor.MiddleCenter, pivot=new Vector2(.5f,.5f), updateBounds=true,
                horizontalOverflow=HorizontalWrapMode.Overflow, verticalOverflow=VerticalWrapMode.Overflow
            };
            if(!glyphs.Populate(text,settings))return false;
            var vertices=glyphs.verts;
            if(vertices.Count==0)return false;
            var metrics=digits?glyphs.characters:null;
            if(digits && (metrics.Count<advances.Length || vertices.Count<4*advances.Length))return false;
            if(digits)clockPixels=pixels;
            if(quads==null)
            {
                quads=new Vector4[8192];
                Font.textureRebuilt+=ClearLayouts;
            }
            if(vertices.Count>quads.Length)return false;
            if(used+vertices.Count>quads.Length || layouts.Count>=256)ClearLayouts(null);
            int start=used;
            for(int i=0;i<vertices.Count;i++)
            {
                var v=vertices[i];
                var x=v.position.x;
                if(digits && i/4<advances.Length)
                {
                    var ch=metrics[i/4];
                    x-=ch.cursorPos.x;
                    advances[i/4]=ch.charWidth;
                }
                quads[used++]=new Vector4(x,v.position.y,v.uv0.x,v.uv0.y);
            }
            run=(start,used,glyphs.rectExtents.width);
            layouts.Add(key,run);
            return true;
        }

        // The solo timer changes every physics tick. Assemble its digits
        // directly so one-off timestamps never evict the rest of the HUD.
        void DrawClock(float seconds,float x,float y,float size)
        {
            int n=Mathf.Max(0,Mathf.RoundToInt(seconds*100));
            Write(race,ClockCharacters,x,y,size,White,0,clock:n);
        }

        int ClockLayout(int n,int start,out float width)
        {
            int cursor=clockQuads.Length;
            width=0;
            // Build right to left, keeping the proportional digit advances.
            for(int place=0;place<7 || n>0;place++)
            {
                int digit;
                if(place==2)digit=11; // decimal point
                else if(place==5)digit=10; // colon
                else
                {
                    int radix=place==4?6:10;
                    digit=n%radix;
                    n/=radix;
                }
                width+=advances[digit];
                cursor-=4;
                for(int i=0;i<4;i++)
                {
                    var v=quads[start+digit*4+i];
                    v.x-=width;
                    clockQuads[cursor+i]=v;
                }
            }
            return cursor;
        }

        // Text at rest is drawn close to its real size, so it stays sharp.
        // Anything growing or turning makes do with a handful of sizes.
        static int Raster(float height,bool coarse)
        {
            if(coarse)return height <= 16 ? 16 : height <= 24 ? 24 : height <= 36 ? 36 :
                height <= 52 ? 52 : height <= 80 ? 80 : height <= 112 ? 112 : 160;
            int step=height<=40?2:height<=80?4:height<=160?8:16;
            return Mathf.Clamp(Mathf.CeilToInt(height/step)*step,10,256);
        }

        // Preparing a font's material costs more than drawing its letters.
        // Labels wait here until something has to cover them, then each
        // font goes out in one draw.
        struct Line
        {
            public GUIStyle Style;
            public string Text;
            public float X, Y, Size, Outline, Width;
            public Color Color;
            public Matrix4x4 Matrix;
            public int Clock;
        }
        struct Corner
        {
            public Vector2 At, Cut;
        }
        // Runs of corners in one colour, so the colour is only sent once.
        struct Run
        {
            public Color Color;
            public int End;
        }
        Corner[] corners=new Corner[4096];
        Run[] runs=new Run[256];
        Line[] lines=new Line[96];
        int waiting,cornerCount,runCount,rebuilds;

        void Write(GUIStyle style,string text,float x,float y,float size,Color color,float outline,float width=0,int clock=-1)
        {
            if(waiting==lines.Length)Array.Resize(ref lines,waiting*2);
            lines[waiting++]=new Line { Style=style,Text=text,X=x,Y=y,Size=size,Color=color,
                Outline=outline,Width=width,Matrix=GUI.matrix,Clock=clock };
        }

        void Flush()
        {
            if(waiting==0)return;
            int count=waiting;
            waiting=0;
            for(int f=0;f<3;f++)
            {
                var style=f==0?race:f==1?condensed:block;
                // A letter the font hasn't drawn yet can move all the others.
                // Start over, or the earlier labels show the wrong ones.
                for(int attempt=0;attempt<3;attempt++)
                {
                    int before=rebuilds;
                    cornerCount=runCount=0;
                    for(int i=0;i<count;i++)
                        if(lines[i].Style==style)Emit(ref lines[i]);
                    if(before==rebuilds)break;
                }
                Print(style);
            }
            for(int i=0;i<count;i++)lines[i].Text=null;
        }

        void Print(GUIStyle style)
        {
            if(cornerCount==0)return;
            var ink=style.font.material;
            if(!ink)return;
            if(!ink.SetPass(0))return;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            GL.Begin(GL.QUADS);
            for(int i=0,n=0;n<runCount;n++)
            {
                GL.Color(runs[n].Color);
                for(;i<runs[n].End;i++)
                {
                    ref var corner=ref corners[i];
                    GL.TexCoord2(corner.Cut.x,corner.Cut.y);
                    GL.Vertex3(corner.At.x,corner.At.y,0);
                }
            }
            GL.End();
            GL.PopMatrix();
        }

        void Emit(ref Line line)
        {
            var transform=line.Matrix;
            float height=line.Size*new Vector2(transform.m01,transform.m11).magnitude;
            int pixels=Raster(height,RaceGraphics.Fast || transform.m01!=0 || transform.m11!=Screen.height/900f);
            if(!LayoutGlyphs(line.Style.font,pixels,line.Text,out var run))return;
            float scale=line.Size/pixels,x=line.X;
            if(line.Width>0 && run.width*scale>line.Width)scale=line.Width/run.width;
            var vertices=quads;
            if(line.Clock>=0)
            {
                vertices=clockQuads;
                run.start=ClockLayout(line.Clock,run.start,out var advance);
                run.end=vertices.Length;
                x+=advance*scale*.5f;
            }
            float outline=line.Outline;
            int first=outline>0?0:4;
            if(cornerCount+(run.end-run.start)*(5-first)>corners.Length)Array.Resize(ref corners,corners.Length*2);
            if(runCount+2>runs.Length)Array.Resize(ref runs,runs.Length*2);
            var rim=Ink;
            rim.a=line.Color.a;
            for(int pass=first;pass<=4;pass++)
            {
                float left=pass==4?x:x+(pass%2==0?-outline:outline);
                float top=pass==4?line.Y:line.Y+(pass<2?-.72f:1.24f)*outline;
                for(int i=run.start;i<run.end;i++)
                {
                    var v=vertices[i];
                    float px=left+v.x*scale,py=top-v.y*scale;
                    ref var corner=ref corners[cornerCount++];
                    corner.At=new Vector2(transform.m00*px+transform.m01*py+transform.m03,transform.m10*px+transform.m11*py+transform.m13);
                    corner.Cut=new Vector2(v.z,v.w);
                }
                if(pass>=3)runs[runCount++]=new Run{Color=pass==4?line.Color:rim,End=cornerCount};
            }
        }

        void Label(GUIStyle style, string text, float x, float y, float size, Color color, float outline = 0, float width = 0)
        {
            if(!string.IsNullOrEmpty(text))Write(style,text,x,y,size,color,outline,width);
        }
    }
}
