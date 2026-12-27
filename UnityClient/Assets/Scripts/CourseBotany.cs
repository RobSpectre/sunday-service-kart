using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // One shared, opaque wind material. No per-plant transforms, animators
    // or frame updates. Each district can be culled per split-screen camera.
    sealed partial class CourseScenery
    {
        readonly Material foliage;
        readonly System.Random gardenRandom;
        float Pick(float low,float high)=>low+(float)gardenRandom.NextDouble()*(high-low);

        enum Species { Cottonwood, Poplar, Flower, Shrub, Ivy, Cedar }
        struct Seed
        {
            public Species species;
            public Vector3 foot, forward;
            public float size;
            public int tint;
        }
        readonly List<Seed> planting=new List<Seed>();

        // District scenery and the audience use 'rand' for layout. Cosmetic
        // detail never consumes that stream or moves a building or a spectator.
        void Plant(Species species,float x,float y,float z,float size,int tint)
        {
            planting.Add(new Seed {
                species=species, foot=origin+bearing*V(x,y,z),
                forward=bearing*Vector3.forward, size=size, tint=tint
            });
        }

        void BakePlanting(string name)
        {
            foreach(var s in planting)
            {
                Color32 tint=Tint(s.tint);
                switch(s.species)
                {
                    case Species.Flower: Blossom(s.foot,s.forward,s.size,tint);break;
                    case Species.Ivy: Ivy(s.foot,s.forward,s.size,tint);break;
                    case Species.Shrub: Shrub(s.foot,s.size,tint);break;
                    case Species.Cedar: Cedar(s.foot,s.size,tint);break;
                    default: Crown(s.foot,s.size,tint,s.species==Species.Poplar);break;
                }
            }
            planting.Clear();
            if(vertices.Count==0)return;
            PlaceMesh(FinishMesh(name),root,Vector3.zero,foliage);
        }

        void HangingBasket(int color)
        {
            Beam(Ink,V(0,3.2f,0),V(0,3.2f,1.1f),.092f);
            Beam(Ink,V(0,2.63f,0),V(0,3.2f,.73f),.066f);
            foreach(int s in Both)
                Beam(Navy,V(0,3.2f,1.1f),V(.45f*s,2.49f,1.1f),.034f);
            Ring(0x51314b,0,2.05f,1.1f,.27f,.27f,.4f,1.95f,12);
            Ring(Gold,0,2.43f,1.1f,.55f,.55f,.084f,1,12);
            Plant(Species.Shrub,0,2.48f,1.1f,.44f,0x358566);
            for(int n=0;n<5;n++)
            {
                var p=Radial(n*Tau/5)*.34f;
                Plant(Species.Ivy,p.x,2.55f,1.1f+p.z,.79f,0x3eb587);
                Plant(Species.Flower,p.x,2.55f,1.1f+p.z,.34f,n%2==0?color:Cream);
            }
        }

        static Vector3 Radial(float phase)=>V(Mathf.Cos(phase),0,Mathf.Sin(phase));
        static Color32 Mix(Color32 c,int color,float t)=>Color32.Lerp(c,Tint(color),t);

        // Alpha stores the amount of sway, from rigid roots to springy tips.
        void Bud(Vector3 p,Vector3 normal,Color32 tint,byte wind)
        {
            tint.a=wind;
            vertices.Add(p);normals.Add(normal);colors.Add(tint);
        }
        void Triangle(int a,int b,int c)
        {
            faces.Add(a);faces.Add(b);faces.Add(c);
        }
        void Twig(Vector3 a,Vector3 b,float bottom,float top,Color32 tint,int sides=6,
            byte rootWind=0,byte tipWind=0)
        {
            var axis=(b-a).normalized;
            var u=Vector3.Cross(axis,Mathf.Abs(axis.x)>.85f?Vector3.forward:Vector3.right).normalized;
            var v=Vector3.Cross(u,axis);
            int start=vertices.Count;
            for(int j=0;j<sides;j++)
            {
                var radial=Radial(j*Tau/sides);
                var normal=u*radial.x+v*radial.z;
                var bark=Mix(tint,0x371c35,j%3==0?.23f:.04f);
                Bud(a+normal*bottom,normal,bark,rootWind);
                Bud(b+normal*top,normal,tint,tipWind);
                int i=start+j*2,k=start+(j+1)%sides*2;
                Triangle(i,i+1,k+1);Triangle(i,k+1,k);
            }
        }

        // A folded blade, not a camera-facing sprite. A raised midrib gives
        // each half a different light response as it turns past the camera.
        void Leaf(Vector3 p,Vector3 tip,Vector3 width,Vector3 normal,Color32 baseTint,
            Color32 edge,byte bend,byte wind)
        {
            var mid=Vector3.Lerp(p,tip,.54f);
            int i=vertices.Count;
            byte half=(byte)((bend+wind)/2);
            var color=Color32.Lerp(baseTint,edge,.75f);
            Bud(p,normal,baseTint,bend);
            Bud(mid+width,normal,color,half);
            if(lightCourse)
            {
                // Keep the outline, tint gradient and wind without a midrib.
                Bud(mid-width,normal,color,half);
                Bud(tip,normal,edge,wind);
                Triangle(i,i+1,i+2);Triangle(i+2,i+1,i+3);
                return;
            }
            Bud(mid+normal*width.magnitude*.43f,normal,edge,half);
            Bud(mid-width,normal,Mix(color,0x28214a,.14f),half);
            Bud(tip,normal,edge,wind);
            Triangle(i,i+1,i+2);Triangle(i+2,i+1,i+4);
            Triangle(i,i+2,i+3);Triangle(i+3,i+2,i+4);
        }

        // Layer irregular, vertically graded masses. Lobes use shared ring
        // vertices to retain soft normals on the outside of the silhouette.
        void Lobe(Vector3 p,Vector3 radii,Color32 tint,byte wind,int n=9,int rows=5)
        {
            var dark=Mix(tint,0x152f39,.48f);
            var sun=Mix(tint,0xffec75,.24f);
            float twist=Pick(0,Tau);
            int bottom=vertices.Count;
            Bud(p-Vector3.up*radii.y,Vector3.down,dark,(byte)(wind/2));
            for(int row=1;row<rows;row++)
            {
                float latitude=Mathf.PI*(row/(float)rows-.5f);
                float y=Mathf.Sin(latitude),r=Mathf.Cos(latitude);
                int start=vertices.Count;
                for(int j=0;j<n;j++)
                {
                    var d=Radial(j*Tau/n+twist+.185f*row)*r;
                    d.y=y;
                    var q=Vector3.Scale(d,radii)*Pick(.89f,1.11f);
                    var normal=V(d.x/radii.x,d.y/radii.y,d.z/radii.z).normalized;
                    var shade=Color32.Lerp(dark,sun,.58f+y*.48f+Pick(-.12f,.12f));
                    Bud(p+q,normal,shade,(byte)(wind*(.77f+.23f*y)));
                    int i=start+j,k=start+(j+1)%n;
                    if(row==1)Triangle(bottom,i,k);
                    else {Triangle(i-n,i,k);Triangle(i-n,k,k-n);}
                }
            }
            int top=vertices.Count;
            Bud(p+Vector3.up*radii.y,Vector3.up,sun,wind);
            for(int j=0;j<n;j++)Triangle(top-n+j,top,top-n+(j+1)%n);
        }

        void Crown(Vector3 p,float h,Color32 tint,bool column)
        {
            float phase=Pick(0,Tau);
            var bark=Tint(id==6||id==9?0x956145:0x754334);
            var up=Vector3.up*h;
            var fork=p+up*.31f;
            var lean=Radial(phase)*(.034f*h);
            // Keep each trunk and silhouette at the same station. Only
            // touch gardenRandom, never the stream used to place solids.
            if(lightCourse)
            {
                Twig(p-Vector3.up*.51f,p+up*.8f,h*.063f,h*.018f,bark,6);
                var canopy=column?V(.16f,.36f,.16f):V(.34f,.28f,.34f);
                Lobe(p+up*.65f+lean,h*canopy,tint,135,7,4);
                Lobe(p+up*.82f-lean,h*canopy*.67f,Mix(tint,0xfcd34d,.15f),172,6,3);
                return;
            }
            Twig(p-Vector3.up*.51f,fork,h*.063f,h*.037f,bark,10);
            Twig(fork,fork+up*.47f+lean,h*.04f,h*.016f,bark,8);
            for(int i=0;i<5;i++)
                Twig(p+up*.09f,p+Radial(phase+i*1.257f)*h*.127f-Vector3.up*.28f,
                    .042f*h,.024f*h,bark,5);

            // Narrow windbreaks and broad, open-grown crowns have different
            // branching patterns. Keep the fork inside its collision trunk.
            var size=column?V(.113f,.245f,.106f):V(.215f,.196f,.233f);
            Lobe(p+up*.77f+lean,h*size,tint,172,11,7);
            int limbs=column?6:8;
            for(int j=0;j<limbs;j++)
            {
                float f=j/(float)limbs;
                var dir=Radial(phase+2.4f*j);
                var elbow=fork+dir*(h*(column?.051f:.125f))+up*(.025f+.31f*f);
                var center=elbow+dir*(h*(column?.032f:.112f))+up*(.123f+.051f*f);
                Twig(fork+up*(f*.28f),elbow,.023f*h,.016f*h,bark);
                Twig(elbow,center,.016f*h,.006f*h,bark,5,0,37);
                float scale=h*Pick(.65f,.96f);
                var bough=Mix(tint,0xfcd34d,.14f*f);
                Lobe(center,size*scale,bough,125,8,5);
                // Clusters of sunlit leaves break up the outer edge.
                var edge=center+dir*size.x*scale*.78f+up*.035f;
                Lobe(edge,size*(scale*.45f),bough,170,6,4);
                for(int k=0;k<3;k++)
                {
                    var side=Radial(phase+2.4f*j+Pick(-1.3f,1.3f));
                    var across=V(-side.z,0,side.x);
                    var tip=edge+side*(scale*.104f)+up*Pick(.008f,.09f);
                    Leaf(edge,tip,across*(.037f*scale),Vector3.up,bough,
                        Mix(tint,0xfbf497,.28f),113,219);
                }
            }
        }

        void Cedar(Vector3 p,float h,Color32 tint)
        {
            var up=Vector3.up*h;
            var bark=Tint(0x864933);
            Twig(p-Vector3.up*.38f,p+up*.86f,h*.054f,h*.008f,bark,7);
            if(lightCourse)
            {
                for(int tier=0;tier<3;tier++)
                {
                    float width=.28f-.06f*tier;
                    Lobe(p+up*(.27f+.26f*tier),V(width,.25f,width)*h,tint,108,6,3);
                }
                return;
            }
            float phase=Pick(0,Tau);
            for(int tier=0;tier<5;tier++)
            {
                float f=tier*.17f;
                var start=p+up*(.08f+f);
                float spread=(.29f-.28f*f)*h;
                var green=Mix(tint,0xcfd05a,.31f*f);
                for(int side=0;side<4;side++)
                {
                    var outward=Radial(phase+side*Tau/4+tier*2.4f);
                    var tip=start+outward*spread*Pick(.61f,.94f)+up*Pick(.043f,.108f);
                    Twig(start,tip,.018f*h,.008f*h,bark,4,0,37);
                    Lobe(Vector3.Lerp(start,tip,.72f),V(spread*.64f,h*.14f,spread*.61f),green,88,6,4);
                }
                Lobe(start+up*.135f,V(spread*.63f,h*.16f,spread*.63f),green,124,7,4);
            }
        }

        void Shrub(Vector3 p,float size,Color32 tint)
        {
            if(lightCourse)
            {
                Lobe(p+Vector3.up*size*.36f,V(1.05f,.75f,.85f)*size,tint,78,5,3);
                return;
            }
            Lobe(p+Vector3.up*size*.36f,V(1,.75f,.73f)*size,tint,78,10,6);
            for(int j=0;j<8;j++)
            {
                var dir=Radial(j*2.4f);
                var foot=p+dir*(size*.68f)+Vector3.up*(size*.34f);
                Lobe(foot,V(.42f,Pick(.3f,.62f),.4f)*size,tint,97,6,4);
                var tip=foot+dir*size*.62f+Vector3.up*(size*Pick(.19f,.78f));
                Leaf(foot,tip,V(-dir.z,0,dir.x)*size*.219f,Vector3.up,
                    tint,Mix(tint,0xffe76e,.43f),80,145);
            }
        }

        void Ivy(Vector3 p,Vector3 forward,float length,Color32 tint)
        {
            float phase=Pick(0,Tau);
            var side=Vector3.Cross(Vector3.up,forward);
            int links=Mathf.CeilToInt(length/(lightCourse?.44f:.25f));
            var last=p;
            for(int j=1;j<=links;j++)
            {
                float f=j/(float)links;
                var next=p+forward*(.21f+.09f*Mathf.Cos(phase+j))+
                    side*(.114f*Mathf.Sin(phase+j))-Vector3.up*(f*length);
                Twig(last,next,.038f,.032f,tint,lightCourse?3:4,(byte)(143*(j-1)/links),(byte)(143*f));
                var offset=side*((j%2==0?1:-1)*(.47f-.25f*f));
                Leaf(next,next+offset-Vector3.up*.29f,Vector3.up*.196f,forward,
                    tint,Mix(tint,0xbcff7e,.35f),(byte)(143*f),178);
                last=next;
            }
        }

        void Blossom(Vector3 p,Vector3 forward,float height,Color32 tint)
        {
            bool sunflower=height>1;
            var side=Vector3.Cross(Vector3.up,forward);
            var head=p+Vector3.up*height+side*Pick(-.11f,.11f);
            var stem=Tint(0x458036);
            float radius=Mathf.Clamp(height*.3f,.154f,.37f);
            Twig(p-Vector3.up*.125f,head,radius*.101f,radius*.076f,stem,lightCourse?3:5,0,108);
            foreach(int s in Both)
            {
                var a=Vector3.Lerp(p,head,s<0?.39f:.62f);
                Leaf(a,a+(side*s+Vector3.up*.53f)*radius*1.49f,forward*(radius*.55f),
                    Vector3.up,stem,Tint(0x9ac83b),51,124);
            }

            var face=(forward+Vector3.up*(sunflower?.28f:1.12f)+side*Pick(-.77f,.77f)).normalized;
            var x=Vector3.Cross(Vector3.up,face).normalized;
            var y=Vector3.Cross(face,x);
            int petals=lightCourse?(sunflower?9:5):(sunflower?14:8);
            var sun=Mix(tint,0xffffb9,.38f);
            var inner=sunflower?Tint(0xea7721):Mix(tint,0xa43439,.34f);
            var center=Mix(tint,0xffb520,.83f);
            if(sunflower)center=Tint(0x723521);
            int start=vertices.Count;
            Bud(head+face*radius*.33f,face,center,108);
            for(int j=0;j<petals;j++)
            {
                float a=j*Tau/petals;
                var dir=x*Mathf.Cos(a)+y*Mathf.Sin(a);
                var edge=head+dir*radius*.46f+face*radius*.115f;
                Bud(edge,face,Mix(center,0xfc9716,.27f),108);
                Triangle(start,start+1+j,start+1+(j+1)%petals);
            }
            for(int j=0;j<petals;j++)
            {
                float a=(j+.5f)*Tau/petals;
                var dir=x*Mathf.Cos(a)+y*Mathf.Sin(a);
                var across=Vector3.Cross(face,dir);
                var tip=head+dir*radius*Pick(.91f,1.17f)+face*radius*Pick(-.19f,.25f);
                Leaf(head,tip,across*radius*(lightCourse?.48f:sunflower?.198f:.334f),face,
                    inner,j%2==0?sun:tint,108,119);
            }
        }

        void Tuft(Vector3 p,float size,int tint,bool reeds)
        {
            float phase=Pick(0,Tau);
            int blades=lightCourse?(reeds?6:4):(reeds?10:7);
            var middle=Tint(tint);
            var dark=Mix(middle,0x163623,.61f);
            for(int j=0;j<blades;j++)
            {
                var side=Radial(phase+j*2.4f);
                var rootPoint=p+side*(size*Pick(.06f,.44f))-Vector3.up*.16f;
                var tip=rootPoint+(Vector3.up*Pick(.65f,1.23f)+side*Pick(.09f,reeds?.29f:.79f))*size;
                var color=Mix(middle,0xffed6d,Pick(.12f,.62f));
                var width=V(-side.z,0,side.x)*size*(reeds?.076f:.145f);
                Leaf(rootPoint,tip,width,(side+Vector3.up).normalized,dark,color,0,159);
                if(!reeds||j%4!=0)continue;
                var end=tip+Vector3.up*.39f;
                Twig(rootPoint,end,.022f,.017f,dark,4,0,158);
                Twig(end-Vector3.up*.32f,end,.058f,.042f,Tint(0x8f4624),6,156,158);
            }
        }

        // Keep decorative root systems away from both sides of hairpins,
        // entrances to shortcuts, barn doors, banks and the station platform.
        void PlantRoadsides()
        {
            var exclusion=new Dictionary<Vector2Int,List<Vector3>>();
            foreach(var p in sim.Track.Path)Mark(exclusion,p.X,p.Z,10.25f);
            foreach(var cut in sim.Track.Cuts)foreach(var p in cut.Path)Mark(exclusion,p.X,p.Z,5.4f);
            foreach(var craft in sim.Aircraft)foreach(var c in sim.Clearing(craft,false))Mark(exclusion,c.X,c.Z,c.Radius);
            foreach(var actor in cast)Mark(exclusion,actor.centre.x,actor.centre.z,1.45f);
            for(int branch=-1;branch<sim.Track.Cuts.Length;branch++)
            {
                var cut=branch<0?null:sim.Track.Cuts[branch];
                float start=cut?.Start??0,span=cut==null?sim.Length:cut.End-cut.Start;
                int strips=Mathf.CeilToInt(span/82);
                for(int k=0;k<strips;k++)
                {
                    float at=start+k*span/strips;
                    int groups=Prairie?23:id==8?13:Greenbelt(at)?10:6;
                    if(lightCourse)groups=(groups+2)/3;
                    foreach(int side in Both)
                    {
                        if(branch<0)ShadeTree(at+32+side*14,side);
                        for(int n=0;n<groups;n++)
                        {
                            float d=at+(n+Pick(.18f,.82f))*span/(strips*groups);
                            if(id==6&&side==1&&d>1300&&d<1465)continue;
                            bool reeds=branch<0&&id==6&&Bank(d)==side;
                            float lane=branch>=0?7.8f:reeds?15.9f:Pick(12.4f,14.4f);
                            var road=sim.Sample(d,lane*side,branch);
                            if(BridgeView(d,road.Z,2)||id==14&&d>2170&&d<2330&&side==-1)continue;
                            var p=V(road.X,road.Y,road.Z);
                            if(Touches(exclusion,p,1.34f)||sim.SolidAt(p.x,p.y,p.z,1.41f))continue;
                            if(Prairie&&Touches(water,p,1.6f)||!reeds&&!sim.DryLand(p.x,p.z))continue;
                            // No ornamental beds down the assembly line.
                            if(id==8&&d>2490&&d<2940)continue;
                            bool town=branch<0&&(id==4&&d<943||id==1&&d<800||id==0&&d>1800&&d<2500);
                            if(town&&n%3!=0)continue;
                            bool city=town||!(Prairie||reeds||id==8);
                            if(city&&Pick(0,1)<.38f)continue;
                            var forward=V(-side*road.DZ,-side*Mathf.Tan(road.Roll),side*road.DX);
                            var along=V(road.DX,road.Grade,road.DZ);
                            if(branch>=0||reeds)p.y=sim.Track.Ground(p.x,p.z)-.12f;
                            if(city)Garden(p,along,forward);
                            else Meadow(p,along,forward,reeds);
                        }
                    }
                    BakePlanting("Garden "+branch+" / "+k);
                }
            }
        }

        void ShadeTree(float d,int side)
        {
            bool park=id==3&&side==1&&d>430&&d<1230||id==6&&side==-1&&d<2100||
                id==9&&side==-1&&d<1570||id==11&&side==1&&d<1590||Greenbelt(d);
            if(!park&&!Prairie)return;
            if(id==12)return;
            if(id==0&&d>1300&&d<2575||id==1&&d<800||id==4&&d<1030||id==5&&d<330)return;
            // Keep a clear approach to Santa Fe Depot, Exploration Place and
            // the refinery. Their outer walls can stand well beyond the trees.
            if(id==4&&side==1&&Mathf.Abs(d-2824)<36||id==6&&side==-1&&Mathf.Abs(d-992)<36||
                id==11&&side==1&&Mathf.Abs(d-373)<36)return;
            if(!Frame(d,side,22,5.6f)||sim.SolidAt(origin.x,origin.y,origin.z,3.8f)||
                !sim.DryLand(origin.x,origin.z))return;
            // These larger trees use the same fixed trunk colliders as those
            // further back. Heights and locations never depend on art detail.
            int tint=id==6?0xf79727:id==11?0xe5753b:id==3?0x277c72:
                id==5?0x818b43:id==1?0x9ea43a:side==1?0x539342:0x408258;
            Tree(0,0,side<0?11.5f:13.6f,tint);
        }

        void Garden(Vector3 p,Vector3 along,Vector3 forward)
        {
            // Curved beds set into the pavement, low enough to drive through.
            const int points=14;
            int start=vertices.Count;
            var top=Tint(AfterDark?0xa1abc6:id==2?0xffcca4:0xe6d4b4);
            var wall=Tint(AfterDark?0x494261:id==2?0x9f5935:0x918578);
            var soil=Tint(0x4d3024);
            Bud(p+Vector3.up*.092f,Vector3.up,soil,0);
            for(int j=0;j<points;j++)
            {
                bool end=j<7;
                var u=Radial((j%7)*Mathf.PI/6+(end?0:Mathf.PI));
                var dir=forward*u.x+along*u.z;
                var center=p+along*(end?1.56f:-1.56f);
                var rim=center+dir*.65f;
                Bud(rim-Vector3.up*.26f,dir,wall,0);
                Bud(rim+Vector3.up*.17f,dir,wall,0);
                Bud(rim+Vector3.up*.17f,Vector3.up,top,0);
                Bud(center+dir*.53f+Vector3.up*.16f,Vector3.up,top,0);
                Bud(center+dir*.53f+Vector3.up*.16f,Vector3.up,soil,0);
                int a=start+1+j*5,b=start+1+((j+1)%points)*5;
                Triangle(a,b,b+1);Triangle(a,b+1,a+1);
                Triangle(a+2,b+2,b+3);Triangle(a+2,b+3,a+3);
                Triangle(a+4,b+4,start);
            }
            int color=id==7?0x66aa98:id==3?0x247961:id==6?0x7b8930:0x308356;
            int petal=id==7?0x89d7d0:id==3||id==10?0xff51c6:
                id==6?0xff9822:id==11?0xf85349:Pick(0,1)<.5f?0xffdf43:0xfd8096;
            for(int j=-2;j<=2;j++)
            {
                var rootPoint=p+along*(j*.78f)+Vector3.up*.09f;
                float h=.61f-.048f*j*j+Pick(-.05f,.05f);
                Shrub(rootPoint,h,Tint(color));
                Blossom(rootPoint+forward*.24f,forward,h+.191f,Tint(j%2==0?petal:Cream));
                Tuft(rootPoint-forward*.15f,h+.12f,color,false);
            }
        }

        void Meadow(Vector3 p,Vector3 along,Vector3 forward,bool reeds)
        {
            int color=id==12?(Pick(0,1)<.46f?0xaaa133:0x728b31):id==5?0xbe9334:id==4?0x9ba334:id==1?0xb1962a:
                reeds?0x71892c:Pick(0,1)<.39f?0xa4bd30:0x559942;
            int clumps=id==8?3:reeds?5:6;
            float size=Pick(.54f,.92f)*(id==8||id==12?.72f:reeds?1.28f:1);
            for(int j=0;j<clumps;j++)
            {
                var foot=p+along*Pick(-1.47f,1.47f)+forward*Pick(-.52f,.52f);
                Tuft(foot,size*Pick(.82f,1.24f),color,reeds);
            }
            if(reeds||id==8||Pick(0,1)>.43f)return;
            int petals=id==0||id==4||id==12?0xffcb1a:id==5?0xff6041:0xc892ff;
            for(int j=-1;j<=1;j++)
                Blossom(p+along*(j*.43f)+forward*Pick(-.24f,.4f),forward,
                    Pick(.53f,.95f),Tint(j==0?Cream:petals));
        }
    }
}
