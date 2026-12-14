using System;
using UnityEngine;

namespace SundayServiceKart
{
    sealed class KartSound
    {
        readonly AudioSource jukebox, fx, call, motor, skid, gravel, soles, production, drive;
        readonly AudioClip blast, theft, chime, clang, crack;
        float roughness, stride;
        readonly AudioClip[] notes = new AudioClip[8];
        readonly AudioClip[] spring = new AudioClip[4];
        float nextVoice=-10;
        string playing;
        AudioClip encore, main;
        bool paused;
        public float Music = PlayerPrefs.GetFloat("music",.62f);
        public float Effects = PlayerPrefs.GetFloat("effects",.8f);

        public KartSound(GameObject host)
        {
            jukebox=Source(host,true);fx=Source(host,false);call=Source(host,false);
            production=Source(host,false);drive=Source(host,false);
            motor=Source(host,true);skid=Source(host,true);
            gravel=Source(host,true);soles=Source(host,true);
            gravel.clip=SurfaceSound(0);soles.clip=SurfaceSound(1);
            blast=SurfaceSound(2);theft=SurfaceSound(3);chime=SurfaceSound(4);
            clang=SurfaceSound(5);crack=SurfaceSound(6);
            motor.clip=Synth(1,44,0);skid.clip=Synth(1,100,1);
            for(int i=0;i<notes.Length;i++)notes[i]=Synth(i==6?.37f:.14f,190+i*95,2+i);
            for(int i=0;i<spring.Length;i++)spring[i]=SpringNote(i);
            Apply();
        }
        // The surface loops use a band of tyre roar, irregular stone strikes
        // and short misfiring exhaust pulses. Their speed follows actual travel.
        static AudioClip SurfaceSound(int kind)
        {
            const int rate=32000;
            float span=new[]{2f,1f,1.24f,.65f,.78f,.55f,.38f}[kind];
            float[] samples=new float[(int)(span*rate)];
            var dice=new System.Random(315+kind);
            float low=0,mid=0,crunch=0,rattle=0,pulse=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,n=(float)dice.NextDouble()*2-1;
                low+=(n-low)*.051f;mid+=(n-mid)*.32f;
                if(dice.NextDouble()<.0031)crunch=(float)dice.NextDouble();
                crunch*=.992f;
                float sound;
                if(kind==0)
                {
                    if(i%800==0)rattle=dice.NextDouble()<.18?0:.2f+(float)dice.NextDouble()*.8f;
                    pulse+=Mathf.PI*2*(55+4*Mathf.Sin(31*t)+rattle*6)/rate;
                    sound=low*.91f+mid*crunch*.62f+.34f*rattle*Mathf.Sin(pulse)+.11f*rattle*Mathf.Sin(2*pulse);
                }
                else if(kind==1)
                {
                    float beat=t*4,u=beat-Mathf.Floor(beat);
                    sound=Mathf.Exp(-9*u)*(1.3f*low+.44f*mid+.35f*Mathf.Sin(109*u))*(i%(rate/2)<rate/4?1:.78f);
                }
                else if(kind==2)
                {
                    pulse+=Mathf.PI*2*(33+168*Mathf.Exp(-14*t))/rate;
                    sound=Mathf.Exp(-3.7f*t)*(.64f*Mathf.Sin(pulse)+1.53f*low+.73f*mid)+n*.71f*Mathf.Exp(-41*t);
                }
                else if(kind==3)
                {
                    pulse+=Mathf.PI*2*(t<.18f?480:324-191*t)/rate;
                    sound=(.44f*Mathf.Sin(pulse)+.21f*Mathf.Sin(1.5f*pulse))*Mathf.Exp(-2*t);
                }
                else if(kind==5)
                {
                    // An inharmonic metallic ring with a very short impact.
                    sound=.55f*n*Mathf.Exp(-106*t)+.37f*Mathf.Sin(4153*t)*Mathf.Exp(-10*t)
                        +.25f*Mathf.Sin(10463*t)*Mathf.Exp(-15*t)+.2f*Mathf.Sin(17330*t)*Mathf.Exp(-18*t);
                }
                else if(kind==6)
                {
                    // A short split, hollow knock and two lighter bits rattling away.
                    pulse+=Mathf.PI*2*(82+162*Mathf.Exp(-68*t))/rate;
                    float chips=Mathf.Exp(-59*Mathf.Abs(t-.054f))+.58f*Mathf.Exp(-51*Mathf.Abs(t-.145f));
                    sound=(.52f*Mathf.Sin(pulse)+1.33f*low)*Mathf.Exp(-15*t)
                        +n*.64f*Mathf.Exp(-85*t)+chips*(.52f*mid+.15f*Mathf.Sin(3053*t));
                }
                else
                {
                    // A bright plucked chord for the busker's Encore pad.
                    sound=0;
                    for(int j=0;j<4;j++)
                    {
                        float elapsed=t-.045f*j;
                        if(elapsed<0)continue;
                        float a=elapsed*2*Mathf.PI*(j==0?196:j==1?294:j==2?392:494);
                        sound+=(.26f*Mathf.Sin(a)+.09f*Mathf.Sin(2.003f*a))*Mathf.Exp(-6*elapsed);
                    }
                }
                samples[i]=Mathf.Clamp(sound,-.96f,.96f)*Mathf.Min(1,Mathf.Min(t*900,(span-t)*220));
            }
            var clip=AudioClip.Create("Surface "+kind,samples.Length,1,rate,false);
            clip.SetData(samples,0);return clip;
        }
        public void Impact(bool rocket){fx.PlayOneShot(rocket?blast:theft,.98f);}
        public void Encore(){fx.PlayOneShot(chime);}
        static readonly string[] Protests = {"Plant/Wells","Plant/Whose","Plant/Farms","Plant/Water"};
        int chant;
        public bool Chant(bool sharon)
        {
            if(!sharon)return Voice("Plant/Scab",true);
            if(!Voice(Protests[chant],true))return false;
            chant=(chant+1)%Protests.Length;
            return true;
        }
        public void Clang(){fx.PlayOneShot(clang);}
        public void Breakaway(bool metal,float volume)
        {
            fx.PlayOneShot(crack,volume);
            if(metal)fx.PlayOneShot(clang,.42f*volume);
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
        static AudioClip SpringNote(int level)
        {
            const int rate=32000;
            float hz=new[]{196f,392f,493.88f,587.33f}[level];
            float span=level==0?.28f:.157f;
            var samples=new float[(int)(span*rate)];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,u=t/span;
                float phase=2*Mathf.PI*hz*t*(level==0?.71f+.71f*u:1+.014f*u);
                float pluck=Mathf.Min(1,t*215)*(1-u)*(1-u);
                samples[i]=pluck*(.47f*Mathf.Sin(phase)+.17f*Mathf.Sin(phase*2)+.1f*Mathf.Sin(3*phase));
            }
            var clip=AudioClip.Create("Jump "+level,samples.Length,1,rate,false);
            clip.SetData(samples,0);return clip;
        }
        public void JumpTone(int tier) => fx.PlayOneShot(spring[tier]);
        // Schedule all stems from one sample clock. The menu keeps the music
        // running across the cut, even if the player skips mid-sentence.
        public double Opening()
        {
            Stop();
            playing="intro";
            jukebox.clip=Resources.Load<AudioClip>("Ported/intro");
            jukebox.loop=true;
            call.clip=Resources.Load<AudioClip>("Opening/Call");
            production.clip=Resources.Load<AudioClip>("Opening/Credit");
            drive.clip=Resources.Load<AudioClip>("Opening/Drive");
            call.volume=production.volume=Effects*.90f;
            drive.volume=Effects*.81f;
            OpeningVolume(0);
            double start=AudioSettings.dspTime+.12;
            if(jukebox.clip)jukebox.PlayScheduled(start);
            if(production.clip)production.PlayScheduled(start+.63);
            if(drive.clip)drive.PlayScheduled(start);
            if(call.clip)call.PlayScheduled(start+OpeningRide.Reveal);
            return start;
        }
        public void OpeningVolume(float t)
        {
            float easeIn=Mathf.SmoothStep(0,1,(t-4.76f)/.8f);
            float easeOut=Mathf.SmoothStep(0,1,(t-12.84f)/.56f);
            float rise=Mathf.SmoothStep(0,1,(t-15.94f)/1.14f);
            jukebox.volume=Music*(.48f+.32f*easeIn*(1-easeOut)+.52f*rise);
        }
        public void EndOpening()
        {
            production.Stop();drive.Stop();call.Stop();
            production.clip=drive.clip=call.clip=null;
            call.volume=Effects;
            jukebox.volume=Music;
            Song("intro");
        }
        public void Song(string key)
        {
            if(key==playing && jukebox.isPlaying)return;
            playing=key;jukebox.Stop();
            paused=false;
            encore=null;
            main=Resources.Load<AudioClip>("Ported/"+key);
            if(key=="soundtrack/2"||key=="soundtrack/6"||key=="soundtrack/7"||key=="soundtrack/8")
                encore=Resources.Load<AudioClip>("Encores/"+key.Substring(11));
            jukebox.clip=encore?encore:main;
            jukebox.loop=!encore;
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
            // Switch only at the end of a full arrangement. Preserve pause
            // position, including when the online race runs behind a menu.
            if(encore && !paused && !jukebox.isPlaying)
            {
                jukebox.clip=jukebox.clip==main?encore:main;
                jukebox.Play();
            }
            float rev=0,sliding=0,rough=0,feet=0;
            bool wheels=false;
            foreach(var r in local)
            {
                if(r.Running)
                {
                    if(r.Air<=0)feet=Mathf.Max(feet,Mathf.Clamp01(r.Speed/24));
                    continue;
                }
                wheels=true;
                rev=Mathf.Max(rev,r.Speed/r.TopSpeed);
                if(r.Offroad && r.Air<=0 && r.Speed>1)
                    rough=Mathf.Max(rough,Mathf.Clamp01(r.Speed/20));
                else if(r.Slide!=0 && r.Air<=0)sliding=Mathf.Max(sliding,.35f+r.Level*.1f);
            }
            float dt=Time.unscaledDeltaTime;
            roughness=Mathf.MoveTowards(roughness,rough,dt*8);
            stride=Mathf.MoveTowards(stride,feet,dt*14);
            if(!motor.isPlaying)motor.Play();
            if(!skid.isPlaying)skid.Play();
            if(!gravel.isPlaying)gravel.Play();
            if(!soles.isPlaying)soles.Play();
            float gear=rev*4;
            float pitch=.91f+rev*1.63f+.45f*(gear-Mathf.Floor(gear));
            motor.pitch=Mathf.Lerp(motor.pitch,Mathf.Lerp(pitch,.86f+.16f*Mathf.Sin(time*41),roughness),dt*12);
            motor.volume=Effects*(wheels?.08f+.11f*rev:0);
            skid.volume=Mathf.Lerp(skid.volume,Effects*sliding,dt*14);
            gravel.pitch=.68f+roughness*.37f+.09f*Mathf.Sin(time*21);
            gravel.volume=Effects*.57f*roughness;
            soles.pitch=.62f+stride*.76f;soles.volume=Effects*.8f*stride;
        }
        public void Pause(bool value)
        {
            paused=value;
            foreach(var s in new[]{jukebox,motor,skid,call,gravel,soles,fx})
                if(value)s.Pause();else s.UnPause();
        }
        public void Stop()
        {
            encore=null;main=null;paused=false;
            gravel.Stop();soles.Stop();fx.Stop();stride=roughness=0;
            motor.Stop();skid.Stop();call.Stop();jukebox.Stop();nextVoice=-10;
            production.Stop();drive.Stop();
        }
    }
}
