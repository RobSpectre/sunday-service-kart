using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        readonly KartPreview[] turntables=new KartPreview[4];
        void LateUpdate()
        {
            if(page!=Page.Karts)return;
            for(int i=0;i<count;i++)
            {
                if(turntables[i]==null)turntables[i]=new KartPreview(i,count==1);
                turntables[i].Show(picks[i],selectedKarts[i],new SimSetup(0),-1);
            }
        }

        void CloseGarage()
        {
            for(int i=0;i<4;i++)
            {
                turntables[i]?.Dispose();
                turntables[i]=null;
            }
        }

        void Preview(int i,float x,float y,float height)
        {
            var preview=turntables[i];
            if(preview==null)return;
            if(Drawing)GUI.DrawTexture(new Rect(x-height*2/3,y-height*.5f,height*4/3,height),preview.Image);
        }

    }
}
