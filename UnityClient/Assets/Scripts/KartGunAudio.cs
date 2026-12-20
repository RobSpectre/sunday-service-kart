using System;
using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class KartSound
    {
        const int GunRate=24000;
        const double TwoPi=Math.PI*2;
        readonly AudioClip[,] gunfire=new AudioClip[SimRace.FindNames.Length,4];
        readonly AudioClip[] feedback=new AudioClip[4];
        readonly int[] take=new int[SimRace.FindNames.Length];

        // A brief queue for automatic fire only. The trigger still responds
        // immediately and the simulation remains the sole source of shots.
        struct Volley { public int Kind,Tick; public double Next; }
        readonly Volley[] volleys=new Volley[SimRace.DriverCount];
        readonly AudioSource[] delayed=new AudioSource[12];
        readonly double[] busyUntil=new double[12];
        readonly float[] gunGains=new float[12];
        double nextConfirm;
        int lastConfirm;

        static bool Automatic(int kind)=>kind==1 || kind==3 || kind==SimRace.Gatling || kind==SimRace.Carbine;

        void PrepareGunshots(GameObject host)
        {
            for(int kind=0;kind<SimRace.FindNames.Length;kind++)
                if(SimRace.FieldTool(kind))
                {
                    gunfire[kind,0]=FieldClip(kind,false);
                    if(kind!=SimRace.SnapHook && kind!=SimRace.Grapple)gunfire[kind,1]=FieldClip(kind,true);
                }
                else if(SimRace.SportsGear(kind))
                {
                    gunfire[kind,0]=SwingClip(kind,false);
                    gunfire[kind,1]=SwingClip(kind,true);
                }
                else if(!SimRace.Melee(kind) && kind!=SimRace.Zap)
                    for(int n=0;n<(Automatic(kind)?4:2);n++)gunfire[kind,n]=Report(kind,n);
            for(int i=1;i<=3;i++)feedback[i]=Confirmation(i);
            for(int i=0;i<delayed.Length;i++)delayed[i]=Source(host,false);
        }

        void StopGunshots()
        {
            foreach(var s in delayed)s.Stop();
            Array.Clear(volleys,0,volleys.Length);
            Array.Clear(busyUntil,0,busyUntil.Length);
            nextConfirm=0;
        }

        void ScheduleShot(AudioClip clip,float gain,double now,double start)
        {
            if(start-now<.004)
            {
                fx.PlayOneShot(clip,gain);
                return;
            }
            // If several players saturate the pool, drop the extra report
            // instead of bunching it up on the next render frame.
            for(int i=0;i<delayed.Length;i++)
            {
                if(busyUntil[i]>now)continue;
                var s=delayed[i];
                gunGains[i]=gain;
                s.volume=Effects*gain;
                s.clip=clip;
                s.PlayScheduled(start);
                busyUntil[i]=start+clip.length;
                return;
            }
        }

        public void Gunshot(int kind,float gain,int seat=-1,int launchTick=0,int elapsedTicks=1,int shots=1)
        {
            if(paused || gain<=0 || Effects<=0)return;
            bool automatic=Automatic(kind);
            double now=AudioSettings.dspTime, start=now;
            int count=1, period=kind==SimRace.Carbine?SimRace.BurstGap:SimRace.Beat(kind);
            double interval=period*(double)SimRace.Dt;
            if(automatic && seat>=0 && seat<volleys.Length)
            {
                var previous=volleys[seat];
                int gap=launchTick-previous.Tick;
                if(kind==SimRace.Carbine)
                {
                    count=shots;
                    if(previous.Kind==kind && gap==count*period)
                        start=Math.Max(now,Math.Min(now+interval,previous.Next));
                }
                else if(previous.Kind==kind && gap>0 && gap%period==0 && now-previous.Next<.16)
                {
                    // Never fill silence between taps. Only recover intervals
                    // that the renderer actually skipped, up to two extra.
                    int frames=1+Math.Max(0,elapsedTicks-1)/period;
                    count=Math.Min(3,Math.Min(frames,gap/period));
                    if(count==gap/period)start=Math.Max(now,Math.Min(now+interval,previous.Next));
                }
                volleys[seat]=new Volley{Kind=kind,Tick=launchTick,Next=start+count*interval};
            }
            else if(seat>=0 && seat<volleys.Length)volleys[seat]=default(Volley);
            gain*=automatic?(kind==1?.49f:.55f):kind==0?.56f:.81f;
            for(int j=0;j<count;j++)
            {
                int index=SimRace.FieldTool(kind)?0:take[kind]++ & (automatic?3:1);
                var clip=gunfire[kind,index];
                ScheduleShot(clip,gain,now,start+j*interval);
            }
        }

        public void GunHit(int level)
        {
            if(paused || Effects<=0 || level<1 || level>3)return;
            double now=AudioSettings.dspTime;
            // A shotgun volley earns one tick. Escalations always cut through.
            if(now<nextConfirm && level<=lastConfirm)return;
            nextConfirm=now+(level==1?.055:level==2?.145:.27);
            lastConfirm=level;
            fx.PlayOneShot(feedback[level],level==1?.49f:level==2?.64f:.72f);
        }

        public void SportsSwing(int kind,bool connected)
        {
            if(!paused && Effects>0)fx.PlayOneShot(gunfire[kind,connected?1:0],connected?.86f:.43f);
        }

        public void FieldImpact(int kind,float gain)
        {
            if(!paused && Effects>0)fx.PlayOneShot(gunfire[kind,1],gain);
        }

        // Two separate cues for devices that can go off long after use.
        // The throw, trigger and roll-off are timed by the simulation.
        static AudioClip FieldClip(int kind,bool trigger)
        {
            bool reel=kind==SimRace.SnapHook, pad=kind==SimRace.SpringPad;
            bool smoke=kind==SimRace.SmokeGrenade;
            double seconds=trigger?(smoke?.92:pad?.54:.45):reel?.38:kind==SimRace.Grapple?.48:.24;
            var pcm=new float[2*(int)(seconds*GunRate)];
            if(!trigger)
            {
                if(reel || kind==SimRace.Grapple)
                {
                    // Thunk, latch and a winch accelerating across the stereo field.
                    Strike(pcm,0,reel?166:98,.84,0,.19);
                    Strike(pcm,.014,reel?1765:951,.57,-.19,.123);
                    double t=.055;
                    for(int j=0;j<12;j++,t+=(seconds-.11)*(.138-.009*j))
                        Strike(pcm,t,(reel?820:472)+j*58,.32-j*.014,.31-j*.053,.034);
                }
                else
                {
                    Strike(pcm,0,smoke?1240:pad?218:118,.82,0,.162);
                    Strike(pcm,.041,smoke?2480:pad?459:722,.51,.16,.094);
                    Strike(pcm,.087,smoke?891:pad?951:432,.31,-.17,.082);
                }
            }
            else if(pad)
            {
                // A pitch leap and a wobbling return as the spring uncoils.
                double phase=0;
                for(int i=0;i<pcm.Length;i+=2)
                {
                    double t=i/(2.0*GunRate);
                    double hz=123+457*(1-Math.Exp(-t*20))+156*Math.Sin(t*67)*Math.Exp(-t*4);
                    phase+=hz*TwoPi/GunRate;
                    pcm[i]=pcm[i+1]=(float)(.73*Math.Exp(-t*7)*(Math.Sin(phase)+.27*Math.Sin(phase*2.02)));
                }
                Strike(pcm,0,134,.65,0,.14);
            }
            else
            {
                // Long bright hiss from the canister, short bass-heavy pop from the mine.
                var noise=new System.Random(kind);
                double low=0;
                for(int i=0;i<pcm.Length;i+=2)
                {
                    double t=i/(2.0*GunRate), x=noise.NextDouble()*2-1;
                    low+=.19*(x-low);
                    double sound=smoke?.49*(x-low)*Math.Exp(-t*2.8):
                        2.35*low*Math.Exp(-t*13)+x*Math.Exp(-t*48);
                    pcm[i]=pcm[i+1]=(float)sound;
                }
                Strike(pcm,0,smoke?478:71,.89,0,smoke?.09:.33);
                Reflection(pcm,.037,.052,.35);
            }
            return FinishGunClip(SimRace.FindNames[kind]+(trigger?" trigger":" deploy"),pcm);
        }

        // Pan the air rush across the swing. Only contact adds the iron's
        // ring, the blade's double clack or the bat's thud and wire rattle.
        static AudioClip SwingClip(int kind,bool hit)
        {
            bool golf=kind==SimRace.GolfClub, bat=kind==SimRace.WireBat;
            var pcm=new float[GunRate];
            var noise=new System.Random(kind);
            double low=0, high=0, span=bat?.23:golf?.16:.12;
            for(int i=0;i<2*(int)(GunRate*span);i+=2)
            {
                double u=i/(2*GunRate*span), air=noise.NextDouble()*2-1;
                low+=.032*(air-low);
                high+=(golf?.44:bat?.14:.25)*(air-high);
                double whoosh=(high-low)*Math.Pow(Math.Sin(Math.PI*u),2);
                pcm[i]=(float)(whoosh*(.46+.68*u));
                pcm[i+1]=(float)(whoosh*(1.14-.68*u));
            }
            if(hit)
            {
                double t=span*.54;
                Strike(pcm,t,bat?93:golf?214:156,.95,0,bat?.21:.13);
                Strike(pcm,t+.005,golf?1830:bat?477:761,.55,.07,golf?.29:.068);
                if(!golf)Strike(pcm,t+.023,bat?2860:370,.31,-.18,.085);
                if(bat)Strike(pcm,t+.06,2100,.19,.22,.15);
            }
            return FinishGunClip(SimRace.FindNames[kind]+(hit?" impact":" swing"),pcm);
        }

        // A falling electronic zap for the orb and a rising chord for a
        // portal. The strip instead unfolds with a series of metal clicks.
        static AudioClip ToolReport(int kind,int variation)
        {
            bool portal=kind==SimRace.Portal;
            double duration=portal?.62:kind==SimRace.Plasma?.37:.28;
            var pcm=new float[2*(int)(duration*GunRate)];
            if(kind==SimRace.Spikes)
            {
                for(int j=0;j<6;j++)
                    Strike(pcm,j*.028,374+201*j+variation*28,.53-j*.04,j*.17-.42,.086);
            }
            else
            {
                double phase=0;
                for(int i=0;i<pcm.Length;i+=2)
                {
                    double t=i/(2.0*GunRate), progress=t/duration;
                    double hz=portal?117+401*progress:73+940*Math.Exp(-t*23);
                    phase+=TwoPi*(hz+variation*6)/GunRate;
                    double env=(1-Math.Exp(-t*415))*Math.Exp(-t*(portal?4:10));
                    double tone=(.56*Math.Sin(phase)+.34*Math.Sin(phase*1.5)+.24*Math.Sin(phase*.5))*env;
                    double pan=.19*Math.Sin(phase*2+t*36)*env;
                    pcm[i]=(float)(tone+pan);
                    pcm[i+1]=(float)(tone-pan);
                }
                Strike(pcm,.004,portal?685:1240,.36,.17,.076);
                Reflection(pcm,.048,.064,.25);
            }
            return FinishGunClip(SimRace.FindNames[kind],pcm);
        }

        // Each clip is baked once. Keep the pressure wave centred, spread
        // the air and the room across the speakers, and pan the mechanism.
        static AudioClip Report(int kind,int variation)
        {
            if(kind==SimRace.Plasma || kind==SimRace.Portal || kind==SimRace.Spikes)
                return ToolReport(kind,variation);
            bool sniper=kind==SimRace.Sniper,rocket=kind==SimRace.RPG,rotary=kind==SimRace.Gatling;
            bool cannon=kind==SimRace.Cannon,carbine=kind==SimRace.Carbine,lever=kind==SimRace.Lever;
            bool pump=kind==2, air=kind==0, smg=kind==1;
            double duration=lever?.74:cannon?.56:carbine?.145:sniper?1.06:rocket?.82:pump?.55:rotary?.16:smg?.134:air?.17:.204;
            double pitch=(lever?89:cannon?74:carbine?183:air?580:smg?159:kind==3?102:sniper?61:pump?76:rocket?47:68)*
                (variation==0?1:variation==1?.964:variation==2?1.042:.989);
            double decay=lever?16:cannon?18:carbine?75:rocket?9:sniper?13:pump?21:air?45:rotary?57:smg?79:48;
            var pcm=new float[2*(int)(duration*GunRate)];
            var random=new System.Random(17+kind*71+variation*159);
            double bass=0,mid=0,side=0,phase=0;
            for(int i=0;i<pcm.Length;i+=2)
            {
                double t=i/(2.0*GunRate);
                double noise=random.NextDouble()*2-1;
                bass+=.097*(noise-bass);
                mid+=.54*(noise-mid);
                side+=.32*(random.NextDouble()*2-1-side);
                double tail=Math.Exp(-decay*t);
                phase+=TwoPi*pitch*(1+3.8*Math.Exp(-t*(air?330:152)))/GunRate;
                double thud=(Math.Sin(phase)+.31*Math.Sin(phase*1.97))*tail;
                double crack=(noise-mid)*Math.Exp(-t*(sniper?99:pump?86:205));
                double gas=(bass*2.7+.55*mid)*tail;
                double width=side*.45*tail;
                double sound=.69*thud+1.79*crack+.97*gas;
                if(air)sound=.36*thud+.74*crack;
                if(pump)
                {
                    double second=Math.Max(0,t-.004);
                    sound+=t<.004?0:Math.Exp(-second*68)*(.79*mid+.46*Math.Sin(second*672));
                    width*=2;
                }
                if(sniper)sound+=.43*Math.Sin(phase*.63)*Math.Exp(-t*9)+.68*crack;
                if(lever)sound+=.38*Math.Sin(phase*.52)*Math.Exp(-t*13)+.81*crack;
                if(cannon)sound+=.61*Math.Sin(phase*.72)*Math.Exp(-t*12)+.39*crack;
                if(carbine)sound+=.38*Math.Sin(phase*2.42)*Math.Exp(-t*96);
                if(rocket)
                {
                    double exhaust=(1-Math.Exp(-t*28))*Math.Exp(-t*5);
                    sound=.92*thud+.48*crack+exhaust*(bass*3.2+.56*mid);
                    width=side*exhaust*.98;
                }
                if(rotary)
                {
                    // Four successive reports share a continuous 355 Hz
                    // rotor harmonic at the 50 ms firing interval.
                    double rotor=TwoPi*355*(t+variation*.05);
                    sound+=.148*Math.Sin(rotor)*Math.Exp(-t*17);
                    width+=.105*Math.Sin(2*rotor)*Math.Exp(-t*25);
                }
                pcm[i]=(float)(sound-width);
                pcm[i+1]=(float)(sound+width);
            }

            if(!air)
            {
                Reflection(pcm,.023,.031,.18);
                if(sniper || pump || rocket || cannon || lever)
                {
                    Reflection(pcm,.097,.074,.22);
                    Reflection(pcm,.157,.184,.12);
                    if(sniper)Reflection(pcm,.302,.264,.064);
                }
            }
            // Pump, bolt or feed cam. A separate return stroke keeps the
            // slow weapons moving throughout their cooldowns.
            double action=lever?.203:pump?.143:sniper?.353:rotary?.017:rocket?.092:air?.009:.026;
            Strike(pcm,action,(air?1900:rotary?840:1150)+variation*31,pump||sniper?.56:.31,.36,.038);
            if(cannon)
            {
                // A delayed double click as the drum advances.
                Strike(pcm,.198,442,.47,.26,.078);
                Strike(pcm,.239,1384,.33,.44,.058);
            }
            if(carbine)Strike(pcm,.009,2730,.29,-.21,.027);
            if(pump || sniper || lever)
            {
                double close=action+(lever?.229:pump?.092:.141);
                Strike(pcm,action+.024,428,.32,.31,.084);
                Strike(pcm,close,734,.57,.21,.055);
                Strike(pcm,close+.012,2460,.41,.58,.092);
            }
            return FinishGunClip(SimRace.FindNames[kind],pcm);
        }

        // Cross-channel early reflections with high frequencies rolled off.
        // Limit the source to the direct attack so the taps never feed back.
        static void Reflection(float[] pcm,double left,double right,double gain)
        {
            int l=2*(int)(left*GunRate),r=2*(int)(right*GunRate);
            int end=Math.Min(Math.Min(l,r),pcm.Length-Math.Max(l,r));
            float a=0,b=0;
            for(int i=0;i<end;i+=2)
            {
                a+=.37f*(pcm[i+1]-a);
                b+=.37f*(pcm[i]-b);
                float weight=(float)(gain*(1-i/(double)end));
                pcm[i+l]+=a*weight;
                pcm[i+r+1]+=b*weight;
            }
        }

        // A short resonant strike with two inharmonic partials. Let the
        // highest partial die out first, as on a ringing metal surface.
        static void Strike(float[] pcm,double offset,double hz,double gain,double pan,double length)
        {
            int start=2*(int)(offset*GunRate);
            int end=Math.Min(pcm.Length,start+2*(int)(length*GunRate));
            for(int i=start;i<end;i+=2)
            {
                double t=(i-start)/(2.0*GunRate), phase=TwoPi*hz*t;
                double env=Math.Exp(-5*t/length);
                double tone=gain*env*(Math.Sin(phase)+.43*Math.Sin(phase*1.57)
                    +.31*Math.Sin(phase*2.41)*env);
                pcm[i]+=(float)(tone*(1-pan));
                pcm[i+1]+=(float)(tone*(1+pan));
            }
        }

        static AudioClip Confirmation(int level)
        {
            double duration=level==1?.11:level==2?.29:.59;
            var pcm=new float[2*(int)(duration*GunRate)];
            // Common bright tick, then either brittle, alternating shards
            // or a rising G-D-G chord over a short low impact.
            Strike(pcm,0,1320,.61,0,.055);
            Strike(pcm,.006,1980,.32,.09,.092);
            if(level==2)
            {
                Strike(pcm,.008,318,.78,0,.099);
                for(int i=0;i<7;i++)
                    Strike(pcm,.017+i*.017,3240-i*237,.36-i*.031,i%2==0?-.55:.55,.105);
            }
            else if(level==3)
            {
                Strike(pcm,0,91,1.02,0,.214);
                Strike(pcm,.027,392,.55,-.24,.24);
                Strike(pcm,.095,587.33,.53,.23,.247);
                Strike(pcm,.166,784,.65,0,.418);
            }
            return FinishGunClip(level==1?"Hit":level==2?"Armor break":"Knockout",pcm);
        }

        static AudioClip FinishGunClip(string name,float[] pcm)
        {
            for(int i=0;i<pcm.Length;i++)
            {
                // Soft peak limiting, sub-millisecond attack and short release.
                float edge=Math.Min(1,Math.Min((i/2)/8f,(pcm.Length/2-1-i/2)/120f));
                pcm[i]=(float)(Math.Tanh(pcm[i]*1.17)*.86*edge);
            }
            var clip=AudioClip.Create(name,pcm.Length/2,2,GunRate,false);
            clip.SetData(pcm,0);
            return clip;
        }
    }
}
