using System;

namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        // Keep it close at the front. A computer kart that is getting away on
        // its own lets up a little until the others are back in sight.
        const float LetUp = .05f;
        // The relay disables this for mixed releases before the first tick.
        public bool GentleBots = true;

        internal float RivalPace(SimKart r)
        {
            float pace = r.Pace*r.SpeedFactor*Tune[Knob.TopSpeed]*r.PaintDrag;
            if (Trial || r != Karts[Order[0]]) return pace;
            return pace*(1-LetUp*Smooth((r.RaceDistance-Karts[Order[Teams ? 2 : 1]].RaceDistance-40)/80));
        }

        // Pick a line through the traffic and steer for a point ahead on it.
        void Guide(SimKart r, SimPose road, out bool brake, out float steer)
        {
            float speed = r.Speed;
            float look = 9 + r.GroundSpeed * 0.27f;
            float lane = RivalLine(r);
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
                    // Someone coming the other way arrives much sooner.
                    if (other.Speed > 5 && Way(other) < 0) gap *= .25f;
                    if (other.Gunner || other.Exploring || other.Cut>=0 || other.Finished>=0 || gap<=0 || gap>nearest ||
                        other.Speed*Way(other)>=speed || Math.Abs(r.Lane-other.Lane)>2.9f) continue;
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
                lane=ElbowRoom(r,MindCritters(r,lane));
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
            steer = Clamp(4.1f * error - r.SteerRate * .13f, -1, 1);
            float targetSpeed = BendSpeed(r,1,RivalPace(r));
            if (Math.Abs(error) > 0.62f) targetSpeed = Math.Min(targetSpeed, 20);
            // A rival lifts for a bend even with a turbo running. In a full
            // field, one running wide can hold up everyone behind it.
            brake = speed > targetSpeed + 2 && (r.Boost <= Time || targetSpeed < RivalPace(r));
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
