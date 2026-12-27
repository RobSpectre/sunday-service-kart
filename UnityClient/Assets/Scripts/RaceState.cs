using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace SundayServiceKart
{
    // Every value in a race, found by reflection so that a field somebody
    // adds later is compared as well. Two computers in a room must agree on
    // the last bit of all of them.
    sealed class RaceState
    {
        // The course and what is worked out from it once.
        static readonly HashSet<string> Fixed=new HashSet<string>{"Track","lines","hills","tiles","cells","footRamps","blocks","blockCells"};
        readonly Dictionary<Type,FieldInfo[]> known=new Dictionary<Type,FieldInfo[]>();
        readonly Dictionary<string,uint> last=new Dictionary<string,uint>();

        // One line for the tick, then one for each value that changed.
        internal void Write(SimRace sim,TextWriter file)
        {
            uint total=17;
            var changed=new List<string>();
            void Note(string name,object value)
            {
                uint hash=Hash(value);
                total=Mix(total,hash);
                if(last.TryGetValue(name,out uint before) && before==hash)return;
                last[name]=hash;
                changed.Add(name+" "+(value is float || value is int || value is bool || value is string ? Show(value) : hash.ToString("x8")));
            }
            foreach(var field in Fields(typeof(SimRace)))
            {
                if(Fixed.Contains(field.Name))continue;
                var value=field.GetValue(sim);
                if(!(value is IList list)){Note(field.Name,value);continue;}
                Note(field.Name+".Count",list.Count);
                for(int i=0;i<list.Count;i++)
                {
                    var item=list[i];
                    string name=field.Name+"["+i+"]";
                    if(item==null || item.GetType().IsPrimitive)Note(name,item);
                    else foreach(var part in Fields(item.GetType()))Note(name+"."+part.Name,part.GetValue(item));
                }
            }
            file.WriteLine("TICK "+sim.Tick+" "+total.ToString("x8"));
            foreach(string line in changed)file.WriteLine(line);
        }

        static string Show(object value)=>value is float f ? f.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"/"+Bits(f).ToString("x8") : "="+value;
        static uint Bits(float value)=>unchecked((uint)BitConverter.ToInt32(BitConverter.GetBytes(value),0));
        static uint Mix(uint a,uint b)=>unchecked((a^b)*16777619u+(a>>15));

        FieldInfo[] Fields(Type type)
        {
            if(!known.TryGetValue(type,out var fields))
                known[type]=fields=type.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            return fields;
        }

        uint Hash(object value)
        {
            switch(value)
            {
                case null:return 1;
                case float f:return Bits(f);
                case int i:return unchecked((uint)i);
                case bool b:return b?3u:2u;
                case uint u:return u;
                case long l:return Mix(unchecked((uint)l),unchecked((uint)(l>>32)));
                case ulong l:return Mix(unchecked((uint)l),unchecked((uint)(l>>32)));
                case double d:return Hash(BitConverter.DoubleToInt64Bits(d));
            }
            uint hash=5;
            if(value is string text){foreach(char c in text)hash=Mix(hash,c);return hash;}
            if(value.GetType().IsPrimitive || value.GetType().IsEnum)return Hash(Convert.ToInt64(value));
            if(value is IList list){foreach(var item in list)hash=Mix(hash,Hash(item));return Mix(hash,(uint)list.Count);}
            foreach(var field in Fields(value.GetType()))hash=Mix(hash,Hash(field.GetValue(value)));
            return hash;
        }
    }
}
