using System;
using System.Globalization;
using Unity.Profiling;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Only allocated for --benchmark-race. Every run renders the same
        // sequence of CPU-driven positions, including the real HUD and audio.
        sealed class Benchmark
        {
            public double[] intervals;
            public int frame = -120, collections, slow, stalls;
            public long drawCount, triangleCount, bytes;
            public double previous, update, total, launch, green;
            // The worst frames by name, and what the race throws away.
            public readonly System.Collections.Generic.List<string> worst=new System.Collections.Generic.List<string>();
            public long heap;
            public ProfilerRecorder triangles, draws, allocations;

            public void Sample(double now, int tick)
            {
                if(frame==0)
                {
                    GC.Collect();
                    collections=GC.CollectionCount(0);
                    heap=GC.GetTotalMemory(false);
                    // Nothing is collected in the first 200 frames, so growth
                    // is exactly what they allocated.
                    UnityEngine.Scripting.GarbageCollector.GCMode=UnityEngine.Scripting.GarbageCollector.Mode.Disabled;
                }
                if(frame>0)
                {
                    double ms=1000*(now-previous);
                    intervals[frame-1]=ms;
                    total+=ms;
                    if(ms>2.5*total/frame && frame>20)worst.Add($"{ms:F1} ms at tick {tick}");
                    if(frame==200)
                    {
                        heap=(GC.GetTotalMemory(false)-heap)/200;
                        UnityEngine.Scripting.GarbageCollector.GCMode=UnityEngine.Scripting.GarbageCollector.Mode.Enabled;
                    }
                    if(ms>1000.0/60)slow++;
                    if(ms>1000.0/30)stalls++;
                    if(draws.Valid)drawCount+=draws.LastValue;
                    if(triangles.Valid)triangleCount+=triangles.LastValue;
                    if(allocations.Valid)bytes+=allocations.LastValue;
                }
                previous=now;
            }

            public void Report(SimRace sim, int views)
            {
                int gc=GC.CollectionCount(0)-collections;
                int n=intervals.Length;
                Array.Sort(intervals);
                double Percentile(int p)=>intervals[(n*p-1)/100];
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "BENCH course={0} views={1} tier={2} screen={3}x{4} frames={5} fps={6:F1} mean={7:F2}ms p50={8:F2}ms p95={9:F2}ms p99={10:F2}ms max={11:F2}ms update={12:F2}ms over16.67={13} over33.33={14} gc={15} tick={16} load={17:F0}ms green={18:F2}ms",
                    sim.Track.Id,views,RaceGraphics.Label,Screen.width,Screen.height,n,1000*n/total,total/n,
                    Percentile(50),Percentile(95),Percentile(99),intervals[n-1],1000*update/n,slow,stalls,gc,sim.Tick,launch*1000,green*1000));
                Debug.Log($"Heap: {heap} B/frame. Slow frames: {(worst.Count==0?"none":string.Join(", ",worst))}");
                if(drawCount>0)Debug.Log($"Per frame: {drawCount/n} draws, {triangleCount/n} triangles");
                if(bytes>0)Debug.Log($"Managed allocations: {bytes/n} B/frame");
                draws.Dispose();
                triangles.Dispose();
                allocations.Dispose();
            }
        }

        Benchmark benchmark;
        bool benchmarkCrashes;

        bool BeginBenchmark(string[] args)
        {
            if(Array.IndexOf(args,"--benchmark-race")<0)return false;
            int Read(string name,int fallback,int max)
            {
                int index=Array.IndexOf(args,name);
                if(index<0)return fallback;
                if(index+1<args.Length && int.TryParse(args[index+1],out int value) && value>=0 && value<=max)return value;
                return -1;
            }
            course=Read("--benchmark-race",0,roster.Courses.Length-1);
            count=Read("--benchmark-views",1,4);
            int frames=Read("--benchmark-frames",600,6000);
            if(course<0 || count<1 || frames<60)
            {
                Debug.LogError("Expected course index, 1–4 views and 60–6000 frames");
                Application.Quit(1);
                return true;
            }
            Application.logMessageReceived+=CheckCourseLog;
            if(Array.IndexOf(args,"--benchmark-uncapped")>=0)
            {
                QualitySettings.vSyncCount=0;
                Application.targetFrameRate=-1;
            }
            for(int i=0;i<count;i++)selectedKarts[i]=i;
            benchmarkPaint=Array.IndexOf(args,"--benchmark-paint")>=0;
            benchmarkCrashes=Array.IndexOf(args,"--benchmark-crashes")>=0;
            benchmark=new Benchmark { intervals=new double[frames] };
            Load(raceSeed:42);
            return true;
        }

        void RunBenchmark()
        {
            if(launchPending)
            {
                if(Time.frameCount==0)return;
                double start=Time.realtimeSinceStartupAsDouble;
                Launch();
                benchmark.launch=Time.realtimeSinceStartupAsDouble-start;
                if(page!=Page.Race) { Application.Quit(1); return; }
                // Report the green light separately from the warm-up.
                while(sim.Tick<179)Step(null);
                start=Time.realtimeSinceStartupAsDouble;
                Step(null);
                benchmark.green=Time.realtimeSinceStartupAsDouble-start;
                while(sim.Tick<330)Step(null);
                benchmark.triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
                benchmark.draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
                benchmark.allocations=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
                return;
            }
            var b=benchmark;
            double now=Time.realtimeSinceStartupAsDouble;
            b.Sample(now,sim.Tick);
            if(b.frame==b.intervals.Length)
            {
                b.Report(sim,count);
                if(benchmarkPaint)Debug.Log("Paint: "+race.Painted);
                benchmark=null;
                Application.Quit(0);
                return;
            }
            // The worst case: two people fly and everybody else is in the
            // air at once with loose limbs.
            if(benchmarkCrashes && b.frame%90==0)
            {
                for(int i=0;i<sim.Aircraft.Length;i++)
                {
                    var a=sim.Aircraft[i];
                    var k=sim.Karts[i];
                    if(sim.AircraftReady(a) && sim.CanTopple(k))
                    {
                        k.Running=true;
                        sim.BoardAircraft(k,a);
                        PlacePilot(sim,k,k.Distance,k.Lane,7);
                    }
                }
                foreach(var k in sim.Karts)if(sim.CanTopple(k))sim.Topple(k,SimRace.Barrel,1,0);
            }
            Step(null);
            CoatField();
            race.Render(Time.unscaledDeltaTime);
            if(b.frame==60 && benchmarkPaint)StartCoroutine(PhotographPaint());
            if(b.frame>=0)b.update+=Time.realtimeSinceStartupAsDouble-now;
            b.frame++;
        }
    }
}
