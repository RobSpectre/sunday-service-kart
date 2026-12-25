import { Quaternion, MathUtils } from "three";
import sheet from "./UnityClient/Assets/Resources/VictoryMoves.json" with { type: "json" };

// Shared with VictoryMove.cs. Seconds in the parade, degrees and centimetres.
// Left and right refer to the audience's view from in front of the kart.
// arm = spread out, raise, elbow bend       head = pitch, yaw, roll, height
// kart = pitch, roll, suspension travel     pet = out, up, roll, flap, joy %
const channels = ["left", "right", "head", "kart", "pet"];
const rad = Math.PI / 180;
const untilt = new Quaternion();

export function sampleVictory(id, age, pose = {}) {
  const clip = sheet.moves[id - 6];
  if (!clip) return null;
  const { duration, keys } = clip;
  const t = age % duration;
  let next = 1;
  while (next < keys.length && keys[next].t <= t) ++next;
  const a = keys[next - 1], b = keys[next] ?? keys[0];
  const weight = MathUtils.smoothstep(t, a.t, b.t || duration);
  for (const channel of channels) {
    const values = pose[channel] ??= [];
    const from = a[channel], to = b[channel];
    for (let i = 0; i < from.length; ++i) {
      // Gavin's buddy completes a full somersault. Settle upright at
      // the loop seam without rewinding all the way around.
      const end = channel === "pet" && i === 2 && !b.t ? 360 * Math.round(from[i] / 360) : to[i];
      values[i] = MathUtils.lerp(from[i], end, weight);
    }
  }
  return pose;
}

export function victoryLap(r) {
  const move = sampleVictory(r.id, r.parade, r.victory);
  if (!move) return false;
  r.victory = move; // The buddy takes its cues from the same frame.
  const { m, wheels, arms, head, neck } = r;
  const spring = r.winner ? 1 : .77;
  const lift = move.kart[2] * .01 * spring;
  m.position.set(0, .085 + lift, 0);
  m.rotation.set(move.kart[0] * rad * spring, 0, move.kart[1] * rad * spring, "YXZ");

  // The chassis rocks on the suspension. Keep the hubs on the original
  // axles in road space and spin the tyres around those fixed points.
  untilt.copy(m.quaternion).invert();
  for (const wheel of wheels) {
    const axle = wheel.userData.paradeAxle ??= wheel.position.clone();
    wheel.position.copy(axle);
    wheel.position.y -= lift;
    wheel.position.applyQuaternion(untilt);
    wheel.rotation.set(r.travel / axle.y, axle.z > 0 ? -.35 * r.turn : 0, 0, "YXZ");
    wheel.quaternion.premultiply(untilt);
  }

  // The browser has rigid sleeves. Aim at the midpoint of the desktop
  // elbow arc while retaining each original shoulder socket and reach.
  for (const arm of arms) {
    const side = Math.sign(arm.position.x);
    const cue = side < 0 ? move.left : move.right;
    arm.scale.z = 1;
    arm.rotation.set(-cue[1] * rad, side * cue[0] * rad, side * cue[2] * rad * .43, "YXZ");
  }
  const cue = move.head;
  head.position.copy(neck);
  head.position.y += cue[3] * .01;
  head.rotation.set(cue[0] * rad, cue[1] * rad, cue[2] * rad, "YXZ");
  return true;
}
