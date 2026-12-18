using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        readonly SimWallet[] wallets = { new SimWallet(), new SimWallet(), new SimWallet(), new SimWallet() };
        readonly int[] orders = new int[4], shopRow = new int[4];
        readonly bool[] readyToRun = new bool[4];
        bool submitted;
        int[] launchOrders;
        const int ReadyRow = SimWallet.Choices + 2;
        static readonly string[] Products = { "No weapon", "Taser", "SMG", "Shotgun", "Sniper rifle", "Gatling gun",
            "Armor   +50", "Armor   +100" };
        static readonly string[] Descriptions = { "Save your cash. Pick up a weapon on foot.", "Stun one runner at a time.",
            "160 m   /   Rapid bursts.", "90 m   /   Three pellets per shot.", "550 m   /   Zoom with L3 or V.",
            "210 m   /   Sustained automatic fire.", "Absorbs up to 50 damage this race.", "Absorbs up to 100 damage this race." };
        int[] Balances() => Selected(Array.ConvertAll(wallets,w=>w.Cash));
        int[] Winnings() => Selected(Array.ConvertAll(wallets,w=>w.Prize-w.CoinCash));
        int[] CoinWinnings() => Selected(Array.ConvertAll(wallets,w=>w.CoinCash));

        void OpenShop()
        {
            DisposeWorld();
            submitted=false;
            Array.Clear(orders,0,orders.Length);
            Array.Clear(readyToRun,0,readyToRun.Length);
            Array.Clear(shopRow,0,shopRow.Length);
            Go(Page.Shop);
        }

        // A new gun replaces the previous selection. Armor is independent.
        static int TogglePurchase(int kit,int row)
        {
            if(row<SimWallet.Choices)
                return kit-kit%SimWallet.Choices+(kit%SimWallet.Choices==row?0:row);
            int tier=row-SimWallet.Choices+1;
            return kit%SimWallet.Choices+(kit/SimWallet.Choices==tier?0:tier*SimWallet.Choices);
        }

        void ShopInput()
        {
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true){Leave(Page.Garage);return;}
            if(submitted)return;
            int click=pendingChoice;pendingChoice=-1;
            for(int i=0;i<count;i++)
            {
                SeatInput(i,out int dir,out bool press,out bool cancel);
                if(count==1 && Keyboard.current?.backspaceKey.wasPressedThisFrame==true)cancel=true;
                if(cancel)
                {
                    if(readyToRun[i])readyToRun[i]=false;
                    else if(orders[i]!=0)orders[i]=0;
                    else shopRow[i]=ReadyRow;
                    sound.Tone(1);continue;
                }
                if(readyToRun[i])continue;
                if(dir!=0){shopRow[i]=Mod(shopRow[i]+Math.Sign(dir),ReadyRow+1);sound.Tone(1);}
                if(click>=0 && click/10==i){shopRow[i]=click%10;press=true;}
                if(!press)continue;
                if(shopRow[i]==ReadyRow)readyToRun[i]=true;
                else
                {
                    int order=TogglePurchase(orders[i],shopRow[i]);
                    if(!wallets[i].CanBuy(order)){sound.Tone(0);continue;}
                    orders[i]=order;
                }
                sound.Tone(4);
            }
            for(int i=0;i<count;i++)if(!readyToRun[i] && (room==null || Age<25))return;
            submitted=true;
            if(room!=null)room.Buy(Selected(orders));
            else Load();
        }

        void ShopScreen()
        {
            Banner("Grid shop",roster.Courses[course].Name+(GrandPrix?"   /   "+(round+1)+" of "+Rounds:""));
            float span=Mathf.Min(1360,count*633), w=span/count-12;
            for(int i=0;i<count;i++)
            {
                float x=(width-span)/2+i*(w+12)+6;
                int order=orders[i],cash=wallets[i].Cash;
                bool done=readyToRun[i]||submitted;
                Color accent=done?Teal:Sun;
                Box(new Rect(x,145,w,615),Panel,18);
                Picture(portraits[picks[i]],x+52,194,76);
                Text("P"+(i+1)+"   "+nicknames[picks[i]],new Rect(x+100,155,w-116,42),32,Foam,display,TextAnchor.MiddleLeft);
                Text("$"+cash+"   /   $"+(cash-SimWallet.Cost(order))+" left",new Rect(x+100,196,w-116,35),26,Teal,body,TextAnchor.MiddleLeft);
                for(int row=0;row<ReadyRow;row++)
                {
                    bool armor=row>=SimWallet.Choices;
                    bool selected=armor?order/SimWallet.Choices==row-SimWallet.Choices+1:order%SimWallet.Choices==row;
                    bool active=!done&&shopRow[i]==row;
                    bool affordable=wallets[i].CanBuy(TogglePurchase(order,row));
                    var rect=new Rect(x+14,244+row*47+(armor?11:0),w-28,42);
                    if(!done)Hit(i*10+row,rect);
                    Box(rect,active?Sun:selected?Paint(0x116055):Tile,7);
                    Color fg=active?Ink:selected?Teal:affordable?Foam:Frost;
                    Text(Products[row],new Rect(rect.x+12,rect.y,rect.width-110,42),27,fg,body,TextAnchor.MiddleLeft);
                    int price=armor?(row-SimWallet.Choices+1)*250:SimWallet.Cost(row);
                    Text(selected?"SET":"$"+price,new Rect(rect.xMax-92,rect.y,78,42),21,fg,block,TextAnchor.MiddleRight);
                }
                string hint=shopRow[i]==ReadyRow?"One weapon and one armor tier per race":Descriptions[shopRow[i]];
                Text(hint,new Rect(x+10,637,w-20,40),23,Frost,body);
                var ready=new Rect(x+14,682,w-28,60);
                bool hot=done||shopRow[i]==ReadyRow;
                Box(ready,hot?accent:Paint(0x126df0),10);
                Text(done?"Ready":"Ready   /   $"+SimWallet.Cost(order),ready,32,hot?Ink:Foam);
                if(!done)Hit(i*10+ReadyRow,ready);
            }
            string clock=room==null?"":submitted?"   /   Waiting for drivers":"   /   "+Mathf.Max(0,Mathf.CeilToInt(25-Age))+"s";
            Text("Le Mans start    •    Run forward to your car in the safe zone"+clock,new Rect(left+36,773,1328,47),29,Teal,body);
            Box(new Rect(0,836,width,64),Panel);
            Text("BACKSPACE / A   Clear or unready",new Rect(left+44,836,544,64),26,Teal,body,TextAnchor.MiddleLeft);
            Text("ENTER / B   SELECT      ESC   LEAVE",new Rect(left+810,836,544,64),22,Foam,block,TextAnchor.MiddleRight);
        }
    }
}
