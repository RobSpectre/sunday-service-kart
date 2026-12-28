import { MathUtils } from "three";
import { paceScale } from "./dynamics.js";
import { clock } from "./championship.js";
import { finishLane } from "./starting-grid.js";

const celebration = 2.5;
export const raceLaps = 3;
export const raceDistance = r => (r.completedDistance ?? 0) + r.d;

// Preserve seat indices for split screens. Only a completed race supplies
// a score to the star book, crown check or personal best.
export function raceScore(r) {
  if (r.finished == null) return { id: r.id, time: null, dnf: true };
  return { id: r.id, time: r.finished, dnf: false, stars: r.stars,
    mask: r.starMask, highFives: r.highFives, tags: r.tags };
}

// count is the immutable grid seat, including after a kart swap. Exact
// photo ties must compare the same way in every camera and on every peer.
export function ranking(a, b) {
  if (a.finished != null || b.finished != null)
    return (a.finished ?? Infinity) - (b.finished ?? Infinity) || a.count - b.count;
  return raceDistance(b) - raceDistance(a) || a.count - b.count;
}

export function nextLap(r, crossing, length) {
  r.lap = (r.lap ?? 1) + 1;
  r.d -= length;
  r.completedDistance = (r.lap - 1) * length;
  if (r.previousPose) r.previousPose.d -= length;
  r.lapNoticeUntil = crossing + 1.6;
  r.nextStation = r.stations?.[0];
  r.palIndex = 0;
}

// Test the actual movement in this tick, after all boarding and recalls.
// Both ends of an official shortcut are upstream of the line.
export function crossFlag(r, old, oldX, length, time, dt, deadline = Infinity) {
  if (r.finished != null || r.cut || r.exploring ||
      old >= length || r.d < length || r.d <= old) return false;
  const fraction = (length - old) / (r.d - old);
  if (Math.abs(MathUtils.lerp(oldX, r.x, fraction)) > 8 || r.d - old > 4) {
    // Don't pass the line on a teleport or outside the arch. The next
    // ordinary step under the arch can finish without a recall.
    r.d = old;
    return false;
  }
  const crossing = Math.max(0, time - (1 - fraction) * dt);
  if (crossing > deadline) return false;
  const elapsed=crossing-(r.lapStartedAt??0);
  if(elapsed>0)r.bestLap=Math.min(r.bestLap??Infinity,elapsed);
  r.lapStartedAt=crossing;
  // Keep course geometry, contacts and shortcuts in local metres. Only
  // validated crossings add to the driver's race distance, even on foot.
  if ((r.lap ?? 1) < raceLaps) {
    nextLap(r, crossing, length);
    return false;
  }
  r.finished = r.cheer = crossing;
  r.reverse = r.backing = false;
  r.slide = r.charge = r.level = r.boost = r.turboEnd = r.draft = 0;
  r.braking = false;
  return true;
}

// Finishers keep rolling beyond the arch, clear of collisions and pickups.
// Keep the actual speed and lane at the line, then ease into formation.
export function rollOut(r, dt) {
  const damp = MathUtils.damp;
  const lane = finishLane(r.count);
  r.v = damp(r.v, r.onFoot ? 9 : 24, 1.6, dt);
  r.travel += r.v * dt * paceScale;
  r.d += r.v * dt * paceScale;
  r.lateral = damp(r.lateral, MathUtils.clamp((lane - r.x) * 1.8, -5, 5), 8, dt);
  r.x += r.lateral * dt * paceScale;
  r.turn = r.lateral / 6;
  r.heading = damp(r.heading, Math.atan2(r.lateral, r.v), 9, dt);
  r.yaw = damp(r.yaw, 0, 8, dt);
  r.sideForce = r.bump = r.acceleration = 0;
  if (r.onFoot) r.walking = true;
}

export function finishClock() {
  let deadline = Infinity, end = Infinity;
  return {
    get deadline() { return deadline; },
    get end() { return end; },
    update(racers, time) {
      let first = Infinity, last = 0, pending = 0, humans = 0;
      for (const r of racers) {
        if (r.cpu) continue;
        humans++;
        if (r.finished == null) pending++;
        else {
          first = Math.min(first, r.finished);
          last = Math.max(last, r.finished);
        }
      }
      if (deadline === Infinity && Number.isFinite(first)) {
        // Match desktop. Set the countdown only once, even if a driver
        // stops, changes vehicles or disconnects before the results.
        const base = racers[0].cc === 50 ? 30 : 20;
        const moving = racers.some(r => !r.cpu && r.finished == null && r.lap === raceLaps && r.v > 0);
        const grace = racers[0].cc === 50
          ? MathUtils.clamp(first * .25, 50, 100)
          : MathUtils.clamp(first * .22, 40, 80);
        deadline = first + (moving ? grace : base);
      }
      if (humans && !pending) end = last + celebration;
      else if (!humans && racers.every(r => r.finished != null)) end = time;
      else end = deadline;
      for (const r of racers)
        r.secondsLeft = pending && Number.isFinite(deadline) ? Math.max(0, Math.ceil(deadline - time)) : null;
      return time >= end;
    },
  };
}

export function drivingNotice(r, reset, time) {
  if (r.finished != null) return "Finish! " + clock(r.finished) +
    (r.secondsLeft != null ? " · " + r.secondsLeft + "s left" : "");
  if (!r.returning && r.exploring && !r.flying && !r.falling) return "Exploring · " + reset + " to return" +
    (r.secondsLeft != null ? " · " + r.secondsLeft + "s" : "");
  if (time < r.lapNoticeUntil) return r.lap === raceLaps ? "Final lap!" : "Lap " + r.lap + " / " + raceLaps;
  return r.secondsLeft != null ? r.secondsLeft + "s to finish!" : "";
}
