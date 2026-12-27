using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Up in the air over a place on the road, as if on the way for a while.
        static void PlacePilot(SimRace sim,SimKart k,float distance,float lane,float height)
        {
            var p=k.ParkedPose=sim.Sample(distance,lane);
            k.ParkedDistance=distance;k.ParkedLane=lane;
            k.X=p.X;k.Y=p.Y+height;k.Z=p.Z;
            k.Heading=k.Motion=k.RoadYaw=p.Yaw;
            k.Distance=distance;
            k.AirStation=sim.Wrap(distance);
            k.Lane=k.AirLane=k.AirGuide=lane;
            k.AirHold=height;k.AirBase=p.Y;
            k.AirSpeed=sim.FlightSpeed(k.AircraftKind);
        }

        // Drive up to a parked aircraft, take it, fly, shoot, get shot down
        // and float back to the kart, all from the player's own camera. Pass
        // a folder for the pictures, then course numbers to pick some.
        IEnumerator TestAircraft(string directory,string[] rest)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            helpOpen=true;
            for(int i=0;i<5;i++)yield return null;
            yield return new WaitForEndOfFrame();
            SavePlayerView(directory,"controls");
            helpOpen=false;
            var courses=new List<int>();
            foreach(string word in rest)if(int.TryParse(word,out int number))courses.Add(number);
            bool split=Array.IndexOf(rest,"split")>=0, brief=Array.IndexOf(rest,"brief")>=0;
            if(Array.IndexOf(rest,"spots")>=0)
            {
                yield return AircraftSpots(directory,courses);
                Application.Quit(0);
                yield break;
            }
            if(courses.Count==0)courses.AddRange(new[]{0,3});
            if(Array.IndexOf(rest,"attack")>=0)
            {
                yield return AircraftAttack(directory,courses,Array.IndexOf(rest,"four")>=0?4:1);
                Application.Quit(0);
                yield break;
            }
            foreach(int id in courses)
            {
                count=split?2:1;course=id;
                packet=new int[count];
                var racers=split?new[]{0,4}:new[]{6};
                for(int i=0;i<count;i++)
                {
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:Controls.Arrows;
                }
                var track=ReadCourse(course);
                sim=new SimRace(track,racers,23,vehicles:Array.ConvertAll(racers,r=>starterKarts[r]),partyLayout:SimRace.DefaultPartyLayout);
                locals=new SimKart[count];
                Array.Copy(sim.Karts,locals,count);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                var k=locals[0];
                var a=sim.Aircraft[0];
                var b=sim.Aircraft[1];
                bool plane=a.Kind==SimAircraft.Biplane;
                int other=0;

                IEnumerator Capture(string label)
                {
                    race.Render(0.0001f);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,id+(split?"-split-":"-")+label);
                    Debug.Log($"AIRCRAFT {id}/{label} at {k.Distance:F0} m, height {k.Height:F1}, {k.GroundSpeed:F0} m/s, {(k.Piloting?"HP "+sim.Aircraft[k.Aircraft].HP:k.Falling?"falling":k.Running?"on foot":"driving")}");
                }
                void Hold(int mask,int ticks)
                {
                    for(int i=0;i<ticks;i++)
                    {
                        packet[0]=mask;
                        a.Fuel=b.Fuel=SimAircraft.MaxFuel-200;
                        if(count>1)packet[1]=other;
                        Step(packet);
                        race.Render(SimRace.Dt);
                        mask&=~Controls.Edges|(64<<5);
                    }
                }
                IEnumerator Strip(string label,int mask,int frames,int ticks)
                {
                    for(int n=0;n<frames;n++)
                    {
                        Hold(n==0?mask:mask&(~Controls.Edges|(64<<5)),ticks);
                        yield return Capture(label+"-"+(char)('a'+n));
                    }
                }
                IEnumerator WalkTo(float goalX,float goalZ,float stop)
                {
                    for(int i=0;i<900;i++)
                    {
                        float x=goalX-k.X,z=goalZ-k.Z;
                        if(x*x+z*z<stop*stop)break;
                        double f=x*Math.Sin(k.Heading)+z*Math.Cos(k.Heading);
                        double side=x*Math.Cos(k.Heading)-z*Math.Sin(k.Heading);
                        Hold((f>.2?1:f<-.2?2:0)|(side>.2?8:side<-.2?4:0),1);
                        if(i%12==0)yield return null;
                    }
                }

                // The road on the way in.
                while(sim.Time<.2f)Step(packet);
                other=1;
                while(k.Distance<a.Distance-110 && k.Lap==1)
                {
                    packet[0]=1;if(count>1)packet[1]=1;
                    Step(packet);
                }
                Hold(1,20);
                yield return Capture("01-road");
                Hold(1,45);
                yield return Capture("02-near");
                while(k.Speed>1)Hold(2,1);
                Hold(SimRace.BoardBit,1);
                Hold(0,20);
                yield return WalkTo(a.Spot.X,a.Spot.Z,16);
                yield return Capture("03-walk");
                yield return WalkTo(a.Spot.X,a.Spot.Z,5);
                yield return Capture("04-prompt");
                Hold(SimRace.BoardBit,1);
                if(!k.Piloting)throw new InvalidOperationException("Could not take the "+a.Name);
                yield return Strip("05-start",1,6,12);
                Hold(1,80);
                yield return Capture("06-cruise");
                if(split)
                {
                    // The second player takes the other one.
                    var late=locals[1];
                    while(late.Distance<b.Distance-3 && late.Lap==1){other=1;Hold(1,1);}
                    if(!late.Piloting)
                    {
                        other=SimRace.BoardBit;Hold(1,1);other=0;Hold(1,2);
                        late.X=b.Spot.X;late.Y=b.Spot.Y;late.Z=b.Spot.Z;
                        other=SimRace.BoardBit;Hold(1,1);
                    }
                    other=1;
                    for(int i=0;i<4;i++){Hold(1,50);yield return Capture("20-both-"+i);}
                    other=1|(64<<5);
                    yield return Strip("21-fight",1|(64<<5),5,14);
                    other=1;
                    sim.HurtAircraft(late,k,late.X>0?new SimPose{X=late.X+1,Y=late.Y+2,Z=late.Z}:new SimPose{X=late.X-1,Y=late.Y+2,Z=late.Z},6,200);
                    yield return Strip("22-shot",1,8,14);
                }
                else
                {
                    int fire=64<<5;
                    Hold(1|2,150);
                    yield return Capture("07-low");
                    Hold(1|8,14);
                    yield return Capture("08-bank");
                    Hold(1,60);
                    // Someone to shoot at.
                    for(int i=0;i<2;i++)
                    {
                        var q=sim.Karts[3+i];
                        if(q.Running || q.Finished>=0)continue;
                        float d=sim.Wrap(k.Distance+55+i*18),lane=i*5-2;
                        var at=sim.Sample(d,lane);
                        q.X=at.X;q.Y=at.Y;q.Z=at.Z;q.Yaw=q.Heading=q.Motion=at.Yaw;
                        q.Distance=d;q.Lane=q.GuideLane=lane;q.Lap=k.Lap;q.Shield=0;q.Speed=70;
                    }
                    Hold(1,2);
                    yield return Strip("09-shoot",plane?1|fire:1|fire|SimRace.PackAim(0,0)&~16,6,10);
                    yield return Capture("10-hits");
                    if(!plane)
                    {
                        Hold(1|SimRace.PackAim(.8f,-.5f)&~16,24);
                        yield return Capture("11-aim-side");
                        Hold(1,40);
                    }
                    if(!brief)
                    {
                        yield return Strip("12-balloon",1|SimRace.DiscardBit,5,9);
                        yield return Strip("13-roll",1|(4<<5),6,6);
                        Hold(1,60);
                        if(plane){yield return Strip("14-loop",1|(17<<5),8,10);Hold(1,40);}
                        input.Rear[0]=true;
                        Hold(1,4);
                        yield return Capture("15-rear");
                        input.Rear[0]=false;
                        Hold(1|16,170);
                        yield return Capture("16-high");
                        Hold(1|2,170);
                    }
                    var foe=sim.Karts[4];
                    for(int i=0;i<4;i++)
                    {
                        float side=i%2==0?1.6f:-1.6f;
                        sim.HurtAircraft(k,sim.Karts[4+i],new SimPose{X=k.X+side*Mathf.Cos(k.Heading),Y=k.Y+2.6f,Z=k.Z-side*Mathf.Sin(k.Heading)},3,16);
                        Hold(1,14);
                    }
                    yield return Capture("17-painted");
                    sim.HurtAircraft(k,foe,new SimPose{X=k.X,Y=k.Y+3,Z=k.Z},6,100);
                    yield return Strip("18-popped",1,9,15);
                    Hold(1,40);
                    yield return Capture("19-kart");
                }
                Debug.Log("PASS aircraft "+id);
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            Application.Quit(0);
        }

        // A computer pilot seen from the road, then the set-down before the
        // flag, for one player or a full split screen.
        IEnumerator AircraftAttack(string directory,List<int> courses,int humans)
        {
            foreach(int id in courses)
            {
                count=humans;course=id;
                packet=new int[count];
                for(int i=0;i<count;i++)input.Devices[i]=0;
                var racers=new int[count];
                for(int i=0;i<count;i++)racers[i]=i*2;
                var track=ReadCourse(id);
                sim=new SimRace(track,racers,23,vehicles:Array.ConvertAll(racers,r=>starterKarts[r]),partyLayout:SimRace.DefaultPartyLayout);
                locals=new SimKart[count];
                Array.Copy(sim.Karts,locals,count);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                var k=locals[0];
                IEnumerator Capture(string label)
                {
                    race.Render(0.0001f);
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,id+(count>1?"-four-":"-")+label);
                }
                void Hold(int ticks)
                {
                    for(int i=0;i<ticks;i++)
                    {
                        for(int n=0;n<count;n++)packet[n]=1;
                        Step(packet);
                        race.Render(SimRace.Dt);
                    }
                }
                int shots=0,last=-1000;
                while(k.Finished<0 && k.Lap<SimRace.Laps && shots<8)
                {
                    for(int n=0;n<count;n++)packet[n]=1;
                    Step(packet);
                    // Put the players on the road ahead of whoever takes off.
                    foreach(var a in sim.Aircraft)
                    {
                        if(a.Pilot<count || sim.Tick-last<900 || !sim.Karts[a.Pilot].Piloting || sim.Karts[a.Pilot].Height<8)continue;
                        last=sim.Tick;
                        foreach(var local in locals)
                        {
                            float d=sim.Wrap(sim.Karts[a.Pilot].Distance+75+local.Seat*12);
                            var at=sim.Sample(d,local.Seat*4-4);
                            local.X=at.X;local.Y=at.Y;local.Z=at.Z;local.Yaw=local.Heading=local.Motion=at.Yaw;
                            local.Distance=d;local.Lane=local.GuideLane=local.Seat*4-4;local.Speed=60;local.Running=false;
                            local.Lap=Mathf.Max(local.Lap,sim.Karts[a.Pilot].Lap);
                        }
                        race.CapturePose();
                    }
                    foreach(var local in locals)
                    {
                        if(sim.Tick-local.WarnedTick!=30)continue;
                        for(int i=0;i<8;i++){Hold(18);yield return Capture("30-above-"+(char)('a'+shots)+i);}
                        shots++;
                        break;
                    }
                    if(sim.Tick%600==0)yield return null;
                }
                Debug.Log($"ATTACK {id}: {shots} warnings by {sim.Time:F0} s, last at tick {last}");
                foreach(var local in locals)
                {
                    var a=sim.Aircraft[local.Seat%2];
                    if(a.Pilot>=0 || local.Finished>=0)continue;
                    a.ReadyTick=0;
                    local.Lap=SimRace.Laps;
                    local.Distance=sim.Wrap(a.Distance);
                    local.X=a.Spot.X;local.Y=a.Spot.Y;local.Z=a.Spot.Z;
                    local.Speed=0;local.Running=true;
                    for(int n=0;n<count;n++)packet[n]=n==local.Seat?SimRace.BoardBit:1;
                    Step(packet);
                    a.Fuel=100000;
                    if(!local.Piloting)Debug.Log("ATTACK could not board for the flag");
                    if(local.Seat==1)break;
                }
                while(k.Piloting && k.Distance<sim.Length-375){packet[0]=1;Step(packet);foreach(var a in sim.Aircraft)a.Fuel=1000;}
                race.CapturePose();
                race.Render(0);
                for(int i=0;i<12;i++){Hold(15);yield return Capture("31-flag-"+(char)('a'+i));}
                Debug.Log("PASS attack "+id);
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
        }

        // Is anything drawn over a strip or pad, or on the walk to it? Plenty
        // of trees and stalls have no footprint, so the solids cannot tell.
        string DrawnInTheWay(SimAircraft a)
        {
            const string added="Beyond the circuit";
            float wide=SimRace.FieldWidth(a.Kind);
            Vector3 At(SimPose p)=>new Vector3(p.X,p.Y,p.Z);
            // Up to the top of the rotor.
            Bounds Above(float low)=>new Bounds(Vector3.up*(4.9f+low)*.5f,new Vector3(2*wide,4.9f-low,2*SimRace.FieldLength(a.Kind)));
            var facing=Quaternion.Euler(0,a.Spot.Yaw*Mathf.Rad2Deg,0);
            // Flowers may grow through a pad, and Pumpkin Parade has tall grass everywhere.
            string found=DrawnInside(added,At(a.Spot),facing,Above(.5f))??
                DrawnInside("course",At(a.Spot),facing,Above(course==SimRace.PumpkinParade?1.6f:.9f));
            if(found!=null)return "on the spot, "+found;
            // Fences and rails of the course run along the whole road and stop
            // nobody. Only what the scenery adds can block the walk.
            Vector3 kerb=At(sim.Sample(a.Distance,Math.Sign(a.Lane)*(SimRace.Pavement+2))),way=At(a.Spot)-kerb;
            float length=way.magnitude-wide;
            found=DrawnInside(added,kerb,Quaternion.LookRotation(way),
                new Bounds(new Vector3(0,1.5f,length*.5f),new Vector3(1.2f,1.2f,length)));
            return found==null?null:"on the way, "+found;
        }

        // The meshes are no longer readable, so fetch them from the graphics card.
        static string DrawnInside(string part,Vector3 place,Quaternion facing,Bounds space)
        {
            var home=Matrix4x4.TRS(place,facing,Vector3.one).inverse;
            float reach=space.extents.magnitude;
            foreach(var filter in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                var top=filter.transform;
                while(top.parent && !top.name.StartsWith(part,StringComparison.Ordinal))top=top.parent;
                var mesh=filter.sharedMesh;
                if(!top.parent || !mesh)continue;
                var into=home*filter.transform.localToWorldMatrix;
                var middle=into.MultiplyPoint3x4(mesh.bounds.center);
                if((middle-space.center).magnitude>reach+mesh.bounds.extents.magnitude*filter.transform.lossyScale.x)continue;
                int stride=mesh.GetVertexBufferStride(0)/4,offset=mesh.GetVertexAttributeOffset(VertexAttribute.Position)/4;
                var numbers=new float[mesh.vertexCount*stride];
                using(var buffer=mesh.GetVertexBuffer(0))buffer.GetData(numbers);
                var corners=new int[0];
                using(var buffer=mesh.GetIndexBuffer())
                {
                    if(mesh.indexFormat==IndexFormat.UInt32){corners=new int[buffer.count];buffer.GetData(corners);}
                    else{var small=new ushort[buffer.count];buffer.GetData(small);corners=Array.ConvertAll(small,n=>(int)n);}
                }
                Vector3 Corner(int n)
                {
                    n=corners[n]*stride+offset;
                    return into.MultiplyPoint3x4(new Vector3(numbers[n],numbers[n+1],numbers[n+2]));
                }
                for(int i=0;i+2<corners.Length;i+=3)
                {
                    Vector3 p=Corner(i),q=Corner(i+1)-p,s=Corner(i+2)-p;
                    var face=new Bounds(p,Vector3.zero);
                    face.Encapsulate(p+q);face.Encapsulate(p+s);
                    if(!face.Intersects(space))continue;
                    int steps=Mathf.Clamp(Mathf.CeilToInt(face.size.magnitude*3),1,60);
                    for(int u=0;u<=steps;u++)for(int v=0;u+v<=steps;v++)
                    {
                        var at=p+q*u/steps+s*v/steps;
                        if(space.Contains(at))return $"{filter.name} at {at.x:F1}, {at.y:F1}, {at.z:F1}";
                    }
                }
            }
            return null;
        }

        // Send computer drivers from nine places on the road. Each has to get
        // in and take off without touching anything.
        string BoardFromTheKerb(SimAircraft a)
        {
            string trouble="";
            for(int i=0;i<9;i++)
            {
                var k=sim.Karts[1+i];
                float lane=(i%3-1)*4.5f;
                k.Distance=sim.Wrap(a.Distance-.5f-i/3*1.5f);
                var road=sim.Sample(k.Distance,lane);
                k.X=road.X;k.Y=road.Y;k.Z=road.Z;k.Heading=k.Yaw=k.Motion=k.RoadYaw=road.Yaw;
                k.Lane=k.GuideLane=lane;k.Cut=-1;k.Exploring=false;k.Air=k.Height=k.Hit=0;k.Shield=float.PositiveInfinity;
                a.ReadyTick=0;
                sim.SendToAircraft(k,a);
                while(k.AirGoal>=0)sim.Step(packet);
                if(!k.Piloting){trouble+=$" no way in from {k.Distance-a.Distance:F1} m, lane {lane:F1};";continue;}
                for(int tick=0;tick<120;tick++)sim.Step(packet);
                if(a.BumpTick>=a.TakenTick)trouble+=$" bump {a.BumpTick-a.TakenTick} ticks after take-off;";
                a.Fuel=1;
                while(k.Aloft)sim.Step(packet);
            }
            return trouble;
        }

        // Every parking spot from the road, from close by and from above, with
        // the full scenery that only the player adds.
        IEnumerator AircraftSpots(string directory,List<int> courses)
        {
            int faults=0,spots=0;
            if(courses.Count==0)
                for(int id=0;id<SimRace.CourseCount;id++)
                    if(id!=7)courses.Add(id);
            var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            foreach(int id in courses)
            {
                count=1;course=id;
                packet=new int[1];
                input.Devices[0]=0;
                var track=ReadCourse(id);
                sim=new SimRace(track,new[]{0},23,vehicles:new[]{starterKarts[0]},partyLayout:SimRace.DefaultPartyLayout);
                locals=new[]{sim.Karts[0]};
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                var k=locals[0];
                while(sim.Time<1)Step(packet);
                foreach(var a in sim.Aircraft)
                    foreach(int view in new[]{0,1,2,3})
                    {
                        var road=sim.Sample(a.Distance-(view==0?50:view==1?22:110));
                        k.Distance=sim.Wrap(a.Distance-(view==0?50:view==1?22:110));
                        k.X=road.X;k.Y=road.Y;k.Z=road.Z;k.Heading=k.Yaw=k.Motion=road.Yaw;k.Lane=k.GuideLane=0;
                        race.CapturePose();
                        race.Render(0);
                        race.Render(0);
                        var spot=new Vector3(a.Spot.X,a.Spot.Y,a.Spot.Z);
                        if(view==1)
                        {
                            var eye=race.View(0).transform;
                            eye.position=new Vector3(road.X,road.Y+7,road.Z);
                            eye.LookAt(spot+Vector3.up*1.5f);
                        }
                        if(view==3)
                        {
                            var eye=race.View(0).transform;
                            eye.position=spot+Vector3.up*34;
                            eye.LookAt(spot,Quaternion.Euler(0,a.Spot.Yaw*Mathf.Rad2Deg,0)*Vector3.forward);
                        }
                        yield return new WaitForEndOfFrame();
                        if(view!=2){SavePlayerView(directory,$"spot-{id:00}-{a.Index}-{view}");continue;}
                        for(int i=0;i<4;i++)yield return null;
                        long with=draws.LastValue;
                        race.ShowAircraft(false);
                        for(int i=0;i<4;i++)yield return null;
                        Debug.Log($"SPOT {id}/{a.Index} at {a.Distance:F0} m, lane {a.Lane:F0}: {with-draws.LastValue} of {with} draws at 110 m");
                        race.ShowAircraft(true);
                    }
                var all=(SimAircraft[])sim.Aircraft.Clone();
                foreach(var a in all)
                {
                    // The search keeps two aircraft apart, so ask without them.
                    Array.Clear(sim.Aircraft,0,all.Length);
                    string trouble=sim.SpotClear(a.Distance,a.Lane,a.Kind,out _)?"":" a solid in the way;";
                    all.CopyTo(sim.Aircraft,0);
                    string model=DrawnInTheWay(a);
                    if(model!=null)trouble+=" drawn "+model+";";
                    trouble+=BoardFromTheKerb(a);
                    spots++;
                    if(trouble!="")faults++;
                    Debug.Log($"SPOT {id}/{a.Index} {(trouble==""?"is clear, nine drivers boarded":"BLOCKED:"+trouble)}");
                }
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }
            draws.Dispose();
            if(faults>0)throw new InvalidOperationException($"{faults} of {spots} aircraft spots are blocked");
            Debug.Log($"PASS {spots} clear aircraft spots");
        }
    }
}
