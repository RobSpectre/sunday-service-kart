using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        // Rivals aim at a point in the world. The normal steering, tyres,
        // barriers, shortcut gates and jump triggers still do the driving.
        void AutoDrive(SimKart r, SimPose road, out bool gas, out bool brake, out float steer)
        {
            float speed = r.Speed;
            float look = 9 + r.GroundSpeed * 0.27f;
            float lane = 2.82f * Sin(r.Distance * 0.014f + r.Seat * 3.77f);
            int targetCut = r.Cut;
            float targetD = r.Distance + look * Ratio(r.Cut);
            if (r.Cut >= 0)
            {
                SimCut branch = Track.Cuts[r.Cut];
                lane *= 0.36f;
                float toEnd = (branch.End - Wrap(r.Distance)) / Ratio(r.Cut);
                if (toEnd < look)
                {
                    targetCut = -1;
                    targetD = r.Distance + toEnd * Ratio(r.Cut) + look - toEnd;
                    lane += branch.Lane * Clamp(toEnd / look, 0, 1);
                }
            }
            else
            {
                // Aim for different ramps and passes on successive laps.
                if ((r.Seat + r.Lap) % 2 == 0)
                    foreach (SimPad pad in Track.Pads)
                        if (pad.Type > 0 && Wrap(pad.D - r.Distance) < 48) { lane = pad.X; break; }

                // Vary the chosen line by seat.
                if (!r.Running && r.Hit <= Time)
                {
                    float nearest=42;
                    foreach (var gate in Gates)
                    {
                        if (gate.Kind==SimGate.Air) continue;
                        float gap=Wrap(gate.Distance-r.Distance);
                        if (gap>nearest || (gate.Kind==SimGate.Slalom && (r.Lap+r.Seat)%2!=0)) continue;
                        nearest=gap;
                        lane=gate.Lane;
                    }
                }
                foreach (SimKart other in Karts)
                {
                    float gap = other.Distance - r.Distance;
                    if (!other.Exploring && other.Cut < 0 && gap > 0 && gap < 14 && other.Speed < speed && Math.Abs(lane - other.Lane) < 2.3f)
                        lane = other.Lane + (other.Lane > 0 ? -3.2f : 3.2f);
                }
                foreach (SimActor actor in Actors)
                {
                    if (!actor.Active || actor.Type == 1 || actor.Type == SimActor.Worker ||
                        (actor.Type >= 14 && actor.Type <= 16)) continue;
                    if (actor.Type == SimActor.Thief && actor.Phase != GrabPhase.Approach) continue;
                    float gap = Wrap(actor.Distance - r.Distance);
                    if (actor.Type == SimActor.Picket || actor.Type == 0)
                    {
                        if (gap < 64 && r.Shield <= Time) lane = -actor.Side * 5.85f;
                        continue;
                    }
                    float obstacle = actor.Type == SimActor.Thief ? actor.AimLane : actor.Lane;
                    if (gap < 38 && Math.Abs(lane - obstacle) < 2.4f)
                        lane = obstacle > 0 ? -4 : 4;
                }
                for (int i = 0; i < Track.Cuts.Length; i++)
                {
                    SimCut cut = Track.Cuts[i];
                    float gap = Wrap(cut.Start - r.Distance);
                    if (gap > 72 || (r.Seat + r.Lap + i) % 3 != 0) continue;
                    lane = cut.Lane;
                    if (gap < look)
                    {
                        targetCut = i;
                        lane = 0;
                        targetD = r.Distance + gap + (look - gap) * Ratio(i);
                    }
                    break;
                }
            }
            // Leave the racing line for a badly damaged car. Start braking
            // before the line, then hold still inside the marked box.
            float station=Gap(r.Distance);
            bool pit=LeMans && r.Distance>0 && r.Distance<3*Length-130 &&
                (r.Hull<=85 || r.Health<=38) && r.Cut<0 && station>=-120 && station<=PitEnd;
            if (pit) lane=(PitLeft+PitRight)*.5f;
            SimPose point = Sample(targetD, lane, targetCut);
            float desired = Bearing(point.X - r.X, point.Z - r.Z);
            float error = Angle(desired - r.Heading);
            steer = Clamp(4.1f * error - r.SteerRate * 0.13f, -1, 1);

            // Read the next bend while there is still room to shed speed.
            float targetSpeed = r.Running ? RunSpeed : r.Pace * r.SpeedFactor;
            float braking = r.Running ? 55 : Brakes[r.Vehicle] * r.Driver.Brake * (EngineCC == 200 ? 1.16f : 1);
            float far = 20 + speed * speed * PaceScale / (2 * braking);
            for (int j = 0; j < 4; j++)
            {
                float d = far * j / 4;
                float a = r.Distance + d * Ratio(r.Cut);
                float b = a + 23 * Ratio(r.Cut);
                float diff = Math.Abs(Angle(Sample(b, 0, r.Cut).Yaw - Sample(a, 0, r.Cut).Yaw));
                if (diff < 0.25f) continue;
                float limit = Math.Max(13, 24 / diff) / PaceScale;
                float allowed = (float)Math.Sqrt(limit * limit + 1.7f * braking * d / PaceScale);
                targetSpeed = Math.Min(targetSpeed, allowed);
            }
            if (Math.Abs(error) > 0.62f) targetSpeed = Math.Min(targetSpeed, 20);
            if (pit)
            {
                float stoppingSpeed=(float)Math.Sqrt(2*braking*Math.Max(0,12-station)/PaceScale);
                targetSpeed=Math.Min(targetSpeed,Math.Max(6,stoppingSpeed));
                if (station>=9 && InPit(r)) { gas=false; brake=true; r.ResetTimer=0; return; }
            }
            brake = speed > targetSpeed + 2 && (r.Boost <= Time || pit);
            gas = !brake;
            // A rival can spin its wheels against the outside of a wall
            // with a healthy speedometer. Measure forward progress along
            // the ribbon so oscillation at a joint cannot defeat recovery.
            if (r.ResetTimer == 0) r.RivalStation = r.Distance;
            r.ResetTimer += Dt;
            if (r.Distance >= r.RivalStation + 3 && speed >= 4 &&
                Math.Abs(Angle(road.Yaw - r.Heading)) <= 1.45f) r.ResetTimer = 0;
            if (r.ResetTimer > 1.25f && r.Hit <= Time) Reset(r);
        }
    }
}
