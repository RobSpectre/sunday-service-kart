using UnityEngine;
using UnityEngine.Rendering;

namespace SundayServiceKart
{
    sealed partial class RaceWorld
    {
        // A single world-space particle pool serves every vehicle and camera.
        readonly float[] smokeBudget=new float[SimRace.DriverCount];
        readonly int[] smokeSeed=new int[SimRace.DriverCount];
        readonly Vector3[] smokeLast=new Vector3[SimRace.DriverCount];
        readonly bool[] smoking=new bool[SimRace.DriverCount];
        readonly float[] spinView=new float[4];
        readonly int[] previousDonuts=new int[4];
        ParticleSystem tireSmoke;
        Material smokePaint;

        void PrepareSmoke()
        {
            var root=Parent(new GameObject("Tire smoke"),props);
            tireSmoke=root.gameObject.AddComponent<ParticleSystem>();
            tireSmoke.Stop();
            var main=tireSmoke.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=1632;
            main.startSpeed=0;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var shape=tireSmoke.shape;shape.enabled=false;
            var emission=tireSmoke.emission;emission.enabled=false;
            var growth=tireSmoke.sizeOverLifetime;growth.enabled=true;
            growth.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.42f,1,1.54f));
            var fade=tireSmoke.colorOverLifetime;fade.enabled=true;
            var plume=new Gradient();
            plume.SetKeys(new[]{
                new GradientColorKey(new Color(.76f,.78f,.87f),0),
                new GradientColorKey(Color.white,.33f),
                new GradientColorKey(new Color(.85f,.91f,1),1)},
                new[]{new GradientAlphaKey(.66f,0),new GradientAlphaKey(.86f,.12f),
                    new GradientAlphaKey(.44f,.56f),new GradientAlphaKey(0,1)});
            fade.color=plume;
            var view=tireSmoke.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial=smokePaint=new Material(Resources.Load<Shader>("KartSmoke"));
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.renderMode=ParticleSystemRenderMode.Billboard;
            tireSmoke.Play();
        }

        void SmokeTires(SimKart k,Vector3 center,Quaternion body,Vector2 axle,float dt)
        {
            if(dt<=0)return;
            int seat=k.Seat;
            bool grounded=!k.Running && k.Air<=0 && !k.Rail && k.Wall==0 && !k.OnRamp && k.Finished<0;
            bool spin=k.Burnout||k.ReverseEntry;
            float strength=k.Burnout?.79f+.21f*k.BurnCharge:k.ReverseEntry?.64f+.36f*Mathf.Clamp01(k.EntryAngle/90):
                k.Slide!=0?.34f+.088f*k.Level:k.Braking&&k.Speed>30?.19f:0;
            if(!grounded || strength<=0)
            {
                smoking[seat]=false;
                smokeBudget[seat]=0;
                return;
            }
            // Cover the full sweep between rendered poses even on split screens.
            // Never draw a stripe across a reset or the first frame of a slide.
            var sweep=smokeLast[seat]-center;
            if(!smoking[seat] || sweep.sqrMagnitude>100)sweep=Vector3.zero;
            smokeLast[seat]=center;
            smoking[seat]=true;
            float rate=k.ReverseEntry?169:k.Burnout?134:119;
            smokeBudget[seat]=Mathf.Min(16,smokeBudget[seat]+dt*rate*strength);
            float count=smokeBudget[seat];
            while(smokeBudget[seat]>=1)
            {
                smokeBudget[seat]-=1;
                int n=smokeSeed[seat]++;
                int side=(n&1)==0?-1:1;
                float phase=n*2.39996f,dither=Mathf.Sin(phase*1.58f);
                var foot=body*new Vector3(side*axle.x,.19f,axle.y);
                var discharge=body*new Vector3(side*(1.27f+.91f*Mathf.Sin(phase)),
                    0,-1.6f-1.07f*Mathf.Cos(phase));
                // Quick wisps at the patch, then a larger rolling cloud that
                // carries away from the wheel, leaving the cockpit visible.
                bool cloud=(n&2)!=0;
                float alpha=(spin?.46f:.33f)+.08f*dither;
                tireSmoke.Emit(new ParticleSystem.EmitParams{
                    position=center+foot+discharge*.055f+sweep*(smokeBudget[seat]/count),
                    velocity=discharge*(cloud?1.26f:.85f)+Vector3.up*((cloud?1.36f:.68f)+.44f*dither),
                    startSize=(spin?(cloud?3.68f:2.16f):cloud?2.7f:1.67f)+.44f*Mathf.Sin(phase),
                    startLifetime=(k.Burnout?1.98f:k.ReverseEntry?1.41f:.97f)+(cloud?.27f:-.24f)+.21f*dither,
                    rotation=phase*Rad,angularVelocity=85*dither,
                    startColor=k.Offroad?new Color(.79f,.56f,.31f,alpha):new Color(.96f,.98f,1,alpha)
                },1);
            }
        }
    }
}
