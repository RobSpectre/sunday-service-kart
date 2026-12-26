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
import { stickPressure, getLayout, padActive, footSticks, isControllerEvent } from "./gamepad.js";
import { padKeys, pedalHelp, pedalHint } from "./controls.js";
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
  perform,
  flight,
  exhaust,
} from "./driving.js";
import * as T from "three";
import { gridSlot, ordinal, rivalPace } from "./starting-grid.js";
import { elbowRoom, rivalLine } from "./pack.js";
import { group, startingGrid, regulars, names, classHandling, MPS_PER_MPH } from "./models.js";
import { chassisOf } from "./costumes.js";
import { defaultCC, engineClass } from "./engine-class.js";
import { kartRig, fitKart, runningPose, tumblePose } from "./kart-rig.js";
import { recover, resetKart, stopped, switchKart, walk, runBack, tumble } from "./kart-party.js";
import { actionHUD, paintHUD, paintHelp, paintStatus } from "./paint-hud.js";
import { sharonAnimals } from "./sharon-animals.js";

import { circuit } from "./courses.js";
import { cloudCarnival, isGrandPrix } from "./catalog.js";
import { gapText } from "./lap-pace.js";
const $ = (s) => document.querySelector(s),
  V = T.Vector3,
  clamp = T.MathUtils.clamp;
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
  const route = circuit(scene, where, false, plan),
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
    base.add(m, shade.clone());
    base.children[1].position.y = 0.094;
    return {
      id,
      base,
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
      hit: 0,
      cut: null,
      turn: 0,
      lateral: 0,
      // Their pace is set at the grid. A good driver can pull away.
      pace: handling[id][0] * rivalPace(j, humanCount, grid.length, random()),
      count: j,
      air: 0,
      spin: 0,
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
  const gasHint = $("#gasHint");
  // Releasing one device must not cancel a pedal still held on another.
  const pressedOn = code => keys.has(code) || keys.has("Pad" + code) || keys.has("Touch" + code);
  const gasDown = () => keys.has("KeyW") || pressedOn("ArrowUp");
  const brakeDown = () => keys.has("KeyS") || pressedOn("ArrowDown");
  const holding = () =>
    keys.has("Space") ||
    keys.has("TouchHop") ||
    keys.has("ShiftLeft") ||
    keys.has("ShiftRight") ||
    keys.has("KeyC");
  function doJump(r, side, braking) {
    if (r.finished == null && !r.onFoot && !stopped(r) && jump(r, time, side, braking) && players.includes(r))
      beep(r.chain ? 720 + r.chain * 135 : side ? 460 : 350, 0.14);
  }
  function jumpPressed() {
    if (paused || done || time < 0) return;
    const side = direction();
    const brake = brakeDown();
    if (network) soloActions |= (side<0 ? 2 : side>0 ? 4 : 1) | (brake ? 16 : 0);
    else doJump(me, side, brake);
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
    : pedalHelp() + "<p>Steer with A and D or the arrows. Tap Space to hop. Use F or " + (getLayout() === "classic" ? "B" : "LT") + " for items and paint.</p>";
  function pause() {
    if (paused || done || $("dialog").open) return;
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
        drivingKeys() + paintHelp + '<div id="pauseAssist"></div><button class="graphics"></button><button class="music-level"></button><p id="displayStatus"></p>',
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
    if (!paused && !done && me.exploring) soloActions |= 128;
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
          else start();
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
    if (e.type === "keydown" && !e.repeat) {
      if (e.code === "KeyV") view = (view + 1) % 3;
      if (e.code === "KeyR" && time >= 0) soloActions |= 128;
      if (e.code === "KeyG" && time >= 0) soloActions |= 256;
    }
    if (e.code === "KeyE" || e.code === "KeyF" || e.code === "Space") {
      e.preventDefault();
      if (e.repeat) return;
      if (e.code === "KeyE") {
        if (e.type === "keydown") requestSwap();
      } else if (e.code === "KeyF") {
        if (e.type === "keydown") {
          keys.add(e.code);
          soloActions |= 64;
        } else keys.delete(e.code);
      } else if (e.type === "keydown") {
        keys.add("Space");
        jumpPressed();
      } else {
        keys.delete("Space");
      }
      return;
    }
    if (e.code.startsWith("Arrow")) e.preventDefault();
    const shared = e.code.startsWith("Arrow") || e.code === "KeyQ";
    const code = shared && isControllerEvent(e) ? "Pad" + e.code : e.code;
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
  const loot = kartItems(scene, route, racers, players,
    network?.seed ?? Math.floor(random() * 4294967296), say, beep);
  if ($("#race").style?.setProperty) itemIcons($("#race"));
  const drawAction = !split && actionHUD(itemButton, beep);
  const roadside = roadsideView(scene, route);
  let peanuts, toasty;
  function drawItems(viewer, time, camera) {
    paintMatch.draw(viewer, time, camera);
    roadside.draw(viewer, time);
    toasty?.draw(viewer, time);
  }
  const paintPanel = !split && paintHUD($("#race"), me, racers, requestSwap, () => special());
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
      r.localAim = pointerAim(cam, r, x, y, route) ?? r.localAim;
    }
    const angle = r.localAim ?? 0;
    // As in the desktop game, a deliberate stick movement always wins.
    // Once released, allow a short pause before leading a moving kart.
    r.inputAim = r.marker && !r.cursor && time - r.stickAt >= 8 / 60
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
  let complete = false;
  const finish = finishClock();
  const quiet = () => {};
  function step(dt, inputs, edge) {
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
      if (r.ejection) tumble(r, route, time, dt);
    }
    for (const [j, r] of racers.entries()) {
      const bits = inputs?.[j] ?? -1;
      const action = inputs ? (edge && bits >= 0 ? (bits >>> 5) & 511 : 0) : j ? 0 : soloActions;
      if (r.finished != null) continue;
      if (action & 128) {
        if (r.driverHP && !r.returning && r.exploring) returnToRoad(r);
        resetKart(r, time);
      }
      else if (action & 32) switchKart(r, racers, time);
    }
    const taps = soloActions;
    soloActions = 0;
    for (const [j, r] of racers.entries()) {
      if (r.finished != null) {
        rollOut(r, dt);
        if (r.air) {
          followRoad(r, frame(r.d, r.x));
          flight(r, time, false);
        }
        continue;
      }
      if (stopped(r)) continue;
      if (r.cpu && !r.returning && r.exploring) returnToRoad(r);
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
      if (inputs && edge && (action & 7))
        doJump(r, action & 2 ? -1 : action & 4 ? 1 : 0, action & 16);
      if (r.onFoot) {
        if (loot.forage(r, time, j) && local) beep(680, .18);
        // The action button paints, so the drop button throws the prize.
        // Until there's a blaster, either one does.
        if (cpu ? r.item != null && time >= r.useAt : (action & 256) || (tap && !r.marker)) loot.use(r, time);
        if (cpu) {
          if (r.returning) runBack(r, route, racers, time, dt);
          continue;
        }
        const foot = inputs ? bits : footInput(r, footSticks(), pressedOn("KeyQ"));
        r.aim = network ? readAim(foot) : r.inputAim ?? readAim(foot);
        const forward = gas || (foot & (1 | 16)) || (!inputs && holding());
        walk(r, route, dt, dir * pressure, braking || (foot & 2) ? -1 : forward ? 1 : 0);
        if (!r.returning) crossFlag(r, old, oldX, length, time, dt, finish.deadline);
        paintMatch.pick(r, time);
        if (r.finished == null) prizes.pick(r, old, time);
        if (pressed) paintMatch.shoot(r, time);
        // Walking past a station must not block all later challenges.
        while (!r.returning && r.nextStation && r.nextStation.end <= r.d)
          r.nextStation = r.stations[r.nextStation.index + 1];
        continue;
      }
      if (tap || (action & 256) || (cpu && r.item != null && time >= r.useAt))
        loot.use(r, time, !!(action & 256));
      if (!cpu) turnRound(route, r, dir * pressure, time, dt);
      if (r.exploring) {
        if (explore(route, r, time, dt, dir * pressure, braking, handling[r.kart.id], finish.deadline, gas) && local)
          beep(1046, .32);
        continue;
      }
      if (!cpu) {
        updateDrift(
          r,
          time,
          dt,
          inputs ? bits & 16 : holding(),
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
      }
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
          if (gap <= 0 || gap > Math.abs(r.d - old) + 1e-8 || r.air > 0 || r.rail || back && p.type !== "crate")
            continue;
          if (p.type === "crate") {
            if (loot.pick(r, p.d, time, j) && local) beep(680, 0.18);
          } else if (Math.abs(r.x - p.x) < (p.type === "rail" ? 2.55 : 2.75)) {
            r.ramp = { start: old + gap, p };
          }
        }
      r.height = 0;
      if (r.ramp) {
        const { start, p, move, side } = r.ramp;
        r.height = 0.16 * (r.d - start);
        if (r.d - start >= 6) {
          if (p.type === "rail") {
            r.rail = { end: start + p.size, x: p.x };
            r.v = Math.max(r.v, Math.min(turboSpeed(r, 46), r.v + 2.5));
            r.ramp = null;
            if (local) say("Grinding!", 840);
          } else takeoff(r, time);
          if (move) perform(r, time, move, side);
          else if (p.type === "party") perform(r, time, ["360", "Flip", "Roll"][r.id % 3]);
        }
      }
      if (r.rail) {
        r.x = T.MathUtils.damp(r.x, r.rail.x, 22, dt);
        r.lateral = 0;
        if (!braking) r.v = T.MathUtils.damp(r.v, Math.max(r.v, turboSpeed(r, 46)), 4, dt);
        r.height = 1.06;
        if (r.d >= r.rail.end) takeoff(r, time);
      }
      if (r.air > 0) {
        if (
          cpu &&
          time - r.jump > 0.1 + 0.24 * r.chain &&
          r.chain < 1 + (j % 3)
        )
          perform(r, time, ["360", "Flip", "Roll"][r.id % 3]);
        flight(r, time, local, say);
      }
      if (r.finished != null) continue;
      runStation(r, old, time);
      if (local || network && j < humanCount) meetPal(r, old, time);
      if (local && r.fiveAt === time) beep(780, 0.07);
      peanuts?.step(r, old, oldX, time, local && !cpu);
    }
    loot.step(time, dt);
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
          Math.abs(a.d - b.d) > 3.2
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
      fitKart(r, rigs.get(r.kart.id), scene, route);
      pose(r, time, dt, ground, shown);
      if (r.ejection) tumblePose(r, shown, time);
      else if (r.onFoot) runningPose(r, shown);
      else if (peanuts) r.m.rotation.y += peanuts.turn(r, time);
      playground?.greet(r, time);
    }
    coats.draw(time, players);
    for (const emit of effects) emit(time, dt);
    animals?.tick(time);
    prizes.draw(time, racers);
    loot.draw(time);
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
      : me.chain && !me.hopping
        ? me.trickName + (me.chain > 1 ? " ×" + me.chain : "")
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
    chase.rise = damp(chase.rise, me.shown.height, 10, dt);
    // Ease around tight apexes without pinning the camera to the kart's yaw.
    chaseDirection(chase.heading, f, dt);
    const forward = f.clone().lerp(chase.heading, 0.52).normalize();
    const sway = portrait ? 0.53 : 1;
    const rear = pressedOn("KeyQ");
    const look = rear ? -1 : 1;
    const zoom = [0, 2.2, -1.42][view];
    const back = (portrait ? 9 : 7.45) + zoom + chase.surge * 0.45 + chase.stretch;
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
      chase.rise * 0.64;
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
    if (me.onFoot) footCamera(cam, me, rear);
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
      !me.air && (me.exploring ? !me.exploring.paved : Math.abs(me.x) > (me.cut ? 3.35 : 6.65));
    speed.classList?.toggle("offroad", offroad);
    alert.textContent =
      time < 0
        ? Math.ceil(-time)
        : time < until && !(message === "Grinding!" && !me.rail)
          ? message
          : "";
    if (time >= 0) {
      const notice = !me.returning && drivingNotice(me, padActive() ? "View" : touch ? "Tap here" : "R", time);
      alert.textContent = notice || paintStatus(me, time) || alert.textContent;
    }
    alert.classList?.toggle("recall", !!(touch && !me.returning && me.exploring));
    alert.classList?.toggle("notice", time > 1);
    speed.style?.setProperty("--fill", Math.min(1, me.v / me.topSpeed));
    speed.textContent = Math.round(me.v / MPS_PER_MPH) + " mph";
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
    const hintKey = pad ? padKeys()[0] : touch ? "Gas" : "W / ↑";
    const pedal = pedalHint(me, time, hintKey);
    if (gasHint.textContent !== pedal) gasHint.textContent = pedal;
    const classic = getLayout() === "classic";
    const paintKey = pad ? (classic ? "B" : "LT") : "F";
    drawAction(me, time, touch && !pad ? "" : paintKey, pad ? "LS" : "G");
    drawStars(time, touch && !pad ? "Item" : paintKey, rear);
    playground?.draw(me, time, rear);
    drawItems(me, time, cam);
    paintPanel.update(time, pad ? "LB" : touch ? "" : "E", pad ? "LS" : touch ? "" : "G");
    const prompt = me.onFoot ? "Run · Space" : jumpPrompt(me, time);
    const binding = pad ? (classic ? "A" : "RB") : "Space";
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
      r.gasKey = device === "wasd" ? "W" : device === "arrows" ? "↑" : padKeys()[0];
      r.swapKey = device === "wasd" ? "E" : device === "arrows" ? "," : "LB";
      r.dropKey = device === "wasd" ? "G" : device === "arrows" ? ";" : "LS";
      r.resetKey = device === "wasd" ? "R" : device === "arrows" ? "Backspace" : "View";
      r.itemKey =
        device === "wasd"
          ? "F"
          : device === "arrows"
            ? "Enter"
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
    const states = splitInput.poll();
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
    onlineControls();
    const queue = network.queue;
    if (!streaming && queue.length < 4) return;
    streaming = true;
    remainder += dt;
    // Keep all ordered commands. Absorb jitter without speeding up the physics.
    let due = Math.min(queue.length,60,Math.max(Math.floor(remainder*60),queue.length-6));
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
      if (complete) {
        done = true;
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
        // Seat every driver for the parade, including on-foot finishers.
        for (const r of racers) {
          r.onFoot = false;
          fitKart(r, rigs.get(r.kart.id), scene, route);
        }
        for (const emit of effects) emit.dispose();
        engine(null);
        const order = [...racers].sort(ranking);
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
    dispose() {
      $("#race").style?.removeProperty?.("--finish-shade");
      alert.classList?.remove("recall");
      $("#race").classList?.remove("rear-view");
      engine(null);
      ceremony?.dispose();
      if (paintPanel) paintPanel.dispose();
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
