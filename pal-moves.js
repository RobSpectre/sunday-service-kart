import { Euler, MathUtils, Quaternion, Vector3 } from "three";
import { pawRadius } from "./high-five.js";

// Timing for the trackside pals and the driver's arm. Everything is read
// from the race clock and the kart's progress, so a replay, a rewind and
// each split view arrive at the same pose. PalMoves.cs follows this file.
export const palSize = 1.28;
export const podium = 0.86 * palSize;
export const hitStop = 0.05;
export const encore = 1.35;
const { smoothstep, lerp, degToRad: rad } = MathUtils;
const joints = { lead: 0, side: 1, up: 2, yaw: 3, pitch: 4, roll: 5, squash: 6,
  head: 7, inner: 10, outer: 13, kick: 16 };
const width = 17;

const blend = (a, b, u) => a.map((v, i) => lerp(v, b[i], u));

function idle(time, index) {
  const p = Array(width).fill(0), wave = Math.sin(time * 7.4 + index);
  p[joints.up] = 0.05 * Math.abs(Math.sin(time * 3.1 + index));
  p[joints.roll] = 3.4 * Math.sin(time * 2.1 + index * 2);
  p[joints.head + 1] = -3;
  p[joints.head + 2] = 5 * Math.sin(time * 2.1 + index * 2 + 0.7);
  p[joints.inner] = 142;
  p[joints.inner + 2] = 18 + 24 * wave;
  p[joints.outer] = 34 + 5 * Math.sin(time * 2.1);
  p[joints.outer + 2] = 26;
  return p;
}

// Catmull-Rom through uneven keys keeps a leap moving at its key poses.
function sample(keys, t) {
  const stride = width + 1, last = keys.length / stride - 1;
  let i = 0;
  while (i < last - 1 && t >= keys[(i + 1) * stride]) i++;
  const at = (k, c) => keys[k * stride + c];
  const a = at(i, 0), b = at(i + 1, 0), h = b - a;
  const u = Math.min(1, Math.max(0, (t - a) / h));
  const slope = (k, c) => k === 0 || k === last ? 0
    : (at(k + 1, c) - at(k - 1, c)) / (at(k + 1, 0) - at(k - 1, 0));
  const pose = Array(width);
  for (let c = 1; c <= width; c++) {
    const p = at(i, c), q = at(i + 1, c), w = u * u * (3 - 2 * u);
    pose[c - 1] = p + (q - p) * w +
      h * u * (1 - u) * ((1 - u) * slope(i, c) - u * slope(i + 1, c));
  }
  return pose;
}

// `reach` is how much of the hand's position comes from the meeting point.
// `air` moves the pivot from the feet to the middle of the body.
export function palPose(move, index, { time, gap, speed, hit, close, rear }) {
  if (hit >= 0 && !rear) {
    const age = Math.max(0, hit - hitStop);
    const pose = sample(move.cheer, age);
    return { pose, reach: 1 - smoothstep(age, 0.02, 0.24), air: smoothstep(age, 0, 0.16) };
  }
  const left = gap / Math.max(18, speed);
  if (left < 0) {
    const age = -left;
    if (hit >= 0) {
      // In the mirror, the pal is still bouncing on the podium.
      const pose = [...move.ready];
      pose[joints.yaw] = -172;
      pose[joints.up] = 0.7 * Math.abs(Math.sin(time * 7));
      return { pose, reach: 0, air: 0 };
    }
    // A miss turns to watch the kart go, with a kind shrug.
    const pose = blend(move.miss, move.shrug, smoothstep(age, 0.28, 0.6));
    const wobble = Math.exp(-age * 2.4) * Math.sin(age * 15);
    pose[joints.roll] += 13 * wobble;
    pose[joints.head + 2] -= 9 * wobble;
    return { pose: blend(pose, idle(time, index), smoothstep(age, 1.5, 2)), reach: 0, air: 0 };
  }
  let pose = blend(idle(time, index), move.ready, smoothstep(-left, -1.55, -1.2));
  if (left < 1.55) pose[joints.up] *= Math.abs(Math.sin((1.55 - left) * 9.2));
  pose = blend(pose, move.wind, smoothstep(-left, -0.62, -0.34));
  const swing = smoothstep(-left, -0.24, 0);
  return { pose: blend(pose, close ? move.reach : move.miss, swing), reach: close ? swing : 0, air: 0 };
}

const turn = new Euler(), spin = new Quaternion(), bend = new Quaternion();
const armTurn = new Quaternion(), size = new Vector3();
export function bodyTurn(pose, out) {
  return out.setFromEuler(turn.set(rad(pose[4]), rad(pose[3]), rad(pose[5]), "YXZ"));
}
export function bodySize(pose, out) {
  const squash = pose[joints.squash], wide = 1 - squash * 0.45;
  return out.set(wide, 1 + squash, wide).multiplyScalar(palSize);
}
export function armTurns(pose, inner, upper, fore) {
  const j = inner ? joints.inner : joints.outer, side = inner ? -1 : 1;
  upper.setFromEuler(turn.set(rad(-pose[j + 1]), 0, rad(side * pose[j]), "YXZ"));
  fore.setFromEuler(turn.set(0, 0, rad(side * pose[j + 2]), "YXZ"));
}

// The palm's place in the pal's own space, before the body is moved.
export function palm(pose, shoulder, out) {
  armTurns(pose, true, armTurn, bend);
  out.set(0, -0.7, 0.1).applyQuaternion(bend);
  out.y -= 0.46;
  out.applyQuaternion(armTurn);
  out.x += shoulder[0];
  out.y += shoulder[1];
  out.z += shoulder[2];
  return out.multiply(bodySize(pose, size)).applyQuaternion(bodyTurn(pose, spin));
}

// Tip the arm to the height of the glove, so the pal stays on its feet.
export function aimPalm(pose, shoulder, height, reach) {
  const lean = rad(pose[5]), x = shoulder[0] * palSize, y = shoulder[1] * palSize;
  const drop = (podium + x * Math.sin(lean) + y * Math.cos(lean) - height) / (1.16 * palSize);
  const angle = Math.acos(Math.max(-0.75, Math.min(0.85, drop))) * 180 / Math.PI + pose[5];
  pose[joints.inner] = lerp(pose[joints.inner], angle, reach);
}

// The driver's arm is raised for a pal on that side, stops at the slap,
// then recoils and pumps once. `side` is the pal's side of the road.
const rest = { side: 0, reach: 0 };
export function driverFive(r, time) {
  const age = time - r.fiveAt;
  if (age >= 0 && age < 0.95) {
    const pal = r.pals[r.palIndex - 1];
    if (!pal) return rest;
    const t = Math.max(0, age - hitStop);
    const pump = smoothstep(t, 0.13, 0.3);
    return { side: Math.sign(pal.x), reach: 1 - smoothstep(t, 0.55, 0.88),
      out: lerp(84 + 46 * Math.sin(Math.PI * smoothstep(t, 0, 0.26)), 76, pump),
      up: lerp(40, 50 + 11 * Math.sin(t * 26), pump) };
  }
  const pal = r.pals?.[r.palIndex];
  if (!pal || r.cut || r.finished != null || r.d > pal.d ||
      Math.abs(r.x - pal.x) > pawRadius + 0.5) return rest;
  const left = (pal.d - r.d) / Math.max(18, r.v);
  const reach = smoothstep(-left, -0.52, -0.2);
  return { side: Math.sign(pal.x), reach, out: 84 - 26 * Math.sin(Math.PI * smoothstep(-left, -0.4, 0)), up: 40 };
}

export function fiveKick(camera, r, time) {
  const age = time - r.fiveAt;
  if (!(age >= 0 && age < 0.5)) return;
  const side = Math.sign(r.pals[r.palIndex - 1]?.x ?? 0);
  const shake = Math.exp(-age * 9) * Math.sin(age * 38 + 0.6);
  camera.rotateZ(side * 0.021 * shake);
  camera.rotateX(0.010 * shake);
}
