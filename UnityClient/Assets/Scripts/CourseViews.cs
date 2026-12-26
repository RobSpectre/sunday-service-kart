using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    // Opt-in artwork check: --test-course-views <directory> <course> [d,d,...]
    // drives one assisted lap and saves the player's view at each distance.
    // Records and menu choices stay untouched.
    public sealed partial class ServiceKart
    {
        bool BeginCourseViews(string[] args)
        {
            int at=Array.IndexOf(args,"--test-course-views");
            if(at<0 || at+2>=args.Length)return false;
            float[] stops=at+3<args.Length && !args[at+3].StartsWith("-",StringComparison.Ordinal)
                ? Array.ConvertAll(args[at+3].Split(','),s=>float.Parse(s,CultureInfo.InvariantCulture)) : null;
            StartCoroutine(TestCourseViews(args[at+1],int.Parse(args[at+2],CultureInfo.InvariantCulture),stops));
            return true;
        }

        IEnumerator TestCourseViews(string directory,int id,float[] stops)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            partyEnabled=true;
            yield return null;
            count=1;course=id;packet=new int[1];
            input.Devices[0]=0;input.ActiveDevice[0]=Controls.Wasd;
            // The picker first, with this course selected.
            Go(Page.Courses);
            for(int i=0;i<4;i++)yield return new WaitForEndOfFrame();
            SavePlayerView(directory,id+"-menu");
            var track=ReadCourse(id);
            sim=new SimRace(track,new[]{6},23,vehicles:new[]{starterKarts[6]},engineCC:50,
                partyLayout:SimRace.DefaultPartyLayout);
            locals=new[]{sim.Karts[0]};
            race=new RaceWorld();
            race.Open(sim,locals,roster,input,sound,new[]{0,1,2,3});
            MapBuild(track);
            backdrop.enabled=false;
            Go(Page.Race);
            race.Render(0);
            if(stops==null)
            {
                stops=new float[24];
                for(int i=0;i<stops.Length;i++)stops[i]=i==0?-10:i*track.Length/stops.Length;
            }
            foreach(float stop in stops)
            {
                while(locals[0].Distance<stop)
                {
                    if(sim.Time>240)throw new InvalidOperationException("Stuck at "+locals[0].Distance);
                    packet[0]=1;
                    Step(packet);
                }
                race.Render(0);
                yield return null;
                race.Render(.14f);
                yield return new WaitForEndOfFrame();
                SavePlayerView(directory,id+"-"+Mathf.RoundToInt(stop).ToString("0000"));
            }
            Debug.Log("PASS course views "+id);
            Application.Quit(0);
        }
    }
}
