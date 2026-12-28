using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    static void BattleVehicleTests(int map,int[] roster)
    {
        // Use the shipped sky courses. Their original terrain must never
        // block a sight line or a kart pad in the arena.
        var battle=new SimRace(Track(new[]{1,0,18,20}[map]),roster,mode:MatchMode.Battle,arena:map);
        var keys=new int[roster.Length];
        var cars=battle.Karts;
        var arena=battle.Arena;
        const int fire=64<<5;
        Check(cars.All(k=>k.Running) && cars.Count(battle.ParkedInBattle)==8,"Eight neutral vehicles");
        for(int i=0;i<4;i++)
        {
            int pad=arena.KartPad(i);
            Check(!arena.Wall(pad) && arena.NextCell(SimArena.Center,pad)!=0,"Accessible kart pad");
            keys[i]=1;
        }
        for(int t=0;t<260;t++)battle.Step(keys);
        Check(cars.Take(4).All(k=>battle.NearbyBattleKart(k)==k),"Walk up to each kart in "+arena.Name);
        Array.Clear(keys,0,keys.Length);
        var a=cars[0]; var b=cars[5];
        var home=a.ParkedPose;
        keys[0]=SimRace.DiscardBit;
        battle.Step(keys);
        Check(a.Running && a.Gun==SimRace.Shotgun,"Still switch weapons beside kart");
        b.X=a.X+.1f; b.Y=a.Y; b.Z=a.Z;
        keys[5]=keys[0]=SimRace.BoardBit;
        battle.Step(keys);
        Check(!a.Running && b.Running && cars.Count(battle.ParkedInBattle)==7,"Contested kart has one driver");
        keys[5]=0;
        keys[0]=fire;
        battle.Step(keys);
        Check(a.Gun==SimRace.Shotgun && battle.Rounds.Any(o=>o.Seat==0 && o.Gun==a.Gun),"Fire from the kart");
        a.KartHP=51;
        a.KartScratch=.5f;
        keys[0]=SimRace.BoardBit;
        battle.Step(keys);
        Check(a.Running && battle.ParkedInBattle(a),"Dismount");
        keys[0]=0; keys[5]=SimRace.BoardBit;
        battle.Step(keys);
        Check(!b.Running && b.KartId==0 && b.KartHP==51 && b.KartScratch==.5f && a.KartId==5,
            "Damage follows the chassis");
        Check(cars.Select(k=>k.KartId).Distinct().Count()==roster.Length,"Distinct bodies");
        keys[5]=1;
        for(int t=0;t<10;t++)battle.Step(keys);
        Check(b.GroundSpeed>5 && b.Z>home.Z,"Drive forward");
        var ball=new SimRound{Seat=1,Gun=SimRace.Cannon};
        b.KartHP=1;
        Check(battle.Tag(ref ball,b,1,default) && cars[1].Score==1 && b.Respawn!=0,"Destroyed kart counts once");
        Check(!battle.Tag(ref ball,b,1,default) && !battle.ParkedInBattle(b),"Destroyed kart is absent");
        keys[5]=0;
        for(int t=0;t<299;t++)battle.Step(keys);
        Check(b.Running && b.DriverHP==100 && !battle.ParkedInBattle(b),"Driver respawns before kart");
        battle.Step(keys);
        Check(battle.ParkedInBattle(b) && b.KartHP==100 && b.ParkedPose.Z==home.Z,"Kart returns to pad");
        if (map!=1) return;
        b.X=home.X; b.Y=home.Y; b.Z=home.Z-2.6f;
        a.X=home.X+.55f; a.Z=home.Z+7; a.Y=arena.Floor(a.X,a.Z);
        keys[5]=SimRace.BoardBit;
        battle.Step(keys);
        keys[5]=1;
        for(int t=0;t<60 && !a.Flying;t++)battle.Step(keys);
        Check(a.Flying && a.ThrowZ>0 && a.ThrowX>0,"Battle vehicle launches runner away from impact");
        keys[5]=0;
        for(int t=0;t<150;t++)battle.Step(keys);
        Check(a.Running && !a.Flying && a.Bounces>0 && b.Score==0,"Battle tumble recovers without KO");
    }

    static void CrewBattleTests(int[] roster)
    {
        var race=new SimRace(Track(0),roster,mode:MatchMode.TeamBattle,arena:1);
        var keys=new int[roster.Length];
        var car=race.Karts[0]; var gun=race.Karts[1]; var enemy=race.Karts[4];
        keys[0]=SimRace.BoardBit;
        race.Step(keys);
        Check(car.Ride==BattleRide.Tank && gun.Gun==SimRace.Cannon,"Driver chooses a tank");
        keys[0]=0;
        for(int t=0;t<178;t++)race.Step(keys);
        keys[0]=1|(64<<5);
        keys[1]=64<<5;
        race.Step(keys);
        Check(race.Rounds.Any(b=>b.Seat==1 && b.VZ<0) && !race.Rounds.Any(b=>b.Seat==0),
            "Only the rear player shoots");
        keys[0]=SimRace.BoardBit;
        keys[1]=8;
        for(int t=0;t<30;t++)race.Step(keys);
        Check(car.Ride==BattleRide.Tank && !race.ChoosingRide(car) && Math.Abs(gun.RearYaw)<2,
            "Driving commits the vehicle, gunner turns independently");
        keys[0]=0;keys[1]=SimRace.BoardBit;
        race.Step(keys);
        Check(Math.Abs(Math.Abs(gun.RearYaw)-Math.PI)<.01,"Face rear");
        var ball=new SimRound{Seat=1,Gun=SimRace.Cannon};
        Check(!race.Tag(ref ball,car,1,default) && !race.Tag(ref ball,race.Karts[5],1,default),"One opposing hitbox per crew");
        enemy.KartHP=1;
        Check(race.Tag(ref ball,enemy,1,default) && gun.Score==1 && car.Score==1 &&
            enemy.Respawn==race.Karts[5].Respawn && enemy.Respawn>0,"Shared KO and downtime");
        keys[1]=0;
        for(int t=0;t<90;t++)race.Step(keys);
        Check(enemy.Respawn==0 && enemy.KartHP==100 && race.Karts[5].KartHP==100 && race.ChoosingRide(enemy),
            "Crew returns on one chassis");
        foreach(var k in race.Karts)Check(k.Place==race.Karts[k.Seat^1].Place,"Paired ranks");
        Check(car.Place==1 && race.Order[0]==0 && race.Order[1]==1,"First crew leads");
        car.Score=gun.Score=9;
        race.Karts[6].DriverHP=1;
        race.Tag(ref ball,race.Karts[6],1,default);
        race.Step(keys);
        Check(race.Complete && car.Score==10 && gun.Score==10,"First pair to ten wins");
    }

    static void SpecialVehicleTests(int map,int[] roster)
    {
        var battle=new SimRace(Track(new[]{1,0,18,20}[map]),roster,mode:MatchMode.Battle,arena:map);
        var keys=new int[roster.Length];
        var cars=battle.Karts;
        for(int t=0;t<180;t++)battle.Step(keys);
        for(int id=4;id<8;id++)
        {
            var k=cars[id];
            var p=k.ParkedPose;
            Check(!battle.Arena.Wall(battle.Arena.KartPad(id)) && battle.ParkedInBattle(k),"Specialty pad");
            k.X=p.X; k.Y=p.Y; k.Z=p.Z;
            keys[id]=SimRace.BoardBit;
            battle.Step(keys);
            keys[id]=0;
            Check(!k.Running && (int)k.Ride==id-3 && k.Gun>0,"Ride "+id+" on map "+map);
        }
        var tank=cars[4]; var apc=cars[5]; var bike=cars[6]; var air=cars[7];
        Check(tank.DriveSpeed<apc.DriveSpeed && apc.DriveSpeed<bike.DriveSpeed &&
            tank.Vulnerability<apc.Vulnerability && apc.Vulnerability<bike.Vulnerability,"Armor trades speed for protection");
        for(int t=0;t<60;t++)battle.Step(keys);
        Check(air.Chopper && air.Y>8 && air.Height>3,"Automatic takeoff");
        keys[7]=SimRace.BoardBit;
        battle.Step(keys);
        keys[7]=0;
        for(int t=0;t<60;t++)battle.Step(keys);
        Check(air.Running && battle.ParkedInBattle(air) && air.Gun==SimRace.SMG,"Land and restore foot marker");
    }

    static void LauncherTests(int[] roster)
    {
        var race=new SimRace(Track(0),roster,mode:MatchMode.TeamBattle,arena:1);
        var keys=new int[roster.Length];
        var driver=race.Karts[0]; var air=race.Karts[2];
        keys[2]=SimRace.BoardBit;
        for(int t=0;t<4;t++)race.Step(keys);
        keys[2]=0;
        for(int t=0;t<240;t++)race.Step(keys);
        Check(air.Chopper && !race.CanDeploy(air),"Only ground players can plant launchers");
        var ground=race.Karts[4];
        ground.X=driver.X+3;ground.Z=driver.Z+10;
        air.X=driver.X;air.Z=driver.Z+20;
        keys[0]=keys[1]=SimRace.DeployBit;
        race.Step(keys);
        Check(driver.AirTarget==2 && !driver.AckAck && !race.LauncherActive(race.Karts[1]),"SAM ignores ground units and rear input");
        int placed=driver.PlacedAt;
        race.Step(keys);
        Check(driver.PlacedAt==placed,"Launcher cooldown");
        keys[0]=keys[1]=0;
        bool guided=false;
        for(int t=0;t<60;t++)
        {
            race.Step(keys);
            if(t==20)air.X+=5;
            guided|=race.Rounds.Any(b=>b.Defence && b.Gun==SimRace.RPG && b.VX>0);
        }
        Check(guided && air.KartHP<100 && ground.KartHP==100,"SAM follows a turn without ground splash");
        air.Z=40;
        while(race.Tick<placed+SimRace.ReloadTicks)race.Step(keys);
        air.Z=driver.Z+19;
        air.KartHP=12;
        keys[0]=SimRace.DeployBit;
        race.Step(keys);
        keys[0]=0;
        bool flak=false;
        for(int t=0;t<62;t++)
        {
            race.Step(keys);
            flak|=race.Rounds.Any(b=>b.Defence && b.Gun==SimRace.Rifle);
        }
        Check(driver.AckAck && flak && driver.Score==1 && race.Karts[1].Score==1 && air.Respawn>0,
            "Ack-ack burst earns one crew point");
        for(int t=0;t<960;t++)race.Step(keys);
        Check(!race.LauncherActive(driver),"Launcher times out");
    }

    static void MatchTests()
    {
        const int fire = 64<<5;
        int[] roster = Enumerable.Range(0,SimRace.GridSize).ToArray();
        for(int i=0;i<4;i++) { BattleVehicleTests(i,roster); SpecialVehicleTests(i,roster); }
        CrewBattleTests(roster);
        LauncherTests(roster);
        var inputs = new int[roster.Length];
        foreach (int type in new[] {0,2,4,7,8,11,12,SimRace.Splash,SimRace.Barrel})
        {
            var race=new SimRace(Runway(),roster);
            Step(race,0,180);
            Warp(race,race.Karts[0],400,0,65);
            race.Karts[0].Item=type;
            Step(race,fire|SimRace.RearThrow);
            Check(race.Items.Count==(type==7?3:1) && race.Items.All(o=>o.VZ<0),"Rear prize "+type);
        }
        var normal=new SimRace(Runway(),roster);
        Step(normal,0,180);
        var car=normal.Karts[0]; var runner=normal.Karts[1];
        Warp(normal,car,300,0,50);
        Warp(normal,runner,302,-1,0);
        runner.Running=true;
        runner.DriverHP=76;
        runner.SteppedOut=normal.Tick;
        normal.RunOver(car,runner);
        Check(!runner.Flying,"Room to step out");
        runner.SteppedOut-=15;
        normal.Step(inputs);
        Check(runner.Flying && runner.ThrowX<0 && runner.ThrowZ>0 && !runner.MustReturn,"Glancing impact");
        for(int t=0;t<150;t++) normal.Step(inputs);
        Check(!runner.Flying && runner.Running && runner.DriverHP==76 && runner.Bounces>0 && runner.Z>304,"Bounce and recover");
        runner.Shield=0;
        Warp(normal,runner,400,0,0);
        Warp(normal,car,402,0,30);
        normal.RunOver(car,runner);
        Check(!runner.Flying,"Departing car");
        car.Shift(true);
        runner.Dodging=true;
        normal.RunOver(car,runner);
        Check(!runner.Flying,"Roll dodges kart");
        runner.Dodging=false;
        normal.RunOver(car,runner);
        Check(runner.Flying && runner.ThrowZ<0,"Reverse impact");

        var teams=new SimRace(Runway(),roster,mode:MatchMode.Teams);
        inputs[0]=1;
        inputs[1]=fire;
        for(int tick=0;tick<260;tick++) teams.Step(inputs);
        var driver=teams.Karts[0]; var gunner=teams.Karts[1];
        Check(driver.Speed>0 && gunner.Distance==driver.Distance && gunner.Place==driver.Place,"Shared kart");
        Check(gunner.Gunner && teams.Rounds.Any(o=>o.Seat==1 && o.VZ<0),"Gunner fire");
        Check(teams.Karts.All(k=>k.Place>=1 && k.Place<=6),"Crew standings");
        var ball=new SimRound{Seat=1,Gun=SimRace.SMG};
        Check(!teams.Tag(ref ball,driver,1,default) && teams.Tag(ref ball,teams.Karts[2],1,default),"Friendly fire");
        driver.Finished=teams.Time;
        teams.Step(inputs);
        Check(driver.Finished==gunner.Finished && driver.Place==1 && gunner.Place==1,"Shared finish");
        var pairs=new SimRace(Track(0),Array.Empty<int>(),mode:MatchMode.Teams);
        while (!pairs.Complete && pairs.Time<330) pairs.Step(null);
        Check(pairs.Complete && pairs.Karts.All(k=>k.Finished>=0 && k.Finished==pairs.Karts[k.Seat^1].Finished),"All crews finished");
        Array.Clear(inputs,0,inputs.Length);
        var battle=new SimRace(Runway(),roster,mode:MatchMode.Battle);
        for(int t=0;t<180;t++) battle.Step(inputs);
        var target=battle.Karts[0];
        target.DriverHP=1;
        Check(battle.Tag(ref ball,target,1,default) && battle.Karts[1].Score==1,"Knockout point");
        Check(!battle.Tag(ref ball,target,1,default),"No double knockout");
        for(int t=0;t<90;t++) battle.Step(inputs);
        Check(target.Running && target.DriverHP==100 && target.Shield>battle.Time,"Shielded respawn");
        // Foundry wall at column 3, row 2. Check movement and the paint ray.
        var wall=battle.Arena;
        int box=2*SimArena.Side+3;
        var ray=new SimPose{X=wall.X(box)-7,Y=6,Z=wall.Z(box)};
        var end=new SimPose{X=wall.X(box)+7,Y=6,Z=wall.Z(box)};
        Check(wall.Wall(box) && !wall.Fits(wall.X(box),ray.Z,6,.55f,ray.X,ray.Z) &&
            battle.ClearFraction(ray,end)<1,"Cover stops paint and players");
        inputs[0]=SimRace.BoardBit;
        battle.Step(inputs);
        Check(target.Running && target.Gun==SimRace.Shotgun,"Cycle marker");
        inputs[0]=0;
        var crown=new SimRace(Runway(),roster,mode:MatchMode.Crown);
        var holder=crown.Karts[0];
        holder.X=holder.Y=holder.Z=0;
        for(int t=0;t<241;t++) crown.Step(inputs);
        Check(crown.Carrier==0 && holder.Score==62,"Crown points");
        crown.Tag(ref ball,holder,1,default);
        crown.Step(inputs);
        Check(crown.Carrier<0 && holder.Score==62,"Crown dropped");
        var thief=crown.Karts[1];
        thief.X=thief.Y=thief.Z=0;
        crown.Step(inputs);
        Check(crown.Carrier==1 && thief.Score==1,"Crown stolen");
        thief.Score=SimRace.CrownTicks-1;
        crown.Step(inputs);
        Check(crown.Complete && thief.Place==1,"Crown victory");
        for(int map=0;map<4;map++)
        foreach(var mode in new[]{MatchMode.Crown,MatchMode.Battle,MatchMode.TeamBattle})
        {
            var race=new SimRace(Track(new[]{1,0,18,20}[map]),Array.Empty<int>(),mode:mode,arena:map);
            var arena=race.Arena;
            for(int cell=0;cell<SimArena.Count;cell++)
            {
                if(arena.Wall(cell))continue;
                Check(arena.NextCell(cell,SimArena.Center)>0,"Unreachable center");
            }
            bool drove=false;
            while(!race.Complete && race.Time<181)
            {
                race.Step(null);
                if(!drove)drove=race.Karts.Any(k=>!k.Running && k.GroundSpeed>5);
            }
            Check(drove,"CPU drives on "+arena.Name);
            var leader=race.Karts[race.Order[0]];
            Console.WriteLine($"{arena.Name} {mode} at {race.Time:F1}s, winner {leader.Id} scored {leader.Score} with {leader.PaintTags} hits");
            Check(race.Complete && leader.Score>0 && race.Karts.All(k=>k.Gunner || k.Chopper || !arena.Wall(arena.Cell(k.X,k.Z))),"Arena finish");
        }
    }
}
