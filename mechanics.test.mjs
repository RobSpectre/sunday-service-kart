import {
  drive,
  followRoad,
  contact,
  alignKart,
  turboPulse,
} from "./dynamics.js";
import { pose } from "./motion.js";
import { handling } from "./models.js";
import { courseCurve, advance } from "./routes.js";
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
import { renderSong, songs } from "./music.js";
import { Group, Vector3 } from "three";
import { roadside } from "./roadside.js";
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
    hit: 0,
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
  for (const t of [1, 1.3, 1.6, 2.3]) {
    assert.ok(hop(r, t) && perform(r, t + 0.1));
    flight(r, t + 0.29, true, noop);
    assert.equal(r.boost, t === 2.3 ? 2.8 : 1.5);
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
  r.rail = { end: 120 };
  assert.ok(jump(r, 2, -1));
  assert.equal(r.stunts[0].axis, "z");
  assert.ok(jump(r, 2.17, 0, true));
  assert.equal(r.stunts[1].axis, "x");
  assert.ok(jump(r, 2.34));
  assert.equal(r.stunts[2].axis, "y");
  assert.ok(!jump(r, 2.55));
}
// Steering just before touching down is retained for a few frames. A
// forgotten input, a released button or a slow landing cannot start a drift.
for (const [lastSteer, held, speed, expected] of [
  [1.24, true, 29, -1],
  [1.11, true, 29, 0],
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
  assert.equal(r.stunts[0].axis, "z");
  assert.equal(r.stunts[0].sign, -side);
  flight(r, 1.41, true, noop);
  assert.ok(r.height > 1.5, "Boosted roll clears the road");
  flight(r, 1.75, true, noop);
  assert.equal(r.stunts, null);
  assert.equal(r.boost, 2, "A roll cannot refresh itself");
}
for (const [move, axis] of [
  ["360", "y"],
  ["Flip", "x"],
  ["Roll", "z"],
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
    arms: [new Group()],
    wheels: [new Group()],
  };
  rig.wheels[0].position.y = 0.4;
  takeoff(rig, 1);
  assert.ok(perform(rig, 1.1, move));
  assert.equal(rig.stunts[0].axis, axis);
  const middle = rig.stunts[0].start + rig.stunts[0].duration / 2;
  flight(rig, middle, true, noop);
  pose(rig, middle, 0.016, 0.2);
  assert.ok(Math.abs(Math.abs(rig.m.rotation[axis]) - Math.PI) < 0.12);
  assert.ok(rig.arms[0].rotation.x < -0.7 && rig.wheels[0].rotation.x > 0);
  flight(rig, 1.84, true, noop);
  pose(rig, 1.84, 0.016, 0.2);
  assert.ok(Math.abs(rig.m.rotation[axis]) < 0.05 && rig.stunts === null);
}
const amg = { ...racer(), topSpeed: handling[2][0] };
assert.equal(amg.topSpeed, 186 * 0.44704);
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
for (const difficulty of [0, 1, 2, 3]) {
  const r = racer();
  if (!difficulty) hop(r, 1);
  else takeoff(r, 1);
  for (let j = 0; j < Math.max(1, difficulty); j++) {
    const t = 1.08 + j * 0.16;
    flight(r, t, true, noop);
    assert.ok(perform(r, t));
    r.lastTrick = t;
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
  const events = roadside(
    new Group(),
    city,
    {
      length: 500,
      frame: () => ({ pos: new Vector3(), yaw: 0 }),
      streets: [
        { start: 0, end: 200 },
        { start: 200, end: 400 },
      ],
    },
    [r],
    noop,
  );
  r.d = city === 3 ? 116.5 : 114;
  r.shield = 6;
  for (let i = 0; i < 500; i++) events.tick(i * 0.01);
  assert.equal(r.hit, 0);
  r.shield = 0;
  r.cut = route.cuts[0];
  for (let i = 0; i < 500; i++) events.tick(i * 0.01);
  assert.equal(r.hit, 0);
  r.cut = null;
  for (let i = 0; i < 500; i++) events.tick(i * 0.01);
  assert.ok(r.hit > 0, "No event collision in city " + city);
  if (city === 2) {
    r.d = 314;
    r.hit = 0;
    r.x = 4;
    events.tick(6);
    assert.ok(r.hit > 6);
  }
  events.dispose();
  const victory = renderSong(city, true);
  assert.ok(victory.every(Number.isFinite) && victory.length > 22050 * 20);
  const data = renderSong(city);
  assert.ok(data.every(Number.isFinite) && data.length > 22050 * 45);
  for (let offset = 0; offset < data.length; offset += 22050) {
    assert.ok(
      data.subarray(offset, offset + 22050).some((v) => Math.abs(v) > 0.1),
    );
  }
  console.log(songs[city].title, (data.length / 22050).toFixed(1) + "s");
}

for (const car of handling) {
  if (car === handling[2]) continue;
  assert.ok(car[0] < handling[2][0] && car[1] > handling[2][1]);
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
assert.ok(Math.abs(carA.lateral + carB.lateral - 1) < 0.00001);
const node = new Group();
for (const steer of [-0.8, 0, 0.8]) {
  const frame = { grade: 0.11, cross: 0.06, yaw: 0 };
  alignKart(node, frame, steer);
  const up = new Vector3(0, 1, 0).applyQuaternion(node.quaternion);
  assert.ok(up.distanceTo(new Vector3(0.06, 1, -0.11).normalize()) < 1e-6);
}
console.log("Slopes, variable landings, momentum and wheel contact passed.");
