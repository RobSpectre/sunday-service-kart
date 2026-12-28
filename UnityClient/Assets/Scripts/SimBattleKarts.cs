using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        // The first eight chassis are neutral pickups. The ID follows the
        // physical kart through swaps, so damage and cooldown stay with it.
        static readonly int[] BattleModels = { 7, 10, 22, 9, 7, 7, 7, 7 };
        readonly int[] repairUntil;
        public bool Battle => Mode == MatchMode.Battle;

        void ReturnBattleKart(SimKart k)
        {
            int pad=Arena.KartPad(k.KartId);
            float x=Arena.X(pad), z=Arena.Z(pad);
            k.Landing=false;
            k.ParkedPose=TerrainPose(x,z,Bearing(-x,-z));
            k.KartHP=100;
            k.KartScratch=0;
        }

        public bool ParkedInBattle(SimKart k) => Battle && k.Running &&
            k.KartId<BattleModels.Length && repairUntil[k.KartId]<=Tick;

        public SimKart NearbyBattleKart(SimKart k)
        {
            if (!Battle || !k.Running || k.Respawn!=0 || k.Flying || k.Air>0 || k.Rolling) return null;
            SimKart nearest=null;
            float best=3.8f;
            foreach (var slot in Karts)
            {
                if (!ParkedInBattle(slot)) continue;
                var p=slot.ParkedPose;
                float gap=Length2(k.X-p.X,k.Z-p.Z);
                if (gap>best || Math.Abs(k.Y-p.Y)>1 || !Reachable(k,p.X,p.Y,p.Z)) continue;
                nearest=slot;
                best=gap;
            }
            return nearest;
        }

        void TakeBattleKart(SimKart k,SimKart slot)
        {
            var p=slot.ParkedPose;
            if (slot!=k) SwapKart(k,slot);
            StopKart(k);
            k.Running=k.ManualAim=k.MouseAim=false;
            k.LockSeat=-1;
            k.AimPitch=k.StaggerX=k.StaggerZ=0;
            k.X=p.X; k.Y=p.Y; k.Z=p.Z;
            k.Heading=k.Motion=k.Yaw=k.RoadYaw=p.Yaw;
            k.FootGun=k.Gun;
            if (k.Ride!=BattleRide.Kart) k.Gun=MountedGun(k.Ride);
            Say(k,RideName(k.Ride)+"   •   Steer to aim!");
        }

        void ExitBattleKart(SimKart k)
        {
            if (k.Air>0) return;
            // Try both doors before the back and front. Never step into a
            // wall, through a corner, over a drop or into a moving kart.
            for (int i=0;i<4;i++)
            {
                float yaw=k.Heading+(i==0 ? Pi/2 : i==1 ? -Pi/2 : i==2 ? Pi : 0);
                float gap=i<2 ? 2.05f : 3.1f;
                float x=k.X+gap*Sin(yaw), z=k.Z+gap*Cos(yaw);
                float y=Arena.Floor(x,z);
                if (Math.Abs(y-k.Y)>1 || !Arena.Fits(x,z,y,.55f,k.X,k.Z) || !Reachable(k,x,y,z)) continue;
                bool blocked=false;
                foreach (var other in Karts)
                    if (other!=k && other.Respawn==0 && Nearby(other,x,y,z,other.Running?1:2))
                    { blocked=true; break; }
                if (blocked) continue;
                k.ParkedPose=TerrainPose(k.X,k.Z,k.Heading);
                StopKart(k);
                k.Running=true;
                k.Gun=k.FootGun;
                k.X=x; k.Y=y; k.Z=z;
                k.SteppedOut=Tick;
                Say(k,"On foot!");
                return;
            }
            Say(k,"Find room to get out");
        }

        // Resolve competing presses in the same order on every client,
        // before any movement or paint ray is simulated.
        void BattleBoarding(int[] controls)
        {
            foreach (var k in Karts)
            {
                if (k.Respawn!=0 || k.Flying) continue;
                int bits=Read(controls,k.Seat);
                bool bot=bits<0;
                bool take=!bot && (bits & BoardBit)!=0;
                if (!k.Running)
                {
                    if (take && k.Chopper) RequestLanding(k);
                    else if (take) ExitBattleKart(k);
                    continue;
                }
                if (!bot && !take && (bits & DiscardBit)==0) continue;
                var slot=NearbyBattleKart(k);
                if (slot!=null && (bot || take)) TakeBattleKart(k,slot);
                else if (!bot)
                {
                    k.Gun=BattleGuns[(Array.IndexOf(BattleGuns,k.Gun)+1)%BattleGuns.Length];
                    k.BurstLeft=0;
                    Say(k,GunName(k.Gun));
                }
            }
        }

        // Block a direct walk through an empty kart, but let someone
        // already on the pad move away when a repaired vehicle appears.
        bool HitsParkedKart(SimKart k,float x,float z,float radius)
        {
            foreach (var slot in Karts)
            {
                if (!ParkedInBattle(slot)) continue;
                var p=slot.ParkedPose;
                if (Math.Abs(k.Y-p.Y)>1.5f) continue;
                float gap=Length2(x-p.X,z-p.Z);
                if (gap<radius+1.45f && gap<Length2(k.X-p.X,k.Z-p.Z)) return true;
            }
            return false;
        }

        void BattleContacts()
        {
            foreach (var car in Karts)
            {
                if (car.Running || car.Chopper || car.Respawn!=0) continue;
                foreach (var feet in Karts)
                    if (feet.Running && feet.Respawn==0) RunOver(car,feet);
            }
        }
    }
}
