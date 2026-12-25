using System;
using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // Move the one player window, including every split-screen view and the HUD.
    // Activating extra Unity displays would create separate rendering surfaces.
    sealed class DisplayOutput
    {
        const string Preference = "game-display";
        readonly List<DisplayInfo> screens = new List<DisplayInfo>();
        int current = -1;
        float nextRefresh, deadline;
        AsyncOperation move;
        string destination, warning;
        bool remember;

        public string Label { get; private set; } = "System default";
        public string Name { get; private set; }
        public string SizeLabel => Screen.fullScreen ? "Full screen" : Screen.width+"×"+Screen.height;
        // Some desktops struggle to present a large window even with light
        // scenery. Keep the monitor's own display mode and refresh rate.
        static readonly int[] widths={960,1280,1600,1920,2560};
        public void CycleSize(int dir)
        {
            if(move!=null)return;
            Refresh();
            var desktop=Screen.currentResolution;
            int w=current<0 ? desktop.width : screens[current].width;
            int h=current<0 ? desktop.height : screens[current].height;
            int workW=current<0 ? w : screens[current].workArea.width;
            int workH=current<0 ? h : screens[current].workArea.height;
            int limit=Math.Min(workW-16,(workH-60)*16/9);
            int chosen=0;
            foreach(int width in widths)
            {
                if(width>limit)break;
                if(dir>0 && (Screen.fullScreen || width>Screen.width)){chosen=width;break;}
                if(dir<0 && (Screen.fullScreen || width<Screen.width))chosen=width;
            }
            if(chosen>0)Screen.SetResolution(chosen,chosen*9/16,FullScreenMode.Windowed);
            else if(w>0 && h>0)Screen.SetResolution(w,h,FullScreenMode.FullScreenWindow);
        }
        public string Hint => move != null ? "Moving game window…" :
            warning ?? (current < 0 ? "The system manages your display" :
            screens.Count == 1 ? "One screen detected" :
            "Left / right to move the game to another screen");

        // Unity can reorder the list after a disconnect. Match the name first
        // and distinguish identical monitor names by their order within that group.
        string Key(int index)
        {
            string name = screens[index].name;
            int occurrence = 0;
            for (int i = 0; i < index; i++)
                if (screens[i].name == name) occurrence++;
            return occurrence + "/" + name;
        }

        public void Restore(string[] args)
        {
            // Respect Unity's explicit one-launch monitor override.
            if (Array.IndexOf(args, "-monitor") >= 0 || !PlayerPrefs.HasKey(Preference)) return;
            Refresh();
            if (current < 0 || screens.Count < 2) return;
            string saved = PlayerPrefs.GetString(Preference);
            for (int i = 0; i < screens.Count; i++)
                if (Key(i) == saved)
                {
                    if (i != current) Move(i, false);
                    return;
                }
            // Leave a missing display's preference intact for the next launch.
        }

        public void Refresh()
        {
            nextRefresh = Time.unscaledTime + 1;
            screens.Clear();
            current = -1;
            Name = "All players share the same screen";
            Label = "System default";
#if UNITY_STANDALONE && !UNITY_EDITOR
            try
            {
                Screen.GetDisplayLayout(screens);
                current = screens.IndexOf(Screen.mainWindowDisplayInfo);
                if (current < 0) return;
                var display = screens[current];
                if (!string.IsNullOrWhiteSpace(display.name)) Name = display.name;
                Label = (current+1) + " / " + screens.Count + "   " + display.width + "×" + display.height;
            }
            catch (Exception)
            {
                // Some desktop environments cannot enumerate physical displays.
                screens.Clear();
                current = -1;
            }
#endif
        }

        public void Cycle(int direction)
        {
            if (move != null) return;
            warning = null;
            Refresh();
            if (screens.Count < 2 || current < 0) return;
            Move((current + direction + screens.Count) % screens.Count, true);
        }

        void Move(int index, bool save)
        {
            var target = screens[index];
            var area = target.workArea;
            var position = Screen.fullScreen ? Vector2Int.zero : new Vector2Int(
                area.x + Math.Max(0, (area.width - Screen.width) / 2),
                area.y + Math.Max(0, (area.height - Screen.height) / 2));
            destination = Key(index);
            remember = save;
            deadline = Time.unscaledTime + 5;
            try { move = Screen.MoveMainWindowTo(target, position); }
            catch (Exception e) { Debug.LogWarning("Display change failed. " + e.Message); }
            if (move == null) warning = "Couldn't move to that screen";
        }

        public void Update(bool inOptions)
        {
            if (move == null)
            {
                if (inOptions && Time.unscaledTime >= nextRefresh) Refresh();
                return;
            }
            if (!move.isDone && Time.unscaledTime < deadline) return;
            Refresh();
            if (current >= 0 && Key(current) == destination)
            {
                if (remember)
                {
                    PlayerPrefs.SetString(Preference, destination);
                    PlayerPrefs.Save();
                }
            }
            else warning = "Couldn't move to that screen";
            move = null;
        }
    }
}
