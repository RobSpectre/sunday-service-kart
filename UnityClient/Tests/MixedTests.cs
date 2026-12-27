using System;
using System.Linq;
using System.Threading.Tasks;
using SundayServiceKart;

// Aircraft in the middle of everything else: footwork, tricks, crashes and
// paint. AircraftTests has the flying itself.
static partial class SimulationTests
{
    static readonly int[] TossKinds = { SimRace.Mallet,SimRace.Puddle,SimRace.Barrel,SimRace.Burst,SimRace.Shot,SimRace.Rammed };

    static void Mixed()
    {
        BoardingFromAnyFootwork();
        NoSeatForTheThrown();
        PilotsStayPut();
        ShotDownAndStraightOn();
        PaintFromAbove();
        HullsHold();
        HandsOffReturn();
        Console.WriteLine("Boarding out of a run, slide, roll and leap, bailing out into all of them, paint from above and hands-off returns passed.");
    }

    // Nothing of a run, a trick or a throw is left on somebody in the air.
    static bool Seated(SimKart k) => !k.Flying && !k.Crashing && !k.MustReturn && !k.Rolling && !k.Sliding && !k.Dodging && !k.Sprinting &&
        k.Air == 0 && k.StaggerX == 0 && k.StaggerZ == 0 && !k.ComboLive && Untangled(k);

    // On foot, so many metres short of an aircraft.
    static SimKart Runner(SimRace race, SimAircraft a, float away, int seat = 0)
    {
        var k = race.Karts[seat];
        Warp(race,k,a.Distance,Math.Sign(a.Lane)*8,0);
        race.Step(Keys(race.Humans,seat,Leave));
        Check(k.Running && !k.Aloft,"Did not hop out");
        var road = race.Sample(a.Distance);
        float x = a.Spot.X-road.X, z = a.Spot.Z-road.Z, far = (float)Math.Sqrt(x*x+z*z);
        k.X = a.Spot.X-x/far*away; k.Z = a.Spot.Z-z/far*away; k.Y = a.Spot.Y;
        return k;
    }

    static readonly string[] Ways = { "stand","run","slide","slide feet first","roll","leap","stagger","roll out of a slide" };
    static void BoardingFromAnyFootwork()
    {
        foreach (int id in new[] { 0,3 })
            for (int way = 0; way < Ways.Length; way++)
            {
                var race = Airshow(id);
                var a = race.Aircraft[0];
                var k = Runner(race,a,way == 0 ? 3 : 13);
                // On foot the stick points along the road.
                int go = a.Lane > 0 ? 8 : 4;
                string where = $"a {Ways[way]} on course {id}";
                bool Close(float reach) => (k.X-a.Spot.X)*(k.X-a.Spot.X)+(k.Z-a.Spot.Z)*(k.Z-a.Spot.Z) < reach*reach;
                int i = 0;
                if (way > 0) for (; i < 200 && !Close(way == 3 ? 6.4f : 7); i++) race.Step(new[] { go });
                int press = way == 2 || way == 3 || way == 7 ? SimRace.SlideInput : way == 4 ? SimRace.DodgeInput : way == 5 ? HopTap | HoldJump1 : 0;
                if (press != 0) { race.Step(new[] { go | press }); race.Step(new[] { go }); }
                if (way == 7) { race.Step(new[] { go | SimRace.DodgeInput }); for (i = 0; i < 60 && !k.Rolling; i++) race.Step(new[] { go }); }
                if (way == 6) { k.StaggerX = 6; k.StaggerZ = -6; }
                Check(!k.Aloft && (way == 2 || way == 3 ? k.Sliding : way == 4 || way == 7 ? k.Rolling : way == 5 ? k.Air > 0 : way == 0 || k.GroundSpeed > 5),
                    $"No {Ways[way]} to begin with, {k.GroundSpeed}");
                // A press in mid-leap counts on landing.
                if (way != 3) race.Step(new[] { go | Leave });
                for (i = 0; i < 90 && !k.Piloting; i++)
                {
                    Check(way == 3 || way == 5,"The button did nothing in "+where);
                    race.Step(new[] { go });
                }
                Check(k.Piloting && Seated(k) && a.Pilot == 0,"Could not climb in from "+where);
                for (i = 0; i < 150; i++)
                {
                    race.Step(new[] { GasOn | (i%9 == 0 ? SimRace.SlideInput : 0) });
                    Check(k.Piloting && Seated(k),"Something of "+where+" went along");
                }
                Check(k.Height > 2 && (k.X-a.Spot.X)*(k.X-a.Spot.X)+(k.Z-a.Spot.Z)*(k.Z-a.Spot.Z) > 900,"No take-off after "+where);
                race.Step(new[] { Leave });
                BackInTheKart(race,k,where);
                // And back on foot, where everything still works.
                k.Speed = 0;
                race.Step(new[] { Leave });
                Check(k.Running && !k.Aloft,"Could not get out after "+where);
                race.Step(new[] { GasOn },40);
                race.Step(new[] { GasOn | SimRace.SlideInput });
                Check(k.Sliding,"No slide after "+where);
                race.Step(new[] { GasOn | SimRace.DodgeInput });
                for (i = 0; i < 80 && !k.Rolling; i++) race.Step(new[] { GasOn });
                Check(k.Rolling && !k.Piloting,"No roll after "+where);
            }
    }

    // Someone who was thrown out has to run back, and a kart that is
    // turning over cannot be left, whatever is parked beside it.
    static void NoSeatForTheThrown()
    {
        foreach (int id in new[] { 0,3 })
        {
            var race = Airshow(id);
            var a = race.Aircraft[0];
            var k = race.Karts[0];
            Warp(race,k,a.Distance,a.Lane-Math.Sign(a.Lane)*5,0);
            k.Exploring = true;
            k.DriverHP = 0;
            race.Step(new[] { 0 });
            Check(k.Flying,"Not thrown out");
            int mash = 0;
            for (int i = 0; i < 1500 && k.Running; i++)
            {
                race.Step(new[] { GasOn | (i%7 == 0 ? Leave : i%7 == 2 ? SimRace.SlideInput : i%7 == 4 ? SimRace.DodgeInput : 0) });
                Check(!k.Piloting && !k.Aloft && a.Pilot < 0,"A thrown driver took the "+a.Name);
                mash++;
            }
            Check(!k.Running && k.DriverHP == 100 && mash > 60,"Never got home on "+id);

            foreach (int kind in TossKinds)
            {
                Warp(race,k,a.Distance,Math.Sign(a.Lane)*6,0);
                k.Shield = k.Hit = 0;
                k.Exploring = false;
                Check(race.Topple(k,kind,1,0),"No crash beside the "+a.Name);
                while (k.Crashing)
                {
                    race.Step(new[] { Leave });
                    Check(!k.Crashing || (!k.Running && a.Pilot < 0),"Got out of a tumbling kart");
                }
                race.Step(new[] { 0 },2);
                if (k.Running) race.Step(new[] { 128 << 5 });
                Check(!k.Running,"Not back in the kart");
            }
        }
    }

    // A pilot is out of reach of everything that upsets a kart, and has no
    // hands free for its tricks.
    static void PilotsStayPut()
    {
        foreach (int id in new[] { 12,24 })
            foreach (bool falling in new[] { false,true })
            {
                var race = Airshow(id,2);
                var k = race.Karts[0];
                k.StarPoints = SimRace.StarMeter;
                Pilot(race);
                var a = race.Aircraft[0];
                race.Step(new[] { GasOn,0 },150);
                if (falling) { race.Step(new[] { Leave,0 }); race.Step(new[] { GasOn,0 },20); Check(k.Falling,"No parachute"); }
                int stars = k.StarPoints, health = k.DriverHP, crashes = k.CrashKind;
                float crashed = k.CrashedAt;
                k.Shield = 0;
                Check(!race.CanTopple(k),"Could topple a pilot");
                foreach (int kind in TossKinds) Check(!race.Topple(k,kind,1,1),"Toppled a pilot with "+kind);
                var other = race.Karts[1];
                foreach (int type in new[] { SimRace.Mallet,SimRace.Barrel,SimRace.Puddle,SimRace.Splash })
                {
                    Warp(race,other,k.Distance-4,k.AirLane,30);
                    other.StorePrize(type,1,0,0,false);
                    race.Step(new[] { GasOn | (k.Piloting ? TrickHold | TapLeft : 0),GasOn | Paint });
                    for (int i = 0; i < 12; i++)
                    {
                        race.Step(new[] { GasOn | (i == 5 ? TapNone | TrickMod : 0),GasOn });
                        if (!k.Aloft) break;
                        Check(Seated(k) && k.Move == 0 && k.StarPoints == stars && k.CrashedAt == crashed && k.CrashKind == crashes && k.DriverHP == health,
                            $"{(falling ? "Parachute" : "Pilot")} caught by item {type} on {id}");
                    }
                }
                if (falling) continue;
                // A prize in the pocket stays there, and a trigger that is
                // still held on landing does not use it.
                k.StorePrize(SimRace.Mallet,1,0,0,false);
                a.TakenTick = -1000;
                race.Step(new[] { GasOn | Leave | Fire,0 });
                Check(k.Falling,"No way out");
                while (k.Falling) race.Step(new[] { GasOn | Fire,0 });
                race.Step(new[] { GasOn | Fire,0 },30);
                Check(k.Held(SimRace.Mallet) && !k.Running,"The guns of the "+a.Name+" used up a mallet");
                race.Step(new[] { GasOn,0 },2);
                race.Step(new[] { GasOn | Fire,0 },2);
                Check(!k.Held(SimRace.Mallet),"The mallet got stuck");
            }
    }

    static bool Held(this SimKart k, int type) => k.Item == type;

    // Popped in the middle of a roll or a loop, down the parachute, into the
    // kart, over the next barrel and on with a trick. Nothing sticks.
    static void ShotDownAndStraightOn()
    {
        foreach (int id in new[] { 0,12 })
            for (int move = 0; move < 3; move++)
            {
                var race = Airshow(id,2);
                var k = Pilot(race);
                var a = race.Aircraft[0];
                race.Step(new[] { GasOn,0 },200);
                race.Step(new[] { GasOn | (move == 1 ? TapLeft : move == 2 ? TapNone | TrickMod : 0),0 });
                race.Step(new[] { GasOn,0 },move == 0 ? 1 : 25);
                Check(move != 1 || race.Tick-k.DodgeTick < SimRace.BarrelTicks,"No roll");
                race.HurtAircraft(k,race.Karts[1],new SimPose { X=k.X+1, Y=k.Y+2, Z=k.Z },3,500);
                Check(k.Falling && a.Popped && k.DriverHP == 100 && k.KartHP == 100,"Not shot down");
                BackInTheKart(race,k,"a pop in move "+move);
                Check(!k.ComboLive && Untangled(k),"The pilot landed in a trick");
                race.Step(new[] { GasOn,0 },100);
                k.Shield = 0;
                Check(race.CanTopple(k) && race.Topple(k,SimRace.Barrel,0,1),"Nothing can hit the pilot any more");
                for (int i = 0; i < 140; i++) race.Step(new[] { GasOn,0 });
                Check(!k.Crashing && k.Speed > 5,"Never drove on");
                race.Step(new[] { GasOn | TapNone,0 });
                race.Step(new[] { GasOn,0 },2);
                Check(k.Air > 0,"No hop after a flight");
            }
    }

    // The rules for paint are the same from above. A roll is safe, a slide
    // is safe unless it bursts close by, and computers go easy on everyone.
    static void PaintFromAbove()
    {
        int Splash(int move, float beside, bool cpu, out SimKart hit)
        {
            var race = ParkedGrid(out var keys);
            var k = race.Karts[0];
            for (int i = 1; i < 12; i++) Warp(race,race.Karts[i],700+20*i,0,0);
            Warp(race,k,120,0,0);
            keys[0] = Board; race.Step(keys); keys[0] = GasOn;
            for (int i = 0; i < 50; i++) race.Step(keys);
            keys[0] = GasOn | move; race.Step(keys); keys[0] = GasOn;
            for (int i = 0; i < 4; i++) race.Step(keys);
            k.Shield = 0;
            race.Karts[1].CPU = cpu;
            race.SplashPeople(new SimItem { Type=SimRace.Splash, Owner=1, Dropped=true, X=k.X+beside, Y=k.Y, Z=k.Z },
                new SimPose { X=k.X+beside, Y=k.Y+1, Z=k.Z },5);
            hit = k;
            return 100-k.DriverHP;
        }
        int still = Splash(0,3.4f,false,out _), low = Splash(SimRace.SlideInput,3.4f,false,out var slider),
            under = Splash(SimRace.SlideInput,1,false,out _), rolled = Splash(SimRace.DodgeInput,1,false,out var roller);
        Check(still >= 25 && low == 0 && under >= 25 && rolled == 0,$"A balloon took {still} from a runner, {low} and {under} from a slide, {rolled} from a roll");
        Check(slider.Message == "Slid under!" && roller.Message == "Dodged!","Nobody noticed the dodge");
        {
            // Again and again from a computer, and once too often from a player.
            var race = ParkedGrid(out var keys);
            var k = race.Karts[0];
            Warp(race,k,120,0,0);
            keys[0] = Board; race.Step(keys); keys[0] = 0;
            foreach (bool cpu in new[] { true,false })
                for (int n = 0; n < 6; n++)
                {
                    k.Shield = 0;
                    race.Karts[1].CPU = cpu;
                    race.SplashPeople(new SimItem { Type=SimRace.Splash, Owner=1, Dropped=true, X=k.X+1, Y=k.Y, Z=k.Z },new SimPose { X=k.X+1, Y=k.Y+1, Z=k.Z },5);
                    if (cpu) Check(k.DriverHP >= 25 && !k.Flying,"A computer pilot knocked a walker out");
                }
            Check(k.Flying && k.MustReturn,"Balloons cannot knock anyone out");
        }

        // From the air, a balloon throws karts about by their weight.
        float Toss(int vehicle)
        {
            var race = new SimRace(Runway(),new[] { 3,4 },23,vehicles:new[] { vehicle,3 });
            for (int i = 0; i < 181; i++) race.Step(new[] { 3,3 });
            var k = race.Karts[0];
            Warp(race,k,300,0,40);
            k.Shield = 0;
            race.Items.Add(new SimItem { Type=SimRace.Splash, Owner=1, Dropped=true, X=k.X, Y=k.Y+4, Z=k.Z+12, VY=-20, Life=.2f });
            float top = 0;
            for (int i = 0; i < 90; i++) { race.Step(new[] { GasOn,0 }); top = Math.Max(top,k.Height); }
            Check(k.CrashedAt > 0,"The balloon missed kart "+vehicle);
            return top;
        }
        float light = Toss(4), heavy = Toss(0);
        Check(light > 1.1f*heavy && heavy > .5f,$"Balloons threw the rocket {light:F1} m and the combine {heavy:F1} m");
    }

    // Before the blasters bit harder it took this many hits to pop one.
    static void HullsHold()
    {
        var before = new[] { (SimRace.SMG,20),(SimRace.Rifle,10),(SimRace.RPG,4),(SimRace.Sniper,4),(SimRace.Gatling,20),
            (SimRace.Cannon,5),(SimRace.Carbine,20),(SimRace.Lever,5),(SimRace.Plasma,7) };
        float old = 0, now = 0;
        string line = "";
        foreach (var (gun,hits) in before)
        {
            var race = Airshow(0,2);
            var k = Pilot(race);
            var a = race.Aircraft[0];
            race.Step(new[] { GasOn,0 },80);
            int n = 0;
            while (k.Piloting && n < 60)
            {
                var ball = new SimRound { Seat=1, At=new SimPose { X=k.X, Y=k.Y+1, Z=k.Z-1 }, Gun=gun, Target=-1, Passed=-1 };
                Check(race.Tag(ref ball,k,1,ball.At),"No hit");
                n++;
            }
            Check(n >= 3 && n*2 > hits && n < hits*2,$"{SimRace.GunName(gun)} pops a biplane with {n} hits instead of {hits}");
            old += SimRace.GunCooldown(gun)*hits; now += SimRace.GunCooldown(gun)*n;
            line += $" {SimRace.GunName(gun)} {n}";
        }
        Check(now > .8f*old && now < 1.25f*old,$"Aircraft last {now/old:P0} as long");
        Console.WriteLine($"Hits to pop an aircraft:{line}. In all it lasts {now/old:P0} as long as before.");
    }

    // The youngest hold the gas and nothing else. When someone paints them
    // out of the kart they still run home, climb in and drive on.
    static void HandsOffReturn()
    {
        int trips = 0;
        float longest = 0;
        object gate = new object();
        Parallel.For(0,SimRace.CourseCount,Threads,id =>
        {
            var race = Airshow(id);
            var k = race.Karts[0];
            for (int n = 0; n < 9; n++)
            {
                Warp(race,k,race.Length*(.06f+.1f*n),(n%3-1)*5,n%2 == 0 ? 45 : 12);
                k.Exploring = false;
                k.Shield = k.Hit = 0;
                k.DriverHP = 0;
                race.Step(new[] { GasOn });
                Check(k.Flying,"Still in the kart");
                float from = race.Time;
                while (k.Running && race.Time-from < 20) race.Step(new[] { GasOn });
                Check(!k.Running && k.DriverHP == 100,$"A child never got back on course {id} at {k.Distance:F0} m");
                lock (gate) { trips++; longest = Math.Max(longest,race.Time-from); }
                race.Step(new[] { GasOn },60);
                Check(k.Speed > 5,"The child sat still");
            }
        });
        // Taps help the crawl along and must never keep anybody out of the
        // kart, whichever button it is.
        var free = ParkedGrid(out var keys);
        var player = free.Karts[0];
        Warp(free,player,110,0,20);
        keys[0] = 0;
        player.DriverHP = 0;
        free.Step(keys);
        while (player.Flying) free.Step(keys);
        float down = free.Time;
        for (int i = 0; i < 700 && player.Running; i++) { keys[0] = i%9 == 0 ? GasOn | HopTap : GasOn; free.Step(keys); }
        Check(!player.Running && free.Time-down < 9,$"Tapping kept a player out of the kart for {free.Time-down:F1} s");
        Console.WriteLine($"{trips} children with only the gas ran back to their karts, the slowest in {longest:F1} s.");
    }
}
