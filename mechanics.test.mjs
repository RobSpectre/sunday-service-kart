import {
  drive,
  followRoad,
  contact,
  alignKart,
  turboPulse,
} from "./dynamics.js";
import { pose } from "./motion.js";
import { handling } from "./models.js";
import { chassisOf } from "./costumes.js";
import { weight } from "./kart-ratings.js";
import { courseCurve, advance } from "./routes.js";
import { leaveRoad, explore, returnToRoad, drivingFrame } from "./free-drive.js";
import { crossFlag, drivingNotice, ranking, finishClock, rollOut, raceDistance, raceScore } from "./race-finish.js";
import { localVenues } from "./catalog.js";
import {
  boost,
  speedLimit,
  driftMeter,
  steerKart,
  progressSpeed,
  updateDrift,
  hop,
  jump,
  jumpPrompt,
  flight,
  takeoff,
  perform,
} from "./driving.js";
import { bankCombo, boostSeconds, ride } from "./tricks.js";
import { tricks } from "./trick-table.js";
import { Group, Vector3 } from "three";
import assert from "node:assert/strict";
const noop = () => {};
assert.equal(progressSpeed({ v: 50, x: 0, lateral: 0 }, 0), 45);
assert.equal(progressSpeed({ v: 50, rail: true }, 0), 45);
function racer() {
  return {
    x: 0,
    v: 29,
    slide: 0,
    yaw: 0,
    level: 0,
    charge: 0,
    air: 0,
    boost: 0,
    height: 0,
  };
}
for (const dir of [-1, 0, 1]) {
  const r = racer();
  assert.ok(hop(r, 1, dir));
  flight(r, 1.28, true, () => assert.fail("Unexpected hop reward"));
  assert.equal(r.air, 0);
  assert.equal(r.boost, 0);
  assert.equal(r.v, 29);
}
{
  const r = racer();
  // A little grab in a hop pays once a second, however fast the button goes.
  for (const t of [1, 1.3, 1.6, 2.3]) {
    if (t === 2.3) bankCombo(r, t, { paid: false });
    assert.ok(hop(r, t) && perform(r, t + 0.1));
    flight(r, t + 0.29);
    assert.ok(Math.abs(r.boost - (t === 2.3 ? 2.59 : 1.29) - boostSeconds(100)) < 1e-9);
  }
  const parked = { ...racer(), v: 0 };
  hop(parked, 1);
  perform(parked, 1.1);
  flight(parked, 1.3, true, noop);
  assert.equal(parked.v, 0);
  assert.equal(parked.boost, 0);
}
{
  const dirt = { ...racer(), x: 7 };
  hop(dirt, 1);
  assert.equal(speedLimit(dirt, 1.1, 72, 54), 54);
  const road = racer();
  hop(road, 1);
  road.x = 7;
  assert.equal(speedLimit(road, 1.1, 72, 54), 72);
}
{
  const r = racer();
  boost(r, 1, 58, 0.2);
  boost(r, 1.1, 44, 1);
  assert.equal(speedLimit(r, 1.15, 39, 28), 58);
  assert.equal(speedLimit(r, 1.3, 39, 28), 44);
  boost(r, 1.4, 55, 0.2);
  assert.equal(speedLimit(r, 1.7, 39, 28), 44);
  r.boost = 0; // A collision cancels all active bonuses.
  boost(r, 1.8, 41, 0.2);
  assert.equal(speedLimit(r, 1.9, 39, 28), 41);
}
{
  const r = { ...racer(), slide: 1 };
  for (let i = 0; i < 90; i++)
    updateDrift(r, i / 60, 1 / 60, true, -1, 0, noop);
  assert.equal(r.level, 0);
  for (const t of [2, 2.5]) {
    r.slide = 1;
    for (let i = 0; i < 12; i++)
      updateDrift(r, t + i / 60, 1 / 60, true, 1, 0, noop);
    assert.equal(r.level, 1);
    updateDrift(r, t + 0.2, 1 / 60, false, 0, 0, noop);
    assert.equal(r.turboStart, 2.2);
  }
}
// Exercise both locks from takeoff to release with all six steering ratings.
for (const dir of [-1, 1])
  for (const [, , steer] of handling) {
    const r = { ...racer(), turn: 0 };
    jump(r, 1, dir);
    let t = 1;
    function drive(hold, input, bend = 0) {
      t += 0.01;
      updateDrift(r, t, 0.01, hold, input, bend, noop);
      steerKart(r, 0.01, input, bend, steer);
      if (r.air) flight(r, t, true, noop);
    }
    for (let j = 0; j < 27; j++) drive(true, dir);
    assert.ok(r.hopping && !r.slide && !r.charge && !r.level);
    for (let j = 0; j < 20; j++) drive(true, dir);
    assert.ok(!r.hopping && r.yaw * dir > 0.8 && r.level === 1);
    assert.equal(r.boost, 0, "Starting a drift should not trigger a boost");
    for (let j = 0; j < 140; j++) drive(true, dir);
    assert.ok(
      r.level === 4 && driftMeter(r.charge) === 1 && Math.abs(r.x) < 6.65,
    );
    const edge = r.x;
    for (let j = 0; j < 40; j++) drive(true, -dir);
    assert.equal(r.slide, dir);
    assert.ok((edge - r.x) * dir > 0.45);
    for (let j = 0; j < 20; j++) drive(false, 0, dir * 0.08);
    assert.ok(
      !r.slide &&
        r.boost > t &&
        r.boostSpeed > 55 &&
        r.v > 29 &&
        r.v < 40 &&
        Math.abs(r.yaw) < 0.05,
    );
    for (let j = 0; j < 30; j++) drive(true, dir);
    assert.ok(!r.slide && !r.charge, "A released drift needs a fresh landing");
  }
{
  const r = racer();
  for (let i = 0; i < 100; i++) updateDrift(r, i / 100, 0.01, true, 1, 0, noop);
  assert.ok(!r.slide && !r.charge, "Ground steering cannot initiate drift");
  assert.ok(jump(r, 1));
  assert.equal(jumpPrompt(r, 1.08), "Trick · Space");
  assert.ok(jump(r, 1.08));
  assert.equal(r.chain, 1);
  flight(r, 1.4, true, noop);
  assert.ok(r.boost > 1.4, "A kick still earns a landing boost");
  updateDrift(r, 1.41, 0.01, true, 0, 0, noop);
  updateDrift(r, 1.42, 0.01, true, 1, 0, noop);
  assert.equal(r.slide, 0, "Landing straight consumes the drift opportunity");
  // A press on the rail hops off it at once. Tricks go through as the
  // button comes back up.
  Object.assign(r, { d: 110, rail: { start: 100, end: 120 } });
  const tap = (t, side, brake) => {
    const took = jump(r, t, side, brake);
    ride(r, t, false);
    flight(r, t + 0.01);
    return took;
  };
  assert.ok(tap(2, -1) && !r.rail);
  assert.equal(r.stunts[0].id, 2);
  assert.ok(tap(2.17, 0, true));
  assert.equal(r.stunts[1].id, 4);
  flight(r, 2.7);
  assert.ok(!tap(2.7, 0), "No room for another one this close to the road");
}
// Steering just before touching down is retained for a few frames. A
// forgotten input, a released button or a slow landing cannot start a drift.
for (const [lastSteer, held, speed, expected] of [
  [1.24, true, 29, -1],
  [1.11, true, 29, -1],
  [1.06, true, 29, 0],
  [1.24, false, 29, 0],
  [1.24, true, 5, 0],
]) {
  const r = { ...racer(), v: speed };
  jump(r, 1);
  updateDrift(r, lastSteer, 0.01, true, -1, 0, noop);
  flight(r, 1.28, true, noop);
  updateDrift(r, 1.29, 0.01, held, 0, 0, noop);
  assert.equal(r.slide, expected);
}
// The kart carries momentum when steering is released. Taking the inside
// line advances farther than driving on the outside of the same curve.
const apex = { ...racer(), turn: 0 };
for (let i = 0; i < 20; i++) steerKart(apex, 0.01, 1, 0, 14);
const release = apex.x;
steerKart(apex, 0.01, 0, 0, 14);
assert.ok(apex.heading > 0 && apex.lateral > 0 && apex.x > release);
assert.ok(
  progressSpeed({ ...apex, x: 4 }, 0.14) >
    progressSpeed({ ...apex, x: -4 }, 0.14),
);
const wall = { ...racer(), x: 8.19, turn: 1, lateral: 8, heading: 0.32 };
steerKart(wall, 0.02, 1, 0, 14);
assert.ok(wall.x <= 8.2 && wall.lateral < 0 && wall.heading < 0);
for (const side of [-1, 1]) {
  for (const cut of [false, true]) {
    const edge = cut ? 4 : 8.2;
    const r = {
      ...racer(), cut, x: (edge - 0.01) * side, turn: side,
      lateral: side * 9, heading: side * 0.32,
    };
    for (let i = 0; i < 120; i++) {
      steerKart(r, 1 / 60, side, 0, 14);
      assert.ok(Math.abs(r.x) <= edge && progressSpeed(r, 0) > 24);
    }
    assert.ok(Math.abs(r.x) < edge - 0.45, "Glancing contact creates clearance");
    for (let i = 0; i < 22; i++) steerKart(r, 1 / 60, -side, 0, 14);
    assert.ok(r.x * side < edge - 1.8 && !r.edgeSide, "Steer away freely");
  }
  const r = { ...racer(), turn: -side };
  boost(r, 1, 48, 1);
  assert.ok(jump(r, 1.1, side));
  assert.equal(r.stunts[0].id, side < 0 ? 24 : 25);
  flight(r, 1.41, true, noop);
  assert.ok(r.height > 1.5, "Boosted roll clears the road");
  flight(r, 1.75, true, noop);
  assert.equal(r.stunts, null);
  assert.equal(r.boost, 2, "A roll cannot refresh itself");
}
for (const [move, axis] of [
  [0, "y"],
  [3, "x"],
  [1, "z"],
]) {
  const rig = {
    ...racer(),
    id: 2,
    heading: 0,
    turn: 0,
    thrust: 0,
    travel: 6,
    neck: new Vector3(0, 1.9, 0),
    head: new Group(),
    m: new Group(),
    base: new Group(),
    arms: [Object.assign(new Group(), { side: 1 })],
    wheels: [new Group()],
  };
  rig.wheels[0].position.y = 0.4;
  takeoff(rig, 1);
  flight(rig, 1.1);
  assert.ok(perform(rig, 1.1, move));
  const middle = 1.1 + tricks[rig.stunts[0].id].time / 2;
  while (rig.flown < middle - 1e-9) flight(rig, Math.min(middle, rig.flown + 1 / 60));
  pose(rig, middle, 0.016, 0.2);
  assert.ok(Math.abs(Math.abs(rig.m.rotation[axis]) - Math.PI) < 0.12);
  assert.ok(rig.arms[0].rotation.x < -0.7 && rig.wheels[0].rotation.x > 0);
  flight(rig, 1.84, true, noop);
  pose(rig, 1.84, 0.016, 0.2);
  assert.ok(Math.abs(rig.m.rotation[axis]) < 0.05 && rig.stunts === null);
}
const amg = { ...racer(), topSpeed: handling[2][0] };
assert.equal(amg.topSpeed, 196 * 0.44704);
amg.v = amg.topSpeed;
boost(amg, 1, 42, 0.66);
assert.ok(amg.v > amg.topSpeed && amg.boostSpeed > amg.v);
for (let i = 0; i < 20; i++)
  drive(amg, 1 + i / 60, 1 / 60, true, false, amg.boostSpeed, 15, 40);
assert.equal(amg.v, amg.boostSpeed);

let prior = 0,
  priorSpeed = 29;
for (const target of [1, 2, 3, 4]) {
  const r = racer();
  assert.ok(hop(r, 1));
  assert.equal(hop(r, 1.1), false);
  flight(r, 1.14, true, noop);
  assert.ok(r.height > 0.52 && r.height < 0.54);
  flight(r, 1.28, true, noop);
  assert.equal(r.height, 0);
  let time = 1.28;
  while (r.level < target && time < 5)
    updateDrift(r, (time += 0.02), 0.02, true, 1, 0.1, noop);
  assert.equal(r.level, target);
  updateDrift(r, time, 0.02, false, 0, 0, noop);
  assert.equal(turboPulse(r, time), 0);
  assert.equal(turboPulse(r, time + 0.22), target / 4);
  assert.equal(turboPulse(r, time + 0.45), 0);
  assert.equal(turboPulse({ ...r, braking: true }, time + 0.22), 0);
  assert.ok(r.boost - time > prior);
  prior = r.boost - time;
  assert.equal(r.level, 0);
  assert.ok(r.v > priorSpeed && r.v < 38 && r.boostSpeed > r.v);
  priorSpeed = r.v;
}
prior = 0;
for (const difficulty of [0, 1, 2]) {
  const r = racer();
  if (!difficulty) hop(r, 1);
  else takeoff(r, 1);
  for (let j = 0; j < Math.max(1, difficulty); j++) {
    const t = 1.08 + j * 0.16;
    flight(r, t);
    assert.ok(perform(r, t));
    assert.ok(!perform(r, t + 0.02));
  }
  const landing = difficulty ? 1.84 : 1.28;
  flight(r, landing, true, noop);
  assert.ok(r.boost - landing > prior);
  prior = r.boost - landing;
}
globalThis.document = {
  createElement: () => ({ getContext: () => ({}) }),
  querySelector: () => ({}),
};
for (let city = 0; city < 4; city++) {
  const r = racer();
  const route = courseCurve(city);
  assert.equal(route.cuts.length, 2);
  if (!city)
    assert.deepEqual(
      route.landmarks.map((l) => l.name),
      [
        "Traffas Farm",
        "Grain Elevator",
        "Sharon High",
        "St. Boniface",
        "South Barn",
      ],
    );
  for (const cut of route.cuts) {
    const start = route.length + cut.start - 1;
    const inside = { d: start, x: cut.lane },
      main = { d: start, x: -cut.lane };
    advance(route, inside, 2);
    advance(route, main, 2);
    assert.equal(inside.cut, cut);
    assert.ok(!main.cut);
    for (const d of [cut.start, cut.end]) {
      const branch = route.frame(d, 0, cut),
        road = route.frame(d, cut.lane);
      assert.ok(branch.pos.distanceTo(road.pos) < 1e-6);
      assert.ok(branch.f.dot(road.f) > 0.98);
    }
    const meters = cut.path.getLength();
    assert.ok(meters < cut.span - 20);
    advance(route, inside, meters);
    assert.ok(
      !inside.cut && Math.abs(inside.d - route.length - cut.end - 1) < 0.001,
    );
    assert.equal(inside.x, cut.lane);
  }

}

// The Mercedes tops the field and only the combine is slower off the line.
for (const [id, car] of handling.entries()) {
  if (chassisOf(id) === 2) continue;
  assert.ok(car[0] < handling[2][0]);
  assert.equal(car[1] > handling[2][1], chassisOf(id) !== 0);
}
// A sideways hop near the edge returns to the road without a free boost.
for (const side of [-1, 1]) {
  const r = { ...racer(), x: side * 5.2, turn: 0 };
  assert.ok(hop(r, 1, side));
  for (let i = 1; i <= 80 && r.air > 0; i++) {
    steerKart(r, 0.01, 0, 0, 12);
    flight(r, 1 + i * 0.01, true, noop);
  }
  assert.equal(r.air, 0);
  assert.equal(r.height, 0);
  assert.equal(r.sideHop, 0);
  assert.ok(!r.boost);
}

// A launch carries the tangent at takeoff; an uphill catch lands earlier,
// while a falling road leaves more room to complete a trick.
function landing(slope, startGrade = 0) {
  const r = racer();
  r.grade = startGrade;
  r.floor = 15;
  takeoff(r, 0);
  for (let i = 1; i < 180; i++) {
    r.floor = 15 + (slope * r.v * i) / 60;
    r.grade = slope;
    flight(r, i / 60, false, noop);
    assert.ok(r.height >= 0 && Number.isFinite(r.height));
    if (!r.air) {
      assert.ok(r.impactSpeed > 0 && r.height === 0);
      return i;
    }
  }
  assert.fail("Kart failed to land");
}
assert.ok(landing(0.12) < landing(0) && landing(0) < landing(-0.12));
assert.equal(landing(0), landing(0.1, 0.1));
function slopeDrive(grade, brake) {
  const r = { ...racer(), coins: 0 };
  followRoad(r, { grade, cross: 0, pos: { y: 4 } });
  for (let i = 0; i < 30; i++)
    drive(r, i / 60, 1 / 60, true, brake, 80, 18, 36);
  return r.v;
}
assert.ok(
  slopeDrive(0.12, false) < slopeDrive(0, false) &&
    slopeDrive(0, false) < slopeDrive(-0.12, false),
);
assert.ok(slopeDrive(0.12, true) < slopeDrive(-0.12, true));
const carA = { ...racer(), id: 4, d: 3, x: 0.2, lateral: -2, topSpeed: 80 };
const carB = { ...racer(), id: 2, d: 2, x: -0.2, lateral: 3, topSpeed: 82 };
contact(carA, carB, 1 / 60);
assert.ok(carA.x > 0.2 && carB.x < -0.2);
// Weight counts double when two karts share a bump.
const massA = weight(4) ** 2, massB = weight(2) ** 2;
assert.ok(Math.abs(massA * (carA.lateral + 2) + massB * (carB.lateral - 3)) < 0.00001);
assert.ok(Math.abs(carA.lateral + 2) > 2 * Math.abs(carB.lateral - 3));
const node = new Group();
for (const steer of [-0.8, 0, 0.8]) {
  const frame = { grade: 0.11, cross: 0.06, yaw: 0 };
  alignKart(node, frame, steer);
  const up = new Vector3(0, 1, 0).applyQuaternion(node.quaternion);
  assert.ok(up.distanceTo(new Vector3(0.06, 1, -0.11).normalize()) < 1e-6);
}
console.log("Slopes, variable landings, momentum and wheel contact passed.");

// Start one ordinary free-drive tick on the specified stretch of pavement.
// The last attached station and branch can be anywhere on this course.
function driveOnto(route, old, d, cut = null, from = null, lane = 0, yawOffset = 0) {
  const { pos, yaw } = route.frame(d, lane, cut);
  const r = { ...racer(), lap: 3, d: old, cut: from, turn: 0, travel: 0, topSpeed: handling[6][0],
    exploring: { x: pos.x, z: pos.z, yaw: yaw + yawOffset }, previousPose: {} };
  explore(route, r, 60, 1/60, 0, false, handling[6]);
  return r;
}

// Check the world position, including the lane translation at both seams.
// Main-road metres jump faster on a shortcut, physical metres should not.
for (const id of localVenues.keys()) {
  const route = courseCurve(id);
  for (const cut of route.cuts) {
    for (const exit of [false,true]) for (const offset of [-1.75,0,3.5]) {
      const kart = exit ? { d:cut.end-.3, x:cut.side*offset, cut }
        : { d:cut.start-.3, x:cut.lane+cut.side*offset };
      const before = drivingFrame(route,kart).pos;
      advance(route,kart,.7);
      assert.equal(kart.cut,exit ? null : cut);
      assert.ok(drivingFrame(route,kart).pos.distanceTo(before)<.9, "Jump at "+cut.name);
    }
    const kart = { d:cut.start, x:cut.lane };
    advance(route,kart,0);
    assert.ok(!kart.cut);
    advance(route,kart,cut.path.getLength()+.5);
    assert.ok(!kart.cut && Math.abs(kart.d-cut.end-.5)<1e-6);

    // Rejoin along the branch, resume scaled progress, and merge
    // with the main road using only the remaining physical shortcut metres.
    for (const fraction of [.1, .5, .9]) {
      const d = cut.start + fraction * cut.span;
      const r = driveOnto(route, 0, d, cut);
      assert.ok(!r.exploring && r.cut === cut, "Rejoin " + cut.name);
      assert.ok(!r.previousPose && !drivingNotice(r, "R"));
      assert.ok(Math.abs(raceDistance(r) - d - r.travel * cut.ratio) < .05, cut.name);
      const old = r.d;
      advance(route, r, 1);
      assert.ok(Math.abs(r.d - old - cut.ratio) < 1e-6);
      advance(route, r, (cut.end - r.d) / cut.ratio + .25);
      assert.ok(!r.cut && Math.abs(r.d - cut.end - .25) < 1e-6);
    }
    const main = driveOnto(route, cut.start + 12, cut.end + 60, null, cut, -1.5);
    assert.ok(!main.exploring && !main.cut && main.d > cut.end + 60 && Math.abs(main.x + 1.5) < .05);
    assert.ok(main.finished == null && main.travel < 1);
    const other = route.cuts.find(c => c !== cut);
    const mid = cut.start + cut.span / 2;
    const change = driveOnto(route, other.start + 15, mid, cut, other, 1.5);
    assert.ok(!change.exploring && change.cut === cut && Math.abs(change.x - 1.5) < .05);
    assert.ok(change.d > mid && change.d < mid + 1 && change.finished == null);
  }

  // Run all three laps through both forks. The flag must fire once, only after
  // the final merge, with the short physical distance credited in full.
  const lap = { ...racer(), lap: 1, d: -15, cut: null };
  const forks = [];
  for (let tick = 1; tick < 3 * route.length + 20 && lap.finished == null; tick++) {
    const old = lap.d, branch = lap.cut;
    const fork = route.cuts[forks.length - (lap.lap - 1) * route.cuts.length];
    if (!branch && fork) lap.x = fork.lane;
    const oldX = lap.x;
    advance(route, lap, 1);
    if (!branch && lap.cut) forks.push(lap.cut.name);
    assert.ok(lap.d > old, "Stalled on " + localVenues[id]);
    if (!branch) crossFlag(lap, old, oldX, route.length, tick/60, 1/60);
  }
  assert.deepEqual(forks, [1,2,3].flatMap(() => route.cuts.map(c => c.name)));
  const saved = route.cuts.reduce((sum, c) => sum + c.span - c.path.getLength(), 0);
  assert.ok(Math.abs(lap.finished * 60 - (3 * (route.length - saved) + 15)) < 1e-6, localVenues[id]);

  // The exact same piece of road is the starting grid and the final straight.
  const length = route.length;
  for (const old of [-15, -3, 0]) {
    const grid = driveOnto(route, old, -9);
    assert.ok(!grid.exploring && grid.d < 0 && grid.d > -9);
    while (grid.d < 1) {
      const before = grid.d;
      advance(route, grid, .6);
      assert.ok(!crossFlag(grid, before, grid.x, length, 1, 1/60));
    }
    const launch = driveOnto(route, old, -.1);
    assert.ok(launch.d >= 0 && launch.d < 1 && launch.finished == null);
  }
  // A long shortcut can reach the approach from the first half. Only
  // unstarted racers on the grid should see a negative station here.
  for (const [old, remaining] of [[0, 40], [25, 9], [length / 4, 60]]) {
    const approach = driveOnto(route, old, -remaining);
    assert.ok(!approach.exploring && approach.d > length - remaining && approach.d < length,
      localVenues[id] + " lost progress on the finish approach");
    assert.equal(approach.finished, undefined);
    for (let step = 1; step <= remaining; step++) {
      const before = approach.d;
      advance(route, approach, 1);
      assert.equal(crossFlag(approach, before, approach.x, length, 60 + step/60, 1/60), step === remaining);
    }
    assert.ok(approach.finished > 60);
  }
  assert.ok(driveOnto(route, length / 4, -.1).finished > 59);
  assert.equal(driveOnto(route, length / 4, .1).finished, undefined);
  const late = driveOnto(route, length - 140, -2);
  assert.ok(late.d > length - 2 && late.finished == null);
  const before = late.d;
  advance(route, late, 2);
  assert.ok(crossFlag(late, before, late.x, length, 60, 1/60));
  assert.ok(driveOnto(route, length - 140, -.1).finished > 59);
  assert.equal(driveOnto(route, length - 140, 2).finished, undefined);
}

{
  const route = courseCurve(0), dt = 1/60, stats = handling[6];
  const cut = route.cuts[0];
  // The fork is a finite opening. A car outside it cannot grab the shortcut.
  const wide = { d: cut.start-.1, x: cut.lane + 6*cut.side };
  advance(route, wide, 1);
  assert.ok(!wide.cut);
  for (const branch of [null, cut]) {
    const start = branch ? (cut.start+cut.end)/2 : 600;
    const r = { ...racer(), assisted:false, d:start, cut:branch, x:branch ? 3.99 : 8.19,
      turn:1, heading:.4, lateral:10, travel:0, topSpeed:stats[0] };
    steerKart(r,dt,1,0,stats[2]);
    assert.ok(leaveRoad(route,r));
    const exit = drivingFrame(route,r).pos;
    for (let i=0;i<150;i++) explore(route,r,i*dt,dt,0,false,stats,Infinity,true);
    assert.ok(r.exploring && drivingFrame(route,r).pos.distanceTo(exit) > 30);
    assert.equal(raceDistance(r), start, "The field did not advance lap distance");
    assert.match(drivingNotice(r, "R"), /Exploring/);
    returnToRoad(r);
    assert.ok(!r.exploring && !r.x && r.cut === branch && r.d === start);
    r.x = branch ? 4.1 : 8.3;
    leaveRoad(route,r);
    const near = route.frame(start+2,0,branch);
    Object.assign(r.exploring, { x:near.pos.x, z:near.pos.z, yaw:near.yaw });
    explore(route,r,4,dt,0,false,stats);
    assert.ok(!r.exploring && r.cut === branch && r.d > start && r.d < start+5);
  }
  // Drive off Sharon's shoulder before the fork and meet Hayloft halfway
  // through without steering back to the opening or pressing reset.
  const r = { ...racer(), assisted:false, d:100, cut:null, x:8.19,
    turn:1, heading:.4, lateral:10, travel:0, topSpeed:stats[0] };
  steerKart(r,dt,1,0,stats[2]);
  assert.ok(leaveRoad(route,r));
  for (let i=0; i<360 && r.exploring; i++) explore(route,r,i*dt,dt,0,false,stats,Infinity,true);
  assert.ok(!r.exploring && r.cut === cut && r.d > cut.start + 80);
  assert.ok(driveOnto(route, 100, 600, null, null, 0, Math.PI).exploring,
    "Facing backwards should not snap a kart to forward motion");
}
{
  const dt = 1/60, time = 60, length = 1000;
  const car = count => ({ ...racer(), lap:3, count, d:length+.8, travel:0, lateral:0, heading:0 });
  const cross = (r, old, deadline) => crossFlag(r,old,r.x,length,time,dt,deadline);
  assert.ok(!cross(car(0),length+.1) && !cross(car(0),length+1));
  assert.ok(!cross({ ...car(0), exploring:{} },length-.1));
  assert.ok(!cross({ ...car(0), cut:{} },length-.1));
  assert.ok(!cross(car(0),length-7));
  const missed = { ...car(0), x:10 };
  assert.ok(!cross(missed,length-.1) && raceDistance(missed) < length);
  assert.equal(drivingNotice(missed,"R"), "");
  const retry = { ...missed, x: 0, d: missed.d + .5 };
  assert.ok(cross(retry, missed.d), "Steering back under the arch needs no reset");
  const threeLapClock = finishClock();
  const runner = {...car(0), lap:1, v:32, boost:62};
  for (const lap of [2,3]) {
    runner.d = length + .8;
    assert.equal(cross(runner,length-.2),false);
    assert.equal(runner.lap,lap);
    assert.ok(Math.abs(runner.d-.8)<1e-8 && runner.v === 32 && runner.boost === 62);
    assert.ok(ranking(runner,{...car(1),d:length-1})<0);
    assert.equal(threeLapClock.update([runner],time),false);
    assert.equal(threeLapClock.deadline,Infinity);
    assert.equal(raceScore(runner).dnf,true);
    assert.match(drivingNotice(runner,"R",time),lap===2 ? /Lap 2/ : /Final lap/);
  }
  runner.d = length+.8;
  assert.ok(cross(runner,length-.2));
  assert.ok(threeLapClock.update([runner],time+3));
  const first = car(2), second = car(3), late = car(1);
  assert.ok(cross(first,length-.2) && cross(second,length-.2) && cross(late,length-.9));
  assert.ok(Math.abs(first.finished - (time-dt*.8)) < 1e-8);
  assert.ok(!cross(car(0),length-.9,first.finished));
  const stamp = first.finished;
  for (let i=0;i<150;i++) rollOut(first,dt);
  assert.ok(first.d > length+40 && first.finished === stamp && !cross(first,length-.1));
  const field = [late, second, first, missed, { ...car(4), d:120 }];
  assert.deepEqual(field.sort(ranking).map(r => r.count), [2,3,1,0,4]);
  // Keep the same countdown cases as the desktop simulation.
  for (const [cc, finished, v, grace] of [
    [50,260,35,65], [50,420,35,100], [50,420,0,30],
    [100,260,35,57.2], [200,420,35,80],
  ]) {
    const chasing = { ...missed, v };
    const family = finishClock();
    const pair = [{ ...first, cc, finished },chasing];
    family.update(pair,finished);
    assert.equal(family.deadline,finished + grace);
    chasing.v = 0;
    assert.ok(!family.update(pair,finished + 29));
    assert.equal(family.deadline,finished + grace);
  }
  missed.v = field[4].v = 0;
  const timer = finishClock();
  assert.ok(!timer.update(field,stamp+19.9) && first.secondsLeft === 1);
  assert.ok(timer.update(field,stamp+20) && missed.finished == null);
  assert.deepEqual(raceScore({ ...missed, id:6, stars:6, highFives:3, tags:4 }),
    {id:6, time:null, dnf:true}, "An incomplete lap cannot unlock a crown");
  const last = { ...missed, finished:stamp+19.99 };
  const close = finishClock();
  assert.ok(!close.update([first,last],stamp+20) && close.update([first,last],stamp+22.5));
  const solo = finishClock(), cpu = { ...first, cpu:true };
  assert.ok(!solo.update([cpu, missed],120) && solo.deadline === Infinity);
  assert.ok(!solo.update([cpu, first],stamp+2) && solo.update([cpu, first],stamp+2.5));
  assert.ok(!finishClock().update([{ ...missed, cpu:true }, cpu],120));
}
console.log("Free driving, shortcuts, manual recall, photo finishes and multiplayer timing passed.");
