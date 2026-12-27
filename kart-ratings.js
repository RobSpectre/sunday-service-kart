import { chassisOf } from "./costumes.js";

export const MPS_PER_MPH = 0.44704;

// Game tuning, not manufacturer specs. These are karts 0 to 5 of the desktop
// game. Keep top speed, weight, hang and tag in step with SimRatings.cs, and
// tune the rest with tools/kart-laps.mjs. Every kart gives something up for
// what it does best. Dirt is the share of top speed lost on the grass.
export const karts = [
  { mph: 189, launch: 15.5, steer: 13, brakes: 38, dirt: .06, weight: 1.35, hang: .85, tag: "Field king" },
  { mph: 179, launch: 25, steer: 16, brakes: 43, dirt: .22, weight: 1.04, hang: 1, tag: "Rally grip" },
  { mph: 196, launch: 17.5, steer: 10.5, brakes: 40, dirt: .64, weight: 1.14, hang: .92, tag: "Top speed" },
  { mph: 175, launch: 27, steer: 18.5, brakes: 48, dirt: .5, weight: .9, hang: .97, tag: "Corner ace" },
  { mph: 184, launch: 29, steer: 13, brakes: 36, dirt: .56, weight: .75, hang: 1.2, tag: "Quick launch" },
  { mph: 184, launch: 19, steer: 14.5, brakes: 45, dirt: .4, weight: 1.18, hang: .94, tag: "Steady ride" },
];

// Top speed, acceleration, steering, brakes, speed left on grass, tag.
export const handling = karts.map(k => {
  const top = k.mph * MPS_PER_MPH;
  return [top, k.launch, k.steer, k.brakes, top * (1 - k.dirt), k.tag];
});

// Driver IDs work here too. The kart belongs to the chassis being driven,
// which changes hands when two drivers swap.
const of = id => karts[chassisOf(id)];
const driven = r => of(r.kart?.id ?? r.id);

// How hard a kart is to shove or throw, and how long it hangs in the air.
// One is an average kart.
export const weight = id => of(id)?.weight ?? 1;
export const hang = id => of(id)?.hang ?? 1;

// A strong launch also gets more out of every turbo.
const evenLaunch = 21;
export const kick = r => {
  const k = driven(r);
  return k ? 1 + .8 * (k.launch / evenLaunch - 1) : 1;
};

// How hard the tyres are working: 0 straight on, 1 in a long proper bend. The
// road's own curve counts along with the turn of the nose. It builds up over
// the bend, so the kart eases down instead of seeming to brake by itself.
export function lean(r, bend, dt, turn = 0) {
  const now = r.load || 0, load = Math.min(1, 1.2 * Math.abs(turn + bend * .18 * r.v) / (r.classScale ?? 1));
  r.load = Math.max(Math.min(load, now + .6 * dt), now - 3 * dt);
}

// The share of top speed a kart gives up in that bend. The best steering
// loses nothing and a held slide keeps most of it.
export function cornering(r) {
  const k = r.load && !r.air && !r.exploring && driven(r);
  return k ? r.load * .045 * Math.max(0, 17.5 - k.steer) * (r.slide ? .7 : 1) : 0;
}

// How much of a bump each kart takes, two shares between them. Weight counts
// double here: a combine holds its line and a rocket hops aside.
export function give(a, b) {
  const m = weight(a.kart?.id ?? a.id) ** 2, n = weight(b.kart?.id ?? b.id) ** 2;
  return 2 * n / (m + n);
}

// The picker's bars run from the worst kart to the best on every row.
export const ratingNames = ["Speed", "Launch", "Handling", "Dirt", "Weight", "Air"];
const rows = [k => k.mph, k => k.launch, k => k.steer, k => -k.dirt, k => k.weight, k => k.hang];
export const ratings = id => rows.map(read => {
  const all = karts.map(read), low = Math.min(...all);
  return .1 + .9 * (read(of(id)) - low) / (Math.max(...all) - low);
});
