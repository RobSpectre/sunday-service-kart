using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Presentation consumes four seconds of the room clock, not the
        // simulation clock. Every player still gets the full starting lights.
        const int PreviewFrames=240;
        int previewLeft;
        bool PreviewFrame()
        {
            if(previewLeft<=0)return false;
            previewLeft--;
            return true;
        }
        void RenderGrid(float dt,float fraction=1)
        {
            race.Preview=previewLeft>0?Mathf.Clamp01((PreviewFrames-previewLeft+fraction)/PreviewFrames):-1;
            race.Render(dt,fraction);
        }
        void DrawPreview()
        {
            float p=race.Preview;
            float inset=Mathf.Min(width*.06f,84), span=Mathf.Min(880,width-2*inset);
            string series=circuit && onlineRace!=null?"   /   "+onlineRace.round+" OF "+onlineRace.rounds:"";
            Box(new Rect(0,0,width,47),Ink);
            Box(new Rect(0,853,width,47),Ink);
            Box(new Rect(inset,607,span,184),Paint(0x061631,222),17);
            Box(new Rect(inset,628,8,138),Sun,4);
            Text(roster.Cups[Cup].Name.ToUpperInvariant()+series,new Rect(inset+32,620,span-64,47),24,Teal,block,TextAnchor.MiddleLeft);
            Text(roster.Courses[course].Name,new Rect(inset+30,659,span-58,82),63,Foam,display,TextAnchor.MiddleLeft);
            Text(engineCC+"cc    /    "+SimRace.Laps+" LAPS    /    "+(sim.Length*.001f).ToString("0.00")+" KM",new Rect(inset+33,740,span-64,42),22,Foam,block,TextAnchor.MiddleLeft);
            Box(new Rect(0,848,p*width,5),Sun);
            // Dip to black on the cut to the road and the return to the grid.
            float shade=Mathf.Max(1-Mathf.Abs(p-.5f)*22,Mathf.InverseLerp(.94f,1,p));
            if(shade>0)Box(new Rect(0,0,width,900),Paint(0x061631,Mathf.RoundToInt(255*shade)));
        }
    }

    sealed partial class RaceWorld
    {
        internal float Preview=-1;
        readonly SimKart[] previewFocus={new SimKart()};
        void Panorama()
        {
            var camera=cameras[0];
            bool wide=Preview<.5f;
            float u=wide?Preview*2:(Preview-.5f)*2;
            float d=wide?24+u*23:sim.Length*.32f+u*48;
            var anchor=sim.Sample(d);
            var eye=sim.Sample(d,wide?Mathf.Lerp(-6,6,u):Mathf.Lerp(3,-2,u));
            var target=sim.Sample(d+(wide?39:24));
            // Follow the real grade. A steep drop should reveal the road,
            // not the underside of the bridge or the roof of the mall.
            float high=wide?Mathf.Lerp(21,12,u):Mathf.Lerp(7.6f,3.2f,u);
            if(sim.Track.Id==7)high=wide?Mathf.Lerp(8,5,u):Mathf.Lerp(4.8f,2.8f,u);
            var from=Point(eye)+Vector3.up*high;
            var to=Point(target)+Vector3.up*1.5f;
            camera.transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
            camera.fieldOfView=(wide?54+6*u:62-5*u)+(camera.aspect<1?10:0);
            var focus=previewFocus[0];
            focus.X=anchor.X;focus.Y=anchor.Y;focus.Z=anchor.Z;
            scenery?.Draw(previewFocus,Preview*4);
        }
    }
}
