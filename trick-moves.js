import * as T from "three";
import { tricks } from "./trick-table.js";

// How the kart turns and what the driver does up there. Drawing only: it
// reads the race and never writes to it.
const { clamp, damp } = T.MathUtils;
const cycle = 2 * Math.PI;
const smooth = t => t * t * (3 - 2 * t);
const ease = t => smooth(clamp(t, 0, 1));
const between = (t, a, b) => ease((t - a) / (b - a));
// Up, stay, and back down before the wheels are.
const hold = (t, rise = 0.16, fall = 0.84) => between(t, 0, rise) * (1 - between(t, fall, 1));

// One pose, used again for every kart. The kart turns about its middle by
// `x`, `y`, `z`. The driver moves by `at` and turns by `lean`, with the kart
// or, as far as `free` goes, upright above it while it turns underneath.
const act = {
  x: 0, y: 0, z: 0, lift: 0, rear: 0,
  body: 0, free: 0, at: new T.Vector3(), lean: new T.Vector3(),
  // Where each glove goes. Kart parts are in the kart's own metres, anything
  // else moves with the driver's chest.
  reach: 0, gripLeft: false, gripRight: false, left: new T.Vector3(), right: new T.Vector3(),
  legs: new T.Vector3(), split: 0, nod: new T.Vector3(),
};
function rest() {
  act.x = act.y = act.z = act.lift = act.rear = act.body = act.free = act.reach = act.split = 0;
  act.gripLeft = act.gripRight = false;
  for (const v of [act.at, act.lean, act.left, act.right, act.legs, act.nod]) v.set(0, 0, 0);
}
const hands = (reach, lx, ly, lz, rx, ry, rz) => {
  act.reach = reach;
  act.gripLeft = act.gripRight = false;
  act.left.set(lx, ly, lz);
  act.right.set(rx, ry, rz);
};

// Grabs. How the kart is pulled round, how the driver leaves the seat and
// which part each hand goes for. +X is the driver's left. A hand with
// nothing to hold flies up in the air.
const high = null;
const grabs = {
  30: { tilt: [-0.42, 0, 0], at: [0, 0.5, 0.75], lean: [0.95, 0, 0], left: [0.4, 1.02, 2.05], right: [-0.4, 1.02, 2.05], legs: [0.7, 0, 0.1], nod: [-0.7, 0, 0] },
  31: { tilt: [-0.12, 0.2, 0.62], at: [0.5, 0.62, 0], lean: [0.12, 0, -0.78], left: [1.02, 0.5, 0.12], right: high, legs: [-0.5, 0, 0.34], nod: [0, 0.4, 0.3] },
  32: { tilt: [-0.12, -0.2, -0.62], at: [-0.5, 0.62, 0], lean: [0.12, 0, 0.78], left: high, right: [-1.02, 0.5, 0.12], legs: [-0.5, 0, 0.34], nod: [0, -0.4, -0.3] },
  33: { tilt: [-0.86, 0, 0], at: [0, 0.86, -0.4], lean: [-0.62, 0, 0], left: [0.42, 1.2, -1.75], right: [-0.42, 1.2, -1.75], legs: [-0.75, 0, 0.3], nod: [0.62, 0, 0] },
  34: { tilt: [0.5, 0.42, -1.02], at: [0.2, 0.8, 0.1], lean: [-0.4, 0, 0.72], left: [0.98, 0.72, -0.7], right: high, legs: [1.25, 0, 0.16], nod: [0.2, 0.5, 0] },
  35: { tilt: [-0.3, -0.5, 0.96], at: [-0.2, 0.8, 0], lean: [0.25, 0, -0.7], left: high, right: [-0.98, 0.42, -0.72], legs: [0.95, 0, 0.42], nod: [0.1, -0.7, 0] },
};
function grab({ id, since, end }, time) {
  const move = grabs[id];
  const w = ease((time - since) / 0.13) * (1 - ease((time - end) / 0.17));
  if (w <= act.body) return;
  // A short clutch in a hop only gets halfway out of the seat.
  const tug = 0.05 * Math.sin((time - since) * 13);
  act.x += w * move.tilt[0];
  act.y += w * move.tilt[1];
  act.z += w * (move.tilt[2] + tug);
  act.body = act.reach = w;
  act.gripLeft = move.left !== high;
  act.gripRight = move.right !== high;
  act.at.fromArray(move.at);
  act.lean.fromArray(move.lean);
  act.legs.fromArray(move.legs);
  act.nod.fromArray(move.nod);
  if (move.left) act.left.fromArray(move.left);
  else act.left.set(1.1, 0.9 + tug, 0);
  if (move.right) act.right.fromArray(move.right);
  else act.right.set(-1.1, 0.9 + tug, 0);
}

// The kart does the flip and the driver hangs above it, knees up, then
// drops back in the seat. The big ones turn driver and all.
const boardFlips = new Set([1, 2, 3, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 26, 27]);
function flip({ id, sign }, u) {
  const { turn, lean } = tricks[id], t = ease(0.35 * u + 0.65 * smooth(clamp(u, 0, 1)));
  const bow = Math.sin(Math.PI * clamp(u, 0, 1));
  act.x += cycle * turn[0] * t + lean[0] * bow;
  act.y += cycle * turn[1] * sign * t + lean[1] * bow;
  act.z += cycle * turn[2] * t + lean[2] * bow;
}
// Knees and arms in the air for a kart turning underneath.
function hover(w, time, side) {
  if (w <= 0.001) return;
  act.body = act.free = w;
  act.at.set(0, 1.3 + 0.1 * Math.sin(time * 9), 0);
  act.lean.set(0.2, 0.18 * side, 0.12 * side);
  act.legs.set(-0.95, 0, 0.42);
  act.nod.set(0.3, 0, 0);
  hands(w, 0.95, 0.62 + 0.2 * side, 0.3, -0.95, 0.62 - 0.2 * side, 0.3);
}

// The twelve moves that belong to somebody. `t` runs from 0 to 1.
const stand = (w, free, x, y, z) => {
  act.body = w;
  act.free = w * free;
  act.at.set(x, y, z);
};
const tock = k => k <= 0 || k > 5 ? 0 : k % 2 ? 0.62 : -0.62;
const own = {
  60(t) { // Hay Maker: a bale rolling downhill, arms like the reel in front.
    const w = hold(t), spin = cycle * 3.5 * t;
    act.x += cycle * 2 * ease(t);
    act.lift = 0.5 * w;
    stand(w, 0, 0, 0.45, 0.1);
    act.lean.x = 0.25;
    hands(w, 0.62, 0.1 + 1.1 * Math.cos(spin), 1.1 * Math.sin(spin), -0.62, 0.1 - 1.1 * Math.cos(spin), -1.1 * Math.sin(spin));
    act.nod.x = 0.25 * Math.sin(spin * 2);
  },
  61(t) { // Mud Flapper: shakes like a wet dog, then once around.
    const shake = between(t, 0, 0.06) * (1 - between(t, 0.48, 0.62)), w = hold(t, 0.1);
    const wag = Math.sin(t * cycle * 7);
    act.y += 0.95 * wag * shake + cycle * between(t, 0.56, 0.98);
    act.z += -0.34 * wag * shake;
    stand(w, 0, 0, 0.5, 0);
    act.lean.z = 0.3 * wag * shake;
    const flap = Math.sin(t * cycle * 6);
    hands(w, 0.82, 0.2 + 0.62 * flap, -0.1, -0.82, 0.2 + 0.62 * flap, -0.1);
    act.nod.set(-0.1, -0.5 * wag * shake, 0.2 * wag * shake);
    act.legs.set(-0.3, 0, 0.25);
  },
  62(t) { // Sunday Driver: one slow roll, feet up, hands behind the head.
    const w = hold(t, 0.2, 0.86);
    act.z += cycle * ease(0.6 * t + 0.4 * ease(t));
    act.lift = 0.25 * w;
    stand(w, 0, 0, 0.62, -0.25);
    act.lean.x = -0.72;
    act.legs.set(-1.12, 0, 0.12);
    act.split = 0.22;
    hands(w, 0.52, 0.92, -0.42, -0.52, 0.92, -0.42);
    act.nod.set(0.42, 0, 0.1 * Math.sin(t * cycle));
  },
  63(t) { // Power Nap: rocked round twice like a cradle, then a stretch.
    const w = hold(t, 0.14, 0.9), sleep = 1 - between(t, 0.62, 0.74);
    act.y += cycle * 2 * ease(0.5 * t + 0.5 * ease(t));
    act.z += 0.42 * Math.sin(t * cycle * 2) * w;
    stand(w, 0, 0, 0.2 + 0.62 * (1 - sleep), 0.1);
    act.lean.x = 0.42 * sleep - 0.32 * (1 - sleep);
    const up = 1 - sleep;
    hands(w, -0.12 + 0.95 * up, -0.12 + 1.25 * up, 0.62 - 0.6 * up, 0.12 - 0.95 * up, 0.02 + 1.12 * up, 0.62 - 0.6 * up);
    act.nod.set(0.5 * sleep - 0.35 * up, 0.15 * sleep, 0.75 * sleep);
    act.legs.set(-0.2, 0, 0.12);
  },
  64(t) { // Escape Pod: the rocket stands on its tail, the driver pops out.
    const up = hold(t, 0.24, 0.8), pop = between(t, 0.1, 0.4) * (1 - between(t, 0.72, 0.98));
    act.x += -cycle / 4 * up;
    act.z += cycle * 2 * between(t, 0.16, 0.84);
    act.lift = 0.3 * up;
    stand(Math.max(0.001, between(t, 0.06, 0.2) * (1 - between(t, 0.86, 1))), 1, 0, 0.6 + 1.95 * pop, -0.2 * pop);
    act.lean.y = cycle * 2 * between(t, 0.16, 0.86);
    hands(act.body, 0.75, 0.95, 0.1, -0.75, 0.95, 0.1);
    act.legs.set(-0.08, 0, 0.14);
    act.nod.x = -0.25;
  },
  65(t) { // Curly Fries: everything rolls up, kart one way, driver another.
    const w = hold(t, 0.14, 0.88);
    act.z += cycle * 2 * ease(t);
    act.y += cycle * 2 * ease(t);
    stand(w, 1, 0, 2.05, 0);
    act.lean.x = -cycle * 2 * between(t, 0.12, 0.88);
    act.legs.set(-1.75, 0, 0.1);
    hands(w, 0.2, -0.55, 0.62, -0.2, -0.55, 0.62);
    act.nod.x = 0.55;
  },
  66(t) { // Pixel Glide: eight hard quarter turns under a gliding pilot.
    const w = hold(t, 0.12, 0.88), beat = clamp(t * 8.6 - 0.3, 0, 8);
    const step = Math.floor(beat) + ease((beat % 1) * 3.4);
    act.y += cycle / 4 * Math.min(4, step);
    act.z += cycle / 4 * clamp(step - 4, 0, 4);
    stand(w, 1, 0, 1.6 + 0.35 * between(t, 0.45, 0.55), 0);
    act.lean.set(1.05, 0, 0.3 * Math.sin(t * cycle));
    act.legs.set(0.35, 0, 0.3);
    hands(w, 1.15, 0.12, -0.15, -1.15, 0.12, -0.15);
    act.nod.x = -0.95;
  },
  67(t) { // Broom Broom: bucks like a stubborn broomstick, then away.
    const w = hold(t, 0.1, 0.9), buck = Math.sin(clamp(t / 0.56, 0, 1) * cycle * 3);
    act.x += -0.42 * w - 0.5 * buck * (t < 0.56 ? 1 : 0);
    act.y += cycle * between(t, 0.52, 0.97);
    act.z += -0.75 * Math.sin(Math.PI * between(t, 0.52, 0.97));
    act.lift = 0.35 * w + 0.22 * buck * (t < 0.56 ? 1 : 0);
    stand(w, 0, 0, 0.75 + 0.12 * buck, -0.3);
    act.lean.x = 0.72;
    act.legs.set(0.95, 0, 0.45);
    hands(w, 0.12, 0.1, 1.35, -0.32, -0.42, 0.62);
    act.nod.x = -0.55;
  },
  68(t) { // Leaf Tornado: three spins below, the scout turns the other way.
    const w = hold(t, 0.12, 0.88), spin = ease(0.4 * t + 0.6 * ease(t));
    act.y += cycle * 3 * spin;
    act.z += 0.16 * Math.sin(t * cycle * 3) * w;
    stand(w, 1, 0, 0.98, 0);
    act.lean.set(0, -cycle * 2 * spin, 0.12 * Math.sin(t * cycle * 2));
    act.legs.set(0.05, 0, 0.2);
    hands(w, 1.1, 0.3, 0, -1.1, 0.3, 0);
  },
  69(t) { // Robot Dance: tick, tock, tick, and a roll that snaps shut.
    const w = hold(t, 0.08, 0.9), beat = clamp(t / 0.66, 0, 1) * 6;
    const tick = Math.floor(beat), snap = ease((beat % 1) * 4);
    const sway = tock(tick) + (tock(tick + 1) - tock(tick)) * snap;
    act.z += (t < 0.66 ? sway : 0) + cycle * between(t, 0.7, 0.97);
    act.y += (t < 0.66 ? 0.45 * sway : 0);
    stand(w, 0.8 * (1 - between(t, 0.64, 0.7)), 0, 0.72, 0);
    const up = tick % 2 ? snap : 1 - snap;
    hands(w, 0.85, 1.1 * up - 0.42, 0.25, -0.85, 0.68 - 1.1 * up, 0.25);
    act.lean.y = 0.5 * (up - 0.5);
    act.nod.y = 1.1 * (0.5 - up);
    act.legs.set(0, 0, 0.12);
  },
  70(t) { // Zoomies: round after her own tail, faster every time.
    const w = hold(t, 0.12, 0.9), dash = ease(Math.pow(clamp(t / 0.97, 0, 1), 1.7)), lap = cycle * 4 * dash;
    act.y += lap;
    act.x += -0.14 * w;
    act.z += (0.2 + 0.26 * dash) * w;
    act.lift = 0.18 * w * Math.sin(lap * 2);
    // The faster it goes, the further out she hangs, ears first.
    stand(w, 0, -0.35 - 0.2 * dash, 0.62, 0);
    act.lean.set(0.1, 0.25, 0.42 + 0.4 * dash);
    act.legs.set(-0.2, 0, 0.35);
    act.nod.set(-0.3 + 0.12 * Math.sin(t * cycle * 9), 0.35, 0.3 * Math.sin(t * cycle * 5));
    hands(w, 0.5, 0.25, 0.75, -1.05, 0.55 + 0.35 * Math.sin(t * cycle * 6), -0.2);
  },
  71(t) { // Belly Rub: over on her back, a good wriggle, and up again.
    const w = hold(t, 0.14, 0.88), itch = between(t, 0.3, 0.38) * (1 - between(t, 0.66, 0.74));
    const wriggle = itch * Math.sin(t * cycle * 5.5), paddle = Math.sin(t * cycle * 6);
    act.z += cycle / 2 * (between(t, 0.03, 0.36) + between(t, 0.68, 0.96)) + 0.36 * wriggle;
    act.y += 0.3 * wriggle;
    act.lift = 0.55 * w;
    stand(w, 0, 0, 0.68, -0.05);
    act.lean.set(-0.25, 0, -0.3 * wriggle);
    act.legs.set(-1.05, 0, 0.3);
    act.split = 0.5 * paddle * w;
    hands(w, 0.42, 0.3 + 0.42 * paddle, 0.85, -0.42, 0.3 - 0.42 * paddle, 0.85);
    act.nod.set(-0.2, 0, 0.35 * wriggle);
  },
};

// Grinds and wheelies are held, so ease the kart into them instead.
const grindTilt = { 40: [0, 0, 0], 41: [0, 1.4, 0], 42: [0.34, 0.5, -0.3], 43: [0.56, 0, 0] };
function balance(r, time, dt) {
  const tilt = r.tilt ??= { x: 0, y: 0, z: 0, rear: 0, arms: 0, lift: 0 };
  let x = 0, y = 0, z = 0, rear = 0, arms = 0;
  if (r.rail) {
    const [a, b, c] = grindTilt[r.rail.id], side = -r.rail.side;
    x = a;
    y = b * side;
    z = c * side + 0.05 * Math.sin(time * 11);
    arms = 1;
  } else if (r.manual) {
    // The longer the spring winds, the higher the nose and the bigger the
    // wobble.
    const wound = Math.min(1, r.manual / 36);
    x = -0.4 - 0.14 * wound - 0.035 * (1 + wound) * Math.sin(time * 14);
    z = 0.03 * wound * Math.sin(time * 23);
    rear = 1;
    arms = 0.8;
  } else if (Math.abs(tilt.x) + Math.abs(tilt.y) + Math.abs(tilt.z) + tilt.arms < 0.004) {
    r.tilt = null;
    return null;
  }
  tilt.x = damp(tilt.x, x, 16, dt);
  tilt.y = damp(tilt.y, y, 15, dt);
  tilt.z = damp(tilt.z, z, 16, dt);
  tilt.arms = damp(tilt.arms, arms, 13, dt);
  // Stand on the rail with the nose, not through it.
  tilt.lift = damp(tilt.lift, r.rail && x > 0 ? 0.9 * x : 0, 15, dt);
  tilt.rear = rear || damp(tilt.rear, 0, 12, dt);
  return tilt;
}

// What this kart is up to right now, or null for one on its four wheels.
export function trickPose(r, time, dt, shown = r) {
  const tilt = r.tilt || r.rail || r.manual ? balance(r, time, dt) : null;
  const flying = r.stunts?.length;
  if (!flying && !tilt && !r.grab && !r.release && !r.floating) return null;
  rest();
  let over = false;
  if (flying) {
    const spun = Math.min(shown.spun ?? r.spun, r.stunts.length);
    const i = Math.min(Math.floor(spun), r.stunts.length - 1), { id, own: special } = r.stunts[i];
    const u = spun - i;
    if (special) own[id](u);
    else {
      flip(r.stunts[i], u);
      over = boardFlips.has(id) && (u < 0.8 || boardFlips.has(r.stunts[i + 1]?.id));
      act.at.z = 0;
    }
  }
  r.floating = damp(r.floating || 0, over ? 1 : 0, over ? 17 : 15, dt);
  if (r.floating < 0.01) r.floating = 0;
  if (!act.body) hover(r.floating, time, r.id % 2 ? 1 : -1);
  if (r.grab) grab(r.grab, time);
  else if (r.release) {
    grab(r.release, time);
    if (time - r.release.end > 0.17) r.release = null;
  }
  if (tilt) {
    act.x += tilt.x;
    act.y += tilt.y;
    act.z += tilt.z;
    act.rear = tilt.rear;
    act.lift += tilt.lift;
    if (!act.body && tilt.arms > 0.01) {
      const sway = 0.34 * Math.sin(time * 7 + r.id), w = tilt.arms;
      act.body = w;
      act.at.set(0, r.rail ? 0.62 : 0.3, r.manual ? 0.3 : 0);
      // Over a sideways kart the driver still looks down the road.
      act.lean.set(r.manual ? 0.42 : 0.16, -0.72 * tilt.y, 0.5 * sway);
      act.nod.set(r.manual ? 0.1 : 0, -0.28 * tilt.y, 0);
      act.legs.set(-0.2, 0, 0.34);
      hands(w, 1.02, 0.42 + sway, 0.25, -1.02, 0.42 - sway, 0.25);
    }
  }
  return act;
}

const hipDrop = 0.99, armLength = 0.66;
const hip = new T.Vector3(), seat = new T.Vector3(), offset = new T.Vector3(), free = new T.Vector3();
const shoulder = new T.Vector3(), toward = new T.Vector3(), flat = new T.Vector3(1, 1, 1);
const turn = new T.Quaternion(), still = new T.Quaternion(), aim = new T.Quaternion(), kart = new T.Quaternion();
const euler = new T.Euler(0, 0, 0, "YXZ");
const forward = new T.Vector3(0, 0, 1);

const place = v => v.sub(hip).applyQuaternion(turn).add(hip).add(offset);

// Move the whole driver about the hips, then send the hands where they
// belong. Runs after the ordinary seat pose and ends exactly on it.
export function rideAlong(r, move) {
  const { rider, neckOffset } = r;
  if (!rider) return;
  if (!move?.body) {
    if (r.loose) sitDown(r);
    return;
  }
  r.loose = true;
  r.shoulder ??= Math.abs(r.arms[0].position.x);
  const w = move.body;
  seat.copy(r.neck).sub(neckOffset);
  hip.copy(seat);
  hip.y -= hipDrop;
  turn.setFromEuler(euler.set(move.lean.x, move.lean.y, move.lean.z));
  offset.copy(move.at);
  if (move.free) {
    // Hang in the air above the axles while the kart turns below.
    const { m } = r;
    kart.copy(m.quaternion).invert();
    free.copy(hip).multiply(m.scale).add(move.at);
    free.y += r.footing;
    free.sub(m.position).applyQuaternion(kart).divide(m.scale).sub(hip);
    offset.lerp(free, move.free / w);
    aim.copy(kart).multiply(turn);
    turn.slerp(aim, move.free / w);
  }
  offset.multiplyScalar(w);
  // The camera looks up a little to keep a high flyer's head in view.
  r.headroom = 1.6 * w * Math.max(0, move.at.y - 0.3);
  still.identity();
  turn.copy(still.slerp(turn, w));
  rider.position.copy(place(seat));
  rider.quaternion.copy(turn);
  place(r.head.position);
  aim.setFromEuler(euler.set(w * move.nod.x, w * move.nod.y, w * move.nod.z));
  r.head.quaternion.premultiply(aim).premultiply(turn);
  seat.copy(r.neck).sub(neckOffset);
  for (const arm of r.arms) {
    const left = arm.side > 0;
    const target = left ? move.left : move.right;
    arm.position.set(arm.side * r.shoulder, seat.y - 0.56, seat.z);
    shoulder.copy(place(arm.position));
    if (left ? move.gripLeft : move.gripRight) toward.copy(target).sub(shoulder);
    else toward.copy(target).applyQuaternion(turn);
    const length = clamp(toward.length() / armLength, 0.8, 2.3);
    aim.setFromUnitVectors(forward, toward.normalize());
    arm.quaternion.premultiply(turn).slerp(aim, Math.min(1, move.reach * 1.15));
    arm.scale.z += (length - arm.scale.z) * move.reach;
  }
  const out = w > 0.25 && move.at.y > 0.28;
  for (const leg of r.legs) {
    const { side } = leg;
    leg.visible = out;
    leg.position.set(side * 0.232, hip.y, seat.z);
    place(leg.position);
    euler.set(move.legs.x + side * move.split, 0, side * move.legs.z);
    leg.quaternion.copy(turn).multiply(aim.setFromEuler(euler));
    // Knees bend as far as the thighs come up.
    leg.shin.rotation.x = 0.15 + Math.max(0, -1.05 * euler.x);
  }
}
export function sitDown(r) {
  r.loose = false;
  r.headroom = 0;
  r.shoulder ??= Math.abs(r.arms[0].position.x);
  r.rider.position.copy(r.neck).sub(r.neckOffset);
  r.rider.rotation.set(0, 0, 0);
  for (const arm of r.arms) {
    arm.position.set(arm.side * r.shoulder, r.rider.position.y - 0.56, r.rider.position.z);
    arm.scale.z = 1;
  }
  for (const leg of r.legs) {
    leg.visible = r.onFoot;
    leg.position.set(leg.side * 0.232, 0.78, 0);
    leg.rotation.set(0, 0, 0);
    leg.shin.rotation.x = 0;
  }
}
