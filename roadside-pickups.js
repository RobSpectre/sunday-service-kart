import * as T from "three";
import { RoundedBoxGeometry } from "three/examples/jsm/geometries/RoundedBoxGeometry.js";
import { enamel, texture } from "./crate-effects.js";
import { markerGeometry, markers } from "./paint-markers.js";
import { POP } from "./block-party.js";

const verge = 11, cutVerge = 5.6, rowGap = 32;
export const refill = 3;

// Everything a driver can grab after hopping out. Each row has a blaster on
// one side and a prize box on the other, then swaps, as in the desktop game.
// Extra rows wait at the start and on the approach to a balloon challenge.
const cached = new WeakMap();
export function pickupRows(route) {
  if (!cached.has(route)) cached.set(route, placeRows(route));
  return cached.get(route);
}

function placeRows(route) {
  const stops = Array.from({ length: 5 }, (_, i) => ({ d: 9 + 6 * i, i }));
  for (const s of route.stations ?? [])
    if (s.type === POP) for (let i = 0; i < 3; i++) stops.push({ d: s.d - 44 + 7 * i, i });
  const special = stops.slice();
  for (let d = 57, i = 0; d < route.length - 24; d += rowGap, i++)
    if (special.every(other => Math.abs(other.d - d) >= rowGap / 2)) stops.push({ d, i });

  // An outside lane on this stretch may be the middle of a shortcut or
  // the opposite side of a hairpin. Test the entire road once per build.
  const roads = [];
  if (route.point) for (let d = 0; d < route.length; d += 2) roads.push({ at: route.point(d), cut: null });
  for (const cut of route.cuts ?? []) if (cut.path?.getLength) {
    const n = Math.ceil(cut.path.getLength() / 2);
    for (let i = 0; i <= n; i++) roads.push({ at: cut.path.getPointAt(i / n), cut });
  }
  const placed = [], blasters = [], boxes = [];
  const near = (a, b, radius) => (a.x - b.x) ** 2 + (a.z - b.z) ** 2 < radius ** 2;
  function place(list, stop, side, cut = null) {
    const x = side * (cut ? cutVerge : verge);
    for (let i = 0; i <= 16; i++) {
      const d = stop + (i % 2 ? -1 : 1) * Math.ceil(i / 2) * 2 * (cut?.ratio ?? 1);
      if (d < 6 || d > route.length - 6) continue;
      const { pos, yaw } = route.frame(d, x, cut);
      if (placed.some(row => near(row.pos, pos, 4.4)) ||
          roads.some(r => near(r.at, pos, !r.cut ? 10.6 : r.cut === cut ? 5.3 : 6.5))) continue;
      const row = { d, x, cut, pos, yaw };
      placed.push(row);
      list.push(row);
      return true;
    }
    return false;
  }
  for (const { d, i } of stops.sort((a, b) => a.d - b.d))
    for (const side of [-1, 1]) place((i % 2 === 0) === (side > 0) ? blasters : boxes, d, side);
  // A walker inside a shortcut stays there, so it has its own.
  for (const cut of route.cuts ?? []) {
    if (!cut.path?.getLength) continue;
    let i = 0;
    for (let d = cut.start + 12 * cut.ratio; d < cut.end - 8 * cut.ratio; d += 18 * cut.ratio, i++)
      place(i % 2 ? boxes : blasters, d, i % 4 < 2 ? 1 : -1, cut);
  }
  const order = (a, b) => a.d - b.d || a.x - b.x;
  // Neighbouring stands always hold different blasters.
  blasters.sort(order).forEach((row, i) => { row.marker = markers[i % markers.length]; });
  return { blasters, boxes: boxes.sort(order) };
}

// Where scenery has to leave room beside the main road.
export function verges(route) {
  const { blasters, boxes } = pickupRows(route);
  return [...blasters, ...boxes].filter(row => !row.cut);
}

export function touching(r, row, reach = 2) {
  if (r.exploring) return Math.hypot(r.exploring.x - row.pos.x, r.exploring.z - row.pos.z) <= reach;
  if (r.cut !== row.cut) return false;
  return Math.hypot((r.d - row.d) / (row.cut?.ratio ?? 1), r.x - row.x) <= reach;
}

// Boxes refill for each driver, so nobody finds a verge picked clean.
export const boxFull = (r, row, time) => !(time - (r.boxes?.get(row) ?? -99) < refill);

// Make room in the scenery before the course is batched. A lamp or a stall
// moves along the verge, and a fence opens. Buildings and pavements stay.
export function clearStands(world, route) {
  const { blasters, boxes } = pickupRows(route), rows = [...blasters, ...boxes], cells = new Map();
  const key = (x, z) => Math.floor(x / 24) + "/" + Math.floor(z / 24);
  for (const row of rows)
    for (const dx of [-24, 0, 24]) for (const dz of [-24, 0, 24]) {
      const k = key(row.pos.x + dx, row.pos.z + dz);
      if (!cells.has(k)) cells.set(k, []);
      cells.get(k).push(row);
    }
  const at = new T.Vector3(), size = new T.Vector3(), turn = new T.Quaternion();
  const local = new T.Vector3(), inverse = new T.Matrix4();
  // Half of each side of a shared unit shape.
  function shell({ shape, prototype }) {
    if (prototype) {
      if (!prototype.boundingBox) prototype.computeBoundingBox();
      return prototype.boundingBox.getSize(new T.Vector3()).multiplyScalar(.5);
    }
    return shape === "box" ? new T.Vector3(.5, .5, .5) : new T.Vector3(1, shape === "ball" ? 1 : .5, 1);
  }
  function covering(o) {
    o.matrixWorld.decompose(at, turn, size);
    const half = shell(o.userData);
    inverse.copy(o.matrixWorld).invert();
    return cells.get(key(at.x, at.z))?.find(({ pos }) => {
      local.set(pos.x, pos.y + 1.9, pos.z).applyMatrix4(inverse);
      // A crown of leaves is round, so its corners don't count.
      if (o.userData.prototype || o.userData.shape === "ball") {
        const n = local.divide(half).length();
        return (n - 1) * Math.min(half.x * size.x, half.y * size.y, half.z * size.z) < 1.2;
      }
      return ["x", "y", "z"].reduce((sum, axis) =>
        sum + Math.max(0, (Math.abs(local[axis]) - half[axis]) * Math.abs(size[axis])) ** 2, 0) < 1.5 ** 2;
    });
  }
  function bounds(prop) {
    const span = new T.Box3(), part = new T.Box3();
    prop.traverse(o => {
      if (!o.userData.shape) return;
      const half = shell(o.userData);
      span.union(part.set(half.clone().negate(), half).applyMatrix4(o.matrixWorld));
    });
    return span;
  }
  const small = o => {
    bounds(o).getSize(size);
    return Math.hypot(size.x, size.z) < 11.5;
  };
  // Step just past the pickup, unless that would block the next one.
  function slide(prop, row) {
    const span = bounds(prop), center = span.getCenter(new T.Vector3());
    span.getSize(size);
    const fx = Math.sin(row.yaw), fz = Math.cos(row.yaw);
    const reach = (Math.abs(fx) * size.x + Math.abs(fz) * size.z) / 2 + 1.7;
    const offset = (center.x - row.pos.x) * fx + (center.z - row.pos.z) * fz;
    const step = (offset < 0 ? -reach : reach) - offset;
    const x = center.x + fx * step, z = center.z + fz * step;
    if (prop.parent !== world || size.y < 2.2 || rows.some(other => other !== row &&
        Math.hypot(other.pos.x - x, other.pos.z - z) < reach + .8)) return false;
    const y = route.frame(row.d + step * (row.cut?.ratio ?? 1), row.x, row.cut).pos.y - row.pos.y;
    if (prop.matrixAutoUpdate) prop.updateMatrix();
    prop.matrixAutoUpdate = false;
    prop.matrix.elements[12] += fx * step;
    prop.matrix.elements[13] += y;
    prop.matrix.elements[14] += fz * step;
    prop.updateMatrixWorld(true);
    return true;
  }
  // A street lamp or a column shares its group with a pavement or a wall.
  // Lift the whole post out, so it can step aside without them.
  function post(o) {
    const { x, z } = at.setFromMatrixPosition(o.matrixWorld);
    const slim = part => {
      if (!part.userData.shape) return false;
      size.setFromMatrixScale(part.matrixWorld).multiply(shell(part.userData));
      return Math.max(size.x, size.z) < 1.1;
    };
    if (!o.userData.shape.startsWith?.("ring") || !slim(o)) return null;
    const parts = o.parent.children.filter(part => {
      at.setFromMatrixPosition(part.matrixWorld);
      return Math.hypot(at.x - x, at.z - z) < .1 && slim(part);
    });
    const whole = new T.Group();
    world.add(whole);
    for (const part of parts) whole.attach(part);
    whole.updateMatrixWorld(true);
    return whole;
  }
  world.updateMatrixWorld();
  const hits = new Map(), done = new Set();
  world.traverse(o => {
    const row = o.userData.shape && covering(o);
    if (row) hits.set(o, row);
  });
  const result = { moved: 0, removed: 0, blocked: [] };
  for (const [o, row] of hits) {
    let prop = o;
    while (prop.parent && prop.parent !== world && small(prop.parent)) prop = prop.parent;
    if (prop === o) prop = post(o) ?? o;
    if (prop === o) {
      // One bush can leave a long planter, but nothing else comes apart.
      if (o.userData.prototype) { o.removeFromParent(); result.removed++; }
      else result.blocked.push(o);
    } else if (!done.has(prop)) {
      done.add(prop);
      if (slide(prop, row)) result.moved++;
      else { prop.removeFromParent(); result.removed++; }
    }
  }
  return result;
}

const ivory = 0xfff9e9, gold = 0xffc235, aqua = 0x16dcff;
function drum(tint, rows) {
  const g = new T.LatheGeometry(rows.map(([x, y]) => new T.Vector2(x, y)), 24);
  g.deleteAttribute("uv");
  const c = new T.Color(tint), n = g.attributes.position.count;
  g.setAttribute("color", new T.BufferAttribute(new Float32Array(n * 3).map((_, i) => c.toArray()[i % 3]), 3));
  return g;
}

// Keep the light thin around the toy and bright above it.
function beam() {
  const rows = [[0,1.07,.36,.6],[0,1.07,1,.1],[0,1.07,2.7,.1],[0,1.07,3.7,.5],[0,1.07,8.5,0]];
  const g = new T.LatheGeometry(rows.map(([,x,y]) => new T.Vector2(x, y)), 20);
  const n = g.attributes.position.count, rgba = new Float32Array(n * 4).fill(1);
  for (let i = 0; i < n; i++) rgba[4 * i + 3] = rows[i % rows.length][3];
  g.setAttribute("color", new T.BufferAttribute(rgba, 4));
  return g;
}

// One batch per shape. Rebuild it for each camera with the rows in range.
export function roadsideView(scene, route) {
  const { blasters, boxes } = pickupRows(route);
  const all = [...blasters, ...boxes], group = new T.Group(), batches = [];
  group.name = "Roadside pickups";
  const pose = new T.Object3D(), tint = new T.Color();
  const paint = new T.MeshLambertMaterial({ vertexColors: true });
  function batch(geometry, material, capacity) {
    const mesh = new T.InstancedMesh(geometry, material, Math.max(1, capacity));
    mesh.instanceMatrix.setUsage(T.DynamicDrawUsage);
    mesh.frustumCulled = false;
    mesh.count = 0;
    batches.push(mesh);
    group.add(mesh);
    return mesh;
  }
  function stamp(mesh, color) {
    pose.updateMatrix();
    if (color != null) mesh.setColorAt(mesh.count, tint.setHex(color));
    mesh.setMatrixAt(mesh.count++, pose.matrix);
  }
  const skirt = batch(drum(ivory, [[1.43,-.7],[1.34,.2]]), paint, all.length);
  const rim = batch(drum(gold, [[1.36,.18],[1.34,.24],[1.12,.34]]), paint, all.length);
  const top = batch(drum(0xffffff, [[1.12,.34],[.001,.35]]), paint, all.length);
  const light = batch(beam(), new T.MeshBasicMaterial({
    vertexColors: true, transparent: true, depthWrite: false, side: T.DoubleSide,
  }), all.length);
  const toys = new Map(markers.map(marker => [marker,
    batch(markerGeometry(marker), paint, blasters.filter(row => row.marker === marker).length)]));
  const map = texture(enamel);
  const crates = batch(new RoundedBoxGeometry(1.7, 1.7, 1.7, 3, .19), new T.MeshPhongMaterial({
    map, emissiveMap: map, emissive: 0xaaaaff, shininess: 35, specular: 0x25222d, color: 0xafb3c0,
  }), boxes.length);

  function draw(viewer, time = 0) {
    if (!group.parent) scene.add(group);
    for (const mesh of batches) mesh.count = 0;
    const here = viewer.base.position;
    for (const row of all) {
      const distance = row.pos.distanceToSquared(here);
      if (distance > 165 ** 2) continue;
      const color = row.marker?.color ?? aqua, phase = time * 2.7 + row.d;
      pose.position.copy(row.pos);
      pose.rotation.set(0, row.yaw, 0);
      pose.scale.setScalar(1);
      stamp(skirt);
      stamp(rim);
      stamp(top, color);
      const age = time - (viewer.boxes?.get(row) ?? -99);
      if (row.marker ? viewer.stand === row : age < refill) continue;
      if (distance > 9) stamp(light, color);
      if (row.marker) {
        pose.position.y += 1.85 + .15 * Math.sin(phase);
        pose.rotation.set(0, row.yaw + .6 * Math.sin(phase * .6), .16);
        pose.scale.setScalar(1.3);
        stamp(toys.get(row.marker));
      } else {
        const pop = Math.min(1, (age - refill) * 3.6);
        pose.position.y += 1.6 + .13 * Math.sin(phase);
        pose.rotation.set(.14, row.yaw + time * .95 + row.d, .1);
        pose.scale.setScalar(.24 + .76 * pop + .4 * Math.sin(pop * Math.PI));
        stamp(crates);
      }
    }
    for (const mesh of batches) {
      mesh.visible = mesh.count > 0;
      mesh.instanceMatrix.needsUpdate = true;
      if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
    }
  }
  function dispose() {
    group.removeFromParent();
    map?.dispose();
    for (const mesh of batches) {
      mesh.geometry.dispose();
      mesh.material.dispose();
      mesh.dispose();
    }
  }
  return { draw, dispose };
}
