using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    const int Board = 32 << 5;

    static SimRace ParkedGrid(out int[] keys)
    {
        var race = new SimRace(Runway(),new[] { 6,7,8,9,0,1 },setups:new[] { 1,2,0,0,0,0 });
        keys = Enumerable.Repeat(2,6).ToArray();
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
        Warp(solo,driver,16,0,0);
        Step(solo,Paint | 1,5);
        Check(driver.Gun == SimRace.SMG && solo.Rounds.Count == 1 && driver.Running,"Running pickup");
        float earned = driver.Distance;
        Step(solo,Board | 2);
        Check(!driver.Running && driver.Gun == SimRace.SMG && Math.Abs(driver.Distance-earned)<.01f,
            "Recalling a distant kart changed progress or lost the marker");

        foreach (int gun in new[] { 1,2,3,4,12,13,14,15,16,17 })
        {
            var race = Trial(Runway());
            var p = race.GunPickups.First(item => item.Gun == gun);
            Warp(race,race.Karts[0],p.Distance,p.Lane,0);
            Step(race,Paint | 2);
            int count = gun == SimRace.Shotgun ? 3 : 1;
            Check(race.Karts[0].Gun == gun && race.Rounds.Count == count &&
                race.Rounds.All(b => b.Gun == gun && b.Seat == 0) &&
                SimRace.GunName(gun) != SimRace.GunName(0),"Incorrect marker " + gun);
            if (gun == SimRace.Shotgun)
                Check(race.Rounds.Select(b => b.VX).Distinct().Count() == 3,"Missing paint spread");
            if (gun == SimRace.Carbine)
            {
                int first = race.Tick;
                Step(race,2,7);
                Check(race.Rounds.Select(b=>b.Fired).SequenceEqual(new[] { first,first+3,first+6 }),
                    "One tap should launch a three-ball burst");
            }
        }
        PaintEffects();
        PaintTimeout(false);
        PaintTimeout(true);
        KartChanges();
        BoardingLimits();
        Console.WriteLine("Paint pickups, bursts, splashes, HP, repairs, boarding and recovery passed.");
    }

    static void PaintEffects()
    {
        foreach (int gun in new[] { SimRace.Lever,SimRace.Plasma,SimRace.RPG })
        {
            var race = ParkedGrid(out var keys);
            var owner = race.Karts[0];
            owner.Gun = gun;
            Warp(race,owner,35,0,0);
            Warp(race,race.Karts[1],55,0,0);
            Warp(race,race.Karts[2],gun == SimRace.Lever ? 59 : 55,gun == SimRace.Lever ? 0 : 2.5f,0);
            keys[0] |= Paint;
            race.Step(keys);
            keys[0] = 2;
            owner.Gun = 0; // Paint already travelling keeps its original behavior.
            for (int i=0; i<25; i++) race.Step(keys);
            Check(owner.PaintTags == 2 && race.Karts[2].KartHP < 100 && owner.DriverHP == 100,
                "Two-target paint effect " + gun);
            if (gun != SimRace.RPG)
                Check(race.Karts[1].KartHP < race.Karts[2].KartHP,"Secondary tag too strong");
        }
    }

    static void PaintTimeout(bool walking)
    {
        var race = ParkedGrid(out var keys);
        var owner = race.Karts[0];
        var target = race.Karts[1];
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
        float d = target.Distance;
        keys[0] = 2;
        keys[1] = 1 | Paint | Board | (128 << 5);
        for (int i=0; i<70; i++) race.Step(keys);
        Check(target.Distance == d && target.Running == walking && target.Hit > race.Time,
            "Moved, boarded or reset through a timeout");
        keys[1] = 1;
        for (int i=0; i<25; i++) race.Step(keys);
        Check(target.Hit == 0 && target.Shield > race.Time && target.Distance > d &&
            target.KartHP == 100 && (!walking || target.DriverHP == 100),"Did not resume after repair");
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
            keys[1] = parked ? 0 : 2;
            keys[0] = 8;
            for (int i=0; i<27; i++) race.Step(keys);
            Check(a.Lane > 1 && a.ParkedLane == -4,"On-foot strafe moved a kart");
            keys[0] = Board | 2;
            race.Step(keys);
            Check(!a.Running && b.Running && a.KartId == 1 && b.KartId == 0 && a.Vehicle == 7 &&
                a.Setup.Tires == 2 && b.Setup.Tires == 1 && a.BaseSpeed == a.Setup.TopSpeed(7) &&
                a.DriverHP == 63 && a.Gun == SimRace.SMG && a.KartHP == 47 && b.KartHP == 100 &&
                a.Id == 6 && b.Id == 7 && b.Coins == 4 && b.ParkedDistance == 80 &&
                Math.Abs(a.Distance-80)<.01f && Math.Abs(b.Distance-82)<.2f,
                "Vehicle transfer stole driver progress, HP or tuning");
            keys[0] = 2;
            keys[1] = -1;
            for (int i=0; i<150; i++) race.Step(keys);
            Check(!b.Running && b.Distance > 85 && race.Karts.Select(k => k.KartId).Distinct().Count() == 6,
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
        Check(driver.Running && solo.Complete && driver.Finished >= 0,"On-foot finish");
    }

    static void BoardingLimits()
    {
        // The grid and final straight share the same physical coordinates.
        // A driver still on the grid must never board a kart a lap ahead.
        var race = ParkedGrid(out var keys);
        var first = race.Karts[0];
        var second = race.Karts[1];
        for (int i=2; i<6; i++) Warp(race,race.Karts[i],i*50,0,0);
        Warp(race,first,-5,-5,0);
        Warp(race,second,race.Length-5,0,0);
        keys[0] = Board;
        race.Step(keys);
        keys[0] = 8;
        for (int i=0; i<21; i++) race.Step(keys);
        keys[0] = Board | 2;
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
