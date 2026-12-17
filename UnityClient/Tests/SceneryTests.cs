using SundayServiceKart;
using System;

static partial class SimulationTests
{
    static void SceneryContact()
    {
        // High speed into an extremely thin side wall, then back away under
        // auto-gas. The wall should stop the vehicle, never reset the lap.
        var sim=Trial(Runway());
        var k=sim.Karts[0];
        Warp(sim,k,44,12,100);
        k.Heading=k.Motion=(float)Math.PI*.5f;
        sim.AddSolid(20,44,.03f,11,0,-2,9);
        Step(sim,1,40);
        Check(k.X>17.9f && k.X<18.21f && k.Speed<.1f && k.Exploring &&
            k.BumpedAt>0 && !k.MissedGate,"Kart passed through the wall or bounced to the road");
        Step(sim,3,45);
        Check(k.X<15 && k.Reversing,"Unable to back away with auto gas");

        // Slide along a rotated wall, keeping the tangential component.
        sim=Trial(Runway()); k=sim.Karts[0];
        sim.AddSolid(20,55,.25f,24,-.21f,-2,14);
        Warp(sim,k,44,11,49);
        k.Heading=k.Motion=.61f;
        for (int n=0;n<75 && k.BumpedAt<0;n++) Step(sim,1);
        float contactZ=k.Z;
        Step(sim,1,24);
        Check(k.BumpedAt>0 && k.Z>contactZ+2 && !sim.SolidAt(k.X,k.Y,k.Z,1.02f),
            "Glancing contact stalled or penetrated");

        // One stationary driver, a real dismount next to a wall, and a
        // remount request from across a wall both use the same volumes.
        sim=WalkingGrid(); k=sim.Karts[0];
        sim.AddSolid(1.55f,30,.1f,6,0,-2,7);
        int[] keys={ToggleCar,0,0,0,0,0};
        sim.Step(keys);
        Check(k.X<0 && sim.CanRemount(k),"Dismount across a blocked door");
        k.X=3.4f;
        Check(!sim.CanRemount(k),"Remount through wall");
        k.X=-1.85f;
        sim.AddSolid(0,36,12,.08f,0,-2,7);
        keys[0]=1;
        for (int n=0;n<100;n++) sim.Step(keys);
        Check(k.Walking && k.Z>35 && k.Z<35.5f,"Walking through a thin wall");
        var a=new SimPose {X=0,Y=2,Z=33};
        var b=new SimPose {X=0,Y=2,Z=40};
        Check(sim.CameraFraction(a,b)<.4f,"Camera clipped into wall");

        // Check the mesh sidecars, not just a synthetic runway.
        int trains=0,buildings=0;
        for (int id=0;id<SimRace.CourseCount;id++)
        {
            var track=Track(id);
            sim=Trial(track);
            var data=track.Scenery.boxes;
            Check(data.Length>0 && data.Length%8==0 && sim.SolidCount==data.Length/8,"Scenery load "+id);
            for (int i=0;i<data.Length;i+=8)
            {
                float y=(data[i+5]+data[i+6])*.5f;
                Check(sim.SolidAt(data[i],y,data[i+1],0),"Missing footprint "+id);
                if (data[i+7]==1)buildings++;
                if (id==4 && data[i+7]==2)trains++;
            }
            if(id==2)
            {
                k=sim.Karts[0];Warp(sim,k,1330,0,35);Step(sim,1,45);
                Check(k.Distance>1346 && k.BumpedAt<0,"Road under Old Town train blocked");
                var point=sim.Sample(1340);
                Check(sim.ClearFraction(point,new SimPose{X=point.X,Z=point.Z,Y=20})<.6f,"Freight deck missing");
            }
            if(id==4)
            {
                k=sim.Karts[0];Warp(sim,k,3970,0,34);k.Motion=k.Heading=.05f;
                Step(sim,1,220);
                Check(k.BumpedAt>=0 && k.Z< -79 && k.Z> -82 && k.Speed<.1f,"Train siding contact "+k.Z+" speed "+k.Speed);
                float z=k.Z;
                Step(sim,2,52);
                Check(k.Z<z-1,"Trapped against train");
            }
        }
        Check(trains==79 && buildings>500,"Missing train or building groups");

        sim=Trial(Runway());
        sim.AddBank(new SimPose{X=16,Y=0,Z=20},new SimPose{X=38,Y=11,Z=20},new SimPose{X=16,Y=0,Z=50});
        var hillside=sim.TerrainPose(26,25,1.57f);
        Check(Math.Abs(hillside.Y-5)<.01f && hillside.Grade>.45f,"Terrain surface ignored");
        Console.WriteLine("Solid buildings, train cars, underpass, hillside, dismount, camera, slide and reverse passed.");
    }
}
