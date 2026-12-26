import * as T from "three";
import { paceScale, hopDuration, launchArc, integrateArc, way } from "./dynamics.js";
const thresholds = [0.13, 0.43, 0.78, 1.18];
// Even a first spark from a slow approach should carry through the exit.
const duration = [0, 0.84, 1.08, 1.54, 2.12];
const overdrive = [0, 9, 13, 16.5, 20];
const damp = T.MathUtils.damp;
// Fraction of the 0.18.1 automatic correction. Driver input keeps its full range.
const assistStrength = 0.30;
export function driftMeter(charge) {
  const step = thresholds.findIndex((n) => charge < n);
  if (step < 0) return 1;
  const prev = thresholds[step - 1] || 0;
  return (step + (charge - prev) / (thresholds[step] - prev)) / 4;
}
// Turbo targets were tuned around a 39 m/s kart. Faster cars keep the
// same extra speed above their own limiter.
export function turboSpeed(r, target) {
  return Math.max(39, r.topSpeed ?? 0) + (target - 39) * (r.classScale ?? 1);
}
export function boost(r, time, target, duration, kick = 0) {
  const speed = turboSpeed(r, target);
  // A small initial kick, then sustained thrust in the physics step.
  const impulse = Math.min(speed, r.v + kick + 1.2 + 0.22 * (target - 39));
  if (!r.braking) r.v = Math.max(r.v, impulse);
  r.boosts ??= [];
  if (r.boost <= time) r.boosts.length = 0;
  r.boosts.push({ speed, until: time + duration });
  r.boost = Math.max(r.boost, time + duration);
  refreshBoost(r, time);
}
// Overlapping boosts keep their own expiry times, even in a magnet chain.
function refreshBoost(r, time) {
  r.boostSpeed = 0;
  for (let i = r.boosts.length - 1; i >= 0; i--) {
    const effect = r.boosts[i];
    if (effect.until <= time) r.boosts.splice(i, 1);
    else r.boostSpeed = Math.max(r.boostSpeed, effect.speed);
  }
}
function onGrass(r) {
  if (r.exploring) return !r.exploring.paved;
  return Math.abs(r.x) > (r.cut ? 3.35 : 6.65);
}
export function hop(r, time, side = 0) {
  if (
    time < 0 ||
    r.air > 0 ||
    r.ramp ||
    r.rail ||
    r.hit > time ||
    r.hopping ||
    r.slide
  )
    return false;
  r.sideHop = side;
  r.hopFromGrass = onGrass(r);
  r.hopReward = r.v >= 7 && time >= (r.nextHopReward ?? 0);
  r.hopPhase = 0;
  r.driftInput = 0;
  const roll = side !== 0 && r.boost > time && r.v >= 7;
  launchArc(r, time, true, roll);
  if (roll) {
    // Use the direction captured on this jump, even while the wheel is
    // unwinding from a turn. A boosted hop alone grants no extra turbo.
    r.stunts = [{ axis: "z", sign: -Math.sign(side), start: time + 0.03, duration: r.air - 0.06 }];
    r.trickName = "Barrel roll";
  }
  return true;
}
// A hop from pavement can clear the verge without taking a speed penalty.
export function speedLimit(r, time, top, grass, cpu = false, j = 0) {
  if (r.boost > time && r.boosts?.length > 1) refreshBoost(r, time);
  if (r.shield > time) return turboSpeed(r, 57);
  if (r.hit > time) return 11;
  if (r.rail) return turboSpeed(r, 46);
  if ((!r.air || (r.hopping && r.hopFromGrass)) && onGrass(r)) return grass;
  const rolling = cpu
    ? Math.min(top, r.pace + 1.3 * Math.sin(time * 0.66 + j))
    : top;
  const charged = r.slide && !cpu ? top + 1.4 * r.level : rolling;
  return r.boost > time ? Math.max(charged, r.boostSpeed) : charged;
}

export function updateDrift(r, time, dt, held, dir, bend, beep, pressure = 1) {
  const landed = r.driftLanding;
  r.driftLanding = false;
  // Remember the last steering nudge just before touchdown. A downhill
  // landing may occur a few frames later than the driver expects.
  r.preloadDrift = !!(held && r.hopping && r.hit <= time);
  if (r.preloadDrift && dir) {
    r.driftInput = dir;
    r.inputUntil = time + 0.14;
  }
  if (!held || time > r.inputUntil) r.driftInput = 0;
  const canSlide =
    !r.ramp &&
    !r.rail &&
    r.hit <= time &&
    r.v >= 7 &&
    !r.air &&
    !r.hopping &&
    Math.abs(r.x) <= (r.cut ? 3.95 : 7.55);
  if (!held || !canSlide) {
    if (!held && canSlide && r.slide && r.level && !(r.level === 1 && r.turboEnd > time)) {
      const n = r.level;
      r.turboLevel = n;
      r.turboStart = time;
      r.catchTime = 0.32;
      r.turboEnd = time + duration[n];
      // Keep the exit punch even on a slow hairpin, without snapping to top
      // speed. Leave the remaining acceleration to the normal driveline.
      boost(r, time, 39 + overdrive[n], duration[n], 0.75 * n);
      beep(660 + n * 105, 0.24);
    }
    r.slide = r.charge = r.level = 0;
  } else {
    if (landed) r.slide = dir || r.driftInput || 0;
    if (r.slide) {
      const corner = Math.max(0, r.slide * bend);
      const into = dir * r.slide * pressure;
      const control = T.MathUtils.clamp(Math.max(into * 4, corner * 40), 0, 1) *
        (0.91 + 0.09 * into);
      r.charge += dt * control * (1 + Math.min(0.65, corner * 4.5));
      const level = thresholds.filter((n) => n <= r.charge).length;
      if (level > r.level) beep([0, 523, 659, 784, 1046][level], 0.135);
      r.level = level;
    }
  }
  if (landed) r.driftInput = 0;
  const angle = r.slide
    ? r.slide * 0.8 + 0.2 * dir * pressure
    : r.preloadDrift
      ? (dir || r.driftInput) * 0.38 * (r.hopPhase || 0)
      : 0;
  r.yaw = damp(r.yaw, angle, r.slide ? 16 : 18, dt);
}

// Integrate heading relative to the local road tangent, then resolve actual
// tyre velocity separately. Residual alignment helps on bends but steering,
// traction and momentum determine the line, including distance around an apex.
export function steerKart(
  r,
  dt,
  dir,
  bend,
  steer,
  braking = false,
  assisted = false,
  pressure = 1,
) {
  if (r.reverse) {
    // Backing up is the same road seen the other way. Steer in that frame,
    // so left is always the left of where the kart is going.
    mirror(r);
    steerTravel(r, dt, dir, bend, steer, braking, assisted, pressure);
    mirror(r);
  } else steerTravel(r, dt, dir, bend, steer, braking, assisted, pressure);
}

function mirror(r) {
  for (const key of ["x", "lateral", "edgeSide", "cross", "bump", "sideForce"])
    if (r[key]) r[key] *= -1;
}

// Velocity trails the nose. The tyres give way as the gap between them
// grows, and take hold again progressively.
export const tyreGrip = (v, slip) =>
  (16 - 3 * Math.min(1, v / 70)) * (1 - 0.3 * Math.min(1, Math.abs(slip) / 12));

function steerTravel(r, dt, dir, bend, steer, braking, assisted, pressure) {
  const clamp = T.MathUtils.clamp;
  const speed = Math.min(1, r.v / 7);
  const sliding = !!r.slide,
    airborne = r.air && !r.hopping;
  // Manual racers can drive through either verge. Leave rails, ramps and
  // the kid-friendly steering guide on the normal racing line.
  const free = r.assisted === false && !assisted && !r.ramp && !r.rail;
  const limit = free ? Infinity : r.cut ? 4 : 8.2;
  // After contact let the kart slide along the barrier. Suppress only a
  // held input into that barrier, never the player's escape steering.
  if (r.edgeSide && (dir !== r.edgeSide || r.x * r.edgeSide < limit - 1.2))
    r.edgeSide = 0;
  if (r.edgeSide) dir = 0;
  const opposite = sliding && dir === -r.slide;
  // The wheel takes a moment to wind on, longer at speed. A change of lock
  // or letting go still answers sooner than turning in.
  const grounded = !sliding && !airborne && !r.hopping && !r.catchTime;
  const reverse = grounded && dir * (r.lateral || 0) < 0;
  const pace = Math.min(1, r.v / 70);
  const response = reverse ? 54 : grounded ? (dir ? 21 - 6 * pace : 27) : opposite ? 26 : 19;
  r.turn = damp(r.turn, dir * pressure, response, dt);
  r.catchTime = Math.max(0, (r.catchTime || 0) - dt);
  const gripSpeed = Math.min(r.v, 42);
  const turnRate = steer * 0.175 * speed * (braking ? 1.2 : 1);
  const align = dir ? 4.25 : grounded ? 15 : 8;
  const curveRate = clamp(bend / 5, -0.08, 0.08) * gripSpeed;
  const loss = sliding ? 0.18 : r.catchTime ? 0.22 : airborne ? 0.54 :
    assisted ? 0.48 - assistStrength * (0.48 - 0.16) : 0.48;
  const maxAngle = Math.atan2(steer * 1.19, Math.max(10, gripSpeed));
  const damping = opposite ? 14 : sliding ? 10 : r.catchTime ? 10 : align;
  const input = sliding
    ? (opposite ? 1.42 : 0.66) * r.turn + 0.11 * r.slide
    : r.turn;
  const rate = input * turnRate - curveRate * loss;
  // Settle faster without increasing steering lock. Under assist, map
  // partial stick deflection to a precise line instead of saturating early.
  const desired = grounded && assisted
    ? maxAngle * r.turn * (.72 + .23 * pressure) * speed * (braking ? 1.14 : 1) - curveRate * loss / damping
    : rate / damping;
  r.heading = clamp(
    damp(r.heading || 0, desired, reverse ? 28 : grounded && dir ? 12 : damping, dt),
    -maxAngle,
    maxAngle,
  );
  if (r.rail) {
    r.heading = r.lateral = 0;
    return;
  }
  let target = gripSpeed * Math.sin(r.heading);
  // The hop already supplies a sideways impulse. Ease its steering into
  // the drift instead of adding a second lane change on touchdown.
  if (r.hopping && r.sideHop * target > 0)
    target *= r.preloadDrift ? 0.16 : 0.52;
  if (sliding || r.preloadDrift || r.catchTime > 0) {
    const margin = (r.cut ? 3.14 : 6.24) - Math.abs(r.x);
    if (target * r.x > 0) target *= clamp(margin / (r.cut ? 1.5 : 2.3), 0, 1);
    if (margin < 0) target += Math.sign(r.x) * margin * 5;
  }
  // A boosted 200cc jump can span the next corner. Keep the guide active
  // through that landing and let the wheel respond sooner in the air.
  if (assisted && (!airborne || r.cc === 200) && !r.sideHop) {
    // Blend only the verge correction. Never pull the kart into a lane
    // or add a shove when the player is already steering back in.
    const margin = (r.cut ? 3.15 : 5.88) - Math.abs(r.x);
    if (target * r.x > 0) {
      const taper = clamp(margin / (r.cut ? .85 : 1.25), 0, 1);
      // Leave room to steer past the old guide line. At the very edge of
      // the pavement, run out of outward grip before hitting the barrier.
      const edge = clamp(1 + margin / (r.cut ? .2 : .32), 0, 1);
      target *= (1 - assistStrength) * edge + assistStrength * taper;
    }
    if (margin < .15 && dir * r.x >= 0)
      target -= assistStrength * Math.sign(r.x) * (.15 - margin) * (2.1 + clamp(-margin, 0, 1) * 2.4);
  }
  if (r.edgeSide) {
    const depth = Math.max(0, r.x * r.edgeSide - (limit - 0.56));
    target = r.edgeSide * Math.min(target * r.edgeSide, -Math.min(gripSpeed * 0.24, depth * 7));
  }
  const traction = grounded ? (reverse ? 30 : tyreGrip(r.v, target - (r.lateral || 0))) : opposite
    ? 22
    : airborne
      ? (r.cc === 200 ? 7 : 3.8)
      : sliding
        ? 12
        : r.catchTime
          ? 19
          : 12;
  const previous = r.lateral || 0;
  const camber = r.air || !r.v ? 0 : -9.81 * (r.cross || 0);
  r.lateral = damp(previous, target, traction, dt) + dt * camber;
  r.sideForce = (r.lateral - previous) / dt + curveRate * gripSpeed;
  r.x += r.lateral * dt * paceScale;
  if (r.hopping && r.sideHop) {
    // Integrate a single arc even when the terrain rises/falls away.
    // Re-evaluating this from predicted time to contact can add lateral
    // distance twice on a downhill hop.
    const phase = r.hopPhase || 0;
    const next = (r.hopPhase = Math.min(1, phase + dt / (r.arc?.span ?? hopDuration)));
    const edge = r.preloadDrift ? (r.cut ? 3.18 : 6.26) : limit - 0.9;
    const room = clamp((edge - r.x * r.sideHop) / 2.4, 0, 1);
    const travel = r.preloadDrift ? 0.92 + 0.48 * pressure : 1.85;
    r.x +=
      r.sideHop *
      room *
      travel *
      (Math.cos(phase * Math.PI) - Math.cos(next * Math.PI));
  }
  if (Math.abs(r.x) > limit) {
    const wall = Math.sign(r.x);
    r.x = wall * (limit - 0.04);
    if (r.lateral * wall > 0) {
      if (Math.abs(r.lateral) > 4 && r.edgeSide !== wall) {
        r.bump = -wall * 0.22;
        r.v *= 0.97;
      }
      r.edgeSide = wall;
      r.lateral = -wall * Math.min(3.5, Math.abs(r.lateral) * 0.42);
      r.heading = -wall * Math.min(0.14, Math.abs(r.heading) * 0.35);
      if (r.turn * wall > 0) r.turn = 0;
    }
  }
}

export function progressSpeed(r, bend) {
  if (r.rail) return r.v * paceScale * (r.run ?? 1);
  const forward = Math.sqrt(
    Math.max(0.36 * r.v * r.v, r.v * r.v - r.lateral * r.lateral),
  );
  const radiusFactor = T.MathUtils.clamp(1 - (way(r) * r.x * bend) / 5, 0.78, 1.24);
  return (forward * paceScale * (r.run ?? 1)) / radiusFactor;
}

export function takeoff(r, time) {
  launchArc(r, time, false);
  r.rail = null;
  r.spin = 0;
  r.ramp = null;
  r.chain = 0;
  r.hopping = false;
}
// All input devices and multiplayer peers resolve jump in the same state.
export function jump(r, time, side = 0, brake = false) {
  if (time < 0 || r.hit > time) return false;
  if (!r.rail && !r.air && !r.ramp) return hop(r, time, side);
  const move = brake ? "Flip" : side ? "Roll" : "360";
  if (r.ramp) {
    // A press on the lip belongs to the launch, even one tick before takeoff.
    r.ramp.move = move;
    r.ramp.side = side;
    return true;
  }
  return perform(r, time, move, side);
}
export function jumpPrompt(r, time) {
  if (r.rail || r.ramp) return "Launch · Space";
  if (r.slide) return "Release!";
  if (!r.air) return "Hop · Space";
  if (canPerform(r, time)) return r.chain ? "Chain · Space" : "Trick · Space";
  return r.chain ? "Nice!" : "Landing";
}
function canPerform(r, time) {
  if (r.hopping) return r.air >= 0.11 && !r.chain;
  if (!r.chain) return r.air > 0.36;
  return r.chain < 3 && time - r.lastTrick > 0.105 && r.air > 0.2;
}
// Schedule each stunt around its own axis. Stop the rotations just before
// touchdown so a late third input still lands on all four tyres.
export function perform(r, time, move = "360", side = 0) {
  if (r.rail) takeoff(r, time);
  if (!canPerform(r, time)) return false;
  if (r.hopping) {
    r.chain = 1;
    r.spin = time;
    return true;
  }
  if (!r.chain) {
    r.stunts = [];
    r.spin = time;
  }
  const used = (axis) => r.stunts.some((s) => s.axis === axis);
  const pick = move === "Flip" ? "x" : move === "Roll" ? "z" : "y";
  const axis = [pick, "x", "y", "z"].find((k) => !used(k));
  const end = time + r.air - 0.035;
  const start = Math.min(
    end - 0.165,
    Math.max(time, r.jump + 0.03 + r.chain * 0.22),
  );
  r.stunts.push({
    axis,
    start,
    duration: Math.min(end - start, [0.54, 0.43, 0.33][r.chain]),
    sign: axis === "x" ? -1 : (side || r.turn) > 0 ? -1 : 1,
  });
  r.chain++;
  r.lastTrick = time;
  r.trickName = { x: "Backflip", y: "360°", z: "Barrel roll" }[axis];
  return true;
}
export function flight(r, time, player, say) {
  integrateArc(r, time);
  if (r.air <= 0) {
    if (r.chain && r.hit <= time && (!r.hopping || r.hopReward)) {
      if (r.hopping) r.nextHopReward = time + 1;
      const n = r.hopping ? 0 : r.chain;
      boost(r, time, 40 + 3 * n, [0.21, 0.39, 0.65, 0.96][n]);
      if (player)
        say(
          ["Kick boost!", "Trick boost!", "Double boost!", "Triple boost!"][n],
          870 + n * 100,
        );
    }
    if (r.chain && !r.hopping) r.cheer = time;
    r.sideHop = 0;
    r.landed = time;
    r.driftLanding = r.hit <= time;
    r.stunts = null;
    r.air = 0;
    r.hopping = false;
    r.spin = 0;
    r.height = 0;
    r.chain = 0;
  }
}
export { exhaust } from "./particles.js";
