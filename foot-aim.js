import { Plane, Raycaster, Vector3 } from "three";

// Zero points up the road. The 128 headings use only bits 24 through 30.
// Keep the same rounding locally, in each split pane and on the relay.
const unit = 2 * Math.PI / 128;
export function aimBits(radians) {
  return (Math.round(radians / unit) & 127) << 24;
}
export const readAim = bits => ((bits >>> 24) & 127) * unit;
export const readPressure = bits => (((bits >>> 15) & 255) || 255) / 255;

export function stickAxes(pad) {
  const [, y = 0, right = 0, down = 0] = pad.axes;
  return {
    walk: Math.abs(y) > .28 ? -Math.sign(y) : 0,
    aim: Math.hypot(right, down) > .26 ? Math.atan2(right, -down) : null,
  };
}

// Project onto the plane through the marker, using this seat's live camera.
// Points above the horizon still give a useful far-away direction.
const ray = new Raycaster(), plane = new Plane(), point = new Vector3();
export function pointerAim(camera, r, x, y) {
  const { f, side } = r.shown.ground;
  const origin = r.base.position;
  plane.normal.set(0, 1, 0);
  plane.constant = -origin.y - 1.4;
  ray.setFromCamera({ x, y }, camera);
  if (!ray.ray.intersectPlane(plane, point)) ray.ray.at(150, point);
  point.sub(origin);
  point.y = 0;
  return point.lengthSq() > .04 ? Math.atan2(point.dot(side), point.dot(f)) : null;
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
