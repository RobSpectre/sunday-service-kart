using SundayServiceKart;
using System;

static partial class SimulationTests
{
    static void SceneryContact()
    {
        var sim = Trial(Runway());
        var k = sim.Karts[0];
        sim.AddSolid(0,60,30,.035f,0,-2,12);
        Warp(sim,k,54,0,52);
        Step(sim,1,42);
        Check(k.Speed<.1f && k.Z>57 && k.Z<59 && Math.Abs(k.X)<.1f,
            "Square impact did not stop at the barrier");
        var a = new SimPose { X=0,Y=2,Z=57 };
        var b = new SimPose { X=0,Y=2,Z=67 };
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
        }
        Check(trains==79 && buildings>500,"Missing train or building groups");

        // A baked bluff spans multiple cells. Adding a steeper face to
        // one race must preserve the original surface for the next start.
        var hills=Runway();
        hills.Scenery=new SimScenery {
            boxes=new float[0],
            bluffs=new[] { new SimBluff {
                sides=3,
                xyz=new float[] {16,2,20, 48,2,20, 16,2,52, 24,2,28, 24,2,28, 24,2,28},
                matrices=new float[] {1,0,0,0, 0,1,0,0, 0,0,1,0}
            }}
        };
        sim=Trial(hills);
        Check(sim.TerrainPose(26,25,0).Y==2,"Baked bluff missing");
        sim.AddBank(new SimPose{X=16,Y=0,Z=20},new SimPose{X=38,Y=11,Z=20},new SimPose{X=16,Y=0,Z=50});
        var hillside=sim.TerrainPose(26,25,1.57f);
        Check(Math.Abs(hillside.Y-5)<.01f && hillside.Grade>.45f,"Terrain surface ignored");
        Check(sim.TerrainPose(17,25,0).Y==2 && Trial(hills).TerrainPose(26,25,0).Y==2,
            "Runtime bank replaced or leaked into shared scenery");
        Console.WriteLine("Solid buildings, train cars, underpass, hillside and camera passed.");
    }
}
