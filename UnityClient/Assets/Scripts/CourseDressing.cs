using System;
using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // Fills what the exported course and its districts leave bare, in three
    // layers: the verge, set pieces between the buildings, and the air.
    // Collision never depends on the graphics tier. Every slot rolls its own
    // dice, and a lighter tier only skips drawing pieces without a footprint.
    sealed partial class CourseScenery
    {
        System.Random dice;
        readonly Dictionary<Vector2Int,List<Vector3>> dressed=new Dictionary<Vector2Int,List<Vector3>>();
        List<Vector3> swayVertices=new List<Vector3>(),swayNormals=new List<Vector3>();
        List<Color32> swayColors=new List<Color32>();
        List<int> swayFaces=new List<int>();
        float D(float low,float high)=>low+(float)dice.NextDouble()*(high-low);

        // Draw loose cloth, stalks and people into the wind mesh. The weight
        // grows from a fixed root to the free end.
        void Swaying(float fixedAt,float free,int most,Action make)
        {
            SwapBuffers();
            int v=vertices.Count;
            make();
            float low=origin.y+fixedAt,span=free-fixedAt;
            for(int i=v;i<vertices.Count;i++)
            {
                var c=colors[i];
                c.a=(byte)(most*Mathf.Clamp01((vertices[i].y-low)/span));
                colors[i]=c;
            }
            SwapBuffers();
        }
        void SwapBuffers()
        {
            var v=vertices;vertices=swayVertices;swayVertices=v;
            var n=normals;normals=swayNormals;swayNormals=n;
            var c=colors;colors=swayColors;swayColors=c;
            var f=faces;faces=swayFaces;swayFaces=f;
        }
        // A part with its own transform. Unlike Dynamic, the pieces already
        // waiting in the buffers stay together in one draw.
        void Moving(string name,Vector3 pivot,Action shape,Action<Transform,float> move,bool shadow=true)
        {
            int v=vertices.Count,f=faces.Count;
            var home=origin;var facing=bearing;
            origin=Vector3.zero;bearing=Quaternion.identity;
            shape();
            origin=home;bearing=facing;
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices,v,vertices.Count-v);mesh.SetNormals(normals,v,normals.Count-v);
            mesh.SetColors(colors,v,colors.Count-v);
            for(int i=f;i<faces.Count;i++)faces[i]-=v;
            mesh.SetTriangles(faces,f,faces.Count-f,0);
            mesh.UploadMeshData(true);
            meshes.Add(mesh);
            vertices.RemoveRange(v,vertices.Count-v);normals.RemoveRange(v,normals.Count-v);
            colors.RemoveRange(v,colors.Count-v);faces.RemoveRange(f,faces.Count-f);
            var part=PlaceMesh(mesh,root,home+facing*pivot);
            part.localRotation=facing;
            if(!shadow)part.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            animators.Add(time=>move(part,time));
        }
        // Hold the fixed parts still inside the wind mesh. Roofs need no
        // shadow of their own, so one draw carries the whole block.
        void Settle()
        {
            int shift=swayVertices.Count;
            swayVertices.AddRange(vertices);swayNormals.AddRange(normals);
            for(int i=0;i<colors.Count;i++){var c=colors[i];c.a=0;swayColors.Add(c);}
            for(int i=0;i<faces.Count;i++)swayFaces.Add(faces[i]+shift);
            vertices.Clear();normals.Clear();colors.Clear();faces.Clear();
        }
        // Cloth, petals and arms are too fine to be worth a second pass
        // through the shadow maps.
        void BakeDressing(string name)
        {
            Bake(name);
            if(swayVertices.Count==0&&planting.Count==0)return;
            SwapBuffers();
            BakePlanting(name+" in the wind");
            root.GetChild(root.childCount-1).GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // The last patch would have been free without an aircraft on it.
        bool besideAircraft;
        // Reserve an empty, level patch beside the road or leave it alone.
        bool Spot(int slot,float d,int side,float lane,float radius,float tall)
        {
            dice=new System.Random(id*7919+slot*31+side);
            var road=sim.Sample(d,side*lane);
            if(BridgeView(d,road.Z,radius)||tall>3.4f&&LandmarkView(sim.Wrap(d),side))return false;
            var p=V(road.X,sim.Track.Ground(road.X,road.Z),road.Z);
            if(Touches(reserved,p,radius)||Touches(water,p,radius)||Touches(dressed,p,radius))return false;
            if(Bank(d)==side || !sim.DryLand(p.x,p.z))return false;
            // The inside of a bend must stay open to the apex.
            float bend=Mathf.DeltaAngle(sim.Sample(d-34).Yaw*Mathf.Rad2Deg,sim.Sample(d+34).Yaw*Mathf.Rad2Deg);
            if(tall>2.6f && lane<38 && bend*side>24)return false;
            float low=p.y,high=p.y;
            for(int i=0;i<6;i++)
            {
                var q=p+Radial(i*Tau/6)*radius;
                float y=sim.Track.Ground(q.x,q.z);
                low=Mathf.Min(low,y);high=Mathf.Max(high,y);
                if(!sim.DryLand(q.x,q.z))return false;
            }
            if(high-low>(radius>4?radius*.42f:1.6f))return false;
            for(float y=p.y;y<p.y+Mathf.Max(2,tall);y+=1.9f)if(sim.SolidAt(p.x,y,p.z,radius*.86f))return false;
            if(Touches(airfields,p,radius)){besideAircraft=true;return false;}
            origin=p;
            bearing=Quaternion.LookRotation(V(-side*road.DZ,0,side*road.DX));
            Mark(dressed,p.x,p.z,radius);
            return true;
        }

        // One entry of a course's kit. Draw receives a seed for its variants.
        struct Piece
        {
            public float Radius,Tall,Lane,Reach;
            public bool Solid;
            public Action<int> Draw;
        }
        static Piece P(float radius,float tall,Action<int> draw,bool solid=false,float lane=0,float reach=0)=>
            new Piece{Radius=radius,Tall=tall,Lane=lane,Reach=reach,Solid=solid,Draw=draw};

        void Dress()
        {
            foreach(var stand in sim.GunPickups)Mark(dressed,stand.At.X,stand.At.Z,2.1f);
            foreach(var stand in sim.PrizeBoxes)Mark(dressed,stand.At.X,stand.At.Z,2.1f);
            foreach(var actor in cast)Mark(dressed,actor.centre.x,actor.centre.z,.9f);
            var near=NearKit();var set=SetPieces();
            Rooftops();
            int count=Mathf.CeilToInt(sim.Length/92);
            float step=sim.Length/count;
            int turn=id*3;
            for(int i=0;i<count;i++)
            {
                float d=i*step;
                foreach(int side in Both)
                {
                    int slot=i*200+(side>0?100:0);
                    // Large pieces choose first, so the small ones close up round them.
                    for(int j=0;j<4;j++)
                    {
                        float at=d+(j+.5f)*step/4;
                        // Step through the kit as if no aircraft were there, so
                        // only its own neighbours change.
                        int taken=0;
                        besideAircraft=false;
                        for(int k=0;k<6;k++)
                        {
                            var piece=set[(turn+k)%set.Length];
                            bool found=false;
                            float first=piece.Lane>0?piece.Lane:20.4f+piece.Radius,reach=piece.Reach>0?piece.Reach:26;
                            for(float lane=first;lane<first+reach&&!found;lane+=6.5f)
                                found=Spot(slot+j,at,side,lane,piece.Radius,piece.Tall);
                            if(taken==0&&(found||besideAircraft))taken=k+1;
                            if(!found)continue;
                            piece.Draw(slot+j*7+i);
                            break;
                        }
                        turn+=taken;
                    }
                    for(int j=0;j<12;j++)
                    {
                        float at=d+(j+.5f)*step/12;
                        bool found=false;
                        Piece piece=default;
                        for(int k=0;k<3&&!found;k++)
                        {
                            piece=near[(slot/100*5+i*3+j+k*4)%near.Length];
                            float lane=piece.Lane>0?piece.Lane:15.5f+piece.Radius+(j%3)*.7f;
                            for(int row=0;row<3&&!found;row++)found=Spot(slot+20+j,at,side,lane+row*5.2f,piece.Radius,piece.Tall);
                        }
                        if(!found || lightCourse&&!piece.Solid&&j%3!=0)continue;
                        piece.Draw(slot+j+i);
                    }
                    if(!lightCourse && id!=2&&id!=3&&id!=7&&id!=10&&id!=13&&id!=19)Lawn(d,step,side,slot);
                    if(!lightCourse || i%2==0)Afloat(d+step*.5f,side,i);
                }
                BakeDressing("Dressing "+i);
            }
            Regatta();
            Airborne();
            BakeDressing("Dressing");
            dressed.Clear();
        }

        Piece[] NearKit()
        {
            Piece crowd=P(3.6f,3.2f,Cheering),bed=P(1.5f,1,n=>FlowerBed(n,2.2f,.8f)),tub=P(.8f,1.4f,FlowerTub);
            Piece bench=P(1.1f,1.2f,n=>Bench(Any(Bright,n))),bikes=P(1.7f,1.2f,BikeRack),crates=P(1.4f,1.7f,Crates);
            Piece cafe=P(3,3,n=>Cafe(n,Any(Bright,n))),board=P(.6f,1.2f,n=>Sandwich(Any(Bright,n))),bin=P(.5f,1,n=>Bin(0x2f7d63));
            Piece hydrant=P(.45f,1,n=>Hydrant(n%2==0?Red:Gold)),flags=P(.7f,2.5f,n=>StreetFlags(Any(Bright,n),Any(Bright,n+3)));
            Piece topiary=P(.8f,2.5f,Topiary),picnic=P(2.9f,3,Picnic),news=P(1.7f,3,n=>NewsStand(Any(new[]{0x2f7d63,0x3465b0,Red},n)),true,21.6f);
            Piece stall=P(2,3.2f,n=>Stall(Any(Bright,n),n),true,22),car=P(2.4f,1.9f,n=>Car(Any(Bright,n),n),true,22.6f);
            Piece cones=P(1.7f,1,Cones),post=P(.5f,1.6f,n=>PostBox(0x2c5fb3,false));
            switch(id)
            {
                case 0: return new[]{P(3.4f,2.4f,n=>Sunflowers(n,7,3.4f)),bed,P(2,2,n=>Pumpkins(n)),crowd,P(3.4f,2.4f,n=>Sunflowers(n+1,7,4)),P(1.8f,2,MailRow),bed,P(1.5f,3,Scarecrow),picnic,P(3.2f,2,n=>{HayRoll(-1.4f,0,20,1.1f);HayRoll(1.3f,-.6f,70,1.1f);},true,21.5f),flags};
                case 1: return new[]{bed,P(3.4f,2.4f,n=>Crop(0xd9a83c,7,3.6f,.9f,false)),crowd,flags,P(3.2f,3,HayStack,true,22),bed,P(1.8f,2,MailRow),P(3.4f,1.8f,n=>Boulders(n,0xb8492c)),picnic,P(2,2,Pumpkins),stall};
                case 4: return new[]{P(3.4f,2.4f,n=>Crop(0xf0bf3a,7,4,1,false)),bed,crowd,P(3.4f,2.4f,n=>Sunflowers(n,7,3)),flags,P(3.2f,2,n=>{HayRoll(-1.4f,0,8,1.1f);HayRoll(1.3f,-.4f,-30,1.1f);},true,21.5f),bed,P(1.5f,3,Scarecrow),stall,P(1.8f,2,MailRow)};
                case 5: return new[]{P(3.4f,1.8f,n=>Boulders(n,0xb8492c)),bed,crowd,P(3,2.2f,Camp),bed,P(3.4f,1.8f,n=>Boulders(n,0xc75c33)),flags,P(1.5f,3,Scarecrow),picnic};
                case 12: return new[]{bed,P(3.4f,1.8f,n=>Boulders(n,0xb8492c)),crowd,bed,P(3,2.2f,Camp),bed,P(3.4f,2.4f,n=>Crop(0xc9bf4a,7,3.6f,.7f,false)),flags,picnic,P(3.4f,1.8f,n=>Boulders(n,0xc75c33))};
                case 8: return new[]{P(1.7f,1,Cones),crowd,P(3.9f,2,Baggage,true,22.4f),flags,bed,crates,P(3.5f,3,n=>Tanker(Any(Bright,n)),true,22.4f),bed,P(2,3,EngineStand,true,21.5f),picnic};
                case 7: return new[]{P(2,2,GlowCaps),P(1.6f,2.7f,PaintCans),crowd,P(1.9f,2.6f,NeonSign,false,21),bed,P(2,2,GlowCaps),P(2,2,Vending,true,21),tub,board,cones};
                case 10: return new[]{crowd,P(1.9f,2.6f,NeonSign,false,21),tub,news,hydrant,flags,cafe,P(1.6f,2.7f,PaintCans),board,bikes,post,stall};
                case 18: return new[]{P(3,2.5f,n=>Lanterns(5.2f,n)),tub,crowd,P(2,2,Vending,true,21),bed,bikes,P(1.9f,2.6f,NeonSign,false,21),cafe,flags,topiary};
                case 19: return new[]{P(2,2,Vending,true,21),P(3,2.5f,n=>Lanterns(5.2f,n)),bed,P(.8f,2.4f,n=>StoneLantern()),crowd,P(1.9f,2.6f,NeonSign,false,21),bikes,tub,flags,board,stall};
                case 15: return new[]{P(.8f,2,n=>PostBox(Red,true)),bed,crowd,P(.9f,2.5f,n=>PhoneBox(),true,20.6f),flags,cafe,bench,topiary,bikes,tub,news,picnic};
                case 16: return new[]{topiary,bed,crowd,flags,cafe,bench,P(2,3,n=>Statue(0xb8908a,0x5f8f84,n),true,22),tub,bed,stall};
                case 17: return new[]{bed,cafe,crowd,tub,flags,stall,bench,P(2,3,n=>Statue(0xc9a77c,0x6f7f72,n),true,22),bed,board,topiary};
                case 9: return new[]{bed,bench,crowd,flags,picnic,bikes,bin,bed,topiary,news,P(3.1f,2,n=>Fountain(0),true,23.5f),board};
                case 6: return new[]{bed,crowd,bench,flags,picnic,cafe,bikes,bed,bin,stall,topiary};
                case 13: return new[]{bed,crowd,flags,car,bench,tub,P(1.6f,2.7f,PaintCans),cafe,hydrant,bikes,board};
                case 3: return new[]{hydrant,cafe,tub,crowd,bikes,news,crates,board,stall,bin,flags,bed};
                case 2: return new[]{tub,cafe,bikes,crowd,crates,flags,car,bed,hydrant,board,stall,bench};
                default: return new[]{tub,hydrant,crowd,cafe,bikes,news,bed,bench,flags,crates,board,bin};
            }
        }

        Piece[] SetPieces()
        {
            Piece hoarding=P(4,8,Billboard,true,24),field=P(6,2.4f,n=>Sunflowers(n,12,8));
            Piece herd=P(6.4f,2.6f,Herd,false,29),yard=P(13,14,Farmyard,true,46,32),house=P(8.6f,9,Homestead,true,36);
            Piece mill=P(4.8f,18,n=>Turbine(true),true,31),jack=P(4.4f,6,PumpJack,true,27),tank=P(5.4f,19,Tank,true,38);
            Piece church=P(8,18,Chapel,true,37),lift=P(13,24,Elevator,true,50,32);
            Piece truck=P(3.6f,5.5f,n=>Truck(Any(Bright,n),Any(Bright,n+3),n),true,24);
            Piece rolls=P(6,2.6f,n=>{for(int j=0;j<5;j++)HayRoll(-5+j*2.5f,D(-3,3),D(0,180),1.25f);},true,29);
            Piece bus=P(4.6f,4.6f,n=>DoubleDecker(Any(new[]{Red,Red,0x2f7d63},n)),true,25.5f);
            Piece copse=P(4,8,n=>{for(int j=0;j<4;j++)Lollipop(-3+j*2,D(-2.4f,2),D(5.2f,8.4f),Any(Groves(),n+j));},true,25);
            Piece scaffold=P(4.2f,9,n=>Scaffold(n,7.6f,9.6f),true,26);
            Piece Block(int[] walls,int[] trims,int[] roofs,float low,float high,float lane=33)=>P(7.6f,high,n=>
                Shop(n,D(10.6f,13),D(low,high),10,Any(walls,n*3+n/7),Any(trims,n),roofs[(n/2+n)%roofs.Length]),true,lane,32);
            switch(id)
            {
                case 0: return new[]{yard,field,mill,herd,house,rolls,hoarding,church,P(6.4f,2.4f,n=>Crop(0x4f9a3a,14,8,1.9f,true)),copse,tank,truck};
                case 1: return new[]{P(8,16,n=>Butte(7.6f,15,n),true,40,32),house,herd,church,jack,hoarding,P(6.4f,2.4f,n=>Crop(0xe0b545,15,10,1.1f,false)),tank,mill,rolls,copse,truck};
                case 4: return new[]{lift,P(6.4f,2.4f,n=>Crop(0xf2c443,15,11,1.15f,false)),yard,herd,jack,house,hoarding,field,mill,church,rolls,tank};
                case 5: return new[]{P(8,18,n=>Butte(7.6f,17,n),true,38,32),jack,herd,hoarding,P(3.4f,6,n=>Butte(3.2f,7,n),true,27),mill,house,tank,copse,rolls};
                case 12: return new[]{P(8,18,n=>Butte(7.6f,15,n),true,40,32),herd,P(3.4f,6,n=>Butte(3.2f,7,n),true,27),mill,P(6.4f,2.4f,n=>Crop(0xb7b04a,12,8,.8f,false)),jack,house,herd,hoarding,rolls};
                case 8: return new[]{P(5.4f,4,n=>Biplane(Any(Bright,n),Any(Bright,n+3)),true,29),P(6.8f,5,Containers,true,30),hoarding,P(4.4f,14,Rocket,true,32),truck,P(5.4f,4,n=>Biplane(Any(Bright,n+2),White),true,29)};
                case 7: return new[]{truck,P(6.6f,5,Containers,true,28),hoarding,P(7.6f,14,n=>Shop(n,12,9,10,Any(new[]{0x58427e,0x3f4f86,0x7c3f78},n),Any(new[]{Mint,Pink,Aqua},n),0),true,34),scaffold,copse};
                case 2: return new[]{Block(new[]{0xb5553b,0xd08a55,0x9e4638,0xe0b27a,0x6f8a95},new[]{Cream,0x7a3a2c,0x2f6f73},new[]{0,3,0,1,3},8.6f,15),truck,copse,hoarding,scaffold,P(5,16,n=>{Structure(0xa14d36,0,3,0,8,8,7);Ring(0xb5553b,2,6,0,1.5f,1.5f,12,.75f,12);Ring(Cream,2,17,0,1.25f,1.25f,.6f,1,12);Mural2(n);},true,34)};
                case 3: return new[]{Block(new[]{0x9b4a56,0x4f6fa8,0xc97b4a,0x5c8f7d,0xd9a24f,0x7d4f8f},new[]{Cream,0xf2c3a0,0x2f2f4f},new[]{0,0,3,2},13,21),truck,scaffold,copse,hoarding};
                case 10: return new[]{Block(new[]{0x4a2f7a,0x2f3f86,0x7a2f63},new[]{Aqua,Pink,Gold,Mint},new[]{0,3},16,28),truck,hoarding,scaffold};
                case 14: return new[]{Block(new[]{0xa84f3d,0xc77f4a,0x7f5a6b,0xd6a86a},new[]{Cream,0x37455f},new[]{0,3,0},11,19),truck,copse,scaffold,hoarding};
                case 11: return new[]{Block(new[]{0xa84f3d,0xd98d52,0x7f5a6b,0xe3b98a,0x4f7f86},new[]{Cream,0x37455f},new[]{0,3,0,1},9.5f,17),truck,copse,hoarding,scaffold,P(6.6f,5,Containers,true,30)};
                case 6: return new[]{copse,truck,P(3.3f,4,Fountain,true,25),Block(new[]{0xb5553b,0xd8a05e,0x7f8f9f,0xe6c794},new[]{Cream,0x2f6f73},new[]{0,1,3},9,15),hoarding};
                case 9: return new[]{copse,truck,P(3.3f,4,Fountain,true,25),bus,hoarding,Block(new[]{0x9fb4c4,0xd9c3a0,0xb5715a},new[]{White,0x37455f},new[]{0,2},14,22)};
                case 13: return new[]{Block(new[]{0xb5553b,0x5c7f9f,0xd8a05e,0x7d4f8f,0x4f8f86},new[]{Cream,Gold},new[]{0,3,1},8.6f,14),P(5,20,Headframe,true,38,30),truck,copse,P(3.4f,6,n=>SaltHeap(n),false,27),hoarding,P(13,24,Elevator,true,56,20)};
                case 15: return new[]{bus,Block(new[]{0xb0583f,0xd9c4a0,0x8c4a3c,0xf0e2cc,0x7f8fa3},new[]{White,Cream},new[]{2,1,2,3},11,17),copse,P(3.3f,4,Fountain,true,25),truck,Block(new[]{0xf0e2cc,0xb0583f,0xc98a5c},new[]{White,0x2f4a4f},new[]{1,2},9,14)};
                case 16: return new[]{Block(new[]{0xf2cf73,0x8fc7c4,0xf0b0a0,0x9cb8dd,0xf6e7c8},new[]{White,White,Cream},new[]{4,2,4,2},11,16),P(5.8f,6,n=>Tram(Red,Cream),true,26.5f),copse,P(3.3f,4,Fountain,true,25),truck};
                case 17: return new[]{Block(new[]{0xf3d58c,0xeba889,0xd9e0b0,0xf6e6cb,0xc9d3df},new[]{White,Cream},new[]{1,1,3,1},9.5f,15),P(5.8f,6,n=>Tram(Red,Cream),true,26.5f),copse,P(3.3f,4,Fountain,true,25),truck};
                case 18: return new[]{Block(new[]{0x2f4f8f,0x5a2f86,0x1f6f7f},new[]{Aqua,Pink,Gold},new[]{0,5,0},14,26),P(5,8,n=>{for(int j=0;j<4;j++)Cherry(-3+j*2,D(-2,2),D(5,7));},true,26),truck,hoarding,P(3.3f,4,Fountain,true,25)};
                default: return new[]{Block(new[]{0x3a4a86,0x74406b,0x2f5f6f,0x8a5a4a},new[]{Gold,Pink,Aqua,Cream},new[]{5,0,5,0},8.6f,16),P(4.4f,9,n=>{for(int j=0;j<4;j++)Cherry(-3+j*2,D(-2,2),D(5.2f,7.6f));},true,25.6f),P(4.6f,7,n=>{Torii(1);foreach(int s in Both)At(s*3.9f,1.5f,0,StoneLantern);},true,27),truck,hoarding};
            }
        }
        int[] Groves()=>id==6||id==11?new[]{0xf0a32c,0xd96b2b,0xe8c24a,0x7aa03c}:id==9||id==14||id==17?new[]{0x6fae3f,0xe0a03a,0x4f9a4a}:
            id==5||id==1?new[]{0x97a03c,0x6f8f3a,0xc9a83c}:AfterDark?new[]{0x2f8a78,0x3f7f9f,0x4fa07f}:new[]{0x5fae3f,0x3f8f4a,0x8fc24a};

        void Mural2(int n)=>At(0,3.56f,0,()=>Mural(7.4f,6,n),.4f);
        void Headframe(int n)
        {
            // Winding tower of the salt mine, 650 feet under Hutchinson.
            foreach(int s in Both)
            {
                Beam(0x8fa9bd,V(s*1.6f,-1,1.6f),V(s*1.2f,17,1.2f),.4f);Beam(0x8fa9bd,V(s*1.6f,-1,-1.6f),V(s*1.2f,17,-1.2f),.4f);
                Beam(0x8fa9bd,V(s*1.2f,16,-1),V(s*2,-1,-6.5f),.4f);
                for(int j=0;j<4;j++)Beam(0x8fa9bd,V(-s*1.55f,j*4,1.55f),V(s*1.4f,j*4+4,1.4f),.2f);
            }
            Box(0x37506b,0,17.2f,0,4.4f,.5f,4.4f);Box(0xd8c39a,0,1.8f,1,7,4.6f,5);Box(Coral,0,4.3f,1,7.5f,.5f,5.5f);
            Solid(0,8,0,4,18,4);Solid(0,1.8f,1,7,4.6f,5);
            var q=bearing;
            foreach(int s in Both)Moving("Winding wheel",V(s*.9f,18.8f,0),()=>
            {
                for(int j=0;j<12;j++){float a=j*Tau/12,b=(j+1)*Tau/12;Beam(Coral,V(0,Mathf.Sin(a),Mathf.Cos(a))*1.5f,V(0,Mathf.Sin(b),Mathf.Cos(b))*1.5f,.2f);if(j%2==0)Beam(White,Vector3.zero,V(0,Mathf.Sin(a),Mathf.Cos(a))*1.5f,.12f);}
            },(tr,t)=>tr.localRotation=q*Quaternion.Euler(t*70,0,0));
        }
        void SaltHeap(int n)
        {
            Ring(0xf4f2ff,0,-.4f,0,3.2f,2.6f,3.6f,.06f,13);Ring(0xdcd9f4,-2,-.4f,.9f,1.7f,1.5f,1.9f,.06f,11);
            Fan(2.7f,1.4f,n);
        }

        // ---- Rooftops of the exported streets ----------------------------------
        struct Loft { public Vector3 Roof; public Quaternion Front; public float W,D,Height; public int Seed; }
        // Find every substantial block near the road, turn towards the street
        // and give it a crown and something hanging from its front.
        void Rooftops()
        {
            if(Prairie)return;
            var b=sim.Track.Scenery?.boxes;
            if(b==null)return;
            var path=sim.Track.Path;
            var lofts=new List<Loft>();
            for(int i=0;i<b.Length;i+=8)
            {
                float w=b[i+2],d=b[i+3],height=b[i+6]-b[i+5];
                if(w<4.5f||d<4.5f||w>(id==19?15:13)||d>(id==8?20:id==19?15:13)||height<6.5f||(int)b[i+7]!=1)continue;
                float best=float.MaxValue;int near=0;
                for(int j=0;j<path.Length;j+=2)
                {
                    float x=path[j].X-b[i],z=path[j].Z-b[i+1],r=x*x+z*z;
                    if(r<best){best=r;near=j;}
                }
                if(best>60*60||best<18*18)continue;
                var yaw=Quaternion.Euler(0,b[i+4]*Mathf.Rad2Deg,0);
                var to=V(path[near].X-b[i],0,path[near].Z-b[i+1]).normalized;
                var ahead=yaw*Vector3.forward;var across=yaw*Vector3.right;
                float u=Vector3.Dot(to,ahead),v=Vector3.Dot(to,across);
                bool turned=Mathf.Abs(v)>Mathf.Abs(u);
                lofts.Add(new Loft{Roof=V(b[i],b[i+6],b[i+1]),Height=height,Seed=i/8*5+id,
                    Front=Quaternion.LookRotation(turned?across*Mathf.Sign(v):ahead*Mathf.Sign(u)),
                    W=turned?d:w,D=turned?w:d});
            }
            // Bake neighbours together to keep each draw worth culling.
            lofts.Sort((p,q)=>{var a=Cell(p.Roof.x*.2f,p.Roof.z*.2f);var c=Cell(q.Roof.x*.2f,q.Roof.z*.2f);
                return a.x!=c.x?a.x.CompareTo(c.x):a.y!=c.y?a.y.CompareTo(c.y):p.Seed.CompareTo(q.Seed);});
            for(int i=0;i<lofts.Count;i++)
            {
                var loft=lofts[i];
                dice=new System.Random(loft.Seed*17+3);
                origin=loft.Roof;bearing=loft.Front;
                if(!lightCourse||i%2==0)Crown(loft);
                if(i+1==lofts.Count||Cell(loft.Roof.x*.2f,loft.Roof.z*.2f)!=Cell(lofts[i+1].Roof.x*.2f,lofts[i+1].Roof.z*.2f))
                    {Settle();BakeDressing("Rooftops");}
            }
        }
        void Crown(Loft loft)
        {
            int n=loft.Seed;float w=loft.W,d=loft.D,h=loft.Height;
            // Another block can sit on this one. Leave its base alone.
            bool open=id!=7&&id!=8&&!sim.SolidAt(loft.Roof.x,loft.Roof.y+.6f,loft.Roof.z,1);
            Gables(loft);
            if(id==7)Graffiti(loft);
            if(id==8||id==7)return;
            if(Tower(loft)&&id!=10)Frontage(loft);
            if(id==19)LateShift(loft);
            if(open)
            {
                if(id==15||id==17){if(n%3==0)RoofKit(n%2==0?5:4,w*.7f,d*.7f,.3f);}
                else if(id==16){if(n%3==0)RoofKit(4,w*.7f,d*.7f,.3f);}
                else if(id==19||id==18){if(n%3==0)NeonRoof(n,w,d);else RoofKit(n%2==0?2:3,w*.8f,d*.7f,.2f);}
                else if(id==10){if(n%2==0)NeonRoof(n,w,d);else RoofKit(n%3==0?0:3,w*.8f,d*.7f,.2f);}
                else RoofKit(n,w*.8f,d*.72f,.2f);
            }
            if(id==10)return;
            float f=d+.12f;
            // A blade sign at one end, clear of anything on the pavement.
            int edge=n%2==0?1:-1;
            if(h>7&&n%3!=1)
            {
                float y=-h+Mathf.Min(6.2f,h*.62f);int c=Any(Bright,n/2);
                Box(Tar,edge*w*.86f,y+.95f,f+.7f,.1f,.1f,1.5f);
                Box(AfterDark?Ink:White,edge*w*.86f,y,f+.85f,.22f,1.8f,1.25f);Box(c,edge*w*.86f,y,f+.85f,.26f,1.5f,.98f);
                foreach(int s in Both)Oval(n%4<2?Gold:White,edge*w*.86f+s*.14f,y+.1f,f+.85f,.05f,.36f,.36f,9,6);
            }
            bool tenement=id==3||id==14||id==11||id==2;
            if(tenement&&h>11&&n%3==0)
            {
                // Washing strung between two windows.
                float y=-h*.42f;
                foreach(int s in Both)Beam(Tar,V(s*w*.62f,y,f),V(s*w*.62f,y,f+1.1f),.09f);
                Laundry(V(-w*.62f,y,f+1),V(w*.62f,y,f+1),n);
            }
            else if(id==18||id==19)
            {
                // Stacked shop signs up the front of the block.
                int tiers=Mathf.Clamp(Mathf.FloorToInt((h-6)/3),1,5);
                for(int j=0;j<tiers;j++)
                {
                    int c=Any(new[]{Pink,Aqua,Gold,Mint,Red,White},n+j);float y=-h+5.6f+j*2.7f;
                    Box(Ink,-edge*w*.78f,y,f+.62f,.32f,2.4f,1.3f);Box(c,-edge*w*.78f,y,f+.62f,.36f,2.1f,1);
                    Box(Ink,-edge*w*.78f,y+.35f,f+.62f,.4f,.24f,.7f);Box(Ink,-edge*w*.78f,y-.35f,f+.62f,.4f,.24f,.7f);
                }
                Swaying(-h+4.4f,-h+2.6f,80,()=>{for(int j=-2;j<=2;j++){Oval(j%2==0?Red:Gold,j*w*.3f,-h+3.7f,f+.8f,.36f,.42f,.36f,8,5);Box(Ink,j*w*.3f,-h+4.2f,f+.8f,.05f,.5f,.05f);}});
            }
            else if(n%3==2)
            {
                // Long banners between the bays.
                for(int j=-1;j<=1;j+=2)
                {
                    float x=j*w*.5f,y=-Mathf.Min(h*.3f,2.4f);int c=Any(Bright,n/3+j+1);
                    Box(Gold,x,y,f+.28f,1.5f,.12f,.12f);
                    Swaying(y,y-4,90,()=>{Box(c,x,y-1.7f,f+.28f,1.3f,3.3f,.05f);Oval(White,x,y-1.4f,f+.33f,.38f,.38f,.03f,10,6);Box(White,x,y-3,f+.32f,1.3f,.26f,.04f);});
                }
            }
        }
        static bool Tower(Loft loft)=>loft.W==8.5f&&loft.D>10||loft.D==8.5f&&loft.W>10;
        // Side walls face the traffic wherever the terrace has a gap.
        void Gables(Loft loft)
        {
            int n=loft.Seed;
            if(id==10||id>=15&&id<=17)return;
            float ground=-loft.Height;
            foreach(int s in Both)
            {
                var side=loft.Front*V(s,0,0);
                var gap=loft.Roof+side*(loft.W+2.6f)+loft.Front*V(0,0,loft.D*.55f);
                float street=sim.Track.Ground(gap.x,gap.z);
                if(sim.SolidAt(gap.x,street+1,gap.z,1.2f)||sim.SolidAt(gap.x,street+5,gap.z,1.2f))continue;
                origin=loft.Roof+side*(loft.W+.16f);
                bearing=loft.Front*Quaternion.Euler(0,s*90,0);
                float low=Mathf.Max(ground,street-loft.Roof.y)+1.1f,h=Mathf.Min(-low-1,id==8?13:9.5f);
                if(h<3.2f)continue;
                float w=Mathf.Min(loft.D*1.72f,h*2.1f);
                // Keep the picture near the pavement end of the wall.
                float shift=(loft.D-w*.5f-.5f)*s*-1;
                origin+=bearing*V(shift,low,0);
                int pick=n/5+s;
                if(id!=7&&id!=8&&loft.Height>9&&(pick%3+3)%3==0&&!lightCourse)Windows(pick,w,h,-low-1);
                else Mural(w,h,id==7&&pick%2==0?3+pick*8:pick);
                if(id==7||id==18||id==19)
                {
                    int c=Any(new[]{Mint,Pink,Aqua,Gold},pick);
                    Box(c,0,h+.4f,.12f,w+.6f,.18f,.2f);Box(c,0,-.4f,.12f,w+.6f,.18f,.2f);foreach(int k in Both)Box(c,k*(w*.5f+.3f),h*.5f,.12f,.18f,h+.9f,.2f);
                }
            }
            origin=loft.Roof;bearing=loft.Front;
        }
        // The shuttered mall fronts, after the paint party moved in.
        void Graffiti(Loft loft)
        {
            int n=loft.Seed;float f=loft.D+.14f;
            int c=Any(new[]{Mint,Pink,Aqua,Gold},n);
            var p=loft.Roof+loft.Front*V(0,0,loft.D+1);
            float y=sim.Track.Ground(p.x,p.z)-loft.Roof.y,h=-y;
            Box(c,0,-.5f,f,loft.W*1.94f,.2f,.2f);Box(c,0,-.95f,f,loft.W*1.94f,.09f,.2f);
            if(h<5)return;
            foreach(int s in Both)
            {
                Splat(Any(Bright,n/5+s*2),s*loft.W*.8f,y+h*.62f,f,h*.15f,n+s);
                Splat(Any(Bright,n/5+s*3+4),s*loft.W*.66f,y+h*.3f,f+.03f,h*.1f,n+s+3);
            }
            if(n%2==0)for(int j=0;j<3;j++)foreach(int s in Both)Box(Any(new[]{Pink,Gold,Mint},j),s*.55f+(j-1)*2.4f,-1.9f,f,1.3f,.2f,.14f,s*-40);
        }
        void Windows(int n,float w,float h,float full)
        {
            int cols=Mathf.Max(2,Mathf.FloorToInt(w/3.2f)),floors=Mathf.Max(1,Mathf.FloorToInt(full/3.3f));
            for(int f=0;f<floors;f++)for(int j=0;j<cols;j++)
            {
                float x=(j-(cols-1)*.5f)*w/cols,y=1.2f+f*full/floors;
                bool on=(n*5+f*3+j*7)%3!=0;
                Box(Cream,x,y,0,1.5f,2,.16f);Box(AfterDark?on?0xffdf96:0x34406e:on?0x7fc0dc:0x3f6d8c,x,y,.06f,1.2f,1.7f,.12f);
                Box(Cream,x,y,.1f,.09f,1.7f,.1f);Box(Cream,x,y-1.05f,.14f,1.7f,.16f,.36f);
                if((n+f+j)%2==0)for(int k=-1;k<=1;k++)Oval(k==0?Any(Blooms,n+j+f):0x4f9a43,x+k*.42f,y-.8f,.26f,.28f,.22f,.2f,6,4);
            }
        }
        // Lit offices in loose runs between the ribbon lights.
        void LateShift(Loft loft)
        {
            int n=loft.Seed;float f=loft.D+.24f;
            int[] glow={0xffd98a,0xffebbd,0x8fdcff,0xffb0d0};
            int cols=Mathf.FloorToInt(loft.W*1.7f/2.1f);
            for(float y=-1.9f;y>7.4f-loft.Height;y-=3.05f)
            {
                int c=Any(glow,dice.Next(40)),run=0;
                for(int j=0;j<cols;j++)
                {
                    if(run==0)run=dice.Next(-3,4);
                    if(run<0){run++;continue;}
                    run--;
                    float x=(j-(cols-1)*.5f)*2.1f;
                    if(lightCourse)continue;
                    Quad(c,V2(x-.85f,y-.62f,f),V2(x+.85f,y-.62f,f),V2(x+.85f,y+.62f,f),V2(x-.85f,y+.62f,f));
                    if(j%3==0)Quad(Shade(c,.55f),V2(x-.5f,y-.62f,f+.03f),V2(x+.1f,y-.62f,f+.03f),V2(x+.1f,y+.1f,f+.03f),V2(x-.5f,y+.1f,f+.03f));
                }
            }
        }
        // Shops along the foot of an office tower.
        void Frontage(Loft loft)
        {
            float f=loft.D+.1f;var p=loft.Roof+loft.Front*V(0,0,loft.D+1);
            float y=sim.Track.Ground(p.x,p.z)-loft.Roof.y;int n=loft.Seed;
            int bays=Mathf.FloorToInt(loft.W*2/5.5f);
            for(int j=0;j<bays;j++)
            {
                float x=(j-(bays-1)*.5f)*5.5f;int c=Any(Bright,n/5+j*2);
                Box(Paper,x,y+2.2f,f,5.3f,4.6f,.2f);Box(Shade(c,.75f),x,y+.4f,f+.06f,5.3f,1,.22f);
                foreach(int s in Both){Box(0x9fe0f0,x+s*1.5f,y+1.9f,f+.12f,1.8f,1.9f,.1f);for(int k=0;k<2;k++)Box(Any(Bright,n+k+s),x+s*1.5f-.4f+k*.8f,y+1.25f,f+.2f,.42f,.6f,.06f);}
                Box(c,x,y+1.5f,f+.14f,1,2.4f,.12f);
                for(int k=0;k<(lightCourse?3:6);k++){float w=5.2f/(lightCourse?3:6);Box(k%2==0?c:White,x-2.6f+(k+.5f)*w,y+3.35f,f+.75f,w,.09f,1.5f,0,19);}
                Box(c,x,y+4.2f,f+.14f,4.8f,.8f,.2f);for(int k=-1;k<=1;k++)Disc(k==0?Gold:White,x+k*1.2f,y+4.2f,f+.27f,k==0?.3f:.18f,k==0?.3f:.18f,10);
            }
        }
        void NeonRoof(int n,float w,float d)
        {
            int c=Any(new[]{Pink,Aqua,Gold,Mint},n);
            Box(Ink,0,.7f,d*.6f,w*1.5f,1.6f,.5f);Box(c,0,1.55f,d*.6f,w*1.5f,.16f,.62f);Box(c,0,0,d*.6f,w*1.5f,.16f,.62f);
            float y=4.3f,r=2.3f,z=d*.6f;
            Beam(Tar,V(-1.2f,1.4f,z-.6f),V(-1.2f,y+1,z-.3f),.2f);Beam(Tar,V(1.2f,1.4f,z-.6f),V(1.2f,y+1,z-.3f),.2f);
            switch(n/3%4)
            {
                case 0: // cat
                    Oval(Ink,0,y,z,r,r*.86f,.4f,16,8);for(int j=0;j<14;j++){float a=j*Tau/14,b=(j+1)*Tau/14;Beam(c,V(Mathf.Cos(a)*r,y+Mathf.Sin(a)*r*.86f,z),V(Mathf.Cos(b)*r,y+Mathf.Sin(b)*r*.86f,z),.18f);}
                    foreach(int s in Both){Beam(c,V(s*r*.9f,y+r*.3f,z),V(s*r*.85f,y+r*1.25f,z),.18f);Beam(c,V(s*r*.85f,y+r*1.25f,z),V(s*r*.35f,y+r*.8f,z),.18f);Oval(White,s*.8f,y+.25f,z+.4f,.24f,.36f,.1f);
                        Beam(White,V(s*.9f,y-.5f,z+.42f),V(s*1.9f,y-.3f,z+.36f),.08f);}
                    Oval(Pink,0,y-.35f,z+.42f,.2f,.14f,.1f);break;
                case 1: // fish
                    Oval(c,-.4f,y,z,r,r*.55f,.34f,16,8);Quad(c,V2(r*.7f-.4f,y,z),V2(r*1.5f,y+1.3f,z),V2(r*1.5f,y+1.3f,z),V2(r*1.5f,y-1.3f,z));
                    Oval(White,-1.6f,y+.25f,z+.3f,.3f,.3f,.12f);Oval(Ink,-1.65f,y+.25f,z+.4f,.13f,.13f,.08f);for(int j=0;j<3;j++)Box(White,-.6f+j*.7f,y,z+.34f,.12f,1.5f-.2f*j,.06f,18);break;
                case 2: // star
                    for(int j=0;j<5;j++){float a=Mathf.PI*.5f+j*Tau*.3f,b=a+Tau*.3f;Beam(j%2==0?c:White,V(Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,z),V(Mathf.Cos(b)*r,y+Mathf.Sin(b)*r,z),.28f);}break;
                default: // noodle bowl
                    for(int j=0;j<4;j++)Box(j%2==0?c:White,0,y-1.2f+j*.42f,z,2.2f+j*.75f,.44f,1.2f);for(int j=0;j<3;j++)Beam(White,V(-.9f+j*.9f,y+.7f,z),V(-.6f+j*.9f,y+2.1f,z),.14f);Beam(Gold,V(.6f,y+.5f,z+.4f),V(2.4f,y+2.4f,z+.2f),.16f);break;
            }
        }

        // Loose growth between the set pieces. Purely decorative.
        void Lawn(float start,float step,int side,int slot)
        {
            dice=new System.Random(id*991+slot);
            int blade=id==5?0xb5872f:id==1?0xb39a35:id==4?0xa8a63a:id==12?0x8ea63c:id==16||id==18?0x4f8f62:0x62a83c;
            for(int j=0;j<26;j++)
            {
                var road=sim.Sample(start+D(0,step),side*D(18.5f,58));
                var p=V(road.X,sim.Track.Ground(road.X,road.Z),road.Z);
                int kind=dice.Next(10);float size=D(.7f,1.3f);
                if(Touches(reserved,p,.6f)||Touches(pads,p,.6f)||Touches(dressed,p,.7f)||Touches(water,p,1)||!sim.DryLand(p.x,p.z)||sim.SolidAt(p.x,p.y,p.z,1.1f))continue;
                origin=p;bearing=Quaternion.LookRotation(V(-side*road.DZ,0,side*road.DX));
                if(kind<5)Swaying(0,size,140,()=>
                {
                    for(int k=0;k<7;k++)
                    {
                        float a=k*2.4f,x=Mathf.Cos(a)*.42f*size,z=Mathf.Sin(a)*.3f*size;
                        Quad(k%2==0?blade:Shade(blade,1.2f),V2(x-.09f,-.1f,z),V2(x+.09f,-.1f,z),V2(x*1.9f,size*(.7f+.3f*(k%3)*.5f),z*1.7f),V2(x*1.9f,size*(.7f+.3f*(k%3)*.5f),z*1.7f));
                    }
                });
                else if(kind<8)
                {
                    int c=Any(Blooms,slot/100+j/6);
                    Swaying(0,.6f,120,()=>
                    {
                        for(int k=0;k<8;k++)
                        {
                            float a=k*2.4f,r=.24f+.16f*k,x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r*.8f,h=.34f+.14f*(k%3);
                            Quad(0x4c8f39,V2(x-.03f,-.1f,z),V2(x+.03f,-.1f,z),V2(x+.03f,h,z),V2(x-.03f,h,z));
                            // Tilted open cups catch the key light on both sides.
                            Quad(k%4==3?Cream:c,V2(x-.17f,h,z+.13f),V2(x+.17f,h,z+.13f),V2(x+.17f,h+.17f,z-.11f),V2(x-.17f,h+.17f,z-.11f));
                        }
                    });
                }
                else if(kind==8)Swaying(0,1,70,()=>{Oval(Shade(blade,.85f),0,.3f,0,.75f*size,.55f*size,.65f*size,7,5);Oval(Shade(blade,1.08f),.5f*size,.24f,.1f,.45f*size,.4f*size,.42f*size,6,4);});
                else {int c=Prairie&&id!=0&&id!=4?0xb85a3a:0x9a9ba6;Ring(c,0,-.2f,0,.5f*size,.4f*size,.5f*size,.7f,6);Ring(Shade(c,1.15f),.6f*size,-.2f,.2f,.28f*size,.25f*size,.34f*size,.7f,6);}
            }
        }

        // ---- Water and sky -------------------------------------------------------
        // Pleasure boats under the bridges, spread over the exported river.
        void Regatta()
        {
            if(id<14||id>17)return;
            var w=sim.Track.Water;
            if(w==null)return;
            var berths=new List<Vector3>();
            foreach(var p in sim.Track.Path)
            {
                if(berths.Count>=(lightCourse?5:16))break;
                foreach(int side in Both)foreach(float reach in new[]{52f,86f})
                {
                    dice=new System.Random((int)(p.X*3)+(int)(p.Z*7)+side);
                    var road=V(p.X,0,p.Z);
                    int next=Array.IndexOf(sim.Track.Path,p)+1;
                    if(next>=sim.Track.Path.Length)continue;
                    var q=sim.Track.Path[next];
                    var along=V(q.X-p.X,0,q.Z-p.Z).normalized;
                    var spot=road+V(along.z,0,-along.x)*side*reach;
                    if(sim.DryLand(spot.x,spot.z)||berths.Exists(b=>(b-spot).sqrMagnitude<44*44))continue;
                    bool clear=true;
                    foreach(var r in sim.Track.Path)if((r.X-spot.x)*(r.X-spot.x)+(r.Z-spot.z)*(r.Z-spot.z)<30*30){clear=false;break;}
                    // The hull and its drift both stay between the banks.
                    for(int j=-18;j<=18&&clear;j+=6)if(sim.DryLand(spot.x+j,spot.z))clear=false;
                    if(!clear)continue;
                    berths.Add(spot);
                    origin=V(spot.x,sim.Track.Ground(spot.x,spot.z),spot.z);bearing=Quaternion.identity;
                    if(berths.Count%3==0)Launch(berths.Count);else Sailboat(berths.Count);
                }
            }
        }
        void Launch(int n)
        {
            var anchor=origin;float phase=n*2.1f;int c=Any(Bright,n);
            Moving("Tour boat",Vector3.zero,()=>
            {
                Oval(Navy,0,.1f,0,8,1.1f,2.2f,14,6);Box(c,0,.85f,0,13,.5f,3.9f);Box(White,-.5f,1.9f,0,9,1.7f,3.3f);Box(0x8fd0ef,-.5f,2,0,8.6f,.9f,3.36f);
                Box(c,-.5f,2.9f,0,9.6f,.2f,3.7f);for(int j=0;j<4;j++){Fan2(-3.6f+j*2,3.4f,j%2==0?.7f:-.7f);}
                Beam(Tar,V(6,1,0),V(6,3.6f,0),.1f);Quad(Red,V(6,3.6f,0),V(6,2.8f,0),V(4.6f,3.1f,.2f),V(4.6f,3.1f,.2f));
            },(tr,t)=>
            {
                var p=anchor+V(Mathf.Sin(t*.11f+phase)*9,0,0);p.y=sim.Track.Ground(p.x,p.z)+.09f*Mathf.Sin(t*1.5f+phase);
                tr.localPosition=p;tr.localRotation=Quaternion.Euler(1.5f*Mathf.Sin(t*.9f+phase),0,1.2f*Mathf.Cos(t*.8f+phase));
            });
        }
        void Afloat(float d,int side,int i)
        {
            if(Bank(d)!=side||id==9&&d>330&&d<600)return;
            if(id==6&&d>1230&&d<1530)return;
            var road=sim.Sample(d,side*(i%2==0?58:88));
            origin=V(road.X,sim.Track.Ground(road.X,road.Z),road.Z);
            if(Touches(reserved,origin,16)||!Touches(water,origin,1))return;
            bearing=Quaternion.LookRotation(V(-side*road.DZ,0,side*road.DX));
            dice=new System.Random(id*77+i);
            if(id==9&&i%5==2&&Frame(d,side,128,16,true)){Ferry(0xff8a24);return;}
            if(i%2==0)Sailboat(i);
            if(Frame(d+20,side,34,5,true))Buoys(i);
        }

        void Airborne()
        {
            bool night=id==3||id==7||id==10||id==13||id==18||id==19;
            int count=Mathf.Max(3,Mathf.RoundToInt(sim.Length/(lightCourse?900:430)));
            for(int i=0;i<count;i++)
            {
                float d=(i+.35f)*sim.Length/count;int side=i%2==0?1:-1;
                dice=new System.Random(id*313+i);
                var p=sim.Sample(d,side*D(62,104));
                origin=V(p.X,sim.Sample(d).Y,p.Z);
                bearing=Quaternion.LookRotation(V(-side*p.DZ,0,side*p.DX));
                if(night){if(i%2==0)SkyLantern(i);else Flock(i);continue;}
                if(i%3==1)Flock(i);
                else if(id==9||id==14||id==11||id==10||id==2||id==8)Airship(i);
                else Balloon(i,D(30,52));
            }
            // Birds working each open stretch, low enough to cross the windscreen.
            if(night||lightCourse)return;
            for(int i=0;i<count;i++)
            {
                var p=sim.Sample((i+.8f)*sim.Length/count);
                origin=V(p.X,p.Y,p.Z);bearing=Quaternion.identity;dice=new System.Random(id*41+i);
                Flock(i+3);
            }
        }
        void Balloon(int n,float height)
        {
            var home=origin;var q=bearing;float phase=n*2.3f;int a=Any(Bright,n*3+id),b=Any(Bright,n*3+id+4);
            Moving("Hot air balloon",V(0,height,0),()=>
            {
                const int gores=16,bands=9;const float r=8.5f;
                for(int j=0;j<gores;j++)for(int k=0;k<bands;k++)
                {
                    Vector3 Skin(int g,int m)
                    {
                        float v=m/(float)bands,t=Mathf.Lerp(-.36f,.5f,v)*Mathf.PI,w=Mathf.Cos(t)*(v<.42f?.72f+v*.667f:1);
                        return V(Mathf.Cos(g*Tau/gores)*w,Mathf.Sin(t)*1.16f,Mathf.Sin(g*Tau/gores)*w)*r;
                    }
                    int c=k==4?White:k==5?b:j%4<2?a:j%4==2?White:b;
                    Quad(k<3?Shade(c,.86f):c,Skin(j,k),Skin(j,k+1),Skin(j+1,k+1),Skin(j+1,k));
                }
                foreach(int s in Both)foreach(int t in Both)Beam(Tar,V(s*2.6f,-9,t*2.6f),V(s*.9f,-12.4f,t*.9f),.12f);
                Box(0xb57a43,0,-13.2f,0,2.2f,1.7f,2.2f);Box(0x7c4b2a,0,-12.4f,0,2.4f,.26f,2.4f);
                Fan2(-.5f,-12.1f,.3f);Fan2(.6f,-12.2f,-.1f);
            },(tr,t)=>{tr.localPosition=home+V(7*Mathf.Sin(t*.07f+phase),height+2.2f*Mathf.Sin(t*.31f+phase),7*Mathf.Cos(t*.06f+phase));tr.localRotation=q*Quaternion.Euler(1.6f*Mathf.Sin(t*.3f+phase),t*2.4f,0);},false);
        }
        void Airship(int n)
        {
            var home=origin;var q=bearing;float phase=n*1.4f,h=D(46,64);int a=Any(new[]{Red,Sky,Gold,Plum},n),b=Any(new[]{Gold,White,Red,Lime},n);
            Moving("Airship",V(0,h,0),()=>
            {
                // Envelope panels, evenly lit so the belly does not go dark.
                const int gores=12,bands=12;
                Vector3 Skin(int g,int m){float t=m*Mathf.PI/bands,u=g*Tau/gores;return V(-13.5f*Mathf.Cos(t),4.2f*Mathf.Sin(t)*Mathf.Sin(u),4.2f*Mathf.Sin(t)*Mathf.Cos(u));}
                for(int g=0;g<gores;g++)for(int m=0;m<bands;m++)
                    Quad(m==0||m==bands-1?b:m==7||m==8?a:g%6==0||g%6==5?a:White,Skin(g,m),Skin(g,m+1),Skin(g+1,m+1),Skin(g+1,m));
                foreach(int s in Both){Box(a,-11.6f,s*3,0,4,3.6f,.3f,s*-16);Box(a,-11.6f,0,s*3,4,.3f,3.6f,0,0,s*16);}
                Box(0x33466b,1.5f,-4.5f,0,5,1.5f,2);Box(0x9fe0f5,1.6f,-4.3f,0,4.6f,.6f,2.06f);
                foreach(int s in Both)Oval(Gold,-.6f,-3.8f,s*2.1f,.8f,.5f,.5f,8,5);
            },(tr,t)=>{float x=Mathf.Repeat((t*3.2f+phase*60),260)-130;tr.localPosition=home+q*V(x,0,0)+Vector3.up*(h+1.2f*Mathf.Sin(t*.3f));tr.localRotation=q*Quaternion.Euler(0,0,1.5f*Mathf.Sin(t*.3f));},false);
        }
        void SkyLantern(int n)
        {
            var home=origin;float phase=n*1.9f;
            Moving("Paper lanterns",V(0,24,0),()=>
            {
                for(int j=0;j<9;j++)
                {
                    var p=Radial(j*2.4f)*(3+j*2.6f);float y=(j*7%9)*3.2f;int c=j%3==0?0xffc35a:j%3==1?0xff8f5a:0xffe39a;
                    Ring(c,p.x,y,p.z,.85f,.85f,2.1f,.82f,8);Ring(0xfff3c4,p.x,y-.12f,p.z,.7f,.7f,.2f,1,8);
                }
            },(tr,t)=>{tr.localPosition=home+V(5*Mathf.Sin(t*.09f+phase),24+4*Mathf.Sin(t*.12f+phase),5*Mathf.Cos(t*.08f+phase));tr.localRotation=Quaternion.Euler(0,t*1.6f,0);},false);
        }
        void Flock(int n)
        {
            var home=origin;float phase=n*1.3f,span=D(26,44),h=D(17,30),way=n%2==0?1:-1;
            int c=id==6||id==9||id==11||id==14||id>=15?White:AfterDark?0x8f86c9:0x3b3550;
            Moving("Birds",V(0,h,0),()=>
            {
                for(int j=0;j<7;j++)
                {
                    float x=span+((j+1)/2)*(j%2==0?1.5f:-1.5f),z=-((j+1)/2)*1.7f*way,y=.5f*Mathf.Sin(j*2.2f),lift=.28f+.2f*(j%3);
                    Oval(c,x,y,z,.14f,.13f,.46f,6,4);
                    foreach(int s in Both)
                    {
                        var elbow=V(x+s*.65f,y+lift,z+.06f);
                        Quad(c,V(x,y+.04f,z+.22f),elbow+V(0,0,.12f),elbow-V(0,0,.24f),V(x,y+.04f,z-.2f));
                        Quad(Shade(c,.8f),elbow+V(0,0,.12f),V(x+s*1.3f,y+lift*.6f,z-.22f),V(x+s*1.3f,y+lift*.6f,z-.3f),elbow-V(0,0,.24f));
                    }
                }
            },(tr,t)=>{tr.localPosition=home+Vector3.up*(h+1.5f*Mathf.Sin(t*.7f+phase));tr.localRotation=Quaternion.Euler(0,-way*(t*11+phase*57),3*Mathf.Sin(t*2.3f+phase));},false);
        }
    }
}
