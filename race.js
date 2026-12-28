import { localVenues, localCups } from "./catalog.js";
import { keyName, openKeys, closeKeys, physicalKey } from "./keyboard.js";
import { createSplitInput } from "./split-input.js";
import { splitView } from "./split-view.js";
import { minimap } from "./minimap.js";
import { contact, drive, followRoad, paceScale, shift, turboPulse, watchDirection, way } from "./dynamics.js";
import { kartItems } from "./kart-items.js";
import { itemIcons } from "./pickups.js";
import { aimBits, readAim, pressureBits, readPressure, pointerAim, footCamera } from "./foot-aim.js";
import { thinPlanting } from "./scenery-parts.js";
import { adaptiveResolution, renderBudget, graphicsButton, graphicsTier, graphicsMode, hardware } from "./race-graphics.js";
import { paintballs } from "./paintballs.js";
import { paintCoats } from "./paint-coat.js";
import { roadsideView } from "./roadside-pickups.js";
import { stickLead } from "./paint-aim.js";
import { peanutChallenge } from "./peanut-challenge.js";
import { peanutView } from "./peanut-view.js";
import { shoutPeanut } from "./peanut-voice.js";
import { assistToggle } from "./assist-toggle.js";
import { buildPlayground } from "./party-scenery.js";
import { placePals, startPals, meetPal } from "./high-five.js";
import { fiveKick } from "./pal-moves.js";
import { starStrip } from "./party-hud.js";
import { createBuddy } from "./buddies.js";
import { firstBuild, runStation, startStars } from "./block-party.js";
import { clock } from "./championship.js";
import { stickPressure, getLayout, padActive, footSticks, isControllerEvent, setWalking } from "./gamepad.js";
import { footHelp, footKeys, padKeys, pedalHelp, pedalHint, trickHelp } from "./controls.js";
import { flightHint, parkedHint } from "./aircraft-hud.js";
import { rewards, preload, launch, draft } from "./rewards.js";
import { parade } from "./celebration.js";
import { crossFlag, drivingNotice, finishClock, raceDistance, raceLaps, raceScore, ranking, rollOut } from "./race-finish.js";
import { drivingFrame, explore, leaveRoad, returnToRoad, turnRound } from "./free-drive.js";
import { pose, rememberPose, displayPose, chaseDirection, inView, travelView, lookAhead, trailSpeed } from "./motion.js";
import { advance } from "./routes.js";
import { detail, disposeCourse } from "./detail.js";
import {
  turboSpeed,
  speedLimit,
  updateDrift,
  steerKart,
  progressSpeed,
  driftMeter,
  jump,
  jumpPrompt,
  takeoff,
  flight,
  exhaust,
} from "./driving.js";
import * as T from "three";
import { gridSlot, ordinal, rivalPace } from "./starting-grid.js";
import { elbowRoom, rivalLine } from "./pack.js";
import { grindPick, ride, showOff, startGrind, tendCombo } from "./tricks.js";
import { group, startingGrid, regulars, names, classHandling, MPS_PER_MPH } from "./models.js";
import { lean } from "./kart-ratings.js";
import { chassisOf } from "./costumes.js";
import { defaultCC, engineClass } from "./engine-class.js";
import { kartRig, fitKart } from "./kart-rig.js";
import { runningPose } from "./foot-poses.js";
import { catchLanding, crashPrompt, crashStep, passOn, ram } from "./crash.js";
import { crashEffects, crashPull, followHeight, loosePose } from "./crash-view.js";
import { ledBack, recover, resetKart, slideAboard, stopped, switchKart, walk, runBack, tumble } from "./kart-party.js";
import { afoot, coast, footSpeed, JUMP, ROLL_PRESS, SLIDE_PRESS } from "./footwork.js";
import { footCue, footMoves, seatMoves } from "./foot-hud.js";
import { footDust } from "./foot-dust.js";
import { actionHUD, paintHUD, paintHelp, paintStatus } from "./paint-hud.js";
import { trickHUD } from "./trick-hud.js";
import { sharonAnimals } from "./sharon-animals.js";

import { circuit } from "./courses.js";
import { aircraft } from "./aircraft.js";
import { aircraftView, flightCamera } from "./aircraft-view.js";
import { cloudCarnival, isGrandPrix } from "./catalog.js";
import { gapText } from "./lap-pace.js";
const $ = (s) => document.querySelector(s),
  V = T.Vector3,
  clamp = T.MathUtils.clamp;
export const previewFrames = 240;
export function play({
  renderer,
  who,
  where,
  models,
  shade,
  beep,
  music,
  musicButton,
  split,
  plan = firstBuild,
  buddies = [],
  network,
  cc = defaultCC,
  steering = [],
  firstSeat = 0,
  replayLabel,
  onSteering = () => {},
  random = Math.random,
  grid,
  onFinish,
  best,
  pace,
  nextCourse,
  crowned = false,
  engine = () => {},
  show,
  home,
  start,
}) {
  const scene = new T.Scene(),
    cam = new T.PerspectiveCamera(60, 1, 0.08, where === cloudCarnival || isGrandPrix(where) ? 290 : 210);
  const route = circuit(scene, where, false, plan, true),
    { frame, length, pads, world, sector } = route;
  const selected = engineClass(network?.cc ?? cc) ?? engineClass(defaultCC);
  const handling = classHandling(selected.cc);
  const seated = split?.drivers ?? [who];
  const humanCount = network?.grid.length ?? seated.length;
  const device = hardware(renderer);
  const light = graphicsTier(graphicsMode(), device, seated.length) === "Performance";
  grid ??= startingGrid(seated, Math.floor(random() * regulars.length));
  const paint = new T.MeshStandardMaterial({
    vertexColors: true,
    roughness: 0.58,
  });
  const rigs = new Map();
  const racers = grid.map((id, j) => {
    const rig = kartRig(models[id], id, paint, light || j >= seated.length, true);
    rigs.set(id, rig);
    const {
      m,
      head,
      neck: pivot,
      arms,
      wheels,
    } = rig;
    const base = group(scene);
    const blob = shade.clone();
    base.add(m, blob);
    blob.position.y = 0.094;
    return {
      id,
      base,
      blob,
      head,
      neck: pivot,
      rider: rig.rider, legs: rig.legs, neckOffset: rig.neckOffset,
      wheels,
      arms,
      travel: 0,
      heading: 0,
      thrust: 0,
      m,
      cpu: j >= humanCount,
      coins: 0,
      draft: 0,
      lap: 1, completedDistance: 0,
      ...gridSlot(j, grid.length),
      v: 0,
      cc: selected.cc,
      classScale: selected.speed,
      topSpeed: handling[id][0],
      boost: 0,
      cut: null,
      turn: 0,
      lateral: 0,
      // Their pace is set at the grid. A good driver can pull away.
      pace: handling[id][0] * rivalPace(j, humanCount, grid.length, random()),
      count: j,
      air: 0,
      height: 0,
      chain: 0,
      slide: 0,
      charge: 0,
      yaw: 0,
      level: 0,
      boostSpeed: 48,
      sideHop: 0,
    };
  });
  const me = racers.find((r) => r.id === who);
  // All drivers sharing a Take turns seed get the same opponents' lines.
  const raceLine = Math.floor(random() * grid.length);
  const players = network ? [me] : racers.slice(0, seated.length);
  const { stations } = route;
  const pals = placePals(route, where);
  for (const r of racers) {
    startStars(r, stations);
    startPals(r, pals);
  }
  players.forEach((r, seat) => {
    r.assisted = steering[firstSeat + seat] !== false;
    r.buddy = createBuddy(r, buddies[seat] ?? -1);
  });
  const playground = stations.length ? buildPlayground(scene, route, pals, crowned) : null;
  const drawStars = starStrip($("#partyStars"), me);
  const radar = minimap(route, racers, me);
  const keys = new Set(),
    hud = $("#hud"),
    alert = $("#alert"),
    speed = $("#speed");
  let ceremony,
    view = 0;
  $("#hud").innerHTML="";
  let previewLeft=previewFrames;
  const flyover=$("#flyover");
  const cup=localCups.find(group=>group.tracks.includes(where));
  flyover.innerHTML=`<small>${cup?.name??""}${network?.circuit?" · "+network.round+" of "+network.rounds:""}</small>
    <strong>${localVenues[where]}</strong><span>${selected.cc}cc · ${raceLaps} laps · ${(length/1000).toFixed(2)} km</span>`;
  function panorama() {
    const t=(previewFrames-previewLeft)/previewFrames;
    const wide=t<.5, u=wide?2*t:2*t-1;
    const d=wide ? 24+23*u : .32*length+48*u;
    const {pos,f}=frame(d,wide?-6+12*u:3-5*u);
    const target=frame(d+(wide?39:24)).pos.clone();
    const height=where===7?(wide?8-3*u:4.8-2*u):(wide?21-9*u:7.6-4.4*u);
    lighting(pos,f);
    cam.position.copy(pos);
    cam.position.y+=height;
    cam.lookAt(target.add(new T.Vector3(0,1.5,0)));
    cam.fov=(wide?54+6*u:62-5*u)+(cam.aspect<1?10:0);
    cam.updateProjectionMatrix();
    $("#race").style?.setProperty("--sweep",t);
    $("#race").style?.setProperty("--cut",clamp(Math.max(1-Math.abs(t-.5)*22,(t-.94)/.06),0,1));
    renderer.render(scene,cam);
  }
  let time = -3,
    paused = false,
    last = performance.now(),
    raf,
    message = "",
    until = 0,
    done = false,
    place = racers.length;
  const animals = sharonAnimals(scene, route, me, racers, players, where === 0, where);
  const prizes = rewards(scene, route, me, beep, players);
  const purse = $("#coins"),
    timer = $("#timer"),
    record = $("#record");
  if (record) record.textContent = best ? "PB " + clock(best) : "";
  const gap = $("#split");
  if (gap) gap.textContent = "";
  let clearGapAt = Infinity;
  const lighting = detail(scene, renderer, where, world);
  const touch = window.matchMedia?.("(pointer: coarse)").matches;
  const effects = racers
    .filter((r) => players.includes(r) || chassisOf(r.id) === 4)
    .map((r) => exhaust(r, scene, route, players.includes(r)));
  const hopButton = $("#hop"),
    charge = $("#charge");
  const gasHint = $("#gasHint"), brakeButton = $('#touch [data-key="ArrowDown"]');
  // Releasing one device must not cancel a pedal still held on another.
  const pressedOn = code => keys.has(code) || keys.has("Pad" + code) || keys.has("Touch" + code);
  const gasDown = () => keys.has("KeyW") || pressedOn("ArrowUp");
  const brakeDown = () => keys.has("KeyS") || pressedOn("ArrowDown");
  // On foot Shift and C do something else, so only the jump button leaps.
  const holding = () => afoot(me) ? keys.has("Space") || keys.has("TouchHop") :
    keys.has("Space") ||
    keys.has("TouchHop") ||
    keys.has("ShiftLeft") ||
    keys.has("ShiftRight") ||
    keys.has("KeyC");
  function doJump(r, side, braking) {
    if (r.finished != null || r.onFoot || stopped(r) || catchLanding(r, time)) return;
    if (jump(r, time, side, braking, route) && players.includes(r)) beep(side ? 460 : 350, 0.14);
  }
  function jumpPressed() {
    if (paused || done || time < 0) return;
    const side = direction();
    const brake = brakeDown();
    if (afoot(me)) footPressed(JUMP);
    else if (network || me.flying) soloActions |= (side<0 ? 2 : side>0 ? 4 : 1) | (brake ? 16 : 0);
    else doJump(me, side, brake);
  }
  // One move per tick on foot, and the last press wins.
  function footPressed(move) {
    if (!paused && !done && time >= 0 && afoot(me)) soloActions = soloActions & ~23 | move;
  }
  hopButton.onpointerdown = (e) => {
    hopButton.setPointerCapture(e.pointerId);
    keys.add("TouchHop");
    jumpPressed();
  };
  hopButton.onlostpointercapture =
    hopButton.onpointerup =
    hopButton.onpointercancel =
      () => {
        keys.delete("TouchHop");
      };
  const events = new AbortController(),
    opts = { signal: events.signal };
  let adaptive = adaptiveResolution(), graphics = graphicsMode(), lost = false;
  function resize() {
    adaptive.reset();
    const w = Math.max(1, innerWidth), h = Math.max(1, innerHeight);
    const tier = graphicsTier(graphics, device, seated.length);
    const { ratio, shadow, limit } = renderBudget(tier, seated.length, w, h,
      devicePixelRatio, device.edge, adaptive.step);
    adaptive.setLimit(limit);
    renderer.setDrawingBufferSize?.(w, h, ratio);
    lighting.shadows?.(shadow);
    thinPlanting(world, tier);
    cam.aspect = w / h;
    cam.updateProjectionMatrix();
  }
  resize();
  window.addEventListener("resize", resize, opts);
  document.addEventListener?.("visibilitychange", () => {
    if (document.hidden) pause();
  }, opts);

  // Three restores its GL resources on the same canvas. Keep the player's
  // lap intact while waiting, even if the GPU reset happened during pause.
  function graphicsStatus() {
    if (!paused) return;
    const missing = splitInput?.missing();
    const message = lost
      ? "Waiting for graphics to reconnect. You can also restart or leave the race."
      : missing ? "P" + missing + " pad offline. Reconnect or press Start on a new pad."
      : "Press gas on 2 and hold through GO for a rocket start. Hold forward to run on foot.";
    const status = $("#displayStatus");
    if (status.textContent !== message) {
      status.textContent = message;
      if (split) $("#seatHints").innerHTML = split.controls();
    }
    $("dialog footer button").disabled = lost;
  }
  renderer.domElement?.addEventListener("webglcontextlost", e => {
    e.preventDefault();
    lost = true;
    pause();
    graphicsStatus();
  }, opts);
  renderer.domElement?.addEventListener("webglcontextrestored", () => {
    lost = false;
    resize();
    graphicsStatus();
    last = performance.now();
    if (paused) draw(0);
  }, opts);
  const drivingKeys = () => split
    ? `<p id="seatHints">${split.controls()}</p>`
    : pedalHelp() + `<p>Steer with ${keyName("KeyA")} and ${keyName("KeyD")} or the arrows. Tap ${keyName("Space")} to hop. Use ${keyName("ControlLeft")} or ` + (getLayout() === "classic" ? "B" : "LT") + " for items and paint.</p>" + trickHelp;
  let pauseSeat = 0;
  function pause(seat) {
    if (paused || done || $("dialog").open) return;
    pauseSeat = Number.isInteger(seat) && players[seat] ? seat : 0;
    splitInput?.suspend(true);
    music?.pause();
    paused = true;
    network?.input(steering[0] ? 0 : 1<<23);
    if (!network) for (const r of players) {
      r.driftLanding = false;
      r.slide = r.charge = r.level = 0;
    }
    held.fill(0);
    soloActions = 0;
    mouseSeat = null;
    engine(null);
    keys.clear();
    show(
      network ? "Race still running" : "Paused",
      (network ? `<p class="host-status">${network.hosting()}</p>` : "") +
        '<button class="bind-keys">Rebind keys</button>' + drivingKeys() + paintHelp() + footHelp() + '<div id="pauseAssist"></div><button class="graphics"></button><button class="music-level"></button><button class="open-guide" aria-haspopup="dialog">Item guide</button><p id="displayStatus"></p>',
      {
        Resume: () => {
          splitInput?.missing();
          splitInput?.suspend(false);
          if (time >= 0) music?.start();
          paused = false;
          last = performance.now();
        },
        ...(!network && {Restart:start}),
        "Exit race": home,
      },
    );
    $(".bind-keys").onclick = () => openKeys();
    players.forEach((r, seat) => {
      const button = document.createElement("button");
      $("#pauseAssist").append(button);
      assistToggle(button, firstSeat + seat, r.assisted, (i, on) => {
        if (!network) r.assisted = on;
        onSteering(i, on);
      }, split || replayLabel ? `P${firstSeat + seat + 1} · ` : "");
    });
    musicButton?.();
    graphicsButton($("dialog .graphics"), () => {
      graphics = graphicsMode();
      adaptive = adaptiveResolution();
      if (!lost) resize();
    });
    graphicsStatus();
    $("dialog footer button")?.focus?.();
  }
  $("#pause").onclick = pause;
  let soloActions = 0;
  if (touch && !split) alert.addEventListener?.("pointerdown", () => {
    if (!paused && !done && me.exploring && !me.flying && !me.falling) soloActions |= 128;
  }, opts);
  function requestSwap() {
    if (!paused && !done && time >= 0) soloActions |= 32;
  }
  function key(e) {
    if (split && !done) {
      if (paused && e.code === "KeyP" && e.type === "keydown" && !e.repeat)
        $("dialog footer button").click();
      return;
    }
    if (done) {
      if (e.type === "keydown" && !e.repeat) {
        if (e.code === "Escape") home();
        if (e.code.startsWith("Arrow")) {
          e.preventDefault();
          const next = e.code === "ArrowRight" || e.code === "ArrowDown";
          const buttons = [...document.querySelectorAll(".again button")];
          const current = Math.max(0, buttons.indexOf(document.activeElement));
          buttons[(current + (next ? 1 : -1) + buttons.length) % buttons.length]?.focus();
        }
        if (e.code === "Enter" && e.target?.tagName !== "BUTTON") {
          if (document.activeElement?.closest?.(".again")) document.activeElement.click();
          else if(!network)start();
        }
      }
      return;
    }
    if (
      ["Escape", "KeyP"].includes(e.code) &&
      e.type === "keydown" &&
      !e.repeat &&
      !paused
    ) {
      e.preventDefault();
      pause();
      return;
    }
    if (paused) {
      if (e.code === "KeyP" && e.type === "keydown" && !e.repeat)
        $("dialog footer button").click();
      return;
    }
    const action = isControllerEvent(e) ? e.code : physicalKey(e.code);
    if (!action) return;
    if (!isControllerEvent(e)) e.preventDefault();
    if (e.type === "keydown" && !e.repeat) {
      if (action === "KeyV") view = (view + 1) % 3;
      if (action === "KeyR" && time >= 0) soloActions |= 128;
      // On foot G and C belong to the feet. X still throws or drops an item.
      if (afoot(me) && (action === "Slide" || action === "KeyC")) footPressed(SLIDE_PRESS);
      else if (afoot(me) && (action === "Roll" || action === "KeyG" && !isControllerEvent(e))) footPressed(ROLL_PRESS);
      else if ((action === "KeyG" && isControllerEvent(e) || action === "KeyX") && time >= 0) soloActions |= 256;
    }
    if (action === "KeyE" || action === "KeyF" || action === "Space") {
      e.preventDefault();
      if (e.repeat) return;
      if (action === "KeyE") {
        if (e.type === "keydown") requestSwap();
      } else if (action === "KeyF") {
        if (e.type === "keydown") {
          keys.add(action);
          soloActions |= 64;
        } else keys.delete(action);
      } else if (e.type === "keydown") {
        keys.add("Space");
        jumpPressed();
      } else {
        keys.delete("Space");
      }
      return;
    }
    if (action.startsWith("Arrow")) e.preventDefault();
    const shared = action.startsWith("Arrow") || action === "KeyQ";
    const code = shared && isControllerEvent(e) ? "Pad" + action : action;
    if (e.type === "keydown") keys.add(code);
    else keys.delete(code);
  }
  window.addEventListener("keydown", key, opts);
  window.addEventListener("keyup", key, opts);
  if (!split) window.addEventListener("blur", pause, opts);
  for (let b of document.querySelectorAll("[data-key]")) {
    const code = "Touch" + b.dataset.key;
    b.onpointerdown = (e) => {
      if (paused || done || split) return;
      b.setPointerCapture(e.pointerId);
      keys.add(code);
    };
    b.onlostpointercapture =
      b.onpointerup =
      b.onpointercancel =
        () => {
          keys.delete(code);
        };
  }
  function say(msg, hz) {
    message = msg;
    until = time + 0.84;
    if (hz) beep(hz, 0.4);
  }
  const itemButton = $("#item"), road = $("#road");
  const paintMatch = paintballs(scene, route, racers, me, say);
  const coats = paintCoats(scene, route, racers, rigs, light);
  const seed = network?.seed ?? Math.floor(random() * 4294967296);
  const loot = kartItems(scene, route, racers, players, seed, say, beep);
  const sky = aircraft(route, racers, { seed, loot, say: (r, msg, hz) => { if (r === me) say(msg, hz); } });
  loot.flights = paintMatch.flights = radar.flights = sky;
  const flights = aircraftView(scene, route, sky, racers, players, rigs, shade, light, beep);
  if ($("#race").style?.setProperty) itemIcons($("#race"));
  const crashes = crashEffects(scene, route, racers, players, rigs, beep);
  const drawAction = !split && actionHUD(itemButton, beep);
  const roadside = roadsideView(scene, route);
  let peanuts, toasty;
  function drawItems(viewer, time, camera) {
    paintMatch.draw(viewer, time, camera);
    roadside.draw(viewer, time);
    flights.sight(viewer, camera);
    toasty?.draw(viewer, time);
  }
  const trickPanel = !split && trickHUD($("#race"), me, beep);
  const paintPanel = !split && paintHUD($("#race"), me, racers, requestSwap, () => special(), sky);
  const moves = !split && footMoves($("#actions"), me, footPressed);
  const dust = footDust(scene, route, racers);
  let mouseSeat = null;
  // Mouse coordinates belong to a viewport. Only send the quantized
  // heading to the simulation, never the local camera or pointer position.
  function pointer(e) {
    if (paused || done || e.pointerType === "touch") return;
    const bounds = renderer.domElement.getBoundingClientRect?.();
    const x = (e.clientX - (bounds?.left ?? 0)) / (bounds?.width || innerWidth);
    const y = (e.clientY - (bounds?.top ?? 0)) / (bounds?.height || innerHeight);
    const pane = views ? views.atPointer(x, y) : { r: me, cam, x, y };
    if (!pane?.r.onFoot || !pane.r.shown || pane.r.ejection) return;
    // Reproject a resting cursor as the player moves or the terrain slopes.
    for (const r of players) r.cursor = null;
    pane.r.cursor = { cam: pane.cam, x: pane.x * 2 - 1, y: 1 - pane.y * 2 };
    if (e.type === "pointerdown" && e.button === 0) {
      mouseSeat = pane.r;
      if (views) held[players.indexOf(mouseSeat)] |= 64 << 5;
      else soloActions |= 64;
    }
  }
  renderer.domElement?.addEventListener("pointermove", pointer, opts);
  renderer.domElement?.addEventListener("pointerdown", pointer, opts);
  window.addEventListener("pointerup", () => { mouseSeat = null; }, opts);
  window.addEventListener("pointercancel", () => { mouseSeat = null; }, opts);
  const actionDown = () => keys.has("KeyF") || keys.has("TouchPaint") || (me.onFoot && mouseSeat === me);
  function footInput(r, sticks, rear) {
    if (!r.onFoot || r.ejection) return 0;
    if (sticks?.aim != null) {
      r.cursor = null;
      r.aimDepth = null;
      r.stickAt = time;
      r.localAim = sticks.aim + (rear ? Math.PI : 0);
    } else if (r.cursor) {
      const { cam, x, y } = r.cursor;
      r.localAim = pointerAim(cam, r, x, y, route, racers) ?? r.localAim;
    }
    const angle = r.localAim ?? 0;
    // As in the desktop game, a deliberate stick movement always wins.
    // Once released, allow a short pause before leading a moving kart.
    r.inputAim = r.marker && !r.flying && !r.cursor && time - r.stickAt >= 8 / 60
      ? stickLead(route, r, racers, time, angle) : angle;
    const axis = sticks?.walk ?? 0;
    return aimBits(r.inputAim) | (axis > 0 ? 1 : axis < 0 ? 2 : 0);
  }
  itemButton.onpointerdown = (e) => {
    if (e.button !== 0) return;
    itemButton.setPointerCapture(e.pointerId);
    keys.add("TouchPaint");
    if (!paused && !done) soloActions |= 64;
  };
  const special = () => { if (!paused && !done) soloActions |= 256; };
  itemButton.oncontextmenu = e => {
    e.preventDefault();
    if (!me.onFoot) special();
  };
  itemButton.onlostpointercapture = itemButton.onpointercancel = itemButton.onpointerup =
    () => keys.delete("TouchPaint");
  const wrap = (d) => ((d % length) + length) % length;
  function direction() {
    return (
      Number(pressedOn("ArrowRight") || keys.has("KeyD")) -
      Number(pressedOn("ArrowLeft") || keys.has("KeyA"))
    );
  }
  // Walking past a station must not block all later challenges.
  function passStations(r) {
    while (!r.returning && r.nextStation && r.nextStation.end <= r.d)
      r.nextStation = r.stations[r.nextStation.index + 1];
  }
  let complete = false;
  const finish = finishClock();
  const quiet = () => {};
  function step(dt, inputs, edge) {
    if(previewLeft>0){previewLeft--;return;}
    const previous = time;
    // Match the desktop grid ticks. The second light spans ticks 60–119.
    time = previous < 0 ? Math.round((previous + dt) * 60) / 60 : previous + dt;
    if (previous < 0) {
      for (const [i, r] of racers.entries()) {
        const bits = inputs?.[i] ?? -1;
        const gas = inputs
          ? bits >= 0 && !!(bits & 1)
          : i === 0 && gasDown();
        const brake = inputs ? !!(bits & 2) : i === 0 && brakeDown();
        preload(r, gas, time, brake);
        if (time === 0) launch(r, gas, time);
      }
    }
    if (time < 0) {
      if (Math.ceil(-time) !== Math.ceil(-previous)) beep(340, 0.21);
      return;
    }
    // Allow five seconds past the lights for shader warmup on slower devices.
    // Freeze compatibility at a shared simulation tick well before the first site.
    if (network ? previous < 5 && time >= 5 : previous < 0) {
      peanuts = peanutChallenge(where, network, shoutPeanut);
      if (peanuts) toasty = peanutView(scene, route, peanuts);
    }
    if (previous < 0) {
      music?.start();
      say("GO!", 920);
    }
    // Resolve every seat's edge in grid order before moving any kart. A
    // simultaneous claim can never depend on whose screen is rendering.
    for (const [j, r] of racers.entries()) {
      if (r.finished != null) continue;
      recover(r, time, inputs ? (inputs[j] ?? -1) < 0 : r.cpu);
      if (r.ejection || r.kart.crash) tumble(r, route, time, dt);
    }
    for (const [j, r] of racers.entries()) {
      const bits = inputs?.[j] ?? -1;
      const action = inputs ? (edge && bits >= 0 ? (bits >>> 5) & 511 : 0) : j ? 0 : soloActions;
      if (r.finished != null) continue;
      if (action & (32 | 128) && (action & 128 ? sky.recall(r, time) : sky.use(r, time))) continue;
      if (action & 128) {
        if (r.driverHP && !r.returning && r.exploring) returnToRoad(r);
        resetKart(r, time);
      }
      else if (action & 32) switchKart(r, racers, time);
    }
    const taps = soloActions;
    soloActions = 0;
    for (const [j, r] of racers.entries()) {
      if (!r.flying && !r.falling) tendCombo(r, time, dt, stopped(r));
      if (r.finished != null) {
        rollOut(r, dt);
        if (r.onFoot) coast(r, dt);
        if (r.air) {
          followRoad(r, frame(r.d, r.x));
          flight(r, time);
        }
        continue;
      }
      if (stopped(r)) continue;
      if (r.cpu && !r.returning && r.exploring && !sky.holds(r)) returnToRoad(r);
      const old = r.d, oldX = r.x;
      const [top, accel, steer, brakes, grass] = handling[r.kart.id];
      const { left } = sector(r.d);
      const ground = frame(r.d, r.x, r.cut);
      followRoad(r, ground);
      if (r.cpu && r.reverse) { shift(r, false); r.v = 0; }
      const bend = frame(r.d + 5 * way(r), 0, r.cut).f.dot(ground.side);
      const fork = route.cuts.find((c) => wrap(c.start - r.d) < 68);
      const bits = inputs?.[j] ?? -1;
      const cpu = inputs ? bits < 0 : j !== 0;
      const local = players.includes(r);
      const gas = cpu || (inputs ? !!(bits & 1) : gasDown());
      const braking = cpu
        ? !r.cut && left < 56 && r.v > 38 * r.classScale && r.boost <= time
        : inputs
          ? !!(bits & 2)
          : brakeDown();
      const dir = cpu ? 0 : inputs ? (bits & 4 ? -1 : bits & 8 ? 1 : 0) : direction();
      const pressure = inputs ? readPressure(bits, network && r.onFoot) : stickPressure();
      const action = cpu ? 0 : inputs ? (bits >>> 5) & 511 : taps | (actionDown() ? 64 : 0);
      const pressed = !!(action & 64);
      const tap = pressed && !r.actionHeld && !(action & (32 | 128));
      r.actionHeld = pressed;
      if (sky.holds(r)) {
        const foot = cpu ? 0 : inputs ? bits : footInput(r, footSticks(), pressedOn("KeyQ"));
        r.aim = network || cpu ? readAim(foot) : r.inputAim ?? readAim(foot);
        sky.move(r, { gas: gas || !!(foot & 1), brake: braking || !!(foot & 2), jump: inputs ? !!(bits & 16) : holding(),
          dir: dir * pressure, press: edge ? action & (7 | 16) : 0, fire: pressed, drop: !!(action & 256) }, cpu, time, dt);
        continue;
      }
      if (inputs && edge && (action & 7))
        doJump(r, action & 2 ? -1 : action & 4 ? 1 : 0, action & 16);
      if (r.crash) {
        // Nobody steers a kart in the air. Stars and high fives on the way
        // still count.
        crashStep(route, r, time, dt);
        passOn(r, racers, time);
        runStation(r, old, time);
        if (local || network && j < humanCount) meetPal(r, old, time);
        continue;
      }
      if (r.onFoot) {
        if (loot.forage(r, time, j) && local) beep(680, .18);
        // The action button paints, so the drop button throws the prize.
        // Until there's a blaster, either one does.
        if (cpu ? r.item != null && time >= r.useAt : (action & 256) || (tap && !r.marker)) loot.use(r, time);
        if (cpu) {
          // Chase whoever drove off with the kart until a spare turns up.
          if (r.returning) runBack(r, route, racers, time, dt);
          else walk(r, route, dt, 0, 1);
          passStations(r);
          continue;
        }
        const foot = inputs ? bits : footInput(r, footSticks(), pressedOn("KeyQ"));
        r.aim = network ? readAim(foot) : r.inputAim ?? readAim(foot);
        const forward = braking || (foot & 2) ? -1 : gas || (foot & 1) ? 1 : 0;
        if (ledBack(r, forward, dir)) {
          runBack(r, route, racers, time, dt);
          if (!r.onFoot) continue;
        } else walk(r, route, dt, dir * pressure, forward, action, inputs ? !!(bits & 16) : holding());
        if (local) footCue(r, beep);
        if (slideAboard(r, racers, time)) {
          if (local) beep(620, .12);
          continue;
        }
        if (!r.returning && crossFlag(r, old, oldX, length, time, dt, finish.deadline)) r.v = footSpeed(r);
        paintMatch.pick(r, time);
        if (r.finished == null) prizes.pick(r, old, time);
        if (pressed) paintMatch.shoot(r, time);
        passStations(r);
        continue;
      }
      if (tap || (action & 256) || (cpu && r.item != null && time >= r.useAt))
        loot.use(r, time, !!(action & 256));
      if (!cpu) turnRound(route, r, dir * pressure, time, dt);
      // Computer drivers pick their own moment to hold on or let go.
      const held = cpu ? showOff(r, time, j) : inputs ? !!(bits & 16) : holding();
      const tricks = r.chain;
      if (r.exploring) {
        ride(r, time, held, dir, braking, route);
        if (explore(route, r, time, dt, dir * pressure, braking, handling[r.kart.id], finish.deadline, gas) && local)
          beep(1046, .32);
        continue;
      }
      if (!cpu) {
        updateDrift(
          r,
          time,
          dt,
          held,
          dir,
          bend,
          local ? beep : quiet,
          pressure,
        );
        steerKart(
          r,
          dt,
          dir,
          bend,
          steer,
          r.reverse ? gas : braking,
          r.assisted,
          pressure,
        );
      } else {
        // Look through the corner, leave space to pass and aim for nearby ramps.
        const style = (j + raceLine) % racers.length;
        const apex = frame(r.d + 24, 0, r.cut).f.dot(frame(r.d, 0, r.cut).side);
        let target =
          rivalLine(r.d, style) + clamp(apex * 4, -2.1, 2.1);
        if (!r.cut) {
          const ramp = pads.find(
            (p) => p.type !== "crate" && wrap(p.d - r.d) < 43,
          );
          if (ramp && style % 2 === 0) target = ramp.x;
          let obstacle, nearest = 18;
          for (const other of racers) {
            const gap = other.d - r.d;
            if (
              other.cut || other.exploring || other.finished != null ||
              gap <= 0 ||
              gap > nearest ||
              other.v >= r.v ||
              Math.abs(other.x - r.x) > 2.9
            )
              continue;
            nearest = gap;
            obstacle = other;
          }
          if (obstacle) {
            // Prefer the open side of the nearest kart. Continuing a pass on
            // the same side avoids weaving when a kart crosses the centre.
            const dx = r.x - obstacle.x;
            let side = Math.abs(dx) > .45 ? Math.sign(dx) : style % 2 ? -1 : 1;
            if (Math.abs(obstacle.x + side * 3.6) > 6) side *= -1;
            target = obstacle.x + side * 3.6;
          }
          target = elbowRoom(r, racers, target, length);
        }

        if (r.cut) target *= 0.48;
        else if (fork && style % 3 === 0)
          target = fork.lane;
        const desired = clamp((target - r.x) * 3, -5, 5);
        r.lateral = T.MathUtils.damp(r.lateral, desired, 9, dt);
        r.x += dt * r.lateral * paceScale;
        r.turn = r.lateral / 6;
        r.heading = T.MathUtils.damp(
          r.heading,
          Math.atan2(r.lateral, Math.max(11, r.v)),
          12,
          dt,
        );
        r.yaw = T.MathUtils.damp(r.yaw, clamp(bend * 2.3, -0.46, 0.46), 7, dt);
        lean(r, bend, dt);
      }
      ride(r, time, held, dir, braking, route);
      if (local && r.chain > tricks) beep(720 + r.chain * 135, 0.14);
      if (!cpu && leaveRoad(route, r)) continue;
      if (r.cut) r.x = clamp(r.x, -4, 4);
      const cap = speedLimit(r, time, top, grass, cpu, j);
      drive(r, time, dt, gas, braking, cap, accel, brakes);
      const onCut = !!r.cut;
      r.travel += way(r) * r.v * dt * paceScale;
      r.bump = T.MathUtils.damp(r.bump || 0, 0, 7, dt);
      advance(route, r, way(r) * progressSpeed(r, bend) * dt, !r.rail && !r.ramp);
      if (r.ramp && r.d < r.ramp.start) r.ramp = null;
      if (!onCut && crossFlag(r, old, oldX, length, time, dt, finish.deadline) && local)
        beep(1046, .32);
      if (r.air || r.ramp || r.rail) followRoad(r, frame(r.d, r.x, r.cut));
      if (r.finished == null) prizes.pick(r, old, time);
      if (!onCut && r.cut && local) beep(830, 0.22);
      if (onCut && !r.cut) r.x = clamp(r.x, -8.2, 8.2);
      if (!r.cut && !onCut && r.finished == null)
        for (const p of pads) {
          const back = r.d < old;
          const gap = wrap(back ? old - p.d : p.d - old);
          if (gap <= 0 || gap > Math.abs(r.d - old) + 1e-8 || r.rail) continue;
          if (p.type === "crate") {
            if (loot.pick(r, p.d, time, j) && local) beep(680, 0.18);
          } else if (!back && !(r.air > 0) && Math.abs(r.x - p.x) < (p.type === "rail" ? 2.55 : 2.75)) {
            r.ramp = { start: old + gap, p };
          }
        }
      r.height = 0;
      if (r.ramp) {
        const { start, p } = r.ramp;
        r.height = 0.16 * (r.d - start);
        if (r.d - start >= 6) {
          if (p.type === "rail") {
            startGrind(r, start, p, ...(cpu ? grindPick(r) : [dir, braking]));
            r.v = Math.max(r.v, Math.min(turboSpeed(r, 46), r.v + 2.5));
            if (local) beep(840, 0.14);
          } else takeoff(r, time, route);
        }
      }
      if (r.rail) {
        r.x = T.MathUtils.damp(r.x, r.rail.x, 22, dt);
        r.lateral = 0;
        if (!braking) r.v = T.MathUtils.damp(r.v, Math.max(r.v, turboSpeed(r, 46)), 4, dt);
        r.height = 1.06;
        // A kart that brakes to a stop halfway drops off, or it could never
        // back up from there.
        if (r.d >= r.rail.end || !r.v) takeoff(r, time, route);
      }
      if (r.air > 0) flight(r, time);
      if (r.finished != null) continue;
      runStation(r, old, time);
      if (local || network && j < humanCount) meetPal(r, old, time);
      if (local && r.fiveAt === time) beep(780, 0.07);
      peanuts?.step(r, old, oldX, time, local && !cpu);
    }
    loot.step(time, dt);
    sky.step(time, dt);
    paintMatch.step(time, dt);
    for (const r of racers) {
      watchDirection(r);
      if (draft(r, racers, dt, time) && r === me) say("Slipstream!", 940);
    }
    // Separate passing rivals, including when they choose the same lane.
    for (let i = 1; i < racers.length; i++)
      for (let j = 0; j < i; j++) {
        const a = racers[i],
          b = racers[j];
        if (
          a.onFoot || b.onFoot || a.exploring || b.exploring || stopped(a) || stopped(b) ||
          a.cut !== b.cut || a.shield > time || b.shield > time ||
          a.finished != null ||
          b.finished != null ||
          Math.abs(a.height - b.height) > 1 ||
          a.rail ||
          b.rail ||
          Math.abs(a.d - b.d) > 3.2 ||
          a.crash || b.crash || ram(a, b, time)
        )
          continue;
        contact(a, b, dt);
      }
    complete = finish.update(racers, time);
    const delta = pace?.check(raceDistance(me) / (length * raceLaps), time);
    if (gap && delta != null) {
      gap.textContent = gapText(delta);
      gap.className = delta <= 0 ? "ahead" : "";
      clearGapAt = time + 3;
    }
    if (gap && time >= clearGapAt) {
      gap.textContent = "";
      clearGapAt = Infinity;
    }
    place = 1 + racers.filter((r) => ranking(r, me) < 0).length;
  }
  const chase = {
    heading: new V(),
    speed: 0,
    surge: 0,
    offset: 0,
    rise: 0,
    look: 0,
    pitch: 0,
  };
  function draw(dt) {
    for (let r of racers) {
      const shown = displayPose(r, complete ? 1 : remainder * 60);
      const ground = shown.ground = drivingFrame(route, r, shown);
      r.surface = route.surfaceAt(r.d, r.cut);
      r.base.position.copy(ground.pos);
      flights.fit(r);
      fitKart(r, rigs.get(r.kart.id), scene, route);
      pose(r, time, dt, ground, shown);
      if (afoot(r) && !r.ejection) runningPose(r, shown, dt);
      loosePose(r, rigs.get(r.kart.id), time, dt, complete ? 1 : remainder * 60, scene, route);
      if (r.flying || r.falling) flights.pose(r, shown, time);
      // A small shadow for small feet, smaller still from high up.
      r.blob.scale.setScalar(r.onFoot ? .5 - .06 * Math.min(4, shown.height) : 1);
      playground?.greet(r, time);
    }
    flights.draw(time, dt);
    coats.draw(time, players);
    for (const emit of effects) emit(time, dt);
    dust.draw(time, dt);
    crashes.draw(time, dt);
    animals?.tick(time);
    prizes.draw(time, racers);
    loot.draw(time);
    $("#race").classList?.toggle?.("preview",previewLeft>0);
    if(previewLeft>0){panorama();return;}
    if (views) {
      views.draw(dt, time);
      const lead = players.reduce((a, b) => (a.v > b.v ? a : b));
      engine(
        lead.v,
        lead.slide && !lead.air ? 1 + lead.level * 0.2 : 0,
        time >= 0 && lead.boost > time && !lead.braking,
        turboPulse(lead, time),
      );
      return;
    }
    trickPanel.update(time);
    if (timer) timer.textContent = clock(me.finished ?? time);
    if (purse) {
      purse.textContent = String(me.coins).padStart(2, "0") + "/10";
      purse.className =
        (me.coins === 10 ? "full" : "") +
        (time - me.gleam < 0.105 ? " pulse" : "");
    }
    const turbo = me.turboEnd > time && me.boost > time;
    const level = me.slide ? me.level : turbo ? me.turboLevel : 0;
    const fill = me.slide
      ? driftMeter(me.charge)
      : turbo
        ? (me.turboEnd - time) / (me.turboEnd - me.turboStart)
        : 0;
    charge.textContent = me.slide
      ? level === 4
        ? "Release!"
        : "Drift"
      : turbo
        ? "Turbo"
        : "";
    charge.className = "level" + level + (fill > 0 ? " charging" : "");
    charge.style?.setProperty("--fill", fill);
    if (!charge.textContent && me.draft > 0) {
      charge.textContent = "Drafting";
      charge.className = "level1 charging";
      charge.style?.setProperty("--fill", me.draft);
    }
    const ground = travelView(chase, me, me.shown.ground, dt);
    const { pos, f, side, grade, facing } = ground;
    lighting(pos, f);
    const portrait = cam.aspect < 0.85;
    const boosting = time >= 0 && me.boost > time && !me.braking;
    const exitPulse = turboPulse(me, time);
    const damp = T.MathUtils.damp;
    trailSpeed(chase, me, dt);
    // Keep the lens calm during the small landing kick. Wind up while
    // charging, then open the view briefly on turbo release.
    const landingKick =
      time - me.landed < 0.24 && me.boost - time <= 0.23 && !turbo;
    const surge = boosting && !landingKick ? 1 + 0.31 * exitPulse : 0;
    chase.surge = damp(chase.surge, surge, surge > chase.surge ? 16 : 6, dt);
    chase.offset = damp(
      chase.offset,
      way(me) * me.lateral * 0.06 + me.yaw * 0.84,
      8,
      dt,
    );
    const ahead = lookAhead(chase, me, ground, route, me.shown);
    const upcoming = ahead.f;
    chase.pitch = damp(chase.pitch, grade * 0.52 + ahead.grade * 0.23, 7, dt);
    chase.look = damp(
      chase.look,
      clamp(upcoming.dot(side) * 3 + me.heading * 2.4, -2.3, 2.3),
      6,
      dt,
    );
    chase.rise = followHeight(chase.rise, me, dt);
    const pull = crashPull(chase, me, dt);
    // Ease around tight apexes without pinning the camera to the kart's yaw.
    chaseDirection(chase.heading, f, dt);
    const forward = f.clone().lerp(chase.heading, 0.52).normalize();
    const sway = portrait ? 0.53 : 1;
    const rear = pressedOn("KeyQ");
    const look = rear ? -1 : 1;
    const zoom = [0, 2.2, -1.42][view];
    const back = (portrait ? 9 : 7.45) + zoom + chase.surge * 0.45 + chase.stretch + 2.6 * pull;
    cam.position
      .copy(pos)
      .addScaledVector(
        forward,
        -look * back,
      )
      .addScaledVector(side, -sway * chase.offset);
    const landingAge = time - (me.landed ?? -10);
    const kick =
      landingAge > 0 && landingAge < 0.38
        ? Math.sin(landingAge * 19) * Math.exp(-landingAge * 9)
        : 0;
    cam.position.y =
      pos.y -
      look * chase.pitch * back +
      4.65 -
      Math.min(0.23, (me.impactSpeed ?? 0) * 0.012) * kick +
      zoom * 0.55 -
      0.52 * chase.speed -
      0.29 * Math.abs(me.yaw) +
      chase.rise * 0.64 + 0.8 * pull;
    cam.lookAt(
      pos
        .addScaledVector(f, look * 6.7)
        .addScaledVector(
          side,
          (me.exploring ? 0 : -me.x * facing * (portrait ? 0.06 : 0.24)) +
            look * (chase.look + me.yaw * 0.74) * sway,
        )
        .add(new V(0, 0.81 + chase.rise * 0.72 + look * chase.pitch * 6.7, 0)),
    );
    cam.rotateZ(-me.yaw * 0.031 - chase.look * 0.012);
    cam.fov = 57 + chase.speed ** 2 * 10 + chase.surge * 8.4 + Math.abs(me.yaw) * 1.6;
    cam.updateProjectionMatrix();
    if (me.flying || me.falling) flightCamera(cam, me, chase, dt, rear, route);
    else {
      chase.flight = null;
      if (me.onFoot) footCamera(cam, me, rear);
    }
    fiveKick(cam, me, time);
    cam.updateMatrixWorld();
    me.buddy?.update(time, me.stars, cam);
    radar.draw(dt, f);
    // The driver badges on the map replace floating names over the road.
    for (const r of racers) {
      if (r === me) continue;
      const gap = ((r.d - me.d + length * 5.5) % length) - length / 2;
      r.base.visible = inView(me, gap, facing, rear);
    }
    const status = `<strong>${place}<sup>${ordinal(place)}</sup><sub>/${racers.length}</sub></strong><span>Lap ${me.lap}/${raceLaps} · ${me.cc}cc</span>`;
    if (hud.innerHTML !== status) hud.innerHTML = status;
    const offroad =
      !me.air && !me.flying && !me.falling && (me.exploring ? !me.exploring.paved : Math.abs(me.x) > (me.cut ? 3.35 : 6.65));
    speed.classList?.toggle("offroad", offroad);
    alert.textContent =
      time < 0
        ? Math.ceil(-time)
        : time < until
          ? message
          : "";
    if (time >= 0) {
      const notice = !me.returning && drivingNotice(me, padActive() ? "View" : touch ? "Tap here" : "R", time);
      alert.textContent = notice || paintStatus(me, time) || alert.textContent;
    }
    alert.classList?.toggle("recall", !!(touch && !me.returning && me.exploring && !me.flying && !me.falling));
    alert.classList?.toggle("notice", time > 1);
    speed.style?.setProperty("--fill", Math.min(1, afoot(me) ? footSpeed(me) / 20 : me.v / me.topSpeed));
    speed.textContent = Math.round((afoot(me) ? footSpeed(me) : me.v) / MPS_PER_MPH) + " mph";
    // Give a nearby shortcut priority over the sharp turn warning.
    const fork = !me.cut && route.cuts.find((c) => wrap(c.start - me.d) < 83);
    const bend = frame(me.d + 9).side.dot(frame(me.d + 44).f);
    const cue = rear
      ? "rear"
      : me.cut || me.exploring || me.finished != null || time < 0
        ? ""
        : fork
          ? "fork"
          : Math.abs(bend) > 0.57
            ? "braking"
            : "";
    const left = (fork?.side ?? bend) < 0;
    const hint =
      cue === "rear"
        ? "Rear view"
        : cue === "fork"
          ? "Shortcut"
          : "Sharp turn";
    const label = !cue
      ? ""
      : cue === "rear"
        ? hint
        : left
          ? "◀ " + hint
          : hint + " ▶";
    if (road.textContent !== label) road.textContent = label;
    road.className = cue + (cue && left ? " left" : "");
    if (road.dataset)
      road.dataset.distance =
        cue === "fork" ? Math.ceil(wrap(fork.start - me.d)) + "m" : "";
    const pad = padActive();
    const hintKey = pad ? padKeys()[0] : touch ? "Gas" : keyName("KeyW")+" / "+keyName("ArrowUp");
    const pedal = flightHint(me, time, pad ? { gas: padKeys()[0], down: padKeys()[1], up: padKeys()[2], fire: padKeys()[3], drop: "LS" }
      : touch ? null
        : { gas: hintKey, down: keyName("KeyS"), up: keyName("Space"), fire: keyName("ControlLeft"), drop: keyName("KeyX") }) ||
      pedalHint(me, time, hintKey) || parkedHint(me, sky, pad ? "LB" : touch ? "" : keyName("KeyE"));
    if (gasHint.textContent !== pedal) gasHint.textContent = pedal;
    const classic = getLayout() === "classic";
    const paintKey = pad ? (classic ? "B" : "LT") : keyName("ControlLeft");
    const throwKey = pad ? "LS" : keyName("KeyX");
    drawAction(me, time, touch && !pad ? "" : paintKey, throwKey);
    drawStars(time, touch && !pad ? "Item" : paintKey, rear);
    playground?.draw(me, time, rear);
    drawItems(me, time, cam);
    paintPanel.update(time, pad ? "LB" : touch ? "" : keyName("KeyE"), pad || !touch ? throwKey : "");
    const [, slideKey, rollKey] = pad ? footKeys() : touch ? [] : seatMoves.wasd;
    moves.update(slideKey, rollKey);
    const prompt = me.flying ? "Climb · Space" : me.falling ? "Whee!" : me.onFoot ? "Jump · Space" : me.crash ? crashPrompt(me) : jumpPrompt(me, time);
    const binding = pad ? (afoot(me) ? footKeys()[0] : classic ? "A" : "RB") : keyName("Space");
    hopButton.textContent = prompt.replace("Space", binding);
    if (hopButton.dataset) {
      hopButton.dataset.prompt = me.slide
        ? me.level === 4
          ? "Max"
          : "Drift"
        : prompt.split(" · ")[0];
      hopButton.dataset.binding = binding;
    }
    $("#race").classList?.toggle("rear-view", rear);
    const pedalWord = me.flying ? "Down" : "Brake";
    if (brakeButton && brakeButton.textContent !== pedalWord) brakeButton.textContent = pedalWord;

    engine(
      me.v,
      me.slide && !me.air ? 1 + me.level * 0.2 : 0,
      boosting,
      exitPulse,
    );
    renderer.render(scene, cam);
  }
  if (split)
    players.forEach((r, i) => {
      const device = split.devices[i];
      r.gasKey = device === "wasd" ? keyName("KeyW") : device === "arrows" ? keyName("ArrowUp") : padKeys()[0];
      r.hopKey = device === "wasd" ? keyName("Space") : device === "arrows" ? keyName("ShiftRight") : getLayout() === "classic" ? "A" : "RB";
      r.swapKey = device === "wasd" ? keyName("KeyE") : device === "arrows" ? keyName("Comma") : "LB";
      r.brakeKey = device === "wasd" ? keyName("KeyS") : device === "arrows" ? keyName("ArrowDown") : padKeys()[1];
      r.dropKey = device === "wasd" ? keyName("KeyX") : device === "arrows" ? keyName("Semicolon") : "LS";
      r.throwKey = r.dropKey;
      r.footKeys = seatMoves[device] ?? footKeys();
      r.resetKey = device === "wasd" ? keyName("KeyR") : device === "arrows" ? keyName("Backspace") : "View";
      r.itemKey =
        device === "wasd"
          ? keyName("ControlLeft")
          : device === "arrows"
            ? keyName("Enter")
            : getLayout() === "classic"
              ? "B"
              : "LT";
    });
  const views =
    split &&
    splitView({
      far: cam.far,
      renderer,
      scene,
      route,
      racers,
      players,
      lighting,
      ranking,
      radar,
      drawCrates: loot.drawCrates,
      drawPaint: drawItems,
      drawZelda: animals.zelda,
      playground,
      sky,
      beep,
    });
  const held = players.map(() => 0);
  const splitInput =
    split &&
    createSplitInput(split.devices, {
      pause,
      disconnect: pause,
      rebind(i, id) {
        split.devices[i] = id;
        const hints = $("#seatHints");
        if (hints) hints.innerHTML = split.controls();
      },
    });
  function pollSeats() {
    const states = splitInput.poll(players);
    if (paused || $("dialog").open) return;
    states.forEach(({ mask, actions, pressure, rear, view, aim, walk }, i) => {
      const r = players[i];
      r.rear = rear;
      if (view) r.view = ((r.view || 0) + 1) % 3;
      const state = mask | (pressure << 15) | footInput(r, { aim, walk }, rear);
      if (mouseSeat === r && r.onFoot) actions |= 64;
      // Preserve taps across render frames shorter than a simulation tick.
      held[i] = state | (held[i] & (511 << 5)) | (actions << 5);
    });
  }
  let remainder = 0, streaming = false, paradeTime = 0;
  function onlineControls() {
    const side = direction(), brake = brakeDown(), gas = gasDown();
    const paint = actionDown();
    const mask = (gas ? 1 : 0) | (brake ? 2 : 0) | (side<0 ? 4 : side>0 ? 8 : 0) | (holding() ? 16 : 0);
    const pressure = side ? Math.round(255*stickPressure()) : 0;
    const bits = mask | ((soloActions | (paint ? 64 : 0))<<5) | pressureBits(pressure, me.onFoot) |
      footInput(me, footSticks(), pressedOn("KeyQ"));
    network.input((paused ? 0 : bits) | (steering[0] ? 0 : 1<<23));
    soloActions = 0;
  }
  function onlineSteps(dt) {
    if(network.rows){complete=true;return;}
    if(complete)return;
    onlineControls();
    const queue = network.queue;
    if (!streaming && queue.length < 4) return;
    streaming = true;
    remainder += dt;
    // Keep all ordered commands. Absorb jitter without speeding up the physics.
    let due = Math.min(queue.length,queue.length>120?300:60,Math.max(Math.floor(remainder*60),queue.length-6));
    while (due-- > 0 && !complete) {
      if (!due) for (const r of racers) rememberPose(r);
      const inputs = queue.shift();
      inputs.forEach((bits,i) => {
        racers[i].cpu = bits < 0;
        if (bits >= 0) {
          racers[i].assisted = !(bits & (1<<23));
          inputs[i] &= ~(1<<23);
        }
      });
      step(1/60, inputs, true);
      remainder -= 1/60;
    }
    remainder = clamp(remainder,0,1/60);
    if (!queue.length) streaming = false;
  }
  function loop(now) {
    if (paused && splitInput) graphicsStatus();
    if (lost) {
      raf = requestAnimationFrame(loop);
      return;
    }
    if (!paused && !done && time > 0 && graphics === "Auto" && adaptive.sample(now - last))
      resize();
    setWalking(!split && !done && afoot(me));
    const frameDt = clamp((now - last) / 1000, 0, 0.18);
    let dt = frameDt;
    last = now;
    if (done) {
      ceremony.draw(frameDt);
      coats.draw(paradeTime += frameDt);
      renderer.render(scene, cam);
    } else if (!paused || network) {
      if (network) onlineSteps(dt);
      else if (split && !$("dialog").open) pollSeats();
      if (!network && !paused) remainder += dt;
      const ticking = !paused && remainder + 1e-9 >= 1 / 60;
      while (!network && !paused && remainder + 1e-9 >= 1 / 60) {
        if (remainder + 1e-9 < 2 / 60) for (const r of racers) rememberPose(r);
        step(1 / 60, split ? held : undefined, true);
        if (split)
          // A held paint button spans every fixed tick on a slow screen.
          // Consume hop, reset and other one-shot commands just once.
          for (let i = 0; i < held.length; i++) held[i] &= ~((511 ^ 64) << 5);
        remainder -= 1 / 60;
        if (complete) break;
      }
      if (split && ticking) for (let i = 0; i < held.length; i++) held[i] &= ~(64 << 5);
      draw(frameDt);
      if (me.secondsLeft == null && finish.end - time < .36)
        $("#race").style?.setProperty("--finish-shade", clamp(1 - (finish.end - time) / .36, 0, 1));
      if (network && complete && !network.rows) {
        const laps=Array(racers.length).fill(0);
        for(const r of racers)laps[r.id]=Math.round((r.bestLap??0)*1000);
        network.finish([...racers].sort(ranking).flatMap(r=>[
          r.id,r.finished==null ? -1-clamp(Math.floor(100*raceDistance(r)/(raceLaps*length)),0,99) : Math.round(r.finished*1000),
          r.tags??0,r.stars??0,r.highFives??0,0
        ]),laps);
      } else if (complete) {
        done = true;
        if(network) closeKeys();
        paradeTime = time;
        if (network && paused) $("dialog").close();
        music?.victory();
        splitInput?.dispose();
        views?.dispose();
        route.furniture.visible = false;
        keys.clear();
        animals?.dispose();
        prizes.dispose();
        loot.dispose();
        paintMatch.dispose();
        roadside.dispose();
        toasty?.dispose();
        flights.dispose();
        // Seat every driver for the parade, including on-foot finishers.
        crashes.dispose();
        for (const r of racers) {
          sky.release(r);
          if (r.onFoot) r.height = 0;
          r.onFoot = false;
          r.crash = r.kart.crash = r.ejection = r.rock = null;
          fitKart(r, rigs.get(r.kart.id), scene, route);
        }
        dust.dispose();
        setWalking(false);
        for (const emit of effects) emit.dispose();
        engine(null);
        const order = [...racers].sort(ranking);
        if(network) {
          for(let i=0;i<order.length;i++) {
            const [id,ms,tags,stars,highFives]=network.rows.slice(i*6,i*6+5);
            const r=order[i]=racers.find(r=>r.id===id);
            Object.assign(r,{finished:ms<0?null:ms/1000,tags,stars,highFives,progress:-ms-1});
          }
        }
        place = order.indexOf(me) + 1;
        const newStars = onFinish?.({
          time,
          driverTime: me.finished ?? null,
          dnf: me.finished == null,
          order: order.map((r) => names[r.id]),
          ids: order.map((r) => r.id),
          place,
          tags: me.finished == null ? null : me.tags,
          stars: me.finished == null ? null : me.stars,
          scores: players.map(raceScore),
          coins: me.finished == null ? null : me.coins,
        });
        ceremony = parade({
          network,
          playground,
          nextCourse,
          replayLabel,
          party: !!plan,
          newStars,
          best,
          scene,
          cam,
          route,
          lighting,
          order,
          players,
          me,
          time: me.finished ?? time,
          start,
          home,
        });
        ceremony.draw(0);
        renderer.render(scene, cam);
      }
    }
    raf = requestAnimationFrame(loop);
  }
  beep(340, 0.21);
  loop(last);
  return {
    pause,
    get guideContext() {
      if (paused) return { player: players[pauseSeat], time };
    },
    dispose() {
      $("#race").style?.removeProperty?.("--finish-shade");
      alert.classList?.remove("recall");
      $("#race").classList?.remove("preview","rear-view");
      engine(null);
      ceremony?.dispose();
      if (trickPanel) trickPanel.dispose();
      if (paintPanel) paintPanel.dispose();
      if (moves) moves.dispose();
      playground?.dispose();
      for (const r of players) r.buddy?.dispose();
      if (!done) {
        splitInput?.dispose();
        views?.dispose();
        animals?.dispose();
        prizes.dispose();
        loot.dispose();
        paintMatch.dispose();
        roadside.dispose();
        toasty?.dispose();
        flights.dispose();
        dust.dispose();
        setWalking(false);
        crashes.dispose();
        for (const emit of effects) emit.dispose();
      }
      coats.dispose();
      paint.dispose();
      lighting();
      me.base.traverse((o) => {
        if (o.isInstancedMesh) {
          o.material.dispose();
          o.dispose();
          o.geometry.dispose();
        }
      });
      cancelAnimationFrame(raf);
      events.abort();
      $("#pause").onclick = null;
      itemButton.oncontextmenu = null;
      for (const b of [itemButton, hopButton, ...document.querySelectorAll("[data-key]")]) {
        b.onpointerdown = b.onpointerup = b.onpointercancel = b.onlostpointercapture = null;
      }
      renderer.renderLists?.dispose();
      disposeCourse(world);
      radar.dispose();

      for (const r of racers) r.m.traverse((m) => m.geometry?.dispose());
      for (const { chassis } of rigs.values())
        if (chassis.parent === scene) chassis.traverse(m => m.geometry?.dispose());
    },
  };
}
