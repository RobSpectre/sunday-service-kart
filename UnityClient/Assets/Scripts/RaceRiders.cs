using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        readonly int[] rideId=new int[SimRace.GridSize];
        readonly bool[] onFoot=new bool[SimRace.GridSize];
        readonly float[] stride=new float[SimRace.GridSize], runPace=new float[SimRace.GridSize];
        readonly float[] runSide=new float[SimRace.GridSize];
        readonly Transform[] parking=new Transform[SimRace.GridSize];
        readonly LineRenderer[] parkingRing=new LineRenderer[SimRace.GridSize];

        bool RideChanged(SimKart k)=>rideId[k.Seat]!=k.KartId || onFoot[k.Seat]!=k.Running || cockpit[k.Seat]!=Cockpit(k);

        internal Vector3 MeterPosition(SimKart k)
        {
            float hip=k.Piloting?3.1f:k.Running?1.96f:bodies[k.KartId].Seat.localPosition.y;
            return shown[k.Seat]+Vector3.up*(hip+2.7f*k.Driver.Height);
        }

        Transform ParkingSpot(int id)
        {
            if(parking[id])return parking[id];
            var spot=parking[id]=Parent(new GameObject("Parked kart"),props);
            var contact=Parent(new GameObject("Parked shadow"),spot);
            contact.localPosition=Vector3.up*.094f;
            contact.gameObject.AddComponent<MeshFilter>().sharedMesh=ellipse;
            contact.gameObject.AddComponent<MeshRenderer>().sharedMaterial=glow;
            var ring=parkingRing[id]=Hoop(spot,"Parked kart ring");
            ring.transform.localPosition=Vector3.up*.15f;
            ring.transform.localScale=new Vector3(1.89f,1,2.46f);
            return spot;
        }

        // The simulation exchanges kart IDs in pairs. Bind each destination
        // directly, so either seat can be drawn first, even across two swaps
        // in a single frame. No driver or chassis needs to be rebuilt.
        void AssignRide(SimKart k)
        {
            int i=k.Seat, id=k.KartId;
            var racer=vehicles[i].transform;
            var body=bodies[id];
            body.transform.SetParent(k.Running?ParkingSpot(id):racer,false);
            if(parking[id])parking[id].gameObject.SetActive(k.Running && sim.Arena==null && !k.Gunner);
            bool flown=LeaveCockpit(i,k,racer);
            body.SetRider(riders[i],racer,k.Running,k.Vehicle==0);
            EnterCockpit(i,k);
            shadow[i].SetActive(!k.Gunner);
            shadow[i].transform.localScale=Vector3.one*(k.Piloting?2.2f:k.Running?.46f:1);
            rideId[i]=id;
            onFoot[i]=k.Running;
            stride[i]=runPace[i]=runSide[i]=0;
            wakes[i]=default;
            ResetFeet(k);
            // More than one frame can be rendered before the next tick.
            // Neither frame should interpolate back into the previous seat.
            prior[i]=Position(k);
            priorRotation[i]=BodyPose(k);
            if(sim.Time<0)return;
            // The parachute opens quietly.
            if(flown && k.Falling)return;
            Scatter(Position(k)+Vector3.up,k.Running?paintColors[k.Id]:Lime,27);
            int seat=localSlot[i];
            if(seat>=0)
            {
                audio.Tone(k.Running?3:6);
                controls.Rumble(seat,.25f,.09f);
            }
        }

        void StepRunner(int i,SimKart k,Vector3 delta,float dt)
        {
            if(k.Flying)return;
            // Resolve the stride in the aiming frame, so strafing doesn't
            // turn the marker and backing up reverses the foot cycle.
            var step=Rotation(-k.Heading)*delta;
            step.y=0;
            float distance=step.magnitude;
            if(distance<.0001f)return;
            float sign=step.z<-.15f*distance?-1:1;
            stride[i]+=distance*sign*StrideLength(i);
            runSide[i]=Mathf.MoveTowards(runSide[i],sign*step.x/distance,dt*11);
        }

        void Run(int i,SimKart k,float dt)
        {
            if(k.Aloft)FlyPose(i,k,dt);
            else
            {
                float pace=Mathf.Clamp01(k.GroundSpeed/7);
                runPace[i]=dt>0?Mathf.MoveTowards(runPace[i],pace,dt*9):pace;
                MoveFeet(i,k,dt);
            }

            if(k.Gunner || sim.Crown)return;
            ShowParked(k);
        }

        void ShowParked(SimKart k)
        {
            int id=k.KartId;
            if(sim.Battle)
            {
                bool ready=sim.ParkedInBattle(k);
                if(parking[id].gameObject.activeSelf!=ready)parking[id].gameObject.SetActive(ready);
                if(!ready)return;
            }
            var p=k.ParkedPose;
            var at=Point(p);
            parking[id].SetPositionAndRotation(at,Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,p.Roll*Rad));
            var ring=parkingRing[id];
            ring.widthMultiplier=.13f+.038f*Mathf.Sin(sim.Time*5);
            ring.startColor=ring.endColor=sim.Battle?Color.yellow:k.KartHP>0?Lime:charges[2];
            Twinkle(at+Vector3.up*.23f,ring.startColor,1.93f,id);
            if(sim.Battle)Twinkle(at+Vector3.up*3.4f,Color.yellow,.67f,id);
        }
    }
}
