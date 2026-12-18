using System;
using SundayServiceKart;

static partial class SimulationTests
{
    static void EngineTests()
    {
        Check(SimRace.NormalizeClass(0)==100 && SimRace.NormalizeClass(150)==100,
            "A bad saved engine class must restore the standard pace");
        for(int vehicle=0;vehicle<SimRace.VehicleCount;vehicle++)
        {
            float previousLaunch=0,previousTop=0;
            foreach(int cc in new[]{50,100,200})
            {
                var tune=new SimSetup().Part(1,1).Adjust(2,1).Adjust(5,-1);
                var trial=new SimRace(Runway(),new[]{3},23,true,new[]{vehicle},setups:new[]{tune.Code},engineCC:cc);
                var k=trial.Karts[0];
                foreach(var coin in trial.Coins) coin.Lane=-8;
                Step(trial,0,180);
                Step(trial,1,48);
                Check(k.Speed>previousLaunch && trial.EngineCC==cc,"Class launch order");
                previousLaunch=k.Speed;
                // A ratio change moves the shift point and scales with the class.
                float expected=SimRace.Mph[vehicle]*SimRace.MpsPerMph*SimRace.ClassSpeed(cc);
                k.Speed=expected*tune.LimitFraction(2)-.01f;
                Check(k.Gear==2,"Third gear missing");
                k.Speed+=.02f;
                Check(k.Gear==3,"Third gear limiter didn't scale");
                Step(trial,1,285);
                Check(k.Speed>previousTop && k.Coins==0 && k.Gear==4 &&
                    Math.Abs(k.Speed-expected*tune.TopFactor)<.001f,$"Class speed limiter {cc}cc kart {vehicle} in D{k.Gear+1} got {k.Speed}, expected {expected*tune.TopFactor}");
                previousTop=k.Speed;
                var race=new SimRace(Runway(),new[]{0},23,vehicles:new[]{vehicle},engineCC:cc);
                foreach(var rival in race.Karts)
                {
                    Check(rival.ClassScale==SimRace.ClassSpeed(cc) && rival.Pace/rival.BaseSpeed>=.779f &&
                        rival.Pace/rival.BaseSpeed<.846f,"Class applied twice to CPU");
                }
                k=race.Karts[0];
                Step(race,0,180);
                float top=k.TopSpeed;
                Step(race,ToggleCar);
                Check(k.Running && k.TopSpeed==29,"Engine class leaked into walking");
                Step(race,0,60);
                Step(race,ToggleCar);
                Check(!k.Running && k.TopSpeed==top,"Lost engine class at remount");
            }
        }
        Console.WriteLine($"Engine acceleration, shift points, limits, remounts and CPU pace passed on all {SimRace.VehicleCount} karts in all three classes.");
    }
}
