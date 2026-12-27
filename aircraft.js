// The aircraft as the race sees them: flying, guns, balloons, damage and the
// way back to the kart. Everything runs on race ticks from the players'
// buttons and one seed, so every computer in an online race agrees. Drawing
// is in aircraft-view.js, and the places where they wait in aircraft-spots.js.
import { MathUtils, Vector3 } from "three";
import { BIPLANE, GYROCOPTER, aircraftNames } from "./aircraft-spots.js";
import { headroom } from "./airspace.js";
import { drivingFrame } from "./free-drive.js";
import { paceScale, way } from "./dynamics.js";
import { footShare, markers } from "./paint-markers.js";
import { hopOut, kartOffset, landInKart, nearbyKart, splash, stain, stopped, walk } from "./kart-party.js";
import { notice } from "./crash.js";
import { afoot, evading } from "./footwork.js";
import { shove } from "./paint-aim.js";
import { coatDose } from "./paint-coat.js";
import { nextLap, raceDistance, raceLaps, ranking } from "./race-finish.js";
import { RAMP, collectStar } from "./block-party.js";

const { clamp, damp, euclideanModulo, lerp, smoothstep } = MathUtils;
const between = (a, b) => euclideanModulo(b - a + Math.PI, 2 * Math.PI) - Math.PI;

// What the karts of a full field average over a race, in metres per second.
// An aircraft is a detour with a view, so it cruises a little below that.
const field = { 50: 40.5, 100: 60.2, 200: 73.5 };
const share = [.95, .85];
export const fullFuel = 35, homeTime = 15, balloonTime = 2.5, setDown = 350;
const lowest = 2.5, highest = 40, cruise = 11;
// How far to either side of the road a flight still counts.
const corridor = 45, edge = 66, limit = 106;
const climbing = [15, 14], sinking = [13, 11], turning = [1.75, 2.1];
export const dodgeTime = .35, rollTime = .7, loopTime = 1.15;
// Paint hits karts hard. An aircraft shrugs some of it off, so a pilot stays
// up for about as many hits as it takes to learn to dodge.
export const armour = .6;
// Whirl and Cannon do the damage, so a change to those counts here too.
const guns = [
  { marker: markers.find(m => m.id === 13), ticks: 8, speed: 135, radius: .3, reach: 125, cone: .24, muzzles: [[-.36, 2.83, 2.4], [.36, 2.83, 2.4]] },
  { marker: markers.find(m => m.id === 14), ticks: 46, speed: 100, radius: .62, reach: 95, cone: .3, muzzles: [[0, .58, 2.9]] },
];
const spread = { 50: .12, 100: .065, 200: .035 };

// The centre of the road every two metres, for looking ahead without
// building a frame each time.
function centreline(route) {
  const n = Math.floor(route.length / 2), gap = route.length / n;
  const x = new Float64Array(n), y = new Float64Array(n), z = new Float64Array(n), fx = new Float64Array(n), fz = new Float64Array(n);
  for (let i = 0; i < n; i++) {
    const { pos, f } = route.frame(i * gap), flat = Math.hypot(f.x, f.z);
    x[i] = pos.x; y[i] = pos.y; z[i] = pos.z; fx[i] = f.x / flat; fz[i] = f.z / flat;
  }
  // The closest bit of road from anywhere on the map.
  const near = new Map(), size = 32, span = Math.ceil(limit / size) + 1, best = new Map();
  for (let i = 0; i < n; i += 4) {
    const a = Math.floor(x[i] / size), b = Math.floor(z[i] / size);
    for (let u = a - span; u <= a + span; u++) for (let v = b - span; v <= b + span; v++) {
      const key = (u + 4096) * 8192 + v + 4096, far = ((u + .5) * size - x[i]) ** 2 + ((v + .5) * size - z[i]) ** 2;
      if (far < (best.get(key) ?? Infinity)) { best.set(key, far); near.set(key, i); }
    }
  }
  function closest(px, pz) {
    const from = near.get((Math.floor(px / size) + 4096) * 8192 + Math.floor(pz / size) + 4096);
    if (from == null) return -1;
    let at = from, least = Infinity;
    for (let k = -14; k <= 14; k++) {
      const i = euclideanModulo(from + k, n), far = (x[i] - px) ** 2 + (z[i] - pz) ** 2;
      if (far < least) { least = far; at = i; }
    }
    return at;
  }
  return { n, gap, x, y, z, fx, fz, closest };
}

export function aircraft(route, racers, { seed = 1, say = () => {}, loot = null } = {}) {
  const { airfield, length } = route;
  const events = [], crafts = [], rounds = [], drops = [];
  if (!airfield) return { crafts, rounds, drops, events, holds: () => false, use: () => false, recall: () => false, near: () => null, step() {}, move() {}, release() {} };
  const { air, spots } = airfield, line = centreline(route);
  let state = (seed ^ 0x51f15e) >>> 0;
  const random = () => (state = (Math.imul(1664525, state) + 1013904223) >>> 0) / 4294967296;
  const at = i => euclideanModulo(i, line.n);
  let lastErrand = 0;

  for (const [index, spot] of spots.entries()) {
    crafts.push({ index, spot, kind: spot.kind });
    park(crafts[index]);
  }
  for (const r of racers) {
    r.flying = r.falling = false;
    r.aircraft = -1;
    r.craft = r.errand = null;
  }

  // Only for the eyes and ears. The race never reads these back.
  function show(type, x, y, z, extra) {
    if (events.length < 160) events.push({ type, x, y, z, ...extra });
  }
  function park(c) {
    const { pos, yaw } = c.spot.at;
    Object.assign(c, {
      state: "parked", x: pos.x, y: c.spot.y, z: pos.z, yaw, v: 0, vy: 0, turn: 0, climb: 0, travel: 0,
      hp: 100, fuel: fullFuel, pilot: null, readyAt: 0, hold: cruise, over: false, slide: 1,
      since: -100, rollAt: -100, rollSide: 1, loopAt: -100, dodgeUntil: -100, safeUntil: -100, touchAt: -100,
      nextShot: 0, nextDrop: 0, barrel: 0, shotAt: -100, hitAt: -100, stuck: 0, rescue: 0, away: false, warned: false,
      lost: null, gunYaw: 0, gunPitch: 0, mark: null, painter: null, lane: 0, leaveAt: Infinity,
    });
  }

  // ---- Getting in and out --------------------------------------------------

  const here = r => drivingFrame(route, r).pos;
  function near(r) {
    if (!afoot(r) || r.returning || stopped(r) || r.finished != null || r.air) return null;
    let best = null, gap = 5;
    const pos = here(r);
    for (const c of crafts) {
      if (c.state !== "parked") continue;
      const far = Math.max(0, Math.hypot(pos.x - c.x, pos.z - c.z) - 2.6);
      if (far < gap) { gap = far; best = c; }
    }
    if (!best) return null;
    const other = nearbyKart(r, racers, 0);
    // Somebody who walks this way wants to fly, so the kart has to be close.
    if (other && Math.hypot(...kartOffset(r, other.onFoot ? other.kart : other)) < gap * .6) return null;
    return best;
  }
  const finishing = r => r.lap >= raceLaps && r.d > length - setDown - 260;

  // The boarding button. Returns true when it was meant for an aircraft.
  function use(r, time) {
    if (r.falling) return true;
    if (r.flying) { leave(r, time); return true; }
    if (time < 0) return false;
    const c = near(r);
    if (!c) return false;
    if (finishing(r)) notice(r, "Too close to the finish!", time);
    else climbIn(r, c, time);
    return true;
  }
  function climbIn(r, c, time) {
    Object.assign(c, { state: "flying", pilot: r, since: time, safeUntil: time + 1.5, v: c.kind === BIPLANE ? 10 : 0, vy: 0, nextShot: time + .5, nextDrop: time + .5 });
    Object.assign(r, { flying: true, aircraft: c.index, craft: c, errand: null, recallAt: Infinity, burstLeft: 0,
      cut: null, height: 0, heading: 0, walking: false, previousPose: null, sprint: null, foot: null });
    r.flights = (r.flights ?? 0) + 1;
    r.exploring = { x: c.x, y: c.y, z: c.z, yaw: c.yaw };
    c.leaveAt = Infinity;
    notice(r, "Up, up and away!", time);
    show("start", c.x, c.y, c.z, { r });
  }

  // Is there a roof over this stretch of road that the pilot is above?
  function covered(d, y) {
    const i = at(Math.round(d / line.gap)), c = air.exact(line.x[i], line.z[i]);
    return c.under < y && c.over > line.y[i] + 2.5;
  }
  function leave(r, time, { message = "Hop in!", finish = false, how = "left" } = {}) {
    const c = r.craft;
    c.lost = { time, how, x: c.x, y: c.y, z: c.z, yaw: c.yaw, v: c.v, side: c.slide };
    Object.assign(c, { state: "gone", pilot: null, readyAt: time + homeTime });
    const ground = line.y[at(Math.round(r.d / line.gap))];
    const span = finish ? 1.5 : clamp((c.y - ground) / 11, 1.5, 2.2);
    // Drift forward at a canopy's pace, and never over the line.
    let to = Math.max(r.d, Math.min(r.d + 12 * span, length - 12));
    if (covered(to, c.y)) for (let back = 4; back <= 80; back += 4)
      if (to - back > 5 && !covered(to - back, c.y)) { to -= back; break; }
    r.falling = { start: time, span, from: { x: c.x, y: c.y, z: c.z, yaw: c.yaw }, d: r.d, to, x: clamp(r.x, -4.5, 4.5), message, finish };
    r.flying = false;
    r.aircraft = -1;
    r.craft = null;
    r.v = 12 / paceScale;
    // The kart is waiting where the canopy comes down.
    Object.assign(r.kart, { d: to, x: r.falling.x, cut: null, exploring: null });
    r.fitted = null;
    show("jump", c.x, c.y, c.z, { r });
  }
  function fall(r, dir, time, dt) {
    const f = r.falling, u = clamp((time - f.start) / f.span, 0, 1);
    f.x = clamp(f.x + dir * 7 * dt, -5.5, 5.5);
    if (dir) { r.kart.x = f.x; r.fitted = null; }
    r.d = lerp(f.d, f.to, u);
    r.x = damp(r.x, f.x, 6, dt);
    const ground = route.frame(f.to, f.x), ease = 1 - (1 - u) ** 2, drop = u * u * (1.6 - .6 * u);
    const p = r.exploring;
    p.x = lerp(f.from.x, ground.pos.x, ease);
    p.z = lerp(f.from.z, ground.pos.z, ease);
    p.y = lerp(f.from.y, ground.pos.y, drop);
    // Pass over the roofs on the way in from the side.
    const roof = air.exact(p.x, p.z).base;
    if (u < .9 && roof > p.y && roof < f.from.y + 6) p.y = roof;
    p.yaw += between(p.yaw, ground.yaw) * (1 - Math.exp(-5 * dt));
    r.travel += 12 * dt;
    if (u < 1) return;
    r.falling = false;
    r.d = f.to;
    landInKart(r, f.to, f.x, r.topSpeed * (f.finish ? .95 : .8), f.message, time);
  }
  // R, View or a tap: the same as jumping out, since a kart can't be called
  // to a cloud.
  function recall(r, time) {
    if (r.falling) return true;
    if (!r.flying) return false;
    leave(r, time);
    return true;
  }
  // After the race, or when a finish is timed out.
  function release(r) {
    if (r.craft) Object.assign(r.craft, { state: "gone", pilot: null, readyAt: Infinity, lost: null });
    if (r.flying || r.falling) r.exploring = null;
    r.flying = r.falling = false;
    r.aircraft = -1;
    r.craft = r.errand = null;
  }

  // ---- Looking ahead -------------------------------------------------------

  // Try a path with a height to hold. The rates say how fast it has to climb
  // or sink to pass over things, or under a roof.
  // Close enough together that a lamp post can't hide between two of them.
  const looks = Array.from({ length: 19 }, (_, j) => .06 + j * .072);
  const path = { x: new Float64Array(looks.length), z: new Float64Array(looks.length) };
  function scan(c, want) {
    let g, up = -Infinity, high = 0, rise = -Infinity, sink = Infinity, low = 0, fits = true, roofed = false;
    for (let j = 0; j < looks.length; j++) {
      // A climb takes a moment to begin.
      const t = Math.max(.06, looks[j] - .08), k = air.column(path.x[j], path.z[j]);
      if (j % 3 === 0) g = air.land(path.x[j], path.z[j]);
      const floor = Math.max(g + lowest + .3, k.base + 1.2);
      const top = k.under === Infinity ? floor : Math.max(floor, k.over + 1.2);
      up = Math.max(up, (top - c.y) / t);
      if (top > g + highest + 3) up = Infinity;
      high = Math.max(high, top - want);
      rise = Math.max(rise, (floor - c.y) / t);
      low = Math.max(low, floor - want);
      if (k.under === Infinity) continue;
      roofed = true;
      const roof = k.under - headroom + .1;
      if (roof < floor) fits = false;
      sink = Math.min(sink, (roof - c.y) / t);
      low = Math.max(low, want - roof);
    }
    const most = climbing[c.kind] * 1.45;
    const over = up <= most ? high : Infinity;
    const below = !roofed ? Infinity : fits && rise <= most && sink >= -most && rise <= sink + .5 ? low : Infinity;
    // Stay with the first choice unless the other one is much better.
    const under = below + (c.over ? 2 : 0) < over + (c.over ? 0 : 2);
    return { open: Math.min(over, below) < Infinity, under, least: under ? rise : up, most: under ? sink : Infinity, cost: Math.min(over, below) };
  }
  // The road ahead, sliding over to another lane on the way.
  function alongRoad(r, c, lane, speed) {
    const slip = 1 / Math.max(1, looks.at(-1) * .75);
    for (let j = 0; j < looks.length; j++) {
      const i = at(Math.round((r.d + speed * looks[j]) / line.gap)), x = lerp(r.x, lane, Math.min(1, looks[j] * slip));
      path.x[j] = line.x[i] - line.fz[i] * x;
      path.z[j] = line.z[i] + line.fx[i] * x;
    }
    // Close by, the aircraft goes where its nose points.
    for (let j = 0; j < 6; j++) {
      const k = (6 - j) / 7, s = speed * looks[j];
      path.x[j] = lerp(path.x[j], c.x + Math.sin(c.yaw) * s, k);
      path.z[j] = lerp(path.z[j], c.z + Math.cos(c.yaw) * s, k);
    }
  }
  function straightOn(c, rate, speed) {
    for (let j = 0; j < looks.length; j++) {
      const t = looks[j], yaw = c.yaw + rate * t / 2;
      path.x[j] = c.x + Math.sin(yaw) * speed * t;
      path.z[j] = c.z + Math.cos(yaw) * speed * t;
    }
  }

  // The height closest to y that is free at this spot.
  function settle(x, z, y, least) {
    const k = air.column(x, z), g = air.land(x, z), lo = Math.max(g + least, k.base + .4);
    let to = Math.max(y, lo);
    if (k.under !== Infinity && to < k.over + .4) {
      const up = Math.max(lo, k.over + .4), roof = k.under - headroom + .4;
      if (to > roof) to = roof >= lo && to - roof < up - to ? roof : up;
    }
    // Nothing lifts an aircraft over a tower. Falling ground is no obstacle.
    return to <= Math.max(y, g + highest + 5) ? to : Infinity;
  }
  const swings = [0, .22, -.22, .45, -.45, .75, -.75, 1.1, -1.1, 1.5, -1.5, 2, -2, 2.6, -2.6, Math.PI];
  // Go there, or round whatever is in the way. A clear spot stays clear, so
  // an aircraft can always turn back the way it came.
  function glide(c, step, rise, least) {
    const y = c.y + rise;
    for (const swing of step ? swings : [0]) {
      const turn = swing * c.slide, s = step * Math.max(.3, Math.cos(turn));
      const x = c.x + Math.sin(c.yaw + turn) * s, z = c.z + Math.cos(c.yaw + turn) * s;
      const to = settle(x, z, y, least), i = line.closest(x, z);
      if (Math.abs(to - y) > .7 || i < 0 || Math.hypot(line.x[i] - x, line.z[i] - z) > limit) continue;
      const moved = Math.hypot(x - c.x, z - c.z);
      Object.assign(c, { x, z, y: to });
      return { moved, turn, lifted: to - y };
    }
    const to = settle(c.x, c.z, c.y + .25, least);
    if (Math.abs(to - c.y) < .7) c.y = to;
    return { moved: 0, turn: Math.PI / 2 * c.slide, lifted: 0 };
  }
  function bump(c, time) {
    if (time - c.touchAt < .7 || time < c.safeUntil) return;
    c.touchAt = time;
    c.hp = Math.max(1, c.hp - 5);
    show("bump", c.x, c.y + 1.8, c.z, { r: c.pilot });
  }

  // ---- Flying --------------------------------------------------------------

  function fly(r, input, time, dt) {
    const c = r.craft, { kind } = c, age = time - c.since, most = turning[kind];
    const { gas, brake, jump, dir } = input;
    // Everybody gets help with the first turn onto the road.
    const helped = r.assisted !== false || age < 1.6 || c.rescue > time;
    const pace = field[r.cc] * share[kind] * (input.pace ?? 1);
    const hovering = kind === GYROCOPTER && !gas;

    // Look down the road for the next bend.
    const i = at(Math.round(r.d / line.gap)), ahead = at(i + Math.round(clamp(c.v * .9, 20, 60) / line.gap));
    const bend = Math.acos(clamp(line.fx[i] * line.fx[ahead] + line.fz[i] * line.fz[ahead], -1, 1)) / clamp(c.v * .9, 20, 60);
    let goal = (gas ? pace : hovering ? 0 : pace * .62) * (1 + .09 * clamp(-c.vy / sinking[kind], 0, 1));
    if (helped && bend > .001) goal = Math.min(goal, Math.max(pace * .5, most * .92 / bend));

    // Look for a way that is clear, starting with the lane the pilot wants.
    const land = air.land(c.x, c.z), soon = c.v * .4;
    const ground = Math.max(land, air.land(c.x + Math.sin(c.yaw) * soon, c.z + Math.cos(c.yaw) * soon));
    if (jump && !brake) c.hold = c.y + 5 - ground;
    else if (brake && !jump) c.hold = c.y - 4 - ground;
    c.hold = clamp(c.hold, lowest + .3, highest);
    const want = ground + c.hold, onRoad = !c.away;
    let look, lane = 0;
    if (helped && onRoad) {
      const wish = age < 1.6 ? Math.sign(r.x) * Math.min(Math.abs(r.x), 7) : dir ? clamp(r.x + dir * 17, -30, 30) : clamp(r.x, -6, 6);
      // A street between houses is better than a hop over the roofs.
      let least = Infinity;
      for (const part of Math.abs(wish) < 3 ? [1, 0] : [1, .7, .4, .15]) {
        alongRoad(r, c, wish * part, Math.max(8, c.v));
        const found = scan(c, want);
        const score = Math.min(found.cost, 500) + .4 * Math.abs(wish) * (1 - part) + .12 * Math.abs(wish * part - c.lane);
        if (score >= least) continue;
        least = score;
        look = found;
        lane = wish * part;
      }
      c.lane = lane;
    } else {
      straightOn(c, -c.turn, Math.max(8, c.v));
      look = scan(c, want);
    }
    if (!look.open) goal *= kind === GYROCOPTER ? .4 : .7;
    c.over = look.open ? !look.under : c.over;
    c.v = c.v < goal ? Math.min(goal, c.v + (kind === BIPLANE ? 34 : 26) * dt) : Math.max(goal, c.v - (hovering ? 34 : 18) * dt);

    // Turn. Right is positive for the stick and for c.turn.
    let turn = dir * most * (kind === BIPLANE ? .8 : .85);
    if (helped) {
      let to;
      if (onRoad) {
        const reach = clamp(c.v * .5, 10, 30), k = at(Math.round((r.d + reach) / line.gap));
        const x = lerp(r.x, lane, Math.min(1, .55 + .02 * Math.abs(r.x)));
        to = Math.atan2(line.x[k] - line.fz[k] * x - c.x, line.z[k] + line.fx[k] * x - c.z);
      } else to = Math.atan2(line.x[i] - c.x, line.z[i] - c.z);
      const guide = clamp(-between(c.yaw, to) * 4.2, -most, most);
      turn = lerp(turn, guide, smoothstep(c.v, 3, 13));
    }
    // A long way out, everybody comes round.
    const nearest = line.closest(c.x, c.z);
    const far = nearest < 0 ? limit : Math.hypot(line.x[nearest] - c.x, line.z[nearest] - c.z);
    if (far > edge) {
      const back = nearest < 0 ? i : nearest;
      const home = -between(c.yaw, Math.atan2(line.x[back] - c.x, line.z[back] - c.z));
      turn = lerp(turn, clamp(home * 3, -most, most), smoothstep(far, edge, edge + 16));
    }
    c.turn = damp(c.turn, turn, 9, dt);
    c.yaw -= c.turn * dt;

    // Climb.
    const lift = climbing[kind], sinks = sinking[kind];
    let rate = jump && !brake ? lift : brake && !jump ? -sinks : clamp((want - c.y) * 2.4, -sinks, lift);
    rate = Math.min(rate, Math.max(-2 * sinks, (ground + highest - c.y) * 2.4));
    if (look.open) rate = clamp(rate, Math.min(look.least, lift * 1.7), Math.max(look.most, -lift * 1.7));
    else rate = c.y > ground + highest + 4 ? 0 : lift;
    c.vy = damp(c.vy, rate, look.least > c.vy ? 14 : 8, dt);
    if (kind === BIPLANE && age < .55) c.vy = 0;
    const least = lowest * smoothstep(age, .4, 1.5);
    const before = c.y, went = glide(c, c.v * dt, c.vy * dt, least);
    if (went.turn || Math.abs(went.lifted) > .3) {
      bump(c, time);
      c.yaw += went.turn * .2;
      if (went.turn) c.v *= .985;
    }
    c.climb = (c.y - before) / dt;
    if (went.lifted) c.vy = went.lifted > 0 ? Math.max(c.vy, 2) : Math.min(c.vy, -1);

    // Held up for long? Take it back to the road, or let the pilot out.
    c.stuck = c.v > 6 && went.moved < c.v * dt * .4 ? c.stuck + dt : Math.max(0, c.stuck - 2 * dt);
    if (c.stuck > .7 && c.rescue < time) {
      c.rescue = time + 1.5;
      c.slide *= -1;
    }
    follow(r, c, went.moved, time);
    r.exploring.x = c.x;
    r.exploring.y = c.y;
    r.exploring.z = c.z;
    r.exploring.yaw = c.yaw;
    r.v = went.moved / dt / paceScale;
    r.travel += went.moved;
    r.turn = c.turn / most;
    r.floorBelow = ground;
    if (c.stuck > 3) leave(r, time, { message: "Back on the road!" });
  }

  // Flying counts along the course and close to it, a bit at a time in the
  // same order as driving. Cutting across the infield earns nothing.
  function follow(r, c, moved, time) {
    const from = r.d / line.gap, i = Math.round(from);
    let best = corridor ** 2, to = null;
    for (const way of [1, -1]) for (let k = way > 0 ? 0 : 1; k <= (way > 0 ? 32 : 7); k++) {
      const j = at(i + way * k), far = (line.x[j] - c.x) ** 2 + (line.z[j] - c.z) ** 2;
      if (far > corridor ** 2) break;
      if (far < best) { best = far; to = i + way * k; }
    }
    c.away = to == null;
    if (to != null) {
      const j = at(to), along = (c.x - line.x[j]) * line.fx[j] + (c.z - line.z[j]) * line.fz[j];
      const d = to * line.gap + clamp(along, -line.gap, line.gap);
      r.d = Math.max(Math.min(0, r.d), r.d + clamp(d - r.d, -1.2 * moved, 1.25 * moved));
    }
    const j = at(Math.round(r.d / line.gap)), dx = c.x - line.x[j], dz = c.z - line.z[j];
    r.x = clamp(dz * line.fx[j] - dx * line.fz[j], -limit, limit);
    // The star in a ramp's hoop belongs to anybody who goes through it.
    while (r.nextStation && r.nextStation.end <= r.d) {
      const s = r.nextStation, hoop = route.frame(s.end).pos;
      if (s.type === RAMP && !c.away && Math.abs(r.x) < 5.5 && Math.abs(c.y + 1.9 - hoop.y - 4.6) < 3.4 &&
          collectStar(r, s, 0, time)) say(r, "Through the hoop!", 990);
      r.nextStation = r.stations[s.index + 1];
    }
    if (r.d >= length && r.lap < raceLaps) nextLap(r, time, length);
  }

  // ---- Paint ---------------------------------------------------------------

  const targets = racers.map(r => ({ r, x: 0, y: 0, z: 0, vx: 0, vz: 0, size: 0, open: false }));
  let seenAt = -1;
  // Everybody's place this tick, once, and only while there is paint about.
  function places(time) {
    if (seenAt === time) return targets;
    seenAt = time;
    for (const t of targets) {
      const { r } = t;
      t.open = r.finished == null && !r.falling && !stopped(r) && !r.crash && !evading(r) && !(r.safeUntil > time) && !(r.shield > time);
      if (!t.open) continue;
      if (r.flying) {
        const c = r.craft, s = c.v;
        Object.assign(t, { x: c.x, y: c.y + 1.9, z: c.z, vx: Math.sin(c.yaw) * s, vz: Math.cos(c.yaw) * s, size: 3 });
        t.open = time >= c.dodgeUntil && time >= c.safeUntil;
        continue;
      }
      const { pos, f, side } = drivingFrame(route, r);
      const s = r.onFoot ? r.foot?.along ?? 0 : way(r) * r.v * paceScale * (r.run ?? 1), w = r.onFoot ? r.foot?.across ?? 0 : (r.lateral || 0) * paceScale;
      Object.assign(t, { x: pos.x, y: pos.y + r.height + (r.onFoot ? 1.4 : .9), z: pos.z,
        vx: f.x * s + side.x * w, vz: f.z * s + side.z * w, size: r.onFoot ? 1.5 : 2.1 });
    }
    return targets;
  }
  const muzzle = { x: 0, y: 0, z: 0 };
  function muzzleOf(c, n) {
    const [u, v, w] = guns[c.kind].muzzles[n % guns[c.kind].muzzles.length], s = Math.sin(c.yaw), k = Math.cos(c.yaw);
    muzzle.x = c.x + k * u + s * w;
    muzzle.y = c.y + v;
    muzzle.z = c.z - s * u + k * w;
    return muzzle;
  }
  // Point the gun. The nose does most of it, and the last few degrees help
  // with whoever is in front, on the road below or in the air.
  function aimGun(r, c, time, reach = guns[c.kind].reach) {
    const gun = guns[c.kind], m = muzzleOf(c, c.barrel);
    const yaw = c.yaw - (c.kind === GYROCOPTER ? r.aim : 0);
    const cone = gun.cone * (c.kind === GYROCOPTER && !r.aim ? 1.7 : 1);
    let best = null, least = Infinity, bestYaw = yaw, bestPitch = 0;
    for (const t of places(time)) {
      if (!t.open || t.r === r) continue;
      let dx = t.x - m.x, dz = t.z - m.z, far = Math.hypot(dx, dz);
      if (far > reach || far < 4) continue;
      // Aim at the place where it will be, which moves on while paint flies.
      for (let j = 0; j < 6; j++) {
        const wait = Math.hypot(far, t.y - m.y) / gun.speed;
        dx = t.x + t.vx * wait - m.x;
        dz = t.z + t.vz * wait - m.z;
        far = Math.hypot(dx, dz);
      }
      if (far > reach * 1.1) continue;
      const to = Math.atan2(dx, dz), off = Math.abs(between(yaw, to)), pitch = Math.atan2(t.y - m.y, far);
      if (off > cone || pitch < -1.15 || pitch > .6) continue;
      const score = off * 60 + far * .15;
      if (score < least) { least = score; best = t; bestYaw = to; bestPitch = pitch; }
    }
    if (!best) {
      const drop = m.y - air.land(c.x + Math.sin(yaw) * 45, c.z + Math.cos(yaw) * 45) - .5;
      bestPitch = -clamp(Math.atan2(drop, c.kind === BIPLANE ? 70 : 50), .03, .6);
    }
    c.mark = best && { far: Math.hypot(best.x - m.x, best.y - m.y, best.z - m.z) };
    c.gunYaw = between(c.yaw, bestYaw);
    c.gunPitch = bestPitch;
    return best;
  }
  function shoot(r, c, time, wild = 0) {
    if (time + 1e-9 < c.nextShot) return;
    const gun = guns[c.kind];
    c.nextShot = time + gun.ticks / 60;
    aimGun(r, c, time);
    const yaw = c.yaw + c.gunYaw + (random() - .5) * 2 * wild, pitch = c.gunPitch + (random() - .5) * wild;
    const { x, y, z } = muzzleOf(c, c.barrel++), flat = Math.cos(pitch) * gun.speed;
    let shot = rounds.find(s => !s.live);
    if (!shot) rounds.push(shot = {});
    Object.assign(shot, { live: true, owner: r, kind: c.kind, x, y, z, vx: Math.sin(yaw) * flat, vy: Math.sin(pitch) * gun.speed,
      vz: Math.cos(yaw) * flat, until: time + gun.reach / gun.speed * 1.15, size: gun.radius });
    c.shotAt = time;
    show("shot", x, y, z, { r, kind: c.kind });
  }
  function bomb(r, c, time) {
    if (time + 1e-9 < c.nextDrop) return;
    c.nextDrop = time + balloonTime;
    drops.push({ owner: r, x: c.x, y: c.y + .3, z: c.z, vx: Math.sin(c.yaw) * c.v * .12, vz: Math.cos(c.yaw) * c.v * .12, vy: Math.min(0, c.climb) - 5, start: time });
    show("drop", c.x, c.y, c.z, { r });
  }

  // Paint from anywhere. Part of the marker's kart damage comes off the aircraft.
  function hit(c, by, marker, spot, time) {
    if (!c.pilot || time < c.dodgeUntil || time < c.safeUntil) return false;
    const r = c.pilot;
    c.hp = Math.max(0, c.hp - marker.kart * armour);
    c.hitAt = time;
    c.painter = by ?? null;
    if (by && spot) {
      const dose = coatDose(marker.driver + marker.kart);
      stain(r, by, spot, dose * .5);
      show("hit", spot.x, spot.y, spot.z, { r, craft: c.index, paint: by.id, dose });
    }
    if (c.hp > 0) return true;
    say(r, "Splashdown!", 300);
    leave(r, time, { how: "shot", message: "Back in play!" });
    return true;
  }
  // Paint from a computer pilot is a tease. It never takes somebody's last
  // points, so nobody has to run after their kart because of it.
  function gentle(marker, r) {
    const most = Math.max(0, r.driverHP - 25) / (r.onFoot ? footShare : 1);
    return { ...marker, driver: Math.min(marker.driver, most), kart: Math.min(marker.kart, r.onFoot ? most : Math.max(0, r.kart.hp - 25)) };
  }
  function closest(s, t, dt) {
    const x = s.x - t.x, y = s.y - t.y, z = s.z - t.z, dx = s.vx * dt, dy = s.vy * dt, dz = s.vz * dt;
    const u = clamp(-(x * dx + y * dy + z * dz) / (dx * dx + dy * dy + dz * dz || 1), 0, 1);
    return Math.hypot(x + dx * u, y + dy * u, z + dz * u);
  }
  const heading = new Vector3();
  function fire(time, dt) {
    for (const s of rounds) {
      if (!s.live) continue;
      let done = time > s.until;
      for (const t of places(time)) {
        if (!t.open || t.r === s.owner || closest(s, t, dt) > t.size + s.size) continue;
        const spot = { x: t.x - s.vx * .012, y: t.y, z: t.z - s.vz * .012 }, marker = s.owner.cpu ? gentle(guns[s.kind].marker, t.r) : guns[s.kind].marker;
        const wet = t.r.flying ? hit(t.r.craft, s.owner, marker, spot, time) : splash(t.r, marker, time, s.owner, spot,
          shove(route, t.r, heading.set(s.vx, 0, s.vz).divideScalar(guns[s.kind].speed), s.owner));
        if (!wet) continue;
        s.owner.tags++;
        say(s.owner, "Splash!", 830);
        done = true;
        show("splat", t.x, t.y, t.z, { r: s.owner, size: s.kind === BIPLANE ? 1 : 1.9, on: t.r });
        break;
      }
      if (done) { s.live = false; continue; }
      s.x += s.vx * dt;
      s.y += s.vy * dt;
      s.z += s.vz * dt;
      const g = air.land(s.x, s.z);
      if (s.y > g + .15 && !air.solidAt(s.x, s.y, s.z)) continue;
      s.live = false;
      show("splat", s.x, Math.max(g + .1, s.y), s.z, { r: s.owner, size: s.kind === BIPLANE ? 1 : 1.9 });
    }
    for (let j = drops.length - 1; j >= 0; j--) {
      const o = drops[j];
      o.vy -= 26 * dt;
      o.x += o.vx * dt;
      o.y += o.vy * dt;
      o.z += o.vz * dt;
      const g = air.land(o.x, o.z), roof = air.exact(o.x, o.z);
      const deck = roof.over > g + 3 && roof.under < Infinity && o.y - o.vy * dt >= roof.over - .3 ? roof.over : g;
      if (o.y > deck + .4 && o.y > roof.base) continue;
      drops.splice(j, 1);
      splat(o, Math.max(deck, roof.base > deck ? roof.base : deck), time);
    }
  }
  // A balloon lands with a big splash. It throws karts through the air the
  // same way as one from another kart, and paints people out for a walk.
  function splat(o, y, time) {
    show("burst", o.x, y, o.z, { r: o.owner });
    const i = line.closest(o.x, o.z);
    if (i < 0) return;
    const dx = o.x - line.x[i], dz = o.z - line.z[i], x = dz * line.fx[i] - dx * line.fz[i];
    if (Math.abs(x) < 14 && Math.abs(y - line.y[i]) < 3)
      loot?.splat(o.owner, i * line.gap + dx * line.fx[i] + dz * line.fz[i], x, o, time);
    for (const t of places(time)) if (t.open && afoot(t.r) && t.r !== o.owner && Math.hypot(t.x - o.x, t.z - o.z) < 7)
      splash(t.r, o.owner.cpu ? gentle(guns[1].marker, t.r) : guns[1].marker, time, o.owner, { x: o.x, y: y + 1, z: o.z });
  }

  // ---- Computer pilots -----------------------------------------------------

  const place = r => 1 + racers.filter(other => ranking(other, r) < 0).length;
  // Now and then somebody from the middle of the pack stops for a flight.
  function recruit(time) {
    if (time < 25 || time - lastErrand < 18 || crafts.some(c => c.pilot?.cpu) || racers.some(r => r.errand)) return;
    for (const c of crafts) {
      if (c.state !== "parked") continue;
      for (const r of racers) {
        const gap = c.spot.d - r.d;
        if (!r.cpu || gap > 78 || gap < 60 || r.lap < 2 || r.onFoot || r.exploring || r.cut || r.air || r.ramp || r.rail ||
            r.finished != null || stopped(r) || r.crash || r.manual || r.asked === r.lap * 2 + c.index) continue;
        r.asked = r.lap * 2 + c.index;
        const p = place(r);
        if (p < racers.length * .4 || p > racers.length - 1 || (raceLaps - r.lap + 1) * length - r.d < 1100 || random() > .4) continue;
        // A person who is walking up to it goes first.
        if (racers.some(o => !o.cpu && o.onFoot && Math.abs(o.d - c.spot.d) < 40)) continue;
        r.errand = { craft: c };
        lastErrand = time;
        return;
      }
    }
  }
  // Brake beside the aircraft, hop out and run over to it.
  function errand(r, time, dt) {
    const { craft: c } = r.errand;
    // Whoever is thrown on the way has other things to do first.
    if (c.state !== "parked" || stopped(r) || r.crash || r.returning || r.cut || time - lastErrand > 14) {
      r.errand = null;
      return;
    }
    if (!r.onFoot) {
      const left = c.spot.d - 2 - r.d;
      r.v = Math.min(r.v, Math.sqrt(Math.max(0, 2 * 24 * left)) + 1.5);
      r.braking = true;
      r.slide = r.level = r.charge = r.boost = 0;
      r.d += r.v * dt * paceScale;
      r.x = damp(r.x, Math.sign(c.spot.x) * 6.3, 2.2, dt);
      r.travel += r.v * dt * paceScale;
      r.heading = r.lateral = r.height = r.air = 0;
      if (left > .8 && r.v > 2) return;
      hopOut(r);
      r.recallAt = time + 8;
      return;
    }
    const dx = c.spot.x - r.x, dd = c.spot.d - r.d, gap = Math.hypot(dx, dd);
    // The walk ends thirteen metres out, and a wing can be past that.
    if (gap < 3.2 || gap < 6.2 && Math.abs(r.x) > 12.9) return climbIn(r, c, time);
    walk(r, route, dt, dx / gap, dd / gap);
  }
  // Chase whoever is ahead on the road. Aim gets better with the engine size.
  function robot(r, c, time) {
    if (c.leaveAt === Infinity) c.leaveAt = time + (time - c.since > 4 ? 10 : 19 + random() * 6);
    let prey = null, least = Infinity;
    for (const o of racers) {
      if (o === r || o.finished != null || o.exploring || o.onFoot) continue;
      const gap = euclideanModulo(o.d - r.d + length / 2, length) - length / 2;
      if (gap > -6 && gap < 150 && gap < least) { least = gap; prey = o; }
    }
    const lane = prey ? clamp(prey.x, -6, 6) : 0, off = lane - r.x;
    const age = time - c.since, burst = (age * .8 + r.id * .37) % 1 < .55;
    const target = prey && burst && age > 1.6 && least > 8 && least < 90;
    if (prey && Math.abs(least - r.v * .08) < 4 && Math.abs(off) < 4 && age > 3) bomb(r, c, time);
    r.aim = 0;
    return { gas: true, brake: false, jump: false, dir: Math.abs(off) > 2.5 ? Math.sign(off) * .5 : 0, fire: target, drop: false, press: 0, wild: spread[r.cc] ?? .06,
      pace: 1.04, leave: time > c.leaveAt || !prey && age > 9 };
  }

  // ---- The race ------------------------------------------------------------

  // Whether this racer's turn is handled here instead of on the road.
  const holds = r => r.flying || r.falling || !!r.errand;
  // One tick for one racer. Press holds the jump button's edge: 1, 2 or 4 for
  // straight, left and right, and 16 for the trick modifier.
  function move(r, input, cpu, time, dt) {
    if (r.falling) return fall(r, cpu ? 0 : input.dir, time, dt);
    if (r.errand) {
      if (cpu && !r.flying) return errand(r, time, dt);
      r.errand = null;
      return;
    }
    const c = r.craft;
    c.fuel = Math.max(0, c.fuel - dt);
    if (cpu) input = robot(r, c, time);
    const { press } = input, busy = time < Math.max(c.rollAt + rollTime, c.loopAt + loopTime) + .35;
    if (press && !busy && time - c.since > 1) {
      if (press & 16 && c.kind === BIPLANE) {
        const k = air.column(c.x, c.z);
        if (k.under === Infinity && c.y < air.land(c.x, c.z) + highest) {
          c.loopAt = time;
          c.dodgeUntil = time + dodgeTime;
          show("loop", c.x, c.y, c.z, { r });
        }
      } else if (press & 6) {
        c.rollAt = time;
        c.rollSide = press & 2 ? -1 : 1;
        c.dodgeUntil = time + dodgeTime;
        show("roll", c.x, c.y, c.z, { r });
      }
    }
    fly(r, input, time, dt);
    if (!r.flying) return;
    if (input.fire) shoot(r, c, time, input.wild);
    else if (!cpu) aimGun(r, c, time);
    if (input.drop) bomb(r, c, time);
    if (c.fuel < 3 && !c.warned) {
      c.warned = true;
      show("cough", c.x, c.y, c.z, { r });
    }
    if (r.lap >= raceLaps && r.d > length - setDown)
      leave(r, time, { finish: true, message: "Back in your kart for the finish!" });
    else if (!c.fuel) leave(r, time, { message: "Out of fuel!", how: "fuel" });
    else if (input.leave) leave(r, time);
  }
  // Once per tick, after everybody has moved.
  function step(time, dt) {
    if (rounds.some(s => s.live) || drops.length) fire(time, dt);
    recruit(time);
    for (const c of crafts) {
      if (c.state === "gone" && time >= c.readyAt) {
        park(c);
        show("back", c.x, c.y, c.z, { craft: c.index });
      }
      const p = c.pilot;
      if (!p || p.flying === false) continue;
      // Somebody driving below gets a word of warning, now and then.
      for (const r of racers) {
        if (r === p || r.cpu || r.exploring || r.onFoot || r.finished != null || r.warnedAt > time - 12) continue;
        const gap = euclideanModulo(p.d - r.d + length / 2, length) - length / 2;
        if (gap > 4 || gap < -30 || Math.abs(p.x - r.x) > 14) continue;
        r.warnedAt = time;
        r.overheadUntil = time + 1.6;
        r.overhead = aircraftNames[c.kind] + " above!";
      }
    }
  }
  return { crafts, rounds, drops, events, air, line, near, use, recall, holds, move, step, hit, release, aimGun, climbIn, leave, raceDistance };
}
