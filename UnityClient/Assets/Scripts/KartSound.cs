using System;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class KartSound
    {
        readonly AudioSource jukebox, fx, call, skid, gravel, soles, production, drive;
        readonly AudioSource[] motors=new AudioSource[4];
        readonly float[] gains=new float[4], pitches=new float[4], pans=new float[4];
        enum Engine { Touring, Boxer, V8, V10, Electric, RallyElectric, Diesel, Rocket, Count }
        readonly AudioClip[] engines=new AudioClip[(int)Engine.Count];
        readonly AudioClip blast, theft, chime, clang, crack;
        float roughness, stride;
        SurfaceLoop tireMix, gravelMix, stepMix;
        readonly AudioClip[] prizes=new AudioClip[16];
        readonly AudioClip[] notes = new AudioClip[8];
        readonly AudioClip[] spring = new AudioClip[4];
        float nextVoice=-10;
        string playing;
        internal bool SongQueued { get; private set; }
        AudioClip encore, main;
        bool paused;
        public float Music = PlayerPrefs.GetFloat("music",.62f);
        public float Effects = PlayerPrefs.GetFloat("effects",.8f);

        public KartSound(GameObject host)
        {
            jukebox=Source(host,true);fx=Source(host,false);call=Source(host,false);
            production=Source(host,false);drive=Source(host,false);
            skid=Source(host,true);
            for(int i=0;i<motors.Length;i++)
            {
                motors[i]=Source(host,true);
                motors[i].volume=0;
            }
            for(int i=0;i<engines.Length;i++)engines[i]=EngineTone((Engine)i);
            gravel=Source(host,true);soles=Source(host,true);
            gravel.clip=SurfaceSound(0);soles.clip=SurfaceSound(1);
            blast=SurfaceSound(2);theft=SurfaceSound(3);chime=SurfaceSound(4);
            clang=SurfaceSound(5);crack=SurfaceSound(6);
            skid.clip=Synth(1,100,1);
            for(int i=0;i<notes.Length;i++)notes[i]=Synth(i==6?.37f:.14f,190+i*95,2+i);
            for(int i=0;i<prizes.Length;i++)prizes[i]=PrizeSound(i);
            for(int i=0;i<spring.Length;i++)spring[i]=SpringNote(i);
            PrepareGunshots(host);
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
        static AudioClip PrizeSound(int kind)
        {
            const int rate=32000;
            float span=kind==3?.73f:kind==2?.49f:kind==4?.87f:kind==5?.55f:kind==6?.33f:
                kind==10?.47f:kind==12?.66f:kind==13?.52f:kind==14?.8f:.31f;
            var samples=new float[(int)(rate*span)];
            float phase=0,noise=0;
            var rand=new System.Random(180+kind);
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate,u=t/span;
                float hz=kind==0?68+140*Mathf.Exp(-30*t):kind==1?420+155*Mathf.Sin(86*t):
                    kind==2?1130-855*u:481+275*Mathf.Sin(19*t);
                if(kind==10)hz=440+274*Mathf.Sin(12*t)+130*u;
                if(kind==12)hz=287+160*Mathf.Sin(19*t);
                if(kind==13)hz=114+637*u;
                phase+=2*Mathf.PI*hz/rate;
                noise+=((float)rand.NextDouble()*2-1-noise)*.29f;
                float tone=kind==0?.72f*Mathf.Sin(phase)+noise:
                    kind==1?Mathf.Sign(Mathf.Sin(phase))*.25f+noise*.72f:
                    kind==2?.37f*Mathf.Sin(phase)+noise*.86f:
                    .31f*Mathf.Sin(phase)+.18f*Mathf.Sin(phase*1.5f);
                if(kind==4)
                {
                    // Resonant bell partials with a brief metal impact.
                    float baseNote = 2*Mathf.PI*518*t;
                    tone=.48f*Mathf.Sin(baseNote)+.3f*Mathf.Sin(baseNote*1.48f)+
                        .19f*Mathf.Sin(baseNote*2.61f)+noise*Mathf.Exp(-t*75);
                }
                if(kind==5) tone= (.19f*Mathf.Sin(t*2200)+.26f*Mathf.Sin(t*3300)+noise*.47f)*
                    (.25f+.75f*Mathf.Abs(Mathf.Sin(21*t)));
                if(kind==6) tone= (.43f*Mathf.Sin(t*(3400+4700*t))+noise*.19f)*(.45f+.55f*Mathf.Sin(t*48));
                if(kind==7) tone= noise*.83f*Mathf.Sin(Mathf.PI*u)+.31f*Mathf.Sin(t*(820+1550*u));
                // Straw crackle, liquid drops and a pair of rooster syllables.
                if(kind==8)tone=noise*(.54f+.71f*Mathf.Abs(Mathf.Sin(213*t)))+.3f*Mathf.Sin(530*t);
                if(kind==9)tone=noise*.75f+.37f*Mathf.Sin(t*(540+350*u)+Mathf.Sin(91*t)*4);
                if(kind==10)tone=(.31f*Mathf.Sin(phase)+.13f*Mathf.Sin(phase*2.01f)+noise*.2f)*
                    Mathf.Abs(Mathf.Sin(22*t));
                if(kind==11)
                {
                    // Three distinct kernels leave the cannon.
                    float bite=Mathf.Repeat(t,.062f);
                    tone=(.69f*Mathf.Sin(bite*2450)+noise*.81f)*Mathf.Exp(-bite*93);
                }
                if(kind==12)tone=noise*.61f+.2f*Mathf.Sin(phase)*Mathf.Sin(23*t);
                if(kind==13)tone=noise*.72f+.31f*Mathf.Sin(phase)+.19f*Mathf.Sin(phase*2);
                if(kind==14)tone=.3f*Mathf.Sin(4918*t)+.22f*Mathf.Sin(7377*t)+.17f*Mathf.Sin(9836*t);
                if(kind==15)tone=.59f*Mathf.Sin(915*t-123*u*u)+.32f*noise;
                samples[i]=Mathf.Clamp(tone,-1,1)*Mathf.Min(1,t*390)*(1-u)*(1-u);
            }
            var clip=AudioClip.Create("Prize "+kind,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
        public void Prize(int type)
        {
            int clip = type==6 ? 4 : type==10 ? 5 : type==SimRace.Mine ? 6 :
                type>=SimRace.Mallet && type<=SimRace.Chaser ? type-SimRace.Mallet :
                type==0 || type==2 ? 8 : type==1 ? 9 : type==4 ? 10 : type==7 ? 11 :
                type==8 ? 12 : type==3 || type==9 ? 13 : type==5 ? 14 : type==11 || type==12 ? 15 : 7;
            fx.PlayOneShot(prizes[clip],clip>=5 ? .55f : .78f);
        }
        public void Impact(bool rocket){fx.PlayOneShot(rocket?blast:theft,.98f);}
        public void Encore(){fx.PlayOneShot(chime);}
        static readonly string[] Protests = {"Plant/Wells","Plant/Whose","Plant/Farms","Plant/Water"};
        int chant;
        public void PrepareChants(int course)
        {
            if(course==0)foreach(var key in Protests)PrepareClip(key);
            if(course==8)PrepareClip("Plant/Scab");
        }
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
        public void Apply()
        {
            jukebox.volume=Music;fx.volume=Effects;call.volume=Effects;
            for(int i=0;i<delayed.Length;i++)delayed[i].volume=gunGains[i]*Effects;
            for(int i=0;i<motors.Length;i++)motors[i].volume=gains[i]*Effects;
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
            QueueSong(key);
            StartSong();
        }
        // Resolve the compressed clips while the course is loading. The
        // green light only needs to start playback on the prepared source.
        public void QueueSong(string key)
        {
            SongQueued=true;
            playing=key;jukebox.Stop();
            paused=false;
            encore=null;
            main=PrepareClip("Ported/"+key);
            if(key=="soundtrack/2"||key=="soundtrack/6"||key=="soundtrack/7"||key=="soundtrack/8")
                encore=PrepareClip("Encores/"+key.Substring(11));
            jukebox.clip=encore?encore:main;
            jukebox.loop=!encore;
        }
        public void StartSong()
        {
            if(!SongQueued)return;
            SongQueued=false;
            if(jukebox.clip)jukebox.Play();
        }
        // Resolving a resource with preloadAudioData off leaves the audio
        // bytes to load on Play. Only prepare clips used on this course.
        internal static AudioClip PrepareClip(string key)
        {
            var clip=Resources.Load<AudioClip>(key);
            if(clip && clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
            return clip;
        }
        public bool Voice(string key,bool force=false)
        {
            if(!force && Time.unscaledTime<nextVoice)return false;
            var clip=Resources.Load<AudioClip>(key);
            if(!clip)return false;
            nextVoice=Time.unscaledTime+(force?2:12);
            call.Stop();call.clip=clip;call.Play();return true;
        }
        // Leave a short silent tail over gaps in the gravel or a running
        // stride. Release the voice on long straights without restarting
        // the loop on every tiny break in contact.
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

        void MixEngine(int seat,SimKart kart,float divisor,float pan,float spin,float time,float dt)
        {
            var source=motors[seat];
            var type=Profile(kart.Vehicle);
            var clip=engines[(int)type];
            // During a seat swap let the previous engine fall silent before
            // replacing its loop. A dismounted racer leaves the motor behind.
            if(kart.Running || source.clip!=clip)
            {
                if(gains[seat]>0)
                {
                    gains[seat]=Mathf.MoveTowards(gains[seat],0,dt*4);
                    source.volume=Effects*gains[seat];
                    if(gains[seat]>0)return;
                }
                if(source.isPlaying)source.Stop();
                if(kart.Running)return;
                source.clip=clip;
            }
            bool electric=type==Engine.Electric||type==Engine.RallyElectric;
            float speed=Mathf.Clamp01(kart.Speed/kart.TopSpeed);
            float limiter=spin>0?.75f+.25f*Mathf.Sin(time*39+seat):0;
            float pitch=electric?.64f+speed*1.91f:.91f+speed*1.07f+.79f*kart.Revs;
            if(spin>0)pitch=Mathf.Max(pitch,.97f+spin*(1.42f+.54f*limiter));
            if(kart.Offroad&&kart.Air<=0)pitch*=.93f;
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
            float gain=(electric?.014f+.14f*speed:.078f+.106f*speed)+.14f*spin*limiter;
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
            // Switch only at the end of a full arrangement. Preserve pause
            // position, including when the online race runs behind a menu.
            if(!SongQueued && encore && !jukebox.isPlaying)
            {
                jukebox.clip=jukebox.clip==main?encore:main;
                jukebox.Play();
            }
            float dt=Time.unscaledDeltaTime;
            // Only a two-player layout depends on the screen aspect.
            int count=local.Length;
            float pan=count==1 ? 0 : (count>2 || Screen.width>=1.4f*Screen.height ? .26f : .095f);
            float divisor=count==1?1:Mathf.Sqrt(count);
            // Let the same tire load that draws smoke drive the quiet
            // scrub under braking before a full slide takes over.
            float sliding=.34f*scrub*scrub,rough=0,feet=0,spin=0;
            for(int i=0;i<local.Length;i++)
            {
                var r=local[i];
                float slip=r.Burnout?.71f+.29f*r.BurnCharge:r.ReverseEntry?Mathf.Clamp01(r.EntryAngle/117):0;
                MixEngine(i,r,divisor,i%2==0?-pan:pan,slip,time,dt);
                if(r.Running)
                {
                    if(r.Air<=0)feet=Mathf.Max(feet,Mathf.Clamp01(r.Speed/24));
                    continue;
                }
                spin=Mathf.Max(spin,slip);
                if(r.Offroad && r.Air<=0 && r.Speed>1)
                    rough=Mathf.Max(rough,Mathf.Clamp01(r.Speed/20));
                else if(r.Slide!=0 && r.Air<=0)sliding=Mathf.Max(sliding,.35f+r.Level*.1f);
            }
            roughness=Mathf.MoveTowards(roughness,rough,dt*8);
            stride=Mathf.MoveTowards(stride,feet,dt*14);
            float target=Effects*Mathf.Max(sliding,spin*.82f);
            float level=Mathf.Lerp(tireMix.Gain,target,dt*14);
            // The exponential fade approaches silence without reaching zero.
            if(target==0 && level<.00001f)level=0;
            tireMix.Mix(skid,level,spin>0?1+spin*(.19f+.13f*Mathf.Sin(17*time)):1,dt);
            gravelMix.Mix(gravel,Effects*.28f*roughness,
                roughness>0?.68f+roughness*.37f+.09f*Mathf.Sin(time*21):0,dt);
            stepMix.Mix(soles,Effects*.8f*stride,.62f+stride*.76f,dt);
        }
        public void Pause(bool value)
        {
            paused=value;
            if(value)StopGunshots();
            foreach(var s in motors)
                if(value)s.Pause();else s.UnPause();
            foreach(var s in new[]{jukebox,skid,call,gravel,soles,fx})
                if(value)s.Pause();else s.UnPause();
        }
        public void Stop()
        {
            encore=null;main=null;paused=SongQueued=false;
            StopGunshots();
            gravel.Stop();soles.Stop();fx.Stop();stride=roughness=0;
            tireMix=gravelMix=stepMix=default;
            for(int i=0;i<motors.Length;i++)
            {
                motors[i].Stop();
                motors[i].volume=gains[i]=0;
            }
            skid.Stop();call.Stop();jukebox.Stop();nextVoice=-10;
            production.Stop();drive.Stop();
        }
    }
}
