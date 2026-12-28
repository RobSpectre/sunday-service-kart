using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceHUD
    {
        Texture2D stars;
        readonly Texture2D starFace=Resources.Load<Texture2D>("UI/Station3");
        static readonly string[] palNames={"Poppy", "Biscuit", "Sprig"};
        static readonly string[] starCounts={"0/6","1/6","2/6","3/6","4/6","5/6","6/6"};

        // Empty and upcoming sockets have distinct outline weights. Filled
        // stars use the same character the racer saw in the garage.
        static Texture2D BakeStars()
        {
            const int n=96;
            var pixels=new Color32[n*n*2];
            var points=new Vector2[10];
            for(int i=0;i<points.Length;i++)
            {
                float a=i*Mathf.PI*.2f;
                points[i]=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(i%2==0?.88f:.446f);
            }
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                Vector2 p=new Vector2((x+.5f)*2/n-1,(y+.5f)*2/n-1);
                bool inside=false;
                float nearest=1;
                for(int i=0;i<points.Length;i++)
                {
                    Vector2 a=points[i],b=points[(i+1)%points.Length],v=b-a;
                    if((a.y>p.y)!=(b.y>p.y) && p.x<a.x+v.x*(p.y-a.y)/v.y)inside=!inside;
                    Vector2 toEdge=p-a-v*Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude);
                    nearest=Mathf.Min(nearest,toEdge.sqrMagnitude);
                }
                float inset=(inside?1:-1)*Mathf.Sqrt(nearest);
                if(inset<-.085f)continue;
                int at=x+y*n*2;
                pixels[at]=inset<.021f?RGB(0x869cc1):RGB(0x2b466d);
                pixels[at+n]=inset<.066f?Gold:RGB(0x624530);
            }
            return Bake(pixels,n*2,n);
        }

        void Star(int variant,float x,float y,float size)
        {
            var r=new Rect(x-size*.5f,y-size*.5f,size,size);
            if(variant==2)GUI.DrawTexture(r,starFace,ScaleMode.ScaleToFit);
            else GUI.DrawTextureWithTexCoords(r,stars,new Rect(variant*.5f,0,.5f,1));
        }

        int Device(int index)
        {
            int device=controls.ActiveDevice[index];
            return device==0?controls.Devices[index]:device;
        }

        string PaintKey(int index)
        {
            int device=Device(index);
            return device>0?(controls.Layout==2?"B":"LT"):KeyBindings.Label(device,DriveKey.Paint);
        }

        string PartyTip(int type,int index,SimKart k)
        {
            if(type==SimStation.Ramp)return "Take the ramp!";
            if(type==SimStation.Gate)return "Pick a gate!";
            if(!k.Running)return "Hop out to pop!";
            if(k.Gun==0)return "Run to a stand!";
            switch(PaintKey(index))
            {
                case "B":return "Hold B to pop!";
                case "LT":return "Hold LT to pop!";
                case "ENTER":return "Hold Enter to pop!";
                default:return "Hold "+PaintKey(index)+" to pop!";
            }
        }

        // Keep instructions in the clear strip between lap time and map.
        // The same slot ordinarily shows the next turn or a shortcut.
        bool PartyProgress(SimRace sim,SimKart k,int index,bool live,float x,float top,float center,float s)
        {
            if(sim.Stations.Length==0)return false;
            if(!stars)stars=BakeStars();
            float age=sim.Time-k.StarAt;
            bool prize=live && age>=0 && age<1.35f && k.StarStation>=0;
            bool prompt=live && !prize && k.UpcomingStation>=0 && k.Cut<0 && k.StationGap<=108 &&
                (!k.Running || !k.Aloft && sim.Stations[k.UpcomingStation].Type==SimStation.Pop);
            bool fly=prize && age<.73f;
            float y=top+96*s;
            Box(x,y-30*s,346*s,60*s,Ink,22*s);
            for(int i=0;i<sim.Stations.Length;i++)
            {
                bool onDeck=prompt && k.UpcomingStation==i;
                bool won=k.HasStar(i);
                bool arriving=prize && k.StarStation==i;
                float pulse=onDeck?4*Mathf.Sin(sim.Time*6):0;
                if(arriving)pulse=12*Mathf.Sin(Mathf.PI*Mathf.Clamp01((age-.73f)/.29f));
                int state=won?2:onDeck?1:0;
                Star(state,x+(27+43*i)*s,y,(41+pulse)*s);
            }
            Label(block,starCounts[k.Stars],x+298*s,y,26*s,k.Stars==SimRace.PartyCount?Gold:White);

            bool next = !k.Running && k.PalIndex<sim.Pals.Length && k.Cut<0;
            bool approaching = next && sim.Pals[k.PalIndex].D-k.Distance<=125 &&
                (!prompt || sim.Pals[k.PalIndex].D<sim.Stations[k.UpcomingStation].D);
            if (live && sim.Time-k.FiveAt<1.12f)
            {
                string name=palNames[sim.Pals[k.PalIndex-1].Friend];
                string tip=k.HighFives==3?"Duck parade!":name+"! "+k.HighFives+"/3";
                Label(race,tip,center,top+39*s,48*s,PartyArt.Mint,4*s);
                return true;
            }
            if (live && (!prize || age>=.22f) && approaching)
            {
                string tip=sim.Pals[k.PalIndex].Lane<0?"<  High five!":"High five!  >";
                Box(center-153*s,top,306*s,68*s,Ink,22*s);
                Label(race,tip,center,top+34*s,36*s,PartyArt.Mint);
                return true;
            }
            if(prompt)
            {
                var station=sim.Stations[k.UpcomingStation];
                bool ready=station.Type==SimStation.Pop && k.Running && k.Gun>0 && k.StationGap<=SimRace.PopRange;
                Box(center-163*s,top,326*s,68*s,Ink,22*s);
                Star(2,center-129*s,top+34*s,(45+3*Mathf.Sin(sim.Time*6))*s);
                Label(race,PartyTip(station.Type,index,k),center+24*s,top+33*s,
                    (station.Type==SimStation.Pop?30:34)*s,ready?Gold:White);
            }
            else if(prize)
            {
                float pop=Mathf.Sin(Mathf.Clamp01(age/.32f)*Mathf.PI);
                bool all=k.Stars==SimRace.PartyCount;
                float fade=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-1.08f)/.27f));
                if(fade>.14f)Label(race,all?"All six stars!":"+1 Star!",center,top+40*s,
                    (49+pop*6)*s*fade,Gold,4*s*fade);
                if(fly)
                {
                    float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.22f)/.51f));
                    float sx=Mathf.Lerp(center,x+(27+43*k.StarStation)*s,t);
                    float fy=Mathf.Lerp(top+119*s,y,t)-45*s*Mathf.Sin(t*Mathf.PI);
                    float side=Mathf.Lerp(79+pop*25,41,t)*s;
                    Star(2,sx,fy,side);
                    for(int j=0;j<4;j++)
                    {
                        float angle=j*Mathf.PI*.5f+age*3;
                        float a=sx+.63f*side*Mathf.Cos(angle),b=fy+.63f*side*Mathf.Sin(angle);
                        float reach=side*.12f*(1-t);
                        Box(a-reach,b-s,reach*2,2*s,Gold);
                        Box(a-s,b-reach,2*s,reach*2,White);
                    }
                }
            }
            return prompt||prize;
        }
    }
}
