using UnityEngine;

namespace SundayServiceKart
{
    // Blaster stands and prize boxes for anyone on foot. One mesh and paint
    // per kind, so the GPU draws a whole verge of them in a few batches.
    sealed partial class RaceWorld
    {
        struct PickupStand
        {
            public Transform root, toy;
            public GameObject beam;
            public Vector3 at;
            public Color tint;
            public SimRace.Pickup source;
            public bool full;
        }
        PickupStand[] stands;
        Material beamPaint;

        void PreparePickups()
        {
            beamPaint=new Material(Resources.Load<Shader>("PickupBeam")){enableInstancing=true};
            int guns=sim.GunPickups.Count;
            stands=new PickupStand[guns+(sim.Trial?0:sim.PrizeBoxes.Count)];
            for(int i=0;i<stands.Length;i++)
            {
                var source=i<guns?sim.GunPickups[i]:sim.PrizeBoxes[i-guns];
                var ground=source.At;
                ref var stand=ref stands[i];
                stand.source=source;
                stand.at=Point(ground)+Vector3.up*.06f;
                stand.tint=source.Gun>0?PaintMarkerArt.Accent(source.Gun):Aqua;
                stand.root=markers.Stand(props,source.Gun,beamPaint,out stand.toy,out stand.beam);
                if(source.Gun==0)stand.toy=Parent(KartArt.Crate(),stand.root);
                stand.full=true;
                stand.root.SetPositionAndRotation(stand.at,
                    Quaternion.Euler(ground.Pitch*Rad,ground.Yaw*Rad,ground.Roll*Rad));
                stand.root.gameObject.SetActive(false);
            }
        }

        void DrawPickups(float detail)
        {
            float t=sim.Time;
            for(int i=0;i<stands.Length;i++)
            {
                ref var stand=ref stands[i];
                bool close=NearPlayer(stand.at,detail);
                if(stand.root.gameObject.activeSelf!=close)stand.root.gameObject.SetActive(close);
                if(!close)continue;
                bool box=stand.source.Gun==0, full=(!box && sim.Arena==null) || sim.BoxAvailable(stand.source);
                if(stand.full!=full)
                {
                    stand.full=full;
                    stand.toy.gameObject.SetActive(full);
                    stand.beam.SetActive(full);
                    if(!full)Scatter(stand.at+Vector3.up*1.6f,Aqua,30,1.1f);
                }
                if(!full)continue;
                float phase=t*2.7f+i*1.61f, bob=Mathf.Sin(phase);
                if(box)
                {
                    float pop=Mathf.Clamp01(sim.BoxAge(stand.source)*SimRace.Dt*3.6f);
                    stand.toy.localScale=Vector3.one*(.83f*(.24f+.76f*pop+.4f*Mathf.Sin(pop*Mathf.PI)));
                    stand.toy.SetLocalPositionAndRotation(Vector3.up*(1.62f+.13f*bob),Quaternion.Euler(8,t*55+i*40,6));
                }
                // Rock from side to side to keep the silhouette visible
                // from the racing line, even at the far end of the straight.
                else stand.toy.SetLocalPositionAndRotation(Vector3.up*(1.85f+.17f*bob),
                    Quaternion.Euler(bob*5,37*Mathf.Sin(phase*.63f),9+5*bob));
                Twinkle(stand.at+Vector3.up*1.8f,stand.tint,1.34f,i);
            }
            foreach(var k in sim.Karts)
                if(emitWake && k.Running && k.Sprint>t && k.Speed>1 && NearPlayer(shown[k.Seat],85))
                    Fleck(glints,shown[k.Seat]+Vector3.up*.3f,Vector3.up*1.2f-Rotation(k.Motion)*Vector3.forward*4,
                        PrizePaint(k.UsedItem),1.2f,.36f,prizeStep);
        }
    }
}
