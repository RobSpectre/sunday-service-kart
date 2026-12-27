using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    // Hold one pedal from a standstill. Return the settled speed and the
    // seconds needed to pass 60 mph, and check which way the road went by.
    static (float top, float sixty) Flat(int cc, int mask, bool assist, bool turned, int vehicle = 5)
    {
        var race = Trial(Runway(),6,vehicle,cc);
        var k = race.Karts[0];
        k.SteeringAssist = assist;
        foreach (var coin in race.Coins) coin.Lane = -100;
        bool back = turned != (mask == 2);
        Warp(race,k,back ? 700 : 40,0,0);
        if (turned) k.Heading = k.Motion = Turn(k.Heading+(float)Math.PI);
        float from = k.Distance, start = race.Time, sixty = 0;
        for (int i=0;i<600;i++)
        {
            Step(race,mask);
            if (sixty == 0 && k.Speed > 60*SimRace.MpsPerMph) sixty = race.Time-start;
        }
        Check(k.Reverse == (mask == 2) && (k.Distance-from > 200) != back && Math.Abs(k.Distance-from) > 200 &&
            k.OnRoad && k.Lap == 1 && k.Coins == 0, $"Wrong way {cc} {mask} {assist} {turned}: {k.Distance}, {k.Lane}, {k.Reverse}");
        return (k.Speed,sixty);
    }

    // Coins are there to take in either direction of travel.
    static void ReverseCoins()
    {
        var race = Trial(Runway(),6,5,100);
        var k = race.Karts[0];
        foreach (var other in race.Coins) other.Lane = -100;
        var coin = race.Coins[0];
        coin.Lane = 0;
        Warp(race,k,coin.Distance+20,0,0);
        for (int i=0;i<240 && k.Distance > coin.Distance-5;i++) Step(race,2);
        Check(k.Reverse && k.Coins == 1 && k.Lap == 1, $"Coin missed in reverse: {k.Coins}, {k.Distance} past {coin.Distance}");
    }

    static float Turn(float a) => (float)Math.Atan2(Math.Sin(a),Math.Cos(a));

    static void ReverseTests()
    {
        ReverseCoins();
        foreach (int cc in new[] {50,100,200})
        foreach (bool assist in new[] {true,false})
        {
            var ahead = Flat(cc,1,assist,false);
            foreach (var other in new[] {Flat(cc,2,assist,false),Flat(cc,1,assist,true),Flat(cc,2,assist,true)})
                Check(Math.Abs(other.top-ahead.top)<.01f && Math.Abs(other.sixty-ahead.sixty)<.02f,
                    $"{cc}cc direction changed the pace: {ahead} against {other}");
        }

        // Rolling forward, the brake stops the kart before it backs up. Gas
        // does the same the other way. Both together always hold it still.
        // The Outback has an average launch.
        var race = Trial(Runway(),6,1);
        var k = race.Karts[0];
        Warp(race,k,300,0,30);
        Step(race,2,20);
        Check(!k.Reverse && k.Braking && k.Speed > 10 && k.Distance > 300,"Backed up while still rolling forward");
        Step(race,2,70);
        float nose = k.Heading;
        Check(k.Reverse && !k.Braking && k.Speed > 20 && k.Heading == nose,"Brake did not back up");
        Step(race,1,8);
        Check(k.Reverse && k.Braking,"Gas snapped the kart forward");
        Step(race,1,80);
        Check(!k.Reverse && k.Speed > 20,"Gas did not drive away");
        Step(race,3,90);
        Check(k.Speed == 0,"Both pedals did not hold the kart");

        // Left is always the left of the way the kart is going.
        foreach (bool assist in new[] {true,false})
        foreach (int side in new[] {4,8})
        {
            var a = Trial(Runway(),6);
            var b = Trial(Runway(),6);
            foreach (var coin in a.Coins.Concat(b.Coins)) coin.Lane = -100;
            Warp(a,a.Karts[0],400,0,0);
            Warp(b,b.Karts[0],400,0,0);
            a.Karts[0].SteeringAssist = b.Karts[0].SteeringAssist = assist;
            Step(a,1,90); Step(b,2,90);
            Step(a,1 | side,24); Step(b,2 | side,24);
            float mirrored = a.Karts[0].Lane+b.Karts[0].Lane;
            Check(Math.Abs(mirrored)<.02f && Math.Sign(a.Karts[0].Lane) == (side == 4 ? -1 : 1) &&
                Math.Abs(a.Karts[0].Lane)>1,$"Steering in reverse: {a.Karts[0].Lane} and {b.Karts[0].Lane}");
        }

        ReverseLaps();
        ReverseView();
        Slides();
        CounterSteering();
        LostDrivers();
        LeaningOnTheWheel();
        BackwardTraffic();
        WalledOff();
        Console.WriteLine("Reverse, wrong way pace, no backward laps, reverse view and held slides passed.");
    }

    static void ReverseLaps()
    {
        var race = new SimRace(Runway(),new[] {6,7,8,9,0,1},partyLayout:SimRace.DefaultPartyLayout);
        var k = race.Karts[0];
        var keys = Enumerable.Repeat(3,race.Karts.Length).ToArray();
        for (int i=0;i<200;i++) race.Step(keys);
        Warp(race,k,12,0,0);
        keys[0] = 2;
        for (int i=0;i<150;i++) race.Step(keys);
        Check(k.Lap == 1 && k.Distance < -20 && k.RaceDistance < 0 && k.Stars == 0 && k.Place == race.Karts.Length,
            "Backing over the line counted");
        keys[0] = 1;
        for (int i=0;i<420 && k.Distance<5;i++) race.Step(keys);
        Check(k.Lap == 1 && k.Distance >= 5,$"Coming back over the line became lap {k.Lap} at {k.Distance}, {k.Speed}");

        // Go behind the line, wander across the grass and drive back on.
        var free = Trial(Runway());
        k = free.Karts[0];
        k.SteeringAssist = false;
        Warp(free,k,-160,0,20);
        k.Exploring = true;
        Step(free,1);
        Check(!k.Exploring && k.Distance < -150,"Rejoining behind the line jumped to the end of the lap");
        Warp(free,k,-3,0,30);
        Step(free,1,20);
        Check(k.Lap == 1 && k.Distance > 0,"A lap for driving behind the line");

        // Facing backwards but rolling the right way is still a lap.
        Warp(free,k,free.Length-4,0,0);
        k.Heading = k.Motion = Turn(k.Heading+(float)Math.PI);
        Step(free,2,80);
        Check(k.Lap == 2 && k.Reverse && k.Distance > 0,"Lost a lap driven tail first");
    }

    static void ReverseView()
    {
        var race = Trial(Runway(),6);
        var k = race.Karts[0];
        Warp(race,k,400,0,0);
        float yaw = race.ChaseYaw(k,0,false,0), widest = 0;
        // Rock between the pedals. A dab of either leaves the view alone.
        for (int i=0;i<240;i++)
        {
            Step(race,i%30<15 ? 2 : 1);
            float next = race.ChaseYaw(k,yaw,false,SimRace.Dt);
            widest = Math.Max(widest,Math.Abs(next));
            yaw = next;
        }
        Check(!k.Backing && widest < .05f,"The view flickered around a standstill");
        int swung = 0;
        for (int i=0;i<120;i++)
        {
            Step(race,2);
            float next = race.ChaseYaw(k,yaw,false,SimRace.Dt);
            Check(Math.Abs(next-yaw) < .12f,"The view snapped round");
            if (Math.Cos(next) < -.98f) swung++;
            yaw = next;
        }
        Check(k.Backing && swung > 30,"The view did not follow the kart backwards");
        for (int i=0;i<150;i++)
        {
            Step(race,1);
            yaw = race.ChaseYaw(k,yaw,false,SimRace.Dt);
        }
        Check(!k.Backing && Math.Cos(yaw) > .98f,"The view did not come back");
    }

    // With the help on, a child who only holds the gas always gets back to
    // racing. With it off, the kart goes wherever it is pointed.
    static void LostDrivers()
    {
        foreach (bool assist in new[] {true,false})
        {
            var race = Trial(Runway(),6,5,50);
            var k = race.Karts[0];
            k.SteeringAssist = assist;
            Warp(race,k,700,3,0);
            k.Heading = k.Motion = Turn(k.Heading+(float)Math.PI);
            Step(race,1,900);
            float low = k.Distance;
            Step(race,1,240);
            Check((k.Distance > low+40) == assist && k.Recoveries == 0 && (k.OnRoad || !assist),
                $"Wrong way with help {assist}: {low} then {k.Distance}, lane {k.Lane}");

            // Half a turn from a standstill, let go too soon.
            Warp(race,k,400,0,4);
            k.Heading = k.Motion = Turn(k.Heading+2.1f);
            k.Park();
            Step(race,1,240);
            Check(k.Distance > 420 == assist,$"Half turn with help {assist} at {k.Distance}");

            Warp(race,k,300,30,20);
            k.Exploring = true;
            k.Heading = k.Motion = Turn(k.Heading+1.4f);
            k.Park();
            Step(race,1,1800);
            Check(!k.Exploring == assist && k.Recoveries == 0,$"Lost in a field with help {assist} at {k.X}, {k.Z}");

            // Nose against a wall, foot down.
            race = Trial(Runway(),6,5,50);
            k = race.Karts[0];
            k.SteeringAssist = assist;
            Warp(race,k,300,30,0);
            k.Exploring = true;
            var p = race.Sample(306,30);
            race.AddSolid(p.X,p.Z,12,1,p.Yaw,-5,9);
            Step(race,1,420);
            Check(k.Recoveries == (assist ? 1 : 0) && k.OnRoad == assist,$"Wedged with help {assist}: {k.Recoveries}");
        }
    }

    static void LeaningOnTheWheel()
    {
        float Weave(int side)
        {
            var race = Trial(Runway(),6,5,50);
            foreach (var coin in race.Coins) coin.Lane = -100;
            for (int i=0;i<900;i++) Step(race,1 | (side == 0 ? 0 : i/90%2 == 0 ? 4 : 8));
            return race.Karts[0].Distance;
        }
        Check(Weave(1)/Weave(0) > .931f,$"Weaving with the help on is too slow at 50cc: {Weave(1)} against {Weave(0)}");

        // One child has just been thrown out as another wins. They still get
        // the long clock.
        var last = new SimRace(Runway(),new[] {6,7},partyLayout:SimRace.DefaultPartyLayout);
        for (int i=0;i<60*120;i++) last.Step(new[] {3,3});
        foreach (var k in last.Karts.Take(2)) k.Lap = SimRace.Laps;
        Warp(last,last.Karts[1],900,0,0);
        last.Karts[1].DriverHP = 0;
        Warp(last,last.Karts[0],last.Length-.4f,0,40);
        last.Step(new[] {1,1});
        Check(last.Karts[0].Finished > 0 && last.Karts[1].Flying && last.Deadline-last.Time > 35,
            $"Short clock for a thrown driver: {last.Deadline-last.Time}");
    }

    // Thrown out behind a wall, with no way round on foot.
    static void WalledOff()
    {
        var race = Trial(Runway(),6);
        var k = race.Karts[0];
        Warp(race,k,300,0,0);
        k.DriverHP = 0;
        Step(race,1);
        for (int i=0;i<600 && k.Flying;i++) Step(race,1);
        Check(k.MustReturn && !k.Flying,"Never landed");
        race.AddSolid(k.X,k.Z,3,3,0,-5,9);
        Step(race,1,240);
        Step(race,1 | SimRace.BoardBit);
        Check(k.Running && k.Speed == 0,"The wall did not hold the driver");
        Step(race,1,420);
        Check(k.Running,"Back in the kart without asking");
        Step(race,1 | SimRace.BoardBit);
        Check(!k.Running && Math.Abs(k.Distance-300) < 1,"Walled off from the kart for good");
    }

    static void BackwardTraffic()
    {
        // Rivals steer around someone who comes the other way as fast.
        var race = new SimRace(Runway(),new[] {6});
        var k = race.Karts[0];
        Step(race,3,181);
        foreach (var other in race.Karts.Skip(2)) other.Finished = 1;
        var rival = race.Karts[1];
        Warp(race,rival,300,0,60);
        Warp(race,k,340,0,60);
        k.Shift(true);
        k.Heading = k.Motion-(float)Math.PI;
        k.Motion = k.Course;
        float apart = 0;
        for (int i=0;i<60;i++)
        {
            Step(race,2);
            if (Math.Abs(k.Distance-rival.Distance) < 2) apart = Math.Abs(k.Lane-rival.Lane);
        }
        Check(k.Distance < rival.Distance && apart > 1.6f,$"Head-on with a rival, {apart}m apart");

        // A hop on a hill is the same in either gear.
        var track = Track(1);
        float steep = 0, at = 0;
        var probe = Trial(track);
        for (float d=300;d<probe.Length-300;d+=5)
            if (Math.Abs(probe.Sample(d).Grade) > steep) { steep = Math.Abs(probe.Sample(d).Grade); at = d; }
        float Hop(bool back)
        {
            var sim = Trial(track,6);
            var kart = sim.Karts[0];
            Warp(sim,kart,at,0,40);
            if (back) { kart.Heading = Turn(kart.Heading+(float)Math.PI); kart.Reverse = true; }
            Step(sim,(back ? 2 : 1) | 32);
            float top = 0;
            for (int i=0;i<40;i++) { Step(sim,back ? 2 : 1); top = Math.Max(top,kart.Height); }
            return top;
        }
        Check(Math.Abs(Hop(true)-Hop(false)) < .03f,$"Hop on a {steep} grade: {Hop(true)} in reverse, {Hop(false)} forward");
    }

    static void CounterSteering()
    {
        const int drive = 1 | 16;
        for (int model = 0; model < SimRace.VehicleCount; model++)
        foreach (bool assist in new[] { true, false })
        foreach (int side in new[] { -1, 1 })
        foreach (int pressure in new[] { 0, 255 << 15 }) // keyboard and full stick
        {
            var race = Trial(Runway(),2,model,200);
            var k = race.Karts[0];
            k.SteeringAssist = assist;
            Warp(race,k,80,-side*4,25);
            int into = side < 0 ? 4 : 8, against = side < 0 ? 8 : 4;
            string at = $"kart {model}, assist {assist}, side {side}, pressure {pressure}";
            int hop = (side < 0 ? 2 : 4) << 5;
            Step(race,drive | pressure | into | hop);
            for (int i = 0; i < 30 && !k.OwnSlide; i++) Step(race,drive | pressure | into);
            Step(race,drive | pressure | into,3);
            Check(k.OwnSlide && k.Slide == side && k.SteerRate*side > 0,"No entry into drift on "+at);
            float charge = k.Charge;
            Step(race,drive | pressure | against,24);
            Check(k.SteerRate*side < -.05f,"Opposite lock still turns into the drift on "+at);
            Check(k.OwnSlide && k.Slide == side && k.Charge > charge && k.Level > 0 && k.Turbo <= race.Time,
                "Counter-steering lost the drift or sparks on "+at);
            Step(race,1);
            Check(!k.OwnSlide && k.Turbo > race.Time,"Counter-steering lost the exit turbo on "+at);
        }
        Console.WriteLine("Held drifts, counter-steering and exit boosts passed on every kart in both directions.");
    }

    static void Slides()
    {
        const int hold = 16, hop = 4 << 5;
        SimRace Start(bool assist)
        {
            var race = Trial(Runway(),6);
            race.Karts[0].SteeringAssist = assist;
            foreach (var coin in race.Coins) coin.Lane = -100;
            Warp(race,race.Karts[0],80,-5,50);
            return race;
        }
        foreach (bool assist in new[] {true,false})
        {
            // Hop, land and hold. Let go for the turbo.
            var race = Start(assist);
            var k = race.Karts[0];
            Step(race,1 | 8 | hold | hop);
            Step(race,1 | 8 | hold,40);
            Check(k.Slide == 1 && k.Level > 0 && Math.Abs(Turn(k.Yaw-k.Motion)) > .12f,"No slide after a held hop");
            float speed = k.Speed;
            Step(race,1);
            Check(k.Slide == 0 && k.Boost > race.Time && k.Speed > speed+2,"No kick out of the slide");
            Step(race,1,40);
            Check(Math.Abs(Turn(k.Yaw-k.Motion)) < .05f && (k.OnRoad || !assist),$"The tyres never caught the slide {assist} {k.Lane} {Turn(k.Yaw-k.Motion)}");
            // An ordinary hop never starts one.
            race = Start(assist);
            Step(race,1 | 8 | hop);
            Step(race,1 | 8,40);
            Check(race.Karts[0].Level == 0 && race.Karts[0].Boost == 0,"A tap started a slide");
        }
    }
}
