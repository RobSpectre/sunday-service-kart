import { read, save } from "./championship.js";
import { createMixer, songs } from "./music.js";
import { temperanceVoice } from "./temperance.js";

// Keep one mix for the garage, the track, and the victory lap. Zero is a
// deliberate setting. Remember the previous music level for the M shortcut.
const saved = read("audio");
const level = (n, fallback) =>
  Number.isFinite(n) && n >= 0 && n <= 1 ? n : fallback;
const mix = {
  effects: level(saved?.effects, 0.8),
  music: level(saved?.music, 0.66),
  muted: saved?.muted === true,
  restore: level(saved?.restore, 0.66) || 0.66,
};
let mixer, audio;
let intro,
  announcer,
  endCall,
  preview,
  inMenu = false;

function syncIntro() {
  if (inMenu && !preview && !document.hidden) intro?.play();
  else intro?.pause();
}

export function menuMusic(enabled) {
  inMenu = enabled;
  syncIntro();
}

export function openingReady() {
  return (
    !audio ||
    audio.state === "running" ||
    mix.muted ||
    (!mix.effects && !mix.music)
  );
}
export function startOpeningMusic() {
  ensureAudio();
  intro?.rewind();
  menuMusic(true);
}
export function callTitle() {
  if (announcer && audio.state === "running" && mix.effects && !mix.muted)
    endCall = mixer.announce(announcer);
}
export function stopOpeningSound() {
  engine(null);
  endCall?.();
  endCall = null;
}
export async function installIntro(url, voiceUrl) {
  if (!ensureAudio(false)) return;
  // A gamepad can navigate before the browser grants audio playback.
  // Keep listening for a real gesture until the shared context starts.
  const unlock = () => {
    if (audio.state === "running") return;
    audio.resume().catch(() => {});
  };
  const events = ["keydown", "pointerdown", "click"];
  const ready = () => {
    if (audio.state !== "running") return;
    for (const event of events) window.removeEventListener(event, unlock, true);
    audio.removeEventListener("statechange", ready);
  };
  if (audio.state !== "running") {
    for (const event of events) window.addEventListener(event, unlock, true);
    audio.addEventListener("statechange", ready);
  }
  document.addEventListener("visibilitychange", syncIntro);
  fetch(voiceUrl)
    .then((response) => response.arrayBuffer())
    .then((data) => audio.decodeAudioData(data))
    .then((buffer) => {
      announcer = buffer;
    })
    .catch((error) => console.warn("Unable to load the announcer", error));
  try {
    const response = await fetch(url);
    const buffer = await audio.decodeAudioData(await response.arrayBuffer());
    intro = mixer.intro(buffer);
    // Decoding may finish after a quick start or during a track preview.
    syncIntro();
  } catch (error) {
    console.warn("Unable to load the menu theme", error);
  }
}
function ensureAudio(resume = true) {
  if (!window.AudioContext) return;
  if (!mixer) {
    audio = new AudioContext();
    mixer = createMixer(audio, mix);
  }
  if (resume && audio.state === "suspended") audio.resume().catch(() => {});
  return mixer;
}
export function beep(freq, duration) {
  (mixer || ensureAudio())?.beep(freq, duration);
}
export function engine(...args) {
  mixer?.engine(...args);
}
export function raceAudio(where, voiceClips, tracks) {
  ensureAudio();
  return {
    music: mixer?.soundtrack(where, tracks),
    itemCue: mixer?.itemCue,
    voice: where === 1 && mixer ? temperanceVoice(mixer, voiceClips) : null,
    toggleMusic() {
      mix.music = mix.music && !mix.muted ? 0 : mix.restore;
      if (mix.music) mix.muted = false;
      apply();
    },
  };
}
export function updateSoundIcons() {
  const audible = !mix.muted && (mix.effects || mix.music);
  const sound = document.querySelector("#sound");
  sound.innerHTML =
    '<svg width="23" height="23" viewBox="0 0 24 24" fill="white"><path d="M2 9H6L12 4V20L6 15H2Z"/><path stroke="white" stroke-width="2" fill="none" d="' +
    (audible
      ? "M15 8Q19 12 15 16M18 5Q25 12 18 19"
      : "M15 9L22 16M15 16L22 9") +
    '"/></svg>';
  const song = document.querySelector("#song");
  song.textContent = mix.music && !mix.muted ? "♫" : "×";
  song.setAttribute(
    "aria-label",
    mix.music && !mix.muted ? "Mute music" : "Enable music",
  );
}
function apply() {
  if (mix.music) mix.restore = mix.music;
  mixer?.set(mix);
  save("audio", mix);
  updateSoundIcons();
}

// During an online race the actual mix keeps playing behind the menu.
export function soundPanel(dialog, where, online, tracks) {
  const panel = document.createElement("section");
  panel.className = "sound-panel";
  const slider = (channel, name) => {
    const pct = Math.round(100 * mix[channel]);
    return `<label for="${channel}Volume">${name}</label>
      <input type="range" id="${channel}Volume" min="0" max="100" step="1" value="${pct}">
      <output for="${channel}Volume">${pct}%</output>`;
  };
  panel.innerHTML = `${slider("music", "Music")}${slider("effects", "Effects")}
    <div class="mix-options"><label><input id="muteAll" type="checkbox"> Mute all</label>
    ${online ? "" : '<button type="button" id="listen"></button>'}</div>`;
  dialog.querySelector("div").prepend(panel);
  const mute = panel.querySelector("#muteAll");
  mute.checked = mix.muted;
  mute.onchange = () => {
    ensureAudio();
    mix.muted = mute.checked;
    apply();
    if (!mix.muted) beep();
  };
  for (const key of ["music", "effects"]) {
    const input = panel.querySelector("#" + key + "Volume");
    const paint = () => {
      const label = input.value + "%";
      input.style.setProperty("--volume", label);
      input.nextElementSibling.value = label;
      input.setAttribute("aria-valuetext", label);
    };
    paint();
    input.oninput = () => {
      ensureAudio();
      mix[key] = input.valueAsNumber / 100;
      paint();
      apply();
    };
    if (key === "effects") input.onchange = () => beep(660, 0.19);
  }
  const listen = panel.querySelector("#listen");
  if (!listen) return;
  function stopPreview() {
    preview?.dispose();
    preview = null;
    syncIntro();
  }
  const { title, artist } = songs[where];
  listen.textContent = "▶ " + title;
  listen.title = title + " · " + artist;
  listen.onclick = () => {
    if (preview) {
      stopPreview();
      listen.textContent = "▶ " + title;
    } else {
      preview = ensureAudio()?.soundtrack(where, tracks);
      syncIntro();
      preview?.play();
      listen.textContent = "■ Stop preview";
    }
  };
  dialog.addEventListener("close", stopPreview, { once: true });
}
