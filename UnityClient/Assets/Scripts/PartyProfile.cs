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
        readonly bool[] courseCrowns = new bool[SimRace.CourseCount];
        readonly int[] courseFives = new int[SimRace.CourseCount];
        readonly int[] courseStars = new int[SimRace.CourseCount];
        readonly int[] blocks = SimRace.DefaultPartyLayout;
        readonly Texture2D[] petIcons = new Texture2D[4], blockIcons = new Texture2D[4];
        bool partyEnabled = true;
        int newStars;

        static string AssistKey(int seat) => "party-assist-" + seat;
        static string PetKey(int id) => "party-buddy-" + id;
        static string CrownKey(int track) => "party-crown-" + track;
        static string PawsKey(int track) => "party-paws-" + track;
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
                pets[i] = Mathf.Clamp(PlayerPrefs.GetInt(PetKey(i), (i >= 6 ? i - 6 : i) % 4),-1,3);
            for (int i=0; i<courseStars.Length; i++)
            {
                courseStars[i] = Mathf.Clamp(PlayerPrefs.GetInt(StarsKey(i),0),0,SimRace.PartyCount);
                courseCrowns[i] = PlayerPrefs.GetInt(CrownKey(i),0)==1;
                courseFives[i] = Mathf.Clamp(PlayerPrefs.GetInt(PawsKey(i),0),0,3);
            }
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

        // In Take turns the current family member always drives the solo kart.
        int ProfileSeat(int seat) => TakingTurns ? TurnIndex : seat;
        string AssistLabel(int i) => assist[ProfileSeat(i)] ? "On" : "Off";
        void ToggleAssist(int seat)
        {
            int profile = ProfileSeat(seat);
            assist[profile] = !assist[profile];
            if (room==null && sim!=null && seat<locals.Length) locals[seat].SteeringAssist = assist[profile];
            if (testingTurns) return;
            PlayerPrefs.SetInt(AssistKey(profile),assist[profile] ? 1 : 0);
            PlayerPrefs.Save();
        }

        void RememberStars()
        {
            int high = courseFives[course];
            int best = courseStars[course];
            foreach (var kart in locals)
            {
                if (kart.Finished < 0) continue;
                high = Math.Max(high,kart.HighFives);
                best = Math.Max(best,kart.Stars);
            }
            newStars = best - courseStars[course];
            bool prize = !courseCrowns[course] && Array.Exists(locals,k=>k.Finished>=0 && k.WonCrown);
            if (newStars == 0 && high == courseFives[course] && !prize) return;
            if (prize)
            {
                courseCrowns[course] = true;
                PlayerPrefs.SetInt(CrownKey(course),1);
            }
            courseFives[course] = high;
            PlayerPrefs.SetInt(PawsKey(course),high);
            courseStars[course] = best;
            PlayerPrefs.SetInt(StarsKey(course),best);
            PlayerPrefs.Save();
        }
    }
}
