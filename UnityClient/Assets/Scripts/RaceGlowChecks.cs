using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // --test-glow <dir> [part…]: pictures of the newer things to look at.
        // Parts: icons, held, items, critters, washers, lasers, crawl, coins,
        // hud, tuning, menus. All of them without a word.
        IEnumerator TestGlow(string directory,string[] parts)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            bool Wants(string part)=>parts.Length==0 || Array.IndexOf(parts,part)>=0;

            void Open(int id,int seats,int driver,int seed=23,float until=.2f)
            {
                if(race!=null)DisposeWorld();
                count=seats;course=id;
                packet=new int[seats];
                int[] drivers=new int[seats],karts=new int[seats];
                for(int i=0;i<seats;i++)
                {
                    drivers[i]=(driver+i*3)%SimRace.DriverCount;
                    karts[i]=starterKarts[drivers[i]];
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:i==1?Controls.Arrows:10000+i;
                }
                var track=ReadCourse(id);
                localEngineCC=200;
                sim=new SimRace(track,drivers,seed,vehicles:karts,engineCC:200,partyLayout:SimRace.DefaultPartyLayout);
#if SSK_TUNING
                ApplyTuning();
#endif
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                dares=new SimDares(sim,locals);awards=null;newDares=0;
                raceHUD.Dares=dares;raceHUD.DaresWon=courseDares[course];raceHUD.Engine=200;
                while(sim.Time<until)Step(packet);
            }
            void Put(SimKart q,float distance,float lane,float speed)
            {
                var at=sim.Sample(distance,lane);
                q.X=at.X;q.Y=at.Y;q.Z=at.Z;q.Yaw=q.Heading=q.Motion=at.Yaw;
                q.Distance=sim.Wrap(distance);q.Lane=q.GuideLane=lane;q.Speed=speed;q.Shield=0;q.Air=0;
                q.Lap=Mathf.Max(1,locals[0].Lap);
            }
            // Everybody else goes to the far side of the course.
            void Clear(int keep=1)
            {
                for(int i=keep;i<sim.Karts.Length;i++)Put(sim.Karts[i],locals[0].Distance+sim.Length*.5f+i*9,i%3*3-3,30);
            }
            void Hold(int mask,int ticks)
            {
                for(int n=0;n<ticks;n++)
                {
                    for(int i=0;i<packet.Length;i++)packet[i]=mask;
                    race.CapturePose();
                    Step(packet);
                    race.Render(SimRace.Dt);
                    mask&=~Controls.Edges;
                }
            }
            IEnumerator Capture(string name)
            {
                race?.Render(.0001f);
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
            }
            IEnumerator Strip(string name,int mask,int frames,int ticks)
            {
                for(int i=0;i<frames;i++)
                {
                    Hold(mask,ticks);
                    yield return Capture(name+"-"+i);
                    yield return null;
                }
            }

            if(Wants("icons"))
            {
                PrizeIcons.Bake();
                int n=0;
                foreach(int type in new[]{0,1,2,3,4,5,6,7,8,9,10,11,12,SimRace.Mallet,SimRace.Splash,SimRace.Chaser,SimRace.Barrel,SimRace.Puddle})
                {
                    var from=PrizeIcons.Of(type);
                    var half=RenderTexture.GetTemporary(192,192,0,RenderTextureFormat.ARGB32);
                    Graphics.Blit(Texture2D.grayTexture,half);
                    GL.PushMatrix();RenderTexture.active=half;GL.LoadPixelMatrix(0,192,192,0);
                    Graphics.DrawTexture(new Rect(0,0,192,192),from);GL.PopMatrix();
                    var copy=new Texture2D(192,192,TextureFormat.RGB24,false);
                    copy.ReadPixels(new Rect(0,0,192,192),0,0);
                    RenderTexture.active=null;RenderTexture.ReleaseTemporary(half);
                    File.WriteAllBytes(Path.Combine(directory,$"icon-{n++:00}.png"),copy.EncodeToPNG());
                    Destroy(copy);
                }
            }
            if(Wants("held"))
            {
                Open(2,1,3);
                Put(locals[0],160,0,20);Clear(9);
                for(int i=1;i<9;i++)Put(sim.Karts[i],160+7+(i-1)/3*6.5f,(i-1)%3*4-4,20);
                int[] deck={4,7,11,6,SimRace.Barrel,12,10,SimRace.Mallet,2};
                for(int i=0;i<9;i++){var q=sim.Karts[i];q.Item=deck[i];q.Ready=0;q.UseAt=1e9f;q.Peppers=1;}
                yield return Strip("held",0,2,16);
            }
            if(Wants("items"))
                foreach(int type in new[]{0,1,2,3,4,5,6,7,8,9,10,11,12,SimRace.Mallet,SimRace.Splash,SimRace.Chaser,SimRace.Barrel,SimRace.Puddle})
                {
                    Open(2,1,3);
                    var k=locals[0];
                    Put(k,230,0,32);Clear(4);
                    bool rear=type==1 || type==11 || type==12 || type==SimRace.Puddle;
                    for(int i=1;i<4;i++)Put(sim.Karts[i],230+(rear?-19-i*3:type==6 || type==SimRace.Mallet?6:type==SimRace.Splash || type==SimRace.Barrel?28:46)+i*(rear?0:4),(i-2)*2.4f,rear?46:32);
                    k.Place=4;k.Item=type;k.Ready=0;k.Peppers=3;
                    input.Rear[0]=rear;
                    Hold(1,2);
                    yield return Capture($"item-{type:00}-a");
                    Hold(1|(64<<5),1);Hold(1,4);
                    yield return Capture($"item-{type:00}-b");
                    int hits=0;
                    for(int n=0;n<170 && hits<3;n++)
                    {
                        int before=race.Words.Count;
                        Hold(1,1);
                        if(hits>0 || race.Words.Count>before || n==100 && type==SimRace.Chaser)
                        {
                            hits++;
                            Hold(1,4);
                            yield return Capture($"item-{type:00}-{(char)('b'+hits)}");
                        }
                        else if(n==14)yield return Capture($"item-{type:00}-f");
                    }
                    input.Rear[0]=false;
                    yield return null;
                }
            if(Wants("critters") || Wants("washers"))
                foreach(int id in new[]{0,3})
                {
                    if(!Wants(id==0?"critters":"washers"))continue;
                    Open(id,1,3);
                    var k=locals[0];
                    int seen=0;
                    foreach(var c in sim.Critters)
                    {
                        if(c.Member!=0 || (seen&(1<<c.Kind))!=0)continue;
                        seen|=1<<c.Kind;
                        string name="critter-"+c.Kind+"-";
                        Put(k,c.Distance-46,0,16);Clear();
                        yield return Strip(name+"a",0,3,24);
                        // Wait until one is in the way.
                        Put(k,c.Distance-15,0,0);
                        for(int n=0;n<900;n++)
                        {
                            Hold(0,1);
                            var s=sim.Stroll(c);
                            if(Mathf.Abs(s.Lane)<3.4f)break;
                        }
                        yield return Capture(name+"b");
                        Put(k,c.Distance-14,Mathf.Clamp(sim.Stroll(c).Lane,-5,5),30);
                        k.Coins=12;
                        yield return Strip(name+"c",1,6,8);
                    }
                }
            if(Wants("lasers"))
                foreach(int id in new[]{0,3})
                {
                    Open(id,1,3);
                    var k=locals[0];
                    var a=sim.Aircraft[0];
                    a.ReadyTick=0;
                    Put(k,a.Distance,a.Lane,0);
                    k.X=a.Spot.X;k.Y=a.Spot.Y;k.Z=a.Spot.Z;k.Running=true;
                    Hold(SimRace.BoardBit,1);
                    if(!k.Piloting){Debug.Log("GLOW could not board "+id);continue;}
                    Hold(1,150);
                    a.Fuel=SimAircraft.MaxFuel;
                    Clear(6);
                    for(int i=1;i<6;i++)Put(sim.Karts[i],k.Distance+30+i*12,i%3*3-3,45);
                    bool plane=a.Kind==SimAircraft.Biplane;
                    yield return Strip("laser-"+a.Kind,plane?1|(64<<5):1|(64<<5)|SimRace.PackAim(0,0)&~16,12,plane?2:4);
                }
            if(Wants("crawl"))
            {
                Open(1,1,2);
                var k=locals[0];
                Put(k,200,0,34);Clear(3);
                Put(sim.Karts[1],190,2,34);Put(sim.Karts[2],188,-2,34);
                k.Coins=14;
                Hold(1,5);
                sim.Eject(k,.3f,1);
                yield return Strip("crawl-0",1,3,30);
                for(int n=0;n<400 && !k.Crawling;n++)Hold(0,1);
                yield return Strip("crawl-1",1,4,9);
                for(int n=0;n<5;n++)
                {
                    Hold(1|(1<<5),1);Hold(1,7);
                    yield return Capture("crawl-2-"+n);
                }
                // From the side as well.
                var lens=new GameObject("Side camera").AddComponent<Camera>();
                lens.CopyFrom(race.View(0));lens.depth=50;lens.fieldOfView=44;
                for(int n=0;n<5;n++)
                {
                    Hold(1,6);
                    var at=race.MeterPosition(k);at.y=k.Y;
                    var side=Quaternion.Euler(0,k.Heading*Mathf.Rad2Deg+(n==4?180:75),0)*Vector3.forward;
                    lens.transform.position=at+side*5.4f+Vector3.up*1.7f;
                    lens.transform.LookAt(at+Vector3.up*.7f);
                    yield return Capture("crawl-3-"+n);
                }
                Destroy(lens.gameObject);
            }
            if(Wants("coins"))
            {
                Open(4,1,5);
                var k=locals[0];
                Put(k,190,0,34);Clear();
                k.Coins=20;
                Hold(1,3);
                sim.LoseCoins(k,9,1,.4f);
                yield return Strip("coins",1,5,9);
            }
            if(Wants("hud"))
                foreach(int seats in new[]{1,2,4})
                {
                    Open(2,seats,3);
                    for(int i=0;i<seats;i++)
                    {
                        var k=locals[i];
                        Put(k,240-i*9,i%2*4-2,34);
                        k.Coins=new[]{17,20,6,0}[i];
                        SimRace.Soak(k,new[]{14f,31f,0f,4f}[i]);
                        k.Item=new[]{9,SimRace.Barrel,3,11}[i];k.Ready=0;k.Peppers=2;
                        k.ReserveItem=new[]{SimRace.Chaser,6,-1,7}[i];
                    }
                    Hold(1,20);
                    yield return Capture("hud-"+seats+"-a");
                    foreach(var k in locals)
                    {
                        k.SudsUntil=sim.Time+SimRace.Suds;
                        sim.LoseCoins(k,3,1,0);
                        k.TaggedAt=sim.Time;
                    }
                    Hold(1,12);
                    yield return Capture("hud-"+seats+"-b");
                    Hold(1,72);
                    yield return Capture("hud-"+seats+"-c");
                    Hold(1,8);
                    foreach(var k in locals){k.Lap=3;k.Item=4;k.Ready=sim.Time+.35f;}
                    Hold(1,14);
                    yield return Capture("hud-"+seats+"-d");
                    Hold(1,14);
                    yield return Capture("hud-"+seats+"-e");
                }
            // How long "Race again" takes. The second race on a course gets
            // the first one's scenery, so it has to go exactly the same way.
            if(Wants("again"))
            {
                double first=0;
                for(int n=0;n<9;n++)
                {
                    course=new[]{0,3,6,20,12,10,17,8,24}[n];
                    count=1;
                    for(int go=0;go<2;go++)
                    {
                        Load(raceSeed:n);
                        yield return null;
                        var watch=System.Diagnostics.Stopwatch.StartNew();
                        if(launchPending)Launch();
                        double ms=watch.Elapsed.TotalMilliseconds,sum=0;
                        yield return null;
                        if(page!=Page.Race)throw new Exception("The race did not start again");
                        for(int t=0;t<2400;t++)sim.Step(null);
                        foreach(var k in sim.Karts)sum=sum*1.7+k.X+3*k.Z+7*k.Y;
                        Debug.Log($"AGAIN course {course} go {go}: load {ms:F0} ms, karts at {sum:R}");
                        if(go==1 && sum!=first)throw new Exception("Course "+course+" went differently the second time");
                        first=sum;
                        yield return Capture("again-"+course+"-"+go);
                    }
                }
            }
            // What a frame is made of: triangles and draws by group.
            if(Wants("count"))
                foreach(int id in new[]{0,3,20})
                {
                    Open(id,1,3);
                    Put(locals[0],200,0,34);
                    Hold(1,30);
                    yield return Capture("count-"+id);
                    var groups=new System.Collections.Generic.Dictionary<string,(int draws,long triangles,int casters,long cast)>();
                    foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        if(!r.enabled || !r.gameObject.activeInHierarchy)continue;
                        var mesh=r is SkinnedMeshRenderer skin?skin.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;
                        string path=r.name;
                        for(var t=r.transform.parent;t!=null;t=t.parent)path=t.name+"/"+path;
                        var parts2=path.Split('/');
                        string key=string.Join("/",parts2,0,Math.Min(3,parts2.Length));
                        groups.TryGetValue(key,out var g);
                        long n=0;
                        if(mesh)for(int m=0;m<mesh.subMeshCount;m++)n+=mesh.GetIndexCount(m)/3;
                        if(r.isVisible){g.draws+=mesh?mesh.subMeshCount:1;g.triangles+=n;}
                        if(r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off){g.casters++;g.cast+=n;}
                        groups[key]=g;
                    }
                    var lines=new System.Collections.Generic.List<string>();
                    foreach(var g in groups)lines.Add($"{g.Value.triangles,9} tris {g.Value.draws,5} draws {g.Value.casters,5} casters {g.Value.cast,9} cast  {g.Key}");
                    lines.Sort();lines.Reverse();
                    Debug.Log("COUNT course "+id+"\n"+string.Join("\n",lines.GetRange(0,Math.Min(26,lines.Count))));
                }
            if(Wants("flow"))
                foreach(int seats in new[]{1,2,4})
                {
                    if(race!=null)DisposeWorld();
                    course=seats==1?0:seats==2?3:7;
                    Go(Page.Loading);
                    yield return new WaitForSecondsRealtime(.4f);
                    if(seats==1){yield return new WaitForEndOfFrame();SavePlayerView(directory,"flow-load");}
                    courseDares[course]=2;
                    Open(course,seats,3,23,-2.98f);
                    for(int n=0;n<11;n++)
                    {
                        if(n==0)opened=Time.unscaledTime-.3f;
                        yield return Capture("flow-"+seats+"-"+n.ToString("00"));
                        Hold(n>4?1:0,n<8?18:40);
                    }
                    // Straight to the end of a good race.
                    for(int i=0;i<sim.Karts.Length;i++)
                    {
                        var k=sim.Karts[i];
                        k.Place=i+1;k.Finished=60+i*2.37f;sim.Order[i]=i;k.Lap=SimRace.Laps;
                    }
                    for(int i=0;i<seats;i++)
                    {
                        var k=locals[i];
                        k.PaintTags=5+i*3;k.BestCombo=4200-i*900;k.BestTricks=7-i;k.CollectedCoins=30+i;
                        dares.Tallies[i].Crawling=i==1?9:0;dares.Tallies[i].Sliding=i==0?44:12;dares.Tallies[i].Feathers=i==2?6:0;
                    }
                    dares.Watch();
                    newDares=dares.Done&~courseDares[course];courseDares[course]|=newDares;
                    pb="1.24s faster!";
                    race.Finish();Go(Page.Finish);
                    foreach(float at in new[]{.35f,.8f,1.4f,2.6f,4.5f})
                    {
                        while(Age<at){race.Parade(Age);yield return null;}
                        yield return new WaitForEndOfFrame();
                        SavePlayerView(directory,"flow-"+seats+"-end-"+at.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture));
                    }
                }
#if SSK_TUNING
            if(Wants("tuning"))
            {
                Open(2,1,3);
                Put(locals[0],160,0,30);Clear(4);
                for(int i=1;i<4;i++)Put(sim.Karts[i],160+8+i*5,i*3-6,30);
                Hold(1,60);
                yield return Capture("tune-race");
                tuning??=new SimTuning();
                OpenTuning();
                for(int tab=0;tab<6;tab++)
                {
                    TuningTab(tab);focus=tab%3;
                    yield return null;yield return null;
                    yield return Capture("tune-"+tab);
                }
                Go(Page.Pause);
                yield return null;
                yield return Capture("pause");
            }
#endif
            if(Wants("menus"))
            {
                if(race!=null)DisposeWorld();
                for(int i=0;i<courseDares.Length;i++)courseDares[i]=i*3%8;
                foreach(var next in new[]{Page.Title,Page.Clubhouse,Page.Garage,Page.Drivers,Page.Karts,Page.Engine,Page.Courses,Page.Settings})
                {
                    Go(next);
                    for(int n=0;n<40;n++)yield return null;
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,"menu-"+next);
                }
            }
            Debug.Log("PASS glow");
            Application.Quit(0);
        }
    }
}
