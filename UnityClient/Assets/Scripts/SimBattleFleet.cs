using System;

namespace SundayServiceKart
{
    public enum BattleRide { Kart, Tank, APC, Motorcycle, Chopper }

    public sealed partial class SimKart
    {
        public BattleRide Ride { get; internal set; }
        public bool Chopper => !Running && Ride==BattleRide.Chopper;
        internal int ChangedAt, PickUntil, FootGun;
        internal bool Landing;
        internal float DriveSpeed => Ride==BattleRide.Tank ? 14 : Ride==BattleRide.APC ? 18 :
            Ride==BattleRide.Motorcycle ? 29 : Chopper ? 23 : 21;
        internal float TurnSpeed => Ride==BattleRide.Tank ? 1.85f : Ride==BattleRide.APC ? 2.4f :
            Ride==BattleRide.Motorcycle ? 3.9f : Chopper ? 2.6f : 3;
        internal float Vulnerability => Running ? 1 : Ride==BattleRide.Tank ? .58f :
            Ride==BattleRide.APC ? .75f : Ride==BattleRide.Motorcycle ? 1.16f : 1;
    }

    public sealed partial class SimRace
    {
        static readonly string[] RideNames={"Kart","Tank","APC","Motorcycle","Chopper"};
        public static string RideName(BattleRide ride) => RideNames[(int)ride];
        public static int RideCount => RideNames.Length;
        public static int PadCount => BattleModels.Length;
        public static BattleRide PadRide(int index) => index<4 ? BattleRide.Kart : (BattleRide)(index-3);
        static int MountedGun(BattleRide ride) => ride==BattleRide.Tank ? Cannon :
            ride==BattleRide.APC ? Carbine : ride==BattleRide.Motorcycle ? Shotgun :
            ride==BattleRide.Chopper ? Gatling : SMG;

        public bool ChoosingRide(SimKart k) => CrewBattle && !k.Gunner && k.Respawn==0 && Tick<k.PickUntil;

        // Drivers choose on their own machine, even if their global seat
        // was only assigned after joining a room. Moving commits the choice.
        void PickRides(int[] controls)
        {
            for (int i=0;i<Humans;i+=2)
            {
                var k=Karts[i];
                int bits=Read(controls,i);
                if (k.Air>0 || !ChoosingRide(k) || bits<0 || (bits&BoardBit)==0) continue;
                k.Ride=(BattleRide)(((int)k.Ride+1)%RideCount);
                k.ChangedAt=Tick;
                if(i+1==Humans){k.Gun=MountedGun(k.Ride);k.BackupGun=0;}
                k.Y=Arena.Floor(k.X,k.Z);
                k.Height=k.VerticalSpeed=0;
                k.Air=0;
                Say(k,RideName(k.Ride));
            }
        }

        const float CruiseHeight=9;
        void RequestLanding(SimKart k)
        {
            if (k.Landing) { k.Landing=false; return; }
            float floor=Arena.Floor(k.X,k.Z);
            if (!Arena.Fits(k.X,k.Z,floor,1.25f,k.X,k.Z) || LandingBlocked(k,floor))
            {
                Say(k,"Find a clear landing spot");
                return;
            }
            k.Landing=true;
        }

        bool LandingBlocked(SimKart k,float floor)
        {
            for(int dx=-1;dx<=1;dx++)
            for(int dz=-1;dz<=1;dz++)
                if(Arena.Roof(Arena.Cell(k.X+dx*1.25f,k.Z+dz*1.25f)))return true;
            foreach (var slot in Fleet)
            {
                if (slot.Seat<Humans && slot!=k && slot.Respawn==0 && Nearby(slot,k.X,floor,k.Z,2.8f)) return true;
                if (ParkedInBattle(slot) && Length2(slot.ParkedPose.X-k.X,slot.ParkedPose.Z-k.Z)<3) return true;
            }
            return false;
        }

        void FlyChopper(SimKart k,float x,float z,float radius)
        {
            float floor=Arena.Floor(k.X,k.Z);
            if (k.Landing && LandingBlocked(k,floor)) k.Landing=false;
            float goal=k.Landing ? floor : CruiseHeight;
            k.VerticalSpeed=Clamp((goal-k.Y)/Dt,-11,11);
            k.Y+=k.VerticalSpeed*Dt;
            // Lift vertically before crossing cover. Keep the footprint
            // inside the ten-metre perimeter even at full height.
            if (k.Landing || k.Y<CruiseHeight-.01f) { x=k.X; z=k.Z; }
            float limit=(SimArena.Side/2-.5f)*SimArena.Tile-radius;
            x=Clamp(x,-limit,limit); z=Clamp(z,-limit,limit);
            k.WalkVX=(x-k.X)/Dt; k.WalkVZ=(z-k.Z)/Dt;
            k.X=x; k.Z=z;
            k.Speed=Length2(k.WalkVX,k.WalkVZ)/PaceScale;
            k.Height=Math.Max(0,k.Y-Arena.Floor(x,z));
            k.RoadYaw=k.Heading;
            Animate(k);
            k.Pitch=.12f*k.GroundSpeed*k.Gait/k.DriveSpeed;
            k.Roll=-.11f*k.Turn;
            if (k.Landing && k.Height<.01f)
            {
                k.Landing=false;
                k.Y=floor;
                k.VerticalSpeed=k.Height=k.Pitch=k.Roll=0;
                ExitBattleKart(k);
            }
        }
    }
}
