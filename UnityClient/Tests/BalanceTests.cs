using System;
using System.Linq;
using System.Threading.Tasks;
using SundayServiceKart;

static partial class SimulationTests
{
    static void BalanceTests()
    {
        var big = SimDriver.For(2);
        var small = SimDriver.For(5);
        Check(big.Launch < small.Launch && big.Inertia > small.Inertia && big.Brake > small.Brake &&
            small.Turn > big.Turn && small.Grip < big.Grip, "The builds lost their tradeoffs");
        var purse = new SimKart();
        Check(purse.CoinBonus(20) < .125f && purse.CoinBonus(10)*2 > purse.CoinBonus(20),
            "Leaders get too much additional pace from coins");
        for(int driver=0; driver<SimRace.DriverCount; driver++)
        {
            var pilot = SimDriver.For(driver);
            if(driver!=2)Check(pilot.Height<big.Height && pilot.Width<big.Width, "Rob should be largest");
            if(driver!=5)Check(pilot.Height>=small.Height && pilot.Width>=small.Width, "Curly should be smallest");
            for(int model=0; model<SimRace.VehicleCount; model++)
            {
                var k = Trial(Runway(),driver,model);
                var car = k.Karts[0];
                Step(k,1,30);
                float speed = 0;
                float launch = SimRace.Accel[model]*pilot.Launch*SimTuning.Shipped[Knob.Launch];
                for(int i=0;i<30;i++) speed += launch*SimRace.Punch(speed/car.TopSpeed)*SimRace.Dt;
                Check(Math.Abs(car.Speed-speed)<.01f,"Incorrect launch for "+driver+"/"+model);
            }
        }
        Console.WriteLine($"Driver size order, coin progression and all {SimRace.VehicleCount * SimRace.DriverCount} launch profiles passed.");
    }

    // Use exactly the same test driver for every pairing. No teleports, resets,
    // power-ups, setup changes or calls to the CPU controller.
    static double SoloRace(SimTrack track,int driver,int kart,int cc,double timeout,bool pedalOnly=false)
    {
        var sim=Trial(track,driver,kart,cc);
        var car=sim.Karts[0];
        var packet=new[] {1};
        while(car.Finished<0 && sim.Time<timeout)
        {
            if(!pedalOnly && sim.Tick%4==0)
            {
                var point=sim.Sample(car.Distance+11+.33f*car.GroundSpeed,0,car.Cut);
                double error=Math.Atan2(point.X-car.X,point.Z-car.Z)-car.Heading;
                error=Math.Atan2(Math.Sin(error),Math.Cos(error));
                int amount=(int)Math.Min(255,Math.Abs(error)*760);
                int pedal=Math.Abs(error)>.40 && car.Speed>24 ? 2 : 1;
                packet[0]=pedal | (amount<5?0:(error>0?8:4)|(amount<<15));
            }
            sim.Step(packet);
        }
        return car.Finished>0 ? car.Finished : timeout;
    }

    // Normalize by course mean so a long straight track cannot outweigh a
    // technical circuit.
    static void BalanceBenchmark(int courses,int cc)
    {
        const int cars=SimRace.VehicleCount, drivers=SimRace.DriverCount, count=cars*drivers;
        var total=new double[count];
        double timeout=RaceBudget(185,cc);
        var wins=new int[count];
        double worst=0;
        for(int id=0;id<courses;id++)
        {
            SimTrack track=Track(id);
            var laps=new double[count];
            Parallel.For(0,count,new ParallelOptions {MaxDegreeOfParallelism=8},pair=>
                laps[pair]=SoloRace(track,pair/cars,pair%cars,cc,timeout));
            double mean=laps.Average();
            int first=Array.IndexOf(laps,laps.Min()),last=Array.IndexOf(laps,laps.Max());
            Console.WriteLine($"Course {id,2} {laps.Min():F2} to {laps.Max():F2}s   best {first/cars}/{first%cars}   last {last/cars}/{last%cars}");
            Check(laps.Max()<timeout,"A balance race failed to finish on "+id);
            worst=Math.Max(worst,laps.Max()/laps.Min()-1);
            for(int i=0;i<count;i++) { total[i]+=laps[i]/mean; if(laps[i]==laps.Min())wins[i]++; }
        }
        int fastest=Array.IndexOf(total,total.Min()),slowest=Array.IndexOf(total,total.Max());
        Console.WriteLine($"{cc}cc, {courses*count} races. Fastest {fastest/cars}/{fastest%cars}, slowest {slowest/cars}/{slowest%cars}. Normalized spread {(total.Max()/total.Min()-1)*100:F2}%, worst course {worst*100:F2}%, most wins {wins.Max()}/{courses}");
        for(int v=0;v<cars;v++)
        {
            var pace=Enumerable.Range(0,drivers).Select(d=>total[d*cars+v]/courses).Average();
            Console.WriteLine($"Kart {v,2}   {(pace-1)*100,6:F2}%");
        }
        Check(total.Max()/total.Min()<1.05,"Average pace spread exceeded 5%");
        Check(wins.Max()<(courses+1)/2,"One pairing dominated too many circuits");
    }
}
