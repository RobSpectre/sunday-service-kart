using System;
using UnityEditor;
using UnityEngine;

namespace SundayServiceKart
{
    // These long arrangements start on the green light or alternate mid-lap.
    // Decode as they play so starting one doesn't block a simulation tick to
    // decompress the whole song. Also applies to regenerated Ported assets.
    // Reading the file happens in the background, or the race stalls on it.
    sealed class RaceMusicImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Ported/soundtrack/", StringComparison.Ordinal) &&
                assetPath != "Assets/Resources/Ported/intro.mp3") return;

            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = true;
        }
    }
}
