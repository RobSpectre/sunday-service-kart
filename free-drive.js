import { MathUtils, Vector3 } from "three";
import { terrainTiles } from "./terrain.js";
import { drive, followRoad, paceScale } from "./dynamics.js";
import { flight, speedLimit } from "./driving.js";
import { crossFlag } from "./race-finish.js";

const shoulder = 8.2;

// Outside the shoulder, keep the last earned station on the driver. Move
// in world coordinates instead of extruding the road through a hairpin.
export function leaveRoad(route, r) {
  if (r.assisted !== false || r.rail || r.ramp || Math.abs(r.x) <= (r.cut ? 4 : shoulder)) return false;
  const { pos, yaw } = route.frame(r.d, r.x, r.cut);
  r.exploring = { x: pos.x, z: pos.z, yaw: yaw - r.heading };
  r.turn = r.lateral = r.heading = r.sideForce = r.edgeSide = r.slide = r.level = r.charge = 0;
  r.yaw = 0;
  return true;
}

export function drivingFrame(route, r, shown = r) {
  if (!r.exploring) return route.frame(shown.d, shown.x, r.cut);
  const { x, z, yaw } = shown.exploring ?? r.exploring;
  const f = new Vector3(Math.sin(yaw), 0, Math.cos(yaw));
  const ground = { f, side: new Vector3(-f.z, 0, f.x), yaw, grade: 0, cross: 0 };
  ground.pos = new Vector3(x, route.height(x, z, ground), z);
  return ground;
}

export function returnToRoad(r) {
  r.exploring = r.previousPose = null;
  r.x = 0;
}

const bounds = new WeakMap();
function onMap(route, x, z) {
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
        const { x, z } = cut ? cut.path.getPointAt(i / steps) : route.point(d);
        points.push({ x, z, d });
      }
      return { cut, points };
    }));
  }
  return centrelines.get(route);
}

function rejoin(route, r) {
  const p = r.exploring;
  let best;
  for (const { cut, points } of paths(route)) {
    let closest = 8 ** 2, station;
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
    const heading = MathUtils.euclideanModulo(road.yaw - p.yaw + Math.PI, 2 * Math.PI) - Math.PI;
    if (Math.abs(lane) > (cut ? 3.35 : 6.65) || Math.abs(heading) > .95) continue;
    if (!best || Math.abs(lane) < Math.abs(best.x)) best = { d, x: lane, cut, heading };
  }
  if (!best) return;
  // Only the starting grid straddles zero. After launch, even a long
  // shortcut keeps the absolute station on the finish approach.
  if (r.d <= 0 && best.d >= route.length - 2 * shoulder) best.d -= route.length;
  Object.assign(r, best);
  r.lateral = r.v * Math.sin(r.heading);
  r.exploring = r.previousPose = null;
}

export function explore(route, r, time, dt, input, brake, stats, deadline, gas = false) {
  const [top, accel, steer, brakes, grass] = stats;
  const p = r.exploring;
  followRoad(r, drivingFrame(route, r));
  drive(r, time, dt, gas, brake, speedLimit(r, time, top, grass), accel, brakes);
  r.turn = MathUtils.damp(r.turn, input, 14, dt);
  p.yaw -= dt * r.turn * steer * .125 * (p.blocked ? 1 : Math.min(1, r.v / 5)) * (brake ? 1.2 : 1);
  const step = r.v * dt * paceScale * r.run;
  const old = r.d, oldX = p.x, oldZ = p.z;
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
  if (!r.exploring && !r.cut && old > 0 && r.d <= step * 1.5) {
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
