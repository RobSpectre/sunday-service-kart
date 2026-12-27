import { alignKart, way } from "./dynamics.js";
import { victoryLap } from "./victory.js";
import { rideAlong, trickPose } from "./trick-moves.js";
import * as T from "three";
const { clamp, damp } = T.MathUtils;
const pivot = new T.Vector3(), axle = new T.Vector3();
const pulse = (elapsed, span) =>
  Math.sin(Math.PI * clamp(elapsed / span, 0, 1));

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
  old.spun = r.spun;
  if (r.exploring) {
    old.exploring ??= {};
    old.exploring.y = undefined;
    Object.assign(old.exploring, r.exploring);
  } else old.exploring = null;
}

export function displayPose(r, fraction) {
  const current = r.shown ??= {};
  const old = r.previousPose;
  const from = !old || old.cut !== r.cut || !r.flying && ( Math.abs(old.d - r.d)>4 ||
    Math.abs(old.x - r.x)>1.5 || Math.abs(old.height - r.height)>2) ? r : old;
  const t = clamp(fraction, 0, 1);
  current.lag = (1 - t) / 60;
  current.d = T.MathUtils.lerp(from.d, r.d, t);
  current.x = T.MathUtils.lerp(from.x, r.x, t);
  current.height = T.MathUtils.lerp(from.height, r.height, t);
  current.travel = T.MathUtils.lerp(from.travel, r.travel, t);
  current.heading = T.MathUtils.lerp(from.heading, r.heading, t);
  current.spun = from.spun > r.spun ? r.spun : T.MathUtils.lerp(from.spun ?? 0, r.spun ?? 0, t);
  if (r.exploring) {
    const start = from.exploring || r.exploring;
    current.exploring ??= {};
    for (const key of ["x", "z"])
      current.exploring[key] = T.MathUtils.lerp(start[key], r.exploring[key], t);
    const { y } = r.exploring;
    current.exploring.y = y == null ? undefined : T.MathUtils.lerp(start.y ?? y, y, t);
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

const up = new T.Vector3(0, 1, 0);

// Follow a kart that is backing up by turning the view half a circle, at a
// steady rate and always the same way round. Everything the camera reads is
// then relative to where the kart is going.
export function travelView(state, r, ground, dt) {
  const goal = r.backing ? Math.PI : 0;
  const turn = state.turn ??= goal;
  const most = 6.4 * dt;
  state.turn += clamp((goal - turn) * (1 - Math.exp(-9 * dt)), -most, most);
  if (Math.abs(goal - state.turn) < .002) state.turn = goal;
  const facing = Math.cos(state.turn);
  if (!state.turn) return { ...ground, facing };
  return { ...ground, facing, grade: ground.grade * facing,
    f: ground.f.clone().applyAxisAngle(up, state.turn),
    side: ground.side.clone().applyAxisAngle(up, state.turn) };
}

// The road a little way ahead, as seen in that same view.
export function lookAhead(state, r, ground, route, shown = r) {
  if (r.exploring) return ground;
  const ahead = route.frame(shown.d + (ground.facing < 0 ? -1 : 1) * Math.min(26, r.v * .5), shown.x, r.cut);
  return { grade: ahead.grade * ground.facing,
    f: state.turn ? ahead.f.clone().applyAxisAngle(up, state.turn) : ahead.f };
}

// Whether a rival this far along the course can be in the picture. Off the
// racing line the view may point anywhere, so keep both ways.
export function inView(r, gap, facing, rear, behind = -3.3) {
  if (r.exploring) return Math.abs(gap) < 135;
  const ahead = gap * (rear ? -1 : 1) * Math.sign(facing);
  return ahead >= (r.onFoot || Math.abs(facing) < .99 ? -12 : behind) && ahead < 135;
}

// Trail the kart's speed. The boom stretches as it pulls away and closes up
// under braking, and the lens widens towards top speed.
export function trailSpeed(state, r, dt) {
  const speed = r.onFoot ? 0 : Math.min(1.15, r.v / 78);
  state.speed = damp(state.speed ?? speed, speed, 4.2, dt);
  state.stretch = clamp((speed - state.speed) * 5.6, -.95, 1.3) + state.speed * .5;
  return state.speed;
}

// A soft, underdamped spring. Short substeps stay stable at any frame rate.
export function spring(r, key, target, stiffness, damping, dt) {
  const s = (r.springs ??= {})[key] ??= { at: 0, rate: 0 };
  for (let left = Math.min(dt, .1); left > 0; left -= .008) {
    const h = Math.min(left, .008);
    s.rate += ((target - s.at) * stiffness - s.rate * damping) * h;
    s.at += s.rate * h;
  }
  return s.at;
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
  const yaw = shown.heading || 0;
  const lean = clamp(0.58 * r.turn + 0.65 * r.yaw, -1, 1);
  const slip = 0.74 * r.yaw;
  alignKart(
    base,
    typeof ground === "number" ? { yaw: ground } : ground,
    yaw + slip,
  );
  if (r.parade != null && victoryLap(r)) return;
  const settle =
    landing >= 0 && landing < 0.46
      ? Math.sin(landing * 25) *
        Math.exp(-landing * 8) *
        Math.min(1.4, (r.impactSpeed ?? 0) / 15)
      : 0;
  // Weight moves back under power, forward on the brakes and out of a turn.
  const roll = clamp(
    0.12 * r.yaw * way(r) -
      0.04 * r.turn * way(r) * speed -
      0.06 * Math.tanh((r.sideForce || 0) / 45) +
      (r.bump || 0),
    -0.27,
    0.27,
  );
  const acceleration = way(r) * (r.acceleration ?? 0);
  r.pitch = spring(r, "pitch", r.air ? 0 : clamp(-acceleration * 0.0024, -0.085, 0.1), 190, 11.5, dt);
  r.bank = spring(r, "bank", roll, 190, 12.5, dt);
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
    0,
    -r.bank + sideKick,
    "YXZ",
  );
  const center = (r.kart?.id ?? r.id) === 0 ? 1.48 : 1.22;
  pivot.set(0, center, 0);
  // Off its wheels or on foot there is no trick to draw. crash-view.js and
  // foot-poses.js take it from here.
  const riding = !r.crash && !r.ejection && !r.onFoot;
  if (!riding) {
    r.tilt = null;
    r.floating = 0;
  }
  const move = riding ? trickPose(r, time, dt, shown) : null;
  if (move) {
    m.rotation.x += move.x;
    m.rotation.y += move.y;
    m.rotation.z += move.z;
    // A wheelie turns about the back axle, everything else about the middle.
    const back = r.wheels.at(-1);
    if (move.rear && back) pivot.lerp(axle.copy(back.position).setX(0).multiply(m.scale), move.rear);
  }
  const pivotY = pivot.y, pivotZ = pivot.z;
  r.footing = shown.height + 0.085 + (move?.lift ?? 0);
  pivot.applyEuler(m.rotation);
  m.position.set(
    -pivot.x + 0.22 * r.yaw,
    r.footing +
      pivotY -
      pivot.y -
      0.104 * settle +
      0.17 * launch,
    pivotZ - pivot.z,
  );
  r.wheels.forEach((w) => {
    // In a slide the front wheels point where the kart is going.
    const steering = w.position.z > 0 ? -0.35 * r.turn * way(r) + 0.61 * r.yaw : 0;
    w.rotation.set(shown.travel / (w.position.y * m.scale.y), steering, 0, "YXZ");
  });
  const wave =
    time < 0
      ? Math.min(1, -time * 3) * (0.5 + 0.5 * Math.sin(time * 6 + r.id))
      : 0;
  const parade =
    r.parade == null ? 0 : 0.54 + 0.46 * Math.sin(r.parade * 5 + r.id);
  const joy = Math.max(cheer, wave, hang, parade);
  const side = r.id % 2 ? 1 : -1;
  for (const arm of r.arms) {
    const s = arm.side;
    const raised =
      s === side
        ? joy
        : Math.max(
            hang,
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
    0.05 * Math.sin(beat) - 0.19 * r.thrust - 0.25 * joy,
    -0.52 * lean +
      side * glance +
      0.18 * Math.sin(beat * 0.58),
    0.23 * lean +
      0.17 * joy * Math.sin(beat * 1.7) +
      0.05 * r.thrust * Math.sin(beat * 4),
  );
  r.thrust = damp(r.thrust, boosting ? 1 : 0, 12, dt);
  rideAlong(r, move);
}
