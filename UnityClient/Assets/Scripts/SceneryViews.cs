using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // --test-scenery <dir> [0,4,12] parks the chase camera at evenly
        // spaced stations around each empty course and saves what it sees.
        IEnumerator TestSceneryViews(string directory,string picks)
        {
            const int stops=6;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            backdrop.enabled=false;
            enabled=false;
            yield return null;
            var courses=new int[SimRace.CourseCount];
            for(int i=0;i<courses.Length;i++)courses[i]=i;
            if(!string.IsNullOrEmpty(picks) && !picks.StartsWith("-",StringComparison.Ordinal))
                courses=Array.ConvertAll(picks.Split(','),int.Parse);
            var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            var triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            foreach(int id in courses)
            {
                var map=new SimRace(ReadCourse(id),new[]{0},23,true);
                var stage=new GameObject("Scenery views");
                var city=KartArt.Course(id);
                city.transform.SetParent(stage.transform,false);
                var info=roster.Courses[id];
                var light=new KartSky(stage.transform,id,info.Sky,info.Zenith,info.Sun,info.Night);
                int open=Blocked(map);
                var watch=Stopwatch.StartNew();
                var trackside=new CourseScenery(stage.transform,map,city.transform);
                long built=watch.ElapsedMilliseconds,corners=0;
                foreach(var filter in stage.transform.Find("Beyond the circuit").GetComponentsInChildren<MeshFilter>())
                    corners+=filter.sharedMesh.vertexCount;
                var eye=new GameObject("Driver's eye").AddComponent<Camera>();
                eye.transform.SetParent(stage.transform,false);
                eye.farClipPlane=light.SetDistance(id,RaceGraphics.Tier);
                eye.clearFlags=CameraClearFlags.Skybox;
                eye.fieldOfView=72;
                long mostDraws=0,mostTriangles=0;
                for(int stop=0;stop<stops;stop++)
                {
                    var p=map.Sample((stop+.4f)*map.Length/stops);
                    var spot=new Vector3(p.X,p.Y,p.Z);
                    var ahead=Quaternion.Euler(0,p.Yaw*Mathf.Rad2Deg,0)*Vector3.forward;
                    eye.transform.position=spot-ahead*8.4f+Vector3.up*(5-p.Grade*8.4f);
                    eye.transform.LookAt(spot+ahead*6+Vector3.up*(.92f+p.Grade*6));
                    var driver=map.Karts[0];
                    driver.X=p.X;driver.Y=p.Y;driver.Z=p.Z;
                    trackside.Draw(new[]{driver},stop*1.7f);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,$"{id:00}-{stop}");
                    yield return null;
                    mostDraws=Math.Max(mostDraws,draws.LastValue);
                    mostTriangles=Math.Max(mostTriangles,triangles.LastValue);
                }
                Debug.Log($"SCENERY {id} {info.Name}: {built} ms for {corners/1000} k vertices, up to {mostDraws} draws and {mostTriangles/1000} k triangles, {map.SolidCount} solids {Footprints(map):x8}, {Blocked(map)-open} on the route");
                stage.SetActive(false);
                light.Dispose();trackside.Dispose();
                Destroy(stage);
                yield return null;
            }
            draws.Dispose();triangles.Dispose();
            Application.Quit(0);
        }

        // Road, shortcut and gun stand positions that scenery has closed.
        static int Blocked(SimRace map)
        {
            int hits=0;
            for(float d=0;d<map.Length;d+=1.5f)for(float lane=-15;lane<=15;lane+=1.5f)
            {
                var p=map.Sample(d,lane);
                if(map.SolidAt(p.X,p.Y+.3f,p.Z,.2f))hits++;
            }
            foreach(var cut in map.Track.Cuts)foreach(var p in cut.Path)
                if(map.SolidAt(p.X,p.Y+.3f,p.Z,7))hits++;
            foreach(var stand in map.GunPickups)if(map.SolidAt(stand.At.X,stand.At.Y,stand.At.Z,1.4f))hits++;
            return hits;
        }
        // Every graphics tier must print the same value for a course, or two
        // machines in one race would collide with different scenery.
        static uint Footprints(SimRace map)
        {
            uint hash=2166136261;
            for(float d=0;d<map.Length;d+=1.5f)for(float lane=-64;lane<=64;lane+=1.6f)
            {
                var p=map.Sample(d,lane);
                float y=map.Track.Ground(p.X,p.Z);
                for(int j=0;j<3;j++)hash=(hash^(map.SolidAt(p.X,y+j*3,p.Z,.1f)?1u:0u))*16777619;
            }
            return hash;
        }
    }
}
