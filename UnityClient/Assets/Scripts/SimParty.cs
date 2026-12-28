using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed class SimStation
    {
        public const int Ramp = 0, Pop = 1, Gate = 2;
        public readonly int Index, Type;
        public readonly float D;

        internal SimStation(int index, int type, float distance)
        {
            Index = index;
            Type = type;
            D = distance;
        }
    }

    public sealed partial class SimKart
    {
        // Progress belongs to each driver. No shared triggers or cooldowns.
        int starMask;
        internal int BoostedStations;
        public int Stars { get; internal set; }
        public int StarStation { get; private set; } = -1;
        public int StarSlot { get; private set; } = -1;
        public float StarAt { get; private set; } = -100;
        public int UpcomingStation { get; internal set; } = -1;
        public float StationGap { get; internal set; } = float.PositiveInfinity;
        internal bool RampAhead;

        public bool HasStar(int index) => index >= 0 && index < SimRace.PartyCount &&
            (starMask & (1 << index)) != 0;

        internal bool CollectStar(SimStation station, int slot, float time)
        {
            if (HasStar(station.Index) || Finished >= 0) return false;
            starMask |= 1 << station.Index;
            Stars++;
            StarStation = station.Index;
            StarSlot = slot;
            StarAt = time;
            return true;
        }
    }

    public sealed partial class SimRace
    {
        public const int PartyCount = 6;
        public const float PopRange = 60;
        const float HoopOffset = 18, BalloonLane = 5.5f;
        public static int[] DefaultPartyLayout => new[] { 0, 1, 2, 0, 1, 2 };
        public SimStation[] Stations { get; private set; } = Array.Empty<SimStation>();

        // A shared road-space anchor keeps the rendered targets, the throw
        // trajectory and the scoring plane together on hills and banked turns.
        public SimPose StationTarget(SimStation station, int slot = 0)
        {
            if (station.Type == SimStation.Gate)
                return Sample(station.D, slot == 0 ? -4.2f : 4.2f);
            bool pop = station.Type == SimStation.Pop;
            var pose = pop ? Sample(station.D, (slot - 1) * BalloonLane) : Sample(station.D + HoopOffset);
            pose.Y += pop ? 4.5f : 4.6f;
            return pose;
        }

        bool ClearStation(float d)
        {
            // Leave space before a fork and after it rejoins, including the
            // landing zone for rail riders. Any slot can host any station.
            foreach (var cut in Track.Cuts)
                if (d > cut.Start - 48 && d < cut.End + 55) return false;
            foreach (var pad in Track.Pads)
            {
                float gap = d - pad.D;
                if (pad.Type == 0 ? gap > -25 && gap < 15 : gap > -48 && gap < pad.Size + 55)
                    return false;
            }
            float yaw = CourseYaw(d, -1);
            for (int offset = -30; offset <= 30; offset += 10)
                if (Math.Abs(Angle(CourseYaw(d + offset, -1) - yaw)) > .35f) return false;

            // Check the entire opening, including the high point of the hoop.
            for (int offset = 0; offset <= 18; offset += 6)
            {
                var p = Sample(d + offset);
                for (int height = 0; height <= 6; height += 2)
                    if (SolidAt(p.X, p.Y + height, p.Z, 8.2f)) return false;
            }
            return true;
        }

        void BuildStations(int[] layout)
        {
            if (layout.Length != PartyCount || Array.Exists(layout, t => t < SimStation.Ramp || t > SimStation.Gate))
                throw new ArgumentException("Choose a ramp, balloon or gate for each of the six stations.", nameof(layout));

            // Reserve room for later slots first. Otherwise the nearest clear
            // patch in one section can leave no room after a long shortcut.
            var clear = new List<int>();
            for (int d = 102; d <= Length - 94; d += 3)
                if (ClearStation(d)) clear.Add(d);
            const int spacing = 150;
            var latest = new int[PartyCount];
            int last = clear.Count - 1;
            for (int i = PartyCount - 1; i >= 0; i--)
            {
                if (last < 0) throw new ArgumentException("This route has too little clear road for six stations.");
                latest[i] = last;
                while (last >= 0 && clear[last] > clear[latest[i]] - spacing) last--;
            }
            Stations = new SimStation[PartyCount];
            int next = 0;
            for (int i = 0; i < PartyCount; i++)
            {
                float ideal = Length * (i + .5f) / PartyCount;
                while (next < latest[i] && Math.Abs(clear[next + 1] - ideal) < Math.Abs(clear[next] - ideal)) next++;
                Stations[i] = new SimStation(i, layout[i], clear[next]);
                while (next < clear.Count && clear[next] < Stations[i].D + spacing) next++;
            }
            foreach (var k in Karts) UpdateStation(k, k.Distance);
        }

        void UpdateStation(SimKart k, float old)
        {
            k.UpcomingStation = -1;
            k.StationGap = float.PositiveInfinity;
            k.RampAhead = false;
            bool crossing = (!k.Running || k.Piloting) && k.Cut < 0 && k.Distance - old < 4;
            foreach (var station in Stations)
            {
                // Ramps and turbo lanes work every lap. The six stars are
                // unique across the race, with another chance at misses.
                bool won = k.HasStar(station.Index);
                float end = station.D + (station.Type == SimStation.Ramp ? HoopOffset : 0);
                if (crossing && old < end && k.Distance >= end)
                {
                    if (station.Type == SimStation.Gate && !k.Piloting && Math.Abs(k.Lane) <= 8.4f && k.Height < 5.5f)
                    {
                        int bit = 1 << station.Index;
                        if ((k.BoostedStations & bit) == 0)
                        {
                            k.BoostedStations |= bit;
                            k.CollectStar(station, k.Lane < 0 ? 0 : 1, Time);
                            Boost(k, 52, 1.5f, 4);
                        }
                    }
                    else if (station.Type == SimStation.Ramp && (k.Air > 0 || k.Piloting) && Math.Abs(k.Lane) <= 6.5f &&
                        k.Height >= 1 && k.Height <= 7)
                        k.CollectStar(station, 0, Time);
                }
                if (k.Distance >= end) continue;
                if (crossing && !k.Piloting && station.Type == SimStation.Ramp && old < station.D && k.Distance >= station.D &&
                    !k.Rail && !k.OnRamp && k.Air <= 0 && Math.Abs(k.Lane) <= 6.5f)
                    StartRamp(k,station.D,0);
                if (won) continue;
                k.UpcomingStation = station.Index;
                k.StationGap = Math.Max(0, station.D - k.Distance);
                k.RampAhead = station.Type == SimStation.Ramp;
                break;
            }
        }
    }
}
