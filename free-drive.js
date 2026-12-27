import { MathUtils, Vector3 } from "three";
import { terrainTiles } from "./terrain.js";
import { drive, followRoad, paceScale, way } from "./dynamics.js";
import { flight, speedLimit } from "./driving.js";
import { crossFlag } from "./race-finish.js";
import { gridDepth } from "./starting-grid.js";

const shoulder = 8.2;

// Outside the shoulder, keep the last earned station on the driver. Move
// in world coordinates instead of extruding the road through a hairpin.
export function leaveRoad(route, r) {
  if (r.assisted !== false || r.rail || r.ramp || Math.abs(r.x) <= (r.cut ? 4 : shoulder)) return false;
  // Parapets line both sides of an overpass.
  if (!r.cut && route.onDeck?.(r.d)) {
    r.x = MathUtils.clamp(r.x, -shoulder, shoulder);
    return false;
  }
  const { pos, yaw } = route.frame(r.d, r.x, r.cut);
  r.exploring = { x: pos.x, z: pos.z, yaw: yaw - r.heading, owed: r.d < 0 ? 1 : 0 };
  r.turn = r.lateral = r.heading = r.sideForce = r.edgeSide = r.slide = r.level = r.charge = 0;
  r.yaw = 0;
  return true;
}

// Steering help keeps a kart pointing along the road, but at a crawl the
// wheel is all the driver's. Keep it held and the kart comes right round.
// A normal start or backing out of trouble is never that slow for that
// long. As in the desktop game, the help then follows the new way.
const crawl = 9, halfTurn = 2.75;
const turnBetween = (a, b) => MathUtils.euclideanModulo(b - a + Math.PI, 2 * Math.PI) - Math.PI;
export function turnRound(route, r, input, time, dt) {
  const slow = input && r.assisted !== false && !r.reverse && !r.cut && !r.rail && !r.ramp && !r.air &&
    r.v > .5 && r.v < crawl && !r.exploring?.turning;
  r.wheelHeld = slow && r.wheelSide === Math.sign(input) ? (r.wheelHeld || 0) + dt : 0;
  r.wheelSide = Math.sign(input);
  if (r.wheelHeld < .8) return;
  r.wheelHeld = 0;
  if (!r.exploring) {
    const { pos, yaw } = route.frame(r.d, r.x);
    r.exploring = { x: pos.x, z: pos.z, yaw: yaw - r.heading, paved: true, owed: r.d < 0 ? 1 : 0 };
    r.lateral = r.heading = r.sideForce = r.edgeSide = r.slide = r.level = r.charge = r.yaw = 0;
  }
  Object.assign(r.exploring, { turning: r.wheelSide, turned: 0 });
}

// Hold the lane of the way it is going, whichever that is. A held wheel
// still changes lanes, and has the last word at a crawl.
function guide(route, r, input, lock) {
  const { lane, slant, at, cut } = r.exploring;
  const back = Math.cos(slant) < 0 ? -1 : 1;
  const x = back * lane, angle = Math.atan2(back * Math.sin(slant), back * Math.cos(slant));
  const goal = input
    ? .38 * input * MathUtils.clamp((5 - Math.sign(input) * x) / 3, -1, 1)
    : MathUtils.clamp((MathUtils.clamp(x, -4.6, 4.6) - x) * .16, -.4, .4);
  const next = turnBetween(route.frame(at, 0, cut).yaw, route.frame(at + 6 * back * (cut?.ratio ?? 1), 0, cut).yaw);
  const help = MathUtils.clamp((goal - angle) * 5 - next / 6 * r.v * paceScale / lock, -2, 2);
  return input ? MathUtils.lerp(input, help, MathUtils.smoothstep(r.v, crawl, 20)) : help;
}

export function drivingFrame(route, r, shown = r) {
  if (!r.exploring) return route.frame(shown.d, shown.x, r.cut);
  const { x, y, z, yaw } = shown.exploring ?? r.exploring;
  const f = new Vector3(Math.sin(yaw), 0, Math.cos(yaw));
  const ground = { f, side: new Vector3(-f.z, 0, f.x), yaw, grade: 0, cross: 0 };
  // Pilots bring their own height.
  ground.pos = new Vector3(x, y ?? route.height(x, z, ground), z);
  return ground;
}

export function returnToRoad(r) {
  r.exploring = r.previousPose = null;
  r.reverse = r.backing = false;
  r.x = 0;
}

const bounds = new WeakMap();
export function onMap(route, x, z) {
  if (!bounds.has(route)) {
    const tiles = new Set();
    terrainTiles(route, (a, b) => tiles.add(a + "/" + b));
    bounds.set(route, tiles);
  }
  return bounds.get(route).has(Math.floor(x / 128) + "/" + Math.floor(z / 128));
}

// Sample each centreline once in physical metres, keeping the corresponding
// lap distance. A driver can leave one branch and join a different one.
const centrelines = new WeakMap();
function paths(route) {
  if (!centrelines.has(route)) {
    centrelines.set(route, [null, ...route.cuts].map(cut => {
      const span = cut?.span ?? route.length;
      const steps = Math.ceil(span / (2 * (cut?.ratio ?? 1)));
      const points = [];
      for (let i = 0; i <= steps; i++) {
        const d = (cut?.start ?? 0) + span * i / steps;
        // Off-road karts are on the ground, never level with a bridge.
        if (!cut && route.onDeck?.(d)) continue;
        const { x, z } = cut ? cut.path.getPointAt(i / steps) : route.point(d);
        points.push({ x, z, d });
      }
      return { cut, points };
    }));
  }
  return centrelines.get(route);
}

// Pavement is pavement whichever way the kart is pointing. Only a kart
// roughly in line with the road goes back to driving along it.
function rejoin(route, r) {
  const p = r.exploring;
  const from = p.lane == null ? null : p.at;
  p.paved = false;
  p.lane = null;
  let best;
  for (const { cut, points } of paths(route)) {
    let closest = (p.turning ? 10 : 8) ** 2, station;
    for (const point of points) {
      const distance = (point.x - p.x) ** 2 + (point.z - p.z) ** 2;
      if (distance < closest) { closest = distance; station = point.d; }
    }
    if (station == null) continue;
    const near = route.frame(station, 0, cut);
    const along = (p.x - near.pos.x) * near.f.x + (p.z - near.pos.z) * near.f.z;
    let d = station + along * (cut?.ratio ?? 1);
    if (cut && (d < cut.start || d >= cut.end)) continue;
    if (!cut) d = route.wrap(d);
    const road = route.frame(d, 0, cut);
    const lane = (p.x - road.pos.x) * road.side.x + (p.z - road.pos.z) * road.side.z;
    const heading = turnBetween(p.yaw, road.yaw);
    if (!cut || p.lane == null) Object.assign(p, { lane, slant: heading, at: d, cut });
    if (p.turning && !cut) {
      // Coming round from the edge, slide back in instead of off the road.
      const over = (lane - MathUtils.clamp(lane, -6.2, 6.2)) * .2;
      p.x -= over * road.side.x;
      p.z -= over * road.side.z;
    }
    if (Math.abs(lane) > (cut ? 3.35 : 6.65)) continue;
    p.paved = true;
    if (p.turning || Math.abs(heading) > .95) continue;
    if (!best || Math.abs(lane) < Math.abs(best.x)) best = { d, x: lane, cut, heading };
  }
  // Driving back over the line owes a lap until it is crossed again.
  if (from != null && p.lane != null && Math.abs(p.at - from) > route.length / 2)
    p.owed = MathUtils.clamp((p.owed || 0) + Math.sign(p.at - from), 0, 1);
  if (!best) return;
  // Only the grid straddles zero, and a kart which has backed over the
  // line. After launch, even a long shortcut keeps the absolute station
  // on the finish approach.
  if (p.owed && best.d > route.length / 2) best.d -= route.length;
  else if (r.d <= 0 && best.d - route.length >= Math.min(-gridDepth, r.d - 2 * shoulder)) best.d -= route.length;
  Object.assign(r, best);
  r.lateral = way(r) * r.v * Math.sin(r.heading);
  r.exploring = r.previousPose = null;
}

export function explore(route, r, time, dt, input, brake, stats, deadline, gas = false) {
  const [top, accel, steer, brakes, grass] = stats;
  const p = r.exploring;
  followRoad(r, drivingFrame(route, r));
  const limit = speedLimit(r, time, top, grass);
  drive(r, time, dt, gas, brake, p.turning ? Math.min(limit, crawl) : limit, accel, brakes);
  if (p.turning && Math.sign(input) !== p.turning) p.turning = 0;
  const lock = steer * .125, helped = r.assisted !== false && !p.turning && !r.reverse && p.lane != null;
  r.turn = MathUtils.damp(r.turn, helped ? guide(route, r, input, lock) : input, 14, dt);
  const turn = dt * r.turn * lock * (p.blocked ? 1 : Math.min(1, r.v / 5)) * (r.braking ? 1.2 : 1) * (p.turning ? 1.35 : 1);
  p.yaw -= turn;
  if (p.turning && (p.turned += Math.abs(turn)) > halfTurn) p.turning = 0;
  const step = way(r) * r.v * dt * paceScale * r.run;
  const old = r.d, oldX = p.x, oldZ = p.z, owed = p.owed;
  const x = oldX + Math.sin(p.yaw) * step, z = oldZ + Math.cos(p.yaw) * step;
  p.blocked = !onMap(route, x, z);
  if (!p.blocked) {
    p.x = x;
    p.z = z;
    r.travel += step;
    rejoin(route, r);
  } else r.v = 0;
  if (r.air) {
    followRoad(r, drivingFrame(route, r));
    flight(r, time, false);
  }
  // A rejoin can straddle the flag. Only the actual world-space step
  // counts, never the jump from the last road station to the new one.
  if (!r.exploring && !r.cut && !owed && old > 0 && r.d <= Math.abs(step) * 1.5) {
    const { pos, f, side } = route.frame(0);
    const before = (oldX - pos.x) * f.x + (oldZ - pos.z) * f.z;
    if (before < 0 && (x - pos.x) * f.x + (z - pos.z) * f.z >= 0) {
      const lane = (oldX - pos.x) * side.x + (oldZ - pos.z) * side.z;
      r.d += route.length;
      return crossFlag(r, route.length + before, lane, route.length, time, dt, deadline);
    }
  }
  return false;
}
