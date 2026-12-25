using System;
using System.Globalization;
using UnityEngine;

namespace SundayServiceKart
{
    // Compare quarter-lap checkpoints with one complete personal best.
    // Store only times, tied to the same course, engine and block layout.
    sealed class LapPace
    {
        readonly string key;
        readonly float best;
        readonly float[] previous=new float[3], marks=new float[3];
        readonly bool comparable;
        int next;
        float until;
        string cue;
        public bool Ahead {get;private set;}
        public string Cue(float time)=>time<until ? cue : null;
        public static float Read(string key)
        {
            float t=PlayerPrefs.GetFloat(key,0);
            return t>0 && t<36000 ? t : 0;
        }
        public LapPace(string key)
        {
            this.key=key;
            best=Read(key);
            if(best==0 || Read(key+"-pace")!=best)return;
            for(int i=0;i<3;i++)
            {
                float t=previous[i]=Read(key+"-pace"+i);
                if(t<=0 || t>=best || i>0 && t<=previous[i-1])return;
            }
            comparable=true;
        }
        static string Gap(float seconds)=>Math.Abs(seconds).ToString("0.00",CultureInfo.InvariantCulture)+"s";
        public void Check(float distance,float length,float time)
        {
            if(next>=3 || distance<length*(next+1)*.25f || time<=0)return;
            int mark=next++;
            marks[mark]=time;
            if(!comparable)return;
            float delta=time-previous[mark];
            Ahead=delta<=0;
            cue=Math.Abs(delta)<.005f ? "On pace!" : Gap(delta)+(Ahead?" ahead!":" to best");
            until=time+3;
        }
        public string Finish(float time)
        {
            if(!(time>0 && time<36000))return "";
            if(best>0 && time>=best)return time-best<.005f?"On pace!":Gap(time-best)+" to best";
            PlayerPrefs.SetFloat(key,time);
            for(int i=0;i<3;i++)PlayerPrefs.SetFloat(key+"-pace"+i,marks[i]);
            PlayerPrefs.SetFloat(key+"-pace",time);
            PlayerPrefs.Save();
            return best==0?"NEW RECORD!":Gap(best-time)+" faster!";
        }
    }
}
