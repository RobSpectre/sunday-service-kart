import { createSplitInput } from "./split-input.js";
import { splitView } from "./split-view.js";
import { minimap } from "./minimap.js";
import { contact, drive, followRoad, turboPulse } from "./dynamics.js";
import { itemEffects, moveProp } from "./item-effects.js";
import { moveRearItem } from "./rear-items.js";
import { items, itemReel, drawItem } from "./pickups.js";
import { clock } from "./championship.js";
import { stickPressure, getLayout, padActive } from "./gamepad.js";
import { rewards, preload, launch, draft } from "./rewards.js";
import { parade } from "./celebration.js";
import { pose } from "./motion.js";
import { advance } from "./routes.js";
import { roadside } from "./roadside.js";
import { detail } from "./detail.js";
import {
  boost,
  turboSpeed,
  speedLimit,
  updateDrift,
  steerKart,
  progressSpeed,
  driftMeter,
  jump,
  jumpPrompt,
  rideWall,
  takeoff,
  perform,
  flight,
  exhaust,
} from "./driving.js";
import * as T from "three";
import { group, ball, names, handling, MPS_PER_MPH } from "./models.js";
import { kartRig } from "./kart-rig.js";
import { sharonAnimals } from "./sharon-animals.js";

import { circuit } from "./courses.js";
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
  itemCue = () => {},
  net,
  split,
  random = Math.random,
  onFinish,
  cup,
  best,
  trial,
  autoGas = false,
  smartSteering = false,
  onAssists,
  engine = () => {},
  music,
  toggleMusic,
  voice,
  show,
  home,
  start,
}) {
  const scene = new T.Scene(),
    cam = new T.PerspectiveCamera(60, 1, 0.08, 210);
  const route = circuit(scene, where, !!trial),
    { frame, length, pads, world, sector } = route;
  const seated = net?.grid ?? split?.drivers ?? [who];
  const grid = trial
    ? [who]
    : [...seated, ...names.map((_, i) => i).filter((i) => !seated.includes(i))];
  if (net) {
    let seed = net.seed;
    random = () =>
      (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
  }
  const paint = new T.MeshStandardMaterial({
    vertexColors: true,
    roughness: 0.58,
  });
  const racers = grid.map((id, j) => {
    const {
      m,
      head,
      neck: pivot,
      arms,
      wheels,
    } = kartRig(models[id], id, paint);
    const base = group(scene);
    base.add(m, shade.clone());
    const aura = group(base);
    for (let k = 0; k < 9; k++) {
      const a = (k * Math.PI * 2) / 9;
      const spark = group(
        aura,
        1.84 * Math.sin(a),
        1.16 + 0.57 * Math.sin(a * 3),
        1.84 * Math.cos(a),
      );
      for (const angle of [0, Math.PI / 2])
        ball(
          spark,
          k % 2 ? 0xffde19 : 0xfffddd,
          0,
          0,
          0,
          0.065,
          0.315,
          0.068,
        ).rotation.z = angle;
    }
    aura.visible = false;
    base.children[1].position.y = 0.094;
    return {
      id,
      base,
      head,
      neck: pivot,
      wheels,
      arms,
      travel: 0,
      heading: 0,
      thrust: 0,
      m,
      x: trial ? 0 : j % 2 ? 2.6 : -2.6,
      item: trial ? 3 : null,
      ciders: trial ? 3 : 0,
      coins: 0,
      draft: 0,
      d: -15 + Math.floor(j / 2) * 6,
      v: 0,
      topSpeed: handling[id][0],
      boost: 0,
      hit: 0,
      shield: 0,
      aura,
      cut: null,
      turn: 0,
      lateral: 0,
      pace:
        handling[id][0] * (0.78 + random() * 0.064 + 0.025 * (cup?.round ?? 0)),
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
      wall: null,
      wallPower: 0,
      sideHop: 0,
    };
  });
  const me = racers.find((r) => r.id === who);
  // Local seat order is independent of server grid order, especially for guests.
  const players = (net?.localIds ?? split?.drivers ?? [who]).map((id) =>
    racers.find((r) => r.id === id),
  );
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
    place = 6;
  const actors = trial
    ? null
    : roadside(scene, where, route, racers, say, voice, me, players);
  const animals =
    where === 0 ? sharonAnimals(scene, route, me, racers, players) : null;
  const prizes = rewards(scene, route, me, beep, players);
  const purse = $("#coins"),
    timer = $("#timer"),
    record = $("#record");
  if (record) record.textContent = best ? "PB " + clock(best) : "";
  const gasKey = () => keys.has("KeyW") || keys.has("ArrowUp");

  const lighting = detail(scene, renderer, where, world);
  const effects = racers
    .filter((r) => players.includes(r) || r.id === 4)
    .map((r) => exhaust(r, scene, route, players.includes(r)));
  const hopButton = $("#hop"),
    charge = $("#charge"),
    songButton = $("#song");
  songButton.hidden = !music;
  songButton.onclick = () => toggleMusic?.();
  const holding = () =>
    keys.has("Space") ||
    keys.has("TouchHop") ||
    keys.has("ShiftLeft") ||
    keys.has("ShiftRight") ||
    keys.has("KeyC");
  // Keep edge actions distinct from held steering, even for a quick tap.
  let previousMask = -1,
    previousPressure = 0;
  function input(actions = 0) {
    if (!net || split || done) return;
    const mask =
      (gasKey() || autoGas ? 1 : 0) |
      (keys.has("KeyS") || keys.has("ArrowDown") ? 2 : 0) |
      (direction() < 0 ? 4 : direction() > 0 ? 8 : 0) |
      (holding() ? 16 : 0);
    const pressure = mask & 12 ? Math.round(stickPressure() * 255) : 0;
    if (mask !== previousMask || previousPressure !== pressure || actions)
      net.send({ type: "input", mask, actions, pressure });
    previousPressure = pressure;
    previousMask = mask;
  }
  function doJump(r, side, braking) {
    if (jump(r, time, side, braking) && players.includes(r))
      beep(r.chain ? 720 + r.chain * 135 : side ? 460 : 350, 0.14);
  }
  function jumpPressed() {
    if (paused || done || time < 0) return input();
    const side = direction();
    const brake = keys.has("ArrowDown") || keys.has("KeyS");
    // Include the direction and brake at press time, even on very quick taps.
    if (net) return input((side < 0 ? 2 : side > 0 ? 4 : 1) | (brake ? 16 : 0));
    doJump(me, side, brake);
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
        input();
      };
  const events = new AbortController(),
    opts = { signal: events.signal };
  function resize() {
    renderer.setPixelRatio(
      split
        ? Math.min(
            1.25,
            devicePixelRatio,
            Math.sqrt(2200000 / (innerWidth * innerHeight)),
          )
        : Math.max(
            1,
            Math.min(
              2.5,
              Math.max(1.33, devicePixelRatio),
              Math.sqrt(3800000 / (innerWidth * innerHeight)),
            ),
          ),
    );
    renderer.setSize(innerWidth, innerHeight);
    cam.aspect = innerWidth / innerHeight;
    cam.updateProjectionMatrix();
  }
  resize();
  window.addEventListener("resize", resize, opts);
  const drivingKeys = split
    ? `<p>${split.controls}</p><p>Hold jump while steering to drift. Tap jump again in mid-air to trick.</p>`
    : `<p>WASD or arrows · F item · V camera · Hold Q or D-pad ↑ to look back · R reset</p>
    <p>Use Space, the controller jump button or Hop on touch. Hold jump and steer through landing to drift. Release for turbo.</p>
    <p>Tap jump again in the air for tricks. Steer for a roll or brake for a flip. Chain up to three on a big jump.</p>
`;
  function pause() {
    if (paused || done || $("dialog").open) return;
    splitInput?.suspend(true);
    if (net) {
      // The other browsers keep racing. Release every held input immediately.
      if (split) {
        players.forEach((_, i) =>
          net.send({ type: "input", mask: 0, actions: 0, pressure: 0 }, i),
        );
        previous.fill(-1);
      }
      keys.clear();
      input();
      if (!$("dialog").open)
        show(
          "Online race",
          "<p>The race keeps going while this is open.</p>" + drivingKeys,
          {
            Resume: () => splitInput?.suspend(false),
            "Leave room": home,
          },
          "online",
        );
      return;
    }
    paused = true;
    music?.pause();
    voice?.pause();
    for (const r of players) {
      r.driftLanding = false;
      r.slide = r.charge = r.level = 0;
    }
    held.fill(0);
    engine(null);
    keys.clear();
    show(
      "Paused",
      split
        ? drivingKeys
        : `${drivingKeys}<p><label><input type="checkbox" id="gasAssist" ${autoGas ? "checked" : ""}> Auto gas (G)</label> &nbsp; <label><input type="checkbox" id="steerAssist" ${smartSteering ? "checked" : ""}> Steering assist (H)</label></p><p>M for music · P or Esc to resume</p>`,
      {
        Resume: () => {
          splitInput?.suspend(false);
          paused = false;
          if (time >= 0) music?.play();
          last = performance.now();
        },
        Restart: start,
        "Exit race": home,
      },
      "pause",
    );
    $("dialog footer button")?.focus?.();
    if (split) return;
    $("#gasAssist").onchange = (e) => {
      autoGas = e.target.checked;
      onAssists?.({ autoGas, smartSteering });
    };
    $("#steerAssist").onchange = (e) => {
      smartSteering = e.target.checked;
      onAssists?.({ autoGas, smartSteering });
    };
  }
  $("#pause").onclick = pause;
  function resetKart(r) {
    Object.assign(r, {
      x: 0,
      v: 0,
      lateral: 0,
      heading: 0,
      turn: 0,
      slide: 0,
      boost: 0,
      shield: 0,
      air: 0,
      height: 0,
      ramp: null,
      rail: null,
      wall: null,
      wallExit: null,
      wallPower: 0,
      sideHop: 0,
      level: 0,
      charge: 0,
      stunts: null,
      chain: 0,
      spin: 0,
      hopping: false,
      driftLanding: false,
      driftInput: 0,
      preloadDrift: false,
      turboEnd: 0,
      catchTime: 0,
      yaw: 0,
      arc: null,
      verticalSpeed: 0,
      impactSpeed: 0,
    });
  }
  function key(e) {
    if (net && $("dialog").open) return;
    if (split && !done) {
      if (paused && e.code === "KeyP" && e.type === "keydown" && !e.repeat)
        $("dialog footer button").click();
      return;
    }
    if (done) {
      if (e.type === "keydown" && !e.repeat) {
        if (e.code === "KeyM") songButton.onclick();
        if (e.code === "Escape") home();
        if (e.code.startsWith("Arrow")) {
          e.preventDefault();
          const next = e.code === "ArrowRight" || e.code === "ArrowDown";
          $(next ? "#select" : "#rematch").focus();
        }
        if (e.code === "Enter" && e.target?.tagName !== "BUTTON") {
          if (document.activeElement === $("#select")) home();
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
      if (
        e.type === "keydown" &&
        !e.repeat &&
        ["KeyH", "KeyG"].includes(e.code)
      )
        $(e.code === "KeyH" ? "#steerAssist" : "#gasAssist").click();
      if (e.code === "KeyP" && e.type === "keydown" && !e.repeat)
        $("dialog footer button").click();
      return;
    }
    if (e.type === "keydown" && !e.repeat) {
      if (e.code === "KeyM") songButton.onclick();
      if (e.code === "KeyG") {
        autoGas = !autoGas;
        onAssists?.({ autoGas, smartSteering });
        say("Auto gas " + (autoGas ? "on" : "off"), 520);
      }
      if (e.code === "KeyH" && !net) {
        smartSteering = !smartSteering;
        onAssists?.({ autoGas, smartSteering });
        say("Steering assist " + (smartSteering ? "on" : "off"), 550);
      }
      if (e.code === "KeyV") view = (view + 1) % 3;
      if (e.code === "KeyR" && time >= 0) {
        if (net) input(128);
        else resetKart(me);
        say("Back on track!", 450);
      }
    }
    if (e.code === "KeyF" || e.code === "Space") {
      e.preventDefault();
      if (e.repeat) return;
      if (e.code === "KeyF") {
        if (e.type === "keydown") fire();
      } else if (e.type === "keydown") {
        keys.add("Space");
        jumpPressed();
      } else {
        keys.delete("Space");
        input();
      }
      return;
    }
    if (e.code.startsWith("Arrow")) e.preventDefault();
    if (e.type === "keydown") keys.add(e.code);
    else keys.delete(e.code);
    input();
  }
  window.addEventListener("keydown", key, opts);
  window.addEventListener("keyup", key, opts);
  if (!split)
    window.addEventListener(
      "blur",
      net
        ? () => {
            keys.clear();
            input();
          }
        : pause,
      opts,
    );
  for (let b of document.querySelectorAll("[data-key]")) {
    b.onpointerdown = (e) => {
      b.setPointerCapture(e.pointerId);
      keys.add(b.dataset.key);
      input();
    };
    b.onlostpointercapture =
      b.onpointerup =
      b.onpointercancel =
        () => {
          keys.delete(b.dataset.key);
          input();
        };
  }
  function say(msg, hz) {
    message = msg;
    until = time + 0.84;
    if (hz) beep(hz, 0.4);
  }
  const objects = [],
    itemButton = $("#item"),
    road = $("#road");
  const loot = itemEffects(scene, route, me, trial, players);
  const displayItem = itemReel(itemButton, itemCue);
  const lootSeed = net?.seed ?? Math.floor(random() * 4294967296);
  const wrap = (d) => ((d % length) + length) % length;
  function direction() {
    return (
      Number(keys.has("ArrowRight") || keys.has("KeyD")) -
      Number(keys.has("ArrowLeft") || keys.has("KeyA"))
    );
  }
  function use(r) {
    if (paused || done || time < 0 || r.item == null || time < r.ready) return;
    const type = r.item;
    loot.activate(r, type, time);
    if (players.includes(r)) itemCue("use", type);
    r.item = trial && --r.ciders > 0 ? 3 : null;
    if (type === 9) {
      if (--r.peppers > 0) {
        r.item = 9;
        r.useAt = time + 1.13;
      }
      boost(r, time, 50, 0.96);
      return;
    }
    if (type === 10) {
      r.magnet = time + 7;
      return;
    }
    if (type === 6) {
      r.bellTime = time;
      r.bellCenter = frame(r.d, r.x, r.cut).pos;
      const nearby = (o) =>
        r.cut === o.cut &&
        Math.abs(wrap(o.d - r.d + length / 2) - length / 2) <
          23 * (r.cut?.ratio || 1);
      for (let i = objects.length - 1; i >= 0; i--)
        if (nearby(objects[i])) clearObject(i);
      for (const target of racers) {
        if (
          target === r ||
          !nearby(target) ||
          target.shield > time ||
          target.wall ||
          target.air ||
          target.finished != null
        )
          continue;
        target.hit = time + 0.74;
        target.impact = time;
        target.impactItem = type;
        target.boost = 0;
        target.v *= 0.57;
        if (target === me) say("Cowbell!", 217);
      }
      return;
    }
    if (type === 3 || type === 5) {
      if (type === 5) {
        r.shield = time + 5;
        r.hit = 0;
      }
      boost(r, time, type === 5 ? 57 : 53, type === 5 ? 5 : 2.45);
      if (r === me) say(type === 5 ? "Invincible!" : "Cider boost!");
      return;
    }
    for (const lane of type === 7 ? [-1, 0, 1] : [0]) {
      const model = loot.model(type === 1 ? "puddle" : type);
      scene.add(model);
      const obj = {
        model,
        type,
        owner: r,
        cut: r.cut,
        d: r.d,
        x: r.x,
        lane,
        start: time,
        struck: new Set(),
        expiry: time + (type === 1 ? 23 : type === 7 ? 3.5 : 5),
      };
      if (type === 1) {
        const offset = r.cut
          ? Math.min(route.wrap(r.d) - r.cut.start, 3 * r.cut.ratio)
          : 3;
        obj.d -= offset;
      }
      moveProp(obj, time, route);
      objects.push(obj);
    }
  }
  function fire() {
    if (net) input(64);
    else use(me);
  }
  itemButton.onclick = fire;
  function clearObject(index) {
    const { model } = objects.splice(index, 1)[0];
    model.removeFromParent();
  }
  function updateObjects(dt) {
    for (let j = objects.length - 1; j >= 0; j--) {
      const o = objects[j],
        mud = o.type === 1;
      if (o.type === 11 || o.type === 12) {
        moveRearItem(o, racers, route, time, dt);
      } else if (!mud) {
        if (o.type === 7 || o.type === 8) {
          const limit = o.cut ? 3.7 : 6.7;
          if (o.type === 8)
            o.x = limit * 0.83 * Math.sin((time - o.start) * 4.6);
          else o.x = clamp(o.x + o.lane * dt * 7.4, -limit, limit);
        }
        if (o.type === 2 || o.type === 4) {
          let nearest = Infinity,
            goal = o.x;
          for (const r of racers)
            if (r !== o.owner && r.cut === o.cut && r.shield <= time) {
              const gap = wrap(r.d - o.d);
              if (gap < nearest) {
                nearest = gap;
                goal = r.x;
              }
            }
          const reach = dt * (o.type === 4 ? 27 : 12);
          o.x += clamp(goal - o.x, -reach, reach);
        }
        advance(
          route,
          o,
          dt *
            (o.type === 4
              ? 114
              : o.type === 7
                ? 117
                : o.type === 8
                  ? 108
                  : o.type === 0
                    ? 101
                    : 94),
          false,
        );
      }
      for (const r of racers) {
        if (
          r === o.owner ||
          o.struck.has(r) ||
          r.hit > time ||
          r.finished != null ||
          r.cut !== o.cut ||
          r.shield > time ||
          r.air > 0 ||
          r.rail ||
          r.wall
        )
          continue;
        const delta = wrap(r.d - o.d + length / 2) - length / 2;
        if (
          Math.abs(delta) < 2.2 &&
          Math.abs(r.x - o.x) <
            (mud ? 3.35 : o.type === 8 ? 2.76 : o.type === 7 ? 1.57 : 2.02)
        ) {
          r.hit = time + (mud ? 1.7 : 1.18);
          r.boost = 0;
          r.v *= 0.32;
          r.impact = time;
          r.impactItem = o.type;
          o.struck.add(r);
          if (o.type !== 8) o.expiry = 0;
          if (r === me || o.owner === me)
            say(
              r === me ? items[o.type] + " hit!" : names[r.id] + " stalled!",
              156,
            );
          if (o.type !== 8) break;
        }
      }
      if (time >= o.expiry) {
        clearObject(j);
        continue;
      }
      moveProp(o, time, route);
    }
  }
  let deadline = Infinity,
    complete = false;
  const quiet = () => {};
  function step(dt, inputs, edge) {
    let previous = time;
    time += dt;
    if (previous < 0) {
      for (const [i, r] of racers.entries()) {
        const bits = inputs?.[i] ?? -1;
        const gas = inputs
          ? bits >= 0 && !!(bits & 1)
          : i === 0 && (gasKey() || autoGas);
        if (time < 0) preload(r, gas, time);
        else launch(r, gas, time);
      }
    }
    if (time < 0) {
      if (Math.ceil(-time) !== Math.ceil(-previous)) beep(340, 0.21);
      return;
    }
    if (previous < 0) {
      say(me.launch != null ? "Rocket start!" : "GO!", 920);
      music?.play();
    }
    for (const [j, r] of racers.entries()) {
      const old = r.d;
      const [top, accel, steer, brakes, grass] = handling[r.id];
      const { left } = sector(r.d);
      const ground = frame(r.d, r.x, r.cut);
      followRoad(r, ground);
      const bend = frame(r.d + 5, 0, r.cut).f.dot(ground.side);
      const fork = route.cuts.find((c) => wrap(c.start - r.d) < 68);
      const bits = inputs?.[j] ?? -1;
      const cpu = inputs ? bits < 0 || r.finished != null : j !== 0;
      const local = players.includes(r);
      const gas = cpu || (inputs ? bits & 1 : gasKey() || autoGas);
      const braking = cpu
        ? !r.cut && left < 56 && r.v > 38 && r.boost <= time
        : inputs
          ? bits & 2
          : keys.has("ArrowDown") || keys.has("KeyS");
      if (!cpu) {
        const dir = inputs ? (bits & 4 ? -1 : bits & 8 ? 1 : 0) : direction();
        if (inputs && edge) {
          const action = (bits >>> 5) & 1023;
          if (action & 128) resetKart(r);
          if (action & 7)
            doJump(r, action & 2 ? -1 : action & 4 ? 1 : 0, action & 16);
          if (action & 64) use(r);
        }
        const pressure = inputs ? (bits >>> 15 || 255) / 255 : stickPressure();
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
          braking,
          smartSteering && !net,
          pressure,
        );
      } else {
        // Look through the corner, leave space to pass and aim for nearby ramps.
        const apex = frame(r.d + 24, 0, r.cut).f.dot(frame(r.d, 0, r.cut).side);
        let target =
          2.9 * Math.sin(r.d * 0.014 + j * 3.77) + clamp(apex * 4, -2.1, 2.1);
        if (!r.cut) {
          const ramp = pads.find(
            (p) => p.type !== "crate" && wrap(p.d - r.d) < 43,
          );
          if (ramp && (j + Math.floor(r.d / length)) % 2 === 0) target = ramp.x;
          for (const other of racers) {
            const gap = other.d - r.d;
            if (
              other.cut ||
              gap <= 0 ||
              gap > 12 ||
              other.v >= r.v ||
              Math.abs(other.x - r.x) > 2.8
            )
              continue;
            target = other.x + (other.x > 0 ? -3.4 : 3.4);
            break;
          }
        }

        if (r.cut) target *= 0.48;
        else if (fork && (j + Math.floor(r.d / length)) % 3 === 0)
          target = fork.lane;
        const desired = clamp((target - r.x) * 3, -5, 5);
        r.lateral = T.MathUtils.damp(r.lateral, desired, 9, dt);
        r.x += dt * r.lateral;
        r.turn = r.lateral / 6;
        r.heading = T.MathUtils.damp(
          r.heading,
          Math.atan2(r.lateral, Math.max(11, r.v)),
          12,
          dt,
        );
        r.yaw = T.MathUtils.damp(r.yaw, clamp(bend * 2.3, -0.46, 0.46), 7, dt);
        if (r.item != null && r.useAt <= time) use(r);
      }
      if (r.cut) r.x = clamp(r.x, -4, 4);
      const cap = speedLimit(r, time, top, grass, cpu, j);
      drive(r, time, dt, gas, braking, cap, accel, brakes);
      if ((!cpu || r.wall) && !r.cut) {
        const distance = wrap(r.d);
        const panel = route.walls.find(
          (w) => distance >= w.start && distance < w.end,
        );
        if (panel && !r.wall && r.x * panel.side > 6.65)
          r.x = panel.side * 6.65;
        const wasRiding = !!r.wall;
        if (rideWall(r, panel, time, dt) && !wasRiding && local) beep(780, 0.2);
      }
      const onCut = !!r.cut;
      r.travel += r.v * dt;
      r.bump = T.MathUtils.damp(r.bump || 0, 0, 7, dt);
      advance(
        route,
        r,
        progressSpeed(r, bend) * dt,
        !r.rail && !r.ramp && !r.wall && r.wallExit == null,
      );
      if (r.air || r.ramp || r.rail || r.wall)
        followRoad(r, frame(r.d, r.x, r.cut));
      prizes.pick(r, old, time);
      if (!onCut && r.cut && local) beep(830, 0.22);
      if (onCut && !r.cut) r.x = clamp(r.x, -8.2, 8.2);
      if (!r.wall && !r.cut && !onCut)
        for (const p of pads) {
          const gap = wrap(p.d - old);
          if (gap <= 0 || gap > r.d - old + 1e-8 || r.air > 0 || r.rail)
            continue;
          if (p.type === "crate") {
            if (!trial && r.item == null && Math.abs(r.x) < 5.8) {
              drawItem(r, lootSeed, time);
              r.crate = { d: p.d, x: Math.round(r.x / 4) * 4 };
              r.useAt = time + 1.8 + j * 0.54;
              if (local) beep(680, 0.18);
            }
          } else if (Math.abs(r.x - p.x) < (p.type === "rail" ? 2.55 : 2.75)) {
            r.ramp = { start: old + gap, p };
          }
        }
      if (!r.wall) r.height = 0;
      if (r.ramp) {
        const { start, p, move } = r.ramp;
        r.height = 0.16 * (r.d - start);
        if (r.d - start >= 6) {
          if (p.type === "rail") {
            r.rail = { end: start + p.size, x: p.x };
            r.v = Math.max(r.v, Math.min(turboSpeed(r, 46), r.v + 2.5));
            r.ramp = null;
            if (local) say("Grinding!", 840);
          } else takeoff(r, time);
          if (move) perform(r, time, move);
        }
      }
      if (r.rail) {
        r.x = T.MathUtils.damp(r.x, r.rail.x, 22, dt);
        r.lateral = 0;
        r.v = T.MathUtils.damp(r.v, Math.max(r.v, turboSpeed(r, 46)), 4, dt);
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
      if (
        local &&
        old > 0 &&
        Math.floor(r.d / length) > Math.floor(old / length)
      )
        say(r.d > 2 * length ? "Final lap!" : "Lap 2!", 720);
    }
    updateObjects(dt);
    actors?.tick(time);
    for (const r of racers) {
      if (r.hit > time && r.hit !== r.penalty) {
        r.penalty = r.hit;
        r.coins = Math.max(0, r.coins - 2);
      }
      if (draft(r, racers, dt, time) && r === me) say("Slipstream!", 940);
    }
    trial?.sample?.(time, me);
    // Separate passing rivals, including when they choose the same lane.
    for (let i = 1; i < racers.length; i++)
      for (let j = 0; j < i; j++) {
        const a = racers[i],
          b = racers[j];
        if (
          a.cut !== b.cut ||
          a.shield > time ||
          b.shield > time ||
          Math.abs(a.height - b.height) > 1 ||
          a.wall ||
          b.wall ||
          a.rail ||
          b.rail ||
          Math.abs(a.d - b.d) > 3.2
        )
          continue;
        contact(a, b, dt);
      }
    for (const r of racers)
      if (r.d >= 3 * length && r.finished == null) r.finished = time;
    if (inputs) {
      let remaining = 0;
      racers.forEach((r, i) => {
        if ((inputs[i] ?? -1) >= 0) {
          if (r.finished == null) remaining++;
          else deadline = Math.min(deadline, time + 30);
        }
      });
      complete = !remaining || time >= deadline;
    }
    place = 1 + racers.filter((r) => ranking(r, me) < 0).length;
  }
  function ranking(a, b) {
    if (a.finished != null || b.finished != null)
      return (a.finished ?? Infinity) - (b.finished ?? Infinity);
    return b.d - a.d;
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
      const ground = frame(r.d, r.x, r.cut);
      r.surface = route.surfaceAt(r.d, r.cut);
      r.aura.visible = time >= 0 && r.shield > time;
      r.aura.rotation.y = time * 5;
      r.aura.position.y = r.height;
      r.base.position.copy(ground.pos);
      pose(r, time, dt, ground);
    }
    for (const emit of effects) emit(time, dt);
    animals?.tick(time);
    prizes.draw(time, racers);
    loot.draw(time, racers, objects);
    if (views) {
      views.draw(dt, time, deadline, !!net && !net.running);
      const lead = players.reduce((a, b) => (a.v > b.v ? a : b));
      engine(
        lead.v,
        lead.slide && !lead.air ? 1 + lead.level * 0.2 : 0,
        time >= 0 && lead.boost > time && !lead.braking,
        turboPulse(lead, time),
      );
      return;
    }
    trial?.draw?.(time, route, scene, me);
    if (timer) timer.textContent = clock(me.finished ?? time);
    if (purse) {
      purse.textContent = String(me.coins).padStart(2, "0") + "/10";
      purse.className =
        (me.coins === 10 ? "full" : "") +
        (time - me.gleam < 0.105 ? " pulse" : "");
    }
    const turbo = me.turboEnd > time && me.boost > time;
    const level = me.wall ? 3 : me.slide ? me.level : turbo ? me.turboLevel : 0;
    const fill = me.wall
      ? me.wallPower
      : me.slide
        ? driftMeter(me.charge)
        : turbo
          ? (me.turboEnd - time) / (me.turboEnd - me.turboStart)
          : 0;
    charge.textContent = me.wall
      ? "Wall"
      : me.slide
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
    if (time >= -1 && time < 0 && !autoGas) {
      charge.textContent = me.armed
        ? "Launch ready"
        : me.pedalAt != null
          ? "Tap gas again"
          : "Gas now!";
      charge.className = "level" + (me.armed ? 4 : 1) + " charging";
      charge.style?.setProperty("--fill", me.armed ? 1 : 1 + time);
    } else if (!charge.textContent && me.draft > 0) {
      charge.textContent = "Drafting";
      charge.className = "level1 charging";
      charge.style?.setProperty("--fill", me.draft);
    }
    const { pos, f, side, grade } = frame(me.d, me.x, me.cut);
    lighting(pos, f);
    const portrait = cam.aspect < 0.85;
    const boosting = time >= 0 && me.boost > time && !me.braking;
    const exitPulse = turboPulse(me, time);
    const damp = T.MathUtils.damp;
    chase.speed = damp(chase.speed, Math.min(1, me.v / 38), 5, dt);
    // Keep the lens calm during the small landing kick. Wind up while
    // charging, then open the view briefly on turbo release.
    const landingKick =
      time - me.landed < 0.24 && me.boost - time <= 0.23 && !turbo;
    const surge = boosting && !landingKick ? 1 + 0.31 * exitPulse : 0;
    chase.surge = damp(chase.surge, surge, surge > chase.surge ? 16 : 6, dt);
    chase.offset = damp(
      chase.offset,
      me.lateral * 0.082 + me.yaw * 0.84 + (me.wall?.side || 0) * 2.7,
      8,
      dt,
    );
    const ahead = frame(me.d + Math.min(22, me.v * 0.46), me.x, me.cut);
    const upcoming = ahead.f;
    chase.pitch = damp(chase.pitch, grade * 0.52 + ahead.grade * 0.23, 7, dt);
    chase.look = damp(
      chase.look,
      clamp(upcoming.dot(side) * 2.4 + me.heading * 2, -1.9, 1.9),
      7,
      dt,
    );
    chase.rise = damp(chase.rise, me.height, 10, dt);
    // Ease around tight apexes without pinning the camera to the kart's yaw.
    if (!chase.heading.lengthSq()) chase.heading.copy(f);
    chase.heading.lerp(f, 1 - Math.exp(-11 * dt)).normalize();
    const forward = f.clone().lerp(chase.heading, 0.52).normalize();
    const sway = portrait ? 0.53 : 1;
    const rear = keys.has("KeyQ");
    const look = rear ? -1 : 1;
    const zoom = [0, 2.2, -1.42][view];
    cam.position
      .copy(pos)
      .addScaledVector(
        forward,
        -look * ((portrait ? 9 : 7.45) + zoom + chase.surge * 0.45),
      )
      .addScaledVector(side, -sway * chase.offset);
    const landingAge = time - (me.landed ?? -10);
    const kick =
      landingAge > 0 && landingAge < 0.38
        ? Math.sin(landingAge * 19) * Math.exp(-landingAge * 9)
        : 0;
    const back = (portrait ? 9 : 7.45) + zoom + chase.surge * 0.45;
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
          -me.x * (portrait ? 0.06 : 0.24) +
            look * (chase.look + me.yaw * 0.74) * sway,
        )
        .add(new V(0, 0.81 + chase.rise * 0.72 + look * chase.pitch * 6.7, 0)),
    );
    cam.rotateZ(-me.yaw * 0.031 - me.turn * 0.009);
    cam.fov = 59 + chase.speed * 5 + chase.surge * 8.4 + Math.abs(me.yaw) * 1.6;
    cam.updateProjectionMatrix();
    cam.updateMatrixWorld();
    radar.draw(dt, f);
    // The driver badges on the map replace floating names over the road.
    for (const r of racers) {
      if (r === me) continue;
      const gap = (((r.d - me.d + length * 5.5) % length) - length / 2) * look;
      r.base.visible = gap >= -3.3 && gap < 135;
    }
    const suffix = ["", "st", "nd", "rd", "th", "th", "th"][place];
    const status =
      (trial ? "" : `<strong>${place}<sup>${suffix}</sup></strong>`) +
      `<span>Lap ${clamp(Math.floor(me.d / length) + 1, 1, 3)}/3</span>`;
    if (hud.innerHTML !== status) hud.innerHTML = status;
    const offroad =
      !me.wall && !me.air && Math.abs(me.x) > (me.cut ? 3.35 : 6.65);
    speed.classList?.toggle("offroad", offroad);
    alert.textContent =
      time < 0
        ? Math.ceil(-time)
        : time < until && !(message === "Grinding!" && !me.rail)
          ? message
          : "";
    if (net && !net.running) alert.textContent = "Waiting for racers…";
    else if (net && deadline < Infinity)
      alert.textContent =
        (me.finished != null ? "Finished! · " : "Final sprint · ") +
        Math.max(0, Math.ceil(deadline - time)) +
        "s";
    alert.classList?.toggle("notice", time > 1);
    speed.style?.setProperty("--fill", Math.min(1, me.v / me.topSpeed));
    speed.textContent = Math.round(me.v / MPS_PER_MPH) + " mph";
    // Teal split, pink wall jump, orange hairpin. Never stack three
    // instructions on top of a driver at the approach to a corner.
    const fork = !me.cut && route.cuts.find((c) => wrap(c.start - me.d) < 83);
    const bend = frame(me.d + 9).side.dot(frame(me.d + 44).f);
    const panel =
      !me.cut &&
      !me.wall &&
      !me.air &&
      !me.rail &&
      route.walls.find(
        (w) =>
          wrap(w.start - me.d) < 68 ||
          (wrap(me.d) >= w.start && wrap(me.d) < w.end && me.x * w.side > 3.5),
      );
    const cue = rear
      ? "rear"
      : me.cut || time < 0
        ? ""
        : fork
          ? "fork"
          : panel
            ? "wall"
            : Math.abs(bend) > 0.57
              ? "braking"
              : "";
    const left = (fork?.side ?? panel?.side ?? bend) < 0;
    const hint =
      cue === "rear"
        ? "Rear view"
        : cue === "fork"
          ? "Shortcut"
          : cue === "wall"
            ? "Wall ride"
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
    const classic = getLayout() === "classic";
    displayItem(me, time, trial, pad ? (classic ? "B" : "LB") : "F");
    const prompt = jumpPrompt(me, time);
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
      r.itemKey =
        device === "wasd"
          ? "F"
          : device === "arrows"
            ? "Enter"
            : getLayout() === "classic"
              ? "B"
              : "LB";
    });
  const views =
    split &&
    splitView({
      renderer,
      scene,
      route,
      racers,
      players,
      lighting,
      ranking,
      radar,
      drawCrates: loot.drawCrates,
      itemCue,
    });
  const held = players.map(() => 0);
  const previous = players.map(() => -1);
  const splitInput =
    split &&
    createSplitInput(split.devices, {
      pause,
      music: () => toggleMusic?.(),
    });
  function pollSeats() {
    const states = splitInput.poll();
    if (paused || $("dialog").open) return;
    states.forEach(({ mask, actions, pressure, rear, view }, i) => {
      const r = players[i];
      r.rear = rear;
      if (view) r.view = ((r.view || 0) + 1) % 3;
      const state = mask | (pressure << 15);
      if (net) {
        if (actions || previous[i] !== state)
          net.send({ type: "input", mask, actions, pressure }, i);
        previous[i] = state;
      } else {
        // Preserve quick taps across render frames shorter than one physics tick.
        held[i] = state | (held[i] & (1023 << 5)) | (actions << 5);
      }
    });
  }
  let slowFrames = 0,
    remainder = 0;
  function loop(now) {
    if (
      !paused &&
      renderer.shadowMap &&
      now - last > 29 &&
      renderer.getPixelRatio() > 1 &&
      ++slowFrames >= 16
    ) {
      slowFrames = 0;
      renderer.setPixelRatio(Math.max(1, renderer.getPixelRatio() * 0.8));
    }
    if (now - last < 25) slowFrames = Math.max(0, slowFrames - 1);
    const frameDt = clamp((now - last) / 1000, 0, 0.18);
    let dt = frameDt;
    last = now;
    if (done) {
      ceremony.draw(frameDt);
      renderer.render(scene, cam);
    } else if (!paused) {
      if (split && !$("dialog").open) pollSeats();
      if (net) {
        if (direction() && !$("dialog").open) input();
        for (const inputs of net.queue) {
          step(1 / 60, inputs, true);
          step(1 / 60, inputs, false);
          if (complete) break;
        }
        net.queue.length = 0;
      } else {
        // Match the multiplayer integrator. Carry fractional steps across
        // frames so physics, item hits and trick windows ignore monitor Hz.
        if (!paused) remainder += dt;
        while (remainder + 1e-9 >= 1 / 60) {
          step(1 / 60, split ? held : undefined, true);
          if (split)
            for (let i = 0; i < held.length; i++) held[i] &= ~(1023 << 5);
          remainder -= 1 / 60;
          if (complete) break;
        }
      }
      draw(frameDt);
      if (net || split ? complete : me.d >= 3 * length) {
        done = true;
        splitInput?.dispose();
        views?.dispose();
        if (net) {
          net.done = true;
          $("dialog").close();
        }
        route.furniture.visible = false;
        keys.clear();
        actors?.tick(-1);
        animals?.dispose();
        prizes.dispose();
        loot.dispose();
        for (const emit of effects) emit.dispose();
        while (objects.length) clearObject(0);
        voice?.pause();
        engine(null);
        const order = [...racers].sort(ranking);
        const track = music?.victory() || "Victory lap";
        place = order.indexOf(me) + 1;
        onFinish?.({
          time,
          driverTime: me.finished ?? time,
          order: order.map((r) => names[r.id]),
          ids: order.map((r) => r.id),
          place,
          dnf: !!net && me.finished == null,
          coins: me.coins,
        });
        trial?.dispose?.();
        ceremony = parade({
          cup,
          best,
          trial: !!trial,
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
          track,
        });
        if (net) {
          $("#rematch").textContent = "Return to room";
          $("#select").textContent = "Leave room";
          if (!split && !me.finished) $(".result").prepend("DNF · ");
        }
        ceremony.draw(0);
        renderer.render(scene, cam);
      }
    }
    raf = requestAnimationFrame(loop);
  }
  beep(340, 0.21);
  if (net && autoGas) input();
  loop(last);
  return {
    dispose() {
      $("#race").classList?.remove("rear-view");
      engine(null);
      voice?.pause();
      ceremony?.dispose();
      actors?.dispose();
      if (!done) {
        splitInput?.dispose();
        views?.dispose();
        animals?.dispose();
        prizes.dispose();
        loot.dispose();
        for (const emit of effects) emit.dispose();
        trial?.dispose?.();
      }
      paint.dispose();
      lighting();
      music?.dispose();
      me.base.traverse((o) => {
        if (o.isInstancedMesh) {
          o.material.dispose();
          o.dispose();
          o.geometry.dispose();
        }
      });
      cancelAnimationFrame(raf);
      events.abort();
      while (objects.length) clearObject(0);
      world.traverse((o) => {
        if (o.isInstancedMesh) {
          o.dispose();
          o.material.dispose();
        }
        if (
          o.material?.map?.isCanvasTexture &&
          o.material.isMeshBasicMaterial
        ) {
          o.material.map.dispose();
          o.material.dispose();
        }
      });
      radar.dispose();

      for (const root of [world, ...racers.map((r) => r.m)])
        root.traverse((m) => m.geometry?.dispose());
    },
  };
}
