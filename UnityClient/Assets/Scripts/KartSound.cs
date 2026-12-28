using System;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class KartSound
    {
        readonly AudioSource fx, skid, gravel;
        readonly AudioSource[] motors=new AudioSource[4];
        readonly float[] gains=new float[4], pitches=new float[4], pans=new float[4];
        enum Engine { Touring, Boxer, V8, V10, Electric, RallyElectric, Diesel, Rocket, Count }
        readonly AudioClip[] engines=new AudioClip[(int)Engine.Count];
        readonly AudioClip clang, crack, peanutCall;
        float roughness;
        SurfaceLoop tireMix, gravelMix;
        readonly AudioClip[] notes = new AudioClip[8];
        readonly AudioClip[] spring = new AudioClip[4];
        bool paused;
        public float Effects = PlayerPrefs.GetFloat("effects",.8f);
        public float Music = PlayerPrefs.GetFloat("music",.50f);
        readonly AudioSource song;
        AudioClip alternate;
        bool queued;
        public bool SongQueued => queued;
        public AudioClip CurrentMusic => song.clip;

        public KartSound(GameObject host)
        {
            song=Source(host,true);
            fx=Source(host,false);
            peanutCall=Resources.Load<AudioClip>("Toasty");
            skid=Source(host,true);
            for(int i=0;i<motors.Length;i++)
            {
                motors[i]=Source(host,true);
                motors[i].volume=0;
            }
            for(int i=0;i<engines.Length;i++)engines[i]=EngineTone((Engine)i);
            gravel=Source(host,true);
            gravel.clip=SurfaceSound(0);
            clang=SurfaceSound(5);crack=SurfaceSound(6);
            skid.clip=Synth(1,100,1);
            for(int i=0;i<notes.Length;i++)notes[i]=Synth(i==6?.37f:.14f,190+i*95,2+i);
            for(int i=0;i<spring.Length;i++)spring[i]=SpringNote(i);
            Apply();
        }
        // The surface loops use a band of tyre roar, irregular stone strikes
        // and short misfiring exhaust pulses. Their speed follows actual travel.
        static AudioClip SurfaceSound(int kind)
        {
            const int rate=32000;
            float span=kind==0?2f:kind==5?.55f:.38f;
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
                else if(kind==5)
                {
                    // An inharmonic metallic ring with a very short impact.
                    sound=.55f*n*Mathf.Exp(-106*t)+.37f*Mathf.Sin(4153*t)*Mathf.Exp(-10*t)
                        +.25f*Mathf.Sin(10463*t)*Mathf.Exp(-15*t)+.2f*Mathf.Sin(17330*t)*Mathf.Exp(-18*t);
                }
                else
                {
                    // A short split, hollow knock and two lighter bits rattling away.
                    pulse+=Mathf.PI*2*(82+162*Mathf.Exp(-68*t))/rate;
                    float chips=Mathf.Exp(-59*Mathf.Abs(t-.054f))+.58f*Mathf.Exp(-51*Mathf.Abs(t-.145f));
                    sound=(.52f*Mathf.Sin(pulse)+1.33f*low)*Mathf.Exp(-15*t)
                        +n*.64f*Mathf.Exp(-85*t)+chips*(.52f*mid+.15f*Mathf.Sin(3053*t));
                }
                samples[i]=Mathf.Clamp(sound,-.96f,.96f)*Mathf.Min(1,Mathf.Min(t*900,(span-t)*220));
            }
            var clip=AudioClip.Create("Surface "+kind,samples.Length,1,rate,false);
            clip.SetData(samples,0);return clip;
        }
        public void Breakaway(bool metal,float volume)
        {
            fx.PlayOneShot(crack,volume);
            if(metal)fx.PlayOneShot(clang,.42f*volume);
        }
        static Engine Profile(int vehicle)
        {
            switch(vehicle)
            {
                case 0: return Engine.Diesel;
                case 1: case 11: case 13: case 14: case 15: case 18: return Engine.Boxer;
                case 2: case 10: case 20: case SimRace.FunkWagon: case SimRace.Delta88: return Engine.V8;
                case 4: case 6: return Engine.Rocket;
                case 8: return Engine.Electric;
                case 9: return Engine.V10;
                case 12: return Engine.RallyElectric;
                default: return Engine.Touring;
            }
        }

        // One second of integer harmonics gives the end of every loop the
        // same phase and slope as the start. The air layer tapers separately.
        static AudioClip EngineTone(Engine type)
        {
            const int rate=24000;
            var samples=new float[rate];
            var random=new System.Random(543+(int)type);
            float air=0;
            for(int i=0;i<rate;i++)
            {
                float t=i/(float)rate;
                float a=t*2*Mathf.PI;
                float p=a+.0011f*Mathf.Sin(3*a)+.00031f*Mathf.Sin(11*a);
                air+=((float)random.NextDouble()*2-1-air)*.21f;
                float hiss=air*Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*55);
                float tone;
                switch(type)
                {
                    case Engine.Electric:
                        tone=.22f*Mathf.Sin(91*a)+.125f*Mathf.Sin(182*a)+.052f*Mathf.Sin(455*a)+.08f*hiss;
                        break;
                    case Engine.RallyElectric:
                        tone=.205f*Mathf.Sin(106*a)+.135f*Mathf.Sin(212*a)+.065f*Mathf.Sin(318*a)
                            +.045f*Mathf.Sin(636*a+.23f*Mathf.Sin(6*a))+.12f*hiss;
                        break;
                    case Engine.Boxer:
                        // Pulsing pairs of unequal exhaust notes.
                        float pulse=.81f+.19f*Mathf.Sin(25*p);
                        tone=pulse*(.39f*Mathf.Sin(50*p)+.26f*Mathf.Sin(75*p)+.21f*Mathf.Sin(150*p))
                            +.12f*Mathf.Sin(200*p)+.19f*hiss;
                        break;
                    case Engine.V8:
                        float growl=.39f*Mathf.Sin(41*p)+.24f*Mathf.Sin(82*p)+.18f*Mathf.Sin(123*p)
                            +.105f*Mathf.Sin(246*p)+.21f*hiss;
                        tone=growl/(.76f+.64f*Mathf.Abs(growl));
                        break;
                    case Engine.V10:
                        tone=.19f*Mathf.Sin(52*p)+.21f*Mathf.Sin(65*p)+.295f*Mathf.Sin(130*p)
                            +.139f*Mathf.Sin(260*p)+.076f*Mathf.Sin(390*p)+.11f*hiss;
                        break;
                    case Engine.Diesel:
                        tone=(.42f*Mathf.Sin(34*p)+.24f*Mathf.Sin(68*p)+.19f*Mathf.Sin(136*p))
                            *(.81f+.19f*Mathf.Sin(17*p))+.3f*hiss;
                        break;
                    case Engine.Rocket:
                        tone=.36f*Mathf.Sin(37*p)+.18f*Mathf.Sin(74*p)+.085f*Mathf.Sin(222*p)+.54f*hiss;
                        break;
                    default:
                        tone=.35f*Mathf.Sin(44*p)+.16f*Mathf.Sin(88*p)+.21f*Mathf.Sin(132*p)+.22f*hiss;
                        break;
                }
                samples[i]=Mathf.Clamp(tone,-.92f,.92f);
            }
            var clip=AudioClip.Create(type.ToString(),rate,1,rate,false);
            clip.SetData(samples,0);
            return clip;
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
                if(mode==1)data[i]=.28f*filtered*Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*55)
                    +.1f*Mathf.Sin(a*8+10*Mathf.Sin(2*Mathf.PI*3*t));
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
        bool titleMusic;
        void MusicGain() => song.volume=Music*(titleMusic?.4f:1f);
        public void Apply()
        {
            MusicGain();
            PlayerPrefs.SetFloat("music",Music);
            if(Music>0)PlayerPrefs.SetFloat("last-music",Music);
            fx.volume=Effects;
            for(int i=0;i<motors.Length;i++)motors[i].volume=gains[i]*Effects;
            PlayerPrefs.SetFloat("effects",Effects);
        }
        public void MenuMusic()
        {
            if(song.clip && song.clip.name=="intro" && song.isPlaying)return;
            PlaySong("intro");
        }
        void PlaySong(string path)
        {
            song.Stop();
            queued=false;
            alternate=null;
            song.loop=true;
            titleMusic=path=="intro";
            MusicGain();
            song.clip=Resources.Load<AudioClip>("Ported/"+path);
            if(song.clip)song.Play();
        }
        public void QueueRace(int course)
        {
            // Match the original courses. The two Clubhouse tracks borrow
            // arrangements and the Grand Prix courses each have a song of
            // their own. An alternate take goes first.
            int[] track={0,1,2,3,4,5,6,7,8,9,10,11,5,2,9,8,7,6,10,3,2,8,22,23,24,25,26};
            int id=track[course];
            song.Stop();
            queued=true;
            titleMusic=false;
            MusicGain();
            var main=Resources.Load<AudioClip>("Ported/soundtrack/"+id);
            var encore=id==2||id==6||id==7||id==8||SimRace.GrandPrix(id)
                ? Resources.Load<AudioClip>("Ported/soundtrack/encore-"+id) : null;
            song.clip=encore?encore:main;
            alternate=encore?main:null;
            song.loop=!alternate;
            // Reading a song takes up to three quarters of a second. It loads
            // behind the countdown so the green light never waits for it.
            if(song.clip)song.clip.LoadAudioData();
            if(alternate)alternate.LoadAudioData();
        }
        public void StartMusic()
        {
            if(!queued)return;
            queued=false;
            if(song.clip)song.Play();
        }
        public void UpdateMusic()
        {
            if(paused || queued || !alternate || song.isPlaying || AudioListener.pause)return;
            if(song.clip && song.clip.loadState==AudioDataLoadState.Loading)return;
            var old=song.clip;
            song.clip=alternate;
            alternate=old;
            song.Play();
        }
        public void Victory(int course,int cup)
        {
            PlaySong("soundtrack/"+(SimRace.GrandPrix(course)?"gp-finish":cup==2?"ny-finish":course==0?"1":"0"));
        }
        public void Tone(int n) {fx.PlayOneShot(notes[n]);}
        public void ShoutPeanut() {if(peanutCall)fx.PlayOneShot(peanutCall);}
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
        struct SurfaceLoop
        {
            public float Gain;
            float pitch, remaining;

            public void Mix(AudioSource source,float level,float speed,float dt)
            {
                if(Gain!=level)source.volume=Gain=level;
                if(level<=0)
                {
                    if(remaining<=0)return;
                    remaining-=dt;
                    if(remaining<=0)source.Stop();
                    return;
                }
                remaining=.18f;
                if(pitch!=speed)source.pitch=pitch=speed;
                if(!source.isPlaying)source.Play();
            }
        }

        void MixEngine(int seat,SimKart kart,float divisor,float pan,float dt)
        {
            var source=motors[seat];
            // A big slow engine behind a propeller, or a small one under a
            // rotor that chops the air.
            bool propeller=kart.Piloting, rotor=propeller && kart.AircraftKind==SimAircraft.Gyrocopter;
            var type=rotor?Engine.Boxer:propeller?Engine.V8:Profile(kart.Vehicle);
            var clip=engines[(int)type];
            if(source.clip!=clip)source.clip=clip;
            bool electric=type==Engine.Electric||type==Engine.RallyElectric;
            float speed=Mathf.Clamp01(kart.Speed/kart.TopSpeed);
            float pitch=electric?.64f+speed*1.91f:.91f+speed*1.07f+.79f*kart.Revs;
            if(kart.Offroad&&kart.Air<=0)pitch*=.93f;
            if(propeller)pitch=(rotor?.98f:.72f)+.3f*speed+Mathf.Clamp(kart.VerticalSpeed*.008f,-.1f,.1f);
            if(pans[seat]!=pan)source.panStereo=pans[seat]=pan;
            if(!source.isPlaying)
            {
                source.pitch=pitches[seat]=pitch;
                source.Play();
                // A shared chassis choice shouldn't phase-lock four motors.
                source.timeSamples=seat*5147;
            }
            else
            {
                float next=Mathf.Lerp(pitches[seat],pitch,dt*12);
                if(next!=pitches[seat])source.pitch=pitches[seat]=next;
            }
            float gain=(electric?.014f+.14f*speed:.078f+.106f*speed);
            if(propeller)gain*=1+(rotor?.3f:.12f)*Mathf.Sin(Time.unscaledTime*(rotor?62:88));
            float volume=Mathf.MoveTowards(gains[seat],gain/divisor,dt*2);
            if(volume!=gains[seat])
            {
                gains[seat]=volume;
                source.volume=Effects*volume;
            }
        }
        public void Engines(SimKart[] local,float time,float scrub)
        {
            if(paused)return;
            float dt=Time.unscaledDeltaTime;
            // Only a two-player layout depends on the screen aspect.
            int count=local.Length;
            float pan=count==1 ? 0 : (count>2 || Screen.width>=1.4f*Screen.height ? .26f : .095f);
            float divisor=count==1?1:Mathf.Sqrt(count);
            // Let the same tire load that draws smoke drive the quiet
            // scrub under braking before a full slide takes over.
            float sliding=.34f*scrub*scrub,rough=0;
            for(int i=0;i<local.Length;i++)
            {
                var r=local[i];
                MixEngine(i,r,divisor,i%2==0?-pan:pan,dt);
                if(r.Offroad && r.Air<=0 && r.Speed>1)
                    rough=Mathf.Max(rough,Mathf.Clamp01(r.Speed/20));
                else if(r.Slide!=0 && r.Air<=0)sliding=Mathf.Max(sliding,.35f+r.Level*.1f);
            }
            roughness=Mathf.MoveTowards(roughness,rough,dt*8);
            float target=Effects*sliding;
            float level=Mathf.Lerp(tireMix.Gain,target,dt*14);
            // The exponential fade approaches silence without reaching zero.
            if(target==0 && level<.00001f)level=0;
            tireMix.Mix(skid,level,1,dt);
            gravelMix.Mix(gravel,Effects*.28f*roughness,
                roughness>0?.68f+roughness*.37f+.09f*Mathf.Sin(time*21):0,dt);
        }
        public void Pause(bool value)
        {
            paused=value;
            if(!queued){if(value)song.Pause();else song.UnPause();}
            foreach(var s in motors)
                if(value)s.Pause();else s.UnPause();
            foreach(var s in new[]{skid,gravel,fx})
                if(value)s.Pause();else s.UnPause();
        }
        public void Stop()
        {
            song.Stop();song.clip=null;alternate=null;queued=false;
            paused=false;
            gravel.Stop();fx.Stop();roughness=0;
            tireMix=gravelMix=default;
            for(int i=0;i<motors.Length;i++)
            {
                motors[i].Stop();
                motors[i].volume=gains[i]=0;
            }
            skid.Stop();
        }
    }
}
