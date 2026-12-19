using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    public sealed partial class CrossingView
    {
        static void OnRoad(Transform marker, SimPose p, float lift, float yaw = 0)
        {
            Quaternion tilt = Quaternion.Euler(p.Pitch * Rad, p.Yaw * Rad, p.Roll * Rad);
            marker.SetPositionAndRotation(new Vector3(p.X, p.Y + lift, p.Z), tilt * Quaternion.Euler(0, yaw, 0));
        }

        Action<SimActor> KartThief(Transform node)
        {
            const int Orange = 0xff6b24, Denim = 0x394372;
            var body = Part(node, "Bandit stripes", () =>
            {
                Oval(Ink, 0, 1.04f, 0, .93f, 1.09f, .72f);
                for (int j = 0; j < 3; j++)
                    Tube(Milk, 0, .804f + j * .216f, 0, j == 1 ? .945f : .858f, .119f);
                Tube(Denim, 0, .64f, 0, .813f, .193f);
                Box(Gold, 0, .648f, .407f, .221f, .139f, .042f);
                Tube(Orange, 0, 1.415f, 0, .798f, .22f);
                Oval(Orange, 0, 1.314f, -.45f, .297f, .18f, .433f);
            });
            var head = Part(body, "Bandit mask", () =>
            {
                Oval(Peach, 0, 0, 0, 1.159f, 1.09f, 1.038f);
                Oval(Ink, 0, .066f, .047f, 1.211f, .495f, 1.097f);
                Oval(Orange, 0, .387f, -.016f, 1.154f, .62f, 1.09f);
                Tube(0xdc362f, 0, .328f, 0, 1.208f, .169f);
                Tube(Gold, 0, .339f, 0, 1.211f, .043f);
                foreach (int s in Sides)
                {
                    Oval(Milk, .225f * s, .048f, .544f, .318f, .302f, .156f, 16 * s);
                    Oval(Ink, .194f * s, .042f, .604f, .137f, .202f, .111f);
                    Oval(Milk, .156f * s, .097f, .666f, .056f, .068f, .031f);
                    Oval(0x88352b, s * .526f, -.172f, -.016f, .17f, .207f, .162f);
                }
                Oval(0xeb7541, 0, -.091f, .583f, .196f, .159f, .158f);
                Oval(Ink, -.018f, -.259f, .443f, .435f, .241f, .105f, 9);
                Oval(Milk, -.017f, -.231f, .479f, .36f, .13f, .067f, 9);
            }, 0, 1.87f, 0);
            var hands = new Transform[2];
            var feet = new Transform[2];
            for (int k = 0; k < 2; k++)
            {
                hands[k] = Part(body, "Bandit sleeve", () =>
                {
                    Tube(Denim, 0, -.271f, 0, .281f, .6f);
                    Tube(Milk, 0, -.366f, 0, .291f, .13f);
                    Oval(Ink, 0, -.661f, .046f, .389f, .415f, .417f);
                    Oval(Ink, 0, -.6f, .206f, .186f, .19f, .185f);
                }, .425f * Sides[k], 1.335f, 0);
                feet[k] = Part(body, "Bandit sneakers", () =>
                {
                    Tube(Denim, 0, -.27f, 0, .324f, .516f);
                    Oval(Orange, 0, -.548f, .088f, .336f, .278f, .576f);
                    Oval(Milk, 0, -.654f, .095f, .37f, .134f, .588f);
                }, .204f * Sides[k], .71f, 0);
            }
            var cue = Part(node, "Getaway arrow", () =>
            {
                // Both the warning and the road paint occupy the original
                // target lane. The arrow points away from the approach.
                Box(Ink, 0, 2.58f, 0, 1.41f, 1.41f, .142f, 45);
                Box(Gold, 0, 2.58f, -.09f, 1.284f, 1.284f, .13f, 45);
                Tube(Ink, 0, 2.726f, -.179f, .28f, .688f, 0, 0, -.28f);
                Oval(Ink, 0, 2.169f, -.184f, .269f, .271f, .102f);
                foreach (int side in Sides)
                {
                    Box(Orange, side * 1.32f, 0, 0, .217f, .057f, 4.16f);
                    Box(Gold, 0, 0, side * 2, 2.89f, .065f, .246f);
                    for (int j = -1; j <= 1; j++)
                        Stamp(PrimitiveType.Cube, Gold, new Vector3(j * .73f, .029f, side * .478f),
                            new Vector3(1.32f, .076f, .295f), Quaternion.Euler(0, side * 46, 0));
                }
            });
            GameObject kart = null;
            bool lightModels = RaceGraphics.Fast;
            Vector3 seat = Vector3.zero;
            int chassis = -1, fitted = -1;
            return a =>
            {
                float t = a.Startled ? race.Time : a.Pose;
                bool warned = a.Phase == GrabPhase.Approach;
                bool escaping = a.Phase == GrabPhase.Escape;
                bool missed = a.Phase == GrabPhase.Miss;
                cue.gameObject.SetActive(warned);
                if (warned)
                {
                    OnRoad(cue, race.Sample(a.Home, a.AimLane), .095f);
                    cue.localScale = new Vector3(a.Side, 1 + .074f * Mathf.Sin(t * 16), 1);
                }
                if (escaping && chassis != a.TakenVehicle)
                {
                    if (kart) { kart.SetActive(false); Object.Destroy(kart); }
                    chassis = a.TakenVehicle;
                    kart = KartArt.BuildVehicle(-1, chassis, lightModels);
                    kart.transform.SetParent(node, false);
                    fitted = -1;
                }
                if (escaping && fitted != a.TakenSetup.Code)
                {
                    var rig = kart.GetComponent<KartArtInstance>();
                    rig.Fit(chassis, a.TakenSetup);
                    fitted = a.TakenSetup.Code;
                    seat = kart.transform.Find("seat").localPosition;
                }
                if (kart) kart.SetActive(escaping);
                float watch = LookAtField(race,node,out float near);
                float bob = Mathf.Sin(t * (warned || missed || a.Startled ? 17 : 6));
                if (escaping)
                {
                    float scale = chassis == 0 ? .84f : 1;
                    float fade = Mathf.Clamp01((2.68f - t) * 3.2f);
                    kart.transform.localScale = Vector3.one * fade;
                    KartArt.Pose(kart, a.Side * .42f, t * 1270, 0);
                    body.localPosition = (seat - Vector3.up * (1.574f * scale)) * fade;
                    body.localScale = Vector3.one * (scale * fade);
                    body.localRotation = Quaternion.Euler(9 + 3*bob, 0, -6 * a.Side + 4*bob);
                    head.localRotation = Quaternion.Euler(-9, a.Side * 92 * Mathf.Clamp01(1 - t), bob * 7);
                }
                else
                {
                    float crouch = warned ? Mathf.Clamp01(1 - Mathf.Abs(t - .37f) * 3) : 0;
                    float trip = missed ? Mathf.Clamp01(1 - Mathf.Abs(t - .178f) * 4) : 0;
                    float lean = warned || missed || a.Startled ? 14 : 3;
                    body.localScale = Vector3.one * 1.13f;
                    body.localPosition = new Vector3(0, .123f * Mathf.Abs(bob) - .196f * crouch, .08f * bob);
                    body.localRotation = Quaternion.Euler(lean + 12 * crouch - 31 * trip, 0, bob * 5 + trip * 38 * a.Side);
                    head.localRotation = Quaternion.Euler(-lean-12*crouch, 26*watch + 12*Mathf.Sin(t*4), 7*bob);
                }
                for (int i = 0; i < 2; i++)
                {
                    int s = Sides[i];
                    feet[i].gameObject.SetActive(!escaping);
                    float stride = s * bob * (warned || missed || a.Startled ? 48 : 10);
                    feet[i].localRotation = Quaternion.Euler(stride, 0, 11 * s);
                    float reach = warned ? Mathf.Clamp01(1 - a.Warning * 2.5f) : 0;
                    float swing = escaping ? -74 + s*9*bob : Mathf.Lerp(-stride - 29, -101, reach);
                    if (a.Phase == GrabPhase.Watching)
                        swing -= 31 + s*24*bob + 20*near;
                    hands[i].localRotation = Quaternion.Euler(swing, 0, s * (missed ? 84 : 19));
                }
            };
        }

        // The acoustic guitar, picking arm and boots are separately posed.
        // The music notes show the exact swath that awards the speed bonus.
        Action<SimActor> Guitarist(Transform node)
        {
            const int Tan = 0xdf8747, Leather = 0x96462b;
            var torso = Part(node, "Street musician", () =>
            {
                Oval(Tan, 0, 1.105f, 0, .963f, 1.004f, .693f);
                Tube(0xffffff, 0, .788f, 0, .908f, .317f, 0, 0, .083f);
                Tube(Blue, 0, .906f, 0, .881f, .076f);
                Tube(Red, 0, .835f, 0, .914f, .04f);
                Tube(Red, 0, 1.49f, 0, .732f, .177f);
                Oval(Red, -.395f, 1.448f, 0, .36f, .208f, .2f, -34);
                Box(Leather, -.165f, 1.311f, .307f, .109f, .667f, .078f, 37);
            });
            var head = Group(torso, "Hat tip", 0, 1.48f, 0);
            Part(head, "Busker", () =>
            {
                Oval(0x743515, 0, 1.923f, -.143f, 1.211f, 1.044f, .868f);
                Oval(Peach, 0, 1.915f, 0, 1.085f, 1.04f, .977f);
                foreach (int s in Sides)
                {
                    Oval(Ink, s * .225f, 1.969f, .418f, .451f, .286f, .173f, s * 8);
                    Oval(0x62bdda, s * .231f, 2.017f, .489f, .217f, .066f, .047f, 22);
                    Oval(Leather, s * .147f, 1.78f, .459f, .295f, .096f, .101f, -s * 16);
                    Oval(Gold, s * .738f, 2.364f, 0, .491f, .112f, .899f, s * 20);
                }
                Box(Ink, 0, 1.95f, .478f, .173f, .064f, .072f);
                Oval(Tan, 0, 1.87f, .472f, .182f, .127f, .183f);
                Oval(Milk, 0, 2.294f, 0, 1.91f, .161f, 1.505f);
                Tube(Milk, 0, 2.543f, 0, 1.19f, .517f, 0, 0, .232f);
                Tube(Leather, 0, 2.432f, 0, 1.156f, .142f, 0, 0, .08f);
                Oval(Gold, 0, 2.44f, .577f, .227f, .211f, .058f);
            },0,-1.48f,0);
            var mouth = Part(head,"Singing cowboy", () => Oval(Ink,0,0,0,.206f,.147f,.092f),0,.201f,.427f);
            var guitar = Part(torso, "Maple guitar", () =>
            {
                foreach (int s in Sides)
                {
                    float diameter = s < 0 ? .787f : .601f;
                    Oval(Leather, s * .221f, 0, 0, .714f, diameter, .238f);
                    Oval(0xffc254, s * .221f, 0, .074f, .697f, diameter - .046f, .128f);
                }
                Tube(Cocoa, .051f, 0, .143f, .286f, .043f, 0, 90);
                Tube(Ink, .051f, 0, .175f, .229f, .037f, 0, 90);
                Box(Cocoa, .768f, 0, .142f, 1.022f, .162f, .088f);
                Box(Leather, 1.391f, 0, .138f, .282f, .225f, .103f);
                Box(Ink, -.296f, 0, .163f, .074f, .256f, .072f);
                for (int k = 0; k < 10; k++) Box(Chrome, .36f + k * .087f, 0, .19f, .012f, .156f, .028f);
                for (int k = -1; k <= 1; k++) Box(Milk, .512f, k * .042f, .214f, 1.624f, .01f, .012f);
                foreach (int s in Sides)
                    for (int k = 0; k < 3; k++) Tube(Chrome, 1.303f + k * .089f, s * .134f, .134f, .064f, .086f);
                Oval(Peach, .991f, -.058f, .163f, .277f, .269f, .206f);
            }, -.19f, 1.16f, .376f);
            var strum = Part(torso, "Picking hand", () =>
            {
                Oval(Tan, -.042f, -.096f, .091f, .274f, .454f, .423f, -18);
                Oval(Peach, .077f, -.188f, .365f, .232f, .232f, .518f, 0, 23);
                Oval(Peach, .227f, -.244f, .554f, .272f, .269f, .197f);
            }, -.476f, 1.409f, .099f);
            var fret = Part(torso, "Fret hand", () =>
                Oval(Tan, .204f, -.021f, .246f, .278f, .268f, .716f, 0, 6), .395f, 1.332f, .037f);
            var legs = new Transform[2];
            for (int i = 0; i < 2; i++)
                legs[i] = Part(torso, "Cowboy boot", () =>
                {
                    Tube(Tan, 0, -.156f, 0, .295f, .348f);
                    Tube(Leather, 0, -.443f, 0, .338f, .422f, 0, 0, -.154f);
                    Tube(Milk, 0, -.256f, 0, .397f, .064f);
                    Oval(Leather, 0, -.57f, .119f, .363f, .223f, .608f);
                    Oval(Ink, 0, -.681f, .098f, .397f, .08f, .636f);
                }, Sides[i] * .229f, .704f, 0);
            var stage = Part(node, "Encore zone", () =>
            {
                Oval(0x652cba, 0, 0, 0, 4.297f, .084f, 3.85f);
                Oval(0x13e6d8, 0, .027f, 0, 4.081f, .082f, 3.61f);
                Oval(0x7226af, 0, .061f, 0, 3.742f, .079f, 3.393f);
                for (int j = 0; j < 9; j++)
                    Box(j % 2 == 1 ? Gold : Milk, (j - 4) * .314f, .133f, 0, .175f, .078f, 2.133f - .281f * Mathf.Abs(j - 4));
            });
            var notes = new Transform[3];
            for (int i = 0; i < notes.Length; i++)
            {
                notes[i] = Part(stage, "Encore notes", () =>
                {
                    foreach (int s in Sides)
                    {
                        Oval(Ink, .24f * s, -.278f, 0, .411f, .308f, .148f, 21);
                        Oval(Gold, .24f * s, -.278f, -.043f, .361f, .261f, .154f, 21);
                        Box(Gold, .24f * s + .122f, .042f, 0, .096f, .711f, .099f);
                    }
                    Box(Gold, .121f, .346f, 0, .563f, .172f, .118f, 5);
                });
            }
            return a =>
            {
                float phase = a.Startled ? race.Time*15 : a.Pose * 4 * Mathf.PI;
                float beat = Mathf.Sin(phase);
                float lift = a.Startled ? 1 : Mathf.Clamp01(Mathf.Min(a.Pose, 4.16f - a.Pose) * 3);
                float look = LookAtField(race,node,out float near);
                head.localRotation = Quaternion.Euler(13*beat-15*near,look*32,7*Mathf.Cos(phase));
                mouth.localScale = new Vector3(1,.86f+.72f*beat,1);
                torso.localScale = Vector3.one * (1.16f * lift);
                torso.localRotation = Quaternion.Euler(-8*near, beat * 13, 4 * Mathf.Cos(phase));
                guitar.localRotation = Quaternion.Euler(0, 0, 19 + beat * 7 + 12*near);
                strum.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase * 2) * 38);
                fret.localRotation = Quaternion.Euler(-beat * 12, 29, 7);
                for (int k = 0; k < 2; k++)
                {
                    float kick = a.Startled ? beat*Sides[k]*a.Retreat.Run*2 : Mathf.Max(0,beat*Sides[k]);
                    legs[k].localRotation = Quaternion.Euler(-kick*(24+21*near), 0, 14 * Sides[k]);
                }
                OnRoad(stage, race.Sample(a.Distance, a.AimLane), .095f);
                stage.localScale = Vector3.one * (a.Startled ? 0 : lift);
                for (int k = 0; k < 3; k++)
                {
                    float swing = Mathf.Sin(phase + k * 2.1f);
                    notes[k].localPosition = new Vector3((k - 1) * 1.22f, 1.47f + .33f * swing, 0);
                    notes[k].localRotation = Quaternion.Euler(0, 8 * swing, 12 * swing);
                }
            };
        }
    }
}
