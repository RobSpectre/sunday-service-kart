using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // Every casting part of a kart is drawn again for each shadow cascade.
        // Across a full grid that costs more than the karts themselves, so a
        // distant one keeps only its painted contact shadow.
        const float CastNear=38, CastFar=44;
        readonly bool[] resting=new bool[SimRace.GridSize];
        readonly MeshRenderer[][] casting=new MeshRenderer[SimRace.GridSize][];

        void RestShadows(int i,SimKart k,Vector3 pos)
        {
            // Parked and borrowed karts can be far from their seat's driver.
            bool rest=!k.Running && k.KartId==k.Seat && !NearPlayer(pos,resting[i]?CastNear:CastFar);
            CastShadows(i,!rest);
            // A seated driver's arms are a pixel wide from here, and past the
            // last step the whole kart is a few pixels.
            float arms=RaceGraphics.Fast?40:70, gone=RaceGraphics.Fast?180:340;
            bool seated=!k.Running && k.KartId==k.Seat;
            Simplify(i,!seated || NearPlayer(pos,thinned[i]>0?arms:arms+6)?0:NearPlayer(pos,thinned[i]>1?gone:gone+10)?1:2);
        }

        // The union of the local views decides, like the pickups. Every part
        // stays loaded, posed and in its place in the race.
        readonly int[] thinned=new int[SimRace.GridSize];
        readonly MeshRenderer[][] thinning=new MeshRenderer[SimRace.GridSize][];
        void Simplify(int i,int level)
        {
            if(level==thinned[i])return;
            if(thinned[i]==0)thinning[i]=vehicles[i].GetComponentsInChildren<MeshRenderer>(true);
            thinned[i]=level;
            foreach(var part in thinning[i])
            {
                if(!part)continue;
                string joint=part.transform.parent.name;
                part.forceRenderingOff=level==2 || level==1 && (joint=="arm" || joint=="elbow");
            }
        }

        void CastShadows(int i,bool cast)
        {
            bool rest=!cast;
            if(rest==resting[i])return;
            resting[i]=rest;
            if(rest)
            {
                var parts=new List<MeshRenderer>();
                foreach(var part in vehicles[i].GetComponentsInChildren<MeshRenderer>(true))
                    if(part.shadowCastingMode==ShadowCastingMode.On || part.shadowCastingMode==ShadowCastingMode.ShadowsOnly)parts.Add(part);
                casting[i]=parts.ToArray();
            }
            foreach(var part in casting[i])
                if(!part)continue;
                else if(part.shadowCastingMode==ShadowCastingMode.ShadowsOnly)part.enabled=cast;
                else part.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;
        }
    }
}
