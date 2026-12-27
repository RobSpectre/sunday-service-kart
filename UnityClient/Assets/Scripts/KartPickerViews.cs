using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SundayServiceKart
{
    // Opt-in artwork check: --test-kart-picker <directory> saves the kart page
    // with its rating bars for one to four players, and the engine page.
    // Records and menu choices stay untouched.
    public sealed partial class ServiceKart
    {
        bool BeginKartViews(string[] args)
        {
            int at=Array.IndexOf(args,"--test-kart-picker");
            if(at<0 || at+1>=args.Length)return false;
            StartCoroutine(TestKartPicker(args[at+1]));
            return true;
        }

        IEnumerator TestKartPicker(string directory)
        {
            testingPartyViews=true;
            Application.logMessageReceived+=CheckCourseLog;
            Directory.CreateDirectory(directory);
            AudioListener.volume=0;
            yield return null;
            // The combine, the fastest, the best in bends and the rocket first.
            int[] show={0,2,3,4,19,12,8,17,22,1};
            for(count=1;count<=4;count++)
            {
                for(int first=0;first<(count==1?show.Length:2);first++)
                {
                    Array.Clear(stages,0,stages.Length);
                    for(int i=0;i<count;i++)
                    {
                        input.Devices[i]=i+1;
                        picks[i]=(first*4+i)%SimRace.DriverCount;
                        selectedKarts[i]=show[(first*4+i)%show.Length];
                        stages[i]=1;
                    }
                    Go(Page.Karts);
                    for(int i=0;i<12;i++)yield return new WaitForEndOfFrame();
                    SavePlayerView(directory,count+"-players-"+first);
                }
                Go(Page.Engine);
                for(int i=0;i<6;i++)yield return new WaitForEndOfFrame();
                SavePlayerView(directory,count+"-players-engine");
            }
            Debug.Log("PASS kart picker");
            Application.Quit(0);
        }
    }
}
