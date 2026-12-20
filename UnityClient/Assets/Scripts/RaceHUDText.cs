using System;
using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceHUD
    {
        // Changing GUIContent.text also creates a whitespace-padded copy in
        // Unity. Reuse one object per visible line, with independent cursors
        // so one player's item or callout never shifts another player's labels.
        sealed class Captions
        {
            readonly List<GUIContent> lines = new List<GUIContent>(32);
            public int Cursor;
            public string Finish;
            public Counter Cash, Reverse, Active, Reserve, Trick, Chain, Donut, Angle;
            public Counter Target, Pickup, Needle, Shortcut, Deadline;

            public GUIContent Next(string text)
            {
                if (Cursor == lines.Count) lines.Add(new GUIContent());
                var line = lines[Cursor++];
                line.text = text;
                return line;
            }
        }

        // A counter keeps just its last value, including for unbounded
        // distances, earnings and combo scores.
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
        string engineLabel;

        void BeginCaptions(int index)
        {
            if (panes[index] == null) panes[index] = new Captions();
            captions = panes[index];
            captions.Cursor = 0;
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
        static readonly string[] CoinBonuses = Series(SimKart.CoinLimit+1,
            i => "+" + (100*SimKart.CoinBonus(i)).ToString("0.##") + "%");
        static readonly string[] DriftProgress = Series(SimRace.DriftGoal+1,
            i => "DRIFT   " + i + " / " + SimRace.DriftGoal + " m");
        static readonly string[] WeaponLabels = Array.ConvertAll(SimRace.FindNames,n => n.ToUpperInvariant());
        static readonly string[] ReachLabels = Series(SimRace.WeaponCount, i => SimRace.Reach(i) + " M");
        static readonly string[] Players = { "P1", "P2", "P3", "P4" };
        static readonly string[] Gears = { "D1", "D2", "D3", "D4", "D5" };
        static readonly string[] Tap = { "TAP LMB", "TAP RT", "TAP ENTER", "TAP F" };
        static readonly string[] Hold = { "HOLD LMB", "HOLD RT", "HOLD ENTER", "HOLD F" };
        static readonly string[] Board = { "R3   GET IN", "DEL   GET IN", "E   GET IN" };
        static readonly string[] TakeSpare = { "R3   TAKE SPARE", "DEL   TAKE SPARE", "E   TAKE SPARE" };
        readonly string[] driverNames = new string[SimRace.DriverCount];
        readonly string[] lootPrompts = new string[SimRace.DriverCount];
        readonly string[] stealPrompts = new string[SimRace.DriverCount];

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
            used=0;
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

        internal bool DrawPrice(string text, Rect tag, float size, Color color) =>
            DrawGlyphs(condensed,text,tag.center.x,tag.center.y,size,color,0,tag.width-12);

        // The solo timer changes every physics tick. Assemble its digits
        // directly so one-off timestamps never evict the rest of the HUD.
        void DrawClock(float seconds,float x,float y,float size)
        {
            int n=Mathf.Max(0,Mathf.RoundToInt(seconds*100));
            if(RaceGraphics.Fast && DrawGlyphs(race,ClockCharacters,x,y,size,White,0,clock:n))return;
            Label(race,Clock(seconds),x,y,size,White);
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

        bool DrawGlyphs(GUIStyle style, string text, float x, float y, float size, Color color, float outline, float width=0, int clock=-1)
        {
            // Keep a small set of raster sizes even while a callout
            // pulses. Scale to the exact HUD size when drawing each quad.
            var transform = GUI.matrix;
            float height = size * new Vector2(transform.m01,transform.m11).magnitude;
            int pixels = height <= 16 ? 16 : height <= 24 ? 24 : height <= 36 ? 36 :
                height <= 52 ? 52 : height <= 80 ? 80 : height <= 112 ? 112 : 160;
            var font = style.font;
            if (!LayoutGlyphs(font,pixels,text,out var run)) return false;
            Material ink = font.material;
            if (!ink || !ink.SetPass(0)) return false;
            float scale = size / pixels;
            if (width>0 && run.width*scale>width) scale=width/run.width;
            var vertices=quads;
            if(clock>=0)
            {
                vertices=clockQuads;
                run.start=ClockLayout(clock,run.start,out var advance);
                run.end=vertices.Length;
                x+=advance*scale*.5f;
            }
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            GL.MultMatrix(transform);
            GL.Begin(GL.QUADS);
            for (int pass=outline>0 ? 0 : 4; pass<=4; pass++)
            {
                float left = pass==4 ? x : x + (pass%2==0 ? -outline : outline);
                float top = pass==4 ? y : y + (pass<2 ? -.72f : 1.24f)*outline;
                GL.Color(pass==4 ? color : Ink);
                for (int i=run.start;i<run.end;i++)
                {
                    var vertex=vertices[i];
                    GL.TexCoord2(vertex.z,vertex.w);
                    GL.Vertex3(left+vertex.x*scale,top-vertex.y*scale,0);
                }
            }
            GL.End();
            GL.PopMatrix();
            return true;
        }

        void Label(GUIStyle style, string text, float x, float y, float size, Color color, float outline = 0)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (RaceGraphics.Fast && DrawGlyphs(style,text,x,y,size,color,outline)) return;
            style.fontSize = Mathf.Max(7, Mathf.RoundToInt(size));
            var content = captions.Next(text);
            Rect area = new Rect(x - 300, y - size, 600, size * 2);
            if (outline > 0)
            {
                style.normal.textColor = Ink;
                for (int i = 0; i < 4; i++)
                {
                    Rect edge = area;
                    edge.x += (i % 2 == 0 ? -1 : 1) * outline;
                    edge.y += (i < 2 ? -.72f : 1.24f) * outline;
                    style.Draw(edge,content,false,false,false,false);
                }
            }
            style.normal.textColor = color;
            style.Draw(area,content,false,false,false,false);
        }
    }
}
