using System;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class CrossingView
    {
        // Each rigid part shares the same mesh and palette across the whole shift.
        enum CrewRole { Wave, Toss, Union }
        sealed class Crew
        {
            public Transform Body, Head, Hand, Tool, Cue;
        }
        Crew[] mechanics;
        const int Safety = 0xff791b, Lime = 0xd5f725, Navy = 0x153968;
        Crew Uniform(Transform node, CrewRole role, int i)
        {
            bool toss = role == CrewRole.Toss, picket = role == CrewRole.Union;
            int variant = i % 3;
            int skin = variant == 0 ? Peach : variant == 1 ? 0xac5734 : 0xe89a59;
            int vest = toss ? Safety : picket ? (variant == 1 ? Red : Blue) : Lime;
            int helmet = toss ? Red : picket ? (variant == 0 ? Milk : Gold) : Gold;
            var person = new Crew();
            var body = person.Body = Part(node, "Line vest " + vest, () =>
            {
                foreach (int s in Sides)
                {
                    Tube(Navy, .223f*s, .504f, 0, .409f, .657f, s*6);
                    Oval(Ink, .251f*s, .172f, .084f, .478f, .334f, .73f);
                    Oval(0x834320, .251f*s, .238f, .083f, .47f, .269f, .73f);
                }
                Tube(Navy, 0, .734f, 0, .978f, .43f);
                Tube(vest, 0, 1.179f, 0, 1.094f, .823f, 0, 0, .109f);
                Tube(Milk, 0, 1, 0, 1.078f, .1f);
                foreach (int s in Sides)
                {
                    Box(Milk, s*.298f, 1.251f, .424f, .099f, .662f, .062f, -s*5);
                    Box(Navy, s*.301f, 1.187f, .457f, .28f, .157f, .058f);
                }
                Box(Ink, 0, 1.165f, .517f, .05f, .765f, .064f);
                Oval(Navy, -.558f, 1.228f, .041f, .347f, .622f, .364f, -21);
                Oval(Milk, -.654f, .995f, .229f, .381f, .356f, .421f);
            });
            person.Head = Part(body, "Crew " + role + variant, () =>
            {
                Oval(skin, 0, 0, 0, 1.37f, 1.26f, 1.242f);
                foreach (int s in Sides)
                {
                    Oval(Navy, .633f*s, .034f, 0, .245f, .525f, .44f);
                    Oval(Safety, .697f*s, .034f, 0, .199f, .372f, .337f);
                    Oval(Milk, .253f*s, .046f, .55f, .37f, .381f, .145f);
                    Oval(Ink, .224f*s, .037f, .612f, .175f, .237f, .07f);
                    Oval(Milk, .19f*s, .095f, .651f, .054f, .074f, .033f);
                    Oval(Cocoa, .255f*s, .236f, .576f, .396f, .082f, .106f,
                        (toss ? 24 : picket ? 13 : -7)*s);
                }
                Oval(skin, 0, -.073f, .62f, .225f, .169f, .214f);
                Oval(Ink, 0, -.253f, .554f, picket ? .298f : .449f, .252f, .116f);
                if (!picket) Oval(Milk, 0, -.205f, .603f, .385f, toss ? .152f : .09f, .066f);
                Oval(0xf45959, 0, -.309f, .592f, .211f, .077f, .054f);
                Oval(helmet, 0, .531f, -.029f, 1.539f, 1.025f, 1.484f);
                Oval(helmet, 0, .36f, toss ? .62f : .116f, 1.618f, .149f, toss ? .966f : 1.725f);
                if (toss)
                {
                    Oval(Red, 0, 1.021f, 0, .171f, .093f, .171f);
                    Box(Red, 0, .654f, .572f, 1.155f, .461f, .276f);
                }
                else
                {
                    Box(helmet, 0, .853f, 0, .189f, .47f, 1.026f);
                    Oval(Navy, 0, .649f, .685f, .523f, .327f, .114f);
                    foreach (int s in Sides) Box(Milk, .094f*s, .656f, .747f, .213f, .063f, .035f, s*23);
                }
            }, 0, 2.091f, 0);
            if (toss)
            {
                var logo = Part(person.Head, "Red cap letters", () => Label("MAGA", Milk, 0, -.01f, 1.057f, .307f),
                    0, .65f, .718f);
                logo.localRotation = Quaternion.Euler(0, 180, 0);
            }
            person.Hand = Part(body, "Work glove", () =>
            {
                Tube(Navy, 0, .321f, 0, .333f, .712f);
                Tube(Gold, 0, .566f, 0, .366f, .13f);
                Oval(Milk, 0, .791f, 0, .428f, .5f, .367f);
                Oval(Milk, -.193f, .762f, .089f, .171f, .287f, .198f, 32);
            }, .487f, 1.44f, .045f);
            return person;
        }

        Action<SimActor> Waver(Transform node, int index)
        {
            var w = Uniform(node, CrewRole.Wave, index);
            return a =>
            {
                float swing = Mathf.Sin(9*a.Pose), sway = Mathf.Sin(4.5f*a.Pose);
                w.Head.localRotation = Quaternion.Euler(sway*7, swing*9, sway*8);
                w.Hand.localRotation = Quaternion.Euler(21 + sway*8, 0, -44 + swing*27);
                w.Body.localRotation = Quaternion.Euler(0, 6*sway, 4*sway);
                w.Body.localScale = new Vector3(1, 1 + .032f*swing, 1);
            };
        }

        // The flying tool uses the exact mesh held by the mechanic. Make this
        // once before freezing the palette, then reuse it for every throw.
        internal Transform Wrench(Transform parent) => Part(parent, "Chrome spanner", () =>
        {
            const int Edge = 0x6287ad;
            Box(Edge, 0, 0, 0, .232f, 1.33f, .155f);
            Box(Chrome, 0, 0, 0, .181f, 1.284f, .179f);
            Box(Blue, 0, -.081f, 0, .091f, .731f, .183f);
            for (int i = 0; i < 8; i++)
            {
                float a = i*Mathf.PI/4;
                Box(Chrome, Mathf.Sin(a)*.209f, -.658f + Mathf.Cos(a)*.209f, 0,
                    .22f, .145f, .18f, -45*i);
            }
            foreach (int s in Sides)
            {
                Box(Chrome, .142f*s, .568f, 0, .474f, .233f, .206f, 32*s);
                Box(Milk, .302f*s, .791f, 0, .177f, .406f, .205f, -9*s);
            }
        });

        void BuildFlightLine(SimRace sim)
        {
            mechanics = new Crew[sim.Hecklers.Length];
            for (int i = 0; i < mechanics.Length; i++)
            {
                var h = sim.Hecklers[i];
                var stand = Group(root, "Flight line", h.X, h.Y, h.Z);
                stand.localRotation = Quaternion.Euler(0, h.Yaw*Rad, 0);
                var w = mechanics[i] = Uniform(stand, CrewRole.Toss, i);
                w.Tool = Wrench(w.Hand);
                w.Tool.localPosition = new Vector3(0, 1.083f, .145f);
                w.Tool.localRotation = Quaternion.Euler(0, 0, -12);
                w.Cue = Part(stand, "Tool warning", () =>
                {
                    foreach (int s in Sides)
                    {
                        Stamp(PrimitiveType.Cube, Gold, Vector3.up*.024f, new Vector3(.285f,.08f,3.2f),
                            Quaternion.Euler(0, s*45, 0));
                        Box(Red, s*1.391f, 0, 0, .189f, .073f, 3);
                        Box(Red, 0, 0, s*1.391f, 3, .073f, .189f);
                    }
                });
                stand.gameObject.SetActive(false);
            }
        }

        void DrawFlightLine(SimRace sim, SimKart[] local)
        {
            for (int i = 0; i < mechanics.Length; i++)
            {
                var h = sim.Hecklers[i];
                var w = mechanics[i];
                bool visible = false;
                foreach (var k in local)
                    if ((k.X-h.X)*(k.X-h.X) + (k.Z-h.Z)*(k.Z-h.Z) < 150*150) { visible = true; break; }
                var stand = w.Body.parent.gameObject;
                if (stand.activeSelf != visible) stand.SetActive(visible);
                if (!visible) continue;
                float age = sim.Time - h.ThrowTime;
                float sway = Mathf.Sin(5*sim.Time+i);
                float arm = age < .5f ? Mathf.Lerp(112, 24, age*2) : Mathf.Lerp(24+sway*8, -85, h.Windup);
                w.Head.localRotation = Quaternion.Euler(-9*h.Windup, 7*sway, 5*sway);
                w.Hand.localRotation = Quaternion.Euler(arm, 0, -34);
                w.Tool.gameObject.SetActive(age > .94f);
                w.Cue.gameObject.SetActive(h.Windup > 0 || age < 1.32f);
                if (w.Cue.gameObject.activeSelf)
                    OnRoad(w.Cue, sim.Sample(h.Distance, h.Aim), .117f);
            }
        }

        Action<SimActor> Picket(Transform node)
        {
            const float half = SimRace.PicketHalfWidth;
            var line = Part(node, "Picket tape", () =>
            {
                Box(Ink, 0, 0, 0, half*2, .081f, .939f);
                for (int i = 0; i < 12; i++)
                    Stamp(PrimitiveType.Cube, Gold, new Vector3(i-half+.48f, .054f, 0),
                        new Vector3(.47f, .051f, .854f), Quaternion.Euler(0, 28, 0));
                foreach (int s in Sides) Box(Red, 0, .03f, s*.52f, half*2, .095f, .114f);
            }, 0, .104f, 1.244f);
            var people = new Crew[7];
            var signs = new Transform[3];
            string[] slogans = { "FAIR PAY", "UNION", "STRIKE!" };
            for (int i = 0; i < people.Length; i++)
            {
                people[i] = Uniform(node, CrewRole.Union, i);
                if (i%2 == 0) continue;
                string slogan = slogans[i/2];
                bool center = i == 3;
                var sign = signs[i/2] = Part(people[i].Body, "Placard " + slogan, () =>
                {
                    Box(Cocoa, -.875f, -.966f, 0, .113f, 2.062f, .093f);
                    Box(Ink, 0, 0, 0, 3.172f, 1.225f, .157f);
                    Box(center ? Red : Milk, 0, 0, -.023f, 3.059f, 1.105f, .152f);
                    Label(slogan, center ? Milk : Navy, 0, -.108f, 2.823f, .573f);
                    foreach (int s in Sides)
                        Box(center ? Milk : Red, 0, .44f*s, -.109f, 2.82f, .061f, .026f);
                }, 0, 3.919f, .196f);
            }
            var shout = Part(node, "Chant", () =>
            {
                Box(Ink, 0, -.61f, 0, .667f, .643f, .145f, 45);
                Box(Ink, 0, 0, 0, 3.248f, 1.492f, .184f);
                Box(Gold, 0, 0, -.038f, 3.094f, 1.334f, .165f);
                Label("SCAB!", Ink, 0, -.128f, 2.711f, .883f);
            }, 0, 5.91f, .181f);
            return a =>
            {
                float t = a.Pose;
                float lift = Mathf.Clamp01(Mathf.Min(t, 5.8f - t) * 3);
                node.localScale = new Vector3(1, lift, 1);
                line.localScale = new Vector3(1, 1, 1 + .091f*Mathf.Sin(12*t));
                float call = Mathf.Clamp01(Mathf.Min(t-.43f, 3.73f-t)*5);
                shout.localScale = Vector3.one * call * (1 + .093f*Mathf.Sin(12*t));
                shout.localRotation = Quaternion.Euler(0, 180, 6*Mathf.Cos(6*t));
                for (int i = 0; i < people.Length; i++)
                {
                    float beat = Mathf.Sin(10*t - i*.782f);
                    float stride = Mathf.Abs(Mathf.Sin(7*t+i*1.84f));
                    var w = people[i];
                    w.Body.localPosition = new Vector3((i-3)*1.713f, stride*.124f, i%2 == 0 ? .311f : -.235f);
                    w.Body.localRotation = Quaternion.Euler(0, beat*7, beat*3);
                    w.Head.localRotation = Quaternion.Euler(beat*11, -beat*7, beat*4);
                    w.Hand.localRotation = Quaternion.Euler(11, 0, i%2 == 0 ? -40+25*beat : -29);
                    if (i%2 == 1)
                        signs[i/2].localRotation = Quaternion.Euler(0, 180, 4*beat);
                }
            };
        }
    }
}
