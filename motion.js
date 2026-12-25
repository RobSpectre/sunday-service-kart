import { alignKart } from "./dynamics.js";
import { victoryLap } from "./victory.js";
import * as T from "three";
const { clamp, damp } = T.MathUtils;
const cycle = Math.PI * 2;
const pivot = new T.Vector3();
const pulse = (elapsed, span) =>
  Math.sin(Math.PI * clamp(elapsed / span, 0, 1));
const ease = (t) => t * t * (3 - 2 * t);

// Physics runs at 60 Hz. Interpolate only presentation coordinates so a
// 90/120/144 Hz screen gets a new camera and kart pose on every refresh.
// Distances, pickups, contact and record times always use the exact tick.
export function rememberPose(r) {
  const old = r.previousPose ??= {};
  old.d = r.d;
  old.x = r.x;
  old.cut = r.cut;
  old.height = r.height;
  old.travel = r.travel;
  old.heading = r.heading;
  if (r.exploring) {
    old.exploring ??= {};
    Object.assign(old.exploring, r.exploring);
  } else old.exploring = null;
}

export function displayPose(r, fraction) {
  const current = r.shown ??= {};
  const old = r.previousPose;
  const from = !old || old.cut !== r.cut || Math.abs(old.d - r.d)>4 ||
    Math.abs(old.x - r.x)>1.5 || Math.abs(old.height - r.height)>2 ? r : old;
  const t = clamp(fraction, 0, 1);
  current.d = T.MathUtils.lerp(from.d, r.d, t);
  current.x = T.MathUtils.lerp(from.x, r.x, t);
  current.height = T.MathUtils.lerp(from.height, r.height, t);
  current.travel = T.MathUtils.lerp(from.travel, r.travel, t);
  current.heading = T.MathUtils.lerp(from.heading, r.heading, t);
  if (r.exploring) {
    const start = from.exploring || r.exploring;
    current.exploring ??= {};
    for (const key of ["x", "z"])
      current.exploring[key] = T.MathUtils.lerp(start[key], r.exploring[key], t);
    // Against traffic, +π and -π point the same way. Interpolate across
    // that seam without swinging the kart and camera through a full turn.
    const delta = r.exploring.yaw - start.yaw;
    current.exploring.yaw = start.yaw + Math.atan2(Math.sin(delta), Math.cos(delta)) * t;
  } else current.exploring = null;
  return current;
}

// Follow the kart's ground frame, even when facing against traffic. A
// reset can put the old spring on the opposite side of the new heading.
// Never blend antipodal vectors, and apply manual rear view separately.
export function chaseDirection(heading, f, dt) {
  if (heading.dot(f) <= 0 || !dt) return heading.copy(f);
  return heading.lerp(f, 1 - Math.exp(-11 * dt)).normalize();
}

// Keep the rolling centre above the chassis. The shadow and chase camera
// deliberately stay on the travel axis while the kart rotates around it.
export function pose(r, time, dt, ground, shown = r) {
  const { m, head, base } = r;
  const speed = Math.min(1, r.v / 36);
  const boosting = time >= 0 && r.boost > time;
  const beat = time * 6 + r.id * 1.9;
  const landing = time - (r.landed ?? -10);
  const cheer = r.finished != null && r.parade == null
    ? .76 + .24 * Math.sin((time - r.finished) * 8)
    : pulse(time - (r.cheer ?? -10), 0.86);
  // Keep rider gestures and chassis tilt in phase with the actual arc
  // even when an uphill ramp brings the ground up sooner.
  const airtime = r.air ? time - r.jump + r.air : 0;
  const hang = r.air && !r.hopping ? pulse(time - r.jump, airtime) : 0;
  const crash = r.hit > time && time >= 0;
  if (crash && r.hit !== r.seenHit) {
    r.seenHit = r.hit;
    r.spinOut = time;
  }
  const impact = crash ? clamp((time - r.spinOut) / 0.74, 0, 1) : 0;
  const stun = Math.sin(impact * Math.PI);
  const yaw = shown.heading || 0;
  const lean = clamp(0.58 * r.turn + 0.65 * r.yaw, -1, 1);
  const slip = 0.74 * r.yaw;
  alignKart(
    base,
    typeof ground === "number" ? { yaw: ground } : ground,
    yaw + slip,
  );
  if (r.parade != null && victoryLap(r)) return;
  const hopKick =
    r.hopping && r.spin
      ? pulse(time - r.spin, Math.min(0.18, time - r.spin + r.air))
      : 0;
  const settle =
    landing >= 0 && landing < 0.46
      ? Math.sin(landing * 25) *
        Math.exp(-landing * 8) *
        Math.min(1.4, (r.impactSpeed ?? 0) / 15)
      : 0;
  const roll = clamp(
    0.14 * r.yaw -
      0.065 * r.turn -
      0.037 * Math.tanh((r.sideForce || 0) / 45) +
      (r.bump || 0),
    -0.27,
    0.27,
  );
  const acceleration = r.acceleration ?? 0;
  r.pitch = damp(
    r.pitch || 0,
    clamp(-acceleration * 0.00165, -0.072, 0.08),
    10,
    dt,
  );
  r.bank = damp(r.bank || 0, roll, 13, dt);
  const sideKick =
    r.air && r.sideHop ? 0.22 * r.sideHop * pulse(time - r.jump, airtime) : 0;
  const pitch = r.ramp
    ? -0.15
    : r.air && !r.hopping
      ? -clamp((r.verticalSpeed ?? 0) * 0.017, -0.26, 0.26) *
        Math.min(1, r.air * 7)
      : r.pitch;
  const launch = r.launch != null ? pulse(time - r.launch, 0.55) : 0;
  const rev = r.armed && time < 0 ? 0.014 * Math.sin(time * 62) : 0;
  m.rotation.set(
    pitch + 0.048 * settle - 0.09 * launch + rev,
    cycle * ease(impact),
    -r.bank + sideKick + hopKick * 0.5 + 0.28 * stun,
    "YXZ",
  );
  if (r.stunts)
    for (const s of r.stunts) {
      const t = clamp((time - s.start) / s.duration, 0, 1);
      m.rotation[s.axis] += cycle * ease(t) * s.sign;
    }
  const center = (r.kart?.id ?? r.id) === 0 ? 1.48 : 1.22;
  pivot.set(0, center, 0).applyEuler(m.rotation);
  m.position.set(
    -pivot.x + 0.22 * r.yaw,
    shown.height +
      center +
      0.085 -
      pivot.y -
      0.104 * settle +
      0.34 * stun +
      0.17 * launch,
    -pivot.z,
  );
  r.wheels.forEach((w) => {
    const steering = w.position.z > 0 ? -0.35 * r.turn + 0.61 * r.yaw : 0;
    w.rotation.set(shown.travel / (w.position.y * m.scale.y), steering, 0, "YXZ");
  });
  const wave =
    time < 0
      ? Math.min(1, -time * 3) * (0.5 + 0.5 * Math.sin(time * 6 + r.id))
      : 0;
  const parade =
    r.parade == null ? 0 : 0.54 + 0.46 * Math.sin(r.parade * 5 + r.id);
  const joy = Math.max(cheer, wave, hang, stun, parade);
  const side = r.id % 2 ? 1 : -1;
  for (const arm of r.arms) {
    const s = Math.sign(arm.position.x);
    const raised =
      s === side
        ? joy
        : Math.max(
            hang,
            stun,
            r.winner ? 0.82 + 0.18 * Math.cos(r.parade * 7) : 0,
          );
    arm.rotation.set(
      -0.92 * raised + 0.23 * s * lean,
      s * raised * (1.29 + 0.25 * Math.sin(beat * 2)),
      -s * 0.22 * lean,
      "YXZ",
    );
    arm.scale.z = 1 + raised * 0.84;
  }
  const glance =
    r.parade != null
      ? 0.32 * Math.sin(r.parade * 3 + r.id)
      : time < 0
        ? wave * 1.12
        : cheer * 1.92;
  head.position.copy(r.neck);
  head.position.x += -0.13 * lean + 0.11 * side * glance;
  head.position.y +=
    0.025 * Math.sin(beat) +
    0.035 * speed * Math.sin(beat * 2.3) +
    0.17 * joy -
    0.17 * settle;
  head.rotation.set(
    0.05 * Math.sin(beat) - 0.19 * r.thrust + 0.29 * stun - 0.25 * joy,
    -0.52 * lean +
      side * glance +
      0.18 * Math.sin(beat * 0.58) +
      0.42 * Math.sin(impact * cycle * 2) * stun,
    0.23 * lean +
      0.17 * joy * Math.sin(beat * 1.7) +
      0.05 * r.thrust * Math.sin(beat * 4),
  );
  r.thrust = damp(r.thrust, boosting ? 1 : 0, 12, dt);
}
