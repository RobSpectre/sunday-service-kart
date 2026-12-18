using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // A separate, offline view of the exported course. No grid, physics
        // step, record, rocket draw or change to any player's selected setup.
        GameObject tourRoot;
        Camera tourCamera;
        KartSky tourSky;
        CourseScenery tourScenery;
        SimRace tourMap;
        int tourStop;
        float tourSince;
        bool tourAuto;

        static bool TourPressed()
        {
            if(Keyboard.current?.tKey.wasPressedThisFrame==true)return true;
            foreach(var pad in Gamepad.all)if(pad.leftShoulder.wasPressedThisFrame)return true;
            return false;
        }

        void TourTile(float dx)
        {
            var tile=new Rect(dx+4,674,164,110);
            Box(tile,room==null?Teal:Tile,10);
            Color color=room==null?Ink:Foam;
            Text(room==null?"City tour":"Cosmo Cup",new Rect(dx+9,685,154,47),31,color);
            Text(room==null?"T   /   LB":"4 RACES",new Rect(dx+9,732,154,34),21,color,block);
            if(room==null)Hit(86,tile);
        }

        void CloseTour()
        {
            tourSky?.Dispose();tourSky=null;
            tourScenery?.Dispose();tourScenery=null;
            if(tourRoot){tourRoot.SetActive(false);Destroy(tourRoot);}
            tourRoot=null;tourCamera=null;tourMap=null;
            if(backdrop)backdrop.enabled=true;
        }

        void OpenTour(int id)
        {
            CloseTour();
            try
            {
                var track=ReadCourse(id);
                if(track.Landmarks==null||track.Landmarks.Length==0)
                    throw new InvalidOperationException("Missing city tour.");
                tourMap=new SimRace(track,new[]{0},23,true);
                tourRoot=new GameObject("Cosmo Cup • City tour");
                var city=KartArt.Course(id);
                city.transform.SetParent(tourRoot.transform,false);
                var info=roster.Courses[id];
                tourSky=new KartSky(tourRoot.transform,id,info.Sky,info.Zenith,info.Sun,info.Night);
                tourScenery=new CourseScenery(tourRoot.transform,tourMap,city.transform);
                tourCamera=new GameObject("Landmark camera").AddComponent<Camera>();
                tourCamera.transform.SetParent(tourRoot.transform,false);
                tourCamera.farClipPlane=390;
                tourCamera.clearFlags=CameraClearFlags.Skybox;
                backdrop.enabled=false;
                Go(Page.Tour);
                tourAuto=false;tourStop=0;tourSince=Time.unscaledTime;
                PositionTour();
            }
            catch(Exception ex)
            {
                CloseTour();
                Debug.LogException(ex);
                Go(Page.Courses);
            }
        }

        void TourInput()
        {
            int click=pendingChoice;pendingChoice=-1;
            if(holdFrames>0)holdFrames--;
            else
            {
                if(input.Back||TourPressed()||click==1)
                {
                    CloseTour();Go(Page.Courses);sound.Tone(1);return;
                }
                int delta=click==2?-1:click==3?1:input.X;
                int change=click==4?1:input.Y;
                if(change!=0)
                {
                    int city=15+Mod(tourMap.Track.Id-15+change,4);
                    sound.Tone(1);OpenTour(city);return;
                }
                if(input.Accept||click==5){tourAuto=!tourAuto;tourSince=Time.unscaledTime;sound.Tone(1);}
                if(delta!=0 || (tourAuto && Time.unscaledTime-tourSince>=6))
                {
                    if(delta!=0){tourAuto=false;sound.Tone(1);}
                    tourStop=Mod(tourStop+(delta==0?1:delta),tourMap.Track.Landmarks.Length);
                    tourSince=Time.unscaledTime;
                }
            }
            PositionTour();
        }

        void PositionTour()
        {
            var mark=tourMap.Track.Landmarks[tourStop];
            var p=tourMap.Sample(mark.D);
            Vector3 origin=new Vector3(p.X,p.Y,p.Z);
            Vector3 road=new Vector3(p.DX,0,p.DZ);
            Vector3 side=new Vector3(p.DZ,0,-p.DX)*mark.Side;
            float age=Time.unscaledTime-tourSince;
            float drift=Mathf.Sin(age*.34f-.94f);
            // Distances are measured from the road centre at the landmark.
            // Keep the camera on the track side of the neighbouring buildings.
            float offset=38, height=15, back=49, lift=19, across=-6, fov=57;
            switch(mark.Name)
            {
                case "Tower Bridge":
                    offset=0;back=147;lift=30;height=13;across=-48;break;
                case "Charles Bridge":
                    offset=0;back=93;lift=12;height=7;across=-7;break;
                case "Palace Bridge": case "Trinity Bridge": case "Čech Bridge": case "Westminster Bridge":
                    offset=0;back=82;lift=21;height=4;across=-34;break;
                case "Old Town Bridge Tower": case "Powder Gate":
                    offset=0;back=85;lift=17;height=23;break;
                case "Civic Center":
                    offset=0;back=92;lift=14;height=14;break;
                case "Gangxia North": case "Futian skyline": case "Civic promenade":
                    offset=0;back=48;lift=7;height=9;break;
                case "London Eye":
                    offset=34;back=89;lift=48;height=40;across=-39;break;
                case "St Paul’s Cathedral": case "Astronomical Clock":
                case "St Isaac’s Cathedral": case "Savior on Spilled Blood": case "St. Petersburg Mosque":
                case "St Nicholas Church": case "Westminster Abbey": case "Kazan Cathedral":
                    back=62;lift=30;height=26;across=-12;break;
                case "Prague Castle": case "Church of Our Lady before Týn":
                    offset=45;back=71;lift=31;height=31;across=-10;break;
                case "Tate Modern": case "Peter and Paul Fortress": case "Admiralty":
                case "Big Ben": case "Petřín Tower":
                    offset=40;back=82;lift=34;height=36;across=-14;fov=62;break;
                case "The Gherkin":
                    offset=46;back=98;lift=57;height=39;break;
                case "The Shard": case "Ping An Finance Center":
                    offset=47;back=132;lift=83;height=71;across=-22;fov=68;break;
                case "Prague Metronome":
                    offset=30;back=45;lift=15;height=19;break;
                case "Trafalgar Square":
                    offset=36;back=48;lift=17;height=14;break;
                case "Borough Market": case "Golden Lane": case "Summer Garden":
                case "Kite Square": case "Old-New Synagogue":
                case "Lianhuashan Park":
                    offset=32;back=38;lift=16;height=8;break;
            }
            var view=tourCamera.transform;
            view.position=origin-road*(back+6*drift)+side*across+Vector3.up*(lift+2*drift);
            view.LookAt(origin+side*offset+Vector3.up*height);
            tourCamera.fieldOfView=tourCamera.aspect<1.3f?Mathf.Max(fov,69):fov;
            tourScenery.Draw(tourMap.Karts,Age);
        }

        void TourOverlay()
        {
            var track=tourMap.Track;
            float x=left+48;
            var ink=Paint(0x061a36,231);
            void Button(int code,string text,float dx,float y,float w)
            {
                var r=new Rect(dx,y,w,57);
                Box(r,ink,13);Text(text,r,25,Foam,block);Hit(code,r);
            }
            Box(new Rect(x,43,251,57),Sun,13);
            Text("COSMO CUP",new Rect(x,43,251,57),30,Ink,block);
            Button(1,"BACK",x+1168,43,136);
            Box(new Rect(x,692,1304,154),ink,21);
            Text(roster.Courses[track.Id].Name.ToUpperInvariant()+"     /     "+(tourStop+1).ToString("00")+" OF "+track.Landmarks.Length,
                new Rect(x+30,704,720,41),23,Teal,block,TextAnchor.MiddleLeft);
            Text(track.Landmarks[tourStop].Name,new Rect(x+27,744,804,77),48,Foam,display,TextAnchor.MiddleLeft);
            Button(2,"<",x+868,712,75);
            Button(5,tourAuto?"PAUSE":"PLAY",x+950,712,240);
            Button(3,">",x+1197,712,75);
            var city=new Rect(x+868,771,404,58);
            Text("UP / DOWN    Change city",city,27,Sun,body);
            Hit(4,city);
        }
    }
}
