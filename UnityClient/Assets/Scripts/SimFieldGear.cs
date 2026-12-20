using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        internal const int SmokeFlight = 36, SmokeLife = 300, ArmClaymore = 45, ArmPad = 6;
        internal const float SmokeRadius = 7.5f, ClaymoreReach = 8, PadRadius = 1.6f;
        internal readonly SimTool[] Hooks = new SimTool[DriverCount], Smokes = new SimTool[DriverCount],
            Claymores = new SimTool[DriverCount], SpringPads = new SimTool[DriverCount];

        // One placement per type and seat. Keep these clocks separate from
        // portals so most races can skip both proximity and sight checks.
        int fieldUntil, smokeUntil, hookUntil;
        readonly SimTool[] pulling = new SimTool[DriverCount];
        readonly SimPose[] pullPoints = new SimPose[DriverCount];

        bool Active(SimTool tool) => tool != null && Tick < tool.Expires;

        // The smoke blocks assisted targeting, never the path of a bullet.
        // Test the segment so a cloud behind either player has no effect.
        internal bool Obscured(SimPose a, SimPose b)
        {
            if (Tick >= smokeUntil) return false;
            float dx=b.X-a.X, dy=b.Y-a.Y, dz=b.Z-a.Z;
            float length=dx*dx+dy*dy+dz*dz;
            for (int i=0; i<Humans; ++i)
            {
                var cloud=Smokes[i];
                if (!Active(cloud) || Tick<cloud.Created+SmokeFlight) continue;
                float x=cloud.A.X-a.X, y=cloud.A.Y+1.6f-a.Y, z=cloud.A.Z-a.Z;
                float t=length>0 ? Clamp((x*dx+y*dy+z*dz)/length,0,1) : 0;
                x-=dx*t; y-=dy*t; z-=dz*t;
                if (x*x+y*y+z*z <= SmokeRadius*SmokeRadius) return true;
            }
            return false;
        }

        static SimPose Lob(SimPose from, SimPose to, float t)
        {
            return new SimPose { X=from.X+(to.X-from.X)*t, Z=from.Z+(to.Z-from.Z)*t,
                Y=from.Y+(to.Y-from.Y)*t+12*t*(1-t) };
        }

        internal SimPose SmokePosition(SimTool tool) => Tick>=tool.Created+SmokeFlight ? tool.A :
            Lob(tool.B,tool.A,(Tick-tool.Created)/(float)SmokeFlight);

        bool ClearThrow(SimPose from, SimPose to)
        {
            var last=from;
            for (int i=1; i<=12; ++i)
            {
                var next=Lob(from,to,i/12f);
                if (ClearFraction(last,next,.08f)<1) return false;
                last=next;
            }
            return true;
        }

        // Pick the closest reachable surface in front of a wall, keeping
        // the tether on this side of railings and the throw on dry ground.
        bool LandingSpot(SimKart k, out SimPose spot)
        {
            int kind=k.Find;
            bool smoke=kind==SmokeGrenade, grapple=kind==Grapple;
            float range=smoke ? Clamp(15+20*k.AimPitch,5,Reach(kind)) :
                grapple ? (k.AimPitch<-.05f ? Math.Min(Reach(kind),-1.6f*Cos(k.AimPitch)/Sin(k.AimPitch)) : Reach(kind)) :
                kind==Claymore ? 2 : PadRadius+1.4f;
            float min=grapple || smoke ? 3 : range;
            float x=Sin(k.Heading), z=Cos(k.Heading);
            var origin=PulseOrigin(k);
            if (grapple)
            {
                var end=new SimPose { X=origin.X+range*x,Z=origin.Z+range*z,Y=origin.Y };
                range*=ClearFraction(origin,end,.6f);
            }
            for (float d=range; d>=min; d-=1)
            {
                float px=k.X+x*d, pz=k.Z+z*d;
                if (!DryLand(px,pz)) continue;
                var p=TerrainPose(px,pz,k.Heading);
                if (SolidAt(p.X,p.Y,p.Z,kind==SpringPad ? PadRadius : .55f)) continue;
                // Keep hazards off the starting grid even when aimed back
                // towards it from just beyond the line.
                float along=d*Cos(k.Heading-k.RoadYaw);
                if (LeMans && !k.Exploring && k.Cut<0 && Safe(k.Distance+along,k.Lane,-1)) continue;
                if (smoke)
                {
                    p.Y+=.15f;
                    if (!ClearThrow(origin,p)) continue;
                }
                else if (!Reachable(k,p.X,p.Y,p.Z)) continue;
                spot=p;
                return true;
            }
            spot=default(SimPose);
            return false;
        }

        void UseFieldTool(SimKart k, SimKart target)
        {
            int seat=k.Seat, kind=k.Find;
            SimPose origin=PulseOrigin(k), end;
            if (kind==SnapHook)
            {
                if (target==null)
                {
                    Say(k,"Aim at a runner");
                    return;
                }
                end=PulseOrigin(target);
            }
            else
            {
                if (((kind==Claymore || kind==SpringPad) && k.Air>0) || !LandingSpot(k,out end))
                {
                    Say(k,"Find clear ground");
                    return;
                }
            }
            k.PulseTarget=target==null ? -1 : target.Seat;
            k.PulseEnd=end;
            var tool=new SimTool { Kind=kind, Created=Tick, A=end, B=origin };
            switch (kind)
            {
                case SnapHook:
                case Grapple:
                    tool.A=origin; tool.B=end;
                    tool.Target=k.PulseTarget;
                    tool.Expires=Tick+(kind==Grapple ? 42 : 36);
                    hookUntil=Math.Max(hookUntil,tool.Expires);
                    Hooks[seat]=tool;
                    if (target!=null)
                    {
                        k.ConfirmedAt=Time;
                        k.GunHitTick=Tick;
                        Say(target,"Hooked! Roll to escape");
                    }
                    Say(k,kind==Grapple ? "Grappling!" : "Reel in!",.55f);
                    return;
                case SmokeGrenade:
                    tool.Expires=Tick+SmokeFlight+SmokeLife;
                    smokeUntil=Math.Max(smokeUntil,tool.Expires);
                    Smokes[seat]=tool;
                    Say(k,"Smoke out!");
                    return;
                case Claymore:
                    tool.Expires=Tick+1200;
                    Claymores[seat]=tool;
                    Say(k,"Claymore set");
                    break;
                case SpringPad:
                    tool.Expires=Tick+900;
                    SpringPads[seat]=tool;
                    Say(k,"Spring pad down");
                    break;
            }
            fieldUntil=Math.Max(fieldUntil,tool.Expires);
        }

        // Resolve competing lines in seat order before anybody moves. Store
        // the destination for this tick so replay never sees a half-moved pair.
        void UpdateHooks()
        {
            if (Tick>=hookUntil) return;
            Array.Clear(pulling,0,pulling.Length);
            for (int seat=0; seat<Humans; seat++)
            {
                var line=Hooks[seat];
                if (!Active(line)) continue;
                var owner=Karts[seat];
                bool reel=line.Target>=0;
                var moving=reel ? Karts[line.Target] : owner;
                var end=reel ? PulseOrigin(owner) : line.B;
                float x=end.X-moving.X, z=end.Z-moving.Z, distance=x*x+z*z;
                if (!owner.Running || owner.Finished>=0 || owner.Down || owner.Hit>Time || InSafeZone(owner) ||
                    owner.Find!=line.Kind || owner.Rolling || !moving.Running || moving.Rolling || pulling[moving.Seat]!=null ||
                    (reel && (!CanTag(owner,moving) || Obscured(end,PulseOrigin(moving)))) ||
                    distance>38*38 || distance<(reel ? 2.25f*2.25f : .9f*.9f) ||
                    !Reachable(moving,end.X,reel ? owner.Y : end.Y,end.Z))
                {
                    line.Expires=Tick;
                    continue;
                }
                pullPoints[moving.Seat]=end;
                pulling[moving.Seat]=line;
            }
        }

        // Pull through the ordinary movement sweep. In particular this never
        // assigns Distance, bypasses an obstacle or pays for unearned road.
        void ApplyHook(SimKart k, ref float dx, ref float dz)
        {
            if (Tick>=hookUntil || !k.Running || k.Down || k.Rolling) return;
            var line=pulling[k.Seat];
            if (!Active(line)) return;
            var end=pullPoints[k.Seat];
            float x=end.X-k.X, z=end.Z-k.Z;
            float d=(float)Math.Sqrt(x*x+z*z);
            if (d<.001f) return;
            float speed=line.Kind==Grapple ? 56 : 45;
            float scale=Math.Min(speed*Dt/d,1);
            dx=x*scale+dx*.16f;
            dz=z*scale+dz*.16f;
        }

        bool InCone(SimTool mine, SimKart k)
        {
            if (!k.Running || k.Down || k.Finished>=0 || k.Shield>Time || k.ProtectedUntil>Time ||
                k.Hit>Time || InSafeZone(k) || Math.Abs(k.Y-mine.A.Y)>2.6f) return false;
            float dx=k.X-mine.A.X, dz=k.Z-mine.A.Z;
            float dot=dx*mine.A.DX+dz*mine.A.DZ, d2=dx*dx+dz*dz;
            // cos(50 degrees) squared for a 100 degree forward arc.
            return dot>0 && d2<=ClaymoreReach*ClaymoreReach && dot*dot>=.413176f*d2 &&
                Reachable(k,mine.A.X,mine.A.Y,mine.A.Z);
        }

        void UpdateFieldGear()
        {
            if (Tick>=fieldUntil) return;
            for (int seat=0; seat<Humans; seat++)
            {
                var mine=Claymores[seat];
                if (Active(mine) && Tick>=mine.Created+ArmClaymore)
                {
                    // One blast covers the entire visible cone. Cars and the
                    // placer neither trigger it nor take damage from it.
                    foreach (var k in Karts)
                    {
                        if (k.Seat==seat || !InCone(mine,k)) continue;
                        mine.Triggered=mine.Expires=Tick;
                        int armor=k.Armor;
                        Hurt(k,68,0);
                        if (!k.Down)
                        {
                            Blowback(k,mine.A,28);
                            k.BumpedAt=Time;
                            Say(k,"Claymore!");
                        }
                        var owner=Karts[seat];
                        owner.ConfirmedAt=Time;
                        owner.GunHitTick=Tick;
                        if (armor>0 && k.Armor==0) owner.ArmorBreakTick=Tick;
                        if (k.Down) owner.FinishHitTick=Tick;
                        Say(owner,"Claymore hit!");
                    }
                }
                var pad=SpringPads[seat];
                if (!Active(pad) || Tick<pad.Created+ArmPad) continue;
                foreach (var k in Karts)
                {
                    if (k.Down || k.Finished>=0 || k.Air>0 || k.OnRamp || k.Rail || k.Hit>Time ||
                        InSafeZone(k) || Time<k.TossedAt+TossDuration || Time<k.SeizedAt+GrabDuration ||
                        !Nearby(k,pad.A.X,pad.A.Y,pad.A.Z,PadRadius)) continue;
                    pad.Triggered=pad.Expires=Tick;
                    Takeoff(k,Underfoot(k),false,3);
                    Say(k,"Boing!",.6f);
                    break;
                }
            }
        }
    }
}
