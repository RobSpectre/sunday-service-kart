using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed class SimGate
    {
        public const int Air = 0, Slalom = 1, Service = 2;
        public int Kind, Step;
        public float Distance, Lane;
        public SimPose Pose;
        internal readonly int[] Crossed = new int[SimRace.DriverCount];
    }

    public sealed partial class SimKart
    {
        public int GateStreak;
        public float GateAt = -100;
        internal int NextGate = -1;
    }

    public sealed partial class SimRace
    {
        public readonly List<SimGate> Gates = new List<SimGate>();

        // Stations are measured on the rounded race spline. The first pair
        // are split service / sprint lanes. Signed stations after that start
        // three-gate runs, with the sign setting the side of the first turn.
        static readonly int[][] Sections = {
            new[]{ 1059,-3975,  633,-1668,3069,-4101 }, // Sharon
            new[]{-1566, 2667, -660,1350,-2181 },       // Medicine Lodge
            new[]{  594,-2061,  228,-1023,1896 },        // Old Town
            new[]{ -495, 2049, -285,783,-1443 },         // East Village
            new[]{  882,-3393,  681,-1455,2604 },        // Kiowa
            new[]{ -849, 3255, -216,1389,-2409,3444 },   // Sun City
            new[]{  756,-2832, -339,1179,-2283,3054 },   // Riverwalk
            new[]{ -699, 2514,  318,-1143,2091 },        // Towne West
            new[]{ 1173,-4425, -903,1869,-3471 },        // Boeing
            new[]{ -762, 2961,  396,-1245,2298 },        // Battery Park
            new[]{  729,-2766, -1089,2115,-2958 },       // Times Square
            new[]{ -960, 3714, -444,1572,-3219,4077 },   // Williamsburg
            new[]{  821,-2720, -293,1235,-2277,3660 },   // Gyp Hills
            new[]{ -468, 2318,  295,-1650,2844,-4026 },  // Hutchinson
            new[]{ 1184,-4250, -285,2222,-3308,5205 },   // Two Bridges
            new[]{ -933, 3729,  394,-1692,2963,-4238 },   // London
            new[]{ 1361,-4228, -329,1552,-2377,4712 },    // St. Petersburg
            new[]{ -927, 3011,  371,-1408,2106,-3602 },   // Prague
            new[]{ 1008,-2914, -376,1511,-2306,3982 }     // Shenzhen
        };

        void BuildGates()
        {
            if (!Track.CrossSlope || Track.Id < 0 || Track.Id >= Sections.Length) return;
            var stations = Sections[Track.Id];
            for (int i=0; i<stations.Length; i++)
            {
                int d = Math.Abs(stations[i]), side = Math.Sign(stations[i]);
                if (i<2)
                {
                    if (!Trial) Gate(SimGate.Service,d,side*4.35f,0);
                    continue;
                }
                for (int j=0; j<3; j++)
                {
                    float at = d + j*40;
                    float bend = Angle(Sample(at+16).Yaw-Sample(at-16).Yaw);
                    // Favour the inside of a bend. Reduce the lateral swing on
                    // tight corners where a full slalom would cross a kerb.
                    float offset = side*(j==1 ? -3.55f : 3.55f);
                    float lane = offset + Clamp(bend*3,-1.85f,1.85f);
                    Gate(SimGate.Slalom,at,lane,j);
                }
            }
            foreach (var pad in Track.Pads)
            {
                if (pad.Type != 1 || Math.Abs(Angle(Sample(pad.D+30).Yaw-Sample(pad.D).Yaw)) > .21f) continue;
                // The top of the flight arc is about 18 m past the ramp lip.
                Gate(SimGate.Air,pad.D+24,pad.X,0);
            }
        }

        void Gate(int kind, float d, float lane, int step)
        {
            Gates.Add(new SimGate { Kind=kind, Distance=d, Lane=lane, Pose=Sample(d,lane), Step=step });
        }

        void PassGates(SimKart k, float old)
        {
            if (k.Cut>=0 || k.Running || k.Rail || k.Reversing || k.OnRamp ||
                k.Hit>Time || k.Speed<7 || k.MissedGate || k.Distance-old>4) return;
            for (int i=0; i<Gates.Count; i++)
            {
                var g=Gates[i];
                float gap=Wrap(g.Distance-old);
                if (gap<=0 || gap>k.Distance-old) continue;
                int lap=1+(int)Math.Floor((old+gap)/Length);
                if (lap<=g.Crossed[k.Seat]) continue;
                g.Crossed[k.Seat]=lap;
                bool aligned=Math.Abs(k.Lane-g.Lane)<2.72f;
                if (g.Kind==SimGate.Air)
                {
                    if (!aligned || k.Air<=0 || k.Height<1.25f || k.Height>5.25f) continue;
                    bool trick=k.Chain>0;
                    Boost(k,trick?56:50,trick?1.65f:1.07f,3);
                    Say(k,trick?"Showstopper!":"Air ring!");
                }
                else if (g.Kind==SimGate.Service)
                {
                    if (k.Air>0) continue;
                    if (aligned)
                    {
                        Service(k,22,54);
                        Say(k,"Pit stop!");
                    }
                    else if (Math.Abs(k.Lane+g.Lane)<2.72f)
                    {
                        Boost(k,52,1.5f,4);
                        Say(k,"Express lane!");
                    }
                    else continue;
                }
                else
                {
                    if (!aligned || (g.Step!=0 && i!=k.NextGate))
                    {
                        k.NextGate=-1;
                        k.GateStreak=0;
                        continue;
                    }
                    k.GateStreak=g.Step+1;
                    k.NextGate=g.Step==2 ? -1 : i+1;
                    if (g.Step==2)
                    {
                        Boost(k,58,2.1f,5);
                        Say(k,"Slalom turbo!");
                    }
                }
                if (g.Kind!=SimGate.Slalom) { k.GateStreak=0; k.NextGate=-1; }
                k.GateAt=Time;
            }
        }
    }
}
