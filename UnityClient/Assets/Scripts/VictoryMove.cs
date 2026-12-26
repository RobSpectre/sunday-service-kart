using System;
using UnityEngine;

namespace SundayServiceKart
{
    // A single timeline drives both the driver and any equipped buddy.
    // See victory.js for the authored channels, in degrees and centimetres.
    internal struct VictoryMove
    {
        [Serializable] sealed class Sheet { public Clip[] moves = null; }
        [Serializable] sealed class Clip
        {
            public float duration = 0;
            public Key[] keys = null;
        }
        [Serializable] sealed class Key
        {
            public float t = 0;
            public float[] left = null, right = null, head = null, kart = null, pet = null;
        }
        static Sheet sheet;

        internal Vector3 Left, Right, Head, Kart, Pet;
        internal float Bob, Flap, Joy;

        static Vector3 Blend(float[] a, float[] b, float t)
        {
            return new Vector3(Mathf.Lerp(a[0], b[0], t), Mathf.Lerp(a[1], b[1], t), Mathf.Lerp(a[2], b[2], t));
        }

        internal static bool TryAt(int driverId, float age, out VictoryMove move)
        {
            move = default;
            if (driverId < 6 || driverId >= SimRace.DriverCount) return false;
            if (sheet == null)
                sheet = JsonUtility.FromJson<Sheet>(Resources.Load<TextAsset>("VictoryMoves").text);

            var clip = sheet.moves[driverId - 6];
            float t = age % clip.duration;
            var keys = clip.keys;
            int next = 1;
            while (next < keys.Length && keys[next].t <= t) next++;
            bool loop = next == keys.Length;
            var a = keys[next - 1];
            var b = keys[loop ? 0 : next];
            float f = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.t, loop ? clip.duration : b.t, t));
            move.Left = Blend(a.left, b.left, f);
            move.Right = Blend(a.right, b.right, f);
            move.Head = Blend(a.head, b.head, f);
            move.Bob = Mathf.Lerp(a.head[3], b.head[3], f) * .01f;
            move.Kart = Blend(a.kart, b.kart, f);
            move.Pet = Blend(a.pet, b.pet, f);
            // Finish the spin upright without reversing at the loop seam.
            if (loop) move.Pet.z = Mathf.Lerp(a.pet[2], 360 * Mathf.Round(a.pet[2] / 360), f);
            move.Flap = Mathf.Lerp(a.pet[3], b.pet[3], f) * Mathf.Deg2Rad;
            move.Joy = Mathf.Lerp(a.pet[4], b.pet[4], f) * .01f;
            return true;
        }
    }
}
