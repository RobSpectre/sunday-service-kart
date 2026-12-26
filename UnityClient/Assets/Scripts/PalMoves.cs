using System;
using UnityEngine;

namespace SundayServiceKart
{
    // Timing for the trackside pals and the driver's arm. Everything is read
    // from the race clock and the kart's progress, so a replay, a rewind and
    // each split view arrive at the same pose. Follows pal-moves.js.
    static class PalMoves
    {
        [Serializable] internal sealed class Move
        {
            public string name = "";
            public float[] ready = null, wind = null, reach = null, miss = null, shrug = null, cheer = null;
        }

        internal const float Size=1.28f, Podium=.86f*Size, HitStop=.05f, Encore=1.35f;
        internal const int Width=17;
        internal const int Lead=0,Side=1,Up=2,Yaw=3,Pitch=4,Roll=5,Squash=6,Head=7,Inner=10,Outer=13,Kick=16;
        static readonly float[] calm=new float[Width];

        internal static float Smooth(float x,float a,float b)
        {
            float u=Mathf.Clamp01((x-a)/(b-a));
            return u*u*(3-2*u);
        }
        static void Blend(float[] pose,float[] to,float u)
        {
            for(int i=0;i<Width;i++)pose[i]=Mathf.LerpUnclamped(pose[i],to[i],u);
        }

        static void Idle(float[] p,float time,int index)
        {
            Array.Clear(p,0,Width);
            float wave=Mathf.Sin(time*7.4f+index), sway=Mathf.Sin(time*2.1f+index*2);
            p[Up]=.05f*Mathf.Abs(Mathf.Sin(time*3.1f+index));
            p[Roll]=3.4f*sway;
            p[Head+1]=-3;
            p[Head+2]=5*Mathf.Sin(time*2.1f+index*2+.7f);
            p[Inner]=142;
            p[Inner+2]=18+24*wave;
            p[Outer]=34+5*Mathf.Sin(time*2.1f);
            p[Outer+2]=26;
        }

        // Catmull-Rom through uneven keys keeps a leap moving at its key poses.
        static void Sample(float[] pose,float[] keys,float t)
        {
            const int stride=Width+1;
            int last=keys.Length/stride-1,i=0;
            while(i<last-1 && t>=keys[(i+1)*stride])i++;
            int at=i*stride,to=at+stride;
            float h=keys[to]-keys[at],u=Mathf.Clamp01((t-keys[at])/h),w=u*u*(3-2*u);
            float Slope(int k,int c)=>k==0||k==last?0:
                (keys[(k+1)*stride+c]-keys[(k-1)*stride+c])/(keys[(k+1)*stride]-keys[(k-1)*stride]);
            for(int c=1;c<=Width;c++)
                pose[c-1]=keys[at+c]+(keys[to+c]-keys[at+c])*w+
                    h*u*(1-u)*((1-u)*Slope(i,c)-u*Slope(i+1,c));
        }

        // `reach` is how much of the hand's position comes from the meeting
        // point. `air` moves the pivot from the feet to the middle of the body.
        internal static void Pose(float[] pose,Move move,int index,float time,float gap,float speed,
            float hit,bool close,bool rear,out float reach,out float air)
        {
            reach=air=0;
            if(hit>=0 && !rear)
            {
                float age=Mathf.Max(0,hit-HitStop);
                Sample(pose,move.cheer,age);
                reach=1-Smooth(age,.02f,.24f);
                air=Smooth(age,0,.16f);
                return;
            }
            Idle(pose,time,index);
            float left=gap/Mathf.Max(18,speed);
            if(left<0)
            {
                float age=-left;
                if(hit>=0)
                {
                    // In the mirror, the pal is still bouncing on the podium.
                    Array.Copy(move.ready,pose,Width);
                    pose[Yaw]=-172;
                    pose[Up]=.7f*Mathf.Abs(Mathf.Sin(time*7));
                    return;
                }
                // A miss turns to watch the kart go, with a kind shrug.
                Array.Copy(pose,calm,Width);
                Array.Copy(move.miss,pose,Width);
                Blend(pose,move.shrug,Smooth(age,.28f,.6f));
                float wobble=Mathf.Exp(-age*2.4f)*Mathf.Sin(age*15);
                pose[Roll]+=13*wobble;
                pose[Head+2]-=9*wobble;
                Blend(pose,calm,Smooth(age,1.5f,2));
                return;
            }
            Blend(pose,move.ready,Smooth(-left,-1.55f,-1.2f));
            if(left<1.55f)pose[Up]*=Mathf.Abs(Mathf.Sin((1.55f-left)*9.2f));
            Blend(pose,move.wind,Smooth(-left,-.62f,-.34f));
            float swing=Smooth(-left,-.24f,0);
            Blend(pose,close?move.reach:move.miss,swing);
            if(close)reach=swing;
        }

        internal static Quaternion Body(float[] pose)=>Quaternion.Euler(pose[Pitch],pose[Yaw],pose[Roll]);
        internal static Vector3 Scale(float[] pose)
        {
            float squash=pose[Squash],wide=1-squash*.45f;
            return new Vector3(wide,1+squash,wide)*Size;
        }
        internal static void Arm(float[] pose,bool inner,out Quaternion upper,out Quaternion fore)
        {
            int j=inner?Inner:Outer, side=inner?-1:1;
            upper=Quaternion.Euler(-pose[j+1],0,side*pose[j]);
            fore=Quaternion.Euler(0,0,side*pose[j+2]);
        }

        // The palm's place in the pal's own space, before the body is moved.
        internal static Vector3 Palm(float[] pose,Vector3 shoulder)
        {
            Arm(pose,true,out var upper,out var fore);
            return Body(pose)*Vector3.Scale(shoulder+upper*(fore*new Vector3(0,-.7f,.1f)+new Vector3(0,-.46f,0)),Scale(pose));
        }

        // Tip the arm to the height of the glove, so the pal stays on its feet.
        internal static void Aim(float[] pose,Vector3 shoulder,float height,float reach)
        {
            float lean=pose[Roll]*Mathf.Deg2Rad;
            float drop=(Podium+(shoulder.x*Mathf.Sin(lean)+shoulder.y*Mathf.Cos(lean))*Size-height)/(1.16f*Size);
            float angle=Mathf.Acos(Mathf.Clamp(drop,-.75f,.85f))*Mathf.Rad2Deg+pose[Roll];
            pose[Inner]=Mathf.Lerp(pose[Inner],angle,reach);
        }

        // The driver's arm is raised for a pal on that side, stops at the
        // slap, then recoils and pumps once. Returns the side of the road.
        internal static int Driver(SimRace sim,SimKart k,float distance,float time,
            out float reach,out float outward,out float up)
        {
            reach=0;outward=84;up=40;
            float age=time-k.FiveAt;
            if(age>=0 && age<.95f && k.PalIndex>0)
            {
                float t=Mathf.Max(0,age-HitStop),pump=Smooth(t,.13f,.3f);
                reach=1-Smooth(t,.55f,.88f);
                outward=Mathf.Lerp(84+46*Mathf.Sin(Mathf.PI*Smooth(t,0,.26f)),76,pump);
                up=Mathf.Lerp(40,50+11*Mathf.Sin(t*26),pump);
                return Math.Sign(sim.Pals[k.PalIndex-1].Lane);
            }
            if(k.PalIndex>=sim.Pals.Length || k.Cut>=0 || k.Finished>=0)return 0;
            var pal=sim.Pals[k.PalIndex];
            if(distance>pal.D || Math.Abs(k.Lane-pal.Lane)>SimRace.PawRadius+.5f)return 0;
            float left=(pal.D-distance)/Mathf.Max(18,k.Speed);
            reach=Smooth(-left,-.52f,-.2f);
            outward=84-26*Mathf.Sin(Mathf.PI*Smooth(-left,-.4f,0));
            return Math.Sign(pal.Lane);
        }
    }

    public sealed partial class KartArtInstance
    {
        // Returns the raised glove, where the pal's palm meets it.
        internal Vector3 HighFive(int side,float reach,float outward,float up)
        {
            var d=driver;
            var limb=side>0?d.right:d.left;
            d.staged=true;
            limb.arm.localRotation=Quaternion.Slerp(limb.arm.localRotation,Quaternion.Euler(-up,side*outward,0),reach);
            limb.elbow.localRotation=Quaternion.Slerp(limb.elbow.localRotation,Quaternion.identity,reach);
            // A cartoon reach, so dark sleeves clear the helmet from behind.
            limb.arm.localScale=Vector3.Lerp(limb.arm.localScale,new Vector3(1.65f,1.65f,1.8f),reach);
            return limb.elbow.TransformPoint(-side*.078f,.05f,.44f);
        }
        internal bool HasDriver=>driver;
    }
}
