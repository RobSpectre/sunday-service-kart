using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Every move on foot in the real player. Each strip shows one move
        // from the side, a few ticks apart. Pass a folder for the pictures.
        IEnumerator TestFootwork(string directory)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            const int cell=360,cells=8;
            var target=new RenderTexture(cell,cell,24){antiAliasing=4};
            var lens=new GameObject("Footwork camera").AddComponent<Camera>();
            lens.enabled=false;
            const int leap=1<<5,hold=SimRace.FootJumpBit,roll=SimRace.DodgeInput,slide=SimRace.SlideInput;

            void Open(int id,int seats,int driver,int seed=23)
            {
                count=seats;course=id;
                packet=new int[seats];
                int[] drivers=new int[seats],karts=new int[seats];
                for(int i=0;i<seats;i++)
                {
                    drivers[i]=(driver+i)%SimRace.DriverCount;
                    karts[i]=starterKarts[drivers[i]];
                    input.Devices[i]=0;
                    input.ActiveDevice[i]=i==0?Controls.Wasd:i==1?Controls.Arrows:10000+i;
                }
                var track=ReadCourse(id);
                sim=new SimRace(track,drivers,seed,vehicles:karts,partyLayout:SimRace.DefaultPartyLayout);
                locals=new SimKart[seats];
                Array.Copy(sim.Karts,locals,seats);
                race=new RaceWorld();
                race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
                MapBuild(track);
                backdrop.enabled=false;
                Go(Page.Race);
            }
            void Hold(int mask,int ticks)
            {
                for(int n=0;n<ticks;n++)
                {
                    for(int i=0;i<packet.Length;i++)packet[i]=mask;
                    Step(packet);
                    race.Render(SimRace.Dt);
                }
            }
            // Out of the kart on a quiet straight, with the field long gone.
            void HopOut(float at)
            {
                Hold(2,190);
                while(locals[0].Distance<at)Hold(1,1);
                // Nobody can climb out of a kart that is still turning over.
                for(bool busy=true;busy;)
                {
                    busy=false;
                    for(int i=0;i<packet.Length;i++)
                    {
                        bool moving=locals[i].Crashing || locals[i].Speed>1;
                        busy|=moving;
                        packet[i]=moving?2:3;
                    }
                    Step(packet);
                    race.Render(SimRace.Dt);
                }
                Hold(SimRace.BoardBit,1);
                Hold(0,15);
            }
            void Snap(Texture2D sheet,int index,SimKart k,float yaw,float back,float eyes=1.5f)
            {
                var at=race.MeterPosition(k)-Vector3.up*(1.96f+2.7f*k.Driver.Height);
                var turn=Quaternion.Euler(0,k.Heading*Mathf.Rad2Deg+yaw,0);
                var eye=new Vector3(at.x,k.Y-k.Height+eyes,at.z);
                lens.transform.position=eye+turn*Vector3.forward*back+Vector3.up*.6f;
                lens.transform.LookAt(eye);
                lens.CopyFrom(race.View(0));
                lens.rect=new Rect(0,0,1,1);
                lens.fieldOfView=42;
                lens.targetTexture=target;
                lens.transform.position=eye+turn*Vector3.forward*back+Vector3.up*.6f;
                lens.transform.LookAt(eye);
                lens.Render();
                RenderTexture.active=target;
                sheet.ReadPixels(new Rect(0,0,cell,cell),index%4*cell,(cells/4-1-index/4)*cell,false);
                RenderTexture.active=null;
            }
            // Press the move, then a picture every few ticks.
            IEnumerator Strip(string name,int held,int press,int gap,float yaw=90,float back=6.4f,int lead=40,int then=0)
            {
                var k=locals[0];
                Hold(0,70);
                Hold(held&~hold,lead);
                var sheet=new Texture2D(4*cell,cells/4*cell,TextureFormat.RGB24,false);
                for(int i=0;i<cells;i++)
                {
                    Hold(held|(i==0?press:i==3?then:0),1);
                    if(i>0)Hold(held,gap-1);
                    Snap(sheet,i,k,yaw,back,(press&leap)!=0||name=="slide-jump"?2.6f:1.5f);
                    if(i%3==0)yield return null;
                }
                sheet.Apply(false);
                File.WriteAllBytes(Path.Combine(directory,name+".png"),sheet.EncodeToPNG());
                Destroy(sheet);
                Debug.Log($"FOOTWORK {name} at {k.Distance:F1}, {k.GroundSpeed:F1} m/s");
            }
            IEnumerator Capture(string name)
            {
                race.Render(0);
                yield return null;
                race.Render(.01f);
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,name);
            }

            // A different build and a different jump for each driver.
            foreach(int driver in new[]{3,7,2})
            {
                Open(2,1,driver);
                HopOut(120);
                string who="driver"+driver+"-";
                yield return Strip(who+"run",1,0,4,75,6.4f,8);
                yield return Strip(who+"leap",1|hold,leap,6,80,9.4f);
                yield return Strip(who+"roll",1,roll,4);
                yield return Strip(who+"slide",1,slide,5);
                if(driver==3)
                {
                    yield return Strip("hop",1,leap,3);
                    yield return Strip("strafe",8,0,4,20,6.4f,20);
                    yield return Strip("backpedal",2,0,4,75,6.4f,20);
                    yield return Strip("roll-left",4,roll,4,20,7);
                    yield return Strip("slide-jump",1|hold,slide,4,90,10,40,leap);
                    locals[0].Gun=SimRace.Rifle;
                    Hold(0,5);
                    yield return Strip("armed-run",1,0,4,75,6.4f,30);
                    yield return Strip("armed-roll",1,roll,4,75);
                    yield return Strip("armed-slide",1,slide,5,75);
                    yield return Strip("armed-leap",8|hold,leap,6,40,9.5f);
                }
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }

            // What the player sees, with the meters part of the way round.
            Open(2,1,6);
            HopOut(330);
            yield return Capture("view-standing");
            Hold(1,45);
            yield return Capture("view-running");
            Hold(1|slide,1);Hold(1,14);
            yield return Capture("view-slide");
            Hold(1,40);
            Hold(1|leap|hold,1);Hold(1|hold,24);
            yield return Capture("view-leap");
            Hold(1,50);
            Hold(1|roll,1);Hold(1,11);
            yield return Capture("view-roll");
            Hold(1,30);
            locals[0].Gun=SimRace.Rifle;
            locals[0].Item=1;
            input.ActiveDevice[0]=10000;
            Hold(1,20);
            yield return Capture("view-armed-pad");
            input.ActiveDevice[0]=Controls.Wasd;

            DisposeWorld();
            Go(Page.Title);
            yield return null;

            // Over a friend's parked kart, then feet first into it.
            foreach(bool jump in new[]{true,false})
            {
                Open(2,2,3);
                HopOut(120);
                var rider=locals[0];
                var parked=locals[1].ParkedPose;
                // Along the road. The friend may have been hit and stand askew.
                float ahead=locals[1].RoadYaw;
                var facing=Quaternion.Euler(0,ahead*Mathf.Rad2Deg,0)*Vector3.forward;
                packet[1]=0;
                rider.X=parked.X-facing.x*15;rider.Z=parked.Z-facing.z*15;
                rider.Heading=rider.Motion=ahead;
                float Gap()=>Mathf.Sqrt((parked.X-rider.X)*(parked.X-rider.X)+(parked.Z-rider.Z)*(parked.Z-rider.Z));
                void Move(int mask){packet[0]=mask;packet[1]=0;Step(packet);race.Render(SimRace.Dt);}
                for(int i=0;Gap()>(jump?5.8f:7);i++)
                {
                    if(i==300)throw new InvalidOperationException($"Never reached the kart: on foot {rider.Running}, {Gap():F1} m away, parked {locals[1].Running}");
                    Move(1);
                }
                var strip=new Texture2D(4*cell,cells/4*cell,TextureFormat.RGB24,false);
                for(int i=0;i<cells;i++)
                {
                    for(int n=0;n<(jump?6:4);n++)Move(1|(jump?hold:0)|(i+n==0?(jump?leap:slide):0));
                    Snap(strip,i,rider,90,10,jump?2.4f:1.5f);
                    if(i%3==0)yield return null;
                }
                strip.Apply(false);
                File.WriteAllBytes(Path.Combine(directory,(jump?"over-a-kart":"slide-into-a-kart")+".png"),strip.EncodeToPNG());
                Destroy(strip);
                if(rider.Running!=jump)throw new InvalidOperationException(jump?"Landed in the kart":"Slid past the kart");
                if(!jump)yield return Capture("view-boarded");
                DisposeWorld();
                Go(Page.Title);
                yield return null;
            }

            // Four at once on four kinds of control.
            Open(3,4,6);
            HopOut(140);
            Hold(1,40);
            packet[0]=1|slide;packet[1]=1|roll;packet[2]=1|leap|hold;packet[3]=1;
            Step(packet);race.Render(SimRace.Dt);
            Hold(1|hold,9);
            yield return Capture("split-four");
            DisposeWorld();
            Go(Page.Title);
            yield return null;
            Open(3,2,8);
            HopOut(70);
            Hold(1,40);
            packet[0]=1|roll;packet[1]=1|slide;
            Step(packet);race.Render(SimRace.Dt);
            Hold(1,9);
            yield return Capture("split-two");
            DisposeWorld();
            Go(Page.Title);
            yield return null;
            for(int layout=0;layout<3;layout+=2)
            {
                input.Layout=layout;
                ToggleHelp();
                yield return null;
                yield return null;
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,"controls-"+layout);
                ToggleHelp();
            }
            Destroy(target);
            Debug.Log("PASS footwork");
            Application.Quit(0);
        }
    }
}
