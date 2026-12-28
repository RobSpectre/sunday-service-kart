using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Positions are authoritative at 60 Hz. Each camera interpolates the
    // same ball, with its colour selected by the launching seat.
    public struct SimRound
    {
        public SimPose From, At;
        public int Seat, Gun, Fired, Ended, Target, Station, Slot;
        public bool Hit, Contact;
        // From a computer pilot. It never takes the last of anyone's health.
        internal bool Gentle, Defence;
        internal int GuidedSeat;
        internal int AimStation, Passed;
        internal float VX, VY, VZ, Remaining;
    }

    public sealed partial class SimKart
    {
        public float ConfirmedAt = -100;
        public int PaintTags;
        public bool ManualAim, MustReturn, Flying;
        internal bool MouseAim, PaintLocked;
        internal int LockSeat = -1, LockGun, FreeAimUntil;
        internal float WalkVX, WalkVZ;
        internal SimPose PaintSight;
        public float AimPitch, LaunchedAt = -100;
        internal float ThrowX, ThrowZ, Tumble, SpinSpeed;
        internal int Bounces;
        internal bool KnockedAside;
    }

    public sealed partial class SimRace
    {
        public const int PaintCooldown = 27, TrailTicks = 10;
        internal const float SightHeight = 1.6f;
        const float PaintRadius = .23f, BalloonRadius = 1.8f;
        // Original projectile IDs, cadence in ticks, range, flight speed and
        // dispersion. Marks are how much paint one bead leaves on the coat.
        // Bite is out of a hundred, for a kart. Push is the shove in metres
        // per second. Zero means this driver hasn't found a gun.
        public const int SMG = 1, Shotgun = 2, Rifle = 3, RPG = 4, Sniper = 12,
            Gatling = 13, Cannon = 14, Carbine = 15, Lever = 16, Plasma = 17,
            Laser = 18, Beam = 19;
        // What the aircraft carry. A laser is there the moment it is fired.
        public static bool IsLaser(int gun) => gun >= Laser;

        sealed class Marker
        {
            internal readonly string Name;
            internal readonly int Delay, Marks;
            internal readonly float Range, Speed, Spread, Bite, Push;
            internal Marker(string name, int delay, float range, float speed, float spread, int marks, float bite, float push)
            {
                Name = name; Delay = delay; Range = range; Speed = speed; Spread = spread; Marks = marks;
                Bite = bite; Push = push;
            }
        }

        static readonly Marker[] Markers = new Marker[Beam + 1];
        static SimRace()
        {
            Markers[SMG]     = new Marker("Fizz Pop",      4, 160, 255, .009f,  1, 11.5f, 1.3f);
            Markers[Shotgun] = new Marker("Triple Scoop", 18,  90, 220, .026f,  1, 12,    3.1f);
            Markers[Rifle]   = new Marker("Grape Rush",    3, 280, 420, .0035f, 2, 15,    1.5f);
            Markers[RPG]     = new Marker("Lime Splash",  60, 180,  74, 0,      6, 100,   15);
            Markers[Sniper]  = new Marker("Mint Comet",   90, 550, 620, .0007f, 5, 50,    10);
            Markers[Gatling] = new Marker("Twirl Pop",     3, 210, 345, .009f,  1, 9.2f,  1);
            Markers[Cannon]  = new Marker("Berry Punch",  42, 240, 295, .0028f, 4, 50,    12.5f);
            Markers[Carbine] = new Marker("Bubble Burst", 15, 320, 490, .0022f, 1, 20,    2.2f);
            Markers[Lever]   = new Marker("Honey Skip",   48, 430, 565, .0014f, 4, 50,    9);
            Markers[Plasma]  = new Marker("Aqua Swirl",   25, 165,  86, 0,      3, 34,    7);
            Markers[Laser]   = new Marker("Twin lasers",   8, 300, 1800, 0,     1, 9,     1.5f);
            Markers[Beam]    = new Marker("Light beam",    3, 260, 1800, 0,     1, 6.4f,  1.1f);
        }

        // Someone on foot feels a bead more than a kart does. The seat takes
        // a little of it for the driver.
        const float OnFootBite = 1.5f, InSeatBite = .86f;
        // Past this push, for an average kart, the wheels leave the road.
        const float ToppleForce = 10.5f;

        // Coins knocked out by one hit.
        static float CoinCost(int gun) => gun == Beam ? .3f : gun == Laser ? .5f : gun == RPG ? 3 : Markers[gun].Bite < 30 ? 1 : 2;

        // Hits at close range to knock out a full kart.
        public int KnockoutHits(int gun) => GunSpec(gun) == null ? 0 :
            (int)Math.Ceiling(100/(Bite(gun)*(gun == Shotgun ? 3 : 1))-.001f);
        float Bite(int gun) => Markers[gun].Bite*Tune[IsLaser(gun) ? Knob.LaserBite : Knob.PaintBite];
        float Shove(int gun) => Markers[gun].Push*Tune[IsLaser(gun) ? Knob.LaserPush : Knob.PaintPush];

        static Marker GunSpec(int gun) => gun > 0 && gun < Markers.Length ? Markers[gun] : null;
        public static string GunName(int gun) => GunSpec(gun)?.Name ?? "No blaster";
        public static int GunCooldown(int gun) => GunSpec(gun)?.Delay ?? PaintCooldown;
        static float Drop(int gun) => gun >= Plasma ? 0 : 4.905f;
        public readonly List<SimRound> Rounds = new List<SimRound>(32);
        readonly SimPose[] lastBody = new SimPose[GridSize];

        void UpdatePaint(int[] controls)
        {
            int keep = 0;
            foreach (var k in Karts)
            {
                if (k.Piloting) AirFire(k);
                if ((!k.Running && Arena==null) || k.Respawn!=0 || k.MustReturn || k.Aloft || k.Finished >= 0 || k.Hit > Time || GunSpec(k.Gun) == null)
                {
                    k.LockSeat = -1;
                    continue;
                }
                // Space out computer throws. A held player button repeats
                // at a comfortable pace without requiring precise timing.
                bool paint = Arena != null ? k.Firing : k.Gunner && k.CPU ? Time>3 && (Tick+17*k.Seat)%(GentleBots?155:100)<15 : k.CPU ? (Tick + 21*k.Seat)%(GentleBots?215:153) == 0 || NearBalloons(k) :
                    (Read(controls,k.Seat) & (64 << 5)) != 0;
                bool burst = k.Gun == Carbine && k.BurstLeft > 0;
                bool fire = (paint || burst) && !k.Rolling && Tick - k.LastPulseTick >= (Crown ? 21 : burst ? 3 : GunCooldown(k.Gun));
                if (k.CPU && !fire) continue;
                var ball = AimPaint(k,paint,Read(controls,k.Seat));
                if (fire && (!k.CPU || burst || k.PaintLocked)) Launch(k,ball,burst);
            }

            for (int i = 0; i < Rounds.Count; i++)
            {
                var ball = Rounds[i];
                if (ball.Ended == 0) AdvancePaint(ref ball);
                if (ball.Ended == 0 || Tick - ball.Ended < TrailTicks) Rounds[keep++] = ball;
            }
            if (keep < Rounds.Count) Rounds.RemoveRange(keep,Rounds.Count - keep);
            foreach (var k in Karts)
                lastBody[k.Seat] = new SimPose { X = k.X, Y = k.Y, Z = k.Z };
        }

        // Resolve once after every seat has moved. The HUD reads this tick's
        // solution without changing locks, consuming randomness or firing.
        SimRound AimPaint(SimKart k, bool paint, int bits)
        {
            float sx = Sin(k.Heading), sz = Cos(k.Heading);
            if(Crown && (bits&RearThrow)!=0){sx=-sx;sz=-sz;}
            var spec = Markers[k.Gun];
            var from = new SimPose { X = k.X, Y = k.Y + SightHeight, Z = k.Z };
            float speed = spec.Speed;
            var ball = new SimRound {
                Seat = k.Seat, Fired = Tick, From = from, At = from, Target = -1,
                Gun = k.Gun, Remaining = spec.Range, Passed = -1,
                AimStation = -1, Station = -1, Slot = -1,
                VX = sx*speed*Cos(k.AimPitch), VZ = sz*speed*Cos(k.AimPitch),
                VY = speed*Sin(k.AimPitch)
            };
            // The crew's turret must shoot exactly where it is pointed.
            bool assist = !Crown && !(k.Gunner && !k.CPU) && !k.MouseAim && (!k.ManualAim || Tick >= k.FreeAimUntil);
            int target = -1;
            if (assist && !AimBalloon(k,ref ball,speed))
                target = AimKart(k,ref ball,speed,sx,sz);
            k.PaintSight = PreviewPaint(ref ball,out int hit);
            k.PaintLocked = ball.AimStation >= 0 || hit >= 0;
            k.LockSeat = k.ManualAim && target == hit ? target : -1;
            // Follow only while firing with a resting stick. Even a small
            // correction leaves rotation entirely in the player's hands.
            if (k.LockSeat >= 0 && paint && (bits & (0x7f000000 | 16)) == PackAim(0,0))
            {
                var other = Karts[target];
                float x = other.X-k.X, z = other.Z-k.Z;
                float pitch = Bearing(other.Y+1.1f-from.Y,(float)Math.Sqrt(x*x+z*z));
                k.Heading = k.Motion = Angle(k.Heading + Clamp(Angle(Bearing(x,z)-k.Heading)*.28f,-.05f,.05f));
                k.AimPitch = Clamp(k.AimPitch + Clamp((pitch-k.AimPitch)*.28f,-.025f,.025f),-.49f,.62f);
            }
            return ball;
        }

        void Launch(SimKart k, SimRound ball, bool burst)
        {
            var spec = Markers[k.Gun];
            float speed = spec.Speed, sx = Sin(k.Heading), sz = Cos(k.Heading);
            if (CrewBattle && k.Gunner) Karts[k.Seat-1].Shield=k.Shield=0;
            k.LastPulseTick = Tick;
            if (k.Gun == Carbine) k.BurstLeft = burst ? k.BurstLeft - 1 : 2;

            // Use a local stream so a scatter of three paintballs cannot
            // affect any other driver's steering or prize rolls.
            uint state = Next(seed ^ unchecked((uint)Tick*0x9e3779b9u) ^ (uint)k.Seat);
            int count = k.Gun == Shotgun ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                // The centre bead goes exactly where the sight predicted.
                // Triple Scoop still fans out its two outer beads.
                if (i == 0 && !k.CPU) { Rounds.Add(ball); continue; }
                state = Next(state);
                float angle = Tau*((state >> 8)/16777216f + i/(float)count);
                state = Next(state);
                float spread = spec.Spread * (.32f + .68f*((state >> 8)/16777216f));
                if (count > 1 && i == 0) spread *= .18f;
                if (k.CPU && GentleBots) spread += .018f;
                float dx = ball.VX/speed + sz*Sin(angle)*spread;
                float dz = ball.VZ/speed - sx*Sin(angle)*spread;
                float dy = ball.VY/speed + Cos(angle)*spread;
                float scale = speed/(float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
                var paint = ball;
                paint.VX = dx*scale; paint.VY = dy*scale; paint.VZ = dz*scale;
                Rounds.Add(paint);
            }
        }

        bool NearBalloons(SimKart k) => k.UpcomingStation >= 0 && k.Cut < 0 && k.StationGap <= PopRange &&
            Stations[k.UpcomingStation].Type == SimStation.Pop;

        bool AimBalloon(SimKart k, ref SimRound ball, float speed)
        {
            if (!NearBalloons(k)) return false;
            int slot = k.Lane < -BalloonLane/2 ? 0 : k.Lane > BalloonLane/2 ? 2 : 1;
            // In manual aim only snap to the balloon under the reticle.
            // Facing away from a station must leave kart tags available.
            if (k.ManualAim || k.Piloting)
            {
                float best = .993f;
                slot = -1;
                for (int i = 0; i < 3; i++)
                {
                    var p = StationTarget(Stations[k.UpcomingStation],i);
                    float dx = p.X-ball.From.X, dy = p.Y-ball.From.Y, dz = p.Z-ball.From.Z;
                    float length = (float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
                    float dot = (dx*ball.VX+dy*ball.VY+dz*ball.VZ)/(speed*Math.Max(.01f,length));
                    if (dot > best) { best = dot; slot = i; }
                }
                if (slot < 0) return false;
            }
            var target = StationTarget(Stations[k.UpcomingStation],slot);
            var from = ball.From;
            float x = target.X - from.X, y = target.Y - from.Y, z = target.Z - from.Z;
            if (ClearFraction(from,target,PaintRadius) < 1) return false;
            float flight = (float)Math.Sqrt(x*x+y*y+z*z) / speed;
            if (flight < .001f || flight*speed > ball.Remaining) return false;
            y += Drop(ball.Gun)*flight*flight;
            float scale = speed/(float)Math.Sqrt(x*x+y*y+z*z);
            ball.VX = x*scale;
            ball.VZ = z*scale;
            ball.VY = y*scale;
            ball.AimStation = k.UpcomingStation;
            ball.Slot = slot;
            return true;
        }

        static void PaintVelocity(SimKart k,out float vx,out float vz)
        {
            vx = k.Running ? k.WalkVX : Sin(k.Motion)*k.GroundSpeed;
            vz = k.Running ? k.WalkVZ : Cos(k.Motion)*k.GroundSpeed;
        }

        SimPose FutureBody(SimKart k,float seconds)
        {
            PaintVelocity(k,out float vx,out float vz);
            float x = k.X+vx*seconds, z = k.Z+vz*seconds, y = k.Y;
            if (k.Chopper) y=Clamp(y+k.VerticalSpeed*seconds,0,CruiseHeight);
            else if (k.Piloting) y += k.VerticalSpeed*seconds;
            else if (k.Air > 0)
                y += Math.Max(-k.Height,seconds*(k.VerticalSpeed-.5f*Gravity(k)*seconds));
            else if (Arena!=null) y=Arena.Floor(x,z);
            else if (Track.Terrain != null && !OnDeck(k.Distance))
                y += Track.Ground(x,z)-Track.Ground(k.X,k.Z);
            return new SimPose { X=x, Y=y, Z=z };
        }

        // Solve |offset + velocity*t| = speed*t, then refine for grade,
        // jumps and paint drop. The first segment flies on the release tick.
        bool Intercept(SimRound ball, SimKart other, float speed, out SimPose point)
        {
            point = default(SimPose);
            PaintVelocity(other,out float vx,out float vz);
            float x = other.X-ball.From.X, z = other.Z-ball.From.Z, y = other.Y+1.1f-ball.From.Y;
            float dot = x*vx+z*vz, gap = speed*speed-vx*vx-vz*vz;
            float d2 = x*x+y*y+z*z, disc = dot*dot+gap*d2;
            if (disc < 0 || Math.Sqrt(disc) <= dot) return false;
            float t = d2/((float)Math.Sqrt(disc)-dot);
            for (int pass=0;pass<3;pass++)
            {
                point = FutureBody(other,Math.Max(0,t-Dt));
                point.Y += 1.1f+Drop(ball.Gun)*t*t;
                x = point.X-ball.From.X; y = point.Y-ball.From.Y; z = point.Z-ball.From.Z;
                t = (float)Math.Sqrt(x*x+y*y+z*z)/speed;
            }
            return t > .0001f && speed*t <= ball.Remaining;
        }

        int AimKart(SimKart k, ref SimRound ball, float speed, float sx, float sz)
        {
            var from = ball.From;
            float best = float.PositiveInfinity;
            int seat = -1;
            int locked = k.ManualAim && k.Gun == k.LockGun ? k.LockSeat : -1;
            for (int i = locked >= 0 ? -1 : 0; i < Karts.Length; i++)
            {
                if (i == locked) continue;
                var other = Karts[i < 0 ? locked : i];
                if (!Opponent(k,other) || other.Shield > Time || other.Hit > Time || other.Dodging || other.Falling ||
                    (Arena==null && HoopApproach(other))) continue;
                float x = other.X-from.X, z = other.Z-from.Z, y = other.Y+1.1f-from.Y;
                float along = x*sx + z*sz;
                float d2 = x*x+y*y+z*z;
                if (along <= 0 || d2 > ball.Remaining*ball.Remaining) continue;
                float score = along;
                if (k.ManualAim)
                {
                    float range = along*Cos(k.AimPitch)+y*Sin(k.AimPitch);
                    float cone = k.Gun==Sniper ? (i<0 ? .22f : .13f) : (i<0 ? .34f : .21f);
                    float miss = (float)Math.Sqrt(Math.Max(0,d2-range*range));
                    float radius = .95f+range*cone;
                    if (range <= 0 || miss > radius) continue;
                    float gap = Math.Max(0,miss-BodyRadius(other))/radius;
                    score = gap*gap+.16f*range/ball.Remaining;
                }
                else if (Math.Abs(x*sz-z*sx) > 2.8f+.44f*along || Math.Abs(y)>(Arena!=null ? 13 : 4)+.12f*along) continue;
                var body = new SimPose { X=other.X, Y=other.Y+1.1f, Z=other.Z };
                if (score >= best || ClearFraction(from,body,PaintRadius) < 1 ||
                    !Intercept(ball,other,speed,out var to)) continue;
                x = to.X-from.X; y = to.Y-from.Y; z = to.Z-from.Z;
                if (x*sx+z*sz <= 0) continue;
                float scale = speed/(float)Math.Sqrt(x*x+y*y+z*z);
                ball.VX = x*scale; ball.VY = y*scale; ball.VZ = z*scale;
                seat = other.Seat;
                best = score;
                if (i < 0) break;
            }
            return seat;
        }

        static float BodyRadius(SimKart k) => k.Piloting ? 2.5f : !k.Running ? 1.6f : k.Sliding || k.Crawling ? .58f : .87f;

        // Sweep against moving karts in relative space to avoid skipping a
        // fast crossing. Ignore resets, which can teleport across the track.
        static float Entry(SimPose from, SimPose to, SimPose prev, SimPose body, float radius)
        {
            float ox = body.X-prev.X, oy = body.Y-prev.Y, oz = body.Z-prev.Z;
            if (ox*ox+oy*oy+oz*oz > 9) ox = oy = oz = 0;
            float x = from.X-body.X+ox, z = from.Z-body.Z+oz, y = from.Y-body.Y+oy-1.1f;
            float dx = to.X-from.X-ox, dz = to.Z-from.Z-oz, dy = to.Y-from.Y-oy;
            return SphereEntry(x,y,z,dx,dy,dz,radius);
        }

        static float SphereEntry(float x,float y,float z,float dx,float dy,float dz,float radius)
        {
            float c = x*x+y*y+z*z - radius*radius;
            if (c <= 0) return 0;
            float dot = x*dx+y*dy+z*dz, length = dx*dx+dy*dy+dz*dz;
            float discriminant = dot*dot - length*c;
            if (dot >= 0 || discriminant < 0) return 2;
            return (-dot - (float)Math.Sqrt(discriminant))/length;
        }

        // Preview and live paint use identical fixed steps, cover, floor and
        // swept hit volumes. Only live flight can tag a racer or pop a balloon.
        float PaintSegment(ref SimRound ball, out SimPose b)
        {
            var a = ball.From = ball.At;
            float speed = Markers[ball.Gun].Speed;
            float travel = Math.Min(ball.Remaining, speed*Dt);
            float dt = travel / speed, drop = Drop(ball.Gun)*dt;
            ball.Remaining -= travel;
            b = new SimPose {
                X = a.X + ball.VX*dt, Z = a.Z + ball.VZ*dt,
                Y = a.Y + (ball.VY - drop)*dt
            };
            ball.VY -= 2*drop;
            float limit = ClearFraction(a,b,PaintRadius);
            if (Battle)
                foreach (var slot in Fleet)
                    if (ParkedInBattle(slot))
                        limit=Math.Min(limit,Entry(a,b,slot.ParkedPose,slot.ParkedPose,1.45f+PaintRadius));
            float floor = TerrainPose(b.X,b.Z,0,a.Y).Y + PaintRadius;
            if (b.Y < floor && a.Y > b.Y) limit = Math.Min(limit,Clamp((a.Y-floor)/(a.Y-b.Y),0,1));
            return limit;
        }

        static float BalloonEntry(SimPose a,SimPose b,SimPose p) =>
            SphereEntry(a.X-p.X,a.Y-p.Y,a.Z-p.Z,b.X-a.X,b.Y-a.Y,b.Z-a.Z,BalloonRadius+PaintRadius);

        SimPose PreviewPaint(ref SimRound shot,out int hit)
        {
            var owner = Karts[shot.Seat];
            var ball = shot;
            bool free = ball.AimStation < 0 && NearBalloons(owner);
            float seconds = 0;
            hit = -1;
            while (ball.Remaining > 0)
            {
                float limit = PaintSegment(ref ball,out var b);
                var a = ball.From;
                if (ball.AimStation >= 0)
                {
                    var p = StationTarget(Stations[ball.AimStation],ball.Slot);
                    limit = Math.Min(limit,BalloonEntry(a,b,p));
                }
                else
                {
                    hit = PaintTarget(ball,a,b,ref limit,seconds);
                    // A mouse shot only claims a private balloon on its
                    // actual path. Never pull the barrel off the pointer.
                    if (free) for (int i=0;i<3;i++)
                    {
                        var p = StationTarget(Stations[owner.UpcomingStation],i);
                        float t = BalloonEntry(a,b,p);
                        if (t >= limit) continue;
                        limit = t;
                        hit = -1;
                        shot.AimStation = owner.UpcomingStation;
                        shot.Slot = i;
                    }
                }
                if (limit < 1) return Between(a,b,limit);
                ball.At = b;
                seconds += Dt;
            }
            return ball.At;
        }

        void AdvancePaint(ref SimRound ball)
        {
            if (ball.Defence && ball.Gun==RPG)
            {
                var air=Karts[ball.GuidedSeat];
                if (!air.Chopper || air.Height<1.5f || air.Respawn!=0) { ball.Ended=Tick; return; }
                Direct(ref ball,PulseOrigin(air),Markers[RPG].Speed);
            }
            float limit = PaintSegment(ref ball,out var b);
            var a = ball.From;
            var owner = Karts[ball.Seat];
            if (ball.AimStation >= 0)
            {
                // Each driver's targets are independent. Another kart can't
                // intercept a throw, but the road and scenery still can.
                var station = Stations[ball.AimStation];
                var p = StationTarget(station,ball.Slot);
                float t = BalloonEntry(a,b,p);
                if (t < limit)
                {
                    limit = t;
                    if (owner.CollectStar(station,ball.Slot,Time))
                    {
                        ball.Station = station.Index;
                        UpdateStation(owner,owner.Distance);
                    }
                }
            }
            else
            {
                float cover = limit;
                int target = PaintTarget(ball,a,b,ref limit);
                if (ball.Gun == Lever && ball.Passed < 0 && target >= 0 &&
                    Tag(ref ball,Karts[target],1,a))
                {
                    ball.Passed = target;
                    limit = cover;
                    target = PaintTarget(ball,a,b,ref limit);
                }
                if (target >= 0) ball.Target = target;
            }
            ball.At = Between(a,b,limit);
            if (limit >= 1 && ball.Remaining > 0) return;
            ball.Ended = Tick;
            ball.Contact = limit < 1;
            if (ball.AimStation >= 0) return;
            if (ball.Defence)
            {
                if (ball.Target>=0) Tag(ref ball,Karts[ball.Target],1,a);
            }
            else if (ball.Gun == RPG || ball.Gun == Plasma)
            {
                float radius = ball.Gun == Plasma ? 4 : 6;
                int direct = ball.Target;
                foreach (var k in Karts)
                {
                    if (k.Seat == ball.Seat) continue;
                    float x = k.X-ball.At.X, y = k.Y+1-ball.At.Y, z = k.Z-ball.At.Z;
                    float gap = x*x+y*y+z*z;
                    if (gap > radius*radius) continue;
                    var p = new SimPose { X = k.X, Y = k.Y+1, Z = k.Z };
                    if (ClearFraction(ball.At,p) < 1) continue;
                    if (k.Dodging && k.EvadedTick < k.MoveTick) Evaded(k);
                    // The splash is weaker towards its edge and pushes away
                    // from where the balloon burst.
                    if (k.Seat == direct) Tag(ref ball,k,1,a);
                    else Tag(ref ball,k,.55f-.25f*(float)Math.Sqrt(gap)/radius,ball.At);
                }
            }
            else if (ball.Target >= 0 && ball.Target != ball.Passed)
                Tag(ref ball,Karts[ball.Target],ball.Passed >= 0 ? .5f : 1,a);
        }

        internal int PaintTarget(SimRound ball, SimPose a, SimPose b, ref float limit, float prediction = -1)
        {
            int target = -1;
            foreach (var k in Karts)
            {
                if (ball.Defence && (!k.Chopper || k.Height<1.5f)) continue;
                if (!Opponent(Karts[ball.Seat],k) || k.Seat == ball.Passed || k.Hit > Time ||
                    k.Falling || AirDodging(k)) continue;
                var body = prediction > 0 ? FutureBody(k,prediction) : new SimPose { X=k.X, Y=k.Y, Z=k.Z };
                var prev = prediction > 0 ? FutureBody(k,prediction-Dt) :
                    ball.Fired == Tick ? body : lastBody[k.Seat];
                var low = body; var lower = prev;
                low.Y -= Duck(k);
                lower.Y -= Duck(k);
                float t = k.Dodging ? 1e9f : Entry(a,b,lower,low,BodyRadius(k));
                if (t >= limit)
                {
                    if (prediction < 0) Evade(k,a,b,prev,body,limit);
                    continue;
                }
                limit = t;
                target = k.Seat;
            }
            return target;
        }

        // A share of one means a direct hit. The push points from there.
        internal bool Tag(ref SimRound ball, SimKart target, float share, SimPose from)
        {
            if (!Opponent(Karts[ball.Seat],target) || target.Hit > Time || target.Shield > Time || target.Dodging || target.Falling) return false;
            if (target.Piloting) return TagAircraft(ref ball,target,share);
            // Don't stop a racer in the run-up or flight through a hoop.
            // A standing start on the ramp cannot reach the scoring plane.
            if (Arena==null && HoopApproach(target)) return false;
            var owner = Karts[ball.Seat];
            var spec = Markers[ball.Gun];
            ball.Hit = true;
            ball.Target = target.Seat;
            target.TaggedAt = owner.ConfirmedAt = Time;
            if(!FollowHost)owner.PaintTags++;
            Stain(target,owner,ball.At,(int)Math.Ceiling(spec.Marks*share));
            // Light washes off sooner than paint.
            Soak(target,spec.Marks*share*(IsLaser(ball.Gun) ? .4f : 1));
            float bite = Bite(ball.Gun)*share*(Arena != null ? (CrewBattle ? .4f : .6f)*target.Vulnerability : Teams ? .45f : 1);
            int spare = ball.Gentle ? SparedHP : 0;
            target.DriverHP = Wear(target.DriverHP,bite*(target.Running ? OnFootBite : InSeatBite),ref target.DriverScratch,spare);
            if (!target.Running) target.KartHP = Wear(target.KartHP,bite,ref target.KartScratch,spare);

            // Along the shot, or away from where a splash went off.
            float x = share < .56f && ball.Passed < 0 ? target.X-from.X : ball.VX;
            float z = share < .56f && ball.Passed < 0 ? target.Z-from.Z : ball.VZ;
            float length = Math.Max(.01f,(float)Math.Sqrt(x*x+z*z));
            x /= length; z /= length;
            bool blast = ball.Gun == RPG;
            float push = Shove(ball.Gun)*(share < 1 ? .4f+share : 1);
            bool finished = target.DriverHP == 0 || target.KartHP == 0;
            LoseCoins(target,CoinCost(ball.Gun)+(finished ? 4 : 0),x,z);
            if (Arena != null)
            {
                ArenaHit(owner,target);
                if (!finished && !Crown) Stagger(target,x*push,z*push);
            }
            else if (finished && Teams)
            {
                // Stay aboard. A knockout spins the crew out together.
                target.KartHP = target.DriverHP = 100;
                if (!CanTopple(target) || !Topple(target,Shot,x,z)) target.Speed *= .45f;
                target.Shield = Time+2;
                Wash(target);
            }
            else if (finished) Eject(target,x,z);
            else if (target.Running) Stagger(target,x*push,z*push);
            else if ((blast || push > ToppleForce*Weight(target.Vehicle)) && CanTopple(target))
            {
                Topple(target,blast ? Burst : Shot,x,z,blast ? .5f+share : .8f);
                Say(target,blast ? "Kaboom!" : "Splat!");
            }
            else Jolt(target,x,z,push);
            return true;
        }

        // Small bites add up. Only whole points show on the bar.
        static int Wear(int hp, float bite, ref float scratch, int spare = 0)
        {
            scratch += bite;
            int whole = (int)scratch;
            scratch -= whole;
            return Math.Max(Math.Min(spare,hp),hp-whole);
        }

        bool HoopApproach(SimKart k) => !k.Running && k.UpcomingStation >= 0 && k.StationGap < 42 &&
            Stations[k.UpcomingStation].Type == SimStation.Ramp;

        void UpdateHealth(SimKart k)
        {
            if (k.Finished >= 0) return;
            if (k.Flying) { TumbleDriver(k); return; }
            if (k.Crashing) return;
            if (k.StaggerX != 0 || k.StaggerZ != 0) Reel(k);
            if (k.DriverHP <= 0 || k.KartHP <= 0) { Eject(k); return; }
            if (k.Hit <= Time) k.Hit = 0;
        }

        // Knocked back a step or two, never through a fence or the stripe.
        void Stagger(SimKart k, float x, float z)
        {
            // In the middle of a leap it carries them along instead.
            if (k.Air > 0) { k.LeapX += x*.5f; k.LeapZ += z*.5f; }
            else
            {
                k.StaggerX = Clamp(k.StaggerX+x*.7f,-8,8);
                k.StaggerZ = Clamp(k.StaggerZ+z*.7f,-8,8);
            }
            k.BumpedAt = Time;
            k.BumpForce = Clamp((float)Math.Sqrt(x*x+z*z)/14,.05f,.7f);
        }

        void Reel(SimKart k)
        {
            float x = k.StaggerX*Dt, z = k.StaggerZ*Dt;
            k.StaggerX = Ease(k.StaggerX,0,7); k.StaggerZ = Ease(k.StaggerZ,0,7);
            if (!k.Running || Math.Abs(k.StaggerX)+Math.Abs(k.StaggerZ) < .2f) { k.StaggerX = k.StaggerZ = 0; return; }
            var here = FootGround(k.X,k.Z,k.RoadYaw,Level(k));
            var p = FootGround(k.X+x,k.Z+z,k.RoadYaw,here.Y);
            if (k.Air > 0 || !ClearStep(here,p) || OverStripe(k.X,k.Z,p.X,p.Z)) { k.StaggerX = k.StaggerZ = 0; return; }
            k.X = p.X; k.Z = p.Z;
            k.Y = p.Y+k.RampHeight+k.Height;
        }

        // Only the leading face of a moving kart can launch a runner. Motion
        // follows the tyres even in reverse. A glancing hit also kicks sideways.
        internal void RunOver(SimKart car, SimKart feet)
        {
            if (car.Finished >= 0 || feet.Finished >= 0 || car.Crashing || car.Rail || car.Air > 0 ||
                car.GroundSpeed < 5 || feet.Flying || feet.MustReturn || feet.Dodging || feet.Aloft ||
                // Give a new runner a quarter second to clear their door.
                feet.Gunner || Tick-feet.SteppedOut<15 || feet.Shield > Time || feet.Hit > Time || Math.Abs(feet.Y-car.Y) > 1.25f) return;
            float x = feet.X-car.X, z = feet.Z-car.Z, fx = Sin(car.Motion), fz = Cos(car.Motion);
            float along = x*fx+z*fz, side = x*fz-z*fx;
            if (along < 0 || along > 2.1f || Math.Abs(side) > 1.45f ||
                car.GroundSpeed-feet.WalkVX*fx-feet.WalkVZ*fz < 4 || !Reachable(car,feet.X,feet.Y,feet.Z)) return;
            float dx = fx+side*fz*.65f, dz = fz-side*fx*.65f;
            float speed = Clamp(car.GroundSpeed*.48f,6,21)/feet.Driver.Inertia;
            LoseCoins(feet,3,dx,dz);
            Eject(feet,dx,dz,true);
            feet.ThrowX = dx*speed/Length2(dx,dz);
            feet.ThrowZ = dz*speed/Length2(dx,dz);
            feet.VerticalSpeed = 7+.48f*speed;
            feet.BumpedAt = Time;
            feet.BumpForce = Math.Min(1,speed/16);
        }

        // Out of paint. The driver goes one way over the bonnet while the
        // empty kart cartwheels along the same shot.
        internal void Eject(SimKart k, float shotX = 0, float shotZ = 0, bool knockedAside = false)
        {
            bool seated = !k.Running;
            if (seated)
            {
                Park(k);
                var wreck = k.StripChassis();
                wreck.Finished = -1;
                if (Topple(wreck,Knockout,shotX,shotZ)) ParkWreck(k);
            }
            // In a star move the driver may already be well above the seat.
            float up = .5f+k.Rise;
            LoseCombo(k);
            float speed = Math.Min(4,k.GroundSpeed*.1f);
            StopKart(k);
            k.Running = k.Flying = true;
            k.KnockedAside = knockedAside;
            k.MustReturn = !knockedAside;
            k.ManualAim = k.Hopping = k.Rail = k.OnRamp = false;
            k.AimPitch = k.Magnet = k.Tumble = k.Ceiling = 0;
            k.AirGoal = -1;
            k.StaggerX = k.StaggerZ = k.Rock = k.RockRate = k.Nod = k.NodRate = 0;
            k.ReturnTick = k.SideHop = k.Bounces = 0;
            k.LaunchedAt = Time;
            k.Hit = Time + 3;
            k.VerticalSpeed = 16 + speed*.5f;
            k.Height += up;
            k.Y += up;
            k.Air = 1;
            // Everyone comes out in their own way.
            uint toss = Next(seed ^ unchecked((uint)Tick*0x9e3779b9u) ^ (uint)(k.Seat*7919+17));
            float wild = (toss >> 8)/16777216f;
            k.SpinSpeed = ((toss & 64) == 0 ? 1 : -1)*(7.2f+3.6f*wild);
            if (knockedAside) { Say(k,"Bonk!"); return; }
            // Pick a clear landing corridor, along the shot if there is
            // room and otherwise towards the track. Checking the ground
            // route too means a CPU can run the same path back.
            float inward = k.Lane > 0 ? -1 : 1;
            float best = 0;
            bool aimed = shotX != 0 || shotZ != 0;
            k.ThrowX = k.ThrowZ = 0;
            for (int i = aimed ? -1 : 0; i < 8 && best < ThrowRoom; i++)
            {
                float yaw = i < 0 ? Bearing(shotX,shotZ) : k.RoadYaw + inward*(1.07f + i*Pi/4);
                float x = Sin(yaw), z = Cos(yaw);
                var prev = FootGround(k.X,k.Z,k.RoadYaw,Level(k));
                for (int j = 1; j <= ThrowRoom; j++)
                {
                    var next = FootGround(k.X+x*j,k.Z+z*j,k.RoadYaw,prev.Y);
                    if (!ClearStep(prev,next)) break;
                    prev = next;
                    if (j <= best) continue;
                    best = j;
                    float push = Math.Min(9.4f+speed*.33f,j*.74f);
                    k.ThrowX = x*push;
                    k.ThrowZ = z*push;
                }
            }
            Say(k,"Boing!",1);
        }

        const int ThrowRoom = 14;

        // The torso is a fixed-step ballistic body. Spin, drag and bounce
        // come from the same impulses on every machine, even off camera.
        void TumbleDriver(SimKart k)
        {
            var under = FootGround(k.X,k.Z,k.RoadYaw,Level(k));
            var p = FootGround(k.X+k.ThrowX*Dt,k.Z+k.ThrowZ*Dt,k.RoadYaw,under.Y);
            float fall = k.VerticalSpeed - 31*Dt;
            float height = k.Y + (fall+k.VerticalSpeed)*.5f*Dt;
            var head = new SimPose { X=p.X, Y=height+1, Z=p.Z };
            if (!ClearStep(under,p) || ClearFraction(PulseOrigin(k),head,.45f)<1)
            {
                p = under;
                k.ThrowX *= -.33f;
                k.ThrowZ *= -.33f;
                if (fall > 0 && SolidAt(k.X,height,k.Z)) fall = -fall*.28f;
            }
            k.ThrowX *= .994f;
            k.ThrowZ *= .994f;
            k.Tumble += k.SpinSpeed*Dt;
            k.X = p.X;
            k.Z = p.Z;
            k.Height = Math.Max(0,height-p.Y);
            k.Y = p.Y+k.Height;
            k.VerticalSpeed = fall;
            k.Air = Math.Max(.001f,(fall+(float)Math.Sqrt(fall*fall+62*k.Height))/31);
            if (k.Height > 0 || fall > 0) return;
            if (k.Bounces++ < 2 && fall < -4.5f)
            {
                // Bounce like a dropped toy, each one lower and lazier.
                k.VerticalSpeed = -fall*(k.Bounces == 1 ? .38f : .3f);
                k.SpinSpeed *= k.Bounces == 1 ? -.72f : .5f;
                k.ThrowX *= .5f;
                k.ThrowZ *= .5f;
                k.BumpedAt = Time;
                k.BumpForce = Clamp(-fall/18,.2f,.9f);
                return;
            }
            k.Landed = Time;
            if (k.KnockedAside)
            {
                k.Flying = k.KnockedAside = false;
                k.Air = k.Height = k.VerticalSpeed = k.Hit = 0;
                k.Shield = Time + 1.6f;
                return;
            }
            // Even a short bounce under cover needs a real step before
            // boarding. The flight itself never adds walking distance.
            k.ReturnStartTravel = k.Travel;
            k.AbandonTick = Tick + 600;
            k.HandsOff = true;
            k.Scramble = 0;
            k.Flying = false;
            k.Air = k.Height = k.VerticalSpeed = k.Hit = 0;
            // A driver who is back on their feet starts afresh, so the next
            // drop of paint is never the last straw.
            k.DriverHP = 100;
            if (k.KartHP <= 0) k.KartHP = 100;
            k.Shield = Time + 2.5f;
            FaceKart(k);
            Say(k,"Crawl back to your kart!",1.6f);
        }
    }
}
