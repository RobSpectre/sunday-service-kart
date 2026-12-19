using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        // Only course pickups earn money. The separate speed bonus can be lost or looted.
        public int CollectedCoins { get; internal set; }
        public int ReserveItem = -1, ReservePeppers;
        public float ReserveReady;
        internal float ReserveUseAt;
        public float DroppedAt = -100;
        public int DroppedItem = -1;

        internal void StorePrize(int type, int charges, float ready, float useAt, bool reserve)
        {
            if (reserve)
            {
                ReserveItem = type; ReservePeppers = charges;
                ReserveReady = ready; ReserveUseAt = useAt;
            }
            else
            {
                Item = type; Peppers = charges;
                Ready = ready; UseAt = useAt;
            }
        }

        internal void AdvancePrize()
        {
            // Promotion never re-rolls a box or replenishes a partial stack.
            StorePrize(ReserveItem, ReservePeppers, ReserveReady, ReserveUseAt, false);
            ReserveItem = -1; ReservePeppers = 0; ReserveReady = ReserveUseAt = 0;
        }
    }

    public sealed class SimItem
    {
        public const int Wrench = 15;
        public int Type, Owner, Cut, Target = -1;
        public float X, Y, Z, Yaw, Life, Distance, Lane, Age;
        internal int Struck;
        internal bool Impact, Ignited;
        internal float VX, VY, VZ;
        internal float StartX, StartY, StartZ, EndX, EndY, EndZ, Flight;
    }

    public sealed class SimCoin
    {
        public float X, Y, Z, Distance, Lane;
        public int Cut, PulledBy = -1;
        public bool Active = true;
        internal float Return;
    }

    public sealed partial class SimRace
    {
        public static readonly string[] ItemNames = {
            "Idiot Cube", "Mud pail", "Tumbleweed", "Hot cider", "Rooster", "Lucky shoe",
            "Cowbell", "Corn volley", "Twister", "Fire peppers", "Farm magnet",
            "Prickly Pear", "Pumpkin Bounce", "Beer can", "Temperance token", "Wrench",
            "Fair mallet", "Taser", "Stun grenade", "Storm Chaser", "Pit kit", "Boom barrel", "Land mine"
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

        void TakeCoin(SimKart k, SimCoin coin)
        {
            bool magnet = k.Magnet > Time;
            coin.Active = false;
            coin.PulledBy = magnet ? k.Seat : -1;
            coin.Return = Time + 4;
            k.Coins = Math.Min(SimKart.CoinLimit, k.Coins + 1);
            if (!Trial) k.CollectedCoins++;
            if (magnet) Boost(k, 44, .39f);
        }

        void Collect(SimKart r, float old)
        {
            if (r.Down || r.Walking || (UsesPaddock(r) && r.Running)) return;
            PassGates(r,old);
            if (r.Height > 1.7f) return;
            float moved = r.Distance - old;
            foreach (SimCoin coin in Coins)
            {
                if (!coin.Active || coin.Cut != r.Cut || (r.Magnet <= Time && Math.Abs(coin.Lane - r.Lane) > 1.85f)) continue;
                float gap = Wrap(coin.Distance - old);
                if (gap <= 0 || gap > moved) continue;
                TakeCoin(r, coin);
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
                    if (r.ReserveItem >= 0 || Math.Abs(r.Lane) >= 5.8f || !CrateAvailable(i,column)) continue;
                    crateReady[3*i+column] = Tick + 3*60;
                    RollItem(r, r.Item >= 0);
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

        // Mix the full seed before shuffling. One LCG step by itself gives
        // the same opening prize for hundreds of consecutive race seeds.
        uint PrizeKey(SimKart k, int draw)
        {
            unchecked
            {
                uint x = seed ^ ((uint)(k.Id+1)*0x9e3779b9u) ^ ((uint)draw*0xb5297a4du);
                x = (x^(x>>16))*0x85ebca6bu;
                x = (x^(x>>13))*0xc2b2ae35u;
                return x^(x>>16);
            }
        }

        // Per-driver bags guarantee a fair mix, independent of the order in
        // which rivals pick up crates or enter and leave an online game.
        internal void RollItem(SimKart r, bool reserve = false)
        {
            int[] bag = r.Bag;
            if (r.BagLeft == 0)
            {
                uint state = PrizeKey(r,r.DrawCount);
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
            r.Last = DrawStorm(r) ? Chaser : bag[--r.BagLeft];
            float ready = Time + 1.05f;
            float useAt = ready + .24f + .013f*(PrizeKey(r,r.DrawCount)%49);
            r.StorePrize(r.Last, r.Last == 9 ? 3 : 0, ready, useAt, reserve);
        }

        bool AutoUse(SimKart k)
        {
            int type = k.Item;
            if (type < 0 || k.Running || Time < k.UseAt || k.StunnedUntil > Time) return false;
            if (type == Chaser) return k.Place > 1;
            if (k.Air > 0 || k.Hit > Time || k.Rail) return false;
            if (type == 3 || type == 9 || type == 10)
                return k.Boost <= Time + .12f;
            if (type == 5 || type == 1 || type == Mine) return true;

            // Wait briefly for a useful firing angle. The driver can still
            // take a speculative shot before reaching the next set of boxes.
            if (Time > k.Ready + (type == Mallet || type == 6 ? 4.2f : 2.7f)) return true;
            if (type == 6)
                foreach (var item in Items)
                    if (item.Owner != k.Seat && Nearby(k,item.X,item.Y,item.Z,22)) return true;
            bool rear = type == 11 || type == 12;
            foreach (var other in Karts)
            {
                if (!CanTag(k,other)) continue;
                float x = other.X - k.X, z = other.Z - k.Z;
                float ahead = (Sin(k.Heading)*x + Cos(k.Heading)*z)*(rear ? -1 : 1);
                if (type == 6 || type == Mallet)
                {
                    if (!Nearby(other,k.X,k.Y,k.Z,type == 6 ? 22 : 7.6f)) continue;
                }
                else if (ahead < (type == Barrel ? BarrelRadius : 0) || ahead > 62 ||
                    Math.Abs(Cos(k.Heading)*x - Sin(k.Heading)*z) > 1.4f + ahead*(type == 4 || type == 7 ? .14f : .05f))
                    continue;
                if (Reachable(k,other.X,other.Y,other.Z)) return true;
            }
            return false;
        }

        void Use(SimKart r)
        {
            if (InSafeZone(r) || r.Down || r.StunnedUntil > Time || (r.Running && (r.Find >= 0 || r.PulseAt == Time))) return;
            if (r.Item < 0 || Time < r.Ready || r.Finished >= 0) return;
            int type = r.Item;
            // Protect against duplicate activation independently of distribution.
            if (type == Chaser && StormsFired >= StormLimit) type = 3;
            // Retired grid prizes retain their IDs for the artwork only.
            if (type == Taser || type == Kit) return;
            r.UsedItem = type;
            r.UsedAt = Time;
            if ((!Trial && type != 9) || --r.Peppers <= 0) r.AdvancePrize();
            Say(r, ItemNames[type] + "!");
            if (type >= Mallet) { Special(r,type); return; }
            switch (type)
            {
                case 1: Drop(r,false); return;
                case 3: Boost(r, 53, 2.45f, Trial ? 0 : 4); return;
                // Lucky shoe protects for longer than it boosts. Cider wins
                // the straight and peppers let the driver time three exits.
                case 5:
                    r.Shield = Time + 3.6f;
                    r.Hit = 0;
                    Boost(r, 56, 1.55f);
                    return;
                case 6:
                    Signal(r,6,PulseOrigin(r),23);
                    for (int i = Items.Count - 1; i >= 0; i--)
                    {
                        SimItem o = Items[i];
                        if (Nearby(r,o.X,o.Y,o.Z,23)) Items.RemoveAt(i);
                    }
                    foreach (SimKart other in Karts)
                        if (other != r && Nearby(r,other.X,other.Y,other.Z,23) && Reachable(r,other.X,other.Y,other.Z))
                            if (Hit(other, "Cowbell!", 0.56f, 0.63f, true)) Hurt(other, 15, 14);
                    return;
                case 9: Boost(r, 50, 0.96f, 5); if (r.Item == 9) r.UseAt = Time + 1.13f; return;
                case 10: r.Magnet = Time + 8; Boost(r, 45, 1.15f); return;
            }
            int count = type == 7 ? 1 : 0;
            for (int side = -count; side <= count; side++)
            {
                bool rear = type == 11 || type == 12;
                float yaw = r.Heading + (rear ? Pi : 0) + side * .11f;
                float speed = PaceScale * (type == 0 ? 101 : type == 4 ? 114 : type == 7 ? 117 :
                    type == 8 ? 108 : type == 11 ? 47 : type == 12 ? 36 : 94);
                // Every forward shot must clear even a boosted 200cc chassis.
                if (!rear) speed = Math.Max(speed,r.GroundSpeed + (type == 7 ? 32 : type == 8 ? 14 : 23));
                var item = new SimItem {
                    Owner = r.Seat, Type = type, X = r.X, Y = r.Y + .8f, Z = r.Z, Yaw = yaw,
                    Life = type == 7 ? 2.6f : type == 4 ? 3.2f : 4.5f,
                    VX = Sin(yaw)*speed, VZ = Cos(yaw)*speed, VY = type == 12 ? 8 : 0
                };
                Items.Add(item);
            }
        }

        static bool Nearby(SimKart r,float x,float y,float z,float radius)
        {
            float dx=x-r.X, dy=y-r.Y, dz=z-r.Z;
            return dx*dx+dy*dy+dz*dz < radius*radius;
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
                float t = Trace(a,left*item.VX,left*item.VY,left*item.VZ,
                    size,size,size,0,0,false,out float nx,out float nz,out _);
                t = CliffContact(a,b,size,0,0,t,ref nx,ref nz);
                item.X += item.VX*left*t;
                item.Z += item.VZ*left*t;
                item.Y += item.VY*left*t;
                if (t>=1) break;
                if (item.Type == Barrel) { item.Impact=true; return; }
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

        // The rooster banks toward an exposed kart in its forward cone.
        // Limit the turn per tick so a hard dodge or a corner breaks pursuit.
        void SteerRooster(SimItem item)
        {
            SimKart target = null;
            float nearest = 48*48;
            var from = new SimPose { X=item.X, Y=item.Y, Z=item.Z };
            foreach (var r in Karts)
            {
                float x = r.X-item.X, z = r.Z-item.Z;
                float dot = Sin(item.Yaw)*x + Cos(item.Yaw)*z;
                float d = x*x+z*z;
                if (dot<0 || dot*dot<.82f*d || d>=nearest || Math.Abs(r.Y+.8f-item.Y)>3 ||
                    !CanTag(Karts[item.Owner],r) || ClearFraction(from,PulseOrigin(r))<1) continue;
                nearest = d;
                target = r;
            }
            if (target == null) return;
            float err = Angle(Bearing(target.X-item.X,target.Z-item.Z)-item.Yaw);
            float yaw = item.Yaw + Clamp(err,-2.4f*Dt,2.4f*Dt);
            float speed = (float)Math.Sqrt(item.VX*item.VX+item.VZ*item.VZ);
            item.VX = speed*Sin(yaw);
            item.VZ = speed*Cos(yaw);
        }

        bool Hit(SimKart r, string text, float seconds, float loss, bool worldContact=false)
        {
            if (InSafeZone(r) || r.Down || Time < r.TossedAt + TossDuration || Time < r.SeizedAt + GrabDuration || (r.Exploring && !worldContact) || r.Hit > Time || r.Shield > Time || r.Finished >= 0 || r.Rail || r.Air > 0) return false;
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
                    TakeCoin(k, c);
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
                if (o.Type == Barrel || o.Type == Mine)
                {
                    UpdateExplosive(o);
                    if (o.Life <= 0) Items.RemoveAt(i);
                    continue;
                }
                if (o.Type == 4) SteerRooster(o);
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
                    // Shorter interrupts on easy multi-hits. Harder single
                    // shots trade lock-on or spread for a heavier hull hit.
                    int type = o.Type;
                    float duration = mud ? .81f : type==7 ? .52f : type==8 ? .73f :
                        type==4 ? .62f : type>=13 ? .66f : .91f;
                    if (!Hit(r,ItemNames[type]+"!",duration,type>=13?.62f:mud?.27f:.45f,true)) continue;
                    if (type==8 || type==2)
                    {
                        r.Shove = (r.Lane<0 ? -1 : 1)*(type==8 ? 24 : 16);
                        r.BumpedAt=Time;
                        r.BumpForce=.71f;
                    }
                    int hp = mud ? 7 : type>=13 ? 10 : type==7 ? 14 : type==4 ? 17 :
                        type==0 ? 30 : type==11 ? 27 : type==8 ? 16 : 22;
                    int hull = mud ? 0 : type>=13 ? 8 : type==7 ? 13 : type==4 ? 15 :
                        type==0 ? 38 : type==12 ? 28 : type==8 ? 14 : 18;
                    Hurt(r,hp,hull);
                    if (o.Owner>=0) Signal(Karts[o.Owner],type,new SimPose { X=o.X,Y=o.Y,Z=o.Z },radius);
                    o.Struck |= 1 << r.Seat;
                    if (o.Type != 8) { o.Life = 0; break; }
                }
                if (o.Life <= 0) Items.RemoveAt(i);
            }
        }
    }
}
