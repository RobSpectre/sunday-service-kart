import { Raycaster, Vector3 } from "three";
import { balloonTargets, flightTime, leadFlyer, paintHeight } from "./paint-aim.js";

// Zero points up the road. In v4 rooms, use the three low bits of
// walking pressure for fine aim. Kart steering keeps all eight bits.
// The relay holds bits 15–22 and 24–30. Bit 23 is steering assist.
const unit = 2 * Math.PI / 1024;
export function aimBits(radians) {
  const heading = Math.round(radians / unit) & 1023;
  return (heading >>> 3) << 24 | (heading & 7) << 15;
}
export const readAim = bits => (((bits >>> 24) << 3) | ((bits >>> 15) & 7)) * unit;
export const pressureBits = (pressure, walking) => walking
  ? Math.round(31 * pressure / 255) << 18 : pressure << 15;
export const readPressure = (bits, walking) => walking
  ? (((bits >>> 18) & 31) || 31) / 31 : (((bits >>> 15) & 255) || 255) / 255;

export function stickAxes(pad) {
  const [, y = 0, right = 0, down = 0] = pad.axes;
  return {
    walk: Math.abs(y) > .28 ? -Math.sign(y) : 0,
    aim: Math.hypot(right, down) > .26 ? Math.atan2(right, -down) : null,
  };
}

// Intersect the cursor ray with the same terrain-relative arc that paint
// follows. A flat plane misses badly beside a bank or on a steep ramp.
const ray = new Raycaster(), point = new Vector3();
export function pointerAim(camera, r, x, y, route, racers = []) {
  const { f, side } = r.shown.ground;
  const origin = r.base.position;
  ray.setFromCamera({ x, y }, camera);
  if (route && !r.flying) for (const { pos, distance } of balloonTargets(route, r)) {
    if (ray.ray.distanceSqToPoint(pos) > 1.5 ** 2) continue;
    point.copy(pos).sub(origin);
    r.aimDepth = distance;
    return Math.atan2(point.dot(side), point.dot(f));
  }
  // Point at an aircraft and the paint goes where it will be.
  if (r.marker && !r.flying) for (const other of racers) {
    if (!other.flying || other === r) continue;
    const { craft } = other, from = r.exploring ?? origin;
    point.set(craft.x, craft.y + 1.9, craft.z);
    if (ray.ray.distanceSqToPoint(point) > 3.4 ** 2) continue;
    const lead = leadFlyer(r, { x: from.x, y: origin.y, z: from.z }, other);
    if (!lead) continue;
    r.aimDepth = lead.distance;
    return Math.atan2(lead.x * side.x + lead.z * side.z, lead.x * f.x + lead.z * f.z);
  }
  const range = r.flying ? 130 : (r.marker?.speed ?? 66) * flightTime;
  let low = 0, high = range + camera.position.distanceTo(origin);
  for (let i = 0; i < 15; i++) {
    const t = (low + high) / 2;
    ray.ray.at(t, point);
    const distance = Math.hypot(point.x - origin.x, point.z - origin.z);
    const height = route ? paintHeight(route, point.x, point.z, distance, range, origin.y) : origin.y + 1.4;
    if (point.y > height) low = t;
    else high = t;
  }
  point.sub(origin);
  point.y = 0;
  if (point.lengthSq() <= .04) return null;
  r.aimDepth = Math.min(range, point.length());
  return Math.atan2(point.dot(side), point.dot(f));
}

// Pull up far enough to see the verge and the approach from behind. Keep
// the road at the top of the screen even when the player aims backwards.
export function footCamera(camera, r, rear) {
  const { f } = r.shown.ground;
  const sign = rear ? -1 : 1;
  const lift = r.shown.height * .65;
  camera.position.copy(r.base.position).addScaledVector(f, -sign * 9);
  camera.position.y += 10.5 + lift;
  point.copy(r.base.position).addScaledVector(f, sign * 2);
  point.y += .8 + lift;
  camera.lookAt(point);
  camera.updateMatrixWorld();
}
