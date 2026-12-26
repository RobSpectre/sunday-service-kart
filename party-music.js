import { loopPlayer, soundtrack } from "./music.js";
import title from "./intro.mp3?url";
import { cloudCarnival, pumpkinParade } from "./catalog.js";

const grandPrixSongs = { 22: 9, 23: 5, 24: 6, 25: 10, 26: 11 };

// Bundle only local music. The original announcer and voice clips are not
// imported. Leave decoding to the player so only the current song is live.
const tracks = import.meta.glob("./soundtrack/*.mp3", { eager: true, query: "?url", import: "default" });
const encores = import.meta.glob("./UnityClient/LegacyAudio/Encores/*.mp3",
  { eager: true, query: "?url", import: "default" });

export function partyMusic(audio, bus) {
  const visited = new Set();
  let current, menu = false;
  return {
    menu() {
      if (menu) return;
      current?.dispose();
      current = loopPlayer(audio, bus);
      current.cue(title);
      current.play();
      menu = true;
    },
    queue(course) {
      current?.dispose();
      menu = false;
      const id = course === cloudCarnival ? 2 : course === pumpkinParade ? 8 : grandPrixSongs[course] ?? course;
      const alt = encores["./UnityClient/LegacyAudio/Encores/" + id + ".mp3"];
      const key = "./soundtrack/" + id + ".mp3";
      const useEncore = alt && !visited.has(course);
      if (useEncore) visited.add(course);
      else visited.delete(course);
      current = soundtrack(audio, id, bus, useEncore ? { ...tracks, [key]: alt } : tracks);
    },
    start() { current?.play(); },
    pause() { current?.pause(); },
    victory() { current?.victory?.(); },
  };
}
