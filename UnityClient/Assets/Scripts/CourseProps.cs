using System;
using UnityEngine;

namespace SundayServiceKart
{
    // The trackside kit. Every piece is drawn in a local frame with its feet
    // at y=0 and its face towards +Z, into the shared vertex buffers.
    sealed partial class CourseScenery
    {
        const int Leafy=0x5fa83c, Hay=0xf0bb3e, Red=0xe23b34, Sky=0x35a7e0, Plum=0x7c4bd0, Paper=0xf4ead2;
        const int Wood=0xa9693f, Tar=0x2b2f45, Lime=0x8fd13f, Sand=0xd9b778;
        static readonly int[] Bright={Red,Gold,0x1fb5a8,Sky,Plum,Coral,Lime,Pink};
        static int Any(int[] colors,int n)=>colors[(n%colors.Length+colors.Length)%colors.Length];

        void At(float x,float z,float yaw,Action make,float lift=0)
        {
            var home=origin;var facing=bearing;
            float y=Base(x,z)+lift;
            origin=home+facing*V(x,y,z);
            bearing=facing*Quaternion.Euler(0,yaw,0);
            make();
            origin=home;bearing=facing;
        }

        // ---- People and cloth ------------------------------------------------
        void Fan(float x,float z,int n,bool flag=false)
        {
            At(x,z,D(-18,18),()=>
            {
                float s=n%3==0?.82f:1;
                int shirt=Any(Bright,n*3+1),skin=Complexions[n%Complexions.Length];
                int hair=n%3==0?0x3a2233:n%3==1?0x8b4a24:0xe2a63b;
                foreach(int k in Both)Box(n%2==0?0x37508f:0x5a3b6e,k*.15f*s,.3f*s,0,.22f*s,.72f*s,.26f*s);
                Swaying(.4f,1.7f,120,()=>
                {
                    Oval(shirt,0,.98f*s,0,.36f*s,.48f*s,.28f*s,7,5);
                    Oval(skin,0,1.68f*s,0,.38f*s,.39f*s,.36f*s,8,6);
                    Oval(hair,0,1.84f*s,-.06f*s,.41f*s,.3f*s,.39f*s,8,5);
                    foreach(int k in Both)
                    {
                        Box(Ink,k*.14f*s,1.7f*s,.35f*s,.07f*s,.11f*s,.05f*s);
                        bool up=n%4!=3||k<0;
                        Beam(skin,V(k*.31f*s,1.25f*s,0),up?V(k*.58f*s,1.95f*s,.1f):V(k*.55f*s,.8f*s,.1f),.15f*s);
                    }
                });
                if(flag)Banner(.6f*s,0,1.7f*s,1.35f,.85f,Any(Bright,n+2),Any(Bright,n+5));
            });
        }
        // A streamer in five folds, loose at the far end.
        void Banner(float x,float z,float foot,float length,float drop,int color,int trim)
        {
            Box(Wood,x,foot+.45f,z,.07f,1.9f,.07f);
            Swaying(-1,.1f,200,()=>
            {
                for(int j=0;j<4;j++)
                {
                    float a=x+j*length/4,b=a+length/4,u=.11f*Mathf.Sin(j*1.8f),v=.11f*Mathf.Sin(j*1.8f+1.8f);
                    Quad(j%2==0?color:trim,V2(a,foot+1.35f-drop,z+u),V2(b,foot+1.35f-drop,z+v),V2(b,foot+1.35f,z+v),V2(a,foot+1.35f,z+u));
                }
            });
        }
        Vector3 V2(float x,float y,float z)=>origin+bearing*V(x,y,z);
        void Pennants(Vector3 a,Vector3 b,float sag,int shift=0)
        {
            int n=Mathf.Max(4,Mathf.CeilToInt((b-a).magnitude/(lightCourse?1.7f:.95f)));
            var last=a;
            Swaying(-100,-99,96,()=>
            {
                for(int j=1;j<=n;j++)
                {
                    float t=j/(float)n;
                    var p=Vector3.Lerp(a,b,t)-Vector3.up*(sag*4*t*(1-t));
                    Beam(Cream,last,p,.05f);
                    var m=(last+p)*.5f-Vector3.up*.62f;
                    int c=Any(Bright,j+shift);
                    Quad(c,V2(last.x,last.y,last.z),V2(p.x,p.y,p.z),V2(m.x,m.y,m.z),V2(m.x,m.y,m.z));
                    last=p;
                }
            });
        }
        void Cheering(int n)
        {
            // Families behind a painted rail, bunting overhead.
            int w=4;
            for(int j=0;j<w;j++)Fan(-2.7f+j*1.75f+D(-.3f,.3f),D(-.5f,.4f),n*5+j,j%2==n%2);
            for(int j=0;j<3;j++)Fan(-1.8f+j*1.8f,-1.6f,n*7+j+2,j==1);
            float y=Base(0,1.5f);
            Box(White,0,y+.95f,1.5f,7.4f,.16f,.14f);
            Box(Any(Bright,n),0,y+.55f,1.5f,7.4f,.42f,.09f);
            foreach(int s in Both)
            {
                Ring(Navy,s*3.7f,Base(s*3.7f,1.5f)-.3f,1.5f,.1f,.1f,3.9f);
                Oval(Gold,s*3.7f,y+3.7f,1.5f,.2f,.2f,.2f);
            }
            Pennants(V(-3.7f,y+3.5f,1.5f),V(3.7f,y+3.5f,1.5f),.45f,n);
        }
        void Picnic(int n)
        {
            for(int j=0;j<4;j++)for(int k=0;k<3;k++)
                Box((j+k)%2==0?Any(Bright,n):White,-1.35f+j*.9f,Base(0,0)+.05f,-.9f+k*.9f,.9f,.07f,.9f);
            At(.3f,0,20,()=>{Box(Wood,0,.32f,0,.8f,.46f,.55f);Box(Red,0,.57f,0,.84f,.08f,.59f);});
            Fan(-1.8f,-.7f,n+1);Fan(1.9f,-.5f,n+4);
            At(0,-2.4f,0,()=>Parasol(Any(Bright,n+3)));
        }
        void Parasol(int color)
        {
            Ring(White,0,-.2f,0,.07f,.07f,2.8f);
            for(int j=0;j<8;j++)
            {
                var a=Radial(j*Tau/8)*1.5f;var b=Radial((j+1)*Tau/8)*1.5f;
                Quad(j%2==0?color:White,V2(a.x,2.15f,a.z),V2(0,2.95f,0),V2(0,2.95f,0),V2(b.x,2.15f,b.z));
            }
        }

        // ---- Street furniture ------------------------------------------------
        void Bench(int c)
        {
            foreach(int s in Both)Box(Tar,s*.85f,.24f,0,.12f,.6f,.62f);
            for(int j=0;j<3;j++)Box(c,0,.54f,-.22f+j*.22f,2.1f,.08f,.17f);
            for(int j=0;j<2;j++)Box(c,0,.78f+j*.24f,-.35f,2.1f,.17f,.08f);
        }
        void Bin(int c)
        {
            Ring(c,0,-.1f,0,.31f,.31f,.95f,1.12f,8);
            Ring(Tar,0,.85f,0,.39f,.39f,.12f,.8f,8);
        }
        void Hydrant(int c)
        {
            Ring(c,0,-.1f,0,.19f,.19f,.72f,1,8);
            Oval(c,0,.64f,0,.23f,.2f,.23f,8,5);
            Box(c,0,.44f,0,.62f,.18f,.18f);Box(White,0,.44f,.2f,.17f,.17f,.12f);
        }
        void PostBox(int c,bool pillar)
        {
            if(pillar)
            {
                Ring(Tar,0,-.1f,0,.42f,.42f,.3f,1,12);
                Ring(c,0,.15f,0,.38f,.38f,1.55f,1,12);
                Ring(c,0,1.7f,0,.45f,.45f,.14f,1,12);Oval(c,0,1.82f,0,.4f,.17f,.4f,12,5);
                Box(Ink,0,1.4f,.36f,.4f,.08f,.08f);Box(White,0,1.08f,.38f,.28f,.3f,.04f);
                return;
            }
            foreach(int s in Both)Box(Tar,s*.26f,.14f,0,.1f,.4f,.4f);
            Box(c,0,.75f,0,.74f,.9f,.62f);Oval(c,0,1.18f,0,.37f,.28f,.31f,10,6);
            Box(White,0,.85f,.32f,.42f,.24f,.03f);
        }
        void Bicycle(float x,int c)
        {
            foreach(int s in Both)
            {
                var hub=V(x,.42f,s*.56f);
                for(int j=0;j<8;j++)
                {
                    float a=j*Tau/8,b=(j+1)*Tau/8;
                    Vector3 p=V(0,Mathf.Sin(a),Mathf.Cos(a)),q=V(0,Mathf.Sin(b),Mathf.Cos(b));
                    Vector3 Rim(Vector3 v,float r)=>origin+bearing*(hub+v*r);
                    Quad(Ink,Rim(p,.36f),Rim(p,.44f),Rim(q,.44f),Rim(q,.36f));
                    Quad(Ink,Rim(q,.36f),Rim(q,.44f),Rim(p,.44f),Rim(p,.36f));
                }
            }
            Beam(c,V(x,.42f,-.56f),V(x,.95f,-.2f),.08f);Beam(c,V(x,.42f,.56f),V(x,1.02f,.38f),.08f);
            Beam(c,V(x,.9f,-.2f),V(x,.9f,.38f),.08f);Beam(c,V(x,.4f,0),V(x,.88f,.38f),.08f);
            Box(Tar,x,1,-.24f,.17f,.08f,.34f);Box(Tar,x,1.08f,.42f,.56f,.06f,.06f);
        }
        void BikeRack(int n)
        {
            for(int j=0;j<4;j++)
            {
                float x=-1.4f+j*.95f;
                Beam(Steel,V(x,-.1f,.1f),V(x,.8f,.1f),.07f);
                if((n+j)%4!=0)Bicycle(x+.2f,Any(Bright,n+j));
            }
            Beam(Steel,V(-1.4f,.8f,.1f),V(1.45f,.8f,.1f),.07f);
        }
        void Cafe(int n,int c)
        {
            foreach(int s in Both)
            {
                At(s*1.75f,0,s*13,()=>
                {
                    Ring(White,0,.76f,0,.62f,.62f,.07f,1,12);
                    Parasol(c);
                    foreach(int k in Both)
                    {
                        Box(c,k*.98f,.45f,0,.48f,.08f,.48f);Box(c,k*1.2f,.78f,0,.07f,.62f,.46f);
                        foreach(int j in Both)Box(Tar,k*.98f+j*.18f,.2f,0,.05f,.5f,.4f);
                    }
                    Oval(Red,.18f,.92f,.1f,.11f,.11f,.11f);Ring(White,-.15f,.83f,0,.09f,.09f,.17f,1.2f,6);
                });
            }
            Fan(-3.05f,.1f,n);Fan(3.05f,-.2f,n+3);
        }
        void Sandwich(int c)
        {
            foreach(int s in Both)Box(Wood,0,.55f,s*.2f,.86f,1.2f,.07f,0,-s*14);
            Box(c,0,.58f,.28f,.68f,.94f,.04f,0,-14);
            Oval(Gold,0,.76f,.29f,.19f,.19f,.05f);Box(White,0,.35f,.36f,.46f,.09f,.04f,0,-14);
        }
        void Crates(int n)
        {
            for(int j=0;j<5;j++)
            {
                float x=j<3?-1+j:-.5f+(j-3),y=j<3?.42f:1.3f;
                Box(j%2==0?Wood:0xc98a4f,x,y,0,.88f,.88f,.88f,0,0,D(-9,9));
                Box(Paper,x,y,.46f,.5f,.34f,.03f);
            }
            for(int j=0;j<4;j++)Oval(Any(Bright,n+j),-1.15f+j*.24f,.98f,.12f,.16f,.16f,.16f);
        }
        void Cones(int n)
        {
            for(int j=-1;j<=1;j++)
            {
                Box(Tar,j*1.1f,.04f,0,.58f,.09f,.58f);
                Ring(Coral,j*1.1f,.08f,0,.22f,.22f,.75f,.25f,8);Ring(White,j*1.1f,.4f,0,.165f,.165f,.14f,.75f,8);
            }
        }
        void StreetFlags(int a,int b)
        {
            Ring(Tar,0,-.4f,0,.12f,.12f,6.4f,.7f,8);Oval(Gold,0,6.1f,0,.2f,.2f,.2f);
            foreach(int s in Both)
            {
                Box(Tar,s*.52f,5.5f,0,1,.07f,.07f);
                Swaying(5.6f,3.4f,85,()=>
                {
                    Box(s<0?a:b,s*.55f,4.42f,0,.82f,2.1f,.05f);
                    Oval(White,s*.55f,4.6f,0,.24f,.24f,.05f);
                    Box(Gold,s*.55f,3.45f,0,.82f,.16f,.06f);
                });
            }
        }
        void FlowerTub(int n)
        {
            Ring(n%2==0?0xb5623f:Paper,0,-.1f,0,.62f,.62f,.72f,1.25f,10);
            Bush(0,.6f,0,.62f,0x3f8a45);
            for(int j=0;j<6;j++)
            {
                var p=Radial(j*Tau/6)*.42f;
                Bloom(p.x,p.z,D(.5f,.8f),j%2==0?Any(Bright,n):Cream,.62f);
            }
        }
        // A deep drift of blooms, brightest from a passing kart.
        void FlowerBed(int n,float w,float depth)
        {
            int blooms=lightCourse?6:15;
            for(int j=0;j<blooms;j++)
            {
                float x=D(-w,w),z=D(-depth,depth);
                Bloom(x,z,D(.45f,.95f),Any(Blooms,n+(j%3==0?1:0)));
            }
            for(int j=0;j<4;j++)
            {
                float x=D(-w,w),z=D(-depth,depth);
                Bush(x,Base(x,z)-.1f,z,D(.4f,.8f),0x5d9a3c);
            }
        }
        static readonly int[] Blooms={0xff5f9e,0xffd23a,0xa06bff,0xff7440,White,0x5aa9ff};
        // Six petals round a button. A fortieth of the garden blossom.
        void Bloom(float x,float z,float h,int c,float lift=0)
        {
            float y=Base(x,z)+lift,r=.17f+.07f*h;
            Swaying(y,y+h,130,()=>
            {
                Quad(0x4c8f39,V2(x-.03f,y-.1f,z),V2(x+.03f,y-.1f,z),V2(x+.03f,y+h,z),V2(x-.03f,y+h,z));
                // Two fans of petals tip towards the road and the sky.
                float t=y+h,o=r*.75f;
                Quad(c,V2(x-r*1.2f,t,z),V2(x-r*.6f,t-o,z+o),V2(x+r*.6f,t-o,z+o),V2(x+r*1.2f,t,z));
                Quad(Shade(c,1.12f),V2(x-r*1.2f,t,z),V2(x+r*1.2f,t,z),V2(x+r*.6f,t+o,z-o),V2(x-r*.6f,t+o,z-o));
                Quad(c==0xffd23a?0x8a4a20:Gold,V2(x-r*.4f,t-r*.24f,z+r*.4f),V2(x+r*.4f,t-r*.24f,z+r*.4f),V2(x+r*.4f,t+r*.4f,z-r*.24f),V2(x-r*.4f,t+r*.4f,z-r*.24f));
            });
        }
        // Three clipped lobes. Reads as a shrub at a sixth of the vertices.
        void Bush(float x,float y,float z,float size,int c)
        {
            Swaying(y,y+size*1.4f,80,()=>
            {
                Oval(c,x,y+size*.4f,z,size*.95f,size*.75f,size*.75f,7,5);
                Oval(Shade(c,1.14f),x+size*.55f,y+size*.3f,z+size*.2f,size*.55f,size*.5f,size*.5f,6,4);
                Oval(Shade(c,.88f),x-size*.6f,y+size*.28f,z+size*.12f,size*.55f,size*.46f,size*.5f,6,4);
            });
        }
        void Topiary(int n)
        {
            Box(0x9a6a48,0,.3f,0,.9f,.8f,.9f);Box(Paper,0,.68f,0,1,.1f,1);
            Ring(Bark,0,.7f,0,.08f,.08f,.8f);
            Oval(0x3e8d47,0,1.75f,0,.66f,.66f,.66f,10,7);
            if(n%2==0)Oval(0x58a64c,0,2.7f,0,.42f,.42f,.42f,9,6);
        }
        void Lollipop(float x,float z,float h,int c)
        {
            // A clipped tree with an open trunk, lighter than a grown crown.
            float y=Base(x,z);
            Ring(0x7c4a34,x,y-.3f,z,h*.035f,h*.035f,h*.55f,.8f,7);
            if(h>5)Solid(x,y+h*.25f,z,h*.09f,h*.6f,h*.09f);
            Swaying(y+h*.3f,y+h*1.2f,130,()=>
            {
                Oval(c,x,y+h*.68f,z,h*.27f,h*.3f,h*.27f,10,7);
                Oval(Shade(c,1.13f),x+h*.13f,y+h*.8f,z+h*.09f,h*.17f,h*.17f,h*.17f,8,6);
                Oval(Shade(c,.86f),x-h*.15f,y+h*.62f,z+h*.05f,h*.17f,h*.16f,h*.17f,8,6);
            });
        }
        static int Shade(int c,float k)
        {
            int Part(int s)=>Mathf.Clamp(Mathf.RoundToInt((c>>s&255)*k),0,255)<<s;
            return Part(16)|Part(8)|Part(0);
        }

        // ---- Vehicles and stalls ---------------------------------------------
        void Wheel(float x,float y,float z,float r)
        {
            for(int j=0;j<3;j++)Box(Ink,x,y,z,r*1.7f,r*1.02f,.3f,j*60);
            Box(0xd8dde2,x,y,z+.02f,r*.7f,r*.7f,.32f,45);
        }
        void Car(int c,int style)
        {
            Box(c,0,.72f,0,4.4f,.72f,1.9f);
            Box(Shade(c,.8f),0,.4f,0,4.3f,.2f,1.8f);
            float cab=style==1?2.6f:2.1f;
            Box(c,style==1?-.5f:-.15f,1.55f,0,cab*.92f,.12f,1.55f);
            Box(0x23344f,style==1?-.5f:-.15f,1.28f,0,cab,.5f,1.66f);
            Box(0x9fd4ec,style==1?-.5f:-.15f,1.3f,0,cab*.8f,.36f,1.7f);
            foreach(int s in Both)
            {
                foreach(int k in Both)Wheel(k*1.35f,.38f,s*.86f,.4f);
                Box(0xfff3b0,2.21f,.8f,s*.62f,.05f,.2f,.36f);Box(Red,-2.21f,.8f,s*.62f,.05f,.2f,.36f);
            }
            if(style==1){Box(Wood,-.5f,1.72f,0,2,.09f,1.2f);Box(Any(Bright,c),-.5f,1.92f,0,1.1f,.36f,.8f);}
            Solid(0,.9f,0,4.4f,1.8f,1.9f);
        }
        void Truck(int c,int trim,int food)
        {
            // Food truck: serving hatch, striped awning, giant snack on top.
            Box(c,-.4f,1.75f,0,5,2.5f,2.3f);Box(trim,-.4f,.72f,0,5.06f,.4f,2.36f);
            Box(c,2.75f,1.25f,0,1.4f,1.5f,2.2f);Box(0x9fd4ec,3.1f,1.75f,0,.9f,.7f,2.1f);
            Box(0x3a2a35,-.5f,1.95f,1.12f,2.9f,1.1f,.12f);Box(White,-.5f,1.35f,1.35f,3.1f,.1f,.5f);
            for(int j=0;j<6;j++)Box(j%2==0?trim:White,-1.75f+j*.5f,2.72f,1.6f,.5f,.07f,1.1f,0,18);
            foreach(int s in Both)foreach(int k in Both)Wheel(k*1.9f-.1f,.42f,s*1.02f,.45f);
            Fan2(-.9f,1.65f,1.0f);
            float y=3;
            if(food%4==0)
            {
                // ice cream
                Ring(0xd99a4e,-.5f,y,0,.12f,.12f,1.3f,5,8);
                Oval(0xff9ec4,-.5f,y+1.5f,0,.7f,.6f,.7f,10,7);Oval(Cream,-.5f,y+2.1f,0,.5f,.46f,.5f,10,7);
                Oval(Red,-.5f,y+2.6f,0,.17f,.17f,.17f);
            }
            else if(food%4==1)
            {
                // hot dog
                Oval(0xe8a552,-.5f,y+.3f,0,1.5f,.36f,.55f,12,6);Oval(0xc2432e,-.5f,y+.55f,0,1.75f,.26f,.27f,12,6);
                for(int j=-3;j<=3;j++)Box(Gold,-.5f+j*.36f,y+.82f,0,.4f,.08f,.1f,0,0,j%2==0?38:-38);
            }
            else if(food%4==2)
            {
                // taco
                for(int s=0;s<2;s++)for(int j=0;j<8;j++)
                {
                    float a=j*Mathf.PI/8,b=(j+1)*Mathf.PI/8;float z=s==0?.35f:-.35f;
                    Quad(0xf0b24a,V2(-.5f,y,z),V2(-.5f+1.3f*Mathf.Cos(a),y+1.2f*Mathf.Sin(a),z*1.5f),
                        V2(-.5f+1.3f*Mathf.Cos(b),y+1.2f*Mathf.Sin(b),z*1.5f),V2(-.5f,y,z));
                }
                for(int j=0;j<6;j++)Oval(j%3==0?Red:j%3==1?Lime:0x8a4a2a,-1.3f+j*.32f,y+.72f+.35f*Mathf.Sin(j),0,.3f,.26f,.3f);
            }
            else
            {
                // doughnut
                for(int j=0;j<10;j++)
                {
                    float a=j*Tau/10;
                    Oval(0xe8a552,-.5f+.75f*Mathf.Cos(a),y+1+.75f*Mathf.Sin(a),0,.42f,.42f,.34f,7,5);
                    Oval(0xff7fb6,-.5f+.75f*Mathf.Cos(a),y+1+.75f*Mathf.Sin(a),.13f,.36f,.36f,.3f,7,5);
                }
            }
            Solid(.3f,1.6f,0,6.4f,3.2f,2.4f);
        }
        void Fan2(float x,float y,float z)
        {
            Oval(White,x,y,z,.32f,.36f,.2f,7,5);Oval(0xffc79a,x,y+.55f,z,.27f,.28f,.25f,8,6);
            Oval(White,x,y+.85f,z,.3f,.2f,.28f,8,5);
        }
        void Stall(int c,int n)
        {
            Box(Wood,0,.5f,0,3.2f,1,1.2f);Box(c,0,.62f,.62f,3.2f,.6f,.06f);
            foreach(int s in Both)Box(White,s*1.5f,1.45f,.5f,.1f,2.9f,.1f);
            foreach(int s in Both)Box(White,s*1.5f,1.6f,-.5f,.1f,3.2f,.1f);
            for(int j=0;j<7;j++)Box(j%2==0?c:White,-1.5f+j*.5f,3,.1f,.5f,.09f,1.9f,0,15);
            for(int j=0;j<8;j++)for(int k=0;k<2;k++)
                Oval(Any(Bright,n+j/2),-1.3f+j*.37f,1.08f+k*.06f,.25f-k*.34f,.18f,.17f,.18f,6,5);
            Fan(0,-1.1f,n);
            Solid(0,.6f,0,3.2f,1.2f,1.2f);
        }
        void NewsStand(int c)
        {
            Box(c,0,1.3f,0,2.6f,2.6f,1.7f);Box(Tar,0,1.75f,.8f,2.1f,1.1f,.2f);
            Box(Shade(c,.7f),0,2.75f,.15f,3,.26f,2.3f);
            for(int j=0;j<6;j++)Box(Any(Bright,j+c),-.8f+j*.32f,1.75f+(j%2)*.32f-.16f,.92f,.26f,.32f,.05f);
            for(int j=0;j<3;j++)Box(Paper,-.7f+j*.7f,.9f,1.05f,.56f,.2f,.42f);
            Oval(Gold,0,3.12f,.7f,.3f,.3f,.12f);Solid(0,1.4f,0,2.6f,2.8f,1.7f);
        }
        void PhoneBox()
        {
            Box(Red,0,.12f,0,1.1f,.4f,1.1f);Box(0x2c4155,0,1.35f,0,.84f,2.1f,.84f);
            foreach(int s in Both)foreach(int k in Both)Box(Red,s*.46f,1.35f,k*.46f,.16f,2.3f,.16f);
            for(int j=0;j<5;j++){Box(Red,0,.5f+j*.42f,0,.96f,.06f,.98f);Box(Red,0,.5f+j*.42f,0,.98f,.06f,.96f);}
            Box(Red,0,2.6f,0,1.12f,.36f,1.12f);Box(White,0,2.6f,.57f,.8f,.17f,.02f);
            Oval(Red,0,2.78f,0,.52f,.2f,.52f,10,5);Solid(0,1.4f,0,1.1f,2.8f,1.1f);
        }
        void DoubleDecker(int c)
        {
            Box(c,0,2.45f,0,8.4f,3.9f,2.4f);Box(White,0,2.55f,0,8.44f,.17f,2.44f);
            for(int j=0;j<7;j++)foreach(int k in new[]{0,1})
            {
                Box(0x24415f,-3.4f+j*1.13f,1.85f+k*1.65f,0,.92f,.8f,2.48f);
                Box(0x8fd0ef,-3.4f+j*1.13f,1.98f+k*1.65f,0,.76f,.42f,2.51f);
            }
            Box(0x8fd0ef,4.2f,1.9f,0,.08f,1,2);Box(0x8fd0ef,4.2f,3.5f,0,.08f,.8f,2);
            Box(Gold,.4f,2.75f,1.24f,4.6f,.44f,.05f);Box(Red,4.22f,2.7f,0,.06f,.3f,1.4f);
            foreach(int s in Both)foreach(int k in Both)Wheel(k*2.7f,.52f,s*1.08f,.55f);
            Solid(0,2.2f,0,8.4f,4.4f,2.4f);
        }
        void Tram(int c,int trim)
        {
            Box(c,0,1.35f,0,10,1.3f,2.3f);Box(trim,0,2.5f,0,10,1.35f,2.24f);Box(Shade(c,.6f),0,.55f,0,9.4f,.4f,2);
            for(int j=0;j<8;j++)Box(0x284860,-4.35f+j*1.24f,2.45f,0,1,.95f,2.32f);
            Box(Steel,0,3.4f,0,8.8f,.45f,1.9f);
            Beam(Tar,V(-.8f,3.6f,0),V(.4f,4.5f,0),.09f);Beam(Tar,V(.4f,4.5f,0),V(-.3f,5.3f,0),.09f);Box(Tar,-.3f,5.3f,0,.1f,.08f,1.5f);
            foreach(int s in Both)Oval(0xfff1aa,5,1.2f,s*.7f,.1f,.2f,.2f);
            Solid(0,1.8f,0,10,3.6f,2.3f);
        }

        // ---- City set pieces ---------------------------------------------------
        // One narrow shopfront. The style selects a roof and a face rhythm.
        void Shop(int n,float w,float h,float depth,int wall,int trim,int roof)
        {
            float z=depth*.5f;
            Structure(wall,0,h*.5f-2,0,w,h+4,depth);
            Solid(0,2,0,w,4,depth);
            Box(Shade(wall,.72f),0,.4f,0,w+.12f,1.6f,depth+.12f);
            bool lit=AfterDark||id==13;
            int glass=lit?(n%2==0?0xffd98a:0x9fe6ff):0x8fcbe0,pane=lit?0xffe7a6:0x6fa6bf;
            foreach(int s in Both)
            {
                Box(Shade(trim,.7f),s*w*.27f,1.55f,z,w*.36f,2.1f,.14f);
                Box(glass,s*w*.27f,1.6f,z+.07f,w*.32f,1.8f,.1f);
                for(int j=0;j<3;j++)Box(Any(Bright,n+j+s),s*w*.27f+(j-1)*w*.09f,1,z+.14f,w*.06f,.5f+.2f*(j%2),.06f);
            }
            Box(Any(Bright,n+4),0,1.35f,z+.05f,w*.13f,2.5f,.16f);Box(Gold,w*.04f,1.3f,z+.16f,.1f,.1f,.1f);
            int awning=Any(Bright,n);
            int slats=lightCourse?5:9;
            for(int j=0;j<slats;j++)
                Box(j%2==0?awning:White,(j-(slats-1)*.5f)*w*.94f/slats,3.05f,z+.62f,w*.94f/slats,.09f,1.4f,0,20);
            // Fascia with a painted emblem, no lettering.
            Box(trim,0,3.85f,z+.1f,w*.94f,.8f,.22f);
            for(int j=-1;j<=1;j++)Oval(j==0?Gold:White,j*w*.2f,3.85f,z+.22f,j==0?.3f:.17f,j==0?.3f:.17f,.07f);
            int floors=Mathf.Max(1,Mathf.FloorToInt((h-4.6f)/3.1f)),cols=Mathf.Max(2,Mathf.FloorToInt(w/2.7f));
            float rise=(h-4.6f)/floors;
            for(int f=0;f<floors;f++)
            {
                float y=5.2f+f*rise+.55f;
                if(f>0)Box(Shade(wall,1.16f),0,y-1.35f,z+.03f,w,.15f,.16f);
                for(int j=0;j<cols;j++)
                {
                    float x=(j-(cols-1)*.5f)*w*.9f/cols;
                    bool on=(n*7+f*5+j*3)%4!=0;
                    Box(trim,x,y,z+.02f,1.34f,1.8f,.13f);
                    Box(lit&&on?pane:lit?0x33406b:0x3f6d8c,x,y,z+.06f,1.05f,1.5f,.12f);
                    Box(trim,x,y,z+.1f,.08f,1.5f,.1f);
                    if((n+f+j)%3==0)
                    {
                        Box(0x8a4b2e,x,y-.98f,z+.27f,1.3f,.24f,.36f);
                        for(int k=-1;k<=1;k++)Oval(k==0?Any(Blooms,n+j):0x4f9a43,x+k*.38f,y-.8f,z+.28f,.26f,.2f,.2f,6,4);
                    }
                    else if((n+j)%4==1)foreach(int s in Both)Box(Any(Bright,n+2),x+s*.86f,y,z+.05f,.36f,1.7f,.1f);
                }
            }
            Box(trim,0,h+.02f,z*.02f,w+.55f,.42f,depth+.5f);
            Box(Shade(trim,.8f),0,h-.36f,z*.02f,w+.25f,.34f,depth+.24f);
            Roofline(n,w,h+.2f,depth,wall,trim,roof);
        }
        // 0 parapet, 1 gable, 2 mansard, 3 stepped, 4 onion, 5 swept tiles
        void Roofline(int n,float w,float h,float depth,int wall,int trim,int roof)
        {
            float z=depth*.5f;
            int tile=roof==1?0xb9482f:roof==2?0x4b5a7a:roof==4?0x2f9c86:roof==5?0x3a6f73:Tar;
            if(roof==1)
            {
                float peak=w*.42f;
                foreach(int s in Both)
                    Quad(s<0?tile:Shade(tile,.85f),V2(s*(w*.5f+.35f),h,z+.4f),V2(s*(w*.5f+.35f),h,-z-.4f),V2(0,h+peak,-z-.4f),V2(0,h+peak,z+.4f));
                foreach(int s in Both)Quad(wall,V2(-w*.5f,h,s*z),V2(w*.5f,h,s*z),V2(0,h+peak*.96f,s*z),V2(0,h+peak*.96f,s*z));
                Oval(trim,0,h+peak*.36f,z+.02f,.55f,.55f,.08f);Oval(0x3f6d8c,0,h+peak*.36f,z+.08f,.4f,.4f,.06f);
                Box(0x9b4a3a,w*.24f,h+peak*.8f,0,.9f,2,.9f);Box(Tar,w*.24f,h+peak*.8f+1.1f,0,1.1f,.2f,1.1f);
            }
            else if(roof==2)
            {
                Slope(tile,w,depth,h,2.6f,1.1f);
                for(int j=-1;j<=1;j++)
                {
                    Box(trim,j*w*.29f,h+1.25f,z-.25f,1.2f,1.7f,.7f);Box(AfterDark?0xffe7a6:0x3f6d8c,j*w*.29f,h+1.2f,z+.13f,.8f,1.1f,.08f);
                    Oval(tile,j*w*.29f,h+2.1f,z-.2f,.7f,.34f,.5f,8,5);
                }
                foreach(int s in Both){Box(0x9b4a3a,s*w*.38f,h+3,-z*.2f,1.1f,2.2f,1);for(int k=-1;k<=1;k+=2)Ring(0xd78a55,s*w*.38f+k*.25f,h+4.1f,-z*.2f,.16f,.16f,.5f,1,6);}
            }
            else if(roof==3)
            {
                for(int j=0;j<4;j++)Box(j%2==0?wall:trim,0,h+.55f+j*1,z-.35f,w*(1-.24f*j),1.1f,.7f);
                Oval(Gold,0,h+1.8f,z+.06f,.55f,.55f,.1f);
            }
            else if(roof==4)
            {
                Box(trim,0,h+.6f,0,w*.5f,1.4f,depth*.5f);
                Ring(wall,0,h+1.2f,0,w*.17f,w*.17f,2.2f,1,12);
                Oval(tile,0,h+4.4f,0,w*.24f,w*.26f,w*.24f,12,8);Ring(tile,0,h+4.4f+w*.17f,0,w*.17f,w*.17f,w*.26f,.04f,12);
                Ring(Gold,0,h+4.4f+w*.4f,0,.08f,.08f,1.5f);Oval(Gold,0,h+4.7f+w*.42f,0,.22f,.22f,.22f);
            }
            else if(roof==5)
            {
                for(int j=0;j<2;j++)
                {
                    float s=1-.36f*j,y=h+j*2.5f;
                    if(j>0)Box(wall,0,y-.4f,0,w*.62f,2,depth*.62f);
                    Slope(tile,(w+1.6f)*s,(depth+1.6f)*s,y,1.5f,w*.2f*s);
                    foreach(int a in Both)foreach(int b in Both)
                        Beam(Gold,V(a*(w+1.6f)*s*.5f,y,b*(depth+1.6f)*s*.5f),V(a*(w+2.6f)*s*.5f,y+.7f,b*(depth+2.6f)*s*.5f),.16f);
                }
                Box(Gold,0,h+4.1f,0,w*.4f,.26f,.3f);
            }
            else RoofKit(n,w*.42f,depth*.42f,h);
        }
        void Slope(int c,float w,float d,float y,float h,float inset)
        {
            float x=w*.5f,z=d*.5f,u=x-inset,v=z-Mathf.Min(inset,z*.9f);
            foreach(int s in Both)
            {
                Quad(c,V2(-s*x,y,s*z),V2(s*x,y,s*z),V2(s*u,y+h,s*v),V2(-s*u,y+h,s*v));
                Quad(Shade(c,.86f),V2(s*x,y,s*z),V2(s*x,y,-s*z),V2(s*u,y+h,-s*v),V2(s*u,y+h,s*v));
            }
            Quad(Shade(c,1.1f),V2(-u,y+h,v),V2(u,y+h,v),V2(u,y+h,-v),V2(-u,y+h,-v));
        }

        // Whatever a flat roof is missing. (w,d) are half extents.
        void RoofKit(int n,float w,float d,float y)
        {
            switch(((n%6)+6)%6)
            {
                case 0: // timber tank
                    foreach(int s in Both)foreach(int p in Both)Beam(Tar,V(s*1.3f,y,p*1.3f),V(s*1.05f,y+2.4f,p*1.05f),.2f);
                    Ring(0x8a5236,0,y+2.3f,0,1.75f,1.75f,2.7f,1,12);
                    for(int j=0;j<3;j++)Ring(Tar,0,y+2.7f+j*.9f,0,1.79f,1.79f,.11f,1,12);
                    Ring(0x5d3a34,0,y+5,0,2,2,1.3f,.06f,12);break;
                case 1: // garden and washing line
                    for(int j=0;j<4;j++)
                    {
                        float x=-w*.7f+j*w*.46f;
                        Box(Wood,x,y+.3f,d*.55f,w*.36f,.6f,.8f);
                        Oval(j%2==0?0x4f9a43:0x6bb34b,x,y+.85f,d*.55f,w*.19f,.55f,.42f,7,5);
                        Oval(Any(Blooms,n+j),x,y+1.3f,d*.6f,.2f,.17f,.2f,6,4);
                    }
                    Laundry(V(-w*.7f,y+2,-d*.1f),V(w*.7f,y+2,-d*.1f),n);
                    foreach(int s in Both)Box(Tar,s*w*.7f,y+1,-d*.1f,.1f,2.1f,.1f);break;
                case 2: // plant room, vents, a dish
                    Box(0x8d97a6,-w*.4f,y+.8f,0,w*.6f,1.6f,d*.8f);Box(Tar,-w*.4f,y+.8f,d*.41f,w*.45f,1,.05f);
                    foreach(int s in Both){Ring(Steel,w*.4f+s*.7f,y,d*.2f,.4f,.4f,1.2f,1,8);Oval(Steel,w*.4f+s*.7f,y+1.25f,d*.2f,.6f,.3f,.6f,8,5);}
                    Beam(Tar,V(w*.4f,y,-d*.4f),V(w*.4f,y+1.8f,-d*.4f),.13f);Oval(White,w*.4f,y+2.1f,-d*.3f,.95f,.95f,.25f,10,6);break;
                case 3: // picture hoarding
                    Hoarding(n,Mathf.Min(w*1.5f,8),3.6f,y+1.3f,d*.35f);break;
                case 4: // flags along the parapet
                    for(int j=-1;j<=1;j++)
                    {
                        Ring(White,j*w*.7f,y,d*.8f,.08f,.08f,3.6f,1,6);
                        Pennant(j*w*.7f,y+3.4f,d*.8f,1.9f,1,Any(Bright,n+j+1));
                    }
                    Box(0x8d97a6,0,y+.7f,-d*.3f,w*.7f,1.4f,d*.5f);break;
                default: // stair head with chimney pots
                    Box(0x9b5a44,-w*.35f,y+1.1f,-d*.2f,2.2f,2.2f,2);Box(Tar,-w*.35f,y+2.3f,-d*.2f,2.6f,.24f,2.4f);
                    for(int j=0;j<3;j++)Ring(0xc9744a,w*.3f+j*.6f,y+1.3f,0,.2f,.2f,.8f,.85f,7);
                    Box(0x8a4b3c,w*.3f+.6f,y+.65f,0,2.1f,1.3f,.9f);break;
            }
        }
        void Pennant(float x,float y,float z,float length,float drop,int c)
        {
            Swaying(-100,-99,150,()=>
            {
                for(int j=0;j<3;j++)
                {
                    float a=x+j*length/3,b=a+length/3,p=drop*(1-j*.27f),q=drop*(1-(j+1)*.27f);
                    float u=.13f*Mathf.Sin(j*2),v=.13f*Mathf.Sin(j*2+2);
                    Quad(j==1?White:c,V2(a,y-p,z+u),V2(b,y-q,z+v),V2(b,y,z+v),V2(a,y,z+u));
                }
            });
        }
        void Laundry(Vector3 a,Vector3 b,int n)
        {
            Beam(Cream,a,b,.05f);
            int count=Mathf.Clamp(Mathf.FloorToInt((b-a).magnitude/1.05f),2,lightCourse?4:9);
            Swaying(a.y+.05f,a.y-1.3f,150,()=>
            {
                for(int j=0;j<count;j++)
                {
                    var p=Vector3.Lerp(a,b,(j+.5f)/count);
                    int c=(n+j)%3==0?White:Any(Bright,n+j*2);
                    float w=(n+j)%2==0?.72f:.5f,h=(n+j)%2==0?.8f:1.05f;
                    Box(c,p.x,p.y-h*.5f,p.z,w,h,.05f);
                    if((n+j)%2==0)Box(c,p.x,p.y-.17f,p.z,1.02f,.28f,.05f);
                }
            });
        }
        // A billboard with a big flat picture. No words to translate.
        void Hoarding(int n,float w,float h,float y,float z)
        {
            foreach(int s in Both)Box(Tar,s*w*.34f,y-.6f,z-.25f,.2f,h+1.4f,.2f);
            int back=Any(new[]{0x2f6fd6,0xffc62e,0xf0568b,0x1fb5a8,0x6b46c9,0xff7a34},n);
            Box(Tar,0,y+h*.5f,z-.05f,w+.4f,h+.4f,.18f);
            Box(back,0,y+h*.5f,z+.05f,w,h,.12f);
            float f=z+.14f,cy=y+h*.5f,r=h*.34f;
            switch(((n%5)+5)%5)
            {
                case 0: // sun over hills
                    Disc(0xffe05a,w*.2f,cy+h*.1f,f,r,r,14);
                    Disc(0x57b04a,-w*.22f,y+h*.06f,f,w*.26f,h*.26f,14);Disc(0x3b9357,w*.2f,y+h*.04f,f,w*.28f,h*.2f,14);break;
                case 1: // paint splat
                    for(int j=0;j<7;j++){float a=j*Tau/7;Disc(White,Mathf.Cos(a)*r*1.05f,cy+Mathf.Sin(a)*r*.95f,f,r*.33f,r*.3f,9);}
                    Disc(White,0,cy,f,r*.95f,r*.85f,14);Disc(Any(Bright,n),0,cy,f+.05f,r*.55f,r*.5f,12);break;
                case 2: // checkered kart flag
                    for(int j=0;j<6;j++)for(int k=0;k<4;k++)
                        Box((j+k)%2==0?Ink:White,(j-2.5f)*w*.13f,y+h*(.2f+k*.2f),f,w*.13f,h*.2f,.05f);break;
                case 3: // smile
                    Disc(0xffd84a,0,cy,f,r*1.15f,r*1.15f,16);
                    foreach(int s in Both)Disc(Ink,s*r*.42f,cy+r*.32f,f+.05f,r*.13f,r*.22f,8);
                    for(int j=-2;j<=2;j++)Box(Ink,j*r*.25f,cy-r*(.52f-.08f*j*j),f+.05f,r*.28f,r*.13f,.05f,j*17);break;
                default: // star
                    for(int j=0;j<5;j++)
                    {
                        float a=Mathf.PI*.5f+j*Tau/5;
                        Vector3 P(float t,float q)=>V2(Mathf.Cos(t)*q,cy+Mathf.Sin(t)*q,f+.04f);
                        Quad(j%2==0?Gold:0xffe279,V2(0,cy,f+.06f),P(a-Tau/10,r*.5f),P(a,r*1.25f),P(a+Tau/10,r*.5f));
                    }
                    break;
            }
        }
        void Billboard(int n)
        {
            foreach(int s in Both)Ring(Bark,s*2.6f,-1,-.3f,.2f,.2f,5,1,7);
            Hoarding(n,7.4f,3.7f,3,0);
            foreach(int s in Both){Beam(Tar,V(s*1.8f,6.7f,0),V(s*1.8f,7.1f,.9f),.08f);Oval(0xfff1b0,s*1.8f,7.05f,1,.2f,.14f,.24f);}
            Solid(0,2.5f,-.3f,7.4f,5.4f,.7f);
        }
        void Mural(float w,float h,int n)
        {
            // Street art for a blind wall. Everything sits flat on the brick.
            float cy=h*.5f,r=h*.4f;const float z=.1f;
            int pick=((n%8)+8)%8;
            if(pick!=3)
            {
                Box(Any(new[]{0x4fb7e0,0x6fd0e8,0x3f8f6a,0,0x2f6fd6,0xffc04a,0x3b2f78,0xf27aa0},pick),0,cy,0,w,h,.14f);
                Box(White,0,h+.05f,.02f,w+.3f,.2f,.2f);Box(White,0,-.05f,.02f,w+.3f,.2f,.2f);
            }
            float left=-w*.5f,right=w*.5f;
            switch(pick)
            {
                case 0: // sunrise over the fields
                    Disc(0xffd84a,w*.16f,h*.6f,z,r*.6f,r*.6f,18);
                    for(int j=0;j<9;j++){float a=j*Mathf.PI/8;Ray(0xffe790,V(w*.16f,h*.6f,z),a,r*.72f,r*1.05f,.17f);}
                    for(int j=0;j<4;j++)Hump(Any(new[]{0x2fae8d,0x57b04a,0x1f8f7a,0x8fc83c},j),left+(j+.5f)*w/4,0,z+.05f+j*.03f,w*.21f,h*(.24f+.09f*(j%2)));break;
                case 1: // rainbow
                    for(int j=0;j<5;j++)Hump(Any(new[]{Red,0xff9a2e,0xffde3a,0x4fc06a,0x3f7fe0},j),0,h*.1f,z+j*.03f,w*(.44f-j*.055f),h*(.82f-j*.1f));
                    Hump(0x6fd0e8,0,h*.1f,z+.16f,w*.165f,h*.32f);
                    foreach(int s in Both)for(int j=-1;j<=1;j++)Disc(White,s*w*.31f+j*h*.11f,h*(.15f+(j==0?.05f:0)),z+.2f,h*.12f,h*.12f,12);break;
                case 2: // big daisies
                    for(int j=0;j<3;j++)
                    {
                        float x=left+(j+.5f)*w/3,y=h*(j==1?.66f:.5f),q=h*.13f;
                        Box(0x1f5f3f,x,y*.5f,z,h*.035f,y,.05f);
                        for(int k=0;k<8;k++){float a=k*Tau/8;Disc(Any(new[]{0xff7ab0,White,0xffc23a},j),x+Mathf.Cos(a)*q,y+Mathf.Sin(a)*q,z+.04f,q*.62f,q*.62f,9);}
                        Disc(j==2?0xe0552e:Gold,x,y,z+.08f,q*.62f,q*.62f,12);
                    }break;
                case 3: // splats straight on the wall
                    for(int j=0;j<4;j++)Splat(Any(Bright,n+j*3),left*.72f+j*w*.24f,h*(j%2==0?.62f:.34f),z+j*.03f,h*(.2f+.05f*(j%3)),j+n);break;
                case 4: // whale
                    Disc(0x9fd4ff,0,cy,z,w*.36f,h*.3f,20);Disc(White,-w*.02f,cy-h*.1f,z+.04f,w*.29f,h*.17f,18);
                    Quad(0x9fd4ff,V2(w*.3f,cy,z),V2(w*.46f,cy+h*.34f,z),V2(w*.4f,cy,z),V2(w*.46f,cy-h*.18f,z));
                    Disc(Ink,-w*.21f,cy+h*.07f,z+.08f,h*.035f,h*.05f,9);
                    foreach(int s in Both)Ray(White,V(-w*.06f,cy+h*.28f,z),Mathf.PI*.5f+s*.45f,0,h*.18f,.2f);break;
                case 5: // a very good dog
                    Disc(0xb56a34,0,cy*.95f,z,r*.95f,r*.9f,20);foreach(int s in Both){Disc(0x7a4322,s*r*.95f,cy*.98f,z+.03f,r*.33f,r*.66f,14);Disc(White,s*r*.36f,cy+r*.2f,z+.05f,r*.21f,r*.25f,12);Disc(Ink,s*r*.33f,cy+r*.17f,z+.09f,r*.11f,r*.15f,10);}
                    Disc(Cream,0,cy-r*.36f,z+.06f,r*.46f,r*.36f,16);Disc(Ink,0,cy-r*.18f,z+.1f,r*.2f,r*.14f,12);Disc(0xff7f9a,0,cy-r*.62f,z+.1f,r*.15f,r*.24f,12);break;
                case 6: // moonshot
                    Disc(0xf4e9c8,w*.26f,h*.7f,z,h*.17f,h*.17f,16);Disc(0xd9caa0,w*.29f,h*.74f,z+.03f,h*.04f,h*.04f,9);
                    for(int j=0;j<9;j++)Disc(j%3==0?Gold:White,left+w*((j*37%100)*.01f*.94f+.03f),h*((j*61%100)*.01f*.86f+.07f),z,.14f,.14f,6);
                    Disc(White,-w*.1f,h*.5f,z+.04f,h*.12f,h*.3f,16);Disc(Coral,-w*.1f,h*.72f,z+.06f,h*.075f,h*.1f,12);Disc(0x4fc0e8,-w*.1f,h*.52f,z+.08f,h*.06f,h*.06f,12);
                    foreach(int s in Both)Quad(Coral,V2(-w*.1f+s*h*.09f,h*.36f,z+.05f),V2(-w*.1f+s*h*.23f,h*.18f,z+.05f),V2(-w*.1f+s*h*.06f,h*.24f,z+.05f),V2(-w*.1f+s*h*.09f,h*.36f,z+.05f));
                    Disc(Gold,-w*.1f,h*.15f,z+.05f,h*.06f,h*.12f,10);break;
                default: // rolling stripes
                    for(int j=0;j<6;j++)for(int k=0;k<10;k++)
                    {
                        float a=left+k*w/10,b=a+w/10,u=h*.06f*Mathf.Sin(k*.9f+j*.4f),v=h*.06f*Mathf.Sin((k+1)*.9f+j*.4f),y=h*(.1f+j*.14f);
                        Quad(Any(Bright,j+n),V2(a,y+u,z),V2(b,y+v,z),V2(b,y+h*.09f+v,z),V2(a,y+h*.09f+u,z));
                    }break;
            }
        }
        // Flat, evenly lit shapes for signs and walls.
        void Disc(int c,float x,float y,float z,float rx,float ry,int n)
        {
            var face=bearing*Vector3.forward;var tint=Tint(c);int hub=vertices.Count;
            Bud(V2(x,y,z),face,tint,255);
            for(int j=0;j<n;j++)
            {
                float a=j*Tau/n;Bud(V2(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry,z),face,tint,255);
                Triangle(hub,hub+1+j,hub+1+(j+1)%n);
            }
        }
        void Hump(int c,float x,float y,float z,float rx,float ry)
        {
            for(int j=0;j<8;j++)
            {
                float a=j*Mathf.PI/8,b=a+Mathf.PI/8;
                Quad(c,V2(x+Mathf.Cos(b)*rx,y,z),V2(x+Mathf.Cos(a)*rx,y,z),V2(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry,z),V2(x+Mathf.Cos(b)*rx,y+Mathf.Sin(b)*ry,z));
            }
        }
        void Ray(int c,Vector3 p,float a,float from,float to,float w)
        {
            var d=V(Mathf.Cos(a),Mathf.Sin(a),0);var s=V(-d.y,d.x,0)*w;
            var u=p+d*from;var v=p+d*to;
            Quad(c,V2(u.x-s.x,u.y-s.y,u.z),V2(v.x-s.x,v.y-s.y,v.z),V2(v.x+s.x,v.y+s.y,v.z),V2(u.x+s.x,u.y+s.y,u.z));
        }
        void Splat(int c,float x,float y,float z,float r,int n)
        {
            Disc(c,x,y,z,r*.78f,r*.72f,14);
            for(int j=0;j<9;j++)
            {
                float a=j*Tau/9+n,k=.72f+.36f*((j*5+n)%4)*.33f,q=r*(.16f+.1f*((j*3+n)%3));
                Disc(c,x+Mathf.Cos(a)*r*k,y+Mathf.Sin(a)*r*k,z,q*1.3f,q*1.3f,8);
                if(j%3==0)Disc(c,x+Mathf.Cos(a)*r*1.42f,y+Mathf.Sin(a)*r*1.42f,z,q*.6f,q*.6f,7);
            }
            for(int j=-1;j<=1;j++){float w=r*.1f,drop=r*(.9f+.35f*((n+j+3)%3));Box(c,x+j*r*.42f,y-drop*.5f-r*.3f,z,w*2,drop,.03f);Disc(c,x+j*r*.42f,y-drop-r*.3f,z+.01f,w*1.35f,w*1.6f,8);}
            Disc(White,x-r*.24f,y+r*.3f,z+.02f,r*.15f,r*.1f,8);
        }
        void Scaffold(int n,float w,float h)
        {
            for(int j=0;j<=3;j++)foreach(int s in Both)Box(0xe0a030,-w*.5f+j*w/3,h*.5f,s*.7f,.12f,h,.12f);
            for(int k=1;k*2.4f<h;k++)
            {
                Box(Wood,0,k*2.4f,0,w,.12f,1.5f);Box(0xe0a030,0,k*2.4f+1,.7f,w,.08f,.08f);
                Beam(0xe0a030,V(-w*.5f,k*2.4f-2.3f,.74f),V(w*.5f,k*2.4f,.74f),.08f);
            }
            for(int j=0;j<3;j++)Ring(Any(Bright,n+j),-1.2f+j,2.46f,.2f,.26f,.26f,.5f,1,8);
            Swaying(h,h*.4f,70,()=>Box(0x3aa46a,w*.17f,h*.72f,.8f,w*.33f,h*.4f,.05f));
            Solid(0,1,0,w,2,1.6f);
        }
        void Fountain(int c)
        {
            Ring(Paper,0,-.3f,0,3,3,.95f,1,18);Ring(0x58c9ea,0,.56f,0,2.6f,2.6f,.16f,1,18);
            Ring(Paper,0,.3f,0,.4f,.4f,1.5f,.8f,10);Ring(Paper,0,1.7f,0,1.3f,1.3f,.24f,1.1f,14);
            Swaying(1.9f,3.4f,90,()=>
            {
                for(int j=0;j<8;j++)
                {
                    var p=Radial(j*Tau/8);
                    Beam(0xc4f3ff,V(p.x*.15f,2.9f,p.z*.15f),V(p.x*.8f,2.5f,p.z*.8f),.13f);
                    Beam(0xc4f3ff,V(p.x*.8f,2.5f,p.z*.8f),V(p.x*1.25f,1.7f,p.z*1.25f),.11f);
                }
                Oval(White,0,3,0,.26f,.4f,.26f,7,5);
            });
            Solid(0,.4f,0,5.6f,1.2f,5.6f);
        }
        void Statue(int stone,int metal,int n)
        {
            Box(stone,0,.4f,0,2.6f,1.2f,2.6f);Box(Shade(stone,1.12f),0,1.6f,0,1.8f,1.6f,1.8f);Box(stone,0,2.5f,0,2.2f,.26f,2.2f);
            Ring(metal,0,2.6f,0,.65f,.55f,1.8f,.6f,9);Oval(metal,0,4.5f,0,.52f,.62f,.4f,9,6);Oval(metal,0,5.4f,0,.32f,.36f,.32f,9,6);
            Beam(metal,V(.4f,4.8f,0),V(1.1f,5.8f,.2f),.26f);Beam(metal,V(-.4f,4.8f,0),V(-.75f,3.9f,.4f),.26f);
            if(n%2==0)Beam(Gold,V(1.1f,5.3f,.2f),V(1.1f,7.1f,.2f),.09f);else Oval(Gold,1.15f,6,.2f,.26f,.26f,.26f);
            Solid(0,1.3f,0,2.6f,3,2.6f);
        }
        void Bus(int c){DoubleDecker(c);}

        // ---- Neon quarter ------------------------------------------------------
        void Vending(int n)
        {
            for(int j=-1;j<=1;j++)
            {
                int c=Any(new[]{Red,Sky,White,0x39c07d},n+j);
                Box(c,j*1.2f,1,0,1.1f,2,.9f);Box(0xeafcff,j*1.2f,1.28f,.46f,.9f,1,.04f);
                for(int a=0;a<3;a++)for(int b=0;b<2;b++)Box(Any(Bright,a+b*3+n),j*1.2f-.28f+a*.28f,1.05f+b*.45f,.5f,.17f,.3f,.04f);
                Box(Ink,j*1.2f,.42f,.46f,.6f,.2f,.04f);
            }
            Solid(0,1,0,3.6f,2,1);
        }
        void Torii(float s)
        {
            foreach(int k in Both)
            {
                Ring(Red,k*2.6f*s,-.5f,0,.3f*s,.3f*s,5.4f*s,.86f,10);Ring(Ink,k*2.6f*s,-.3f,0,.36f*s,.36f*s,.8f*s,1,10);
                Beam(Ink,V(0,5.5f*s,0),V(k*3.9f*s,5.9f*s,0),.5f*s);
                Solid(k*2.6f*s,2.5f*s,0,.7f*s,5*s,.7f*s);
            }
            Box(Red,0,5*s,0,7*s,.4f*s,.44f*s);Box(Red,0,4*s,0,6*s,.34f*s,.3f*s);Box(Gold,0,4.5f*s,.1f,.8f*s,.9f*s,.3f*s);
        }
        void StoneLantern()
        {
            Box(0x9a9aa8,0,.1f,0,.9f,.36f,.9f);Ring(0x8b8b99,0,.2f,0,.2f,.2f,1,1,8);Box(0x9a9aa8,0,1.25f,0,.8f,.16f,.8f);
            Box(0xffd27a,0,1.58f,0,.5f,.5f,.5f);Ring(0x7b7b8b,0,1.82f,0,.75f,.75f,.45f,.2f,6);Oval(0x9a9aa8,0,2.35f,0,.13f,.17f,.13f);
        }
        void Lanterns(float w,int n)
        {
            // Two poles of paper lanterns, stacked and strung.
            foreach(int s in Both)Ring(Red,s*w*.5f,-.4f,0,.12f,.12f,5.2f,1,7);
            Beam(Red,V(-w*.5f-.4f,4.7f,0),V(w*.5f+.4f,4.7f,0),.17f);
            Swaying(4.7f,2.6f,100,()=>
            {
                int count=Mathf.FloorToInt(w/1.05f);
                for(int j=0;j<count;j++)
                {
                    float x=(j-(count-1)*.5f)*1.05f;int c=(j+n)%3==0?Gold:(j+n)%3==1?Red:0xffe9c4;
                    Box(Ink,x,4.42f,0,.05f,.4f,.05f);Oval(c,x,3.85f,0,.4f,.48f,.4f,9,6);
                    Box(Ink,x,4.3f,0,.3f,.09f,.3f);Box(Ink,x,3.4f,0,.3f,.09f,.3f);Box(Gold,x,3.15f,0,.08f,.4f,.08f);
                }
            });
        }
        void Cherry(float x,float z,float h)
        {
            float y=Base(x,z);
            Beam(0x5d3645,V(x,y-.3f,z),V(x+.3f,y+h*.5f,z),h*.07f);
            foreach(int s in Both)Beam(0x5d3645,V(x+.25f,y+h*.4f,z),V(x+s*h*.24f,y+h*.68f,z+s*.3f),h*.04f);
            if(h>5)Solid(x,y+h*.25f,z,h*.09f,h*.6f,h*.09f);
            Swaying(y+h*.3f,y+h*1.2f,120,()=>
            {
                for(int j=0;j<7;j++)
                {
                    var p=Radial(j*2.4f)*(h*(j==0?0:.24f));
                    Oval(j%3==0?0xffc4dc:j%3==1?0xff9cc4:0xffdce9,x+p.x,y+h*(.72f+.05f*(j%3)),z+p.z,h*.19f,h*.15f,h*.18f,8,6);
                }
            });
        }
        void NeonSign(int n)
        {
            // Floor standing arrow, star, heart or noodle bowl in tubes.
            int c=Any(new[]{Aqua,Pink,Gold,Mint},n),e=Any(new[]{Pink,Gold,Mint,Aqua},n);
            Box(Ink,0,2.2f,-.1f,.3f,4.6f,.3f);
            Box(Ink,0,5.6f,0,3.4f,3.6f,.35f);
            Box(c,0,7.45f,0,3.5f,.14f,.45f);Box(c,0,3.75f,0,3.5f,.14f,.45f);
            foreach(int s in Both)Box(c,s*1.75f,5.6f,0,.14f,3.8f,.45f);
            float f=.24f;
            switch(((n%4)+4)%4)
            {
                case 0:
                    for(int j=0;j<3;j++)foreach(int s in Both)Box(e,s*.45f,4.9f+j*.75f,f,1.1f,.16f,.1f,s*-38);break;
                case 1:
                    for(int j=0;j<5;j++){float a=Mathf.PI*.5f+j*Tau*.4f,b=a+Tau*.4f;
                        Beam(e,V(Mathf.Cos(a)*1.25f,5.6f+Mathf.Sin(a)*1.25f,f),V(Mathf.Cos(b)*1.25f,5.6f+Mathf.Sin(b)*1.25f,f),.15f);}break;
                case 2:
                    foreach(int s in Both){Beam(e,V(0,4.6f,f),V(s*1.1f,5.9f,f),.17f);Beam(e,V(s*1.1f,5.9f,f),V(s*.6f,6.6f,f),.17f);Beam(e,V(s*.6f,6.6f,f),V(0,6.05f,f),.17f);}break;
                default:
                    Beam(e,V(-1.2f,5.7f,f),V(1.2f,5.7f,f),.17f);Beam(e,V(-1.2f,5.7f,f),V(-.5f,4.6f,f),.17f);Beam(e,V(1.2f,5.7f,f),V(.5f,4.6f,f),.17f);Beam(e,V(-.5f,4.6f,f),V(.5f,4.6f,f),.17f);
                    for(int j=-1;j<=1;j++)Beam(White,V(j*.45f,6,f),V(j*.45f+.12f,6.8f,f),.1f);break;
            }
        }
        void GlowCaps(int n)
        {
            for(int j=0;j<5;j++)
            {
                float x=-1.5f+j*.75f,h=.5f+.5f*((j*3+n)%4)*.6f;int c=Any(new[]{Mint,Pink,Aqua,Gold},j+n);
                Ring(0xe9dcff,x,-.1f,(j%2)*.5f,.12f,.12f,h,.8f,7);Oval(c,x,h,(j%2)*.5f,.42f,.27f,.42f,9,6);
                for(int k=0;k<3;k++){var p=Radial(k*2.1f+j)*.26f;Oval(White,x+p.x,h+.17f,(j%2)*.5f+p.z,.07f,.05f,.07f);}
            }
        }
        void PaintCans(int n)
        {
            for(int j=0;j<6;j++)
            {
                float x=j<3?-1+j:j<5?-.5f+(j-3):0,y=j<3?0:j<5?.86f:1.72f;int c=Any(Bright,n+j);
                Ring(0xd5dbe2,x,y,0,.42f,.42f,.8f,1,10);Ring(c,x,y+.2f,0,.44f,.44f,.36f,1,10);Ring(c,x,y+.78f,0,.44f,.44f,.09f,1,10);
                Beam(c,V(x+.2f,y+.8f,.4f),V(x+.2f,y+.4f,.45f),.14f);
            }
        }

        // ---- Prairie -----------------------------------------------------------
        void Sunflowers(int n,float w,float depth)
        {
            int rowsOf=lightCourse?2:Mathf.CeilToInt(depth/1.9f),each=Mathf.CeilToInt(w/(lightCourse?1.9f:1.4f));
            for(int r=0;r<rowsOf;r++)for(int j=0;j<each;j++)
            {
                float x=(j-(each-1)*.5f)*w/each+D(-.2f,.2f)+(r%2)*.5f,z=depth*.5f-r*depth/rowsOf+D(-.2f,.2f);
                float y=Base(x,z),h=D(1.5f,2.2f)+r*.12f;
                Swaying(y,y+h,140,()=>
                {
                    Quad(0x4b8b35,V2(x-.05f,y-.2f,z),V2(x+.05f,y-.2f,z),V2(x+.05f,y+h,z),V2(x-.05f,y+h,z));
                    foreach(int s in Both)
                    {
                        float a=y+h*.5f+s*.13f;
                        Quad(0x5fa33c,V2(x,a,z),V2(x+s*.3f,a-.05f,z+.2f),V2(x+s*.55f,a+.2f,z),V2(x+s*.24f,a+.26f,z-.06f));
                    }
                    // Faces lean towards the road.
                    var c=V(x,y+h,z+.05f);const int petals=9;
                    for(int k=0;k<petals;k++)
                    {
                        float a=k*Tau/petals,b=(k+1)*Tau/petals;
                        var p=c+V(Mathf.Cos(a)*.44f,Mathf.Sin(a)*.42f,.02f+.08f*Mathf.Sin(-a));
                        var q=c+V(Mathf.Cos(b)*.44f,Mathf.Sin(b)*.42f,.02f+.08f*Mathf.Sin(-b));
                        Quad(k%2==0?0xffce1f:0xffb716,V2(c.x,c.y,c.z+.04f),V2(p.x,p.y,p.z),V2(q.x,q.y,q.z),V2(c.x,c.y,c.z+.04f));
                    }
                    Oval(0x6b3a1c,c.x,c.y,c.z+.06f,.2f,.2f,.08f,6,3);
                });
            }
        }
        // Drilled rows follow the ground, combed by the wind.
        void Crop(int c,float w,float depth,float h,bool tall)
        {
            int lines=Mathf.CeilToInt(depth/(lightCourse?2.3f:1.6f)),cells=Mathf.CeilToInt(w/2.4f);
            for(int r=0;r<lines;r++)
            {
                float z=depth*.5f-(r+.5f)*depth/lines;
                for(int j=0;j<cells;j++)
                {
                    float a=-w*.5f+j*w/cells,b=a+w/cells,ya=Base(a,z),yb=Base(b,z);
                    float ha=h*(.88f+.12f*Mathf.Sin(j*2.1f+r)),hb=h*(.88f+.12f*Mathf.Sin((j+1)*2.1f+r));
                    int tint=(j+r)%3==0?Shade(c,1.09f):c;
                    Swaying(ya,ya+h,105,()=>
                    {
                        Quad(Shade(c,.72f),V2(a,ya-.2f,z+.5f),V2(b,yb-.2f,z+.5f),V2(b,yb+hb*.7f,z+.32f),V2(a,ya+ha*.7f,z+.32f));
                        Quad(tint,V2(a,ya+ha*.7f,z+.32f),V2(b,yb+hb*.7f,z+.32f),V2(b,yb+hb,z),V2(a,ya+ha,z));
                        Quad(Shade(c,.9f),V2(a,ya+ha,z),V2(b,yb+hb,z),V2(b,yb,z-.5f),V2(a,ya,z-.5f));
                        if(!tall)return;
                        for(int k=0;k<2;k++)
                        {
                            float x=a+(k+.5f)*(b-a)*.5f;
                            Quad(0xe8c65a,V2(x-.06f,ya+ha*.9f,z),V2(x+.06f,ya+ha*.9f,z),V2(x+.12f,ya+ha*1.25f,z),V2(x+.02f,ya+ha*1.25f,z));
                            Quad(Shade(c,1.18f),V2(x-.5f,ya+ha*.98f,z+.35f),V2(x,ya+ha*.6f,z+.3f),V2(x+.5f,ya+ha*.98f,z+.35f),V2(x,ya+ha*.8f,z+.42f));
                        }
                    });
                }
            }
        }
        void HayRoll(float x,float z,float yaw,float r)
        {
            At(x,z,yaw,()=>
            {
                for(int j=0;j<12;j++)
                {
                    float a=j*Tau/12,b=(j+1)*Tau/12;
                    Vector3 P(float t,float s,float k)=>V2(s,r*.94f+Mathf.Sin(t)*r*k,Mathf.Cos(t)*r*k);
                    Quad(j%2==0?Hay:0xe0a834,P(a,-1,1),P(a,1,1),P(b,1,1),P(b,-1,1));
                    foreach(int s in Both)
                    {
                        Quad(0xf6d070,P(a,s,1),P(b,s,1),P(b,s,.62f),P(a,s,.62f));
                        Quad(0xd69a30,P(a,s,.62f),P(b,s,.62f),P(b,s,.3f),P(a,s,.3f));
                        Quad(0xf6d070,P(a,s,.3f),P(b,s,.3f),P(b,s,0),P(a,s,0));
                    }
                }
                Solid(0,r,0,2,r*2,r*1.6f);
            });
        }
        void HayStack(int n)
        {
            for(int j=0;j<3;j++)for(int k=0;k<3-j;k++)
            {
                float x=(k-(2-j)*.5f)*2.1f,y=.55f+j*1.05f;
                Box((j+k)%2==0?Hay:0xe5ad38,x,y,0,2,1,1.3f);foreach(int s in Both)Box(Red,x+s*.55f,y,0,.07f,1.03f,1.34f);
            }
            Fan(0,-1.4f,n);
            Solid(0,1.5f,0,6,3,1.3f);
        }
        void Cow(float x,float z,float yaw,int n)
        {
            At(x,z,yaw,()=>
            {
                int hide=n%3==0?0xf7efe2:n%3==1?0x9b4f2e:0x3a2d34,patch=n%3==0?0x3a2d34:0xf7efe2;
                foreach(int s in Both)foreach(int k in Both)Box(hide,s*.62f,.42f,k*.27f,.24f,.98f,.24f);
                Oval(hide,0,1.24f,0,1.08f,.58f,.5f,10,7);Oval(patch,-.35f,1.42f,.17f,.42f,.36f,.4f,8,6);Oval(patch,.42f,1.3f,-.2f,.34f,.36f,.38f,8,6);
                Oval(hide,1.17f,1.62f,0,.34f,.34f,.29f,8,6);Oval(0xffb9ac,1.44f,1.5f,0,.18f,.2f,.23f,8,5);
                foreach(int s in Both){Oval(Ink,1.33f,1.75f,s*.2f,.06f,.08f,.06f);Oval(hide,1.02f,1.85f,s*.34f,.1f,.09f,.2f);Beam(Cream,V(1.1f,1.88f,s*.15f),V(1.15f,2.1f,s*.24f),.07f);}
                Beam(hide,V(-1.02f,1.5f,0),V(-1.25f,.8f,0),.08f);Oval(patch,-1.25f,.75f,0,.1f,.16f,.1f);
            });
        }
        void Horse(float x,float z,float yaw,int n)
        {
            At(x,z,yaw,()=>
            {
                int c=n%3==0?0x8a4a2a:n%3==1?0xd8a765:0xf3ede2,m=n%3==1?Cream:0x2f2430;
                foreach(int s in Both)foreach(int k in Both)Box(c,s*.6f,.55f,k*.22f,.19f,1.25f,.19f);
                Oval(c,0,1.5f,0,.95f,.46f,.4f,10,7);Beam(c,V(.7f,1.6f,0),V(1.15f,2.4f,0),.4f);
                Oval(c,1.36f,2.44f,0,.42f,.22f,.2f,8,6);Beam(m,V(.66f,1.95f,0),V(1.05f,2.72f,0),.17f);
                Beam(m,V(-.88f,1.6f,0),V(-1.15f,.8f,0),.2f);foreach(int s in Both)Oval(Ink,1.45f,2.52f,s*.18f,.05f,.07f,.05f);
            });
        }
        void Sheep(float x,float z,float yaw)
        {
            At(x,z,yaw,()=>
            {
                foreach(int s in Both)foreach(int k in Both)Box(Ink,s*.3f,.22f,k*.17f,.12f,.5f,.12f);
                Oval(White,0,.72f,0,.6f,.42f,.42f,8,6);
                for(int j=0;j<5;j++){var p=Radial(j*Tau/5);Oval(0xfffdf6,p.x*.34f,.86f,p.z*.2f,.27f,.24f,.25f,7,5);}
                Oval(Ink,.65f,.86f,0,.22f,.24f,.2f,8,6);foreach(int s in Both)Oval(White,.78f,.93f,s*.1f,.06f,.07f,.05f);
            });
        }
        void Herd(int n)
        {
            for(int j=0;j<5;j++)
            {
                float x=-5+j*2.6f,z=D(-3,3),yaw=D(-60,240);
                if(n%3==0)Cow(x,z,yaw,j+n);else if(n%3==1)Horse(x,z,yaw,j+n);else {Sheep(x,z,yaw);Sheep(x+1.1f,z+1.6f,yaw+40);}
            }
            At(0,-4.4f,0,()=>{Box(Steel,0,.35f,0,3.4f,.7f,1.1f);Box(0x4fb8dc,0,.68f,0,3.1f,.1f,.85f);});
        }
        void Tractor(int c)
        {
            Box(c,.55f,1.35f,0,2.1f,.85f,.95f);Box(Tar,1.62f,1.35f,0,.1f,.7f,.8f);Box(c,-.8f,1.15f,0,1,.5f,1.2f);
            Box(c,-.75f,2.85f,0,1.5f,.12f,1.5f);foreach(int s in Both)foreach(int k in Both)Box(Tar,-.75f+s*.65f,2.2f,k*.62f,.09f,1.3f,.09f);
            Ring(Tar,1.05f,1.75f,.25f,.08f,.08f,1);
            foreach(int s in Both)
            {
                for(int j=0;j<4;j++)Box(Ink,-.75f,.95f,s*.95f,1.9f,.76f,.45f,j*45);Box(Gold,-.75f,.95f,s*.98f,.86f,.86f,.47f,45);
                for(int j=0;j<3;j++)Box(Ink,1.25f,.5f,s*.7f,.98f,.56f,.32f,j*60);Box(Gold,1.25f,.5f,s*.72f,.45f,.45f,.34f,45);
            }
            Fan2(-.75f,1.85f,0);Solid(0,1.3f,0,3.6f,2.6f,2.2f);
        }
        void Scarecrow(int n)
        {
            Box(Wood,0,1.2f,0,.13f,2.8f,.13f);Box(Wood,0,1.9f,-.02f,2.4f,.12f,.12f);
            Box(Any(Bright,n),0,1.62f,.05f,.8f,.95f,.36f);foreach(int s in Both)Box(Any(Bright,n),s*.75f,1.9f,.03f,.8f,.32f,.3f,s*-6);
            Oval(0xf2cf8a,0,2.55f,.05f,.38f,.38f,.35f,9,6);Ring(0xc98a3a,0,2.76f,.05f,.62f,.62f,.08f,1,10);Ring(0xc98a3a,0,2.8f,.05f,.33f,.33f,.55f,.4f,8);
            foreach(int s in Both){Oval(Ink,s*.13f,2.6f,.38f,.05f,.06f,.04f);Beam(Hay,V(s*1.15f,1.9f,0),V(s*1.42f,1.75f,.05f),.14f);}
        }
        void Pumpkins(int n)
        {
            for(int j=0;j<7;j++)
            {
                float x=D(-2.6f,2.6f),z=D(-1.4f,1.4f),r=D(.3f,.62f),y=Base(x,z);
                Oval(j%4==3?0xf4e3c0:0xf27a1c,x,y+r*.66f,z,r,r*.76f,r,9,6);Box(0x4b7a35,x,y+r*1.45f,z,.12f,.26f,.12f,14);
            }
        }
        void MailRow(int n)
        {
            Box(Wood,0,.9f,-.05f,3,.12f,.3f);
            foreach(int s in Both)Box(Wood,s*1.2f,.4f,-.05f,.13f,1.1f,.13f);
            for(int j=0;j<4;j++){Box(Any(Bright,n+j),-1.1f+j*.74f,1.2f,0,.5f,.42f,.72f);Box(Red,-.83f+j*.74f,1.44f,0,.05f,.36f,.1f);}
        }
        void Barn(int c,float w,float depth)
        {
            // Gambrel roof, white cross-braced doors and a hay loft.
            const float h=5.4f;float z=depth*.5f;
            Structure(c,0,h*.5f-1.5f,0,w,h+3,depth);
            float a=w*.5f+.4f,b=w*.31f,m=h+3,t=h+4.6f;
            foreach(int s in Both)
            {
                Quad(0x4a4f63,V2(s*a,h,z+.5f),V2(s*a,h,-z-.5f),V2(s*b,m,-z-.5f),V2(s*b,m,z+.5f));
                Quad(0x5d6378,V2(s*b,m,z+.5f),V2(s*b,m,-z-.5f),V2(0,t,-z-.5f),V2(0,t,z+.5f));
                Quad(c,V2(-w*.5f,h,s*z),V2(w*.5f,h,s*z),V2(b,m,s*z),V2(-b,m,s*z));Quad(c,V2(-b,m,s*z),V2(b,m,s*z),V2(0,t-.2f,s*z),V2(0,t-.2f,s*z));
            }
            foreach(int s in Both)
            {
                Box(White,s*1.5f,1.9f,z+.04f,2.7f,3.8f,.1f);Box(Shade(c,.82f),s*1.5f,1.9f,z+.1f,2.3f,3.4f,.08f);
                Beam(White,V(s*.4f,.3f,z+.18f),V(s*2.6f,3.5f,z+.18f),.2f);Beam(White,V(s*2.6f,.3f,z+.18f),V(s*.4f,3.5f,z+.18f),.2f);
                Beam(White,V(s*a,h,z+.52f),V(s*b,m,z+.52f),.28f);Beam(White,V(s*b,m,z+.52f),V(0,t,z+.52f),.28f);
                Box(White,s*w*.36f,2.6f,z+.05f,1.1f,1.3f,.1f);Box(0x3b5168,s*w*.36f,2.6f,z+.1f,.8f,1,.08f);
            }
            Box(White,0,h+1.2f,z+.05f,2,2,.1f);Box(0x3a2a35,0,h+1.2f,z+.1f,1.6f,1.6f,.08f);Box(Hay,0,h+.75f,z+.2f,1.5f,.7f,.4f);
            Box(White,0,t+.7f,0,1.2f,1.4f,1.2f);Slope(0x4a4f63,1.8f,1.8f,t+1.4f,1,.85f);Box(Gold,0,t+3,0,.8f,.12f,.08f);Box(Tar,0,t+2.7f,0,.07f,1,.07f);
        }
        void Farmyard(int n)
        {
            int c=Any(new[]{0xc23329,0xd9d3c4,0x3f7f8f,0xc23329},n);
            Barn(c,11,10);
            At(-9.4f,-2,0,()=>
            {
                Ring(0xdfe5ea,0,-1,0,2.3f,2.3f,12,1,14);for(int j=0;j<5;j++)Ring(0x9aa7b4,0,1+j*2.2f,0,2.36f,2.36f,.16f,1,14);
                Oval(0x9fb3c4,0,11,0,2.35f,1.6f,2.35f,14,7);Solid(0,6,0,4,13,4);
            });
            if(n%2==0)At(9.6f,1.5f,12,()=>Tractor(n%4==0?0x2f8f3e:Red));else At(9,1,0,()=>HayStack(n));
            Fence(-13,-6,5.6f);Fence(6,13,5.6f);
        }
        void Fence(float a,float b,float z)
        {
            int n=Mathf.CeilToInt((b-a)/2.1f);
            for(int j=0;j<=n;j++){float x=Mathf.Lerp(a,b,j/(float)n);Box(White,x,Base(x,z)+.6f,z,.16f,1.5f,.16f);}
            for(int j=0;j<n;j++)
            {
                float x=Mathf.Lerp(a,b,j/(float)n),y=Mathf.Lerp(a,b,(j+1f)/n);
                for(int k=0;k<2;k++)Beam(White,V(x,Base(x,z)+.55f+k*.48f,z),V(y,Base(y,z)+.55f+k*.48f,z),.12f);
            }
        }
        void Chapel(int n)
        {
            Structure(White,0,2.2f,-1.5f,6.4f,7,9);
            foreach(int s in Both)
            {
                Quad(0x50617c,V2(s*3.6f,5.6f,3.3f),V2(s*3.6f,5.6f,-6.3f),V2(0,9.2f,-6.3f),V2(0,9.2f,3.3f));
                Quad(White,V2(-3.2f,5.6f,s*4.5f-1.5f),V2(3.2f,5.6f,s*4.5f-1.5f),V2(0,9,s*4.5f-1.5f),V2(0,9,s*4.5f-1.5f));
                Box(Any(Bright,n+2+s),s*1.9f,3.2f,3.06f,.8f,2,.1f);
                for(int j=0;j<3;j++)Box(Any(Bright,n+j),s*3.22f,3.3f,-4+j*2.6f,.08f,2.1f,.9f);
            }
            Structure(White,0,5,3.4f,2.6f,12,2.4f);Box(0x8b5a3c,0,1.4f,4.65f,1.4f,2.8f,.12f);
            Box(Tar,0,9.4f,3.4f,1.6f,1.6f,2.6f);Oval(Gold,0,9.3f,3.4f,.5f,.56f,.5f,9,6);
            Ring(0x50617c,0,11,3.4f,1.95f,1.95f,5.4f,.03f,4);Oval(Gold,0,16.5f,3.4f,.18f,.18f,.18f);
        }
        void Homestead(int n)
        {
            int c=Any(new[]{0xffe39b,0xa9dbe8,0xffc2b4,0xf7f3e6,0xb9dfae},n);
            Structure(c,0,1.6f,0,8.4f,6,6.4f);
            foreach(int s in Both)
            {
                Quad(s<0?0x5c6784:0x6b7795,V2(-4.8f,4.5f,s*3.8f),V2(4.8f,4.5f,s*3.8f),V2(4.8f,7.7f,0),V2(-4.8f,7.7f,0));
                Quad(c,V2(s*4.2f,4.5f,-3.2f),V2(s*4.2f,4.5f,3.2f),V2(s*4.2f,7.5f,0),V2(s*4.2f,7.5f,0));
                Box(White,s*2.4f,2.6f,3.24f,1.5f,1.7f,.1f);Box(0x4f86a4,s*2.4f,2.6f,3.3f,1.2f,1.4f,.08f);
                foreach(int k in Both)Box(Any(Bright,n+1),s*2.4f+k*1,2.6f,3.28f,.42f,1.7f,.08f);
                Box(White,s*3.6f,1.7f,5,.18f,3.4f,.18f);
            }
            Box(Any(Bright,n+1),0,1.7f,3.26f,1.2f,2.5f,.12f);Box(Wood,0,.22f,4.3f,8.4f,.4f,2);
            Quad(0x7884a3,V2(-4.6f,3.3f,5.3f),V2(4.6f,3.3f,5.3f),V2(4.6f,4.3f,3.2f),V2(-4.6f,4.3f,3.2f));
            Box(0x9b4a3a,2.6f,7.6f,-.8f,.9f,2.4f,.9f);
            Laundry(V(-9.5f,2.1f+Base(-9.5f,0),0),V(-4.6f,2.1f,0),n);Box(Wood,-9.5f,1+Base(-9.5f,0),0,.14f,2.4f,.14f);
        }
        void PumpJack(int n)
        {
            Box(0x8a8f9c,0,.2f,0,7,.7f,2.4f);
            foreach(int s in Both){Beam(Tar,V(-1,.4f,s*.9f),V(0,4.6f,0),.24f);Beam(Tar,V(1,.4f,s*.9f),V(0,4.6f,0),.24f);}
            Box(0x3f4b66,-2.5f,1,0,1.6f,1.3f,1.4f);Ring(Steel,3.1f,.4f,0,.16f,.16f,2);
            Solid(0,2,0,7,5,2);
            var q=bearing;float phase=n*1.7f;int c=Any(new[]{0xff8a24,0x2fa7b8,Red},n);
            Moving("Pumpjack",V(0,4.7f,0),()=>
            {
                Box(c,0,0,0,7,.55f,.5f);Oval(c,3.4f,-.35f,0,.55f,1.05f,.3f,10,6);Box(Tar,-3,-.5f,0,1.3f,1.3f,1);
                Box(Steel,3.75f,-2.1f,0,.07f,2.8f,.07f);
            },(tr,t)=>tr.localRotation=q*Quaternion.Euler(0,0,11*Mathf.Sin(t*1.25f+phase)),false);
        }
        void Elevator(int n)
        {
            // Working slip-form elevator with a head house and rail siding.
            for(int j=-2;j<=2;j++){Ring(0xf2ead8,j*4,-1,0,2.15f,2.15f,17,1,14);Box(0xd9cfba,j*4+2,7,0,.5f,15,2.6f);}
            Solid(0,8,0,20,18,4.3f);
            Structure(0xf2ead8,0,18,0,18,3.4f,3.6f);Structure(0xe5dbc4,-7,14,0,4,24,5);
            for(int j=0;j<6;j++)Box(0x3f5a72,-6+j*2.7f,18.3f,1.86f,1.1f,1.2f,.08f);
            Oval(Hay,3,10.4f,2.15f,2.2f,2.2f,.12f,16,6);for(int j=-2;j<=2;j++)Beam(0xb87818,V(3,8.9f,2.32f),V(3+j*.55f,11.6f-Mathf.Abs(j)*.3f,2.32f),.2f);
            Box(Red,-7,24.4f,2.55f,3.2f,1.6f,.08f);Beam(Steel,V(6,18,2),V(9.5f,2.5f,5),.5f);
            At(6,6,0,()=>Truck(0x3b84c4,White,3));
        }
        void Tank(int n)
        {
            // Water tower with a face. Every small town should have one.
            foreach(int s in Both)foreach(int p in Both)
            {
                Beam(0x9db4c4,V(s*3,-1,p*3),V(s*1.9f,12,p*1.9f),.34f);Beam(0x9db4c4,V(s*2.6f,4,p*2.6f),V(-s*2.3f,8,p*2.3f),.16f);
            }
            Ring(0x9db4c4,0,-1,0,.5f,.5f,13);Solid(0,6,0,6,14,6);
            int c=Any(new[]{0xbfe6f2,0xffd84a,0xffb0bd},n);
            Oval(c,0,14.6f,0,4.6f,3.5f,4.6f,18,11);Ring(Coral,0,14.2f,0,4.68f,4.68f,.6f,1,18);Ring(White,0,17.6f,0,1.1f,1.1f,.9f,.6f,10);
            foreach(int s in Both){Oval(Ink,s*1.3f,15.9f,4.15f,.32f,.58f,.2f,9,6);Oval(0xff8f8f,s*2.4f,14.9f,3.9f,.5f,.36f,.2f,8,5);}
            for(int j=-2;j<=2;j++)Box(Ink,j*.42f,14.85f+.1f*j*j,4.6f,.5f,.2f,.12f,j*15);
        }
        void Boulders(int n,int c)
        {
            for(int j=0;j<5;j++)
            {
                float x=D(-3.4f,3.4f),z=D(-2,2),r=D(.5f,1.5f),y=Base(x,z);
                Ring(c,x,y-.4f,z,r,r*.8f,r*.75f,.86f,7);Ring(Shade(c,1.16f),x,y-.4f+r*.75f,z,r*.86f,r*.69f,r*.35f,.7f,7);Ring(Cream,x,y-.4f+r*1.1f,z,r*.61f,r*.49f,r*.14f,.9f,7);
            }
            for(int j=0;j<3;j++)Yucca(D(-3.6f,3.6f),D(.4f,2.4f),D(.7f,1.2f));
        }
        void Yucca(float x,float z,float h)
        {
            float y=Base(x,z);
            Swaying(y,y+h*2,60,()=>
            {
                for(int j=0;j<9;j++){var p=Radial(j*2.4f);Beam(j%2==0?0x6f9a4a:0x8bb45c,V(x,y,z),V(x+p.x*h*.7f,y+h*(.5f+.5f*(j%3)*.5f),z+p.z*h*.7f),.1f);}
                Beam(0x9aa65a,V(x,y,z),V(x,y+h*1.9f,z),.08f);
                for(int j=0;j<5;j++)Oval(Cream,x+(j%2==0?.1f:-.1f),y+h*(1.25f+j*.15f),z,.15f,.15f,.15f,6,4);
            });
        }
        // Weathered red gypsum stack with pale seams.
        void Butte(float r,float h,int n)
        {
            // A tall stack with a lower shoulder leaning on each side.
            int[] rust={0xb8492c,0xc95a34,0xa63d28,0xd2673a};
            float crown=0;
            for(int k=0;k<3;k++)
            {
                float x=k==0?0:(k==1?-1:1)*r*.52f,z=k==0?-r*.1f:r*.2f,w=r*(k==0?.72f:.54f),top=h*(k==0?1:k==1?.58f:.4f);
                float y=Base(x,z)-2;int beds=k==0?7:4;
                for(int j=0;j<beds;j++)
                {
                    bool seam=j%3==2;float step=(top+2)*(seam?.045f:.95f/(beds-beds/3)*.92f);
                    Ring(seam?0xf0c090:Any(rust,j+k+n),x+D(-.04f,.04f)*w,y,z+D(-.04f,.04f)*w,w*(seam?1.05f:1),w*(seam?.89f:.84f),step,seam?1:.86f,9);
                    y+=step;w*=seam?.97f:.86f;
                }
                if(k==0)crown=y;else Bush(x,y-.15f,z,.8f,0x6f8f3a);
            }
            Plant(Species.Cedar,0,crown-.3f,-r*.1f,2.2f,0x3b7152);
            Solid(0,h*.4f,0,r*1.5f,h*1.1f,r*1.2f);
        }
        void Camp(int n)
        {
            foreach(int s in Both)At(s*2.4f,-.6f,-s*24,()=>
            {
                int c=Any(Bright,n+s+1);
                foreach(int k in Both)Quad(k<0?c:Shade(c,.82f),V2(k*1.5f,-.1f,1.5f),V2(k*1.5f,-.1f,-1.5f),V2(0,2.1f,-1.5f),V2(0,2.1f,1.5f));
                Quad(Shade(c,.55f),V2(-1.4f,0,1.3f),V2(1.4f,0,1.3f),V2(0,2,1.3f),V2(0,2,1.3f));
            });
            for(int j=0;j<6;j++){var p=Radial(j*Tau/6)*.6f;Oval(0x8b8894,p.x,.1f,1.8f+p.z,.2f,.17f,.2f,6,4);}
            Swaying(.2f,1.5f,160,()=>{Ring(0xff8a1e,0,.1f,1.8f,.36f,.36f,1,.05f,7);Ring(0xffdc3a,0,.1f,1.86f,.2f,.2f,.7f,.05f,6);});
            Fan(-1.5f,2.4f,n);Fan(1.6f,2.2f,n+2);
        }

        // ---- Airfield ------------------------------------------------------------
        void Baggage(int n)
        {
            for(int j=0;j<3;j++)
            {
                float x=-3+j*2.7f;
                Box(j==0?Gold:Steel,x,.55f,0,2.1f,.34f,1.3f);foreach(int s in Both)foreach(int k in Both)Wheel(x+k*.7f,.28f,s*.6f,.27f);
                if(j==0){Box(Gold,x-.4f,1.1f,0,.9f,.9f,1.2f);Fan2(x+.4f,1.2f,0);continue;}
                for(int k=0;k<5;k++)Box(Any(Bright,n+j*3+k),x-.6f+(k%3)*.6f,.98f+(k/3)*.5f,0,.52f,.5f,.9f,0,0,D(-7,7));
            }
            Solid(-.3f,.8f,0,7.4f,1.6f,1.3f);
        }
        void Tanker(int c)
        {
            Box(Tar,0,.62f,0,7,.3f,2);Box(White,2.8f,1.5f,0,1.5f,1.8f,2.1f);Box(0x8fd0ef,3.3f,1.85f,0,.6f,.8f,2.14f);
            for(int j=0;j<12;j++)
            {
                float a=j*Tau/12,b=(j+1)*Tau/12;
                Quad(j<6?White:c,V2(-3.4f,1.75f+Mathf.Sin(a)*1.05f,Mathf.Cos(a)*1.05f),V2(1.7f,1.75f+Mathf.Sin(a)*1.05f,Mathf.Cos(a)*1.05f),V2(1.7f,1.75f+Mathf.Sin(b)*1.05f,Mathf.Cos(b)*1.05f),V2(-3.4f,1.75f+Mathf.Sin(b)*1.05f,Mathf.Cos(b)*1.05f));
                foreach(float x in new[]{-3.4f,1.7f})Quad(c,V2(x,1.75f,0),V2(x,1.75f+Mathf.Sin(a)*1.05f,Mathf.Cos(a)*1.05f),V2(x,1.75f+Mathf.Sin(b)*1.05f,Mathf.Cos(b)*1.05f),V2(x,1.75f,0));
            }
            foreach(int s in Both)foreach(float x in new[]{-2.6f,-1.5f,2.6f})Wheel(x,.5f,s*.9f,.48f);
            Solid(0,1.5f,0,7,3,2.1f);
        }
        void Biplane(int c,int trim)
        {
            Oval(c,0,1.7f,0,3,.62f,.6f,12,7);Oval(trim,2.75f,1.7f,0,.5f,.66f,.64f,10,6);
            Box(trim,1,1.4f,0,1.3f,.12f,8);Box(trim,1,3.1f,0,1.4f,.12f,8.6f);
            foreach(int s in Both){Box(Wood,1.4f,2.25f,s*2.9f,.1f,1.7f,.1f);Box(Wood,.6f,2.25f,s*2.9f,.1f,1.7f,.1f);Box(White,1,3.18f,s*3.3f,1.42f,.05f,1.1f);Beam(Tar,V(1.4f,1.3f,s*.3f),V(1.5f,.45f,s*.9f),.12f);Wheel(1.5f,.42f,s*.95f,.4f);}
            Box(trim,-2.7f,1.9f,0,.9f,.1f,2.8f);Box(trim,-2.75f,2.45f,0,.9f,1.2f,.1f);Oval(Ink,-.1f,2.25f,0,.5f,.16f,.35f);
            var q=bearing;
            Moving("Propeller",V(3.3f,1.7f,0),()=>{Box(Wood,0,0,0,.1f,2.7f,.24f);Oval(Gold,.05f,0,0,.22f,.2f,.2f);},(tr,t)=>tr.localRotation=q*Quaternion.Euler(t*430,0,0));
            Solid(0,1.6f,0,6,3,2);
        }
        void EngineStand(int n)
        {
            Box(Gold,0,.5f,0,2.6f,.26f,1.8f);foreach(int s in Both)Box(Gold,s*1,1.1f,0,.2f,1.4f,1.4f);
            for(int j=0;j<14;j++)
            {
                float a=j*Tau/14,b=(j+1)*Tau/14;
                Vector3 P(float t,float x,float r)=>V2(x,2.1f+Mathf.Sin(t)*r,Mathf.Cos(t)*r);
                Quad(White,P(a,-1.7f,.8f),P(a,1.2f,1.2f),P(b,1.2f,1.2f),P(b,-1.7f,.8f));Quad(Sky,P(a,1.2f,1.2f),P(a,1.55f,1.05f),P(b,1.55f,1.05f),P(b,1.2f,1.2f));
                Quad(j%2==0?Tar:Steel,P(a,1.35f,1.06f),P(a,1.35f,.2f),P(b,1.35f,.2f),P(b,1.35f,1.06f));
            }
            Oval(White,1.4f,2.1f,0,.34f,.24f,.24f);Solid(0,1.4f,0,3.4f,2.8f,2);
        }
        void Containers(int n)
        {
            for(int j=0;j<3;j++)
            {
                float x=j<2?-3.1f+j*6.2f:-1,y=j<2?1.2f:3.65f;int c=Any(Bright,n+j*2);
                Box(c,x,y,0,6,2.4f,2.4f);for(int k=0;k<8;k++)Box(Shade(c,.8f),x-2.6f+k*.75f,y,0,.17f,2.2f,2.5f);
                Box(White,x,y+.2f,1.26f,1.6f,.8f,.04f);
            }
            Solid(0,1.2f,0,12.2f,2.4f,2.4f);Solid(-1,3.65f,0,6,2.4f,2.4f);
        }
        void Rocket(int n)
        {
            int c=Any(new[]{Red,Coral,Sky},n);
            Ring(0x9aa3b0,0,-.4f,0,3.4f,3.4f,.8f,1,16);
            Ring(White,0,2,0,1.35f,1.35f,8.5f,1,14);Ring(c,0,10.5f,0,1.35f,1.35f,3.4f,.05f,14);Ring(c,0,4,0,1.4f,1.4f,.8f,1,14);
            Ring(Tar,0,.9f,0,1,1,1.2f,1.3f,12);Oval(0x7fd0f0,0,8.2f,1.3f,.55f,.55f,.2f,12,6);Ring(Gold,0,8.95f,0,1.38f,1.38f,.16f,1,14);
            for(int j=0;j<3;j++){float a=j*120+30;Box(c,Mathf.Sin(a*Mathf.Deg2Rad)*1.9f,2.6f,Mathf.Cos(a*Mathf.Deg2Rad)*1.9f,.22f,2.8f,1.5f,0,0,a);}
            Box(Coral,-3,6,0,.6f,13,.6f);for(int j=0;j<4;j++)Box(Coral,-2,2+j*3,0,2,.24f,.3f);Solid(0,5,0,4,11,4);
        }

        // ---- Water -----------------------------------------------------------
        void Sailboat(int n)
        {
            var q=bearing;var anchor=origin;float phase=n*1.9f;int c=Any(Bright,n),e=Any(Bright,n+3);
            Moving("Sailboat",Vector3.zero,()=>
            {
                Oval(White,0,.3f,0,3.4f,.85f,1.15f,12,6);Box(c,0,.62f,0,5.6f,.26f,1.9f);Box(Wood,0,.85f,0,3,.2f,1.2f);
                Ring(Wood,.3f,.6f,0,.09f,.09f,8.6f,1,6);
                for(int j=0;j<4;j++)
                {
                    float y=1.7f+j*1.75f,w=3.3f*(1-j*.24f),v=3.3f*(1-(j+1)*.24f);
                    Quad(j%2==0?c:White,V2(.2f,y,0),V2(.2f-w,y,.3f),V2(.2f-v,y+1.75f,.2f),V2(.2f,y+1.75f,0));
                }
                Quad(e,V2(.5f,1.6f,0),V2(3.2f,1.3f,0),V2(.45f,7.6f,0),V2(.45f,7.6f,0));
                Fan2(-1.4f,1.35f,.1f);
            },(tr,t)=>
            {
                var p=anchor+q*V(Mathf.Sin(t*.16f+phase)*13,0,0);p.y=(sim.Arena!=null?anchor.y:sim.Track.Ground(p.x,p.z))+.12f*Mathf.Sin(t*1.7f+phase);
                tr.localPosition=p;tr.localRotation=q*Quaternion.Euler(5*Mathf.Sin(t*1.1f+phase),Mathf.Cos(t*.16f+phase)>0?0:180,0);
            });
        }
        void Ferry(int c)
        {
            var q=bearing;var anchor=origin;
            Moving("Ferry",Vector3.zero,()=>
            {
                Oval(Tar,0,0,0,15,1.6f,4.2f,18,7);Box(c,0,1.6f,0,26,2.2f,7);Box(c,0,3.9f,0,23,2.6f,6.4f);Box(Shade(c,1.1f),0,6.3f,0,19,2.2f,5.6f);
                for(int k=0;k<3;k++)for(int j=0;j<13-k*2;j++)Box(0x1f3350,(j-(12-k*2)*.5f)*1.7f,1.8f+k*2.3f,0,1.1f,1,7.1f-k*.62f);
                foreach(int s in Both){Box(White,s*6.5f,8.3f,0,3,1.9f,4);Box(0x9fd4ec,s*6.5f,8.5f,0,3.05f,.9f,4.05f);}
                Ring(Ink,0,7.3f,0,1.2f,1,2.9f,1,12);Ring(c,0,8.6f,0,1.25f,1.05f,.8f,1,12);
                foreach(int s in Both)Oval(White,s*13,.1f,0,3,.3f,4.4f);
            },(tr,t)=>
            {
                var p=anchor+q*V(Mathf.Sin(t*.05f)*42,0,0);p.y=(sim.Arena!=null?anchor.y:sim.Track.Ground(p.x,p.z))+.08f*Mathf.Sin(t);
                tr.localPosition=p;tr.localRotation=q*Quaternion.Euler(.7f*Mathf.Sin(t*.8f),0,0);
            });
        }
        void Buoys(int n)
        {
            for(int j=0;j<3;j++)
            {
                float x=-5+j*5,y=Base(x,0);int c=Any(Bright,n+j);
                Swaying(y-1,y+3,200,()=>{Oval(c,x,y+.1f,0,.85f,.55f,.85f,10,6);Ring(White,x,y+.3f,0,.5f,.5f,.9f,.6f,9);Ring(c,x,y+1.2f,0,.3f,.3f,.9f,.3f,9);Oval(Gold,x,y+2.2f,0,.2f,.2f,.2f);});
            }
        }
        void Pier(int n)
        {
            Box(Wood,0,.5f,0,4,.3f,9);for(int j=0;j<4;j++)foreach(int s in Both)Ring(Bark,s*1.8f,-2,-3.6f+j*2.4f,.2f,.2f,3.4f,1,7);
            At(0,-2,0,()=>Parasol(Any(Bright,n)),.6f);Fan(-1.1f,0,n);Fan(1.1f,1.4f,n+1,true);
        }
    }
}
