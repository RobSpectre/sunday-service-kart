using System;
using System.Collections;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // --test-aircraft-art <dir> photographs both aircraft on their spots,
        // in the air with a driver aboard, painted, and from far away.
        IEnumerator TestAircraftArt(string directory)
        {
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            backdrop.enabled=false;
            enabled=false;
            yield return null;
            var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            var triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            for(int kind=0;kind<2;kind++)
            {
                string name=kind==0?"biplane":"gyrocopter";
                int id=kind==0?1:6, place=kind==0?0:9;
                var map=new SimRace(ReadCourse(place),new[]{0},23,true);
                var stage=new GameObject("Aircraft views");
                var city=KartArt.Course(place);
                city.transform.SetParent(stage.transform,false);
                var info=roster.Courses[place];
                var light=new KartSky(stage.transform,place,info.Sky,info.Zenith,info.Sun,info.Night);
                var eye=new GameObject("Driver's eye").AddComponent<Camera>();
                eye.transform.SetParent(stage.transform,false);
                eye.farClipPlane=light.SetDistance(place,RaceGraphics.Tier);
                eye.clearFlags=CameraClearFlags.Skybox;
                eye.fieldOfView=60;
                // The strip lies on the grass where the least stands in the way
                // of the camera. The pad is on the road.
                float lap=.12f, aside=0, room=0;
                if(place==0)
                    for(int i=0;i<80;i++)
                        foreach(float side in new[]{-26f,26f})
                        {
                            var q=map.Sample(map.Length*i/80);
                            float x=q.X+side*Mathf.Cos(q.Yaw), z=q.Z-side*Mathf.Sin(q.Yaw), y=map.Track.Ground(x,z), free=4;
                            while(free<24 && !map.SolidAt(x,y,z,free)) free+=2;
                            if(free<=room) continue;
                            room=free;lap=i/80f;aside=side;
                        }
                var p=map.Sample(map.Length*lap);
                var turn=Quaternion.Euler(0,p.Yaw*Mathf.Rad2Deg,0);
                var spot=new Vector3(p.X,p.Y+.02f,p.Z);
                var paint=new Color[SimRace.DriverCount];
                for(int i=0;i<paint.Length;i++)
                {
                    int hex=roster.Drivers[i].Color;
                    paint[i]=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
                }

                // In the lie of the land.
                spot+=turn*new Vector3(aside,0,0);
                float Land(float x,float z)
                {
                    var q=spot+turn*new Vector3(x,0,z);
                    return map.Track.Ground(q.x,q.z)-.16f;
                }
                float level=place==0?Land(0,0):spot.y;
                spot.y=level;
                var field=new AirfieldArt(stage.transform,kind,RaceGraphics.Fast,place==0?(x,z)=>Land(x,z)-level:(Func<float,float,float>)null);
                field.Root.SetPositionAndRotation(spot,turn);
                var plane=new AircraftArt(stage.transform,kind,RaceGraphics.Fast);
                var runner=KartArt.BuildRunner(id,RaceGraphics.Fast).GetComponent<KartArtInstance>();
                var scarf=new ScarfArt(plane.Scarf);
                var chute=new ParachuteArt(stage.transform,RaceGraphics.Fast);
                chute.Paint(paint[id]);scarf.Paint(paint[id]);
                runner.gameObject.SetActive(false);
                void Stand(float height,float pitch,float bank)
                {
                    plane.Root.SetPositionAndRotation(spot+Vector3.up*height,turn*Quaternion.Euler(pitch,0,bank));
                }
                IEnumerator Shot(string label,Vector3 from,Vector3 at)
                {
                    eye.transform.position=spot+turn*from;
                    eye.transform.LookAt(spot+turn*at);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,name+"-"+label);
                    yield return null;
                    Debug.Log($"AIRCRAFT {name} {label}: {draws.LastValue} draws, {triangles.LastValue/1000} k triangles");
                }
                field.Pose(1.2f);
                plane.Pose(.6f,.4f,0,0,0,0,0,0,true);
                Stand(.12f+AircraftArt.Park[kind].y,AircraftArt.Park[kind].x,0);
                yield return Shot("parked-front",new Vector3(9,5,13),new Vector3(0,1.6f,0));
                yield return Shot("parked-back",new Vector3(-9,6,-13),new Vector3(0,1.6f,0));
                yield return Shot("parked-road",new Vector3(-14,3.6f,-34),new Vector3(0,1.6f,0));

                runner.gameObject.SetActive(true);
                plane.Rig.SetRider(runner,null,false,false);
                scarf.Wear(plane.Rig.Torso);
                plane.Paint(paint[id]);
                for(int frame=0;frame<4;frame++)
                {
                    float x=new[]{0,.9f,-.6f,.2f}[frame];
                    scarf.Wave(1.3f+frame*.4f,1);
                    plane.Rig.Pose(x,0,0,1);
                    plane.Pose(frame*1.1f,frame*.7f,0,frame==0?.2f:1,x,frame==2?1:0,.3f*frame,-.25f*frame,frame!=1);
                    Stand(6+frame,frame==2?-14:4,-24*x);
                    var at=new Vector3(0,8+frame,0);
                    yield return Shot("fly-"+frame,new[]{new Vector3(6,9,9),new Vector3(0,12.5f,-11),new Vector3(-8,9,-8),new Vector3(2,5,12)}[frame],at);
                }
                var coat=new PaintCoat();
                for(int i=0;i<3;i++)
                    coat.Hit(new SimStain {Paint=(id+3+i)%SimRace.DriverCount,Dose=.5f,X=new[]{.9f,-.6f,0}[i],Y=.3f,Z=new[]{.2f,-.5f,1}[i],Time=0},0);
                Shader.SetGlobalFloat("_CoatTime",1.2f);
                plane.Rig.PaintAircraft(coat,paint);
                Stand(6,0,0);
                yield return Shot("painted",new Vector3(7,10,8),new Vector3(0,8,0));
                plane.Rig.ShowCoat(false);
                foreach(float far in new[]{45f,75f,150f})
                {
                    plane.Show(far);field.Show(far);
                    yield return Shot("from-"+far,new Vector3(far*.35f,far*.2f+3,-far*.92f),new Vector3(0,7,0));
                }
                city.SetActive(false);
                yield return Shot("alone",new Vector3(50,33,-140),new Vector3(0,7,0));
                runner.gameObject.SetActive(false);
                yield return Shot("empty",new Vector3(50,33,-140),new Vector3(0,7,0));
                field.Root.gameObject.SetActive(false);plane.Root.gameObject.SetActive(false);
                runner.transform.SetParent(stage.transform,false);
                runner.gameObject.SetActive(true);
                yield return Shot("nothing",new Vector3(50,33,-140),new Vector3(0,7,0));
                city.SetActive(true);

                // The torso leaves the seat with the runner's own rig.
                plane.Rig.SetRider(runner,stage.transform,true,false);
                runner.transform.SetPositionAndRotation(spot+Vector3.up*6,turn);
                runner.HangPose(1.1f);
                chute.Root.SetParent(runner.Torso,false);
                foreach(float open in new[]{.4f,1})
                {
                    chute.Pose(open,.1f,.12f);
                    yield return Shot("parachute-"+open.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture),new Vector3(7,8,-10),new Vector3(0,9,0));
                }
                scarf.Dispose();chute.Dispose();plane.Dispose();field.Dispose();light.Dispose();
                stage.SetActive(false);
                Destroy(stage);
                yield return null;
            }
            draws.Dispose();triangles.Dispose();
            Application.Quit(0);
        }
    }
}
