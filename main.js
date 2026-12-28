import { openItemGuide } from "./item-guide.js";
import "./item-guide.css";
import { openKeys, keyName } from "./keyboard.js";
import { onlineMenu } from "./party-online.js";
import { loadPeanutVoice } from "./peanut-voice.js";
import peanutClip from "./UnityClient/Assets/Resources/Toasty.mp3?url";
import { opening } from "./party-intro.js";
import "@fontsource/luckiest-guy/latin-400.css";
import "@fontsource/bungee/latin-400.css";
import "@fontsource/barlow-condensed/latin-900.css";
import "@fontsource/barlow-condensed/latin-800.css";
import "@fontsource/barlow/latin-600.css";
import "@fontsource/barlow/latin-800.css";
import "@fontsource/racing-sans-one/latin-400.css";
import "./style.css";
import "./arcade.css";
import "./minimap.css";
import "./race-hud.css";
import "./split-view.css";
import "./party.css";
import "./foot-hud.css";
import "./tricks.css";
import * as T from "three";
import { names, colors, vehicle, startingGrid, crew, regulars, cars, classHandling, MPS_PER_MPH } from "./models.js";
import { ratingNames, ratings } from "./kart-ratings.js";
import { engineClasses, engineClass } from "./engine-class.js";
import { localCircuits as circuits, localCups as cups, localVenues as venues,
  cloudCarnival, pumpkinParade, grandPrix } from "./catalog.js";
import { read, save, clock } from "./championship.js";
import { getLayout, installGamepad, isControllerEvent } from "./gamepad.js";
import { footHelp, pedalHelp } from "./controls.js";
import { splitSetup } from "./split-setup.js";
import { createMixer } from "./race-sound.js";
import { partyMusic } from "./party-music.js";
import { play } from "./race.js";
import { paintHelp } from "./paint-hud.js";
import { profile, setAssist, setClass, lapKey, recordStars, hasCrown } from "./party-profile.js";
import { openClub, refreshClub } from "./clubhouse.js";
import { assistToggle } from "./assist-toggle.js";
import { graphicsButton, graphicsMode, graphicsTier, hardware } from "./race-graphics.js";
import { lapPace } from "./lap-pace.js";
import { familyRound, showTurn } from "./turns.js";
import "./turns.css";
import sheet from "./circuit-art.webp?inline";

const $ = selector => document.querySelector(selector);
const modal = $("dialog");
// Paused race controls capture the whole race. Release them before a
// handoff. A new dialog may already have opened by the time close fires.
modal.addEventListener("close", () => {
  if (modal.open) return;
  $("#itemGuide")?.close();
  modal.oncancel = null;
  $("dialog > div").replaceChildren();
  $("dialog footer").replaceChildren();
});
const tracks = cups.flatMap(cup => cup.tracks);
const images = import.meta.glob("./UnityClient/Assets/Resources/UI/{Build,Car,Driver,Buddy,Station,CloudCarnival,PumpkinParade,Monaco,Spa,Shanghai,Suzuka,Interlagos,Prize}*.png", {
  eager: true, query: "?inline", import: "default",
});
const image = (kind, id) => images[`./UnityClient/Assets/Resources/UI/${kind}${id}.png`];
const bonusArt = {
  [cloudCarnival]: image("CloudCarnival", ""),
  [pumpkinParade]: image("PumpkinParade", ""),
  ...Object.fromEntries(["Monaco", "Spa", "Shanghai", "Suzuka", "Interlagos"].map((name, i) =>
    [grandPrix.tracks[i], image(name, "")])),
};
document.documentElement.style.setProperty("--sheet", "url(" + sheet + ")");
const models = [];
let lineup = crew, who = crew[0], where = cloudCarnival, game, renderer, audio, mixer, savedSplit;
let loading = false, muted = read("party.mute") === true, silent = false;
let music;
const savedVolume = read("party.music");
let volume = [0, .25, .5, .75, 1].includes(savedVolume) ? savedVolume : .5;
let lastVolume = volume || .5;
function musicButton() {
  const b = $("dialog .music-level");
  if (!b) return;
  b.textContent = volume ? "Music · " + Math.round(volume * 100) + "%" : "Music off";
  b.onclick = () => setMusic(volume >= 1 ? 0 : volume + .25);
}
function setMusic(level) {
  volume = level;
  if (level) lastVolume = level;
  save("party.music", volume);
  mixer?.set({ music: volume });
  musicButton();
  beep(0);
}
window.addEventListener("keydown", event => {
  if (event.code === "KeyM" && !event.repeat && !event.ctrlKey && !event.metaKey && !event.altKey &&
      event.target?.tagName !== "INPUT") setMusic(volume ? 0 : lastVolume);
}, true);
function beep(...args) {
  if (!mixer && !silent && window.AudioContext) {
    try {
      audio = new AudioContext();
      mixer = createMixer(audio, { muted, effects: 0.7, music: volume });
      loadPeanutVoice(audio, mixer.effects, peanutClip);
      music = partyMusic(audio, mixer.music);
      if (!loading && !game) music.menu();
    } catch {
      // An unavailable audio output must never strand the loading screen.
      silent = true;
      audio?.close?.().catch(() => {});
    }
  }
  mixer?.beep(...args);
}
function updateMute() {
  $("#mute").textContent = muted ? "Sound off" : "Sound on";
  $("#mute").ariaLabel = muted ? "Turn sound on" : "Mute sound";
  mixer?.set({ muted });
}
$("#mute").onclick = () => {
  muted = !muted;
  save("party.mute", muted);
  updateMute();
  beep();
};
updateMute();
// Let the first interaction unlock browser audio even on a silent menu item.
window.addEventListener("pointerdown", () => beep(0), { once: true });

// The map and split-screen picker use portraits in stable driver ID order.
names.forEach((name, id) => {
  const img = new Image();
  img.alt = name;
  img.src = image("Driver", id);
  $("#drivers").append(img);
});
function choose(id) {
  who = id;
  for (const button of $(".lineup").children)
    button.setAttribute("aria-pressed", Number(button.value) === id);
}
function displayLineup() {
  $(".lineup").replaceChildren();
  for (const id of lineup) {
    const b = document.createElement("button");
    b.value = id;
    b.style.setProperty("--paint", "#" + colors[id].toString(16).padStart(6, "0"));
    b.innerHTML = `<img alt="" src="${image("Build",id)}"><span>${names[id]}</span>`;
    b.onclick = () => { choose(id); beep(); };
    $(".lineup").append(b);
  }
  $("#more").textContent = lineup === crew ? "More drivers" : "Costume crew";
  choose(who);
  refreshClub(image, where);
}
$("#more").onclick = () => {
  lineup = lineup === crew ? regulars : crew;
  who = lineup[0];
  displayLineup();
  beep();
};
function artwork(el, id) {
  const { cup, round } = circuits[id];
  const shot = el.matches(".shot") ? el : el.querySelector(".shot");
  const art = bonusArt[id];
  shot.style.backgroundImage = art ? "url(" + art + ")" : "";
  shot.style.backgroundSize = art ? "cover" : "";
  shot.style.backgroundPosition = art ? "center" : "";
  el.style.setProperty("--sx", cup * 50 + "%");
  el.style.setProperty("--sy", (round * 100) / 3 + "%");
}
function course(delta = 0) {
  where = tracks[(tracks.indexOf(where) + delta + tracks.length) % tracks.length];
  const picker = $("dialog .course");
  if (picker) {
    picker.querySelector("b").textContent = venues[where];
    artwork(picker, where);
    const best = lapPace(lapKey(where, profile.enabled ? profile.build : null)).best;
    $("#courseBest").textContent = best ? "Your best · " + clock(best) : "Set your first time!";
  }
  refreshClub(image, where);
  if (delta) beep(405);
}
displayLineup();
course();

function show(title, html, actions) {
  $("dialog h2").textContent = title;
  $("dialog > div").innerHTML = html;
  const footer = $("dialog footer");
  footer.replaceChildren();
  for (const [text, action] of Object.entries(actions)) {
    const button = document.createElement("button");
    button.textContent = text;
    button.onclick = () => { modal.close(); action(); };
    footer.append(button);
  }
  modal.oncancel = event => { event.preventDefault(); footer.firstChild.click(); };
  modal.showModal();
}
function bindSteering() {
  assistToggle($("#assist"), 0, profile.assist[0], setAssist);
}
function displayClass() {
  $("#engineCC b").textContent = profile.cc + "cc";
}
function pickClass(cc) {
  setClass(cc);
  displayClass();
  beep(430 + cc);
}
displayClass();
function chooseEngine(next, back = () => {}, room="") {
  const choices = engineClasses.map(({ cc, name }) => {
    const mph = Math.round(classHandling(cc)[who][0] / MPS_PER_MPH);
    return `<button data-cc="${cc}" aria-pressed="${cc === profile.cc}">
      <b>${cc}cc</b><span>${name}</span><small>${mph} mph</small></button>`;
  });
  show(room || "Choose an engine", `<p>${names[who]}'s top speed · 3 laps</p>
    <div class="engines">${choices.join("")}</div>`, { Back: back });
  for (const button of modal.querySelectorAll("[data-cc]")) {
    button.onclick = () => {
      modal.close();
      pickClass(Number(button.dataset.cc));
      next();
    };
  }
  $(".engines [aria-pressed=true]").focus();
}

function raceSetup(go, label = "Race!", back, room="", circuit=false) {
  const engines = () => chooseEngine(courses, back, room);
  function courses() {
    if(circuit) {
      show(room, `<p>Choose a cup · ${profile.cc}cc</p><div class="cups-online">${cups.map((cup,i)=>
        `<button data-cup="${i}">${cup.name} <small>· ${cup.tracks.length} races</small></button>`).join("")}</div>`,{Back:engines});
      for(const button of modal.querySelectorAll("[data-cup]"))button.onclick=()=>{
        modal.close();
        go(cups[Number(button.dataset.cup)].tracks[0],profile.cc);
      };
      return;
    }
    show(room || "Choose a course", `<p>${profile.cc}cc ${engineClass(profile.cc).name} · 3 laps</p>
      <div class="course">
        <button id="prev" aria-label="Previous course">‹</button>
        <div class="shot"></div>
        <span aria-live="polite"><b></b><small id="courseBest"></small><small id="courseStars"></small></span>
        <button id="next" aria-label="Next course">›</button>
      </div>
      <button id="start">${label} <i aria-hidden="true">▶</i></button>`, { Back: engines });
    $("#prev").onclick = () => course(-1);
    $("#next").onclick = () => course(1);
    $("#start").onclick = () => { modal.close(); go(where, profile.cc); };
    course();
    $("#start").focus({ preventScroll: true });
  }
  engines();
}
$("#engineCC").onclick = () => raceSetup(() => start());

modal.addEventListener("keydown", event => {
  if (!["ArrowUp","ArrowLeft","ArrowDown","ArrowRight"].includes(event.code)) return;
  const step = ["ArrowLeft","ArrowUp"].includes(event.code) ? -1 : 1;
  const choices = [...modal.querySelectorAll(".engines button")];
  if (choices.length) {
    const i = choices.indexOf(document.activeElement);
    choices[(i + step + choices.length) % choices.length].focus();
  } else if (modal.querySelector(".course")) {
    course(step);
    $("#start").focus({ preventScroll: true });
  } else return;
  event.preventDefault();
});

// In the browser each driver starts in their signature car. Let players
// compare rides without losing their chosen driver until they confirm.
// Keep the same scale across classes, using the strongest kart per stat.
function kartStats(id) {
  const stats=classHandling(profile.cc)[id];
  const row=(value,i)=>{
    const unit=i===0 ? Math.round(stats[0]/MPS_PER_MPH)+" mph" : Math.round(value*10);
    return `<div><span>${ratingNames[i]}</span><i><b style="width:${Math.round(value*100)}%"></b></i><strong>${unit}</strong></div>`;
  };
  show(cars[id],`<section class="kart-stats">
    <figure><img alt="" src="${image("Car",id)}"><figcaption>${names[id]} · ${stats[5]}<br>${profile.cc}cc ${engineClass(profile.cc).name}</figcaption></figure>
    <div>${ratings(id).map(row).join("")}</div></section>`,{
      Back:()=>{}, Previous:()=>kartStats((id+names.length-1)%names.length),
      Next:()=>kartStats((id+1)%names.length),
      Pick:()=>{who=id;lineup=crew.includes(id)?crew:regulars;displayLineup();beep();}
    });
}
$("#kartStats").onclick=()=>kartStats(who);
$("#items").onclick = () => openItemGuide();
modal.addEventListener("keydown", event => {
  if (event.code !== "KeyI" || event.repeat || event.altKey || event.ctrlKey || event.metaKey ||
      !modal.querySelector(".open-guide") || event.target.matches("input, textarea, select")) return;
  event.preventDefault();
  event.stopPropagation();
  openItemGuide(game?.guideContext);
});
modal.addEventListener("click", event => {
  if (event.target.closest(".open-guide")) openItemGuide(game?.guideContext);
});
bindSteering();
$("#club").onclick = () => {
  beep();
  openClub({ show, image, artwork, who, beep, onDone(id) {
    if (Number.isInteger(id)) where = id;
    course();
    $("#engineCC").focus({ preventScroll: true });
  } });
};
$("#controller").onclick = () => {
  show("How to play",
  `${pedalHelp()}
  <button class="open-guide" aria-haspopup="dialog">Item guide</button><button class="bind-keys">Rebind keys</button><button id="soloAssist"></button>
  <button class="graphics"></button><button class="music-level"></button>
  <p><b>Steer</b> with ${keyName("KeyA")} and ${keyName("KeyD")}, the arrows or a controller stick.</p>
  <p>Choose your <b>engine</b> with C or View, then pick a course. Race three laps!</p>
  <p>Choose <b>Kart stats</b> or press K to compare rides.</p>
  <p>Use items or paint with <b>${keyName("ControlLeft")}</b> or ${getLayout() === "classic" ? "B" : "LT"}. Switch steering assist off to explore. Press ${keyName("KeyR")} to return to the road.</p>
  ${paintHelp()}
  ${footHelp()}
  <p>Press O for Online. Give the code to friends using the same browser edition.</p>
  <p>Use Play together to race side by side or take turns with one controller.</p>
  <p>Tap ${keyName("Space")} to hop. Hold it through a turn and release for a turbo. Press Esc to pause.</p>
  <p>Steer over the three glowing paw prints for high fives. Try for all three in one race!</p>
  <p>Press B on the keyboard or X on a controller for the Clubhouse. Build a lap, choose a buddy and collect six stars!</p>`,
  { "Got it": () => {} });
  $(".bind-keys").onclick = () => openKeys();
  assistToggle($("#soloAssist"), 0, profile.assist[0], (i, on) => { setAssist(i, on); bindSteering(); });
  graphicsButton($("dialog .graphics"));
  musicButton();
};
$("#splitScreen").onclick = () => chooseEngine(localSetup, bindSteering);
function localSetup() {
  splitSetup({
    show, artwork, who, where, saved: savedSplit, back: () => $("#splitScreen").click(),
    race(setup) {
      modal.close();
      savedSplit = setup;
      where = setup.where;
      course();
      if (setup.turns) ready(familyRound(setup));
      else start(setup);
    },
  });
}

const shadow = document.createElement("canvas");
shadow.width = shadow.height = 128;
const ctx = shadow.getContext("2d"),
  gr = ctx.createRadialGradient(64, 64, 1, 64, 64, 64);
gr.addColorStop(0, "#090821ee");
gr.addColorStop(0.69, "#080a24ab");
gr.addColorStop(1, "#0b0c2000");
ctx.fillStyle = gr;
ctx.fillRect(0, 0, 128, 128);
const shade = new T.Mesh(
  new T.PlaneGeometry(5.4, 5.7),
  new T.MeshBasicMaterial({
    map: new T.CanvasTexture(shadow),
    transparent: true,
    depthWrite: false,
  }),
);
shade.rotation.x = -Math.PI / 2;

function getRenderer(seats = 1) {
    if (renderer?.getContext().isContextLost()) {
      renderer.domElement.remove();
      renderer.dispose();
      renderer = null;
    }
    if (!renderer) {
      const tier = graphicsTier(graphicsMode(), hardware(), seats);
      const canvas = document.createElement("canvas");
      const context = canvas.getContext("webgl2", { antialias: tier !== "Performance", alpha: true });
      if (!context) throw new Error("WebGL 2 unavailable");
      renderer = new T.WebGLRenderer({ canvas, context });
    }
    return renderer;
}
$("#partyOnline").onclick = () => {
  beep();
  onlineMenu({show, who, where, raceSetup, options(){
    $(".bind-keys").onclick=()=>openKeys();
    musicButton();
    graphicsButton($("dialog .graphics"));
    assistToggle($("#roomAssist"),0,profile.assist[0],setAssist);
  }, cc:profile.cc, image, plan:profile.enabled ? profile.build.slice() : null,
    start(net) {
      where = net.where;
      course();
      start(null, null, net);
    }, clear:home});
};
function home() {
  game?.dispose();
  game = null;
  music?.menu();
  $("#race").hidden = true;
  $("main").hidden = false;
  bindSteering();
  refreshClub(image, where);
}
function ready(round) {
  home();
  showTurn({ show, round, image, go: () => start(null, round), home, beep });
}
async function start(split, round, network) {
  if (loading) return;
  loading = true;
  beep(735, 0.24);
  artwork($("#loading"), where);
  // Room speed belongs to this race only. Keep the family's local choice.
  const cc = network?.cc ?? profile.cc;
  $("#loadingInfo").innerHTML = `<b>${venues[where]}</b><small>${cc}cc · 3 laps</small>`;
  const layout = network ? network.layout : profile.enabled ? profile.build : [];
  $("#loadingBlocks").innerHTML = layout.length
    ? layout.map(id => `<img alt="" src="${image("Station",id)}">`).join("") : "";
  $("#loading").hidden = false;
  $("main").hidden = true;
  await new Promise(resolve => setTimeout(resolve, 70));
  game?.dispose();
  game = null;
  try {
    if (network && !network.active()) return;
    $("#race").dataset.course = venues[where];
    getRenderer(split?.drivers.length ?? 1);
    // Construct only the karts that make this starting grid.
    const turn = round?.seat;
    const seats = network?.localIds ?? split?.drivers ?? [round ? round.drivers[turn] : who];
    const random = network?.random ?? round?.pace() ?? Math.random;
    const grid = startingGrid(network?.grid ?? seats, Math.floor(random() * regulars.length));
    for (const id of grid)
      models[id] ??= vehicle(id);
    $("#race").hidden = false;
    $("#race").append(renderer.domElement);
    const plan = layout.length ? layout.slice() : null;
    const key = lapKey(where, plan, cc);
    const pace = split || network ? null : lapPace(key);
    music?.queue(where);
    game = play({
      renderer, who: seats[0], where, cc, models, shade, beep,
      engine: mixer?.engine, music, musicButton, split, show, network, home:network?.leave ?? home, best: pace?.best, plan,
      crowned: hasCrown(where),
      pace,
      nextCourse: round || network ? null : () => { if (!loading) { course(1); start(split); } },
      buddies: seats.map(id => profile.buddies[id]),
      steering: profile.assist, onSteering: setAssist, firstSeat: turn,
      random, grid,
      replayLabel: round ? (turn + 1 === round.drivers.length ? "See results" : "Next player") : undefined,
      start: () => {
        if (network) return;
        else if (round && round.seat !== turn) ready(round);
        else start(split, round);
      },
      onFinish({driverTime, scores, place}) {
        if (round) round.finish({ ...scores[0], time: driverTime, place });
        pace?.finish(driverTime);
        return plan ? recordStars(where, scores.filter(s=>Number.isFinite(s.time))) : 0;
      },
    });
    network?.ready();
  } catch (error) {
    if (network) network.leave(); else home();
    if (error.message === "WebGL 2 unavailable") {
      show("Graphics unavailable", "<p>This browser couldn't start WebGL 2. Enable hardware acceleration or try the desktop game.</p>", { Back: () => {} });
      return;
    }
    console.error(error);
    show("Pit stop", "<p>This race could not load. Try another course or a browser with WebGL 2.</p>", { Back: () => {} });
  } finally {
    $("#loading").hidden = true;
    loading = false;
  }
}
window.addEventListener("keydown", event => {
  // One press per button, even if Enter is still down when a handoff opens.
  if (event.repeat && event.key === "Enter" && event.target?.tagName === "BUTTON") {
    event.preventDefault();
    return;
  }
  if ($("main").hidden || modal.open || game || loading || event.altKey || event.ctrlKey || event.metaKey) return;
  const { code } = event;
  if (code === "Enter" || code === "Space") {
    if (event.target.tagName === "BUTTON" && !isControllerEvent(event) &&
        !event.target.closest(".lineup [aria-pressed=true]")) return;
    if (!event.repeat) $("#engineCC").click();
  } else if (["ArrowLeft","KeyA","ArrowRight","KeyD"].includes(code)) {
    const step = code === "ArrowLeft" || code === "KeyA" ? -1 : 1;
    choose(lineup[(lineup.indexOf(who) + step + lineup.length) % lineup.length]);
    beep();
  } else if (code === "KeyQ") $("#more").click();
  else if (code === "KeyC" && !event.repeat) $("#engineCC").click();
  else if (code === "KeyI" && !event.repeat) $("#items").click();
  else if (code === "KeyK" && !event.repeat) $("#kartStats").click();
  else if (code === "KeyE") $("#splitScreen").click();
  else if (code === "KeyO" && !event.repeat) $("#partyOnline").click();
  else if (code === "KeyB" && !event.repeat) $("#club").click();
  else return;
  event.preventDefault();
});
installGamepad(() => game?.pause());

opening(getRenderer, shade);
