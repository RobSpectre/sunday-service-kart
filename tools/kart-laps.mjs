// Compare the six karts with measured laps: every kart alone on every course,
// in three driving styles. Run with --tune to search for launch and steering
// figures that leave nobody ahead. Speed, weight and hang stay as they are,
// because the desktop game shares them.
import { fork } from "node:child_process";
import { availableParallelism } from "node:os";
import { fileURLToPath } from "node:url";
import { racePads, localCups } from "../catalog.js";
import { progressSpeed, speedLimit, steerKart, turboSpeed, updateDrift } from "../driving.js";
import { drive, followRoad } from "../dynamics.js";
import { engineClass } from "../engine-class.js";
import { karts, MPS_PER_MPH } from "../kart-ratings.js";
import { names } from "../models.js";
import { coinsAlong, collect } from "../rewards.js";
import { advance, courseCurve } from "../routes.js";
import { flight, jump, ride, startGrind, takeoff, tendCombo } from "../tricks.js";

const dt = 1 / 60, quiet = () => {};
export const styles = ["gas", "steer", "drift"];
export const courses = localCups.flatMap(c => c.tracks);

export function course(where) {
  const route = courseCurve(where);
  route.pads = racePads(where, route);
  return { route, coins: coinsAlong(route) };
}

// Seconds for three laps. "gas" only holds the pedal, "steer" follows the
// racing line and "drift" also slides through every bend for turbos. Nobody
// presses anything in the air, so every ramp pays its automatic flip.
export function race({ route, coins }, id, cc, style) {
  const c = engineClass(cc), k = karts[id], top = k.mph * MPS_PER_MPH * c.speed;
  const accel = k.launch * c.launch, steer = k.steer * c.turn, brakes = k.brakes * c.brake;
  for (const coin of coins) coin.next = -Infinity;
  const r = { id, d: -15, x: 0, v: 0, topSpeed: top, classScale: c.speed, cc, yaw: 0, turn: 0,
    heading: 0, lateral: 0, level: 0, charge: 0, slide: 0, air: 0, boost: 0, boostSpeed: 48,
    height: 0, chain: 0, sideHop: 0, coins: 0, travel: 0, cut: null, assisted: true };
  let held = false, pressure = 0, dir = 0;
  for (let tick = 0; tick < 60 * 700; tick++) {
    const time = tick * dt, old = r.d, ground = route.frame(r.d, r.x);
    followRoad(r, ground);
    tendCombo(r, time, dt);
    const bend = route.frame(r.d + 5).f.dot(ground.side);
    if (style !== "gas" && tick % 5 === 0) {
      const ahead = route.frame(r.d + 24).f.dot(route.frame(r.d).side);
      const stick = .3 * (Math.max(-3, Math.min(3, ahead * 4)) - r.x - .24 * r.lateral) + 3 * bend;
      dir = Math.abs(stick) < .13 ? 0 : Math.sign(stick);
      pressure = Math.min(1, Math.abs(stick));
      if (style === "drift") {
        const sweep = Math.abs(ahead) > .16 && !r.air && !r.ramp && !r.rail;
        if (sweep && !held && !r.slide) { held = true; jump(r, time, Math.sign(ahead)); }
        else if (held && !r.hopping && (Math.abs(ahead) < .1 || r.level >= 3 || !r.slide)) held = false;
        if (held) { dir = Math.sign(ahead); pressure = Math.max(.6, pressure); }
      }
    }
    updateDrift(r, time, dt, held, dir, bend, quiet, pressure);
    steerKart(r, dt, dir, bend, steer, false, true, pressure);
    ride(r, time, held, dir, false, route);
    drive(r, time, dt, true, false, speedLimit(r, time, top, top * (1 - k.dirt)), accel, brakes);
    advance(route, r, progressSpeed(r, bend) * dt, false);
    if (r.d >= 3 * route.length) return time;
    if (r.air || r.ramp || r.rail) followRoad(r, route.frame(r.d, r.x));
    collect(r, coins, route, old, time);
    for (const p of route.pads) {
      const gap = route.wrap(p.d - old);
      if (gap <= 0 || gap > r.d - old + 1e-8 || r.air > 0 || r.rail || p.type === "crate") continue;
      if (Math.abs(r.x - p.x) < (p.type === "rail" ? 2.55 : 2.75)) r.ramp = { start: old + gap, p };
    }
    r.height = 0;
    if (r.ramp) {
      const { start, p } = r.ramp;
      r.height = .16 * (r.d - start);
      if (r.d - start >= 6) {
        if (p.type === "rail") {
          startGrind(r, start, p, dir, false);
          r.v = Math.max(r.v, Math.min(turboSpeed(r, 46), r.v + 2.5));
        } else takeoff(r, time, route);
      }
    }
    if (r.rail) {
      r.x += (r.rail.x - r.x) * (1 - Math.exp(-22 * dt));
      r.lateral = 0;
      r.v += (Math.max(r.v, turboSpeed(r, 46)) - r.v) * (1 - Math.exp(-4 * dt));
      r.height = 1.06;
      if (r.d >= r.rail.end) takeoff(r, time, route);
    }
    if (r.air > 0) flight(r, time);
  }
  return Infinity;
}

// Average pace against the field and courses won, for each class and style.
export function standings(laps) {
  const table = {};
  for (const { cc, style, times } of laps) {
    const row = table[cc + style] ??= { cc, style, courses: 0, pace: karts.map(() => 0), wins: karts.map(() => 0) };
    const mean = times.reduce((a, b) => a + b) / times.length;
    times.forEach((t, i) => row.pace[i] += t / mean - 1);
    row.wins[times.indexOf(Math.min(...times))]++;
    row.courses++;
  }
  for (const row of Object.values(table)) row.pace = row.pace.map(p => p / row.courses);
  return Object.values(table);
}

// Ratings travel to a few workers, which share the courses.
function measure() {
  const shares = Math.min(6, availableParallelism());
  return Promise.all(Array.from({ length: shares }, (_, i) => new Promise((done, fail) => {
    const worker = fork(fileURLToPath(import.meta.url), ["--worker"]);
    worker.on("message", done).on("exit", code => code && fail(Error("A lap worker stopped")));
    worker.send({ karts, share: courses.filter((_, n) => n % shares === i) });
  }))).then(parts => standings(parts.flat()));
}

function print(table) {
  console.log("cc  style  " + karts.map((_, i) => names[i].padStart(13)).join(""));
  for (const { cc, style, pace, wins } of table) console.log(String(cc).padEnd(4) + style.padEnd(7) +
    pace.map((p, i) => ((100 * p).toFixed(2) + "% " + String(wins[i]).padStart(2)).padStart(13)).join(""));
}

if (process.argv.includes("--worker")) process.once("message", ({ karts: given, share }) => {
  given.forEach((k, i) => Object.assign(karts[i], k));
  const laps = share.flatMap(where => {
    const track = course(where);
    return [50, 100, 200].flatMap(cc => styles.map(style =>
      ({ cc, style, times: karts.map((_, id) => race(track, id, cc, style)) })));
  });
  process.send(laps, () => process.exit());
});
else if (process.argv[1] === fileURLToPath(import.meta.url)) {
  let table = await measure();
  print(table);
  const mean = (rows, i) => rows.reduce((sum, row) => sum + row.pace[i], 0) / rows.length;
  for (let round = 1; process.argv.includes("--tune") && round <= 8; round++) {
    // Launch decides the drifting laps and steering the others.
    let moved = 0;
    karts.forEach((k, i) => {
      const slides = mean(table.filter(t => t.style === "drift"), i), rest = mean(table.filter(t => t.style !== "drift"), i);
      for (const [key, pace] of [["launch", slides], ["steer", rest]]) {
        const step = pace > .012 ? .5 : pace < -.012 ? -.5 : 0;
        if (step) { k[key] += step; moved++; }
      }
    });
    if (!moved) break;
    table = await measure();
    console.log("Round " + round + ": moved " + moved + " figures.");
    print(table);
  }
  if (process.argv.includes("--tune")) karts.forEach((k, i) => console.log(names[i].padEnd(9), "launch", k.launch, "steer", k.steer));
}
