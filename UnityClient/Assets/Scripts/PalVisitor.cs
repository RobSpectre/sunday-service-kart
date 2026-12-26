using System;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // One pal on a trackside stand, with its trail of paw prints. Each
        // seat has its own copy on a private layer. The pal leaps to meet
        // the driver's glove, then flies a short lap of honour alongside.
        sealed class PalVisitor
        {
            const int Steps=9, Kit=8;
            readonly SimPal pal;
            readonly int index,side;
            readonly float lane;
            readonly PalMoves.Move move;
            readonly Vector3 shoulder;
            readonly Transform stand,crate,pennant,place,body,head,tail,burst,rays,shade;
            readonly Transform[] arm=new Transform[2],fore=new Transform[2],leg=new Transform[2],paws=new Transform[6];
            readonly Transform[] print=new Transform[Steps],dim=new Transform[Steps],lit=new Transform[Steps];
            static readonly float[] pose=new float[PalMoves.Width];

            public PalVisitor(SimRace sim,int index,PartyArt art,Transform props,Material paint,Material road,
                Mesh shadow,Material dark,int layer,bool crowned)
            {
                this.index=index;
                pal=sim.Pals[index];
                side=Math.Sign(pal.Lane);
                lane=pal.Lane+3.3f*side;
                move=art.Moves[pal.Friend];
                int kit=pal.Friend*Kit;
                Transform Joint(Transform parent,int id)
                {
                    var node=Toy(parent,art.Toys[id],paint,layer);
                    node.localPosition=art.Joints[id];
                    return node;
                }
                stand=Parent(new GameObject("High five stand "+index),props);
                stand.SetPositionAndRotation(Point(sim.Sample(pal.D,lane)),Ground(sim.Sample(pal.D,lane)));
                crate=Joint(stand,kit+6);
                crate.localScale=new Vector3(-side,1,1)*PalMoves.Size;
                pennant=Joint(crate,kit+7);
                var patch=Toy(crate,shadow,dark,layer);
                patch.localPosition=Vector3.up*.04f;
                patch.localScale=new Vector3(.67f,1,.52f);

                place=Parent(new GameObject("High five "+index),props);
                shade=Toy(place,shadow,dark,layer);
                body=Joint(place,kit);
                head=Joint(body,kit+1);
                if(sim.BunnyEars || crowned)
                {
                    // Hats were modelled for the duck.
                    var hat=Toy(head,art.Toys[sim.BunnyEars?PartyArt.Ears:PartyArt.Crown],paint,layer);
                    hat.localPosition=Vector3.up*.02f;
                    hat.localScale=Vector3.one*.82f;
                }
                shoulder=art.Joints[kit+2];
                for(int i=0;i<2;i++)
                {
                    arm[i]=Joint(body,kit+2);
                    fore[i]=Joint(arm[i],kit+3);
                    leg[i]=Joint(body,kit+4);
                    if(i==0)continue;
                    arm[i].localPosition=Vector3.Scale(shoulder,new Vector3(-1,1,1));
                    arm[i].localScale=new Vector3(-1,1,1);
                    leg[i].localPosition=Vector3.Scale(leg[i].localPosition,new Vector3(-1,1,1));
                }
                tail=Joint(body,kit+5);
                burst=Toy(place,art.Toys[PartyArt.Burst],road,layer);
                rays=Toy(place,art.Toys[PartyArt.Rays],road,layer);
                for(int i=0;i<paws.Length;i++)paws[i]=Toy(place,art.Toys[PartyArt.Confetti],road,layer);
                for(int i=0;i<Steps;i++)
                {
                    float u=i/(Steps-1f);
                    float x=pal.Lane*(.16f+.84f*PalMoves.Smooth(u,0,.85f))+(i%2==1?.62f:-.62f);
                    var at=sim.Sample(pal.D-Before(i),x);
                    print[i]=Parent(new GameObject("Paw print"),props);
                    print[i].SetPositionAndRotation(Point(at)+Vector3.up*.07f,Ground(at));
                    dim[i]=Toy(print[i],art.Toys[PartyArt.Print],road,layer);
                    lit[i]=Toy(print[i],art.Toys[PartyArt.Lit],road,layer);
                    lit[i].localPosition=Vector3.up*.02f;
                }
                Hide();
            }

            static float Before(int i)=>5+(Steps-1-i)*6.4f;
            static Quaternion Ground(SimPose p)=>Quaternion.Euler(p.Pitch*Rad,p.Yaw*Rad,p.Roll*Rad)*Quaternion.Euler(0,180,0);
            static void Show(Transform t,bool on)
            {
                if(t.gameObject.activeSelf!=on)t.gameObject.SetActive(on);
            }
            void Hide()
            {
                Show(stand,false);Show(place,false);
                foreach(var p in print)Show(p,false);
            }
            // The pal is still in the air beside the kart.
            public bool Flying { get; private set; }
            public Vector3 Heart=>body.TransformPoint(0,1.1f,0);

            public void Draw(SimRace sim,SimKart k,float distance,float time,bool rear,Vector3 glove)
            {
                float gap=pal.D-distance;
                float met=k.PalIndex==index+1?time-k.FiveAt:-1;
                float hit=met>=0 && met<(rear?9:PalMoves.Encore+PalMoves.HitStop)?met:-1;
                bool cheer=hit>=0 && !rear, open=k.Cut<0 && k.Finished<0;
                bool near=rear?gap<=0 && gap>-110:gap<160 && gap>-24;
                Flying=cheer && open && hit<1;
                Show(stand,open && near);
                Show(place,open && (near||cheer));
                for(int i=0;i<Steps;i++)
                {
                    float before=Before(i),ahead=gap-before;
                    bool on=open && !rear && k.PalIndex<=index && ahead>-7 && ahead<118;
                    Show(print[i],on);
                    if(!on)continue;
                    // Each print lights as the kart nears. Until then a glint
                    // runs ahead of it.
                    float wave=1-Mathf.Abs(Mathf.Repeat(time*1.15f+before/58,1)-.5f)*5;
                    float lift=Mathf.Max(PalMoves.Smooth(-ahead,-17,-9),wave);
                    float grow=PalMoves.Smooth(-ahead,-118,-98)*PalMoves.Smooth(ahead,-7,-2);
                    Show(lit[i],lift>0);
                    Show(dim[i],lift<.55f);
                    dim[i].localScale=new Vector3(.84f*grow,1,1.5f*grow);
                    float pop=grow*(.7f+.22f*Mathf.Min(1,lift));
                    lit[i].localScale=new Vector3(pop,1,1.7f*pop);
                }
                if(!open || !(near||cheer))return;

                // Step aside for a kart on the shoulder, as the dogs do.
                float x=k.Lane;
                bool close=Math.Abs(x-pal.Lane)<=SimRace.PawRadius+.4f && k.Height<=4;
                float room=x*side>0?Math.Max(0,Math.Abs(x)+2.25f-Math.Abs(lane))*PalMoves.Smooth(-Math.Abs(gap),-26,-8):0;
                crate.localPosition=new Vector3(-side*room,0,0);
                pennant.localRotation=Quaternion.Euler(0,Mathf.Rad2Deg*(.3f*Mathf.Sin(time*5.3f+index)-.25f),0);

                PalMoves.Pose(pose,move,index,time,gap,k.Speed,hit,close,rear,out float reach,out float air);
                float spot=lane+side*room;
                if(cheer)spot=Mathf.Lerp(lane,side*Math.Max(6.9f,Math.Abs(x)+2.7f),PalMoves.Smooth(hit,.1f,.4f));
                var root=sim.Sample(cheer?distance+pose[PalMoves.Lead]:pal.D,spot);
                place.SetPositionAndRotation(Point(root),Rotation(root.Yaw)*Quaternion.Euler(0,180,0));
                place.localScale=new Vector3(-side,1,1);

                var turn=PalMoves.Body(pose);
                body.localScale=PalMoves.Scale(pose);
                var at=new Vector3(-pose[PalMoves.Side],pose[PalMoves.Up]+
                    PalMoves.Podium*(cheer?1-PalMoves.Smooth(hit,.3f,.7f):1),0);
                // Turn about the middle of the body in the air, and the feet on the stand.
                var middle=Vector3.up*(1.15f*PalMoves.Size*air);
                at+=middle-turn*middle;
                var meet=place.InverseTransformPoint(glove);
                if(reach>0)
                {
                    var target=meet;
                    if(!cheer)target.z=Math.Min(0,target.z);
                    PalMoves.Aim(pose,shoulder,target.y,reach);
                    at=Vector3.Lerp(at,target-PalMoves.Palm(pose,shoulder),reach);
                }
                body.localPosition=at;
                body.localRotation=turn;
                // On the stand, then on the road once the pal takes off.
                Show(shade,cheer && hit>.07f);
                shade.localPosition=new Vector3(at.x,.08f,at.z);
                shade.localScale=new Vector3(.62f,1,.42f)*(1.25f-.14f*Mathf.Clamp(at.y-PalMoves.Podium,0,4));

                const int h=PalMoves.Head;
                head.localRotation=Quaternion.Euler(pose[h+1],pose[h],pose[h+2]);
                for(int i=0;i<2;i++)
                {
                    PalMoves.Arm(pose,i==0,out var upper,out var lower);
                    arm[i].localRotation=upper;
                    // The outer arm is a mirrored copy of the inner one.
                    fore[i].localRotation=i==0?lower:Quaternion.Inverse(lower);
                    float kick=pose[PalMoves.Kick];
                    leg[i].localRotation=Quaternion.Euler(kick*(i==1?.5f:-.7f),0,(i==1?1:-1)*-kick*.45f);
                }
                tail.localRotation=Quaternion.Euler(0,Mathf.Rad2Deg*.5f*Mathf.Sin(time*(gap<60?17:8)),0);

                float u=cheer?hit/.3f:1;
                Show(burst,u<1);Show(rays,u<1);
                if(u<1)
                {
                    float size=u<.2f?.55f+2.6f*u:1.07f-.3f*(u-.2f);
                    burst.localPosition=rays.localPosition=meet+Vector3.forward*.5f;
                    burst.localRotation=Quaternion.Euler(0,0,Mathf.Rad2Deg*(pal.Friend+u*.5f));
                    burst.localScale=Vector3.one*(size*(1-PalMoves.Smooth(u,.55f,1)));
                    rays.localRotation=Quaternion.Euler(0,0,-Mathf.Rad2Deg*(pal.Friend+u*.3f));
                    rays.localScale=Vector3.one*((.7f+1.5f*u)*(1-PalMoves.Smooth(u,.7f,1)*.9f));
                }
                float drift=cheer?(hit-PalMoves.HitStop)/.8f:1;
                for(int i=0;i<paws.Length;i++)
                {
                    bool on=drift>=0 && drift<1;
                    Show(paws[i],on);
                    if(!on)continue;
                    float a=i*1.05f+.5f+pal.Friend, far=2.9f*(1-(1-drift)*(1-drift));
                    paws[i].localPosition=meet+new Vector3(Mathf.Cos(a)*far,
                        Mathf.Sin(a)*far*.8f+1.2f*drift-2.4f*drift*drift,.7f+drift);
                    paws[i].localRotation=Quaternion.Euler(Mathf.Rad2Deg*.4f*Mathf.Sin(a),
                        Mathf.Rad2Deg*2.6f*drift*(i%2==1?1:-1),Mathf.Rad2Deg*(a-1.57f+drift));
                    paws[i].localScale=Vector3.one*(.72f*PalMoves.Smooth(drift,0,.12f)*(1-PalMoves.Smooth(drift,.6f,1)));
                }
            }
        }
    }
}
