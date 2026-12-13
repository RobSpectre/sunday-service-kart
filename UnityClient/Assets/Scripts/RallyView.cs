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
                    Box(Cocoa, side * 3.16f, -1.75f, .11f, .15f, 4.68f, .15f);
                    Box(Gold, side * 3.16f, 1.65f, .11f, .22f, .32f, .22f);
                }
                Box(Ink, 0, 0, .06f, 7.8f, 3.34f, .19f);
                Box(Milk, 0, 0, -.046f, 7.61f, 3.16f, .082f);
                Box(Rose, 0, .74f, -.101f, 7.38f, 1.44f, .065f);
                Label("NO DATA", Milk, .73f, -.15f, 6.8f, 1.06f);
                Label("CENTER", Ink, -.77f, -.11f, 6.64f, 1.11f);
            }, 0, 5.15f, .37f);
            var water = Part(node, "Farmers' water banner", () =>
            {
                Box(Ink, 0, 0, .017f, 2*half, 1.37f, .11f);
                Box(Ocean, 0, 0, -.064f, 2*half-.19f, 1.18f, .082f);
                Label("SAVE OUR WATER!", Milk, 0, -.122f, 10.39f, .826f);
                foreach (int s in Sides)
                {
                    Oval(Sky, s * 5.79f, -.115f, -.128f, .65f, .61f, .1f);
                    Tube(Sky, s * 5.79f, .171f, -.137f, .58f, .604f, 0, 0, .07f);
                    Oval(Milk, s * 5.69f, -.15f, -.389f, .16f, .2f, .073f);
                }
            }, 0, 1.02f, 1.19f);
            water.localRotation = Quaternion.Euler(0, 180, 0);
            var signs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int color = i == 0 ? 0x06765b : 0x782584;
                string line = i == 0 ? "FARMS" : "WATER";
                var pole = signs[i] = Part(node, "Farm placard " + line, () =>
                {
                    Box(Cocoa, 0, -1.12f, .13f, .11f, 3.31f, .126f);
                    Box(Ink, 0, 0, 0, 2.64f, 1.97f, .16f);
                    Box(color, 0, 0, -.089f, 2.49f, 1.81f, .091f);
                    Label(line, Milk, .401f, -.151f, 2.196f, .59f);
                    Label("FIRST", Gold, -.351f, -.151f, 2.184f, .59f);
                }, Sides[i] * 5.32f, 4.36f, .43f);
                pole.localRotation = Quaternion.Euler(0, 180, Sides[i]*8);
            }

            int[] shirts = { 0x007656, Rose, 0x63399d, 0xe57d21, Ocean };
            int[] skin = { Peach, 0x9b5835, 0xeeb379, 0x774020, 0xf39f62 };
            var marchers = new Transform[9];
            var fists = new Transform[9];
            var mouths = new Transform[9];
            for (int i = 0; i < marchers.Length; i++)
            {
                int n = i % shirts.Length, tone = skin[n], coat = shirts[n];
                var marcher = marchers[i] = Part(node, "Sharon march " + n, () =>
                {
                    foreach (int s in Sides)
                    {
                        Tube(Blue, s*.23f, .62f, 0, .41f, .87f);
                        Oval(Ink, s*.23f, .176f, .056f, .51f, .342f, .75f);
                    }
                    Oval(coat, 0, 1.28f, 0, 1.18f, 1.31f, 1);
                    Oval(tone, 0, 2.25f, 0, 1.37f, 1.38f, 1.24f);
                    Oval(n%2 == 0 ? Gold : Cocoa, 0, 2.78f, 0, 1.51f, .8f, 1.36f);
                    if (n%2 == 0)
                    {
                        Tube(0xdd8426, 0, 2.8f, 0, 1.46f, .17f);
                        Oval(Gold, 0, 2.71f, 0, 1.72f, .14f, 1.7f);
                    }
                    foreach (int s in Sides)
                    {
                        Oval(tone, s*.659f, 2.21f, 0, .194f, .33f, .244f);
                        Oval(Milk, s*.258f, 2.29f, .55f, .345f, .41f, .18f);
                        Oval(Ink, s*.215f, 2.266f, .636f, .14f, .237f, .072f);
                        Box(Cocoa, s*.231f, 2.49f, .627f, .41f, .08f, .10f, s*17);
                    }
                    Oval(tone, 0, 2.173f, .649f, .236f, .147f, .226f);
                }, (i-4)*1.422f, 0, i%2 == 0 ? -.21f : .193f);
                fists[i] = Part(marcher, "Rally fist "+n, () =>
                {
                    Tube(coat, 0, .38f, 0, .335f, .74f);
                    Oval(tone, 0, .85f, 0, .479f, .495f, .437f);
                    Oval(tone, -.19f, .807f, .13f, .25f, .35f, .237f);
                }, .5f, 1.52f, .28f);
                mouths[i] = Part(marcher, "Shout", () =>
                {
                    Oval(Ink, 0, 0, 0, .498f, .332f, .189f);
                    Oval(Rose, 0, -.075f, .065f, .316f, .107f, .082f);
                }, 0, 1.965f, .563f);
            }
            return a =>
            {
                float t = a.Pose, beat = Mathf.Sin(9*t);
                float reveal = Mathf.Clamp01(Mathf.Min(t, 5.8f-t)*3.5f);
                node.localScale = new Vector3(1, reveal, 1);
                banner.localRotation = Quaternion.Euler(0, 180, beat*2.2f);
                water.localPosition = new Vector3(0, 1.02f+.054f*beat, 1.19f);
                for (int i=0; i<2; i++)
                    signs[i].localRotation = Quaternion.Euler(0, 180, Sides[i]*(6+3*beat));
                for (int i=0; i<marchers.Length; i++)
                {
                    float chant = .5f + .5f*Mathf.Sin(9*t-i*.302f);
                    var pos = marchers[i].localPosition;
                    pos.y = .208f*chant*chant;
                    marchers[i].localPosition = pos;
                    marchers[i].localRotation = Quaternion.Euler(0, 7*beat, 6*chant-3);
                    fists[i].localRotation = Quaternion.Euler(18, 0, -24-55*chant);
                    mouths[i].localScale = new Vector3(1, .18f+chant, 1);
                }
            };
        }
    }
}
