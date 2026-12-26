import { Vector3 } from "three";
import { drivingFrame } from "./free-drive.js";
import { paceScale, way } from "./dynamics.js";
import { stopped } from "./kart-party.js";
import { aimAtBalloon, balloonLane, POP, popRange } from "./block-party.js";

export const flightTime = .85;
const surface = (route, x, z, level) => route.surface?.(x, z, level) ?? route.height(x, z);
export const paintHeight = (route, x, z, distance, range, level) =>
  surface(route, x, z, level) + 1.4 + .75 * Math.sin(Math.PI * Math.min(1, distance / range));

// A balloon is elevated and can be around a bend. Its lane alone isn't
// the direction from a blaster on the shoulder.
export function balloonTargets(route, r) {
  const station = r.nextStation;
  if (station?.type !== POP || r.cut || r.exploring || r.finished != null ||
      station.d <= r.d || station.d - r.d > popRange) return [];
  return [0,1,2].map(slot => {
    const x = balloonLane(slot);
    const pos = route.frame(station.d, x).pos;
    pos.y += 4.5;
    return { station, slot, pos, x, from:r.x, distance:station.d - r.d };
  });
}

function aimedBalloon(route, owner, origin, dir) {
  // Keep straight-ahead lane assist for keyboard-only play.
  if (!owner.aim) return aimAtBalloon(owner);
  let best = 2, hit = null;
  for (const candidate of balloonTargets(route, owner)) {
    const dx = candidate.pos.x - origin.x, dz = candidate.pos.z - origin.z;
    const miss = Math.abs(dx * dir.z - dz * dir.x);
    if (dx * dir.x + dz * dir.z > 0 && miss < best) {
      best = miss;
      hit = candidate;
    }
  }
  return hit;
}

// Snapshot the shot at the trigger, including the particular balloon.
// Nothing here depends on a camera or changes when the owner moves.
export function paintLine(route, owner, offset = 0) {
  const { pos, f, side } = drivingFrame(route, owner);
  const angle = owner.aim + offset;
  const dir = f.clone().multiplyScalar(Math.cos(angle)).addScaledVector(side, Math.sin(angle));
  const balloon = offset ? null : aimedBalloon(route, owner, pos, dir);
  return { origin: pos, dir, balloon, range: balloon?.distance ?? owner.marker.speed * flightTime };
}

export function paintPoint(route, line, distance, out) {
  const { origin, dir, balloon, range } = line;
  const u = Math.min(1, distance / range);
  if (balloon) {
    const { station, x, from } = balloon;
    out.copy(route.frame(station.d - range * (1 - u), from + u * (x - from)).pos);
    out.y += 1.4 + 3.1 * u + 2.2 * u * (1 - u);
  } else {
    out.copy(origin).addScaledVector(dir, Math.min(distance, range));
    out.y = paintHeight(route, out.x, out.z, distance, range, origin.y);
  }
  return out;
}

export function canTag(owner, target, time, cut = owner.cut) {
  return target !== owner && target.cut === cut && target.finished == null &&
    !(target.shield > time || target.safeUntil > time || stopped(target) || target.height >= 2.5);
}

// The sight and each 60 Hz sweep test the same corridor and skip the
// same protected drivers. Use the branch at launch, even after boarding.
export function firstTag(route, racers, shot, time, start, end) {
  const { origin, dir } = shot.line;
  let nearest = Infinity, target;
  for (const r of racers) {
    if (!canTag(shot.owner, r, time, shot.cut) || shot.tagged?.has(r)) continue;
    const at = drivingFrame(route, r).pos;
    const x = at.x - origin.x, z = at.z - origin.z;
    const d = Math.max(start, Math.min(end, x * dir.x + z * dir.z));
    if (d < nearest && Math.hypot(x - d * dir.x, z - d * dir.z) <= (r.onFoot ? 1.1 : 2) &&
        (!route.surface || Math.abs(surface(route, at.x, at.z, origin.y) - at.y) < 4)) {
      nearest = d;
      target = r;
    }
  }
  return target && { target, distance: nearest };
}

// SimRounds.Intercept in the horizontal plane. Browser paint follows the
// terrain. The assisted heading goes through the same input as manual aim.
export function stickLead(route, owner, racers, time, angle) {
  const { pos, f, side } = drivingFrame(route, owner);
  const speed = owner.marker.speed;
  let error = Infinity, result = angle;
  for (const r of racers) {
    if (!canTag(owner, r, time)) continue;
    const frame = drivingFrame(route, r);
    if (route.surface && Math.abs(surface(route, frame.pos.x, frame.pos.z, pos.y) - frame.pos.y) > 4) continue;
    const gap = frame.pos.sub(pos);
    gap.y = 0;
    const x = gap.dot(side), z = gap.dot(f);
    const along = x * Math.sin(angle) + z * Math.cos(angle);
    const across = Math.abs(x * Math.cos(angle) - z * Math.sin(angle));
    if (along <= 0 || across > .95 + .035 * along || across / along >= error) continue;
    const velocity = new Vector3().copy(frame.f).multiplyScalar(way(r) * r.v * paceScale * (r.run ?? 1))
      .addScaledVector(frame.side, (r.lateral || 0) * paceScale);
    const dot = gap.dot(velocity);
    const square = dot * dot + gap.lengthSq() * (speed * speed - velocity.lengthSq());
    if (square <= 0) continue;
    const t = gap.lengthSq() / (Math.sqrt(square) - dot);
    if (!(t > 0 && t <= flightTime)) continue;
    gap.addScaledVector(velocity, t);
    const lead = Math.atan2(gap.dot(side), gap.dot(f));
    if (Math.cos(lead - angle) < .9) continue;
    error = across / along;
    result = lead;
  }
  return result;
}
