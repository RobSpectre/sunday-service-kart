import assert from "node:assert/strict";
import { Group, MeshStandardMaterial, Quaternion, Vector3 } from "three";
import {
  coast, dodged, dodging, evading, footSpeed, GUARD, JOG, JUMP, LEAP, leaping, ROLL, ROLL_PRESS, ROLL_REFILL, rolling,
  rollReady, RUN, SLIDE, SLIDE_PRESS, SLIDE_REFILL, slideReady, sliding,
} from "./footwork.js";
import { ledBack, recover, resetKart, runBack, slideAboard, splash, startKart, stopped, switchKart, tumble, walk } from "./kart-party.js";
import { paintballs } from "./paintballs.js";
import { kartRig } from "./kart-rig.js";
import { runningPose } from "./foot-poses.js";
import { markers } from "./paint-markers.js";
import { padState } from "./gamepad.js";
import { crossFlag, raceLaps, rollOut } from "./race-finish.js";
import { circuit } from "./courses.js";
import { bridges } from "./elevation.js";
import { cloudCarnival, suzuka } from "./catalog.js";
import { play, previewFrames } from "./race.js";
import { vehicle, names } from "./models.js";

// Just enough of a page to build courses and run the race loop.
const element = () => {
  const children = [], found = new Map();
  return { children, dataset: {}, style: { setProperty() {} }, isConnected: true,
    classList: { add() {}, remove() {}, toggle() {} }, setAttribute() {}, remove() {},
    querySelector: s => s === "#map" ? null : found.get(s) ?? found.set(s, element()).get(s),
    append(child) { children.push(child); },
    getContext() {
      const ctx = { clearRect() {}, stroke() {}, beginPath() {}, arc() {}, fill() {} };
      if (this.width === 4096) Object.assign(ctx, { ellipse() {}, lineTo() {}, moveTo() {}, fillRect() {},
        createLinearGradient: () => ({ addColorStop() {} }) });
      return ctx;
    } };
};
let frame, now = 0;
Object.defineProperty(performance, "now", { value: () => now });
Object.assign(globalThis, {
  innerWidth: 1000, innerHeight: 640, devicePixelRatio: 1,
  Path2D: class { lineTo() {} closePath() {} },
  requestAnimationFrame(fn) { frame = fn; return 1; }, cancelAnimationFrame() {},
  document: { ...element(), createElement: element, querySelectorAll: () => [] },
  window: new EventTarget(),
});

const dt = 1 / 60;
const near = (a, b, slack, text) => assert.ok(Math.abs(a - b) <= slack, `${text}: ${a} is not about ${b}`);
const flat = (extra = {}) => ({ length: 3000, height: () => 0, cuts: [], pads: [], stations: [],
  wrap: d => (d % 3000 + 3000) % 3000,
  frame: (d, x = 0) => ({ pos: new Vector3(-x, 0, d), f: new Vector3(0,0,1), side: new Vector3(-1,0,0), yaw: 0, grade: 0, cross: 0 }),
  ...extra });
const road = flat();
function racer(id, d = 100, x = 0) {
  const r = { id, count: id, d, x, v: 0, base: new Group(), cut: null, height: 0, boost: 0, coins: 5, travel: 0, aim: 0, lap: 1 };
  startKart(r);
  return r;
}
function walker(id = 6, d = 100) {
  const r = racer(id, d);
  switchKart(r, [r], 0);
  assert.ok(r.onFoot);
  r.x = 0;
  return r;
}
// Ticks of the same input, with a press on the first one.
function go(r, ticks, { side = 0, forward = 1, press = 0, hold = false, route = road, each } = {}) {
  for (let i = 0; i < ticks; i++) {
    walk(r, route, dt, side, forward, i ? 0 : press, hold);
    each?.(i + 1);
  }
}

// A jog at once and a full run half a second later, in any direction.
{
  const r = walker();
  go(r, 5);
  near(footSpeed(r), JOG, 1.2, "Jog");
  go(r, 27);
  near(footSpeed(r), RUN, .1, "Full run");
  go(r, 60, { side: 1, forward: 1 });
  near(footSpeed(r), RUN, .01, "No faster on the diagonal");
  go(r, 3, { forward: -1 });
  assert.ok(footSpeed(r) < RUN - 3, "Turning round starts the run again");
  go(r, 30, { forward: 0 });
  assert.equal(footSpeed(r), 0);
  // A gentle push of the stick is a stroll.
  go(r, 60, { side: 0, forward: .4 });
  near(footSpeed(r), .4 * JOG, .1, "Stroll");
}

// Tap for a hop, hold for a leap, and steer all the way.
function jump(hold, side = 0) {
  const r = walker();
  go(r, 40);
  const x = r.x, d = r.d;
  let top = 0, over = 0, ticks = 0;
  walk(r, road, dt, side, 1, JUMP, true);
  while (leaping(r)) {
    walk(r, road, dt, side, 1, 0, ticks++ < hold);
    top = Math.max(top, r.height);
    if (r.height > 1.5) over += footSpeed(r) * dt;
    assert.ok(ticks < 200);
  }
  assert.equal(r.height, 0);
  return { top, over, ticks, along: r.d - d, across: r.x - x };
}
const hop = jump(2), leap = jump(200), swerve = jump(200, 1);
near(leap.top, LEAP, .08, "Leap");
assert.ok(hop.top > .35 && hop.top < 1.1, "Hop " + hop.top);
assert.ok(leap.over > 4.4, "A leap clears a parked kart, " + leap.over);
assert.ok(leap.ticks < 55 && hop.ticks < 30);
assert.ok(swerve.across > 5, "Steered in the air");

// The slide goes the way the driver was going, spends itself and refills.
function slide(route = road) {
  const r = walker();
  go(r, 40);
  const { x, d } = r;
  let first = 0, ticks = 0;
  walk(r, route, dt, -1, 0, SLIDE_PRESS);
  while (sliding(r)) {
    first ||= footSpeed(r);
    ticks++;
    walk(r, route, dt, 0, 1);
  }
  return { r, first, ticks, along: r.d - d, across: r.x - x };
}
const long = slide();
near(long.ticks / 60, SLIDE, .02, "Slide time");
assert.ok(long.first > 18 && long.along > 6 && long.along < 9, "Slide " + JSON.stringify([long.first, long.along]));
assert.ok(Math.abs(long.across) < .6, "A slide carries straight on");
assert.ok(slideReady(long.r) < 1);
go(long.r, 1, { press: SLIDE_PRESS });
go(long.r, 5);
assert.ok(!sliding(long.r), "Not ready yet");
go(long.r, Math.ceil(SLIDE_REFILL * 60));
assert.equal(slideReady(long.r), 1);

// The roll goes where they push, or up the road.
function roll(side, forward, before = 40) {
  const r = walker();
  go(r, before);
  const { x, d } = r;
  let ticks = 0, safe = 0;
  walk(r, road, dt, side, forward, ROLL_PRESS);
  while (rolling(r)) {
    ticks++;
    if (dodging(r)) safe++;
    walk(r, road, dt, side, forward);
  }
  return { r, ticks, safe, along: r.d - d, across: r.x - x };
}
for (const [side, forward] of [[0,1],[1,0],[-1,0],[0,-1],[1,1],[0,0]]) for (const before of [0, 40]) {
  const { r, ticks, safe, along, across } = roll(side, forward, before);
  near(ticks / 60, ROLL, .02, "Roll time");
  near(safe / 60, GUARD, .02, "Nothing hits the first part of a roll");
  const far = Math.hypot(along, across);
  assert.ok(far > 6 && far < 7, "Roll " + far);
  const n = Math.hypot(side, forward) || 1;
  near(across / far, side / n, .05, "Roll across");
  near(along / far, (side || forward ? forward : 1) / n, .05, "Roll along");
  assert.ok(rollReady(r) < 1);
  if (side || forward) near(footSpeed(r), RUN, 2, "Comes up running");
}
assert.ok(ROLL_REFILL - ROLL > .8 && ROLL_REFILL - ROLL < 1.1, "Ready about a second later");

// Presses in the air wait for the landing. Jump gets out of a slide.
for (const [press, doing] of [[SLIDE_PRESS, sliding], [ROLL_PRESS, rolling], [JUMP, leaping]]) {
  const r = walker();
  go(r, 30);
  go(r, 1, { press: JUMP, hold: true });
  while (r.foot.lift > -8) go(r, 1, { hold: true });
  go(r, 1, { press });
  assert.ok(leaping(r) && !r.foot.move);
  let done = false;
  go(r, 14, { each: () => done ||= doing(r) && r.foot.landed < .3 });
  assert.ok(done, "Landing move " + press);
}
{
  const r = walker();
  go(r, 30);
  go(r, 8, { press: SLIDE_PRESS });
  assert.ok(sliding(r));
  go(r, 1, { press: JUMP });
  assert.ok(leaping(r) && !sliding(r) && r.height > 0);
  // A slide or roll asked for anywhere in the air comes with the landing. A
  // second jump much too early is forgotten.
  for (const press of [ROLL_PRESS, SLIDE_PRESS, JUMP]) {
    const early = walker();
    go(early, 1, { press: JUMP, hold: true });
    go(early, 2, { hold: true, press });
    while (leaping(early)) go(early, 1, { hold: true });
    go(early, 2);
    assert.equal(rolling(early), press === ROLL_PRESS);
    assert.equal(sliding(early), press === SLIDE_PRESS);
    assert.ok(!leaping(early));
  }
}

// Mashing everything stays in bounds and plays out the same every time.
function mash(seed, ticks = 1800) {
  let state = seed;
  const rand = () => (state = (Math.imul(state, 1664525) + 1013904223) >>> 0) / 2 ** 32;
  const r = walker();
  let slides = 0, rolls = 0, was = null, last = [];
  for (let i = 0; i < ticks; i++) {
    const press = rand() < .3 ? [1, 2, 4, 6, 16, 17, 20, 22][Math.floor(rand() * 8)] : 0;
    if (i % 12 === 0) last = [Math.round(rand() * 2 - 1), Math.round(rand() * 2 - 1)];
    walk(r, road, dt, ...last, press, rand() < .5);
    assert.ok(r.height >= 0 && r.height <= LEAP + .1 && Number.isFinite(r.d + r.x + r.height));
    assert.ok(footSpeed(r) <= 24.01 && Math.abs(r.x) <= 13);
    if (r.foot.move !== was) {
      if (r.foot.move === "slide") slides++;
      if (r.foot.move === "roll") rolls++;
    }
    was = r.foot.move;
  }
  assert.ok(slides && slides <= ticks / 60 / SLIDE_REFILL + 1 && rolls && rolls <= ticks / 60 / ROLL_REFILL + 1);
  return [r.d, r.x, r.height, slides, rolls];
}
for (const seed of [1, 7, 42]) assert.deepEqual(mash(seed), mash(seed));

// A slide ends in the driving seat of any kart within reach of the door.
for (const [id, seated] of [[6, false], [7, false], [7, true]]) {
  const a = racer(6, 100), b = racer(7, 130), all = [a, b, racer(8, 160)];
  switchKart(a, all, 0);
  if (!seated) switchKart(b, all, 0);
  const door = id === 6 ? 100 : 130;
  let time = 2, ticks = 0;
  Object.assign(a, { x: 0, d: door - 14 });
  go(a, 32);
  Object.assign(a, { x: .6, d: door - 7 });
  walk(a, road, dt, 0, 1, SLIDE_PRESS);
  while (sliding(a) && !slideAboard(a, all, time += dt)) {
    walk(a, road, dt, 0, 1);
    ticks++;
  }
  assert.ok(!a.onFoot && a.kart.id === id && a.d === door, "Slid into kart " + id);
  assert.ok(ticks > 8, "Not from across the road");
  assert.equal(a.kartNote, id === 6 ? "Slid right in!" : "Kart swap!");
  assert.equal(a.foot, null);
  assert.equal(new Set(all.map(r => r.kart)).size, 3);
}
{
  // Running past is not sliding, and nobody gets into two karts at once.
  const a = racer(6, 100);
  switchKart(a, [a], 0);
  a.d = 98;
  let time = 2;
  go(a, 20, { each: () => assert.ok(!slideAboard(a, [a], time += dt)) });
  // Straight after hopping out the door stays shut for a moment.
  const b = racer(6, 100);
  b.swapUntil = 5;
  b.onFoot = true;
  walk(b, road, dt, 0, 1, SLIDE_PRESS);
  assert.ok(sliding(b) && !slideAboard(b, [b], 1) && b.onFoot);
}

// Over the line in the middle of any move, at every engine speed. Nobody
// stops in the air and the clock reads the crossing.
for (const press of [0, JUMP, SLIDE_PRESS, ROLL_PRESS]) for (let lead = 1; lead < 24; lead += 3) {
  const r = walker(6, road.length - 12);
  r.lap = raceLaps;
  r.d = road.length - 12;
  let time = 50, sent = false;
  for (let i = 0; i < 200 && r.finished == null; i++) {
    const old = r.d, oldX = r.x;
    const now = !sent && road.length - r.d < lead * .4;
    sent ||= now;
    walk(r, road, dt, 0, 1, now ? press : 0, true);
    crossFlag(r, old, oldX, road.length, time += dt, dt);
  }
  assert.ok(r.finished > 50 && r.finished <= time, "Finished during " + press);
  r.v = footSpeed(r);
  for (let i = 0; i < 90; i++) {
    rollOut(r, dt);
    coast(r, dt);
  }
  assert.equal(r.height, 0);
  assert.ok(!leaping(r) && !r.foot.move, "Back on their feet");
}

// Thrown out just before the line, a driver runs back to the kart and never
// over the line. Every move works on the way and wins no distance.
for (const cpu of [false, true]) for (const press of [0, JUMP, SLIDE_PRESS, ROLL_PRESS]) for (const id of [6, 7]) {
  const r = racer(id, road.length - 3);
  r.v = 25;
  r.lap = raceLaps;
  splash(r, { driver: 200, kart: 0 }, 1);
  assert.ok(stopped(r));
  let time = 1, back = null;
  for (let i = 0; i < 900 && (r.onFoot || r.ejection); i++) {
    time += dt;
    recover(r, time, cpu);
    tumble(r, road, time, dt);
    if (r.ejection) continue;
    back ??= time;
    assert.ok(r.returning || !r.onFoot);
    if (cpu) runBack(r, road, [r], time, dt);
    else {
      // Straight past the line first, then home.
      const away = time < back + 1;
      walk(r, road, dt, away ? 0 : Math.sign(r.kart.x - r.x) * Math.min(1, Math.abs(r.kart.x - r.x)),
        away ? 1 : Math.sign(r.kart.d - r.d) * Math.min(1, Math.abs(r.kart.d - r.d)), i % 9 ? 0 : press, true);
      if (!away && r.onFoot) switchKart(r, [r], time);
    }
    assert.ok(r.d < road.length, "Ran over the line without the kart");
  }
  // The empty kart rolled on a little, but not over the line either.
  assert.ok(!r.onFoot && !r.returning && r.d >= road.length - 3 && r.d < road.length, "Back in the kart at " + r.d);
  if (cpu) assert.ok(time - back < 2.5, "Computer drivers hurry back, " + (time - back));
}

// Gas alone brings a child with steering help back in. Whoever looks for the
// kart by themselves and never finds it gets a spare.
for (const assisted of [true, false]) for (const id of [6, 7]) for (const x of [-4, 0, 4]) {
  const r = Object.assign(racer(id, 60), { x, v: 45, assisted });
  splash(r, { driver: 200, kart: 0 }, 1);
  let time = 1, landed = null;
  while (r.onFoot || r.ejection) {
    time += dt;
    recover(r, time, false);
    tumble(r, road, time, dt);
    if (r.ejection || !r.onFoot) continue;
    landed ??= time;
    if (ledBack(r, 1, 0)) runBack(r, road, [r], time, dt);
    else walk(r, road, dt, 0, 1);
    assert.ok(!ledBack(r, 1, 1) && !ledBack(r, -1, 0), "Whoever steers goes their own way");
    assert.ok(time - landed < (assisted ? 3 : 6.1), "Still on foot after " + (time - landed));
  }
  assert.ok(!r.returning && r.kart.hp && r.driverHP);
}

// A ramp is there to leap from.
{
  const route = flat({ pads: [{ type: "ramp", d: 130, x: 0 }] });
  const tops = [false, true].map(jumping => {
    const r = walker(6, 100);
    r.d = 100;
    let top = 0, sent = false;
    for (let i = 0; i < 240; i++) {
      const now = jumping && !sent && r.d > 135;
      sent ||= now;
      walk(r, route, dt, 0, 1, now ? JUMP : 0, true);
      top = Math.max(top, r.height);
    }
    assert.equal(r.height, 0);
    return top;
  });
  assert.ok(tops[0] > .8 && tops[0] < 1.6, "Ran up the ramp " + tops[0]);
  assert.ok(tops[1] > LEAP + .8 && tops[1] < 5, "Leapt off the ramp " + tops[1]);
}

// Every course with a bridge over water or over the road. Whatever a
// child presses there, nobody ends up in the water or off the side.
for (const where of [...Object.keys(bridges).map(Number), suzuka]) {
  const route = circuit(new Group(), where);
  const middle = route.bridge?.center ?? route.deck.center;
  let kept = 0;
  const out = (x, d) => {
    if (Math.abs(x) <= 8.2) return false;
    const { pos } = route.frame(route.wrap(d), x);
    return !!(route.onDeck?.(route.wrap(d)) || route.wet?.(pos.x, pos.z));
  };
  for (const from of [middle - 60, middle - 25, middle]) for (const side of [-1, 1]) {
    const r = walker();
    r.d = from;
    for (let i = 0; i < 300; i++) {
      r.d = route.wrap(r.d);
      walk(r, route, dt, side, i % 100 < 50 ? 1 : .2, [0, 0, SLIDE_PRESS, 0, ROLL_PRESS, JUMP][i % 6], i % 40 < 20);
      assert.ok(!out(r.x, r.d), "Off the edge on course " + where + " at " + r.d);
      if (out(r.x + side * .5, r.d)) kept++;
    }
  }
  assert.ok(kept, "Never came near the edge on course " + where);
}

// Paint. A roll and a slide make it miss, standing still doesn't.
function shot(defence, gun = markers.find(m => !m.burst)) {
  const scene = new Group(), a = racer(6, 100), b = racer(7, 118), all = [a, b];
  const match = paintballs(scene, road, all, a, () => {});
  for (const r of all) switchKart(r, all, 0);
  Object.assign(a, { x: 0, d: 100, marker: gun });
  Object.assign(b, { x: 0, d: 118 });
  let time = 2;
  match.shoot(a, time);
  let sent = false;
  for (let i = 0; i < 60; i++) {
    time += dt;
    const close = 18 / gun.speed * 60 - i < 9;
    walk(b, road, dt, 0, 0, defence && close && !sent ? defence : 0);
    sent ||= close;
    // Stay in the line of fire, so only the move can save them.
    Object.assign(b, { x: 0, d: 118 });
    match.step(time, dt);
  }
  match.dispose();
  return b;
}
assert.ok(shot(0).driverHP < 100);
assert.equal(shot(ROLL_PRESS).driverHP, 100);
assert.equal(shot(ROLL_PRESS).kartNote, "Dodged!");
assert.equal(shot(SLIDE_PRESS).driverHP, 100);
assert.equal(shot(SLIDE_PRESS).kartNote, "Slid under!");
{
  // The end of a roll is no shelter, and one dodge is one cheer.
  const r = walker();
  go(r, 2, { press: ROLL_PRESS });
  assert.equal(dodged(r), "Dodged!");
  assert.equal(dodged(r), null);
  go(r, 21);
  assert.ok(rolling(r) && !evading(r));
}

// Computer drivers on foot see paint coming and roll clear now and then.
{
  let hits = 0, rolls = 0;
  const volleys = 12, scene = new Group();
  const a = racer(6, 100), b = racer(7, 118), all = [a, b];
  const match = paintballs(scene, road, all, a, () => {});
  for (const r of all) switchKart(r, all, 0);
  b.cpu = true;
  let time = 2;
  const gun = markers.find(m => !m.burst);
  for (let n = 0; n < volleys; n++) {
    Object.assign(a, { x: 0, d: 100, marker: gun, paintReady: 0 });
    Object.assign(b, { x: 0, d: 122, driverHP: 100 });
    match.shoot(a, time);
    let rolled = false;
    for (let i = 0; i < 100; i++) {
      walk(b, road, dt, 0, 0);
      rolled ||= rolling(b);
      match.step(time += dt, dt);
    }
    rolls += rolled;
    hits += b.driverHP < 100;
  }
  assert.ok(rolls >= volleys / 3 && rolls <= volleys * 2 / 3, "Rolled away from " + rolls);
  assert.equal(hits, volleys - rolls, "Every roll was in time");
  match.dispose();
}

// The blaster points at the sights in every pose but the roll.
{
  const id = 8, rig = kartRig(vehicle(id), id, new MeshStandardMaterial(), false, true), scene = new Group();
  const r = Object.assign(racer(id), { m: rig.m, head: rig.head, neck: rig.neck, arms: rig.arms, legs: rig.legs, rider: rig.rider, wheels: rig.wheels });
  r.base.add(rig.m);
  scene.add(r.base);
  const match = paintballs(scene, road, [r], r, () => {});
  switchKart(r, [r], 0);
  r.marker = markers[0];
  const seen = new Set(), way = new Vector3(), turn = new Quaternion();
  for (const aim of [0, .7, -2.5]) for (const press of [0, JUMP, SLIDE_PRESS, ROLL_PRESS]) {
    r.aim = aim;
    go(r, 90, { side: .5, press, hold: true, each: i => {
      runningPose(r, { travel: r.travel, height: r.height, lag: 0 }, dt);
      match.draw(r, i * dt, null);
      if (i % 5) return;
      if (rolling(r)) return seen.add("roll");
      seen.add(sliding(r) ? "slide" : leaping(r) ? "leap" : "run");
      const prop = r.m.children.find(c => c.isMesh && c.visible && Math.abs(c.scale.x - .54) < 1e-6);
      r.base.updateMatrixWorld(true);
      way.set(1, 0, 0).applyQuaternion(prop.getWorldQuaternion(turn));
      near(Math.atan2(-way.x, way.z), Math.atan2(Math.sin(aim), Math.cos(aim)), .02, "Barrel heading");
      near(way.y, 0, .02, "Barrel level");
    } });
  }
  assert.equal(seen.size, 4);
  match.dispose();
}

// Every controller layout keeps fire, kart, recall, throw and aim on foot.
{
  const pad = (...down) => ({ axes: [0,0,0,0], buttons: Array.from({ length: 17 }, (_, i) =>
    ({ pressed: down.includes(i), value: Number(down.includes(i)) })) });
  const table = { position: [[0, 5, 7], 1, 6], letters: [[0, 5, 7], 1, 6], classic: [[0, 5], 6, 1] };
  for (const [layout, [jumps, rollOn, fire]] of Object.entries(table)) {
    const has = (button, code, foot = true) => padState(pad(button), true, layout, foot).keys.has(code);
    for (const [button, code] of [...jumps.map(b => [b, "Space"]), [2, "Slide"], [rollOn, "Roll"],
      [fire, "KeyF"], [4, "KeyE"], [8, "KeyR"], [10, "KeyG"], [13, "ArrowDown"], [3, "KeyQ"], [12, "KeyQ"]])
      assert.ok(has(button, code), layout + " " + code);
    // One button, one job. Whatever hops in the kart still jumps on foot.
    for (let b = 0; b < 16; b++) {
      assert.ok(padState(pad(b), true, layout, true).keys.size <= 1, layout + " button " + b);
      const hops = has(b, "Space", false) || has(b, "ShiftRight", false);
      assert.ok(!hops || has(b, "Space"), layout + " lost a jump button");
    }
    assert.ok(![2, rollOn].some(b => has(b, "Slide", false) || has(b, "Roll", false)), "Pedals stay pedals in the kart");
  }
}

// The whole race loop, online. The same room on two screens that draw at
// different rates ends with every racer on exactly the same spot. `see` gets
// the driver of each screen and the whole scene, frame by frame.
const models = names.map((_, id) => vehicle(id));
function sameOnBoth(cc, queue, see) {
  const ends = [];
  for (const [who, step] of [[6, 1000 / 75], [7, 1000 / 24]]) {
    let scene;
    // The room sends sixty ticks a second. The first few wait in the buffer.
    // Keep scripted inputs relative to the start lights after the flyover.
    const room = Array.from({length: previewFrames}, () => [0, 0]).concat(queue());
    const q = room.splice(0, 5);
    const game = play({
      renderer: { shadowMap: { enabled: false }, setViewport() {}, setScissor() {}, setScissorTest() {}, getViewport() {},
        getScissor() {}, getScissorTest: () => false, getSize(out) { out.set(1000, 640); },
        domElement: new EventTarget(), render(s) { scene = s; } },
      cc, network: { cc, grid: [6, 7], seed: 42, queue: q, input() {} },
      grid: [6,7,8,9,1,2], models, where: cloudCarnival, who, plan: null, random: () => .25, shade: new Group(), beep() {},
    });
    const riders = [];
    for (let clock = 0, sent = 0; room.length;) {
      frame(now += step);
      for (clock += step * .06; sent < clock && room.length; sent++) q.push(room.shift());
      if (!riders.length) scene.traverse(o => { if (o.name === "rider") riders.push(o.parent); });
      see(riders);
    }
    // End both on the same tick, drawn at its very end.
    frame(now += 180);
    q.push(...queue().slice(0, 4));
    frame(now += 180);
    scene.updateMatrixWorld(true);
    ends.push(riders.map(m => m.parent.position.toArray().map(n => +n.toFixed(6))));
    game.dispose();
  }
  assert.equal(ends[0].length, 6);
  assert.deepEqual(ends[0], ends[1], "Screens disagree at " + cc + "cc");
}

// One driver hops out, runs, leaps, slides and rolls at every engine speed.
for (const cc of [50, 100, 200]) {
  const start = 190;
  const presses = new Map([[start, 32], [start + 50, 1], [start + 110, 6], [start + 175, 16], [start + 240, 1],
    [start + 262, 16], [start + 320, 6]]);
  let highest = 0;
  sameOnBoth(cc, () => Array.from({ length: 560 }, (_, tick) => {
    const bits = (presses.get(tick) ?? 0) << 5 | 1 << 14 | 1 << 23 | 1 | (tick % 90 < 25 ? 16 : 0);
    return [bits, bits | (tick % 70 < 20 ? 8 : 0)];
  }), ([rider]) => highest = Math.max(highest, rider.position.y));
  assert.ok(highest > 2.5, "Never leapt, " + highest);
}

// Brake to a stop on a ramp or halfway along its rail and keep holding. The
// kart still backs up, all the way past the grid.
for (const gas of [265, 285]) {
  let first, ahead, last;
  sameOnBoth(100, () => Array.from({ length: 620 }, (_, tick) => [1, tick < gas ? 1 : 2].map(bits => bits | 1 << 14 | 1 << 23)), ([, rider]) => {
    last = rider.parent.position.clone();
    first ??= last;
    if (!ahead && last.distanceTo(first) > 40) ahead = last.clone().sub(first);
  });
  assert.ok(last.sub(first).dot(ahead) < 0, "Stuck after " + gas + " ticks of gas");
}

// Two children on every button at once: tricks, wheelies, prizes, crashes,
// swaps, moves on foot and calls for help, all on top of each other.
{
  const over = new Set(), moods = [1, 2, 4, 17, 18, 20, 6, 16, 64, 64, 64, 32, 128, 256];
  const queue = () => {
    let seed = 7;
    const random = () => (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
    const held = [1, 1];
    return Array.from({ length: 1700 }, (_, tick) => held.map((_, j) => {
      if (tick % 14 === 7 * j) held[j] = (random() < .95 ? 1 : 2) | (random() < .3 ? 4 : random() < .4 ? 8 : 0) | (random() < .4 ? 16 : 0);
      const press = random() < .07 ? moods[Math.floor(random() * moods.length)] : 0;
      return held[j] | press << 5 | 1 << 14 | 1 << 23;
    }));
  };
  sameOnBoth(200, queue, riders => riders.forEach((m, i) => {
    if (1 - 2 * (m.quaternion.x ** 2 + m.quaternion.z ** 2) < -.5) over.add(i);
  }));
  assert.ok(over.size > 2, "Hardly anyone turned over");
}

console.log("On foot: run, jump, slide, roll, boarding, finish, water, paint, controllers and online play passed.");
