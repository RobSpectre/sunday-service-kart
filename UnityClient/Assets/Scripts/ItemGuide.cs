using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    // ItemGuide.json is also used by the lightweight player. IDs in each section
    // select the original game art, independent of the order shown in the book.
    [Serializable] sealed class ItemGuide
    {
        [Serializable] public sealed class Entry
        {
            public int id=0;
            public string name="", kind="", description="";
        }
        [Serializable] public sealed class Section
        {
            public string title="", tip="";
            public Entry[] entries=null;
            public int Pages=>(entries.Length+PageSize-1)/PageSize;
        }
        public Section[] sections=null;
        public const int PageSize=6;
        public const int Prizes=0, Blasters=1, Special=2, Collectibles=3;
        const int CrownId=4;

        // The same number can mean a different prize, blaster or aircraft weapon.
        // Select what the seat can use now, never a hidden roll or a stowed weapon.
        public static (int section,int id) Equipped(SimRace race,SimKart player)
        {
            if(player.Piloting)
                return (Special,player.AircraftKind==SimAircraft.Biplane?SimRace.Laser:SimRace.Beam);
            if(race.Crown && race.Carrier==player.Seat)return (Collectibles,CrownId);
            if(race.CrewBattle && !player.Gunner && player.Seat+1<race.Humans)
                player=race.Karts[player.Seat+1];
            if(race.Arena!=null || player.Gunner || (player.Running && player.Gun>0))
                return (Blasters,player.Gun);
            return (Prizes,player.Ready<=race.Time?player.Item:-1);
        }
        public static ItemGuide Load()=>JsonUtility.FromJson<ItemGuide>(Resources.Load<TextAsset>("ItemGuide").text);
    }

    public sealed partial class ServiceKart
    {
        ItemGuide guide;
        bool itemsOpen;
        int guideSection, guidePage, pausedGuideSeat, guideSeat;
        ItemGuide.Entry heldEntry;
        bool GuideInPlay=>sim!=null && locals!=null && locals.Length>0 &&
            (page==Page.Pause || (page==Page.Settings && optionsFrom==Page.Pause));
        bool MultipleGuideSeats=>GuideInPlay && locals.Length>1;
        GUIStyle guideCopy;
        readonly Texture2D[][] guideIcons=new Texture2D[4][];
        ItemGuide.Section CurrentSection=>guide.sections[guideSection];

        void GuidePrompt(Rect r)
        {
            if(ClickHelp(r)){OpenItemGuide();return;}
            Box(r,Ink,25);
            var key=new Rect(r.x+6,r.y+6,39,38);
            Box(key,Teal,19);
            Text(Gamepad.all.Count>0?"Y":"I",key,22,Ink,block);
            Text("Item guide",new Rect(r.x+49,r.y,170,r.height),31,Foam);
        }
        int GuideSeat(int device)
        {
            if(locals==null || locals.Length<2)return 0;
            int seat=Array.IndexOf(input.Devices,device,0,locals.Length);
            if(seat<0 && device==Controls.Wasd)seat=Array.IndexOf(input.Devices,Controls.Arrows,0,locals.Length);
            return Math.Max(0,seat);
        }

        void OpenItemGuide(int seat=-1)
        {
            if(guide==null)guide=ItemGuide.Load();
            itemsOpen=true;
            pendingChoice=-1;
            heldEntry=null;
            if(!GuideInPlay){ShowGuideSection(ItemGuide.Prizes);return;}

            // Snapshot on open so a pickup or hit online cannot flip a page being read.
            guideSeat=Mod(seat<0?pausedGuideSeat:seat,locals.Length);
            var target=ItemGuide.Equipped(sim,locals[guideSeat]);
            var entries=guide.sections[target.section].entries;
            int index=Array.FindIndex(entries,entry=>entry.id==target.id);
            if(index>=0)heldEntry=entries[index];
            ShowGuideSection(target.section,Math.Max(0,index)/ItemGuide.PageSize);
        }
        void CloseItemGuide()
        {
            itemsOpen=false;
            holdFrames=1;
            pendingChoice=-1;
            sound.Tone(1);
        }
        void ShowGuideSection(int index,int pageNumber=0)
        {
            guideSection=Mod(index,guide.sections.Length);
            guidePage=Mod(pageNumber,CurrentSection.Pages);
            if(guideIcons[guideSection]==null)guideIcons[guideSection]=GuideArt.Pictures(guideSection,CurrentSection.entries);
            sound.Tone(4);
        }
        void TurnGuide(int delta)
        {
            int next=guidePage+delta;
            if(next<0)ShowGuideSection(guideSection-1,-1);
            else if(next>=CurrentSection.Pages)ShowGuideSection(guideSection+1);
            else {guidePage=next;sound.Tone(1);}
        }
        bool GuideInput()
        {
            var keys=Keyboard.current;
            bool close=input.Back || input.Pause || (input.MovesMenu(Controls.Wasd) && keys!=null &&
                (keys.iKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame));
            bool cycle=input.MovesMenu(Controls.Wasd) && keys?.tabKey.wasPressedThisFrame==true;
            foreach(var pad in Gamepad.all)
                if(input.MovesMenu(pad.deviceId))
                {
                    close|=pad.buttonNorth.wasPressedThisFrame;
                    cycle|=pad.rightShoulder.wasPressedThisFrame;
                }
            if(close)CloseItemGuide();
            else if(cycle && MultipleGuideSeats)OpenItemGuide(guideSeat+1);
            else if(input.Y!=0)ShowGuideSection(guideSection+input.Y);
            else if(input.X!=0 || input.Accept)TurnGuide(input.X<0?-1:1);
            return true;
        }

        string GuideHint()
        {
            string Key(DriveKey action)=>KeyBindings.Label(Controls.Wasd,action);
            if(guideSection==0 && guidePage==1)
                return "Hold Look back ("+Key(DriveKey.Rear)+") and use Item ("+Key(DriveKey.Paint)+") to throw behind your kart.";
            if(guideSection==1 && guidePage==1)
                return "Battle stands refill after 12 seconds. Use Drop ("+Key(DriveKey.Drop)+") to swap to your backup blaster.";
            if(guideSection==2)
                return "Fly to use lasers and balloons. On the ground in battle, use Deploy ("+Key(DriveKey.Reset)+") for anti-air gear.";
            return CurrentSection.tip;
        }

        void ItemGuideScreen(Rect full)
        {
            if(Drawing)GUI.DrawTexture(full,skyPicture,ScaleMode.ScaleAndCrop);
            Box(full,Paint(0x03122e,218));
            int pageIndex=guidePage+1, total=0;
            for(int i=0;i<guide.sections.Length;i++)
            {
                if(i<guideSection)pageIndex+=guide.sections[i].Pages;
                total+=guide.sections[i].Pages;
            }
            Banner("Item guide","Page "+pageIndex+" of "+total);
            if(MultipleGuideSeats)
            {
                var seat=new Rect(left+526,33,350,56);
                if(ClickHelp(seat)){OpenItemGuide(guideSeat+1);return;}
                Box(seat,Tile,19);
                Text("P"+(guideSeat+1)+"   "+roster.Drivers[locals[guideSeat].Id].Name,
                    new Rect(seat.x+12,seat.y,207,seat.height),32,Foam);
                Text("TAB / RB  >",new Rect(seat.x+218,seat.y,119,seat.height),17,Teal,block);
            }
            if(guideCopy==null)guideCopy=new GUIStyle(body){wordWrap=true,alignment=TextAnchor.MiddleLeft,fontSize=29};
            for(int i=0;i<guide.sections.Length;i++)
            {
                bool selected=i==guideSection;
                Rect tab=new Rect(left+40+i*333,141,321,57);
                if(ClickHelp(tab)){ShowGuideSection(i);return;}
                Box(tab,selected?Sun:Ink,15);
                Text(guide.sections[i].title,tab,32,selected?Ink:Foam);
            }
            int first=guidePage*ItemGuide.PageSize;
            Text(GuideHint(),new Rect(left+44,199,1312,56),30,Foam,body);
            for(int i=0;i<ItemGuide.PageSize && first+i<CurrentSection.entries.Length;i++)
            {
                var entry=CurrentSection.entries[first+i];
                float x=left+40+(i%2)*666, y=259+(i/2)*185;
                Box(new Rect(x,y+4,654,172),Paint(0x03102b,210),20);
                bool held=entry==heldEntry;
                if(held)Box(new Rect(x-4,y-4,662,180),Teal,24);
                Box(new Rect(x,y,654,172),held?Paint(0x103966):Panel,20);
                Box(new Rect(x+13,y+13,146,146),held?Ink:Tile,73);
                Picture(guideIcons[guideSection][first+i],x+86,y+(held?70:86),held?108:129);
                if(held)
                {
                    var tag=new Rect(x+14,y+124,144,35);
                    Box(tag,Teal,12);
                    Text(guideSection==ItemGuide.Blasters || guideSection==ItemGuide.Special?"EQUIPPED":"HELD",
                        tag,18,Ink,block);
                }
                Text(entry.name,new Rect(x+175,y+9,286,50),39,Sun,display,TextAnchor.MiddleLeft);
                Text(entry.kind,new Rect(x+463,y+13,171,42),18,Teal,block,TextAnchor.MiddleRight);
                if(Drawing)
                {
                    guideCopy.normal.textColor=Foam;
                    var rect=new Rect(x+175,y+55,460,106);
                    content.text=entry.description;
                    guideCopy.fontSize=29;
                    while(guideCopy.fontSize>22 && guideCopy.CalcHeight(content,rect.width)>rect.height)
                        guideCopy.fontSize--;
                    GUI.Label(rect,content,guideCopy);
                }
            }
            Box(new Rect(0,829,width,71),Panel);
            var previous=new Rect(left+40,837,207,54);
            var next=new Rect(left+261,837,207,54);
            var close=new Rect(left+1060,837,300,54);
            if(ClickHelp(previous)){TurnGuide(-1);return;}
            if(ClickHelp(next)){TurnGuide(1);return;}
            if(ClickHelp(close)){CloseItemGuide();return;}
            Box(previous,Tile,14);Box(next,Sun,14);
            Text("<  Previous",previous,30,Foam);
            Text("Next  >",next,30,Ink);
            Text("Left / right for pages     Up / down for sections",new Rect(left+486,837,560,54),26,Teal,body);
            Text("ESC / A    BACK",close,24,Sun,block,TextAnchor.MiddleRight);
        }
        void ReleaseGuide()
        {
            // Prize portraits belong to the HUD and survive menu changes.
            for(int s=1;s<guideIcons.Length;s++)
                if(guideIcons[s]!=null)foreach(var icon in guideIcons[s])if(icon)Destroy(icon);
        }
    }

    static class GuideArt
    {
        public static Texture2D[] Pictures(int section,ItemGuide.Entry[] entries)
        {
            var icons=new Texture2D[entries.Length];
            if(section==0)
            {
                for(int i=0;i<entries.Length;i++)icons[i]=PrizeIcons.Of(entries[i].id);
                return icons;
            }
            var owned=new List<Mesh>();
            var markers=section==1?new PaintMarkerArt():null;
            var toys=section==3?new PartyArt():null;
            Mesh Model(int i)
            {
                int id=entries[i].id;
                if(section==1)return markers.Model(id);
                if(section==2)
                {
                    if(id==SimRace.Laser || id==SimRace.Beam)
                    {
                        var pod=PartyArt.LaserPod(id==SimRace.Laser);
                        owned.Add(pod);
                        return pod;
                    }
                    if(id==20)return RaceWorld.PrizeMesh(SimRace.Splash);
                    return PartyArt.Launcher(id==22,owned);
                }
                switch(id)
                {
                    case 0:return PartyArt.GuideCoin(owned);
                    case 1:return toys.Toys[PartyArt.Lit];
                    case 2:return toys.Toys[PartyArt.Duck];
                    case 3:return toys.Star;
                    default:return PartyArt.MatchCrown(owned);
                }
            }
            Quaternion Angle(int i)
            {
                int id=entries[i].id;
                if(section==1)return Quaternion.Euler(-9,-18,18);
                if(section==2 && id<=SimRace.Beam)return Quaternion.Euler(-21,130,-12);
                if(section==2 && id>20)return Quaternion.Euler(22,144,0);
                if(section==3 && id==1)return Quaternion.Euler(-80,0,0);
                if(section==3 && id==2)return Quaternion.Euler(-14,145,0);
                return Quaternion.Euler(-13,21,0);
            }
            try { PrizeIcons.BakePortraits(icons,Model,Angle); }
            finally
            {
                markers?.Dispose();toys?.Dispose();
                foreach(var mesh in owned)UnityEngine.Object.Destroy(mesh);
            }
            return icons;
        }
    }

    sealed partial class PartyArt
    {
        internal static Mesh GuideCoin(List<Mesh> owned)
        {
            var b=new Builder();
            b.Oval(Vector3.zero,new Vector3(1,1,.16f),Gold,24,8);
            b.Hoop(Vector3.back*.16f,Vector3.forward,.82f,.07f,Lemon,24);
            b.BlockAt(Vector3.back*.20f,new Vector3(.29f,1.04f,.1f),.04f,Orange);
            return b.Finish("Coin",owned);
        }
    }
}
