using UnityEngine;

namespace SundayServiceKart
{
    // Far clip belongs to the camera, but Unity's built-in linear fog is
    // global. Override it only during this seat's render, then restore it
    // before the next camera starts, including render-to-texture views.
    public sealed class RaceSight : MonoBehaviour
    {
        // Keep coins and prize crates at the normal draw distance when an
        // on-foot weapon extends the far clip for rivals and cover.
        internal const int PickupLayer = 26;
        Camera view;
        float normalRange, weaponRange, fadeStart, fadeEnd, previousStart, previousEnd;
        bool applied, farView;

        internal void Configure(Camera camera,float range)
        {
            Restore();
            view=camera;
            view.farClipPlane=normalRange=range;
            var distances=new float[32];
            if(RaceGraphics.Fast)distances[PickupLayer]=range;
            view.layerCullDistances=distances;
            weaponRange=0;
            farView=false;
            enabled=false;
        }

        internal void SetReach(float reach,bool farCamera=false)
        {
            if(reach==weaponRange && farView==farCamera)return;
            Restore();
            weaponRange=reach;
            farView=farCamera;
            float near=RenderSettings.fogStartDistance, far=RenderSettings.fogEndDistance;
            // Reach starts at the muzzle. Allow for the longest shoulder
            // camera offset, including the extra setback in portrait panes.
            float sight=reach+(farView?21:15);
            bool extend=reach>0 && sight>Mathf.Lerp(near,far,.25f);
            if(extend)
            {
                // Keep at least 75% target contrast at maximum weapon range.
                float margin=Mathf.Clamp(sight*.11f,24,64);
                fadeStart=Mathf.Max(near,sight-margin/3);
                fadeEnd=Mathf.Max(far,sight+margin);
            }
            view.farClipPlane=extend ? Mathf.Max(normalRange,fadeEnd+8) : normalRange;
            enabled=extend;
            if(RaceGraphics.Stats)
                Debug.Log($"Sight {view.name} • reach {reach} m • clip {view.farClipPlane:F0} m • fog {(extend?fadeStart:near):F0}–{(extend?fadeEnd:far):F0} m");
        }

        void OnPreCull()
        {
            if(!enabled || applied)return;
            previousStart=RenderSettings.fogStartDistance;
            previousEnd=RenderSettings.fogEndDistance;
            RenderSettings.fogEndDistance=fadeEnd;
            RenderSettings.fogStartDistance=fadeStart;
            applied=true;
        }

        void OnPostRender()=>Restore();
        void OnDisable()=>Restore();

        void Restore()
        {
            if(!applied)return;
            RenderSettings.fogStartDistance=previousStart;
            RenderSettings.fogEndDistance=previousEnd;
            applied=false;
        }
    }
}
