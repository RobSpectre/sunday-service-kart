using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SundayServiceKart
{
    public static class BuildClient
    {
        [MenuItem("Sunday Service Kart/Build desktop player")]
        public static void Build() => Make(false);

        // The same game with the handling sliders behind the pause button. It
        // has its own name, so its saves and lap times stay out of the way.
        [MenuItem("Sunday Service Kart/Build tuning player")]
        public static void BuildTuning()
        {
            string name = PlayerSettings.productName;
            // Unity writes the settings out again, name and all, as it quits.
            const string settings = "ProjectSettings/ProjectSettings.asset";
            var before = File.ReadAllBytes(settings);
            EditorApplication.quitting += () => File.WriteAllBytes(settings,before);
            try
            {
                PlayerSettings.productName = name + " Tuning";
                Make(true);
            }
            finally { PlayerSettings.productName = name; }
        }

        // StreamingAssets are URLs on the web. Store each file as a binary
        // resource so course loading stays synchronous on every platform.
        const string WebFiles = "Assets/Resources/WebFiles";
        static void PrepareWebFiles()
        {
            foreach (string file in Directory.EnumerateFiles("Assets/StreamingAssets", "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".meta")) continue;
                string dest = WebFiles + file.Substring("Assets/StreamingAssets".Length) + ".bytes";
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(file, dest, true);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        static void Make(bool tuning)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                MakePlayer(tuning);
                return;
            }
            if (tuning) throw new BuildFailedException("Tuning requires a desktop target.");
            if (Directory.Exists(WebFiles)) throw new BuildFailedException("WebFiles must be absent before building.");
            var format = PlayerSettings.WebGL.compressionFormat;
            bool fallback = PlayerSettings.WebGL.decompressionFallback;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PrepareWebFiles();
                MakePlayer(false);
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = format;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                AssetDatabase.DeleteAsset(WebFiles);
            }
        }

        static void MakePlayer(bool tuning)
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            string file;
            switch (target)
            {
                case BuildTarget.StandaloneLinux64: file = "Linux/SundayServiceKart.x86_64"; break;
                case BuildTarget.StandaloneWindows64: file = "Windows/SundayServiceKart.exe"; break;
                case BuildTarget.StandaloneOSX: file = "Mac/Sunday Service Kart.app"; break;
                case BuildTarget.WebGL: file = "WebGL"; break;
                default: throw new BuildFailedException("Select a desktop or web build target.");
            }
            Validate();
            var destination = Path.GetFullPath(Path.Combine("Builds", tuning ? "Tuning" : "Paintball", file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                target = target, scenes = new [] { "Assets/Scenes/Sunday.unity" },
                locationPathName = destination, options = BuildOptions.None,
                extraScriptingDefines = tuning ? new [] { "SSK_TUNING" } : new string[0]
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Player build failed. See the Editor log.");
            File.WriteAllText(Path.Combine(target == BuildTarget.WebGL ? destination : Path.GetDirectoryName(destination), "version.txt"),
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

        static SimScenery CheckScenery(string art, int course)
        {
            string path = Path.Combine(art, "solids" + course + ".json");
            RequireFile(path);
            var data = JsonUtility.FromJson<SimScenery>(File.ReadAllText(path));
            if (data?.boxes == null || data.boxes.Length == 0 || data.boxes.Length % 8 != 0 ||
                data.parts == null || data.parts.Length % 2 != 0 || data.bluffs == null ||
                (course == 12 && data.bluffs.Length == 0))
                throw new BuildFailedException("Missing or stale collision export " + path);
            var kinds = new Dictionary<int,int>();
            int cars = 0;
            for (int i = 0; i < data.parts.Length; i += 2)
            {
                int box = data.parts[i], joint = data.parts[i+1];
                if (box < 0 || box >= data.boxes.Length/8 || joint < 1 || kinds.ContainsKey(joint))
                    throw new BuildFailedException("Invalid structure binding in " + path);
                int kind = (int)data.boxes[box*8+7];
                kinds.Add(joint,kind);
                if (kind == 2) cars++;
            }
            if ((course == 4 && cars != 79) || (course == 2 && cars != 2))
                throw new BuildFailedException("Missing destructible freight in " + path);
            // Read just the joint table before running a player build.
            using (var file = File.OpenRead(Path.Combine(art, "course" + course + ".kart")))
            using (var stream = new GZipStream(file, CompressionMode.Decompress))
            using (var reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt32() != 0x314b5353) throw new BuildFailedException("Expected SSK1 art");
                int count = reader.ReadInt32();
                for (int id = 0; id < count; id++)
                {
                    var name = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
                    reader.ReadSingle(); reader.ReadSingle(); reader.ReadSingle();
                    int expected = name.StartsWith("Break shop ",StringComparison.Ordinal) ? 1 :
                        name.StartsWith("Break boxcar ",StringComparison.Ordinal) ||
                        name.StartsWith("Break wagon ",StringComparison.Ordinal) ? 2 :
                        name.StartsWith("Break stall ",StringComparison.Ordinal) ? 3 : 0;
                    kinds.TryGetValue(id,out int actual);
                    if (actual != expected) throw new BuildFailedException("Structure joint mismatch " + path);
                    kinds.Remove(id);
                }
                if (kinds.Count != 0) throw new BuildFailedException("Missing structure joint in " + path);
            }
            return data;
        }

        [MenuItem("Sunday Service Kart/Validate content")]
        public static void Validate()
        {
            string assets = Application.streamingAssetsPath;
            var catalog = JsonUtility.FromJson<Roster>(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Ported", "Catalog.json")));
            if (catalog.Drivers.Length != SimRace.DriverCount || catalog.Courses.Length != SimRace.CourseCount)
                throw new BuildFailedException("Outdated driver or course catalog. Run npm run unity:prepare.");
            RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Finales.png"));
            RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Cosmo.png"));
            RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Tokyo.png"));
            RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "CloudCarnival.png"));
            RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "PumpkinParade.png"));
            foreach(var card in new[]{"Monaco","Spa","Shanghai","Suzuka","Interlagos"})
                RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", card + ".png"));
            RequireFile(Path.Combine(Application.dataPath, "Resources", "VictoryMoves.json"));
            RequireFile(Path.Combine(Application.dataPath, "Icon", "AppIcon.png"));
            RequireFile(Path.Combine(Application.dataPath, "Icon", "AppIconSmall.png"));
            RequireFile(Path.Combine(Application.dataPath, "Resources", "PawPals.json"));
            var portedMusic = Path.Combine(Application.dataPath, "Resources", "Ported");
            RequireFile(Path.Combine(portedMusic,"Zelda.bytes"));
            RequireFile(Path.Combine(portedMusic,"intro.mp3"));
            for(int i=0;i<12;i++)RequireFile(Path.Combine(portedMusic,"soundtrack",i+".mp3"));
            foreach(var clip in new[]{"ny-finish","gp-finish","encore-2","encore-6","encore-7","encore-8"})
                RequireFile(Path.Combine(portedMusic,"soundtrack",clip+".mp3"));
            for(int i=SimRace.Monaco;i<=SimRace.Interlagos;i++)
                foreach(var take in new[]{"","encore-"})
                    RequireFile(Path.Combine(portedMusic,"soundtrack",take+i+".mp3"));
            RequireFile(Path.Combine(Application.dataPath,"Resources","Toasty.mp3"));
            if(Directory.GetFiles(Application.dataPath,"*.mp3",SearchOption.AllDirectories).Length!=30)
                throw new BuildFailedException("Unexpected recordings in Paintball Party. Check the audio export.");
            string art = Path.Combine(assets, "KartArt");
            for (int i = 0; i < SimRace.DriverCount; ++i)
            {
                RequireFile(Path.Combine(art, "driver" + i + ".kart"));
                foreach(string panel in new [] { "Build", "Driver" })
                    RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", panel + i + ".png"));
                int home = SimDriver.HomeKart(i);
                if (!KartArt.OwnLivery(i, home)) continue;
                RequireFile(Path.Combine(art, "vehicle" + home + "-" + i + ".kart"));
                RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Livery" + i + ".png"));
            }
            for (int i = 0; i < SimRace.VehicleCount; ++i)
            {
                RequireFile(Path.Combine(art, "vehicle" + i + ".kart"));
                RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Kart" + i + ".png"));
            }
            for (int i = 0; i < 4; ++i)
            {
                RequireFile(Path.Combine(art, "buddy" + i + ".kart"));
                RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Buddy" + i + ".png"));
                RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Station" + i + ".png"));
            }
            for (int i = 0; i < 2; i++)
                RequireFile(Path.Combine(Application.dataPath, "Resources", "UI", "Prize" + i + ".png"));
            foreach (var plane in new[] { "aircraft0", "aircraft1", "airfield0", "airfield1" })
                foreach (var level in new[] { "", "-far" }) RequireFile(Path.Combine(art, plane + level + ".kart"));
            RequireFile(Path.Combine(art, "parachute0.kart"));
            RequireFile(Path.Combine(art, "item13.kart")); // Crate
            RequireFile(Path.Combine(art, "item15.kart")); // Coin
            for (int i = 0; i < SimRace.CourseCount; i++)
            {
                var path = Path.Combine(assets, "Routes", i + ".json");
                RequireFile(path);
                var json = File.ReadAllText(path);
                var track = JsonUtility.FromJson<SimTrack>(json);
                if (track == null || track.Id != i || track.Cuts?.Length != 2 || !track.CrossSlope ||
                    !json.Contains("\"LeftY\"") || !json.Contains("\"RightY\""))
                    throw new BuildFailedException("Invalid route " + i + ". Run npm run unity:prepare to refresh edge heights.");
                if (i >= 15 && (track.Landmarks?.Length != (i >= 18 ? 14 : 13) ||
                    Array.Exists(track.Landmarks, m => string.IsNullOrWhiteSpace(m.Name) ||
                        !(m.D >= 0 && m.D < track.Length) || m.Side < -1 || m.Side > 1)))
                    throw new BuildFailedException("Missing or invalid city tour on course " + i);
                CheckLine(track.Path, i, 100);
                if (track.GroundStep != 4 || track.GroundColumns < 2 || track.GroundRows < 2 ||
                    track.Terrain?.Length != track.GroundColumns * track.GroundRows ||
                    track.Surfaces == null || track.Surfaces.Length == 0)
                    throw new BuildFailedException("Missing terrain or surfaces on course " + i);
                foreach (var cut in track.Cuts) CheckLine(cut?.Path, i, 2);
                RequireFile(Path.Combine(art, "course" + i + ".kart"));
                RequireFile(Path.Combine(art, "audience" + i + ".json"));
                track.Scenery = CheckScenery(art, i);
                var sim = new SimRace(track, new [] { 6, 7, 8, 9 });
                var controls = new [] {1,1,1,1};
                for(int t=0;t<360;t++) sim.Step(controls);
                if (!(sim.Karts[0].Distance > 0)) throw new BuildFailedException("Grid stalled on course " + i);
            }
        }
    }
}
