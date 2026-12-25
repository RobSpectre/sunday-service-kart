using UnityEngine;

namespace SundayServiceKart
{
    public static partial class KartArt
    {
        internal static GameObject Buddy(int id) => Load("buddy" + id);
    }

    // The same seven-joint character meshes and reactions as buddies.js.
    // Owned by the race root. KartArtInstance releases its shared model
    // on destruction, so rematches never accumulate invisible companions.
    internal sealed class BuddyView
    {
        static readonly float[] Amplitude = { .43f, .31f, .42f, .105f };
        static readonly float[] Tempo = { 1.18f, .86f, .96f, .73f };
        static readonly float[] Size = { .56f, .56f, .62f, .65f };
        readonly int id, seat;
        readonly float delay;
        readonly Transform model, left, right, tail, eyes, happy, glints;
        readonly MeshRenderer[] parts;
        int layer = -1, previous;
        bool airborne;
        float beat, last = float.NaN, collected = -10, lifted = -10, side = 1;

        internal BuddyView(Transform raceRoot, int id, int seat)
        {
            if (id < 0 || id >= Size.Length) return; // Off.
            this.id = id;
            this.seat = seat;
            beat = delay = id * 1.37f + seat * .61f;
            model = KartArt.Buddy(id).transform;
            model.SetParent(raceRoot, false);
            left = model.Find("wingL");
            right = model.Find("wingR");
            tail = model.Find("tail");
            eyes = model.Find("eyes");
            happy = model.Find("happy");
            glints = model.Find("glints");
            parts = model.GetComponentsInChildren<MeshRenderer>();
            foreach (var part in parts)
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            happy.gameObject.SetActive(false);
            glints.gameObject.SetActive(false);
        }

        static float Ease(float value, float lo, float hi)
            => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lo, hi, value));

        internal void Update(Transform kart, SimKart k, float time, int stars,
            bool parade = false, Camera camera = null, float paradeAge = 0)
        {
            if (!model) return;
            bool finish = parade || k.Finished >= 0;
            bool air = k.Air > 0;
            if (stars > previous) collected = time;
            if (air && !airborne) lifted = time;
            airborne = air;
            previous = stars;
            float dt = float.IsNaN(last) ? 0 : Mathf.Clamp(time - last, 0, .1f);
            last = time;

            // Use the owner's guide layer until all views share a parade camera.
            int target = parade ? 0 : 27 + seat;
            if (layer != target)
            {
                layer = target;
                foreach (var part in parts) part.gameObject.layer = layer;
            }
            const float Rad = Mathf.Rad2Deg;
            float pace = Mathf.Clamp01(k.Speed / 45);
            float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - collected) / .91f));
            float hop = Ease(time - lifted, 0, .68f);
            VictoryMove cue = default;
            bool paired = parade && VictoryMove.TryAt(k.Id, paradeAge, out cue);
            float joy = paired ? cue.Joy : finish ? .74f + .26f * Mathf.Sin(7 * time + delay) : pulse;
            float sway = Mathf.Sin(3.66f * time + delay);
            beat += dt * Tempo[id] * (7 + 8 * pace + 6 * joy);
            float flap = .045f + Amplitude[id] * Mathf.Sin(beat) + (paired ? cue.Flap : joy * .33f);
            float bank = .08f * sway - .11f * k.Turn;
            float dance = finish && !paired ? .19f * Mathf.Sin(8 * time + delay) : 0;
            // The art exporter reflects +X so left and right joints retain
            // their authored names but rotate with the opposite handedness.
            left.localRotation = Quaternion.Euler(0, Rad * .13f * Mathf.Cos(beat), Rad * (flap - dance));
            right.localRotation = Quaternion.Euler(0, -Rad * .13f * Mathf.Cos(beat), Rad * (-flap - dance));
            tail.localRotation = Quaternion.Euler(Rad * .25f * Mathf.Cos(beat * .49f), -Rad * .43f * sway, -Rad * dance);
            if (id == 3) tail.localScale = Vector3.one * (.89f + .14f * Mathf.Sin(beat) + .21f * joy);
            if (glints.gameObject.activeSelf != (joy > .12f)) glints.gameObject.SetActive(joy > .12f);
            glints.localScale = Vector3.one * (.69f + .45f * joy);
            glints.localRotation = Quaternion.Euler(0, 0, -Rad * .31f * Mathf.Sin(time * 5.5f + delay));
            if (happy.gameObject.activeSelf != (joy > .62f))
            {
                happy.gameObject.SetActive(joy > .62f);
                eyes.gameObject.SetActive(joy <= .62f);
            }
            float blink = Mathf.Pow(Mathf.Max(0, Mathf.Cos(time * 1.71f + delay)), 240);
            eyes.localScale = new Vector3(1, 1 - .94f * blink, 1);

            // Recover the centre of the kart through an airborne roll without
            // inheriting the flip or steering angle. Follow the shown pose.
            Vector3 at = kart.position;
            if (!parade && k.Chain > 0)
            {
                Vector3 pivot = Vector3.up * (1.06f * Mathf.Clamp01(k.Height * 2));
                at += kart.rotation * pivot - pivot;
            }
            at.y += 1.77f + .102f * sway + .236f * joy + .23f * Mathf.Sin(hop * Mathf.PI) + cue.Pet.y * .01f;
            float trail = .31f + .36f * pace;
            float size = Size[id], room = 1;
            Vector3 facing;
            if (camera && !parade)
            {
                facing = -camera.transform.forward;
                Vector3 view = camera.transform.InverseTransformPoint(at);
                float half = (view.z - trail) * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
                float edge = half * camera.aspect;
                if (side * view.x > .41f && edge - side * view.x < 2.24f) side *= -1;
                // Leave space for the wings and star glints throughout a roll.
                room = Mathf.Clamp01((edge - side * view.x - 1.48f) / 1.46f);
                size *= room * Ease(half, 1.21f, 2.84f);
            }
            else
            {
                side = 1;
                facing = parade ? kart.forward : -kart.forward;
            }
            if (model.gameObject.activeSelf != (size > .055f)) model.gameObject.SetActive(size > .055f);
            if (size <= .055f) return;
            facing.y = 0;
            facing.Normalize();
            float offset = side * (1.48f + room * (.34f + .073f * Mathf.Cos(time * 2 + delay) + .095f * joy)
                + cue.Pet.x * .01f);
            at += facing * trail + new Vector3(-facing.z, 0, facing.x) * offset;
            var angle = Quaternion.Euler(
                Rad * (-.227f + .061f * sway - .115f * joy),
                Rad * (Mathf.Atan2(facing.x, facing.z) + side * (.324f + .156f * Mathf.Cos(2 * time + delay))),
                -Rad * (bank + dance) - side * 360 * hop - cue.Pet.z);
            model.SetPositionAndRotation(at, angle);
            model.localScale = Vector3.one * (size * (1 + .117f * joy));
        }
    }
}
