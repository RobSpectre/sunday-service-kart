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
        PaintMarkerArt markers;
        struct PaintStand
        {
            public Transform root, marker;
            public Vector3 at;
            public Color tint;
        }
        PaintStand[] stands;
        readonly MeshFilter[] held=new MeshFilter[SimRace.GridSize];
        readonly int[] equipped=new int[SimRace.GridSize];
        readonly Vector3[] tips=new Vector3[SimRace.GridSize];
        readonly bool[] recovering=new bool[SimRace.GridSize];
        float lastPaintTime=-1;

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

            markers=new PaintMarkerArt();
            stands=new PaintStand[sim.GunPickups.Count];
            for(int i=0;i<stands.Length;i++)
            {
                var pickup=sim.GunPickups[i];
                var road=pickup.At;
                ref var stand=ref stands[i];
                stand.at=Point(road)+Vector3.up*.12f;
                stand.tint=PaintMarkerArt.Accent(pickup.Gun);
                stand.root=markers.Stand(props,pickup.Gun,glow,out stand.marker);
                stand.root.SetPositionAndRotation(stand.at,
                    Quaternion.Euler(road.Pitch*Rad,road.Yaw*Rad,road.Roll*Rad));
                stand.root.gameObject.SetActive(false);
            }
        }

        void DrawGunPickups(float detail)
        {
            // Stands stay available to the next driver in every camera.
            for(int i=0;i<stands.Length;i++)
            {
                ref var stand=ref stands[i];
                bool close=NearPlayer(stand.at,detail);
                if(stand.root.gameObject.activeSelf!=close)stand.root.gameObject.SetActive(close);
                if(!close)continue;
                float phase=sim.Time*2.7f+i*1.61f;
                float bob=Mathf.Sin(phase);
                // Rock from side to side to keep the silhouette visible
                // from the racing line, even at the far end of the straight.
                stand.marker.SetLocalPositionAndRotation(Vector3.up*(1.52f+.17f*bob),
                    Quaternion.Euler(bob*5,37*Mathf.Sin(phase*.63f),9+5*bob));
                Twinkle(stand.marker.position,stand.tint,1.28f,i);
            }
        }

        void EquipPaint(SimKart k)
        {
            int i=k.Seat, seat=localSlot[i], gun=k.Gun;
            var prop=held[i];
            var tint=paintColors[k.Id];
            if(equipped[i]!=gun)
            {
                equipped[i]=gun;
                if(gun>0)
                {
                    if(!prop)prop=held[i]=markers.Marker(props,gun);
                    else prop.sharedMesh=markers.Model(gun);
                    Scatter(shown[i]+Vector3.up*1.45f,PaintMarkerArt.Accent(gun),22);
                    if(seat>=0){audio.Tone(7);controls.Rumble(seat,.19f,.07f);}
                }
            }
            // Let both arms do the trick and the victory wave. The prop is
            // under props so it also disappears on the first parade frame.
            bool visible=k.Running && !k.Flying && gun>0 && k.Finished<0 && k.Hit<=sim.Time;
            if(prop && prop.gameObject.activeSelf!=visible)prop.gameObject.SetActive(visible);
            if(gun<=0)return;
            int age=sim.Tick-k.LastPulseTick;
            if(visible)
            {
                float pop=1-Mathf.Clamp01(age/7f);
                prop.transform.localScale=Vector3.one*.78f;
                riders[i].CarryPaint(prop.transform,pop*pop,k.AimPitch);
                tips[i]=prop.transform.TransformPoint(PaintMarkerArt.Muzzle(gun));
            }
            else tips[i]=shown[i]+Vector3.up*1.4f+Rotation(k.Motion)*Vector3.forward*1.3f;
            // Three paintballs from one pump action share a single pop.
            if(!visible || k.LastPulseTick<=paintTick)return;
            if(seat>=0)audio.JumpTone(0);
            if(!NearPlayer(tips[i],80))return;
            var forward=Quaternion.Euler(-k.AimPitch*Rad,k.Heading*Rad,0)*Vector3.forward;
            Fleck(glints,tips[i],forward*2,tint,1.12f,.13f,i);
            for(int n=-1;n<=1;n++)
                Fleck(drops,tips[i],forward*(4+k.GroundSpeed)+Vector3.up*(n+2)+
                    Vector3.Cross(Vector3.up,forward)*(n*2),tint,.24f,.19f,n+2);
        }

        void Splash(SimRound ball,Color tint)
        {
            Vector3 at=Point(ball.At);
            if(!NearPlayer(at,96))return;
            Vector3 drift=Vector3.zero;
            bool big=ball.Gun==SimRace.RPG || ball.Gun==SimRace.Plasma;
            // A wide splash can tag several drivers. Keep it at the impact
            // instead of moving it to the last person in the radius.
            bool direct=ball.Hit && !big && ball.Target>=0 && ball.Target!=ball.Passed;
            if(direct)
            {
                var kart=sim.Karts[ball.Target];
                // Keep the splat behind the bumper and away from the driver's
                // face. Let it peel off as the kart drives through the burst.
                var forward=Rotation(kart.Motion)*Vector3.forward;
                at=shown[ball.Target]+Vector3.up*1.18f-forward*(kart.Running?.73f:2.05f);
                if(!kart.Running)drift=forward*(kart.GroundSpeed*.78f);
            }
            float size=direct && sim.Karts[ball.Target].Running?1.91f:big?4:direct?3.2f:2.3f;
            Fleck(splashes,at,drift,tint,size,.58f,ball.Fired);
            int count=ball.Gun==SimRace.Shotgun?6:RaceGraphics.Fast?10:18;
            for(int i=0;i<count;i++)
            {
                float a=ball.Fired+i*2.39996f;
                Vector3 velocity=new Vector3(Mathf.Cos(a)*4,2+i%6,Mathf.Sin(a)*4);
                Fleck(drops,at,velocity+drift*.5f,tint,.17f+.071f*(i%4),.49f+.055f*(i%5),i);
            }
        }

        // Feedback follows actual tags, including the first of two racers
        // marked by one travelling ball. One chime per player per frame.
        void PaintFeedback(SimKart k)
        {
            int i=k.Seat, seat=localSlot[i];
            if(seat>=0 && k.ConfirmedAt>lastPaintTime)
            {
                audio.Tone(5);
                controls.Rumble(seat,.18f,.065f);
            }
            bool resting=k.DriverHP==0 || k.KartHP==0;
            var at=shown[i]+Vector3.up;
            if(recovering[i]!=resting)
            {
                recovering[i]=resting;
                Scatter(at,resting?charges[4]:Lime,30);
                if(seat>=0)
                {
                    audio.JumpTone(resting?3:1);
                    controls.Rumble(seat,resting?.46f:.24f,.12f);
                }
            }
            if(resting)Twinkle(at,charges[4],k.Running?1:1.68f,i);
            if(k.TaggedAt<=lastPaintTime || !NearPlayer(at,96))return;
            if(seat>=0)controls.Rumble(seat,.23f,.08f);
            for(int n=0;n<5;n++)
            {
                var side=Rotation(i+n*1.257f)*Vector3.forward;
                Fleck(glints,at+side*(k.Running?.7f:1.45f),side*3+Vector3.up*(1+n%3),
                    n%2==0?Color.white:charges[4],.64f,.32f,n);
            }
        }

        void DrawPaint(float fraction)
        {
            if(sim.Time>=0 && sim.Tick>paintTick)
            {
                foreach(var k in sim.Karts)PaintFeedback(k);
                lastPaintTime=sim.Time;
            }
            if(sim.Rounds.Count==0 && !inFlight){paintTick=sim.Tick;return;}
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
                if(ball.Ended!=0)
                {
                    if(effects && !pop && ball.Ended>paintTick &&
                        (ball.Contact || ball.Gun==SimRace.RPG || ball.Gun==SimRace.Plasma))Splash(ball,tint);
                    continue;
                }
                var from=Point(ball.From);
                var at=Vector3.Lerp(from,Point(ball.At),fraction);
                // Ease the visible bead from the glove to the authoritative
                // path. Never bend a shot toward a newly equipped marker.
                float age=sim.Tick-ball.Fired+fraction;
                if(age<2 && ball.Gun==equipped[ball.Seat])
                    at=Vector3.Lerp(tips[ball.Seat],at,Mathf.Clamp01(age*.5f));
                float size=ball.Gun==SimRace.Shotgun?.49f:ball.Gun==SimRace.RPG?1.22f:
                    ball.Gun==SimRace.Plasma?1.05f:.78f;
                if(count==airborne.Length)System.Array.Resize(ref airborne,count*2);
                airborne[count++]=new ParticleSystem.Particle {
                    position=at,startColor=tint,startSize=size,startLifetime=1,remainingLifetime=1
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
            markers?.Dispose();
            if(ballPaint)Object.Destroy(ballPaint);
            if(splashPaint)Object.Destroy(splashPaint);
            if(Splat)Object.Destroy(Splat);
        }
    }
}
