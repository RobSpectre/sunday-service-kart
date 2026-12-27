using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    // One landing of washable paint, in the frame of whoever caught it:
    // right, up and forward from the middle of the body. The race writes
    // stains and never reads them, so only the view depends on them. What
    // slows a kart down is the plain count in SimKart.PaintOn.
    public struct SimStain
    {
        public int Paint, KartId;
        public bool OnFoot;
        public float Time, Dose, X, Y, Z;
    }

    public sealed partial class SimKart
    {
        // A ring of the latest hits. StainCount keeps rising.
        public readonly SimStain[] Stains = new SimStain[8];
        public int StainCount;
    }

    public sealed partial class SimRace
    {
        // Paint is the shooter's driver ID, which selects its colour.
        public void Stain(SimKart k, SimKart by, SimPose at, int marks)
        {
            float x = at.X-k.X, y = at.Y-k.Y-1.1f, z = at.Z-k.Z;
            float s = Sin(k.Yaw), c = Cos(k.Yaw);
            float side = x*c-z*s, front = x*s+z*c;
            float length = (float)Math.Sqrt(side*side+y*y+front*front);
            if (length < .05f) { side = 0; y = .3f; front = -1; length = 1.044f; }
            k.Stains[k.StainCount++%k.Stains.Length] = new SimStain {
                Paint = by.Id, KartId = k.KartId, OnFoot = k.Running, Time = Time,
                Dose = PaintCoat.Dose(marks), X = side/length, Y = y/length, Z = front/length
            };
        }
    }

    // How the stains on one body build up and wear off. A small list of
    // splats, oldest first, so the latest colour is on top.
    public sealed class PaintCoat
    {
        public const int Layers = 4;

        public struct Layer
        {
            public int Paint;
            public float At, Life, Amount, X, Y, Z;
            public float Spent(float time) => Math.Min(1,Math.Max(0,(time-At)/Life));
        }

        public readonly List<Layer> Wet = new List<Layer>(Layers);
        public int Count => Wet.Count;

        // One light bead leaves a splat, a balloon launcher fills most of a kart.
        public static float Dose(int marks) => Math.Min(.8f,.22f+.08f*marks);
        public static float LifeOf(float amount) => 11.6f+2.4f*amount;

        // True when a layer has dripped off.
        public bool Dry(float time)
        {
            int count = Count;
            for (int i = count-1; i >= 0; i--)
                if (time >= Wet[i].At+Wet[i].Life) Wet.RemoveAt(i);
            return Count != count;
        }

        // Paint from one shooter builds up where it lands. With every layer
        // in use, a new colour goes over the oldest.
        public void Hit(SimStain s, float time)
        {
            Dry(time);
            int near = -1, same = -1;
            for (int i = 0; i < Count; i++)
            {
                if (Wet[i].Paint != s.Paint) continue;
                same = i;
                if (near < 0 && Wet[i].X*s.X+Wet[i].Y*s.Y+Wet[i].Z*s.Z > .4f) near = i;
            }
            var layer = new Layer { Paint = s.Paint, X = s.X, Y = s.Y, Z = s.Z };
            if (near < 0 && (Count < Layers || same < 0))
            {
                if (Count == Layers) Wet.RemoveAt(0);
            }
            else
            {
                if (near < 0) near = same;
                layer = Wet[near];
                Wet.RemoveAt(near);
                layer.Amount *= 1-layer.Spent(time);
                float w = s.Dose/(s.Dose+layer.Amount);
                float x = layer.X+(s.X-layer.X)*w, y = layer.Y+(s.Y-layer.Y)*w, z = layer.Z+(s.Z-layer.Z)*w;
                float length = (float)Math.Sqrt(x*x+y*y+z*z);
                // Opposite sides meet halfway round, never inside the kart.
                if (length < .2f) { x = s.X; y = s.Y; z = s.Z; length = 1; }
                layer.X = x/length; layer.Y = y/length; layer.Z = z/length;
            }
            layer.Amount = 1-(1-layer.Amount)*(1-s.Dose);
            layer.Life = LifeOf(layer.Amount);
            layer.At = time;
            Wet.Add(layer);
        }

        // How much paint is still on, for the drips.
        public float Amount(float time)
        {
            float dry = 1;
            foreach (var l in Wet) dry *= 1-l.Amount*(1-l.Spent(time));
            return 1-dry;
        }
    }
}
