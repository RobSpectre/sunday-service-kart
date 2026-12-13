using UnityEngine;

namespace SundayServiceKart
{
    // One component per loaded model. Only active racers receive pose updates.
    public sealed class KartArtInstance : MonoBehaviour
    {
        internal System.Action release;
        KartArtInstance driver;
        Transform head;
        Transform[] wheels;
        int count;
        Vector3 neck;
        Limb left, right;
        bool running;
        float reach;

        struct Limb
        {
            public Transform arm, elbow, thigh, shin, shoe;

            public void Rig(bool runner)
            {
                // Archive pivots are in character space. Parent the chains
                // while the actor is still at the origin and at unit scale.
                elbow.SetParent(arm, true);
                shin.SetParent(thigh, true);
                shoe.SetParent(shin, true);
                thigh.gameObject.SetActive(runner);
            }

            public void Stride(float s, float c, float pace, float lean, float cheer)
            {
                // Mid-stance, push-off, heel recovery, then reach. Knees flex
                // hardest on recovery and the shoe rolls up after toe-off.
                float lift = Mathf.Max(0, .7071f * (s - c));
                float hip = (43 * s - 11) * pace;
                float knee = (18 + 83 * lift * lift) * pace;
                float toe = Mathf.Clamp(hip + knee - 12 * pace, -12, 74);
                thigh.localRotation = Quaternion.Euler(hip - lean, 0, 0);
                shin.localRotation = Quaternion.Euler(knee, 0, 0);
                shoe.localRotation = Quaternion.Euler(toe - hip - knee, 0, 0);

                // Counter-swing the arm opposite its corresponding foot.
                float swing = 80 - 47 * pace * s;
                arm.localRotation = Quaternion.Euler(Mathf.Lerp(swing, -41, cheer), 33 * cheer, 0);
                elbow.localRotation = Quaternion.Euler((-19 - 62 * pace + 9 * s * pace) * (1 - cheer), 0, 0);
            }
        }

        internal void Bind(Transform node)
        {
            ref Limb side = ref (node.localPosition.x < 0 ? ref left : ref right);
            switch (node.name)
            {
                case "head": head = node; neck = node.localPosition; break;
                case "arm": side.arm = node; break;
                case "elbow": side.elbow = node; break;
                case "thigh": side.thigh = node; break;
                case "shin": side.shin = node; break;
                case "shoe": side.shoe = node; break;
                case "wheel":
                    if (wheels == null) wheels = new Transform[4];
                    wheels[count++] = node;
                    break;
            }
        }

        internal void Attach(GameObject actor, Transform seat, bool runner, bool combine)
        {
            driver = actor.GetComponent<KartArtInstance>();
            driver.running = runner;
            driver.reach = combine ? .95f : 1;
            driver.left.Rig(runner);
            driver.right.Rig(runner);
            actor.name = "Driver";
            actor.transform.SetParent(seat, false);
            // The combine is reduced to 84% in the chassis export.
            if (combine) actor.transform.localScale = Vector3.one * .84f;
        }

        internal void Pose(float steer, float spin, float cheer, float pace)
        {
            for (int i = 0; i < count; ++i)
            {
                Transform w = wheels[i];
                w.localRotation = Quaternion.Euler(spin, w.localPosition.z > 0 ? 20f * steer : 0, 0);
            }
            if (driver) driver.Animate(steer, spin, cheer, pace);
        }

        void Animate(float steer, float spin, float cheer, float pace)
        {
            float beat = Time.time * 6f + neck.y;
            float wave = Mathf.Sin(beat * 1.8f);
            float nod = 3f * Mathf.Sin(beat) - 14f * cheer;
            float tilt = -12f * steer + 10f * cheer * wave;
            float yaw = 26f * steer + 5f * Mathf.Sin(beat * .58f) + 63f * cheer;
            head.localPosition = neck + new Vector3(.1f * steer, .025f * Mathf.Sin(beat) + .1f * cheer, 0);
            if (running)
            {
                float phase = spin * Mathf.Deg2Rad;
                float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
                float lean = 10 * pace;
                float bounce = pace * (.119f * s * s - .028f);
                transform.localPosition = new Vector3(.038f * c * pace, 1.957f + bounce, .17f * pace);
                transform.localRotation = Quaternion.Euler(lean, -7 * s * pace, -6 * steer * pace);
                head.localRotation = Quaternion.Euler(nod - lean + 4 * s * s * pace, yaw + 5 * s * pace, tilt);
                left.Stride(s, c, pace, lean, 0);
                right.Stride(-s, -c, pace, lean, cheer);
            }
            else
            {
                head.localRotation = Quaternion.Euler(nod, yaw, tilt);
                left.arm.localRotation = Quaternion.Euler(12f * steer, 0, 0);
                right.arm.localRotation = Quaternion.Euler(-52f * cheer - 12f * steer,
                    (74f + 14f * wave) * cheer, 39f * cheer);
                right.elbow.localRotation = Quaternion.Euler(-39 * cheer, 0, 0);
                left.arm.localScale = new Vector3(1, 1, reach);
                right.arm.localScale = new Vector3(1, 1, reach + .54f * cheer);
            }
        }

        void OnDestroy()
        {
            release?.Invoke();
            release = null;
        }
    }
}
