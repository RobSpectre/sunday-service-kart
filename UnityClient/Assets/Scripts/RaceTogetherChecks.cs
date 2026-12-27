using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Pictures of the moments when tricks, crashes, moves on foot and
        // aircraft meet.
        // Sheets are taken from beside the kart, the rest as a player sees it.
        IEnumerator TestTogetherViews(string directory,string only)
        {
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=testingPartyViews=true;
            yield return null;
            bool Wanted(string part)=>only==null || only.Contains(part);
            const int held=16,jump=1<<5,left=2<<5,hard=16<<5,cell=320;
            var target=new RenderTexture(cell,cell,24){antiAliasing=4};
            var lens=new GameObject("Together camera").AddComponent<Camera>();
            lens.enabled=false;

            void Open(int id,int[] drivers,int[] cars=null,int cc=100)
            {
                DisposeWorld();
                course=id;
                int seats=count=drivers.Length;
                packet=new int[seats];
                if(cars==null)cars=Array.ConvertAll(drivers,d=>starterKarts[d]);
                for(int i=0;i<seats;i++)
                {
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:i==1?Controls.Arrows:10000+i;
                }
                var track=ReadCourse(id);
                sim=new SimRace(track,drivers,23,vehicles:cars,engineCC:cc,partyLayout:SimRace.DefaultPartyLayout);
                sim.PeanutEnabled=false;
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
                race.Render(0);
            }
            void Roll(int ticks,params int[] bits)
            {
                for(int i=0;i<ticks;i++)
                {
                    for(int j=0;j<packet.Length;j++)packet[j]=j<bits.Length?bits[j]:-1;
                    Step(packet);
                    race.Render(SimRace.Dt);
                }
            }
            void Clear()
            {
                foreach(var k in sim.Karts){k.Item=k.ReserveItem=-1;k.Shield=0;k.DriverHP=k.KartHP=100;}
                sim.Items.Clear();
            }
            void Settle(SimKart k)
            {
                for(int i=0;i<500 && (!sim.CanTopple(k) || k.Speed<55 || Mathf.Abs(k.Lane)>5 || k.Cut>=0);i++){Roll(1);k.Shield=0;}
            }
            // Beside the moving kart and a little above it.
            void Snap(Texture2D sheet,int index,int across,SimKart k,float yaw,float back,float above=1.3f)
            {
                race.Render(0);
                lens.CopyFrom(race.View(0));
                lens.rect=new Rect(0,0,1,1);
                lens.fieldOfView=42;
                lens.targetTexture=target;
                var at=race.Racer(k.Seat).position+Vector3.up;
                lens.transform.position=at+Quaternion.Euler(0,k.RoadYaw*Mathf.Rad2Deg+yaw,0)*Vector3.forward*back+Vector3.up*above;
                lens.transform.LookAt(at);
                lens.Render();
                RenderTexture.active=target;
                sheet.ReadPixels(new Rect(0,0,cell,cell),index%across*cell,sheet.height-(index/across+1)*cell,false);
                RenderTexture.active=null;
            }
            void Save(Texture2D sheet,string name)
            {
                sheet.Apply(false);
                File.WriteAllBytes(Path.Combine(directory,name+".png"),sheet.EncodeToPNG());
                Destroy(sheet);
            }
            IEnumerator Player(string name)
            {
                yield return null;
                race.Render(.0001f);
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
            }

            // A wheelie with points on the screen, then a hit.
            if(Wanted("bail"))
            {
                Open(2,new[]{8});
                Roll(260);
                var k=locals[0];
                Settle(k);
                Clear();
                Roll(1,1|held|jump);
                Roll(12,1|held);
                Roll(1,1);
                Roll(1,1|left);
                while(k.Air>.2f)Roll(1,1);
                Roll(1,1|held|jump);
                Roll(26,1|held);
                yield return Player("bail-0-manual");
                bool live=k.ComboLive, wheelie=k.Manual;
                sim.Topple(k,SimRace.Mallet,Mathf.Cos(k.Motion),-Mathf.Sin(k.Motion));
                for(int i=1;i<8;i++){Roll(i==1?3:14,1|held);yield return Player("bail-"+i);}
                Debug.Log($"TOGETHER bail combo={live} manual={wheelie} line={k.LastCombo} bailed={k.BailedAt==k.CrashedAt}");
            }
            // The dogs and two people, thrown about and thrown out, then home
            // with a roll, a slide and a leap.
            if(Wanted("racers"))
                foreach(int who in new[]{SimDriver.Ada,SimDriver.Zelda,3,7})
                {
                    Open(2,new[]{who});
                    Roll(260);
                    var k=locals[0];
                    Settle(k);
                    Clear();
                    var sheet=new Texture2D(8*cell,3*cell,TextureFormat.RGB24,false);
                    sim.Topple(k,SimRace.Barrel,.3f,1);
                    for(int i=0;i<8;i++){Roll(6,1);Snap(sheet,i,8,k,70,8.5f);if(i%3==0)yield return null;}
                    Roll(160);
                    Settle(k);
                    Clear();
                    sim.Eject(k,Mathf.Cos(k.Motion),-Mathf.Sin(k.Motion));
                    for(int i=0;i<8;i++){Roll(i==0?3:9,1);Snap(sheet,8+i,8,k,70,8.5f);if(i%3==0)yield return null;}
                    while(k.Flying && !(k.Bounces>1 && k.Air<.1f))Roll(1,1);
                    Roll(1,1|SimRace.DodgeInput);
                    while(k.Flying)Roll(1,1);
                    for(int i=0;i<3;i++){Roll(7,1);Snap(sheet,16+i,8,k,70,6);}
                    yield return null;
                    Roll(20,1);
                    Roll(1,1|SimRace.SlideInput);
                    for(int i=0;i<3;i++){Roll(8,1);Snap(sheet,19+i,8,k,70,6);}
                    Roll(30,1);
                    Roll(1,1|jump|SimRace.FootJumpBit);
                    for(int i=0;i<2;i++){Roll(10,1|SimRace.FootJumpBit);Snap(sheet,22+i,8,k,70,7);}
                    Save(sheet,"racer-"+who);
                    Debug.Log($"TOGETHER racer {who} running={k.Running}");
                }
            // Every kart upside down and on its side, close to the road.
            if(Wanted("bodies"))
                for(int half=0;half<2;half++)
                {
                    int first=half*13, rows=Mathf.Min(13,SimRace.VehicleCount-first);
                    var sheet=new Texture2D(8*cell,rows*cell,TextureFormat.RGB24,false);
                    for(int row=0;row<rows;row++)
                    {
                        Open(2,new[]{1},new[]{first+row});
                        Roll(260);
                        var k=locals[0];
                        Settle(k);
                        Clear();
                        sim.Topple(k,SimRace.Barrel,1,.2f);
                        for(int i=0;i<8;i++){Roll(10,1);Snap(sheet,row*8+i,8,k,62,10);}
                        yield return null;
                        Debug.Log($"TOGETHER kart {first+row} flips={k.Flips} bounces={k.CrashBounces}");
                    }
                    Save(sheet,"bodies-"+half);
                }
            // The floor of every kart, which a flip turns towards the camera.
            if(Wanted("floors"))
            {
                var sheet=new Texture2D(5*cell,5*cell,TextureFormat.RGB24,false);
                for(int id=0;id<SimRace.VehicleCount;id++)
                {
                    Open(2,new[]{id%SimRace.DriverCount},new[]{id});
                    Roll(200);
                    var k=locals[0];
                    k.Height+=6;k.Y+=6;k.Roll=Mathf.PI;
                    Snap(sheet,id,5,k,62,7.5f,5);
                    if(id%3==0)yield return null;
                }
                Save(sheet,"floors");
            }
            // One crash with a lost combo, one driver thrown out, one sliding
            // home and one with a full star meter.
            if(Wanted("four"))
            {
                Open(SimRace.Tokyo,new[]{3,10,7,11});
                Roll(420);
                for(int i=0;i<400 && !(sim.CanTopple(locals[0]) && sim.CanTopple(locals[1]));i++)Roll(1);
                Clear();
                locals[3].StarPoints=SimRace.StarMeter;
                sim.Eject(locals[2]);
                Roll(150,-1,-1,1,-1);
                Clear();
                var k=locals[0];
                k.ComboLive=true;k.ComboPoints=3400;k.ComboTricks=4;k.ComboStep+=1;
                Roll(2,-1,-1,1|SimRace.SlideInput,-1);
                sim.Topple(k,SimRace.Splash,1,0);
                sim.Eject(locals[1]);
                for(int i=0;i<8;i++){Roll(i==0?4:12,1,1,1,1);yield return Player("four-"+i);}
            }
            // A pilot drops a balloon on a kart that just banked a combo,
            // somebody slides under it and the other pilot is shot down.
            if(Wanted("planes"))
                foreach(int id in new[]{SimRace.Tokyo,0})
                {
                    Open(id,new[]{3,10,7,11});
                    Roll(420);
                    for(int i=0;i<400 && !Array.TrueForAll(locals,sim.CanTopple);i++)Roll(1);
                    Clear();
                    float from=sim.Aircraft[0].Distance-260;
                    for(int i=0;i<4;i++)
                    {
                        var k=locals[i];
                        bool pilot=i%3==0;
                        float d=from+(i==0?-26:i==1?24:i==2?0:-8), lane=i==1?3.2f:i==3?-4:0;
                        k.Cut=-1;k.Exploring=false;k.Lap=1;
                        k.Distance=d;k.Lane=k.GuideLane=lane;
                        k.ParkedPose=sim.Sample(d,lane);
                        k.ParkedDistance=d;k.ParkedLane=lane;
                        k.X=k.ParkedPose.X;k.Y=k.ParkedPose.Y;k.Z=k.ParkedPose.Z;
                        k.Yaw=k.Heading=k.Motion=k.RoadYaw=k.ParkedPose.Yaw;
                        k.Speed=i==2?30:0;
                        k.Running=i!=2;
                        if(!pilot)continue;
                        sim.BoardAircraft(k,sim.Aircraft[i/3]);
                        sim.Aircraft[i/3].DropTick=-1000;
                        PlacePilot(sim,k,d,lane,6.5f);
                    }
                    var hit=locals[2];
                    // The balloon needs half a second to come down. The
                    // walker waits for the kart to catch up.
                    int drop=-1;
                    for(int i=0;i<(drop<0?240:drop+86);i++)
                    {
                        var below=locals[1];
                        if(drop<0 && locals[0].AirStation>hit.Distance+.5f*hit.GroundSpeed)
                        {
                            drop=i;
                            hit.ComboLive=true;hit.ComboPoints=3400;hit.ComboTricks=4;hit.ComboStep++;
                        }
                        int walk=below.Distance<hit.Distance+.4f*hit.GroundSpeed?1:0;
                        Roll(1,1|(drop==i?SimRace.DiscardBit:0),drop>=0?1|(i==drop+19?SimRace.SlideInput:0):walk,0,1);
                        if(drop>=0 && i==drop+48 && locals[3].Piloting)sim.HurtAircraft(locals[3],below,sim.Sample(below.Distance),3,500);
                        if(drop>=0 && (i-drop)%7==6)yield return Player($"planes-{id}-{(i-drop)/7:00}");
                    }
                    Debug.Log($"TOGETHER planes {id} hit={hit.CrashKind} slid={locals[1].EvadedTick>0} down={!locals[3].Piloting}");
                }
            DisposeWorld();
            Destroy(lens.gameObject);
            Destroy(target);
            Go(Page.Title);
            yield return null;
            Debug.Log("PASS together views");
            Application.logMessageReceived-=CheckCourseLog;
            Application.Quit();
        }
    }
}
