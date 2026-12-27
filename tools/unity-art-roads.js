// The native art export uses this adapter via its private import map. Keep
// the source circuit's centreline, lap distances and pad positions verbatim.
import * as T from "three";
import { courseCurve as originalCourse } from "../routes.js?original";
import {
  alignAnchors as align,
  fitRoadside as fit,
  ribbon as strip,
} from "../terrain.js?original";
import { surface } from "../detail.js";
import { palettes } from "../lighting-presets.js";
import { cloudCarnival, pumpkinParade } from "../catalog.js";
import { relief, roadSections } from "./unity-relief.js";
import { prepareBreakables } from "./unity-breakables.js";
export { makeTerrain, terrainTiles } from "../terrain.js?original";
// Scenery shares modules with the crash code, which walks along the road.
export { advance } from "../routes.js?original";

// The inside edges of the rumble strips mark the simulation's soft limits.
const roadScale = 9 / (7.21 - 0.32);
const shortcutScale = 4.25 / (4.42 - 0.19);
const shoulderEdge = 14.4;
const bridgeScale = shoulderEdge / 8.24;
const roadsideShift = shoulderEdge - 8.24;

// Off-centre buildings, lamps and fences are rigid. Translate their anchors
// instead of widening all the windows, trees, racing props and spectators.
function nativeLane(x, cut) {
  if (cut) return x * shortcutScale;
  const s = Math.sign(x);
  const lane = Math.abs(x);
  if (lane < 7.5) return x; // jump, grind rail, racing line
  if (lane <= 8.24) return x * bridgeScale; // bridge supports and chords
  return x + s * roadsideShift;
}

export function courseCurve(id) {
  const route = relief(originalCourse(id), id);
  const source = route.frame;
  // CourseScenery builds the everyday districts itself.
  route.native = true;
  route.frame = (d, lane = 0, cut = null) => ({
    ...source(d, nativeLane(lane, cut), cut),
    lane, cut,
    height: route.onDeck?.(d) && !cut ? (x, z) => route.roadHeight(d, x, z) : route.height,
  });
  return route;
}

export function ribbon(route, start, end, options = {}) {
  let { left = -7.59, right = 7.59 } = options;
  if (options.water) {
    left = nativeLane(left, null);
  } else {
    const scale = options.cut ? shortcutScale : left === -8.7 ? bridgeScale : roadScale;
    left *= scale;
    right *= scale;
  }
  const geometry = strip(route, start, end, { ...options, left, right });
  if (options.colorAt && !options.cut && start === 0 && end === route.length)
    geometry.userData.pavement = { ...options, left, right };
  return geometry;
}

export function fitRoadside(anchor, frame) {
  anchor.userData.verge = frame;
  if (!frame.lane) anchor.userData.centre = frame;
  return fit(anchor, frame);
}

export function alignAnchors(parent) {
  for (const anchor of parent.children) {
    const frame = anchor.userData.centre;
    if (!frame) continue;
    const { cut, height, pos, side, cross } = frame;
    const markings = anchor.children.every(part => part.position.y <= 0.2);
    // Portals, elevated structures and the start arch clear the shoulder too.
    const scale = cut ? shortcutScale : markings ? roadScale : bridgeScale;
    anchor.scale.x *= scale;
    for (const part of anchor.children) {
      if (part.isMesh && part.geometry.type === "PlaneGeometry")
        part.scale.x /= scale; // keep sign lettering in proportion
      if (part.position.y > 0.2 || !part.userData.shape) continue;
      // Fit the painted kerbs to the actual elevation at each edge.
      const x = -part.position.x * scale;
      const y = height(pos.x + side.x * x, pos.z + side.z * x);
      part.position.y += y - pos.y - cross * x;
    }
  }
  align(parent);
  detachAudience(parent);
  prepareBreakables(parent);
}

// Keep the original crowd locations but don't bake the people into buildings.
// A row faces the circuit even when the browser scenery rotated its anchor.
const audience = [];
export function takeAudience() {
  return audience.splice(0);
}
function detachAudience(parent) {
  const actors = [];
  parent.traverse((o) => {
    const { spectators, guitarist, apparition } = o.userData;
    if (spectators !== undefined || guitarist || apparition) actors.push(o);
  });
  function place(role, pos, yaw, style) {
    const { x, y, z } = pos;
    if (![x, y, z, yaw, style].every(Number.isFinite)) throw Error("Invalid audience position");
    audience.push({ role, x, y, z: -z, yaw: T.MathUtils.radToDeg(yaw), style });
  }
  for (const o of actors) {
    const { spectators, guitarist, apparition, verge } = o.userData;
    if (spectators !== undefined) {
      const { f, side, lane, pos, height } = verge;
      const s = Math.sign(lane);
      for (let i = -3; i <= 3; i++) {
        const p = pos.clone().addScaledVector(f, i * 1.28).addScaledVector(side, .28 * Math.sin(i));
        p.y = height(p.x, p.z);
        place("fan", p, Math.atan2(-s * side.x, s * side.z), spectators + i + 3);
      }
    } else if (guitarist) {
      // The festival stage looks down browser -Z, or Unity +Z.
      place("band", o.getWorldPosition(new T.Vector3()), -o.parent.rotation.y, guitarist);
    } else {
      const { tint, i, side } = apparition;
      const p = o.position.clone();
      p.y += 3 + 2 * Math.cos(i);
      place("ghost", p, -o.rotation.y + side * Math.PI / 2, tint);
    }
    o.removeFromParent();
  }
}

export function shoulders(route, id) {
  // Replace the original full-lap mesh with adjacent, perfectly abutting
  // sections. Painting a second surface over it would flicker on steep grades.
  if (id !== 0) {
    const mesh = route.world.children.find(o => o.geometry?.userData.pavement);
    if (!mesh) throw Error("Missing main road strip on course " + id);
    const original = mesh.geometry.userData.pavement;
    const plain = { left: original.left, right: original.right };
    let from = 0;
    function patch(end, m, settings) {
      if (end > from) route.world.add(new T.Mesh(strip(route, from, end, settings), m));
      from = end;
    }
    for (const [start, end, kind, color] of roadSections(id, route)) {
      patch(start, mesh.material, original);
      const painted = new T.MeshLambertMaterial({ map: surface(kind), color, side: T.DoubleSide });
      patch(end, painted, plain);
    }
    patch(route.length, mesh.material, original);
    mesh.removeFromParent();
    mesh.geometry.dispose();
  }
  // A shallow apron fills the small height step down to the terrain mesh.
  // This also gives a continuous surface either side of all four bridges.
  const prairie = [0, 1, 4, 5, 12].includes(id);
  const material = new T.MeshLambertMaterial({
    map: surface(prairie ? "grass" : "stone"),
    color: id === cloudCarnival ? 0xa9b8ff : id === pumpkinParade ? 0xa8705c :
      prairie ? 0xb09a60 : palettes[id].night ? 0x6e6883 : 0x94887a,
    side: T.DoubleSide,
  });
  for (const side of [-1, 1]) {
    const geometry = strip(route, 0, route.length, {
      left: side * 9.76,
      right: side * shoulderEdge,
      repeats: route.length / 6,
      lift: -0.035,
    });
    route.world.add(new T.Mesh(geometry, material));
  }
}
