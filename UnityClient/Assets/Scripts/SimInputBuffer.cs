using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // Preserve every ordered frame. Only presentation timing is local.
    // A small playback delay absorbs network bursts without predicting inputs.
    internal sealed class SimInputBuffer
    {
        readonly Queue<int[]> pending = new Queue<int[]>();
        double credit;
        bool playing;
        int target = 4;
        int[] first;
        public float Fraction => playing ? (float)Math.Min(1, credit) : 1;
        public int Received { get; private set; }
        public int Stalls { get; private set; }
        public int Count => pending.Count;

        public bool Add(int frame, int[] inputs)
        {
            if (frame != Received) return false;
            // Each 120 Hz pair produces one 60 Hz command. Use fresh axes
            // and holds, retaining taps from either half of the interval.
            Received++;
            if ((frame & 1)==0) { first=inputs; return true; }
            for(int i=0;i<inputs.Length;i++)
                if(inputs[i]>=0 && first[i]>=0)inputs[i]|=first[i] & ((first[i]>>23!=0 ? 767 : 1023)<<5);
            pending.Enqueue(inputs);
            return true;
        }

        public int[] Take() => pending.Dequeue();

        public int Due(double seconds)
        {
            if (!playing)
            {
                if (Count < target) return 0;
                playing = true;
                credit = 1;
            }
            else
            {
                // Correct sustained drift gently. A late batch must not
                // instantly fast-forward the camera by several steps.
                double reserve = Count - seconds*60;
                double rate = reserve > target+2 ? 1.03 : reserve < target-3 ? .98 : 1;
                credit += seconds * 60 * rate;
            }
            // A slow render or suspended window must not grow the queue
            // indefinitely. Never drain an entire delayed race in one Update.
            // At 3 FPS a single render already spans 20 physics ticks.
            // Permit up to one second of recovery without skipping commands.
            int steps = Math.Min(60, Math.Max((int)(credit + 1e-6), Count - target - 6));
            if (steps > Count)
            {
                Stalls++;
                target=Math.Min(7,target+1);
                playing = false;
                return Count;
            }
            credit = Math.Max(0, Math.Min(1, credit - steps));
            return steps;
        }
    }
}
