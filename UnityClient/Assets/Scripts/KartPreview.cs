using UnityEngine;

namespace SundayServiceKart
{
    // Only active on the kart page. Each local player gets a private camera
    // and model, sharing the same mesh archives used on the race grid.
    sealed class KartPreview : System.IDisposable
    {
        public readonly RenderTexture Image;
        readonly Camera camera;
        readonly int layer;
        readonly Mesh shadow;
        readonly Material paint;
        readonly GameObject pool;
        KartArtInstance rig;
        int driver=-1, vehicle=-1, parts=-1;
        float angle;
        Vector3 centre;

        public KartPreview(int seat,bool full)
        {
            layer=27+seat;
            int w=RaceGraphics.Fast?(full?512:256):(full?768:384);
            Image=new RenderTexture(w,w*3/4,24,RenderTextureFormat.ARGB32) {
                antiAliasing=RaceGraphics.Fast?1:full?4:2, name="Garage P"+(seat+1)
            };
            camera=new GameObject("Turntable P"+(seat+1)).AddComponent<Camera>();
            camera.cullingMask=1<<layer;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.clear;
            camera.orthographic=true;
            camera.allowHDR=false;
            camera.nearClipPlane=.1f;
            camera.farClipPlane=30;
            camera.targetTexture=Image;
            pool=new GameObject("Turntable shadow"){layer=layer};
            shadow=RaceWorld.ContactShadow();
            paint=new Material(Resources.Load<Shader>("RaceGlow"));
            pool.AddComponent<MeshFilter>().sharedMesh=shadow;
            pool.AddComponent<MeshRenderer>().sharedMaterial=paint;
            var key=new GameObject("Softbox").AddComponent<Light>();
            key.type=LightType.Directional;
            key.cullingMask=camera.cullingMask;
            key.intensity=1.48f;
            key.transform.SetParent(camera.transform,false);
            key.transform.localRotation=Quaternion.Euler(24,-31,0);
        }

        public void Show(int id,int model,SimSetup setup,int row)
        {
            // Lead with the painted flanks of the van and Granada. A rear
            // three-quarter view keeps the Delta's hitch clear of the bumper.
            float hero=model==SimRace.Delta88?127:model==SimRace.Granada?69:model==SimRace.FunkWagon?58:43;
            if(driver!=id||vehicle!=model)
            {
                if(rig){rig.gameObject.SetActive(false);Object.Destroy(rig.gameObject);}
                rig=KartArt.Vehicle(id,model,showroom:true).GetComponent<KartArtInstance>();
                driver=id;vehicle=model;parts=-1;
                rig.Pose(-.4f,0,0,0);
                angle=hero;
            }
            if(parts!=setup.Code%27)
            {
                parts=setup.Code%27;
                rig.Fit(model,setup);
                foreach(var child in rig.GetComponentsInChildren<Transform>(true))child.gameObject.layer=layer;
                var bounds=new Bounds(Vector3.zero,Vector3.zero);
                foreach(var panel in rig.GetComponentsInChildren<MeshRenderer>())bounds.Encapsulate(panel.bounds);
                centre=bounds.center;
                float span=Mathf.Sqrt(bounds.size.x*bounds.size.x+bounds.size.z*bounds.size.z);
                camera.orthographicSize=Mathf.Max(.389f*span,.494f*bounds.size.y+.128f*span);
                pool.transform.localScale=new Vector3(bounds.size.x*.46f,1,bounds.size.z*.345f);
            }
            float target=row==1?132:row==2?76:row<0?hero:54;
            angle=Mathf.LerpAngle(angle,target+Mathf.Sin(Time.unscaledTime*.64f)*10,
                1-Mathf.Exp(-Time.unscaledDeltaTime*7));
            var rotation=Quaternion.Euler(row==2?9:17,180+angle,0);
            camera.transform.SetPositionAndRotation(centre-rotation*Vector3.forward*14,rotation);
        }

        public void Dispose()
        {
            if(rig){rig.gameObject.SetActive(false);Object.Destroy(rig.gameObject);}
            if(camera)
            {
                camera.gameObject.SetActive(false);
                camera.targetTexture=null;
                Object.Destroy(camera.gameObject);
            }
            if(pool)Object.Destroy(pool);
            Object.Destroy(shadow);
            Object.Destroy(paint);
            Image.Release();
            Object.Destroy(Image);
        }
    }
}
