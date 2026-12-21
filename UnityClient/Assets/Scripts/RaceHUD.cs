using System;
using UnityEngine;

namespace SundayServiceKart
{
    // Draw inside ServiceKart's 900-unit OnGUI matrix. All per-seat positions
    // come from the same simulation tick as the cameras.
    sealed partial class RaceHUD : IDisposable
    {
        const int MapSize = 512, PlateWidth = 128, PlateHeight = 48;
        static readonly Color Ink = RGB(0x07152f), Navy = RGB(0x102b59), Gold = RGB(0xffda19);
        static readonly Color White = Color.white, Mint = RGB(0x24ffbc), Red = RGB(0xe92637);
        static readonly Color[] Spark = { White, RGB(0x49eaff), RGB(0xff9c1a), RGB(0xff60cc), Gold };
        static readonly string[] Ordinal = { "", "st", "nd", "rd", "th", "th", "th" };
        static readonly string[] Laps = { "", "LAP 1/3", "LAP 2/3", "LAP 3/3" };
        readonly Roster roster;
        readonly Texture2D[] drivers = new Texture2D[SimRace.DriverCount], loot = new Texture2D[SimRace.ItemNames.Length];
        readonly Color[] paint = new Color[SimRace.DriverCount];
        readonly GUIStyle block = Face("bungee"), race = Face("racing-sans-one"), condensed = Face("barlow-condensed");
        readonly Texture2D map, plate, gunPin, sight, lockSight, hitFlash, endless, badges, checks, damage;
        readonly Texture2D[] guides = new Texture2D[2];
        readonly Vector2[] pins = new Vector2[SimRace.DriverCount], dots = new Vector2[SimRace.DriverCount];
        readonly Vector2[,] displacement = new Vector2[4,SimRace.DriverCount];
        readonly Vector2 center;
        readonly float mapScale;

        static Color RGB(int hex)
        {
            return new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        }

        static GUIStyle Face(string asset)
        {
            return new GUIStyle {
                font = Resources.Load<Font>("UI/" + asset),
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow, richText = false, wordWrap = false
            };
        }

        readonly Controls controls;
        readonly RaceWorld world;
        public RaceHUD(SimTrack track, Roster roster, Controls input, RaceWorld world)
        {
            controls=input;
            this.world=world;
            this.roster = roster;
            for (int i = 0; i < drivers.Length; i++)
            {
                drivers[i] = Resources.Load<Texture2D>("UI/Driver" + i);
                paint[i] = RGB(roster.Drivers[i].Color);
                driverNames[i] = roster.Drivers[i].Name.ToUpperInvariant();
                lootPrompts[i] = "LOOT " + driverNames[i];
                stealPrompts[i] = "CARJACK " + driverNames[i];
            }
            for (int i = 0; i < loot.Length; i++) loot[i] = Resources.Load<Texture2D>("UI/Loot" + i);

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            foreach (SimPoint p in track.Path)
            {
                Vector2 pos = new Vector2(p.X, p.Z);
                min = Vector2.Min(min, pos);
                max = Vector2.Max(max, pos);
            }
            center = (min + max) / 2;
            mapScale = MapSize * .79f / Mathf.Max(max.x - min.x, max.y - min.y, 1);
            map = BakeMap(track);
            badges = BakeBadges();
            checks = Checkerboard();
            gunPin = GunPin();
            sight = Sight(false);
            lockSight = Sight(true);
            hitFlash = HitFlash();
            endless = InfinityMark();
            // Slanted, glossed number plates, shared by every driver and callout.
            var pixels = new Color32[PlateWidth * PlateHeight];
            for (int y = 0; y < PlateHeight; y++)
                for (int x = 0; x < PlateWidth; x++)
                {
                    int across = x - y / 4;
                    if (across < 0 || across > 115) continue;
                    byte tone = (byte)(y < 5 ? 195 : y < 25 ? 230 : 255);
                    pixels[PlateWidth * y + x] = new Color32(tone,tone,tone,255);
                }
            plate = Bake(pixels, PlateWidth, PlateHeight);
            damage = BakeDamage(pixels);
            guides[0] = Arrow(Mint, new Vector2(21,10), new Vector2(21,83),
                new Vector2(21,35), new Vector2(69,78), new Vector2(44,78),
                new Vector2(69,78), new Vector2(69,53));
            guides[1] = Arrow(Spark[2], new Vector2(16,14), new Vector2(16,46), new Vector2(23,54),
                new Vector2(75,54), new Vector2(53,76), new Vector2(75,54), new Vector2(53,32));
        }

        // Rasterise only once. Stroke the underlying centreline before the
        // bright inlay so adjoining segments share an uninterrupted outline.
        static Texture2D Bake(Color32[] pixels, int width, int height)
        {
            var image = new Texture2D(width, height, TextureFormat.RGBA32, true);
            image.wrapMode = TextureWrapMode.Clamp;
            image.filterMode = FilterMode.Trilinear;
            image.SetPixels32(pixels);
            image.Apply(true, true);
            return image;
        }

        static void Stroke(Color32[] pixels, int size, Vector2 a, Vector2 b, float radius, Color32 tint)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x,b.x) - radius));
            int x1 = Mathf.Min(size-1, Mathf.CeilToInt(Mathf.Max(a.x,b.x) + radius));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y,b.y) - radius));
            int y1 = Mathf.Min(size-1, Mathf.CeilToInt(Mathf.Max(a.y,b.y) + radius));
            Vector2 v = b-a;
            float inv = 1 / Mathf.Max(.00001f, v.sqrMagnitude);
            for (int y = y0; y <= y1; ++y)
                for (int x = x0; x <= x1; ++x)
                {
                    Vector2 p = new Vector2(x - a.x, y - a.y);
                    p -= v * Mathf.Clamp01(Vector2.Dot(p, v) * inv);
                    if (p.sqrMagnitude <= radius * radius) pixels[y * size + x] = tint;
                }
        }

        static Texture2D Arrow(Color color, params Vector2[] points)
        {
            var pixels = new Color32[96 * 96];
            for (int pass = 0; pass < 2; pass++)
            {
                int radius = pass == 0 ? 11 : 6;
                Color tint = pass == 0 ? Ink : color;
                for (int i = 1; i < points.Length; i++)
                    Stroke(pixels, 96, points[i-1], points[i], radius, tint);
            }
            return Bake(pixels,96,96);
        }

        Vector2 Project(float x, float z)
        {
            return (new Vector2(x, z) - center) * mapScale + Vector2.one * (MapSize / 2);
        }

        void Trace(Color32[] pixels, SimPoint[] path, int from, int to, float width, Color tint)
        {
            Vector2 last = Project(path[from].X,path[from].Z);
            for (int i = from + 1; i <= to; i++)
            {
                Vector2 next = Project(path[i].X,path[i].Z);
                Stroke(pixels, MapSize, last, next, width, tint);
                last = next;
            }
        }

        Texture2D BakeMap(SimTrack track)
        {
            var pixels = new Color32[MapSize * MapSize];
            int last = track.Path.Length - 1;
            Trace(pixels,track.Path,0,last,12,Ink);
            Trace(pixels,track.Path,0,last,7,White);
            foreach (var c in track.Cuts)
            {
                Trace(pixels,c.Path,0,c.Path.Length-1,9,Ink);
                Trace(pixels,c.Path,0,c.Path.Length-1,5,Mint);
            }
            Vector2 start = Project(track.Path[0].X,track.Path[0].Z);
            Vector2 f = (Project(track.Path[1].X,track.Path[1].Z) - start).normalized;
            Vector2 right = new Vector2(f.y,-f.x);
            Stroke(pixels,MapSize,start-right*13,start+right*13,9,Ink);
            for (int i = -2; i < 2; i++)
            {
                Vector2 p = start + right * (i + .5f) * 7 + f * ((i & 1) == 0 ? 3 : -3);
                Stroke(pixels,MapSize,p,p,3.7f,White);
            }
            return Bake(pixels,MapSize,MapSize);
        }

        public void Dispose()
        {
            if(quads!=null)Font.textureRebuilt-=ClearLayouts;
            ((IDisposable)glyphs).Dispose();
            UnityEngine.Object.Destroy(map);
            UnityEngine.Object.Destroy(badges);
            UnityEngine.Object.Destroy(checks);
            UnityEngine.Object.Destroy(damage);
            UnityEngine.Object.Destroy(gunPin);
            UnityEngine.Object.Destroy(sight);
            UnityEngine.Object.Destroy(lockSight);
            UnityEngine.Object.Destroy(hitFlash);
            UnityEngine.Object.Destroy(endless);
            UnityEngine.Object.Destroy(plate);
            foreach (var texture in guides) UnityEngine.Object.Destroy(texture);
        }

        static void Box(float x, float y, float w, float h, Color color, float radius = 0)
        {
            GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        void Tag(float x, float y, float w, float h, Color color)
        {
            if (w <= 0 || h <= 0) return;
            GUI.DrawTexture(new Rect(x,y,w,h),plate,ScaleMode.StretchToFill,true,0,color,0,0);
        }

        static Matrix4x4 Rotate(float angle, Vector2 pivot)
        {
            float radians = angle * Mathf.Deg2Rad;
            return Rotate(Mathf.Cos(radians), Mathf.Sin(radians), pivot);
        }

        // Rotate about a HUD-space pivot, before scaling to the screen.
        // Map links already have a direction, so use it directly.
        static Matrix4x4 Rotate(float cos, float sin, Vector2 pivot)
        {
            var old = GUI.matrix;
            var turn = Matrix4x4.identity;
            turn.m00 = turn.m11 = cos;
            turn.m10 = sin;
            turn.m01 = -sin;
            turn.m03 = (1-cos)*pivot.x + sin*pivot.y;
            turn.m13 = (1-cos)*pivot.y - sin*pivot.x;
            GUI.matrix = old * turn;
            return old;
        }

        // Two columns per driver, one with the local gold ring and one
        // with the white ring. Keep the full-resolution portrait on top.
        Texture2D BakeBadges()
        {
            const int size = 96, width = size*2;
            var pixels = new Color32[width * size * paint.Length];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (2*x+1-size)/(float)size, v = (2*y+1-size)/(float)size;
                    float r2 = u*u+v*v;
                    if (r2 > 1) continue;
                    for (int i = 0; i < paint.Length; i++)
                    {
                        int p = (i*size+y)*width + x;
                        bool rim = r2 > .75f*.75f && r2 <= .87f*.87f;
                        Color background = r2 <= .75f*.75f ? paint[i] : Ink;
                        pixels[p] = rim ? White : background;
                        pixels[p+size] = rim ? Gold : background;
                    }
                }
            return Bake(pixels,width,size*paint.Length);
        }

        static Texture2D Checkerboard()
        {
            Color32 tile = RGB(0x0b1d40);
            var texture = new Texture2D(2,2,TextureFormat.RGBA32,false) {
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point
            };
            texture.SetPixels32(new Color32[] { Ink, tile, tile, Ink });
            texture.Apply(false,true);
            return texture;
        }

        void Badge(int driver, Vector2 p, float r, bool local)
        {
            float row = 1f/paint.Length;
            GUI.DrawTextureWithTexCoords(new Rect(p.x-r,p.y-r,2*r,2*r),badges,
                new Rect(local ? .5f : 0,driver*row,.5f,row));
            GUI.DrawTexture(new Rect(p.x-r*.71f,p.y-r*.74f,r*1.42f,r*1.46f),drivers[driver],ScaleMode.ScaleToFit);
        }

        // All views share road coordinates. Each view still solves overlaps
        // separately so the local portrait stays exactly on its road pin.
        void ProjectPins(SimKart[] karts)
        {
            for (int i = 0; i < karts.Length; i++)
            {
                var k = karts[i];
                Vector2 p = Project(k.X,k.Z);
                p.x = Mathf.Clamp(p.x,39,MapSize-39);
                p.y = Mathf.Clamp(MapSize-p.y,39,MapSize-39);
                pins[i] = p;
            }
        }

        void Map(SimRace sim, SimKart player, int index, float x, float y, float side)
        {
            GUI.DrawTexture(new Rect(x,y,side,side),map);
            float scale = side / MapSize;
            int count = sim.Karts.Length, seat = player?.Seat ?? -1;
            for (int i = 0; i < count; i++)
                dots[i] = i == seat ? pins[i] : pins[i] + displacement[index,i] * .82f;
            // Include the edges in the separation solve. Clamping only at the
            // end piles the outside row of portraits up along the boundary.
            for (int pass = 0; pass < 18; pass++)
            {
                bool settled = true;
                for (int i = 0; i < count; i++)
                    for (int j = i + 1; j < count; j++)
                    {
                        bool a = i == seat, b = j == seat;
                        float width = a || b ? 70 : 62;
                        float dx = dots[i].x-dots[j].x, dy = dots[i].y-dots[j].y;
                        float d2 = dx*dx+dy*dy;
                        if (d2 >= (width-.2f)*(width-.2f)) continue;
                        float d = Mathf.Sqrt(d2);
                        settled = false;
                        if (d > .01f) { dx/=d; dy/=d; }
                        else { dx=Mathf.Cos(j*2.4f); dy=Mathf.Sin(j*2.4f); }
                        float push=(width-d)*(a || b ? 1 : .5f);
                        dx*=push; dy*=push;
                        if (!a) { dots[i].x+=dx; dots[i].y+=dy; }
                        if (!b) { dots[j].x-=dx; dots[j].y-=dy; }
                    }
                for (int i = 0; i < count; i++)
                {
                    if (i == seat) continue;
                    Vector2 p = dots[i];
                    dots[i].x = Mathf.Clamp(p.x,32,MapSize-32);
                    dots[i].y = Mathf.Clamp(p.y,32,MapSize-32);
                    if (p != dots[i]) settled = false;
                }
                if (settled) break;
            }
            Vector2 origin = new Vector2(x,y);
            for (int i = 0; i < count; i++)
            {
                displacement[index,i] = dots[i] - pins[i];
                if (displacement[index,i].sqrMagnitude < 35*35) continue;
                Vector2 a = origin + pins[i] * scale;
                Vector2 b = origin + dots[i] * scale;
                Vector2 delta = b-a;
                float length = delta.magnitude;
                if (length <= 0) continue;
                var old = Rotate(delta.x/length,delta.y/length,a);
                Box(a.x,a.y-3*scale,length,6*scale,Ink);
                Box(a.x,a.y-scale,length,2*scale,White);
                GUI.matrix = old;
            }
            for (int i = 0; i < count; i++)
                if (sim.Karts[i] != player) Badge(sim.Karts[i].Id, origin + dots[i]*scale, scale*30, false);
            if (player != null)
            {
                Vector2 p = origin + dots[player.Seat]*scale;
                Badge(player.Id, p, scale*39, true);
                var old = Rotate(Mathf.Cos(player.Heading),Mathf.Sin(player.Heading),p);
                Box(p.x-6*scale,p.y-47*scale,12*scale,12*scale,Ink);
                Box(p.x-4*scale,p.y-45*scale,8*scale,8*scale,Gold);
                GUI.matrix = old;
            }
        }

        static string Clock(float seconds)
        {
            int n = Mathf.Max(0, Mathf.RoundToInt(seconds * 100f));
            return Number(n / 6000) + ClockSeconds[n / 100 % 60] + Digits[n % 100];
        }

        void Standings(SimRace sim, SimKart[] local, Rect pane)
        {
            float size = Mathf.Min(pane.width*.51f,pane.height*.9f);
            float s = Mathf.Min(pane.width/800,pane.height/450);
            float period = 120*s;
            GUI.DrawTextureWithTexCoords(pane,checks,
                new Rect(0,1-pane.height/period,pane.width/period,pane.height/period),false);
            Map(sim,null,3,pane.x+pane.width*.26f-size/2,pane.center.y-size/2,size);
            float width = pane.width*.43f;
            float left = pane.x + .54f*pane.width;
            for (int i = 0; i < sim.Order.Length; i++)
            {
                SimKart k = sim.Karts[sim.Order[i]];
                float y = pane.center.y + (i - 2.5f) * 60*s;
                Tag(left,y-27*s,width,54*s,Navy);
                Tag(left,y-27*s,67*s,54*s,paint[k.Id]);
                Label(race,Number(i+1),left+33*s,y,39*s,White,2*s);
                Badge(k.Id,new Vector2(left+95*s,y),26*s,false);
                Label(condensed,roster.Drivers[k.Id].Name,left+width*.59f,y,31*s,White);
                int p = Array.IndexOf(local,k);
                if (p >= 0) Label(block,Players[p],left+width-42*s,y,22*s,Gold);
            }
        }

        static void Symbol(Texture2D sprite, Rect bounds, float scroll)
        {
            float top = Mathf.Max(0,-scroll), bottom = Mathf.Min(1,1-scroll);
            if (bottom <= top) return;
            Rect crop = new Rect(bounds.x,bounds.y+(top+scroll)*bounds.height,bounds.width,(bottom-top)*bounds.height);
            GUI.DrawTextureWithTexCoords(crop,sprite,new Rect(0,1-bottom,1,bottom-top));
        }

        static readonly string[] ReelNames=Array.ConvertAll(SimRace.ItemNames,n=>n.ToUpperInvariant());
        static readonly string[] ReelAction={
            "RAM", "REAR", "ROLL", "GO", "SEEK", "GUARD", "CLEAR", "FAN", "SWEEP", "GO",
            "PULL", "REAR", "REAR", "", "", "", "SPIN", "AIM", "LOB", "1ST", "HEAL", "LOB", "REAR"
        };

        void NextPrize(SimKart k, float time, float x, float y, float s)
        {
            if (k.ReserveItem < 0) return;
            bool rolling = time >= 0 && time < k.ReserveReady;
            int id = rolling ? SimRace.Deck[(int)(time*16)%SimRace.Deck.Length] : k.ReserveItem;
            Color color = rolling ? Gold : RaceWorld.PrizePaint(id);
            Box(x-4*s,y-4*s,94*s,117*s,Ink,22*s);
            Box(x,y,86*s,86*s,color,19*s);
            Box(x+4*s,y+4*s,78*s,78*s,Navy,16*s);
            Symbol(loot[id],new Rect(x+7*s,y+7*s,72*s,72*s),0);
            Label(block,rolling?"...":k.ReservePeppers>0?captions.Reserve.Show(k.ReservePeppers,"NEXT x"):"NEXT",x+43*s,y+99*s,16*s,color);
        }

        void Reel(SimKart k, float time, float x, float y, float s)
        {
            int id = k.Item;
            float expires = 0;
            if (id < 0 && time >= 0)
            {
                if (k.Shield > time) { id = 5; expires = k.Shield; }
                else if (k.Magnet > time) { id = 10; expires = k.Magnet; }
            }
            if (id < 0) return;

            float t = time - k.Ready;
            bool rolling = k.Item >= 0 && time >= 0 && t < 0;
            float pop = k.Ready > 0 && t >= 0 && t < .27f ? .15f*Mathf.Sin(t*11.6f) : 0;
            if(!rolling && time>=k.UsedAt && time<k.UsedAt+.21f && k.UsedItem==id)
                pop=.115f*Mathf.Sin((time-k.UsedAt)*15);
            float radius = (60 + 60*pop)*s;
            float cx = x + 60*s, cy = y + 60*s;
            float rim = 6*s;
            Color edge = expires > 0 ? Mint : rolling ? Color.Lerp(White,Gold,.5f+.5f*Mathf.Sin(38*time))
                : Color.Lerp(RaceWorld.PrizePaint(id),White,.21f+.135f*Mathf.Sin(t*4));
            Box(cx-radius-rim,cy-radius-rim,2*(radius+rim),2*(radius+rim),Ink,radius*.59f);
            Box(cx-radius,cy-radius,2*radius,2*radius,edge,radius*.5f);
            float inside = radius*.86f;
            Color tint = Color.Lerp(Navy,edge,.13f);
            Box(cx-inside,cy-inside,2*inside,2*inside,rolling ? RGB(0x6232b8) : tint,inside*.46f);
            Rect bounds = new Rect(cx-inside,cy-inside,2*inside,2*inside);
            if (rolling)
            {
                // The last slot is always the actual award. A player joining
                // mid-roll sees the same reel as a local seat on this tick.
                int n = SimRace.Deck.Length;
                // Storm Chaser is a limited race-wide award outside the bag.
                int pick = Mathf.Max(0,Array.IndexOf(SimRace.Deck,id));
                float sequence = n * (1 - Mathf.Pow(Mathf.Clamp01(-t / 1.05f), 2.35f));
                int stage = Mathf.Min(n - 1, (int)sequence);
                float scroll = sequence - stage;
                Symbol(loot[stage == 0 ? 13 : SimRace.Deck[(pick + 5 * stage) % n]],bounds,-scroll);
                Symbol(loot[stage==n-1?id:SimRace.Deck[(pick+5*(stage+1))%n]],bounds,1-scroll);
                // Advance to the unlock tick even as the wheel slows down.
                float progress=Mathf.Clamp01(1+t/1.05f);
                for(int i=0;i<6;i++)
                {
                    float px=cx+(i-3)*23*s;
                    Tag(px,cy+57*s,25*s,16*s,Ink);
                    Tag(px+3*s,cy+60*s,19*s*Mathf.Clamp01(6*progress-i),10*s,i==5?White:edge);
                }
            }
            else
            {
                var old=Rotate(4.2f*Mathf.Sin(t*3)+pop*43,new Vector2(cx,cy));
                var shadow=bounds;
                shadow.y+=5*s;
                GUI.DrawTexture(shadow,loot[id],ScaleMode.ScaleToFit,true,0,new Color(.03f,.065f,.156f,.63f),0,0);
                Symbol(loot[id],bounds,0);
                GUI.matrix=old;
                if(pop>0)
                {
                    // A six-point glint trails the reel stop, then clears.
                    for(int i=0;i<6;i++)
                    {
                        float a=i*Mathf.PI/3+t, r=(66+64*t)*s;
                        float px=cx+Mathf.Cos(a)*r, py=cy+Mathf.Sin(a)*r;
                        float size=pop*91*s;
                        Box(px-size*.5f,py-size*.13f,size,.26f*size,White);
                        Box(px-size*.13f,py-size*.5f,.26f*size,size,edge);
                    }
                }
                string count=expires>0?captions.Active.Show(Mathf.CeilToInt(expires-time),"","s"):k.Peppers>0?captions.Active.Show(k.Peppers,"x"):ReelAction[id];
                Tag(cx-91*s,cy+55*s,182*s,38*s,Ink);
                Label(condensed,ReelNames[id],cx,cy+73*s,26*s,White);
                Tag(cx+5*s,cy+22*s,82*s,35*s,Ink);
                Label(block,count,cx+46*s,cy+39*s,(count.Length>4?16:19)*s,edge);
            }
        }

        static readonly string[] Spring = { "CHARGE", "HOP  1", "JUMP  2", "SUPER  3" };
        static readonly Color[] JumpPaint = { White, Spark[1], Spark[3], Gold };

        void JumpMeter(SimKart k,float x,float y,float s)
        {
            int level=k.JumpLevel;
            float pop=Mathf.Clamp01(1-(k.JumpTicks%SimRace.JumpTierTicks)/6f);
            Label(block,Spring[level],x,y-35*s,(32+5*pop)*s,JumpPaint[level],3*s);
            for(int i=0;i<3;i++)
            {
                float dx=x+(i-1.5f)*78*s, dy=y-(i<level?pop*4*s:0);
                Tag(dx,dy,83*s,24*s,Ink);
                float fraction=Mathf.Clamp01(k.JumpCharge*3-i);
                if(fraction>0)Tag(dx+4*s,dy+4*s,75*s*fraction,16*s,JumpPaint[i+1]);
            }
        }

        void Combo(SimKart k,float x,float y,float s,float time,bool landed)
        {
            int chain=landed?k.LastChain:k.Chain;
            float age=time-(landed?k.Landed:k.LastTrick);
            float kick=1-Mathf.Clamp01(age*5);
            float size=s*(1+.15f*kick);
            float lift=landed?Mathf.SmoothStep(0,1,(age-.86f)/.4f):0;
            y+=(lift*180-14*kick)*s;
            Color c=landed?Gold:JumpPaint[chain];
            int score=landed?k.LastTrickScore:k.TrickScore;
            var old=Rotate(-3-3*kick,new Vector2(x,y));
            Tag(x-121*size,y-54*size,235*size,57*size,Ink);
            Tag(x+37*size,y-54*size,85*size,57*size,c);
            Label(block,captions.Trick.Show(score,"+"),x-39*size,y-27*size,32*size,c);
            Label(race,captions.Chain.Show(chain,"x"),x+77*size,y-30*size,40*size,Ink);
            string text=landed?k.LastCombo:k.Trick;
            float point=Mathf.Min(landed?37:53,790f/Mathf.Max(1,text.Length));
            Label(race,text,x,y-91*size,point*size,White,4*size);
            GUI.matrix=old;
        }

        void Charge(SimKart k, SimRace sim, float x, float y, float s)
        {
            float time=sim.Time;
            string label;
            float fill;
            int level;
            if (time >= -1 && time < 0)
            {
                if (k.GasDown && !k.Armed) return;
                label = k.Armed ? "READY!" : "GAS NOW!";
                fill = k.Armed ? 1 : time+1;
                level = k.Armed ? 4 : 1;
            }
            else if (k.Burnout)
            {
                label=k.DonutCount>0?captions.Donut.Show(k.DonutCount,"DONUT  x"):k.BurnCharge>=1?"LAUNCH!":"BURNOUT";
                fill=k.BurnCharge;
                level=fill>=1?4:2;
            }
            else if(k.ReverseEntry)
            {
                bool ready=k.EntryAngle>=95;
                label=k.Catching?(k.CleanCatch?"CAUGHT!":"EXIT"):
                    captions.Angle.Show(Mathf.RoundToInt(k.EntryAngle),ready?"CATCH!  ":"ANGLE  ","°");
                fill=Mathf.Clamp01(k.EntryAngle/95);
                level=k.Catching?k.CleanCatch?4:1:ready?4:2;
            }
            else if (k.Rail) { label = "GRIND"; fill = k.Grind; level = 1 + (int)(3*k.Grind); }
            else if (k.ChargingJump) { JumpMeter(k,x,y,s);return; }
            else if (k.Chain>0) { Combo(k,x,y,s,time,false);return; }
            else if (k.JumpLevel>0 && k.Air>0) {
                Label(block,Spring[k.JumpLevel],x,y-35*s,36*s,JumpPaint[k.JumpLevel],3*s);
                return;
            }
            else if (k.Slide != 0)
            {
                level = k.Level;
                label = level == 4 ? "RELEASE!" : "DRIFT";
                fill = level == 4 ? 1 : .25f * (level + Mathf.InverseLerp(
                    SimRace.SparkThreshold(level), SimRace.SparkThreshold(level+1), k.Charge));
            }
            else if (k.LastChain>0 && time>=k.Landed && time-k.Landed<1.26f && k.Hit<=time && k.Air<=0)
            {
                Combo(k,x,y,s,time,true);return;
            }
            else if (k.Turbo > time && time > 0)
            {
                label = "TURBO!";
                fill = Mathf.Clamp01((k.Turbo-time)/k.TurboDuration);
                level = k.TurboLevel;
            }
            else if(k.GateStreak>0 && time-k.GateAt<1.5f)
            {
                Label(race,"SLALOM",x,y-31*s,39*s,Spark[1],3*s);
                for(int i=0;i<3;i++)
                {
                    float dx=x+(i-1.5f)*70*s;
                    Tag(dx,y,75*s,20*s,Ink);
                    if(i<k.GateStreak)Tag(dx+4*s,y+4*s,67*s,12*s,k.GateStreak==3?Gold:Spark[1]);
                }
                return;
            }
            else if (k.Draft > 0) { label = "DRAFT"; fill = k.Draft; level = 1; }
            else return;
            var color=sim.LaunchAligned(k)?Mint:Spark[level];
            Label(race,label,x,y-31*s,41*s,color,3*s);
            for (int i = 0; i < 4; i++)
            {
                float dx = x + (i-2)*55*s;
                Tag(dx,y,61*s,20*s,Ink);
                float u = Mathf.Clamp01(fill*4-i);
                if (u > .01f) Tag(dx+4*s,y+4*s,53*s*u,12*s,color);
            }
        }

        static void Sign(Texture2D arrow, float side, float x, float y, float size)
        {
            Rect rect = new Rect(x-size/2,y,size,size);
            GUI.DrawTextureWithTexCoords(rect,arrow,side < 0 ? new Rect(1,0,-1,1) : new Rect(0,0,1,1));
        }

        void Guide(SimRace sim, SimKart k, bool rear, float x, float y, float s)
        {
            if (rear) { Label(block,"REAR",x,y+26*s,29*s,White,3*s); return; }
            if (k.Exploring || k.Cut >= 0 || sim.Time < 0 || k.Finished >= 0) return;
            if (sim.Track.Id == 8 || sim.Track.Id == 0) foreach (var a in sim.Actors)
            {
                if (a.Startled || (a.Type != SimActor.Picket && a.Type != 0) || !a.Active || a.Pose > 4.6f ||
                    sim.Wrap(a.Distance-k.Distance) > 132) continue;
                int open = -a.Side;
                Tag(x-170*s,y,340*s,64*s,Ink);
                Tag(x-166*s,y+4*s,332*s,55*s,Gold);
                Label(block,open>0?"KEEP RIGHT":"KEEP LEFT",x-open*24*s,y+32*s,29*s,Ink);
                Sign(guides[1],open,x+open*128*s,y+9*s,46*s);
                return;
            }
            foreach (var h in sim.Hecklers)
            {
                float gap = sim.Wrap(h.Distance - k.Distance + 4) - 4;
                if (gap > 115 || (h.Windup <= 0 && sim.Time - h.ThrowTime > (h.Sheriff?.32f:1.32f))) continue;
                float pulse = 1 + .055f * Mathf.Sin(sim.Time * 25);
                float w = s * 286 * pulse;
                Tag(x-w/2-4*s,y,w+8*s,64*s,Ink);
                Tag(x-w/2,y+4*s,w,55*s,Red);
                int side = h.Sheriff || sim.Track.Id == 8 ? (h.Aim > 0 ? -1 : 1) : h.Side;
                Label(block,h.Sheriff?"SHERIFF!":sim.Track.Id==8?"WRENCH!":"BEER CAN!",x-side*22*s,y+32*s,28*s,White);
                Sign(guides[1],side,x+side*98*s,y+9*s,46*s);
                return;
            }
            foreach (var cut in sim.Track.Cuts)
            {
                float gap = sim.Wrap(cut.Start - k.Distance);
                if (gap > 83) continue;
                Sign(guides[0],cut.Lane,x,y,81*s);
                Label(condensed,captions.Shortcut.Show(Mathf.CeilToInt(gap),""," m"),x,y+92*s,29*s,White,3*s);
                return;
            }
            var now = sim.Sample(k.Distance + 9);
            var ahead = sim.Sample(k.Distance + 44);
            float bend = now.DZ*ahead.DX - now.DX*ahead.DZ;
            if (Mathf.Abs(bend) > .57f) Sign(guides[1],bend,x,y,81*s);
        }

        void Call(SimRace sim, SimKart k, bool waiting, Rect pane, float s)
        {
            float time = sim.Time, x = pane.center.x, y = pane.y + pane.height*.31f;
            if (waiting) { Label(race,"Waiting for racers…",x,y,53*s,White,4*s); return; }
            if (time < .8f)
            {
                float punch = Mathf.Exp(-6*Mathf.Repeat(time,1));
                string number = time < 0 ? Number(Mathf.CeilToInt(-time)) : "GO!";
                Label(race,number,x,y,(155+35*punch)*s,Gold,9*s);
                return;
            }
            if(k.Running||time-k.SeizedAt<SimRace.GrabDuration||time-k.PulseAt<1)y=pane.y+pane.height*.166f;
            if (k.Finished >= 0)
            {
                Tag(x-183*s,y-40*s,366*s,80*s,Ink);
                if (captions.Finish == null) captions.Finish = "FINISH!  " + Clock(k.Finished);
                Label(race,captions.Finish,x,y,46*s,Gold);
            }
            else if (k.MessageUntil > time && !string.IsNullOrEmpty(k.Message))
            {
                float pop = Mathf.Clamp01((k.MessageUntil-time-.61f)*4.4f);
                Label(race,k.Message,x,y,(46+6*pop)*s,k.Hit > time ? RGB(0xff905d) : Gold,3*s);
            }
            if (float.IsInfinity(sim.Deadline)) return;
            int left = Mathf.Max(0,Mathf.CeilToInt(sim.Deadline-time));
            Label(block,captions.Deadline.Show(left,"FINAL SPRINT  ","s"),x,y+70*s,26*s,left <= 5 ? RGB(0xff7554) : White,3*s);
        }

        // On foot the lower right corner shows the active layout and
        // recovery for each move in place of the kart's speedometer.
        void MoveRow(string action,string key,float x,float y,float s,Color color,bool active,float ready)
        {
            Tag(x,y,277*s,33*s,Ink);
            Tag(x+3*s,y+3*s,98*s,27*s,active?color:Navy);
            Label(block,key,x+52*s,y+16*s,18*s,active?Ink:color);
            Label(block,action,x+189*s,y+15*s,20*s,active?color:ready<1?RGB(0x9aacc5):White);
            if(ready<1)Tag(x+107*s,y+27*s,163*s*Mathf.Clamp01(ready),4*s,color);
        }

        void FootControls(SimRace sim,SimKart k,int index,float right,float bottom,float s)
        {
            int device=controls.ActiveDevice[index];
            bool arrows=device==Controls.Arrows;
            MoveRow("SPRINT",device>0?"L3":arrows?"END":"SHIFT",right-293*s,bottom-107*s,s,Spark[1],k.Sprinting,1);
            MoveRow("SLIDE",device>0?"X":arrows?"INS":"C",right-301*s,bottom-72*s,s,Mint,k.Sliding,
                1f-(k.SlideReadyTick-sim.Tick)/(float)SimRace.SlideCooldown);
            MoveRow("ROLL",device>0?"A":arrows?"COMMA":"G",right-309*s,bottom-37*s,s,Gold,k.Rolling,
                1f-(k.DodgeReadyTick-sim.Tick)/(float)SimRace.DodgeCooldown);
        }

        static string ToolAction(int kind, bool locked)
        {
            switch(kind)
            {
                case SimRace.SnapHook: return locked?"REEL IN":"FIND RUNNER";
                case SimRace.Grapple: return "PULL SELF";
                case SimRace.SmokeGrenade: return "THROW";
                case SimRace.Claymore: return "SET MINE";
                case SimRace.SpringPad: return "SET PAD";
                case SimRace.Portal: return "LINK ROAD";
                default: return "LAY STRIP";
            }
        }

        void BadgePanel(SimRace sim,SimKart k,SimKart target,int index,float x,float y,float s)
        {
            int device=controls.ActiveDevice[index];
            int binding=controls.MouseAiming(index)?0:device>0?1:device==Controls.Arrows?2:3;
            var color=RaceWorld.BadgePaint[k.Find];
            Tag(x,y,301*s,64*s,Ink);
            Tag(x+4*s,y+4*s,8*s,56*s,color);
            Label(condensed,WeaponLabels[k.Find],x+121*s,y+30*s,
                (k.Find==SimRace.Sword?21:k.Find==SimRace.WireBat || k.Find==SimRace.SmokeGrenade?25:34)*s,color);
            GUI.DrawTexture(new Rect(x+226*s,y+4*s,54*s,54*s),endless);
            Tag(x,y+65*s,146*s,37*s,color);
            bool tool=SimRace.Deployable(k.Find);
            Label(block,tool?Tap[binding]:Hold[binding],x+72*s,y+83*s,19*s,Ink);
            if(tool)
            {
                Tag(x+146*s,y+65*s,155*s,37*s,Navy);
                Label(block,ToolAction(k.Find,target!=null),x+223*s,y+83*s,16*s,target==null?White:Mint);
            }
            else if(k.Find==SimRace.Sword && k.Shield>sim.Time)
            {
                Tag(x+146*s,y+65*s,155*s,37*s,Navy);
                Label(block,"GUARD",x+223*s,y+83*s,19*s,Mint);
            }
            else if(SimRace.Melee(k.Find))
            {
                Tag(x+146*s,y+65*s,155*s,37*s,target==null?Navy:Mint);
                Label(block,target==null?ReachLabels[k.Find]:"IN REACH",x+223*s,y+83*s,17*s,target==null?White:Ink);
            }
            else if(device>0)
            {
                Tag(x+146*s,y+65*s,155*s,37*s,Ink);
                Label(block,"D-PAD LEFT  SWAP",x+223*s,y+83*s,14*s,White);
            }
            float reload=Mathf.Clamp01((float)(sim.Tick-k.LastPulseTick)/SimRace.Beat(k.Find));
            if(reload<1)
            {
                Tag(x,y+104*s,301*s,7*s,Ink);
                Tag(x,y+104*s,301*s*reload,7*s,color);
            }
            if(target==null)return;
            float ty=y+148*s;
            Badge(target.Id,new Vector2(x+25*s,ty),27*s,false);
            if(!target.Running)DamagePips(x+61*s,ty-8*s,s,target.Damage);
            Tag(x+60*s,ty+14*s,220*s,12*s,Ink);
            Tag(x+62*s,ty+16*s,216*s*target.Health/SimKart.MaxHealth,8*s,Mint);
            if(target.Armor>0)
            {
                Tag(x+60*s,ty+26*s,220*s,10*s,Ink);
                Tag(x+62*s,ty+27*s,216*s*target.Armor/SimKart.MaxArmor,7*s,Spark[1]);
            }
        }

        // The display faces do not all have an infinity glyph. Bake one
        // smooth, high-contrast loop that stays legible in split screen.
        static Texture2D InfinityMark()
        {
            const int size=96;
            var pixels=new Color32[size*size];
            var centre=Vector2.one*47.5f;
            var previous=centre;
            for(int i=1;i<=72;i++)
            {
                float angle=i*Mathf.PI/36;
                var p=centre+new Vector2(36*Mathf.Sin(angle),18*Mathf.Sin(angle*2));
                Stroke(pixels,size,previous,p,5.5f,White);
                previous=p;
            }
            return Bake(pixels,size,size);
        }

        // Rounded, open arcs leave the kart visible. Lock adds four inward
        // ticks as a second cue on top of the colour change.
        static Texture2D Sight(bool locked)
        {
            const int size=128;
            var pixels=new Color32[size*size];
            var centre=Vector2.one*63.5f;
            for(int pass=0;pass<2;pass++)
            {
                Color tint=pass==0?Ink:locked?Mint:White;
                float radius=pass==0?7:3.6f;
                for(int i=0;i<4;i++)
                {
                    float axis=i*Mathf.PI*.5f;
                    if(locked)
                    {
                        var dir=new Vector2(Mathf.Cos(axis),Mathf.Sin(axis));
                        Stroke(pixels,size,centre+dir*34,centre+dir*53,radius,tint);
                    }
                    Vector2 previous=default;
                    for(int n=0;n<=12;n++)
                    {
                        float angle=axis+(18+4.5f*n)*Mathf.Deg2Rad;
                        var point=centre+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*45;
                        if(n>0)Stroke(pixels,size,previous,point,radius,tint);
                        previous=point;
                    }
                }
                Stroke(pixels,size,centre,centre,radius+1,tint);
            }
            return Bake(pixels,size,size);
        }

        static Texture2D HitFlash()
        {
            const int size=96;
            var pixels=new Color32[size*size];
            var centre=Vector2.one*47.5f;
            for(int pass=0;pass<2;pass++)
                for(int i=0;i<4;i++)
                {
                    var d=new Vector2((i&1)==0?-1:1,(i&2)==0?-1:1);
                    Stroke(pixels,size,centre+d*10,centre+d*25,pass==0?7:4,pass==0?Ink:White);
                }
            return Bake(pixels,size,size);
        }

        readonly SimKart[] acquired = new SimKart[4];
        readonly float[] acquiredAt = new float[4];

        // Bracket the actual driver, separate from the lead point. The
        // closing animation plays once on acquisition, even during a burst.
        void TargetFrame(SimRace sim,SimKart k,SimKart target,int index,Rect pane,float s)
        {
            if(acquired[index]!=target)
            {
                acquired[index]=target;
                acquiredAt[index]=sim.Time;
            }
            if(target==null || k.Find==0 || SimRace.Melee(k.Find) || k.Find==SimRace.Zap)return;
            var p=new Vector3(target.X,target.Y+1.55f,target.Z);
            var view=world.View(index).WorldToViewportPoint(p);
            if(view.z<=0)return;
            float x=pane.x+view.x*pane.width, y=pane.yMax-view.y*pane.height;
            float distance=Vector3.Distance(p,new Vector3(k.X,k.Y+1.6f,k.Z));
            float radius=(43+Mathf.Clamp(530/view.z,0,38)+23*Mathf.Clamp01(1-(sim.Time-acquiredAt[index])/.16f))*s;
            if(x-radius<pane.x || x+radius>pane.xMax || y-radius<pane.y || y+radius>pane.yMax)return;
            for(int j=0;j<4;j++)
            {
                float dx=(j&1)==0?-1:1, dy=(j&2)==0?-1:1;
                float u=x+dx*radius, v=y+dy*radius;
                for(int pass=0;pass<2;pass++)
                {
                    float h=(pass==0?3:1.6f)*s;
                    var color=pass==0?Ink:Mint;
                    Box(u-h-(dx>0?12*s:0),v-h,12*s+2*h,2*h,color);
                    Box(u-h,v-h-(dy>0?12*s:0),2*h,12*s+2*h,color);
                }
            }
            if(y-radius-36*s>pane.y)
                Label(block,captions.Target.Show(Mathf.RoundToInt(distance),k.MouseAim?"":"LOCK  "," m"),x,y-radius-18*s,18*s,Mint,2*s);
        }

        void Reticle(SimRace sim,SimKart k,SimKart target,int index,Rect pane,float s)
        {
            if(sim.Time-k.TossedAt<SimRace.TossDuration)return;
            TargetFrame(sim,k,target,index,pane,s);
            var aim=sim.Lead(k,target);
            var view=world.View(index).WorldToViewportPoint(new Vector3(aim.X,aim.Y,aim.Z));
            if(view.z<=0)return;
            bool locked=target!=null;
            float pulse=Mathf.Clamp01(1-(sim.Time-k.PulseAt)/.14f);
            float bloom=k.Find==2?37:k.Find==SimRace.Sniper?29:14;
            float size=((locked?72:78)+bloom*pulse*pulse)*s;
            float half=size*.5f;
            float x=Mathf.Clamp(pane.x+view.x*pane.width,pane.x+half,pane.xMax-half);
            float y=Mathf.Clamp(pane.yMax-view.y*pane.height,pane.y+half,pane.yMax-half);
            GUI.DrawTexture(new Rect(x-half,y-half,size,size),locked?lockSight:sight);
            int level=k.FeedbackSince(sim.Tick-31);
            Color tint=level==3?Red:level==2?Spark[1]:Gold;
            pulse=Mathf.Clamp01(1-(sim.Time-k.ConfirmedAt)/(level>1?.28f:.17f));
            if(pulse>0)
            {
                float burst=((level>1?105:85)-32*pulse)*s;
                tint.a=Mathf.Min(1,pulse*3);
                GUI.DrawTexture(new Rect(x-burst*.5f,y-burst*.5f,burst,burst),hitFlash,
                    ScaleMode.StretchToFill,true,0,tint,0,0);
            }
            if(level>1)
            {
                string msg=level==2?"ARMOR BREAK":k.EjectedDriver?"EJECTED":"DOWN";
                float cx=Mathf.Clamp(x,pane.x+113*s,pane.xMax-113*s);
                float cy=Mathf.Min(y+84*s,pane.yMax-34*s);
                Tag(cx-104*s,cy-17*s,208*s,34*s,Ink);
                Label(block,msg,cx,cy,21*s,level==2?Spark[1]:White);
            }
        }

        static Texture2D GunPin()
        {
            const int size=96;
            var pixels=new Color32[size*size];
            void Line(float x,float y,float u,float v,float r,Color32 tint)=>
                Stroke(pixels,size,new Vector2(x,y),new Vector2(u,v),r,tint);
            for(int outline=2;outline>=0;outline--)
            {
                Color32 tint=outline==2?Ink:outline==1?White:Gold;
                int pad=outline*3;
                Line(36,51,23,23,10+pad,tint);
                Line(21,60,61,60,12+pad,tint);
                Line(56,60,81,60,7+pad,tint);
                Line(78,55,78,65,6+pad,tint);
            }
            Line(25,64,53,64,3,White);
            Line(25,25,31,39,4,Ink);
            Line(63,55,63,65,2,Ink);
            return Bake(pixels,size,size);
        }

        void PickupMarker(SimRace sim,SimKart k,int index,Rect pane,float s)
        {
            var pickup=sim.NearestFind(k);
            if(pickup==null)return;
            Camera camera=world.View(index);
            var destination=new Vector3(pickup.X,pickup.Y+(pickup.Indoor?6.1f:3.5f),pickup.Z);
            var view=camera.WorldToViewportPoint(destination);
            float dx=pickup.X-k.X,dz=pickup.Z-k.Z;
            float meters=Mathf.Sqrt(dx*dx+dz*dz);
            float edge=112*s;
            float offset=(view.x-.5f)*pane.width;
            bool outside=view.z<=0||Mathf.Abs(offset)>pane.width*.5f-edge;
            float direction=Mathf.Sign(view.z<0?-offset:offset);
            float x=outside?pane.center.x+direction*(pane.width*.5f-edge):pane.center.x+offset;
            float y=outside?pane.center.y:Mathf.Clamp(pane.yMax-pane.height*view.y-90*s,
                pane.y+139*s,pane.center.y);
            // Keep the marker below the map/clock in narrow split views.
            if(x>pane.xMax-326*s)y=Mathf.Max(y,pane.y+325*s);
            y+=4*s*Mathf.Sin(sim.Time*4);
            float size=65*s;
            GUI.DrawTexture(new Rect(x-size/2,y-size/2,size,size),gunPin);
            if(outside)
                Label(block,direction<0?"<":">",x+direction*56*s,y,40*s,Gold,3*s);
            Tag(x-91*s,y+31*s,182*s,43*s,Ink);
            Label(condensed,captions.Pickup.Show(Mathf.CeilToInt(meters),"PICKUP  "," m"),x,y+51*s,29*s,Gold);
        }

        void OnFoot(SimRace sim,SimKart k,SimKart down,int index,float x,float y,float s)
        {
            if(sim.Time-k.TossedAt<SimRace.TossDuration)return;
            var target=down??sim.HijackTarget(k);
            int device=controls.ActiveDevice[index];
            string key=device>0?"B":device==Controls.Arrows?"R CTRL":"L CTRL";
            int enter=device>0?0:device==Controls.Arrows?1:2;
            bool near=sim.CanRemount(k);
            if(target!=null)
            {
                string action=down!=null?lootPrompts[down.Id]:target.Walking?"TAKE KART":stealPrompts[target.Id];
                Tag(x-229*s,y-68*s,458*s,62*s,Ink);
                Tag(x-225*s,y-64*s,118*s,54*s,Gold);
                Label(block,key,x-166*s,y-38*s,23*s,Ink);
                Label(race,action,x+56*s,y-39*s,31*s,White);
            }
            if(near)Label(block,Board[enter],x,y-(target==null?41:94)*s,27*s,Spark[1],3*s);
            else if(target==null)
            {
                if(sim.SpareTarget(k)!=null)
                    Label(block,TakeSpare[enter],x,y-41*s,27*s,Gold,3*s);
                else if(k.MissedGate)
                    Label(block,"RESET   R / VIEW",x,y-41*s,27*s,Gold,3*s);
                else
                {
                    var p=k.Parked??sim.NearestSpare(k);
                    if(p!=null)Needle(k.Parked==null?"Spare   ":"Kart   ",p.X-k.X,p.Z-k.Z,k.Heading,x,y,s);
                }
            }
        }

        void Needle(string label,float dx,float dz,float headingRad,float x,float y,float s)
        {
            float heading=Mathf.Atan2(dx,dz)-headingRad;
            float meters=Mathf.Sqrt(dx*dx+dz*dz);
            // A rotating needle remains useful even where map pins overlap.
            var centre=new Vector2(x-108*s,y-30*s);
            var old=Rotate(Mathf.Cos(heading),Mathf.Sin(heading),centre);
            Label(block,"^",centre.x,centre.y+4*s,42*s,Gold,3*s);
            GUI.matrix=old;
            Label(race,captions.Needle.Show(Mathf.RoundToInt(meters),label," m"),x+18*s,y-31*s,34*s,White,3*s);
        }

        void FinalOrder(SimRace sim, SimKart player, float x, float y, float s)
        {
            for(int i=0;i<sim.Order.Length;i++)
            {
                var driver=sim.Karts[sim.Order[i]];
                float row=y+i*49*s;
                bool mine=player==driver;
                Tag(x,row,206*s,45*s,mine?Gold:Ink);
                Label(block,Number(i+1),x+21*s,row+22*s,24*s,mine?Ink:White);
                Badge(driver.Id,new Vector2(x+61*s,row+22*s),21*s,false);
                Label(condensed,roster.Drivers[driver.Id].Name,x+141*s,row+22*s,26*s,mine?Ink:White);
            }
        }

        void Panel(SimRace sim, SimKart k, int index, int seats, bool rear, bool waiting, Rect pane)
        {
            float s = Mathf.Min(pane.height / 900, pane.width / 1120);
            float x = pane.x + 30*s, top = pane.y + 30*s;
            float right = pane.xMax - 30*s, bottom = pane.yMax - 30*s;
            Color color = paint[k.Id];
            if (seats > 1)
            {
                Tag(x,top,217*s,59*s,Ink);
                Tag(x,top,78*s,59*s,color);
                Label(block,Players[index],x+39*s,top+29*s,30*s,White,2*s);
                Label(condensed,driverNames[k.Id],x+135*s,top+29*s,35*s,White);
            }
            else
            {
                Tag(x,top,217*s,59*s,Ink);
                DrawClock(k.Finished >= 0 ? k.Finished : sim.Time,x+108*s,top+28*s,42*s);
            }

            float coin = x + 237*s;
            // Keep both coin benefits together, even with a four-digit
            // payout beside Tokyo's drift goal in a portrait split pane.
            Tag(coin-11*s,top,236*s,59*s,Ink);
            Box(coin,top+8*s,39*s,44*s,Ink,21*s);
            Box(coin+4*s,top+12*s,31*s,36*s,Gold,16*s);
            Box(coin+15*s,top+18*s,8*s,23*s,RGB(0xe07b09),4*s);
            Label(block,Digits[k.Coins],coin+76*s,top+29*s,33*s,Gold,3*s);

            bool speedBonus=!k.Running && k.Coins>0;
            if(speedBonus)
                Label(condensed,CoinBonuses[k.Coins],
                    coin+164*s,top+(sim.Trial?29:14)*s,26*s,Gold);
            if(!sim.Trial)
                Label(condensed,captions.Cash.Show(k.CollectedCoins*SimWallet.CoinValue,"+$"),
                    coin+164*s,top+(speedBonus?42:29)*s,27*s,Mint);
            if (seats != 3)
            {
                float size = s * 275;
                Map(sim,k,index,right-size,top-10*s,size);
            }
            if(!sim.Trial && sim.Karts[sim.Order[0]].Lap==3)
                FinalOrder(sim,k,x,top+286*s,s);
            bool equipped=k.Running && !k.Down && k.Find>=0;
            var target=equipped && !rear && !k.Rolling ? sim.BadgeTarget(k) : null;
            if(equipped)BadgePanel(sim,k,target,index,x+11*s,top+84*s,s);
            else if(!k.Running&&!k.Down)
            {
                float rx=seats==3?right-135*s:x+11*s, ry=top+(seats==3?8:84)*s;
                NextPrize(k,sim.Time,rx+(seats==3?-111:149)*s,ry+10*s,s);
                Reel(k,sim.Time,rx,ry,s);
            }

            if (!sim.Trial)
            {
                Color place = k.Place == 1 ? Gold : White;
                Label(race,Number(k.Place),x + 48*s,bottom - 68*s,163*s,place,7*s);
                Label(race,Ordinal[k.Place],x + 140*s,bottom - 121*s,49*s,place,4*s);
            }
            float lap = x + (sim.Trial ? 85 : 173)*s;
            Tag(lap-86*s,bottom-56*s,172*s,56*s,Ink);
            Label(condensed,Laps[k.Lap],lap,bottom-29*s,41*s,White);
            Tag(lap-74*s,bottom-91*s,144*s,35*s,Ink);
            Label(block,engineLabel,lap,bottom-74*s,22*s,sim.EngineCC==200?Gold:Mint);

            var nearbyLoot = k.Running && !k.Down && k.Finished<0 ? sim.LootTarget(k) : null;
            if(!sim.Trial && k.Finished<0)Condition(sim,k,nearbyLoot,index,pane,right,bottom,s);
            if(k.Finished<0 && !k.Down && (k.Running||k.Offroad))
            {
                string status=k.Rolling?"DODGE ROLL":k.Sliding?"SLIDE":k.Sprinting?"SPRINT":
                    k.GridStart?"RUN TO KART":k.Walking?"ON FOOT":k.Running?"FIND A RIDE":"OFF ROAD";
                float baseline=bottom-(sim.Trial?0:119)*s;
                Tag(right-225*s,baseline-153*s,224*s,44*s,Ink);
                if(k.Running && Time.unscaledTime<controls.DistanceNoticeUntil[index])
                {
                    var view=controls.FootDistance[index];
                    Label(condensed,view==FootView.Far?"CAMERA  FAR":view==FootView.Close?"CAMERA  CLOSE":"CAMERA  STANDARD",
                        right-113*s,baseline-131*s,26*s,Mint);
                }
                else Label(block,status,right-113*s,baseline-131*s,22*s,k.Running?Gold:RGB(0xff9854));
            }
            if(k.Damage>0)DamagePips(right-221*s,bottom-(k.Running||k.Offroad?301:251)*s,s,k.Damage);
            if(k.Running)
            {
                if(!k.Down && k.Finished<0)FootControls(sim,k,index,right,bottom,s);
            }
            else
            {
                bool boost = sim.Time >= 0 && k.Boost > sim.Time && !k.Braking;
                int mph = Mathf.RoundToInt(Mathf.Abs(k.Speed) / SimRace.MpsPerMph);
                Color speed = boost ? Spark[1] : k.Offroad ? RGB(0xff9954) : White;
                Label(race,k.Reversing?captions.Reverse.Show(mph,"−"):Number(mph),right-(mph < 100 ? 126 : 148)*s,bottom-56*s,88*s,speed,5*s);
                Tag(right-64*s,bottom-96*s,62*s,37*s,Ink);
                Label(block,k.Reversing?"R":Gears[k.Gear],right-33*s,bottom-78*s,26*s,k.Revs>.94f?Gold:White);
                Label(condensed,"MPH",right-33*s,bottom-42*s,36*s,White,3*s);
                Tag(right-227*s,bottom-11*s,227*s,11*s,Ink);
                Tag(right-225*s,bottom-9*s,223*s*Mathf.Clamp01(k.Speed/k.TopSpeed),7*s,boost ? Spark[1] : color);
            }

            if(!waiting && k.Walking && !k.GridStart && !k.Down && k.Find<0 && k.Finished<0)PickupMarker(sim,k,index,pane,s);
            bool safe=sim.InSafeZone(k);
            if(!waiting && !rear && equipped && !safe && k.Find==SimRace.Zap && k.Finished<0)
                TaserLock(sim,target,index,pane,s);
            if(!waiting && !rear && equipped && !k.Rolling && (!SimRace.Deployable(k.Find) ||
                k.Find==SimRace.SnapHook || k.Find==SimRace.Grapple || k.Find==SimRace.SmokeGrenade) &&
                !safe && k.Finished<0 && !sim.Complete)
                Reticle(sim,k,target,index,pane,s);
            if(!waiting && k.Down)CrawlStatus(sim,k,pane.center.x,bottom,s);
            else if(!waiting && k.Running && k.Finished<0)OnFoot(sim,k,nearbyLoot,index,pane.center.x,bottom-26*s,s);
            else if(!waiting)
            {
                if(k.Exploring&&k.Finished<0)
                {
                    var exit=sim.Sample(k.Distance,0,k.Cut);
                    float dx=exit.X-k.X,dz=exit.Z-k.Z;
                    if(dx*dx+dz*dz>45*45)
                        Needle("Track   ",dx,dz,k.Heading,pane.center.x,bottom-26*s,s);
                }
                else if(k.MissedGate && k.Finished<0)
                    Label(condensed,"MISSED GATE   •   R / VIEW",pane.center.x,bottom-41*s,29*s,White,3*s);
                else if(k.Finished<0)Charge(k,sim,pane.center.x,bottom-26*s,s);
                bool lowerGuide=sim.Track.Id==SimRace.Tokyo || pane.width<1380*s;
                Guide(sim,k,rear,pane.center.x,top+(lowerGuide?65*s:0),s);
            }
            if(!waiting && k.Finished<0)
            {
                if(sim.Track.Id==SimRace.Tokyo)
                {
                    float tx=Mathf.Max(pane.center.x,pane.x+629*s);
                    bool complete=k.DriftMeters>=SimRace.DriftGoal;
                    Tag(tx-124*s,top,248*s,47*s,Ink);
                    Label(condensed,complete?"DRIFT COMPLETE":DriftProgress[(int)k.DriftMeters],
                        tx,top+21*s,30*s,complete?Mint:Gold);
                    Tag(tx-124*s,top+45*s,248*s*k.DriftMeters/SimRace.DriftGoal,6*s,Mint);
                }
                bool approaching=sim.LeMans && !k.Running && !k.Exploring &&
                    sim.Wrap(-k.Distance)<140 && (k.Hull<SimKart.MaxHull || k.Health<SimKart.MaxHealth);
                if(safe || approaching || k.GridStart)
                {
                    string tip=k.GridStart?"SAFE   /   RUN FORWARD TO YOUR CAR":
                        sim.InPit(k)?(k.PitTicks>=SimRace.PitDuration?"PIT   /   READY":k.Speed>3?"PIT   /   STOP TO REPAIR":
                        "REPAIR   "+((SimRace.PitDuration-k.PitTicks)*SimRace.Dt).ToString("0.0")+"s"):
                        approaching?"PIT LEFT   /   STOP AFTER LINE":"SAFE ZONE";
                    Tag(pane.center.x-215*s,bottom-177*s,430*s,45*s,Ink);
                    Label(condensed,tip,pane.center.x,bottom-156*s,29*s,safe?Mint:Gold);
                }
            }
            Call(sim,k,waiting,pane,s);
        }

        public void Draw(SimRace sim, SimKart[] local, bool[] rear, bool waiting, float screenWidth)
        {
            int seats = local.Length;
            int columns = seats > 2 || (seats == 2 && screenWidth >= 1260) ? 2 : 1;
            int rows = seats > 2 || (seats == 2 && columns == 1) ? 2 : 1;
            float w = screenWidth / columns, h = 900f / rows;
            Color old = GUI.color;
            GUI.color = White;
            if (engineLabel == null) engineLabel = sim.EngineCC + "cc";
            ProjectPins(sim.Karts);
            for (int i = 0; i < seats; i++)
            {
                Rect bounds = new Rect(i % columns * w, i / columns * h, w, h);
                BeginCaptions(i);
                Panel(sim,local[i],i,seats,rear[i],waiting,bounds);
            }
            if (seats == 3)
            {
                BeginCaptions(3);
                Standings(sim,local,new Rect(w,h,w,h));
            }
            if (columns == 2) Box(w-2,0,4,900,Ink);
            if (rows == 2) Box(0,h-2,screenWidth,4,Ink);
            GUI.color = old;
        }
    }
}
