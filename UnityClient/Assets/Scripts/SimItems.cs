using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public int CollectedCoins { get; internal set; }
        public float UsedAt = -100;
        public int UsedItem = -1;
        public int Item = -1, Peppers;
        public float Ready;
        internal float UseAt;
        internal bool ActionHeld;
        internal float SpinAt = -100;
        public int ReserveItem = -1, ReservePeppers;
        public float ReserveReady;
        internal float ReserveUseAt;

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
        public int Type, Owner;
        public float X, Y, Z, Yaw, Life, Age;
        internal int Struck;
        internal bool Impact;
        internal float VX, VY, VZ;
        internal float StartX, StartY, StartZ;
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
        public sealed class Pickup
        {
            public readonly float Distance, Lane;
            public readonly int Gun;
            public readonly SimPose At;
            internal Pickup(float distance, float lane, int gun, SimPose at)
            {
                Distance = distance;
                Lane = lane;
                Gun = gun;
                At = at;
            }
        }

        public readonly List<Pickup> GunPickups = new List<Pickup>();

        void BuildGunPickups()
        {
            // One stand on a verge, with a clear path all the way from the
            // centre line. Prefer the approach to a balloon challenge.
            // On long bridges, keep the last safe stand before the bridge.
            int[] types = { SMG, Shotgun, Carbine, Rifle, Plasma, Gatling, Sniper, Cannon, RPG, Lever };
            var stops = new List<float>();
            foreach (var station in Stations)
                if (station.Type == SimStation.Pop) stops.Add(station.D - 37);
            for (float d = 40; d < Length - 40; d += 200)
                if (!stops.Exists(other => Math.Abs(d-other) < 90)) stops.Add(d);
            stops.Sort();
            foreach (float stop in stops)
            {
                for (int i = 0; i <= 54; i++)
                {
                    float d = stop + (i > 44 ? i-22 : (i%2 == 0 ? 1 : -1)*((i+1)/2));
                    int side = GunPickups.Count%2 == 0 ? 1 : -1;
                    float lane = 17.35f*side;
                    if (!StandClear(d,lane,out var at))
                    {
                        lane = -lane;
                        if (!StandClear(d,lane,out at)) continue;
                    }
                    GunPickups.Add(new Pickup(d,lane,types[GunPickups.Count % types.Length],at));
                    break;
                }
            }
        }

        bool StandClear(float d,float lane,out SimPose at)
        {
            var end = Sample(d,lane);
            at = TerrainPose(end.X,end.Z,end.Yaw);
            // Check the full rendered ribbon, including bridges, both arms
            // of a hairpin and every shortcut, not just this sample's lane.
            if (RoadEdge(At(at.X,at.Z),at.X,at.Z,out _) < 2 ||
                SolidAt(at.X,at.Y,at.Z,1.5f)) return false;
            var start = Sample(d);
            var from = FootGround(start.X,start.Z,start.Yaw);
            for (int i = 1; i <= 20; i++)
            {
                var p = Between(start,at,i/20f);
                var to = FootGround(p.X,p.Z,start.Yaw);
                if (!ClearStep(from,to)) return false;
                from = to;
            }
            return true;
        }

        void FindGun(SimKart k)
        {
            if (!k.Running || k.Flying || k.Height > 1.7f || k.Hit > Time) return;
            foreach (var p in GunPickups)
            {
                if (p.Gun == k.Gun) continue;
                var at = p.At;
                float x = at.X-k.X, z = at.Z-k.Z;
                if (x*x+z*z > 4 || Math.Abs(k.Y-at.Y)>2.5f || !ClearReach(k,at)) continue;
                k.Gun = p.Gun;
                k.BurstLeft = 0;
                Say(k, GunName(k.Gun) + "!");
                return;
            }
        }

        // Keep the original draw IDs and physics. The party deck uses
        // toys and paint splashes for the four special area effects.
        public const int Mallet = 16, Splash = 18, Chaser = 19, Barrel = 21, Puddle = 22;
        public static readonly int[] Deck = {
            0,1,2,3,4,5,6,7,8,9,10,11,12,Mallet,Splash,Barrel,Puddle
        };
        public static readonly string[] ItemNames = {
            "Puzzle cube", "Mud pail", "Tumbleweed", "Hot cider", "Rooster", "Lucky shoe",
            "Cowbell", "Corn volley", "Twister", "Fire peppers", "Farm magnet", "Prickly pear",
            "Pumpkin bounce", "", "", "", "Bouncy mallet", "", "Paint balloon", "Storm chaser",
            "", "Paint barrel", "Splash pad"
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

        static void StartRamp(SimKart r, float at, float lane, float railLength = 0)
        {
            r.OnRamp = true;
            r.RampStart = at;
            r.RampLane = lane;
            r.GrabRail = railLength > 0;
            r.RailEnd = at + railLength;
            r.QueuedTrick = 0;
        }

        void Collect(SimKart r, float old)
        {
            PassGates(r,old);
            if (r.Height > 1.7f) return;
            float moved = r.Distance - old;
            foreach (SimCoin coin in Coins)
            {
                if (!coin.Active || coin.Cut != r.Cut || (r.Magnet <= Time && Math.Abs(coin.Lane - r.Lane) > 1.85f)) continue;
                float gap = Wrap(coin.Distance - old);
                if (gap <= 0 || gap > moved) continue;
                TakeCoin(r, coin);
                if (!r.Rail) r.Speed = Math.Min(Math.Max(r.Speed, r.TopSpeed), r.Speed + 1.7f);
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
                    RollItem(r,r.Item >= 0);
                }
                else if (Math.Abs(r.Lane - pad.X) < (pad.Type == 2 ? 2.55f : 2.75f))
                    StartRamp(r,old + gap,pad.X,pad.Type == 2 ? pad.Size : 0);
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
        // which rivals pick up crates.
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

        // Paint repeats on foot. The same held action uses one prize per
        // press in a kart, even when a render frame spans several ticks.
        void ItemInput(SimKart k, int bits)
        {
            bool pressed = !k.CPU && (bits & (64 << 5)) != 0;
            bool tap = pressed && !k.ActionHeld && (bits & (BoardBit | (128 << 5))) == 0;
            k.ActionHeld = pressed;
            if (k.Running || k.Hit > Time || k.Finished >= 0 || k.Item < 0 || Time < k.Ready) return;
            if (!k.CPU && (bits & DiscardBit) != 0)
            {
                Say(k,"Dropped " + ItemNames[k.Item]);
                k.AdvancePrize();
            }
            else if (k.CPU ? AutoUse(k) : tap) Use(k);
        }

        bool AutoUse(SimKart k)
        {
            int type = k.Item;
            if (type < 0 || k.Running || Time < k.UseAt) return false;
            if (type == Chaser) return k.Place > 1;
            if (k.Air > 0 || k.Hit > Time || k.Rail) return false;
            if (type == 3 || type == 9 || type == 10)
                return k.Boost <= Time + .12f;
            if (type == 5 || type == 1 || type == Puddle) return true;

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
            int type = r.Item;
            // Protect against duplicate activation independently of distribution.
            if (type == Chaser && StormsFired >= StormLimit) type = 3;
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
                    for (int i = Items.Count - 1; i >= 0; i--)
                    {
                        SimItem o = Items[i];
                        if (Nearby(r,o.X,o.Y,o.Z,23)) Items.RemoveAt(i);
                    }
                    foreach (SimKart other in Karts)
                        if (other != r && Nearby(r,other.X,other.Y,other.Z,23) && Reachable(r,other.X,other.Y,other.Z))
                            ItemHit(other,6,.56f,.63f);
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

        public const int DiscardBit = 8 << 5;
        const int StormLimit = 2;
        const float BarrelRadius = 14;
        int StormsIssued, StormsFired, nextStorm = 180 + 60*20;

        bool DrawStorm(SimKart k)
        {
            if (StormsIssued >= StormLimit || Tick < nextStorm || k.Place < 4 || k.Last == Chaser ||
                (k.DrawCount - 1) % 3 != (int)(PrizeKey(k,-1) % 3)) return false;
            foreach (var other in Karts)
                if ((other.Item == Chaser || other.ReserveItem == Chaser) && other.Finished < 0) return false;
            foreach (var item in Items)
                if (item.Type == Chaser) return false;
            StormsIssued++;
            return true;
        }

        static SimPose PulseOrigin(SimKart k) => new SimPose { X=k.X, Y=k.Y+1, Z=k.Z };
        bool Reachable(SimKart k,float x,float y,float z) =>
            ClearFraction(PulseOrigin(k),new SimPose { X=x, Y=y+1, Z=z }) >= 1;
        bool CanTag(SimKart k,SimKart other) => k != other && !other.Running && other.Finished < 0 &&
            other.Shield <= Time && other.Hit <= Time && other.Air <= 0 && !other.Rail && !other.OnRamp;

        // Kart toys interrupt the race and cost coins. Only washable
        // paint can empty the driver and kart meters.
        bool ItemHit(SimKart k,int type,float duration,float keep)
        {
            if (k.Running || k.Finished >= 0 || k.Shield > Time || k.Hit > Time ||
                k.Air > 0 || k.Rail || k.OnRamp || HoopApproach(k)) return false;
            k.SpinAt = Time;
            k.Hit = Time + duration;
            k.Speed *= keep;
            k.Coins = Math.Max(0,k.Coins-2);
            k.Boosts.Clear();
            k.Boost = k.Turbo = k.Charge = k.Draft = 0;
            k.Slide = k.Level = k.JumpTicks = k.JumpLevel = 0;
            Say(k,ItemNames[type]+"!");
            return true;
        }

        void Special(SimKart k, int type)
        {
            switch (type)
            {
                case Mallet:
                    foreach (var other in Karts)
                        if (CanTag(k,other) && Nearby(other,k.X,k.Y,k.Z,7.6f) && Reachable(k,other.X,other.Y,other.Z))
                            ItemHit(other,type,.79f,.43f);
                    break;
                case Puddle:
                    Drop(k,true);
                    break;
                case Barrel:
                case Splash:
                    float speed = k.GroundSpeed + (type == Barrel ? 25 : 19);
                    Items.Add(new SimItem {
                        Type = type, Owner = k.Seat, Life = type == Barrel ? 1.04f : .92f, X = k.X, Y = k.Y + 1.25f, Z = k.Z,
                        VX = Sin(k.Heading)*speed, VZ = Cos(k.Heading)*speed, VY = 6.1f
                    });
                    break;
                case Chaser:
                    StormsFired++;
                    nextStorm = Tick + 45*60;
                    Items.Add(new SimItem {
                        Type = Chaser, Owner = k.Seat, Life = 2.85f, StartX = k.X, StartY = k.Y + 2,
                        StartZ = k.Z, X = k.X, Y = k.Y + 2, Z = k.Z
                    });
                    break;
            }
        }

        void Drop(SimKart k, bool pad)
        {
            var a = new SimPose { X=k.X, Y=k.Y+.8f, Z=k.Z };
            var b = new SimPose { X=a.X-3.6f*Sin(k.Heading), Y=a.Y, Z=a.Z-3.6f*Cos(k.Heading) };
            float t = ClearFraction(a,b,.32f);
            float x = a.X+(b.X-a.X)*t, z = a.Z+(b.Z-a.Z)*t;
            if (!OnMap(x,z) || !DryLand(x,z)) return;
            var p = TerrainPose(x,z,k.Heading);
            Items.Add(new SimItem {
                Type = pad ? Puddle : 1, Owner = k.Seat, Life = pad ? 38 : 19,
                X = x, Y = p.Y + (pad ? .27f : .04f), Z = z, Yaw = k.Heading
            });
        }

        void AreaPrize(SimItem o)
        {
            bool pad = o.Type == Puddle, chase = o.Type == Chaser, splash = o.Type == Splash;
            if (pad && (o.Age < .6f || o.Life <= 0)) return;
            if (chase)
            {
                SimKart leader = null;
                foreach (var k in Karts)
                    if (k.Finished < 0 && !k.Running && (leader == null || k.RaceDistance > leader.RaceDistance))
                        leader = k;
                if (leader == null) { o.Life = 0; return; }
                float t = Smooth(o.Age/1.72f), orbit = o.Age*6, dive = Smooth(o.Life/.51f);
                o.X = o.StartX+(leader.X-o.StartX)*t + Cos(orbit)*dive*3.7f;
                o.Z = o.StartZ+(leader.Z-o.StartZ)*t + Sin(orbit)*dive*3.7f;
                o.Y = o.StartY+(leader.Y+.93f-o.StartY)*t + (5.1f+14*Sin(t*Pi))*dive;
                if (o.Life > 0) return;
            }
            else if (!pad && o.Life > 0)
            {
                FlyItem(o);
                if (o.Life <= 0) return;
            }
            var center = new SimPose { X=o.X, Y=o.Y, Z=o.Z };
            if (o.Life > 0 && !o.Impact)
            {
                bool touched = false;
                foreach (var k in Karts)
                    if (CanTag(Karts[o.Owner],k) && Nearby(k,o.X,o.Y-.65f,o.Z,splash ? 2.7f : 3.35f) &&
                        ClearFraction(center,PulseOrigin(k)) >= 1) { touched = true; break; }
                if (!touched) return;
            }
            o.Life = 0;
            float radius = pad ? 16 : chase ? 10 : splash ? 12 : BarrelRadius;
            foreach (var k in Karts)
                if (k.Seat != o.Owner && Nearby(k,o.X,o.Y,o.Z,radius) && ClearFraction(center,PulseOrigin(k)) >= 1)
                    ItemHit(k,o.Type,chase ? 1.28f : splash ? .92f : .8f,chase ? .16f : .32f);
        }

        void MovePrize(SimItem o)
        {
            int type = o.Type;
            if (type >= Splash) { AreaPrize(o); return; }
            if (type == 4) SteerRooster(o);
            FlyItem(o);
            if (o.Life <= 0) return;
            float radius = type == 0 ? 1.62f : type == 1 ? 3.35f : type == 8 ? 2.76f :
                type == 7 ? 1.57f : 2.02f;
            foreach (var k in Karts)
            {
                if (o.Owner == k.Seat || (o.Struck & (1 << k.Seat)) != 0) continue;
                float dx = k.X-o.X, dz = k.Z-o.Z;
                if (dx*dx+dz*dz > radius*radius || Math.Abs(k.Y+.8f-o.Y)>1.1f ||
                    !Reachable(k,o.X,o.Y-.2f,o.Z)) continue;
                float duration = type == 1 ? .81f : type == 7 ? .52f : type == 8 ? .73f : type == 4 ? .62f : .91f;
                if (!ItemHit(k,type,duration,type == 1 ? .27f : .45f)) continue;
                if (type == 8 || type == 2)
                {
                    k.Shove = (k.Lane<0 ? -1 : 1)*(type==8 ? 24 : 16);
                    k.BumpedAt = Time;
                    k.BumpForce = .71f;
                }
                o.Struck |= 1 << k.Seat;
                if (type != 8) { o.Life = 0; break; }
            }
        }

        void UpdateItems()
        {
            foreach (SimCoin c in Coins)
                if (!c.Active && Time >= c.Return) c.Active = true;
            for (int i = Items.Count-1; i >= 0; i--)
            {
                SimItem o = Items[i];
                o.Age += Dt;
                o.Life -= Dt;
                MovePrize(o);
                if (o.Life <= 0) Items.RemoveAt(i);
            }
        }
    }
}
