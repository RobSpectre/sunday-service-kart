using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    // The two rows run from the back of each starting bay towards the grid.
    // Local movement stops at the exit. All drivers start the sprint together.
    sealed class PaddockBay
    {
        public const float Pitch = .68f, Gate = 3.9f, WalkSpeed = 4.6f;
        public const int LeftCount = (SimWallet.Choices+1)/2;
        // Physical order is independent of wire IDs. The hook and smoke
        // grenade flank the starting point. Armor stays in the back right.
        public static readonly int[] Stands = new int[SimWallet.Choices] {
            16, 15, 14, 1, 18, 17, 2, 6, 11, 7, 5,
            SimWallet.Choices, 13, 20, 21, 12, 19, 8, 3, 9, 10, 4
        };
        // Center the banks separately, even when they have different lengths.
        static float Middle(bool left) => ((left?LeftCount:Stands.Length-LeftCount)-1)*.5f;
        public static float StandZ(int index) => index<LeftCount?
            (index-Middle(true))*Pitch:(index-LeftCount-Middle(false))*Pitch;
        public Vector2 Position;
        public float Travel, Facing, DeclinedUntil;
        public int Order;
        public bool Ready;
        public int Nearby
        {
            get
            {
                if(Mathf.Abs(Position.x)<.4f)return -1;
                bool left=Position.x<0;
                return (left?0:LeftCount)+Mathf.RoundToInt(Middle(left)+Position.y/Pitch);
            }
        }

        public bool Buy(SimWallet wallet)
        {
            if(Ready||Nearby<0)return false;
            int next=wallet.Offer(Order,Stands[Nearby]);
            if(!wallet.CanBuy(next))return false;
            Order=next;
            return true;
        }

        public void Walk(Vector2 stick,float dt)
        {
            Vector2 previous=Position;
            Position+=Vector2.ClampMagnitude(stick,1)*(dt*WalkSpeed);
            // Leave the inspected weapon visible beside the driver's hat.
            Position.x=Mathf.Clamp(Position.x,-.65f,.65f);
            bool aisle=Mathf.Abs(Position.x)<.4f;
            float end=Middle(aisle||Position.x<0)*Pitch;
            Position.y=Mathf.Clamp(Position.y,-end,aisle?Gate:end);
            Vector2 delta=Position-previous;
            Travel+=delta.magnitude;
            if(delta.sqrMagnitude>.00001f)
                Facing=Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg;
        }
    }

    public sealed partial class ServiceKart
    {
        const float BuyTime=20;
        readonly SimWallet[] wallets = { new SimWallet(), new SimWallet(), new SimWallet(), new SimWallet() };
        readonly PaddockBay[] bays = new PaddockBay[4];
        float buyUntil;
        bool submitted;
        int[] Balances() => Selected(Array.ConvertAll(wallets,w=>w.Cash));
        int[] Winnings() => Selected(Array.ConvertAll(wallets,w=>w.Prize-w.CoinCash));
        int[] CoinWinnings() => Selected(Array.ConvertAll(wallets,w=>w.CoinCash));

        void BeginPaddock()
        {
            Go(Page.Paddock);
            submitted=false;
            buyUntil=0;
            for(int i=0;i<count;i++)bays[i]=new PaddockBay();
            race.BuildPaddock();
            race.ShowPaddock(bays);
            if(room==null)OpenPaddock();
            else room.Loaded();
        }

        void OpenPaddock()
        {
            // Loading the course can take most of a frame on a slow machine.
            buyUntil=Time.realtimeSinceStartup+BuyTime;
            sound.Tone(4);
        }

        void SendOrders(bool ready)
        {
            var orders=new int[count];
            for(int i=0;i<count;i++)orders[i]=bays[i].Order;
            submitted=ready;
            if(room!=null)room.Buy(orders,ready);
            else if(ready)CommitGrid(orders);
        }

        void UpdatePaddock()
        {
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)
            {
                Leave(Page.Garage);
                return;
            }
            if(buyUntil>0 && !submitted)
            {
                if(Time.realtimeSinceStartup>=buyUntil){SendOrders(true);return;}
                bool allReady=true, changed=false;
                for(int i=0;i<count;i++)
                {
                    var bay=bays[i];
                    if(bay.Ready)continue;
                    Vector2 walk=PaddockInput(i,out bool buy,out bool ready);
                    bay.Walk(walk,Mathf.Min(.1f,Time.unscaledDeltaTime));
                    if(ready||bay.Position.y>=PaddockBay.Gate)
                    {
                        bay.Ready=true;
                        sound.Tone(5);
                        continue;
                    }
                    allReady=false;
                    if(!buy || bay.Nearby<0)continue;
                    if(bay.Buy(wallets[i]))
                    {
                        bay.DeclinedUntil=0;
                        changed=true;
                        sound.Tone(4);
                    }
                    else
                    {
                        bay.DeclinedUntil=Time.unscaledTime+.8f;
                        sound.Tone(0);
                    }
                }
                if(allReady){SendOrders(true);return;}
                if(changed&&room!=null)SendOrders(false);
            }
            race.ShowPaddock(bays);
        }

        Vector2 PaddockInput(int i,out bool buy,out bool ready)
        {
            int device=input.Devices[i];
            Vector2 walk=Vector2.zero;
            buy=ready=false;
            foreach(var pad in Gamepad.all)
            {
                if(count>1 && pad.deviceId!=device)continue;
                var axis=pad.dpad.ReadValue();
                if(axis.sqrMagnitude<.1f)axis=pad.leftStick.ReadValue();
                if(axis.sqrMagnitude>.04f)walk=axis;
                buy|=pad.buttonEast.wasPressedThisFrame;
                ready|=pad.buttonNorth.wasPressedThisFrame;
            }
            var k=Keyboard.current;
            if(k==null)return walk;
            bool shared=count==1||input.SharedKeyboard(i);
            if(shared||device==Controls.Wasd)
            {
                walk+=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
                buy|=k.spaceKey.wasPressedThisFrame;
                ready|=k.rKey.wasPressedThisFrame;
            }
            if(shared||device==Controls.Arrows)
            {
                walk+=new Vector2(k.rightArrowKey.ReadValue()-k.leftArrowKey.ReadValue(),k.upArrowKey.ReadValue()-k.downArrowKey.ReadValue());
                buy|=k.enterKey.wasPressedThisFrame;
                ready|=k.rightShiftKey.wasPressedThisFrame;
            }
            return walk;
        }

        // Share the prices and SET labels across all four views.
        readonly string[,] standLabels=new string[SimWallet.Choices,2];

        static Rect StandTag(int j,Vector3 p,float w,float h)
        {
            float tw=Mathf.Min(w*.227f,h*.245f);
            float gap=Mathf.Abs(p.x-.5f)*w*.39f;
            float x=j<PaddockBay.LeftCount?p.x*w-tw-gap:p.x*w+gap;
            float th=Mathf.Min(h*.038f,w*.043f);
            return new Rect(Mathf.Clamp(x,6,w-tw-6),(1-p.y)*h-th*.5f,tw,th);
        }

        void DrawStandLabel(int j,bool bought,Rect tag,Color color)
        {
            ref var label=ref standLabels[j,bought?1:0];
            if(label==null)
            {
                int slot=PaddockBay.Stands[j];
                string name=slot==SimWallet.Choices?"Armor":SimRace.FindNames[SimWallet.Weapon(slot)];
                label=name+"   "+(bought?"SET":"$"+SimWallet.Cost(slot));
            }
            int size=count>2?17:21;
            if(RaceGraphics.Fast && raceHUD.DrawPrice(label,tag,size,color))return;
            Text(label,new Rect(tag.x+6,tag.y,tag.width-12,tag.height),size,color,body);
        }

        void DrawPaddock()
        {
            for(int i=0;i<count;i++)
            {
                var panel=race.PaddockPanel(i);
                float h=count>2?560:760, unit=Screen.height*panel.height/h;
                float w=Screen.width*panel.width/unit;
                GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*panel.x,Screen.height*panel.y,0),
                    Quaternion.identity,new Vector3(unit,unit,1));
                GUI.BeginGroup(new Rect(0,0,w,h));
                var bay=bays[i];
                int order=bay.Order, weapon=SimWallet.Weapon(order);
                bool ready=submitted||bay.Ready;
                int seconds=Mathf.Max(0,Mathf.CeilToInt(buyUntil-Time.realtimeSinceStartup));
                Box(new Rect(0,0,w,49),Panel);
                Text("P"+(i+1)+"   PADDOCK",new Rect(15,0,w*.34f,48),23,Sun,block,TextAnchor.MiddleLeft);
                Text(buyUntil==0?"Loading grid":seconds+"s",new Rect(w*.36f,0,w*.28f,48),34,seconds<=5?Sun:Foam);
                Text("$"+(wallets[i].Cash-SimWallet.Cost(order)),new Rect(w*.64f,0,w*.36f-15,48),31,Teal,display,TextAnchor.MiddleRight);
                int near=bay.Nearby;
                for(int j=0;j<PaddockBay.Stands.Length;j++)
                {
                    int slot=PaddockBay.Stands[j];
                    bool armor=slot==SimWallet.Choices;
                    bool bought=armor?SimWallet.Armor(order)>0:order%SimWallet.Choices==slot;
                    bool hot=!ready&&near==j;
                    var tag=StandTag(j,race.PricePoint(i,j),w,h);
                    Box(tag,hot?Sun:bought?Teal:Panel,7);
                    DrawStandLabel(j,bought,tag,hot||bought?Ink:Foam);
                }
                string selected=(weapon<0?"Unarmed":SimRace.FindNames[weapon])+"   /   "+SimWallet.Armor(order)+" armor";
                string action="Walk to a stand to buy";
                bool arrows=input.Devices[i]==Controls.Arrows;
                string use=count==1?"B / Space / Enter":arrows?"Enter":input.Devices[i]>0?"B":"Space";
                if(near>=0)
                {
                    int slot=PaddockBay.Stands[near], next=wallets[i].Offer(order,slot);
                    bool refund=SimWallet.Cost(next)<SimWallet.Cost(order) && (slot==SimWallet.Choices || SimWallet.Weapon(next)<0);
                    int gear=SimWallet.Weapon(slot);
                    action=refund?"Return":slot==SimWallet.Choices?"Armor to "+SimWallet.Armor(next)+"  $250":
                        gear==SimRace.Spikes?"Buy spike strip   /   Deploy on foot":
                        gear==SimRace.Portal?"Buy portal gun   /   Link two points":
                        gear==SimRace.GolfClub?"Golf club   /   Launch rivals   6 m":
                        gear==SimRace.HockeyStick?"Hockey stick   /   Wide sweep   7.4 m":
                        gear==SimRace.WireBat?"Barbed-wire bat   /   Heavy hit   4.4 m":
                        gear==SimRace.SnapHook?"Snaphook   /   Reel in a runner":
                        gear==SimRace.Grapple?"Grapple hook   /   Zip to your aim point":
                        gear==SimRace.SmokeGrenade?"Smoke grenade   /   Break target lock":
                        gear==SimRace.Claymore?"Claymore   /   Trap runners in front":
                        gear==SimRace.SpringPad?"Spring pad   /   Launch runners and karts":
                        "Buy "+SimRace.FindNames[gear]+"  "+SimRace.Reach(gear)+" m";
                    if(!wallets[i].CanBuy(next))action="Need $"+(SimWallet.Cost(next)-wallets[i].Cash);
                    else action=use+"   "+action;
                }
                string go=count==1?"Y / R / R Shift":arrows?"R Shift":input.Devices[i]>0?"Y":"R";
                if(ready)action="Ready   /   Waiting for drivers";
                else if(buyUntil==0)action="Waiting for drivers to load";
                else action+="      "+go+"   Ready";
                Box(new Rect(0,h-78,w,78),Panel);
                Text(selected,new Rect(12,h-77,w-24,40),26,Teal);
                Text(action,new Rect(12,h-41,w-24,36),23,Time.unscaledTime<bay.DeclinedUntil?Sun:Foam,body);
                GUI.EndGroup();
            }
        }
    }
}
