using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public bool Gunner { get; internal set; }
        public int Score { get; internal set; }
        internal int Respawn, Respawns;
        internal float RearYaw;
        internal bool Firing;
    }

    public sealed partial class SimRace
    {
        public readonly MatchMode Mode;
        public readonly SimArena Arena;
        public bool CrewBattle => Mode == MatchMode.TeamBattle;
        public bool Teams => Mode == MatchMode.Teams || CrewBattle;
        public bool Crown => Mode == MatchMode.Crown;
        public const int MatchSeconds = 180, CrownTicks = 30*60, TagGoal = 10;
        public int Carrier { get; private set; } = -1;
        public SimPose CrownAt { get; private set; }
        int droppedBy = -1, droppedAt;
        const int Trigger = 64 << 5;
        static readonly int[] BattleGuns = { SMG,Shotgun,Carbine,Cannon,Plasma };

        // In a crew the even seat owns the chassis. Both seats keep their
        // network input slot and their own camera, paint colour and controls.
        void SeatGunners(int[] controls)
        {
            for (int i=1;i<Karts.Length;i+=2)
            {
                var gun=Karts[i];
                var car=Karts[i-1];
                bool first=!gun.Gunner;
                gun.Running=gun.Gunner=true;
                gun.Gun=CrewBattle ? MountedGun(car.Ride) : SMG;
                if (CrewBattle)
                {
                    gun.Score=car.Score;
                    gun.Respawn=car.Respawn;
                    if (first || car.ChangedAt==Tick)
                    {
                        gun.BurstLeft=0;
                        gun.RearYaw=Pi;
                        gun.AimPitch=0;
                        gun.LockSeat=-1;
                    }
                }
                gun.Distance=car.Distance; gun.Lane=car.Lane; gun.Cut=car.Cut;
                gun.Lap=car.Lap; gun.Finished=car.Finished;
                gun.DriverHP=car.DriverHP; gun.KartHP=car.KartHP;
                gun.X=car.X-1.68f*Sin(car.Heading);
                gun.Z=car.Z-1.68f*Cos(car.Heading);
                gun.Y=car.Y+1.35f;
                gun.Hit=car.Crashing ? Time+.1f : car.Hit;
                if (first) gun.RearYaw=Pi;
                gun.Heading=Angle(car.Heading+gun.RearYaw);
                if (!first && gun.Respawn==0)
                {
                    int bits=Read(controls,i);
                    if (bits<0)
                    {
                        var rival=ClosestEnemy(gun);
                        if (rival!=null) TurnTo(gun,rival.X,rival.Z,3.1f);
                    }
                    else
                    {
                        AimByHand(gun,bits);
                        if ((bits & BoardBit)!=0) gun.Heading=Angle(car.Heading+Pi);
                    }
                    if (CrewBattle)
                    {
                        gun.Firing=bits<0 ? (Tick+17*i)%72<30 : (bits&Trigger)!=0;
                        if (gun.Firing && bits>=0) car.Shield=0;
                    }
                    gun.RearYaw=Angle(gun.Heading-car.Heading);
                }
                if (CrewBattle) gun.Shield=car.Shield;
                gun.Yaw=gun.Motion=gun.Heading;
            }
        }

        void AimByHand(SimKart k,int bits)
        {
            ReadAim(k,bits);
            if (k.ManualAim) return;
            // A second player sharing the keyboard has no pointer.
            float yaw=(bits&4)!=0 ? -1 : (bits&8)!=0 ? 1 : 0;
            k.Heading=Angle(k.Heading+yaw*3.4f*Dt);
        }

        void StartArena()
        {
            for (int i=0;i<SimArena.Count;i++)
            {
                float top=Arena.Top(i);
                if (top>0) AddSolid(Arena.X(i),Arena.Z(i),SimArena.Tile/2,SimArena.Tile/2,0,-2,top,0);
            }
            CrownAt=TerrainPose(0,0,0);
            foreach (var k in Karts)
            {
                if (CrewBattle && (k.Seat&1)!=0) continue;
                if (CrewBattle && k.Seat>=Humans) k.Ride=(BattleRide)(k.Seat/2%RideCount);
                Spawn(k);
                if (Battle && k.KartId<BattleModels.Length)
                {
                    k.Ride=PadRide(k.KartId);
                    ReturnBattleKart(k);
                }
            }
            if (CrewBattle) SeatGunners(null);
        }

        void Spawn(SimKart k)
        {
            int cell=Arena.Spawn(CrewBattle ? k.Seat/2 : k.Seat);
            if (k.Respawn>0)
            {
                // Restart at the least contested pad, with a short grace period.
                float best=-1;
                for (int i=0;i<GridSize;i++)
                {
                    int pad=Arena.Spawn((i+k.Seat+k.Respawns)%GridSize);
                    float nearest=float.PositiveInfinity;
                    foreach (var other in Karts)
                        if (other!=k && !other.Gunner && other.Respawn==0)
                            nearest=Math.Min(nearest,Length2(other.X-Arena.X(pad),other.Z-Arena.Z(pad)));
                    if (nearest>best) { best=nearest; cell=pad; }
                }
                k.Respawns++;
            }
            StopKart(k);
            k.Running=Battle;
            k.Gun=CrewBattle ? 0 : SMG;
            if (CrewBattle)
            {
                k.ChangedAt=Tick;
                k.PickUntil=Math.Max(Tick,180)+300;
            }
            k.X=Arena.X(cell); k.Z=Arena.Z(cell); k.Y=Arena.Top(cell);
            k.Motion=k.Heading=k.RoadYaw=k.Yaw=Bearing(-k.X,-k.Z);
            k.DriverHP=100;
            // A runner may be holding the reference to a parked kart.
            // Respawning the runner must not repair or move that vehicle.
            if (!Battle) { k.KartHP=100; k.KartScratch=0; }
            k.StaggerX=k.StaggerZ=k.DriverScratch=0;
            k.Height=k.Air=k.VerticalSpeed=k.Hit=k.AimPitch=k.Pitch=0;
            k.LockSeat=-1;
            k.Respawn=0;
            k.Shield=Time<0 ? 0 : Time+1.5f;
            Wash(k);
        }

        bool Opponent(SimKart k, SimKart target) => !target.Gunner && k!=target &&
            (!Teams || k.Seat/2!=target.Seat/2) && target.Finished<0 && target.Respawn==0;

        SimKart ClosestEnemy(SimKart k)
        {
            SimKart closest=null;
            float best=float.PositiveInfinity;
            foreach (var other in Karts)
            {
                if (!Opponent(k,other) || other.Shield>Time || other.Hit>Time) continue;
                float gap=Length2(other.X-k.X,other.Z-k.Z);
                if (gap>=best || !Reachable(k,other.X,other.Y,other.Z)) continue;
                closest=other; best=gap;
            }
            return closest;
        }

        static void TurnTo(SimKart k,float x,float z,float rate)
        {
            float error=Angle(Bearing(x-k.X,z-k.Z)-k.Heading);
            k.Heading=Angle(k.Heading+Clamp(error,-rate*Dt,rate*Dt));
        }

        int ArenaBot(SimKart k)
        {
            SimKart enemy=Crown ? (Carrier>=0 && Carrier!=k.Seat ? Karts[Carrier] : null) : ClosestEnemy(k);
            int bits=0;
            if (Battle && k.Running)
            {
                foreach (var slot in Karts)
                {
                    if (!ParkedInBattle(slot)) continue;
                    var spot=slot.ParkedPose;
                    if (!Nearby(k,spot.X,spot.Y,spot.Z,12) || spot.Y>k.Y+1 ||
                        !Reachable(k,spot.X,spot.Y,spot.Z)) continue;
                    TurnTo(k,spot.X,spot.Z,4);
                    return GasBit;
                }
            }
            if (enemy!=null && (!Crown || Reachable(k,enemy.X,enemy.Y,enemy.Z)))
            {
                if (!Crown) TurnTo(k,enemy.X,enemy.Z,3);
                float off=Angle(Bearing(enemy.X-k.X,enemy.Z-k.Z)-k.Heading);
                bool volley=Crown ? (Tick+53*k.Seat)%150<12 : (Tick+17*k.Seat)%72<22;
                if (Math.Abs(off)<.35f && volley) bits|=Trigger;
                if (!Crown && !k.Running && Nearby(k,enemy.X,enemy.Y,enemy.Z,30))
                    return bits | (Math.Abs(off)<.65f ? GasBit : 0);
                if (Battle && Nearby(k,enemy.X,enemy.Y,enemy.Z,23))
                    return bits | (((Tick/70+k.Seat)&1)==0 ? 4 : 8);
            }
            int here=Arena.Cell(k.X,k.Z);
            int goal=Arena.Spawn((k.Seat+5+Tick/220)%GridSize);
            if (Crown && Carrier!=k.Seat) goal=Arena.Cell(CrownAt.X,CrownAt.Z);
            int next=Arena.NextCell(here,goal);
            float x=Arena.X(next), z=Arena.Z(next);
            if (Crown && here==goal && Carrier!=k.Seat) { x=CrownAt.X; z=CrownAt.Z; }
            // Steer off an inside corner before trying the next doorway.
            if (next!=here && Math.Abs(k.X-Arena.X(here))>2 && Math.Abs(k.Z-Arena.Z(here))>2)
            { x=Arena.X(here); z=Arena.Z(here); }
            TurnTo(k,x,z,4.1f);
            return bits | (Math.Abs(Angle(Bearing(x-k.X,z-k.Z)-k.Heading))<.85f ? GasBit : 0);
        }

        void ArenaMove(SimKart k,int bits)
        {
            if (k.Respawn>0)
            {
                if (Tick<k.Respawn) return;
                Spawn(k);
            }
            if (k.Flying)
            {
                TumbleDriver(k);
                return;
            }
            if (k.CPU) bits=ArenaBot(k);
            if (CrewBattle && (bits&3)!=0) k.PickUntil=0;
            k.Firing=!CrewBattle && (bits & Trigger)!=0;
            if (k.Firing && k.Seat!=Carrier) k.Shield=0;
            float vx,vz;
            if (!k.Running)
            {
                // The bot already turned toward its target in ArenaBot.
                k.Turn=(bits&4)!=0 ? -1 : (bits&8)!=0 ? 1 : 0;
                k.Heading=Angle(k.Heading+k.Turn*Dt*k.TurnSpeed);
                float throttle=(bits&GasBit)!=0 ? 1 : (bits&2)!=0 ? -.6f : 0;
                float target=throttle*(Carrier==k.Seat ? 16 : k.DriveSpeed)*k.PaintDrag;
                float speed=Ease(k.Speed*k.Gait*PaceScale,target,k.CPU?12:6);
                k.Speed=Math.Abs(speed)/PaceScale;
                k.Shift(speed<0);
                vx=Sin(k.Heading)*speed;
                vz=Cos(k.Heading)*speed;
            }
            else
            {
                if (!k.CPU)
                {
                    AimByHand(k,bits);
                    if (!k.ManualAim) bits&=~12;
                }
                k.Motion=k.Heading;
                Footwork(k,bits,out vx,out vz);
                vx+=k.StaggerX; vz+=k.StaggerZ;
                k.StaggerX=Ease(k.StaggerX,0,8); k.StaggerZ=Ease(k.StaggerZ,0,8);
            }
            float radius=k.Running?.55f:CrewBattle?2.1f:1.25f;
            // Ease overlapping players apart, especially in the scrum at
            // the crown. Resolve the nudge against the same walls as input.
            foreach (var other in Karts)
            {
                if (other==k || other.Gunner || other.Respawn>0 || other.Flying || Math.Abs(k.Y-other.Y)>1.4f) continue;
                float dx=k.X-other.X, dz=k.Z-other.Z;
                float gap=Length2(dx,dz);
                float separation=radius+(other.Running?.55f:CrewBattle?2.1f:1.25f);
                if (gap>=separation) continue;
                if (gap<.001f) { dx=k.Seat<other.Seat ? -.001f : .001f; dz=0; gap=.001f; }
                float push=(separation-gap)*5/gap;
                vx+=dx*push; vz+=dz*push;
            }
            float x=k.X+Dt*vx, z=k.Z+Dt*vz;
            if (k.Chopper)
            {
                FlyChopper(k,x,z,radius);
                return;
            }
            if (!Arena.Fits(x,k.Z,k.Y,radius,k.X,k.Z) || (Battle && HitsParkedKart(k,x,k.Z,radius))) x=k.X;
            if (!Arena.Fits(x,z,k.Y,radius,x,k.Z) || (Battle && HitsParkedKart(k,x,z,radius))) z=k.Z;
            k.WalkVX=(x-k.X)/Dt; k.WalkVZ=(z-k.Z)/Dt;
            k.X=x; k.Z=z;
            k.Speed=Length2(k.WalkVX,k.WalkVZ)/PaceScale;
            k.Travel+=k.GroundSpeed*Dt;
            var p=TerrainPose(x,z,k.Heading);
            if (k.Air<=0 && k.Y>p.Y+.1f)
            {
                k.Air=Dt; k.VerticalSpeed=0;
                k.LeapX=k.WalkVX; k.LeapZ=k.WalkVZ;
            }
            Land(k,p);
            k.Y=p.Y+k.Height;
            k.RoadYaw=k.Heading;
            k.Pitch=0;
            Animate(k);
        }

        void ArenaHit(SimKart owner,SimKart target)
        {
            if (Crown && Carrier==target.Seat)
            {
                Carrier=-1;
                droppedAt=Tick; droppedBy=target.Seat;
                CrownAt=TerrainPose(target.X,target.Z,0);
                Say(target,"Crown dropped!");
            }
            if (target.DriverHP>0 && target.KartHP>0) return;
            if (CrewBattle)
            {
                owner.Score++;
                Karts[owner.Seat^1].Score=owner.Score;
                Karts[target.Seat+1].Respawn=Tick+90;
            }
            if (Battle)
            {
                owner.Score++;
                if (!target.Running)
                {
                    repairUntil[target.KartId]=Tick+5*60;
                    target.Running=true;
                    ReturnBattleKart(target);
                }
            }
            target.Respawn=Tick+90;
            target.Hit=Time+1.5f;
            target.Speed=0;
            Say(target,"Back in a moment!",1.5f);
        }

        void TickCrown()
        {
            if (Carrier<0)
            {
                if (Tick-droppedAt>600) CrownAt=TerrainPose(0,0,0);
                foreach (var k in Karts)
                {
                    if (k.Respawn!=0 || (k.Seat==droppedBy && Tick-droppedAt<100) ||
                        !Nearby(k,CrownAt.X,CrownAt.Y,CrownAt.Z,3.4f) ||
                        !Reachable(k,CrownAt.X,CrownAt.Y,CrownAt.Z)) continue;
                    Carrier=k.Seat;
                    k.Shield=Time+.9f;
                    Say(k,"Keep the crown!");
                    break;
                }
            }
            if (Carrier<0) return;
            var holder=Karts[Carrier];
            holder.Score++;
            CrownAt=new SimPose{X=holder.X,Y=holder.Y,Z=holder.Z};
        }

        void ArenaStep(int[] controls)
        {
            if (CrewBattle) PickRides(controls);
            if (Time<0)
            {
                if (CrewBattle) SeatGunners(controls);
                return;
            }
            if (Battle) BattleBoarding(controls);
            foreach (var k in Karts)
            {
                int bits=Read(controls,k.Seat);
                k.CPU=bits<0;
                if (k.Gunner) continue;
                Drip(k);
                ArenaMove(k,bits);
            }
            if (Battle) BattleContacts();
            if (CrewBattle) SeatGunners(controls);
            if (!Crown) AirDefence(controls);
            UpdatePaint(controls);
            if (CrewBattle)
                for (int i=1;i<Karts.Length;i+=2)
                {
                    Karts[i].DriverHP=Karts[i-1].DriverHP;
                    Karts[i].KartHP=Karts[i-1].KartHP;
                }
            if (Crown) TickCrown();
            Rank();
            Complete=Time>=MatchSeconds || Karts[Order[0]].Score>=(Crown ? CrownTicks : TagGoal);
        }
    }
}
