using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public bool Gunner { get; internal set; }
        public int Score { get; internal set; }
        public int BackupGun { get; internal set; }
        public bool Burnout { get; internal set; }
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
        int droppedBy = -1, droppedAt, idleTicks;
        public bool Scoring(SimKart k)=>Carrier==k.Seat && k.GroundSpeed>=6;
        const int Trigger = 64 << 5;
        static readonly int[] BattleGuns = { Shotgun,Carbine,Rifle,Gatling,Lever,Plasma,Sniper,Cannon,RPG };

        void BuildArmory()
        {
            for(int i=0;i<BattleGuns.Length;i++)
            for(int side=0;side<2;side++)
            {
                int index=Arena.Cache(i);
                int cell=side==0?index:SimArena.Count-1-index;
                var at=TerrainPose(Arena.X(cell),Arena.Z(cell),0);
                GunPickups.Add(new Pickup(0,0,-1,at){Gun=BattleGuns[i]});
            }
        }

        void Armory(int[] controls)
        {
            // A single shared stand is consumed in seat order. The gunner
            // chooses between the last two markers while the driver steers.
            foreach(var driver in Karts)
            {
                if(driver.Gunner || driver.Respawn!=0 || driver.Flying || driver.Chopper)continue;
                var shooter=CrewBattle && driver.Seat+1<Humans?Karts[driver.Seat+1]:driver;
                int bits=Read(controls,shooter.Seat);
                if(bits>=0 && (bits&DiscardBit)!=0 && shooter.BackupGun>0)
                {
                    int spare=shooter.BackupGun;
                    shooter.BackupGun=shooter.Gun;
                    shooter.Gun=spare;
                    shooter.BurstLeft=0;
                    Say(shooter,GunName(spare));
                }
                if(Read(controls,driver.Seat)<0)continue;
                foreach(var stand in GunPickups)
                {
                    if(!BoxAvailable(stand) || stand.Gun==shooter.Gun ||
                        !Nearby(driver,stand.At.X,stand.At.Y,stand.At.Z,driver.Running?2.25f:3.3f))continue;
                    stand.Ready=Tick+12*60;
                    shooter.BackupGun=shooter.Gun;
                    shooter.Gun=stand.Gun;
                    shooter.BurstLeft=0;
                    Say(shooter,GunName(stand.Gun)+"!");
                    if(driver!=shooter)Say(driver,"Gunner   /   "+GunName(stand.Gun));
                    break;
                }
            }
        }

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
                if(!CrewBattle || first || car.ChangedAt==Tick)
                {
                    gun.Gun=CrewBattle ? MountedGun(car.Ride) : SMG;
                    gun.BackupGun=0;
                }
                if (CrewBattle)
                {
                    gun.Score=car.Score;
                    gun.Respawn=car.Respawn;
                    if (first || car.ChangedAt==Tick)
                    {
                        gun.BurstLeft=0;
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
                // A crew turret holds a world bearing as the chassis turns.
                // Driver input, a vehicle change and a missed input frame
                // never rotate a human gunner. Board explicitly faces rear.
                if (first || (!CrewBattle && Read(controls,i)<0))
                    gun.Heading=Angle(car.Heading+gun.RearYaw);
                if (!first && gun.Respawn==0)
                {
                    int bits=Read(controls,i);
                    if (bits<0 && !CrewBattle)
                    {
                        var rival=ClosestEnemy(gun);
                        if (rival!=null) TurnTo(gun,rival.X,rival.Z,GentleBots ? 2.2f : 3.1f);
                    }
                    else if(bits>=0)
                    {
                        AimCrewGun(gun,bits);
                        if ((bits & BoardBit)!=0)
                        {
                            gun.Heading=Angle(car.Heading+Pi);
                            gun.AimPitch=0;
                        }
                    }
                    if (CrewBattle)
                    {
                        gun.Firing=bits>=0 && (bits&Trigger)!=0;
                        if (gun.Firing && bits>=0) car.Shield=0;
                    }
                    gun.RearYaw=Angle(gun.Heading-car.Heading);
                }
                if (CrewBattle) gun.Shield=car.Shield;
                gun.Yaw=gun.Motion=gun.Heading;
            }
        }

        // Reuse the two aim axes and the gunner's otherwise unused movement
        // controls. Keyboard aim still works with an idle captured pointer.
        void AimCrewGun(SimKart gun,int bits)
        {
            int axes=(bits>>24)&127;
            gun.ManualAim=true;
            gun.MouseAim=(bits&MouseAimBit)!=0;
            gun.LockSeat=-1;
            float yaw=AimResponse(axes&15,7);
            float pitch=AimResponse(((axes>>4)<<1)|((bits>>4)&1),6);
            if(yaw==0)yaw=(bits&4)!=0?-1:(bits&8)!=0?1:0;
            if(pitch==0)pitch=(bits&3)==GasBit?1:(bits&3)==2?-1:0;
            float speed=(bits&FootJumpBit)!=0?.28f:1;
            gun.Heading=Angle(gun.Heading+yaw*4.25f*speed*Dt);
            gun.AimPitch=Clamp(gun.AimPitch+pitch*2.15f*speed*Dt,-1.18f,1.40f);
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
                if (Arena.Roof(i)) AddSolid(Arena.X(i),Arena.Z(i),SimArena.Tile/2,SimArena.Tile/2,0,SimArena.RoofY,SimArena.RoofY+.4f,0);
                if (top>0) AddSolid(Arena.X(i),Arena.Z(i),SimArena.Tile/2,SimArena.Tile/2,0,-2,top,0);
            }
            CrownAt=TerrainPose(0,0,0);
            for(int i=Humans;i<Fleet.Length;i++)
            {
                var slot=Fleet[i]=new SimKart{Seat=i,KartId=i,Running=true,Ride=PadRide(i),
                    Vehicle=BattleModels[i<4?(i+Arena.Index)%4:i],Setup=new SimSetup(0)};
                ReturnBattleKart(slot);
            }
            foreach (var k in Karts)
            {
                if (CrewBattle && (k.Seat&1)!=0) continue;
                Spawn(k);
                if (Battle && k.KartId<BattleModels.Length)
                {
                    k.Ride=PadRide(k.KartId);
                    ReturnBattleKart(k);
                }
            }
            if (!Crown) BuildArmory();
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
            k.BackupGun=0;
            k.Gun=CrewBattle ? (k.Seat+1==Humans ? MountedGun(k.Ride) : 0) : SMG;
            if (CrewBattle)
            {
                k.ChangedAt=Tick;
                k.PickUntil=Math.Max(Tick,180)+300;
            }
            k.X=Arena.X(cell); k.Z=Arena.Z(cell); k.Y=Arena.Top(cell);
            k.Motion=k.Heading=k.RoadYaw=k.Yaw=Bearing(-k.X,-k.Z);
            if(Battle && k.Seat<4 && k.Respawns==0)
            {
                k.X+=2.5f*Sin(k.Heading);
                k.Z+=2.5f*Cos(k.Heading);
            }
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

        // The same three charge thresholds as racing, without turning a
        // sideways jump into a drift or interfering with the gunner's aim.
        void ArenaJump(SimKart k,ref int bits)
        {
            bool press=Pressed(bits,Moves[2]);
            bool held=k.Running ? (bits&FootJumpBit)!=0 : (bits&16)!=0;
            if(press)bits&=~AnyJump;
            if(k.Chopper || k.Rolling || k.Air>0 || (!press && !k.ChargingJump))
            {
                k.JumpTicks=0;
                return;
            }
            k.JumpTicks++;
            int tier=k.JumpLevel=Math.Min(3,k.JumpTicks/JumpTierTicks);
            if(held && k.JumpTicks<MaxJumpTicks)return;
            float height=tier==0?1.55f:tier==1?2.7f:tier==2?4.25f:5.55f;
            k.JumpTicks=0;
            k.PickUntil=0;
            Spring(k,(float)Math.Sqrt(2*FootGravity*height),false);
            if(tier==3 && k.Running)
            {
                // Preserve strafe direction on a charged running leap.
                k.LeapX*=1.45f;
                k.LeapZ*=1.45f;
            }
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
            if(bits<0)bits=0;
            ArenaJump(k,ref bits);
            if (CrewBattle && (bits&3)!=0) k.PickUntil=0;
            bool solo=CrewBattle && k.Seat+1==Humans;
            if(solo && k.ChangedAt==Tick){k.Gun=MountedGun(k.Ride);k.BackupGun=0;}
            k.Firing=(!CrewBattle || solo) && (bits & Trigger)!=0;
            if (k.Firing && k.Seat!=Carrier) k.Shield=0;
            float vx,vz;
            if (!k.Running)
            {
                k.Turn=(bits&4)!=0 ? -1 : (bits&8)!=0 ? 1 : 0;
                bool spin=!k.Chopper && k.Air<=0 && (bits&3)==3;
                k.Burnout=spin && k.GroundSpeed<6;
                if(!spin || k.Burnout)k.Slide=0;
                else if(k.Slide==0 && k.Turn!=0)k.Slide=(int)k.Turn;
                float steer=k.Slide==0?k.Turn:1.04f*k.Slide+.52f*k.Turn;
                k.Heading=Angle(k.Heading+steer*Dt*k.TurnSpeed);
                k.DriftYaw=Ease(k.DriftYaw,k.Slide*.38f,9);
                float grip=k.Slide!=0?3.4f:k.Air>0?5:18;
                k.Motion=Angle(k.Motion+Angle(k.Heading-k.Motion)*Math.Min(1,grip*Dt));
                float throttle=(bits&GasBit)!=0 ? 1 : (bits&2)!=0 ? -.6f : 0;
                float target=throttle*(Carrier==k.Seat ? 16 : k.DriveSpeed)*k.PaintDrag;
                if(spin)target=k.Slide!=0?target*.92f:0;
                if(k.JumpLevel==3 && k.Air>0)target*=1.44f;
                float speed=Ease(k.Speed*k.Gait*PaceScale,target,spin && k.Slide==0?12:6);
                k.Speed=Math.Abs(speed)/PaceScale;
                k.Shift(speed<0);
                vx=Sin(k.Motion)*speed;
                vz=Cos(k.Motion)*speed;
            }
            else
            {
                AimByHand(k,bits);
                if (!k.ManualAim) bits&=~12;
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
            if(k.Air<=0)k.JumpLevel=0;
            k.Y=p.Y+k.Height;
            k.RoadYaw=k.Heading;
            k.Pitch=0;
            Animate(k);
        }

        void ArenaHit(SimKart owner,SimKart target)
        {
            if (Crown && !FollowHost && Carrier==target.Seat)
            {
                Carrier=-1;
                droppedAt=Tick; droppedBy=target.Seat;
                CrownAt=TerrainPose(target.X,target.Z,0);
                Say(target,"Crown dropped!");
            }
            if (target.DriverHP>0 && target.KartHP>0) return;
            if (CrewBattle)
            {
                if(!FollowHost)owner.Score++;
                if((owner.Seat^1)<Humans)Karts[owner.Seat^1].Score=owner.Score;
                if(target.Seat+1<Humans)Karts[target.Seat+1].Respawn=Tick+90;
            }
            if (Battle)
            {
                if(!FollowHost)owner.Score++;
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
            if(FollowHost)
            {
                if(Carrier>=0)CrownAt=new SimPose{X=Karts[Carrier].X,Y=Karts[Carrier].Y,Z=Karts[Carrier].Z};
                return;
            }
            if (Carrier<0)
            {
                if (Tick-droppedAt>600) CrownAt=TerrainPose(0,0,0);
                foreach (var k in Karts)
                {
                    if (k.Respawn!=0 || (k.Seat==droppedBy && Tick-droppedAt<100) ||
                        !Nearby(k,CrownAt.X,CrownAt.Y,CrownAt.Z,3.4f) ||
                        !Reachable(k,CrownAt.X,CrownAt.Y,CrownAt.Z)) continue;
                    Carrier=k.Seat;
                    idleTicks=0;
                    k.Shield=Time+2;
                    Say(k,"Keep the crown!");
                    break;
                }
            }
            if (Carrier<0) return;
            var holder=Karts[Carrier];
            // Collect time only by driving. Brief cuts and turns are safe,
            // but parking or losing the connection gives the crown back.
            if(Scoring(holder))
            {
                holder.Score++;
                idleTicks=0;
            }
            else if(++idleTicks>=120)
            {
                Carrier=-1;
                droppedAt=Tick;
                droppedBy=holder.Seat;
                CrownAt=TerrainPose(holder.X,holder.Z,0);
                Say(holder,"Crown dropped!");
                return;
            }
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
                k.CPU=false;
                if (k.Gunner) continue;
                Drip(k);
                ArenaMove(k,bits);
            }
            if (Battle) BattleContacts();
            if (CrewBattle) SeatGunners(controls);
            if (!Crown) { Armory(controls); AirDefence(controls); }
            UpdatePaint(controls);
            if (CrewBattle)
                for (int i=1;i<Karts.Length;i+=2)
                {
                    Karts[i].DriverHP=Karts[i-1].DriverHP;
                    Karts[i].KartHP=Karts[i-1].KartHP;
                }
            if (Crown) TickCrown();
            Rank();
            Complete=!FollowHost && (Time>=MatchSeconds || Karts[Order[0]].Score>=(Crown ? CrownTicks : TagGoal));
        }
    }
}
