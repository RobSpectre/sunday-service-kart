import { MathUtils } from "three";
import { handling } from "./models.js";
import { advance } from "./routes.js";

// Each seat always has exactly one kart, either occupied or parked. Taking
// another kart passes the spare to its previous driver. The driver's score,
// controls, marker and HP stay with the seat, even during simultaneous swaps.
export function startKart(r) {
  r.driverHP = 100;
  r.timeoutUntil = r.safeUntil = r.swapUntil = 0;
  r.onFoot = false;
  r.kart = { id: r.id, hp: 100, repairUntil: 0 };
  r.recallAt = Infinity;
}

export function stopped(r) {
  return !r.driverHP || (!r.onFoot && !r.kart.hp);
}

function stop(r) {
  Object.assign(r, {
    edgeSide: 0, v: 0, lateral: 0, heading: 0, turn: 0, slide: 0,
    boost: 0, air: 0, height: 0, ramp: null, rail: null, sideHop: 0,
    level: 0, charge: 0, stunts: null, chain: 0, spin: 0, hopping: false,
    driftLanding: false, driftInput: 0, preloadDrift: false, turboEnd: 0,
    catchTime: 0, yaw: 0, arc: null, verticalSpeed: 0, impactSpeed: 0,
    draft: 0, acceleration: 0, sideForce: 0, bump: 0, braking: false, walking: false,
  });
}

export function splash(r, marker, time) {
  if (r.finished != null || stopped(r) || r.safeUntil > time) return false;
  r.driverHP = Math.max(0, r.driverHP - marker.driver);
  if (!r.onFoot) r.kart.hp = Math.max(0, r.kart.hp - marker.kart);
  if (!r.driverHP) r.timeoutUntil = time + 1.5;
  if (!r.onFoot && !r.kart.hp) r.kart.repairUntil = time + 1.25;
  if (stopped(r)) stop(r);
  return true;
}

function notice(r, message, time) {
  r.kartNote = message;
  r.noteUntil = time + 1.1;
}

function board(r, time) {
  stop(r);
  r.onFoot = false;
  r.recallAt = Infinity;
  r.topSpeed = handling[r.kart.id][0];
  r.swapUntil = time + 1;
  r.previousPose = null;
}

export function resetKart(r, time) {
  if (r.finished != null || !r.driverHP) return;
  if (r.onFoot) board(r, time);
  else stop(r);
  r.x = 0;
  notice(r, "Back on track!", time);
}

export function recover(r, time, cpu) {
  if (!r.kart.hp && time >= r.kart.repairUntil) {
    r.kart.hp = 100;
    if (!r.onFoot) {
      r.safeUntil = time + 1.5;
      notice(r, "Fresh paint!", time);
    }
  }
  if (!r.driverHP && time >= r.timeoutUntil) {
    r.driverHP = 100;
    r.safeUntil = time + 1.5;
    notice(r, "Back in play!", time);
  }
  if (r.onFoot && r.driverHP && (time >= r.recallAt || (cpu && !Number.isFinite(r.recallAt)))) {
    board(r, time);
    notice(r, "Spare kart!", time);
  }
}

const grounded = r => !r.air && !r.ramp && !r.rail;

export function nearbyKart(r, racers, time) {
  let best, distance = 6.5;
  for (const other of racers) {
    if (!other.kart.hp || other.finished != null) continue;
    if (!other.onFoot && (!grounded(other) || !other.driverHP ||
        other.swapUntil > time || other.safeUntil > time)) continue;
    const at = other.onFoot ? other.kart : other;
    if (at.cut !== r.cut) continue;
    const gap = Math.hypot((at.d - r.d) / (r.cut?.ratio || 1), at.x - r.x);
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
  r.x += r.x > 0 ? -2.5 : 2.5;
  r.previousPose = null;
}

export function switchKart(r, racers, time) {
  if (time < 0 || r.finished != null || !r.driverHP) return;
  if (!r.onFoot) {
    if (!grounded(r)) return notice(r, "Land first!", time);
    Object.assign(r.kart, { x: r.x, d: r.d, cut: r.cut });
    dismount(r);
    return;
  }
  if (r.swapUntil > time && r.recallAt !== Infinity) return;
  const other = nearbyKart(r, racers, time);
  if (!other) {
    // A child who walked out of reach can always call their spare.
    if (!r.kart.hp) return notice(r, "Repairing!", time);
    board(r, time);
    return notice(r, "Kart delivered!", time);
  }
  const occupied = !other.onFoot;
  const { x, d, cut } = occupied ? other : other.kart;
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
  Object.assign(r, { x, d, cut, v: speed });
  notice(r, other === r ? "Hop in!" : "Kart swap!", time);
}

// Walking never starts a ramp, charges a drift or bumps another player.
export function walk(r, route, dt, side, forward) {
  const norm = Math.max(1, Math.hypot(side, forward));
  const meters = 9 * dt / norm;
  r.x += side * meters;
  if (forward > 0) advance(route, r, meters * forward);
  else if (forward < 0) {
    r.d = Math.max(r.cut?.start ?? -18, r.d - meters * (r.cut?.ratio || 1));
  }
  const edge = r.cut ? 4 : 8;
  r.x = MathUtils.clamp(r.x, -edge, edge);
  r.travel += meters * Math.hypot(side, forward);
  r.heading = side * .68;
  r.walking = !!(side || forward);
}
