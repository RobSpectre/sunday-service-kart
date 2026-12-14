using System;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class CrossingView
    {
        // Everyone faces the incoming field. Mesh labels face local -Z,
        // so each board is turned once, independently from the marchers.
        Action<SimActor> WaterRally(Transform node)
        {
            const int Sky = 0x42ddff, Ocean = 0x024bb2, Rose = 0xff374e;
            const float half = SimRace.RallyHalfWidth;
            var banner = Part(node, "Sharon rally headline", () =>
            {
                foreach (int side in Sides)
                {
                    Box(Cocoa, side * 3.16f, -1.75f, 0, .15f, 4.68f, .15f);
                    Box(Gold, side * 3.16f, 1.65f, 0, .22f, .32f, .22f);
                }
                Box(Ink, 0, 0, 0, 7.8f, 3.34f, .19f);
                Box(Milk, 0, 0, 0, 7.61f, 3.16f, .22f);
                Box(0xb00727, 0, .74f, 0, 7.38f, 1.44f, .25f);
                PlacardText("NO DATA", Milk, .73f, .142f, 6.8f, 1.1f);
                PlacardText("CENTERS", Ink, -.77f, .127f, 6.99f, 1.11f);
            }, 0, 5.15f, .37f);
            var water = Part(node, "Sharon blockade", () =>
            {
                Box(Ink, 0, 0, 0, 2*half, 1.37f, .11f);
                Box(Gold, 0, 0, 0, 2*half-.19f, 1.18f, .16f);
                PlacardText("STOP THE DATA CENTER", Ink, 0, .097f, 12.34f, .851f);
            }, 0, 1.02f, 1.19f);
            var signs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                bool google = i == 0;
                string line = google ? "FUCK" : "SAVE";
                string lower = google ? "GOOGLE" : "WATER";
                signs[i] = Part(node, "Farm placard " + line + " " + lower, () =>
                {
                    Box(Cocoa, 0, -1.12f, 0, .11f, 3.31f, .126f);
                    Box(Ink, 0, 0, 0, 3.54f, 2.37f, .16f);
                    Box(google ? 0xb00727 : 0x003f9a, 0, 0, 0, 3.36f, 2.18f, .21f);
                    PlacardText(line, Milk, .498f, .122f, 2.83f, .814f);
                    PlacardText(lower, google ? Gold : Sky, -.491f, .122f, 3.05f, .781f);
                }, Sides[i] * 6.31f, 4.36f, .43f);
            }

            int[] shirts = { 0x007656, Rose, 0x63399d, 0xe57d21, Ocean };
            int[] skin = { Peach, 0x9b5835, 0xeeb379, 0x774020, 0xf39f62 };
            var marchers = new Transform[9];
            var escape = new Escape[marchers.Length];
            var heads = new Transform[9];
            var boots = new Transform[18];
            var fists = new Transform[18];
            var mouths = new Transform[9];
            for (int i = 0; i < marchers.Length; i++)
            {
                int n = i % shirts.Length, tone = skin[n], coat = shirts[n];
                var marcher = marchers[i] = Part(node, "Sharon march " + n, () =>
                {
                    Oval(coat, 0, 1.28f, 0, 1.18f, 1.31f, 1);
                    Tube(Blue, 0, .84f, 0, .89f, .279f);
                }, (i-4)*1.422f, 0, i%2 == 0 ? -.21f : .193f);
                var head = heads[i] = Part(marcher, "Sharon face " + n, () =>
                {
                    Oval(tone, 0, 0.000f, 0, 1.37f, 1.38f, 1.24f);
                    Oval(n%2 == 0 ? Gold : Cocoa, 0, 0.530f, 0, 1.51f, .8f, 1.36f);
                    if (n%2 == 0)
                    {
                        Tube(0xdd8426, 0, 0.550f, 0, 1.46f, .17f);
                        Oval(Gold, 0, 0.460f, 0, 1.72f, .14f, 1.7f);
                    }
                    foreach (int s in Sides)
                    {
                        Oval(tone, s*.659f, -0.040f, 0, .194f, .33f, .244f);
                        Oval(Milk, s*.258f, 0.040f, .55f, .345f, .41f, .18f);
                        Oval(Ink, s*.215f, 0.016f, .636f, .14f, .237f, .072f);
                        Box(Cocoa, s*.231f, 0.240f, .627f, .41f, .08f, .10f, s*17);
                    }
                    Oval(tone, 0, -0.077f, .649f, .236f, .147f, .226f);
                }, 0, 2.25f, 0);
                for (int k = 0; k < 2; k++)
                {
                    int side = Sides[k];
                    boots[2*i+k] = Part(marcher, "Sharon boots", () =>
                    {
                        Tube(Blue, 0, -.327f, 0, .41f, .784f);
                        Oval(Ink, 0, -.736f, .056f, .51f, .342f, .75f);
                        Box(Milk, 0, -.71f, .39f, .28f, .061f, .096f);
                    }, side*.23f, .91f, 0);
                    fists[2*i+k] = Part(marcher, "Rally fist " + n + "/" + k, () =>
                    {
                        Tube(coat, 0, .38f, 0, .335f, .74f);
                        Oval(tone, 0, .85f, 0, .479f, .495f, .437f);
                        Oval(tone, -side*.19f, .807f, .13f, .25f, .35f, .237f);
                    }, side*.5f, 1.52f, .28f);
                }
                mouths[i] = Part(head, "Shout", () =>
                {
                    Oval(Ink, 0, 0, 0, .498f, .332f, .189f);
                    Oval(Rose, 0, -.075f, .065f, .316f, .107f, .082f);
                }, 0, -.285f, .563f);
            }
            return a =>
            {
                float t = race.Time, beat = Mathf.Sin(8*t);
                float run = CrossingStride(a,out float across);
                banner.gameObject.SetActive(!a.Startled);
                water.gameObject.SetActive(!a.Startled);
                float groupLook = LookAtField(race, node, out float rush);
                banner.localRotation = Quaternion.Euler(4*rush, 180, beat*3.7f);
                banner.localPosition = new Vector3(.15f*beat, 5.22f + .23f*beat, .37f);
                water.localPosition = new Vector3(0, 1.02f+.13f*beat, 1.19f);
                water.localRotation = Quaternion.Euler(8*rush,180,2.6f*Mathf.Sin(5*t));
                for (int i=0; i<2; i++)
                {
                    float pump = Mathf.Sin(8*t + i*2.17f);
                    signs[i].localRotation = Quaternion.Euler(9*rush,180+groupLook*7,-Sides[i]*(6+5*pump));
                }
                for (int i=0; i<marchers.Length; i++)
                {
                    float phase = t*8 - i*.41f;
                    float chant = .5f + .5f*Mathf.Sin(phase);
                    float step = (a.Startled ? 17*t : phase) + i*1.73f + across*1.4f;
                    float sway = Mathf.Cos(step);
                    float x = (i-4)*1.422f;
                    // The front rank ducks away from a passing kart.
                    float look = LookAtField(race,node,out float dodge,x);
                    var person = marchers[i];
                    person.localPosition = new Vector3(x + .097f*sway - .25f*look*dodge,
                        .21f*chant*chant, (i%2 == 0 ? -.21f : .193f) - .38f*dodge + .28f*run*sway);
                    person.localRotation = Quaternion.Euler(11*run-14*dodge,
                        12*across+8*sway+(i-4)*9*a.Retreat.Spread,5*sway+8*look*dodge);
                    BreakFormation(a,person,ref escape[i],i,x);
                    heads[i].localRotation = Quaternion.Euler(10-19*chant-9*dodge,
                        32*look - x*2 + 9*Mathf.Sin(t*3+i),-6*sway);
                    mouths[i].localScale = new Vector3(1, .19f+chant+.24f*dodge, 1);
                    for (int k=0; k<2; k++)
                    {
                        int side = Sides[k];
                        MarchStep(boots[2*i+k],side,step,run,across);
                        // Alternate high pumps and low sweeps across the line.
                        float pump = ((i+k)%2 == 0) ? chant : 1-chant;
                        fists[2*i+k].localRotation = Quaternion.Euler(
                            33 + 35*run*sway*side + 34*dodge, 0, -side*(16+98*pump));
                    }
                }
                for (int i=0; i<2; i++)
                {
                    // One carrier at either end of the central banner. The
                    // outside pair carries its smaller signs by the handles.
                    int side = Sides[i];
                    var carrier = fists[i == 0 ? 4 : 13];
                    if (a.Startled) carrier.localScale=Vector3.one;
                    else
                    {
                        var hand = carrier.parent.InverseTransformPoint(
                            banner.TransformPoint(-side*3.16f, -2.9f, 0)) - carrier.localPosition;
                        carrier.localRotation = Quaternion.FromToRotation(Vector3.up, hand);
                        carrier.localScale = new Vector3(1,Mathf.Clamp(hand.magnitude/.85f,.8f,1.65f),1);
                    }
                    var wrist = fists[i == 0 ? 0 : 17];
                    float pump = Mathf.Sin(8*t+i*2.17f);
                    wrist.localRotation = Quaternion.Euler(24,0,-side*(20-16*pump));
                    var sign = signs[i];
                    sign.localPosition = node.InverseTransformPoint(wrist.TransformPoint(0,.85f,0))
                        - sign.localRotation * new Vector3(0,-2.33f-.15f*pump,0);
                }
            };
        }
    }
}
