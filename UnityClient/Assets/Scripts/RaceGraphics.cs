using System;
using UnityEngine;
using Unity.Jobs.LowLevel.Unsafe;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // All decisions here are presentation-only. Never change the number of
    // physics steps, collider layout or controls to meet a frame budget.
    static class RaceGraphics
    {
        const string SaveKey = "graphics";
        static readonly string[] Names = { "Auto", "Performance", "Balanced", "Quality" };
        static int selected, detected;
        internal static bool Stats { get; private set; }
        internal static bool CustomWorkers { get; private set; }
        internal static int Tier => selected == 0 ? detected : selected;
        internal static bool Fast => Tier == 1;
        internal static string Label => selected == 0 ? "Auto · " + Names[Tier] : Names[Tier];
        internal static string Hint => Fast ? "720p racing, light scenery, contact shadows" :
            Tier == 2 ? "1080p racing, short shadows" : "Native resolution, full scenery and shadows";

        // A shared-memory Intel GPU can report half of system RAM as VRAM.
        // Check the adapter family before using that figure to enable MSAA
        // and cascaded shadows. Numbered Arc cards keep the usual VRAM rule.
        internal static int Detect(string name, int ram, int gpu, int processors)
        {
            string adapter = name.ToLowerInvariant().Replace("(r)","").Replace("(tm)","");
            bool intel = adapter.Contains("intel") && (adapter.Contains("iris") ||
                adapter.Contains("hd graphics") || adapter.Contains("intel graphics") ||
                adapter.Contains("xe graphics") || adapter.Contains("arc graphics"));
            bool low = (ram > 0 && ram <= 8192) || (gpu > 0 && gpu <= 2048) ||
                processors <= 4 || intel || adapter.Contains("llvmpipe") ||
                adapter.Contains("swiftshader") || adapter.Contains("basic render driver");
            return low ? 1 : gpu >= 6144 ? 3 : 2;
        }

        internal static void Load()
        {
            detected = Detect(SystemInfo.graphicsDeviceName, SystemInfo.systemMemorySize,
                SystemInfo.graphicsMemorySize, SystemInfo.processorCount);
            selected = Mathf.Clamp(PlayerPrefs.GetInt(SaveKey,0),0,Names.Length-1);
            var args = Environment.GetCommandLineArgs();
            Stats = Array.IndexOf(args,"--race-stats") >= 0;
            CustomWorkers = Array.IndexOf(args,"-job-worker-count") >= 0;
            if (Stats)
                Debug.Log($"System {SystemInfo.graphicsDeviceType} • {SystemInfo.processorCount} logical CPUs • " +
                    $"{SystemInfo.systemMemorySize} MB RAM • {SystemInfo.graphicsMemorySize} MB reported graphics memory");
            int flag = Array.IndexOf(args,"--graphics");
            if (flag >= 0 && flag + 1 < args.Length)
                for (int i = 0; i < Names.Length; ++i)
                    if (string.Equals(args[flag+1],Names[i],StringComparison.OrdinalIgnoreCase)) selected = i;
            Apply();
        }

        internal static void Cycle(int dir)
        {
            selected = (selected + dir + Names.Length) % Names.Length;
            PlayerPrefs.SetInt(SaveKey,selected);
            Apply();
        }

        static void Apply()
        {
            bool high = Tier == 3;
            QualitySettings.antiAliasing = high ? 2 : 0;
            QualitySettings.anisotropicFiltering = Fast ? AnisotropicFiltering.Disable :
                high ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Enable;
            QualitySettings.shadows = Fast ? ShadowQuality.Disable :
                high ? ShadowQuality.All : ShadowQuality.HardOnly;
            QualitySettings.shadowCascades = high ? 4 : 0;
            QualitySettings.shadowDistance = high ? 150 : 38;
            QualitySettings.shadowResolution = high ? ShadowResolution.High : ShadowResolution.Low;
            Debug.Log("Graphics " + Label + " • " + SystemInfo.graphicsDeviceName);
        }
    }

    sealed partial class RaceWorld
    {
        readonly RenderTexture[] targets = new RenderTexture[4];
        readonly Rect[] panels = new Rect[4];
        readonly RaceSight[] sights = new RaceSight[4];
        int appliedTier, renderedWidth, renderedHeight, viewCount;
        Camera clearScreen;
        int savedWorkers;
        float statsTime, longestFrame;
        bool sampled;
        int statsFrames, peakPuffs, slowFrames, collections;

        void UpdateSight(int i,SimKart k)
        {
            bool armed=k.Running && !k.Down && k.Find>=0 && !controls.Rear[i] &&
                k.Finished<0 && !sim.Complete;
            sights[i].SetReach(armed ? SimRace.Reach(k.Find) : 0,armed && footBoom[i]>1);
        }

        void ConfigureWorkers(int views)
        {
            // With one lightweight view a large pool competes with the
            // simulation and render threads for short batches. Never raise
            // the worker count or override an explicit launch setting.
            if(views==1 && RaceGraphics.Fast && !RaceGraphics.CustomWorkers)
            {
                if(savedWorkers==0 && JobsUtility.JobWorkerCount>3)
                {
                    savedWorkers=JobsUtility.JobWorkerCount;
                    JobsUtility.JobWorkerCount=3;
                }
            }
            else if(savedWorkers>0)
            {
                JobsUtility.JobWorkerCount=savedWorkers;
                savedWorkers=0;
            }
        }

        void ReleasePanels()
        {
            for (int i=0;i<targets.Length;i++)
            {
                var target=targets[i];
                if (!target) continue;
                if (cameras[i]) cameras[i].targetTexture=null;
                target.Release();
                Object.Destroy(target);
                targets[i]=null;
            }
        }

        // Cap the combined pixel count across all views. Unity renders
        // targetTexture cameras into the entire texture regardless of rect.
        // Separate targets keep each seat's viewport and aiming ray intact.
        void ArrangeViews(int n)
        {
            // The solo podium reuses camera zero without calling Follow.
            if(sim.Complete && sights[0])sights[0].SetReach(0);
            int sw=Screen.width, sh=Screen.height;
            if (appliedTier==RaceGraphics.Tier && renderedWidth==sw && renderedHeight==sh && viewCount==n) return;
            ReleasePanels();
            ConfigureWorkers(n);
            renderedWidth=sw; renderedHeight=sh; viewCount=n; appliedTier=RaceGraphics.Tier;
            int cols=n>2 || (n==2 && sw>=sh*1.4f) ? 2 : 1;
            int rows=(n+cols-1)/cols;
            int budget=RaceGraphics.Fast ? 1280*720 : appliedTier==2 ? 1920*1080 : 0;
            float scale=budget>0 ? Mathf.Sqrt((float)budget/Mathf.Max(1,sw*sh)) : 1;
            float range=sky.SetDistance(sim.Track.Id,appliedTier);
            bool scaled=scale<1;
            if(scaled)
            {
                int w=Mathf.Max(1,Mathf.RoundToInt(sw*scale/cols));
                int h=Mathf.Max(1,Mathf.RoundToInt(sh*scale/rows));
                for(int i=0;i<n;i++)
                {
                    var target=targets[i]=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32) {
                        name="Race P"+(i+1), filterMode=FilterMode.Bilinear, useMipMap=false
                    };
                    if(target.Create())continue;
                    // Even a very small card can fall back to direct drawing.
                    scaled=false;
                    ReleasePanels();
                    break;
                }
            }
            // Clear any unused quadrant. A screen camera is also needed
            // when every racing camera is drawing into a texture.
            if(!clearScreen)
            {
                clearScreen=Parent(new GameObject("Race backdrop"),world.transform).gameObject.AddComponent<Camera>();
                clearScreen.cullingMask=0;
                clearScreen.depth=-9;
                clearScreen.clearFlags=CameraClearFlags.SolidColor;
                clearScreen.backgroundColor=new Color32(12,30,69,255);
                clearScreen.allowHDR=clearScreen.allowMSAA=false;
            }
            clearScreen.enabled=scaled || n==3;
            for(int i=0;i<n;i++)
            {
                var camera=cameras[i];
                float x=(float)(i%cols)/cols, y=(float)(i/cols)/rows;
                panels[i]=new Rect(x,y,1f/cols,1f/rows);
                camera.targetTexture=targets[i];
                camera.rect=scaled ? new Rect(0,0,1,1) : new Rect(x,1-y-1f/rows,1f/cols,1f/rows);
                camera.aspect=(float)sw*rows/Mathf.Max(1,sh*cols);
                if(!sights[i])sights[i]=camera.gameObject.AddComponent<RaceSight>();
                sights[i].Configure(camera,range);
            }
            if(RaceGraphics.Stats)
                Debug.Log($"Graphics {RaceGraphics.Label} • {n} views • {cameras[0].pixelWidth}×{cameras[0].pixelHeight} each • {range} m • {JobsUtility.JobWorkerCount} job workers");
        }

        // Called before the native-resolution HUD, including over pause
        // and podium screens. Never rescale the UI or its input coordinates.
        internal void Present()
        {
            for(int i=0;i<viewCount;i++)
            {
                if(!targets[i])continue;
                var p=panels[i];
                GUI.DrawTexture(new Rect(p.x*Screen.width,p.y*Screen.height,p.width*Screen.width,p.height*Screen.height),
                    targets[i],ScaleMode.StretchToFill,false);
            }
        }

        void RecordStats(float dt)
        {
            if(!RaceGraphics.Stats || dt<=0)return;
            // The launch frame includes synchronous course and vehicle loading.
            if(!sampled){sampled=true;collections=GC.CollectionCount(0);return;}
            peakPuffs=Mathf.Max(peakPuffs,tireSmoke.particleCount);
            longestFrame=Mathf.Max(longestFrame,dt);
            if(dt>1f/30)slowFrames++;
            statsTime+=dt;
            statsFrames++;
            if(statsTime<5)return;
            int gc=GC.CollectionCount(0);
            Debug.Log($"Graphics {RaceGraphics.Label} • {statsFrames/statsTime:F1} fps • {1000*statsTime/statsFrames:F1} ms • " +
                $"worst {1000*longestFrame:F1} ms • {slowFrames} over 33.3 ms • {gc-collections} GC • tire smoke {tireSmoke.particleCount}, peak {peakPuffs}");
            collections=gc;
            statsFrames=peakPuffs=slowFrames=0;
            statsTime=longestFrame=0;
        }
    }
}
