using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public SimPose Launcher { get; internal set; }
        public bool AckAck { get; internal set; }
        public int PlacedAt { get; internal set; }
        public int AirTarget { get; internal set; } = -1;
        internal int ReadyAt, Volley;
    }

    public sealed partial class SimRace
    {
        public const int DeployBit=128<<5, ReloadTicks=8*60;
        public bool LauncherActive(SimKart k) => k.PlacedAt!=0 && Tick-k.PlacedAt<16*60;
        public bool CanDeploy(SimKart k) => !k.Gunner && !k.Chopper && !k.Flying &&
            k.Respawn==0 && k.Air<=0 && !k.Rolling && (k.PlacedAt==0 || Tick-k.PlacedAt>=ReloadTicks);

        SimKart AirTarget(SimKart owner,SimPose at,bool rapid)
        {
            float reach=rapid ? 29 : 47;
            SimKart target=null;
            foreach (var k in Karts)
            {
                if (!k.Chopper || k.Height<1.5f || !Opponent(owner,k) || k.Shield>Time) continue;
                float gap=Length2(k.X-at.X,k.Z-at.Z);
                if (gap>=reach || ClearFraction(at,PulseOrigin(k),PaintRadius)<1) continue;
                target=k;
                reach=gap;
            }
            return target;
        }

        SimPose DeployPoint(SimKart k)
        {
            // Put it beside the vehicle so the first shot and the device
            // itself stay visible. Fall back underfoot in a tight corner.
            for (int side=1;side>=-1;side-=2)
            {
                float x=k.X+side*3.1f*Cos(k.Heading), z=k.Z-side*3.1f*Sin(k.Heading);
                float y=Arena.Floor(x,z);
                if (Math.Abs(k.Y-y)<=1 && Arena.Fits(x,z,y,.91f,k.X,k.Z) && Reachable(k,x,y,z))
                    return new SimPose { X=x, Y=y+1.6f, Z=z };
            }
            return new SimPose { X=k.X,Y=k.Y+1.6f,Z=k.Z };
        }

        // One independent, non-blocking paint launcher per driver. It keeps
        // protecting the area after the owner leaves, including during a KO.
        public bool TargetedByLauncher(SimKart pilot)
        {
            if(pilot.Gunner)pilot=Karts[pilot.Seat-1];
            if(!pilot.Chopper)return false;
            foreach(var owner in Karts)
                if(owner.AirTarget==pilot.Seat && LauncherActive(owner))return true;
            return false;
        }

        void AirDefence(int[] controls)
        {
            foreach (var k in Karts)
            {
                if (k.Gunner) continue;
                int bits=Read(controls,k.Seat);
                bool request=bits>=0 && (bits&DeployBit)!=0;
                if (request && CanDeploy(k))
                {
                    k.AckAck=k.PlacedAt!=0 && !k.AckAck;
                    k.PlacedAt=Tick;
                    k.Launcher=DeployPoint(k);
                    k.ReadyAt=Tick+18;
                    k.Volley=0;
                    Say(k,k.AckAck ? "Ack-ack ready!" : "SAM ready!");
                }
                if (!LauncherActive(k)) { k.AirTarget=-1; continue; }
                var target=AirTarget(k,k.Launcher,k.AckAck);
                k.AirTarget=target==null ? -1 : target.Seat;
                if (target==null || Tick<k.ReadyAt) continue;
                int gun=k.AckAck ? Rifle : RPG;
                float speed=Markers[gun].Speed;
                var ball=new SimRound { From=k.Launcher,At=k.Launcher,Seat=k.Seat,Gun=gun,Fired=Tick,
                    Defence=true,GuidedSeat=target.Seat,Target=-1,AimStation=-1,Station=-1,Slot=-1,Passed=-1,
                    Remaining=k.AckAck ? 36 : 60 };
                if (!Intercept(ball,target,speed,out var point)) continue;
                Direct(ref ball,point,speed);
                Rounds.Add(ball);
                // A short burst of six beads, or a single pursuing paint pod.
                k.ReadyAt=Tick+(k.AckAck ? (++k.Volley%6==0 ? 48 : 5) : 108);
            }
        }

        static void Direct(ref SimRound ball,SimPose point,float speed)
        {
            float x=point.X-ball.At.X, y=point.Y-ball.At.Y, z=point.Z-ball.At.Z;
            float scale=speed/(float)Math.Sqrt(Math.Max(.001f,x*x+y*y+z*z));
            ball.VX=x*scale; ball.VY=y*scale; ball.VZ=z*scale;
        }
    }
}
