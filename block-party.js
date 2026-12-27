// One copy of each obstacle for the whole scene, with independent scoring
// for every kart. All distances are on the main route, including over a fork.
import { boost } from "./driving.js";

export const RAMP = 0, POP = 1, GATES = 2;
export const pieces = ["Sky ramp", "Paint pop", "Turbo gates"];
export const firstBuild = [RAMP, POP, GATES, RAMP, POP, GATES];
export const hoopOffset = 18, popRange = 60;
export const balloonLane = (slot) => (slot - 1) * 5.5;

export function validBuild(plan) {
  return Array.isArray(plan) && plan.length === 6 &&
    Array.from(plan).every(type => Number.isInteger(type) && type >= RAMP && type <= GATES);
}

// Locations never depend on the chosen pieces. Changing just the fifth tile
// in the builder should leave the rest of the lap exactly where it was.
export function placeStations(route, plan) {
  if (plan == null) return [];
  if (!validBuild(plan)) throw new Error("Choose six blocks for this lap.");
  const { length, pads, frame, cuts } = route;
  const spots = [], cosBend = Math.cos(0.35);
  function clear(d) {
    if (cuts.some(c => d > c.start - 48 && d < c.end + 55)) return false;
    if (pads.some(p => p.type === "crate"
      ? d > p.d - 25 && d < p.d + 15
      : d > p.d - 48 && d < p.d + p.size + 55)) return false;
    const forward = frame(d).f;
    for (let offset = -30; offset <= 30; offset += 10)
      if (offset && forward.dot(frame(d + offset).f) < cosBend) return false;
    return true;
  }
  for (let d = 102; d <= length - 94; d += 3) if (clear(d)) spots.push(d);

  // Work backwards once to leave space for later stations on short routes.
  const latest = [];
  let j = spots.length - 1;
  for (let i = plan.length - 1; i >= 0; i--) {
    if (j < 0) throw new Error("No clear stretch for block " + (i + 1));
    const last = spots[j];
    latest[i] = j;
    while (j >= 0 && spots[j] > last - 150) j--;
  }
  j = 0;
  return plan.map((type, index) => {
    const ideal = length * (index + 0.5) / plan.length;
    while (j < latest[index] && Math.abs(spots[j + 1] - ideal) < Math.abs(spots[j] - ideal)) j++;
    const d = spots[j];
    while (j < spots.length && spots[j] < d + 150) j++;
    return { type, index, d, end: type === RAMP ? d + hoopOffset : d };
  });
}

export function startStars(r, stations) {
  r.stations = stations;
  r.starMask = 0;
  r.stars = 0;
  r.starAt = -100;
  r.starStation = r.starSlot = -1;
  r.nextStation = stations[0];
}

export const hasStar = (r, station) => !!(r.starMask & (1 << station.index));

export function collectStar(r, station, slot, time) {
  if (r.finished != null || hasStar(r, station)) return false;
  r.starMask |= 1 << station.index;
  r.starStation = station.index;
  r.starSlot = slot;
  r.starAt = time;
  r.stars++;
  if (r.nextStation === station) r.nextStation = r.stations[station.index + 1];
  return true;
}

export function runStation(r, old, time) {
  const s = r.nextStation;
  if (!s || r.finished != null || r.d < s.d) return;
  const clear = !r.cut && r.d - old < 4;
  if (s.type === RAMP && old < s.d && clear && !r.rail && !r.ramp &&
      !r.air && Math.abs(r.x) <= 6.5)
    r.ramp = { start: s.d, p: { type: "party", x: 0 } };
  if (r.d < s.end) return;
  if (clear && old < s.end) {
    // Tap the balloon with the kart as it passes underneath. This action
    // does not need a blaster and never launches a paintball.
    if (s.type === POP && !r.onFoot && r.actionHeld && Math.abs(r.x) <= 8.4)
      collectStar(r, s, r.x < -2.75 ? 0 : r.x > 2.75 ? 2 : 1, time);
    if (s.type === RAMP && r.air > 0 && Math.abs(r.x) <= 6.5 && r.height >= 1 && r.height <= 7)
      collectStar(r, s, 0, time);
    if (s.type === GATES && Math.abs(r.x) <= 8.4 && (r.height < 5.5 || r.crash)) {
      collectStar(r, s, r.x < 0 ? 0 : 1, time);
      boost(r, time, 52, 1.5, 4);
    }
  }
  r.nextStation = r.stations[s.index + 1];
}

export function aimAtBalloon(r) {
  const s = r.nextStation;
  if (s?.type !== POP || r.cut || r.exploring || r.finished != null || s.d <= r.d || s.d - r.d > popRange)
    return null;
  const angle = r.aim ?? 0;
  const along = Math.cos(angle);
  if (along <= 0) return null;
  const aimX = r.x + Math.sin(angle) * (s.d - r.d) / along;
  const slot = aimX < -2.75 ? 0 : aimX > 2.75 ? 2 : 1;
  if (Math.abs(balloonLane(slot) - aimX) > 3) return null;
  return { station: s, slot, x: balloonLane(slot), distance: s.d - r.d, from: r.x };
}
