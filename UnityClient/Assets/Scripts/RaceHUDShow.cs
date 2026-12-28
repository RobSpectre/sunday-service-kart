using UnityEngine;
using Object = UnityEngine.Object;

namespace SundayServiceKart
{
    // The louder half of the display: comic words over the road, prize
    // pictures, the purse, paint on the driver and soap on the lens.
    sealed partial class RaceHUD
    {
        static readonly Color Coral = RGB(0xff6a5c), Pink = RGB(0xff5fae);
        Texture2D burst, foam;
        // What each view showed last, to tell what has just changed.
        readonly int[] seenCoins = { -1, -1, -1, -1 }, seenPlace = new int[4], seenLap = new int[4], seenItem = { -1, -1, -1, -1 };
        readonly float[] coinsAt = { -9, -9, -9, -9 }, placeAt = { -9, -9, -9, -9 }, lapAt = { -9, -9, -9, -9 }, itemAt = { -9, -9, -9, -9 };
        readonly bool[] climbed = new bool[4];
        readonly float[] smeared = new float[4];
        readonly string[] bonusText = new string[SimKart.CoinLimit+1];
        readonly float[] bonusOf = new float[SimKart.CoinLimit+1];
        static readonly string[] Lost = Series(41,n=>"-"+n), Drag = Series(101,n=>n==0?"":"-"+n+"%");

        void DisposeShow()
        {
            if(pointer)Object.Destroy(pointer);
        }

        // Grow from nothing, past full size and back.
        static float Spring(float age, float span) => age<=0?0:age>=span?1:
            1+Mathf.Exp(-7*age/span)*-Mathf.Cos(9*age/span);

        static Matrix4x4 Grow(float scale, Vector2 at, float tilt=0) => Rotate(scale*Mathf.Cos(tilt),scale*Mathf.Sin(tilt),at);

        // A jagged balloon for comic words, white inside a dark rim.
        static Texture2D BakeBurst()
        {
            const int w=256,h=160;
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                float u=(x+.5f)*2/w-1,v=(y+.5f)*2/h-1;
                float a=Mathf.Atan2(v,u)/(2*Mathf.PI)*15;
                int n=Mathf.FloorToInt(a);
                float tooth=Mathf.Abs(2*(a-n)-1);
                float tip=.86f+.13f*Mathf.Sin(((n%15+15)%15)*2.4f);
                float next=.86f+.13f*Mathf.Sin((((n+1)%15+15)%15)*2.4f);
                float reach=Mathf.Lerp(.66f,a-n<.5f?tip:next,tooth);
                float inset=reach-Mathf.Sqrt(u*u+v*v);
                if(inset<0)continue;
                pixels[y*w+x]=inset<.075f?(Color32)Ink:new Color32(255,255,255,(byte)Mathf.Clamp(inset*2400-120,120,255));
            }
            return Bake(pixels,w,h);
        }

        internal void ComicWords(SimRace sim, int index, Rect pane, float s)
        {
            if(world.Words.Count==0)return;
            var camera=world.View(index);
            foreach(var word in world.Words)
            {
                float age=sim.Time-word.Born;
                if(age<0 || age>=RaceWorld.WordLife)continue;
                var at=camera.WorldToViewportPoint(word.At);
                if(at.z<2 || at.z>70)continue;
                float x=pane.x+at.x*pane.width,y=pane.yMax-at.y*pane.height-(20+34*age)*s;
                // Inside the picture and clear of the panels round its edge.
                if(x<pane.x-60*s || x>pane.xMax+60*s || y<pane.y || y>pane.yMax)continue;
                x=Mathf.Clamp(x,pane.x+150*s,pane.xMax-150*s);
                y=Mathf.Clamp(y,pane.y+150*s,pane.yMax-230*s);
                float size=Mathf.Clamp(15/at.z,.5f,1.05f)*Mathf.Max(.1f,Spring(age,.3f))*Mathf.Clamp01((RaceWorld.WordLife-age)*7);
                if(size<.05f)continue;
                float tilt=((word.Text.Length*7+(int)(word.Born*60))%5-2)*.055f;
                float wide=(118+17*word.Text.Length)*s,high=132*s;
                var old=Grow(size,new Vector2(x,y),tilt);
                GUI.DrawTexture(new Rect(x-wide/2,y-high/2,wide,high),burst,ScaleMode.StretchToFill,true,0,word.Tint,0,0);
                Label(race,word.Text,x,y,44*s,White,4*s,wide*.74f);
                GUI.matrix=old;
            }
        }

        // The purse, and the speed it is worth.
        void Purse(SimRace sim, SimKart k, int index, float x, float top, float s)
        {
            int coins=k.Coins;
            if(seenCoins[index]<0 || sim.Time<coinsAt[index]-1)seenCoins[index]=coins;
            if(coins>seenCoins[index])coinsAt[index]=sim.Time;
            seenCoins[index]=coins;
            float gained=sim.Time-coinsAt[index],lost=sim.Time-k.CoinsLostAt;
            bool full=coins>=SimKart.CoinLimit,dropped=lost>=0 && lost<1.1f && k.CoinsLost>0;
            float shake=dropped?7*Mathf.Sin(lost*52)*Mathf.Exp(-lost*7)*s:0;
            Tag(x-11*s+shake,top,133*s,59*s,dropped && lost<.3f?Color.Lerp(Coral,Ink,lost/.3f):Ink);
            float hop=gained>=0 && gained<.26f?Mathf.Sin(gained/.26f*Mathf.PI):0;
            float r=(20+5*hop)*s,cx=x+24*s+shake,cy=top+(29-6*hop)*s;
            Box(cx-r,cy-r,2*r,2*r,RGB(0xe08a08),r);
            Box(cx-r*.84f,cy-r*.9f,r*1.68f,r*1.7f,Gold,r*.84f);
            Star(2,cx,cy,r*1.25f);
            float bonus=k.CoinBonus(coins);
            Label(block,Number(coins),x+80*s+shake,top+(coins>0?20:28)*s,(28+6*hop)*s,dropped?Coral:full?Gold:White);
            if(coins>0)
            {
                if(bonusText[coins]==null || bonusOf[coins]!=bonus)
                {
                    bonusOf[coins]=bonus;
                    bonusText[coins]="+"+(bonus*100).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"%";
                }
                Label(condensed,bonusText[coins],x+79*s+shake,top+44*s,23*s,full?Gold:Mint,0,66*s);
            }
            if(dropped)
            {
                float fall=lost*lost*46*s;
                var old=Grow(Mathf.Clamp01((1.1f-lost)*5)*(1+.5f*Mathf.Exp(-lost*9)),new Vector2(x+146*s,top+34*s+fall));
                Label(block,Lost[Mathf.Min(k.CoinsLost,40)],x+146*s,top+34*s+fall,34*s,Coral,3*s);
                GUI.matrix=old;
            }
        }

        // How far the panels below have to move down for the paint row.
        float PaintRow(SimRace sim, SimKart k, int index)
        {
            float to=k.PaintOn>=.5f && !k.Piloting && k.Finished<0?1:0;
            smeared[index]=Mathf.MoveTowards(smeared[index],to,Time.unscaledDeltaTime*6);
            return smeared[index]*35;
        }

        void PaintLoad(SimRace sim, SimKart k, float x, float y, float s, float room)
        {
            if(room<30)return;
            float hit=sim.Time-k.TaggedAt,pop=hit>=0 && hit<.4f?Mathf.Sin(hit/.4f*Mathf.PI):0;
            float size=(34+12*pop)*s;
            GUI.DrawTexture(new Rect(x+25*s-size/2,y-size/2,size,size),world.Splat,ScaleMode.StretchToFill,true,0,Pink,0,0);
            Label(condensed,"Paint",x+72*s,y,27*s,White);
            Box(x+113*s,y-9*s,157*s,18*s,Navy,7*s);
            float fill=Mathf.Clamp01(k.PaintOn/SimRace.PaintFull)*157*s;
            Box(x+113*s,y-9*s,Mathf.Max(14*s,fill),18*s,Pink,7*s);
            Label(block,Drag[Mathf.Clamp(Mathf.RoundToInt((1-k.PaintDrag)*100),0,100)],x+308*s,y,21*s,Pink,0,68*s);
        }

        void Position(SimRace sim, SimKart k, int index, float x, float bottom, float s)
        {
            if(seenPlace[index]==0 || sim.Time<placeAt[index]-1 || sim.Time<1){seenPlace[index]=k.Place;placeAt[index]=-9;}
            if(k.Place!=seenPlace[index])
            {
                climbed[index]=k.Place<seenPlace[index];
                placeAt[index]=sim.Time;
                seenPlace[index]=k.Place;
            }
            float age=sim.Time-placeAt[index],kick=age>=0 && age<.5f?Mathf.Exp(-age*9):0;
            Color place=k.Place==1?Gold:White;
            if(kick>.02f)place=Color.Lerp(place,climbed[index]?Mint:Coral,Mathf.Min(1,kick*1.6f));
            var pivot=new Vector2(x+70*s,bottom-60*s);
            var old=Grow(1+(climbed[index]?.38f:-.2f)*kick,pivot,(climbed[index]?-.1f:.06f)*kick);
            Label(race,Number(k.Place),x+(k.Place>9?75:49)*s,bottom-68*s,153*s,place,7*s);
            float beside=x+(k.Place>9?194:141)*s;
            Label(race,Ordinal(k.Place),beside,bottom-103*s,48*s,place,4*s);
            Label(condensed,"/"+Number(sim.Teams?(sim.Karts.Length+1)/2:sim.Karts.Length),beside,bottom-48*s,34*s,White,3*s);
            GUI.matrix=old;
        }

        // A ribbon across the view when a lap begins.
        bool LapBanner(SimRace sim, SimKart k, int index, Rect pane, float s)
        {
            if(seenLap[index]==0 || k.Lap<seenLap[index] || sim.Time<lapAt[index]-1){seenLap[index]=k.Lap;lapAt[index]=-9;}
            if(k.Lap>seenLap[index]){seenLap[index]=k.Lap;lapAt[index]=sim.Time;}
            bool last=k.Lap==SimRace.Laps;
            float age=sim.Time-lapAt[index],life=last?2:1.3f;
            if(age<0 || age>=life || k.Finished>=0)return false;
            float into=1-Mathf.Pow(1-Mathf.Clamp01(age/.28f),3),away=Mathf.Pow(Mathf.Clamp01((age-life+.26f)/.26f),2);
            float slide=(into-1+away)*pane.width*.9f;
            float x=pane.center.x,y=pane.y+pane.height*.27f,w=(last?540:380)*s,h=(last?98:78)*s;
            // Off one side and out of the other, but never into the next view.
            GUI.BeginGroup(pane);
            float gx=x-pane.x+slide,gy=y-pane.y;
            Tag(gx-w/2-14*s,gy-h/2+10*s,w+28*s,h,last?RGB(0xa92a10):Navy);
            Tag(gx-w/2,gy-h/2,w,h,last?Gold:Ink);
            GUI.EndGroup();
            if(Mathf.Abs(slide)<pane.width*.24f)
                Label(race,last?"FINAL LAP!":LapLabels[k.Lap],x+slide,y,(last?66+5*Mathf.Sin(age*12):50)*s,last?Ink:Gold);
            return true;
        }

        // Picture, name and button in one box. The picture stands out of it.
        void PrizeFace(SimRace sim, SimKart k, int index, float x, float y, float s, string key, string sub)
        {
            bool rolling=k.Ready>sim.Time;
            int face=rolling?SimRace.ReelFace(sim.Tick/5,k.Lap):k.Item;
            int shown=rolling?-2:k.Item;
            if(shown!=seenItem[index]){seenItem[index]=shown;itemAt[index]=sim.Time;}
            float age=sim.Time-itemAt[index];
            var at=new Vector2(x+50*s,y+30*s);
            float bob=rolling?7*Mathf.Abs(Mathf.Sin(sim.Tick*.31f)):3*Mathf.Sin(sim.Time*4);
            float grow=rolling?.86f:Mathf.Max(.2f,Spring(age,.42f));
            if(!rolling && age<.5f)
            {
                float ring=Mathf.Clamp01(age/.5f),r=(42+46*ring)*s;
                var glow=Gold;glow.a=.75f*(1-ring);
                GUI.DrawTexture(new Rect(at.x-r,at.y-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,glow,7*s*(1-ring)+1,r);
            }
            Box(x+7*s,y+7*s,86*s,68*s,Navy,17*s);
            Picture(face,at.x,at.y-bob*s,112*s*grow,rolling?0:.05f*Mathf.Sin(sim.Time*2.7f));
            Label(race,SimRace.ItemNames[face],x+212*s,y+25*s,31*s,rolling?Mint:White,0,218*s);
            if(rolling)
            {
                Label(condensed,"Mixing…",x+212*s,y+58*s,25*s,Gold);
                return;
            }
            float cap=key.Length>3?66:46;
            Box(x+108*s,y+43*s,cap*s,30*s,Gold,10*s);
            Label(block,key,x+(108+cap/2)*s,y+57*s,(key.Length>3?14:20)*s,Ink);
            Label(condensed,sub,x+(cap+216)*s-(cap/2)*s,y+58*s,25*s,Gold,0,(208-cap)*s);
        }

        void Picture(int type, float x, float y, float size, float tilt=0)
        {
            var picture=PrizeIcons.Of(type);
            if(!picture || size<2)return;
            var old=tilt==0?GUI.matrix:Rotate(Mathf.Cos(tilt),Mathf.Sin(tilt),new Vector2(x,y));
            // One dark copy underneath lifts it off a busy road.
            GUI.DrawTexture(new Rect(x-size/2,y-size/2+size*.045f,size,size),picture,ScaleMode.StretchToFill,true,0,new Color(0,.02f,.1f,.6f),0,0);
            GUI.DrawTexture(new Rect(x-size/2,y-size/2,size,size),picture);
            GUI.matrix=old;
        }

        // On hands and knees there is one thing to do.
        void CrawlHint(SimRace sim, SimKart k, int index, float center, float right, float bottom, float s)
        {
            var p=k.ParkedPose;
            float dx=p.X-k.X,dz=p.Z-k.Z,far=Mathf.Sqrt(dx*dx+dz*dz);
            int device=Device(index);
            string key=device>0?"A":device==Controls.Arrows?"SHIFT":"SPACE";
            bool there=sim.AtKart(k);
            float x=right-334*s,y=bottom-84*s;
            float beat=Mathf.Repeat(sim.Time*3.6f,1),press=beat<.35f?1:0;
            Box(x,y,334*s,82*s,Ink,24*s);
            Box(x+10*s,y+(14+4*press)*s,104*s,54*s,Navy,16*s);
            Box(x+10*s,y+(8+6*press)*s,104*s,52*s,press>0?White:Mint,16*s);
            Label(block,key,x+62*s,y+(33+6*press)*s,(key.Length>1?21:30)*s,Ink);
            Label(race,there?"Climb in!":"Tap to scramble",x+222*s,y+24*s,29*s,White,0,206*s);
            Box(x+126*s,y+50*s,192*s,14*s,Navy,6*s);
            if(k.Scramble>.03f)Box(x+126*s,y+50*s,Mathf.Max(12*s,192*s*k.Scramble),14*s,Color.Lerp(Mint,Gold,k.Scramble),6*s);
            // Which way, and how far.
            Box(center-166*s,bottom-121*s,332*s,52*s,Ink,18*s);
            float turn=Mathf.DeltaAngle(k.Heading*Mathf.Rad2Deg,Mathf.Atan2(dx,dz)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            var at=new Vector2(center-128*s,bottom-95*s);
            var old=Rotate(Mathf.Cos(turn),Mathf.Sin(turn),at);
            float size=54*s;
            GUI.DrawTexture(new Rect(at.x-size/2,at.y-size/2,size,size),Pointer,ScaleMode.StretchToFill);
            GUI.matrix=old;
            Label(condensed,there?"Hop back in!":captions.Shortcut.Show(Mathf.CeilToInt(far),"Crawl to your kart  "," m"),center+26*s,bottom-96*s,27*s,there?Gold:White,0,262*s);
        }

        Texture2D pointer;
        Texture2D Pointer => pointer?pointer:pointer=Arrow(Mint,new Vector2(48,14),new Vector2(48,78),
            new Vector2(22,52),new Vector2(48,78),new Vector2(74,52));

        // Soap over the whole view, thin in the middle. One pull of a
        // squeegee takes it off at the end.
        void Suds(SimRace sim, SimKart k, Rect pane, float s)
        {
            float left=k.SudsUntil-sim.Time;
            if(left<=0 || left>SimRace.Suds+.01f)return;
            float wipe=1-Mathf.Clamp01(left/.5f);
            wipe=wipe*wipe*(3-2*wipe);
            float into=Mathf.Clamp01((SimRace.Suds-left)*8);
            float cut=wipe*1.12f-.06f,from=Mathf.Clamp01(cut);
            float drip=(1-left/SimRace.Suds)*.06f;
            var before=GUI.color;
            GUI.color=new Color(1,1,1,.93f*into);
            // A narrow view gets the outer parts of the picture, or its
            // bubbles would be eggs.
            float half=Mathf.Min(.5f,pane.width/pane.height*.28f);
            for(int side=0;side<2;side++)
            {
                float a=Mathf.Max(from,side*.5f),b=side*.5f+.5f;
                if(a>=b)continue;
                float u=side==0?a*2*half:1-(1-a)*2*half,v=side==0?b*2*half:1-(1-b)*2*half;
                GUI.DrawTextureWithTexCoords(new Rect(pane.x+a*pane.width,pane.y,(b-a)*pane.width,pane.height),foam,new Rect(u,drip,v-u,.94f));
            }
            GUI.color=before;
            if(wipe<=0 || wipe>=1)return;
            float x=pane.x+cut*pane.width;
            GUI.BeginGroup(pane);
            float gx=x-pane.x;
            Box(gx-9*s,-20*s,18*s,pane.height+40*s,Ink,8*s);
            Box(gx-5*s,-20*s,8*s,pane.height+40*s,RGB(0x49eaff),4*s);
            Box(gx-34*s,pane.height*.5f-9*s,34*s,18*s,Ink,7*s);
            Box(gx-190*s,pane.height*.5f-13*s,165*s,26*s,Ink,12*s);
            Box(gx-186*s,pane.height*.5f-9*s,157*s,18*s,Gold,8*s);
            GUI.EndGroup();
        }

        static Texture2D BakeFoam()
        {
            const int w=512,h=288;
            var pixels=new Color32[w*h];
            uint dice=77;
            float Roll(){dice^=dice<<13;dice^=dice>>17;dice^=dice<<5;return (dice&0xffffff)/16777216f;}
            for(int n=0;n<760;n++)
            {
                float x=Roll()*w,y=Roll()*h;
                float u=x*2/w-1,v=y*2/h-1,edge=Mathf.Clamp01(u*u*.8f+v*v*.72f);
                // Few and small where the road is.
                if(Roll()>edge*1.15f+.05f)continue;
                float r=(4+17*Roll()*Roll())*(.35f+edge);
                int y0=Mathf.Max(0,(int)(y-r)),y1=Mathf.Min(h-1,(int)(y+r)+1);
                int x0=Mathf.Max(0,(int)(x-r)),x1=Mathf.Min(w-1,(int)(x+r)+1);
                for(int j=y0;j<=y1;j++)
                for(int i=x0;i<=x1;i++)
                {
                    float a=(i-x)/r,b=(j-y)/r,d=Mathf.Sqrt(a*a+b*b);
                    if(d>1)continue;
                    float glint=Mathf.Clamp01(1-3.4f*Mathf.Sqrt((a+.36f)*(a+.36f)+(b-.4f)*(b-.4f)));
                    float solid=Mathf.Clamp01(.34f+.5f*edge+.42f*d*d*d+glint)*Mathf.Clamp01((1-d)*r);
                    var old=pixels[j*w+i];
                    float keep=old.a/255f*(1-solid),all=solid+keep;
                    var mine=Color.Lerp(RGB(0xd9f7ff),White,Mathf.Max(glint,1-d));
                    if(all<=0)continue;
                    var mix=(mine*solid+(Color)old*keep)/all;
                    mix.a=all;
                    pixels[j*w+i]=mix;
                }
            }
            return Bake(pixels,w,h);
        }
    }
}
