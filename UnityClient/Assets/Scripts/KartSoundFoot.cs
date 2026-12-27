using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class KartSound
    {
        // Shoes landing, sliding along the road and tumbling through a roll.
        readonly AudioClip[] shoes={ Shoes(0),Shoes(1),Shoes(2) };
        public void Foot(int kind,float volume)=>fx.PlayOneShot(shoes[kind],volume);

        static AudioClip Shoes(int kind)
        {
            const int rate=24000;
            float span=kind==0?.16f:kind==1?.5f:.4f;
            var samples=new float[(int)(span*rate)];
            var dice=new System.Random(77+kind);
            float low=0,band=0,pulse=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,u=t/span,n=(float)dice.NextDouble()*2-1,sound;
                low+=(n-low)*(kind==2?.05f+.16f*Mathf.Sin(Mathf.PI*u):.19f);
                band+=(low-band)*.045f;
                float air=low-band;
                if(kind==0)
                {
                    pulse+=2*Mathf.PI*(74+90*Mathf.Exp(-60*t))/rate;
                    sound=.6f*Mathf.Sin(pulse)*Mathf.Exp(-31*t)+.5f*air*Mathf.Exp(-48*t);
                }
                else if(kind==1)sound=1.05f*air*(1-u)*(.8f+.2f*Mathf.Sin(170*t));
                else
                {
                    // One soft whoosh, then a pat as the feet come down.
                    pulse+=2*Mathf.PI*92/rate;
                    float pat=Mathf.Max(0,t-.31f);
                    sound=1.5f*air*Mathf.Sin(Mathf.PI*Mathf.Min(1,u*1.25f))+(pat>0?.42f*Mathf.Sin(pulse)*Mathf.Exp(-60*pat):0);
                }
                samples[i]=Mathf.Clamp(sound,-.9f,.9f)*Mathf.Min(1,Mathf.Min(t*700,(span-t)*160));
            }
            var clip=AudioClip.Create("Shoes "+kind,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
