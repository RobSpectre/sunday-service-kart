using UnityEngine;
using Object=UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class HideoutView
    {
        // Share the pickup materials and models across all four bays. The
        // floor, pit boxes, track markings and starting stripe are one mesh.
        Mesh apron,vest,selection;

        internal Transform BuildBay(Transform parent,Transform[] samples,out Transform highlight)
        {
            var bay=Group("Starting paddock",parent);
            if(!apron)
            {
                Box(Ink,0,-.05f,0,5.98f,.35f,8.8f);
                Box(Navy,0,.126f,0,5.86f,.02f,8.65f);
                for(int j=0;j<20;j++)
                    Box(j%2==0?Ivory:Ink,-2.85f+j*.3f,.148f,4.07f,.3f,.02f,.3f);
                foreach(int s in Both)
                {
                    Box(Gold,1.5f*s,.142f,0,.064f,.02f,7.88f);
                    Box(Mint,2.94f*s,.15f,0,.085f,.04f,8.62f);
                    int first=s<0?0:PaddockBay.LeftCount;
                    int end=s<0?PaddockBay.LeftCount:PaddockBay.Stands.Length;
                    for(int j=first;j<end;j++)
                    {
                        float z=PaddockBay.StandZ(j);
                        Box(Ink,s*2.22f,.39f,z,1.23f,.5f,.74f);
                        Box(Steel,s*2.22f,.63f,z,1.28f,.068f,.79f);
                        Box(Navy,s*2.22f,.68f,z,1.16f,.05f,.73f);
                        Box(s<0?Gold:Mint,s*1.59f,.485f,z,.05f,.11f,.61f);
                        for(int r=-1;r<=1;r+=2)
                            Box(Silver,s*2.22f,.73f,z+r*.329f,.99f,.06f,.04f);
                    }
                    for(int j=0;j<3;j++)
                        Box(Mint,s*.23f,.15f,2.62f+.45f*j,.58f,.025f,.14f,0,s*32);
                    Box(Ink,1.6f*s,.88f,4.04f,.24f,1.5f,.24f);
                    Box(Mint,1.6f*s,1.67f,4.04f,.255f,.28f,.255f);
                }
                apron=Bake("Pit lane");
                Box(Ink,0,0,0,1.07f,1,.37f);
                foreach(int s in Both)Box(Mint,.35f*s,.44f,0,.237f,.56f,.35f);
                for(int j=0;j<3;j++)Box(Silver,0,.224f-.26f*j,-.21f,.84f,.164f,.1f);
                vest=Bake("Body armor");
                Box(Gold,0,0,0,1.38f,.08f,.84f);
                Box(Ink,0,.044f,0,1.16f,.02f,.69f);
                selection=Bake("Inspect");
            }
            Part(bay,apron,enamel);
            highlight=Part(bay,selection,jewel);
            for(int j=0;j<samples.Length;j++)
            {
                int slot=PaddockBay.Stands[j];
                if(slot==SimWallet.Choices)samples[j]=Part(bay,vest,jewel);
                else
                {
                    int kind=SimWallet.Weapon(slot);
                    if(!icons[kind])
                    {
                        Blaster(kind,1,Vector3.zero);
                        icons[kind]=Bake(SimRace.FindNames[kind]);
                    }
                    samples[j]=Part(bay,icons[kind],jewel);
                }
                samples[j].localPosition=V(j<PaddockBay.LeftCount?-2.22f:2.22f,1.25f,PaddockBay.StandZ(j));
            }
            return bay;
        }
    }

    sealed partial class RaceWorld
    {
        sealed class Stall
        {
            internal Transform floor,highlight;
            internal readonly Transform[] samples=new Transform[PaddockBay.Stands.Length];
            internal readonly float[] scales=new float[PaddockBay.Stands.Length];
        }
        Stall[] stalls;

        internal void BuildPaddock()
        {
            stalls=new Stall[local.Length];
            for(int i=0;i<local.Length;i++)
            {
                var stand=stalls[i]=new Stall();
                var k=local[i];
                stand.floor=hideouts.BuildBay(props,stand.samples,out stand.highlight);
                stand.floor.SetPositionAndRotation(Position(k),Rotation(k.Heading));
                for(int j=0;j<stand.samples.Length;j++)
                {
                    float span=stand.samples[j].GetComponent<MeshFilter>().sharedMesh.bounds.size.x;
                    stand.scales[j]=1/Mathf.Max(1,span*.58f);
                }
                // Leave the stands visible past the drivers' oversized hats.
                runners[k.Seat].transform.localScale=Vector3.one*.72f;
            }
        }

        internal void ShowPaddock(PaddockBay[] bays)
        {
            ArrangeViews(local.Length);
            for(int i=0;i<local.Length;i++)
            {
                var stall=stalls[i];
                var bay=bays[i];
                var floor=stall.floor;
                var camera=cameras[i];
                var seat=local[i].Seat;
                var runner=vehicles[seat].transform;
                // Keep the shared simulation at tick zero until orders lock.
                // Only the local driver model moves around its own apron.
                Vector3 to=bay.Ready?new Vector3(0,.16f,3.5f):new Vector3(bay.Position.x,.16f,bay.Position.y);
                var delta=floor.TransformPoint(to)-runner.position;
                runner.SetPositionAndRotation(floor.TransformPoint(to),floor.rotation*Quaternion.Euler(0,bay.Ready?0:bay.Facing,0));
                KartArt.Pose(runners[seat],0,bay.Travel*55,0,delta.sqrMagnitude>.00001f?1:0);
                int hot=bay.Ready?-1:bay.Nearby;
                stall.highlight.gameObject.SetActive(hot>=0);
                for(int j=0;j<stall.samples.Length;j++)
                {
                    var item=stall.samples[j];
                    var p=item.localPosition;
                    if(j==hot)stall.highlight.localPosition=new Vector3(p.x,.81f,p.z);
                    p.y=(j==hot?1.49f:1.21f)+.046f*Mathf.Sin(j+Time.unscaledTime*3);
                    item.localPosition=p;
                    item.localRotation=Quaternion.Euler(43,14*Mathf.Sin(Time.unscaledTime*1.7f+j),-6);
                    item.localScale=Vector3.one*((j==hot?.88f:.68f)*stall.scales[j]);
                }
                // A clear overhead sightline keeps all the stands and the
                // exit visible even on a narrow two-player screen.
                camera.fieldOfView=56;
                float zoom=Mathf.Max(1.04f,1.24f/camera.aspect);
                camera.transform.position=floor.TransformPoint(new Vector3(0,8.1f,-5.7f)*zoom);
                camera.transform.LookAt(floor.TransformPoint(new Vector3(0,.35f,.06f)),floor.up);
            }
        }

        internal Rect PaddockPanel(int i)=>panels[i];
        internal Vector3 PricePoint(int i,int j)=>cameras[i].WorldToViewportPoint(stalls[i].samples[j].position);

        internal void ClosePaddock()
        {
            foreach(var k in local)runners[k.Seat].transform.localScale=Vector3.one;
            foreach(var stall in stalls)
            {
                stall.floor.gameObject.SetActive(false);
                Object.Destroy(stall.floor.gameObject);
            }
            stalls=null;
            Render(0);
        }
    }
}
