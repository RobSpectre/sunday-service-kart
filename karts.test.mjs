import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { chassisOf, costumes } from "./costumes.js";
import { speedLimit, steerKart, turboSpeed } from "./driving.js";
import { contact, drive } from "./dynamics.js";
import { cornering, give, hang, karts, kick, lean, MPS_PER_MPH, ratingNames, ratings, weight } from "./kart-ratings.js";
import { classHandling, handling, names } from "./models.js";
import { course, race, standings, styles } from "./tools/kart-laps.mjs";

const combine = 0, mercedes = 2, prius = 3, rocket = 4, dt = 1 / 60;
const best = read => karts.indexOf(karts.toSorted((a, b) => read(b) - read(a))[0]);
const ratio = key => Math.max(...karts.map(k => k[key])) / Math.min(...karts.map(k => k[key]));

// Each kart is a clear type.
assert.equal(best(k => k.weight), combine);
assert.equal(best(k => -k.dirt), combine);
assert.equal(best(k => -k.launch), combine);
assert.equal(best(k => k.launch), rocket);
assert.equal(best(k => -k.weight), rocket);
assert.equal(best(k => k.hang), rocket);
assert.equal(best(k => k.steer), prius);
assert.equal(best(k => k.mph), mercedes);
assert.equal(best(k => k.dirt), mercedes);
assert.ok(ratio("mph") > 1.1 && ratio("launch") >= 1.6 && ratio("steer") >= 1.5 && ratio("dirt") >= 3);
assert.equal(weight(combine), 1.35);
assert.equal(weight(rocket), .75);
assert.equal(hang(combine), .85);
assert.equal(hang(rocket), 1.2);
assert.equal(new Set(karts.map(k => k.tag)).size, karts.length);

// The desktop game rates the same six karts alike.
const desktop = readFileSync(new URL("UnityClient/Assets/Scripts/SimRatings.cs", import.meta.url), "utf8")
  .match(/new Rated\(\d.*/g).slice(0, karts.length).map(line => {
    const [mph, , , , , heavy, float] = line.match(/[\d.]+/g).map(Number);
    return { mph, weight: heavy, hang: float, tag: line.match(/"(.*)"/)[1] };
  });
assert.deepEqual(karts.map(({ mph, weight, hang, tag }) => ({ mph, weight, hang, tag })), desktop);

// Every driver has ratings, and they belong to the chassis.
for (let id = 0; id < names.length; id++) {
  assert.equal(weight(id), karts[chassisOf(id)].weight);
  assert.equal(hang(id), karts[chassisOf(id)].hang);
  assert.equal(handling[id], handling[chassisOf(id)]);
  assert.equal(ratings(id).length, ratingNames.length);
}
assert.equal(names.length, karts.length + costumes.length);
assert.equal(weight(99), 1);
assert.equal(kick({ id: 0, kart: { id: rocket } }), kick({ id: rocket }), "The kart counts, not its owner");

// The picker's bars use their full width on every row.
ratingNames.forEach((name, row) => {
  const bars = karts.map((_, id) => ratings(id)[row]);
  assert.ok(Math.abs(Math.min(...bars) - .1) < 1e-9 && Math.abs(Math.max(...bars) - 1) < 1e-9, name);
});

const kart = (id, more) => ({ id, kart: { id }, d: 0, x: 0, v: 0, topSpeed: handling[id][0], classScale: 1,
  yaw: 0, turn: 0, heading: 0, lateral: 0, level: 0, charge: 0, slide: 0, air: 0, boost: 0,
  boostSpeed: 0, height: 0, chain: 0, sideHop: 0, coins: 0, bump: 0, ...more });

// A player feels the kart within ten seconds.
function run(id, seconds, lane = 0) {
  const r = kart(id, { x: lane }), [top, accel, , brakes, grass] = handling[id];
  let metres = 0;
  for (let i = 0; i < seconds * 60; i++) {
    drive(r, i * dt, dt, true, false, speedLimit(r, i * dt, top, grass), accel, brakes);
    metres += r.v * dt;
  }
  return { metres, v: r.v };
}
const jump = run(rocket, 2).metres - run(combine, 2).metres;
assert.ok(jump > 8, "The rocket leaves the combine standing: " + jump);
const chase = run(mercedes, 10).metres - run(prius, 10).metres;
assert.ok(chase > 5, "The Mercedes makes up for its launch within ten seconds: " + chase);
const field = run(combine, 5, 7).v / handling[combine][0], lost = run(mercedes, 5, 7).v / handling[mercedes][0];
assert.ok(field > .9 && lost < .5, "Grass stops the Mercedes and not the combine: " + field + " " + lost);
function bend(id) {
  const swerve = kart(id, { v: 60 }), long = kart(id, { v: 60 });
  for (let i = 0; i < 40; i++) steerKart(swerve, dt, 1, 0, handling[id][2], false, false, 1);
  for (let i = 0; i < 90; i++) lean(long, .2, dt);
  return { x: Math.abs(swerve.x), cost: cornering(long) };
}
const nimble = bend(prius), wide = bend(mercedes);
assert.ok(nimble.x > 1.2 * wide.x, "The Prius turns in first");
assert.equal(nimble.cost, 0);
assert.ok(wide.cost > .15, "The Mercedes gives up speed in a bend");

// Straight on, in the air and on foot nobody loses anything to a bend.
const straight = kart(mercedes, { v: 60 });
lean(straight, 0, dt);
assert.equal(cornering(straight), 0);
lean(straight, .3, dt);
assert.ok(cornering(straight) > 0 && cornering(straight) < .01, "A bend takes its toll bit by bit");
assert.equal(cornering({ ...straight, air: 1 }), 0);
assert.equal(cornering({ ...straight, exploring: true }), 0);
assert.ok(cornering({ ...straight, slide: 1 }) < cornering(straight), "A slide keeps more speed");
assert.ok(turboSpeed(kart(rocket), 59) - handling[rocket][0] > turboSpeed(kart(combine), 59) - handling[combine][0] + 5);

// Bumps share by weight, whichever kart comes first.
function bump(a, b) {
  const one = kart(a, { d: 1, x: -.9, v: 40, lateral: 1 }), two = kart(b, { d: 0, x: .9, v: 40, lateral: -1 });
  contact(one, two, dt);
  return [Math.abs(one.lateral - 1), Math.abs(two.lateral + 1), one, two];
}
const even = bump(mercedes, mercedes), odd = bump(combine, rocket), turned = bump(rocket, combine);
assert.ok(even[0] > .1 && Math.abs(even[0] - even[1]) < 1e-9);
assert.ok(odd[1] > 2.8 * odd[0] && odd[1] > 2 * even[1], "The combine shoves the rocket aside");
assert.ok(Math.abs(turned[0] - odd[1]) < 1e-9);
assert.ok(Math.abs(odd[3].bump) > Math.abs(odd[2].bump), "The rocket rocks harder");
assert.ok(Math.abs(give(kart(0), kart(4)) + give(kart(4), kart(0)) - 2) < 1e-12);

// Fair overall: a few contrasting courses at 100cc. tools/kart-laps.mjs has the full table.
const laps = [0, 2, 3, 6, 10, 20].flatMap(where => {
  const track = course(where);
  return styles.map(style => ({ cc: 100, style, times: karts.map((_, id) => race(track, id, 100, style)) }));
});
const table = standings(laps), winners = new Set();
for (const { cc, style, pace, wins } of table) {
  console.log(cc + "cc", style.padEnd(5), pace.map(p => (100 * p).toFixed(1) + "%").join("  "));
  assert.ok(pace.every(p => Math.abs(p) < .03), "A kart is more than 3% off the pace with " + style);
  wins.forEach((n, id) => n && winners.add(id));
}
for (const { times } of laps) assert.ok(Math.max(...times) / Math.min(...times) < 1.1);
assert.ok(winners.size >= 4, "Only " + winners.size + " karts win anywhere");
assert.equal(classHandling(100)[mercedes][0], 196 * MPS_PER_MPH * .85);
console.log("Kart types, bars, feel, bumps and fairness passed.");
