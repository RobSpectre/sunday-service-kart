using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public enum GrabPhase { Watching, Approach, Escape, Miss, Rest }

    public sealed partial class SimRace
    {
        // Use one site on an open approach. Penalize blind corners and busy
        // crossings. The scan never depends on a camera or a random draw.
        void PlaceThief(List<SimActor> actors, List<SimHeckler> fans)
        {
            float best = float.MaxValue, home = Length * .55f;
            for (float point = 255; point < Length - 185; point += 23)
            {
                float d = ClearSpot(point);
                if (d < 235 || d > Length - 170) continue;
                float score = Math.Abs(d / Length - .55f);
                float yaw = Sample(d).Yaw;
                for (int j = 1; j <= 4; j++)
                    score += 2 * Math.Abs(Angle(yaw - Sample(d - 24 * j).Yaw));
                foreach (var a in actors) score += Math.Max(0, 145 - Math.Abs(Gap(d - a.Home)));
                foreach (var h in fans) score += Math.Max(0, 145 - Math.Abs(Gap(d - h.Distance)));
                foreach (var c in Track.Cuts) if (d > c.Start - 25 && d < c.End + 85) score += 200;
                foreach (var wall in Track.Walls) if (d > wall.Start - 12 && d < wall.End + 75) score += 200;
                foreach (var p in Track.Pads) if (p.Type != 0 && d > p.D - 12 && d < p.D + p.Size + 60) score += 80;
                if (score < best) { best = score; home = d; }
            }
            int side = (Track.Id & 1) == 0 ? -1 : 1;
            var thief = new SimActor
            {
                Type = SimActor.Thief,
                Home = home,
                Distance = home,
                Side = side,
                Active = true,
                Lane = side * (Pavement + 1.42f)
            };
            Position(thief, thief.Lane, -side * 2.33f);
            actors.Add(thief);
        }

        void Intercept(SimActor a)
        {
            float edge = a.Side * (Pavement + 1.42f);
            a.Pose = Time - a.Start;
            if (a.Phase == GrabPhase.Rest)
            {
                if (a.Pose < 18) return;
                a.Phase = GrabPhase.Watching;
                a.Active = true;
            }
            if (a.Phase == GrabPhase.Watching)
            {
                a.Distance = a.Home;
                a.Lane = edge;
                a.Pose = Time;
                Position(a, edge, -a.Side * 2.33f);
                float eta = 1.72f;
                foreach (var r in Karts)
                {
                    // A driver can only lose a vehicle this way once per race.
                    // The far side of the street is already out of reach.
                    if (r.Speed < 13 || r.Cut >= 0 || r.Lane * a.Side < -3 ||
                        r.StolenAt >= 0 || !CanSteal(r)) continue;
                    float arrival = Wrap(a.Home - r.Distance) / (r.Speed * PaceScale);
                    if (arrival > eta || arrival < 1.25f) continue;
                    a.TargetSeat = r.Seat;
                    eta = arrival;
                }
                if (a.TargetSeat < 0) return;
                var target = Karts[a.TargetSeat];
                a.AimLane = Clamp(target.Lane, .55f - Pavement, Pavement - .55f);
                a.Period = a.Warning = eta;
                a.Start = Time;
                a.Pose = 0;
                a.Phase = GrabPhase.Approach;
                Say(target, a.Side > 0 ? "Thief! Dodge left!" : "Thief! Dodge right!", eta);
                return;
            }
            if (a.Phase == GrabPhase.Approach)
            {
                // Lock at the cue, crouch for the first 0.42s, sprint to that
                // same patch of road and give accelerating drivers a free pass.
                a.Warning = Math.Max(0, a.Period - a.Pose);
                a.Windup = Smooth(a.Pose / .42f);
                float stride = Smooth((a.Pose - .42f) / (a.Period - .59f));
                a.Lane = edge + (a.AimLane - edge) * stride;
                Position(a, a.Lane, -a.Side * (1.57f + .83f * stride * stride));
                var r = Karts[a.TargetSeat];
                float gap = Gap(r.Distance - a.Home);
                if (a.Warning < .16f && Math.Abs(gap) < 2.16f && Math.Abs(r.Lane - a.AimLane) < 1.42f &&
                    r.Cut < 0 && r.Hit + .85f < Time && CanSteal(r))
                {
                    int stolen = r.Vehicle;
                    a.TakenSetup = r.Setup;
                    LoseVehicle(r, false);
                    a.TakenVehicle = stolen;
                    a.Phase = GrabPhase.Escape;
                    a.ThrowTime = a.Start = Time;
                    a.Pose = a.Warning = a.Windup = 0;
                    a.Lane = a.Offset = r.Lane;
                    Position(a, r.Lane, 0);
                }
                else if (gap > 2.16f || a.Pose > a.Period + .28f)
                {
                    if (gap > 2.16f && r.Hit <= Time && r.Finished < 0 && !r.Running)
                    {
                        Boost(r, 48, .44f);
                        Say(r, "Clean getaway!");
                    }
                    a.Phase = GrabPhase.Miss;
                    a.Offset = a.Lane;
                    a.Pose = a.Warning = a.Windup = 0;
                    a.Start = Time;
                }
                return;
            }

            if (a.Phase == GrabPhase.Escape)
            {
                // The stolen kart is visual only. It cannot collide a second time.
                float u = Smooth(a.Pose / 1.24f);
                a.Distance = Wrap(a.Home + 19 * a.Pose + 3 * a.Pose * a.Pose);
                a.Lane = a.Offset + (edge - a.Offset) * u;
                Position(a, a.Lane, (edge - a.Offset) * .046f * Sin(Pi * u));
                if (a.Pose < 2.68f) return;
            }
            else
            {
                a.Lane = a.Offset + (edge - a.Offset) * Smooth((a.Pose - .29f) / 1.08f);
                Position(a, a.Lane, a.Side * 1.57f);
                if (a.Pose < 1.47f) return;
            }
            a.TakenVehicle = a.TargetSeat = -1;
            a.Active = false;
            a.Phase = GrabPhase.Rest;
        }

        // Street music is a positive encounter. Cross the glowing notes at
        // the edge of the performer's dance for one kick per pass.
        void Busk(SimActor a, float span)
        {
            float beat = Sin(a.Pose * Tau * 2);
            float u = Smooth(Math.Min(a.Pose, span - a.Pose) / 1.28f);
            a.Lane = a.Side * (Pavement + 1.9f - u * (5.65f + .38f * beat));
            a.AimLane = a.Lane - a.Side * 2.85f;
            Position(a, a.Lane, Pi + a.Side * .43f, .094f * Math.Abs(beat));
            foreach (var r in Karts)
            {
                int bit = 1 << r.Seat;
                if ((a.Rewarded & bit) != 0 || r.Down || r.Exploring || r.Cut >= 0 || r.Finished >= 0 || r.Hit > Time ||
                    Math.Abs(Gap(r.Distance - a.Distance)) > 2.25f || Math.Abs(r.Lane - a.AimLane) > 2.15f) continue;
                a.Rewarded |= bit;
                Boost(r, 49, .86f);
                Say(r, "Encore!");
            }
        }
    }
}
