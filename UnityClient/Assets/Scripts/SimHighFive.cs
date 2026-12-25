using System;
using System.Collections.Generic;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public int PalIndex { get; internal set; }
        public bool WonCrown => Stars==SimRace.PartyCount && HighFives==3;
        public int HighFives { get; internal set; }
        internal int Greeted;
        public float FiveAt { get; internal set; } = -100;
    }

    public struct SimPal
    {
        public int Friend;
        public float D, Lane;
    }

    public sealed partial class SimRace
    {
        public SimPal[] Pals { get; private set; } = Array.Empty<SimPal>();
        public bool BunnyEars { get; private set; }
        public const float PawRadius = 3.2f;

        // Keep a clear run-up and leave space for landing. As with stations,
        // the choice of blocks doesn't change where the markers appear.
        void BuildPals()
        {
            BunnyEars = true;
            foreach (var s in Stations)
                if (s.Type != (s.Index%2)*2) BunnyEars = false;
            var pals = new List<SimPal>(3);
            for (int index=0; index<3; index++)
            {
                float ideal = Length*(1+index*2)/6, best = float.PositiveInfinity;
                float lane = (Track.Id+index)%2 == 0 ? -4.3f : 4.3f;
                int position = -1;
                float last=Math.Min(Length-120,Length*(index+1)/3);
                for (int p=150; p<=last; p+=5)
                {
                    if ((index>0 && p-pals[index-1].D<240) || Math.Abs(p-ideal)>=best) continue;
                    bool clear=true, crate=false;
                    foreach (var c in Track.Cuts)
                        if (p>c.Start-66 && p<c.End+75) clear=false;
                    foreach (var a in Track.Pads)
                        if (a.Type!=0 && p>a.D-32 && p<a.D+a.Size+68) clear=false;
                        else if (a.Type==0 && Math.Abs(p-a.D)<30) crate=true;
                    if (!clear) continue;
                    float space=float.PositiveInfinity,prior=float.PositiveInfinity;
                    foreach (var s in Stations)
                    {
                        space=Math.Min(space,Math.Abs(s.D-p));
                        if(p>s.D)prior=Math.Min(prior,p-s.D);
                    }
                    if (space<65) continue;
                    float turn=1-Cos(CourseYaw(p,-1)-CourseYaw(p-65,-1));
                    float score=Math.Abs(p-ideal)+Math.Max(0,147-prior)*14+
                        Math.Max(0,155-space)*3+turn*780+(crate?160:0);
                    if (score>=best) continue;
                    var pose=Sample(p,lane);
                    if (SolidAt(pose.X,pose.Y+2.5f,pose.Z,1.4f)) continue;
                    best=score;
                    position=p;
                }
                if (position<0) break;
                pals.Add(new SimPal{D=position,Lane=lane,Friend=(index+Track.Id)%3});
            }
            Pals=pals.ToArray();
        }

        void MeetPal(SimKart k,float old)
        {
            if (k.CPU || k.PalIndex>=Pals.Length) return;
            var pal=Pals[k.PalIndex];
            if (k.Distance<pal.D) return;
            k.PalIndex++;
            if (k.Cut>=0 || old>=pal.D || k.Distance-old>4 ||
                Math.Abs(k.Lane-pal.Lane)>PawRadius || k.Height>4) return;
            // Friends can cheer a driver on each pass. Each distinct
            // friend contributes once to the three-paw crown.
            int friend = 1 << pal.Friend;
            if ((k.Greeted & friend)==0)
            {
                k.Greeted |= friend;
                k.HighFives++;
            }
            k.FiveAt=Time;
            Boost(k,50,1.25f,4);
        }
    }
}
