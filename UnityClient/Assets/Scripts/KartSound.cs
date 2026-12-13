using System;
using UnityEngine;

namespace SundayServiceKart
{
    sealed class KartSound
    {
        readonly AudioSource jukebox, fx, call, motor, skid;
        readonly AudioClip[] notes = new AudioClip[8];
        float nextVoice=-10;
        string playing;
        public float Music = PlayerPrefs.GetFloat("music",.62f);
        public float Effects = PlayerPrefs.GetFloat("effects",.8f);

        public KartSound(GameObject host)
        {
            jukebox=Source(host,true);fx=Source(host,false);call=Source(host,false);
            motor=Source(host,true);skid=Source(host,true);
            motor.clip=Synth(1,44,0);skid.clip=Synth(1,100,1);
            for(int i=0;i<notes.Length;i++)notes[i]=Synth(i==6?.37f:.14f,190+i*95,2+i);
            Apply();
        }
        static AudioClip Synth(float duration,int pitch,int mode)
        {
            const int rate=24000;
            float[] data=new float[(int)(rate*duration)];
            var random=new System.Random(419);
            float filtered=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate,a=t*2*Mathf.PI*pitch,u=t/duration;
                filtered=Mathf.Lerp(filtered,(float)random.NextDouble()*2-1,.23f);
                if(mode==0)data[i]=.38f*Mathf.Sin(a)+.16f*Mathf.Sin(a*2)+.23f*Mathf.Sin(a*3)+filtered*.25f;
                else if(mode==1)data[i]=.28f*filtered+.1f*Mathf.Sin(a*8+10*Mathf.Sin(6.28f*3*t));
                else data[i]=(Mathf.Sin(a*(1+u*.18f))*.43f+.11f*Mathf.Sin(2*a))*Mathf.Min(1,u*22)*(1-u)*(1-u);
            }
            var c=AudioClip.Create("Kart effect",data.Length,1,rate,false);
            c.SetData(data,0);return c;
        }
        static AudioSource Source(GameObject o,bool loop)
        {
            var s=o.AddComponent<AudioSource>();s.loop=loop;s.playOnAwake=false;s.spatialBlend=0;
            return s;
        }
        public void Apply()
        {
            jukebox.volume=Music;fx.volume=Effects;call.volume=Effects;
            PlayerPrefs.SetFloat("music",Music);PlayerPrefs.SetFloat("effects",Effects);
        }
        public void Tone(int n) {fx.PlayOneShot(notes[n]);}
        public void Song(string key)
        {
            if(key==playing && jukebox.isPlaying)return;
            playing=key;jukebox.Stop();
            jukebox.clip=Resources.Load<AudioClip>("Ported/"+key);
            if(jukebox.clip)jukebox.Play();
        }
        public bool Voice(string key,bool force=false)
        {
            if(!force && Time.unscaledTime<nextVoice)return false;
            var clip=Resources.Load<AudioClip>(key);
            if(!clip)return false;
            nextVoice=Time.unscaledTime+(force?2:12);
            call.Stop();call.clip=clip;call.Play();return true;
        }
        public void Engines(SimKart[] local,float time)
        {
            float rev=0, sliding=0;
            foreach(var r in local)
            {
                rev=Mathf.Max(rev,r.Speed/r.TopSpeed);
                if(r.Slide!=0 && r.Air<=0)sliding=Mathf.Max(sliding,.35f+r.Level*.1f);
            }
            if(!motor.isPlaying)motor.Play();
            if(!skid.isPlaying)skid.Play();
            float gear=rev*4;
            motor.pitch=Mathf.Lerp(motor.pitch,.91f+rev*1.63f+.45f*(gear-Mathf.Floor(gear)),Time.unscaledDeltaTime*12);
            motor.volume=Effects*(.08f+.11f*rev);
            skid.volume=Mathf.Lerp(skid.volume,Effects*sliding,Time.unscaledDeltaTime*14);
        }
        public void Pause(bool value)
        {
            foreach(var s in new[]{jukebox,motor,skid,call})
                if(value)s.Pause();else s.UnPause();
        }
        public void Stop()
        {
            motor.Stop();skid.Stop();call.Stop();jukebox.Stop();nextVoice=-10;
        }
    }
}
