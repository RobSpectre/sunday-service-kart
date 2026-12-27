import assert from "node:assert/strict";
import { Scene } from "three";
import { courseCurve } from "./routes.js";
import { localCups, racePads } from "./catalog.js";
import { firstBuild, placeStations, RAMP, startStars } from "./block-party.js";
import { classHandling } from "./models.js";
import { followRoad, paceScale } from "./dynamics.js";
import { leaveRoad } from "./free-drive.js";
import { nearbyKart, recover, resetKart, runBack, slideAboard, splash, startKart, stopped, switchKart, tumble, walk } from "./kart-party.js";
import { evading } from "./footwork.js";
import { signature } from "./trick-table.js";
import { flight, jump, ride, starFull, startGrind, takeoff, tendCombo } from "./tricks.js";
import { markers } from "./paint-markers.js";
import { canTag } from "./paint-aim.js";
import { kartItems } from "./kart-items.js";
import { items } from "./pickups.js";
import { weight } from "./kart-ratings.js";
import { canThrow, catchLanding, crashPrompt, crashStep, itemThrow, jolt, landingSoon, longest, onApproach, passOn,
  protection, ram, riding, saveWindow, throwKart } from "./crash.js";

const dt = 1 / 60, { abs, acos, hypot, max, min, PI, sign } = Math;
let seed = 20261226;
const random = () => (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
const between = (a, b) => a + (b - a) * random();
const pick = list => list[Math.floor(random() * list.length)];

const speeds = [50, 100, 200].map(cc => ({ cc, stats: classHandling(cc) }));
function racer(id, change = {}) {
  const { cc, stats } = change.cc ? speeds.find(s => s.cc === change.cc) : speeds[1];
  const r = { id, count: id, d: 0, x: 0, cut: null, v: 0, height: 0, air: 0, coins: 0, boost: 0, travel: 0,
    lateral: 0, heading: 0, yaw: 0, turn: 0, lap: 1, fate: 77, classScale: 1 };
  startKart(r);
  Object.assign(r, { topSpeed: stats[id][0] }, change, { cc });
  return r;
}
const road = where => {
  const route = courseCurve(where);
  route.pads = racePads(where, route);
  route.stations = placeStations(route, firstBuild);
  return route;
};
const corners = [[.93,-.95,1.22],[-.93,-.95,1.22],[.93,-.95,-1.22],[-.93,-.95,-1.22],[.62,.62,-.1],[-.62,.62,-.1]];
function lift(q, [x, y, z]) {
  const [a, b, c, w] = q, tx = 2 * (b*z - c*y), ty = 2 * (c*x - a*z), tz = 2 * (a*y - b*x);
  return y + w*ty + c*tx - a*tz;
}
const upright = q => 1 - 2 * (q[0] ** 2 + q[2] ** 2);
const angleTo = (p, q) => 2 * acos(min(1, abs(p.reduce((s, n, i) => s + n * q[i], 0))));

// Follow one crash to the end and hold it to every limit on the way.
function follow(route, r, time, label) {
  const c = r.crash, start = { d: r.d, x: r.x, v: r.v, cut: r.cut, lap: r.lap };
  const last = { q: [...c.q], y: c.y, d: r.d, x: r.x };
  let t = time, peak = 0, half;
  const reverse = !!r.reverse;
  while (r.crash) {
    t += dt;
    followRoad(r, route.frame(r.d, r.x, r.cut));
    crashStep(route, r, t, dt);
    assert.ok(t - time <= longest + 1e-6, label + " lasts " + (t - time));
    assert.ok(abs(r.d - last.d) < (start.v * 1.01 + (c.kind === "peanut" ? 30 : 0)) * paceScale * dt * max(1, start.cut?.ratio ?? 1) + .001,
      label + " jumps along " + (r.d - last.d));
    if (r.cut === start.cut) assert.ok(abs(r.x - last.x) < .31, label + " jumps across " + (r.x - last.x));
    assert.ok(abs(c.y - last.y) < .6, label + " jumps up " + (c.y - last.y));
    assert.ok(angleTo(last.q, c.q) < 1.05, label + " snaps round by " + angleTo(last.q, c.q));
    for (const p of corners) assert.ok(c.y + lift(c.q, p) > -1e-6, label + " goes through the road");
    assert.ok(c.y - riding < 7, label + " leaves for space");
    assert.ok(r.cut || r.d < route.length, label + " is carried over the line");
    if (r.crash) assert.ok(r.air > 0 && !canThrow(r, t) && !canTag({}, r, t), label + " can be juggled");
    peak = max(peak, c.y - riding);
    if (t - time > (c.big ? .7 : .35)) half ??= c.q.map(n => Math.round(n * 20)).join();
    Object.assign(last, { y: c.y, d: r.d, x: r.x });
    last.q = [...c.q];
  }
  const seconds = t - time, way = reverse ? -1 : 1;
  assert.ok(upright(c.q) > .999 && abs(c.y - riding) < .01, label + " does not land on its wheels");
  assert.ok(abs(Math.atan2(2 * (c.q[0]*c.q[2] + c.q[3]*c.q[1]), 1 - 2 * (c.q[0]**2 + c.q[1]**2))) < .01, label + " lands askew");
  assert.deepEqual([r.height, r.air, r.lap, !!r.reverse], [0, 0, start.lap, reverse]);
  assert.ok(r.v >= .35 * start.v - 1e-9 && r.v <= .6 * start.v + 1e-9, label + " keeps " + r.v / start.v);
  assert.ok(way * (r.d - start.d) <= start.v * paceScale * seconds * (start.cut?.ratio ?? 1) + .01, label + " gains road");
  assert.ok(way * (r.d - start.d) >= -.01, label + " is thrown back " + (r.d - start.d));
  // A shortcut joins the main road close to its edge.
  assert.ok(abs(r.x) <= (r.cut ? 2.71 : max(start.cut ? 6.5 : 5.61, abs(start.x) - .5)), label + " lands off the road at " + r.x);
  assert.ok(abs(r.safeUntil - t - protection) < 1e-9 && !canThrow(r, t + protection - .01));
  return { seconds, peak, half, flips: c.flips, keep: r.v / (start.v || 1), end: t, c };
}

const kinds = [...new Set(itemThrow.filter(Boolean)), "peanut", "bump", "spin", "shot"];
const big = new Set(["peck", "twister", "pumpkin", "mud", "mallet", "balloon", "barrel", "pad", "storm", "peanut"]);
const courses = localCups.flatMap(c => c.tracks), routes = new Map(courses.map(id => [id, road(id)]));
const tally = { small: [], big: [] }, shapes = new Map(kinds.map(k => [k, []]));
let crashes = 0, close = 0, shortcuts = 0;

// Every course: anywhere on the lap, on forks, backing up, on the verge, just
// before the line and just before a star hoop, at every engine class.
for (const [where, route] of routes) {
  for (let i = 0; i < 290; i++) {
    const { cc } = pick(speeds), id = Math.floor(random() * 12), kind = kinds[i % kinds.length];
    const r = racer(id, { cc, reverse: i % 9 === 4, crashes: i, count: i % 12, coins: 5 });
    startStars(r, route.stations);
    r.d = between(0, route.length - 5);
    // The computer can take over a kart far out in a field and drive it back.
    r.x = i % 6 ? between(-6, 6) : i % 4 ? between(-8.2, 8.2) : between(-14, 14);
    r.v = i % 13 === 5 ? 0 : between(4, r.topSpeed * 1.35);
    r.heading = between(-.3, .3);
    r.yaw = between(-.5, .5);
    if (i % 10 === 1) { r.d = route.length - between(.7, 60); close++; }
    const cut = i % 10 === 2 && route.cuts.length ? pick(route.cuts) : null;
    if (cut) { Object.assign(r, { cut, d: between(cut.start, cut.end - .1), x: between(-3.8, 3.8) }); shortcuts++; }
    const hoop = route.stations.find(s => s.type === RAMP);
    if (i % 10 === 3) Object.assign(r, { d: hoop.d - between(40.1, 95), nextStation: hoop, cut: null });
    else if (!cut) r.nextStation = route.stations.find(s => s.d > r.d);
    if (r.reverse) r.v = min(r.v, 24);
    if (!canThrow(r, 0)) { assert.ok(onApproach(r)); continue; }
    const from = r.d, to = r.nextStation;
    throwKart(r, 0, kind, { side: between(-1, 1), along: random() < .5 ? 1 : -1 });
    const result = follow(route, r, 0, `${kind} ${i} on course ${where} at ${cc}cc`);
    if (to?.type === RAMP && from < to.d && !r.reverse)
      assert.ok(r.d <= to.d - 14.9, "Too near the hoop: " + (to.d - r.d));
    // Never put down on top of a ramp or a rail it did not start on.
    if (!r.cut && !cut && !r.reverse) for (const p of route.pads) {
      if (p.type === "crate" || from >= p.d - 8 || r.d < p.d || r.d > p.d + (p.type === "rail" ? p.size : 6)) continue;
      assert.ok(abs(r.x - p.x) > 2.4, `${kind} lands on a ${p.type} at ${r.x - p.x}`);
    }
    tally[big.has(kind) ? "big" : "small"].push(result);
    shapes.get(kind).push([result.seconds.toFixed(1), result.peak.toFixed(1), result.half].join(" "));
    crashes++;
  }
}
const mean = (list, key) => list.reduce((sum, r) => sum + r[key], 0) / list.length;
const small = mean(tally.small, "seconds"), large = mean(tally.big, "seconds");
assert.ok(crashes > 4500 && close > 400 && shortcuts > 200, [crashes, close, shortcuts].join());
assert.ok(small > .8 && small < 1.05, "Small crashes last " + small);
assert.ok(large > 1.4 && large < 1.75, "Big crashes last " + large);
assert.ok(tally.big.every(r => r.seconds > 1.1) && mean(tally.big, "peak") > 2.5 && mean(tally.small, "peak") < 2);
assert.ok(tally.big.filter(r => r.flips >= 2).length > tally.big.length * .3, "Plenty of double flips");
// Hardly any two alike in height, length and attitude halfway through.
for (const [kind, seen] of shapes) assert.ok(new Set(seen).size > .5 * seen.length, `${kind}: ${new Set(seen).size} of ${seen.length}`);

const flat = routes.get(20);
const clear = d => ({ d, x: 0, v: 60 });
// The same race always throws the same kart the same way, and the hit decides
// the direction.
{
  const run = (change, push) => {
    const r = racer(3, { ...clear(300), ...change });
    throwKart(r, 5, "balloon", push);
    const { c } = r.crash ? { c: r.crash } : {}, trace = [];
    for (let t = 5 + dt; r.crash; t += dt) { crashStep(flat, r, t, dt); trace.push(r.x, r.d, ...c.q); }
    return { trace, x: r.x };
  };
  assert.deepEqual(run({}, { side: 1 }).trace, run({}, { side: 1 }).trace);
  assert.notDeepEqual(run({}, { side: 1 }).trace, run({ fate: 78 }, { side: 1 }).trace);
  assert.notDeepEqual(run({}, { side: 1 }).trace, run({ crashes: 4 }, { side: 1 }).trace);
  assert.ok(run({}, { side: 1 }).x > 1 && run({}, { side: -1 }).x < -1, "Away from the burst");
}

// A press just before or just after touchdown sticks the landing. One press
// too early is forgiven, mashing neither helps nor hurts, and the computer
// never does it.
{
  function attempt(press, kind = "barrel", crashes = 0) {
    const r = racer(4, { ...clear(300), crashes });
    throwKart(r, 0, kind, { side: .4 });
    let t = 0, touch;
    for (let i = 1; i < 200; i++) {
      t = i * dt;
      const soon = landingSoon(r) && (r.crash.leg.time - r.crash.t);
      if (press({ i, t, soon, touch, r })) catchLanding(r, t);
      const hits = r.crash?.hits;
      if (r.crash) crashStep(flat, r, t, dt);
      if ((r.crash?.hits ?? hits + 1) > hits && touch == null) touch = t;
    }
    return r;
  }
  let early = 0, late = 0, forgiven = 0;
  for (let n = 0; n < 40; n++) {
    let done = false;
    const before = attempt(({ soon }) => !done && soon && soon < saveWindow - dt && (done = true), "bell", n);
    if (done && before.spill.saved) {
      early++;
      assert.equal(before.kartNote, "Nice save!");
      assert.ok(before.v >= 45 && before.boost > 0, "Kept " + before.v);
    }
    done = false;
    const after = attempt(({ r, t }) => !done && r.spill && t - r.spill.at > .15 && (done = true), "bell", n);
    if (after.spill.saved) late++;
    // Too soon once or twice, then right on time.
    const hasty = most => {
      let left = most, timed = false;
      return attempt(({ i, soon }) => soon && soon < saveWindow - dt ? !timed && (timed = true) : left && i % 3 === 0 && left--, "bell", n);
    };
    const saved = hasty(1).spill.saved;
    if (saved) forgiven++;
    assert.equal(saved, before.spill.saved, "One early press changed something");
    assert.ok(!hasty(2).spill.saved, "Two early presses were forgiven");
    const mash = attempt(({ i }) => i % 7 === 0, "bell", n), idle = attempt(() => false, "bell", n);
    assert.ok(!mash.spill.saved && mash.v === idle.v && mash.d === idle.d, "Mashing changed something");
    assert.ok(idle.v <= 36 && !idle.spill.saved);
  }
  assert.ok(early > 25 && late > 25 && forgiven > 25, "Saves " + [early, late, forgiven]);
  const r = racer(4, clear(300));
  throwKart(r, 0, "storm");
  assert.equal(crashPrompt(r), "Whoa!");
}

// Protected drivers stay on their wheels.
for (const change of [{ shield: 9 }, { safeUntil: 9 }, { finished: 3 }, { onFoot: true }, { exploring: {} }, { air: .2 },
    { rail: {} }, { ramp: {} }, { driverHP: 0 }, { nextStation: { type: RAMP, d: 330 } }])
  assert.ok(!canThrow(racer(2, { ...clear(300), ...change }), 5), JSON.stringify(change));

// A heavy kart pops a much lighter one, but never at 50cc, never gently and
// never the other way round. A kart coming down passes on one pop only.
{
  const pair = (cc, v) => [racer(1, { cc, d: 300, x: .6, v }), racer(2, { cc, d: 302.5, x: 0, v: 30 })];
  for (const cc of [50, 100, 200]) {
    const [heavy, light] = pair(cc, 55);
    assert.equal(ram(heavy, light, 3, 1.4, .8), cc > 50);
    assert.equal(!!light.crash, cc > 50);
    assert.ok(!heavy.crash && !ram(heavy, light, 3.1, 1.4, .8), "Once is enough");
  }
  assert.ok(!ram(...pair(200, 34), 3, 1.4, .8), "A nudge");
  assert.ok(!ram(...pair(200, 55), 3, 1, .9), "Two of a size");
  assert.ok(!ram(...pair(200, 55), 3, .8, 1.4), "A light kart bounces off");
  const field = [0, 1, 2, 3, 4].map(i => racer(i, { d: 300 + i * .7, x: i * .4, v: 40 }));
  throwKart(field[0], 0, "tumble", { side: 1 });
  let popped = 0;
  for (let t = dt; t < 3; t += dt) for (const r of field) if (r.crash) {
    crashStep(flat, r, t, dt);
    if (passOn(r, field, t)) popped++;
  }
  assert.equal(popped, 1);
  assert.ok(field.every(r => (r.crashes ?? 0) <= 1));
}

// Blasters at close range. The table is the number of hits that stop a kart.
const hits = { Rocket: 1, Scope: 2, Cannon: 2, Lever: 2, Plasma: 3, Scatter: 3, Burst: 5, Grape: 7, Whirl: 11, Spritz: 9,
  Bubble: 4, Zap: 3, Portal: 3 };
for (const m of markers) {
  const count = onFoot => {
    const r = racer(5, { ...clear(300), x: 1, onFoot });
    let n = 0, moved = 0;
    for (let t = 0; !stopped(r) && n < 20; t += 5) {
      const v = r.v;
      assert.ok(splash(r, m, t, null, null, { side: 1, along: 0 }), m.name);
      n++;
      if (r.crash) follow(flat, r, t, m.name);
      else if (!stopped(r) && !onFoot) {
        moved = max(moved, r.lateral);
        assert.ok(r.rock.size > .05 && r.rock.size <= .62 && abs(r.v - v) < 3);
      }
      Object.assign(r, { lateral: 0, v: 60, d: 300, x: 1 });
    }
    if (!onFoot && n > 1) assert.ok(moved > .4 || r.crashes > 1, m.name + " shoves " + moved);
    return n;
  };
  assert.equal(count(false), hits[m.name], m.name);
  assert.equal(count(true), Math.ceil(100 / (1.5 * max(m.driver, m.kart))), m.name + " on foot");
}
{
  // From the side a cannonball sends a kart over, a spritz only rocks it.
  const [a, b] = [racer(5, clear(300)), racer(5, clear(300))];
  jolt(a, markers.find(m => m.name === "Cannon"), 1, { side: -1, along: 0 });
  jolt(b, markers.find(m => m.name === "Spritz"), 1, { side: -1, along: 0 });
  assert.equal(!!a.crash, 6.6 / weight(5) > 5.5);
  assert.ok(!b.crash && b.lateral < 0 && b.rock.side < 0);
}

// Knocked out anywhere: the empty kart comes to rest on the road short of the
// line, nobody climbs in while it rolls, and the driver always gets back.
for (const [where, route] of routes) for (let i = 0; i < 12; i++) {
  const r = racer(i, { v: between(0, 90), x: between(-6, 6), crashes: i, d: i % 4 === 1 ? route.length - between(.7, 9) : between(1, route.length - 9) });
  startStars(r, route.stations);
  r.nextStation = route.stations.find(s => s.d > r.d);
  const cut = i % 4 === 2 && route.cuts.length ? pick(route.cuts) : null;
  if (cut) Object.assign(r, { cut, d: between(cut.start, cut.end - 1), x: between(-3, 3) });
  const from = r.d;
  followRoad(r, route.frame(r.d, r.x, r.cut));
  splash(r, markers[4], 1, null, null, { side: between(-1, 1), along: between(-1, 1) });
  let t = 1, rested, landed;
  while (r.onFoot || r.ejection) {
    t += dt;
    if (r.ejection || r.kart.crash) tumble(r, route, t, dt);
    else runBack(r, route, [r], t, dt);
    if (t - 1 > 1.3) r.kart.hp = r.driverHP = 100;
    if (r.kart.crash) assert.notEqual(nearbyKart(r, [r], t), r);
    else rested ??= t - 1;
    if (!r.ejection) landed ??= t - 1;
    if (rested === t - 1 && !cut && from < route.length - 40)
      assert.ok(r.kart.d > r.d, `The kart should be ahead: ${r.kart.d - r.d}`);
    assert.ok(t < 4.6, `Never got back on course ${where}: ${r.d} ${r.kart.d}`);
  }
  assert.ok(rested <= longest && landed > 1.6 && landed <= longest, [rested, landed].join());
  assert.ok(r.d < route.length && abs(r.x) <= 6 && hypot((r.d - from) / (r.cut?.ratio ?? 1)) < 18, `Shell went ${r.d - from}`);
}

// Out in a field the kart turns over on the spot and the driver lands behind.
for (let i = 0; i < 24; i++) {
  const r = racer(i % 12, { d: 420, x: i % 2 ? 16 : -16, v: 5 * (i % 5), crashes: i, assisted: false });
  assert.ok(leaveRoad(flat, r), "Off into the grass");
  const from = { ...r.exploring };
  splash(r, markers[4], 1, null, null, { side: 1, along: .2 });
  let t = 1;
  while (r.onFoot || r.ejection) {
    t += dt;
    if (r.ejection || r.kart.crash) tumble(r, flat, t, dt);
    else runBack(r, flat, [r], t, dt);
    if (t > 2.3) r.kart.hp = r.driverHP = 100;
    assert.ok(t < 5, "Never got back in the field");
  }
  assert.ok(r.exploring && hypot(r.exploring.x - from.x, r.exploring.z - from.z) < .5, "The kart wandered off");
}

// A crash cuts every trick short, wherever the driver is. What was banked is
// safe, what was not is gone, and nothing is left over for the landing.
{
  const drive = (r, ticks, script = {}) => {
    for (let i = 0; i < ticks; i++) {
      const time = r.clock = (r.clock ?? 1) + dt, now = script[i] ?? {};
      tendCombo(r, time, dt);
      if (now.press && !catchLanding(r, time)) jump(r, time, now.side ?? 0, now.brake, flat);
      if ("held" in now) r.button = now.held;
      if (r.crash) { crashStep(flat, r, time, dt); continue; }
      ride(r, time, r.button, 0, false, flat);
      if (r.air) flight(r, time);
      if (r.rail) r.height = 1.06;
    }
    return r;
  };
  const up = change => {
    const r = racer(6, { ...clear(300), clock: 1, ...change });
    takeoff(r, 1, flat);
    return r;
  };
  const down = { press: true, held: true }, tap = { press: true, held: false };
  // Off a ramp with one flip, until so many seconds are left of the jump.
  const flown = left => {
    const r = drive(up(), 20, { 2: tap });
    while (r.air > left) drive(r, 1);
    return r;
  };
  const states = {
    combo: () => { const r = drive(flown(0), 4); assert.ok(r.combo && !r.air); return r; },
    wheelie: () => { const r = drive(flown(.1), 24, { 0: down }); assert.ok(r.manual > 12 && r.combo); return r; },
    grab: () => { const r = drive(up(), 30, { 2: down }); assert.ok(r.grab && r.height > 1); return r; },
    flip: () => { const r = drive(up(), 12, { 2: tap }); assert.ok(r.stunts.length && r.spun < 1); return r; },
    star: () => {
      const r = drive(up({ star: starFull }), 12, { 2: { ...tap, brake: true } });
      assert.equal(r.stunts[0].id, signature(6));
      return r;
    },
    grind: () => { const r = racer(6, clear(300)); startGrind(r, 300, { size: 60, x: 1 }, 1, false); return drive(r, 20); },
  };
  for (const [name, make] of Object.entries(states)) for (const how of ["item", "paint"]) {
    const r = make(), { height, star } = r, high = r.air > 0 || !!r.rail;
    if (how === "item") {
      // Things on the road pass under a kart in the air or on a rail.
      assert.equal(canThrow(r, r.clock), !high, name);
      if (high) continue;
      throwKart(r, r.clock, "barrel");
    } else {
      assert.ok(splash(r, markers[4], r.clock, null, null, { side: 1, along: 0 }), name);
      assert.ok(abs(r.kart.crash.y - riding - height) < 1e-9, "The shell starts from where the trick was");
    }
    assert.equal(r.comboCall.kind, "bail", name);
    assert.ok(!r.combo && !r.grab && !r.stunts && !r.rail && !r.manual && !r.press && r.star === star, name + " goes on");
    assert.ok(!r.bestCombo && r.boost === 0, name + " still pays");
    if (how === "paint") continue;
    // Holding on to the button through the whole crash starts nothing new.
    drive(r, 150);
    assert.ok(!r.crash && !r.manual && !r.combo && !r.air && r.boost === 0, name);
    // Off a crash the next press is an ordinary hop again.
    drive(r, 3, { 0: tap });
    assert.ok(r.hopping && r.air);
  }
}

// Nobody gets out, gets in or calls for help in the middle of a crash.
{
  const r = racer(4, clear(300)), thief = racer(5, { d: 300, x: 1.5 });
  thief.onFoot = true;
  throwKart(r, 0, "barrel");
  for (let t = dt; r.crash; t += dt) {
    const { d, x } = r, c = r.crash;
    switchKart(r, [r, thief], t);
    resetKart(r, t);
    switchKart(thief, [thief, r], t);
    assert.ok(!r.onFoot && r.crash === c && r.d === d && r.x === x && r.kart.id === 4);
    Object.assign(thief, { onFoot: true, d, swapUntil: 0 });
    crashStep(flat, r, t, dt);
  }
  switchKart(r, [r], 3);
  assert.ok(r.onFoot, "Free to leave again");
}

// Thrown out at speed, then back with every move there is. A slide only goes
// through the door once the kart has stopped rolling, and every shot on the
// way misses a roll.
for (const [name, action] of [["run", 0], ["roll", 16], ["slide", 6], ["jump", 1]]) for (let i = 0; i < 6; i++) {
  const r = racer(i * 2, { ...clear(400), crashes: i });
  splash(r, markers[4], 1, null, null, { side: i % 2 ? 1 : -1, along: 0 });
  const hp = r.driverHP;
  let t = 1, shots = 0;
  while (r.onFoot || r.ejection) {
    t += dt;
    recover(r, t, false);
    const rolling = !!r.kart.crash;
    tumble(r, flat, t, dt);
    if (r.ejection) continue;
    const dx = r.kart.x - r.x, dd = r.kart.d - r.d, gap = hypot(dx, dd);
    walk(r, flat, dt, dx / gap, dd / gap, gap < 7 || action === 16 ? action : 0, true);
    r.safeUntil = 0;
    if (evading(r)) {
      assert.ok(!canTag({}, r, t) && !splash(r, markers[4], t), "Hit in the middle of a " + name);
      shots++;
    }
    if (!slideAboard(r, [r], t) && gap < 2) switchKart(r, [r], t);
    if (!r.onFoot) assert.ok(!rolling && !r.kart.crash, "Climbed into a rolling kart");
    assert.ok(t < 6, name + " never got back");
  }
  assert.ok(!r.foot && !r.returning && r.driverHP === hp && r.d < 440, name + " leaves something behind");
  if (action === 6) assert.equal(r.kartNote, "Slid right in!");
  if (action === 16) assert.ok(shots > 10);
}

// Every item that hits a rival throws it, takes two coins and paints nobody
// by accident.
{
  const course = { ...flat, cuts: [], pads: [] };
  for (const type of items.keys()) {
    const field = [racer(6, { d: 300, x: 0, v: 0, coins: 5 }), racer(7, { d: 316, v: 0, coins: 5 })];
    const [owner, target] = field;
    if (type === 11 || type === 12) target.d = 284;
    if ([1, 13, 16].includes(type)) target.d = type === 13 ? 304 : 297;
    // The twister weaves and the pumpkin runs off to one side.
    if (type === 8 || type === 12) target.x = type === 8 ? 3.5 : 4.4;
    const game = kartItems(new Scene(), course, field, [owner], 42, () => {}, () => {});
    Object.assign(owner, { item: type, ready: 0, peppers: 1 });
    game.use(owner, 1);
    let kind;
    for (let i = 1; i < 330; i++) {
      const t = 1 + i * dt;
      game.step(t, dt);
      if (target.crash) { kind ??= target.crash.kind; crashStep(course, target, t, dt); }
    }
    game.dispose();
    assert.equal(kind, itemThrow[type], items[type]);
    assert.equal(target.coins, kind ? 3 : 5, items[type]);
    assert.ok(!owner.crash && owner.coins === 5 && target.driverHP === 100);
  }
}
console.log(`${crashes} crashes on ${courses.length} courses: small ${small.toFixed(2)} s, big ${large.toFixed(2)} s, longest ${
  max(...tally.big.map(r => r.seconds)).toFixed(2)} s, highest ${max(...tally.big.map(r => r.peak)).toFixed(1)} m, speed kept ${
  (100 * min(...tally.big.map(r => r.keep).filter(k => k > .1))).toFixed(0)} to ${(100 * max(...tally.small.map(r => r.keep))).toFixed(0)}%.`);
console.log("Saves, mashing, protection, rams, blaster hits, knockouts and item crashes passed.");
