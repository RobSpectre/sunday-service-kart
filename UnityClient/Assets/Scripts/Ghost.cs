using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    // Time trial recording is presentation-only. It never enters the race grid.
    sealed class Ghost
    {
        [Serializable] public struct Pose { public float Time;public Vector3 Position;public Quaternion Rotation; }
        [Serializable] sealed class Recording { public int Driver,Vehicle,Setup;public Pose[] Frames; }
        readonly string path;
        readonly int driver,vehicle,setup;
        readonly Recording best;
        readonly List<Pose> frames=new List<Pose>();
        Transform model;
        public Ghost(int course,int driverId,int vehicleId,int setupCode,int cc)
        {
            driver=driverId;vehicle=vehicleId;setup=setupCode;path=Path.Combine(Application.persistentDataPath,"ghost-"+ServiceKart.CourseRevision+cc+"-"+course+".json");
            try
            {
                if(File.Exists(path))
                {
                    var record=JsonUtility.FromJson<Recording>(File.ReadAllText(path));
                    if(record?.Frames!=null&&record.Frames.Length>=2&&record.Driver>=0&&record.Driver<6&&record.Vehicle>=0&&record.Vehicle<SimRace.VehicleCount)best=record;
                }
            }
            catch(Exception e){Debug.LogWarning("Ghost unavailable: "+e.Message);}
        }
        public void Attach(Transform parent)
        {
            if(best==null)return;
            model=KartArt.Vehicle(best.Driver,best.Vehicle).transform;model.SetParent(parent,false);
            model.GetComponent<KartArtInstance>().Fit(best.Vehicle,new SimSetup(best.Setup));
            var material=Resources.Load<Material>("Ghost");
            if(!material)
            {
                material=new Material(Resources.Load<Shader>("GhostTint"));
                owned=material;
            }
            foreach(var m in model.GetComponentsInChildren<MeshRenderer>())m.sharedMaterial=material;
            model.gameObject.SetActive(false);
        }
        Material owned;
        public void Sample(SimRace sim)
        {
            if(sim.Time<0||(sim.Tick%4!=0&&!sim.Complete)||frames.Count>=18000)return;
            var k=sim.Karts[0];
            frames.Add(new Pose{Time=sim.Complete?k.Finished:sim.Time,Position=new Vector3(k.X,k.Y,k.Z),Rotation=RaceWorld.BodyPose(k)});
        }
        public void Draw(float time)
        {
            if(!model)return;
            float frame=time*15;
            int i=Mathf.FloorToInt(frame);
            bool visible=i>=0&&i<best.Frames.Length-1;
            model.gameObject.SetActive(visible);
            if(!visible)return;
            var a=best.Frames[i];var b=best.Frames[i+1];
            float u=b.Time>a.Time?Mathf.InverseLerp(a.Time,b.Time,time):frame-i;
            model.SetPositionAndRotation(Vector3.Lerp(a.Position,b.Position,u),Quaternion.Slerp(a.Rotation,b.Rotation,u));
        }
        public void Save()
        {
            try { File.WriteAllText(path,JsonUtility.ToJson(new Recording{Driver=driver,Vehicle=vehicle,Setup=setup,Frames=frames.ToArray()})); }
            catch(Exception e){ Debug.LogWarning("Ghost save failed: "+e.Message); }
        }
        public void Dispose(){ if(owned)UnityEngine.Object.Destroy(owned); }
    }
}
