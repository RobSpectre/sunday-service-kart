using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        public const float PicketHalfWidth = 6;
        public const float RallyHalfWidth = 6.5f;
        const float MarchIn = 1.2f, MarchOut = 4.6f, Disperse = 5.8f;

        void PlantCrew(List<SimActor> actors, List<SimHeckler> throwers)
        {
            // Replace the tug on the long approach to the last wall sections.
            // The gate has a clear sightline and room to land after the rail.
            SimActor gate = actors[actors.Count - 2];
            gate.Type = SimActor.Picket;
            gate.Home = gate.Distance = ClearSpot(gate.Home + 18);
            uint draw = Next(seed);
            gate.Signal = 1 + (int)(draw % 3); // one lap per race
            gate.Side = Next(draw) < 0x80000000u ? -1 : 1;
            gate.Lane = gate.Side * (Pavement + 1.8f);
            Position(gate, gate.Lane, Pi);

            // Welcome the grid and cheer across from each wrench station.
            AddWorker(actors, 19, -1);
            AddWorker(actors, 23, 1);
            foreach (var h in throwers)
            {
                AddWorker(actors, h.Distance + 5, -h.Side);
                AddWorker(actors, h.Distance + 8, -h.Side);
            }
        }

        void AddWorker(List<SimActor> actors, float d, int side)
        {
            var worker = new SimActor {
                Type = SimActor.Worker, Active = true, Side = side, Home = d, Distance = d,
                Lane = side * (Pavement + 1.85f), Offset = actors.Count * .37f
            };
            Position(worker, worker.Lane, Pi + side * .5f);
            actors.Add(worker);
        }

        void PicketLine(SimActor a)
        {
            // Only the plant strike has a designated lap. Sharon rallies move
            // out from alternating shoulders whenever a new group approaches.
            bool sharon = a.Type == 0;
            float halfWidth = sharon ? RallyHalfWidth : PicketHalfWidth;
            float gate = (a.Signal - 1) * Length + a.Home;
            foreach (var k in Karts)
            {
                int bit = 1 << k.Seat;
                if ((a.Rewarded & bit) != 0 || k.Exploring || k.Reversing || k.Finished >= 0 || k.Cut >= 0 || k.Speed < 7) continue;
                float eta = (sharon ? Wrap(a.Home - k.Distance) : gate - k.Distance) / k.GroundSpeed;
                if (eta < .7f || eta > 2.05f) continue;
                if (!a.Active)
                {
                    if (sharon) a.Side = -a.Side;
                    a.Active = true;
                    a.Start = a.ThrowTime = Time;
                    a.Throws++;
                    a.ContactMask = 0;
                }
                if (Time - a.Start + eta > MarchOut) continue;
                a.Rewarded |= bit;
            }

            if (!a.Active) return;
            a.Pose = Time - a.Start;
            a.Warning = Math.Max(0, MarchIn - a.Pose);
            float reach = Smooth(Math.Min(a.Pose, Disperse - a.Pose) / MarchIn);
            a.Lane = a.Side * (Pavement + 1.8f - reach * (halfWidth + 1.8f));
            Position(a, a.Lane, Pi);
            if (a.Pose >= Disperse)
            {
                a.Active = false;
                if (sharon) a.Rewarded = 0;
                return;
            }
            if (a.Warning > 0 || a.Pose > MarchOut) return;

            // Contact is a single short slowdown. Jumping or shielding the
            // crossing clears the entire line even if the kart lands in it.
            foreach (var k in Karts)
            {
                int bit = 1 << k.Seat;
                if ((a.ContactMask & bit) != 0 || k.Exploring || k.Cut >= 0 || k.OnRamp ||
                    Math.Abs(Gap(a.Home - k.Distance)) > 1.75f ||
                    Math.Abs(a.Lane - k.Lane) > halfWidth) continue;
                a.ContactMask |= bit;
                if (sharon) Hit(k, "No data center!", .84f, .37f);
                else Hit(k, "Picket line!", .58f, .50f);
            }
        }
    }
}
