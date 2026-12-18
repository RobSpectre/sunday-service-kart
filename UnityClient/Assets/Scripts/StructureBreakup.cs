using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    sealed partial class BreakawayScenery
    {
        // Keep the gameplay hull around until the panel is actually destroyed.
        // Throw roof sheets, slats and masonry in one dynamic mesh shared by
        // all four views. No Unity rigidbodies or render-frame timing in SimRace.
        readonly List<Panel> buildings=new List<Panel>();
        readonly List<Fragment> shards=new List<Fragment>(320);
        readonly List<Vector3> points=new List<Vector3>(), normals=new List<Vector3>();
        readonly List<Color32> shades=new List<Color32>();
        readonly List<int> debris=new List<int>(), haze=new List<int>();
        readonly MaterialPropertyBlock flash=new MaterialPropertyBlock();
        Mesh fragments;
        Material lit,glow;
        int waveTick=-1;

        struct Fragment
        {
            public float Time, Ground, Lifetime, Spin;
            public Vector3 Origin, Velocity, Size, Axis;
            public Quaternion Pose;
            public Color32 Paint;
            public bool Dust;
        }

        void CreateDebris(Transform root)
        {
            fragments=new Mesh{name="Broken masonry and siding"};
            fragments.MarkDynamic();
            var go=new GameObject(fragments.name);
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=fragments;
            var view=go.AddComponent<MeshRenderer>();
            lit=new Material(Resources.Load<Shader>("KartArt"));
            lit.SetFloat("_Gloss",.23f);
            lit.SetFloat("_Cull",0);
            glow=new Material(Resources.Load<Shader>("RaceGlow"));
            view.sharedMaterials=new[]{lit,glow};
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.lightProbeUsage=LightProbeUsage.Off;
            view.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        // Radial damage can also sweep away cones, rails and hay independently.
        void Pressure(SimPulse wave)
        {
            float r=wave.Radius+reach;
            var center=new Vector3(wave.At.X,wave.At.Y,wave.At.Z);
            int xMax=Cell(center.x+r),zMax=Cell(center.z+r);
            for(int x=Cell(center.x-r);x<=xMax;x++)
                for(int z=Cell(center.z-r);z<=zMax;z++)
                {
                    if(!grid.TryGetValue(new Vector2Int(x,z),out var nearby))continue;
                    foreach(var p in nearby)
                    {
                        if(p.Loose)continue;
                        var delta=p.Home-center;
                        float distance=delta.magnitude;
                        if(distance>wave.Radius+p.Half.magnitude*.5f)continue;
                        delta.y=0;
                        Strike(p,center-p.Home,delta.normalized,Mathf.Lerp(58,17,distance/wave.Radius));
                    }
                }
        }

        static Color32 ColorOf(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        void Fracture(Panel p)
        {
            SimStructure hull=p.Hull;
            bool collapsed=hull.Gone;
            if(collapsed)
            {
                p.Model.gameObject.SetActive(false);
                Broken++;
            }
            float volume=0;
            foreach(var k in listeners)
            {
                var gap=p.Home-new Vector3(k.X,k.Y,k.Z);
                volume=Mathf.Max(volume,1-gap.magnitude/108);
            }
            if(volume<=0)return;
            bool metal=p.Kind=="boxcar" || p.Kind=="wagon", market=p.Kind=="stall";
            if(sim.Time>=lastSound+.05f && audio!=null)
            {
                audio.Breakaway(metal,(collapsed?.98f:.48f)*volume*volume);
                lastSound=sim.Time;
            }
            if(!fragments)CreateDebris(p.Model.parent);
            var origin=new Vector3(hull.Source.X,hull.Source.Y,hull.Source.Z);
            var delta=origin-p.Home;
            var impact=p.Home+p.Right*Mathf.Clamp(Vector3.Dot(delta,p.Right),-p.Half.x,p.Half.x)
                +p.Along*Mathf.Clamp(Vector3.Dot(delta,p.Along),-p.Half.z,p.Half.z);
            impact.y=Mathf.Clamp(origin.y,p.Home.y-p.Half.y+.74f,p.Home.y+p.Half.y);
            // A fixed seed gives the same silhouette on repeat views. The
            // gameplay stream, including item odds, is never consumed here.
            var rng=new System.Random(hull.Joint*97+hull.HitTick);
            float R(float low,float high)=>Mathf.Lerp(low,high,(float)rng.NextDouble());
            const float gravity=25;
            int count=collapsed?(market?29:59):14;
            for(int n=0;n<count && shards.Count<320;n++)
            {
                bool dust=n%4==0;
                bool panel=collapsed && n%4==1;
                var where=collapsed?p.Home+p.Right*(p.Half.x*R(-1,1))+p.Along*(p.Half.z*R(-1,1))+
                    Vector3.up*p.Half.y*(dust?-.78f:panel?.74f:R(-.76f,.54f)):impact;
                var direction=(where-origin);
                direction.y=0;
                var axis=new Vector3(R(-1,1),R(-.45f,.45f),R(-1,1)).normalized;
                var velocity=axis*R(2,6)+direction.normalized*R(1,5);
                velocity.y=R(4,panel?9:15);
                if(dust)velocity*=.35f;
                var size=panel?new Vector3(R(.52f,metal?1.64f:1.15f),R(.04f,.1f),R(.18f,.68f)):
                    new Vector3(R(.1f,.44f),R(.06f,.19f),R(.06f,.21f));
                if(dust)size=Vector3.one*R(.85f,collapsed?2.6f:1.2f);
                int paint=dust?(metal?0x686673:0xc6b092):
                    metal?(panel?0x597681:n%3==0?0xf7c662:0x333541):
                    market?(panel?0xffbc29:n%3==0?0xb24134:0xffebc8):
                    panel?0x613d37:n%3==0?0x86c7cb:n%3==1?0xd88b58:0x994034;
                float height=Mathf.Max(0,where.y-p.Home.y+p.Half.y);
                float flight=(velocity.y+Mathf.Sqrt(velocity.y*velocity.y+2*gravity*height))/gravity;
                var land=where+velocity*flight;
                float ground=sim.TerrainPose(land.x,land.z,0).Y;
                // The train on the high crossing leaves its bridge intact.
                if(p.Kind=="wagon" && Mathf.Abs(Vector3.Dot(land-p.Home,p.Along))<2)
                    ground=Mathf.Max(ground,p.Home.y-p.Half.y);
                shards.Add(new Fragment{
                    Origin=where,Velocity=velocity,Axis=axis,Size=size,Paint=ColorOf(paint),Dust=dust,
                    Ground=Mathf.Min(ground,where.y),Pose=Quaternion.LookRotation(p.Along),Spin=R(115,620),
                    Time=sim.Time,Lifetime=dust?R(.5f,1.36f):R(2.32f,3.67f)
                });
            }
        }

        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 paint,List<int> indices)
        {
            var normal=Vector3.Cross(b-a,d-a).normalized;
            int first=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            for(int i=0;i<4;i++){normals.Add(normal);shades.Add(paint);}
            indices.Add(first);indices.Add(first+1);indices.Add(first+2);
            indices.Add(first);indices.Add(first+2);indices.Add(first+3);
        }

        void Piece(Fragment f,float age)
        {
            float t=age/f.Lifetime;
            if(f.Dust)
            {
                var p=f.Origin+f.Velocity*(age-.34f*age*age);
                float r=f.Size.x*(.11f+Mathf.Sqrt(t));
                var tint=f.Paint;
                tint.a=(byte)(112*(1-t)*(1-t));
                var q=Quaternion.AngleAxis(f.Spin*.2f+age*22,f.Axis);
                var x=q*Vector3.right*r;
                var y=q*Vector3.up*r*.86f;
                var z=q*Vector3.forward*r;
                // Each quad spans a top and a bottom facet of the octahedron.
                Face(p+x,p+y,p+z,p-y,tint,haze);
                Face(p+z,p+y,p-x,p-y,tint,haze);
                Face(p-x,p+y,p-z,p-y,tint,haze);
                Face(p-z,p+y,p+x,p-y,tint,haze);
                return;
            }
            // Ballistic fall, damped rebound, then a short scrape. End with
            // the broad face down so metal panels don't stand up on one end.
            const float g=25;
            float h=f.Origin.y-f.Ground,v=f.Velocity.y;
            float down=Mathf.Sqrt(v*v+2*g*h),flight=(v+down)/g;
            float bounce=Mathf.Clamp(age-flight,0,down*.46f/g);
            var position=f.Origin+f.Velocity*(Mathf.Min(age,flight)+bounce*.42f);
            position.y=age<flight?f.Origin.y+v*age-.5f*g*age*age:
                f.Ground+(.23f*down-.5f*g*bounce)*bounce;
            var rot=Quaternion.AngleAxis(f.Spin*age,f.Axis)*f.Pose;
            float settle=Mathf.Clamp01((age-flight)*g/(.46f*down));
            rot=Quaternion.Slerp(rot,Quaternion.Euler(0,f.Spin,0),settle);
            var scale=f.Size*Mathf.Clamp01((f.Lifetime-age)/.51f);
            var right=rot*Vector3.right*scale.x;
            var up=rot*Vector3.up*scale.y;
            var front=rot*Vector3.forward*scale.z;
            position.y+=Mathf.Abs(right.y)+Mathf.Abs(up.y)+Mathf.Abs(front.y);
            var a=position-right-up;var b=position+right-up;
            var c=position-right+up;var d=position+right+up;
            Face(a+front,b+front,d+front,c+front,f.Paint,debris);
            Face(b-front,a-front,c-front,d-front,f.Paint,debris);
            Face(c+front,d+front,d-front,c-front,f.Paint,debris);
            Face(a-front,b-front,b+front,a+front,f.Paint,debris);
            Face(b+front,b-front,d-front,d+front,f.Paint,debris);
            Face(a-front,a+front,c+front,c-front,f.Paint,debris);
        }

        void DrawStructures()
        {
            foreach(var w in sim.Pulses)
                if(w.Tick>waveTick && (w.Type==-1 || w.Type==SimRace.Mine ||
                    w.Type==SimRace.Barrel || w.Type==SimRace.Chaser))Pressure(w);
            waveTick=sim.Tick;
            foreach(var p in buildings)
            {
                var hull=p.Hull;
                if(p.Seen!=hull.HitTick)
                {
                    p.Seen=hull.HitTick;
                    Fracture(p);
                    if(!hull.Gone)
                    {
                        p.Shaking=true;
                        flash.SetVector("_Glow",new Vector4(.65f,.13f,.02f,0));
                        foreach(var r in p.Model.GetComponentsInChildren<MeshRenderer>())r.SetPropertyBlock(flash);
                    }
                }
                if(hull.Gone || !p.Shaking)continue;
                float t=(sim.Tick-p.Seen)*SimRace.Dt;
                if(t<.32f)
                    p.Model.position=p.Home+p.Right*(Mathf.Sin(t*68)*(.16f-.5f*t));
                else
                {
                    p.Model.position=p.Home;
                    foreach(var r in p.Model.GetComponentsInChildren<MeshRenderer>())r.SetPropertyBlock(null);
                    p.Shaking=false;
                }
            }
            if(shards.Count==0)return;
            points.Clear();normals.Clear();shades.Clear();debris.Clear();haze.Clear();
            for(int i=shards.Count-1;i>=0;i--)
            {
                var f=shards[i];
                float age=sim.Time-f.Time;
                if(age>=f.Lifetime){shards.RemoveAt(i);continue;}
                Piece(f,age);
            }
            fragments.Clear();
            if(points.Count==0)return;
            fragments.SetVertices(points);
            fragments.SetNormals(normals);
            fragments.SetColors(shades);
            fragments.subMeshCount=2;
            fragments.SetTriangles(debris,0,false);
            fragments.SetTriangles(haze,1,false);
            fragments.RecalculateBounds();
        }

        public void Dispose()
        {
            if(fragments)Object.Destroy(fragments);
            if(lit)Object.Destroy(lit);
            if(glow)Object.Destroy(glow);
        }
    }
}
