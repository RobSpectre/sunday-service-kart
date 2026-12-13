// Compare three ways to take the same 218 m sector. Preserve real geometry,
// slopes, steering and fixed-step timing. Exclude pickups, other drivers,
// wall rides, shortcuts and ramps to isolate the handling and turbo.
import assert from "node:assert/strict";
import { courseCurve } from "../routes.js";
import { handling, MPS_PER_MPH, names } from "../models.js";
import { venues } from "../catalog.js";
import { followRoad, drive } from "../dynamics.js";
import {
  jump,
  flight,
  steerKart,
  progressSpeed,
  updateDrift,
  speedLimit,
} from "../driving.js";

const dt = 1 / 60;
const releaseTick = Math.round(1.4 / dt);
const noop = () => {};
const sectors = [
  // Course ID and apex distance from start in metres, including a downhill
  // turn in Old Town where the hop spends extra time in the air.
  [0, 1472],
  [1, 1526],
  [2, 554],
  [7, 1592],
  [3, 1064],
  [10, 3065],
];

function run(frame, apex, id, speed, lane, mode) {
  const [top, accel, steer, brakes, grass] = handling[id];
  const side = Math.sign(frame(apex + 8).f.dot(frame(apex - 8).side));
  const end = apex + 150;
  const r = {
    id,
    d: apex - 68,
    x: lane * side,
    v: speed * top,
    topSpeed: top,
    yaw: 0,
    turn: 0,
    heading: 0,
    lateral: 0,
    level: 0,
    charge: 0,
    slide: 0,
    air: 0,
    hit: 0,
    boost: 0,
    boostSpeed: 48,
    height: 0,
    chain: 0,
    sideHop: 0,
  };
  let releasedAt,
    exitSpeed,
    offRoad = 0;
  for (let tick = 0; tick < 600; tick++) {
    const time = tick * dt;
    const ground = frame(r.d, r.x);
    followRoad(r, ground);
    const bend = frame(r.d + 5).f.dot(ground.side);

    // Same full-throttle driver in all modes. Commit to the turn through
    // landing, aim just inside the apex, then recover to the centre line.
    const target = r.d < apex + 32 ? 4.7 * side : 0;
    const stick =
      time < 0.3
        ? side
        : time < 0.56
          ? 0.55 * side
          : 0.38 * (target - r.x - 0.24 * r.lateral) + 3 * bend;
    const dir = Math.abs(stick) < 0.13 ? 0 : Math.sign(stick);
    const pressure = Math.min(1, Math.abs(stick));
    if (tick === 0 && mode !== "steer") jump(r, time, side);
    if (tick === releaseTick) releasedAt = r.d;
    const held = mode === "drift" && tick < releaseTick;
    updateDrift(r, time, dt, held, dir, bend, noop, pressure);
    steerKart(r, dt, dir, bend, steer, false, false, pressure);
    const cap = speedLimit(r, time, top, grass);
    drive(r, time, dt, true, false, cap, accel, brakes);
    if (!r.air && Math.abs(r.x) > 6.65) offRoad += dt;
    const previous = r.d;
    r.d += progressSpeed(r, bend) * dt;
    if (r.air) {
      followRoad(r, frame(r.d, r.x));
      flight(r, time, false, noop);
    }
    if (r.d >= apex + 90 && exitSpeed === undefined) exitSpeed = r.v;
    if (r.d >= end) {
      const elapsed = time + (dt * (end - previous)) / (r.d - previous);
      return {
        elapsed,
        releasedAt,
        exitSpeed,
        offRoad,
        turbo: r.turboLevel || 0,
      };
    }
  }
  throw Error("Timed sector failed to finish");
}

const all = [];
const mean = (rows, key) =>
  rows.reduce((total, r) => total + r[key], 0) / rows.length;
function summarize(label, rows) {
  return {
    sector: label,
    pairs: rows.length,
    wins: rows.filter((r) => r.gain > 0).length,
    "vs steer (ms)": Math.round(1000 * mean(rows, "gain")),
    "vs hop (ms)": Math.round(1000 * mean(rows, "overHop")),
    "at release (m)": +mean(rows, "lead").toFixed(2),
    "exit Δmph": +mean(rows, "delta").toFixed(1),
    "grass (ms)": Math.round(1000 * mean(rows, "offRoad")),
    turbos: rows.filter((r) => r.turbo > 0).length,
  };
}
// --all stresses every intermediate sector boundary, including broad bends
// and rapid changes of direction, with starting lines nearer the shoulders.
const extended = process.argv.includes("--all");
const table = [];
for (const course of venues.keys()) {
  const selected = sectors.find(([id]) => id === course);
  if (!extended && !selected) continue;
  const { frame, streets } = courseCurve(course);
  const bends = extended
    ? streets.slice(1).map((s) => Math.round(s.start))
    : [selected[1]];
  const rows = [];
  for (const apex of bends)
    for (const id of handling.keys()) {
      for (const speed of [0.65, 1]) {
        for (const lane of extended ? [-3, 3] : [-2, 0, 2]) {
          const inputs = [frame, apex, id, speed, lane];
          const steer = run(...inputs, "steer");
          const hop = run(...inputs, "hop");
          const drift = run(...inputs, "drift");
          rows.push({
            scenario: `${venues[course]} at ${apex} m, ${names[id]}, ${speed * 100}% entry speed, ${lane} m inward`,
            gain: steer.elapsed - drift.elapsed,
            overHop: hop.elapsed - drift.elapsed,
            lead: drift.releasedAt - steer.releasedAt,
            delta: (drift.exitSpeed - steer.exitSpeed) / MPS_PER_MPH,
            offRoad: drift.offRoad,
            turbo: drift.turbo,
          });
        }
      }
    }
  all.push(...rows);
  table.push(summarize(venues[course], rows));
}
console.table([...table, summarize("All", all)]);
for (const row of all) {
  assert.ok(row.turbo > 0, `Missed drift on landing: ${row.scenario}`);
  assert.ok(row.gain > 0 && row.overHop > 0, `Slower drift: ${row.scenario}`);
  assert.ok(row.delta > 0, `No exit speed advantage: ${row.scenario}`);
}
