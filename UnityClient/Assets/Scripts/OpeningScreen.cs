using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        OpeningRide openingRide;
        bool fromMovie, skipOpening, replayOpening, primed;
        float film;
        double musicStart, realStart;
        void BeginOpening()
        {
            sound.Stop();
            fromMovie=primed=skipOpening=replayOpening=false;
            film=0;
            Go(Page.Opening);
        }
        void ShowTitle(bool arrived)
        {
            openingRide?.Dispose();openingRide=null;
            backdrop.enabled=true;
            fromMovie=arrived;
            sound.EndOpening();
            Go(Page.Title);
        }
        bool ReplayPressed()
        {
            if(replayOpening || Keyboard.current?.rKey.wasPressedThisFrame==true)return true;
            foreach(var pad in Gamepad.all)if(pad.buttonWest.wasPressedThisFrame)return true;
            return false;
        }
        // Launch clicks can arrive while Unity is still displaying its splash.
        // Discard those edges instead of queuing them for the first game frame.
        bool CanSkipOpening => primed && film >= .55f;
        void AdvanceOpening()
        {
            if(CanSkipOpening && (input.Accept||input.Back||input.Pause||skipOpening))
            {
                Debug.Log($"Opening skipped at {film:F2}s by "+(skipOpening?"click":"menu input"));
                ShowTitle(false);return;
            }
            if(holdFrames>0){holdFrames--;return;}
            try
            {
                if(openingRide==null)
                {
                    openingRide=new OpeningRide();
                    openingRide.Open(roster.Courses[0]);
                    backdrop.enabled=false;
                    return; // Draw the first frame and warm the shaders before starting the clock.
                }
                if(!primed)
                {
                    musicStart=sound.Opening();
                    realStart=Time.realtimeSinceStartupAsDouble+.12;
                    primed=true;
                }
                double t=AudioSettings.dspTime-musicStart;
                double wall=Time.realtimeSinceStartupAsDouble-realStart;
                // Headless and unplugged systems can have a suspended audio clock.
                if(Math.Abs(wall-t)>.4)t=wall;
                float next=Mathf.Max(film,(float)t);
                if(next>=OpeningRide.End){ShowTitle(true);return;}
                float delta=next-film;
                film=next;
                sound.OpeningVolume(film);
                openingRide.Frame(film,delta);
            }
            catch(Exception e)
            {
                Debug.LogWarning("Opening skipped: "+e.Message);
                ShowTitle(false);
            }
        }

        void ReplayPrompt()
        {
            var button=new Rect(width-203,24,174,48);
            if(!Drawing && button.Contains(Event.current.mousePosition))
            {replayOpening=true;Event.current.Use();return;}
            Box(button,Paint(0x041535,194),24);
            Text(Gamepad.all.Count>0?"X   REPLAY":"R   REPLAY",button,20,Foam,block);
            if(fromMovie&&Age<.36f)FlagWipe(1+Age/.36f);
        }

        void FlagWipe(float p)
        {
            // Cover the transition from live cars to the matching garage illustration.
            if(!Drawing)return;
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(-12,new Vector2(width/2,450));
            float travel=width+900;
            float edge=p*travel-450;
            Box(new Rect(edge-travel-190,-1200,travel+200,3300),Ink);
            Box(new Rect(edge-39,-1200,60,3300),Sun);
            Box(new Rect(edge-78,-1200,16,3300),Teal);
            for(int r=-6;r<26;r++)
                for(int c=0;c<3;c++)
                    if((r+c)%2==0)Box(new Rect(edge-274+58*c,r*58,58,58),Foam);
            GUI.matrix=old;
        }

        void Lettering(string word,Rect rect,int size,Color face,GUIStyle style)
        {
            float x=rect.x,y=rect.y;
            rect.y+=size*.10f;
            Text(word,rect,size,Ink,style);
            for(int i=0;i<8;i++)
            {
                rect.x=x+Mathf.Cos(i*.7854f)*size*.046f;
                rect.y=y+Mathf.Sin(i*.7854f)*size*.046f;
                Text(word,rect,size,Ink,style);
            }
            rect.x=x;rect.y=y;
            Text(word,rect,size,face,style);
        }

        void Studio(float t,bool clutch)
        {
            float span=clutch?2.41f:2.73f;
            if(t<0||t>span)return;
            float enter=Mathf.Clamp01(t/.37f),exit=Mathf.Clamp01((t-span+.3f)/.3f);
            float k=(1-enter)*(1-enter)*(1-enter)+exit*exit;
            float x=clutch?width-405+900*k:425-900*k;
            float y=clutch?526:536;
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(-4,new Vector2(x,y));
            // The checkered strip peels out from under the wordmark.
            float w=(clutch?526:632)*Mathf.SmoothStep(0,1,t*2.7f);
            var stripe=GUI.matrix; var shear=Matrix4x4.identity; shear.m01=-.25f;
            GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(x,y+73,0))*
                shear;
            Box(new Rect(-w/2-5,-36,w+10,76),Ink);
            Box(new Rect(-w/2,-31,w,60),clutch?Teal:Sun);
            GUI.matrix=stripe;
            if(t>.17f)
            {
                var band=new Rect(x-282,y+44,564,55);
                Text(clutch?"GAME":"PRODUCTIONS",band,clutch?37:40,Ink,block);
                Checkers(x+(clutch?142:339),y+58,clutch?5:4);
                Checkers(x-(clutch?213:399),y+58,clutch?5:4);
            }
            if(clutch)Lettering("A",new Rect(x-40,y-155,80,68),61,Sun,block);
            Lettering(clutch?"Clutch Kick":"Chivalrous",new Rect(x-351,y-99,702,151),140,Foam,display);
            if(!clutch&&t>.31f)Lettering("presents",new Rect(x-166,y+107,332,66),56,Foam,display);
            GUI.matrix=old;
        }

        void TitleHit(float t)
        {
            float strike=t-1.46f;
            float hit=Mathf.Max(0,strike);
            float pulse=1-Mathf.Exp(-9*t)*Mathf.Cos(12*t);
            float accent=strike<0?0:Mathf.Sin(12*hit)*Mathf.Exp(-5*hit);
            float size=(.88f+.12f*Mathf.SmoothStep(0,1,t))*pulse+.25f*accent;
            float y=170+29*(1-Mathf.SmoothStep(0,1,t))+14*accent;
            var matrix=GUI.matrix;
            float glow=Mathf.Max(0,1-t*2.25f)+Mathf.Max(0,1-hit*2.45f)*(strike>=0?1:0);
            if(glow>0)
            {
                var origin=new Vector2(width*.5f,y);
                Color streak=new Color(1,.91f,.38f,.7f*glow);
                for(int j=0;j<36;j++)
                {
                    GUI.matrix=matrix;
                    GUIUtility.RotateAroundPivot(10*j,origin);
                    float length=glow*(180+j%3*57);
                    Box(new Rect(origin.x+329+100*(1-glow),y,length,3+j%4),streak);
                }
            }
            GUI.matrix=matrix;
            GUIUtility.RotateAroundPivot(-9*(1-pulse)+2*accent,new Vector2(width*.5f,y));
            Picture(logo,width*.5f,y,Mathf.Min(793,width*.54f)*size);
            GUI.matrix=matrix;
        }

        void OpeningScreen(Rect full)
        {
            if(!Drawing)
            {
                if(Event.current.button==0){skipOpening=CanSkipOpening;Event.current.Use();}
                return;
            }
            float matte=1-Mathf.SmoothStep(0,1,(film-12.5f)/1.03f);
            float edge=matte*66;
            Box(new Rect(0,full.y,width,edge-full.y),Ink);
            Box(new Rect(0,900-edge,width,edge-full.y),Ink);
            if(film<.51f)Box(full,new Color(.015f,.039f,.097f,1-Mathf.SmoothStep(0,1,film/.51f)));
            Studio(film-.46f,false);
            Studio(film-3.25f,true);
            if(CanSkipOpening && film<12.5f)
                Text(Gamepad.all.Count>0?"A   SKIP":"ESC   SKIP",new Rect(width-245,842,205,44),21,Frost,block,TextAnchor.MiddleRight);
            if(film>=OpeningRide.Reveal)TitleHit(film-OpeningRide.Reveal);
            if(film>OpeningRide.End-.36f)FlagWipe((film-OpeningRide.End+.36f)/.36f);
        }
    }
}
