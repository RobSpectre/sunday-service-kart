using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Preserve every ordered frame. Only presentation timing is local.
    // Two extra ticks absorb short bursts without predicting other drivers.
    internal sealed class SimInputBuffer
    {
        readonly Queue<int[]> pending = new Queue<int[]>();
        double credit;
        bool playing;
        public int Received { get; private set; }
        public int Stalls { get; private set; }
        public int Count => pending.Count;

        public bool Add(int frame, int[] inputs)
        {
            if (frame != Received) return false;
            pending.Enqueue(inputs);
            Received++;
            return true;
        }

        public int[] Take() => pending.Dequeue();

        public int Due(double seconds)
        {
            if (!playing)
            {
                if (Count < 3) return 0;
                playing = true;
                credit = 1;
            }
            else credit += seconds * 60;
            // A slow render or suspended window must not grow the queue
            // indefinitely. Never drain an entire delayed race in one Update.
            int steps = Math.Min(8, Math.Max((int)(credit + 1e-6), Count - 5));
            if (steps > Count)
            {
                Stalls++;
                playing = false;
                return Count;
            }
            credit = Math.Max(0, Math.Min(8, credit - steps));
            return steps;
        }
    }
}
