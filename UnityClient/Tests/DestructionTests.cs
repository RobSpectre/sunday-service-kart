using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void DestructionTests()
    {
        var track=Runway();
        // Every footprint and every blast straddles a spatial cell boundary.
        // The static pier underneath the freight must survive its destruction.
        track.Scenery=new SimScenery {
            boxes=new float[] {
                0,64, 2,8,0,0,6,2,
                0,64, 2,8,0,-2,0,1,
                9,64, 3,4,.2f,0,8,1,
                -15,64, 1,2,0,0,4,3
            },
            parts=new[]{0,2, 2,3, 3,4}
        };
        var grid=new[]{0,1,2,3,4,5};
        var sim=new SimRace(track,grid,48);
        var keys=new int[6];
        for (int i=0;i<180;i++) sim.Step(keys);
        var car=sim.Structures[0];
        var shop=sim.Structures[1];
        var stall=sim.Structures[2];
        var a=new SimPose{X=0,Y=1,Z=48};
        var b=new SimPose{X=0,Y=1,Z=80};
        Check(sim.ClearFraction(a,b)<.3f && sim.SolidAt(0,1,64),"Train missing before impact");
        // Grazing blast weakens one shop. A direct hit opens the wagon.
        for (int i=0;i<2;i++)
        {
            sim.Items.Add(new SimItem{Type=SimRace.Barrel, Owner=0, X=2.5f,Y=1,Z=64,Life=.001f});
            sim.Step(keys);
            Check(car.Gone && !sim.SolidAt(0,1,64) && sim.ClearFraction(a,b)==1,
                "Destroyed boxcar still blocks the camera, shots or drivers");
            Check(sim.SolidAt(0,-1,64), "Explosion removed structural deck");
            Check(!stall.Gone && stall.Remaining==stall.Strength, "Explosion damaged distant stall");
            Check(shop.Remaining<shop.Strength && shop.Gone==(i==1),"Repeated or missing blast damage across grid cells");
        }
        Warp(sim,sim.Karts[0],59,-15,72);
        keys[0]=1;
        for(int i=0;i<40;i++)sim.Step(keys);
        Check(stall.Gone && sim.Karts[0].Hull<SimKart.MaxHull,"Hard ram failed to break a stall and dent the kart");
        Check(new SimRace(track,grid).SolidAt(0,1,64), "Destruction leaked to another race");

        track=Runway();
        track.Walls=new[]{new SimWall{Start=30,End=120,Side=1}};
        sim=Trial(track);
        var k=sim.Karts[0];
        Warp(sim,k,70,16,80);
        k.Motion=k.Heading=-(float)Math.PI/2;
        Step(sim,1,55);
        Check(k.X>10.5f && k.BumpedAt>0, "Reverse side of a ride wall pulled driver onto track");
        sim=Trial(track);
        k=sim.Karts[0];
        Warp(sim,k,23,9.5f,75);
        Step(sim,1,35);
        Check(k.Z<30 && k.BumpedAt>0,"Panel smoothing removed a wall's exposed end");

        // At this bend the kart can touch four overlapping panels. The
        // speedometer used to read 80 even when it was completely stuck.
        sim=Trial(Track(2),4,11,200);
        k=sim.Karts[0];
        Warp(sim,k,2*sim.Length+655.3f,-10.74f,80);
        k.Heading=.35f;
        float start=k.Distance;
        Step(sim,9,35);
        Check(k.Distance-start>22 && k.Lane<-10,"Stuck in or clipped through a curved wall joint");

        sim=Trial(Runway());
        k=sim.Karts[0];
        sim.AddSolid(0,44,6,6,0,3,5);
        Warp(sim,k,42,0,28);
        k.Y=5;
        Step(sim,1,5);
        Check(k.Y==5 && k.Air==0,"Dropped through the roof above a road");
        Step(sim,1,20);
        Check(k.Air>0 && k.Y>3 && k.Z>50,"Roof edge failed to start a fall");
        Step(sim,1,60);
        Check(k.Y<.3f && k.Air==0,"Failed to land after driving off a roof");

        // A narrow triangle between frame samples must occlude the entire ray.
        sim=Trial(Runway());
        k=sim.Karts[0];
        sim.AddBank(new SimPose{X=-5,Y=0,Z=43},new SimPose{X=5,Y=0,Z=43},
            new SimPose{X=0,Y=8,Z=43.075f});
        a.Z=34;b.Z=61;
        Check(sim.ClearFraction(a,b)<.4f && sim.CameraFraction(a,b)<.4f,"Sight line passed through a thin cliff");
        Warp(sim,k,38,0,92);
        Step(sim,1,30);
        Check(k.Z<43 && k.BumpedAt>0,"Kart cut through steep rock");
        Step(sim,3,40);
        Check(k.Z<41,"Kart stuck against cliff");
        var terrain=Track(12);
        Check(terrain.GroundStep==4 && terrain.Scenery.bluffs.Length>0, "Mesa or 4 m ground mesh missing");
        int siding=0, crossing=0;
        foreach(int id in new[]{2,4})
        {
            sim=Trial(Track(id));
            foreach(var part in sim.Structures)
            {
                if (sim.Track.Scenery.boxes[part.Index*8+7]!=2) continue;
                if(id==4) siding++; else crossing++;
            }
        }
        Check(siding==79 && crossing==2,"Lost detachable wagon joints");

        // Drive away from the real Kiowa road, ram the siding and blast
        // through a single wagon. No direct writes to structure hit points.
        sim=new SimRace(Track(4),grid,48);
        keys[0]=0;
        for(int i=0;i<180;i++)sim.Step(keys);
        k=sim.Karts[0];
        Warp(sim,k,3970,0,34);
        k.Motion=k.Heading=.05f;
        keys[0]=1;
        for(int i=0;i<220;i++)sim.Step(keys);
        Check(k.Z<-79 && k.Speed<1,"Kiowa freight failed to stop the kart");
        k.Item=SimRace.Barrel;
        k.Ready=0;
        keys[0]=64<<5;
        sim.Step(keys);
        keys[0]=1;
        for(int i=0;i<250;i++)sim.Step(keys);
        int broken=0;
        foreach(var part in sim.Structures)
            if(part.Gone && sim.Track.Scenery.boxes[part.Index*8+7]==2)broken++;
        Check(broken==1 && k.Z>-70,"Failed to drive through the single breached freight car");
        Console.WriteLine("Destructible freight, storefronts, blast radius, ramming, ride-wall exterior and rock sweeps passed.");
    }
}
