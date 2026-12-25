using System;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Controls follow seats, buddies follow drivers. A shared family
        // record uses the best individual lap on a course, never a sum.
        readonly bool[] assist = { true, true, true, true };
        readonly int[] pets = new int[SimRace.DriverCount];
        readonly int[] courseStars = new int[SimRace.CourseCount];
        readonly int[] blocks = SimRace.DefaultPartyLayout;
        readonly Texture2D[] petIcons = new Texture2D[4], blockIcons = new Texture2D[4];
        bool partyEnabled = true;
        int newStars;

        static string AssistKey(int seat) => "party-assist-" + seat;
        static string PetKey(int id) => "party-buddy-" + id;
        static string StarsKey(int track) => "party-stars-" + track;
        string BuildCode
        {
            get
            {
                var code = new char[blocks.Length];
                for (int i=0; i<code.Length; i++) code[i] = (char)('1' + blocks[i]);
                return new string(code);
            }
        }

        void LoadPartyProfile()
        {
            for (int i=0; i<assist.Length; i++)
            {
                assist[i] = PlayerPrefs.GetInt(AssistKey(i),1) != 0;
                petIcons[i] = Resources.Load<Texture2D>("UI/Buddy" + i);
                blockIcons[i] = Resources.Load<Texture2D>("UI/Station" + i);
            }
            for (int i=0; i<pets.Length; i++)
                pets[i] = Mathf.Clamp(PlayerPrefs.GetInt(PetKey(i), i >= 6 ? i - 6 : i % 4),-1,3);
            for (int i=0; i<courseStars.Length; i++)
                courseStars[i] = Mathf.Clamp(PlayerPrefs.GetInt(StarsKey(i),0),0,SimRace.PartyCount);
            partyEnabled = PlayerPrefs.GetInt("party-enabled",1) != 0;
            var code = PlayerPrefs.GetString("party-build","");
            if (code.Length == blocks.Length && Array.TrueForAll(code.ToCharArray(),c=>c>='1' && c<='3'))
                for (int i=0; i<blocks.Length; i++) blocks[i] = code[i]-'1';
        }

        void SaveBuild()
        {
            PlayerPrefs.SetInt("party-enabled",partyEnabled ? 1 : 0);
            PlayerPrefs.SetString("party-build",BuildCode);
            PlayerPrefs.Save();
        }

        string AssistLabel(int i) => assist[i] ? "On" : "Off";
        void ToggleAssist(int seat)
        {
            assist[seat] = !assist[seat];
            if (sim!=null && seat<locals.Length) locals[seat].SteeringAssist = assist[seat];
            PlayerPrefs.SetInt(AssistKey(seat),assist[seat] ? 1 : 0);
            PlayerPrefs.Save();
        }

        void RememberStars()
        {
            int best = courseStars[course];
            foreach (var kart in locals) best = Math.Max(best,kart.Stars);
            newStars = best - courseStars[course];
            if (newStars == 0) return;
            courseStars[course] = best;
            PlayerPrefs.SetInt(StarsKey(course),best);
            PlayerPrefs.Save();
        }
    }
}
