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
        static readonly int Glow=Shader.PropertyToID("_Glow");
        bool glowSet;
        float previousSpeed, falling, touched, brakeGlow, aim;
        Spring dive, sway, heave;

        // A soft, underdamped spring. Short substeps stay stable at any
        // display rate.
        struct Spring
        {
            public float At, Rate;
            public void Pull(float target,float stiffness,float damping,float dt)
            {
                for(float left=Mathf.Min(dt,.1f);left>0;left-=.008f)
                {
                    float h=Mathf.Min(left,.008f);
                    Rate+=((target-At)*stiffness-Rate*damping)*h;
                    At+=Rate*h;
                }
            }
        }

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
            // Weight moves back under power, forward on the brakes and out of
            // a turn. Signed along the chassis, so backing up squats forward.
            float v=k.GroundSpeed, along=v*k.Gait;
            float push=dt>0&&dt<.2f?Mathf.Clamp((along-previousSpeed)/dt,-34,27):0;
            previousSpeed=along;
            if(k.Air>0)falling=Mathf.Min(0,k.VerticalSpeed);
            else if(k.Landed!=touched)
            {
                touched=k.Landed;
                heave.Rate-=Mathf.Clamp(-falling*.19f,.35f,2.7f);
                dive.Rate+=Mathf.Clamp(-falling*.05f,0,.7f);
                falling=0;
            }
            float bump=rough?Mathf.Min(1,v*.071f):0;
            // A short spring settles sooner, a raised one allows extra
            // travel. The tyre contact patch is independent of body roll.
            float stiffness=190/springTravel, damping=11.5f/Mathf.Sqrt(springTravel);
            float force=k.Gait*Mathf.Clamp(k.SteerRate*v/58,-1,1)*.085f+k.DriftYaw*.13f;
            dive.Pull(k.Air>0?0:-push*.0031f,stiffness,damping,dt);
            sway.Pull(k.Air>0?0:force,stiffness,damping,dt);
            heave.Pull(k.Air>0?.055f:-.02f*Mathf.Clamp01(v/50),stiffness*1.3f,damping*1.05f,dt);
            var tilt=Quaternion.Euler((dive.At+(rough?bump*.016f*Mathf.Cos(k.Travel*2):0))*Mathf.Rad2Deg*springTravel,
                0,(sway.At+(rough?bump*.028f*Mathf.Sin(k.Travel*1.7f):0))*Mathf.Rad2Deg*springTravel);
            float compression=k.ChargingJump?k.JumpCharge*(.167f+.016f*Mathf.Sin(time*53)):0;
            float bounce=rough?.054f*bump*Mathf.Abs(Mathf.Sin(k.Travel*2.4f)):0;
            var offset=new Vector3(0,springTravel*(Mathf.Clamp(heave.At,-.17f,.12f)-compression+bounce),0);
            transform.SetLocalPositionAndRotation(offset,tilt);
            var untilt=Quaternion.Inverse(tilt);
            for(int i=0;i<count;i++)
            {
                var rest=WheelRest(i);
                float ripple=rough?bump*.026f*Mathf.Sin((k.Travel+rest.z)*3+rest.x):0;
                wheels[i].localPosition=untilt*(rest-offset+Vector3.up*ripple);
            }
            float target=k.Braking?1:0;
            if(lamps && (!glowSet || brakeGlow!=target))
            {
                // Only resend the block while the brakes change.
                glowSet=true;
                brakeGlow=Mathf.MoveTowards(brakeGlow,target,dt*16);
                lamps.GetPropertyBlock(stop);
                stop.SetVector(Glow,new Vector4(.35f+brakeGlow*1.8f,.004f+.31f*brakeGlow,.01f+.11f*brakeGlow,0));
                lamps.SetPropertyBlock(stop);
            }
        }
        Vector3 neck;
        Limb left, right;
        bool running;
        float reach, previousCheer=-1;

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

            public void Stride(float s, float c, float pace, float lean, float cheer, float sprint)
            {
                // Mid-stance, push-off, heel recovery, then reach. Knees flex
                // hardest on recovery and the shoe rolls up after toe-off.
                float lift = Mathf.Max(0, .7071f * (s - c));
                float hip = ((43 + 12*sprint) * s - 11) * pace;
                float knee = (18 + (83 + 12*sprint) * lift * lift) * pace;
                float toe = Mathf.Clamp(hip + knee - 12 * pace, -12, 74);
                thigh.localRotation = Quaternion.Euler(hip - lean, 0, 0);
                shin.localRotation = Quaternion.Euler(knee, 0, 0);
                shoe.localRotation = Quaternion.Euler(toe - hip - knee, 0, 0);

                // Counter-swing the arm opposite its corresponding foot.
                float swing = 80 - (47 + 16*sprint) * pace * s;
                arm.localRotation = Quaternion.Euler(Mathf.Lerp(swing, -41, cheer), 33 * cheer, 0);
                elbow.localRotation = Quaternion.Euler((-19 - 62 * pace + 9 * s * pace) * (1 - cheer), 0, 0);
            }

            public void Fold(float amount, float hip, float knee, float ankle, Vector3 shoulder, float bend)
            {
                thigh.localRotation = Quaternion.Slerp(thigh.localRotation, Quaternion.Euler(hip, 0, 0), amount);
                shin.localRotation = Quaternion.Slerp(shin.localRotation, Quaternion.Euler(knee, 0, 0), amount);
                shoe.localRotation = Quaternion.Slerp(shoe.localRotation, Quaternion.Euler(ankle, 0, 0), amount);
                arm.localRotation = Quaternion.Slerp(arm.localRotation, Quaternion.Euler(shoulder), amount);
                elbow.localRotation = Quaternion.Slerp(elbow.localRotation, Quaternion.Euler(bend, 0, 0), amount);
            }

            public void Celebrate(Vector3 cue, float side, float reach)
            {
                // Split the bend between upper arm and forearm. This keeps
                // the glove near its target arc without stretching the elbow.
                arm.localScale = new Vector3(1, 1, reach);
                arm.localRotation = Quaternion.Euler(-cue.y + cue.z * .5f, side * cue.x, side * cue.z * .43f);
                elbow.localRotation = Quaternion.Euler(-cue.z, 0, 0);
            }
        }

        internal void Bind(Transform node)
        {
            ref Limb side = ref (node.localPosition.x < 0 ? ref left : ref right);
            switch (node.name)
            {
                case "seat": Seat = node; break;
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
            Seat=seat;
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

        // A race has one articulated driver per player and one fitted body
        // per kart. Move the runner's whole rig, including its profile scale.
        // The socket itself retains the suspension height of its own kart.
        internal void SetRider(KartArtInstance runner, Transform racer, bool onFoot, bool combine)
        {
            var actor = runner.driver;
            driver = onFoot ? null : actor;
            actor.running = onFoot;
            actor.staged = true;
            actor.reach = !onFoot && combine ? .95f : 1;
            float scale = !onFoot && combine ? .84f : 1;
            float rise = onFoot ? 0 : (runner.Seat.localScale.y - 1) * .88f * scale;
            runner.transform.SetParent(onFoot ? racer : Seat, false);
            runner.transform.SetLocalPositionAndRotation(Vector3.up * rise, Quaternion.identity);
            runner.transform.localScale = Vector3.one * scale;

            // A parked kart should sit level even after a jump or hard turn.
            previousSpeed = falling = aim = 0;
            dive = sway = heave = default;
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            for (int i = 0; i < count; i++) wheels[i].localPosition = WheelRest(i);
        }

        internal void RunPose(float phase, float pace, float side, float cheer, float tuck)
        {
            float turn = side * pace;
            driver.Animate(-turn, phase, cheer, pace);
            var actor = driver.transform;
            actor.localRotation = Quaternion.Euler(0, turn * 64, 0) * actor.localRotation;
            if (tuck <= 0) return;
            driver.left.Fold(tuck, -63, 87, -18, new Vector3(14,-38,0), -32);
            driver.right.Fold(tuck, -21, 75, -17, new Vector3(29,38,0), -27);
        }

        internal void TumblePose(SimKart k)
        {
            var d=driver;
            // Pivot at the hips. Fold the limbs on the rebound and settle
            // upright for the first running frame, even after a low ceiling.
            float loose=k.Bounces==0?1:Mathf.SmoothStep(0,1,k.Air*5);
            float turn=k.Tumble*Mathf.Rad2Deg;
            var rotation=Quaternion.Euler(turn,turn*.27f,32*Mathf.Sin(k.Tumble*.8f));
            d.transform.SetLocalPositionAndRotation(Vector3.up*(1.957f-.46f*loose),
                Quaternion.Slerp(Quaternion.identity,rotation,loose));
            d.head.localRotation=Quaternion.Euler(Mathf.Clamp(k.VerticalSpeed,-14,14)*loose,
                0,15*loose*Mathf.Sin(k.Tumble));
            void Swing(Limb limb,float side,SimKart.LooseLimb arm,SimKart.LooseLimb leg)
            {
                float knee=Mathf.Clamp(54-leg.Rate*4,15,105);
                var reach=new Vector3(15+arm.Angle*52,side*61,-side*arm.Rate*2);
                limb.Fold(loose,-26+leg.Angle*43,knee,-knee*.4f,reach,
                    Mathf.Clamp(-39-arm.Rate*4,-107,-8));
            }
            Swing(d.left,-1,k.LeftArm,k.LeftLeg);
            Swing(d.right,1,k.RightArm,k.RightLeg);
        }

        // The models from the original race point down local +X. Keep the
        // grip by the glove through the runner's sway and the kart's lean.
        internal void CarryPaint(Transform prop, float pop, float pitch)
        {
            var arm = driver.right.arm;
            var hand = driver.right.elbow;
            arm.localRotation = Quaternion.Inverse(driver.transform.localRotation) *
                Quaternion.Euler(-pitch*Mathf.Rad2Deg,0,0) * Quaternion.Euler(13,49,0);
            hand.localRotation = Quaternion.Euler(-13-6*pop,-49,0);
            prop.SetPositionAndRotation(hand.TransformPoint(-.078f,.215f,.54f-.065f*pop),
                hand.rotation * Quaternion.Euler(0,-90,0));
            // Restore the wheel grip on the first frame without a marker.
            driver.previousCheer = -1;
        }

        // The front wheels point where the kart is going in a slide, and
        // steer the tail when it is backing up.
        internal void Roll(SimKart k,float cheer,float dt)
        {
            float slip=k.GroundSpeed>5&&k.Air<=0?Mathf.DeltaAngle(k.Yaw*Mathf.Rad2Deg,k.Motion*Mathf.Rad2Deg+(k.Reverse?180:0)):0;
            float turn=k.Gait*Mathf.Clamp(k.Turn,-1,1)*(k.Slide!=0?.35f:1)+Mathf.Clamp(slip/26,-1.2f,1.2f);
            aim=dt>0?Mathf.Lerp(aim,turn,1-Mathf.Exp(-dt*22)):turn;
            Pose(Mathf.Clamp(aim,-1.25f,1.25f),k.Travel*118,cheer,1);
        }

        internal void Pose(float steer, float spin, float cheer, float pace)
        {
            for (int i = 0; i < count; ++i)
            {
                Transform w = wheels[i];
                bool front=axles[i].z>0;
                float angle=spin * (.486f / Mathf.Max(.24f,axles[i].y*tireRadius));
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

        internal void Victory(int driverId, float age, bool winner)
        {
            if (!driver || driver.running || !VictoryMove.TryAt(driverId, age, out var move)) return;
            // X is reflected by the archive importer. A right-hand cue in
            // the audience view is the negative X socket in this rig.
            driver.staged = true;
            driver.left.Celebrate(move.Right, -1, driver.reach);
            driver.right.Celebrate(move.Left, 1, driver.reach);
            var headCue = move.Head;
            driver.head.SetLocalPositionAndRotation(driver.neck + Vector3.up * move.Bob,
                Quaternion.Euler(headCue.x, -headCue.y, -headCue.z));

            // Preserve wheel spin and travel while the chassis bounces.
            var body = move.Kart * (winner ? 1 : .77f);
            var offset = Vector3.up * (body.z * .01f);
            var tilt = Quaternion.Euler(body.x, 0, -body.y);
            transform.SetLocalPositionAndRotation(offset, tilt);
            var inverse = Quaternion.Inverse(tilt);
            for (int i = 0; i < count; ++i)
                wheels[i].SetLocalPositionAndRotation(inverse * (WheelRest(i) - offset), inverse * wheels[i].localRotation);
        }

        internal Transform Seat { get; private set; }
        bool staged;

        void Animate(float steer, float spin, float cheer, float pace, float sprint = 0)
        {
            if(staged)
            {
                transform.localPosition=Vector3.zero;
                transform.localRotation=Quaternion.identity;
                left.thigh.gameObject.SetActive(running);
                right.thigh.gameObject.SetActive(running);
                left.arm.localScale=right.arm.localScale=Vector3.one;
                left.elbow.localRotation=Quaternion.identity;
                previousCheer=-1;
                staged=false;
            }
            float beat = Time.time * 6f + neck.y;
            float wave = cheer!=0 ? Mathf.Sin(beat * 1.8f) : 0;
            float bob = Mathf.Sin(beat);
            float nod = 3f * bob - 14f * cheer;
            float tilt = -12f * steer + 10f * cheer * wave;
            float yaw = 26f * steer + 5f * Mathf.Sin(beat * .58f) + 63f * cheer;
            var at = neck + new Vector3(.1f * steer, .025f * bob + .1f * cheer, 0);
            if (running)
            {
                float phase = spin * Mathf.Deg2Rad;
                float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
                float lean = (10 + 11*sprint) * pace;
                float bounce = pace * ((.119f + .063f*sprint) * s * s - .028f);
                transform.SetLocalPositionAndRotation(new Vector3(.038f * c * pace, 1.957f + bounce - .05f*sprint,
                    (.17f + .18f*sprint) * pace), Quaternion.Euler(lean, -(7 + 4*sprint) * s * pace, -6 * steer * pace));
                head.SetLocalPositionAndRotation(at,Quaternion.Euler(nod - lean + 4 * s * s * pace, yaw + 5 * s * pace, tilt));
                left.Stride(s, c, pace, lean, 0, sprint);
                right.Stride(-s, -c, pace, lean, cheer, sprint);
            }
            else
            {
                head.SetLocalPositionAndRotation(at,Quaternion.Euler(nod, yaw, tilt));
                left.arm.localRotation = Quaternion.Euler(12f * steer, 0, 0);
                right.arm.localRotation = Quaternion.Euler(-52f * cheer - 12f * steer,
                    (74f + 14f * wave) * cheer, 39f * cheer);
                if(cheer!=previousCheer)
                {
                    previousCheer=cheer;
                    right.elbow.localRotation = Quaternion.Euler(-39 * cheer, 0, 0);
                    left.arm.localScale = new Vector3(1, 1, reach);
                    right.arm.localScale = new Vector3(1, 1, reach + .54f * cheer);
                }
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
