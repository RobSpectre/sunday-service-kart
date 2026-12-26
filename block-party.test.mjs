import { markers } from "./paint-markers.js";
import assert from "node:assert/strict";
import { Group } from "three";
import { advance, courseCurve } from "./routes.js";
import { cloudCarnival, pumpkinParade, localDesktopCircuits, racePads } from "./catalog.js";
import { flight, progressSpeed, steerKart, takeoff } from "./driving.js";
import { followRoad } from "./dynamics.js";
import { paintballs } from "./paintballs.js";
import { assistToggle } from "./assist-toggle.js";
import {
  RAMP, POP, GATES, firstBuild, validBuild, placeStations, startStars,
  runStation, hasStar, collectStar, popRange, aimAtBalloon,
} from "./block-party.js";

const custom = [GATES, RAMP, POP, GATES, RAMP, POP];
assert.deepEqual(firstBuild, [RAMP, POP, GATES, RAMP, POP, GATES]);
for (const bad of [null, "123123", [], Array(6), [RAMP, POP, , GATES, RAMP, POP],
  firstBuild.slice(1), [...firstBuild, POP],
  ...[-1, 3, 1.5, null, "0", NaN].map(n => [n, ...firstBuild.slice(1)])]) {
  assert.equal(validBuild(bad), false);
  if (bad != null) assert.throws(() => placeStations({}, bad), /six/);
}

// Use actual route splines and pad locations without building any scenery.
for (const { id, name } of localDesktopCircuits) {
  const route = courseCurve(id);
  route.pads = racePads(id, route);
  const stations = placeStations(route, firstBuild);
  const edited = placeStations(route, custom);
  assert.deepEqual(stations.map(s => s.type), firstBuild, name);
  assert.deepEqual(edited.map(s => s.type), custom, name);
  assert.deepEqual(edited.map(s => s.d), stations.map(s => s.d), name);
  for (const [i, s] of stations.entries()) {
    const at = name + " station " + (i + 1);
    assert.equal(s.index, i, at);
    assert.equal(s.end, s.d + (s.type === RAMP ? 18 : 0), at);
    assert.ok(s.d >= 102 && s.d <= route.length - 94, at);
    if (i) assert.ok(s.d - stations[i - 1].d >= 150, at);
    for (const c of route.cuts)
      assert.ok(s.d <= c.start - 48 || s.d >= c.end + 55, at + " near a fork");
    for (const p of route.pads)
      assert.ok(p.type === "crate" ? s.d <= p.d - 25 || s.d >= p.d + 15 :
        s.d <= p.d - 48 || s.d >= p.d + p.size + 55, at + " near a " + p.type);
    if (id === cloudCarnival || id === pumpkinParade) {
      // Every slot can become a ramp without hiding an ordinary pad.
      const launches = route.pads.filter(p => p.type !== "crate");
      assert.ok(launches.every(p => s.d <= p.d - 85 || s.d >= p.d + p.size + 85), at);
      const tolerance = id === pumpkinParade ? 90 : 60;
      assert.ok(Math.abs(s.d - (i + .5) * route.length / 6) < tolerance, at + " spacing");
    }
    const maxBend = id === pumpkinParade ? .18 : .35;
    for (const offset of [-30, -20, -10, 10, 20, 30])
      assert.ok(route.frame(s.d).f.dot(route.frame(s.d + offset).f) >= Math.cos(maxBend), at + " on a bend");
  }
}

const route = courseCurve(0);
route.pads = racePads(0, route);
const stations = placeStations(route, firstBuild);
const [ramp, pop, gate] = stations;
function kart(x = 0, id = 6) {
  const r = { id, x, d: 0, v: 22, air: 0, height: 0, cut: null, boost: 0, base: new Group() };
  startStars(r, stations);
  return r;
}
function cross(r, d, time = 1, gap = 1) {
  r.d = d;
  runStation(r, d - gap, time);
}

// Run the same unsteered kart on each bonus course. Turning assist off gives
// the driver the whole road, while the assisted kart stays near the ramps.
for (const id of [cloudCarnival, pumpkinParade]) {
  const course = courseCurve(id);
  function widestLine(assisted) {
    const r = { d: 0, x: -2.6, turn: 0, v: 64 };
    let widest = 0;
    for (let tick = 0; tick < 6000 && r.d < course.length; tick++) {
      const ground = course.frame(r.d, r.x, r.cut);
      followRoad(r, ground);
      const bend = course.frame(r.d + 5, 0, r.cut).f.dot(ground.side);
      steerKart(r, 1 / 60, 0, bend, 12, false, assisted);
      advance(course, r, progressSpeed(r, bend) / 60);
      widest = Math.max(widest, Math.abs(r.x));
    }
    assert.ok(r.d >= course.length);
    return widest;
  }
  assert.ok(widestLine(true) < 6.5);
  assert.ok(widestLine(false) > 7.5);
}

{
  const r = kart();
  cross(r, ramp.d);
  assert.equal(r.ramp.p.type, "party");
  assert.equal(r.stars, 0);
  takeoff(r, 1);
  flight(r, 1.3, false);
  cross(r, ramp.end, 1.3);
  assert.ok(hasStar(r, ramp) && r.stars === 1 && r.nextStation === pop);
  assert.equal(collectStar(r, ramp, 0, 2), false);
  assert.equal(r.starAt, 1.3);
  cross(r, pop.d); // Skip the target without firing.
  assert.ok(!hasStar(r, pop) && r.nextStation === gate);
  startStars(r, placeStations(route, null));
  cross(r, gate.d);
  assert.equal(r.stars, 0);
  assert.ok(!hasStar(r, ramp) && !r.nextStation && !r.boost && !aimAtBalloon(r));
}

for (const x of [-4.2, 4.2]) {
  const r = kart(x);
  cross(r, ramp.end); // Passing underneath the hoop doesn't count.
  cross(r, pop.d);
  cross(r, gate.d, 3);
  assert.ok(r.v > 22 && r.boost === 4.5 && r.stars === 1 && hasStar(r, gate));
  assert.equal(r.starSlot, x < 0 ? 0 : 1);
  cross(r, gate.d, 4);
  assert.equal(r.boost, 4.5);
  assert.equal(r.stars, 1);
}
for (const miss of [{ cut: {} }, { height: 7 }, { x: -9 }, { finished: 0 }, { gap: 9 }]) {
  const r = kart();
  cross(r, ramp.end);
  cross(r, pop.d);
  Object.assign(r, miss);
  cross(r, gate.d, 2, miss.gap);
  assert.ok(!r.stars && !r.boost && r.v === 22);
}

{
  const r = kart();
  for (const s of stations) {
    assert.ok(collectStar(r, s, 0, s.index));
    assert.ok(!collectStar(r, s, 1, s.index + 1));
  }
  assert.equal(r.stars, 6);
  assert.ok(!r.nextStation && stations.every(s => hasStar(r, s)));
  startStars(r, stations);
  r.finished = 0;
  assert.equal(collectStar(r, pop, 0, 1), false);
  assert.equal(r.stars, 0);
}

// A driver holding the item button pops the balloon at the crossing only.
{
  const r = kart();
  cross(r, ramp.end);
  r.actionHeld = true;
  cross(r, pop.d);
  assert.ok(hasStar(r, pop));
}

// Fire two overlapping volleys on foot. Two seats share the same target
// and the last driver is computer controlled.
{
  const scene = new Group();
  const racers = [0, 0, 5, -5].map((x, i) => {
    const r = kart(x, 6 + i);
    cross(r, ramp.end);
    r.d = pop.d - popRange - 1;
    assert.equal(aimAtBalloon(r), null);
    r.d += 1 + i * 4;
    assert.equal(aimAtBalloon({ ...r, cut: {} }), null);
    assert.equal(aimAtBalloon({ ...r, finished: 0 }), null);
    return r;
  });
  Object.assign(racers[3], { cpu: true, count: 3 });
  const match = paintballs(scene, route, racers, racers[0], assert.fail);
  for (const r of racers) Object.assign(r, { marker: markers[0], onFoot: true, v: 0 });
  for (let tick = 0; tick < 110; tick++) {
    const time = 3 + tick / 60;
    if (tick === 0 || tick === 28)
      for (const r of racers.slice(0, 3)) match.shoot(r, time);
    match.step(time, 1 / 60);
    if (tick === 28) assert.ok(racers.every(r => !r.stars), "Paint must reach a balloon");
  }
  assert.deepEqual(racers.map(r => r.starSlot), [1, 1, 2, 0]);
  for (const r of racers) {
    assert.ok(r.stars === 1 && hasStar(r, pop) && r.nextStation === gate);
    assert.ok(!r.tags && !r.boost && r.v === 0 && r.starAt < 4);
  }
  assert.equal(scene.children.length, 0);
  match.dispose();
}

// A browser-like storage boundary lets us test malformed saves, persistence
// and private browsing without reading or writing the developer's profile.
const original = Object.getOwnPropertyDescriptor(globalThis, "localStorage");
const saved = new Map();
const storage = {
  getItem: key => saved.get(key) ?? null,
  setItem: (key, value) => saved.set(key, String(value)),
};
Object.defineProperty(globalThis, "localStorage", { configurable: true, value: storage });
try {
  const { profile, loadProfile, setBuild, setPet, setAssist, lapKey, buildCode, recordStars, bestStars } =
    await import("./party-profile.js");
  assert.ok(profile.enabled && profile.assist.every(Boolean));
  assert.deepEqual(profile.buddies.slice(6), [0, 1, 2, 3, 0, 1]);
  saved.set("ssk.v2.party.build", "[0,1,2,3,0,1]");
  saved.set("ssk.v2.party.assist", "[false,1,null]");
  saved.set("ssk.v2.party.buddies", "{");
  assert.deepEqual(loadProfile(), { ...profile, assist: [false, true, true, true], build: firstBuild });
  saved.clear();

  const keys = new Set([lapKey(0, null)]);
  for (let i = 0; i < 3 ** 6; i++) {
    const plan = Array.from(i.toString(3).padStart(6, "0"), Number);
    assert.ok(validBuild(plan));
    keys.add(lapKey(0, plan));
  }
  assert.equal(keys.size, 730, "All layouts and classic racing have separate lap records");
  assert.ok(!keys.has(lapKey(1, firstBuild)));
  assert.equal(buildCode(firstBuild), "123123");
  const edit = custom.slice();
  setBuild(edit, false);
  edit.fill(RAMP);
  setBuild([POP]);
  assert.deepEqual(loadProfile().build, custom);
  assert.equal(loadProfile().enabled, false);
  setBuild(firstBuild);
  assert.equal(loadProfile().enabled, true);
  setPet(8, -1);
  setPet(8, 99);
  assert.equal(loadProfile().buddies[8], -1);

  // Toggle P2 mid-turn. Both seats receive exactly the same steering input.
  const seats = [0, 1].map(i => ({ x: 5.2, v: 46, turn: 0, assisted: profile.assist[i] }));
  const button = { classList: new Set(), setAttribute(k, v) { this[k] = v; } };
  assistToggle(button, 1, seats[1].assisted, (i, on) => {
    seats[i].assisted = on;
    setAssist(i, on);
  });
  function turn(ticks) {
    for (let i = 0; i < ticks; i++)
      seats.forEach(r => steerKart(r, 1 / 60, 1, 0, 12, false, r.assisted));
  }
  turn(12);
  assert.deepEqual(seats[0], seats[1]);
  button.onclick();
  assert.equal(button["aria-pressed"], "false");
  assert.deepEqual(loadProfile().assist, [true, false, true, true]);
  assert.deepEqual(JSON.parse(saved.get("ssk.v2.party.assist")), profile.assist);
  // The weaker assist lets P1 steer past the old line. Re-enable P2
  // before the unassisted kart is already committed to hitting the wall.
  turn(9);
  assert.ok(seats[0].x > 6 && seats[0].x < 6.5 && seats[1].x > 7);
  const before = seats[1].x;
  button.onclick();
  turn(1);
  assert.ok(seats[1].x > before, "Switching assist on must preserve outward momentum");
  turn(59);
  assert.ok(seats.every(r => r.x > 6 && r.x < 6.5 && r.v === 46));

  saved.set("ssk.v2.party.stars.0", "7");
  assert.equal(bestStars(0), 0);
  const record = (...scores) => recordStars(0, scores.map(stars => ({ stars })));
  assert.equal(record(2, 4, 3, 0, 7, 5.5), 4);
  assert.equal(record(1, 4), 0);
  assert.equal(saved.get("ssk.v2.party.stars.0"), "4");
  storage.setItem = storage.getItem = () => { throw new Error("Storage unavailable"); };
  assert.equal(record(6), 2);
  assert.equal(bestStars(0), 6);
  assert.equal(bestStars(1), 0);
} finally {
  if (original) Object.defineProperty(globalThis, "localStorage", original);
  else delete globalThis.localStorage;
}
console.log("Block Party courses, stars, balloons, local profiles and steering switches passed.");
