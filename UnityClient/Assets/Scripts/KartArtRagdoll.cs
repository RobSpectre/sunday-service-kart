using UnityEngine;

namespace SundayServiceKart
{
    // Loose drivers. Elbows, gloves, knees, shoes and the head are points
    // with their own momentum in the world, held on sticks. Whatever the
    // kart does under them, they arrive late. Nothing here is ever read
    // back by the race.
    public sealed partial class KartArtInstance
    {
        struct Loose
        {
            Vector3 at, speed;
            bool set;

            public void Reset()=>set=false;

            // Fall freely, then get pulled back to within reach of the
            // joint. The yank is what whips the next point along.
            public Vector3 Swing(Vector3 joint,float reach,Vector3 along,Vector3 drift,float gravity,float drag,float dt)
            {
                if(!set || (at-joint).sqrMagnitude>16)
                {
                    set=true;
                    at=joint+along*reach;
                    speed=drift;
                }
                if(dt<=0)return at;
                var from=at;
                speed+=Vector3.down*(gravity*dt);
                speed=Vector3.Lerp(speed,drift,1-Mathf.Exp(-drag*dt));
                at+=speed*dt;
                var arm=at-joint;
                float length=arm.magnitude;
                at=joint+(length<.001f?along:arm/length)*reach;
                speed=Vector3.ClampMagnitude((at-from)/dt-drift,22)+drift;
                return at;
            }

            // Keep the point out of the body it hangs from.
            public Vector3 Avoid(Vector3 joint,float reach,Vector3 away,float least)
            {
                var arm=(at-joint)/reach;
                float side=Vector3.Dot(arm,away);
                if(side>=least)return at;
                arm=(arm+away*(least-side)).normalized;
                return at=joint+arm*reach;
            }

            // Fold the stick when there is a floor in the way.
            public Vector3 Rest(Vector3 joint,float reach,Vector3 up,Vector3 ahead,float drop)
            {
                var arm=(at-joint)/reach;
                float least=Mathf.Clamp(-drop/reach,-1,.8f), side=Vector3.Dot(arm,up);
                if(side>=least)return at;
                var flat=arm-up*side;
                if(flat.sqrMagnitude<.0004f)flat=ahead;
                return at=joint+(flat.normalized*Mathf.Sqrt(1-least*least)+up*least)*reach;
            }
        }

        struct LooseLimb
        {
            Loose elbow, glove, knee, shoe;

            public void Reset()
            {
                elbow.Reset();glove.Reset();knee.Reset();shoe.Reset();
            }

            // The arm chain rests along its forward axis, the leg downwards.
            public void Flail(Limb limb,Transform torso,Vector3 side,Vector3 drift,float amount,float legs,float drop,float scale,float dt)
            {
                var up=torso.up;
                var shoulder=limb.arm.position;
                float upper=Mathf.Max(.2f,limb.elbow.localPosition.magnitude)*scale, fore=.58f*scale;
                elbow.Swing(shoulder,upper,(side+up).normalized,drift,13,1.2f,dt);
                var bend=elbow.Avoid(shoulder,upper,side,.12f);
                glove.Swing(bend,fore,(bend-shoulder).normalized,drift,13,.8f,dt);
                var hand=glove.Avoid(bend,fore,(bend-shoulder)/upper,-.35f);
                Aim(limb.arm,bend-shoulder,up,Vector3.forward,amount);
                Aim(limb.elbow,hand-bend,up,Vector3.forward,amount);

                if(limb.thigh.gameObject.activeSelf!=legs>0)limb.thigh.gameObject.SetActive(legs>0);
                if(legs<=0)return;
                var hip=limb.thigh.position;
                float thigh=Mathf.Max(.2f,limb.shin.localPosition.magnitude)*scale;
                float shin=Mathf.Max(.2f,limb.shoe.localPosition.magnitude)*scale;
                knee.Swing(hip,thigh,(torso.forward-up).normalized,drift,17,1.1f,dt);
                knee.Avoid(hip,thigh,-up,-.25f);
                var joint=knee.Rest(hip,thigh,up,torso.forward,drop*.5f);
                shoe.Swing(joint,shin,-up,drift,17,.8f,dt);
                shoe.Avoid(joint,shin,(joint-hip)/thigh,-.2f);
                var foot=shoe.Rest(joint,shin,up,torso.forward,drop+Vector3.Dot(joint-hip,up));
                Aim(limb.thigh,joint-hip,torso.forward,Vector3.down,legs);
                Aim(limb.shin,foot-joint,torso.forward,Vector3.down,legs);
                limb.shoe.localRotation=Quaternion.Slerp(limb.shoe.localRotation,Quaternion.Euler(28,0,0),legs);
            }

            static void Aim(Transform joint,Vector3 along,Vector3 hint,Vector3 rest,float amount)
            {
                if(along.sqrMagnitude<.0001f)return;
                var turn=Quaternion.LookRotation(along,hint)*Quaternion.Inverse(
                    rest==Vector3.forward?Quaternion.identity:Quaternion.LookRotation(rest,Vector3.forward));
                joint.rotation=Quaternion.Slerp(joint.rotation,turn,amount);
            }
        }

        LooseLimb looseLeft, looseRight;
        Loose looseHead;
        Vector3 beltAt, beltSpeed;
        bool belted;

        internal void TidyDriver() { if(driver)driver.Tidy(); }
        internal void Tidy()
        {
            looseLeft.Reset();looseRight.Reset();looseHead.Reset();
            belted=false;
        }

        // The belt gives. The driver flies up to its end, comes back down
        // on the seat and leans whichever way the kart threw them.
        internal void FlailSeated(Vector3 drift,float amount,float floor,float dt)
        {
            if(!driver)return;
            var d=driver;
            var seat=d.transform.parent;
            float scale=seat.lossyScale.y;
            var home=seat.position;
            if(!d.belted || (d.beltAt-home).sqrMagnitude>9)
            {
                d.belted=true;
                d.beltAt=home;
                d.beltSpeed=drift;
            }
            if(dt>0)
            {
                d.beltSpeed+=(Vector3.down*17+(home-d.beltAt)*135)*dt;
                d.beltSpeed=Vector3.Lerp(d.beltSpeed,drift,1-Mathf.Exp(-3.4f*dt));
                d.beltAt+=d.beltSpeed*dt;
            }
            var give=Quaternion.Inverse(seat.rotation)*(d.beltAt-home)/scale;
            var held=new Vector3(Mathf.Clamp(give.x,-.34f,.34f),Mathf.Clamp(give.y,-.05f,.78f),Mathf.Clamp(give.z,-.26f,.38f));
            if((held-give).sqrMagnitude>.0001f)
            {
                // A hard stop at the end of the belt, with a little spring.
                var stop=home+seat.rotation*held*scale;
                if(dt>0)d.beltSpeed+=(stop-d.beltAt)/dt*.35f;
                d.beltSpeed=Vector3.ClampMagnitude(d.beltSpeed-drift,14)+drift;
                d.beltAt=stop;
            }
            d.staged=true;
            d.transform.localPosition=held*amount;
            d.transform.localRotation=Quaternion.Slerp(Quaternion.identity,
                Quaternion.Euler(held.z*74,held.x*-38,held.x*-82),amount);
            // Upside down on the road, everyone tucks their head in. First
            // back into the seat, as far as its floor, then forwards.
            float over=-Vector3.Dot(seat.up,Vector3.up), lift=held.y*amount;
            if(over>.2f)
            {
                float need=(floor-d.head.position.y)/over+1.25f*scale;
                if(need>0)
                {
                    float sink=Mathf.Min(need,(lift+.12f)*scale);
                    lift-=sink/scale;
                    d.transform.position-=seat.up*sink;
                    float tall=2.4f*scale, duck=Mathf.Acos(Mathf.Clamp(1-(need-sink)/tall,.3f,1));
                    d.transform.RotateAround(d.transform.TransformPoint(0,-.99f,0),seat.right,duck*Mathf.Rad2Deg);
                }
            }
            // The floor of the lowest kart is half a metre above the road.
            float drop=transform.InverseTransformPoint(d.left.thigh.position).y-.62f;
            d.Dangle(drift,amount,Mathf.InverseLerp(.2f,.42f,lift)*amount,drop,scale,dt);
        }

        // Out of the kart there's nothing to hold on to.
        internal void FlailFree(Quaternion torso,Vector3 drift,float amount,float dt)
        {
            var d=driver;
            d.staged=true;
            d.transform.SetLocalPositionAndRotation(Vector3.up*(1.957f-.46f*amount),
                Quaternion.Slerp(Quaternion.identity,torso,amount));
            d.Dangle(drift,amount,Mathf.Max(.02f,amount),9,d.transform.parent.lossyScale.y,dt);
        }

        // The legs have this much room below the hips.
        void Dangle(Vector3 drift,float amount,float legs,float drop,float scale,float dt)
        {
            var body=transform;
            var up=body.up;
            var neckAt=body.TransformPoint(neck);
            looseHead.Swing(neckAt,scale,up,drift,9,2.4f,dt);
            var top=looseHead.Avoid(neckAt,scale,up,.52f)-neckAt;
            var nod=Quaternion.FromToRotation(up,top)*body.rotation;
            head.rotation=Quaternion.Slerp(head.rotation,nod,amount);
            looseLeft.Flail(left,body,-body.right,drift,amount,legs,drop,scale,dt);
            looseRight.Flail(right,body,body.right,drift,amount,legs,drop,scale,dt);
        }

        // A tyre on its own, wherever the race wants to show it. Suspend and
        // Pose put it back on its hub in the next frame.
        internal void PlaceWheel(int i,Vector3 at,Quaternion turn)
        {
            if(i<count)wheels[i].SetPositionAndRotation(at,turn);
        }
        internal float WheelRadius(int i)=>i<count?Mathf.Max(.24f,axles[i].y*tireRadius):.4f;
        internal Vector3 WheelHome(int i)=>i<count?transform.TransformPoint(WheelRest(i)):transform.position;
    }
}
