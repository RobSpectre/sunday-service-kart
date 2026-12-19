using System;
using UnityEditor;
using UnityEngine;

namespace SundayServiceKart
{
    // These long arrangements start on the green light or alternate mid-lap.
    // Decode as they play so starting one doesn't block a simulation tick to
    // decompress the whole song. Also applies to regenerated Ported assets.
    sealed class RaceMusicImporter : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Ported/soundtrack/", StringComparison.Ordinal) &&
                !assetPath.StartsWith("Assets/Resources/Encores/", StringComparison.Ordinal)) return;

            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            importer.defaultSampleSettings = settings;
        }
    }
}
