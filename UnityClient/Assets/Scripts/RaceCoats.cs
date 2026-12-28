using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // Wet paint on the field. Every kart and every driver has a coat, so both
    // keep their own paint when they part. Fed by SimKart.Stains.
    sealed partial class RaceWorld
    {
        static readonly int CoatTime=Shader.PropertyToID("_CoatTime");
        PaintCoat[] shellCoats, suitCoats;
        int[] stainsSeen;
        float[] nextDrip;
        ParticleSystem spots;
        int drips, wetFrames;
        float coatClock, coatsAt;

        struct Drip
        {
            public float lands;
            public Vector3 at;
            public Color tint;
            public int seed;
        }
        readonly Queue<Drip> falling=new Queue<Drip>();

        void PrepareCoats()
        {
            int n=sim.Karts.Length;
            shellCoats=new PaintCoat[bodies.Length];suitCoats=new PaintCoat[n];
            stainsSeen=new int[n];nextDrip=new float[n];
            for(int i=0;i<bodies.Length;i++)shellCoats[i]=new PaintCoat();
            for(int i=0;i<n;i++)
            {
                suitCoats[i]=new PaintCoat();
                stainsSeen[i]=sim.Karts[i].StainCount;
            }
            spots=ItemLayer(splashPaint,false);
            spots.name="Paint spots";
            spots.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.HorizontalBillboard;
            // Load the wet shader behind the starting lights, not on a hit.
            WetField(true);
        }

        internal string Painted
        {
            get
            {
                int shells=0,suits=0;
                foreach(var coat in shellCoats)if(coat.Count>0)shells++;
                foreach(var coat in suitCoats)if(coat.Count>0)suits++;
                return $"{shells} karts and {suits} drivers wet";
            }
        }

        void WetField(bool on)
        {
            for(int i=0;i<bodies.Length;i++)
            {
                if(on || shellCoats[i].Count==0)bodies[i].ShowCoat(on);
                if(i<riders.Length && (on || suitCoats[i].Count==0))riders[i].ShowDriverCoat(on);
            }
        }

        void DrawCoats(float time)
        {
            Shader.SetGlobalFloat(CoatTime,time);
            coatClock=time;
            if(wetFrames<3 && ++wetFrames==3)WetField(false);
            foreach(var k in sim.Karts)
            {
                int i=k.Seat, ring=k.Stains.Length;
                if(stainsSeen[i]<k.StainCount)
                {
                    int shell=-1;
                    for(int n=Mathf.Max(stainsSeen[i],k.StainCount-ring);n<k.StainCount;n++)
                    {
                        var stain=k.Stains[n%ring];
                        if(!stain.OnFoot)
                        {
                            shell=stain.KartId;
                            shellCoats[shell].Hit(stain,stain.Time);
                            bodies[shell].PaintBody(shellCoats[shell],paintColors);
                            stain.Dose*=.85f;
                        }
                        suitCoats[i].Hit(stain,stain.Time);
                    }
                    stainsSeen[i]=k.StainCount;
                    riders[i].PaintDriver(suitCoats[i],paintColors);
                }
                if(suitCoats[i].Dry(time))riders[i].PaintDriver(suitCoats[i],paintColors);
            }
            for(int i=0;i<shellCoats.Length;i++)
                if(shellCoats[i].Dry(time))bodies[i].PaintBody(shellCoats[i],paintColors);
        }

        // Soap and water, or a lucky shoe.
        void WashCoats(SimKart k)
        {
            int i=k.Seat;
            stainsSeen[i]=k.StainCount;
            suitCoats[i].Wet.Clear();
            riders[i].PaintDriver(suitCoats[i],paintColors);
            if(k.Running)return;
            shellCoats[k.KartId].Wet.Clear();
            bodies[k.KartId].PaintBody(shellCoats[k.KartId],paintColors);
        }

        // Drops leave the sills and bumpers of a painted kart, or the coat
        // of a runner, and dot the road behind.
        void ShedPaint(float time)
        {
            while(falling.Count>0 && falling.Peek().lands<=time)
            {
                var d=falling.Dequeue();
                spots.Emit(new ParticleSystem.EmitParams{
                    position=d.at,velocity=Vector3.zero,startColor=d.tint,startLifetime=6.5f,
                    startSize=.3f+.31f*Scattered(d.seed),rotation=d.seed*137%360,angularVelocity=0
                },1);
            }
            foreach(var k in sim.Karts)
            {
                if(k.Aloft)continue;
                int i=k.Seat;
                var coat=k.Running?suitCoats[i]:shellCoats[k.KartId];
                if(coat.Count==0 || time<nextDrip[i] || !NearPlayer(shown[i],80))continue;
                // A soaked kart sheds faster than one with a single splat.
                nextDrip[i]=Mathf.Max(nextDrip[i],time-.1f)+
                    (RaceGraphics.Fast?.16f:.085f)/Mathf.Clamp(coat.Amount(time),.25f,1);
                int n=++drips;
                float edge=2*Scattered(n+.3f)-1, side=n%4<2?-1:1;
                var local=k.Running?new Vector3(edge*.34f,.75f,side*.26f):
                    n%2==0?new Vector3(edge*.8f,.36f,-1.5f):new Vector3(side*.93f,.34f,edge*1.35f);
                var at=vehicles[i].transform.TransformPoint(local);
                var carry=k.Running?Vector3.zero:Rotation(k.Motion)*Vector3.forward*(k.GroundSpeed*.45f);
                var tint=paintColors[coat.Wet[(int)(Scattered(n)*coat.Count)].Paint];
                float ground=shown[i].y-k.Height+.105f, fall=Mathf.Max(.05f,at.y-ground);
                float flight=Mathf.Sqrt(2*fall/16.2f);
                Fleck(drops,at,carry,tint,.13f+.1f*Scattered(n+.9f),flight*1.25f,n);
                if(falling.Count>160)falling.Dequeue();
                var land=at+carry*flight;
                falling.Enqueue(new Drip{lands=time+flight,at=new Vector3(land.x,ground,land.z),tint=tint,seed=n});
            }
        }

        // Repeatable without the race's random stream.
        static float Scattered(float n)=>Mathf.Repeat(Mathf.Sin(n*91.7f+4.1f)*437.585453f,1);
    }
}
