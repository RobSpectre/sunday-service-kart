using System;
using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // Draw inside ServiceKart's 900-unit OnGUI matrix. All per-seat positions
    // come from the same simulation tick as the cameras.
    sealed partial class RaceHUD : IDisposable
    {
        const int MapSize = 512, PlateWidth = 128, PlateHeight = 48;
        static readonly Color Ink = RGB(0x07152f), Navy = RGB(0x102b59), Gold = RGB(0xffda19);
        static readonly Color White = Color.white, Mint = RGB(0x24ffbc);
        static readonly Color[] Spark = { White, RGB(0x49eaff), RGB(0xff9c1a), RGB(0xff60cc), Gold };
        static string Ordinal(int n) => n%100 > 10 && n%100 < 14 ? "th" : n%10 == 1 ? "st" : n%10 == 2 ? "nd" : n%10 == 3 ? "rd" : "th";
        // Radii in map pixels. A dozen rivals still leave the road visible.
        const float LocalPin = 38, RivalPin = 23;
        readonly Roster roster;
        readonly Texture2D[] drivers = new Texture2D[SimRace.DriverCount];
        readonly Color[] paint = new Color[SimRace.DriverCount];
        readonly GUIStyle block = Face("bungee"), race = Face("racing-sans-one"), condensed = Face("barlow-condensed");
        readonly Texture2D map, plate, badges, checks;
        readonly Texture2D[] guides = new Texture2D[2];
        readonly Vector2[] pins = new Vector2[SimRace.GridSize], dots = new Vector2[SimRace.GridSize];
        readonly Vector2[,] displacement = new Vector2[4,SimRace.GridSize];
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
                paint[i] = world.PaintColor(i);
                driverNames[i] = roster.Drivers[i].Name.ToUpperInvariant();
            }

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            foreach (SimPoint p in track.Path)
            {
                Vector2 pos = new Vector2(p.X, p.Z);
                min = Vector2.Min(min, pos);
                max = Vector2.Max(max, pos);
            }
            center = (min + max) / 2;
            mapScale = MapSize * .79f / Mathf.Max(max.x - min.x, max.y - min.y, 1);
            map = Once("map " + track.Id, () => BakeMap(track));
            badges = Once("badges", BakeBadges);
            checks = Once("checks", Checkerboard);
            PrizeIcons.Bake();
            burst = Once("burst", BakeBurst);
            foam = Once("foam", BakeFoam);
            plate = Once("plate", BakePlate);
            guides[0] = Once("right", () => Arrow(Mint, new Vector2(21,10), new Vector2(21,83),
                new Vector2(21,35), new Vector2(69,78), new Vector2(44,78),
                new Vector2(69,78), new Vector2(69,53)));
            guides[1] = Once("back", () => Arrow(Spark[2], new Vector2(16,14), new Vector2(16,46), new Vector2(23,54),
                new Vector2(75,54), new Vector2(53,76), new Vector2(75,54), new Vector2(53,32)));
        }

        // Painted once and kept for every race after it.
        static readonly Dictionary<string,Texture2D> painted = new Dictionary<string,Texture2D>();
        static Texture2D Once(string name, Func<Texture2D> paint)
        {
            if (!painted.TryGetValue(name, out var picture) || !picture) painted[name] = picture = paint();
            return picture;
        }

        // Slanted, glossed number plates, shared by every driver and callout.
        static Texture2D BakePlate()
        {
            var pixels = new Color32[PlateWidth * PlateHeight];
            for (int y = 0; y < PlateHeight; y++)
                for (int x = 0; x < PlateWidth; x++)
                {
                    int across = x - y / 4;
                    if (across < 0 || across > 115) continue;
                    byte tone = (byte)(y < 5 ? 195 : y < 25 ? 230 : 255);
                    pixels[PlateWidth * y + x] = new Color32(tone,tone,tone,255);
                }
            return Bake(pixels, PlateWidth, PlateHeight);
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
            if(stars)UnityEngine.Object.Destroy(stars);
            foreach (var texture in wings) UnityEngine.Object.Destroy(texture);
            DisposeShow();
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
                        float width = (a || b ? LocalPin+RivalPin : 2*RivalPin) + 2;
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
                    dots[i].x = Mathf.Clamp(p.x,RivalPin+2,MapSize-RivalPin-2);
                    dots[i].y = Mathf.Clamp(p.y,RivalPin+2,MapSize-RivalPin-2);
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
            AircraftPins(sim,origin,scale);
            for (int i = 0; i < count; i++)
                if (sim.Karts[i] != player) Badge(sim.Karts[i].Id, origin + dots[i]*scale, scale*RivalPin, false);
            if (player != null)
            {
                Vector2 p = origin + dots[player.Seat]*scale;
                Badge(player.Id, p, scale*LocalPin, true);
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
            if(sim.Arena!=null)ArenaMap(sim,null,pane.x+pane.width*.26f-size/2,pane.center.y-size/2,size);
            else Map(sim,null,3,pane.x+pane.width*.26f-size/2,pane.center.y-size/2,size);
            float width = pane.width*.43f;
            float left = pane.x + .54f*pane.width;
            float step = Mathf.Min(60*s,(pane.height-16*s)/sim.Order.Length), half = step*.45f;
            for (int i = 0; i < sim.Order.Length; i++)
            {
                SimKart k = sim.Karts[sim.Order[i]];
                float y = pane.center.y + (i - (sim.Order.Length-1)*.5f) * step;
                int p = Array.IndexOf(local,k);
                Tag(left,y-half,width,2*half,p >= 0 ? RGB(0x24508f) : Navy);
                Tag(left,y-half,62*s,2*half,paint[k.Id]);
                Label(race,Number(k.Place),left+30*s,y,Mathf.Min(39*s,1.6f*half),White,2*s);
                Badge(k.Id,new Vector2(left+88*s,y),half*.96f,false);
                Label(condensed,roster.Drivers[k.Id].Name,left+width*.59f,y,Mathf.Min(31*s,1.7f*half),White);
                Label(block,p>=0?Players[p]:sim.IsBot(k)?"BOT":"HUMAN",left+width-42*s,y,Mathf.Min(19*s,1.2f*half),sim.IsBot(k)?Gold:Mint,0,78*s);
            }
        }

        static void Sign(Texture2D arrow, float side, float x, float y, float size)
        {
            Rect rect = new Rect(x-size/2,y,size,size);
            GUI.DrawTextureWithTexCoords(rect,arrow,side < 0 ? new Rect(1,0,-1,1) : new Rect(0,0,1,1));
        }

        bool Guide(SimRace sim, SimKart k, bool rear, float x, float y, float s)
        {
            if (rear) { Label(block,"REAR",x,y+26*s,29*s,White,3*s); return true; }
            if (k.Running || k.Exploring || k.Cut >= 0 || k.Finished >= 0) return false;
            foreach (var cut in sim.Track.Cuts)
            {
                float gap = sim.Wrap(cut.Start - k.Distance);
                if (gap > 83) continue;
                Sign(guides[0],cut.Lane,x,y,81*s);
                Label(condensed,captions.Shortcut.Show(Mathf.CeilToInt(gap),""," m"),x,y+92*s,29*s,White,3*s);
                return true;
            }
            var now = sim.Sample(k.Distance + 9);
            var ahead = sim.Sample(k.Distance + 44);
            float bend = now.DZ*ahead.DX - now.DX*ahead.DZ;
            if (Mathf.Abs(bend) <= .57f) return false;
            Sign(guides[1],bend,x,y,81*s);
            return true;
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
                if (sim.Arena!=null || k.Gunner) return;
                if (time < 0 && k.RocketReady)
                    Label(race,"HOLD GAS!",x,y+120*s,36*s,Mint,4*s);
                else if (sim.RocketWindow && !k.GasDown)
                    Label(race,"GAS NOW!",x,y+120*s,36*s,Gold,4*s);
                return;
            }
            if (k.Finished >= 0)
            {
                Tag(x-183*s,y-40*s,366*s,80*s,Ink);
                if (captions.Finish == null) captions.Finish = "FINISH!  " + Clock(k.Finished);
                Label(race,captions.Finish,x,y,46*s,Gold);
            }
            else if (k.MessageUntil > time && !string.IsNullOrEmpty(k.Message))
            {
                float pop = Mathf.Clamp01((k.MessageUntil-time-.61f)*4.4f);
                // Share the top slot with turn and station prompts, keeping
                // the horizon clear even while a child holds the paint button.
                Label(race,k.Message,x,pane.y+65*s,(35+5*pop)*s,k.Hit > time ? RGB(0xff905d) : Gold,3*s,332*s);
            }
        }

        void HealthBar(string label,int value,float x,float y,float s,Color tint)
        {
            int hp=Mathf.Clamp(value,0,100);
            if(hp<=25)tint=Spark[2];
            Label(condensed,label,x+58*s,y,27*s,White);
            Box(x+113*s,y-9*s,157*s,18*s,Navy,7*s);
            if(hp>0)Box(x+113*s,y-9*s,1.57f*hp*s,18*s,tint,7*s);
            Label(block,Number(hp),x+306*s,y,24*s,tint);
        }

        void Health(SimRace sim,SimKart k,float x,float y,float s,float room)
        {
            Box(x,y,346*s,(82+room)*s,Ink,20*s);
            PaintLoad(sim,k,x,y+94*s,s,room);
            HealthBar("Driver HP",k.DriverHP,x,y+23*s,s,Mint);
            HealthBar("Kart HP",k.KartHP,x,y+59*s,s,Spark[1]);
            float age=sim.Time-k.TaggedAt;
            if(age>=0 && age<.42f)
            {
                float size=(44+15*Mathf.Sin(age*8))*s;
                GUI.DrawTexture(new Rect(x+343*s-size/2,y+41*s-size/2,size,size),
                    world.Splat,ScaleMode.StretchToFill,true,0,Spark[2],0,0);
            }
        }

        // Briefly show the same two colours above a freshly tagged racer.
        // Viewport coordinates work for both native and scaled split cameras.
        void TaggedRacers(SimRace sim,SimKart player,int index,Rect pane,float s)
        {
            var camera=world.View(index);
            foreach(var k in sim.Karts)
            {
                if(k==player || sim.CrewBattle && k.Seat/2==player.Seat/2 || k.Finished>=0 || k.Respawn!=0)continue;
                bool recent=sim.Time-k.TaggedAt<=1.25f;
                if(!recent && (sim.Arena!=null || k.Gunner))continue;
                if(sim.Arena!=null && !sim.Reachable(player,k.X,k.Y,k.Z))continue;
                var at=camera.WorldToViewportPoint(world.MeterPosition(k));
                if(at.z<3 || at.z>62)continue;
                float x=pane.x+at.x*pane.width,y=pane.yMax-at.y*pane.height;
                if(x<pane.x+60*s || x>pane.xMax-60*s || y<pane.y+158*s || y>pane.yMax-178*s)continue;
                if(y<pane.y+285*s && (x<pane.x+442*s || x>pane.xMax-364*s))continue;
                if(sim.Arena==null && at.z<38 && sim.Reachable(player,k.X,k.Y,k.Z))
                {
                    Tag(x-58*s,y-39*s,116*s,27*s,Ink);
                    Label(block,sim.IsBot(k)?"BOT":"HUMAN",x,y-25*s,18*s,sim.IsBot(k)?Gold:Mint);
                }
                if(!recent)continue;
                Box(x-54*s,y-10*s,108*s,(k.Running?20:31)*s,Ink,8*s);
                int health=k.Piloting?sim.Aircraft[k.Aircraft].HP:k.DriverHP;
                if(health>0)Box(x-48*s,y-4*s,.96f*health*s,8*s,Mint,3*s);
                if(!k.Running && k.KartHP>0)Box(x-48*s,y+7*s,.96f*k.KartHP*s,8*s,Spark[1],3*s);
            }
        }

        void PrizeButton(SimRace sim,SimKart k,int index,float right,float bottom,float s)
        {
            float x=right-334*s, y=bottom-84*s;
            Box(x,y,334*s,82*s,Ink,22*s);
            if(k.Item<0)
            {
                seenItem[index]=-1;
                Box(x+9*s,y+9*s,62*s,64*s,Navy,15*s);
                Label(block,"?",x+40*s,y+41*s,30*s,Gold);
                Label(race,"Find a ? block",x+200*s,y+25*s,32*s,White,0,225*s);
                Label(condensed,"Drive through a block",x+200*s,y+58*s,25*s,Gold,0,215*s);
            }
            else PrizeFace(sim,k,index,x,y,s,PaintKey(index),k.Item==9 || sim.Trial?
                (k.Peppers==3?"3 boosts":k.Peppers==2?"2 boosts":"1 boost"):"Tap to use");
            if(k.ReserveItem<0)return;
            Box(right-320*s,y-102*s,320*s,46*s,Ink,16*s);
            bool rolling=k.ReserveReady>sim.Time;
            int next=rolling?SimRace.ReelFace(sim.Tick/5+5,k.Lap):k.ReserveItem;
            Label(block,"NEXT",right-281*s,y-79*s,16*s,Mint);
            Picture(next,right-208*s,y-82*s,68*s);
            Label(condensed,rolling?"?":SimRace.ItemNames[k.ReserveItem],right-90*s,y-79*s,26*s,White,0,160*s);
        }

        void PaintSight(SimKart k,int index,Rect pane,float s)
        {
            if(k.Gun==0 && !k.Piloting || k.Flying || k.Falling)return;
            bool locked=k.Piloting?k.AirLocked:k.PaintLocked;
            var camera=world.View(index);
            var aim=k.PaintSight;
            var point=camera.WorldToViewportPoint(new Vector3(aim.X,aim.Y,aim.Z));
            if(point.z<=0 || point.x<0 || point.x>1 || point.y<0 || point.y>1)return;
            float x=pane.x+point.x*pane.width, y=pane.yMax-point.y*pane.height;
            float radius=(locked?10:13)*s;
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;
                float u=x+radius*Mathf.Sin(a), v=y+radius*Mathf.Cos(a);
                Box(u-5*s,v-5*s,10*s,10*s,Ink,5*s);
                Box(u-3*s,v-3*s,6*s,6*s,locked?Gold:White,3*s);
            }
            Box(x-5*s,y-5*s,10*s,10*s,Ink,5*s);
            Box(x-3*s,y-3*s,6*s,6*s,Mint,3*s);
        }

        // The prize a driver on foot is carrying, above the paint button.
        void FootPrize(SimRace sim,SimKart k,int index,float right,float bottom,float s)
        {
            if(k.Item<0)return;
            bool rolling=k.Ready>sim.Time;
            int device=Device(index);
            string key=k.Gun==0?PaintKey(index):device>0?"LB":KeyBindings.Label(device,DriveKey.Throw);
            float x=right-334*s, y=bottom-256*s;
            Box(x,y,334*s,56*s,Ink,19*s);
            int face=rolling?SimRace.ReelFace(sim.Tick/5,k.Lap):k.Item;
            Picture(face,x+41*s,y+24*s,76*s,rolling?0:.05f*Mathf.Sin(sim.Time*2.7f));
            float cap=(key.Length>2?58:44)*s;
            Box(x+82*s,y+9*s,cap,38*s,rolling?Navy:Gold,12*s);
            Label(block,rolling?"?":key,x+82*s+cap*.5f,y+27*s,(key.Length>2?14:22)*s,rolling?Gold:Ink);
            float left=x+90*s+cap,room=x+326*s-left;
            Label(race,SimRace.ItemNames[face],left+room*.5f,y+(k.ReserveItem<0?28:20)*s,27*s,rolling?Mint:White,0,room);
            if(k.ReserveItem>=0)
                Label(condensed,"Next  "+(k.ReserveReady>sim.Time?"?":SimRace.ItemNames[k.ReserveItem]),
                    left+room*.5f,y+43*s,20*s,Mint,0,room);
        }

        static string NearestBlaster(SimRace sim,SimKart k)
        {
            float best=float.MaxValue, turn=0;
            foreach(var stand in sim.GunPickups)
            {
                float x=stand.At.X-k.X, z=stand.At.Z-k.Z, d=x*x+z*z;
                if(d>=best)continue;
                best=d;
                turn=Mathf.DeltaAngle(k.Heading*Mathf.Rad2Deg,Mathf.Atan2(x,z)*Mathf.Rad2Deg);
            }
            return Mathf.CeilToInt(Mathf.Sqrt(best))+" m "+(Mathf.Abs(turn)<40?"ahead":Mathf.Abs(turn)>140?"behind you":
                turn<0?"to your left":"to your right");
        }

        void PaintButton(SimRace sim,SimKart k,int index,float right,float bottom,float s)
        {
            float age=sim.Time-k.ConfirmedAt;
            float pulse=age>=0 && age<.32f?Mathf.Sin(Mathf.PI*age/.32f):0;
            float radius=(49+10*pulse)*s;
            float x=right-296*s, y=bottom-43*s;
            var color=paint[k.Id];
            string key=PaintKey(index);
            Box(x-38*s,y-41*s,334*s,82*s,Ink,24*s);
            // Enlarge briefly on every successful tag, without covering the road.
            GUI.DrawTexture(new Rect(x-radius,y-radius,2*radius,2*radius),world.Splat,
                ScaleMode.StretchToFill,true,0,color,0,0);
            Label(block,Number(k.PaintTags),x,y,(28+4*pulse)*s,White,3*s);
            if(k.Gun==0)
            {
                Label(race,"Find a blaster!",x+160*s,y-15*s,31*s,Gold);
                Label(condensed,NearestBlaster(sim,k),x+160*s,y+16*s,25*s,White);
                return;
            }
            Label(condensed,SimRace.GunName(k.Gun),x+126*s,y-8*s,29*s,White,0,151*s);
            Box(x+211*s,y-26*s,74*s,52*s,Gold,14*s);
            Label(block,key,x+248*s,y-1*s,(key=="ENTER"?16:26)*s,Ink);
            float ready=Mathf.Clamp01((sim.Tick-k.LastPulseTick)/(float)SimRace.GunCooldown(k.Gun));
            Box(x+52*s,y+16*s,148*s,9*s,Navy,4*s);
            if(ready>0)Box(x+52*s,y+16*s,148*s*ready,9*s,PaintMarkerArt.Accent(k.Gun),4*s);
        }

        void RideHint(SimRace sim,SimKart k,int index,float right,float bottom,float center,float s)
        {
            int device=Device(index);
            string board=device>0?"R3":KeyBindings.Label(device,DriveKey.Board);
            float x=right-167*s,y=bottom-113*s;
            bool returning=k.Running && k.ReturnTick>sim.Tick;
            if(k.Hit>sim.Time || returning)
            {
                Box(x-148*s,y-21*s,296*s,42*s,Ink,16*s);
                string cue=k.Flying?"Boing!":returning?"Kart on its way!":k.SavedAt>k.CrashedAt?"Hold on tight!":"Jump as you land!";
                Label(race,cue,x,y,29*s,Gold);
                return;
            }
            if(!k.Running && (k.Air>0 || k.Rail || k.OnRamp))return;
            string action="Exit kart";
            if(!k.Running && k.Cut<0 && k.Gun==0 && k.Speed<30)
                foreach(var stand in sim.GunPickups)
                {
                    if(stand.Distance<k.Distance-3)continue;
                    if(stand.Distance-k.Distance<=16)action=stand.Lane<0?"< Blaster":"Blaster >";
                    break;
                }
            string plane=k.MustReturn?null:AircraftCue(sim,k);
            if(plane!=null)action=plane;
            float w=(k.Running?334:234)*s, start=right-w;
            Box(start,y-21*s,w,42*s,Ink,16*s);
            Box(start+5*s,y-16*s,83*s,32*s,Mint,12*s);
            Label(block,board,start+46*s,y,(board=="R CTRL"?17:22)*s,Ink);
            Label(condensed,k.MustReturn?(sim.AtKart(k)?"Hop back in!":"Run to your kart"):k.Running?plane ?? "Take nearby kart":action,
                start+w*.5f+43*s,y,28*s,White);
            if(!k.Running)return;
            string recall=device>0?"View to call kart":KeyBindings.Label(device,DriveKey.Reset)+" to call kart";
            if(k.MustReturn)recall=device>0?"View to face kart":KeyBindings.Label(device,DriveKey.Reset)+" to face kart";
            else if(k.Gun>0)recall=device>0?"Right stick to aim":device==Controls.Arrows?"Auto aim":"Mouse to aim";
            Box(center-166*s,y-8*s,332*s,52*s,Ink,18*s);
            Label(block,"ON FOOT",center-98*s,y+17*s,20*s,Mint);
            Label(condensed,recall,center+59*s,y+17*s,25*s,White,0,189*s);
        }

        static readonly string[] LapLabels = Series(SimRace.Laps+1,i=>
            i==SimRace.Laps?"FINAL LAP":"LAP "+i+"/"+SimRace.Laps);

        void LapProgress(SimRace sim,SimKart k,float x,float bottom,float s)
        {
            float progress=Mathf.Clamp01(k.RaceDistance/sim.RaceLength);
            if(k.Finished>=0)progress=1;
            float start=x-95*s, end=x+163*s, y=bottom-32*s;
            Box(x-235*s,y-21*s,128*s,42*s,Ink,16*s);
            Label(condensed,LapLabels[k.Lap],x-171*s,y,27*s,k.Lap==SimRace.Laps?Gold:White,0,115*s);
            Box(start-12*s,y-12*s,end-start+47*s,24*s,Ink,12*s);
            Box(start,y-5*s,end-start,10*s,Navy);
            if(progress>0)Box(start,y-5*s,(end-start)*progress,10*s,Gold);
            for(int lap=1;lap<SimRace.Laps;lap++)
                Box(Mathf.Lerp(start,end,lap/(float)SimRace.Laps)-2*s,y-10*s,4*s,20*s,White);
            Box(end-2*s,y-39*s,35*s,44*s,Ink,3*s);
            for(int row=0;row<3;row++)
                for(int col=row%2;col<4;col+=2)
                    Box(end+(col*8+1)*s,y+(row*8-36)*s,8*s,8*s,White);
            Badge(k.Id,new Vector2(Mathf.Lerp(start,end,progress),y),28*s,true);
        }

        // Use one short meter just above the lap strip. Display the actual
        // charge, then the remaining boost, even when a turn sign is up.
        void DriveMeter(SimRace sim,SimKart k,float x,float bottom,float s)
        {
            bool turbo=k.Turbo>sim.Time && k.TurboDuration>0 && !k.Braking;
            bool corner=k.Slide!=0 && k.Charge>=.08f;
            bool spring=k.JumpCharge>.15f;
            if(!spring && !corner && !turbo && k.Draft<.28f)return;
            float fill;
            Color tint;
            string title;
            if(spring)
            {
                fill=k.JumpCharge;
                title=fill>=1?"Release!":"Jump";
                tint=fill>=1?Gold:Mint;
            }
            else if(corner)
            {
                int n=k.Level;
                fill=n==4?1:(n+Mathf.InverseLerp(SimRace.SparkThreshold(n),SimRace.SparkThreshold(n+1),k.Charge))*.25f;
                title=n==4?"Gold!":"Drift";
                tint=Spark[Mathf.Max(1,n)];
            }
            else if(turbo)
            {
                fill=(k.Turbo-sim.Time)/k.TurboDuration;
                title="Turbo!";
                tint=Spark[k.TurboLevel];
            }
            else {fill=k.Draft;title="Draft";tint=Mint;}
            float y=bottom-96*s;
            Box(x-150*s,y-21*s,300*s,42*s,Ink,19*s);
            Label(condensed,title,x-91*s,y,28*s,White);
            Box(x-27*s,y-7*s,158*s,14*s,Navy,6*s);
            Box(x-27*s,y-7*s,158*s*Mathf.Clamp01(fill),14*s,tint,6*s);
        }

        void Panel(SimRace sim,SimKart k,int index,int seats,bool rear,bool waiting,Rect pane)
        {
            float s=Mathf.Min(pane.height/900,pane.width/1120);
            if(sim.Arena!=null){ArenaPanel(sim,k,index,waiting,rear,pane,s);return;}
            if(!waiting && k.Finished<0 && sim.Time>.8f)TaggedRacers(sim,k,index,pane,s);
            if(!rear)Suds(sim,k,pane,s);
            if(!waiting && !rear)ComicWords(sim,index,pane,s);
            // The panels cover the names and words out on the road.
            Flush();
            float x=pane.x+30*s, top=pane.y+30*s, right=pane.xMax-30*s, bottom=pane.yMax-30*s;
            Tag(x,top,226*s,59*s,Ink);
            if(seats>1)
            {
                Tag(x,top,78*s,59*s,paint[k.Id]);
                Label(block,Players[index],x+39*s,top+29*s,30*s,White,2*s);
                Label(condensed,driverNames[k.Id],x+146*s,top+29*s,34*s,White);
            }
            else DrawClock(k.Finished>=0?k.Finished:sim.Time,x+113*s,top+28*s,42*s);
            float coin=x+236*s;
            if(sim.Teams && (k.Seat^1)<sim.Karts.Length)
            {
                var mate=sim.Karts[k.Seat^1];
                Tag(coin,top,272*s,59*s,Ink);
                Label(condensed,(k.Gunner?"GUNNER  +  ":"DRIVER  +  ")+driverNames[mate.Id],coin+136*s,top+29*s,30*s,Mint,0,251*s);
            }
            else Purse(sim,k,index,coin,top,s);

            if(seats!=3)Map(sim,k,index,right-260*s,top-8*s,260*s);
            Position(sim,k,index,x,bottom,s);
            // Side by side the panes are narrow. Keep the flag at the end of
            // the strip clear of the item panel and the blaster.
            LapProgress(sim,k,pane.center.x-(pane.width<1300*s?44*s:0),bottom,s);
            if(!waiting && !rear && !k.Running && k.Finished<0 && sim.Time>0)DriveMeter(sim,k,pane.center.x,bottom,s);
            bool shout=sim.Time>0 && sim.Time<PeanutCaptionUntil && k.Finished<0 && !waiting;
            bool prompt=PartyProgress(sim,k,index,!shout && !rear && !waiting && k.Finished<0 && k.Hit<=sim.Time && sim.Time>=.8f,
                x,top,pane.center.x,s);
            if(shout)
            {
                Tag(pane.center.x-219*s,pane.y+36*s,438*s,57*s,Ink);
                Label(race,"Let him have it, boys!",pane.center.x,pane.y+64*s,33*s,Gold,3*s,412*s);
                prompt=true;
            }
            float healthY=top+(sim.Stations.Length>0?134:69)*s;
            if(k.Piloting)FlightHealth(sim,k,x,healthY,s);
            else Health(sim,k,x,healthY,s,PaintRow(sim,k,index));
            healthY+=smeared[index]*35*s;
            if(!sim.Teams && k.Finished<0 && !k.Aloft)StarMeter(sim,k,x,healthY+88*s,s);
            if(!waiting && !k.Running && sim.Time>0)Combo(sim,k,index,pane.center.x,right,bottom,s);
            if(!prompt && !waiting)prompt=AboveCue(sim,k,pane.center.x,coin+122*s,top,s);
            if(seats==1 && !rear && Pace?.Cue(sim.Time) is string gap)
            {
                float y=healthY+142*s;
                Tag(x,y,246*s,46*s,Ink);
                Label(block,gap,x+123*s,y+22*s,23*s,Pace.Ahead?Gold:White);
            }
            if(!waiting && k.Finished<0)
            {
                if(!k.Running)PrizeButton(sim,k,index,right,bottom,s);
                else
                {
                    if(k.Piloting)
                    {
                        FlightButtons(sim,k,index,right,bottom,s);
                        FlightHint(sim,k,index,pane.center.x,right,bottom,s);
                    }
                    else if(k.Crawling)CrawlHint(sim,k,index,pane.center.x,right,bottom,s);
                    else if(!k.Flying && !k.Falling)
                    {
                        PaintButton(sim,k,index,right,bottom,s);
                        FootPrize(sim,k,index,right,bottom,s);
                        if(!k.Gunner)FootMoves(sim,k,index,right,bottom,s);
                    }
                    if(!rear && !k.Crawling)PaintSight(k,index,pane,s);
                }
                if(!sim.Teams && sim.Time>=0 && !k.Aloft && !k.Crawling)RideHint(sim,k,index,right,bottom,pane.center.x,s);
                if(!prompt && sim.Time>=.8f && k.Hit<=sim.Time && k.MessageUntil<=sim.Time)
                    prompt=Guide(sim,k,rear,pane.center.x,top,s);
            }
            if(!waiting && sim.Time<0)CourseCard(sim,pane,s);
            if(!waiting && k.Finished<0)DareList(sim,pane,x,healthY+(Pace?.Cue(sim.Time)!=null?196:144)*s,s);
            Flush();
            bool ribbon=!waiting && !rear && sim.Time>1 && LapBanner(sim,k,index,pane,s);
            if(!prompt && !ribbon)Call(sim,k,waiting,pane,s);
            // The others may have driven on without it.
            if(!waiting && controls.Offline(index))
            {
                float y=pane.y+pane.height*.42f;
                Tag(pane.center.x-265*s,y-46*s,530*s,92*s,Ink);
                Label(race,"Pad offline",pane.center.x,y-17*s,41*s,Gold);
                Label(condensed,"Reconnect or press Start on a new pad",pane.center.x,y+22*s,28*s,White);
            }
            if(!waiting && sim.Time>=0 && k.Exploring && !k.MustReturn && k.Finished<0)
            {
                int device=Device(index);
                string key=device>0?"View":KeyBindings.Label(device,DriveKey.Reset);
                string message="Exploring  "+key+" to return";
                Label(race,message,pane.center.x,pane.y+175*s,33*s,Gold,3*s,332*s);
            }
            if(!waiting && sim.WaitingForDrivers)
            {
                int left=Mathf.Max(0,Mathf.CeilToInt(sim.Deadline-sim.Time));
                float y=pane.y+pane.height*.31f+71*s;
                Tag(pane.center.x-118*s,y-24*s,236*s,48*s,Ink);
                Label(block,Number(left)+"s left",pane.center.x,y,25*s,White);
            }
        }

        public float PeanutCaptionUntil;
        public LapPace Pace;
        public void Draw(SimRace sim, SimKart[] local, bool[] rear, bool waiting, float screenWidth)
        {
            int seats = local.Length;
            int columns = seats > 2 || (seats == 2 && screenWidth >= 1260) ? 2 : 1;
            int rows = seats > 2 || (seats == 2 && columns == 1) ? 2 : 1;
            float w = screenWidth / columns, h = 900f / rows;
            Color old = GUI.color;
            GUI.color = White;
            ProjectPins(sim.Karts);
            for (int i = 0; i < seats; i++)
            {
                Rect bounds = new Rect(i % columns * w, i / columns * h, w, h);
                BeginCaptions(i);
                Panel(sim,local[i],i,seats,rear[i],waiting,bounds);
                Flush();
            }
            if (seats == 3)
            {
                BeginCaptions(3);
                Standings(sim,local,new Rect(w,h,w,h));
                Flush();
            }
            if (columns == 2) Box(w-2,0,4,900,Ink);
            if (rows == 2) Box(0,h-2,screenWidth,4,Ink);
            GUI.color = old;
        }
    }
}
