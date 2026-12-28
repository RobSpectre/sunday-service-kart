using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SundayServiceKart
{
    enum DriveKey { Gas, Brake, Left, Right, Jump, Paint, Rear, Board, Reset, Zoom, Slide, Roll, Drop, Throw, LookLeft, LookRight, LookUp, LookDown }

    // Keyboard seat IDs remain stable across device swaps and saved profiles.
    static class KeyBindings
    {
        public static readonly string[] Actions = {
            "Accelerate / run","Brake / reverse","Steer left","Steer right","Jump / drift / climb",
            "Use item / fire","Look back","Exit / enter vehicle","Reset / deploy","Change camera",
            "Slide / burnout","Roll on foot","Drop from vehicle","Throw on foot",
            "Look / aim left","Look / aim right","Look / aim up","Look / aim down"
        };
        static readonly Key[] Default = {
            Key.W,Key.S,Key.A,Key.D,Key.Space,Key.LeftCtrl,Key.Q,Key.E,Key.R,Key.V,Key.C,Key.G,Key.X,Key.X,Key.J,Key.L,Key.I,Key.K,
            Key.UpArrow,Key.DownArrow,Key.LeftArrow,Key.RightArrow,Key.RightShift,Key.Enter,Key.Slash,
            Key.RightCtrl,Key.Backspace,Key.Period,Key.Quote,Key.LeftBracket,Key.Delete,Key.Delete,
            Key.Numpad4,Key.Numpad6,Key.Numpad8,Key.Numpad5
        };
        const string Store="paintball-keyboard-v1";
        static Key[] keys=(Key[])Default.Clone();
        public static int Count=>Actions.Length;
        public static int Slot(int device,DriveKey action)=>(device==Controls.Arrows?Count:0)+(int)action;
        public static Key Get(int slot)=>keys[slot];
        public static bool Custom(int slot)=>keys[slot]!=Default[slot];
        public static string Seat(int column)=>column==0?"Keyboard 1":"Keyboard 2";
        public static bool Valid(Key key) =>
            (key>=Key.A && key<=Key.Z && key!=Key.P && key!=Key.M) ||
            (key>=Key.Digit1 && key<=Key.Digit0) || (key>=Key.Backquote && key<=Key.Equals) ||
            (key>=Key.LeftArrow && key<=Key.DownArrow) || (key>=Key.NumpadEnter && key<=Key.Numpad9) ||
            key==Key.Space || key==Key.Enter || key==Key.Backspace || key==Key.Delete || key==Key.Insert ||
            key==Key.LeftShift || key==Key.RightShift || key==Key.LeftCtrl || key==Key.RightCtrl ||
            key==Key.Home || key==Key.End || key==Key.PageDown || key==Key.PageUp;

        public static int Conflict(int slot,Key key)
        {
            for(int i=0;i<keys.Length;i++)
            {
                if(i==slot || keys[i]!=key)continue;
                // X and Delete have separate uses inside and outside a vehicle.
                if(i/Count==slot/Count && Default[i]==Default[slot])continue;
                return i;
            }
            return -1;
        }
        public static void Bind(int slot,Key key)
        {
            if(!Valid(key) || Conflict(slot,key)>=0)return;
            keys[slot]=key;
            var values=Array.ConvertAll(keys,k=>((int)k).ToString());
            PlayerPrefs.SetString(Store,string.Join(",",values));
            PlayerPrefs.Save();
        }
        public static void Reset()
        {
            keys=(Key[])Default.Clone();
            PlayerPrefs.DeleteKey(Store);
            PlayerPrefs.Save();
        }
        public static void Load()
        {
            keys=(Key[])Default.Clone();
            var values=PlayerPrefs.GetString(Store,"").Split(',');
            if(values.Length!=keys.Length)return;
            for(int i=0;i<values.Length;i++)
            {
                if(!int.TryParse(values[i],out int value) || !Valid((Key)value))
                {keys=(Key[])Default.Clone();return;}
                keys[i]=(Key)value;
            }
            for(int i=0;i<keys.Length;i++)
                if(Conflict(i,keys[i])>=0){keys=(Key[])Default.Clone();return;}
        }
        public static bool Pressed(Keyboard kb,int device,DriveKey action,bool edge)
        {
            int index=Slot(device,action);
            var button=kb[keys[index]];
            if(edge?button.wasPressedThisFrame:button.isPressed)return true;
            if(device!=Controls.Arrows || Custom(index))return false;
            // Keep legacy alternatives only while the key is free.
            Key alias=action==DriveKey.Slide?Key.Insert:action==DriveKey.Roll?Key.Comma:Key.None;
            return alias!=Key.None && Array.IndexOf(keys,alias)<0 && kb[alias].wasPressedThisFrame;
        }
        public static string Label(int device,DriveKey action)=>Name(keys[Slot(device,action)]);
        public static string Name(Key key)
        {
            switch(key)
            {
                case Key.UpArrow:return "Up";
                case Key.DownArrow:return "Down";
                case Key.LeftArrow:return "Left";
                case Key.RightArrow:return "Right";
                case Key.RightShift:return "R Shift";
                case Key.LeftShift:return "L Shift";
                case Key.RightCtrl:return "R Ctrl";
                case Key.LeftCtrl:return "L Ctrl";
                case Key.LeftBracket:return "[";
                case Key.RightBracket:return "]";
                case Key.Quote:return "'";
                case Key.Slash:return "/";
                case Key.Period:return ".";
                case Key.Comma:return ",";
                case Key.Semicolon:return ";";
                case Key.Minus:return "-";
                case Key.Equals:return "=";
                case Key.Backquote:return "`";
                case Key.Backslash:return "\\";
            }
            return key.ToString().Replace("Digit","").Replace("Numpad","Num ");
        }
    }
}
