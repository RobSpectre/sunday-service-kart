// Flying in the browser race: where the aircraft wait, that nobody gets
// stuck, lost or ahead by flying, paint both ways, and the way back.
import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { readFileSync } from "node:fs";
import { registerHooks } from "node:module";
import { fileURLToPath } from "node:url";
import { Group, PerspectiveCamera, Scene, Vector3 } from "three";
import { aircraft, armour, balloonTime, dodgeTime, fullFuel, homeTime, setDown } from "./aircraft.js";
import { BIPLANE, GYROCOPTER, fleet } from "./aircraft-spots.js";
import { flightCamera } from "./aircraft-view.js";
import { flightHint, flightStatus, parkedHint } from "./aircraft-hud.js";
import { RAMP, firstBuild } from "./block-party.js";
import { localCups } from "./catalog.js";
import { circuit } from "./courses.js";
import { aimBits, pressureBits } from "./foot-aim.js";
import { canThrow, throwKart } from "./crash.js";
import { JUMP, ROLL_PRESS, SLIDE_PRESS, evading, leaping, rolling, sliding } from "./footwork.js";
import { hopOut, splash, startKart, stopped, switchKart, walk } from "./kart-party.js";
import { handling } from "./models.js";
import { markers } from "./paint-markers.js";
import { firstTag, paintLine, stickLead } from "./paint-aim.js";

const tick = 1 / 60, all = localCups.flatMap(c => c.tracks), whirl = markers.find(m => m.id === 13);
// What a kart in the middle of a full field averages, in metres per second.
const driving = { 50: 40.5, 100: 60.2, 200: 73.5 };

function stub() {
  const el = () => ({ style: {}, remove() {}, append() {}, setAttribute() {},
    getContext: () => ({ clearRect() {}, stroke() {}, beginPath() {}, arc() {}, fill() {} }) });
  globalThis.document ??= { querySelector: () => el(), querySelectorAll: () => [], createElement: el };
}
function racer(route, id = 0, extra = {}) {
  const r = { id, count: id, cc: 100, topSpeed: handling[id][0], classScale: 1, lap: 1, completedDistance: 0, d: 10, x: 0, v: 0, height: 0, travel: 0, cut: null,
    assisted: true, tags: 0, aim: 0, stations: route.stations, nextStation: route.stations[0], starMask: 0, stars: 0, ...extra };
  startKart(r);
  return r;
}
const course = id => circuit(new Scene(), id, false, firstBuild, true);
function board(sky, r, craft, time = 0) {
  hopOut(r);
  Object.assign(r, { d: craft.spot.d, x: craft.spot.x });
  sky.climbIn(r, craft, time);
}
const total = r => r.d + r.completedDistance;
const steer = extra => ({ gas: true, brake: false, jump: false, dir: 0, press: 0, fire: false, drop: false, ...extra });

// ---- On every course --------------------------------------------------------

let seed = 3;
const random = () => (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
const styles = {
  gas: () => [steer(), 99],
  mash: () => [steer({ gas: random() < .8, brake: random() < .25, jump: random() < .4, dir: Math.floor(random() * 3) - 1, press: random() < .4 ? 1 << Math.floor(random() * 5) : 0 }), .1 + random() * .8],
  low: () => [steer({ brake: true, dir: Math.floor(random() * 3) - 1 }), .5 + random()],
  high: () => [steer({ jump: true, dir: Math.floor(random() * 3) - 1 }), 1 + random()],
  left: () => [steer({ dir: -1 }), 99],
  straight: () => [steer(), 99],
};
function flight(route, sky, r, craft, style, start) {
  board(sky, r, craft, start);
  const { air, line } = sky, from = total(r), out = { time: 0, bumps: 0, still: 0, away: 0, high: 0 };
  let t = start, input, until = 0, still = 0;
  while (r.flying && t < start + 60) {
    t += tick;
    const old = { x: craft.x, y: craft.y, z: craft.z }, before = total(r);
    let press = 0;
    if (t >= until) {
      const [next, hold] = styles[style]();
      input = next;
      press = input.press;
      until = t + hold;
    }
    sky.move(r, { ...input, press }, false, t, tick);
    sky.step(t, tick);
    for (const e of sky.events.splice(0)) if (e.type === "bump") out.bumps++;
    if (!r.flying) break;
    const label = `course ${route.id} craft ${craft.kind} ${style} at ${Math.round(r.d)} m`;
    const ground = air.land(craft.x, craft.z), solid = air.exact(craft.x, craft.z);
    // Never through a wall, a roof or the ground, and never a jump.
    assert.ok(craft.y > solid.base - 1e-6, "inside something on " + label);
    assert.ok(!(craft.y + 3 > solid.under && craft.y < solid.over), "in a roof on " + label);
    if (t > start + 2) assert.ok(craft.y > ground + 2.2, "too low on " + label);
    const moved = Math.hypot(craft.x - old.x, craft.y - old.y, craft.z - old.z);
    assert.ok(moved < 2.4, `${moved} m in one tick on ` + label);
    assert.ok(total(r) - before <= 1.25 * moved + 1e-6, "progress without flying on " + label);
    still = input.gas && moved < .05 ? still + tick : 0;
    out.still = Math.max(out.still, still);
    const near = line.closest(craft.x, craft.z);
    assert.ok(near >= 0 && Math.hypot(line.x[near] - craft.x, line.z[near] - craft.z) < 107, "off the map on " + label);
    out.away += craft.away ? tick : 0;
    out.high = Math.max(out.high, craft.y - ground);
  }
  out.time = t - start;
  out.flown = total(r) - from;
  const { how } = craft.lost;
  // Down to the road and off again within three seconds, in the own kart.
  const down = t;
  assert.ok(r.falling, "no parachute");
  while (r.falling && t < down + 5) {
    t += tick;
    sky.move(r, steer({ dir: Math.sign(Math.sin(t * 3)) }), false, t, tick);
    sky.step(t, tick);
  }
  sky.events.length = 0;
  assert.ok(t - down <= 3, "back in the kart after " + (t - down));
  assert.ok(!r.onFoot && !r.exploring && !r.flying && !r.falling && r.cut == null && Math.abs(r.x) <= 5.5 && r.v > 20, "not driving");
  assert.ok(r.d >= 0 && r.d < route.length);
  out.trip = (total(r) - from) / (t - start);
  return { ...out, how, end: t };
}

function survey(id) {
  const started = Date.now(), route = course(id), report = { id };
  route.id = id;
  if (fleet[id] == null) {
    assert.equal(route.airfield, null);
    return report;
  }
  const { spots } = route.airfield, probe = aircraft(route, [racer(route)]);
  assert.equal(spots.length, 2, "two aircraft on course " + id);
  for (const [i, s] of spots.entries()) {
    const share = s.d / route.length, wish = [.2, .65][i], { pos } = s.at;
    assert.equal(s.kind, fleet[id]);
    assert.ok(Math.abs(share - wish) < .16, `${share} of the lap on course ${id}`);
    assert.ok(Math.abs(s.x) > 11 && Math.abs(s.x) < 21, `${s.x} m from the middle of the road on course ${id}`);
    // Room to stand and nothing solid over the strip.
    for (let a = 0; a < 8; a++) {
      const x = pos.x + 3 * Math.cos(a), z = pos.z + 3 * Math.sin(a);
      assert.ok(!probe.air.solidAt(x, probe.air.land(x, z) + 1.5, z), "blocked spot on course " + id);
    }
    assert.ok(probe.air.land(pos.x, pos.z) < route.height(pos.x, pos.z) + .05, "in the water on course " + id);
    // Whoever hops out at the side of the road can walk there.
    for (const side of [-6, 6]) {
      const r = racer(route, 0, { d: s.d - 8 });
      hopOut(r);
      r.x = side;
      let steps = 0;
      const away = aircraft(route, [r]);
      for (; steps < 240 && away.near(r)?.spot.d !== s.d; steps++)
        walk(r, route, tick, Math.abs(s.x - r.x) > .4 ? Math.sign(s.x - r.x) : 0, Math.abs(s.d - r.d) > .4 ? Math.sign(s.d - r.d) : 0, 0, true);
      assert.ok(steps < 240, "no way to the aircraft on course " + id);
    }
    for (const p of route.pads) assert.ok(Math.abs(p.d - s.d) > 4 || Math.abs((p.x ?? 0) - s.x) > 6);
  }
  for (const craft of probe.crafts) {
    const pace = [.95, .85][craft.kind];
    // Every engine with only gas, and one wild style per aircraft in turn.
    const jobs = [["gas", true, 100], ["gas", true, craft.index ? 50 : 200], ["mash", id % 2 === craft.index, 200],
      ...(craft.index ? [["low", true, 100], ["straight", false, 200]] : [["high", false, 100], ["left", false, 200]])];
    for (const [style, assisted, cc] of jobs) {
      const r = racer(route, 0, { assisted, cc }), sky = aircraft(route, [r], { seed: 5 }), c = sky.crafts[craft.index];
      const result = flight(route, sky, r, c, style, 1), text = JSON.stringify({ id, kind: c.kind, style, assisted, cc, ...result });
      assert.ok(result.still < 1, "stuck: " + text);
      // The whole trip is never quicker than staying in the kart.
      assert.ok(result.trip < driving[cc] * 1.02, "faster than driving: " + text);
      if (style !== "gas") continue;
      // A four-year-old who only holds gas gets all the way.
      assert.equal(result.how, "fuel", text);
      assert.ok(Math.abs(result.time - fullFuel) < .1 && result.bumps <= 3 && !result.away, text);
      const speed = result.flown / result.time / driving[cc];
      assert.ok(speed > pace - .12 && speed < pace + .04, speed + " " + text);
      (report.speed ??= []).push(+speed.toFixed(3));
    }
  }
  report.seconds = (Date.now() - started) / 1000;
  return report;
}

// A room: two computers at different frame rates run the same buttons, with
// players who board, fly, shoot and jump out, and one who leaves in the air.
// In a wild one four players hit every button at once, in and out of the sky.
async function room(wild = false) {
  const listeners = {}, labels = {}, element = () => ({ style: {}, remove() {}, append() {}, setAttribute() {},
    getContext: () => ({ clearRect() {}, stroke() {}, beginPath() {}, arc() {}, fill() {} }) });
  let now = 0, look;
  Object.defineProperty(performance, "now", { value: () => now });
  globalThis.window = { addEventListener: (key, fn) => (listeners[key] = fn) };
  globalThis.document = { querySelector: s => (labels[s] ??= { append() {}, setAttribute() {} }), querySelectorAll: () => [], createElement: element };
  globalThis.Path2D = class { lineTo() {} closePath() {} };
  Object.assign(globalThis, { devicePixelRatio: 1, innerWidth: 1000, innerHeight: 650, cancelAnimationFrame() {}, requestAnimationFrame: fn => (listeners.frame = fn) });
  globalThis.watchRace = (...all) => look(...all);
  registerHooks({ load(url, context, next) {
    if (!url.endsWith("/race.js")) return next(url, context);
    const source = readFileSync(fileURLToPath(url), "utf8"), start = "  function step(dt, inputs, edge) {\n";
    assert.ok(source.includes(start));
    return { format: "module", shortCircuit: true, source: source.replace(start, start + "    watchRace(Math.round(time * 60), racers, sky);\n") };
  } });
  const { play, previewFrames } = await import("./race.js"), { names, vehicle } = await import("./models.js");
  const models = names.map((_, i) => vehicle(i)), logs = [];
  const cast = wild ? [6, 7, 8, 9] : [6, 7], seats = cast.map((_, i) => i), seconds = wild ? 40 : 24;
  const moods = [1, 2, 4, 17, 18, 20, 6, 16, 6, 16, 64, 64, 64, 32, 128, 256], held = new Map();
  for (const [who, frame] of wild ? [[6, 1000 / 24], [7, 1000 / 75]] : [[6, 180], [7, 37]]) {
    const queue = [], log = {}, seen = new Set(), heard = new Set();
    // Keep boarding and firing ticks relative to the lights, after the flyover.
    const all = Array.from({length: previewFrames}, () => names.map((_, i) => i < cast.length ? 0 : -1));
    let state = 21;
    const chance = () => (state = (Math.imul(1664525, state) + 1013904223) >>> 0) / 4294967296;
    look = (tick, racers, sky) => {
      // Two walkers arrive beside the two gyrocopters.
      if (wild ? tick > 0 && tick % 480 === 60 : tick === 60) for (const i of [0, 1]) {
        const r = racers[i + (wild ? 2 * (tick % 960 > 480) : 0)], { spot } = sky.crafts[i];
        if (wild && (r.onFoot || r.crash || r.ejection || r.air || r.ramp || r.rail)) continue;
        if (!r.onFoot) hopOut(r);
        Object.assign(r, { d: spot.d - 2, x: spot.x - 4 * Math.sign(spot.x), v: 0 });
        Object.assign(r.kart, { d: spot.d - 4, x: 6 * Math.sign(spot.x) });
      }
      for (const r of racers) if (r.flying) seen.add(r.id + (r.cpu ? "computer" : ""));
      if (wild) racers.forEach(r => mixed(r, tick, seen, held));
      // Somebody is knocked out every four seconds, wherever they are.
      if (wild && tick > 0 && tick % 240 === 120) {
        const r = racers[(tick - 120) / 240 % 4];
        r.driverHP = Math.min(r.driverHP, 1);
        splash(r, whirl, tick / 60, null, null, { side: 1, along: 1 });
        for (const c of sky.crafts) if (c.pilot) c.hp = Math.min(c.hp, 5);
      }
      if (tick > 0) log[tick] = JSON.stringify([racers.map(r => [r.d, r.x, r.v, r.driverHP, r.kart.hp, r.tags, r.exploring,
        r.lap, r.height, r.star, r.combo?.sum, r.item, r.foot?.move, !!r.crash, !!r.ejection]), sky.crafts.map(c => [c.state, c.x, c.y, c.z, c.hp, c.fuel])]);
    };
    const down = cast.map(() => 1);
    for (let t = -180; wild && t < 60 * seconds; t++) {
      const row = Array(names.length).fill(-1);
      for (const i of seats) {
        if (t % 28 === 7 * i) down[i] = (chance() < .95 ? 1 : 2) | (chance() < .3 ? 4 : chance() < .4 ? 8 : 0) | (chance() < .4 ? 16 : 0);
        let bits = down[i] | (chance() < .07 ? moods[Math.floor(chance() * moods.length)] : 0) << 5;
        // Whoever stands by an aircraft climbs in.
        if (t % 480 === 64) bits |= 32 << 5;
        if (t % 480 > 90 && t % 60 < 40) bits |= 64 << 5;
        row[i] = bits | pressureBits(220, true) | aimBits(Math.sin(t / 40 + i));
      }
      all.push(row);
    }
    for (let t = -180; !wild && t < 60 * 24; t++) {
      const row = Array(names.length).fill(-1), turn = Math.floor(t / 20);
      for (const i of [0, 1]) {
        if (i && t > 60 * 9) continue;
        let bits = 1 | [0, 4, 8][Math.abs(turn * 7 + i) % 3] | (chance() < .02 ? 1 << 5 + Math.floor(chance() * 3) : 0);
        if (t === 64 || !i && t === 60 * 17) bits |= 32 << 5;
        if (t > 70 && turn % 2) bits |= 64 << 5;
        if (t > 70 && t % 200 === 9) bits |= 256 << 5;
        row[i] = bits | pressureBits(220, true) | aimBits(Math.sin(t / 40 + i));
      }
      all.push(row);
    }
    let seed = 5;
    const game = play({ renderer: { render() {}, setSize() {}, setPixelRatio() {} }, who, where: 2, models, cc: 100, shade: new Group(), beep: hz => heard.add(hz), show() {},
      random: () => (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296, grid: names.map((_, i) => (i + 6) % names.length),
      network: { grid: cast, cc: 100, seed: 90, queue, input() {}, hosting: () => "" } });
    while (all.length || queue.length > 8) {
      while (queue.length < 14 && all.length) queue.push(all.shift());
      listeners.frame(now += frame);
    }
    if (wild) for (const what of ["flying", "falling", "crash", "roll", "slide", "leap", "thrown", "combo"])
      assert.ok(seen.has(what), "Nobody did this: " + what + ", only " + [...seen].join());
    else {
      assert.ok(seen.has("6") && seen.has("7") && seen.has("7computer"), [...seen].join());
      const after = JSON.parse(log[60 * 21])[0][0];
      assert.ok(after[2] > 20 && !after[6], "the first player drives again " + after);
      // Climbing in, the guns, a balloon and jumping out can all be heard.
      for (const hz of [392, 247, 294, 587]) assert.ok(heard.has(hz), who + " never heard " + hz);
    }
    logs.push(log);
    game.dispose();
  }
  const ticks = Object.keys(logs[0]).filter(t => logs[1][t]);
  assert.ok(ticks.length > 55 * seconds);
  for (const t of ticks) assert.equal(logs[0][t], logs[1][t], "the two computers differ at tick " + t);
  console.log(wild ? "They agree with four players on every button, too." : "Two computers in a room agree on every flight.");
}
// Nobody is ever in two of these at once, and none of them lasts.
function mixed(r, tick, seen, held) {
  const now = [r.flying && "flying", r.falling && "falling", r.crash && "crash", r.ejection && "thrown",
    // A roll goes on over the end of a ramp.
    r.foot?.move || r.foot?.air && "leap"].filter(Boolean);
  assert.ok(now.length < 2, r.id + " is in the middle of " + now.join(" and ") + " at tick " + tick);
  if (r.flying || r.falling) assert.ok(r.onFoot && !r.combo && !r.air && !r.rail && !r.ramp && !r.slide && !r.manual && !r.returning, r.id + " flies and drives");
  for (const what of now) seen.add(what);
  if (r.combo) seen.add("combo");
  // Six seconds after the landing at the latest, there is a kart again.
  r.lostFor = r.returning && !r.ejection ? (r.lostFor ?? 0) + 1 : 0;
  assert.ok(r.lostFor < 60 * 7, r.id + " never gets back to the kart");
  const [state] = now, last = held.get(r);
  if (last?.state !== state) held.set(r, { state, tick });
  else if (state) assert.ok(tick - last.tick < 60 * (state === "flying" ? fullFuel + 2 : 5), r.id + " is stuck: " + state);
}

const mine = process.argv.slice(2).map(Number);
if (["room", "wild"].includes(process.argv[2])) await room(process.argv[2] === "wild");
else if (mine.length) {
  stub();
  for (const id of mine) process.send(survey(id));
  process.disconnect();
} else {
  const shares = 6, reports = [];
  const jobs = [["room"], ["wild"], ...Array.from({ length: shares }, (_, k) => all.filter((_, i) => i % shares === k))];
  const codes = Promise.all(jobs.map(job => new Promise(done => {
    const child = spawn(process.execPath, [fileURLToPath(import.meta.url), ...job], { stdio: ["ignore", "inherit", "inherit", "ipc"] });
    child.on("message", m => reports.push(m)).on("exit", done);
  })));
  stub();
  rules();
  assert.deepEqual(await codes, jobs.map(() => 0));
  assert.equal(reports.length, all.length);
  for (const kind of [BIPLANE, GYROCOPTER]) {
    const speeds = reports.filter(r => fleet[r.id] === kind).flatMap(r => r.speed);
    console.log(["Biplane", "Gyrocopter"][kind], "holding only gas:", Math.min(...speeds), "to", Math.max(...speeds), "of a middling kart's average");
  }
  console.log("Flights on every course stay safe, on the map and no faster than driving.");
}

// ---- The rules, on a few courses ---------------------------------------------

function rules() {
  const route = course(4), town = course(2), { length } = route;
  const run = (sky, r, input, time, seconds, each) => {
    const end = time + seconds;
    while (time < end - 1e-6) {
      time += tick;
      if (sky.holds(r)) sky.move(r, input, false, time, tick);
      sky.step(time, tick);
      each?.(time);
    }
    return time;
  };

  // Walk up to it and press the boarding button. The own kart stays behind.
  {
    const r = racer(route), sky = aircraft(route, [r]), [c] = sky.crafts;
    Object.assign(r, { d: c.spot.d, x: Math.sign(c.spot.x) * 6 });
    assert.equal(sky.use(r, 5), false, "not from the seat of a kart");
    assert.match(parkedHint(r, sky, "E"), /E · Hop out for the biplane/);
    hopOut(r);
    r.x = c.spot.x - Math.sign(c.spot.x) * 4;
    assert.equal(sky.near(r), c);
    assert.equal(parkedHint(r, sky, "E"), "E · Take the biplane");
    assert.equal(sky.use(r, 5), true);
    assert.ok(r.flying && r.aircraft === c.index && c.pilot === r && r.onFoot);
    assert.ok(Math.abs(r.kart.d - c.spot.d) < 5 && Math.abs(r.kart.x) < 8, "the kart waits at the road");
    assert.match(flightHint(r, 5.5, { gas: "W" }), /W/);
    // And jump out with the same button. The machine is back 15 s later.
    let time = run(sky, r, steer(), 5, 6);
    assert.equal(sky.use(r, time), true);
    assert.ok(r.falling && !r.flying && r.aircraft === -1 && c.state === "gone");
    const left = time;
    time = run(sky, r, steer(), time, 3);
    assert.ok(!r.falling && !r.onFoot);
    while (c.state === "gone") sky.step(time += tick, tick);
    assert.ok(Math.abs(time - left - homeTime) < .1 && c.state === "parked" && c.fuel === fullFuel && c.hp === 100);
    assert.equal(c.x, c.spot.at.pos.x);
  }

  // Three laps count in order, and the last stretch is for driving.
  {
    const r = racer(route), sky = aircraft(route, [r]), [c] = sky.crafts;
    board(sky, r, c);
    const far = route.frame(length - 60), place = (craft, d) => {
      const { pos, yaw } = route.frame(d);
      Object.assign(craft, { x: pos.x, y: pos.y + 11, z: pos.z, yaw, v: 48, fuel: 30 });
      Object.assign(r, { d, x: 0 });
    };
    assert.ok(far);
    let time = run(sky, r, steer(), 0, 2);
    place(c, length - 60);
    time = run(sky, r, steer(), time, 3);
    assert.ok(r.lap === 2 && r.completedDistance === length && r.d > 0 && r.d < 160, "over the line in the air");
    r.lap = 3;
    place(c, length - setDown - 120);
    let landed;
    time = run(sky, r, steer(), time, 6, now => { if (!r.flying && !r.falling) landed ??= { now, d: r.d, v: r.v }; });
    assert.ok(landed && landed.d < length - 200 && landed.v >= .9 * r.topSpeed, "back in the kart before the finish: " + JSON.stringify(landed));
    assert.equal(r.kartNote, "Back in your kart for the finish!");
    assert.equal(r.finished, undefined);
    // And nobody takes off this close to the flag.
    hopOut(r);
    const last = sky.crafts[1];
    last.state = "parked";
    Object.assign(r, { d: length - setDown - 100, x: last.spot.x });
    const { pos } = route.frame(r.d, r.x);
    Object.assign(last, { x: pos.x, z: pos.z });
    assert.equal(sky.use(r, time + 20), true);
    assert.ok(!r.flying && /finish/.test(r.kartNote));
  }

  // Cutting across the infield earns nothing, and neither does falling.
  {
    const r = racer(route, 0, { assisted: false }), sky = aircraft(route, [r]), [c] = sky.crafts, { line } = sky;
    board(sky, r, c);
    let time = run(sky, r, steer(), 0, 2), away = 0;
    const back = d => Math.min(...Array.from(line.x, (x, i) => Math.abs(i * line.gap - d) < 120 ? Math.hypot(x - c.x, line.z[i] - c.z) : Infinity));
    for (let i = 0; i < 1500 && r.flying; i++) {
      time += tick;
      const before = r.d;
      sky.move(r, steer({ dir: i < 60 ? 1 : 0 }), false, time, tick);
      sky.step(time, tick);
      if (r.flying && back(r.d) > 48) { away++; assert.equal(r.d, before); }
    }
    assert.ok(away > 30, "it flew away from the road for " + away);
    assert.ok(total(r) - c.spot.d < 26 * driving[100]);
  }

  // Shot down: a dodge keeps paint off, a hit does not.
  {
    const a = racer(route, 0), b = racer(route, 1), sky = aircraft(route, [a, b]), [one, two] = sky.crafts;
    board(sky, a, one);
    board(sky, b, two);
    let time = 0;
    for (; time < 3; time += tick) { sky.move(a, steer(), false, time, tick); sky.move(b, steer(), false, time, tick); sky.step(time, tick); }
    assert.ok(a.flying && b.flying && one.pilot === a && two.pilot === b, "both in use");
    const spot = () => ({ x: two.x, y: two.y + 2, z: two.z });
    // It may have brushed a tree on the way up.
    two.hp = 100;
    sky.move(b, steer({ press: 4 }), false, time, tick);
    assert.equal(sky.hit(two, a, whirl, spot(), time + dodgeTime / 2), false, "paint misses during a roll");
    assert.equal(sky.hit(two, a, whirl, spot(), time + dodgeTime + .1), true);
    assert.ok(Math.abs(two.hp - 100 + whirl.kart * armour) < 1e-9);
    // Fly up behind the other one and hold the trigger.
    let tags = 0;
    for (let i = 0; i < 600 && b.flying; i++) {
      time += tick;
      Object.assign(one, { x: two.x - Math.sin(two.yaw) * 30, y: two.y, z: two.z - Math.cos(two.yaw) * 30, yaw: two.yaw });
      a.d = b.d;
      sky.move(b, steer(), false, time, tick);
      sky.move(a, steer({ fire: true }), false, time, tick);
      sky.step(time, tick);
      tags = a.tags;
    }
    assert.ok(tags >= 8 && b.falling && two.state === "gone" && two.lost.how === "shot", "shot down after " + tags);
    assert.equal(b.driverHP, 100, "the pilot is fine");
    assert.ok(b.stains?.length || b.kart.stains?.length || tags, "and wears the paint");
  }

  // Guns and balloons reach karts and walkers on the road.
  for (const map of [route, town]) {
    const r = racer(map, 0), foe = racer(map, 1), splats = [];
    const sky = aircraft(map, [r, foe], { loot: { splat: (owner, d, x) => splats.push({ d, x }) } }), [c] = sky.crafts;
    board(sky, r, c);
    let time = run(sky, r, steer(), 0, 3);
    time = run(sky, r, steer({ fire: true }), time, 5, () => Object.assign(foe, { d: r.d + 32, x: 0, v: r.v, driverHP: 100, safeUntil: 0 }) && (foe.kart.hp = 100));
    assert.ok(r.tags >= (c.kind === BIPLANE ? 12 : 3), `${r.tags} hits from the ${c.kind}`);
    hopOut(foe);
    let burst = 0;
    time = run(sky, r, steer({ drop: true }), time, 3 * balloonTime + .1, () => {
      Object.assign(foe, { d: r.d + 1.6 + .2 * r.v * Math.max(0, r.exploring?.y - map.frame(r.d).pos.y) / 40, x: r.x, driverHP: 100, safeUntil: 0 });
      for (const e of sky.events.splice(0)) burst += e.type === "burst";
    });
    assert.ok(burst >= 2 && burst <= 4, burst + " balloons");
    assert.ok(splats.length >= 2 && splats.every(s => Math.abs(s.x) < 14 && s.d >= 0 && s.d < map.length + 1), "balloons land on the road");
  }

  // Paint from the ground goes up to meet an aircraft on its way past.
  {
    const pilot = racer(route, 0), walker = racer(route, 1), sky = aircraft(route, [pilot, walker]), [c] = sky.crafts;
    board(sky, pilot, c);
    let time = run(sky, pilot, steer(), 0, 4), hits = 0;
    hopOut(walker);
    walker.marker = whirl;
    for (let i = 0; i < 8; i++) {
      // Point roughly at it, as with a stick. The aiming help does the rest.
      Object.assign(walker, { d: pilot.d + 30, x: 6 });
      const { pos, f, side } = route.frame(walker.d, walker.x), dx = c.x - pos.x, dz = c.z - pos.z;
      walker.aim = Math.atan2(dx * side.x + dz * side.z, dx * f.x + dz * f.z) + .1;
      walker.aim = stickLead(route, walker, [pilot, walker], time, walker.aim);
      const line = paintLine(route, walker, 0, [pilot, walker]), shot = { owner: walker, line, cut: null };
      assert.ok(line.sky, "aims up");
      let far = 0;
      for (let k = 0; k < 40 && far < line.range; k++) {
        time += tick;
        sky.move(pilot, steer(), false, time, tick);
        const from = far;
        far = Math.min(line.range, far + whirl.speed * tick);
        const tag = firstTag(route, [pilot, walker], shot, time, from, far);
        if (tag) { assert.equal(tag.target, pilot); hits += sky.hit(c, walker, whirl, { x: c.x, y: c.y + 2, z: c.z }, time); break; }
      }
    }
    assert.ok(hits >= 5, hits + " of 8 shots from the ground hit");
    // Paint on the road below leaves somebody at eleven metres alone.
    walker.aim = 0;
    const flat = paintLine(route, walker, 0, []);
    assert.ok(!flat.sky && !firstTag(route, [pilot, walker], { owner: walker, line: flat, cut: null }, time, 0, flat.range));
  }

  // Out of a run, a slide, a roll or a leap straight into the cockpit.
  for (const [press, busy] of [[0, () => true], [SLIDE_PRESS, sliding], [ROLL_PRESS, rolling], [JUMP, leaping]]) {
    const r = racer(route), sky = aircraft(route, [r]), [c] = sky.crafts;
    Object.assign(r, { d: c.spot.d - 7, x: c.spot.x });
    hopOut(r);
    r.x = c.spot.x;
    for (let i = 0; i < 24; i++) walk(r, route, tick, 0, 1, i === 14 ? press : 0, true);
    assert.ok(busy(r), "not busy with " + press);
    assert.equal(sky.use(r, 5), true);
    assert.ok(r.flying && !r.foot && !r.height && !evading(r), "still on foot after " + press);
    assert.ok(!canThrow(r, 5), "a pilot cannot be thrown like a kart");
    const time = run(sky, r, steer(), 5, 2);
    sky.use(r, time);
    for (let t = time; t < time + 5 && sky.holds(r); t += tick) { sky.move(r, steer(), false, t, tick); sky.step(t, tick); }
    assert.ok(!r.onFoot && !r.crash && !r.foot?.move && !r.returning, "back at the wheel after " + press);
  }

  // Nobody climbs in while they tumble, run back or sit out.
  for (const state of [{ returning: true }, { timeoutUntil: 9, driverHP: 0 }, { ejection: { until: 9 } }]) {
    const r = racer(route), sky = aircraft(route, [r]), [c] = sky.crafts;
    hopOut(r);
    Object.assign(r, { d: c.spot.d, x: c.spot.x });
    assert.equal(sky.near(r), c);
    Object.assign(r, state);
    assert.equal(sky.use(r, 5), false, "boards with " + Object.keys(state)[0]);
    assert.ok(!r.flying && c.state === "parked");
  }
  // Nor out of a kart that is still turning over.
  {
    const r = racer(route, 0, { v: 40 }), sky = aircraft(route, [r]), [c] = sky.crafts;
    Object.assign(r, { d: c.spot.d, x: 0 });
    throwKart(r, 5, "tumble", {});
    assert.ok(r.crash && !sky.use(r, 5));
    switchKart(r, [r], 5);
    assert.ok(!r.onFoot && !r.flying && r.crash && c.state === "parked");
  }

  // Balloons soak whoever stands there, not whoever rolls or slides past.
  for (const [press, wet] of [[0, true], [SLIDE_PRESS, false], [ROLL_PRESS, false]]) {
    const r = racer(route, 0), foe = racer(route, 1), sky = aircraft(route, [r, foe]), [c] = sky.crafts;
    board(sky, r, c);
    let time = run(sky, r, steer(), 0, 3), burst = false;
    hopOut(foe);
    for (let i = 0; i < 240 && !burst; i++) {
      time += tick;
      sky.move(r, steer({ drop: true }), false, time, tick);
      // Right under the falling balloon.
      const o = sky.drops[0] ?? c, { line } = sky, at = line.closest(o.x, o.z);
      const x = (o.z - line.z[at]) * line.fx[at] - (o.x - line.x[at]) * line.fz[at];
      Object.assign(foe, { d: at * line.gap, x, driverHP: 100, safeUntil: 0, foot: null });
      if (press) walk(foe, route, tick, 0, 1, press, false);
      sky.step(time, tick);
      burst = sky.events.splice(0).some(e => e.type === "burst");
    }
    assert.ok(burst && (foe.driverHP < 100) === wet, `${foe.driverHP} HP left after a balloon and press ${press}`);
  }

  // An aircraft holds out about as long as before the blasters got stronger.
  {
    const r = racer(route, 0), foe = racer(route, 1), sky = aircraft(route, [r, foe]), [c] = sky.crafts, shots = {};
    board(sky, r, c);
    for (const marker of markers) {
      c.hp = 100;
      shots[marker.name] = 0;
      while (c.hp > 0) { shots[marker.name]++; c.hp -= marker.kart * armour; }
    }
    assert.ok(Object.values(shots).every(n => n >= 2 && n <= 19), JSON.stringify(shots));
  }

  // A computer driver on the way to an aircraft who gets hit starts over.
  {
    const field = Array.from({ length: 12 }, (_, i) => racer(route, i, { cpu: true, lap: 2, completedDistance: length })), sky = aircraft(route, field, { seed: 11 });
    field.forEach((r, i) => { r.d = 400 - i * 9; });
    let time = 30, thrown = null;
    for (; time < 260 && !thrown; time += tick) {
      for (const r of field) {
        if (sky.holds(r)) sky.move(r, steer(), true, time, tick);
        else if ((r.d += 52 * tick) > length) r.d -= length;
        r.v = r.errand ? r.v : 58;
        if (r.errand && !r.onFoot) thrown = r;
      }
      sky.step(time, tick);
    }
    assert.ok(thrown, "nobody went for an aircraft");
    thrown.safeUntil = 0;
    throwKart(thrown, time, "tumble", {});
    assert.ok(thrown.crash);
    for (let i = 0; i < 2; i++) { if (sky.holds(thrown)) sky.move(thrown, steer(), true, time, tick); sky.step(time += tick, tick); }
    assert.ok(!sky.holds(thrown) && !thrown.flying, "the crash has the kart to itself");
  }

  // The computer flies on when a player drops out, and lands by itself.
  {
    const r = racer(route), sky = aircraft(route, [r]), [c] = sky.crafts;
    board(sky, r, c);
    let time = run(sky, r, steer({ dir: 1 }), 0, 6);
    r.cpu = true;
    const from = total(r);
    for (let i = 0; i < 2400 && (r.flying || r.falling); i++) {
      time += tick;
      sky.move(r, steer(), true, time, tick);
      sky.step(time, tick);
      assert.ok(!r.flying || sky.holds(r));
    }
    assert.ok(!r.onFoot && !r.flying && total(r) - from > 60, "landed and drives");
  }

  // It teases people with paint, and never knocks anybody out of their kart.
  {
    const r = racer(route, 0, { cpu: true }), child = racer(route, 1), sky = aircraft(route, [r, child]), [c] = sky.crafts;
    board(sky, r, c);
    let time = 0, hits = 0;
    for (; r.flying; time += tick) {
      Object.assign(child, { d: r.d + 30, x: 0, v: r.v });
      const before = child.driverHP;
      sky.move(r, steer(), true, time, tick);
      sky.step(time, tick);
      hits += child.driverHP < before;
    }
    assert.ok(hits > 2 && child.driverHP >= 25 && child.kart.hp >= 25 && !child.ejection, JSON.stringify([hits, child.driverHP, child.kart.hp]));
  }

  // Now and then somebody from the middle of the pack stops for a flight.
  {
    const field = Array.from({ length: 12 }, (_, i) => racer(route, i, { cpu: true, lap: 2, completedDistance: length })), sky = aircraft(route, field, { seed: 11 });
    field.forEach((r, i) => { r.d = 400 - i * 9; });
    let time = 30, flights = 0, most = 0;
    const seen = new Set(), was = new Set();
    for (; time < 260; time += tick) {
      for (const r of field) {
        if (sky.holds(r)) sky.move(r, steer(), true, time, tick);
        else {
          r.v = 58;
          r.d += r.v * .9 * tick;
          if (r.d > length) { r.d -= length; r.lap = 2; }
          if (r.onFoot && !stopped(r)) assert.fail("left on foot");
        }
      }
      sky.step(time, tick);
      const up = field.filter(r => r.flying);
      most = Math.max(most, up.length);
      for (const r of up) if (!was.has(r)) { flights++; seen.add(r.id); }
      was.clear();
      up.forEach(r => was.add(r));
    }
    assert.ok(flights >= 2 && flights <= 12 && most === 1, `${flights} flights, ${most} at once`);
  }

  // A hoop over a ramp gives its star to a pilot who goes through it.
  {
    const ramp = route.stations.find(s => s.type === RAMP), r = racer(route), sky = aircraft(route, [r]), [c] = sky.crafts;
    board(sky, r, c);
    let time = run(sky, r, steer(), 0, 2);
    const { pos, yaw } = route.frame(ramp.end - 12);
    Object.assign(c, { x: pos.x, y: pos.y + 3.4, z: pos.z, yaw, hold: 3.4 });
    Object.assign(r, { d: ramp.end - 12, x: 0, nextStation: ramp });
    run(sky, r, steer({ brake: true }), time, .8);
    assert.equal(r.stars, 1);
  }

  // Two computers with the same buttons agree to the last bit, whatever the
  // eyes do with the events.
  {
    const game = drain => {
      const field = [0, 1, 2].map(i => racer(town, i)), sky = aircraft(town, field, { seed: 77 });
      board(sky, field[0], sky.crafts[0]);
      board(sky, field[1], sky.crafts[1]);
      let state = 9;
      const roll = () => (state = (Math.imul(1664525, state) + 1013904223) >>> 0) / 4294967296;
      for (let i = 0; i < 1500; i++) {
        const time = i * tick;
        for (const r of field) if (sky.holds(r)) sky.move(r, steer({ gas: roll() < .9, dir: Math.floor(roll() * 3) - 1, fire: roll() < .5, drop: roll() < .1, press: roll() < .02 ? 4 : 0 }), false, time, tick);
        sky.step(time, tick);
        if (drain) sky.events.length = 0;
      }
      assert.ok(sky.events.length <= 160);
      return JSON.stringify([sky.crafts.map(c => [c.x, c.y, c.z, c.yaw, c.hp, c.fuel]), field.map(r => [r.d, r.x, r.v, r.tags, r.kart.hp])]);
    };
    assert.equal(game(true), game(false));
  }

  // The camera stays level and behind, through a roll, a turn and the landing.
  {
    const r = racer(route), sky = aircraft(route, [r]), [c] = sky.crafts, camera = new PerspectiveCamera(60, 1.7), state = {}, right = new Vector3();
    const { pos, yaw } = c.spot.at, f = new Vector3();
    camera.position.set(pos.x, pos.y + 10, pos.z - 9);
    board(sky, r, c);
    let last;
    run(sky, r, steer({ dir: .5 }), 0, 12, time => {
      const p = r.exploring;
      f.set(Math.sin(p.yaw), 0, Math.cos(p.yaw));
      r.shown = { ground: { pos: new Vector3(p.x, p.y, p.z), f: f.clone(), yaw: p.yaw }, exploring: p };
      flightCamera(camera, r, state, tick, false, route);
      right.set(1, 0, 0).applyQuaternion(camera.quaternion);
      assert.ok(Math.abs(right.y) < 1e-6, "the horizon is level");
      if (time > 2) {
        const gap = Math.hypot(camera.position.x - p.x, camera.position.z - p.z);
        assert.ok(gap > 7 && gap < 20, gap + " m behind");
        assert.ok(camera.position.distanceTo(last) < 2.6, "smooth");
      }
      last = camera.position.clone();
    });
    assert.ok(yaw != null);
  }
  assert.equal(flightStatus({ overheadUntil: 5, overhead: "Biplane above!" }, 4), "Biplane above!");
  assert.ok(new Group());
  console.log("Boarding, guns, balloons, dodges, landing, computer pilots and the camera passed.");
}
