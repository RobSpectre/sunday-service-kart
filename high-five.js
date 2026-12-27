import { boost } from "./driving.js";
import { cloudCarnival } from "./catalog.js";

export const friends = ["Poppy", "Biscuit", "Sprig"];
export const pawLane = 4.3;
// Include the width of a kart and a little reach from the waving glove.
// Driving down the centre still takes the ordinary line past every paw.
export const pawRadius = 3.2;

// Choose a visible run-up between activities. Prefer a generous gap, but
// keep challenging short circuits playable without moving a ramp or a fork.
// The layout can be edited between races without moving the three pals.
export function placePals({ length, cuts, pads, stations, frame }, course) {
  if (!stations.length) return [];
  const pals = [];
  for (let index = 0; index < 3; index++) {
    const ideal = length * (1 + index * 2) / 6;
    let d, best = Infinity;
    const last = Math.min(length - 120, length * (index + 1) / 3);
    for (let p = 150; p <= last; p += 5) {
      if (p - (pals.at(-1)?.d ?? -Infinity) < 240 || Math.abs(p - ideal) >= best) continue;
      if (cuts.some(c => p > c.start - 66 && p < c.end + 75)) continue;
      if (pads.some(a => a.type !== "crate" && p > a.d - 32 && p < a.d + a.size + 68)) continue;
      const space = Math.min(...stations.map(s => Math.abs(s.d - p)));
      if (space < 65) continue;
      const turn = 1 - frame(p).f.dot(frame(p-65).f);
      // A ramp gives its star in mid-air. Allow time to land, read the
      // next arrow and change lanes, even on the shortest city tracks.
      const prior = Math.min(...stations.map(s => p > s.d ? p - s.d : Infinity));
      const penalty = Math.max(0, 147 - prior) * 14 + Math.max(0, 155 - space) * 3 + turn * 780 +
        (pads.some(a => a.type === "crate" && Math.abs(p-a.d) < 30) ? 160 : 0);
      const score = Math.abs(p - ideal) + penalty;
      if (score < best) { best = score; d = p; }
    }
    if (d === undefined) break;
    // The stand is on the verge. The carnival's rails run closer to the
    // road, so there it leans on the rail and the pal skips along the top.
    const side = (course + index) % 2 ? 1 : -1, rail = course === cloudCarnival;
    pals.push({ d, index, friend: (index + course) % 3, x: side * pawLane,
      stand: side * (rail ? 9.2 : 7.6), ledge: rail ? 1.03 : 0 });
  }
  return pals;
}

export function startPals(r, pals) {
  r.pals = pals;
  r.palIndex = r.highFives = r.greeted = 0;
  r.fiveAt = -100;
}

export function meetPal(r, old, time) {
  const pal = r.pals[r.palIndex];
  if (!pal || r.d < pal.d || r.finished != null) return;
  r.palIndex++;
  if (r.cut || old >= pal.d || r.d-old > 4 || Math.abs(r.x-pal.x) > pawRadius || r.height > 4 && !r.crash) return;
  const bit = 1 << pal.friend;
  if (!(r.greeted & bit)) r.highFives++;
  r.greeted |= bit;
  r.fiveAt = time;
  r.fiveName = friends[pal.friend];
  boost(r, time, 50, 1.25, 4);
}

export function palTip(r, time, rear) {
  if (time - r.fiveAt < 1.12)
    return r.highFives === 3 ? "Duck parade!" : r.fiveName + "! " + r.highFives + "/3";
  const pal = r.pals?.[r.palIndex];
  if (rear || r.cut || !pal || pal.d-r.d > 146 || r.finished != null) return "";
  return pal.x < 0 ? "◀ High five!" : "High five! ▶";
}
