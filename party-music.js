import { loopPlayer, soundtrack } from "./music.js";
import title from "./intro.mp3?url";
import { cloudCarnival, isGrandPrix, pumpkinParade } from "./catalog.js";

// Without an MP3 decoder the Grand Prix plays one of the synthesized scores.
const grandPrixScores = { 22: 9, 23: 5, 24: 6, 25: 10, 26: 11 };

// Bundle only local music. The original announcer and voice clips are not
// imported. Leave decoding to the player so only the current song is live.
const tracks = import.meta.glob("./soundtrack/*.mp3", { eager: true, query: "?url", import: "default" });
const encores = import.meta.glob("./UnityClient/LegacyAudio/Encores/*.mp3",
  { eager: true, query: "?url", import: "default" });

export function partyMusic(audio, bus) {
  const visited = new Set();
  // Keep saved volume, race tracks and effects independent of the title mix.
  const titleBus = audio.createGain();
  titleBus.gain.value = .4;
  titleBus.connect(bus);
  let current, grandPrix = false, menu = false;
  return {
    menu() {
      if (menu) return;
      current?.dispose();
      current = loopPlayer(audio, titleBus);
      current.cue(title);
      current.play();
      menu = true;
    },
    queue(course) {
      current?.dispose();
      menu = false;
      const id = course === cloudCarnival ? 2 : course === pumpkinParade ? 8 : grandPrixScores[course] ?? course;
      grandPrix = isGrandPrix(course);
      // Each Grand Prix course has two takes of its own song.
      const file = grandPrix ? course : id;
      const main = tracks["./soundtrack/" + file + ".mp3"];
      const alt = encores["./UnityClient/LegacyAudio/Encores/" + file + ".mp3"];
      const key = "./soundtrack/" + id + ".mp3";
      const useEncore = alt && !visited.has(course);
      if (useEncore) visited.add(course);
      else visited.delete(course);
      current = soundtrack(audio, id, bus, { ...tracks, [key]: useEncore ? alt : main });
    },
    start() { current?.play(); },
    pause() { current?.pause(); },
    victory() {
      if (!grandPrix) return current?.victory?.();
      current.dispose();
      current = loopPlayer(audio, bus);
      current.cue(tracks["./soundtrack/gp-finish.mp3"]);
      current.play();
    },
  };
}
