using System;
using UnityEngine;

namespace SundayServiceKart
{
    // How the screens come and go, the dares that are kept between races and
    // what everybody gets praised for at the end.
    public sealed partial class ServiceKart
    {
        // Dares

        SimDares dares;
        // Bits won in this race that had never been won before.
        int newDares;
        readonly int[] courseDares=new int[SimRace.CourseCount];
        static string DaresKey(int track)=>"party-dares-"+track;
        static int Bits(int mask){int n=0;for(;mask!=0;mask&=mask-1)n++;return n;}
        int DaresWon{get{int n=0;foreach(int mask in courseDares)n+=Bits(mask);return n;}}

        void LoadDares()
        {
            for(int i=0;i<courseDares.Length;i++)courseDares[i]=PlayerPrefs.GetInt(DaresKey(i),0)&((1<<SimDares.PerCourse)-1);
        }

        void KeepDares()
        {
            newDares=0;
            if(dares==null)return;
            newDares=dares.Done&~courseDares[course];
            if(newDares==0 || testingTurns)return;
            courseDares[course]|=newDares;
            PlayerPrefs.SetInt(DaresKey(course),courseDares[course]);
            PlayerPrefs.Save();
        }

        // Three small lights, gold for a dare that has been done.
        void DarePips(int id,float x,float y,float size)
        {
            if(!Drawing)return;
            for(int n=0;n<SimDares.PerCourse;n++)
            {
                bool won=(courseDares[id]&(1<<n))!=0;
                float at=x+n*size*1.32f;
                Box(new Rect(at-size*.62f,y-size*.62f,size*1.24f,size*1.24f),Paint(0x051532,215),size*.62f);
                Box(new Rect(at-size*.42f,y-size*.42f,size*.84f,size*.84f),won?Sun:Paint(0x47628f),size*.42f);
            }
        }

        // A tick, drawn from two strokes.
        void Tick(float x,float y,float size,Color color)
        {
            if(!Drawing)return;
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(45,GUI.matrix.MultiplyPoint(new Vector3(x,y)));
            Box(new Rect(x-size*.05f,y-size*.52f,size*.19f,size*.82f),color,size*.06f);
            Box(new Rect(x-size*.34f,y+size*.11f,size*.48f,size*.19f),color,size*.06f);
            GUI.matrix=old;
        }

        void DareLine(int id,int n,Rect r,bool done,bool fresh,Color plain)
        {
            float high=r.height,mid=r.center.y;
            Box(new Rect(r.x+3,mid-high*.36f,high*.72f,high*.72f),done?Sun:Paint(0x2b4a7c),high*.36f);
            if(done)Tick(r.x+3+high*.36f,mid,high*.62f,Ink);
            Text(SimDares.Text(id,n)+(fresh?"   NEW!":""),new Rect(r.x+high*.72f+13,r.y,r.width-high*.72f-16,high),Mathf.RoundToInt(high*.76f),
                fresh?Sun:done?Teal:plain,body,TextAnchor.MiddleLeft);
        }

        // After a race: the dares of this course, and a prize for every
        // player here. It lies along the bottom, so the winner's kart stays
        // in full view however many are playing.
        SimDares.Award[] awards;
        string[] comboLines;
        void RacePraise()
        {
            if(dares==null)return;
            if(awards==null)
            {
                awards=dares.Awards();
                comboLines=Array.ConvertAll(locals,k=>k.BestCombo>0?"Best combo "+RaceHUD.Thousands(k.BestCombo):"No combo yet");
            }
            float room=width-615-44,shown=Mathf.SmoothStep(0,1,(Age-.45f)*1.9f);
            if(shown<=0)return;
            int columns=locals.Length>1?2:1,rows=(locals.Length+columns-1)/columns;
            float high=14+42+rows*62+8,x=22,y=878-high+(1-shown)*(high+60);
            Box(new Rect(x,y,room,high),Panel,22);
            float third=(room-24)/SimDares.PerCourse;
            for(int n=0;n<SimDares.PerCourse;n++)
            {
                bool fresh=(newDares&(1<<n))!=0;
                float pop=fresh?1+.16f*Mathf.Exp(-3*Mathf.Max(0,Age-1.1f-n*.25f))*Mathf.Sin(Mathf.Max(0,Age-1.1f-n*.25f)*13):1;
                var r=new Rect(x+14+third*n,y+11,third-8,36);
                var old=GUI.matrix;
                if(fresh)GUI.matrix=old*Matrix4x4.TRS(new Vector3(r.center.x*(1-pop),r.center.y*(1-pop),0),Quaternion.identity,new Vector3(pop,pop,1));
                DareLine(course,n,r,((courseDares[course]|dares.Done)&(1<<n))!=0,fresh,Frost);
                GUI.matrix=old;
            }
            float w=(room-20)/columns;
            for(int i=0;i<locals.Length;i++)
            {
                float into=Mathf.SmoothStep(0,1,(Age-.75f-i*.16f)*3);
                if(into<=0)continue;
                var k=locals[i];
                float dx=x+10+w*(i%columns)+(1-into)*40,dy=y+56+62*(i/columns);
                Box(new Rect(dx+2,dy,w-6,56),Tile,14);
                Picture(portraits[k.Id],dx+34,dy+28,58);
                Text(awards[i].Title,new Rect(dx+70,dy+1,w*.60f-70,32),28,Sun,display,TextAnchor.MiddleLeft);
                Text(awards[i].Note,new Rect(dx+70,dy+29,w*.60f-70,24),21,Foam,body,TextAnchor.MiddleLeft);
                Text(comboLines[i],new Rect(dx+w*.61f,dy,w*.39f-22,56),23,Teal,body,TextAnchor.MiddleRight);
            }
        }

        // Paper over everything when there is something to be proud of.
        bool Proud=>newDares!=0 || pb.StartsWith("NEW") || pb.EndsWith("faster!") || Array.Exists(locals,k=>k.Finished>=0 && k.Place==1);
        static readonly Color[] paper={Paint(0xffda27),Paint(0x46efd2),Paint(0xff5fae),Paint(0x49a6ff),Paint(0xff8a2a),Paint(0xa07bff)};
        void Confetti(float age)
        {
            if(!Drawing || age<0 || age>6.5f)return;
            var level=GUI.matrix;
            for(int i=0;i<90;i++)
            {
                float a=Mathf.Repeat(i*.6180339f,1),b=Mathf.Repeat(i*.7548777f,1),c=Mathf.Repeat(i*.5698403f,1);
                float t=age-b*1.6f;
                if(t<0)continue;
                float y=-40+t*(190+130*c)+18*t*t;
                if(y>930)continue;
                float x=a*(width-640)+20+36*Mathf.Sin(t*(2+c*2)+i),flip=Mathf.Cos(t*(5+4*c)+i),turn=(t*90*(b-.5f)*4+i*37)*Mathf.Deg2Rad;
                float cos=Mathf.Cos(turn),sin=Mathf.Sin(turn);
                var m=Matrix4x4.identity;
                m.m00=cos;m.m01=-sin*flip;m.m10=sin;m.m11=cos*flip;m.m03=x;m.m13=y;
                GUI.matrix=level*m;
                GUI.DrawTexture(new Rect(-9,-6,18,12),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,paper[i%paper.Length],0,2);
            }
            GUI.matrix=level;
        }

        // Screens

        // Pages slide in from the side they are on.
        Page cameFrom;
        static int Depth(Page page)
        {
            switch(page)
            {
                case Page.Title:case Page.Opening:return 0;
                case Page.Garage:case Page.Clubhouse:case Page.Settings:case Page.Online:return 1;
                case Page.Drivers:case Page.Credits:case Page.Join:case Page.Connecting:case Page.Lobby:return 2;
                case Page.Karts:return 3;
                case Page.Engine:return 4;
                case Page.Courses:return 5;
                case Page.TurnReady:return 6;
                case Page.Loading:return 7;
                default:return 8;
            }
        }
        void SlideIn()
        {
            float age=Age;
            if(age>=.26f || page==Page.Opening)return;
            float t=1-age/.26f,shift=t*t*t*110*(Depth(page)>=Depth(cameFrom)?1:-1);
            if(page==Page.Pause)GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(0,-t*t*t*90,0));
            else if(page!=Page.Finish)GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(shift,0,0));
        }

        // A chequered flag is pulled across when a race begins.
        void FlagWipe(float age,float wide,float high)
        {
            const float life=.7f;
            if(!Drawing || age<0 || age>=life)return;
            float t=Mathf.SmoothStep(0,1,age/life),edge=Mathf.Lerp(-460,wide+320,t);
            // Dark still, ahead of the flag.
            Box(new Rect(edge+210,0,Mathf.Max(0,wide-edge-210),high),Paint(0x081738));
            const float tile=75;
            for(int row=0;row*tile<high;row++)
            {
                float lean=90*Mathf.Sin(row*.55f-age*13)*.35f+row*9;
                for(int col=0;col<4;col++)
                    Box(new Rect(edge+lean+col*tile-40,row*tile,tile+1,tile+1),(row+col)%2==0?Foam:Ink);
            }
        }

        // Splats land on the title every so often. It is a paintball party.
        readonly Texture2D[] blots=new Texture2D[1];
        void TitleSplats()
        {
            if(!Drawing)return;
            if(!blots[0])blots[0]=RaceWorld.SplatMask();
            float now=Time.unscaledTime;
            for(int i=0;i<3;i++)
            {
                float beat=now/2.7f+i/3f;
                int n=Mathf.FloorToInt(beat)*3+i;
                float age=(beat-Mathf.Floor(beat))*2.7f;
                float a=Mathf.Repeat(n*.6180339f+.13f,1),b=Mathf.Repeat(n*.7548777f+.4f,1);
                // Beside the logo and the team, never on them.
                float x=a<.5f?Mathf.Lerp(60,width*.21f,a*2):Mathf.Lerp(width*.79f,width-60,a*2-1),y=Mathf.Lerp(110,560,b);
                float size=(150+90*b)*(1+.35f*Mathf.Exp(-age*14)*Mathf.Cos(age*40))*Mathf.Min(1,age*14);
                var tint=paper[Mod(n,paper.Length)];tint.a=.92f*Mathf.Clamp01((2.6f-age)*1.6f);
                float run=Mathf.Max(0,age-.5f)*16;
                GUI.DrawTexture(new Rect(x-size/2,y-size/2+run,size,size),blots[0],ScaleMode.StretchToFill,true,0,tint,0,0);
            }
        }

        // Slow beams of light behind the logo.
        void Rays(float x,float y)
        {
            if(!Drawing)return;
            var level=GUI.matrix;
            float turn=Time.unscaledTime*.09f;
            for(int i=0;i<12;i++)
            {
                float a=turn+i*Mathf.PI/6,cos=Mathf.Cos(a),sin=Mathf.Sin(a);
                var m=Matrix4x4.identity;
                m.m00=cos;m.m01=-sin;m.m10=sin;m.m11=cos;m.m03=x;m.m13=y;
                GUI.matrix=level*m;
                GUI.DrawTexture(new Rect(0,-34,760,68),RayPicture,ScaleMode.StretchToFill,true,0,new Color(1,.96f,.7f,.26f),0,0);
            }
            GUI.matrix=level;
        }
        Texture2D ray;
        Texture2D RayPicture
        {
            get
            {
                if(ray)return ray;
                const int w=128,h=64;
                var pixels=new Color32[w*h];
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    float u=(x+.5f)/w,v=Mathf.Abs((y+.5f)*2/h-1);
                    float a=Mathf.Clamp01((u-v)*7)*Mathf.Clamp01(u*5)*(1-u)*(1-u);
                    pixels[y*w+x]=new Color32(255,255,255,(byte)(255*a));
                }
                ray=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                ray.SetPixels32(pixels);ray.Apply(false,true);
                return ray;
            }
        }
    }
}
