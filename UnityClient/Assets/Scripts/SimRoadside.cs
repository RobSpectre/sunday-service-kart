using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public class SimHeckler
    {
        public float X, Y, Z, Yaw, Distance, ThrowTime = -100, Windup;
        public int Side, Throws;
        public bool Sheriff;
        internal float Start = -100, Aim;
        internal CrowdRetreat Retreat;
        public bool Startled => Retreat.Active;
    }

    // Types 0–11 use the course's local crossing. 12 and 13 are road traffic
    // and cleaning carts. 14–16 are Zelda, hens and guinea fowl.
    public sealed class SimActor : SimHeckler
    {
        public const int Thief = 17, March = 18, SantaCon = 19, Busker = 20;
        public const int Worker = 21, Picket = 22;
        public int Type, Signal;
        public float Lane, Pose, Spill;
        public bool Active, Braking, Smoke;
        internal float Home, Offset, Speed, Period;
        public int TargetSeat = -1, TakenVehicle = -1;
        public SimSetup TakenSetup;
        public float Warning, AimLane;
        public GrabPhase Phase;
        internal int Rewarded, ContactMask;
    }

    public sealed partial class SimRace
    {
        public SimHeckler[] Hecklers { get; private set; }
        public SimActor[] Actors { get; private set; }

        float ClearSpot(float start)
        {
            // Keep windups in view. Avoid placing an actor inside a wall,
            // ramp or within an alternative route.
            for (int i = 0; i < 30; i++)
            {
                float d = Wrap(start + i * 21);
                if (d < 100 || d > Length - 80) continue;
                bool ok = true;
                foreach (SimWall w in Track.Walls) if (d >= w.Start - 9 && d <= w.End + 9) ok = false;
                foreach (SimCut c in Track.Cuts) if (d >= c.Start - 12 && d <= c.End + 22) ok = false;
                foreach (SimPad p in Track.Pads) if (p.Type > 0 && d >= p.D - 9 && d < p.D + p.Size + 20) ok = false;
                if (ok && Math.Abs(Angle(Sample(d).Yaw - Sample(d - 60).Yaw)) < 0.65f) return d;
            }
            return start;
        }

        void Position(SimHeckler h, float lane, float yaw, float lift = 0)
        {
            SimPose point = Sample(h.Distance, lane);
            h.X = point.X;
            h.Y = point.Y + lift;
            h.Z = point.Z;
            h.Yaw = point.Yaw + yaw;
        }

        public const float BaleRadius = 3.0f;

        // Play street scenes only in Brooklyn and Manhattan's parks.
        static readonly int[] ParkStops = {1120,1460,2075,2440,4180,4960,5410};

        void BuildActors()
        {
            // Actor numbers 12+ belong to traffic, animals and street events.
            // Share cattle, geese and waterfront crossings with the base courses.
            int id = Track.Id == 12 ? 5 : Track.Id == 13 ? 6 : Track.Id == 14 ? 9 : Track.Id;
            var people = new List<SimHeckler>();
            var actors = new List<SimActor>();
            if (id == 0)
            {
                actors.Add(new SimActor { Type = 14, Home = 19, Active = true });
                for (int j = 0; j < 7; j++)
                    actors.Add(new SimActor {
                        Type = j < 3 ? 15 : 16, Home = (j < 3 ? 27 : 438) + j % 4 * 1.8f,
                        Offset = j * 0.36f, Active = true
                    });
            }
            if (!Trial)
            {
                if (id < 9 && id != 3)
                {
                    int count = Math.Max(2, (int)(Length / 1350));
                    for (int i = 0; i < count; i++)
                    {
                        var h = new SimHeckler { Distance = ClearSpot((i + 0.24f) * Length / count), Side = i % 2 == 0 ? 1 : -1 };
                        Position(h, h.Side * (Pavement + 1.85f), id == 8 ? Pi + h.Side * .5f : -h.Side * 1.78f);
                        people.Add(h);
                    }
                }
                if (Track.Id == 5)
                {
                    // Main Street, opposite Buster's and in front of the Velvet Rose.
                    var sheriff = new SimHeckler { Sheriff = true, Distance = 131.2f, Side = -1 };
                    Position(sheriff, -Pavement-1.85f, Pi*.5f);
                    people.Add(sheriff);
                }
                int events = id == 4 ? 2 : id == 0 || id == 7 ? 3 : Math.Max(3, (int)(Length / 850));
                bool ny = id == 3 || (id >= 9 && id <= 11);
                if (ny) events = Math.Max(events, 4);
                for (int i = 0; i < events; i++)
                {
                    float d = ClearSpot((i + 0.63f) * Length / events);
                    // Two satellite rallies on the farm approaches flank the
                    // main demonstration directly at the construction site.
                    if (id == 0) d = i == 0 ? 594 : i == 1 ? 2465 : 4445;
                    foreach (SimHeckler h in people)
                        if (Math.Abs(Gap(h.Distance - d)) < 112) d = ClearSpot(Wrap(d + 159));
                    // Rotate the three street performances through existing
                    // crossing slots, leaving space for the course's own event.
                    if (Track.Id == 14)
                        d = ClearSpot(ParkStops[i % ParkStops.Length]);
                    // Course IDs past 14 overlap the special actor IDs. Use
                    // the city crossing model family, independent of the map ID.
                    int kind = id >= 15 ? (i%3==1 ? SimActor.Busker : 10) :
                        ny && i > 0 && i <= 3 ? SimActor.March + (id + i - 1) % 3 : id;
                    var a = new SimActor {
                        Type = kind, Distance = d, Home = d, Side = i % 2 == 0 ? -1 : 1,
                        Lane = -Pavement, Smoke = id == 2 && i % 2 == 1
                    };
                    if (id == 1)
                    {
                        a.Active = true;
                        a.Lane = (Pavement + 2) * a.Side;
                        Position(a, a.Lane, -a.Side * 1.78f);
                    }
                    actors.Add(a);
                }
                if (id == 8) PlantCrew(actors, people);
                if (Track.Id != 13 && (id == 2 || id == 6 || id == 7 || id == 8)) PlaceThief(actors, people);
                if (id == 2 || id == 3 || id >= 6)
                {
                    int cars = Math.Max(3, (int)(Length / (id == 7 ? 700 : 530)));
                    for (int i = 0; i < cars; i++)
                        actors.Add(new SimActor {
                            Type = id == 7 ? 13 : 12, Side = i % 2 == 0 ? 1 : -1,
                            Home = (i + 0.48f) * Length / cars, Period = 7.5f + i % 4 * 0.81f,
                            Offset = 1.3f * i, Speed = (id == 7 ? 7 : 17) + i % 3 * 2
                        });
                }
            }
            Actors = actors.ToArray();
            Hecklers = people.ToArray();
            foreach (SimActor a in Actors) if (a.Type >= 14 && a.Type <= 16) Animal(a, 0);
        }

        SimKart Approaching(float d, float seconds)
        {
            SimKart nearest = null;
            float eta = seconds;
            foreach (SimKart r in Karts)
            {
                if (r.Exploring || r.Reversing || r.Finished >= 0 || r.Speed < 7 || r.Cut >= 0) continue;
                float travel = Wrap(d - r.Distance) / (r.Speed * PaceScale);
                if (travel >= eta || travel < 0.36f) continue;
                eta = travel;
                nearest = r;
            }
            return nearest;
        }

        // Commit to the visible lane during the windup. The object never
        // tracks its target after release, so a lane change can always evade it.
        void Throw(SimHeckler h, int type)
        {
            if (Time - h.ThrowTime < 6) return;
            if (h.Start < h.ThrowTime || h.Start < 0)
            {
                SimKart driver = Approaching(h.Distance, 1.22f);
                if (driver == null) return;
                h.Start = Time;
                h.Aim = Clamp(driver.Lane, 1.2f - Pavement, Pavement - 1.2f);
            }
            h.Windup = Clamp((Time - h.Start) / 0.44f, 0, 1);
            if (h.Windup < 1) return;
            h.Windup = 0;
            h.ThrowTime = Time;
            h.Throws++;
            SimPose end = Sample(h.Distance, h.Aim);
            Items.Add(new SimItem {
                Owner = -1, Type = type, Distance = h.Distance, Cut = -1, Lane = h.Aim, Life = 1.32f,
                StartX = h.X, StartY = h.Y + 1.97f, StartZ = h.Z, Yaw = h.Yaw,
                EndX = end.X, EndY = end.Y + 0.24f, EndZ = end.Z, Flight = 0.81f
            });
        }

        // One telegraphed arcade blast across the marked lane. All karts
        // use the same contact window, irrespective of driver or position.
        void SheriffBurst(SimHeckler h)
        {
            if (Time-h.ThrowTime < 1.8f) return;
            if (h.Start < 0 || h.Start < h.ThrowTime)
            {
                var target = Approaching(h.Distance, .85f);
                if (target == null || target.Running) return;
                h.Start = Time;
                h.Aim = Clamp(target.Lane, -Pavement, Pavement);
            }
            h.Windup = Clamp((Time-h.Start)/.74f, 0, 1);
            if (h.Windup < 1) return;
            h.Windup = 0;
            h.ThrowTime = Time;
            h.Throws++;
            foreach (var k in Karts)
                if (!k.Running && k.Cut < 0 && Math.Abs(Gap(k.Distance-h.Distance)) <= 7 &&
                    Math.Abs(k.Lane-h.Aim) <= 2.75f) Hit(k, "Sheriff!", .56f, .56f);
        }

        static void TossPose(SimItem o)
        {
            float t = Math.Min(1, o.Age / o.Flight);
            o.X = o.StartX + (o.EndX - o.StartX) * t;
            o.Z = o.StartZ + (o.EndZ - o.StartZ) * t;
            o.Y = o.StartY + (o.EndY - o.StartY) * t + 7.4f * t * (1 - t);
            float bounce = Clamp((o.Age - o.Flight) / 0.37f, 0, 1);
            o.Y += 1.6f * bounce * (1 - bounce);
        }

        void Traffic(SimActor a)
        {
            float phase = (Time + a.Offset) / a.Period;
            float seconds = (phase - (int)phase) * a.Period;
            int sign = (int)phase % 2 == 0 ? a.Side : -a.Side;
            float u = Clamp((seconds - 1.15f) / 1.48f, 0, 1);
            float sweep = Tau * (seconds - 1.55f) / a.Period;
            float width = Pavement * .48f;
            a.Lane = sign * (2 * Smooth(u) - 1) * width;
            a.Signal = seconds < 2.63f ? sign : 0;
            a.Braking = seconds > 0.72f && seconds < 1.86f;
            float speed = a.Speed * PaceScale;
            a.Distance = Wrap(a.Home + Time * speed - 0.39f * speed * Sin(sweep) * a.Period / Tau);
            a.Active = true;
            a.Pose = Time;
            Position(a, a.Lane, Bearing(sign * 2 * width * 6 * u * (1 - u) / 1.48f, speed * (1 - 0.39f * Cos(sweep))));
        }

        void Animal(SimActor a, float t)
        {
            a.Pose = t + a.Offset;
            if (a.Type == 14)
            {
                a.Distance = Wrap(a.Home - 8.3f * t);
                a.Lane = Pavement + 1.64f + 0.15f * Sin(t * 2.12f);
                Position(a, a.Lane, Pi);
                return;
            }
            a.Distance = a.Home;
            float phase = a.Pose * Tau / (a.Type == 15 ? 7.13f : 6.64f);
            a.Lane = (Pavement + 1.4f) * Sin(phase);
            a.Side = Cos(phase) > 0 ? 1 : -1;
            float fly = 0;
            foreach (SimKart r in Karts)
            {
                if (r.Exploring || r.Cut >= 0) continue;
                float gap = Math.Abs(Gap(r.Distance - a.Distance));
                float near = Smooth((28 - gap) / 18) * Smooth((7 - Math.Abs(r.Lane - a.Lane)) / 4);
                fly = Math.Max(fly, near * (4.9f + r.Height));
            }
            Position(a, a.Lane, a.Side * Pi / 2, fly + 0.07f * Math.Abs(Sin(phase * 16)));
        }

        void UpdateActors()
        {
            foreach (var k in Karts)
            {
                if (k.PulseAt != Time) continue;
                foreach (var h in Hecklers) Alarm(h,k);
                foreach (var a in Actors) Alarm(a,k);
            }
            foreach (SimHeckler h in Hecklers)
            {
                if (Retreat(h)) continue;
                if (h.Sheriff) SheriffBurst(h);
                else Throw(h, Track.Id == 8 ? SimItem.Wrench : 13);
            }
            foreach (SimActor a in Actors)
            {
                if (Retreat(a)) continue;
                if (a.Type == 0) { PicketLine(a); continue; }
                if (a.Type == SimActor.Worker) { a.Pose = Time + a.Offset; continue; }
                if (a.Type == SimActor.Picket) { PicketLine(a); continue; }
                if (a.Type == SimActor.Thief) { Intercept(a); continue; }
                if (a.Type >= 14 && a.Type <= 16) { Animal(a, Time); continue; }
                if (a.Type == 1) { a.Pose = Time; Throw(a, 14); continue; }
                bool traffic = a.Type == 12 || a.Type == 13;
                if (traffic) Traffic(a);
                else
                {
                    float span = a.Type == SimActor.March ? 3.62f : a.Type == SimActor.SantaCon ? 3.12f :
                        a.Type == SimActor.Busker ? 4.16f : 2.38f;
                    if (!a.Active && Time - a.Start > span + (a.Type == 4 ? 12 : 3) && Approaching(a.Distance, span * .5f) != null)
                    {
                        a.Active = true;
                        a.Start = Time;
                        a.Side = -a.Side;
                        a.Rewarded = 0;
                    }
                    if (!a.Active) continue;
                    a.Pose = Time - a.Start;
                    bool santa = a.Type == 3 || a.Type == SimActor.SantaCon;
                    float middle = span * .5f;
                    a.Spill = santa && a.Pose > middle ? Math.Max(0, middle + 2.5f - a.Pose) : 0;
                    if (a.Pose > span && a.Spill <= 0) { a.Active = false; continue; }
                    if (a.Type == SimActor.Busker) { Busk(a, span); continue; }
                    a.Lane = a.Smoke ? a.Side * 1.8f : a.Side * (Math.Min(1, a.Pose / span) * 2 - 1) * (Pavement + 2.5f);
                    if (a.Type == SimActor.SantaCon) a.Lane += 1.24f * Sin((a.Pose-middle)*6);
                    Position(a, a.Lane, a.Side * Pi / 2, a.Type == 7 ? 0.56f + 0.19f * Sin(a.Pose * 6) : 0);
                }
                foreach (SimKart r in Karts)
                {
                    if (r.Cut >= 0 || Math.Abs(Gap(r.Distance - a.Distance)) > (traffic ? 3.4f : a.Type == 4 ? BaleRadius + 1.35f : 2.2f)) continue;
                    if (a.Spill > 0 && Math.Abs(r.Lane) < 2.2f) Hit(r, "Santa spill!", 0.72f, 0.57f);
                    if (a.Smoke && (a.Pose < 0.65f || a.Pose > 1.8f)) continue;
                    if (Math.Abs(r.Lane - a.Lane) > (a.Type == 4 ? BaleRadius + 1 : a.Type == 5 ? 2.5f : a.Type == SimActor.March ? 2.32f : 1.92f)) continue;
                    if (a.Type == SimActor.March) Hit(r, "Picket line!", .36f, .8f);
                    else if (a.Type == SimActor.SantaCon) Hit(r, "SantaCon!", .42f, .77f);
                    else if (Hit(r, traffic ? "Traffic!" : "Crossing!", 0.58f, 0.68f))
                        Hurt(r, traffic ? 9 : 5, traffic ? 16 : 6);
                }
            }
        }
    }
}
