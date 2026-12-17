using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed class SimItem
    {
        public const int Wrench = 15;
        public int Type, Owner, Cut, Target = -1;
        public float X, Y, Z, Yaw, Life, Distance, Lane, Age;
        internal int Struck;
        internal float VX, VY, VZ;
        internal float StartX, StartY, StartZ, EndX, EndY, EndZ, Flight;
    }

    public sealed class SimCoin
    {
        public float X, Y, Z, Distance, Lane;
        public int Cut;
        public bool Active = true;
        internal float Return;
    }

    public sealed partial class SimRace
    {
        public static readonly string[] ItemNames = {
            "Idiot Cube", "Mud pail", "Tumbleweed", "Hot cider", "Rooster", "Lucky shoe",
            "Cowbell", "Corn volley", "Twister", "Fire peppers", "Farm magnet",
            "Prickly Pear", "Pumpkin Bounce", "Beer can", "Temperance token", "Wrench",
            "Fair mallet", "Taser", "Stun grenade", "Storm Chaser", "Pit kit"
        };
        public readonly List<SimItem> Items = new List<SimItem>();
        public SimCoin[] Coins { get; private set; }

        void AddCoin(List<SimCoin> coins, float d, float lane, int cut)
        {
            SimPose p = Sample(d, lane, cut);
            coins.Add(new SimCoin { Distance = d, Lane = lane, Cut = cut, X = p.X, Y = p.Y + 1, Z = p.Z });
        }

        void BuildCoins()
        {
            var coins = new List<SimCoin>();
            int n = 0;
            for (float center = 123; center < Length - 45; center += 155, n++)
            {
                float bend = Angle(Sample(center + 18).Yaw - Sample(center - 19).Yaw);
                float lane = Math.Abs(bend) > 0.07f ? Math.Sign(bend) * 3.65f : n % 3 == 0 ? 0 : n % 3 == 1 ? -3.8f : 3.8f;
                for (int j = -1; j <= 1; j++)
                {
                    float d = center + j * 15;
                    bool blocked = false;
                    foreach (SimPad p in Track.Pads)
                        if (Math.Abs(p.D - d) < 8 || (d >= p.D && d < p.D + p.Size + 3)) { blocked = true; break; }
                    if (!blocked) AddCoin(coins, d, lane * (j == 0 ? 1 : 0.84f), -1);
                }
            }
            for (int k = 0; k < Track.Cuts.Length; k++)
            {
                SimCut c = Track.Cuts[k];
                for (int j = -1; j <= 1; j++)
                    AddCoin(coins, (c.Start + c.End) / 2 + j * Math.Min(16 * Ratio(k), (c.End - c.Start) / 4), 0, k);
            }
            Coins = coins.ToArray();
        }

        // One shared cooldown per individual question box, in simulation ticks.
        readonly int[] crateReady;
        public int CrateAge(int pad, int column) => Tick - crateReady[3*pad+column];
        public bool CrateAvailable(int pad, int column) => !Trial && CrateAge(pad,column) >= 0;

        void Collect(SimKart r, float old)
        {
            if (r.Down || r.Walking || r.Wall != 0) return;
            PassGates(r,old);
            if (r.Height > 1.7f) return;
            float moved = r.Distance - old;
            foreach (SimCoin coin in Coins)
            {
                if (!coin.Active || coin.Cut != r.Cut || (r.Magnet <= Time && Math.Abs(coin.Lane - r.Lane) > 1.85f)) continue;
                float gap = Wrap(coin.Distance - old);
                if (gap <= 0 || gap > moved) continue;
                coin.Active = false;
                coin.Return = Time + 4;
                r.Coins = Math.Min(SimKart.CoinLimit, r.Coins + 1);
                if (r.Magnet > Time) Boost(r, 44, 0.39f);
                if (!r.Rail && r.Hit <= Time) r.Speed = Math.Min(Math.Max(r.Speed, r.TopSpeed), r.Speed + 1.7f);
            }
            if (r.Cut >= 0 || r.Air > 0 || r.Rail || r.OnRamp) return;
            for (int i=0; i<Track.Pads.Length; i++)
            {
                SimPad pad=Track.Pads[i];
                float gap = Wrap(pad.D - old);
                if (gap <= 0 || gap > moved) continue;
                if (pad.Type == 0)
                {
                    int column = r.Lane < -2 ? 0 : r.Lane < 2 ? 1 : 2;
                    if (r.Item >= 0 || Math.Abs(r.Lane) >= 5.8f || !CrateAvailable(i,column)) continue;
                    crateReady[3*i+column] = Tick + 3*60;
                    RollItem(r);
                }
                else if (Math.Abs(r.Lane - pad.X) < (pad.Type == 2 ? 2.55f : 2.75f))
                {
                    r.OnRamp = true;
                    r.RampStart = old + gap;
                    r.RampLane = pad.X;
                    r.GrabRail = pad.Type == 2;
                    r.RailEnd = old + gap + pad.Size;
                    r.QueuedTrick = 0;
                }
            }
        }

        // Per-driver bags guarantee a fair mix, independent of the order in
        // which rivals pick up crates or enter and leave an online game.
        internal void RollItem(SimKart r)
        {
            int[] bag = r.Bag;
            if (r.BagLeft == 0)
            {
                uint state = unchecked(seed + (uint)(r.Id + 1) * 1664525u + (uint)(r.DrawCount + 1) * 1013904223u);
                for (int i = 0; i < bag.Length; i++) bag[i] = Deck[i];
                for (int i = bag.Length - 1; i > 0; i--)
                {
                    state = Next(state);
                    int j = (int)(((ulong)state * (ulong)(i + 1)) >> 32);
                    int tmp = bag[i]; bag[i] = bag[j]; bag[j] = tmp;
                }
                r.BagLeft = bag.Length;
                if (bag[bag.Length - 1] == r.Last)
                {
                    bag[bag.Length - 1] = bag[0];
                    bag[0] = r.Last;
                }
            }
            r.DrawCount++;
            r.Last = r.Item = bag[--r.BagLeft];
            r.Ready = Time + 1.05f;
            r.UseAt = Time + 1.8f + r.Seat * 0.54f;
            r.Peppers = r.Item == 9 ? 3 : 0;
        }

        void Use(SimKart r)
        {
            if (r.Down || r.StunnedUntil > Time || (r.Running && (r.Find >= 0 || r.PulseAt == Time))) return;
            if (r.Item < 0 || Time < r.Ready || r.Finished >= 0) return;
            int type = r.Item;
            if ((!Trial && type != 9) || --r.Peppers <= 0) r.Item = -1;
            Say(r, ItemNames[type] + "!");
            if (type >= Mallet) { Special(r,type); return; }
            switch (type)
            {
                case 3: Boost(r, 53, 2.45f); return;
                case 5: r.Shield = Time + 5; r.Hit = 0; Boost(r, 57, 5); return;
                case 6:
                    for (int i = Items.Count - 1; i >= 0; i--)
                    {
                        SimItem o = Items[i];
                        if (Nearby(r,o.X,o.Y,o.Z,23)) Items.RemoveAt(i);
                    }
                    foreach (SimKart other in Karts)
                        if (other != r && Nearby(r,other.X,other.Y,other.Z,23))
                            if (Hit(other, "Cowbell!", 0.74f, 0.57f, true)) Hurt(other, 15, 14);
                    return;
                case 9: Boost(r, 50, 0.96f); r.UseAt = Time + 1.13f; return;
                case 10: r.Magnet = Time + 7; return;
            }
            int count = type == 7 ? 1 : 0;
            for (int side = -count; side <= count; side++)
            {
                bool rear = type == 1 || type == 11 || type == 12;
                float yaw = r.Heading + (rear ? Pi : 0) + side * .11f;
                float speed = PaceScale * (type == 0 ? 101 : type == 4 ? 114 : type == 7 ? 117 :
                    type == 8 ? 108 : type == 11 ? 47 : type == 12 ? 36 : 94);
                var item = new SimItem {
                    Owner = r.Seat, Type = type, X = r.X, Y = r.Y + .8f, Z = r.Z, Yaw = yaw,
                    Life = type == 1 ? 23 : type == 7 ? 3.5f : 5,
                    VX = Sin(yaw)*speed, VZ = Cos(yaw)*speed, VY = type == 12 ? 8 : 0
                };
                if (type == 1)
                {
                    // Drop mud behind the actual kart, stopping short of walls.
                    var start = new SimPose { X=item.X,Y=item.Y,Z=item.Z };
                    var end = new SimPose { X=item.X+3*Sin(yaw),Y=item.Y,Z=item.Z+3*Cos(yaw) };
                    float reach = 3*ClearFraction(start,end,.2f);
                    item.X += reach*Sin(yaw); item.Z += reach*Cos(yaw);
                    item.Y = TerrainPose(item.X,item.Z,yaw).Y+.04f;
                    item.VX = item.VZ = 0;
                }
                Items.Add(item);
            }
        }

        static bool Nearby(SimKart r,float x,float y,float z,float radius)
        {
            float dx=x-r.X, dy=y-r.Y, dz=z-r.Z;
            return dx*dx+dy*dy+dz*dz < radius*radius;
        }

        // Match the visible two-metre wall panels without interfering with
        // kart wall rides or adding collision to ordinary roadside curbs.
        void BuildItemWalls()
        {
            foreach (var wall in Track.Walls)
                for (float d=wall.Start;d<wall.End;d+=2)
                {
                    var p=Sample(d+1,wall.Side*8.36f);
                    AddSolid(p.X,p.Z,.17f,1.225f,p.Yaw,p.Y,p.Y+4.96f,ItemWall);
                    itemWallCount++;
                }
        }

        // Sweep the projectile against the same oriented boxes used for karts.
        // Spend the balance of this tick after impact, losing normal speed
        // while retaining most tangential speed. An open verge is never a wall.
        void FlyItem(SimItem item)
        {
            if (item.Type == 1) return;
            float size = item.Type == 0 ? .6f : item.Type == 7 ? .24f : .48f;
            float left = Dt;
            item.VY -= 25*Dt;
            for (int pass=0;pass<3 && left>0;pass++)
            {
                var a = new SimPose { X=item.X,Y=item.Y,Z=item.Z };
                var b = new SimPose { X=a.X+left*item.VX,Y=a.Y+left*item.VY,Z=a.Z+left*item.VZ };
                float t = Trace(a,b,size,size,size,0,0,false,out float nx,out float nz,true);
                item.X += item.VX*left*t;
                item.Z += item.VZ*left*t;
                item.Y += item.VY*left*t;
                if (t>=1) break;
                left *= 1-t;
                if (nx==0 && nz==0)
                {
                    if (t<=0) { item.Life=0; return; }
                    item.VY *= -.55f;
                    item.Y += Math.Sign(item.VY)*.01f;
                    continue;
                }
                float normal = item.VX*nx + item.VZ*nz;
                item.VX = .94f*item.VX - 1.69f*normal*nx;
                item.VZ = .94f*item.VZ - 1.69f*normal*nz;
                item.X += nx*.01f;
                item.Z += nz*.01f;
            }
            item.Yaw = Bearing(item.VX,item.VZ);
            if (!OnMap(item.X,item.Z)) { item.Life=0; return; }
            var ground = TerrainPose(item.X,item.Z,item.Yaw);
            if (item.Y > ground.Y+size) return;
            if (!DryLand(item.X,item.Z)) { item.Life=0; return; }
            float speed = (float)Math.Sqrt(item.VX*item.VX+item.VZ*item.VZ);
            float slope = Clamp(ground.Grade,-.6f,.6f)*speed;
            float fall = Math.Max(0,slope-item.VY);
            item.Y = ground.Y+size;
            item.VY = slope + (fall>3 ? fall*(item.Type==12?.9f:.33f) : 0);
        }

        bool Hit(SimKart r, string text, float seconds, float loss, bool worldContact=false)
        {
            if (r.Down || Time < r.TossedAt + TossDuration || Time < r.SeizedAt + GrabDuration || (r.Exploring && !worldContact) || r.Hit > Time || r.Shield > Time || r.Finished >= 0 || r.Wall != 0 || r.Rail || r.Air > 0) return false;
            r.Hit = Time + seconds;
            r.LastHit = Time;
            r.Boost = r.Turbo = 0;
            r.Speed *= loss;
            r.Coins = Math.Max(0, r.Coins - 2);
            r.Slide = r.Level = 0;
            r.JumpTicks = r.JumpLevel = 0;
            r.Charge = 0;
            Say(r, text);
            return true;
        }

        void UpdateItems()
        {
            foreach (SimCoin c in Coins)
            {
                if (!c.Active && Time >= c.Return) c.Active = true;
                if (!c.Active) continue;
                // The route station freezes in the field. A magnet there
                // reaches actual nearby coins, never ones back at the exit.
                foreach (var k in Karts)
                {
                    if (!k.Exploring || k.Magnet<=Time || k.Running || k.Finished>=0 ||
                        !Nearby(k,c.X,c.Y,c.Z,18) || !Reachable(k,c.X,c.Y-1,c.Z)) continue;
                    c.Active=false;
                    c.Return=Time+4;
                    k.Coins=Math.Min(SimKart.CoinLimit,k.Coins+1);
                    Boost(k,44,.39f);
                    break;
                }
            }
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                SimItem o = Items[i];
                o.Age += Dt;
                o.Life -= Dt;
                if (o.Type == Chaser || o.Type == Stun)
                {
                    if (o.Type == Chaser) Chase(o);
                    else Grenade(o);
                    if (o.Life <= 0) Items.RemoveAt(i);
                    continue;
                }
                if (o.Type >= 13) TossPose(o);
                else FlyItem(o);
                if (o.Life <= 0) { Items.RemoveAt(i); continue; }
                bool mud = o.Type == 1;
                float radius = o.Type == 0 ? 1.62f : mud ? 3.35f : o.Type == 8 ? 2.76f :
                    o.Type == 7 ? 1.57f : o.Type >= 13 ? 1.8f : 2.02f;
                foreach (SimKart r in Karts)
                {
                    if (o.Owner == r.Seat || (o.Struck & (1 << r.Seat)) != 0) continue;
                    float dx=r.X-o.X, dz=r.Z-o.Z;
                    if (dx*dx+dz*dz > radius*radius || Math.Abs(r.Y+.8f-o.Y)>1.1f) continue;
                    if (!Reachable(r,o.X,o.Y-.2f,o.Z)) continue;
                    float duration = mud ? 1.7f : o.Type >= 13 ? 0.66f : 1.18f;
                    if (!Hit(r, ItemNames[o.Type] + "!", duration, o.Type >= 13 ? 0.62f : 0.32f, true)) continue;
                    Hurt(r, mud ? 7 : o.Type >= 13 ? 10 : o.Type == 7 ? 14 : 22, mud ? 0 : o.Type >= 13 ? 8 : 18);
                    o.Struck |= 1 << r.Seat;
                    if (o.Type != 8) { o.Life = 0; break; }
                }
                if (o.Life <= 0) Items.RemoveAt(i);
            }
        }
    }
}
