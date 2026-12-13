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
            Debug.Log("Built " + destination);
        }

        [MenuItem("Sunday Service Kart/Validate content")]
        public static void Validate()
        {
            string assets = Application.streamingAssetsPath;
            for (int i = 0; i < 12; i++)
            {
                var path = Path.Combine(assets, "Routes", i + ".json");
                if (!File.Exists(path)) throw new BuildFailedException("Run npm run unity:prepare in the repository first.");
                var track = JsonUtility.FromJson<SimTrack>(File.ReadAllText(path));
                if (track.Id != i || track.Cuts.Length != 2 || track.Path.Length < 100)
                    throw new BuildFailedException("Invalid route " + i);
                if (!File.Exists(Path.Combine(assets,"KartArt","course"+i+".kart")))
                    throw new BuildFailedException("Missing artwork for course " + i);
                var sim = new SimRace(track, new [] { 0, 1, 2, 3 });
                var controls = new [] {1,1,1,1};
                for(int t=0;t<360;t++) sim.Step(controls);
                if (!(sim.Karts[0].Distance > 0)) throw new BuildFailedException("Grid stalled on course " + i);
            }
        }
    }
}
