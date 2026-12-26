import { MathUtils } from "three";
import { handling } from "./models.js";
import { drivingFrame } from "./free-drive.js";
import { coatDose } from "./paint-coat.js";
import { gridDepth } from "./starting-grid.js";

// Each seat always has exactly one kart, either occupied or parked. Taking
// another kart passes the spare to its previous driver. The driver's score,
// controls, marker and HP stay with the seat, even during simultaneous swaps.
export function startKart(r) {
  r.driverHP = 100;
  r.timeoutUntil = r.safeUntil = r.swapUntil = 0;
  r.onFoot = false;
  r.aim = 0;
  r.ejection = null;
  r.returning = false;
  r.shield = 0;
  r.kart = { id: r.id, hp: 100, repairUntil: 0 };
  r.recallAt = Infinity;
  r.stains = [];
}

export function stopped(r) {
  return !!r.ejection || !r.driverHP || (!r.onFoot && !r.kart.hp);
}

function stop(r) {
  Object.assign(r, {
    edgeSide: 0, v: 0, lateral: 0, heading: 0, turn: 0, slide: 0, burstLeft: 0,
    boost: 0, air: 0, height: 0, ramp: null, rail: null, sideHop: 0,
    level: 0, charge: 0, stunts: null, chain: 0, spin: 0, hopping: false,
    driftLanding: false, driftInput: 0, preloadDrift: false, turboEnd: 0,
    catchTime: 0, yaw: 0, arc: null, verticalSpeed: 0, impactSpeed: 0,
    draft: 0, acceleration: 0, sideForce: 0, bump: 0, braking: false, walking: false,
    reverse: false, backing: false, swing: 0,
  });
}

function park(r) {
  Object.assign(r.kart, { x: r.x, d: r.d, cut: r.cut,
    exploring: r.exploring && { ...r.exploring } });
}

// Paint from a known racer also leaves a stain for paint-coat.js to draw.
// It never feeds back into the race.
export function stain(r, by, at, dose) {
  r.stains ??= [];
  if (r.stains.length === 8) r.stains.shift();
  r.stains.push({ paint: by.id, dose, at, kart: r.onFoot ? null : r.kart.id });
}

export function splash(r, marker, time, by, at) {
  if (r.finished != null || stopped(r) || r.safeUntil > time || r.shield > time) return false;
  if (by && at) stain(r, by, at, coatDose(marker.driver + marker.kart));
  r.driverHP = Math.max(0, r.driverHP - marker.driver);
  if (!r.onFoot) r.kart.hp = Math.max(0, r.kart.hp - marker.kart);
  if (!r.driverHP) r.timeoutUntil = time + 1.5;
  if (!r.onFoot && !r.kart.hp) r.kart.repairUntil = time + 1.25;
  if (stopped(r)) {
    const side = r.x === 0 ? (r.id % 2 ? 1 : -1) : -Math.sign(r.x);
    if (!r.onFoot) park(r);
    const speed = MathUtils.clamp(Math.abs(r.v) * .25, 8, 12);
    const back = r.d - (r.cut?.start ?? -gridDepth) > 13 * (r.cut?.ratio || 1);
    r.ejection = {
      start: time, flying: false, side, vx: side * 4.5, vd: back ? -speed : speed,
      vy: 15, pitch: 0, spin: back ? -6 : 6, bounced: false,
      // Two shoulders and two hips. Each joint has its own impulse and stop.
      joints: [9, -7, -6, 8].map(v => ({ angle: 0, v: v * side })),
    };
    r.returning = true;
    r.recallAt = Infinity;
    r.hit = 0;
    stop(r);
  }
  return true;
}

function notice(r, message, time) {
  r.kartNote = message;
  r.noteUntil = time + 1.1;
}

function board(r, time) {
  stop(r);
  r.onFoot = false;
  r.returning = false;
  r.recallAt = Infinity;
  r.topSpeed = handling[r.kart.id][0] * (r.classScale ?? 1);
  r.swapUntil = time + 1;
  r.previousPose = null;
}

export function resetKart(r, time) {
  if (r.finished != null || !r.driverHP || r.returning) return;
  if (r.onFoot) board(r, time);
  else stop(r);
  r.x = 0;
  notice(r, "Back on track!", time);
}

export function recover(r, time, cpu) {
  if (!r.kart.hp && time >= r.kart.repairUntil) {
    r.kart.hp = 100;
    if (!r.onFoot && !r.ejection) {
      r.safeUntil = time + 1.5;
      notice(r, "Fresh paint!", time);
    }
  }
  if (!r.driverHP && time >= r.timeoutUntil) {
    r.driverHP = 100;
    r.safeUntil = time + 1.5;
    notice(r, "Back in play!", time);
  }
  if (r.onFoot && !r.returning && r.driverHP && (time >= r.recallAt || (cpu && !Number.isFinite(r.recallAt)))) {
    board(r, time);
    notice(r, "Spare kart!", time);
  }
}

const grounded = r => !r.air && !r.ramp && !r.rail;

export function kartOffset(r, at = r.kart) {
  if (!r.exploring || !at.exploring)
    return [at.x - r.x, (at.d - r.d) / (r.cut?.ratio || 1)];
  const p = r.exploring, dx = at.exploring.x - p.x, dz = at.exploring.z - p.z;
  const c = Math.cos(p.yaw), s = Math.sin(p.yaw);
  return [dz * s - dx * c, dx * s + dz * c];
}

function offRoadStep(p, dx, distance) {
  const c = Math.cos(p.yaw), s = Math.sin(p.yaw);
  p.x += distance * s - dx * c;
  p.z += distance * c + dx * s;
}

export function nearbyKart(r, racers, time) {
  if (stopped(r)) return;
  let best, distance = r.returning ? 2.7 : 6.5;
  for (const other of racers) {
    if (other !== r && (r.returning || other.returning)) continue;
    if (!other.kart.hp || other.finished != null) continue;
    if (!other.onFoot && (!grounded(other) || !other.driverHP ||
        other.swapUntil > time || other.safeUntil > time)) continue;
    const at = other.onFoot ? other.kart : other;
    if (at.cut !== r.cut || !!at.exploring !== !!r.exploring) continue;
    const gap = Math.hypot(...kartOffset(r, at));
    if (gap < distance) {
      best = other;
      distance = gap;
    }
  }
  return best;
}

function dismount(r) {
  stop(r);
  r.onFoot = true;
  if (r.exploring) offRoadStep(r.exploring, 2.5, 0);
  else r.x += r.x > 0 ? -2.5 : 2.5;
  r.previousPose = null;
}

export function switchKart(r, racers, time) {
  if (time < 0 || r.finished != null || stopped(r)) return;
  if (!r.onFoot) {
    if (!grounded(r)) return notice(r, "Land first!", time);
    park(r);
    dismount(r);
    return;
  }
  if (r.swapUntil > time && r.recallAt !== Infinity) return;
  const other = nearbyKart(r, racers, time);
  if (!other) {
    if (r.returning) return notice(r, "Run to your kart!", time);
    // A child who walked out of reach can always call their spare.
    if (!r.kart.hp) return notice(r, "Repairing!", time);
    board(r, time);
    return notice(r, "Kart delivered!", time);
  }
  const occupied = !other.onFoot;
  const { x, d, cut, exploring } = occupied ? other : other.kart;
  const parked = exploring && { ...exploring };
  const speed = occupied ? other.v : 0;
  if (other !== r) {
    [r.kart, other.kart] = [other.kart, r.kart];
    if (occupied) {
      dismount(other);
      other.swapUntil = time + .65;
      other.recallAt = time + 1.5;
      notice(other, "Spare on its way!", time);
    }
  }
  board(r, time);
  Object.assign(r, { x, d, cut, v: speed, exploring: parked });
  notice(r, other === r ? "Hop in!" : "Kart swap!", time);
}

// Keep the parked kart reachable from either end of a shortcut. A driver
// thrown clear of a moving kart must not drift over the finish in midair.
function moveRunner(r, route, dx, distance) {
  if (r.exploring) return offRoadStep(r.exploring, dx, distance);
  const edge = r.cut ? 4 : Math.max(13, Math.abs(r.kart.x));
  r.x = MathUtils.clamp(r.x + dx, -edge, edge);
  const end = r.cut?.end ?? (r.returning ? route.length - .01 : Infinity);
  r.d = MathUtils.clamp(r.d + distance * (r.cut?.ratio || 1), r.cut?.start ?? -gridDepth, end);
}

// Fixed-step flight. The shell spins first, then the rider carries a separate
// impulse, rebounds once, and springs upright. No render-clock dependencies.
export function tumble(r, route, time, dt) {
  const e = r.ejection;
  if (!e || time - e.start < .32) return;
  if (!e.flying) {
    e.flying = r.onFoot = true;
    r.height = .65;
    r.previousPose = null;
  }
  const floor = drivingFrame(route, r).pos.y;
  moveRunner(r, route, e.vx * dt, e.vd * dt);
  e.vy -= 30 * dt;
  r.height += e.vy * dt + floor - drivingFrame(route, r).pos.y;
  e.pitch += e.spin * dt;
  for (const [i, joint] of e.joints.entries()) {
    const limit = i < 2 ? 1.65 : 1.1;
    joint.v -= (1.8 * joint.v + 12 * Math.sin(e.pitch + joint.angle)) * dt;
    joint.angle += joint.v * dt;
    if (Math.abs(joint.angle) > limit) {
      joint.angle = Math.sign(joint.angle) * limit;
      joint.v *= -.48;
    }
  }
  if (r.height > 0 || e.vy > 0) return;
  r.height = 0;
  if (!e.bounced) {
    e.bounced = true;
    e.vy *= -.26;
    e.vd *= .34;
    e.vx *= .34;
    e.spin *= -.35;
    for (const joint of e.joints) joint.v = -joint.angle * 10;
    return;
  }
  r.ejection = null;
  r.safeUntil = time + 1.5;
  notice(r, "Run to your kart!", time);
}

export function runBack(r, route, racers, time, dt) {
  const [dx, dd] = kartOffset(r);
  const gap = Math.hypot(dx, dd);
  if (gap < 1.6) return switchKart(r, racers, time);
  walk(r, route, dt, dx / gap, dd / gap);
}

// Walking never starts a ramp, charges a drift or bumps another player.
export function walk(r, route, dt, side, forward) {
  if (!r.onFoot || stopped(r)) return;
  const norm = Math.max(1, Math.hypot(side, forward));
  const meters = 9 * (r.sprint?.pace ?? 1) * dt / norm;
  moveRunner(r, route, side * meters, forward * meters);
  r.travel += meters * Math.hypot(side, forward);
  r.heading = 0;
  r.walking = !!(side || forward);
}
