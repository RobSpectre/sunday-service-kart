using UnityEngine;

namespace SundayServiceKart
{
    // Both aircraft of a course with their parking spots, pilots, paint and
    // parachutes, and the camera behind a pilot. Everything follows the race
    // state. Nothing here is ever read back by the simulation.
    sealed partial class RaceWorld
    {
        sealed class Hangar
        {
            internal SimAircraft Craft;
            internal AirfieldArt Field;
            internal AircraftArt Plane;
            internal ScarfArt Scarf;
            internal ParachuteArt Chute;
            internal GameObject Beam;
            internal readonly PaintCoat Hull=new PaintCoat();
            internal Vector3 Spot, Last;
            internal Quaternion Turn;
            // The driver aboard, and the one below the parachute.
            internal int Pilot=-1, Jumper=-1;
            internal int Stains, Shot, Drop, Bump, Left=-1000000;
            internal float Spin, Rotor, Pace, NextPuff;
            internal bool Ready, Gone;
        }

        // How far back, how high and where a pilot's camera looks.
        struct Chase
        {
            internal bool Aloft;
            internal float Yaw, Lift, Tilt, Turret, Duck, Blend;
            internal Vector3 From, At;
            internal Quaternion Face, Seen;
        }

        Hangar[] hangars=new Hangar[0];
        readonly int[] cockpit=new int[SimRace.GridSize];
        readonly Chase[] chases=new Chase[4];
        readonly int[] warned=new int[4];
        bool grounded;
        static readonly Color[] Confetti={new Color(1,.86f,.1f),new Color(.14f,1,.74f),new Color(1,.38f,.8f),new Color(.29f,.92f,1),new Color(1,.61f,.1f)};

        // Which seat a driver out of the kart is in: 1 or 2 in an aircraft,
        // -1 below a parachute.
        int Cockpit(SimKart k)=>grounded || !k.Aloft?0:k.Piloting?k.Aircraft+1:-1;

        void PrepareAircraft()
        {
            grounded=false;
            bool light=RaceGraphics.Fast || (RaceGraphics.Auto && local.Length>1);
            hangars=new Hangar[sim.Aircraft.Length];
            for(int i=0;i<hangars.Length;i++)
            {
                var a=sim.Aircraft[i];
                var h=hangars[i]=new Hangar{Craft=a,Spot=Point(a.Spot),Turn=Rotation(a.Spot.Yaw)};
                h.Field=new AirfieldArt(props,a.Kind,light,(x,z)=>
                {
                    var q=h.Spot+h.Turn*new Vector3(x,0,z);
                    return sim.TerrainPose(q.x,q.z,0,h.Spot.y).Y-h.Spot.y;
                });
                h.Field.Root.SetPositionAndRotation(h.Spot+Vector3.up*.05f,h.Turn);
                h.Plane=new AircraftArt(props,a.Kind,light);
                h.Scarf=new ScarfArt(h.Plane.Scarf);
                h.Scarf.Wear(null);
                h.Chute=new ParachuteArt(props,light);
                // The same sign as over a blaster, but big enough to find
                // from the far end of a straight.
                h.Beam=markers.Beam(props,0xffd21f,beamPaint);
                h.Beam.transform.position=h.Spot;
                h.Beam.transform.localScale=new Vector3(3.1f,2.3f,3.1f);
                h.Stains=a.StainCount;
                h.Shot=a.ShotTick;h.Drop=a.DropTick;h.Bump=a.BumpTick;
                h.Ready=true;
                // Load the wet shader behind the starting lights as well.
                h.Plane.Rig.ShowCoat(true);
                h.Plane.Rig.ShowCoat(false);
                Rest(h);
            }
            for(int i=0;i<warned.Length;i++)warned[i]=-100000;
        }

        // --- Seats ----------------------------------------------------------

        // Take the driver out of the aircraft or the parachute before the
        // kart or the road gets them.
        bool LeaveCockpit(int i,SimKart k,Transform racer)
        {
            int before=cockpit[i];
            cockpit[i]=Cockpit(k);
            if(before>0)
            {
                var h=hangars[before-1];
                h.Plane.Rig.SetRider(riders[i],racer,true,false);
                h.Scarf.Wear(null);
                h.Pilot=-1;
            }
            foreach(var h in hangars)
                if(h.Jumper==i)
                {
                    h.Chute.Pose(0);
                    h.Chute.Root.SetParent(props,false);
                    h.Jumper=-1;
                }
            return before>0;
        }

        void EnterCockpit(int i,SimKart k)
        {
            var tint=paintColors[k.Id];
            if(cockpit[i]>0)
            {
                var h=hangars[cockpit[i]-1];
                // After a skip both changes can arrive at once.
                if(h.Pilot>=0 && h.Pilot!=i)
                {
                    h.Plane.Rig.SetRider(riders[h.Pilot],vehicles[h.Pilot].transform,true,false);
                    cockpit[h.Pilot]=0;
                }
                h.Plane.Root.gameObject.SetActive(true);
                h.Plane.Root.localScale=Vector3.one;
                h.Plane.Rig.SetRider(riders[i],null,false,false);
                h.Plane.Paint(tint);
                h.Scarf.Paint(tint);
                h.Scarf.Wear(h.Plane.Rig.Torso);
                h.Pilot=i;
                h.Ready=h.Gone=false;
                h.Pace=.2f;
                WashAircraft(h);
            }
            else if(cockpit[i]<0)
            {
                // The one this driver has just left, or any that is free.
                Hangar mine=null;
                foreach(var h in hangars)
                    if(h.Jumper<0 && (mine==null || h.Craft.LeftTick>mine.Craft.LeftTick))mine=h;
                if(mine==null)return;
                mine.Jumper=i;
                mine.Chute.Paint(tint);
                mine.Chute.Root.SetParent(riders[i].Torso,false);
            }
        }

        // Everybody walks or drives in the parade.
        void GroundAircraft()
        {
            grounded=true;
        }

        void WashAircraft(Hangar h)
        {
            h.Stains=h.Craft.StainCount;
            h.Hull.Wet.Clear();
            h.Plane.Rig.PaintAircraft(h.Hull,paintColors);
        }

        // --- One frame ------------------------------------------------------

        void FlyPose(int i,SimKart k,float dt)
        {
            if(k.Falling){FallPose(i,k);return;}
            if(cockpit[i]<=0)return;
            var h=hangars[cockpit[i]-1];
            var a=h.Craft;
            var plane=h.Plane;
            var racer=vehicles[i].transform;
            var tint=paintColors[k.Id];
            float power=Mathf.Clamp01(.42f+.58f*k.GroundSpeed/Mathf.Max(1,sim.FlightSpeed(a.Kind)));
            if(a.Fuel<180)power*=.45f+.4f*Mathf.PerlinNoise(sim.Time*7,.3f);
            h.Pace=Mathf.MoveTowards(h.Pace,power,dt*1.3f);
            h.Spin=Mathf.Repeat(h.Spin+dt*(6+34*h.Pace),Mathf.PI*2);
            h.Rotor=Mathf.Repeat(h.Rotor+dt*(4+17*h.Pace),Mathf.PI*2);
            float x=Mathf.Clamp(k.AirTurn*.75f+k.DodgeSide*Mathf.Clamp01(1-(sim.Tick-k.DodgeTick)/30f),-1,1);
            float y=Mathf.Clamp(k.VerticalSpeed/11,-1,1);
            plane.Show(ViewDistance(shown[i]));
            plane.Pose(h.Spin,h.Rotor,k.Travel*2,h.Pace,x,y,k.Turret,k.AimPitch,sim.Tick-a.DropTick>=SimRace.BalloonTicks);
            plane.Rig.Pose(x,0,sim.Time-k.ConfirmedAt<.7f && k.ConfirmedAt>0?.6f:0,1);
            if(!plane.Distant)h.Scarf.Wave(sim.Time,Mathf.Clamp01(k.GroundSpeed/24),-x*.3f);

            // Tail down at first, then level as it gathers speed. Turn and
            // roll around the middle of the hull, not around the wheels.
            float rest=1-Mathf.SmoothStep(0,1,(sim.Tick-a.TakenTick)/34f);
            var park=AircraftArt.Park[a.Kind];
            var attitude=racer.rotation*Quaternion.Euler(park.x*rest,0,0);
            var pivot=Vector3.up*plane.Pivot;
            plane.Root.SetPositionAndRotation(shown[i]+Vector3.up*(park.y*rest)+pivot-attitude*pivot,attitude);
            h.Last=shown[i];
            tips[i]=plane.Root.TransformPoint(plane.Muzzle(a.ShotSide^1));

            bool near=NearPlayer(shown[i],150);
            int seat=localSlot[i];
            if(a.ShotTick>h.Shot)
            {
                h.Shot=a.ShotTick;
                if(a.ShotTick>a.TakenTick)Puff(h,k,tint,seat,near);
            }
            if(a.DropTick>h.Drop)
            {
                h.Drop=a.DropTick;
                if(a.DropTick>a.TakenTick && seat>=0){audio.Tone(2);controls.Rumble(seat,.3f,.09f);}
            }
            if(a.BumpTick>h.Bump)
            {
                h.Bump=a.BumpTick;
                if(near)Smoke(shown[i]+Vector3.up*2,Vector3.up*2,Color.white,3.4f,.6f);
            }
            if(!near || sim.Time<h.NextPuff)return;
            h.NextPuff=sim.Time+(RaceGraphics.Fast?.09f:.05f);
            // Ribbons of paint from the wing tips in a roll or a loop.
            if(sim.Tick-k.DodgeTick<SimRace.BarrelTicks || sim.Tick-k.LoopTick<SimRace.LoopTicks)
                for(int side=-1;side<=1;side+=2)
                    Smoke(plane.Root.TransformPoint(new Vector3(side*3.5f,2.4f,-.6f)),Vector3.zero,tint,1.1f,.9f);
            if(a.HP<=45)
            {
                var pipe=plane.Smoke;
                var worn=a.StainCount>0?paintColors[a.Stains[(a.StainCount-1)%a.Stains.Length].Paint]:Color.white;
                Smoke(plane.Root.TransformPoint(pipe),Vector3.up*1.4f,worn,a.HP<=20?2.6f:1.7f,1.1f);
            }
            else if(a.Fuel<180 && prizeStep%3==0)
                Smoke(plane.Root.TransformPoint(plane.Smoke),Vector3.up*1.2f,new Color(.82f,.84f,.9f),1.5f,.8f);
        }

        void Puff(Hangar h,SimKart k,Color tint,int seat,bool near)
        {
            bool cannon=h.Craft.Kind==SimAircraft.Gyrocopter;
            float loud=seat>=0?.62f:.42f*Earshot(tips[k.Seat],70);
            if(loud>0)
            {
                if(cannon)audio.Play(Cue.Beam,loud*.8f,.075f);
                else audio.Play(Cue.Laser,loud,.05f);
            }
            if(seat>=0)controls.Rumble(seat,cannon?.09f:.14f,.05f);
            if(!near)return;
            var forward=h.Plane.Root.forward;
            var speed=forward*(k.GroundSpeed);
            // A star of light on every muzzle, and nothing dripping from it.
            for(int n=0;n<(cannon?1:2);n++)
            {
                var tip=cannon?tips[k.Seat]:h.Plane.Root.TransformPoint(h.Plane.Muzzle(n));
                Fleck(glints,tip,speed,Color.white,cannon?1.5f:1.4f,.07f,h.Shot+n);
                Fleck(glints,tip,speed+forward*2,Laserish(tint),cannon?2.9f:2.7f,.1f,h.Shot+n+1);
            }
        }

        void FallPose(int i,SimKart k)
        {
            float age=sim.Time-k.FellAt, left=k.FallTime-age;
            riders[i].HangPose(sim.Time);
            foreach(var h in hangars)
                if(h.Jumper==i)
                    h.Chute.Pose(Mathf.Clamp01((age-.08f)/.34f)*Mathf.Clamp01(.35f+left*3),
                        .13f*Mathf.Sin(sim.Time*2.6f),.16f*Mathf.Sin(sim.Time*3.3f+1));
        }

        void Smoke(Vector3 at,Vector3 drift,Color tint,float size,float life)
        {
            tint.a=.62f;
            tireSmoke.Emit(new ParticleSystem.EmitParams{
                position=at,velocity=drift,startColor=tint,startSize=size,startLifetime=life,
                rotation=(prizeStep*71+(int)(at.x*13))%360
            },1);
        }

        // Distance to the nearest lens, for the level of detail.
        float ViewDistance(Vector3 at)
        {
            float best=float.MaxValue;
            for(int i=0;i<local.Length;i++)
                if(cameras!=null && cameras[i])best=Mathf.Min(best,(cameras[i].transform.position-at).sqrMagnitude);
            return best==float.MaxValue?0:Mathf.Sqrt(best);
        }

        void DrawAircraft(float dt,float fraction)
        {
            foreach(var h in hangars)
            {
                var a=h.Craft;
                float away=ViewDistance(h.Spot);
                h.Field.Show(away);
                h.Field.Pose(sim.Time);
                PaintHull(h);
                bool lit=sim.AircraftReady(a) && NearPlayer(h.Spot,240);
                if(h.Beam.activeSelf!=lit)h.Beam.SetActive(lit);
                if(h.Pilot>=0)continue;
                var root=h.Plane.Root.gameObject;
                if(a.Pilot<0 && sim.AircraftReady(a))
                {
                    if(!h.Ready)
                    {
                        h.Ready=true;
                        WashAircraft(h);
                        Rest(h);
                        Scatter(h.Spot+Vector3.up*2,charges[4],40,1.5f);
                    }
                    h.Plane.Show(away);
                    if(away<120)
                    {
                        h.Rotor=Mathf.Repeat(h.Rotor+dt*.35f,Mathf.PI*2);
                        h.Plane.Pose(.5f+.05f*Mathf.Sin(sim.Time*1.7f),h.Rotor,0,0,.12f*Mathf.Sin(sim.Time*.8f),0,0,0,true);
                        Twinkle(h.Spot+Vector3.up*3,charges[4],2.4f,a.Index);
                    }
                    continue;
                }
                h.Ready=false;
                if(a.LeftTick>h.Left){h.Left=a.LeftTick;h.Gone=false;}
                if(!h.Gone)FlyAway(h,dt,(sim.Tick-a.LeftTick+fraction)*SimRace.Dt);
                if(h.Gone && root.activeSelf)root.SetActive(false);
            }
            for(int i=0;i<local.Length;i++)
            {
                var k=local[i];
                if(k.WarnedTick<=warned[i])continue;
                warned[i]=k.WarnedTick;
                if(sim.Tick-k.WarnedTick>20)continue;
                audio.JumpTone(2);
                controls.Rumble(i,.3f,.12f);
            }
        }

        void Rest(Hangar h)
        {
            var park=AircraftArt.Park[h.Craft.Kind];
            h.Pace=0;
            h.Plane.Paint(AircraftArt.Unmanned);
            h.Plane.Root.gameObject.SetActive(true);
            h.Plane.Root.localScale=Vector3.one;
            h.Plane.Root.SetPositionAndRotation(h.Spot+Vector3.up*(.09f+park.y),h.Turn*Quaternion.Euler(park.x,0,0));
        }

        void PaintHull(Hangar h)
        {
            var a=h.Craft;
            int ring=a.Stains.Length;
            if(h.Stains<a.StainCount)
            {
                for(int n=Mathf.Max(h.Stains,a.StainCount-ring);n<a.StainCount;n++)h.Hull.Hit(a.Stains[n%ring],a.Stains[n%ring].Time);
                h.Stains=a.StainCount;
                h.Plane.Rig.PaintAircraft(h.Hull,paintColors);
                if(a.Pilot>=0 && localSlot[a.Pilot]>=0)audio.Breakaway(false,.3f);
            }
            else if(h.Stains>a.StainCount)WashAircraft(h);
            if(h.Hull.Dry(sim.Time))h.Plane.Rig.PaintAircraft(h.Hull,paintColors);
        }

        // Without its pilot it flies on by itself and bursts like a bubble,
        // or it corkscrews down after one splat too many and turns to confetti.
        void FlyAway(Hangar h,float dt,float age)
        {
            var a=h.Craft;
            var from=a.Left;
            float span=a.Popped?1.15f:1.6f;
            var forward=Rotation(from.Yaw)*Vector3.forward;
            var at=Point(from);
            Quaternion attitude;
            if(a.Popped)
            {
                float swing=age*8.5f, wide=2.6f*Mathf.Clamp01(age*2);
                at+=forward*(a.LeftSpeed*(.5f*age-.2f*age*age))+Vector3.up*(6*age-7*age*age)+
                    Rotation(from.Yaw)*new Vector3(wide*Mathf.Sin(swing),wide*(Mathf.Cos(swing)-1)*.4f,0);
                attitude=Quaternion.Euler(20*age,(from.Yaw+age*3.4f)*Rad,-(from.Roll+age*9)*Rad);
            }
            else
            {
                at+=forward*(a.LeftSpeed*age+4*age)+Vector3.up*(2.5f*age+5.5f*age*age);
                attitude=Quaternion.Euler(-16*Mathf.Clamp01(age*1.6f),from.Yaw*Rad,14*Mathf.Sin(age*3.2f));
            }
            bool done=age>=span || age>.25f && sim.SolidAt(at.x,at.y+1.5f,at.z,2.6f);
            float floor=sim.TerrainPose(at.x,at.z,0,at.y).Y;
            if(at.y<floor+.6f){at.y=floor+.6f;done|=age>.3f;}
            if(done)
            {
                h.Gone=true;
                Pop(at+Vector3.up*2,a);
                return;
            }
            var root=h.Plane.Root;
            var pivot=Vector3.up*h.Plane.Pivot;
            root.localScale=Vector3.one*(a.Popped?1+.12f*Mathf.Sin(age*26)*age:1-.55f*Mathf.InverseLerp(span-.4f,span,age));
            root.SetPositionAndRotation(at+pivot-attitude*pivot,attitude);
            h.Spin+=dt*(a.Popped?12:40);h.Rotor+=dt*(a.Popped?7:20);
            h.Plane.Show(ViewDistance(at));
            h.Plane.Pose(h.Spin,h.Rotor,0,a.Popped?.3f:1,0,.6f,0,0,false);
            if(a.Popped && sim.Time>=h.NextPuff && NearPlayer(at,150))
            {
                h.NextPuff=sim.Time+.035f;
                var tint=paintColors[a.Stains[(a.StainCount+7)%a.Stains.Length].Paint];
                Smoke(root.TransformPoint(h.Plane.Smoke),Vector3.up,tint,3.1f,1.3f);
            }
        }

        void Pop(Vector3 at,SimAircraft a)
        {
            if(!NearPlayer(at,190))return;
            for(int n=0;n<4;n++)Smoke(at+Rotation(n*1.57f)*Vector3.forward,Rotation(n*1.57f)*Vector3.forward*3+Vector3.up,Color.white,a.Popped?5:4,.55f);
            int colors=a.Popped?Confetti.Length:2;
            for(int n=0;n<colors;n++)Scatter(at+Vector3.up*(n*.3f),Confetti[n],a.Popped?26:14,a.Popped?2.1f+n*.15f:1.5f);
            if(!a.Popped)return;
            audio.Breakaway(false,.5f);
            audio.JumpTone(3);
        }

        // For counting draw calls.
        internal void ShowAircraft(bool on)
        {
            foreach(var h in hangars)
            {
                h.Plane.Root.gameObject.SetActive(on);
                h.Field.Root.gameObject.SetActive(on);
                h.Beam.SetActive(on);
            }
        }

        void DisposeAircraft()
        {
            foreach(var h in hangars)
            {
                h.Scarf.Dispose();
                h.Chute.Dispose();
                h.Plane.Dispose();
                h.Field.Dispose();
            }
            hangars=new Hangar[0];
        }

        // --- Camera ---------------------------------------------------------

        // Higher and farther back than for a kart, so the road and everybody
        // on it stay in sight. The horizon is always level, and a loop or a
        // roll moves the machine, never the view.
        void FollowFlight(int i,SimKart k,float dt)
        {
            var camera=cameras[i];
            ref var chase=ref chases[i];
            var at=shown[k.Seat];
            bool gyro=k.AircraftKind==SimAircraft.Gyrocopter;
            if(dt==0 || !chase.Aloft)
            {
                chase.Yaw=k.Heading*Rad;
                chase.Lift=at.y;
                chase.Tilt=chase.Turret=0;
                chase.Duck=1;
            }
            float home=k.Falling?Mathf.SmoothStep(0,1,(sim.Time-k.FellAt)/k.FallTime):0;
            chase.Yaw=Mathf.LerpAngle(chase.Yaw,k.Heading*Rad,1-Mathf.Exp(-dt*(gyro?6.5f:4.6f)));
            chase.Lift=Mathf.Lerp(chase.Lift,at.y,1-Mathf.Exp(-dt*6));
            chase.Turret=Mathf.Lerp(chase.Turret,k.Piloting && gyro?k.Turret*Rad*.82f:0,1-Mathf.Exp(-dt*14));
            chase.Tilt=Mathf.Lerp(chase.Tilt,k.Piloting && k.ManualAim?k.AimPitch*Rad*.62f:0,1-Mathf.Exp(-dt*10));
            direction[i]=chase.Yaw/Rad;
            ref var lens=ref lenses[i];
            float pace=Mathf.Clamp01(k.GroundSpeed/55);
            lens.Speed=Mathf.Lerp(lens.Speed,pace,1-Mathf.Exp(-dt*3));
            lens.Lean=0;
            surge[i]=0;

            float zoom=controls.Zoom[i]==0?0:controls.Zoom[i]==1?4.4f:-2.6f;
            float back=Mathf.Lerp(14.2f+zoom+1.6f*lens.Speed+(camera.aspect<1?2.4f:0),9.6f,home);
            // Over the upper wing, so the paint and whoever it is for stay in view.
            float high=Mathf.Lerp(8.7f+.45f*zoom,5.2f,home);
            // Follow it under a bridge instead of through it.
            float room=(sim.FlightRoof(k,controls.Rear[i]?6:22,controls.Rear[i]?22:16)-1.4f-at.y)/high;
            float duck=Mathf.Clamp(room,.35f,1);
            chase.Duck=Mathf.Lerp(chase.Duck,duck,1-Mathf.Exp(-dt*(duck<chase.Duck?11:3)));
            high*=chase.Duck;
            float yaw=chase.Yaw+chase.Turret+(controls.Rear[i]?180:0);
            // Look down a little more from high up, so the road stays in view.
            float down=Mathf.Lerp(Mathf.Lerp(-4,15,chase.Duck)+Mathf.Clamp(k.Height-6,0,34)*.38f-chase.Tilt,14,home);
            var middle=new Vector3(at.x,chase.Lift,at.z);
            var level=Quaternion.Euler(0,yaw,0);
            var focus=middle+Vector3.up*Mathf.Lerp(3.2f,2.6f,home);
            var eye=middle+level*new Vector3(0,high+Mathf.Clamp(down-15,-8,30)*.09f,-back);
            camera.transform.SetPositionAndRotation(CameraEye(i,focus,eye,dt),Quaternion.Euler(Mathf.Clamp(down,-14,62),yaw,0));
            camera.fieldOfView=Mathf.Lerp((camera.aspect<1?74:64)+5*lens.Speed,camera.aspect<1?73:64,home);
        }

        // Glide from the shoulder to the aircraft and from the parachute to
        // the kart instead of cutting.
        void EaseView(int i,SimKart k,float dt)
        {
            ref var chase=ref chases[i];
            var camera=cameras[i].transform;
            if(chase.Aloft!=k.Aloft)
            {
                chase.Aloft=k.Aloft;
                // A race that starts, or a seek, has nothing to glide from.
                chase.Blend=dt>0 && (chase.At-camera.position).sqrMagnitude<60*60?1:0;
                chase.From=chase.At;
                chase.Face=chase.Seen;
            }
            if(chase.Blend>0)
            {
                chase.Blend=Mathf.Max(0,chase.Blend-dt/.7f);
                float u=1-Mathf.SmoothStep(0,1,chase.Blend);
                camera.SetPositionAndRotation(Vector3.Lerp(chase.From,camera.position,u),Quaternion.Slerp(chase.Face,camera.rotation,u));
            }
            chase.At=camera.position;
            chase.Seen=camera.rotation;
        }
    }
}
