using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public const int MaxArmor = 100;
        public int Armor, PitTicks;
        public bool GridStart;
    }

    public sealed partial class SimRace
    {
        public const int PitDuration = 90;
        public const float PitLeft = -9, PitRight = -4.4f, PitStart = 1, PitEnd = 30;
        public const float SafeStart = -48, SafeEnd = 32;
        public bool LeMans { get; private set; }
        public readonly List<SimParked> Spares = new List<SimParked>();
        int nextChassis = DriverCount;

        // The loadout is part of the starting grid. No wallet or UI state
        // enters the simulation. Time trials keep their original grid.
        public void StartLeMans(int[] weapons, int[] armor)
        {
            if (Trial || LeMans || Tick != 0) return;
            LeMans = true;
            foreach (var k in Karts)
            {
                int i = k.Seat;
                int weapon = weapons != null && i < weapons.Length ? weapons[i] : -1;
                k.StoredFind = weapon >= 0 && weapon < FindNames.Length ? weapon : -1;
                k.Armor = armor != null && i < armor.Length ? Math.Max(0, Math.Min(SimKart.MaxArmor,armor[i])) : 0;
                k.Distance = -39 + 6.5f * i;
                k.Lane = 5.9f;
                var p = Sample(k.Distance,k.Lane);
                k.X=p.X; k.Y=p.Y; k.Z=p.Z;
                k.Heading=k.RoadYaw=p.Yaw;
                k.RoadRoll=p.Roll;
                k.Pitch=p.Pitch;
                LeaveSeat(k,new SimParked(k));
                k.GridStart = true;
                ReturnToGrid(k);
            }
            Rank();
            BuildSpares();
        }

        void BuildSpares()
        {
            // Leave wide intervals around the grid and every shortcut
            // junction. If the shoulder is blocked, try the opposite edge.
            int bays = Math.Max(2,(int)(Length/145));
            for (int j=0; j<bays; j++)
            {
                float d = (j+.5f)*Length/bays;
                int side = j%2 == 0 ? 1 : -1;
                for (int step=0; step<12; step++)
                {
                    float at = d + 4*(step/2);
                    if (at > Length+SafeStart-4) break;
                    int sign = step%2==0 ? side : -side;
                    bool blocked=false;
                    foreach(var c in Track.Cuts) if (Math.Abs(c.Start-at)<12 || Math.Abs(c.End-at)<12) blocked=true;
                    if (blocked) continue;
                    float lane = sign * 9.4f;
                    var p = Sample(at,lane);
                    if (SolidAt(p.X,p.Y,p.Z) || !ReachBay(at,p)) continue;
                    Spares.Add(new SimParked(p,at,lane,(Math.Abs(Track.Id)+(j%3)*5)%VehicleCount));
                    break;
                }
            }
        }

        // The paddock opens after all clients have loaded. A single grid
        // message sets every driver's gear before the first simulation tick.
        public void EquipGrid(int[] orders)
        {
            if (!LeMans || Tick != 0 || orders == null || orders.Length != Humans ||
                Array.Exists(orders, order => !SimWallet.Valid(order)))
                throw new InvalidOperationException("Invalid paddock orders.");
            for (int i=0; i<orders.Length; i++)
            {
                var k = Karts[i];
                k.StoredFind = k.Find = SimWallet.Weapon(orders[i]);
                k.Armor = SimWallet.Armor(orders[i]);
            }
        }

        bool ReachBay(float d,SimPose p)
        {
            var road = Sample(d);
            road.Y+=1;
            p.Y+=1;
            return ClearFraction(road,p)>=1;
        }

        void ReturnToGrid(SimKart k)
        {
            k.Distance = k.Parked.Distance;
            k.Cut = -1;
            k.MissedGate = false;
            Reset(k,false);
            k.Lane=-6;
            var p=Sample(k.Distance,k.Lane);
            k.X=p.X; k.Y=p.Y; k.Z=p.Z;
            k.Message=""; k.MessageUntil=Time;
            k.Speed = k.Pitch = k.Roll = k.RoadRoll = 0;
            k.Yaw = k.Heading = k.Motion = Bearing(k.Parked.X-k.X,k.Parked.Z-k.Z);
        }

        bool Safe(float d,float lane,int cut)
        {
            float station=Gap(d);
            return cut<0 && Math.Abs(lane)<=Shoulder && station>=SafeStart && station<=SafeEnd;
        }

        // A KO also leaves a driver without a car on a seated-start grid.
        // Ordinary dismounts and temporary thefts still have a surviving chassis.
        bool UsesPaddock(SimKart k) => LeMans || (k.Running && k.Hull == 0);
        public bool InSafeZone(SimKart k) => UsesPaddock(k) && !k.Exploring && Safe(k.Distance,k.Lane,k.Cut);
        public bool InPit(SimKart k)
        {
            if (!LeMans || k.Exploring || k.Cut>=0 || k.Running || k.Air>0 || k.Finished>=0 ||
                k.Lane<PitLeft || k.Lane>PitRight) return false;
            float d=Gap(k.Distance);
            return d>=PitStart && d<=PitEnd;
        }

        static float ToCar(SimKart k,SimParked p)
        {
            float x=k.X-p.X,z=k.Z-p.Z;
            return x*x+z*z;
        }

        public SimParked NearestSpare(SimKart k)
        {
            SimParked best=null;
            float distance=float.PositiveInfinity;
            foreach (var p in Spares)
            {
                if (p.AvailableAt>Tick) continue;
                float gap = Math.Abs(Gap(p.Distance-k.Distance));
                float score = ToCar(k,p)+gap*gap;
                if (score<distance) { best=p; distance=score; }
            }
            return best;
        }

        public SimParked SpareTarget(SimKart k)
        {
            if (!UsesPaddock(k) || !CanBoard(k) || k.GridStart || k.Parked!=null || k.MissedGate) return null;
            foreach (var p in Spares)
                if (p.AvailableAt<=Tick && RangeSquared(k,-1,p.Distance,p.X,p.Y,p.Z)<=BoardRadius*BoardRadius)
                    return p;
            return null;
        }

        void TakeSpare(SimKart k,SimParked p)
        {
            p.AvailableAt=Tick+60*24;
            k.Hull=SimKart.MaxHull;
            k.NextCrash=0;
            k.Damage=0;
            AssignVehicle(k,p.Vehicle,nextChassis++,new SimSetup(0));
            Mount(k,p,0);
            Say(k,"New wheels!");
        }

        void UpdatePaddock()
        {
            if (!LeMans) return;
            foreach (var k in Karts)
            {
                if (k.Down) continue;
                if (k.GridStart && CanRemount(k) && ToCar(k,k.Parked)<=4)
                {
                    Mount(k,k.Parked,0);
                    Say(k,"Drive!");
                }
                if (!InPit(k) || k.Speed>3 || k.Rail)
                    k.PitTicks=0;
                else if (k.PitTicks<PitDuration && ++k.PitTicks==PitDuration)
                {
                    Service(k,SimKart.MaxHealth,SimKart.MaxHull);
                    Say(k,"Serviced!");
                }
            }
        }

        // Bots physically run to the same grid stalls as humans. A wrecked
        // bot must also reach an available loaner, including after migration.
        void RunForCar(SimKart k)
        {
            if (Time < k.TossedAt+TossDuration || Time < k.HijackedAt+.55f) return;
            if (k.GridStart && Time < .55f + k.Seat*.045f) return;
            var car=k.Parked;
            if (car!=null && !k.GridStart && CanRemount(k)) { Mount(k,car,0); return; }
            var spare=SpareTarget(k);
            if (spare!=null) { TakeSpare(k,spare); return; }
            if (k.MissedGate || k.Exploring) Reset(k);
            // A distant abandoned car can be on another lap or outside
            // the course. Let the CPU take a roadside car in that case.
            if (car!=null && !k.GridStart && (car.Exploring || Math.Abs(Gap(car.Distance-k.Distance))>24 || car.Cut!=k.Cut))
                k.Parked=car=null;
            if (car==null) car=NearestSpare(k);
            if (car==null) return;
            float gap=Gap(car.Distance-k.Distance);
            var point=Sample(k.Distance+(k.Cut>=0?8:Clamp(gap,-8,8)),0,k.Cut);
            bool close=k.Cut==car.Cut && Math.Abs(gap)<11;
            k.Heading=k.Motion=Bearing((close?car.X:point.X)-k.X,(close?car.Z:point.Z)-k.Z);
            k.PadAiming=false;
            k.Turn=0;
            Walk(k,true,false,0,0,false);
        }
    }
}
