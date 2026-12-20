using System;
using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // Loose track furniture can tumble on contact. Structural sections
    // stay anchored until the fixed-step simulation breaks their hull.
    sealed partial class BreakawayScenery : IDisposable
    {
        const float SkidEnd=1.56f, PanelLifetime=3.15f, FadeTime=.48f;

        sealed class Panel
        {
            public Transform Model;
            public Vector3 Home, Half, Right, Along;
            public string Kind;
            public bool Loose, Shaking, Settled;
            public float Start, Flight, Spin, Twist;
            public Vector3 Kick;
            public SimStructure Hull;
            public int Seen=-999;
        }

        readonly SimRace sim;
        readonly SimKart[] listeners;
        readonly KartSound audio;
        readonly Dictionary<Vector2Int,List<Panel>> grid=new Dictionary<Vector2Int,List<Panel>>();
        // A moving kart usually sweeps the same cells for several frames.
        // Cache the candidate list per seat. Loose panels stay in the grid
        // and are checked below, so a strike never invalidates another seat.
        sealed class Neighbours
        {
            public int left,right=-1,bottom,top;
            public readonly List<Panel> panels=new List<Panel>(32);
        }
        readonly Neighbours[] neighbours;
        readonly List<Panel> active=new List<Panel>(64);
        readonly Vector3[] previous;
        readonly bool[] driving;
        float reach, lastSound=-1;
        int tick=-1;
        internal int Broken { get; private set; }
        static int Cell(float x)=>Mathf.FloorToInt(x/16);

        public BreakawayScenery(Transform scene, SimRace race, SimKart[] local, KartSound sound)
        {
            sim=race; listeners=local; audio=sound;
            previous=new Vector3[sim.Karts.Length];
            driving=new bool[sim.Karts.Length];
            neighbours=new Neighbours[sim.Karts.Length];
            for(int i=0;i<neighbours.Length;i++)neighbours[i]=new Neighbours();
            var joints=new Dictionary<int,SimStructure>();
            foreach(var part in race.Structures)joints.Add(part.Joint,part);
            foreach(Transform node in scene)
            {
                string name=node.name;
                if(!name.StartsWith("Break ",StringComparison.Ordinal))continue;
                // Exporter writes one oriented box per joint, in mm and milliradians.
                var fields=name.Split(' ');
                float yaw=int.Parse(fields[2])*.001f;
                var piece=new Panel {
                    Model=node, Home=node.position, Kind=fields[1],
                    Half=new Vector3(int.Parse(fields[3]),int.Parse(fields[4]),int.Parse(fields[5]))*.001f,
                    Right=new Vector3(Mathf.Cos(yaw),0,-Mathf.Sin(yaw)),
                    Along=new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw))
                };
                if(joints.TryGetValue(node.GetSiblingIndex()+1,out var hull))
                {
                    piece.Hull=hull;
                    buildings.Add(piece);
                    continue;
                }
                var key=new Vector2Int(Cell(piece.Home.x),Cell(piece.Home.z));
                if(!grid.TryGetValue(key,out var list))grid.Add(key,list=new List<Panel>());
                list.Add(piece);
                reach=Mathf.Max(reach,piece.Half.magnitude+2);
            }
            if(buildings.Count!=joints.Count)throw new InvalidOperationException("Scenery and collision joints differ");
        }

        // Clip the whole travel segment against the expanded panel, including
        // height. A dropped frame can't skip a thin fence or hit it mid-jump.
        static bool Slab(float from,float step,float half,ref float first,ref float last)
        {
            if(Mathf.Abs(step)<.00001f)return Mathf.Abs(from)<=half;
            float center=-from/step, extent=half/Mathf.Abs(step);
            first=Mathf.Max(first,center-extent);
            last=Mathf.Min(last,center+extent);
            return first<=last;
        }

        void Sweep(Vector3 from,Vector3 to,SimKart kart)
        {
            Vector3 travel=to-from;
            Vector3 forward=new Vector3(travel.x,0,travel.z).normalized;
            if(forward.sqrMagnitude<.5f)return;
            float size=kart.Vehicle==0?1.38f:kart.Vehicle==4?.71f:.96f;
            from+=Vector3.up*.74f;
            var step=travel+forward*.64f;
            int loX=Cell(Mathf.Min(from.x,to.x)-reach),loZ=Cell(Mathf.Min(from.z,to.z)-reach);
            int hiX=Cell(Mathf.Max(from.x,to.x)+reach),hiZ=Cell(Mathf.Max(from.z,to.z)+reach);
            var cells=neighbours[kart.Seat];
            if(loX!=cells.left || hiX!=cells.right || loZ!=cells.bottom || hiZ!=cells.top)
            {
                cells.left=loX;cells.right=hiX;cells.bottom=loZ;cells.top=hiZ;
                cells.panels.Clear();
                for(int x=loX;x<=hiX;x++)
                    for(int z=loZ;z<=hiZ;z++)
                        if(grid.TryGetValue(new Vector2Int(x,z),out var list))cells.panels.AddRange(list);
            }
            foreach(var p in cells.panels)
            {
                if(p.Loose)continue;
                Vector3 a=from-p.Home;
                float first=0,last=1;
                if(!Slab(a.y,travel.y,p.Half.y+.66f,ref first,ref last) ||
                   !Slab(Vector3.Dot(a,p.Right),Vector3.Dot(step,p.Right),p.Half.x+size,ref first,ref last) ||
                   !Slab(Vector3.Dot(a,p.Along),Vector3.Dot(step,p.Along),p.Half.z+size,ref first,ref last))continue;
                Strike(p,a+first*step,forward,Mathf.Abs(kart.GroundSpeed));
            }
        }

        void Strike(Panel p,Vector3 touch,Vector3 forward,float speed)
        {
            p.Loose=true; p.Start=sim.Time;
            active.Add(p); Broken++;
            bool cone=p.Kind=="cone";
            float force=Mathf.Clamp01(speed/43f);
            float side=Vector3.Dot(touch,p.Right)>0?-1:1;
            float offset=Mathf.Clamp(Vector3.Dot(touch,p.Along)/p.Half.z,-1,1);
            p.Flight=(.38f+.51f*force)*(cone?1.23f:p.Kind=="hay"?.83f:1);
            p.Kick=(forward*.88f+p.Right*side*.48f)*(1.7f+force*(cone?8f:5f));
            p.Spin=-side*(90+(cone?360:force>.67f?180:0));
            p.Twist=-offset*side*(25+66*force);
            if(sim.Time<lastSound+.082f || audio==null)return;
            foreach(var k in listeners)
            {
                float dx=k.X-p.Home.x,dz=k.Z-p.Home.z;
                float volume=1-Mathf.Sqrt(dx*dx+dz*dz)/24;
                if(volume<=0)continue;
                audio.Breakaway(p.Kind=="rail",volume*(.45f+.55f*force));
                lastSound=sim.Time;
                break;
            }
        }

        void Scatter(Panel p,float age)
        {
            // Once the skid has ended the pose is constant until the fade.
            if(p.Settled && age<PanelLifetime-FadeTime)return;
            float t=age/p.Flight;
            p.Settled=t>=SkidEnd;
            // A first arc under gravity, then one short rebound, a skid and rest.
            float bounce=t<1?t:Mathf.Clamp01((t-1)/.3f);
            float lift=14*p.Flight*p.Flight*bounce*(1-bounce)*(t<1?1:.09f);
            float turn=Mathf.Clamp01(t/1.3f);
            float drift=1-Mathf.Pow(1-Mathf.Clamp01(t/SkidEnd),2);
            var where=p.Home+p.Kick*drift;
            float ground=Mathf.Lerp(p.Home.y-p.Half.y,sim.Track.Ground(where.x,where.z),drift);
            float angle=p.Spin*(turn+.17f*Mathf.Sin(turn*Mathf.PI));
            float radians=angle*Mathf.Deg2Rad;
            float rest=Mathf.Abs(Mathf.Cos(radians))*p.Half.y+Mathf.Abs(Mathf.Sin(radians))*p.Half.x;
            float size=Mathf.Clamp01((PanelLifetime-age)/FadeTime);
            where.y=ground+lift+rest*size;
            var rot=Quaternion.AngleAxis(p.Twist*drift,Vector3.up)*Quaternion.AngleAxis(angle,p.Along);
            p.Model.SetPositionAndRotation(where,rot);
            p.Model.localScale=Vector3.one*size;
        }

        public void Draw()
        {
            if(sim.Tick==tick)return;
            float dt=(sim.Tick-tick)*SimRace.Dt;
            tick=sim.Tick;
            DrawStructures();
            for(int i=0;i<sim.Karts.Length;i++)
            {
                var k=sim.Karts[i];
                var pos=new Vector3(k.X,k.Y,k.Z);
                bool now=sim.Time>=0 && !k.Running && k.Finished<0 && !k.Rail &&
                    sim.Time>=k.SeizedAt+SimRace.GrabDuration;
                // Ignore teleports, recovery and car changes.
                float speed=Mathf.Abs(k.GroundSpeed), reachThisFrame=2.2f+dt*(speed+12);
                if(driving[i] && now && speed>1 && (pos-previous[i]).sqrMagnitude<reachThisFrame*reachThisFrame)
                    Sweep(previous[i],pos,k);
                previous[i]=pos;driving[i]=now;
            }
            for(int i=active.Count-1;i>=0;i--)
            {
                var p=active[i];
                float age=sim.Time-p.Start;
                if(age<PanelLifetime)Scatter(p,age);
                else
                {
                    p.Model.gameObject.SetActive(false);
                    active.RemoveAt(i);
                }
            }
        }
    }
}
