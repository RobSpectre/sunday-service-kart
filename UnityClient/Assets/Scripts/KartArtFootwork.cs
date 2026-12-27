using UnityEngine;

namespace SundayServiceKart
{
    // Drivers on foot. The race decides the moves and these only draw them.
    public sealed partial class KartArtInstance
    {
        partial struct Limb
        {
            // Hips and shoulders also swing out to the side here.
            public void Reach(float amount, Vector3 hip, float knee, float ankle, Vector3 shoulder, float bend)
            {
                thigh.localRotation = Quaternion.Slerp(thigh.localRotation, Quaternion.Euler(hip), amount);
                shin.localRotation = Quaternion.Slerp(shin.localRotation, Quaternion.Euler(knee, 0, 0), amount);
                shoe.localRotation = Quaternion.Slerp(shoe.localRotation, Quaternion.Euler(ankle, 0, 0), amount);
                arm.localRotation = Quaternion.Slerp(arm.localRotation, Quaternion.Euler(shoulder), amount);
                elbow.localRotation = Quaternion.Slerp(elbow.localRotation, Quaternion.Euler(bend, 0, 0), amount);
            }
        }

        // The body turns towards the way it is running. With a blaster up,
        // the eyes stay on the sights.
        internal void RunPose(float phase, float pace, float side, float cheer, float sprint, bool aiming)
        {
            float turn = side * pace, twist = turn * (aiming ? 48 : 64);
            driver.Animate(-turn, phase, cheer, pace, sprint);
            var actor = driver.transform;
            actor.localRotation = Quaternion.Euler(0, twist, 0) * actor.localRotation * Quaternion.Euler(9 * sprint, 0, 0);
            driver.head.localRotation = Quaternion.Euler(-7 * sprint, aiming ? -twist : 0, 0) * driver.head.localRotation;
        }

        // Everybody jumps their own way. A long stride, a cannonball or a star.
        internal void LeapPose(int style, float amount, float rise)
        {
            if (amount <= 0) return;
            var d = driver;
            float top = 1 - Mathf.Min(1, Mathf.Abs(rise) * .8f);
            d.transform.localRotation *= Quaternion.Euler(-13 * rise * amount, 0, 0);
            if (style == 0)
            {
                d.left.Reach(amount, new Vector3(-83,0,0), 34 + 18*top, -12, new Vector3(118,-28,0), -22);
                d.right.Reach(amount, new Vector3(47,0,0), 38 + 31*top, 26, new Vector3(-31,24,0), -16);
            }
            else if (style == 1)
            {
                float hip = -72 - 39*top, knee = 83 + 39*top;
                d.left.Reach(amount, new Vector3(hip,0,-6), knee, -8, new Vector3(31,17,0), -43);
                d.right.Reach(amount, new Vector3(hip,0,6), knee, -8, new Vector3(31,-17,0), -43);
            }
            else
            {
                float spread = 19 + 43*top, bend = 25 * (1-top);
                d.left.Reach(amount, new Vector3(-7,0,-spread), bend, 14, new Vector3(-43,-71,0), -7);
                d.right.Reach(amount, new Vector3(-7,0,spread), bend, 14, new Vector3(-43,71,0), -7);
            }
            d.head.localRotation = Quaternion.Slerp(d.head.localRotation, Quaternion.Euler(-15*rise, 0, 0), amount * .7f);
        }

        // Knees soak up the landing.
        internal void LandPose(float give)
        {
            if (give <= 0) return;
            var d = driver;
            d.transform.localPosition += new Vector3(0, -.43f*give, .05f*give);
            d.transform.localRotation *= Quaternion.Euler(16*give, 0, 0);
            Crouch(d.left, -1);
            Crouch(d.right, 1);
            void Crouch(Limb limb, float side) => limb.Reach(give, new Vector3(-74,0,side*13), 97, -34,
                new Vector3(47,side*58,0), -24);
        }

        // Lean right back behind one straight leg, with the other knee up
        // and a glove on the ground. Half side-on, or the camera behind would
        // see nothing but a head. The blaster, if any, stays on target.
        internal void SlidePose(float amount, float age, float yaw)
        {
            if (amount <= 0) return;
            amount = Mathf.SmoothStep(0, 1, amount);
            var d = driver;
            yaw += 36;
            var way = Quaternion.Euler(0, yaw, 0);
            float shake = 2.4f * Mathf.Sin(age * 43) * Mathf.Clamp01(1 - age * 1.7f);
            var t = d.transform;
            t.localPosition = Vector3.Lerp(t.localPosition, way * new Vector3(0, .86f, -.5f), amount);
            t.localRotation = Quaternion.Slerp(t.localRotation, way * Quaternion.Euler(-63 + shake, 0, 9), amount);
            d.head.localRotation = Quaternion.Slerp(d.head.localRotation,
                Quaternion.Euler(50, Mathf.Clamp(-yaw, -60, 60), -8), amount);
            d.left.Reach(amount, new Vector3(-76,0,-9), 98, 12, new Vector3(151,-30,-22), -12);
            d.right.Reach(amount, new Vector3(-22 + shake,0,7), 3, -38, new Vector3(-29,66,0), -14);
        }

        // Flat out behind both elbows, dragging one knee and then the other
        // towards the kart. The head stays up to see how far it still is.
        internal void CrawlPose(float amount, float phase, float pace, float scramble, float time)
        {
            if (amount <= 0) return;
            amount = Mathf.SmoothStep(0, 1, amount);
            float s = Mathf.Sin(phase) * pace, c = Mathf.Cos(phase) * pace, breath = Mathf.Sin(time * 5) * (1-pace);
            var d = driver;
            var t = d.transform;
            t.localPosition = Vector3.Lerp(t.localPosition, new Vector3(.05f*s, .98f + .05f*Mathf.Abs(c) + .02f*breath, .12f), amount);
            t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(67 - 5*scramble, 9*s, -7*s), amount);
            d.head.localRotation = Quaternion.Slerp(d.head.localRotation, Quaternion.Euler(-49 + 4*breath, -7*s, 9*Mathf.Sin(time*2.3f)), amount);
            Paw(d.left, -1, s, c);
            Paw(d.right, 1, -s, -c);
            void Paw(Limb limb, float side, float swing, float lift)
            {
                float reach = Mathf.Max(0, lift);
                limb.Reach(amount, new Vector3(-66 - 31*swing, 0, side*(9 + 7*reach)), 92 + 14*reach, 32,
                    new Vector3(-9 + 34*swing - 24*reach, side*(9 + 15*reach), 0), -13 - 32*reach);
            }
        }

        // Chin in, knees up and once round over the shoulder.
        internal void RollPose(float u, float yaw)
        {
            u = Mathf.Clamp01(u);
            float tuck = Mathf.SmoothStep(0, 1, Mathf.Min(u, 1-u) * 6), shoulder = Mathf.Sin(u * Mathf.PI);
            float turn = 360 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, .95f, u));
            var d = driver;
            var t = d.transform;
            t.localRotation = Quaternion.Euler(0, yaw*tuck, 0) * Quaternion.Euler(turn, 0, -23*shoulder) *
                Quaternion.Slerp(t.localRotation, Quaternion.identity, tuck);
            t.localPosition = Vector3.Lerp(t.localPosition,
                Vector3.up*(1.12f + .15f*shoulder) + t.localRotation*new Vector3(0,.45f,-.09f), tuck);
            d.head.SetLocalPositionAndRotation(d.head.localPosition + new Vector3(0,-.2f,.1f)*tuck,
                Quaternion.Slerp(d.head.localRotation, Quaternion.Euler(28,0,-12), tuck));
            d.left.Reach(tuck, new Vector3(-116,0,0), 133, -23, new Vector3(14,45,-14), -81);
            d.right.Reach(tuck, new Vector3(-102,0,0), 125, -21, new Vector3(3,-38,20), -70);
        }

        // Hug the blaster for a roll, or it would point everywhere at once.
        internal void HugPaint(Transform prop)
        {
            var t = driver.transform;
            prop.SetPositionAndRotation(t.TransformPoint(.06f,-.07f,.45f), t.rotation * Quaternion.Euler(0,-74,-38));
            driver.previousCheer = -1;
        }
    }
}
