using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    const int Board = 32 << 5;

    static SimRace ParkedGrid(out int[] keys, int seed = 42)
    {
        var race = new SimRace(Runway(),Everyone,seed,setups:new[] { 1,2,0,0,0,0 });
        keys = Hold(3);
        for (int i = 0; i < 180; i++) race.Step(keys);
        return race;
    }

    static void PaintPartyTests()
    {
        Check(SimRace.BoardBit == Board,"Board input changed");
        var solo = Trial(Runway());
        var driver = solo.Karts[0];
        Step(solo,Paint | 2,100);
        Check(driver.Gun == 0 && driver.LastPulseTick < 0 && solo.Rounds.Count == 0,"Paint before pickup");
        Step(solo,Board);
        Step(solo,Paint,10);
        Check(driver.Running && solo.Rounds.Count == 0,"Free paint on foot");
        var stand = solo.GunPickups.First();
        Warp(solo,driver,stand.Distance,0,0);
        Step(solo,8,116);
        Step(solo,Paint);
        Check(driver.Gun == SimRace.SMG && solo.Rounds.Count == 1 && driver.Running,"Running pickup");
        float earned = driver.Distance;
        Step(solo,Board | 2);
        Check(!driver.Running && driver.Gun == SimRace.SMG && Math.Abs(driver.Distance-earned)<.01f,
            "Recalling a distant kart changed progress or lost the marker");

        Step(solo,Paint | 2,60);
        Check(solo.Rounds.Count == 0,"Paint fired after boarding");
        Check(solo.GunPickups.Concat(solo.PrizeBoxes).All(p=>Math.Abs(p.Lane)>SimRace.Pavement+3),
            "A pickup within reach of pavement");
        foreach (int gun in new[] { 1,2,3,4,12,13,14,15,16,17 })
        {
            var race = Trial(Runway());
            var p = race.GunPickups.First(item => item.Gun == gun);
            Warp(race,race.Karts[0],p.Distance,p.Lane,0);
            Step(race,Paint | 2);
            Check(race.Karts[0].Gun == 0 && race.Rounds.Count==0,"Drive-through blaster");
            Step(race,Board);
            Warp(race,race.Karts[0],p.Distance,p.Lane,0);
            Step(race,Paint);
            int count = gun == SimRace.Shotgun ? 3 : 1;
            Check(race.Karts[0].Gun == gun && race.Rounds.Count == count &&
                race.Rounds.All(b => b.Gun == gun && b.Seat == 0) &&
                SimRace.GunName(gun) != SimRace.GunName(0),"Incorrect marker " + gun);
            if (gun == SimRace.Shotgun)
                Check(race.Rounds.Select(b => b.VX).Distinct().Count() == 3,"Missing paint spread");
            if (gun == SimRace.Carbine)
            {
                int first = race.Tick;
                Step(race,3,7);
                Check(race.Rounds.Select(b=>b.Fired).SequenceEqual(new[] { first,first+3,first+6 }),
                    "One tap should launch a three-ball burst");
            }
        }
        PaintEffects();
        CoatTests();
        AimTests();
        HeldAimPackets();
        PaintAccuracy();
        PaintLaunch(false);
        PaintLaunch(true);
        CpuLaunch();
        KartChanges();
        BoardingLimits();
        GuardReturn();
        ItemContacts();
        StandLocations();
        Console.WriteLine("Off-road blasters, manual aim, paint, ejections, return runs and swaps passed.");
    }

    static void GuardReturn()
    {
        var race=ParkedGrid(out var keys);
        var target=race.Karts[0];
        var visitor=race.Karts[1];
        Warp(race,target,110,0,0);
        target.DriverHP=0;
        race.Step(keys);
        keys[0]=0;
        while(target.Flying && race.Tick<340)race.Step(keys);
        Check(!target.Flying && target.MustReturn && !race.AtKart(target),"Invalid return fixture");
        // Neither a stale spare-delivery timer nor a different runner can
        // move the parked chassis, including after landing protection expires.
        target.ReturnTick=race.Tick+1;
        for(int i=0;i<100;i++)race.Step(keys);
        Warp(race,visitor,110,0,0);
        keys[1]=Board;
        race.Step(keys);
        keys[0]=Board;
        race.Step(keys);
        Check(target.Running && target.KartId==0 && target.MustReturn && visitor.KartId==1,
            "Spare or parked swap bypassed return");
        visitor.X=target.X; visitor.Z=target.Z; visitor.Y=target.Y;
        keys[1]=2;
        keys[0]=Board | (128<<5);
        race.Step(keys);
        Check(target.MustReturn && target.KartId==0 && !race.AtKart(target),"Recall or occupied swap bypassed return");
        // A wall can deflect a driver back toward their own parked chassis.
        // A nearby landing alone is not a return on foot.
        target.X=target.ParkedPose.X+1;
        target.Z=target.ParkedPose.Z;
        keys[0]=Board;
        race.Step(keys);
        Check(target.MustReturn && target.Running,"Short landing skipped the run back");
        keys[0]=1;
        for(int i=0;i<15;i++)race.Step(keys);
        keys[0]=Board;
        race.Step(keys);
        Check(!target.Running && !target.MustReturn,"Short landing prevented re-entry");
    }

    static void ItemContacts()
    {
        var race=ParkedGrid(out var keys);
        var owner=race.Karts[0];
        var rival=race.Karts[1];
        Warp(race,owner,90,0,0);
        Warp(race,rival,107,0,0);
        owner.StorePrize(0,0,0,0,false);
        owner.StorePrize(9,3,0,0,true);
        rival.Coins=4;
        keys[0]=Paint | 2;
        for(int i=0;i<25;i++)race.Step(keys);
        Check(rival.Hit>race.Time && rival.Coins==1 && rival.DriverHP==100 && rival.KartHP==100 &&
            rival.Yaw!=rival.Heading && !rival.Running,"Puzzle cube spin or HP");
        Check(owner.Item==9 && owner.Peppers==3 && owner.ReserveItem<0,"Held action used two items");
        keys[0]=SimRace.DiscardBit | 2;
        race.Step(keys);
        Check(owner.Item<0 && owner.UsedItem==0 && owner.Boost==0,"Discard fired a prize");
        owner.StorePrize(5,0,0,0,false);
        keys[0]=Paint | 2;
        race.Step(keys);
        Check(owner.Shield>race.Time && owner.Boost>race.Time,"Lucky shoe lost its shield");
    }

    static void StandLocations()
    {
        int count=0;
        for(int id=0;id<SimRace.CourseCount;id++)
        {
            var track=Track(id);
            foreach(var layout in new[] { null,SimRace.DefaultPartyLayout,Enumerable.Repeat(SimStation.Pop,6).ToArray() })
                count+=WalkToStands(new SimRace(track,new[]{6},trial:true,partyLayout:layout));
        }
        Console.WriteLine($"Walked to {count} off-road stands across all courses in three layouts.");
    }

    static int WalkToStands(SimRace race)
    {
        var track=race.Track;
        int id=track.Id,count=0;
        foreach(var station in race.Stations)
            if(station.Type==SimStation.Pop)
                Check(race.GunPickups.Any(p=>p.Distance<station.D),"Missing approach stand "+id);
        Step(race,3,180);
        var runner=race.Karts[0];
        foreach(var stand in race.GunPickups)
        {
            void ClearRoad(SimPoint[] path,float width)
            {
                for(int n=1;n<path.Length;n++)
                {
                    var a=path[n-1]; var b=path[n];
                    float x=stand.At.X-a.X,z=stand.At.Z-a.Z,dx=b.X-a.X,dz=b.Z-a.Z;
                    float u=Math.Clamp((x*dx+z*dz)/Math.Max(.0001f,dx*dx+dz*dz),0,1);
                    x-=dx*u; z-=dz*u;
                    Check(x*x+z*z>width*width,"Stand overlaps pavement "+id+"/"+stand.Distance);
                }
            }
            // A bridge has no grass. Its stands are up on the kerb.
            ClearRoad(track.Path,stand.Cut<0 && Math.Abs(stand.Lane)<14 ? 11.9f : 15.4f);
            foreach(var cut in track.Cuts)ClearRoad(cut.Path,5.9f);
            Check(race.DryLand(stand.At.X,stand.At.Z) && !race.SolidAt(stand.At.X,stand.At.Y,stand.At.Z,1),
                "Stand in water or scenery "+id);
            runner.Gun=0;
            runner.Running=true;
            runner.Exploring=false;
            Warp(race,runner,stand.Distance,0,0,stand.Cut);
            int strafe=(stand.Lane<0?4:8)|SimRace.PackAim(0,0);
            for(int n=0;n<124 && runner.Gun==0;n++)Step(race,strafe);
            Check(runner.Gun==stand.Gun,$"Stand unreachable {id}/{stand.Distance} lane {stand.Lane} at {runner.Lane}");
            count++;
        }
        return count;
    }

    static void PaintEffects()
    {
        foreach (int gun in new[] { SimRace.Lever,SimRace.Plasma,SimRace.RPG })
        {
            var race = ParkedGrid(out var keys);
            var owner = race.Karts[0];
            owner.Running = true;
            owner.Gun = gun;
            Warp(race,owner,35,0,0);
            Warp(race,race.Karts[1],55,0,0);
            Warp(race,race.Karts[2],gun == SimRace.Lever ? 59 : 55,gun == SimRace.Lever ? 0 : 2.5f,0);
            keys[0] |= Paint;
            race.Step(keys);
            keys[0] = 3;
            owner.Gun = 0; // Paint already travelling keeps its original behavior.
            for (int i=0; i<25; i++) race.Step(keys);
            Check(owner.PaintTags == 2 && race.Karts[2].KartHP < 100 && owner.DriverHP == 100,
                "Two-target paint effect " + gun);
            if (gun != SimRace.RPG)
                Check(race.Karts[1].KartHP < race.Karts[2].KartHP,"Secondary tag too strong");
        }
    }

    static void AimTests()
    {
        var race = ParkedGrid(out var keys);
        var k = race.Karts[0];
        Warp(race,k,120,0,0);
        k.Gun = SimRace.Carbine;
        keys[0] = Board;
        race.Step(keys);
        int right = SimRace.PackAim(1,0);
        int centered = SimRace.PackAim(0,0);
        Check(SimRace.PackAim(1,1) == 0x7f000000 && (right & 0xffffff)==0 &&
            centered>0 && (centered & (1<<14))==0,"Aim collides with steering, actions or CPU sign");
        var frames = new SimInputBuffer();
        for (int i=0; i<25; i++)
        {
            Check(frames.Add(i,new[] { right | 4 | SimRace.PackSteering(255,true) | (1<<23),3,3,3,3,3 }),"Aim buffer");
            race.Step(frames.Take());
        }
        float yaw = k.Heading;
        Check(yaw>1.5f && k.X<1 && k.Z>121 && k.ManualAim && !k.MouseAim,"Right stick and left strafe not independent");
        keys[0] = centered | Paint | 2;
        race.Step(keys);
        Check(k.Heading==yaw && race.Rounds.Count==1 && race.Rounds[0].VX>480 &&
            Math.Abs(race.Rounds[0].VZ)<10,"Manual aim snapped to the road");
        keys[0]=Board | Paint;
        race.Step(keys);
        int last=k.LastPulseTick;
        keys[0]=Paint | right;
        for(int i=0;i<20;i++)race.Step(keys);
        Check(!k.Running && k.LastPulseTick==last && k.BurstLeft==0 && !k.ManualAim,"Burst continued in a car");
        keys[0]=Board;
        race.Step(keys);
        keys[0]=SimRace.PackAim(0,1);
        for(int i=0;i<16;i++)race.Step(keys);
        keys[0]|=Paint;
        race.Step(keys);
        Check(k.AimPitch>.45f && race.Rounds.Last().VY>200,"Manual vertical aim ignored");
    }

    static void HeldAimPackets()
    {
        Check(SimRace.PackSteering(255,false) == (255<<15),"Kart lost steering precision");
        // ServiceKart and the room relay strip different action bits when
        // repeating held input. Replay one mouse and one pad in the same grid.
        foreach (int edges in new[] {255<<5,1023<<5})
        foreach (int pressure in new[] {127,255})
        {
            var race = ParkedGrid(out var keys);
            var frames = new SimInputBuffer();
            int aim = SimRace.PackAim(.2f,.12f) | SimRace.PackSteering(pressure,true) | 8 | Paint;
            for (int i=0;i<2;i++)
            {
                var k = race.Karts[i];
                k.Running = true;
                k.Gun = SimRace.Rifle;
                Warp(race,k,120,i==0 ? -4 : 4,0);
                keys[i] = i==0 ? aim | SimRace.MouseAimBit : aim;
            }
            for (int tick=0;tick<10;tick++)
            {
                Check(frames.Add(tick,(int[])keys.Clone()),"Missed aim frame");
                for (int i=0;i<2;i++) keys[i] &= ~(edges ^ Paint);
            }
            while (frames.Count>0)
            {
                race.Step(frames.Take());
                var a=race.Karts[0]; var b=race.Karts[1];
                Check(a.MouseAim && !b.MouseAim && b.ManualAim && a.AimPitch==b.AimPitch &&
                    a.AimPitch>0 && a.Heading==b.Heading && Math.Abs(b.X-a.X-8)<.001f,
                    "Held packets changed aim mode, pitch or strafe");
            }
            var mouse=race.Karts[0];
            // Ten ticks of strafing. Full pressure picks up speed on the way.
            float walked=0;
            for (int n=1;n<=10;n++) walked+=(9+(pressure==255 ? 5*n/30f : 0))/60;
            Check(mouse.LastPulseTick==race.Tick && race.Karts[1].LastPulseTick==race.Tick &&
                Math.Abs(mouse.X+4-walked*(pressure>>2)/63)<.01f,"Held paint or analog strafe lost");
        }
    }

    static void PaintAccuracy()
    {
        int stick = SimRace.PackAim(0,0), mouse = stick | SimRace.MouseAimBit;
        Check((mouse & ((1<<23)|(1<<14)|Paint|Board)) == 0, "Mouse input overlaps room or action flags");
        var fine = Trial(Runway());
        var player = fine.Karts[0];
        player.Running = true;
        player.Gun = SimRace.Rifle;
        Step(fine,SimRace.PackAim(0,.12f) | SimRace.MouseAimBit);
        Check(player.MouseAim && player.AimPitch > 0 && player.AimPitch < .004f,"Fine vertical input lost");
        Step(fine,SimRace.PackAim(0,-.12f) | SimRace.MouseAimBit);
        Check(Math.Abs(player.AimPitch) < .00001f,"Uneven up/down aim");

        // Compare the sight before firing with actual first contact. Check
        // nearby cover, a distant arc, a crossing kart and a strafing runner.
        foreach (string scene in new[] {"wall","mouse","stick","arc","kart","runner"})
        {
            var race = ParkedGrid(out var keys);
            var k = race.Karts[0];
            var rival = race.Karts[1];
            k.Running = true;
            k.Gun = scene=="arc" ? SimRace.RPG : SimRace.Rifle;
            Warp(race,k,120,0,0);
            bool crossing = scene=="kart" || scene=="runner";
            bool direct = scene=="mouse" || scene=="wall";
            Warp(race,rival,scene=="arc" ? 230 : 190,scene=="mouse" || scene=="stick" ? 4 : 0,0);
            if (scene=="wall") race.AddSolid(0,126,2,.1f,0,-1,6);
            if (scene=="runner")
            {
                rival.Running = true;
                keys[1] = stick | 8;
            }
            if (scene=="kart")
            {
                rival.SteeringAssist = false;
                rival.Heading = rival.Motion = (float)Math.PI/2;
                rival.Speed = 32;
                keys[1] = 0;
            }
            keys[0] = direct ? mouse : stick;
            race.Step(keys);
            Check(k.PaintLocked == !direct && k.LockSeat == (direct ? -1 : 1),"Wrong initial paint lock "+scene);
            var before = k.PaintSight;
            keys[0] |= Paint;
            race.Step(keys);
            var aim = k.PaintSight;
            var ball = race.Rounds[0];
            if (direct) Check(k.Heading==0 && ball.VX==0 && !k.PaintLocked,"Mouse snapped to rival "+scene);
            if (crossing) Check(aim.X>rival.X+1 && ball.VX>0,"No crossing lead "+scene);
            if (scene=="arc") Check(ball.VY>5,"No compensation for paint drop");
            if (!crossing) Check(Math.Abs(before.Z-aim.Z)<.01f,"Sight moved on release "+scene);
            keys[0] &= ~Paint;
            for (int i=0;i<110 && race.Rounds[0].Ended==0;i++) race.Step(keys);
            ball = race.Rounds[0];
            float error = Math.Abs(ball.At.X-aim.X)+Math.Abs(ball.At.Y-aim.Y)+Math.Abs(ball.At.Z-aim.Z);
            Check(ball.Ended>0 && ball.Hit==!direct && error < (crossing ? .25f : .01f),
                $"Sight vs impact {scene}: error {error}, target {ball.Target}");
            if (scene=="wall") Check(ball.Contact && aim.Z<126,"Sight went through cover");
            if (scene=="stick")
            {
                keys[0] = SimRace.PackAim(-1,0);
                race.Step(keys);
                Check(k.LockSeat<0 && k.FreeAimUntil>race.Tick,"Deliberate turn kept stick lock");
                keys[0] = stick;
                for (int i=0;i<7;i++) race.Step(keys);
                Check(k.LockSeat<0,"Stick snapped back during free aim");
                race.Step(keys);
                Check(k.LockSeat==1,"Resting stick failed to reacquire");
                keys[0] = mouse;
                race.Step(keys);
                Check(k.MouseAim && k.LockSeat<0,"Switching to mouse kept stick lock");
            }
        }
        Console.WriteLine("Mouse ray, stick assist, moving paint leads, drop and sight contacts passed.");
    }

    static void PaintLaunch(bool walking)
    {
        var race = ParkedGrid(out var keys);
        var owner = race.Karts[0];
        var target = race.Karts[1];
        owner.Running = true;
        owner.Gun = SimRace.SMG;
        Warp(race,owner,40,0,0);
        Warp(race,target,60,0,0);
        if (walking)
        {
            keys[1] = Board;
            race.Step(keys);
            keys[1] = 0;
        }
        keys[0] = Paint | 2;
        for (int i=0; i<120 && target.Hit == 0; i++) race.Step(keys);
        Check(target.Hit > race.Time && target.Speed == 0 && (walking ?
            target.DriverHP == 0 && target.KartHP == 100 : target.KartHP == 0 && target.DriverHP > 0),
            "Wrong paint timeout or parked kart lost HP");
        // The shots push someone on foot. The kart is what must not move.
        float d = target.ParkedDistance;
        keys[0] = 3;
        keys[1] = 1 | Paint | Board | (128 << 5);
        float peak=0;
        for (int i=0; i<120; i++)
        {
            race.Step(keys);
            peak=Math.Max(peak,target.Height);
            Check(target.Running && target.MustReturn && target.ParkedDistance==d,"Reset bypassed the return");
        }
        Check(!target.Flying && !race.AtKart(target) && target.Bounces>0 && peak>3 &&
            target.KartHP==100 && target.DriverHP>0 && target.Height==0 && target.Air==0,
            "Missing flight, bounce, landing or repair");
        keys[1]=Board;
        race.Step(keys);
        Check(target.Running,"Board called a distant kart");
        keys[1]=1;
        for(int i=0;i<480 && !race.AtKart(target);i++)race.Step(keys);
        Check(race.AtKart(target),"Crawling back did not reach the kart");
        keys[1]=Board | 2;
        race.Step(keys);
        Check(!target.Running && !target.MustReturn && Math.Abs(target.Distance-d)<.5f,
            $"Could not remount parked kart at earned station {d}: running {target.Running}, at {target.Distance}, {target.Message}");
    }

    static void CpuLaunch()
    {
        foreach(bool hull in new[]{false,true})
        {
            var race=ParkedGrid(out var keys);
            var target=race.Karts[1];
            Warp(race,target,100,0,42);
            if(hull)target.KartHP=0; else target.DriverHP=0;
            keys[1]=-1;
            race.Step(keys);
            Check(target.Running && target.Flying,"Zero HP did not eject seated CPU");
            bool ran=false;
            for(int i=0;i<200;i++)
            {
                race.Step(keys);
                if(target.Running && !target.Flying && target.Speed>0)ran=true;
            }
            Check(ran && !target.Running && target.Distance>100 && target.DriverHP==100 && target.KartHP==100,
                "CPU failed to land, run and resume");
        }
    }

    static void KartChanges()
    {
        foreach (bool parked in new[] { false,true })
        {
            var race = ParkedGrid(out var keys);
            var a = race.Karts[0];
            var b = race.Karts[1];
            Check(race.Karts.All(k => k.DriverHP == 100 && k.KartHP == 100 && k.Seat == k.KartId &&
                !k.Running && k.Gun == 0),"Incorrect starting grid");
            Warp(race,a,80,-4,0);
            Warp(race,b,82,2,0);
            a.Gun = SimRace.SMG;
            a.DriverHP = 63;
            b.KartHP = 47;
            b.Coins = 4;
            keys[0] = Board;
            if (parked) keys[1] = Board;
            race.Step(keys);
            Check(a.Running && a.ParkedDistance == 80 && a.ParkedLane == -4,"Wrong parking spot");
            keys[1] = parked ? 0 : 3;
            keys[0] = 8;
            for (int i=0; i<27; i++) race.Step(keys);
            Check(a.Lane > 1 && a.ParkedLane == -4,"On-foot strafe moved a kart");
            keys[0] = Board | 3;
            race.Step(keys);
            Check(!a.Running && b.Running && a.KartId == 1 && b.KartId == 0 && a.Vehicle == 7 &&
                a.Setup.Tires == 2 && b.Setup.Tires == 1 && a.BaseSpeed == a.Setup.TopSpeed(7) &&
                a.DriverHP == 63 && a.Gun == SimRace.SMG && a.KartHP == 47 && b.KartHP == 100 &&
                a.Id == 6 && b.Id == 7 && b.Coins == 4 && b.ParkedDistance == 80 &&
                Math.Abs(a.Distance-80)<.01f && Math.Abs(b.Distance-82)<.2f,
                "Vehicle transfer stole driver progress, HP or tuning");
            keys[0] = 3;
            keys[1] = -1;
            for (int i=0; i<150; i++) race.Step(keys);
            Check(!b.Running && b.Distance > 85 && race.Karts.Select(k => k.KartId).Distinct().Count() == SimRace.GridSize,
                "Displaced CPU failed to recover or duplicated a chassis");
        }

        var solo = Trial(Runway());
        var driver = solo.Karts[0];
        Step(solo,Board);
        Step(solo,1 << 5);
        Check(driver.Air > 0 && driver.Running,"Runner did not hop");
        Step(solo,0,24);
        Check(driver.Air == 0 && driver.Height == 0,"Runner did not land");
        Step(solo,Board | 2);
        Check(!driver.Running && driver.KartId == 0,"Cannot get back in own kart");
        Warp(solo,driver,solo.Length-.4f,0,0);
        Step(solo,Board);
        Step(solo,1,4);
        Check(driver.Running && driver.Lap==2 && driver.Finished<0 && driver.ParkedDistance<0,
            "On-foot lap did not preserve the parked kart behind the stripe");
        for (int lap=2;lap<=SimRace.Laps;lap++)
        {
            Warp(solo,driver,solo.Length-.4f,0,0);
            Step(solo,1,4);
        }
        Check(driver.Running && driver.Finished >= 0,"On-foot finish");
    }

    static void BoardingLimits()
    {
        // The grid and final straight share the same physical coordinates.
        // A driver still on the grid must never board a kart a lap ahead.
        var race = ParkedGrid(out var keys);
        var first = race.Karts[0];
        var second = race.Karts[1];
        for (int i=2; i<race.Karts.Length; i++) Warp(race,race.Karts[i],i*50,0,0);
        Warp(race,first,-5,-5,0);
        Warp(race,second,race.Length-5,0,0);
        keys[0] = Board;
        race.Step(keys);
        keys[0] = 8;
        for (int i=0; i<21; i++) race.Step(keys);
        keys[0] = Board | 3;
        race.Step(keys);
        Check(first.KartId == 0 && first.Distance < 0 && second.KartId == 1 && !second.Running,
            "Grabbed a kart across the lap boundary");

        // Both runners reach the same occupied kart on the same frame.
        race = ParkedGrid(out keys);
        Warp(race,race.Karts[0],70,-5,0);
        Warp(race,race.Karts[1],70,5,0);
        Warp(race,race.Karts[2],70,0,0);
        keys[0] = keys[1] = Board;
        race.Step(keys);
        keys[0] = 8; keys[1] = 4;
        for (int i=0; i<20; i++) race.Step(keys);
        keys[0] = keys[1] = Board | 2;
        race.Step(keys);
        Check(race.Karts[0].KartId == 2 && race.Karts[1].KartId == 1 &&
            race.Karts[2].KartId == 0 && race.Karts[2].Running,
            "Simultaneous requests claimed the same chassis twice");
    }
}
