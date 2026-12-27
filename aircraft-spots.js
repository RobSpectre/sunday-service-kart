// Where the aircraft wait. Each course has two of one kind, so nobody has to
// learn two sets of controls in one race. Change the table to change a course.
import * as T from "three";
import { pickupRows } from "./roadside-pickups.js";
import { airspace } from "./airspace.js";

export const BIPLANE = 0, GYROCOPTER = 1;
export const aircraftNames = ["Biplane", "Gyrocopter"];
// Wide open courses have the biplane. City canyons and tight circuits have
// the gyrocopter, which can hover. The mall has a roof, so it has neither.
export const fleet = {
  0: BIPLANE, 1: BIPLANE, 2: GYROCOPTER, 3: GYROCOPTER, 4: BIPLANE, 5: BIPLANE,
  6: GYROCOPTER, 8: BIPLANE, 9: GYROCOPTER, 10: GYROCOPTER, 11: GYROCOPTER,
  20: BIPLANE, 21: GYROCOPTER, 22: GYROCOPTER, 23: BIPLANE, 24: GYROCOPTER, 25: GYROCOPTER, 26: BIPLANE,
};
const marks = [.2, .65];
// Half the width and length to keep clear for the wings and the strip.
const plots = [[5, 11], [5, 5]];

const highest = (s = 0) => Math.max(1.3, (s - 6) * .22);
// Wings need room all round on the way up. The strip itself may touch a wall.
const blockedAt = ({ x, y, z, s }, air) => {
  const c = s == null ? air.exact(x, z) : air.column(x, z);
  return c.base > y + highest(s) || c.under < y + 14;
};

// Look along the lap for level, open ground beside the road. The search only
// reads the course, so every computer in an online race finds the same spots.
export function placeAircraft(world, route, id, stations = [], pals = []) {
  const kind = fleet[id];
  if (kind == null) return null;
  const air = airspace(world, route), { length, frame, cuts } = route;
  const [half, long] = plots[kind], { blasters, boxes } = pickupRows({ ...route, stations });
  // A shortcut can run right through what looks like open ground.
  const paths = cuts.flatMap(({ path }) => path?.getPoints(60) ?? []);
  const stands = [...blasters, ...boxes], busy = [...stations, ...pals];
  // Frames cost far more than the arithmetic beside them, and every place
  // across the road shares the same few.
  const kept = new Map();
  function beside(d, x) {
    if (!kept.has(d)) kept.set(d, frame(d));
    const { pos, side } = kept.get(d);
    return { x: pos.x + side.x * x, y: pos.y, z: pos.z + side.z * x };
  }
  function suits(d) {
    kept.clear();
    return d >= 160 && d <= length * .8 && !route.onDeck?.(d) && !busy.some(s => Math.abs(s.d - d) < 20) &&
      Math.abs(frame(d).f.dot(frame(d + 34).side)) <= .4;
  }
  function look(d, side, x) {
    beside(d, 0);
    const middle = kept.get(d), at = { ...middle, pos: new T.Vector3().copy(beside(d, side * x)) };
    const bend = Math.abs(at.f.dot((middle.ahead ??= frame(d + 34)).side));
    const covers = (p, room) => {
      const dx = p.x - at.pos.x, dz = p.z - at.pos.z;
      return Math.abs(dx * at.side.x + dz * at.side.z) < half + room && Math.abs(dx * at.f.x + dz * at.f.z) < long + room;
    };
    if (stands.some(s => covers(s.pos, 1.5)) || paths.some(p => covers(p, 6))) return null;
    const y = air.land(at.pos.x, at.pos.z), points = [];
    if (Math.abs(y - middle.pos.y) > 2.2) return null;
    for (let u = -half; u <= half; u += 2) for (let v = -long; v <= long; v += 2) {
      const px = at.pos.x + at.side.x * u + at.f.x * v, pz = at.pos.z + at.side.z * u + at.f.z * v, h = air.land(px, pz);
      if (Math.abs(h - y) > .14 * Math.hypot(u, v) + .25 || Math.abs(h - route.height(px, pz)) > .01) return null;
      points.push({ x: px, y, z: pz });
    }
    for (let v = -4; v <= 4; v += 4) points.push({ x: at.pos.x + at.f.x * v, y, z: at.pos.z + at.f.z * v, s: 0 });
    // Nothing between the road and the wing, and a clear way up.
    for (let u = 9; u < x - half; u += 2) for (const v of [-4, 0, 4]) points.push(beside(d + v, side * u));
    if (kind === BIPLANE) for (let s = 4; s <= 56; s += 4) for (const u of [-2, 0, 2]) {
      points.push({ ...beside(d + long + s, side * T.MathUtils.lerp(x, 6, Math.min(1, s / 40)) + u), s });
    }
    const blocked = points.filter(p => blockedAt(p, air)).length;
    return { kind, d, x: side * x, y, at, points, blocked, cost: Math.abs(x - half - 10) * .4 + bend * 6 + blocked * .1 };
  }
  const props = scenery(world);
  // The nearest place wins. A lamp or a bush makes way, but a house doesn't.
  const spots = marks.map(mark => {
    const found = [];
    for (let i = 0; i * 5 < length * .2; i++) {
      for (const way of i ? [1, -1] : [1]) {
        const d = length * mark + way * i * 5;
        if (!suits(d)) continue;
        for (const side of [1, -1]) for (let x = 9 + half; x < 19 + half; x += 1.5) {
          const spot = look(d, side, x);
          if (!spot) continue;
          spot.cost += i * 5 / length * 100;
          found.push(spot);
        }
      }
      found.sort((a, b) => a.cost - b.cost);
      while (found.length && found[0].cost <= (i + 1) * 5 / length * 100) {
        const spot = found.shift();
        if (!spot.blocked) return spot;
        if (!props.clear(spot.points)) continue;
        air.refresh(spot.at.pos.x, spot.at.pos.z, 80);
        if (!spot.points.some(p => blockedAt(p, air))) return spot;
      }
    }
  });
  air.done();
  return { air, kind, spots: spots.filter(Boolean) };
}

// Loose pieces of scenery by place, before they are batched.
function scenery(world) {
  const cells = new Map(), key = (i, k) => i + "/" + k, size = 16;
  const span = new T.Box3(), part = new T.Box3(), room = new T.Vector3();
  const unit = { box: new T.Box3(new T.Vector3(-.5, -.5, -.5), new T.Vector3(.5, .5, .5)), ball: new T.Box3(new T.Vector3(-1, -1, -1), new T.Vector3(1, 1, 1)),
    round: new T.Box3(new T.Vector3(-1, -.5, -1), new T.Vector3(1, .5, 1)) };
  const own = ({ shape, prototype }) => prototype ? prototype.boundingBox : unit[shape] ?? unit.round;
  world.traverse(o => {
    if (!o.userData.shape) return;
    const { min, max } = part.copy(own(o.userData)).applyMatrix4(o.matrixWorld);
    if (max.x - min.x > 60 || max.z - min.z > 60) return;
    const entry = { o, x0: min.x, x1: max.x, y0: min.y, y1: max.y, z0: min.z, z1: max.z };
    for (let i = Math.floor((min.x - 4) / size); i <= (max.x + 4) / size; i++)
      for (let k = Math.floor((min.z - 4) / size); k <= (max.z + 4) / size; k++) {
        const at = key(i, k);
        if (!cells.has(at)) cells.set(at, []);
        cells.get(at).push(entry);
      }
  });
  const small = new Map();
  function isSmall(prop) {
    if (!small.has(prop)) {
      span.makeEmpty();
      prop.traverse(o => { if (o.userData.shape) span.union(part.copy(own(o.userData)).applyMatrix4(o.matrixWorld)); });
      span.getSize(room);
      small.set(prop, Math.hypot(room.x, room.z) < 13);
    }
    return small.get(prop);
  }
  return {
    clear(points) {
      const gone = new Set();
      for (const { x, y, z, s } of points)
        for (const e of cells.get(key(Math.floor(x / size), Math.floor(z / size))) ?? []) {
          const near = s == null ? 1.9 : 3.8;
          if (e.y1 < y + highest(s) || e.y0 > y + 14 || x < e.x0 - near || x > e.x1 + near || z < e.z0 - near || z > e.z1 + near) continue;
          let prop = e.o;
          while (prop.parent && prop.parent !== world && isSmall(prop.parent)) prop = prop.parent;
          if (!prop.parent) continue;
          if (prop === e.o && prop.parent !== world && !e.o.userData.prototype) return false;
          if (prop === e.o && !isSmall(prop)) return false;
          gone.add(prop);
        }
      for (const prop of gone) prop.removeFromParent();
      return true;
    },
  };
}
