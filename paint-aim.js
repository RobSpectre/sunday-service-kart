import { Vector3 } from "three";
import { drivingFrame } from "./free-drive.js";
import { paceScale, way } from "./dynamics.js";
import { stopped } from "./kart-party.js";
import { evading, sliding } from "./footwork.js";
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

// Where to point so that paint meets an aircraft on its way past.
const skyHeight = 1.9;
export function leadFlyer(owner, pos, target) {
  const { craft } = target, speed = owner.marker.speed, reach = speed * flightTime * 1.35;
  let x = craft.x - pos.x, z = craft.z - pos.z;
  const vx = Math.sin(craft.yaw) * craft.v, vz = Math.cos(craft.yaw) * craft.v;
  // The moment slow paint and a fast aircraft meet, or never.
  const dot = x * vx + z * vz, gap = x * x + z * z;
  const square = dot * dot + gap * (speed * speed - craft.v * craft.v);
  const t = square > 0 ? gap / (Math.sqrt(square) - dot) : -1;
  if (!(t > 0)) return null;
  x += vx * t;
  z += vz * t;
  const y = craft.y + craft.climb * t + skyHeight - pos.y, distance = speed * t;
  return distance > 2 && distance < reach && y < 1.5 * distance ? { x, y, z, distance } : null;
}
function aimedFlyer(racers, owner, pos, dir) {
  let best = .965, found = null;
  for (const r of racers) {
    if (!r.flying || !canTag(owner, r, 0, r.cut)) continue;
    const lead = leadFlyer(owner, pos, r);
    const facing = lead && (lead.x * dir.x + lead.z * dir.z) / lead.distance;
    if (!lead || facing < best) continue;
    best = facing;
    found = lead;
  }
  return found;
}

// Snapshot the shot at the trigger, including the particular balloon.
// Nothing here depends on a camera or changes when the owner moves.
export function paintLine(route, owner, offset = 0, racers = []) {
  const { pos, f, side } = drivingFrame(route, owner);
  const angle = owner.aim + offset;
  const dir = f.clone().multiplyScalar(Math.cos(angle)).addScaledVector(side, Math.sin(angle));
  const balloon = offset ? null : aimedBalloon(route, owner, pos, dir);
  const sky = !balloon && aimedFlyer(racers, owner, pos, dir);
  if (sky && !offset) dir.set(sky.x, 0, sky.z).normalize();
  // Paint leaves the hands of a leaping or sliding driver, then settles.
  const lift = !owner.onFoot ? 0 : sliding(owner) ? -.7 : owner.height || 0;
  return { origin: pos, dir, balloon, sky, lift,
    range: balloon?.distance ?? (sky ? sky.distance * 1.25 : owner.marker.speed * flightTime) };
}

export function paintPoint(route, line, distance, out) {
  const { origin, dir, balloon, sky, range } = line;
  const u = Math.min(1, distance / range);
  if (balloon) {
    const { station, x, from } = balloon;
    out.copy(route.frame(station.d - range * (1 - u), from + u * (x - from)).pos);
    out.y += 1.4 + 3.1 * u + 2.2 * u * (1 - u);
  } else if (sky) {
    out.copy(origin).addScaledVector(dir, Math.min(distance, range));
    out.y += 1.4 + (sky.y - 1.4) * distance / sky.distance;
  } else {
    out.copy(origin).addScaledVector(dir, Math.min(distance, range));
    out.y = paintHeight(route, out.x, out.z, distance, range, origin.y);
  }
  out.y += (line.lift ?? 0) * (1 - u) ** 2;
  return out;
}

// A kart already in the air is left alone until it has landed.
export function canTag(owner, target, time, cut = owner.cut) {
  return target !== owner && target.cut === cut && target.finished == null && !target.crash && !evading(target) &&
    !(target.shield > time || target.safeUntil > time || stopped(target) || target.height >= 2.5);
}

const skyPoint = new Vector3();
// How far along its line a shot meets a racer, or null for a miss.
function meets(route, r, line, start, end, width) {
  const { origin, dir } = line, at = drivingFrame(route, r).pos;
  const x = at.x - origin.x, z = at.z - origin.z;
  const d = Math.max(start, Math.min(end, x * dir.x + z * dir.z));
  return Math.hypot(x - d * dir.x, z - d * dir.z) <= width &&
    (!route.surface || Math.abs(surface(route, at.x, at.z, origin.y) - at.y) < 4) ? d : null;
}

// Which way a shot pushes whoever it meets, as seen from their bit of road.
export function shove(route, target, dir, by) {
  const { f, side } = drivingFrame(route, target);
  return { side: dir.dot(side), along: dir.dot(f), paint: by.id };
}

// Whoever just ducked or rolled out of the way of this shot.
export function whoDodged(route, racers, shot, start, end) {
  return racers.find(r => r.onFoot && evading(r) && r !== shot.owner && r.cut === shot.cut &&
    meets(route, r, shot.line, start, end, 1.1) != null);
}

// A computer driver on foot sees paint coming from a few steps away. Returns
// the side to roll to, away from the line of the shot.
export function incoming(route, r, shot) {
  if (r === shot.owner || r.cut !== shot.cut || shot.line.balloon) return 0;
  const ahead = Math.min(shot.line.range, shot.distance + 16);
  if (meets(route, r, shot.line, shot.distance, ahead, 1.6) == null) return 0;
  const { side } = drivingFrame(route, r);
  return side.dot(shot.line.dir) > 0 ? -1 : 1;
}

// The sight and each 60 Hz sweep test the same corridor and skip the
// same protected drivers. Use the branch at launch, even after boarding.
export function firstTag(route, racers, shot, time, start, end) {
  let nearest = Infinity, target;
  for (const r of racers) {
    if (r.flying) {
      // Paint has to meet an aircraft at its own height.
      const { craft } = r;
      if (!canTag(shot.owner, r, time, r.cut) || time < craft.dodgeUntil || time < craft.safeUntil || shot.tagged?.has(r)) continue;
      const { origin, dir } = shot.line;
      const d = Math.max(start, Math.min(end, (craft.x - origin.x) * dir.x + (craft.z - origin.z) * dir.z));
      paintPoint(route, shot.line, d, skyPoint);
      if (d < nearest && Math.hypot(skyPoint.x - craft.x, skyPoint.y - craft.y - skyHeight, skyPoint.z - craft.z) < 2.9) {
        nearest = d;
        target = r;
      }
      continue;
    }
    if (r.falling || shot.line.sky && end > 6 || !canTag(shot.owner, r, time, shot.cut) || shot.tagged?.has(r)) continue;
    const d = meets(route, r, shot.line, start, end, r.onFoot ? 1.1 : 2);
    if (d != null && d < nearest) {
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
    if (r.falling) continue;
    if (r.flying) {
      const lead = canTag(owner, r, time, r.cut) && leadFlyer(owner, pos, r);
      if (!lead) continue;
      const to = Math.atan2(lead.x * side.x + lead.z * side.z, lead.x * f.x + lead.z * f.z), off = Math.cos(to - angle);
      if (off < .94 || Math.sqrt(1 - Math.min(1, off * off)) / off >= error) continue;
      error = Math.sqrt(1 - Math.min(1, off * off)) / off;
      result = to;
      continue;
    }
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
