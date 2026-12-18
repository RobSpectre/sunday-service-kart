import { songs } from "./music.js";
import {
  beep,
  engine,
  installIntro,
  menuMusic,
  raceAudio,
  soundPanel,
  updateSoundIcons,
} from "./sound.js";
import "@fontsource/luckiest-guy/latin-400.css";
import "@fontsource/bungee/latin-400.css";
import "@fontsource/alfa-slab-one/latin-400.css";
import "@fontsource/chakra-petch/latin-700-italic.css";
import "@fontsource/barlow-condensed/latin-900.css";
import "@fontsource/barlow-condensed/latin-800.css";
import "@fontsource/barlow/latin-600.css";
import "@fontsource/barlow/latin-800.css";
import "@fontsource/racing-sans-one/latin-400.css";
import * as T from "three";
import {
  names,
  cars,
  colors,
  handling,
  driver,
  vehicle,
  MPS_PER_MPH,
} from "./models";
import backdrop from "./sunset.webp?inline";
import sheet from "./circuit-art.webp?inline";
import introUrl from "./intro.mp3?url";
import voiceUrl from "./announcer.mp3?inline";
import { openingSequence } from "./opening.js";
import { cups, circuits, venues } from "./catalog.js";
import { championship, clock, save, read } from "./championship.js";
import { timeTrial } from "./trial.js";
import { badge } from "./badges.js";
import "./style.css";
import "./arcade.css";
import "./items.css";
import { play } from "./race";
import { joinSplit } from "./split-room.js";
import {
  courseOptions,
  splitSetup,
  splitLink,
  splitFromLink,
} from "./split-setup.js";
import "./split-view.css";
const $ = (s) => document.querySelector(s);
const renderer = new T.WebGLRenderer({ alpha: true, antialias: true });
const canvas = renderer.domElement;
import { courseMap, courseCurve } from "./courses.js";
import { installGamepad, padActive } from "./gamepad.js";
import { refreshController, controllerPanel } from "./controls.js";
import "./controls.css";
import "./minimap.css";
import "./race-hud.css";
import { itemIcons } from "./pickups.js";
const voiceClips = import.meta.glob("./temperance/*.mp3", {
  eager: true,
  query: "?inline",
  import: "default",
});
const raceTracks = import.meta.glob("./soundtrack/*.mp3", {
  eager: true,
  query: "?url",
  import: "default",
});
const modes = ["Single race", "Grand Prix", "Time trial"];
let mode = 0,
  grandPrix = null,
  loading = false,
  moveGarage = 0;
// Keep both records and ghosts from the old, faster movement model on disk.
const bestKey = () => (mode === 2 ? "trial." : "race.") + "pace90." + where;
const modeHelp = [
  "Race five rivals on any course.",
  "Four races. One trophy. Every finish counts.",
  "Chase your best ghost with three cider boosts.",
];
function artwork(el, id) {
  const { cup, round } = circuits[id];
  el.style.setProperty("--sx", cup * 50 + "%");
  el.style.setProperty("--sy", (round * 100) / 3 + "%");
}
document.documentElement.style.setProperty("--sheet", "url(" + sheet + ")");
let who = 0,
  where = 0,
  game;
updateSoundIcons();
installIntro(introUrl, voiceUrl);
$("#sound").onclick = () => show("Sound check", "", { Done: () => {} }, "menu");
const scene = new T.Scene(),
  cam = new T.PerspectiveCamera(28, 1, 0.01, 80);
const light = new T.DirectionalLight(0xfff5dc, 2.15);
light.position.set(-4, 8, 5);
scene.add(light, new T.HemisphereLight(0xffffff, 0xcdbeba, 1.94));
renderer.setSize(360, 385);
cam.position.set(0.77, 0.22, 4.61);
cam.lookAt(0, 0.173, 0);
function option(id, index, html, color) {
  const el = document.createElement("button");
  el.innerHTML = html;
  el.style.setProperty("--color", color);
  el.onclick = () => {
    if (id === "drivers") who = index;
    else where = index;
    beep(420 + index * 69);
    preview();
  };
  $("#" + id).append(el);
}
names.forEach((n, i) => {
  const a = driver(i);
  scene.add(a);
  renderer.render(scene, cam);
  scene.remove(a);
  option(
    "drivers",
    i,
    `<img alt="" src="${canvas.toDataURL()}"><span><b>${n}</b><small>${cars[i]}</small></span>`,
    "#" + colors[i].toString(16),
  );
});
for (const [i, b] of [...$("#modes").children].entries())
  b.onclick = () => chooseMode(i);
function chooseMode(i) {
  mode = i;
  beep(480 + mode * 110);
  preview();
}
function selectCup(i) {
  where = cups[i].tracks[0];
  beep(400 + i * 135);
  preview();
}
for (const [i, c] of cups.entries()) {
  const b = document.createElement("button");
  b.style.setProperty("--tone", c.color);
  b.innerHTML = badge(i) + "<span>" + c.name + "</span><i></i>";
  b.onclick = () => selectCup(i);
  $("#cups").append(b);
}
for (const { name, id, round } of circuits) {
  option(
    "tracks",
    id,
    '<div class="shot"></div><span><i>0' +
      (round + 1) +
      "</i><b>" +
      name +
      "</b></span>",
  );
  artwork($("#tracks").lastChild, id);
}
// Canvas decals are rasterised once, so wait for the two sign faces first.
await Promise.allSettled(
  ["400 76px Bungee", '400 74px "Alfa Slab One"'].map((font) =>
    document.fonts.load(font),
  ),
);
const models = names.map((_, i) => vehicle(i));
const rim = new T.DirectionalLight(0xffe3bb, 2.6);
rim.position.set(3, 4, -6);
scene.add(rim);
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
scene.add(...models);
let screen = 0;
const title = $("#title");
$("#horizon").style.backgroundImage = "url(" + backdrop + ")";
// Render the actual garage models once for the animated title layers.
function lineup() {
  const pack = $("#pack");
  renderer.setSize(1120, 1120);
  cam.aspect = 1;
  cam.updateProjectionMatrix();
  for (const [id, x, y, size, angle, roll] of [
    [4, 39, 60, 26, -0.54, -4],
    [5, 67, 61, 28, 0.25, 4],
    [0, 12, 69, 38, -0.48, -5],
    [3, 87, 71, 39, 0.6, 5],
    [1, 27, 81, 43, -0.44, -6],
    [2, 52, 86, 51, 0.47, 5],
  ]) {
    models.forEach((m, i) => (m.visible = i === id));
    models[id]
      .getObjectByName("head")
      .rotation.set(-0.13, angle * 0.46, roll * -0.016);
    const y0 = id === 0 ? 1.47 : id === 4 ? 1.39 : 1.33;
    cam.position
      .set(Math.sin(angle), 0.202, Math.cos(angle))
      .normalize()
      .multiplyScalar(id === 0 ? 10.1 : id === 4 ? 8.85 : 7.72);
    cam.position.y += y0;
    cam.lookAt(0, y0, 0);
    renderer.render(scene, cam);
    const racer = document.createElement("div");
    racer.className = "racer";
    racer.style.cssText = `--x:${x}%;--y:${y}%;--s:${size};--r:${roll}deg;--delay:-${id * 0.37}s;--from:${50 - x}vw`;
    const art = document.createElement("canvas");
    art.width = art.height = 1120;
    art.getContext("2d").drawImage(canvas, 0, 0);
    racer.append(art);
    pack.append(racer);
  }
  for (let j = 0; j < 26; j++) {
    const flake = document.createElement("i");
    flake.style.cssText = `left:${(j * 37) % 101}%;background:${["#ffda00", "#ff3936", "white", "#10ffb0", "#fa489c"][j % 5]};animation-delay:-${j * 0.721}s;animation-duration:${4 + (j % 5)}s`;
    pack.append(flake);
  }
}
lineup();
const opening = openingSequence(title, renderer, models, shade);
function go(next) {
  opening.dismiss();
  screen = next;
  $("main").dataset.screen = ["title", "driver", "track"][next];
  $("#heading").textContent = next === 1 ? "Driver select" : modes[mode];
  $("#start").textContent =
    next === 1 ? "Next ›" : mode === 1 ? "Start cup ›" : "Race! ›";
  document.activeElement?.blur();
  if (next) preview();
  menuMusic(true);
  beep(next === 1 ? 523 : 659, 0.095);
}
function advance() {
  if (loading || game) return;
  if (screen < 2) go(screen + 1);
  else {
    if (mode === 1) {
      grandPrix = championship(circuits[where].cup);
      where = grandPrix.tracks[0];
    }
    start();
  }
}
title.onclick = advance;
$("#back").onclick = () => go(screen - 1);
window.addEventListener("keydown", (e) => {
  if (game || loading || $("dialog").open || e.altKey || e.metaKey || e.ctrlKey)
    return;
  if (e.code === "Escape" && screen) {
    go(screen - 1);
    return;
  }
  if (e.code === "Enter" || e.code === "Space") {
    if (!screen && document.activeElement.matches("#online,#splitScreen")) {
      e.preventDefault();
      if (!e.repeat) document.activeElement.click();
      return;
    }
    if (e.target.matches("nav button, #back, #replayIntro")) return;
    e.preventDefault();
    if (!e.repeat) advance();
    return;
  }
  const key =
    {
      KeyW: "ArrowUp",
      KeyS: "ArrowDown",
      KeyA: "ArrowLeft",
      KeyD: "ArrowRight",
      KeyQ: "Prev",
      KeyE: "Next",
    }[e.code] ?? e.key;
  if (!screen && key.startsWith("Arrow")) {
    e.preventDefault();
    const choices = [...$("#entry").children];
    const index = Math.max(0, choices.indexOf(document.activeElement));
    const step = key === "ArrowRight" || key === "ArrowDown" ? 1 : -1;
    choices[Math.max(0, Math.min(index + step, choices.length - 1))].focus();
    return;
  }
  if (!screen || (!key.startsWith("Arrow") && key !== "Prev" && key !== "Next"))
    return;
  e.preventDefault();
  const dx = { ArrowLeft: -1, ArrowRight: 1, Prev: -1, Next: 1 }[key] || 0;
  const dy = { ArrowUp: -1, ArrowDown: 1 }[key] || 0;
  if (screen === 1) {
    if (key === "Prev" || key === "Next") {
      chooseMode((mode + 3 + dx) % 3);
      return;
    }
    who = (who + dx + 3 * dy + 6) % 6;
  } else {
    const { cup, round } = circuits[where];
    where = cups[(cup + 3 + dx) % 3].tracks[(round + 4 + dy) % 4];
  }
  beep(420 + (screen === 1 ? who : where) * 51);
  preview();
});
function preview() {
  if (game || !screen || loading) return;
  cancelAnimationFrame(moveGarage);
  const { cup, round, name } = circuits[where];
  const stage = $("#stage");
  const theme = cups[cup];
  $("#setup").style.setProperty("--tone", theme.color);
  for (const [i, b] of [...$("#drivers").children].entries())
    b.setAttribute("aria-pressed", i === who);
  for (const [i, b] of [...$("#modes").children].entries())
    b.setAttribute("aria-pressed", i === mode);
  if (screen === 2) {
    for (const [i, b] of [...$("#cups").children].entries()) {
      b.setAttribute("aria-pressed", i === cup);
      const medal = read("cup." + i);
      b.querySelector("i").textContent =
        medal <= 3 && medal ? ["", "★", "◆", "●"][medal] : "";
    }
    for (const [i, b] of [...$("#tracks").children].entries()) {
      b.hidden = circuits[i].cup !== cup;
      b.style.order = circuits[i].round;
      b.setAttribute("aria-pressed", i === where);
    }
    const route = courseCurve(where);
    stage.innerHTML = courseMap(where);
    artwork($("#postcard"), where);
    const best = read(bestKey())?.time;
    $("#trackTitle").innerHTML =
      "<small>" +
      theme.name +
      " Cup &nbsp; / &nbsp; 0" +
      (round + 1) +
      "</small><b>" +
      name +
      "</b>";
    $("#caption").innerHTML =
      "<span>" +
      (route.length / 1000).toFixed(2) +
      " KM</span><span>3 LAPS</span><span>" +
      (best ? "PB " + clock(best) : "2 CUTS") +
      "</span>";
    $("#hint").textContent =
      mode === 1
        ? "All four races · Starts at " + venues[theme.tracks[0]]
        : "← → Cup     ↑ ↓ Course";
    return;
  }
  $("#modeHint").textContent = modeHelp[mode];
  $("#hint").textContent = padActive()
    ? "LB / RB   Mode    Y   Controls"
    : "Q / E   Change mode";
  const [top, accel, handlingScore, , , trait] = handling[who];
  $("#caption").innerHTML =
    names[who] +
    "<small>" +
    cars[who] +
    "</small><em>" +
    trait +
    " · " +
    Math.round(top / MPS_PER_MPH) +
    " mph · 0–60 in " +
    ((60 * MPS_PER_MPH) / accel).toFixed(1) +
    "s</em>" +
    '<div class="ratings">' +
    [
      ["Speed", (top / MPS_PER_MPH - 150) / 36],
      ["Launch", accel / 26],
      ["Grip", handlingScore / 16],
    ]
      .map(
        ([label, value]) =>
          "<div>" + label + '<i style="--pct:' + value * 100 + '%"></i></div>',
      )
      .join("") +
    "</div>";
  models.forEach((m, i) => (m.visible = i === who));
  models[who].getObjectByName("head").rotation.set(-0.215, 0.33, -0.052);
  if (!stage.contains(canvas)) stage.replaceChildren(canvas);
  const w = stage.clientWidth,
    h = stage.clientHeight;
  renderer.setPixelRatio(Math.min(2.5, Math.max(1.45, devicePixelRatio)));
  renderer.setSize(w, h);
  cam.aspect = w / h;
  cam.updateProjectionMatrix();
  // Leave room for the rocket's longer capsule and raised seat as it turns.
  const [y, minDistance, fitWidth, yaw] =
    who === 0
      ? [1.28, 10.3, 11.45, 0.64]
      : who === 4
        ? [1.38, 9.12, 10.95, 0.84]
        : [1.26, 8.16, 8.8, 0.64];
  cam.position
    .set(0.63, 0.305, 0.82)
    .normalize()
    .multiplyScalar(Math.max(minDistance, fitWidth / cam.aspect));
  cam.position.y += y;
  cam.lookAt(0, y, 0);
  const distance = cam.position.length();
  const epoch = performance.now();
  let last = -100;
  function animate(now) {
    if (game || loading || screen !== 1) return;
    if (now - last > 33) {
      const angle = yaw + Math.sin((now - epoch) * 0.00083) * 0.42;
      cam.position
        .set(Math.sin(angle), 0.285, Math.cos(angle))
        .normalize()
        .multiplyScalar(Math.sqrt(distance * distance - y * y) - 0.28);
      cam.position.y += y;
      cam.lookAt(0, y, 0);
      renderer.render(scene, cam);
      last = now;
    }
    if (!matchMedia("(prefers-reduced-motion: reduce)").matches)
      moveGarage = requestAnimationFrame(animate);
  }
  animate(epoch);
}
preview();
window.addEventListener("resize", preview);
let modal = $("dialog");
function show(title, content, actions, soundMode) {
  opening.dismiss();
  modal.querySelector("h2").textContent = title;
  modal.querySelector("div").innerHTML = content;
  if (soundMode && soundMode !== "controller")
    soundPanel(modal, where, soundMode === "online", raceTracks);
  if (["controller", "pause", "online"].includes(soundMode))
    controllerPanel(modal, soundMode === "controller");
  const footer = modal.querySelector("footer");
  footer.replaceChildren();
  for (let [label, fn] of Object.entries(actions)) {
    let b = document.createElement("button");
    b.textContent = label;
    b.onclick = () => {
      modal.close();
      fn();
    };
    footer.append(b);
  }
  modal.oncancel = (e) => {
    e.preventDefault();
    footer.firstChild.click();
  };
  modal.showModal();
}
$("#controller").onclick = () => {
  show("Xbox controls", "", { Done: () => {} }, "controller");
  $("#padLayout").focus();
};
window.addEventListener("padchange", () => {
  refreshController();
  if (!game && screen && !loading) preview();
});
refreshController();
$("#help").onclick = () =>
  show(
    "How to play",
    `<p tabindex="-1" autofocus>Race three laps. Hold ↑ or W for gas, ↓ or S for brakes. Steer with ← → or A and D. P or Esc pauses. R resets your kart on the road. V cycles camera views. Hold Q to look back.</p>
    <p>Start holding gas on 1 for a rocket start. Draft behind rivals for a burst of speed. Each gold coin improves acceleration. H toggles steering assist in solo races. G toggles automatic gas.</p>
    <p>In Grand Prix the six places earn 10, 7, 5, 3, 2 and 0 points. Ties favor the better finish in the last race. Time Trial gives you three cider boosts and a ghost of your fastest run.</p>
    <p>Xbox · In menus, B selects and A goes back. The default racing layout uses B or X for gas, A for braking, RB or RT for jumping, LT to use an item and LB to drop it. Hold Y or D-pad ↑ to look back. D-pad ↑ works in every racing layout. Use Menu to pause. Select the controller icon to change layouts.</p>
    <p>Split screen · Set up 2–4 local drivers, then race here, host a room or join with a code. Use controllers or share one keyboard. WASD uses Space to jump, F to use and E to drop. Arrows use Right Shift, Enter and Comma. Six drivers fit in a room, including everyone on this screen.</p>
    <p>Jump with Space, the right shoulder buttons on the default controller layout or Hop on touch. Steer as you jump to side hop. During a boost, hold left or right as you jump to barrel roll that way.</p>
    <p>Drift by holding jump and steering through landing at 16 mph or more. Countersteer to widen the slide. Release for turbo. Blue, orange, pink and gold sparks give longer bursts.</p>
    <p>Gravity brings a hop down fast. Tap jump again right away for a kick. Ramps and rails give you more airtime. Tap jump for a 360°, brake and jump for a backflip or steer and jump for a roll. Start early to chain three tricks before landing.</p>
    <p>Steer into the turquoise lane when the shortcut arrow appears. Each track has two forks. Stay near the middle to follow the main course.</p>
    <p>Carry two items at once. When the reel stops, press F or tap the large icon to use the front item. Press E or right-click to drop it. The smaller icon moves up automatically. Roll hay, drop mud or send a tumbleweed or rooster after a rival. Cowbell stuns nearby drivers. Hot Cider boosts speed. Lucky Shoe adds five seconds of invincibility.</p>
    <p>▼ marks items that fire backward. Prickly Pear homes in on a kart behind you. Pumpkin Bounce ricochets across lanes. Use the usual item button, even when facing forward.</p>
    <p>Corn Volley fires three bouncing cobs. Twister sweeps across the track. Fire Peppers give you three dashes. Farm Magnet pulls in coins from every lane for seven seconds.</p>
    <p>In Sharon, look right for the South by Sharon stage, then left for the fictional Google data center under construction. Dodge the protesters. Zelda the Labrador, chickens and guinea fowl stay clear of your kart.</p>
    <p>M toggles music while racing. Use the speaker icon or pause menu to preview a song and adjust the mix.</p>
    <p><b>Music credits</b> · Kansas features chiptune arrangements of Aaron Traffas Band songs made with Suno v6-wild.</p>
    <p>New York features five songs from <a style="color:inherit" href="https://adcap.biz/free-music/" target="_blank" rel="noopener noreferrer">MVP by Adventure Capitalists</a> (James Dennis and Rob Spectre), licensed under <a style="color:inherit" href="https://creativecommons.org/licenses/by/3.0/us/" target="_blank" rel="noopener noreferrer">CC BY 3.0 US</a>. The songs were rearranged as looping chiptunes for the races and victory lap.</p>`,
    { "Got it": () => {} },
  );
function home() {
  game?.dispose();
  game = null;
  grandPrix = null;
  $("main").hidden = false;
  $("main").style.display = "";
  $("#race").hidden = true;
  go(1);
}
function retry() {
  if (grandPrix?.complete) {
    grandPrix = championship(circuits[where].cup);
    where = grandPrix.tracks[0];
  } else if (
    grandPrix &&
    grandPrix.standings.length &&
    grandPrix.scored === grandPrix.round
  ) {
    where = grandPrix.tracks[++grandPrix.round];
  }
  start();
}
async function start(net, split) {
  if (loading) return;
  opening.dismiss();
  loading = true;
  menuMusic(false);
  document.activeElement?.blur();
  const cup = net || split ? null : grandPrix;
  const assistKey = net ? "online.assists" : "solo.assists";
  const settings = split ? {} : read(assistKey) || {};
  const record = net || split ? null : read(bestKey());
  const trial =
    !net && !split && mode === 2
      ? timeTrial(models, record, $("#split"))
      : null;
  const splash = $("#loading");
  artwork(splash, where);
  $("#loadingInfo").innerHTML =
    "<small>" +
    (split
      ? split.drivers.length + " players · " + (net ? "Online" : "Split screen")
      : net
        ? "Online"
        : cup
          ? cup.name + " Cup · " + (cup.round + 1) + " / 4"
          : modes[mode]) +
    "</small><b>" +
    venues[where] +
    "</b><span>♫ " +
    songs[where].title +
    " · " +
    songs[where].artist +
    "</span>";
  splash.hidden = false;
  beep(735, 0.24);
  await new Promise((resolve) => setTimeout(resolve, 90));
  if (net && session !== net) {
    loading = false;
    menuMusic(true);
    splash.hidden = true;
    return;
  }
  game?.dispose();
  game = null;
  $("main").style.display = "none";
  $("#race").hidden = false;
  $("#race").append(canvas);
  try {
    game = play({
      renderer,
      who,
      where,
      models,
      shade,
      beep,
      engine,
      trial,
      cup,
      best: record?.time,
      autoGas: !!settings.autoGas,
      smartSteering: !net && !!settings.smartSteering,
      onAssists: (state) => save(assistKey, state),
      ...raceAudio(where, voiceClips, raceTracks),
      show,
      net,
      split,
      home: net
        ? leaveRoom
        : split
          ? () => {
              leaveRoom();
              setupCrew();
            }
          : home,
      start: net ? returnToRoom : split ? () => start(null, split) : retry,
      onFinish({ ids, driverTime }) {
        if (net || split) return;
        if (cup) {
          cup.score(ids);
          cup.scored = cup.round;
          if (cup.complete) {
            const rank = cup.standings.findIndex((row) => row.id === who) + 1;
            const key = "cup." + circuits[where].cup;
            save(key, Math.min(rank, read(key) || 6));
          }
        }
        if (!record?.time || driverTime < record.time)
          save(bestKey(), { time: driverTime, who, frames: trial?.frames });
      },
    });
    if (net) send({ type: "loaded" });
  } catch (error) {
    console.error(error);
    loading = false;
    if (net) leaveRoom();
    else home();
    show(
      "Pit stop",
      "<p>The course could not load. Try another course or reload the game.</p>",
      { Back: () => preview() },
    );
  } finally {
    loading = false;
    splash.hidden = true;
  }
}
$("#start").onclick = advance;

// Online play uses the same six slots, models and physics as the solo race.
let socket, session, savedCrew;
const roomCode = new URLSearchParams(location.search)
  .get("room")
  ?.toUpperCase();
function send(data, index) {
  socket?.send(data, index);
}
function leaveRoom() {
  const closing = socket;
  socket = session = null;
  closing?.close();
  modal.close();
  game?.dispose();
  game = null;
  $("main").style.display = "";
  $("#race").hidden = true;
  go(0);
}
function returnToRoom() {
  send({ type: "back" });
  show(
    "Regrouping",
    "<p>Waiting for the other racers to return to the room.</p>",
    { "Leave room": leaveRoom },
  );
}
function setupCrew(code, message, transferred = false) {
  splitSetup({
    show,
    artwork,
    saved: savedCrew,
    code,
    message,
    where,
    who,
    transferred,
    back: () => $("#splitScreen").focus(),
    race(config) {
      modal.close();
      savedCrew = config;
      who = config.drivers[0];
      where = config.where;
      start(null, config);
    },
    online(config, code) {
      savedCrew = config;
      if (import.meta.env.MODE === "pages") {
        const target = import.meta.env.VITE_MULTIPLAYER_URL;
        if (target && /^https:\/\//i.test(target))
          location.assign(splitLink(new URL("/", target), config, code));
        else online();
      } else if (location.protocol === "file:") {
        const link = splitLink(new URL("http://localhost:8080/"), config, code);
        show(
          "Play online",
          `<p>Start your room server with <b>npm start</b>, then <a style="color:#ffdf31" href="${link}">open your lineup on localhost</a>.</p>`,
          { Back: () => setupCrew(code) },
        );
      } else connect(code, config);
    },
  });
}
function online(message = "") {
  // Pages can only serve static assets. Send the whole group to a single
  // multiplayer server so each client uses the same version of the physics.
  if (import.meta.env.MODE === "pages") {
    const target = import.meta.env.VITE_MULTIPLAYER_URL;
    if (target && /^https:\/\//i.test(target)) {
      const url = new URL("/", target);
      url.search = /^[A-F0-9]{4}$/.test(roomCode)
        ? "?room=" + roomCode
        : "?online";
      location.assign(url.href);
      return;
    }
    show(
      "Multiplayer",
      '<p>Open the link from your host to join a race. This site runs solo races, Grand Prix and time trials.</p><p><a style="color:#ffdf31" href="https://github.com/RobSpectre/sunday-service-kart#online-multiplayer" target="_blank" rel="noopener noreferrer">Host a race for 2–6 drivers ↗</a></p>',
      { Back: () => {} },
    );
    return;
  }
  if (location.protocol === "file:") {
    show(
      "Multiplayer",
      '<p>Open the game on the room server to play online. If you’re hosting, run <b>npm start</b> from the project folder and share the server address with the group.</p><p><a style="color:#ffdf31" href="http://localhost:8080/?online">Open local server</a></p>',
      { Back: () => {} },
    );
    return;
  }
  show(
    "Multiplayer",
    '<section class="connect"><p>2–6 drivers · Up to 4 per screen</p><button id="create">Create room</button><form><input id="code" autocomplete="off" aria-label="Room code" placeholder="Room code" maxlength="4" required pattern="[a-fA-F0-9]{4}"><button>Join</button></form><button id="onlineSplit">Split screen · 2–4 here</button><p id="networkError"></p></section>',
    { Back: () => {} },
  );
  $("#networkError").textContent = message;
  if (/^[A-F0-9]{4}$/.test(roomCode)) $("#code").value = roomCode;
  $("#create").onclick = () => connect();
  $("#onlineSplit").onclick = () => setupCrew($("#code").value.toUpperCase());
  $(".connect form").onsubmit = (e) => {
    e.preventDefault();
    connect($("#code").value.toUpperCase());
  };
}
function connect(code, split) {
  beep();
  show("Connecting…", "<p>Calling the grid…</p>", { Cancel: leaveRoom });
  function failed(message) {
    leaveRoom();
    if (split) setupCrew(code, message);
    else online(message);
  }
  let choosing = 0;
  socket = joinSplit({
    url:
      (location.protocol === "https:" ? "wss://" : "ws://") +
      location.host +
      "/race",
    code,
    drivers: split?.drivers,
    where: split?.where,
    onError: failed,
    onClose: failed,
    onStart(net) {
      modal.close();
      who = net.who;
      where = net.where;
      if (split) split.drivers = [...net.localIds];
      session = net;
      start(net, split);
    },
    onLobby(data) {
      if (game) {
        game.dispose();
        game = null;
        session = null;
        $("#race").hidden = true;
        $("main").style.display = "";
        go(0);
      }
      const { code, drivers, localIds, host } = data;
      // A host's course change redraws the lobby. Keep the selector focused
      // so the next stick nudge can continue through the list.
      const choosingCourse = document.activeElement.matches("#roomCourse");
      who = data.who;
      where = data.where;
      if (split) {
        split.drivers = [...localIds];
        split.where = where;
      }
      show(
        "Room " + code,
        `<section class="lobby"><button id="invite">Copy invite link</button>${["localhost", "127.0.0.1", "[::1]"].includes(location.hostname) ? '<small style="display:block;margin-top:6px">Local link only. Open via the shared server address to invite other computers.</small>' : ""}
 <p>${drivers.length}/6 racing · ${host ? "You're hosting" : names[drivers[0]] + " hosts"} · CPU fills open seats</p>
 ${split ? `<label class="swap-seat">Change driver <select id="changeSeat">${localIds.map((id, i) => `<option value="${i}" ${i === choosing ? "selected" : ""}>P${i + 1} · ${names[id]}</option>`).join("")}</select></label>` : ""}
 <div class="seats"></div><p>Course ${host ? "" : "· Host chooses"}</p>
 <select id="roomCourse" aria-label="Course" ${host ? "" : "disabled"}>${courseOptions(where)}</select>
 ${host ? '<button id="launch" ' + (drivers.length < 2 ? "disabled" : "") + ">" + (drivers.length < 2 ? "Invite a friend" : "Start race ▶") + "</button>" : "<p>Waiting for the host to start…</p>"}</section>`,
        { "Leave room": leaveRoom },
      );
      names.forEach((name, i) => {
        const b = document.createElement("button");
        b.append($("#drivers").children[i].querySelector("img").cloneNode());
        const taken = drivers.includes(i);
        b.disabled = taken;
        const seat = localIds.indexOf(i);
        b.className = seat >= 0 ? "mine" : "";
        b.append(name);
        const sub = document.createElement("small");
        sub.textContent =
          seat >= 0
            ? split
              ? "P" + (seat + 1)
              : "YOU"
            : taken
              ? "IN ROOM"
              : "CHOOSE";
        b.append(sub);
        b.onclick = () => {
          beep();
          send({ type: "driver", id: i }, choosing);
        };
        $(".seats").append(b);
      });
      if (split)
        $("#changeSeat").onchange = (e) => (choosing = Number(e.target.value));
      $("#invite").onclick = async (e) => {
        const url = location.origin + "/?room=" + code;
        try {
          await navigator.clipboard.writeText(url);
          e.target.textContent = "Link copied!";
        } catch {
          prompt("Copy this invite link", url);
        }
      };
      if (host) {
        $("#roomCourse").onchange = (e) =>
          send({ type: "course", id: Number(e.target.value) });
        if (choosingCourse) $("#roomCourse").focus();
        $("#launch").onclick = () => send({ type: "start" });
      }
    },
  });
}
$("#splitScreen").onclick = (e) => {
  e.stopPropagation();
  setupCrew();
};
$("#online").onclick = (e) => {
  e.stopPropagation();
  online();
};
const params = new URLSearchParams(location.search);
if (params.has("split")) {
  savedCrew = splitFromLink(params);
  setupCrew(/^[A-F0-9]{4}$/.test(roomCode) ? roomCode : "", "", !!savedCrew);
} else if (roomCode || location.search === "?online") online();
else if (matchMedia("(prefers-reduced-motion: reduce)").matches)
  opening.dismiss();
else opening.open();
installGamepad();
itemIcons();
