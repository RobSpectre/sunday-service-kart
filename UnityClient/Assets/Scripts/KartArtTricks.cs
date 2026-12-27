using UnityEngine;

namespace SundayServiceKart
{
    // What the driver does with arms, legs and head during a trick. The race
    // says which move and how far along it is, and this only draws it.
    public sealed partial class KartArtInstance
    {
        struct Arm
        {
            public float Down, Out, Bend, Reach;
            // Down is 90 for a hanging arm, -90 for straight up. Out opens it
            // away from the body.
            public Arm(float down,float outward,float bend=0,float reach=1)
            { Down=down; Out=outward; Bend=bend; Reach=reach; }
        }

        struct Act
        {
            public Vector3 Shift, Lean, Head;
            public Arm Left, Right;
            public bool Legs;
            public float LeftHip, LeftKnee, RightHip, RightKnee, Spread;

            // Swap the sides, for a move that has a twin.
            public Act Mirror()
            {
                var m=this;
                m.Shift.x=-Shift.x;
                m.Lean.y=-Lean.y; m.Lean.z=-Lean.z;
                m.Head.y=-Head.y; m.Head.z=-Head.z;
                m.Left=Right; m.Right=Left;
                m.LeftHip=RightHip; m.LeftKnee=RightKnee;
                m.RightHip=LeftHip; m.RightKnee=LeftKnee;
                return m;
            }
        }

        // Flat out along the hood with both heels in the air.
        static readonly Act NoseReach=new Act {
            Shift=new Vector3(0,.98f,.92f), Lean=new Vector3(76,0,0), Head=new Vector3(-62,0,0),
            Left=new Arm(-46,10,0,1.3f), Right=new Arm(-46,10,0,1.3f),
            Legs=true, LeftHip=14, LeftKnee=72, RightHip=2, RightKnee=38, Spread=12
        };
        // Hanging out of the door, one hand on the sill and one in the sky.
        static readonly Act LeftReach=new Act {
            Shift=new Vector3(-.86f,.82f,.12f), Lean=new Vector3(6,0,64), Head=new Vector3(-8,-10,-42),
            Left=new Arm(24,84,0,1.36f), Right=new Arm(-24,80,0,1.2f),
            Legs=true, LeftHip=-64, LeftKnee=72, RightHip=-22, RightKnee=30, Spread=13
        };
        static readonly Act RightReach=LeftReach.Mirror();
        static readonly Act TailReach=new Act {
            Shift=new Vector3(0,.72f,-.42f), Lean=new Vector3(-30,-24,0), Head=new Vector3(-6,34,8),
            Left=new Arm(-52,32), Right=new Arm(142,14,0,1.34f),
            Legs=true, LeftHip=-34, LeftKnee=26, RightHip=-8, RightKnee=20, Spread=9
        };
        static readonly Act MethodReach=new Act {
            Shift=new Vector3(-.52f,.78f,-.30f), Lean=new Vector3(-18,24,38), Head=new Vector3(-10,-30,-20),
            Left=new Arm(112,24,0,1.34f), Right=new Arm(-66,46),
            Legs=true, LeftHip=34, LeftKnee=104, RightHip=22, RightKnee=96, Spread=12
        };
        static readonly Act StaleReach=new Act {
            Shift=new Vector3(.54f,.70f,-.26f), Lean=new Vector3(14,-26,-44), Head=new Vector3(-14,22,26),
            Left=new Arm(-58,42), Right=new Arm(124,20,0,1.36f),
            Legs=true, LeftHip=-66, LeftKnee=104, RightHip=-42, RightKnee=112, Spread=15
        };

        // Put the driver somewhere between the seat and the pose. Everything
        // blends from what the steering pose left, so a move can start and
        // end at any moment.
        void Strike(in Act act,float weight,Vector3 turn=default)
        {
            var d=driver;
            weight=Mathf.Clamp01(weight);
            d.staged=true;
            var lean=Quaternion.Euler(act.Lean*weight)*Quaternion.Euler(turn);
            // Turn about the hips, not about the neck.
            var hips=new Vector3(0,-.82f,0);
            d.transform.localPosition=act.Shift*weight+hips-lean*hips;
            d.transform.localRotation=lean;
            d.head.localRotation=Quaternion.Slerp(d.head.localRotation,Quaternion.Euler(act.Head),weight);
            Bend(ref d.left,act.Left,-1,act.LeftHip,act.LeftKnee,act.Spread,act.Legs,weight,d.reach);
            Bend(ref d.right,act.Right,1,act.RightHip,act.RightKnee,act.Spread,act.Legs,weight,d.reach);
        }

        static void Bend(ref Limb limb,Arm arm,float side,float hip,float knee,float spread,bool legs,float weight,float rest)
        {
            limb.arm.localRotation=Quaternion.Slerp(limb.arm.localRotation,Quaternion.Euler(arm.Down,side*arm.Out,0),weight);
            limb.arm.localScale=new Vector3(1,1,Mathf.Lerp(rest,arm.Reach,weight));
            limb.elbow.localRotation=Quaternion.Slerp(limb.elbow.localRotation,Quaternion.Euler(arm.Bend,0,0),weight);
            // The legs are folded away under the dash until they leave it.
            bool show=legs && weight>.22f;
            limb.thigh.gameObject.SetActive(show);
            if(!show)return;
            limb.thigh.localRotation=Quaternion.Euler(hip,0,side*spread);
            limb.shin.localRotation=Quaternion.Euler(knee,0,0);
            limb.shoe.localRotation=Quaternion.Euler(Mathf.Clamp(-12-hip*.3f,-34,24),0,0);
        }

        // Called after the ordinary pose, only while there is a trick to show.
        internal void Perform(SimKart k,float time)
        {
            if(!driver || driver.running)return;
            if(k.Move>=SimRace.Signature){Show(k.Move-SimRace.Signature,k.MoveTime,k.Rise);return;}
            if(k.GrabPose>0)
            {
                float reach=Mathf.SmoothStep(0,1,k.GrabPose);
                switch(k.GrabKind)
                {
                    case SimRace.NoseGrab:Strike(NoseReach,reach);break;
                    case SimRace.Melon:Strike(LeftReach,reach);break;
                    case SimRace.Indy:Strike(RightReach,reach);break;
                    case SimRace.TailGrab:Strike(TailReach,reach);break;
                    case SimRace.Method:Strike(MethodReach,reach);break;
                    case SimRace.Stalefish:Strike(StaleReach,reach);break;
                }
                return;
            }
            if(k.GrindPose>0){Balance(k.GrindKind,Mathf.SmoothStep(0,1,k.GrindPose),time);return;}
            if(k.ManualPose>0)
            {
                // Both arms up like the first drop of a roller coaster.
                float sway=Mathf.Sin(time*7.3f);
                Strike(new Act {
                    Shift=new Vector3(0,.42f,.06f), Lean=new Vector3(20,0,4*sway), Head=new Vector3(-16,6*sway,-5*sway),
                    Left=new Arm(-58+12*sway,48,0,1.5f), Right=new Arm(-58-12*sway,48,0,1.5f)
                },Mathf.SmoothStep(0,1,k.ManualPose));
                return;
            }
            if(k.Move!=0)Tuck(k.Move,k.MoveTime);
        }

        // Hang on through the turn, then throw the hands up on the way out.
        void Tuck(int move,float u)
        {
            float grip=Mathf.Sin(Mathf.PI*Mathf.Clamp01(u*1.35f)), wave=Mathf.SmoothStep(0,1,(u-.66f)*5)*Mathf.SmoothStep(0,1,(1-u)*9);
            float side=move%2==0?1:-1;
            Strike(new Act {
                Lean=new Vector3(17*grip-9*wave,0,side*9*grip), Head=new Vector3(20*grip-20*wave,side*14*grip,side*10*grip),
                Left=new Arm(26*grip-70*wave,-14*grip+24*wave,-34*grip), Right=new Arm(26*grip-70*wave,-14*grip+24*wave,-34*grip)
            },Mathf.Max(grip,wave));
        }

        void Balance(int kind,float weight,float time)
        {
            float sway=Mathf.Sin(time*8), wobble=Mathf.Sin(time*13);
            var act=new Act {
                Shift=new Vector3(0,.46f,0), Head=new Vector3(-6,0,-8*sway),
                Left=new Arm(-6+22*sway,84,0,1.5f), Right=new Arm(-6-22*sway,84,0,1.5f), Lean=new Vector3(0,0,8*sway)
            };
            switch(kind)
            {
                case SimRace.Boardslide:
                    // Side on to the road, so look over the shoulder.
                    act.Shift=new Vector3(0,.52f,0);
                    act.Lean=new Vector3(6*wobble,0,20+7*sway);
                    act.Head=new Vector3(-4,-72,-12);
                    act.Left=new Arm(-28+14*sway,74,0,1.45f); act.Right=new Arm(8-14*sway,86,0,1.45f);
                    act.Legs=true; act.LeftHip=-30; act.LeftKnee=52; act.RightHip=-34; act.RightKnee=56; act.Spread=20;
                    break;
                case SimRace.SmithGrind:
                    act.Shift=new Vector3(-.16f,.46f,-.16f);
                    act.Lean=new Vector3(-24,14,14+5*sway);
                    act.Head=new Vector3(14,10,-8);
                    act.Left=new Arm(-58+12*sway,48,0,1.45f); act.Right=new Arm(28,62+8*wobble,0,1.45f);
                    break;
                case SimRace.Nosegrind:
                    act.Shift=new Vector3(0,.50f,-.24f);
                    act.Lean=new Vector3(-36,0,7*sway);
                    act.Head=new Vector3(16,0,-6*sway);
                    act.Left=new Arm(-58+14*wobble,42,0,1.45f); act.Right=new Arm(-58-14*wobble,42,0,1.45f);
                    act.Legs=true; act.LeftHip=-58; act.LeftKnee=62; act.RightHip=-48; act.RightKnee=54; act.Spread=11;
                    break;
            }
            Strike(act,weight);
        }

        // Each driver's own move, the half that is not the kart's.
        void Show(int person,float u,float rise)
        {
            float on=Mathf.SmoothStep(0,1,u*7)*Mathf.SmoothStep(0,1,(1-u)*7);
            var act=new Act {Shift=new Vector3(0,rise,0)};
            var turn=Vector3.zero;
            switch(person)
            {
                case 0:
                    // The arms go round like the reel at the front of a combine.
                    float reel=u*1260;
                    act.Lean=new Vector3(10,0,0); act.Head=new Vector3(-14,0,14*Mathf.Sin(u*19));
                    act.Left=new Arm(reel,16,0,1.4f); act.Right=new Arm(reel+180,16,0,1.4f);
                    act.Legs=true; act.LeftHip=-30; act.LeftKnee=42; act.RightHip=-30; act.RightKnee=42; act.Spread=16;
                    break;
                case 1:
                    // Knees out and elbows going, like a bird that will not take off.
                    float flap=Mathf.Sin(u*Mathf.PI*14);
                    act.Head=new Vector3(-8,-46*Mathf.Sin(Mathf.Min(u,.58f)/.58f*Mathf.PI*4),12*flap);
                    act.Lean=new Vector3(-8,0,0);
                    act.Left=act.Right=new Arm(-14+58*flap,80,0,1.45f);
                    act.Legs=true; act.LeftHip=act.RightHip=-46-10*flap; act.LeftKnee=act.RightKnee=74+16*flap; act.Spread=34;
                    break;
                case 2:
                    // Lying back with the hands behind the head and the feet up.
                    act.Shift+=new Vector3(0,.20f,-.10f);
                    act.Lean=new Vector3(-46,0,0); act.Head=new Vector3(24,8*Mathf.Sin(u*9),0);
                    act.Left=act.Right=new Arm(-112,52,-136);
                    act.Legs=true; act.LeftHip=-66; act.LeftKnee=10; act.RightHip=-82; act.RightKnee=34; act.Spread=-5;
                    break;
                case 3:
                    // Flat across the kart on one side, snoring, then one long stretch.
                    float awake=Mathf.SmoothStep(0,1,(u-.7f)*7), snore=Mathf.Sin(u*15);
                    act.Shift+=Vector3.Lerp(new Vector3(.62f,.10f+.07f*snore,0),Vector3.zero,awake);
                    act.Lean=Vector3.Lerp(new Vector3(0,0,82),new Vector3(-16,0,0),awake);
                    act.Head=Vector3.Lerp(new Vector3(12+5*snore,0,14),new Vector3(-26,0,0),awake);
                    act.Left=new Arm(Mathf.Lerp(-58,-84,awake),Mathf.Lerp(-8,34,awake),Mathf.Lerp(-74,0,awake),1+.3f*awake);
                    act.Right=new Arm(Mathf.Lerp(76,-84,awake),Mathf.Lerp(4,34,awake),0,1+.3f*awake);
                    act.Legs=true; act.Spread=4;
                    act.LeftHip=Mathf.Lerp(-34,0,awake); act.LeftKnee=Mathf.Lerp(62,4,awake);
                    act.RightHip=Mathf.Lerp(-12,-6,awake); act.RightKnee=Mathf.Lerp(26,8,awake);
                    break;
                case 4:
                    // Out like a cork, straight as a pencil, back in the seat.
                    turn=new Vector3(0,720*Mathf.SmoothStep(0,1,u),0);
                    act.Head=new Vector3(-20,0,0);
                    act.Left=act.Right=new Arm(-86,5,0,1.12f);
                    act.Legs=true; act.Spread=2; act.LeftHip=2; act.RightHip=-4; act.LeftKnee=act.RightKnee=4;
                    break;
                case 5:
                    // Rolled up in a ball, tumbling over the seat.
                    turn=new Vector3(1080*Mathf.SmoothStep(0,1,u),0,0);
                    act.Head=new Vector3(42,0,0);
                    act.Left=act.Right=new Arm(44,-20,-54);
                    act.Legs=true; act.LeftHip=-112; act.RightHip=-104; act.LeftKnee=126; act.RightKnee=120; act.Spread=7;
                    break;
                case 6:
                    // Flat out like a glider. The wings tip in hard steps too.
                    float tip=((int)(u*8.7f)&1)==0?1:-1;
                    act.Shift+=new Vector3(0,0,-.26f);
                    act.Lean=new Vector3(68,0,13*tip); act.Head=new Vector3(-58,0,0);
                    act.Left=new Arm(0,90,0,1.18f); act.Right=new Arm(0,90,0,1.18f);
                    act.Legs=true; act.LeftHip=6; act.RightHip=6; act.LeftKnee=act.RightKnee=4; act.Spread=11;
                    break;
                case 7:
                    // The kart is a broom now. One hand holds on, one points.
                    act.Shift+=new Vector3(0,0,.30f);
                    act.Lean=new Vector3(28,0,0); act.Head=new Vector3(-26,0,0);
                    act.Left=new Arm(58,-10,-14);
                    act.Right=new Arm(-20+22*Mathf.Sin(u*23),6+20*Mathf.Cos(u*23),0,1.22f);
                    act.Legs=true; act.LeftHip=-26; act.RightHip=-20; act.LeftKnee=74; act.RightKnee=86; act.Spread=24;
                    break;
                case 8:
                    // Up on the seat, turning against the kart.
                    turn=new Vector3(0,-1440*Mathf.SmoothStep(0,1,u),0);
                    act.Lean=new Vector3(0,0,8*Mathf.Sin(u*13)); act.Head=new Vector3(-10,0,0);
                    act.Left=new Arm(-22,86,0,1.12f); act.Right=new Arm(-4,86,0,1.12f);
                    act.Legs=true; act.LeftHip=-4; act.LeftKnee=6; act.RightHip=-52; act.RightKnee=88; act.Spread=6;
                    break;
                case 9:
                    // Square corners only.
                    bool tick=((int)(u*9.7f)&1)==0;
                    act.Head=new Vector3(0,tick?42:-42,0);
                    act.Lean=new Vector3(0,tick?-14:14,0);
                    act.Left=new Arm(0,86,tick?-90:90,1.3f); act.Right=new Arm(0,86,tick?90:-90,1.3f);
                    act.Legs=true; act.LeftHip=tick?-88:0; act.LeftKnee=tick?88:0; act.RightHip=tick?0:-88; act.RightKnee=tick?0:88; act.Spread=7;
                    break;
                case 10:
                    // Leaning out of the bend and shaking the ears dry.
                    float shake=Mathf.Sin(u*62);
                    act.Shift+=new Vector3(-.60f,.10f,.10f);
                    act.Lean=new Vector3(8,0,46+5*shake); act.Head=new Vector3(-16,16*shake,-26+20*shake);
                    act.Left=new Arm(-34+20*shake,74,0,1.4f); act.Right=new Arm(-62-20*shake,34,0,1.4f);
                    act.Legs=true; act.LeftHip=-40; act.LeftKnee=62; act.RightHip=-14; act.RightKnee=26; act.Spread=14;
                    break;
                case 11:
                    // Running on nothing with all four paws.
                    float left=Mathf.Sin(u*44), right=Mathf.Cos(u*44);
                    act.Lean=new Vector3(-22,0,7*Mathf.Sin(u*34)); act.Head=new Vector3(-24,0,15*Mathf.Sin(u*34));
                    act.Left=new Arm(-30+40*left,24,0,1.4f); act.Right=new Arm(-30+40*right,24,0,1.4f);
                    act.Legs=true; act.LeftHip=-58+34*right; act.LeftKnee=60-24*right; act.RightHip=-58+34*left; act.RightKnee=60-24*left; act.Spread=20;
                    break;
            }
            Strike(act,on,turn);
        }

        internal Vector2 FrontAxle
        {
            get
            {
                for(int i=0;i<count;i++)
                {
                    var axle=WheelRest(i);
                    if(axle.z>0)return new Vector2(Mathf.Abs(axle.x),axle.z);
                }
                return new Vector2(.89f,.96f);
            }
        }
    }
}
