using UnityEngine;

namespace SundayServiceKart
{
    // One component per model, no per-frame callbacks on scenery or pickups.
    public sealed class KartArtInstance : MonoBehaviour
    {
        internal System.Action release;
        Transform head, left, right;
        Transform[] wheels;
        int count;
        Vector3 neck;

        internal void Bind(Transform node)
        {
            if (node.name == "head") { head = node; neck = node.localPosition; }
            if (node.name == "arm")
            {
                if (node.localPosition.x < 0) left = node;
                else right = node;
            }
            if (node.name == "wheel")
            {
                if (wheels == null) wheels = new Transform[4];
                wheels[count++] = node;
            }
        }

        internal void Pose(float steer, float spin, float cheer)
        {
            if (!head) return;
            float beat = Time.time * 6f + neck.y;
            float wave = Mathf.Sin(beat * 1.8f);
            head.localPosition = neck + new Vector3(.1f * steer, .025f * Mathf.Sin(beat) + .17f * cheer, 0);
            head.localRotation = Quaternion.Euler(3f * Mathf.Sin(beat) - 14f * cheer,
                26f * steer + 5f * Mathf.Sin(beat * .58f) + 63f * cheer,
                -12f * steer + 10f * cheer * wave);
            left.localRotation = Quaternion.Euler(12f * steer, 0, 0);
            right.localRotation = Quaternion.Euler(-52f * cheer - 12f * steer,
                (74f + 14f * wave) * cheer, 39f * cheer);
            right.localScale = new Vector3(1, 1, 1 + .84f * cheer);
            for (int i = 0; i < count; ++i)
            {
                Transform w = wheels[i];
                w.localRotation = Quaternion.Euler(spin, w.localPosition.z > 0 ? 20f * steer : 0, 0);
            }
        }

        void OnDestroy()
        {
            release?.Invoke();
            release = null;
        }
    }
}
