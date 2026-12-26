import assert from "node:assert/strict";
import { drive, shift, watchDirection, way } from "./dynamics.js";
import { progressSpeed, speedLimit, steerKart } from "./driving.js";
import { explore, turnRound } from "./free-drive.js";
import { handling } from "./models.js";
import { inView, travelView } from "./motion.js";
import { crossFlag, raceDistance } from "./race-finish.js";
import { collect, draft } from "./rewards.js";
import { advance, courseCurve } from "./routes.js";
import { Vector3 } from "three";

const dt = 1 / 60;
const kart = (id = 6, extra) => ({ x: 0, d: 200, v: 0, turn: 0, yaw: 0, heading: 0, lateral: 0, slide: 0,
  level: 0, charge: 0, air: 0, boost: 0, hit: 0, coins: 0, travel: 0, lap: 1, assisted: true,
  topSpeed: handling[id][0], ...extra });

// Feed the same pedals the race does, on a flat straight.
function hold(r, id, seconds, gas, brake) {
  const [top, accel, , brakes, grass] = handling[id];
  const speeds = [];
  for (let i = 0; i < seconds * 60; i++) {
    drive(r, i * dt, dt, gas, brake, speedLimit(r, i * dt, top, grass), accel, brakes);
    speeds.push(r.v);
  }
  return speeds;
}

for (const id of handling.keys()) {
  const ahead = kart(id), back = kart(id);
  assert.deepEqual(hold(back, id, 12, false, true), hold(ahead, id, 12, true, false), "Kart " + id + " is slower backwards");
  assert.ok(back.reverse && !ahead.reverse && back.v > 0 && !back.braking);

  // The other pedal brakes first. It never flips a moving kart around.
  let last = back.v;
  while (back.reverse) {
    drive(back, 0, dt, true, false, back.topSpeed, handling[id][1], handling[id][3]);
    assert.ok(back.v < last || !back.reverse && back.v < 1);
    last = back.v;
  }
  hold(back, id, 12, true, false);
  assert.equal(back.v, ahead.v);
}
{
  const r = kart();
  hold(r, 6, 2, true, true);
  assert.ok(!r.v && !r.reverse, "Both pedals hold the kart still");
}

// Left is the left of the way it is travelling. The nose sees a mirror image.
for (const dir of [-1, 1]) {
  const ahead = kart(6, { v: 40 }), back = kart(6, { v: 40, reverse: true });
  for (let i = 0; i < 40; i++) {
    steerKart(ahead, dt, dir, 0, 12, false, true);
    steerKart(back, dt, dir, 0, 12, false, true);
  }
  assert.ok(ahead.x * dir > 1);
  assert.ok(Math.abs(ahead.x + back.x) < 1e-9);
}

const route = courseCurve(0), { length } = route;
{
  // Back over the line on lap two, then drive forward again. No lap appears
  // and none is lost, however often it happens.
  const r = kart(6, { d: 6, lap: 2, completedDistance: length, v: 30 });
  const start = raceDistance(r);
  for (let pass = 0; pass < 3; pass++)
    for (const reverse of [true, false]) {
      shift(r, reverse);
      for (let i = 0; i < 40; i++) {
        const old = r.d;
        advance(route, r, way(r) * progressSpeed(r, 0) * dt);
        assert.ok(!crossFlag(r, old, r.x, length, 60, dt));
      }
      assert.equal(r.d < 0, reverse);
      assert.equal(r.lap, 2);
    }
  assert.ok(Math.abs(raceDistance(r) - start) < 1e-6);
}
for (const cut of route.cuts) {
  // In at one end of a shortcut, back out of it, and in again.
  const r = kart(6, { d: cut.start - 5, x: cut.lane });
  advance(route, r, 30);
  assert.equal(r.cut, cut);
  advance(route, r, -30);
  assert.ok(!r.cut && Math.abs(r.d - cut.start + 5) < 1e-6 && Math.abs(r.x - cut.lane) < 1e-6);
  const far = kart(6, { d: cut.end + 5, x: cut.lane });
  advance(route, far, -30);
  assert.equal(far.cut, cut);
  advance(route, far, 30);
  assert.ok(!far.cut && Math.abs(far.d - cut.end - 5) < 1e-6);
}

{
  // Pavement gives road speed whichever way the kart points, and grass does not.
  const stats = handling[6];
  const run = (lane, turn, reverse) => {
    const r = kart(6, { d: 300, assisted: false, reverse });
    let straight = 0, paved = false;
    for (let i = 0; i < 600; i++) {
      const { pos, yaw } = route.frame(300, lane);
      r.exploring = { x: pos.x, z: pos.z, yaw: yaw + turn, paved };
      const at = r.exploring;
      explore(route, r, i * dt, dt, 0, reverse, stats, Infinity, !reverse);
      paved = at.paved;
      if (!r.exploring) straight++;
    }
    return { v: r.v, straight };
  };
  const right = run(0, 0, false), wrong = run(0, Math.PI, false), backwards = run(0, Math.PI, true);
  assert.ok(right.straight && !wrong.straight, "A kart facing backwards keeps the wheel");
  assert.ok(right.v > stats[4] + 5);
  for (const other of [wrong, backwards]) assert.ok(Math.abs(other.v - right.v) < .5, other.v + " against " + right.v);
  assert.ok(run(11, Math.PI, false).v <= stats[4] + .5);
}

{
  // Coins and the slipstream work in either direction of travel.
  const token = { d: 100, x: 0, next: 0, cut: undefined };
  const r = kart(6, { d: 99.5, reverse: true, v: 30 });
  assert.ok(collect(r, [token], route, 100.2, 1));
  assert.equal(r.coins, 1);
  const lead = kart(6, { d: 90, v: 50, reverse: true }), chaser = kart(6, { d: 100, v: 50, reverse: true });
  for (let i = 0; i < 70; i++) draft(chaser, [lead, chaser], dt, i * dt);
  assert.ok(chaser.slipEnd > 0);
  assert.ok(!draft(kart(6, { d: 100, v: 50 }), [lead], dt, 0));
}

{
  // The view turns once for a committed change, at a bounded rate, and
  // never for a dab of the brake or rocking on the spot.
  const f = new Vector3(0, 0, 1), side = new Vector3(-1, 0, 0);
  const ground = { f, side, grade: .1, pos: new Vector3() };
  const r = kart(6, { v: 20, reverse: true }), view = {};
  assert.equal(travelView(view, r, ground, dt).f.z, 1);
  for (let i = 0; i < 20; i++) watchDirection(r);
  assert.ok(!r.backing);
  let last = 0;
  for (let i = 0; i < 120; i++) {
    watchDirection(r);
    travelView(view, r, ground, dt);
    assert.ok(view.turn >= last && view.turn - last <= 6.4 * dt + 1e-9);
    last = view.turn;
  }
  const behind = travelView(view, r, ground, dt);
  assert.ok(r.backing && behind.f.z < -.999 && behind.side.x > .999 && behind.grade < 0 && behind.facing === -1);
  r.reverse = false;
  for (let i = 0; i < 90; i++) { watchDirection(r); travelView(view, r, ground, dt); }
  assert.ok(!r.backing && view.turn === 0);
  for (let i = 0; i < 200; i++) {
    r.reverse = i % 16 < 8;
    r.braking = i % 8 < 3;
    watchDirection(r);
    assert.ok(!r.backing);
  }
}
for (const id of [6, 8, 9]) for (const side of [-1, 1]) {
  // With help on, a wheel held at a crawl brings the kart right round, inside
  // the road. Help then keeps the new way at full speed. A start never turns.
  const r = kart(id, { d: 300 }), stats = handling[id];
  let clock = 0, widest = 0;
  const go = (seconds, gas, brake, dir) => {
    for (let i = 0; i < seconds * 60; i++) {
      clock += dt;
      turnRound(route, r, dir, clock, dt);
      if (r.exploring) {
        explore(route, r, clock, dt, dir, brake, stats, Infinity, gas);
        widest = Math.max(widest, Math.abs(r.exploring ? r.exploring.lane ?? 99 : r.x));
      } else {
        steerKart(r, dt, dir, 0, stats[2], brake, true);
        drive(r, clock, dt, gas, brake, speedLimit(r, clock, stats[0], stats[4]), stats[1], stats[3]);
        advance(route, r, way(r) * progressSpeed(r, 0) * dt);
      }
    }
  };
  go(2, true, false, side);
  assert.ok(!r.exploring && r.v > 30);
  go(1, true, false, 0);
  while (r.v > 8) go(dt, false, true, 0);
  go(1, false, false, side);
  assert.ok(r.exploring?.turning === side);
  go(3, true, false, side);
  assert.ok(r.exploring && Math.cos(r.exploring.slant) < -.8, "Turned right round");
  const from = r.exploring.at;
  go(5, true, false, 0);
  assert.ok(r.v > stats[0] - 1 && r.exploring.paved && Math.cos(r.exploring.slant) < -.9);
  assert.ok(route.wrap(from - r.exploring.at) > 150 && widest < 8, "Stays on the road the other way: " + [from, r.exploring.at, widest]);
  while (r.v > 8) go(dt, false, true, 0);
  go(1, false, false, side);
  go(3, true, false, side);
  go(1, true, false, 0);
  assert.ok(!r.exploring && Math.abs(r.heading) < .2 && r.v > 15, "And back again");
}
for (const assisted of [true, false]) {
  // Turning round just after the start and driving back over the line is
  // not a lap, however it comes back.
  const r = kart(6, { assisted, d: 40, lap: 1, completedDistance: 0, stations: [], pals: [] }), stats = handling[6];
  let clock = 5;
  const go = (n, gas, turned) => {
    for (let i = 0; i < n; i++) {
      clock += dt;
      if (r.exploring) explore(route, r, clock, dt, 0, false, stats, Infinity, gas);
      else {
        const old = r.d;
        drive(r, clock, dt, gas, false, stats[0], stats[1], stats[3]);
        advance(route, r, progressSpeed(r, 0) * dt);
        crossFlag(r, old, r.x, length, clock, dt);
      }
      if (turned != null && r.exploring) r.exploring.yaw = route.frame(r.exploring.at ?? r.d).yaw + turned;
    }
  };
  for (let pass = 0; pass < 2; pass++) {
    const { pos, yaw } = route.frame(r.d);
    r.exploring = { x: pos.x, z: pos.z, yaw: yaw + Math.PI };
    go(200, true, Math.PI);
    assert.ok(r.exploring.at > length / 2, "Behind the line at " + r.exploring.at);
    r.exploring.yaw += Math.PI;
    go(1, true);
    assert.ok(!r.exploring && r.d < 0 && r.d > -300, "Rejoined at " + r.d);
    if (!pass) {
      // Back up the road once more from behind the line.
      const { pos, yaw } = route.frame(r.d);
      r.exploring = { x: pos.x, z: pos.z, yaw: yaw + Math.PI, owed: 1 };
      go(120, true, Math.PI);
      r.exploring.yaw += Math.PI;
      go(1, true);
      assert.ok(!r.exploring && r.d < -60 && r.d > -500, "Rejoined again at " + r.d);
    }
    while (r.d < 40) go(1, true);
    assert.equal(r.lap, 1);
    r.v = 0;
  }
}
{
  // Rivals stay in the picture when it turns round, and Rear shows the others.
  const r = kart(), field = { exploring: { x: 0, z: 0, yaw: 3 } };
  assert.ok(inView(r, 60, 1) && !inView(r, -60, 1) && !inView(r, 60, 1, true) && inView(r, -60, 1, true));
  assert.ok(inView(r, -60, -1) && !inView(r, 60, -1) && inView(r, 60, -1, true));
  assert.ok(inView(field, 60, 1) && inView(field, -60, 1) && !inView(field, -140, 1));
}
console.log("Reverse speed, wrong way pace, no backward laps and the reverse view passed.");
