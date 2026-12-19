using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void OrdnanceTests()
    {
        OpeningDraws();
        TacticalUses();
        StormSupply();
        NewMelee();
        BoomBarrel();
        Minefield();
        LeMansTests();
        ChainReaction();
        TaserFocus();
        Console.WriteLine("Global Storm supply, four melee styles, single Taser lock, blast cover, mines and recoil passed.");
    }

    static void OpeningDraws()
    {
        var route=Runway();
        var counts=new int[6,SimRace.ItemNames.Length];
        // Consecutive seeds exposed the old correlated first item on a
        // driver's very first draw. Bag composition alone cannot catch it.
        for (int seed=0; seed<40*SimRace.Deck.Length; seed++)
        {
            var sim=new SimRace(route,Array.Empty<int>(),seed);
            foreach (var k in sim.Karts)
            {
                sim.RollItem(k);
                counts[k.Id,k.Item]++;
                Check(k.UseAt>k.Ready && k.UseAt<=k.Ready+1,"CPU reaction skewed by seat");
            }
        }
        for (int id=0; id<6; id++)
            foreach (int type in SimRace.Deck)
                Check(counts[id,type]>=16 && counts[id,type]<=68,"First-draw bias for "+id+" / "+type);
    }

    static void TacticalUses()
    {
        var sim=WalkingGrid();
        var k=sim.Karts;
        var ai=new[] {-1,0,0,0,0,0};
        k[0].Item=SimRace.Mallet;
        sim.Step(ai);
        Check(k[0].CPU && k[0].Item==SimRace.Mallet,"CPU wasted mallet out of range");
        Warp(sim,k[1],35,0,0);
        sim.Step(ai);
        Check(k[0].Item<0 && k[1].Health<100,"CPU did not wait for a mallet target");
        Check(Array.IndexOf(SimRace.Deck,SimRace.Taser)<0 && Array.IndexOf(SimRace.Deck,SimRace.Kit)<0,
            "Removed prizes returned to the deck");
        k[5].Item=SimRace.Chaser;
        var both=new[] {-1,0,0,0,0,-1};
        sim.Step(both);
        Check(k[5].Item==SimRace.Chaser && sim.StormsFired==0,"CPU attacked itself while leading");
        Warp(sim,k[3],230,0,0);
        sim.Step(both);
        sim.Step(both);
        Check(k[5].Item<0 && sim.StormsFired==1,"CPU held storm after losing the lead");
    }

    static void StormSupply()
    {
        var sim = WalkingGrid();
        var idle = new int[6];
        var rear = sim.Karts[0];
        for (int i=0; i<1200; i++) sim.Step(idle);
        Check(rear.Place==6, "Storm test grid");
        for (int pass=0; pass<2; pass++)
        {
            for (int i=0; i<30; i++)
            {
                sim.RollItem(sim.Karts[5]);
                Check(sim.Karts[5].Item!=SimRace.Chaser, "Leader drew a storm");
            }
            rear=sim.Karts[pass];
            for (int i=0; i<4 && rear.Item!=SimRace.Chaser; i++) sim.RollItem(rear);
            Check(rear.Item==SimRace.Chaser && sim.StormsIssued==pass+1, "Storm missing from trailing field");
            for (int i=0; i<60; i++)
            {
                sim.RollItem(sim.Karts[2]);
                Check(sim.Karts[2].Item!=SimRace.Chaser, "Concurrent storms queued");
            }
            for (int i=0; i<70; i++) sim.Step(idle);
            var packet = new int[6];
            packet[rear.Seat] = UseItem;
            sim.Step(packet);
            Check(sim.StormsFired==pass+1 && rear.Item<0, "Storm use");
            for (int i=0; i<2700; i++)
            {
                if (i%45==0)
                {
                    sim.RollItem(rear);
                    Check(rear.Item!=SimRace.Chaser, "Back-to-back Storm Chasers");
                }
                sim.Step(idle);
            }
        }
        foreach (var k in sim.Karts)
            for (int i=0; i<200; i++)
            {
                sim.RollItem(k);
                Check(k.Item!=SimRace.Chaser, "Storm race limit bypassed");
            }
        rear.Item = SimRace.Chaser;
        rear.Ready = 0;
        sim.Step(new[] {UseItem,0,0,0,0,0});
        Check(sim.StormsFired==2 && sim.Items.TrueForAll(o=>o.Type!=SimRace.Chaser), "Stale third charge fired");
        Check(WalkingGrid().StormsIssued==0, "Stock failed to reset for next race");
    }

    static void NewMelee()
    {
        foreach (int type in new[] { SimRace.Sword, SimRace.Katana, SimRace.Nunchucks, SimRace.Bo })
        {
            var sim=WalkingGrid();
            var k=sim.Karts;
            sim.Step(new[] {ToggleCar,0,0,0,0,0});
            Warp(sim,k[0],30,0,0);
            k[0].Find=type;
            Warp(sim,k[1],33,0,0);
            Warp(sim,k[2],32,3,0);
            Warp(sim,k[3],36.65f,0,0);
            Warp(sim,k[4],28,0,0);
            Warp(sim,k[5],33,-3,0);
            sim.AddSolid(-1.5f,31.5f,.17f,1,0,-1,7);
            Check(sim.BadgeTarget(k[0])==k[1],"Melee reticle off target");
            sim.Step(new[] {UseItem,0,0,0,0,0});
            Check(k[1].Health<100 && k[4].Health==100 && k[5].Health==100,"Melee through cover or behind");
            Check((k[2].Health==100)==(type==SimRace.Katana) && (k[3].Health<100)==(type==SimRace.Bo),
                "Incorrect melee reach or sweep");
            Check((k[0].Shield>sim.Time)==(type==SimRace.Sword), "Sword guard");
            Check(k[1].BlastZ>0 && k[1].Z>33, "Melee didn't shove rival");
            sim.Step(new[] {UseItem,0,0,0,0,0});
            Check(k[0].PulseAt<sim.Time,"Melee bypassed cooldown");
        }
    }

    static void BoomBarrel()
    {
        var sim=WalkingGrid();
        var k=sim.Karts;
        var idle=new int[6];
        k[0].Item=SimRace.Barrel;
        Warp(sim,k[1],40,0,0);
        Warp(sim,k[2],40,4,0);
        Warp(sim,k[3],39,-4,0);
        Warp(sim,k[4],41,7,0);
        k[4].Shield=3;
        sim.AddSolid(-2,39,.1f,5,0,-1,7);
        sim.Step(new[] {UseItem,0,0,0,0,0});
        Check(sim.Items.Count==1 && sim.Items[0].VY>0, "Thrown barrel failed to arc");
        for(int i=0; i<60 && sim.Items.Count>0; i++) sim.Step(idle);
        Check(sim.Items.Count==0 && k[1].Health<k[2].Health && k[2].Health<100 && k[1].Hull<k[2].Hull,
            "Barrel falloff");
        Check(k[0].BlastZ<0 && k[2].BlastX>0 && k[3].Health==100 && k[4].Health==100,
            "Barrel self-damage, shield, cover or radial impulse");
        for(int i=0; i<16; i++) sim.Step(idle);
        Check(k[0].Z<29 && k[2].X>5, "No displacement from blast");

        sim=WalkingGrid();
        sim.AddSolid(0,38,9,.1f,0,-1,7);
        sim.Karts[0].Item=SimRace.Barrel;
        Warp(sim,sim.Karts[1],42,0,0);
        sim.Step(new[] {UseItem,0,0,0,0,0});
        for(int i=0; i<40; i++) sim.Step(idle);
        Check(sim.Items.Count==0 && sim.Pulses.Count==1 && sim.Pulses[0].At.Z<38 &&
            sim.Karts[1].Health==100,"Barrel did not burst against cover");
    }

    static void Minefield()
    {
        var sim=WalkingGrid();
        var idle=new int[6];
        var k=sim.Karts;
        k[0].Item=SimRace.Mine;
        sim.Step(new[] {UseItem,0,0,0,0,0});
        var mine=sim.Items[0];
        Check(mine.Z<27 && !k[0].Down,"Mine not placed behind kart");
        Warp(sim,k[1],mine.Z,0,0);
        Warp(sim,k[2],mine.Z+13,0,0);
        for (int i=0; i<33; i++) sim.Step(idle);
        Check(sim.Items.Count==1 && k[1].Health==100,"Mine armed early");
        for (int i=0; i<5; i++) sim.Step(idle);
        Check(sim.Items.Count==0 && k[1].Health<k[2].Health && k[2].Health<100 &&
            k[0].Health<100 && k[3].Health==100,"Mine damage, owner or range");
        sim=WalkingGrid();
        sim.Karts[0].Item=SimRace.Mine;
        sim.Step(new[] {UseItem,0,0,0,0,0});
        for (int i=0; i<40; i++) sim.Step(idle);
        sim.Karts[0].Item=6;
        sim.Step(new[] {UseItem,0,0,0,0,0});
        Check(sim.Items.Count==0 && sim.Karts[0].Health==100,"Cowbell did not disarm mine");
    }

    static void TaserFocus()
    {
        var sim=WalkingGrid();
        var k=sim.Karts;
        sim.Step(new[] {ToggleCar,ToggleCar,ToggleCar,0,0,0});
        k[0].Find=SimRace.Zap;
        Warp(sim,k[0],30,0,0);
        Warp(sim,k[1],42,0,0);
        Warp(sim,k[2],42,3,0);
        Warp(sim,k[3],36,0,0);
        sim.Step(new[] {UseItem,0,0,0,0,0});
        Check(k[3].Health==100,"Taser hit a driver in a car");
        Check(k[1].StunnedUntil>sim.Time && k[1].Health==78 && k[2].Health==100 &&
            k[2].StunnedUntil<sim.Time && sim.Pulses.Count==1, "Taser chained to a second rival");
    }

    static void LeMansTests()
    {
        var drives=new[]{1,1,1,1,1,1};
        var idle=new int[6];
        for(int id=0;id<SimRace.CourseCount;id++)
        {
            var track=Track(id);
            var grid=new SimRace(track,new[]{0,1,2},47);
            grid.StartLeMans(new[]{SimRace.Zap,SimRace.Sniper,SimRace.Gatling},new[]{100,50,0});
            var a=grid.Karts[0];
            Check(grid.Spares.Count>=8 && a.Walking && a.GridStart && grid.InSafeZone(a) &&
                a.Find==SimRace.Zap && a.Armor==100,"Starting equipment and parking "+id);
            for(int tick=0;tick<181;tick++)grid.Step(idle);
            grid.Hurt(a,150,300);
            grid.Step(new[]{UseItem,GrabCar,128<<5,0,0,0});
            Check(a.GridStart && a.Health==100 && a.Armor==100 && grid.Pulses.Count==0 &&
                grid.HijackTarget(a)==null && grid.Karts[2].GridStart,"Grid protection "+id);
            for(int tick=0;tick<137;tick++)grid.Step(drives);
            foreach(var k in grid.Karts)
                Check(!k.Running && !k.GridStart && k.Parked==null && k.Chassis==k.Seat,
                    "Could not reach assigned kart on "+id+" seat "+k.Seat);
            Check(a.Find<0 && a.StoredFind==SimRace.Zap,"Purchased weapon lost");
            Warp(grid,a,14,-6.6f,0);
            a.Hull=22; a.Health=45;
            for(int tick=0;tick<SimRace.PitDuration-1;tick++)grid.Step(idle);
            Check(a.Hull==22 && grid.InPit(a) && a.PitTicks==89,"Pit service too fast or unreachable "+id);
            grid.Step(idle);
            Check(a.Hull==SimKart.MaxHull && a.Health==100,"Failed pit stop "+id);
            Warp(grid,a,120,0,0);
            grid.Hurt(a,110,0);
            Check(a.Armor==0 && a.Health==90,"Armor spillover");
        }

        var sim=new SimRace(Runway(),new[]{0,1,2,3,4,5},39);
        sim.StartLeMans(null,null);
        for(int n=0;n<270;n++)sim.Step(drives);
        var runner=sim.Karts[0];
        Warp(sim,runner,100,0,0);
        sim.Hurt(runner,0,300);
        for(int n=0;n<650;n++)sim.Step(idle);
        Check(!runner.Down && runner.Running && runner.Parked==null && runner.Hull==0,"Wreck auto-replaced");
        sim.Step(new[]{128<<5,0,0,0,0,0});
        Check(runner.Running && runner.Parked==null,"Recovery spawned wheels");
        var car=sim.NearestSpare(runner);
        Warp(sim,runner,car.Distance,car.Lane*.76f,0);
        sim.Step(new[]{GrabCar,0,0,0,0,0});
        Check(!runner.Running && runner.Vehicle==car.Vehicle && runner.Hull==SimKart.MaxHull &&
            car.AvailableAt>sim.Tick && runner.Chassis>=SimRace.DriverCount,"Loaner unavailable");
        Warp(sim,runner,115,0,0);
        sim.Hurt(runner,0,300);
        for(int n=0;n<540;n++)sim.Step(idle);
        Check(runner.Running && sim.InSafeZone(runner) && runner.Lap==1, "Second wreck kept old station");
        Warp(sim,runner,115,0,0);
        Warp(sim,sim.Karts[1],119,0,0);
        sim.Step(new[]{GrabCar,0,0,0,0,0});
        Check(!runner.Running && sim.Karts[1].Running && sim.Karts[1].Parked==null,
            "Unseated thief duplicated a car");
        Console.WriteLine("Le Mans starts, safe grid, pit timing, armor, wrecks and vehicle recovery passed.");
    }

    static void ChainReaction()
    {
        var sim=WalkingGrid();
        var k=sim.Karts;
        var idle=new int[6];
        // A pair of primed mines can carry a blast past its direct range.
        // A solid divider protects the third plate. A fourth has not armed.
        sim.AddSolid(3,47,.11f,10,0,-1,6);
        foreach (float pos in new[] { 40f, 47f, 47f, 46f })
            sim.Items.Add(new SimItem{Type=SimRace.Mine,Owner=1,Age=1,Life=30,Z=pos,Y=.27f});
        var behindWall=sim.Items[2];
        behindWall.X=5;
        var unarmed=sim.Items[3];
        unarmed.Age=0;
        Warp(sim,k[0],40,0,0);
        Warp(sim,k[1],58,0,0);
        sim.Step(idle);
        Check(sim.Items.Count==3 && sim.Items[0].Ignited && !behindWall.Ignited && !unarmed.Ignited &&
            k[1].Health==100,"Mine ignition timing or cover");
        int first=k[0].Health;
        for(int i=0;i<13;i++)sim.Step(idle);
        Check(sim.Items.Count==2 && k[1].Health<100 && k[0].Health==first,
            "Chained mine bypassed hit protection or failed to spread");
    }
}
