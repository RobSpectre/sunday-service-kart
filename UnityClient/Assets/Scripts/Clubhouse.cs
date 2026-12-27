using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    // Changes stay local to the device. All three activities are optional.
    public sealed partial class ServiceKart
    {
        const int TabBuild=0, TabBuddies=1, TabBook=2, ClubDone=3;
        const int FirstPiece=4, MixButton=10, ResetButton=11, BlockSwitch=12;
        const int BuddyDriver=13, FirstBuddy=14, NoBuddy=18, FirstCourse=20;
        static readonly string[] ClubTabs={"Build a race", "Buddies", "Star book"};
        static readonly string[] PetNames={"Pip","Twinkle","Sprout","Zip"};
        static readonly string[] BlockNames={"Sky ramp","Paint pop","Turbo gates"};
        static readonly int[] BlockColors={0x30dbb9,0xff6aa1,0xa889ff};
        static readonly string[] BlockTips={
            "Drive up the ramp and fly through the star.",
            "Hop out and use a paint blaster on foot.",
            "Pick either gate for a burst of speed."
        };
        int clubTab, buddyDriver, piece;
        void OpenClub()
        {
            buddyDriver=picks[0];
            clubTab=TabBuild;piece=0;
            Go(Page.Clubhouse);
        }
        void MixBlocks()
        {
            string old=BuildCode;
            SimRace.DefaultPartyLayout.CopyTo(blocks,0);
            for(int i=blocks.Length-1;i>0;i--)
            {
                int j=UnityEngine.Random.Range(0,i+1);
                int a=blocks[i];blocks[i]=blocks[j];blocks[j]=a;
            }
            if(old!=BuildCode)return;
            // Rotating a balanced mix always changes it.
            int first=blocks[0];
            Array.Copy(blocks,1,blocks,0,blocks.Length-1);
            blocks[blocks.Length-1]=first;
        }

        void MoveInClub(int x,int y)
        {
            if(focus<=ClubDone)
            {
                focus=Mod(focus+x,4);
                if(focus!=ClubDone)clubTab=focus;
                if(y==0)return;
                if(clubTab==TabBuild)focus=y<0?MixButton:FirstPiece+piece;
                else if(clubTab==TabBuddies)focus=y<0?NoBuddy:BuddyDriver;
                else focus=FirstCourse+course;
                return;
            }
            if(clubTab==TabBuild)
            {
                if(focus<MixButton)
                {
                    piece=Mod(piece+x,blocks.Length);
                    focus=y<0?TabBuild:y>0?MixButton+piece/2:FirstPiece+piece;
                }
                else
                    focus=y>0?TabBuild:y<0?FirstPiece+piece:MixButton+Mod(focus-MixButton+x,3);
            }
            else if(clubTab==TabBuddies)
            {
                if(focus==BuddyDriver)
                {
                    if(x!=0)CycleDriver(x);
                    else focus=y<0?TabBuddies:FirstBuddy;
                }
                else if(focus==NoBuddy)focus=y<0?FirstBuddy+2:y>0?TabBuddies:NoBuddy;
                else
                {
                    if(x!=0)focus=FirstBuddy+Mod(focus-FirstBuddy+x,4);
                    if(y!=0)focus=Mathf.Clamp(focus+2*y,BuddyDriver,NoBuddy);
                }
            }
            else
            {
                int id=focus-FirstCourse;
                int col=roster.Courses[id].Cup;
                int row=Array.IndexOf(roster.Cups[col].Tracks,id)+y;
                var tracks=roster.Cups[Mod(col+x,roster.Cups.Length)].Tracks;
                focus=row<0||(y>0&&row>=tracks.Length)?TabBook:FirstCourse+tracks[Math.Min(row,tracks.Length-1)];
            }
        }
        void CycleDriver(int direction)
        {
            buddyDriver=lineup[Mod(Array.IndexOf(lineup,buddyDriver)+direction,lineup.Length)];
        }
        void ClubInput()
        {
            if(input.Back){sound.Tone(1);Go(Page.Title,2);return;}
            int click=pendingChoice;
            pendingChoice=-1;
            if(clubTab==TabBuild && Keyboard.current!=null)
            {
                // A six-digit recipe works identically on either edition.
                var k=Keyboard.current;
                int choice=k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame?0:
                    k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame?1:
                    k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame?2:-1;
                if(choice>=0)
                {
                    if(focus<FirstPiece||focus>=MixButton)piece=0;
                    blocks[piece]=choice;piece=(piece+1)%blocks.Length;
                    focus=FirstPiece+piece;partyEnabled=true;SaveBuild();sound.Tone(4);return;
                }
            }
            if(click<0&&!input.Accept)
            {
                if(input.X!=0||input.Y!=0){MoveInClub(input.X,input.Y);sound.Tone(1);}
                return;
            }
            sound.Tone(4);
            if(click>=0)focus=click;
            if(focus==ClubDone){Go(Page.Title,2);return;}
            if(focus<ClubDone)
            {
                clubTab=focus;
                if(click<0)MoveInClub(0,1);
                return;
            }
            if(clubTab==TabBuild)
            {
                if(focus==BlockSwitch)partyEnabled=!partyEnabled;
                else
                {
                    if(focus==MixButton){MixBlocks();piece=0;}
                    else if(focus==ResetButton){SimRace.DefaultPartyLayout.CopyTo(blocks,0);piece=0;}
                    else
                    {
                        piece=focus-FirstPiece;
                        if(partyEnabled)blocks[piece]=(blocks[piece]+1)%3;
                    }
                    partyEnabled=true;
                }
                SaveBuild();
            }
            else if(clubTab==TabBuddies)
            {
                if(focus==BuddyDriver){CycleDriver(click>=0?pendingDirection:1);return;}
                int pet=focus==NoBuddy?-1:focus-FirstBuddy;
                pets[buddyDriver]=pet;
                PlayerPrefs.SetInt(PetKey(buddyDriver),pet);
                PlayerPrefs.Save();
            }
            else
            {
                course=focus-FirstCourse;
                if(!partyEnabled){partyEnabled=true;SaveBuild();}
                Go(Page.Title);
            }
        }

        void DrawClub()
        {
            int total=0;
            foreach(int n in courseStars)total+=n;
            Box(new Rect(0,0,width,116),Panel);
            Text("Clubhouse",new Rect(left+51,3,520,104),80,Foam,display,TextAnchor.MiddleLeft);
            Picture(blockIcons[3],left+835,55,90);
            Text(total+" / "+courseStars.Length*SimRace.PartyCount,new Rect(left+877,11,206,88),35,Sun,block);
            Bar(ClubDone,new Rect(left+1124,24,222,64),"Done");
            for(int i=0;i<3;i++)
            {
                float x=left+50+436*i;
                Bar(i,new Rect(x,132,425,66),ClubTabs[i],null,i==clubTab);
                if(i==clubTab)Box(new Rect(x+12,205,401,6),Teal,3);
            }
            Box(new Rect(left+45,226,1310,592),Panel,22);
            if(clubTab==TabBuild)DrawBlocks();
            else if(clubTab==TabBuddies)DrawBuddies();
            else DrawStarBook();
            Footer(clubTab==TabBuild?"Type 1, 2 or 3 to enter a build code.":"Your choices save on this device.");
        }

        void DrawBlocks()
        {
            Text("Pick a block to swap it. Your kart visits all six in order.",
                new Rect(left+70,238,1260,64),33,Foam,body);
            for(int i=0;i<blocks.Length;i++)
            {
                int id=FirstPiece+i,type=blocks[i];
                float x=left+78+i*210,y=321-(id==focus?10:0);
                var r=new Rect(x,y,193,234);
                Hit(id,r);
                if(id==focus)Box(new Rect(x-5,y-5,203,244),Sun,15);
                Box(r,partyEnabled?Paint(BlockColors[type]):Frost,11);
                Text("0"+(i+1),new Rect(x+8,y+4,46,33),22,Ink,block);
                Box(new Rect(x+146,y+7,38,32),Ink,11);
                Text((type+1).ToString(),new Rect(x+146,y+7,38,32),21,Foam,block);
                Picture(blockIcons[type],x+96,y+101,184);
                Box(new Rect(x+4,y+179,185,51),Ink,9);
                Text(BlockNames[type],new Rect(x+9,y+179,175,51),31,Foam);
            }
            Text(partyEnabled?BlockTips[blocks[piece]]:"Classic race. Pick a block to play for stars again.",
                new Rect(left+62,568,1276,68),37,Sun);
            Bar(MixButton,new Rect(left+163,658,346,69),"Mix it up!",null,true);
            Bar(ResetButton,new Rect(left+527,658,346,69),"Reset blocks");
            Bar(BlockSwitch,new Rect(left+891,658,346,69),partyEnabled?"Blocks on":"Blocks off");
            string code=BuildCode;
            Text(partyEnabled?"Build code   "+code.Insert(3," - "):"Blocks saved for later",
                new Rect(left+320,744,760,61),24,Teal,block);
        }

        void DrawBuddies()
        {
            int pet=pets[buddyDriver];
            float x=left+78;
            Box(new Rect(x,257,463,528),Paint(roster.Drivers[buddyDriver].Color),20);
            StandingDriver(buddyDriver,x+195,655,358);
            if(pet>=0)Picture(petIcons[pet],x+343,553+Mathf.Sin(Age*3)*8,210);
            string name=roster.Drivers[buddyDriver].Name;
            Bar(BuddyDriver,new Rect(x+18,693,427,69),"Driver",name);
            Text(name+(pet<0?" rides solo":" & "+PetNames[pet]),new Rect(x+490,254,739,81),49,Sun);
            for(int i=0;i<4;i++)
            {
                int id=FirstBuddy+i;
                float px=x+491+i%2*386,py=348+i/2*168;
                Rect r=new Rect(px,py,363,147);
                Hit(id,r);
                if(id==focus)Box(new Rect(px-5,py-5,373,157),Sun,19);
                Box(r,i==pet?Teal:Tile,15);
                Picture(petIcons[i],px+94,py+73,159);
                Text(PetNames[i],new Rect(px+175,py,173,147),37,i==pet?Ink:Foam);
            }
            Bar(NoBuddy,new Rect(x+698,696,336,69),"No buddy",null,pet<0);
        }
        void DrawStarBook()
        {
            Text("Six stars and three high fives in one race earn a crown!    Dares done:  "+DaresWon+" / "+SimDares.PerCourse*SimRace.CourseCount,
                new Rect(left+72,228,1256,63),33,Foam,body);
            // One column for each cup, all inside the panel.
            float column=1262f/roster.Cups.Length, tile=column-10;
            for(int c=0;c<roster.Cups.Length;c++)
            {
                float x=left+74+c*column;
                var cup=roster.Cups[c];
                Text(cup.Name,new Rect(x,285,tile,57),35,Teal);
                for(int j=0;j<cup.Tracks.Length;j++)
                {
                    int id=cup.Tracks[j],button=FirstCourse+id;
                    float y=350+j*74;
                    Rect r=new Rect(x,y,tile,65);
                    Hit(button,r);
                    bool on=focus==button;
                    Box(r,on?Sun:Tile,10);
                    CourseArt(new Rect(x+5,y+5,68,55),id);
                    DarePips(id,x+22,y+50,12);
                    Text(roster.Courses[id].Name,new Rect(x+79,y+1,tile-86,37),27,on?Ink:Foam,body);
                    Text(courseStars[id]+"/6",new Rect(x+79,y+35,56,27),20,on?Ink:Sun,block);
                    Text(courseCrowns[id]?"CROWN":"Paws "+courseFives[id]+"/3",new Rect(x+tile-105,y+35,98,27),22,
                        on?Ink:courseCrowns[id]?Sun:Teal,body);
                }
            }
        }
    }
}
