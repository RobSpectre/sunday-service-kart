using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // Turn a flipping kart about the middle of its body, so the driver
        // never swings through the road, and a tipped one about the wheels
        // that carry it.
        Vector3 TrickOffset(SimKart k,Quaternion attitude)
        {
            var offset=Vector3.zero;
            if(k.Air>0 && (k.Chain>0 || k.GrabPose>0))
            {
                var pivot=Vector3.up*(1.06f*Mathf.Clamp01(k.Height*2));
                offset=pivot-attitude*pivot;
            }
            else if(k.Wheelie!=0)
            {
                var body=bodies[k.KartId];
                bool tail=k.Wheelie<0 || k.GrindKind==SimRace.SmithGrind;
                var wheel=new Vector3(0,0,tail?body.RearAxle.y:body.FrontAxle.y);
                var level=Quaternion.Euler((k.Pitch-k.Wheelie)*Rad,k.Yaw*Rad,k.Roll*Rad);
                offset=level*wheel-attitude*wheel;
            }
            return offset;
        }

        // Sparks fly backwards from whatever touches the rail, out to both sides.
        void GrindSparks(int i,SimKart k,float dt)
        {
            float z=k.GrindKind==SimRace.Boardslide?0:k.GrindKind==SimRace.Nosegrind?.96f:k.GrindKind==SimRace.SmithGrind?-.96f:-.4f;
            var turn=Rotation(k.Motion);
            var contact=shown[k.Seat]+turn*new Vector3(0,.10f,z);
            var forward=turn*Vector3.forward*(k.GroundSpeed*.16f);
            int n=Mathf.Clamp(Mathf.RoundToInt(dt*(300+180*k.Grind)),3,12);
            for(int j=0;j<n;j++)
            {
                float q=sim.Time*47+j*2.39f, side=Mathf.Sin(q*1.7f), up=.5f+.5f*Mathf.Sin(q*2.9f);
                sparks[i].Emit(new ParticleSystem.EmitParams {
                    position=contact+turn*new Vector3(side*.55f,0,.25f*Mathf.Cos(q)),
                    velocity=forward+turn*new Vector3(side*5.5f,1.6f+4.6f*up,-3.5f*up),
                    startLifetime=.16f+.18f*up,startSize=.045f+.05f*up,
                    startColor=Color.Lerp(new Color(1,.95f,.55f),new Color(1,.45f,.05f),.5f+.5f*side)
                },1);
            }
        }
    }
}
