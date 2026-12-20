using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class CourseScenery
    {
        // Authored anchors are removed before the scenery exporter batches the streets.
        // Meshes belong to the course and are shared by every instance of an outfit.
        [Serializable] sealed class AudienceMap { public AudienceSpot[] actors = null; }
        [Serializable] sealed class AudienceSpot
        {
            public string role = "";
            public int style = 0;
            public float x = 0, y = 0, z = 0, yaw = 0;
        }
        sealed class Costume { public Mesh legs, body, head, hand, other, mic, distant; }
        sealed class Performer
        {
            public Transform feet, body, head, left, right, leftLeg, rightLeg, mic, distant;
            public CrowdRetreat retreat;
            public Vector3 centre;
            public Quaternion facing;
            public float phase, scale, nextSway;
            public int routine, guitar;
            public bool ghost, visible, far;
        }
        readonly List<Performer> cast = new List<Performer>();
        // Exported spectators arrive in rows. Keep consecutive neighbours
        // together so distant stands cost one range test per local player.
        const float RowRadius=32;
        sealed class Row
        {
            public int first,end;
            public bool nearby;
        }
        readonly List<Row> rows=new List<Row>();
        static readonly int[] Jerseys={0x993ffc,Coral,0x08a56f,Gold,0x008aff,Pink,0x0ab8c8,0xf52847};
        static readonly int[] Complexions={0xffc27d,0x99513a,0xffb89a,0x7d4130,0xe29052};

        void BuildAudience()
        {
            var path=Path.Combine(Application.streamingAssetsPath,"KartArt","audience"+id+".json");
            var map=JsonUtility.FromJson<AudienceMap>(File.ReadAllText(path));
            var costumes=new Dictionary<int,Costume>();
            origin=Vector3.zero;
            bearing=Quaternion.identity;
            enamel.enableInstancing=SystemInfo.supportsInstancing;
            foreach(var spot in map.actors)
            {
                int guitar=spot.role=="band"?spot.style:0;
                bool ghost=spot.role=="ghost";
                int style=ghost?spot.style:guitar!=0?guitar+20:spot.style%Jerseys.Length;
                if(!costumes.TryGetValue(style,out var outfit))
                {
                    outfit=ghost?Spectre(style):ConcertOutfit(style,guitar);
                    costumes.Add(style,outfit);
                }
                var home=new SimPose{X=spot.x,Y=spot.y,Z=spot.z};
                if(!ghost)home=sim.AudienceAnchor(home,spot.yaw*Mathf.Deg2Rad,guitar!=0);
                var actor=new Performer {
                    centre=V(home.X,home.Y,home.Z),facing=Quaternion.Euler(0,spot.yaw,0),
                    phase=cast.Count*2.43f,scale=ghost?1:guitar!=0?1.78f:.91f+.115f*Mathf.Cos(spot.style),
                    routine=spot.style%4, guitar=guitar, ghost=ghost
                };
                var feet=actor.feet=new GameObject(ghost?"Haunting":"Spectator").transform;
                feet.SetParent(root,false);
                feet.localPosition=actor.centre;
                if(outfit.legs)
                {
                    actor.leftLeg=PlaceMesh(outfit.legs,feet,V(-.191f,.64f,0));
                    actor.rightLeg=PlaceMesh(outfit.legs,feet,V(.191f,.64f,0));
                }
                feet.localScale=Vector3.one*actor.scale;
                feet.localRotation=actor.facing;
                if(outfit.distant)
                {
                    actor.distant=PlaceMesh(outfit.distant,root,actor.centre);
                    actor.distant.localScale=feet.localScale;
                    actor.distant.gameObject.SetActive(false);
                }
                if(outfit.mic)
                {
                    actor.mic=PlaceMesh(outfit.mic,root,actor.centre);
                    actor.mic.localRotation=actor.facing;
                    actor.mic.localScale=feet.localScale;
                    actor.mic.gameObject.SetActive(false);
                }
                var torso=actor.body=PlaceMesh(outfit.body,feet,Vector3.zero);
                if(outfit.head)actor.head=PlaceMesh(outfit.head,torso,V(0,.97f,0));
                var shoulder=ghost?V(1.12f,.22f,0):V(.366f,.676f,.065f);
                actor.right=PlaceMesh(outfit.hand,torso,shoulder);
                shoulder.x=-shoulder.x;
                actor.left=PlaceMesh(outfit.other?outfit.other:outfit.hand,torso,shoulder);
                feet.gameObject.SetActive(false);
                cast.Add(actor);
            }
            for(int first=0;first<cast.Count;)
            {
                int end=first+1;
                while(end<cast.Count && (cast[end].centre-cast[first].centre).sqrMagnitude<=RowRadius*RowRadius)
                    end++;
                rows.Add(new Row{first=first,end=end});
                first=end;
            }
        }

        Costume ConcertOutfit(int style,int guitar)
        {
            bool combine=lightCourse && guitar==0;
            int shirt=guitar==0?Jerseys[style]:guitar>0?0x00b1bd:Coral;
            int skin=Complexions[style%Complexions.Length];
            int hat=guitar==0?shirt:guitar>0?White:Gold;
            int hair=style%2==0?0x472335:0x7a3821;
            var kit=new Costume();
            Ring(Navy,0,-.53f,0,.148f,.174f,.69f);
            Oval(Ink,0,-.514f,.061f,.19f,.119f,.262f);
            Oval(White,0,-.567f,.095f,.192f,.06f,.264f);
            kit.legs=FinishMesh("High tops",combine);
            Oval(shirt,0,.427f,0,.446f,.567f,.341f);
            Ring(White,0,.12f,0,.411f,.31f,.085f,1.06f);
            Oval(White,0,.472f,.325f,.175f,.185f,.032f);
            Box(Navy,0,.467f,.362f,.055f,.25f,.023f);
            if(guitar!=0)
            {
                int paint=guitar>0?Coral:0x26d9df;
                Oval(paint,-.293f*guitar,.316f,.439f,.467f,.509f,.13f);
                Oval(paint,.147f*guitar,.449f,.439f,.379f,.387f,.13f);
                Box(Bark,1.023f*guitar,.745f,.478f,1.47f,.153f,.129f,18*guitar);
                Box(Gold,1.729f*guitar,.98f,.478f,.353f,.222f,.135f,18*guitar);
                Oval(Ink,0,.39f,.558f,.16f,.16f,.027f);
                for(int i=0;i<3;i++)
                    Box(Cream,.76f*guitar,.599f+i*.036f,.587f,2,.015f,.016f,18*guitar);
            }
            kit.body=FinishMesh("Race jersey",combine);
            Oval(skin,0,.297f,0,.536f,.529f,.494f,14,10);
            Oval(hair,0,.5f,-.137f,.568f,.436f,.46f);
            foreach(int s in Both)
            {
                Oval(skin,s*.511f,.249f,0,.101f,.135f,.121f);
                if(style%4==2 && guitar==0)Oval(hair,s*.48f,.735f,-.08f,.208f,.235f,.201f);
                if(style%4==1)
                {
                    Oval(Ink,s*.213f,.332f,.435f,.204f,.144f,.068f);
                    Box(Ice,s*.235f,.343f,.501f,.031f,.163f,.016f,-31);
                }
                else
                {
                    Oval(White,s*.188f,.337f,.449f,.141f,.168f,.06f);
                    Oval(Ink,s*.168f,.319f,.494f,.076f,.116f,.04f);
                    Oval(White,s*.168f-.019f,.374f,.528f,.032f,.033f,.012f,6,4);
                }
            }
            Oval(skin,0,.226f,.487f,.084f,.064f,.089f);
            Oval(Ink,0,.071f,.445f,.157f,.101f,.045f);
            Oval(Pink,0,.028f,.483f,.095f,.033f,.019f);
            if(guitar!=0 || style%4==3)
            {
                Oval(hat,0,.64f,0,.72f,.064f,.659f);
                Ring(hat,0,.633f,0,.47f,.46f,.358f,.84f);
                Ring(Bark,0,.663f,0,.474f,.46f,.086f,.98f);
            }
            else if(style%4!=2)
            {
                Oval(hat,0,.668f,-.032f,.579f,.319f,.56f);
                Oval(hat,0,.599f,.467f,.504f,.056f,.331f);
                Oval(White,0,.742f,.502f,.107f,.098f,.033f);
            }
            kit.head=FinishMesh("Face and hat",combine);
            if(guitar==0)
            {
                Oval(shirt,0,.17f,0,.157f,.25f,.157f);
                Ring(skin,0,.26f,0,.103f,.103f,.436f);
                Oval(skin,0,.776f,0,.16f,.191f,.156f);
                Oval(skin,0,.714f,.119f,.082f,.11f,.087f);
                if(style%4==3)
                {
                    Ring(Bark,0,.679f,0,.037f,.037f,.985f);
                    for(int i=0;i<4;i++)for(int j=0;j<3;j++)
                        Box((i+j)%2==0?Ink:White,-.079f-i*.151f,1.57f-j*.151f,0,.154f,.154f,.046f);
                }
                kit.hand=FinishMesh("Cheering arm",combine);
                if(combine)BakeFan(kit,style%4);
            }
            else
            {
                foreach(int s in Both)
                {
                    bool fret=s==guitar;
                    var target=V(fret?.562f*s:.172f*s,fret?.032f:-.366f,.633f);
                    var elbow=V(.284f*s,-.083f,.29f);
                    Beam(shirt,Vector3.zero,elbow,.223f);
                    Oval(shirt,elbow.x,elbow.y,elbow.z,.141f,.141f,.141f);
                    Beam(skin,elbow,target,.163f);
                    Oval(skin,target.x,target.y,target.z,.149f,.151f,.127f);
                    var mesh=FinishMesh(fret?"Fretting":"Strumming");
                    if(s>0)kit.hand=mesh;else kit.other=mesh;
                }
                Ring(Steel,-.421f*guitar,0,.91f,.042f,.042f,1.92f);
                Oval(Ink,-.421f*guitar,1.92f,.91f,.106f,.109f,.191f);
                kit.mic=FinishMesh("Stage microphone");
            }
            return kit;
        }

        // Bake one pose per outfit for the back rows. Keep the same hat,
        // colors, face and flags. Only the close-up and retreat poses need
        // six independently drawn pieces. Musicians always play live.
        void BakeFan(Costume kit,int routine)
        {
            CombineInstance At(Mesh mesh,Vector3 p,float pitch=0,float roll=0) =>
                new CombineInstance { mesh=mesh, transform=Matrix4x4.TRS(p,Quaternion.Euler(pitch,0,roll),Vector3.one) };
            float pitch=routine==0?56:22;
            float left=routine==0?-6:routine==1?120:routine==3?36:15;
            float right=routine==0?6:routine==3?-39:-18;
            var mesh=kit.distant=new Mesh{name="Cheering fan"};
            meshes.Add(mesh);
            mesh.CombineMeshes(new[] {
                At(kit.legs,V(-.191f,.64f,0)),At(kit.legs,V(.191f,.64f,0)),
                At(kit.body,V(0,.719f,0)),At(kit.head,V(0,1.689f,0)),
                At(kit.hand,V(-.366f,1.395f,.065f),pitch,left),At(kit.hand,V(.366f,1.395f,.065f),pitch,right)
            });
            foreach(var part in new[] {kit.legs,kit.body,kit.head,kit.hand,mesh})part.UploadMeshData(true);
        }

        Costume Spectre(int tint)
        {
            Oval(tint,0,.72f,0,1.36f,1.48f,1.36f,15,10);
            Ring(tint,0,-.71f,0,1.348f,1.348f,1.47f,1,15);
            for(int i=0;i<8;i++)Oval(tint,.91f*Mathf.Sin(i*Tau/8),-.654f,.91f*Mathf.Cos(i*Tau/8),.5f,.54f,.5f);
            foreach(int s in Both)Oval(Ink,.487f*s,.961f,1.258f,.203f,.385f,.145f);
            Oval(Ink,0,.13f,1.34f,.27f,.35f,.09f);
            var form=FinishMesh("Mall apparition");
            Oval(tint,0,.394f,.124f,.371f,.513f,.42f);
            return new Costume{body=form,hand=FinishMesh("Spectral hand")};
        }

        float lastAudienceTick=-1;

        // A single retreat per actor, shared by all cameras. The microphone
        // stays on the stage when the performers step back from it.
        void AlertAudience()
        {
            foreach(var k in sim.Karts)
            {
                if(k.PulseAt<=lastAudienceTick)continue;
                foreach(var actor in cast)
                {
                    if(actor.ghost)continue;
                    var c=actor.centre;
                    var home=new SimPose{X=c.x,Y=c.y,Z=c.z};
                    if(!SimRace.Startles(k,home))continue;
                    var from=actor.retreat.Active?sim.RetreatPose(ref actor.retreat):home;
                    float away=actor.facing.eulerAngles.y*Mathf.Deg2Rad+Mathf.PI;
                    sim.Scatter(ref actor.retreat,from,home,away,actor.phase,actor.guitar!=0);
                }
            }
            lastAudienceTick=sim.Time;
        }

        bool RunForCover(Performer actor,float t)
        {
            if(!actor.retreat.Active)return false;
            var p=sim.RetreatPose(ref actor.retreat);
            float sprint=actor.retreat.Run;
            float stride=Mathf.Sin(t*16+actor.phase)*sprint;
            actor.feet.localRotation=Quaternion.Slerp(actor.facing,
                Quaternion.Euler(0,actor.retreat.Facing*Mathf.Rad2Deg,0),Mathf.Min(1,1.5f*sprint));
            actor.feet.localPosition=V(p.X,p.Y+.17f*Mathf.Abs(stride),p.Z);
            actor.leftLeg.localRotation=Quaternion.Euler(39*stride,0,0);
            actor.rightLeg.localRotation=Quaternion.Euler(-39*stride,0,0);
            if(!actor.retreat.Active)return false;
            actor.body.localPosition=V(0,.61f+.11f*sprint,0);
            actor.body.localRotation=Quaternion.Euler(8+13*sprint,0,8*stride);
            actor.head.localRotation=Quaternion.Euler(-18,32*Mathf.Sin(5*t+actor.phase),0);
            if(actor.guitar==0)
            {
                actor.left.localRotation=Quaternion.Euler(12+32*stride,0,31);
                actor.right.localRotation=Quaternion.Euler(12-32*stride,0,-31);
            }
            else
            {
                actor.left.localRotation=Quaternion.identity;
                actor.right.localRotation=Quaternion.identity;
            }
            return true;
        }

        // Advance a single pose per character for all cameras. The intro's
        // picture cars animate by station and do not have a live world pose.
        readonly Vector3[] viewpoints=new Vector3[6];
        void AnimateAudience(SimKart[] local,float time)
        {
            if(cast.Count==0)return;
            AlertAudience();
            for(int i=0;i<local.Length;i++)
            {
                var k=local[i];
                if(k.Exploring)viewpoints[i]=V(k.X,k.Y,k.Z);
                else
                {
                    var p=sim.Sample(k.Distance,k.Lane,k.Cut);
                    viewpoints[i]=V(p.X,p.Y,p.Z);
                }
            }
            float radius=RaceGraphics.Fast?93:RaceGraphics.Tier==2?162:225;
            float reach=radius+RowRadius+1;
            foreach(var row in rows)
            {
                var centre=cast[row.first].centre;
                bool nearby=false;
                for(int i=0;i<local.Length;i++)
                    if((viewpoints[i]-centre).sqrMagnitude<reach*reach){nearby=true;break;}
                // Process once on exit to hide anyone still visible.
                if(nearby || row.nearby)AnimateRow(row,local.Length,time,radius*radius);
                row.nearby=nearby;
            }
        }

        void AnimateRow(Row row,int seats,float time,float range)
        {
            for(int index=row.first;index<row.end;index++)
            {
                var actor=cast[index];
                float best=range;
                Vector3 delta=Vector3.zero;
                for(int i=0;i<seats;i++)
                {
                    var dir=viewpoints[i]-actor.centre;
                    float distanceSquared=dir.sqrMagnitude;
                    if(distanceSquared>=best)continue;
                    best=distanceSquared;
                    delta=dir;
                }
                bool visible=best<range;
                if(!visible && !actor.visible)continue;
                // Use the nearest seat, with a gap between the two thresholds
                // so cars hovering near a crowd don't keep swapping the rig.
                bool far=visible && actor.distant && !actor.retreat.Active &&
                    best>(actor.far?36*36:42*42);
                if(actor.visible!=visible || actor.far!=far)
                {
                    actor.visible=visible;
                    actor.far=far;
                    actor.feet.gameObject.SetActive(visible && !far);
                    if(actor.distant)actor.distant.gameObject.SetActive(far);
                    if(actor.mic)actor.mic.gameObject.SetActive(visible);
                    actor.nextSway=time;
                }
                if(!visible)continue;
                if(far)
                {
                    if(time>=actor.nextSway)
                    {
                        float tilt=5*Mathf.Sin(time*4.92f+actor.phase);
                        actor.distant.localRotation=actor.facing*Quaternion.Euler(0,0,tilt);
                        actor.nextSway=time+.08f;
                    }
                    continue;
                }
                if(RunForCover(actor,time))continue;
                float phase=actor.phase;
                if(actor.ghost)
                {
                    float sway=phase+time*2.15f;
                    actor.feet.localPosition=actor.centre+actor.facing*V(.82f*Mathf.Sin(sway*.5f),.72f*Mathf.Cos(sway),0);
                    actor.body.localRotation=Quaternion.Euler(0,21*Mathf.Sin(sway*.72f),13*Mathf.Sin(sway));
                    float drift=24*Mathf.Cos(sway*1.2f);
                    actor.left.localRotation=Quaternion.Euler(25,0,63+drift);
                    actor.right.localRotation=Quaternion.Euler(25,0,-63+drift);
                    continue;
                }
                if(actor.guitar!=0)
                {
                    // Both musicians play to the same 155 bpm as the festival LED wall.
                    float beat=time*155*Tau/60;
                    int hand=actor.guitar;
                    actor.body.SetLocalPositionAndRotation(V(0,.72f+.065f*Mathf.Sin(beat),0),
                        Quaternion.Euler(5,0,8*Mathf.Sin(.5f*beat+hand)));
                    actor.head.localRotation=Quaternion.Euler(15*Mathf.Sin(beat),12*Mathf.Cos(beat*.25f),0);
                    var pick=Quaternion.Euler(26*Mathf.Cos(beat),0,hand*23*Mathf.Sin(beat));
                    var slide=Quaternion.Euler(0,hand*11*Mathf.Sin(.5f*beat),3);
                    actor.left.localRotation=hand>0?pick:slide;
                    actor.right.localRotation=hand>0?slide:pick;
                    continue;
                }
                float distance=Mathf.Sqrt(best);
                float excitement=Mathf.Clamp01(1-distance/46);
                float recoil=Mathf.SmoothStep(0,1,1-distance/6);
                var look=Quaternion.Inverse(actor.facing)*delta;
                float turn=Mathf.Clamp(Mathf.Atan2(look.x,Mathf.Max(1,look.z))*Mathf.Rad2Deg,-55,55);
                float cycle=time*(4.92f+.518f*actor.routine)+phase;
                float wave=Mathf.Sin(cycle),pump=Mathf.Cos(cycle);
                float lift=Mathf.Max(0,pump)*excitement;
                actor.feet.localPosition=actor.centre+actor.facing*V(0,lift*lift*.348f,-recoil*.721f);
                actor.body.SetLocalPositionAndRotation(V(0,.719f+.054f*pump-.141f*recoil,0),
                    Quaternion.Euler(-18*recoil,11*pump,6*wave));
                actor.head.localRotation=Quaternion.Euler(6*pump,turn*excitement,7*wave);
                float raised=15+14*wave;
                if(actor.routine==0)
                {
                    // Clap palms together in front of the chest.
                    actor.left.localRotation=Quaternion.Euler(56,0,-6+22*wave);
                    actor.right.localRotation=Quaternion.Euler(56,0,6-22*wave);
                }
                else
                {
                    float lean=actor.routine==3?21:0;
                    float lower=actor.routine==1?105-85*excitement:0;
                    actor.left.localRotation=Quaternion.Euler(22+17*pump,0,raised+lower+lean);
                    actor.right.localRotation=Quaternion.Euler(22-17*pump,0,-18+21*wave-lean);
                }
            }
        }
    }
}
