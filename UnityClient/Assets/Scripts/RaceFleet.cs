using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // Capture the stock shell before attaching the articulated rider.
        // The rig follows the chassis ID through boarding and parking.
        sealed class FleetRig
        {
            internal Renderer[] Stock;
            internal Vector3 Seat;
            internal BattleRide Showing;
            internal Transform Shell, Left, Right;
            internal Transform Launcher;
            internal bool Rapid;
        }
        readonly FleetRig[] rigs=new FleetRig[SimRace.GridSize];
        Mesh[] shells, launchers;
        Mesh rotor;

        void CaptureChassis(int i,KartArtInstance body)
        {
            rigs[i]=new FleetRig { Stock=body.GetComponentsInChildren<Renderer>(true),Seat=body.Seat.localPosition };
        }

        void BuildFleet()
        {
            shells=new Mesh[SimRace.RideCount];
            for(int i=1;i<shells.Length;i++)shells[i]=PartyArt.BattleBody((BattleRide)i,prizeModels);
            rotor=PartyArt.PaintRotor(prizeModels);
            launchers=new[]{PartyArt.Launcher(false,prizeModels),PartyArt.Launcher(true,prizeModels)};
            ShowFleet(0);
        }

        void FitShell(int id,FleetRig rig,BattleRide ride)
        {
            var body=bodies[id];
            bool stock=ride==BattleRide.Kart;
            foreach(var part in rig.Stock)part.enabled=stock;
            body.Seat.localPosition=stock?rig.Seat:new Vector3(0,ride==BattleRide.Motorcycle?1.92f:2.41f,0);
            if(!stock)
            {
                if(!rig.Shell)rig.Shell=Toy(body.transform,shells[(int)ride],deckPaint,0);
                else rig.Shell.GetComponent<MeshFilter>().sharedMesh=shells[(int)ride];
                if(ride==BattleRide.Chopper && !rig.Left)
                {
                    rig.Left=Toy(rig.Shell,rotor,deckPaint,0);
                    rig.Right=Toy(rig.Shell,rotor,deckPaint,0);
                    rig.Left.localPosition=new Vector3(-2.07f,1.78f,0);
                    rig.Right.localPosition=new Vector3(2.07f,1.78f,0);
                }
            }
            if(rig.Shell)rig.Shell.gameObject.SetActive(!stock);
            if(rig.Left)
            {
                rig.Left.gameObject.SetActive(ride==BattleRide.Chopper);
                rig.Right.gameObject.SetActive(ride==BattleRide.Chopper);
            }
            rig.Showing=ride;
        }

        void ShowFleet(float time)
        {
            foreach(var k in sim.Fleet)
            {
                if(k.Gunner)continue;
                var rig=rigs[k.KartId];
                if(k.Ride!=rig.Showing)FitShell(k.KartId,rig,k.Ride);
                if(k.Ride==BattleRide.Chopper)
                {
                    float angle=time*(k.Running?55:1120);
                    rig.Left.localRotation=Quaternion.Euler(0,angle,0);
                    rig.Right.localRotation=Quaternion.Euler(0,-angle,0);
                }
                if(k.Seat>=sim.Karts.Length)
                {
                    var body=bodies[k.KartId].transform;
                    var spot=ParkingSpot(k.KartId);
                    if(body.parent!=spot)body.SetParent(spot,false);
                    ShowParked(k);
                    continue;
                }
                // A launcher belongs to the person who planted it.
                rig=rigs[k.Seat];
                bool active=sim.LauncherActive(k);
                if(!active)
                {
                    if(rig.Launcher)rig.Launcher.gameObject.SetActive(false);
                    continue;
                }
                var mesh=launchers[k.AckAck?1:0];
                if(!rig.Launcher)rig.Launcher=Toy(props,mesh,deckPaint,0);
                else if(k.AckAck!=rig.Rapid)rig.Launcher.GetComponent<MeshFilter>().sharedMesh=mesh;
                rig.Rapid=k.AckAck;
                rig.Launcher.gameObject.SetActive(true);
                var point=Point(k.Launcher);
                var turn=Quaternion.Euler(0,time*65,0);
                if(k.AirTarget>=0)
                {
                    var dir=shown[k.AirTarget]-point;
                    turn=Rotation(Mathf.Atan2(dir.x,dir.z));
                }
                rig.Launcher.SetPositionAndRotation(point,turn);
                Twinkle(point+Vector3.up*.92f,paintColors[k.Id],.46f,k.Seat);
            }
        }
    }
}
