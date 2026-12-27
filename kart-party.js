import { MathUtils } from "three";
import { handling } from "./models.js";
import { onMap } from "./free-drive.js";
import { afoot, evading, footSpeed, rampHeight, sliding, stepFeet } from "./footwork.js";
import { coatDose } from "./paint-coat.js";
import { gridDepth } from "./starting-grid.js";
import { footPaint } from "./paint-markers.js";
import { dropTricks } from "./tricks.js";
import { driverStep, hangOn, jolt, notice, shellStep, standing, throwDriver, throwShell } from "./crash.js";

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
    boost: 0, load: 0, air: 0, height: 0, ramp: null, rail: null, sideHop: 0,
    level: 0, charge: 0, hopping: false,
    driftLanding: false, driftInput: 0, preloadDrift: false, turboEnd: 0,
    catchTime: 0, yaw: 0, arc: null, verticalSpeed: 0, impactSpeed: 0,
    draft: 0, acceleration: 0, sideForce: 0, bump: 0, braking: false, walking: false,
    reverse: false, backing: false, swing: 0, foot: null,
    crash: null, spill: null, rock: null,
  });
  dropTricks(r);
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

// Paint hurts, and it shoves. The push is the way the shot was flying, as
// seen from the road.
export function splash(r, marker, time, by, at, push = {}) {
  // Paint on an aircraft counts against the aircraft. See aircraft.js.
  if (r.flying || r.falling) return false;
  if (r.finished != null || stopped(r) || r.safeUntil > time || r.shield > time || r.crash || evading(r)) return false;
  if (by && at) stain(r, by, at, coatDose(marker.driver + marker.kart));
  r.driverHP = Math.max(0, r.driverHP - (r.onFoot ? footPaint(marker) : marker.driver));
  if (!r.onFoot) r.kart.hp = Math.max(0, r.kart.hp - marker.kart);
  if (!r.driverHP) r.timeoutUntil = time + 1.5;
  if (!r.onFoot && !r.kart.hp) r.kart.repairUntil = time + 1.25;
  if (!stopped(r)) {
    if (!r.onFoot) jolt(r, marker, time, push);
    return true;
  }
  const side = r.x === 0 ? (r.id % 2 ? 1 : -1) : -Math.sign(r.x);
  // Out of a moving kart the driver goes the same way but not as far, so the
  // kart is a short run ahead. On foot it's a tumble backwards.
  const { onFoot, height } = r, pace = Math.abs(r.v) * .1;
  const speed = onFoot ? -8 : r.reverse ? -MathUtils.clamp(pace * 2, 8, 12) : MathUtils.clamp(pace, 2, 5.5);
  if (!onFoot) {
    park(r);
    throwShell(r, time, push);
  }
  r.ejection = throwDriver(r, time, side, speed);
  if (onFoot) letGo(r);
  r.returning = true;
  r.recallAt = Infinity;
  stop(r);
  // Caught in mid-leap, the tumble starts from there.
  if (onFoot) r.height = height;
  return true;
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

// A pilot comes down by parachute right into the seat, and rolls off.
export function landInKart(r, d, x, speed, message, time) {
  r.kart.hp ||= 100;
  board(r, time);
  Object.assign(r, { d, x, cut: null, exploring: null, v: speed, safeUntil: time + 1.5 });
  notice(r, message, time);
}

export function resetKart(r, time) {
  if (r.finished != null || !r.driverHP || r.returning || r.crash) return;
  if (r.onFoot) board(r, time);
  else stop(r);
  r.x = 0;
  notice(r, "Back on track!", time);
}

// Seconds to run back in, on top of the safe moment after the landing.
const longWay = 4.5;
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
  // Nobody runs about for the rest of the race, looking for their kart.
  if (afoot(r) && r.returning && !r.ejection && r.driverHP && time > r.safeUntil + longWay) {
    r.returning = false;
    r.recallAt = time;
  }
  if (afoot(r) && !r.returning && r.driverHP && (time >= r.recallAt || (cpu && !Number.isFinite(r.recallAt)))) {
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

export function nearbyKart(r, racers, time, reach = 6.5) {
  if (stopped(r)) return;
  let best, distance = r.returning ? Math.min(2.7, reach) : reach;
  for (const other of racers) {
    if (other !== r && (r.returning || other.returning)) continue;
    if (!other.kart.hp || other.finished != null) continue;
    if (!other.onFoot && (!grounded(other) || !other.driverHP ||
        other.swapUntil > time || other.safeUntil > time)) continue;
    const at = other.onFoot ? other.kart : other;
    // Nobody climbs into a kart that is still rolling over.
    if (at.crash) continue;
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

export function hopOut(r) {
  park(r);
  dismount(r);
}

export function switchKart(r, racers, time) {
  if (time < 0 || r.finished != null || stopped(r)) return;
  if (!r.onFoot) {
    if (!grounded(r)) return notice(r, "Land first!", time);
    hopOut(r);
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

// Feet first through the door. Nobody has to press a button for that.
const doorway = 1.9;
export function slideAboard(r, racers, time) {
  if (!sliding(r) || r.swapUntil > time && r.recallAt !== Infinity) return false;
  if (!nearbyKart(r, racers, time, doorway)) return false;
  switchKart(r, racers, time);
  if (r.onFoot) return false;
  if (r.kartNote === "Hop in!") notice(r, "Slid right in!", time);
  return true;
}

// Nobody on foot steps off a bridge or wades into a river. Anyone already
// standing there can still walk out.
const deck = 8.2;
function overWater(r, route, x, d) {
  if (Math.abs(x) <= deck || r.cut || !(route.wet || route.onDeck)) return false;
  d = route.wrap(d);
  if (route.onDeck?.(d)) return true;
  if (!route.wet) return false;
  const { pos } = route.frame(d, x);
  return route.wet(pos.x, pos.z);
}

// Keep the parked kart reachable from either end of a shortcut. A driver
// thrown clear of a moving kart must not drift over the finish in midair.
// A computer driver leaves the line to its kart as well.
function moveRunner(r, route, dx, distance) {
  if (r.exploring) {
    const p = r.exploring, { x, z } = p, wet = route.wet?.(x, z);
    offRoadStep(p, dx, distance);
    if (route.point && !onMap(route, p.x, p.z) || !wet && route.wet?.(p.x, p.z)) Object.assign(p, { x, z });
    return;
  }
  const edge = r.cut ? 4 : Math.max(13, Math.abs(r.kart.x));
  const next = MathUtils.clamp(r.x + dx, -edge, edge);
  if (overWater(r, route, next, r.d + distance)) {
    // Follow the bank round to the bridge.
    const inward = r.x - Math.sign(r.x) * Math.min(Math.abs(distance), Math.max(0, Math.abs(r.x) - deck));
    const stuck = overWater(r, route, r.x, r.d);
    if (!overWater(r, route, inward, r.d + distance)) r.x = inward;
    else {
      if (stuck || !overWater(r, route, inward, r.d)) r.x = inward;
      return;
    }
  } else r.x = next;
  const end = r.cut?.end ?? (r.returning || r.cpu ? route.length - .01 : Infinity);
  r.d = MathUtils.clamp(r.d + distance * (r.cut?.ratio || 1), r.cut?.start ?? -gridDepth, end);
}

function letGo(r) {
  r.ejection.flying = r.onFoot = true;
  r.previousPose = null;
}

// The driver hangs on for the first moment of the roll, then flies clear.
// The empty kart carries on by itself and is stepped here as well.
export function tumble(r, route, time, dt) {
  const e = r.ejection;
  if (r.kart.crash) shellStep(route, r, time, dt);
  if (!e) return;
  if (!e.flying) {
    r.x = r.kart.x;
    r.d = r.kart.d;
    if (time - e.start < hangOn) return;
    // Close to a hoop or the line, and out in a field, the kart stays put.
    // Fall behind it.
    const along = r.exploring ? 0 : r.kart.crash.along;
    e.vd = Math.min(e.vd, along < 3 ? -6 : along * .5);
    letGo(r);
  }
  moveRunner(r, route, e.vx * dt, e.vd * dt);
  const done = driverStep(e, time, dt);
  r.height = Math.max(0, e.y - standing);
  if (!done) return;
  r.ejection = null;
  r.height = 0;
  r.safeUntil = time + 1.5;
  notice(r, "Run to your kart!", time);
}

// Full pace all the way, with a slide through the door from close by.
// With steering help, gas alone is enough to find the way back. The kart is
// not always straight ahead, and a small child holds nothing else.
export const ledBack = (r, forward, side) => r.returning && r.assisted !== false && forward > 0 && !side;
export function runBack(r, route, racers, time, dt) {
  const [dx, dd] = kartOffset(r);
  const gap = Math.hypot(dx, dd);
  if (gap < 1.6) return switchKart(r, racers, time);
  const dive = r.id % 2 && gap > 3 && gap < 5.5 && footSpeed(r) > 11;
  walk(r, route, dt, dx / gap, dd / gap, dive ? 6 : 0);
}

// Everything on foot goes through here. Never charges a drift or bumps
// another player. The action holds this tick's presses, as from a gamepad.
export function walk(r, route, dt, side, forward, action = 0, held = false) {
  if (!afoot(r) || stopped(r)) return;
  const [across, along] = stepFeet(r, dt, side, forward, action, held, rampHeight(r, route));
  moveRunner(r, route, across, along);
  r.travel += Math.hypot(across, along);
  r.heading = 0;
  r.walking = !!(side || forward);
}
