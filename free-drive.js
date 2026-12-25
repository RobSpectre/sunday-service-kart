import { MathUtils, Vector3 } from "three";
import { terrainTiles } from "./terrain.js";
import { drive, followRoad, paceScale } from "./dynamics.js";
import { flight, speedLimit } from "./driving.js";

// Outside the shoulder, keep the last earned station on the driver. Move
// in world coordinates instead of extruding the road through a hairpin.
export function leaveRoad(route, r) {
  if (r.assisted !== false || r.rail || r.ramp || Math.abs(r.x) <= (r.cut ? 4 : 8.2)) return false;
  const { pos, yaw } = route.frame(r.d, r.x, r.cut);
  r.exploring = { x: pos.x, z: pos.z, yaw: yaw - r.heading, meters: 0 };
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
  if (r.missedGate) {
    r.d = r.missedGate.d;
    r.cut = r.missedGate.cut;
  }
  r.exploring = r.missedGate = r.previousPose = null;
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

// A nearby return can cut a corner. Looking only around the exit keeps a
// parallel street, distant bend or the middle of a shortcut from granting
// a jump in progress. A long excursion never expands this window further.
function rejoin(route, r) {
  const p = r.exploring;
  const ratio = r.cut?.ratio ?? 1;
  const reach = Math.min(48, 5 + p.meters * 1.25) * ratio;
  const start = Math.max(r.cut?.start ?? -18, r.d - reach);
  const end = Math.min(r.cut?.end ?? route.length, r.d + reach);
  let best = Infinity, station;
  for (let d = start; d <= end; d += 2 * ratio) {
    const pos = r.cut ? r.cut.path.getPointAt((d - r.cut.start) / r.cut.span) : route.point(d);
    const distance = (pos.x - p.x) ** 2 + (pos.z - p.z) ** 2;
    if (distance < best) { best = distance; station = d; }
  }
  if (best > 64) return;
  const near = route.frame(station, 0, r.cut);
  const along = (p.x - near.pos.x) * near.f.x + (p.z - near.pos.z) * near.f.z;
  const d = station + along * ratio;
  if (d < start || d >= end) return;
  const road = route.frame(d, 0, r.cut);
  const lane = (p.x - road.pos.x) * road.side.x + (p.z - road.pos.z) * road.side.z;
  const heading = MathUtils.euclideanModulo(road.yaw - p.yaw + Math.PI, 2 * Math.PI) - Math.PI;
  if (Math.abs(lane) > (r.cut ? 3.35 : 6.65) || Math.abs(heading) > .95) return;
  r.d = d;
  r.x = lane;
  r.heading = heading;
  r.lateral = r.v * Math.sin(heading);
  r.exploring = null;
}

export function explore(route, r, time, dt, input, brake, stats) {
  const [top, accel, steer, brakes, grass] = stats;
  const p = r.exploring;
  followRoad(r, drivingFrame(route, r));
  drive(r, time, dt, !brake, brake, speedLimit(r, time, top, grass), accel, brakes);
  r.turn = MathUtils.damp(r.turn, input, 14, dt);
  p.yaw -= dt * r.turn * steer * .125 * (p.blocked ? 1 : Math.min(1, r.v / 5)) * (brake ? 1.2 : 1);
  const step = r.v * dt * paceScale * r.run;
  const x = p.x + Math.sin(p.yaw) * step, z = p.z + Math.cos(p.yaw) * step;
  p.blocked = !onMap(route, x, z);
  if (!p.blocked) {
    p.x = x;
    p.z = z;
    p.meters += step;
    r.travel += step;
    rejoin(route, r);
  } else r.v = 0;
  if (r.air) {
    followRoad(r, drivingFrame(route, r));
    flight(r, time, false);
  }
}
