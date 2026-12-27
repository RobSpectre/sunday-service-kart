import assert from "node:assert/strict";
import { Group, Vector3 } from "three";
import { courseCurve } from "./routes.js";
import { localCups, racePads } from "./catalog.js";
import { placeStations, firstBuild, startStars, runStation, RAMP, GATES } from "./block-party.js";
import { followRoad, paceScale } from "./dynamics.js";
import { boost, updateDrift } from "./driving.js";
import { pose } from "./motion.js";
import { names } from "./models.js";
import { hang } from "./kart-ratings.js";
import { tricks, flips, grabs, grinds, followUps, nextFlip, signature, command, rolls } from "./trick-table.js";
import { airTime, boostSeconds, comboScore, flight, grindPick, holdTicks, hop, jump, lazyShare, linkTime, loseCombo, ride,
  showOff, starFull, starMost, startGrind, takeoff, tendCombo } from "./tricks.js";
import { bestCombo, callText, comboLine, comboTotal } from "./trick-hud.js";

// A race must play out the same on every machine.
const { random } = Math;
Math.random = () => assert.fail("A trick rolled dice");

const dt = 1 / 60;
const kart = (extra = {}) => ({ id: 6, kart: { id: 6, hp: 100 }, x: 0, d: 0, v: 38, topSpeed: 39, lateral: 0,
  boost: 0, air: 0, height: 0, chain: 0, slide: 0, turn: 0, yaw: 0, level: 0, charge: 0, floor: 0, grade: 0, run: 1, ...extra });
// One kart on a flat road. The script says which button is down on a tick,
// as "side brake" or just held, in the order race.js does things.
function drive(r, ticks, script = {}, from = r.clock ?? 1) {
  for (let i = 0; i < ticks; i++) {
    const time = r.clock = from + (i + 1) * dt;
    tendCombo(r, time, dt);
    const now = script[i] ?? {};
    if (now.press) jump(r, time, now.side ?? 0, now.brake);
    if ("held" in now) r.button = now.held;
    else if (now.press) r.button = false;
    const dir = now.dir ?? 0;
    updateDrift(r, time, dt, r.button, dir, 0, () => {});
    ride(r, time, r.button, dir, !!now.slow);
    if (r.air) flight(r, time);
  }
  return r;
}
const ramp = (extra, auto = false) => {
  const r = kart({ clock: 1, ...extra });
  takeoff(r, 1, {});
  r.offRamp = auto;
  return r;
};
const press = (move, held = false) => ({ press: true, side: [0, -1, 1][move % 3], brake: move > 2, held });
const ids = r => (r.combo?.list ?? []).map(e => e.id);

// The book. Every flip ends on its wheels, every name is said once.
{
  const list = tricks.filter(Boolean);
  assert.equal(new Set(list.map(t => t.name)).size, list.length);
  for (const { turn, points, name } of list) {
    assert.ok(points > 0 && points % 5 === 0, name);
    if (turn) assert.ok(turn.every(Number.isInteger) && turn.some(Boolean), name + " lands crooked");
  }
  const links = followUps.flatMap((row, from) => row.map((to, press) => [from, press, to]).filter(Boolean));
  assert.ok(links.length >= 12);
  for (const [from, , to] of links) assert.ok(tricks[to].points > tricks[from].points, tricks[to].name);
  assert.equal(new Set(names.map((_, id) => tricks[signature(id)].name)).size, 12);
}

// A short press is a flip as the button comes up, a long one is a grab.
for (let move = 0; move < 6; move++) {
  let r = drive(ramp(), 12, { 4: press(move, true), 9: { held: false } });
  assert.deepEqual(ids(r), [flips[move]]);
  assert.ok(r.stunts.length === 1 && !r.grab);
  r = drive(ramp(), 13, { 4: press(move, true) });
  assert.deepEqual(ids(r), [grabs[move]], "Held for " + holdTicks + " ticks");
  assert.ok(!r.stunts);
  const early = r.combo.sum;
  drive(r, 24);
  assert.ok(r.combo.sum >= early + 60, "Points tick up while it is held");
  drive(r, 60, { 0: { held: false } });
  assert.ok(!r.air && !r.grab && r.comboCall?.kind !== "sketchy");
}
// What the second and third press make of the first.
for (const [presses, ...want] of [
  [[1, 1, 1], 2, 7, 8], [[2, 2, 2], 3, 9, 10], [[0, 0, 0], 1, 11, 12], [[0, 1], 1, 13], [[0, 2, 2], 1, 14, 27],
  [[1, 0, 1], 2, 15, 26], [[2, 0], 3, 16], [[1, 2], 2, 17], [[2, 1], 3, 18], [[3, 3], 4, 19], [[4, 4], 5, 21],
  [[5, 5], 6, 22], [[3, 0], 4, 23], [[1, 3], 2, 4],
]) {
  const script = {};
  presses.forEach((move, i) => (script[3 + 11 * i] = press(move)));
  const r = drive(ramp(), 40, script);
  assert.deepEqual(ids(r), want, presses.join());
  drive(r, 60);
  assert.ok(!r.air && !r.stunts && r.spun === 0);
}
assert.equal(nextFlip(19, 3), 20);
assert.equal(nextFlip(undefined, 4), 5);
// A press too close to the ground is not a trick.
assert.deepEqual(ids(drive(ramp(), 100, { 58: press(1) })), []);

// Nothing pressed off a ramp. The kart shows off by itself, and not always
// the same way.
{
  const seen = new Set();
  for (let leaps = 0; leaps < 40; leaps++) {
    const r = drive(ramp({ leaps }, true), 20);
    assert.equal(ids(r).length, 1);
    seen.add(ids(r)[0]);
  }
  assert.deepEqual([...seen].sort(), flips);
}

// Grabbing the ground: no points for that grab, and never a crash.
{
  const r = drive(ramp(), 75, { 3: press(1), 26: press(3, true) });
  assert.ok(!r.air && !r.combo && !r.manual && r.v === 38);
  assert.equal(r.comboCall.kind, "sketchy");
  assert.equal(r.comboCall.score, 175, "The flip before it still counts, times one");
  assert.equal(callText(r.comboCall), "Sketchy! +175");
}
// A trick in a hop is the little grab for that direction, one per hop.
for (let move = 0; move < 6; move++) {
  const r = drive(kart(), 14, { 0: press(0), 5: press(move), 9: press(move) });
  assert.ok(r.hopping);
  assert.deepEqual(ids(r), [grabs[move]]);
}

// Down with the button held and the wheel straight: up on the back wheels.
{
  const land = held => {
    const r = drive(ramp(), 30, { 3: press(1), 24: press(0) });
    while (r.air > 0.2) drive(r, 1);
    drive(r, 1, { 0: { ...press(0), held } });
    while (r.air) drive(r, 1);
    return r;
  };
  const r = land(true);
  drive(r, 40);
  assert.ok(r.manual > 30 && ids(r).at(-1) === 50 && !r.air);
  assert.ok(r.combo.gap === 0, "The combo waits for the front wheels");
  drive(r, 2, { 0: { held: false } });
  assert.ok(r.air > 0.7 && !r.hopping && !r.manual, "The spring lets go");
  assert.equal(land(false).manual, 0);
  // A quarter of a second in, the wheel makes it a slide.
  const s = land(true);
  drive(s, 6);
  assert.ok(s.manual);
  for (let i = 0; i < 25; i++) drive(s, 1, { 0: { dir: 1 } });
  assert.ok(!s.manual && s.slide === 1 && ids(s).includes(51));
  // Held for ever it jumps by itself, once.
  const t = land(true);
  drive(t, 80);
  assert.ok(t.air && !t.manual);
  drive(t, 200);
  assert.ok(!t.air && !t.manual && !t.combo);
  // No jumping over a sky ramp somebody is about to hit.
  const u = land(true);
  drive(u, 40);
  u.nextStation = { type: RAMP, d: u.d + 12 };
  drive(u, 3, { 0: { held: false } });
  assert.ok(!u.air && !u.manual);
}

// The wheel picks the grind, a new push changes it once.
for (const [dir, brake, id] of [[0, false, 40], [-1, false, 41], [1, false, 42], [0, true, 43], [1, true, 43]]) {
  const r = kart({ d: 100, clock: 1 });
  startGrind(r, 100, { size: 40, x: 2 }, dir, brake);
  assert.equal(r.rail.id, id);
  for (let i = 0; i < 30; i++) drive(r, 1, { 0: { dir, slow: brake } });
  assert.deepEqual(ids(r), [id], "What was already held changes nothing");
  assert.equal(r.combo.sum, tricks[id].points + 75);
  drive(r, 1, { 0: { dir: dir === 1 ? -1 : 1 } });
  drive(r, 5);
  drive(r, 5, { 0: { dir: -1 }, 3: { dir: 1 } });
  assert.equal(ids(r).length, 2);
  // Off the end of the whole rail there is always a trick waiting.
  r.d = 140;
  takeoff(r, r.clock, {});
  assert.ok(r.offRail && !r.rail);
  drive(r, 12);
  assert.equal(ids(r).at(-1), 13);
}
assert.ok(grinds.length === 6 && command(1, true) === 5);

// The sum of the points times the number of different tricks. The same one
// again counts half and adds nothing to the multiplier.
{
  const r = drive(ramp(), 72, { 3: press(1), 20: press(0) });
  assert.ok(!r.air);
  assert.equal(comboScore(r.combo), (175 + 300) * 2);
  assert.equal(comboTotal(r.combo), "475 × 2");
  const kick = r.boost - r.landed;
  assert.ok(Math.abs(kick - boostSeconds(475)) < 1e-6, "The landing kicks at once");
  drive(r, 60);
  assert.ok(!r.combo && r.comboCall.score === 950 && r.bestCombo.score === 950 && r.star === 950);
  const bank = r.comboCall.at;
  assert.ok(Math.abs(bank - r.landed - linkTime) < 0.03);
  assert.ok(Math.abs(r.boost - bank - (boostSeconds(950) - boostSeconds(475))) < 1e-6 || r.boost > bank);
  takeoff(r, r.clock, {});
  r.offRamp = false;
  drive(r, 60, { 3: press(1), 16: press(3), 32: press(1) });
  assert.deepEqual(ids(r), [2, 4, 2]);
  assert.equal(r.combo.sum, 175 + 200 + 87.5);
  assert.equal(comboScore(r.combo), 462 * 2);
}
assert.ok(boostSeconds(1e6) === 2.4 && boostSeconds(125) < 0.36, "However long the line, the push is capped");
// A second ramp in the same line pays for its own tricks once more, and the
// end of the line still pays on top.
{
  const r = drive(ramp(), 72, { 3: press(1) });
  const first = r.combo.paid;
  assert.ok(r.combo && Math.abs(first - boostSeconds(175)) < 1e-6);
  takeoff(r, r.clock, {});
  r.offRamp = false;
  r.boost = 0;
  drive(r, 72, { 3: press(3) });
  assert.ok(Math.abs(r.boost - r.landed - boostSeconds(200)) < 1e-6, "The second ramp pays less");
  r.boost = 0;
  drive(r, 40);
  assert.equal(r.comboCall.score, 750);
  assert.ok(Math.abs(r.boost - r.comboCall.at - boostSeconds(750) + boostSeconds(200)) < 1e-6);
}
// What the kart does by itself off a ramp pays less than the same by hand.
{
  const lazy = drive(ramp({}, true), 74), [id] = ids(lazy);
  assert.ok(!lazy.air && !lazy.combo.asked);
  assert.ok(Math.abs(lazy.boost - lazy.landed - lazyShare * boostSeconds(tricks[id].points)) < 1e-6);
  const keen = drive(ramp({}, true), 74, { 3: press(1) });
  assert.ok(keen.combo.asked && Math.abs(keen.boost - keen.landed - boostSeconds(keen.combo.sum)) < 1e-6);
}
// Plain hops only pause the clock, so a child on the button still gets paid.
// The same little trick again cannot keep a combo going for a lap.
for (const gap of [6, 7, 8, 9, 10, 15, 21, 40]) {
  const r = kart({ clock: 1 });
  let longest = 0, banks = 0, call = null;
  for (let i = 0; i < 60 * 40; i++) {
    drive(r, 1, i % gap ? { 0: { held: i % gap < 4 } } : { 0: press(i / gap % 3, true) });
    longest = Math.max(longest, r.combo?.list.length ?? 0);
    if (r.comboCall && r.comboCall !== call) banks++;
    call = r.comboCall ?? call;
  }
  assert.ok((banks > 1 || gap > 10) && longest < 30, "Drumming every " + gap + " ticks: " + banks + " combos of up to " + longest);
}

// A hit takes what was not banked. Nothing happens without a combo.
{
  const r = drive(ramp(), 20, { 3: press(1) });
  loseCombo(r);
  assert.ok(!r.combo && !r.stunts && !r.chain && r.air > 0);
  assert.equal(callText(r.comboCall), "Bail!");
  drive(r, 80);
  assert.ok(!r.air && r.boost === 0 && !r.bestCombo && !r.star);
  const s = kart({ clock: 1 });
  loseCombo(s);
  assert.ok(!s.comboCall);
  const t = drive(ramp(), 20, { 3: press(1) });
  t.crash = {};
  drive(t, 2);
  assert.ok(!t.combo && t.comboCall.kind === "bail");
  assert.equal(jump(t, t.clock), false);
  // The rail carries on after a hit, without a combo.
  const u = kart({ clock: 1 });
  startGrind(u, 0, { size: 90, x: 0 }, 0, false);
  loseCombo(u);
  drive(u, 20);
  assert.ok(u.rail && !u.combo);
}
// Out of the kart or over the line, the combo is safe and pays no boost.
for (const end of [{ onFoot: true }, { finished: 1.3 }]) {
  const r = Object.assign(drive(ramp(), 20, { 3: press(1) }), end);
  tendCombo(r, 1.4, dt);
  assert.ok(!r.combo && r.boost === 0 && r.bestCombo.score === 175);
}

// Banked points fill the star. Then brake and jump is the driver's own move.
{
  const r = kart();
  for (let i = 0; i < 4; i++) {
    r.combo = { list: [{ id: 1, points: 9999 }], sum: 9999, kinds: 1, gap: linkTime, paid: 9 };
    tendCombo(r, 1 + i, dt);
    assert.equal(r.star, Math.min(starFull, starMost * (i + 1)));
  }
  for (const [id] of names.entries()) for (const move of [3, 4, 5]) {
    const own = drive(ramp({ id, star: starFull }), 5, { 3: press(move, true) });
    assert.deepEqual(ids(own), [signature(id)]);
    assert.equal(own.star, 0);
    drive(own, 110);
    assert.ok(!own.air && own.comboCall.score === 1000);
  }
  assert.deepEqual(ids(drive(ramp({ star: starFull }), 12, { 3: press(1) })), [2], "Only with the brake");
  assert.deepEqual(ids(drive(ramp({ star: starFull - 1 }), 12, { 3: press(3) })), [4], "Only when it is full");
  assert.deepEqual(ids(drive(ramp({ star: starFull }, true), 12)), [signature(6)], "Off a ramp it comes by itself");
}
// A turbo side hop still rolls, and still does not feed its own turbo.
for (const side of [-1, 1]) {
  const r = kart({ clock: 1 });
  boost(r, 1, 48, 1);
  drive(r, 90, { 0: press(side < 0 ? 1 : 2) });
  assert.ok(!r.air && r.boost === 2);
  assert.equal(r.comboCall.text, tricks[rolls[side < 0 ? 0 : 1]].name);
}

// The line on the screen keeps the newest four.
{
  const list = [1, 13, 31, 41, 50].map(id => ({ id, points: 100 }));
  assert.equal(comboLine({ list: list.slice(0, 2) }), "Shove-It + 360 Flip");
  assert.equal(comboLine({ list }), "… + 360 Flip + Melon + Boardslide + Manual");
  assert.equal(comboTotal({ sum: 1250.5, kinds: 4 }), "1,250 × 4");
  assert.equal(callText({ kind: "bank", score: 5000 }), "+5,000 Sweet!");
  assert.equal(callText({ kind: "bank", score: 350 }), "+350");
  const best = [{}, { bestCombo: { score: 12350, count: 5 } }, { bestCombo: { score: 175, count: 1 } }];
  assert.equal(bestCombo(best), "<span>Best combo 12,350 · 5 tricks · P2</span>");
  assert.equal(bestCombo(best.slice(2)), "<span>Best combo 175 · 1 trick</span>");
  assert.equal(bestCombo(best.slice(0, 1)), "");
}

// Computer drivers: something different most of the time, always finished
// before the ground, and the same again for the same seat and jump.
{
  const run = (id, seat) => {
    const r = kart({ id, clock: 1 }), log = [];
    for (let n = 0; n < 24; n++) {
      if (n % 3 === 2) {
        startGrind(r, 0, { size: 30, x: 0 }, ...grindPick(r));
        r.d = 30;
      }
      takeoff(r, r.clock, {});
      for (let i = 0; i < 170 || r.combo || r.manual || r.air; i++) {
        const time = (r.clock += dt);
        tendCombo(r, time, dt);
        ride(r, time, showOff(r, time, seat));
        if (r.air) flight(r, time);
        assert.notEqual(r.comboCall?.kind, "sketchy");
        assert.ok(i < 900, "Still showing off");
        if (r.comboCall?.at === time) log.push(r.comboCall.text);
      }
    }
    return log;
  };
  const all = new Set();
  for (let id = 0; id < 12; id++) {
    const log = run(id, id);
    assert.deepEqual(log, run(id, id));
    assert.ok(new Set(log).size > 12, "Always the same tricks from " + names[id]);
    log.forEach(line => line.split(" + ").forEach(name => all.add(name)));
  }
  for (const t of tricks) if (t && t.id > 23 && ![24, 25, 51].includes(t.id)) assert.ok(all.has(t.name) || t.id < 30, t.name);
}

// Bigger air on the real courses. The long jump never flies past anything
// the ordinary jump would leave on the road, clears no gate and still goes
// through every hoop.
let longer = 0, jumps = 0;
for (const id of localCups.flatMap(cup => cup.tracks)) {
  const route = courseCurve(id);
  route.pads = racePads(id, route);
  const stations = placeStations(route, firstBuild);
  route.pads = route.pads.filter(p => p.type === "crate" || !stations.some(s =>
    s.type === RAMP && s.d > p.d - 85 && s.d < p.d + p.size + 85));
  const spots = [...route.pads.filter(p => p.type !== "crate").map(p => p.d + 6), ...stations.map(s => s.d - 30)];
  for (let d = 40; d < route.length - 80; d += 97) spots.push(d);
  for (const start of spots) for (const v of [24, 44, 70, 100]) {
    const fly = big => {
      const r = kart({ d: start, v, stations, id: 1 });
      followRoad(r, route.frame(start));
      takeoff(r, 1, big ? route : null);
      let low = 9, high = 0;
      for (let i = 1; r.air; i++) {
        r.d += v * paceScale * r.run * dt;
        followRoad(r, route.frame(r.d));
        flight(r, 1 + i * dt);
        for (const s of stations) if (s.type === GATES && Math.abs(route.wrap(r.d) - s.d) < 1) high = Math.max(high, r.height);
        assert.ok(i < 150 && r.height < 9);
        low = Math.min(low, r.height);
      }
      return { d: r.d, high, time: r.landed - 1 };
    };
    const plain = fly(false), big = fly(true);
    jumps++;
    longer += big.time / plain.time;
    assert.ok(big.time > plain.time - 0.04, "Shorter than before");
    assert.ok(big.high < 5.5, "Over the gates");
    const missed = p => plain.d <= p && big.d > p;
    assert.ok(!stations.some(s => s.type !== 1 && missed(s.d)), "Flew over a block on course " + id);
    assert.ok(!route.pads.some(p => missed(p.d)), "Flew over a pad on course " + id);
  }
  for (const s of stations.filter(s => s.type === RAMP)) for (const v of [24, 44, 70, 100]) {
    const r = kart({ d: s.d - 1, v });
    startStars(r, stations);
    r.nextStation = s;
    let time = 1;
    for (let i = 0; i < 200 && r.nextStation === s; i++) {
      const old = r.d;
      r.d += v * paceScale * dt;
      time += dt;
      followRoad(r, route.frame(r.d));
      if (r.ramp && r.d - r.ramp.start >= 6) takeoff(r, time, route);
      if (r.air) flight(r, time);
      runStation(r, old, time);
    }
    assert.ok(r.stars === 1, `Missed the hoop at ${v} m/s on course ${id}`);
  }
}
assert.ok(longer / jumps > 1.1, "Hardly any longer: " + longer / jumps);
console.log(`${jumps} jumps, on average ${(longer / jumps).toFixed(2)} times as long.`);
assert.ok(airTime({}, kart()) >= 1.1 * hang(6) - 1e-9);

// The drawing always ends where it began: kart level, driver in the seat.
Math.random = random; // three.js names its objects with it.
{
  const joint = (x, y, z) => { const g = new Group(); g.position.set(x, y, z); g.side = Math.sign(x); return g; };
  const rig = () => ({ m: new Group(), base: new Group(), rider: joint(0, 1.717, 0.08), head: joint(0, 2, 0.1), neck: new Vector3(0, 2, 0.1),
    neckOffset: new Vector3(0, 2 - 1.717, 0.02), arms: [joint(-0.471, 1.157, 0.08), joint(0.471, 1.157, 0.08)],
    legs: [-0.232, 0.232].map(x => Object.assign(joint(x, 0.78, 0), { shin: new Group() })), wheels: [joint(1, 0.6, 0.5), joint(1, 0.4, -1.1)], thrust: 0, heading: 0, travel: 0 });
  const scripts = [{}, ...Array.from({ length: 6 }, (_, m) => ({ 3: press(m), 14: press(m), 25: press(m) })),
    ...Array.from({ length: 6 }, (_, m) => ({ 3: press(m, true), 40: { held: false } })), { 3: press(3, true) }];
  for (let id = 0; id < 12; id++) for (const [n, script] of scripts.entries()) {
    const r = ramp({ id, kart: { id, hp: 100 }, ...rig(), star: n % 2 ? starFull : 0 }, true);
    for (const leg of r.legs) leg.visible = false;
    let out = 0;
    for (let i = 0; i < 130; i++) {
      drive(r, 1, script[i] ? { 0: script[i] } : {});
      pose(r, r.clock, dt, 0);
      out = Math.max(out, r.rider.position.distanceTo(new Vector3(0, 1.717, 0.08)));
      for (const part of [r.m, r.head, r.rider, ...r.arms, ...r.legs, ...r.legs.map(leg => leg.shin)])
        assert.ok([...part.position, ...part.quaternion].every(Number.isFinite));
    }
    assert.ok(out < 4.5);
    if (n > 6) assert.ok(out > 0.3, "Nobody left the seat");
    const turn = 2 * Math.PI;
    for (const k of ["x", "y", "z"]) assert.ok(Math.abs(r.m.rotation[k] - Math.round(r.m.rotation[k] / turn) * turn) < 0.05);
    assert.deepEqual([...r.rider.position, r.rider.rotation.x, r.rider.rotation.y, r.rider.rotation.z].map(v => +v.toFixed(9)), [0, 1.717, 0.08, 0, 0, 0]);
    assert.ok(r.legs.every(leg => !leg.visible && leg.shin.rotation.x === 0) && r.arms.every((arm, i) => arm.position.distanceTo(new Vector3(i ? 0.471 : -0.471, 1.157, 0.08)) < 1e-9), "Limbs mixed up");
  }
}
console.log("Flips, follow-ups, grabs, grinds, manuals, combos, star moves, big air and poses passed.");
