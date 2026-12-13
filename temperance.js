import { read, save } from "./championship.js";

// Original game dialogue, not historical quotations. The clips are rendered
// offline with a blend of stock Kokoro voices and share the normal effects bus.
export const lines = [
  ["juice", "That better be apple juice!"],
  ["draft", "Draft the kart! Skip the beer!"],
  ["cyclone", "Cyclone Carry’s back!"],
  ["hooch", "No hooch on my highway!"],
  ["cup", "Win the cup! Leave it empty!"],
  ["root", "Root beer gets a pass!"],
  ["arrests", "Thirty arrests! Still faster!"],
  ["dry", "Keep Kansas dry!"],
  ["booze", "Down with booze!"],
];

export function temperanceVoice(mixer, clips) {
  let current;
  return {
    speak(name) {
      const clip = clips[`./temperance/${name}.mp3`];
      if (!clip) return;
      current = mixer.voice(clip);
      current.volume = 0.48;
      current.currentTime = 0;
      current.play().catch(() => {});
    },
    pause() {
      current?.pause();
    },
  };
}

// Move the speaking encounter farther down the course each lap. Shortcuts
// can skip an encounter, so the next visible one can take its place.
const gates = [0.1, 0.33, 0.55];
export function temperanceCalls(voice) {
  let lastLap = -1,
    lastTime = -Infinity,
    text = "";
  return {
    approach(time, progress) {
      const lap = Math.floor(progress);
      if (
        lap <= lastLap ||
        lap >= gates.length ||
        progress - lap < gates[lap] ||
        time - lastTime < 30
      )
        return;
      lastLap = lap;
      lastTime = time;
      // Remember the next clip even after a restart. Never consume the
      // seeded race RNG for a local-only sound or caption.
      const next = read("temperance");
      const index = Number.isInteger(next) && lines[next] ? next : 0;
      const [name, caption] = lines[index];
      save("temperance", (index + 1) % lines.length);
      text = "“" + caption + "”";
      voice?.speak(name);
    },
    caption(time) {
      // Keep the full line readable when boosted past the encounter.
      return time - lastTime < 2.1 ? text : "";
    },
  };
}
