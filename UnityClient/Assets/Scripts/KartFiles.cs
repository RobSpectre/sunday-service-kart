using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    static class KartFiles
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public const string Root = "WebFiles";
        public static byte[] ReadAllBytes(string path)
        {
            var file = Resources.Load<TextAsset>(path);
            if (!file) throw new FileNotFoundException(path);
            try { return file.bytes; }
            finally { Resources.UnloadAsset(file); }
        }
        public static string ReadAllText(string path) => System.Text.Encoding.UTF8.GetString(ReadAllBytes(path));
        public static Stream OpenRead(string path) => new MemoryStream(ReadAllBytes(path), false);
#else
        public static string Root => Application.streamingAssetsPath;
        public static byte[] ReadAllBytes(string path) => File.ReadAllBytes(path);
        public static string ReadAllText(string path) => File.ReadAllText(path);
        public static Stream OpenRead(string path) => File.OpenRead(path);
#endif
    }
}
