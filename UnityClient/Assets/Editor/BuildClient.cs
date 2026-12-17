using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SundayServiceKart
{
    public static class BuildClient
    {
        [MenuItem("Sunday Service Kart/Build desktop player")]
        public static void Build()
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            string file;
            switch (target)
            {
                case BuildTarget.StandaloneLinux64: file = "Linux/SundayServiceKart.x86_64"; break;
                case BuildTarget.StandaloneWindows64: file = "Windows/SundayServiceKart.exe"; break;
                case BuildTarget.StandaloneOSX: file = "Mac/Sunday Service Kart.app"; break;
                default: throw new BuildFailedException("Select a desktop build target.");
            }
            Validate();
            var destination = Path.GetFullPath(Path.Combine("Builds", file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                target = target, scenes = new [] { "Assets/Scenes/Sunday.unity" },
                locationPathName = destination, options = BuildOptions.None
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Desktop build failed. See the Editor log.");
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(destination), "version.txt"),
                PlayerSettings.bundleVersion + "\n");
            Debug.Log("Built " + destination);
        }

        static void RequireFile(string path)
        {
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
                throw new BuildFailedException("Missing " + path + ". Run npm run unity:prepare before building.");
        }

        static void CheckLine(SimPoint[] line, int course, int minimum)
        {
            if (line == null || line.Length < minimum)
                throw new BuildFailedException("Missing route samples for course " + course);
            foreach (var p in line)
            {
                float sum = p.X + p.Y + p.Z + p.LeftY + p.RightY;
                if (float.IsNaN(sum) || float.IsInfinity(sum))
                    throw new BuildFailedException("Invalid road elevation on course " + course);
            }
        }

        [MenuItem("Sunday Service Kart/Validate content")]
        public static void Validate()
        {
            string assets = Application.streamingAssetsPath;
            foreach (string stem in new [] { "Call", "Credit", "Drive" })
                RequireFile(Path.Combine(Application.dataPath, "Resources", "Opening", stem + ".wav"));
            foreach (string stem in new [] { "Scab", "Water", "Wells", "Whose", "Farms" })
                RequireFile(Path.Combine(Application.dataPath, "Resources", "Plant", stem + ".wav"));
            foreach (int course in new [] { 2, 6, 7, 8 })
                RequireFile(Path.Combine(Application.dataPath, "Resources", "Encores", course + ".mp3"));
            RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Finales.png"));
            string art = Path.Combine(assets, "KartArt");
            for (int i = 0; i < SimRace.DriverCount; ++i)
                RequireFile(Path.Combine(art, "driver" + i + ".kart"));
            for (int i = 0; i < SimRace.VehicleCount; ++i)
            {
                RequireFile(Path.Combine(art, "vehicle" + i + ".kart"));
                RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Kart" + i + ".png"));
            }
            for (int i = 0; i < SimRace.ItemNames.Length; ++i)
            {
                RequireFile(Path.Combine(art, "item" + i + ".kart"));
                if (i>=16) RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Loot" + i + ".png"));
            }
            for (int i = 0; i < SimRace.CourseCount; i++)
            {
                var path = Path.Combine(assets, "Routes", i + ".json");
                RequireFile(path);
                var json = File.ReadAllText(path);
                var track = JsonUtility.FromJson<SimTrack>(json);
                if (track == null || track.Id != i || track.Cuts?.Length != 2 || !track.CrossSlope ||
                    !json.Contains("\"LeftY\"") || !json.Contains("\"RightY\""))
                    throw new BuildFailedException("Invalid route " + i + ". Run npm run unity:prepare to refresh edge heights.");
                CheckLine(track.Path, i, 100);
                if (track.GroundColumns < 2 || track.GroundRows < 2 ||
                    track.Terrain?.Length != track.GroundColumns * track.GroundRows ||
                    track.Surfaces == null || track.Surfaces.Length == 0)
                    throw new BuildFailedException("Missing terrain or surfaces on course " + i);
                foreach (var cut in track.Cuts) CheckLine(cut?.Path, i, 2);
                RequireFile(Path.Combine(art, "course" + i + ".kart"));
                RequireFile(Path.Combine(art, "audience" + i + ".json"));
                var sim = new SimRace(track, new [] { 0, 1, 2, 3 });
                var controls = new [] {1,1,1,1};
                for(int t=0;t<360;t++) sim.Step(controls);
                if (!(sim.Karts[0].Distance > 0)) throw new BuildFailedException("Grid stalled on course " + i);
            }
        }
    }
}
