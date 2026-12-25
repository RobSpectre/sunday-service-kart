using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        const float AssistStrength = .30f;

        // Steer toward a lane a short distance ahead. Holding an arrow moves
        // across the road. Releasing it keeps that line through the next turn.
        void Guide(SimKart r, SimPose road, float input, bool stop, out bool brake, out float steer)
        {
            if (r.Exploring)
            {
                steer = input;
                brake = stop;
                return;
            }
            float speed = r.Speed;
            float look = 9 + r.GroundSpeed * 0.27f;
            // In manual mode only the driver turns the wheels. Remember the
            // current line so enabling assist mid-race won't pull a kart back
            // to a lane selected before the switch. Keep bend braking below.
            bool manual = !r.CPU && !r.SteeringAssist;
            float actual = r.Lane / (r.Cut >= 0 ? .36f : 1);
            // Catch a reversal at the kart's current line. Otherwise a quick
            // correction has to unwind a whole lane of queued steering first.
            if (input*(r.GuideLane-actual)<0 && r.Speed>=7) r.GuideLane=actual;
            // Leave room for the driver to hold an off-centre line. A small
            // stick nudge moves the target more slowly than a full turn.
            float reach = 9.5f + 4.5f * Math.Abs(input);
            float guide = manual ? actual : r.GuideLane + input * Dt * reach;
            // Weaker correction carries more momentum through a lane change.
            // Leave room for that coast at full lock, without pulling a
            // manually chosen line inward when help is switched back on.
            float extent = !r.CPU && !manual && input != 0 ? 4.5f : 6.2f;
            r.GuideLane = Clamp(guide, -extent, extent);
            float lane = r.CPU ? 2.82f * Sin(r.Distance * 0.014f + r.Strategy * 3.77f) : r.GuideLane;
            if (!r.CPU && !manual && r.Distance > Length-60)
                lane *= .5f + .5f*Smooth((Length-r.Distance)/60);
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
            else if (r.CPU)
            {
                // Give each rival a different line through gates and ramps.
                if ((r.Strategy + r.Lap) % 2 == 0)
                    foreach (SimPad pad in Track.Pads)
                        if (pad.Type > 0 && Wrap(pad.D - r.Distance) < 48) { lane = pad.X; break; }

                // Vary the chosen line by seat.
                float nearest = 42;
                foreach (var gate in Gates)
                {
                    if (gate.Kind == SimGate.Air) continue;
                    float gap = Wrap(gate.Distance-r.Distance);
                    if (gap > nearest || (gate.Kind == SimGate.Slalom && (r.Lap+r.Strategy)%2 != 0)) continue;
                    nearest = gap;
                    lane = gate.Lane;
                }
                SimKart obstacle=null;
                nearest=18;
                foreach (SimKart other in Karts)
                {
                    float gap = Gap(other.Distance - r.Distance);
                    if (other.Exploring || other.Cut>=0 || other.Finished>=0 || gap<=0 || gap>nearest ||
                        other.Speed>=speed || Math.Abs(r.Lane-other.Lane)>2.9f) continue;
                    nearest=gap;
                    obstacle=other;
                }
                if (obstacle!=null)
                {
                    float dx=r.Lane-obstacle.Lane;
                    int side=Math.Abs(dx)>.45f ? Math.Sign(dx) : r.Strategy%2==0?1:-1;
                    if(Math.Abs(obstacle.Lane+side*3.6f)>6)side=-side;
                    lane=obstacle.Lane+side*3.6f;
                }
                for (int i = 0; i < Track.Cuts.Length; i++)
                {
                    SimCut cut = Track.Cuts[i];
                    float gap = Wrap(cut.Start - r.Distance);
                    if (gap > 72 || (r.Strategy + r.Lap + i) % 3 != 0) continue;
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
            SimPose point = Sample(targetD, lane, targetCut);
            float desired = Bearing(point.X - r.X, point.Z - r.Z);
            float error = Angle(desired - r.Heading);
            if (manual) steer = input;
            else if (r.CPU) steer = Clamp(4.1f * error - r.SteerRate * .13f, -1, 1);
            else
            {
                // Leave small steering changes alone. Catch a slide early
                // if momentum would carry an assisted kart past the kerb,
                // particularly on a jump or through a narrow shortcut.
                float correction = Clamp(3.35f * error - r.SteerRate * .13f, -1, 1);
                float width = r.Cut < 0 ? Pavement : CutPavement;
                float coast = r.Lane + Sin(r.Motion-road.Yaw) * r.GroundSpeed * .32f;
                float risk = Smooth((Math.Abs(coast)/width - .46f)*2);
                float strength = AssistStrength + (1-AssistStrength)*risk;
                // Follow the bend independently of lane or heading error.
                // Estimate curvature over the near part of the sight line.
                // The chord to the guide already includes half the bend.
                const float preview = .65f;
                float ahead = r.Distance + look * preview * Ratio(r.Cut);
                float curve = Angle(CourseYaw(ahead, r.Cut) - road.Yaw) / preview;
                float bend = curve * Clamp(r.GroundSpeed / (look * 1.6f) - .5f, 0, 1.1f);
                steer = Clamp(bend + strength * correction, -1, 1);
            }

            // Read the next bend while there is still room to shed speed.
            float targetSpeed = r.CPU ? r.Pace * r.SpeedFactor : r.TopSpeed;
            float braking = Brakes[r.Vehicle] * r.Driver.Brake * (EngineCC == 200 ? 1.16f : 1);
            float far = 20 + speed * speed * PaceScale / (2 * braking);
            for (int j = 0; j < 4; j++)
            {
                float d = far * j / 4;
                float a = r.Distance + d * Ratio(r.Cut);
                float b = a + 23 * Ratio(r.Cut);
                float diff = Math.Abs(Angle(CourseYaw(b, r.Cut) - CourseYaw(a, r.Cut)));
                if (diff < 0.25f) continue;
                float limit = Math.Max(13, 24 / diff) / PaceScale;
                float allowed = (float)Math.Sqrt(limit * limit + 1.7f * braking * d / PaceScale);
                targetSpeed = Math.Min(targetSpeed, allowed);
            }
            if (Math.Abs(error) > 0.62f) targetSpeed = Math.Min(targetSpeed, 20);
            brake = stop || (speed > targetSpeed + 2 && r.Boost <= Time);
            if (!r.CPU || stop) { r.ResetTimer = 0; return; }
            // A rival can spin its wheels against the outside of a wall
            // with a healthy speedometer. Measure forward progress along
            // the ribbon so oscillation at a joint cannot defeat recovery.
            if (r.ResetTimer == 0) r.LastStation = r.Distance;
            r.ResetTimer += Dt;
            if (r.Distance >= r.LastStation + 3 && speed >= 4 &&
                Math.Abs(Angle(road.Yaw - r.Heading)) <= 1.45f) r.ResetTimer = 0;
            if (r.ResetTimer > 1.25f) Reset(r);
        }
    }
}
