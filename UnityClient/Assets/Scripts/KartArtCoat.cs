using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // Swaps a painted model to its wet materials, and back to the original
    // livery once it is dry. Clean karts keep their shared materials.
    public sealed partial class KartArtInstance
    {
        struct CoatPart
        {
            public MeshRenderer renderer;
            public Material dry, wet;
            public Vector3 rest;
            public float wary, face, low, high;
        }

        // Splats sit on an ellipsoid around each body. Reach covers it from
        // the far bumper, and ease holds paint on a high head for longer.
        struct CoatForm
        {
            public Vector3 centre, size;
            public float reach, ease;
        }
        static readonly CoatForm Shell = new CoatForm {
            centre=new Vector3(0,.82f,0), size=new Vector3(.95f,.62f,1.55f), reach=3.7f, ease=1 };
        static readonly CoatForm Suit = new CoatForm {
            centre=new Vector3(0,.35f,0), size=new Vector3(.5f,.75f,.42f), reach=2.7f, ease=1.7f };

        static readonly CoatForm Plane = new CoatForm {
            centre=new Vector3(0,1.9f,-.5f), size=new Vector3(1.5f,.9f,2.4f), reach=4.6f, ease=1 };

        static readonly int SpotId=Shader.PropertyToID("_CoatSpot"), PaintId=Shader.PropertyToID("_CoatPaint"),
            AgeId=Shader.PropertyToID("_CoatAge"), RestId=Shader.PropertyToID("_CoatRest"),
            BodyId=Shader.PropertyToID("_CoatBody"), ScaleId=Shader.PropertyToID("_CoatScale");
        static readonly Vector4[] spots=new Vector4[PaintCoat.Layers], paints=new Vector4[PaintCoat.Layers],
            ages=new Vector4[PaintCoat.Layers];
        static MaterialPropertyBlock coatBlock;
        readonly List<CoatPart> coatParts=new List<CoatPart>();
        bool wetShown;

        internal static Material WetPaint(Material dry)
        {
            var wet=new Material(dry) {name=dry.name+" wet",enableInstancing=false};
            bool finish=dry.IsKeywordEnabled("KART_FINISH");
            wet.DisableKeyword("KART_FINISH");
            wet.EnableKeyword(finish?"KART_COAT_FINISH":"KART_COAT");
            return wet;
        }

        internal void AddCoat(MeshRenderer renderer,Material wet,Vector3 rest,string joint)
        {
            var bounds=renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
            coatParts.Add(new CoatPart {
                renderer=renderer,dry=renderer.sharedMaterial,wet=wet,rest=rest,
                wary=joint=="wheel"?.85f:joint=="head"?1:0,face=joint=="head"?.24f:-9,
                low=rest.y+bounds.min.y,high=rest.y+bounds.max.y
            });
        }

        // A fitted wing shares the paint of the wheels.
        void AddCoat(MeshRenderer renderer)
        {
            foreach(var part in coatParts)
            {
                if(part.dry!=renderer.sharedMaterial)continue;
                coatParts.Add(new CoatPart {renderer=renderer,dry=part.dry,wet=part.wet,face=-9,low=part.low,high=part.high});
                return;
            }
        }

        internal void ShowCoat(bool on)
        {
            if(wetShown==on)return;
            wetShown=on;
            foreach(var part in coatParts)part.renderer.sharedMaterial=on?part.wet:part.dry;
        }

        internal void ShowDriverCoat(bool on)=>driver.ShowCoat(on);
        internal void PaintDriver(PaintCoat coat,Color[] colors)=>driver.Wear(coat,colors,Suit);
        internal void PaintBody(PaintCoat coat,Color[] colors)=>Wear(coat,colors,Shell);
        internal void PaintAircraft(PaintCoat coat,Color[] colors)=>Wear(coat,colors,Plane);

        // Blocks change on a hit or when a colour has gone. The shader ages
        // every layer from the race clock in between.
        void Wear(PaintCoat coat,Color[] colors,CoatForm form)
        {
            for(int i=0;i<PaintCoat.Layers;i++)
            {
                spots[i]=paints[i]=ages[i]=Vector4.zero;
                // Two colours are plenty at 720p.
                if(i>=coat.Count || RaceGraphics.Fast && i<coat.Count-2)continue;
                var l=coat.Wet[i];
                var at=form.centre+Vector3.Scale(form.size,new Vector3(l.X,l.Y,l.Z));
                spots[i]=new Vector4(at.x,at.y,at.z,.34f+form.reach*Mathf.Pow(l.Amount,2.2f));
                // Leave room for the other colours underneath.
                bool over=false;
                for(int j=0;j<i;j++)over|=coat.Wet[j].Paint!=l.Paint;
                Vector4 tint=colors[l.Paint].linear;
                tint.w=1.15f*l.Amount-(over?.72f:.3f);
                paints[i]=tint;
                ages[i]=new Vector4(l.At,l.Life,i%2,0);
            }
            float low=float.MaxValue,high=float.MinValue;
            foreach(var part in coatParts){low=Mathf.Min(low,part.low);high=Mathf.Max(high,part.high);}
            if(coatBlock==null)coatBlock=new MaterialPropertyBlock();
            foreach(var part in coatParts)
            {
                // Keep the brake light's own values.
                part.renderer.GetPropertyBlock(coatBlock);
                coatBlock.SetVectorArray(SpotId,spots);
                coatBlock.SetVectorArray(PaintId,paints);
                coatBlock.SetVectorArray(AgeId,ages);
                coatBlock.SetVector(RestId,new Vector4(part.rest.x,part.rest.y,part.rest.z,form.ease));
                coatBlock.SetVector(BodyId,new Vector4(low,Mathf.Max(.1f,high-low),part.wary,part.face));
                coatBlock.SetVector(ScaleId,part.renderer.transform.localScale);
                part.renderer.SetPropertyBlock(coatBlock);
            }
            ShowCoat(coat.Count>0);
        }
    }
}
