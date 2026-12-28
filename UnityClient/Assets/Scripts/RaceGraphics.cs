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
        static int selected, detected, views=1;
        internal static bool Stats { get; private set; }
        internal static bool CustomWorkers { get; private set; }
        internal static bool Auto => selected == 0;
        internal static int Tier => Auto ? AutoTier(detected,views) : selected;
        internal static int AutoTier(int hardware,int count) =>
            count>=3 ? 1 : count==2 ? Math.Min(hardware,2) : hardware;
        internal static void SetViews(int count)
        {
            int previous=Tier;
            views=count;
            if(Tier!=previous)Apply();
        }
        internal static bool Fast => Tier == 1;
        internal static string Label => selected == 0 ? "Auto · " + Names[Tier] : Names[Tier];
        internal static string Hint => Auto ? "Adjusts to your screen, speed and player count" :
            Fast ? "720p racing, light scenery, contact shadows" :
            Tier == 2 ? "1080p racing, short shadows" : "Native resolution, full scenery and shadows";

        // A shared-memory Intel GPU can report half of system RAM as VRAM.
        // Check the adapter family before using that figure to enable MSAA
        // and cascaded shadows. Numbered Arc cards keep the usual VRAM rule.
        internal static int Detect(string name, int ram, int gpu, int processors)
        {
            string adapter = (name??"").ToLowerInvariant().Replace("(r)","").Replace("(tm)","");
            bool intel = adapter.Contains("intel") && (adapter.Contains("iris") ||
                adapter.Contains("hd graphics") || adapter.Contains("intel graphics") ||
                adapter.Contains("xe graphics") || adapter.Contains("arc graphics"));
            bool shared = adapter.Contains("radeon graphics") || adapter.Contains("radeon vega") ||
                adapter.Contains("radeon 680m") || adapter.Contains("radeon 780m") ||
                adapter.Contains("radeon 760m") || adapter.Contains("radeon 610m") ||
                adapter.Contains("custom gpu 0405") || adapter.Contains("custom gpu 0932");
            bool low = shared || (ram > 0 && ram <= 8192) || (gpu > 0 && gpu <= 2048) ||
                processors <= 4 || intel || adapter.Contains("llvmpipe") ||
                adapter.Contains("swiftshader") || adapter.Contains("basic render driver") ||
                adapter.Contains("softpipe") || adapter.Contains("virgl");
            if(!low && string.IsNullOrWhiteSpace(adapter))return 2;
            return low ? 1 : gpu >= 6144 ? 3 : 2;
        }

        internal static void Load()
        {
            views=1;
            detected = Detect(SystemInfo.graphicsDeviceName, SystemInfo.systemMemorySize,
                SystemInfo.graphicsMemorySize, SystemInfo.processorCount);
            selected = Mathf.Clamp(PlayerPrefs.GetInt(SaveKey,0),0,Names.Length-1);
#if UNITY_WEBGL && !UNITY_EDITOR
            detected = 1;
#else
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
#endif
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

    // Measure wall time over several frames, ignoring launch, pauses and
    // single hitches. Raise resolution much more slowly than we lower it.
    sealed class RaceResolution
    {
        int frames,late,spare,limit=5;
        float elapsed;
        internal int Step { get; private set; }
        // Once the minimum size is reached, avoid rebuilding identical
        // targets or making players wait through unused steps to recover.
        internal float Scale(float maximum,float minimum)
        {
            minimum=Mathf.Min(minimum,maximum);
            limit=0;
            while(limit<5 && maximum*Mathf.Pow(.82f,limit)>minimum)limit++;
            Step=Math.Min(Step,limit);
            return Mathf.Max(minimum,maximum*Mathf.Pow(.82f,Step));
        }
        internal void ResetWindow()
        {
            frames=late=spare=0;
            elapsed=0;
        }
        internal void Sample(float dt)
        {
            if(!(dt>0) || dt>.5f){ResetWindow();return;}
            frames++;
            elapsed+=dt;
            if(dt>.036f)late++;
            if(elapsed<1.4f || frames<12)return;
            spare=late==0 && elapsed<frames*.019f ? spare+1 : 0;
            if(late*2>=frames && Step<limit)Step++;
            if(spare>=6 && Step>0){Step--;spare=0;}
            elapsed=0;
            frames=late=0;
        }
    }

    sealed partial class RaceWorld
    {
        readonly RenderTexture[] targets = new RenderTexture[4];
        readonly Rect[] panels = new Rect[4];
        readonly RaceResolution resolution=new RaceResolution();
        int appliedTier, renderedWidth, renderedHeight, viewCount, appliedStep;
        bool renderingToPanels;
        Camera clearScreen;
        int savedWorkers;
        float statsTime, longestFrame;
        bool sampled;
        int statsFrames, peakPuffs, slowFrames, collections;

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
        // Separate targets keep each seat's viewport and aspect ratio intact.
        void ArrangeViews(int n)
        {
            int sw=Mathf.Max(1,Screen.width), sh=Mathf.Max(1,Screen.height);
            if (appliedTier==RaceGraphics.Tier && renderedWidth==sw && renderedHeight==sh &&
                viewCount==n && appliedStep==resolution.Step)
            {
                bool ready=true;
                if(renderingToPanels)
                    for(int i=0;i<n;i++)if(!targets[i] || !targets[i].IsCreated()){ready=false;break;}
                if(ready)return;
            }
            resolution.ResetWindow();
            ReleasePanels();
            ConfigureWorkers(n);
            renderedWidth=sw; renderedHeight=sh; viewCount=n; appliedTier=RaceGraphics.Tier;
            int cols=n>2 || (n==2 && sw>=sh*1.4f) ? 2 : 1;
            int rows=(n+cols-1)/cols;
            int budget=RaceGraphics.Fast ? 1280*720 : appliedTier==2 ? 1920*1080 : RaceGraphics.Auto ? 2560*1440 : 0;
            float pixels=(float)sw*sh;
            float scale=budget>0 ? Mathf.Min(1,Mathf.Sqrt(budget/pixels)) : 1;
            scale=Mathf.Min(scale,SystemInfo.maxTextureSize/Mathf.Max((float)sw/cols,(float)sh/rows));
            if(RaceGraphics.Auto)scale=resolution.Scale(scale,Mathf.Sqrt((n>1?960*540:640*360)/pixels));
            appliedStep=resolution.Step;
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
            renderingToPanels=scaled;
            clearScreen.enabled=scaled || n==3;
            for(int i=0;i<n;i++)
            {
                var camera=cameras[i];
                float x=(float)(i%cols)/cols, y=(float)(i/cols)/rows;
                panels[i]=new Rect(x,y,1f/cols,1f/rows);
                camera.targetTexture=targets[i];
                camera.rect=scaled ? new Rect(0,0,1,1) : new Rect(x,1-y-1f/rows,1f/cols,1f/rows);
                camera.aspect=(float)sw*rows/Mathf.Max(1,sh*cols);
                camera.farClipPlane=range;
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
                if(!targets[i] || !targets[i].IsCreated())continue;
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
