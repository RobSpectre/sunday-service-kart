using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        OpeningRide openingRide;
        float openingTime;
        void StartOpening()
        {
            try
            {
                openingRide=new OpeningRide();
                openingRide.Open(roster.Courses[0]);
                backdrop.enabled=false;
                openingTime=0;
                Go(Page.Opening);
                sound.MenuMusic();
            }
            catch(Exception ex)
            {
                Debug.LogWarning("Opening unavailable: "+ex.Message);
                EndOpening();
            }
        }
        void EndOpening()
        {
            openingRide?.Dispose();
            openingRide=null;
            backdrop.enabled=true;
            Go(Page.Title);
        }
        void UpdateOpening()
        {
            // Awake runs during startup. Don't let loading or a shader stall skip a shot.
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            openingTime+=dt;
            if(openingTime>=OpeningRide.End || input.Accept || input.Back || input.Pause ||
               Keyboard.current?.anyKey.wasPressedThisFrame==true || Mouse.current?.leftButton.wasPressedThisFrame==true)
            {
                EndOpening();return;
            }
            openingRide.Frame(openingTime,dt);
        }
        void DrawOpening()
        {
            float t=openingTime;
            float bars=38*(1-Mathf.Clamp01(t-OpeningRide.Reveal));
            Box(new Rect(0,0,width,bars),Ink);
            Box(new Rect(0,900-bars,width,bars),Ink);
            if(t>OpeningRide.Reveal)
            {
                float entry=Mathf.Clamp01((t-OpeningRide.Reveal)*1.6f);
                float y=Mathf.Lerp(-320,145,Mathf.SmoothStep(0,1,entry));
                Picture(logo,width/2,y,707);
                Box(new Rect(width/2-237,y+138,474,60),Ink,29);
                Text("PAINTBALL PARTY",new Rect(width/2-230,y+138,460,60),34,Sun,block);
            }
            Box(new Rect(width-288,799,235,54),Panel,20);
            Text("PRESS TO SKIP",new Rect(width-280,799,219,54),22,Foam,block);
        }
    }
}
