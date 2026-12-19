using UnityEngine;

namespace SundayServiceKart
{
    // One component per loaded model. Only active racers receive pose updates.
    public sealed partial class KartArtInstance : MonoBehaviour
    {
        internal System.Action release;
        KartArtInstance driver;
        Transform head;
        Transform[] wheels;
        int count;
        Vector3[] axles;
        MeshRenderer lamps;
        MaterialPropertyBlock stop;
        float load, previousSpeed, lateral, lift, brakeGlow, wheelspin;

        // Rear contact patches in the vehicle frame, including fitted wheels.
        internal Vector2 RearAxle
        {
            get
            {
                for (int i=0; i<count; i++)
                {
                    var axle=WheelRest(i);
                    if (axle.z<0) return new Vector2(Mathf.Abs(axle.x), axle.z);
                }
                return new Vector2(.89f,-.96f);
            }
        }
        internal void Lights(MeshRenderer mesh)
        {
            lamps=mesh;
            stop=new MaterialPropertyBlock();
        }

        // Body moves on the springs while contact patches stay planted.
        internal void Suspend(SimKart k,float time,float dt,bool rough)
        {
            float v=k.GroundSpeed;
            if (k.Burnout || k.ReverseEntry)
            {
                float slip=k.Burnout?23+14*k.BurnCharge:19*Mathf.Clamp01(k.EntryAngle/90);
                for (int i=0;i<count;i++) if(axles[i].z<0)
                {
                    wheelspin=Mathf.Repeat(wheelspin+slip*dt*Mathf.Rad2Deg/Mathf.Max(.24f,WheelRest(i).y),360);
                    break;
                }
            }
            float decel=dt>0&&dt<.2f?Mathf.Clamp((previousSpeed-v)/dt,-19,35):0;
            previousSpeed=v;
            float phase=time-k.Landed;
            float hit=phase>=0&&phase<.47f?Mathf.Sin(phase*22)*Mathf.Exp(-phase*8):0;
            float bump=rough?Mathf.Min(1,v*.071f):0;
            // A short spring damps more quickly, a raised one allows extra
            // travel. The tyre contact patch is independent of body roll.
            float ease=1-Mathf.Exp(-dt*12/springTravel);
            float turn=k.Turn*.034f+k.DriftYaw*.075f;
            lateral=Mathf.Lerp(lateral,turn*Mathf.Clamp01(v/17),ease);
            load=Mathf.Lerp(load,decel*.0017f,ease);
            lift=Mathf.Lerp(lift,k.Air>0?.055f:0,ease);
            transform.localRotation=Quaternion.Euler((load+bump*.016f*Mathf.Cos(k.Travel*2))*Mathf.Rad2Deg*springTravel,
                0,(lateral+bump*.028f*Mathf.Sin(k.Travel*1.7f))*Mathf.Rad2Deg*springTravel);
            float compression=k.JumpCharge*(.167f+.016f*Mathf.Sin(time*53));
            if(k.Burnout)compression+=.045f+.013f*Mathf.Sin(time*69);
            transform.localPosition=new Vector3(0,springTravel*(lift-compression-.144f*hit+.054f*bump*Mathf.Abs(Mathf.Sin(k.Travel*2.4f))),0);
            var untilt=Quaternion.Inverse(transform.localRotation);
            for(int i=0;i<count;i++)
            {
                var rest=WheelRest(i);
                float ripple=bump*.026f*Mathf.Sin((k.Travel+rest.z)*3+rest.x);
                wheels[i].localPosition=untilt*(rest-transform.localPosition+Vector3.up*ripple);
            }
            if(lamps)
            {
                brakeGlow=Mathf.MoveTowards(brakeGlow,k.Braking?1:0,dt*16);
                stop.SetVector("_Glow",new Vector4(.35f+brakeGlow*1.8f,.004f+.31f*brakeGlow,.01f+.11f*brakeGlow,0));
                lamps.SetPropertyBlock(stop);
            }
        }
        Vector3 neck;
        Limb left, right;
        bool running;
        float reach;

        struct Limb
        {
            public Transform arm, elbow, thigh, shin, shoe;

            public void Rig(bool runner)
            {
                // Archive pivots are in character space. Parent the chains
                // while the actor is still at the origin and at unit scale.
                elbow.SetParent(arm, true);
                shin.SetParent(thigh, true);
                shoe.SetParent(shin, true);
                thigh.gameObject.SetActive(runner);
            }

            public void Stride(float s, float c, float pace, float lean, float cheer)
            {
                // Mid-stance, push-off, heel recovery, then reach. Knees flex
                // hardest on recovery and the shoe rolls up after toe-off.
                float lift = Mathf.Max(0, .7071f * (s - c));
                float hip = (43 * s - 11) * pace;
                float knee = (18 + 83 * lift * lift) * pace;
                float toe = Mathf.Clamp(hip + knee - 12 * pace, -12, 74);
                thigh.localRotation = Quaternion.Euler(hip - lean, 0, 0);
                shin.localRotation = Quaternion.Euler(knee, 0, 0);
                shoe.localRotation = Quaternion.Euler(toe - hip - knee, 0, 0);

                // Counter-swing the arm opposite its corresponding foot.
                float swing = 80 - 47 * pace * s;
                arm.localRotation = Quaternion.Euler(Mathf.Lerp(swing, -41, cheer), 33 * cheer, 0);
                elbow.localRotation = Quaternion.Euler((-19 - 62 * pace + 9 * s * pace) * (1 - cheer), 0, 0);
            }
        }

        internal void Bind(Transform node)
        {
            ref Limb side = ref (node.localPosition.x < 0 ? ref left : ref right);
            switch (node.name)
            {
                case "head": head = node; neck = node.localPosition; break;
                case "arm": side.arm = node; break;
                case "elbow": side.elbow = node; break;
                case "thigh": side.thigh = node; break;
                case "shin": side.shin = node; break;
                case "shoe": side.shoe = node; break;
                case "wheel":
                    if (wheels == null) { wheels = new Transform[4]; axles=new Vector3[4]; }
                    axles[count]=node.localPosition;
                    wheels[count++] = node;
                    break;
            }
        }

        internal void Attach(GameObject actor, Transform seat, bool runner, bool combine)
        {
            driver = actor.GetComponent<KartArtInstance>();
            driver.running = runner;
            driver.reach = combine ? .95f : 1;
            driver.left.Rig(runner);
            driver.right.Rig(runner);
            actor.name = "Driver";
            actor.transform.SetParent(seat, false);
            // The combine is reduced to 84% in the chassis export.
            if (combine) actor.transform.localScale = Vector3.one * .84f;
        }

        internal void Carry(Transform prop,float pitch,float pop)
        {
            driver.right.arm.localRotation=Quaternion.Euler(13,49,0);
            driver.right.elbow.localRotation=Quaternion.Euler(-13-pitch-6*pop,-49,0);
            var hand=driver.right.elbow;
            prop.SetPositionAndRotation(hand.TransformPoint(-.078f,.215f,.54f-.065f*pop),
                hand.rotation*Quaternion.Euler(0,-90,0));
        }

        // Layer a broad cartoon arc over the running pose. The two props have
        // the same grip but different silhouettes. Keep the head clear of the
        // camera during the high arc and let the free hand counterbalance it.
        internal void Swing(Transform prop, float t, int kind)
        {
            bool hammer = kind == SimRace.Hammer;
            float windup = Mathf.SmoothStep(0, 1, t / .2f);
            float sweep = Mathf.SmoothStep(0, 1, (t - .2f) / .36f);
            float returnToIdle = Mathf.SmoothStep(0, 1, (t - .59f) / .41f);
            float back = windup - sweep, across = sweep - returnToIdle;
            float snap = Mathf.Sin(sweep * Mathf.PI);
            var d = driver;
            d.right.arm.localRotation = Quaternion.Euler(
                27 - (hammer ? 51 : 22) * back + 5 * across, 43 + 30 * back - 76 * across, 0);
            d.right.elbow.localRotation = Quaternion.Euler(-29 + 20 * across, -11 - 26 * across, 0);
            d.left.arm.localRotation *= Quaternion.Euler(14 * (across - back), -45 * back, 0);
            d.head.localRotation *= Quaternion.Euler(8 * snap, -13 * across + 8 * back, 0);

            float yaw = -42 + 63 * back - (hammer ? 61 : 112) * across - 32 * snap;
            float rise = 34 + (hammer ? 39 : -8) * back - 23 * across - (hammer ? 53 : 22) * snap;
            // The iron dips into the strike and finishes high. The hockey
            // blade stays low through a full sweep, the bat loads up behind the shoulder.
            if (kind == SimRace.GolfClub) rise = 20 - 31 * back - 36 * snap + 42 * across;
            if (kind == SimRace.HockeyStick)
            {
                rise = -8 - 9 * snap;
                yaw += 16 * back - 14 * across;
            }
            if (kind == SimRace.WireBat)
            {
                rise = 53 - 20 * back - 42 * across - 22 * snap;
                yaw += 25 * back;
            }
            Quaternion pose = d.transform.rotation * Quaternion.Euler(0, yaw, rise);
            Vector3 palm = d.right.elbow.TransformPoint(-.078f, .045f, .317f);
            prop.SetPositionAndRotation(palm + pose * Vector3.right * (.64f * prop.localScale.x), pose);
        }

        internal void Pose(float steer, float spin, float cheer, float pace)
        {
            for (int i = 0; i < count; ++i)
            {
                Transform w = wheels[i];
                bool front=axles[i].z>0;
                float angle=spin * (.486f / Mathf.Max(.24f,axles[i].y*tireRadius))+(front?0:wheelspin);
                w.localRotation = Quaternion.Euler(angle, front ? 23f * steer : 0, 0);
            }
            if (driver) driver.Animate(steer, spin, cheer, pace);
        }

        internal void ChristAir(float pose)
        {
            var d=driver;
            d.staged=true;
            d.transform.localPosition=Vector3.up*(1.85f*pose);
            d.left.arm.localRotation=Quaternion.Euler(0,-94*pose,0);
            d.right.arm.localRotation=Quaternion.Euler(0,94*pose,0);
            d.left.elbow.localRotation=d.right.elbow.localRotation=Quaternion.identity;
            d.left.thigh.gameObject.SetActive(pose>.28f);
            d.right.thigh.gameObject.SetActive(pose>.28f);
            d.left.thigh.localRotation=Quaternion.Euler(-12*pose,0,-10*pose);
            d.right.thigh.localRotation=Quaternion.Euler(-12*pose,0,10*pose);
            d.left.shin.localRotation=d.right.shin.localRotation=Quaternion.Euler(20*pose,0,0);
            d.head.localRotation=Quaternion.Euler(-18*pose,0,0);
        }

        internal Transform Seat => driver.transform.parent;
        bool staged;

        // Stage both actors in world space after suspension and steering.
        // The same arm and leg chains work for every driver/chassis pairing.
        internal void Stunt(Vector3 pivot,Quaternion rotation,bool legs,float reach,float flail)
        {
            var d=driver;
            d.staged=true;
            d.transform.SetPositionAndRotation(pivot,rotation);
            d.left.thigh.gameObject.SetActive(legs);
            d.right.thigh.gameObject.SetActive(legs);
            d.left.arm.localRotation=Quaternion.Euler(-18*reach-63*flail,14*reach-55*flail,17*flail);
            d.right.arm.localRotation=Quaternion.Euler(-20*reach-48*flail,-14*reach+59*flail,-20*flail);
            d.left.arm.localScale=d.right.arm.localScale=new Vector3(1,1,1+.44f*reach);
            d.left.elbow.localRotation=d.right.elbow.localRotation=Quaternion.Euler(-12*reach-35*flail,0,0);
            d.left.thigh.localRotation=Quaternion.Euler(-40*reach-46*flail,0,-17*flail);
            d.right.thigh.localRotation=Quaternion.Euler(18*reach+29*flail,0,17*flail);
            d.left.shin.localRotation=Quaternion.Euler(72*reach+61*flail,0,0);
            d.right.shin.localRotation=Quaternion.Euler(32*reach+40*flail,0,0);
            d.head.localRotation=Quaternion.Euler(20*reach-30*flail,6*flail,12*flail);
        }

        void Animate(float steer, float spin, float cheer, float pace)
        {
            if(staged)
            {
                transform.localPosition=Vector3.zero;
                transform.localRotation=Quaternion.identity;
                left.thigh.gameObject.SetActive(running);
                right.thigh.gameObject.SetActive(running);
                left.arm.localScale=right.arm.localScale=Vector3.one;
                left.elbow.localRotation=Quaternion.identity;
                staged=false;
            }
            float beat = Time.time * 6f + neck.y;
            float wave = Mathf.Sin(beat * 1.8f);
            float nod = 3f * Mathf.Sin(beat) - 14f * cheer;
            float tilt = -12f * steer + 10f * cheer * wave;
            float yaw = 26f * steer + 5f * Mathf.Sin(beat * .58f) + 63f * cheer;
            head.localPosition = neck + new Vector3(.1f * steer, .025f * Mathf.Sin(beat) + .1f * cheer, 0);
            if (running)
            {
                float phase = spin * Mathf.Deg2Rad;
                float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
                float lean = 10 * pace;
                float bounce = pace * (.119f * s * s - .028f);
                transform.localPosition = new Vector3(.038f * c * pace, 1.957f + bounce, .17f * pace);
                transform.localRotation = Quaternion.Euler(lean, -7 * s * pace, -6 * steer * pace);
                head.localRotation = Quaternion.Euler(nod - lean + 4 * s * s * pace, yaw + 5 * s * pace, tilt);
                left.Stride(s, c, pace, lean, 0);
                right.Stride(-s, -c, pace, lean, cheer);
            }
            else
            {
                head.localRotation = Quaternion.Euler(nod, yaw, tilt);
                left.arm.localRotation = Quaternion.Euler(12f * steer, 0, 0);
                right.arm.localRotation = Quaternion.Euler(-52f * cheer - 12f * steer,
                    (74f + 14f * wave) * cheer, 39f * cheer);
                right.elbow.localRotation = Quaternion.Euler(-39 * cheer, 0, 0);
                left.arm.localScale = new Vector3(1, 1, reach);
                right.arm.localScale = new Vector3(1, 1, reach + .54f * cheer);
            }
        }

        void OnDestroy()
        {
            if (fittedTire) Destroy(fittedTire);
            if (wingMesh) Destroy(wingMesh);
            release?.Invoke();
            release = null;
        }
    }
}
