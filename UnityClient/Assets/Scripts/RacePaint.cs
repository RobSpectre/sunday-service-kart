using UnityEngine;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // Drops and splashes are shared. A split party race also needs a
        // private flight layer so nobody shoots through a friend's balloon.
        ParticleSystem[] paintballs;
        ParticleSystem drops, splashes;
        bool inFlight;
        Material ballPaint, splashPaint;
        internal Texture2D Splat { get; private set; }
        readonly Color[] paintColors = new Color[SimRace.DriverCount];
        internal Color PaintColor(int id) => paintColors[id];
        ParticleSystem.Particle[] airborne = new ParticleSystem.Particle[32];
        int paintTick = -1;

        // The same rounded lobes and scattered dots identify paint on the
        // track and next to the action button. Tint at draw time per driver.
        static Texture2D SplatMask()
        {
            const int size = 128;
            var pixels = new Color32[size*size];
            void Dab(float x,float y,float radius)
            {
                int left = Mathf.Max(0,Mathf.FloorToInt(x-radius));
                int bottom = Mathf.Max(0,Mathf.FloorToInt(y-radius));
                for(int v=bottom;v<size && v<=y+radius;v++)
                for(int u=left;u<size && u<=x+radius;u++)
                    if((u-x)*(u-x)+(v-y)*(v-y)<=radius*radius)
                        pixels[v*size+u] = Color.white;
            }
            Dab(64,64,31);
            for(int i=0;i<9;i++)
            {
                float angle = i*2*Mathf.PI/9;
                float dx = Mathf.Cos(angle), dy = Mathf.Sin(angle);
                float reach = 39+(i*7)%13;
                for(int r=20;r<reach;r++)
                    Dab(64+dx*r,64+dy*r,6+.34f*(reach-r));
                Dab(64+dx*reach,64+dy*reach,8+i%4);
                if(i%2==0)Dab(64+dx*56-dy*18,64+dy*56+dx*18,4+i%3);
            }
            var image = new Texture2D(size,size,TextureFormat.RGBA32,true) {
                name="Paint splat",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            image.SetPixels32(pixels);
            image.Apply(true,true);
            return image;
        }

        void PreparePaint(Roster roster)
        {
            for(int i=0;i<paintColors.Length;i++)
            {
                int hex=roster.Drivers[i].Color;
                paintColors[i]=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            }
            Splat=SplatMask();
            ballPaint=new Material(glintPaint);
            ballPaint.SetFloat("_Shape",2);
            splashPaint=new Material(glintPaint){mainTexture=Splat};
            splashPaint.SetFloat("_Shape",3);
            paintballs=new ParticleSystem[sim.Stations.Length==0?1:local.Length];
            for(int i=0;i<paintballs.Length;i++)
            {
                var pool=paintballs[i]=ItemLayer(ballPaint,false);
                pool.name="Flying paintballs";
                if(paintballs.Length>1)pool.gameObject.layer=27+i;
                var size=pool.sizeOverLifetime;size.enabled=false;
                var fade=pool.colorOverLifetime;fade.enabled=false;
            }
            drops=ItemLayer(ballPaint,true);
            drops.name="Paint drops";
            splashes=ItemLayer(splashPaint,false);
            splashes.name="Paint splashes";
        }

        void Splash(SimRound ball,Color tint)
        {
            Vector3 at=Point(ball.At);
            if(!NearPlayer(at,96))return;
            Vector3 drift=Vector3.zero;
            if(ball.Hit)
            {
                var kart=sim.Karts[ball.Target];
                // Keep the splat behind the bumper and away from the driver's
                // face. Let it peel off as the kart drives through the burst.
                var forward=Rotation(kart.Motion)*Vector3.forward;
                at=shown[ball.Target]+Vector3.up*1.18f-forward*2.05f;
                drift=forward*(kart.GroundSpeed*.78f);
            }
            Fleck(splashes,at,drift,tint,ball.Hit?3.2f:2.3f,.58f,ball.Fired);
            int count=RaceGraphics.Fast?10:18;
            for(int i=0;i<count;i++)
            {
                float a=ball.Fired+i*2.39996f;
                Vector3 velocity=new Vector3(Mathf.Cos(a)*4,2+i%6,Mathf.Sin(a)*4);
                Fleck(drops,at,velocity+drift*.5f,tint,.17f+.071f*(i%4),.49f+.055f*(i%5),i);
            }
            if(ball.Hit && localSlot[ball.Seat]>=0)
            {
                audio.Tone(5);
                controls.Rumble(localSlot[ball.Seat],.18f,.065f);
            }
        }

        void DrawPaint(float fraction)
        {
            if(sim.Rounds.Count==0 && !inFlight)return;
            inFlight=false;
            for(int i=0;i<paintballs.Length;i++)DrawShots(i,fraction);
            paintTick=sim.Tick;
        }

        void DrawShots(int view,float fraction)
        {
            int count=0;
            foreach(var ball in sim.Rounds)
            {
                bool pop=ball.AimStation>=0;
                if(pop && localSlot[ball.Seat]!=view)continue;
                bool effects=pop || view==0;
                var tint=paintColors[sim.Karts[ball.Seat].Id];
                if(effects && ball.Fired>paintTick && localSlot[ball.Seat]>=0)audio.JumpTone(0);
                if(ball.Ended!=0)
                {
                    if(effects && !pop && ball.Contact && ball.Ended>paintTick)Splash(ball,tint);
                    continue;
                }
                var from=Point(ball.From);
                var at=Vector3.Lerp(from,Point(ball.At),fraction);
                if(count==airborne.Length)System.Array.Resize(ref airborne,count*2);
                airborne[count++]=new ParticleSystem.Particle {
                    position=at,startColor=tint,startSize=.78f,startLifetime=1,remainingLifetime=1
                };
                if(effects && sim.Tick>paintTick && NearPlayer(at,75))
                {
                    if(pop)Fleck(starShine[view],from,Vector3.zero,PartyArt.Gold,.57f,.2f,ball.Fired);
                    else Fleck(drops,from,Vector3.zero,tint,.22f,.15f,ball.Fired);
                }
            }
            paintballs[view].SetParticles(airborne,count);
            inFlight|=count>0;
        }

        void DisposePaint()
        {
            if(ballPaint)Object.Destroy(ballPaint);
            if(splashPaint)Object.Destroy(splashPaint);
            if(Splat)Object.Destroy(Splat);
        }
    }
}
