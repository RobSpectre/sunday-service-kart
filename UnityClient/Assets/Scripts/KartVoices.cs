using UnityEngine;

namespace SundayServiceKart
{
    enum Cue { Laser, Beam, Coins, Hen, Guinea, Deer, Suds, Throw, Whoosh, Boing, Bell, Thunder, Splat, Corn, Magnet, Shield, Rooster, Flames, Pour, Twirl, Spill, Count }

    // Short sounds for single events, drawn once from a few lines of maths
    // each. Every prize has a voice of its own, so an ear knows what is
    // coming before an eye does.
    sealed partial class KartSound
    {
        readonly AudioClip[] cues=new AudioClip[(int)Cue.Count];
        readonly float[] cueAt=new float[(int)Cue.Count];

        public void PrepareCues()
        {
            for(int i=0;i<cues.Length;i++)if(!cues[i])cues[i]=Voice((Cue)i);
        }

        // Several karts can be hit in one tick. That is one sound, not five.
        public void Play(Cue cue,float volume=1,float rest=.05f)
        {
            int i=(int)cue;
            if(volume<=.01f || Time.unscaledTime-cueAt[i]<rest && Time.unscaledTime>=cueAt[i])return;
            cueAt[i]=Time.unscaledTime;
            if(!cues[i])cues[i]=Voice(cue);
            fx.PlayOneShot(cues[i],Mathf.Min(1,volume));
        }

        static float Length(Cue cue)
        {
            switch(cue)
            {
                case Cue.Beam:return .16f;
                case Cue.Laser:return .19f;
                case Cue.Hen:case Cue.Throw:case Cue.Splat:case Cue.Boing:return .34f;
                case Cue.Bell:case Cue.Thunder:return 1.3f;
                case Cue.Rooster:case Cue.Twirl:return .95f;
                case Cue.Coins:case Cue.Guinea:case Cue.Deer:case Cue.Suds:case Cue.Spill:case Cue.Corn:return .55f;
                default:return .7f;
            }
        }

        static AudioClip Voice(Cue cue)
        {
            const int rate=32000;
            const float turn=Mathf.PI*2;
            float span=Length(cue);
            var data=new float[(int)(span*rate)];
            var dice=new System.Random(977+(int)cue*31);
            float low=0,mid=0,phase=0,other=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,u=t/span,n=(float)dice.NextDouble()*2-1,s=0;
                low+=(n-low)*.045f;mid+=(n-mid)*.3f;
                void Sweep(float hz)=>phase+=turn*hz/rate;
                float Hit(float at,float fall)=>t<at?0:Mathf.Exp(-(t-at)*fall)*Mathf.Min(1,(t-at)*900);
                switch(cue)
                {
                    case Cue.Laser:
                        // A bright chirp falling fast, with a thin edge.
                        Sweep(420+2300*Mathf.Exp(-t*21));
                        s=(.36f*Mathf.Sin(phase)+.2f*Mathf.Sign(Mathf.Sin(phase))*Mathf.Exp(-t*18)+.12f*Mathf.Sin(2.01f*phase))*Mathf.Exp(-t*13);
                        break;
                    case Cue.Beam:
                        // One slice of a hum. Slices overlap into a steady beam.
                        Sweep(312+9*Mathf.Sin(t*190));
                        s=(.2f*Mathf.Sin(phase)+.13f*Mathf.Sin(phase*2.003f)+.09f*Mathf.Sin(phase*5.01f)+.04f*mid)*Mathf.Sin(Mathf.PI*u);
                        break;
                    case Cue.Coins:case Cue.Spill:
                        int bits=cue==Cue.Coins?3:6;
                        for(int k=0;k<bits;k++)
                        {
                            float at=k*(cue==Cue.Coins?.05f:.062f)+(cue==Cue.Spill?.012f*(k*7%3):0);
                            float hz=cue==Cue.Coins?1318*Mathf.Pow(1.12f,k):2093-k*172+(k%2)*240;
                            s+=(.17f*Mathf.Sin(turn*hz*t)+.09f*Mathf.Sin(turn*hz*2.76f*t))*Hit(at,cue==Cue.Coins?16:21);
                        }
                        break;
                    case Cue.Hen:
                        for(int k=0;k<2;k++)
                        {
                            float at=k*.13f,a=t-at;
                            if(a<0||a>.16f)continue;
                            float hz=k==0?620-900*a:830+1300*a-7000*a*a;
                            s+=(.32f*Mathf.Sin(turn*hz*a)+.21f*Mathf.Sin(turn*hz*2*a)+.13f*Mathf.Sin(turn*hz*3*a)+.12f*mid)*Mathf.Sin(Mathf.PI*a/.16f);
                        }
                        break;
                    case Cue.Guinea:
                        // The two notes of a guinea hen: buck-wheat, buck-wheat.
                        for(int k=0;k<4;k++)
                        {
                            float at=k/2*.27f+(k%2)*.09f,a=t-at,len=k%2==0?.07f:.15f;
                            if(a<0||a>len)continue;
                            float hz=k%2==0?1040:1240+2600*a;
                            s+=(.27f*Mathf.Sin(turn*hz*a)+.2f*Mathf.Sin(turn*hz*2*a+.6f)+.07f*mid)*Mathf.Sin(Mathf.PI*a/len);
                        }
                        break;
                    case Cue.Deer:
                        // A startled snort, then hooves.
                        s=mid*1.1f*Hit(0,15)*(1+.5f*Mathf.Sin(t*260));
                        for(int k=0;k<4;k++)s+=(.4f*Mathf.Sin(turn*(150-k*8)*t)+.5f*low)*Hit(.16f+k*.085f,48);
                        break;
                    case Cue.Suds:
                        // Squeak of a squeegee on glass, over a slosh.
                        Sweep(1500+900*Mathf.Sin(u*Mathf.PI)+60*Mathf.Sin(t*170));
                        s=.16f*Mathf.Sin(phase)*Mathf.Sin(Mathf.PI*u)+(low*1.6f+mid*.3f)*Hit(0,7);
                        for(int k=0;k<6;k++)s+=.1f*Mathf.Sin(turn*(500+k*170+1900*(t-k*.07f))*t)*Hit(.1f+k*.06f,60);
                        break;
                    case Cue.Throw:
                        s=(mid*.6f+low)*Mathf.Sin(Mathf.PI*u)*(1-u*.5f);
                        Sweep(260+620*u);
                        s+=.2f*Mathf.Sin(phase)*Mathf.Sin(Mathf.PI*u);
                        break;
                    case Cue.Whoosh:
                        s=(mid*.72f+low*1.1f)*Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Pow(u,.6f)),2);
                        break;
                    case Cue.Boing:
                        Sweep(170+260*Mathf.Abs(Mathf.Sin(t*34))*Mathf.Exp(-t*6)+140*u);
                        s=(.45f*Mathf.Sin(phase)+.15f*Mathf.Sin(2*phase))*Mathf.Exp(-t*7)+.5f*low*Hit(0,70);
                        break;
                    case Cue.Bell:
                        // Inharmonic partials, struck twice.
                        for(int k=0;k<2;k++)
                        {
                            float h=Hit(k*.17f,3.1f)*(k==0?1:.75f);
                            s+=(.24f*Mathf.Sin(turn*552*t)+.17f*Mathf.Sin(turn*861*t)+.12f*Mathf.Sin(turn*1313*t)+.07f*Mathf.Sin(turn*2087*t))*h;
                            s+=.25f*mid*Hit(k*.17f,80);
                        }
                        break;
                    case Cue.Thunder:
                        s=n*.8f*Hit(0,34)+low*4.2f*Hit(.02f,3.4f)*(.7f+.3f*Mathf.Sin(t*41+3*Mathf.Sin(t*13)));
                        break;
                    case Cue.Splat:
                        Sweep(90+340*Mathf.Exp(-t*32));
                        s=.5f*Mathf.Sin(phase)*Hit(0,16)+mid*.95f*Hit(0,20)+low*1.3f*Hit(.05f,18);
                        break;
                    case Cue.Corn:
                        for(int k=0;k<8;k++)
                        {
                            float at=k*.052f+.013f*(k*5%3);
                            s+=(.24f*Mathf.Sin(turn*(660+k*83%310)*t)+.4f*mid)*Hit(at,95);
                        }
                        break;
                    case Cue.Magnet:
                        Sweep(130+190*u+26*Mathf.Sin(t*62));
                        s=(.28f*Mathf.Sin(phase)+.17f*Mathf.Sin(3*phase)+.1f*Mathf.Sin(7*phase))*Mathf.Sin(Mathf.PI*u);
                        break;
                    case Cue.Shield:
                        for(int k=0;k<5;k++)
                            s+=.14f*Mathf.Sin(turn*523.25f*Mathf.Pow(1.2599f,k)*t)*Hit(k*.062f,6.5f);
                        break;
                    case Cue.Rooster:
                        // Cock-a-doodle-doo, in four notes.
                        var from=new[]{0f,.13f,.25f,.4f};var note=new[]{620f,830f,740f,960f};var hold=new[]{.1f,.1f,.13f,.5f};
                        for(int k=0;k<4;k++)
                        {
                            float a=t-from[k];
                            if(a<0||a>hold[k])continue;
                            float bend=k==3?1-.42f*Mathf.Pow(a/hold[k],2):1;
                            other+=turn*note[k]*bend/rate;
                            s+=(.25f*Mathf.Sin(other)+.18f*Mathf.Sin(2*other)+.12f*Mathf.Sin(3*other)+.06f*mid)*Mathf.Sin(Mathf.PI*Mathf.Pow(a/hold[k],.6f));
                        }
                        break;
                    case Cue.Flames:
                        s=(low*2.3f+mid*.35f)*Mathf.Min(1,t*26)*(1-u)*(1+.35f*Mathf.Sin(t*83)*Mathf.Sin(t*31));
                        Sweep(70+90*u);
                        s+=.2f*Mathf.Sin(phase)*(1-u);
                        break;
                    case Cue.Pour:
                        s=low*1.5f*Mathf.Sin(Mathf.PI*u);
                        for(int k=0;k<7;k++)s+=.13f*Mathf.Sin(turn*(240+k*36+900*(t-k*.08f))*(t-k*.08f))*Hit(k*.08f,30);
                        break;
                    case Cue.Twirl:
                        s=(mid*.6f+low*1.4f)*(.55f+.45f*Mathf.Sin(t*44))*Mathf.Sin(Mathf.PI*u);
                        Sweep(330+140*Mathf.Sin(t*44));
                        s+=.09f*Mathf.Sin(phase)*Mathf.Sin(Mathf.PI*u);
                        break;
                }
                data[i]=Mathf.Clamp(s,-.95f,.95f)*Mathf.Min(1,(span-t)*260);
            }
            var clip=AudioClip.Create("Cue "+cue,data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
    }
}
