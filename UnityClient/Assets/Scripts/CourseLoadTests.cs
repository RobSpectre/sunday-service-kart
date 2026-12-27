using System.Collections;
using Unity.Jobs.LowLevel.Unsafe;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        bool testingCourseLoads;
        // Run in the desktop player so the test includes the exported models,
        // fitted parts, split-screen cameras and HUD that the simulation omits.
        IEnumerator TestCourseLoads()
        {
            testingCourseLoads=true;
            partyEnabled=true;
            SimRace.DefaultPartyLayout.CopyTo(blocks,0);
            for(int i=0;i<assist.Length;i++)assist[i]=true;
            Application.logMessageReceived += CheckCourseLog;
            // Guard the shared-memory case even on dedicated GPU test hosts.
            foreach(string gpu in new[]{"Intel(R) UHD Graphics 620","Intel HD Graphics 530",
                "Intel(R) Iris(R) Xe Graphics (RPL-U)","Intel(R) Graphics","Intel(R) Arc(TM) Graphics",
                "AMD Radeon(TM) Graphics","AMD Radeon 780M","AMD Custom GPU 0405","Microsoft Basic Render Driver"})
                if(RaceGraphics.Detect(gpu,32768,15360,12)!=1)
                    throw new System.Exception("Expected Performance for " + gpu);
            if(RaceGraphics.Detect("Intel(R) Arc(TM) A770 Graphics",32768,16384,12)!=3 ||
               RaceGraphics.Detect("Discrete",16384,4096,8)!=2 || RaceGraphics.Detect(null,16384,8192,8)!=2 ||
               RaceGraphics.AutoTier(3,1)!=3 || RaceGraphics.AutoTier(3,2)!=2 ||
               RaceGraphics.AutoTier(3,4)!=1 || RaceGraphics.AutoTier(1,2)!=1 ||
               RaceGraphics.Detect("llvmpipe",32768,8192,16)!=1)
                throw new System.Exception("Unexpected automatic graphics preset");
            var adaptive=new RaceResolution();
            adaptive.Sample(1);
            for(int i=0;i<100;i++)adaptive.Sample(i==20?.21f:.016f);
            if(adaptive.Step!=0)throw new System.Exception("A single hitch reduced resolution");
            adaptive.ResetWindow();
            for(int i=0;i<32;i++)adaptive.Sample(.05f);
            if(adaptive.Step!=1)throw new System.Exception("No response to sustained low fps");
            for(int i=0;i<680;i++)adaptive.Sample(.016f);
            if(adaptive.Step!=0)throw new System.Exception("Resolution did not recover");
            adaptive.Scale(1280f/1920,.5f);
            for(int i=0;i<300;i++)adaptive.Sample(.05f);
            if(adaptive.Step!=2 || adaptive.Scale(1280f/1920,.5f)!=.5f)
                throw new System.Exception("Split screen kept resizing at its minimum");
            if(adaptive.Scale(1,1)!=1 || adaptive.Step!=0)
                throw new System.Exception("Small window retained obsolete scaling steps");
            Debug.Log("PASS graphics presets and dynamic resolution");
            var clips=Resources.LoadAll<AudioClip>("Ported");
            if(clips.Length!=29 || System.Array.Exists(clips,c=>c.length<1 || c.loadType!=AudioClipLoadType.CompressedInMemory))
                throw new System.Exception("Missing music or uncompressed race audio");
            sound.Victory(SimRace.Monaco,0);
            if(sound.CurrentMusic?.name!="gp-finish")
                throw new System.Exception("Grand Prix finish missed its own song");
            sound.MenuMusic();
            Debug.Log("PASS all 29 compressed music tracks");
            for (int id = 0; id < SimRace.VehicleCount; id++)
            {
                int other = OtherKartRow(id);
                if (!kartIcons[id] || other < 0 || other >= SimRace.VehicleCount ||
                    other / KartColumns == id / KartColumns ||
                    (other % KartColumns != id % KartColumns &&
                     (id + KartColumns < SimRace.VehicleCount || other != SimRace.VehicleCount-1)))
                    throw new System.Exception("Missing preview or unreachable kart row for vehicle " + id);
            }
            Debug.Log($"PASS garage rows and {SimRace.VehicleCount} kart previews");
            for(int i=0;i<lineup.Length;i++)
                if(!portraits[i] || !standingDrivers[i] || string.IsNullOrEmpty(roster.Drivers[i].Name))
                    throw new System.InvalidOperationException("Missing driver "+i);
            if(!cloudCard || !pumpkinCard || MissingArt(grandPrixCards) || courseDetails.Length!=SimRace.CourseCount ||
                MissingArt(petIcons) || MissingArt(blockIcons) || MissingArt(turnPrizes))
                throw new System.InvalidOperationException("Missing Clubhouse, course or prize art");
            var seen=new bool[SimRace.CourseCount];
            for(int c=0;c<roster.Cups.Length;c++)
                foreach(int id in roster.Cups[c].Tracks)
                {
                    if(seen[id] || roster.Courses[id].Cup!=c)
                        throw new System.InvalidOperationException("Incorrect picker group for "+id);
                    seen[id]=true;
                }
            if(System.Array.IndexOf(seen,false)>=0)
                throw new System.InvalidOperationException("Course missing from picker");
            Debug.Log("PASS Clubhouse art, prize cards and course selector");
            int workers=JobsUtility.JobWorkerCount;
            count=1;
            selectedKarts[0]=starterKarts[picks[0]];
            yield return CheckCourseLoad(2);
            if(JobsUtility.JobWorkerCount!=workers)
                throw new System.InvalidOperationException("Solo race changed the next race's worker count");
            yield return CheckCourseLoad(2,100);
            count=4;
            yield return CheckCourseLoad(2,200);
            foreach(var cup in roster.Cups)
                foreach(int id in cup.Tracks)
                {
                    for(int seat=0;seat<count;seat++)
                        selectedKarts[seat]=(id*count+seat)%SimRace.VehicleCount;
                    yield return CheckCourseLoad(id);
                }
            Debug.Log("PASS course loads");
            Application.Quit(0);
        }

        static bool MissingArt(Texture2D[] textures) => System.Array.Exists(textures,t=>!t);

        IEnumerator CheckCourseLoad(int id,int cc=50)
        {
            course=id;
            // No physical pads are required to confirm the four local seats.
            System.Array.Clear(stages,0,stages.Length);
            Go(Page.Drivers);
            for(int seat=0;seat<count;seat++)Pick(seat,"confirm",0);
            if(page!=Page.Karts)throw new System.InvalidOperationException("Driver picker skipped Kart");
            for(int seat=0;seat<count;seat++)Pick(seat,"confirm",1);
            if(page!=Page.Engine)throw new System.InvalidOperationException("Kart picker skipped Engine");
            pendingChoice=FirstEngine+System.Array.IndexOf(Classes,cc);
            SelectionInput();
            pendingChoice=NextButton;
            SelectionInput();
            if(page!=Page.Courses || engineCC!=cc)
                throw new System.InvalidOperationException("Engine picker failed to open Course at "+cc+"cc");
            Load(raceSeed:42);
            while(launchPending)yield return null;
            if(page!=Page.Race || raceHUD==null || sim?.Track.Id!=id)
                throw new System.InvalidOperationException($"Course {id} failed to launch. {error}");
            if(sim.EngineCC!=engineCC || System.Array.Exists(sim.Karts,k=>k.ClassScale!=SimRace.ClassSpeed(engineCC)))
                throw new System.InvalidOperationException($"Wrong engine class for {engineCC}cc grid");
            if(!sound.SongQueued || !sound.CurrentMusic)
                throw new System.InvalidOperationException("Missing race music on course "+id);
            if(SimRace.GrandPrix(id) && sound.CurrentMusic.name!="encore-"+id)
                throw new System.InvalidOperationException("Borrowed music on course "+id);
            int[] paint=new int[count];
            for(int i=0;i<count;i++)
            {
                if(locals[i].Id!=picks[i] || locals[i].Vehicle!=selectedKarts[i] || race.View(i).orthographic)
                    throw new System.InvalidOperationException("Unexpected driver, kart or camera");
                if(KartStats(picks[i],selectedKarts[i],cc).mph!=Mathf.RoundToInt(locals[i].TopSpeed/SimRace.MpsPerMph))
                    throw new System.InvalidOperationException("Engine preview disagrees with kart speed");
                paint[i]=64<<5;
            }
            // Render the countdown and paint effects, including four separate local views.
            yield return null;
            while(sim.Tick<179)Step(paint);
            for(int i=0;i<count;i++)paint[i]|=SimRace.GasBit;
            while(sim.Tick<330)Step(paint);
            if(sound.SongQueued)throw new System.InvalidOperationException("Music missed green light");
            race.Render(0);
            yield return null;
            foreach(var k in locals)
                if(k.Distance<=0)throw new System.InvalidOperationException("Throttle failed on course "+id);
            // Fast-forward the rest on the same grid, without rendering every tick.
            for(int i=0;i<count;i++)paint[i]=SimRace.GasBit;
            while(!sim.Complete && sim.Time<330*SimRace.Laps)sim.Step(paint);
            foreach(var k in locals)
                if(!sim.Complete || k.Lap!=3 || k.Finished<=0)
                    throw new System.InvalidOperationException($"Course {id} P{k.Seat+1} missed the three-lap finish");
            Debug.Log($"PASS course {id} with {count} local player(s), {cc}cc, {SimRace.Laps} laps");
            DisposeWorld();
            Go(Page.Title);
            yield return null;
        }

        void CheckCourseLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Application.Quit(1);
        }
    }
}
