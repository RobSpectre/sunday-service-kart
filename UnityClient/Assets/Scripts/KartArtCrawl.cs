using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class KartArtInstance
    {
        // A four-point gait. Travel sets the stride so stopping also stops
        // the hands and knees. Only breathing continues while stationary.
        internal void Crawl(float steer, float travel, float pace, float time)
        {
            var d = driver;
            float phase = travel * 4.7f;
            float swing = Mathf.Sin(phase) * pace;
            float shift = Mathf.Cos(phase) * pace;
            float breath = Mathf.Sin(time * 4.8f);
            var body = d.transform;
            body.localPosition = new Vector3(-.064f * shift,
                .935f + .01f * breath + .027f * shift * shift, .441f);
            body.localRotation = Quaternion.Euler(67, -5 * swing, 4 * shift);
            d.head.localPosition = d.neck;
            d.head.localRotation = Quaternion.Inverse(body.localRotation) *
                Quaternion.Euler(9 + 3 * breath + 6 * swing * swing, 19 * steer, -5 * shift);
            d.CrawlSide(d.left, -1, -swing, -shift);
            d.CrawlSide(d.right, 1, swing, shift);
        }

        void CrawlSide(Limb side, float sign, float swing, float shift)
        {
            var rotation = transform.localRotation;
            var undo = Quaternion.Inverse(rotation);
            float height = transform.localPosition.y;
            float shoulderY = height + (rotation * side.arm.localPosition).y;
            float hipY = height + (rotation * side.thigh.localPosition).y;

            // Reach ahead on the swing, pull back with the palm planted.
            // Solve the two segment lengths in the tilted plane of the arm.
            // The glove centre is .317 forward and .045 up from its elbow.
            const float upper = .34f, lower = .3202f, glove = 8.08f;
            float rise = Mathf.Max(0, shift);
            float down = (shoulderY - .164f - .155f * rise * rise) / .9272f;
            float reach = .056f + .251f * swing;
            float bend = Mathf.Acos(Mathf.Clamp(
                (down * down + reach * reach - upper * upper - lower * lower) /
                (2 * upper * lower), -1, 1));
            float arm = Mathf.Atan2(down, reach) +
                Mathf.Atan2(lower * Mathf.Sin(bend), upper + lower * Mathf.Cos(bend));
            side.arm.localRotation = undo * Quaternion.Euler(0, 0, 22 * sign) *
                Quaternion.Euler(arm * Mathf.Rad2Deg, 0, 0);
            side.elbow.localRotation = Quaternion.Euler(glove - bend * Mathf.Rad2Deg, 0, 0);

            // The opposite knee comes forward as the hand reaches. Lift the
            // heel just enough for the toe to drag behind the lifted knee.
            float hip = 34 * swing;
            float kneeY = hipY - .4f * Mathf.Cos(hip * Mathf.Deg2Rad) * .985f;
            float shin = Mathf.Acos(Mathf.Clamp((kneeY - .405f) / .39f, -1, 1)) * Mathf.Rad2Deg;
            side.thigh.localRotation = undo * Quaternion.Euler(hip, -16 * sign, 10 * sign);
            side.shin.localRotation = Quaternion.Euler(shin - hip, 0, 0);
            side.shoe.localRotation = Quaternion.Euler(104 - shin + 14 * swing, 0, 0);
        }
    }
}
