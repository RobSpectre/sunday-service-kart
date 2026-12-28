import assert from "node:assert/strict";
import { Group, Vector3 } from "three";
import { guideEntry } from "./item-guide.js";
import { markers } from "./paint-markers.js";
import { BIPLANE, GYROCOPTER } from "./aircraft-spots.js";
import { collect } from "./rewards.js";
import { itemEffects, moveProp } from "./item-effects.js";
import { crateEffects } from "./crate-effects.js";
import { drawItem, takeItem, items, itemIcons, itemReel, power, prizeWeight, spinTime, MALLET, BALLOON, BARREL, PAD, STORM } from "./pickups.js";
import { crateReach, kartItems } from "./kart-items.js";
import { startKart } from "./kart-party.js";

// Paused guide tracks the current tool, including sprite indices that differ from Unity.
{
  assert.equal(guideEntry(), undefined);
  const player = { ready: 8, reserve: { item: 6, ready: 1 } };
  const current = (time = 8) => guideEntry({ player, time });
  assert.equal(current(), undefined);
  for (const [id, name] of items.entries()) {
    player.item = id;
    assert.equal(current(7.99), undefined, "Spinning prize stays private");
    assert.equal(current().entry.name.toLowerCase(), name.toLowerCase());
    assert.equal(current().status, "HELD");
  }
  player.onFoot = true;
  assert.equal(current().entry.name, "Storm Chaser");
  for (const marker of markers) {
    player.marker = marker;
    assert.equal(current().entry.name, marker.name);
    assert.equal(current().status, "EQUIPPED");
  }
  player.onFoot = false;
  assert.equal(current().entry.name, "Storm Chaser");
  player.flying = true;
  for (const [kind, name] of [[BIPLANE, "Wing guns"], [GYROCOPTER, "Air cannon"]]) {
    player.craft = { kind };
    assert.equal(current().entry.name, name);
    assert.equal(current().status, "EQUIPPED");
  }
}
const strength = item => item === STORM ? 4 : power[item];
function roll(seed, place, racers = 12, count = 20) {
  const r = { count: 0, id: seed % 12 };
  return Array.from({length: count}, (_, i) => {
    drawItem(r, seed, i * 2, { place, racers });
    assert.equal(r.ready, r.rolled + spinTime);
    if (r.item === 9) assert.equal(r.peppers, 3);
    const { item } = r;
    takeItem(r, r.ready, true);
    return item;
  });
}
assert.deepEqual(roll(87, 5), roll(87, 5));
assert.notDeepEqual(roll(87, 5), roll(88, 5));

// The front gets peels and small boosts, the back gets the big prizes, with
// a steady climb in between on any size of grid.
const mean = values => values.reduce((a, b) => a + b) / values.length;
for (let racers = 2; racers <= 12; racers++) {
  let previous = -1;
  for (let place = 1; place <= racers; place++) {
    const weights = power.map((_, i) => prizeWeight(i, place, racers));
    assert.equal(weights[6], 0, "Cowbell before lap two");
    for (const lap of [2, 3]) assert.equal(2 * prizeWeight(6, place, racers, lap), weights[3]);
    const total = weights.reduce((a, b) => a + b);
    const share = match => weights.reduce((sum, w, i) => sum + (match(power[i]) ? w : 0), 0) / total;
    const average = weights.reduce((sum, w, i) => sum + w * power[i], 0) / total;
    assert.ok(average > previous + .02, "Prize power fell in place " + place + "/" + racers);
    previous = average;
    if (place === 1) assert.equal(share(p => p > 1), 0, "Strong prize for the leader");
    if (place === racers) assert.ok(share(p => p === 0) < .06 && share(p => p > 2) > .7);
  }
}
let weakest = -1;
for (let place = 1; place <= 12; place++) {
  const all = [];
  for (let seed = 0; seed < 60; seed++) {
    const hand = roll(seed, place);
    hand.forEach((item, i) => assert.ok(!hand.slice(Math.max(0, i - 3), i).includes(item), "Repeated prize"));
    all.push(...hand);
  }
  const average = mean(all.map(strength));
  assert.ok(average > weakest, "Average prize got weaker in place " + place);
  weakest = average;
  assert.ok(!all.includes(6), "Cowbell rolled on lap one");
  assert.ok(new Set(all).size >= 6);
  if (place === 1) assert.ok(all.every(item => strength(item) < 2));
  if (place === 12) assert.ok(all.filter(item => strength(item) === 0).length < all.length * .08);
}
// PickupTests.cs has the same hands, from the desktop game's table.
{
  const hand = (place, lap) => {
    const r = { id: 6, lap };
    return Array.from({length: 12}, (_, i) => {
      drawItem(r, 42, i, { place, racers: 12 });
      const { item } = r;
      r.item = null;
      return item;
    });
  };
  assert.deepEqual(hand(1, 1), [3,12,0,1,10,12,3,1,0,12,10,11]);
  assert.deepEqual(hand(12, 1), [7,16,4,5,9,14,4,5,3,15,8,9]);
  assert.deepEqual(hand(1, 2), [3,12,1,6,10,12,1,3,0,12,10,11]);
  assert.deepEqual(hand(12, 2), [6,16,4,5,9,14,4,5,3,15,8,9]);
}

// The reserve uses the driver's lap at pickup, even when the first slot is still rolling.
for (const lap of [1, 2]) {
  const r = { id: 6, lap: 1 };
  drawItem(r, 30, 0, { place: 1, racers: 12 });
  r.lap = lap;
  drawItem(r, 30, .1, { place: 1, racers: 12 });
  assert.equal(r.item, 11);
  assert.equal(r.reserve.item === 6, lap === 2);
}

// Double crates preserve both spin clocks and consume a single RNG draw each.
const slots = { id: 0, count: 0 };
assert.ok(drawItem(slots, 3, 1) && drawItem(slots, 3, 1.5));
assert.notEqual(slots.item, slots.reserve.item);
slots.item = 9;
slots.peppers = 3;
Object.assign(slots.reserve, { item: 0, peppers: 0 });
assert.equal(drawItem(slots, 3, 2), false);
assert.equal(slots.drawCount, 2);
assert.equal(slots.count, 0, "Drawing never changes the grid seat");
assert.equal(takeItem(slots, 2, true), null, "Can't skip a reel");
assert.equal(takeItem(slots, 2.1), 9);
assert.equal(slots.peppers, 2);
assert.equal(takeItem(slots, 2.2, true), 9);
assert.equal(slots.item, 0);
assert.equal(slots.ready, 1.5 + spinTime);
assert.equal(takeItem(slots, 2.4), null);
assert.ok(drawItem(slots, 3, 2.5));
slots.reserve.item = 2;
assert.equal(takeItem(slots, 4), 0);
assert.equal(takeItem(slots, 4), 2);
assert.equal(slots.item, null);

// Verify the DOM reel moves while awarding the same underlying item across frame rates.
const strip = { style: {} }, spare = {},
  label = {};
const btn = {
  ownerDocument: {},
  dataset: {},
  querySelector: (s) =>
    s === ".reel-strip" ? strip : s === ".loot-name" ? label : s === ".reel-reserve" ? spare : {},
};
const draw = itemReel(btn, () => {});
const driver = { id: 1, count: 0 };
drawItem(driver, 74, 1);
draw(driver, 1.1, false);
assert.equal(btn.disabled, true);
const transform = strip.style.transform;
draw(driver, 1.4, false);
assert.notEqual(transform, strip.style.transform);
assert.equal(label.textContent, "Rolling…");
draw(driver, 1 + spinTime, false);
assert.equal(btn.disabled, false);
assert.ok(strip.innerHTML.includes("--loot" + driver.item + ")"));
assert.ok(label.textContent.startsWith(items[driver.item]));
drawItem(driver, 74, 3);
draw(driver, 3.2, false);
assert.equal(spare.innerHTML, "?");
draw(driver, 4.1, false);
assert.ok(spare.innerHTML.includes("--loot" + driver.reserve.item + ")"));
const next = driver.reserve.item;
takeItem(driver, 4.2, true);
draw(driver, 4.3, false);
assert.ok(spare.hidden && strip.innerHTML.includes("--loot" + next + ")"));
draw({ item: 3, ciders: 3 }, -2, true);
assert.equal(label.textContent, "Hot cider ×3 · F");
for (const id of [11, 12]) {
  draw({ item: id, ready: 1 }, 2, false, "LB");
  assert.match(label.textContent, /fires backward · LB/);
  assert.equal(btn.dataset.count, "▼");
  assert.equal(btn.dataset.item, id);
  assert.ok(strip.innerHTML.includes("--loot" + id + ")"));
}
draw({ item: null }, 3, false, "LB");
assert.equal(btn.dataset.count, "");
assert.ok(strip.innerHTML.includes("--loot" + items.length + ")"));
const icons = new Map();
globalThis.document = {
  querySelector: () => ({
    style: { setProperty: (key, url) => icons.set(key, url) },
  }),
};
itemIcons();
delete globalThis.document;
assert.equal(icons.size, items.length + 1);
assert.equal(new Set(icons.values()).size, icons.size);

const scene = new Group(),
  me = { base: new Group(), height: 0 };
const route = {
  pads: [],
  frame: (d, x) => ({ pos: new Vector3(x, 0, d), yaw: 0 }),
  wrap: (n) => n,
};
const fx = itemEffects(scene, route, me, true);
for (const i of items.keys()) {
  me.item = i;
  me.ready = 0.18;
  fx.draw(0.25, [me]);
  const model = fx.model(i);
  moveProp({ model, type: i, x: 0, d: 12, start: 0, lane: 1 }, 0.3, route);
  model.updateMatrixWorld();
  model.traverse((m) => {
    assert.ok(m.matrixWorld.elements.every(Number.isFinite));
    assert.ok(m.geometry.attributes.position.array.every(Number.isFinite));
  });
}
assert.notEqual(fx.model(11).geometry, fx.model("puddle").geometry);
assert.notEqual(fx.model(12).geometry, fx.model(4).children[0].geometry);
// Both new items are rear-facing at touchdown. Follow a descending distance
// through successive passes to exercise their motion trails and edge cases.
Object.assign(me, { d: 10, x: 0, cut: null, item: null });
for (const type of [11, 12]) {
  const model = fx.model(type);
  const o = { type, model, d: 35, x: 0, cut: null, start: 0 };
  moveProp(o, 0, route);
  assert.ok(new Vector3(0, 0, -1).applyQuaternion(model.quaternion).z < -0.98);
  const ground = model.position.y;
  let high = 0;
  fx.activate(me, type, 0);
  for (let step = 1; step <= 42; step++) {
    const time = step / 60;
    o.d -= 1;
    o.x = 2 * Math.sin(time * 4);
    moveProp(o, time, route);
    high = Math.max(high, model.position.y);
    fx.draw(time, [me], [o]);
    assert.ok(model.userData.trail.length <= 7);
    scene.traverseVisible((m) => {
      if (!m.isInstancedMesh) return;
      assert.ok(m.instanceColor.array.every(Number.isFinite));
      assert.ok(m.instanceMatrix.array.every(Number.isFinite));
    });
  }
  assert.ok(high - ground > 1);
}
fx.dispose();
assert.equal(scene.children.length, 0);
// These pickups are per driver. A rival hitting the same crate must not
// remove it from the local view, even when both drivers share a lane.
const crateRoute = { ...route, pads: [{ d: 12, type: "crate" }] };
const crates = crateEffects(scene, crateRoute, me, false);
const rival = {
  ...me,
  base: new Group(),
  rolled: 0.98,
  crate: { d: 12, x: 0 },
};
const fronts = scene.children.find((o) => o.material.isMeshPhongMaterial);
crates.draw(1, [me, rival]);
assert.equal(fronts.count, 3);
me.rolled = 1;
me.crate = { d: 12, x: -4 };
crates.draw(1.01, [me, rival]);
assert.equal(fronts.count, 2);
for (const child of scene.children) {
  assert.ok(child.count <= child.instanceMatrix.count);
  assert.ok(child.instanceMatrix.array.every(Number.isFinite));
}
crates.draw(2.02, [me, rival]);
assert.equal(fronts.count, 3);
crates.dispose();
assert.equal(scene.children.length, 0);
const r = { x: 4.8, cut: null, d: 8, v: 31, topSpeed: 76, boost: 0 };
const coin = { x: -4, d: 7, cut: null, next: 0 };
assert.ok(!collect(r, [coin], route, 6, 1));
r.magnet = 8;
assert.ok(collect(r, [coin], route, 6, 1));
assert.equal(r.coins, 1);
assert.ok(r.boost > 1);

function setup() {
  const racers = [6,7,8,9].map((id, i) => {
    const racer = { id, count: i, base: new Group(), d: 100 - 20*i, x: 0, cut: null,
      coins: 5, height: 0, v: 20, boost: 0 };
    startKart(racer);
    return racer;
  });
  const course = { ...route, length: 1000, cuts: [], wrap: d => ((d % 1000) + 1000) % 1000 };
  const game = kartItems(scene, course, racers, [racers[3]], 42, () => {}, () => {});
  return { game, racers };
}
for (const type of [MALLET, BALLOON, BARREL, PAD, STORM]) {
  const { game, racers: [lead, shield, runner, owner] } = setup();
  Object.assign(owner, { item: type, ready: 1 });
  lead.d = type === MALLET ? 46 : type === PAD ? 37 : type === STORM ? 110 : 64;
  shield.d = runner.d = lead.d;
  shield.shield = 30;
  runner.onFoot = true;
  game.use(owner, 1);
  for (let tick = 1; tick <= 180; tick++) {
    const time = 1 + tick / 60;
    game.step(time, 1 / 60);
    game.draw(time);
    if (type === PAD && tick < 36) assert.ok(!lead.crash);
    if (type === STORM && tick < 171) assert.ok(!lead.crash);
  }
  assert.equal(lead.impactItem, type, items[type]);
  assert.deepEqual([lead.coins, lead.kart.hp, lead.driverHP], [3,100,100]);
  assert.ok(lead.crash && ![owner, shield, runner].some(r => r.crash), items[type] + " threw the wrong racer");
  assert.deepEqual(lead.stains.map(s => s.paint), type === MALLET || type === STORM ? [] : [owner.id], "Paint from " + items[type]);
  assert.deepEqual([owner, shield, runner].flatMap(r => r.stains), []);
  game.dispose();
  assert.equal(scene.children.length, 0);
}
{
  const { game, racers: [lead, , , last] } = setup();
  const draw = (r, time) => {
    assert.ok(game.pick(r, r.d, time, r.count));
    return takeItem(r, time + spinTime, true);
  };
  for (let i = 0; i < 6; i++) {
    assert.notEqual(draw(last, i*2), STORM);
    assert.notEqual(draw(lead, 22 + i*2), STORM);
  }
  const prizes = Array.from({length: 30}, (_, i) => draw(last, 40 + 2*i));
  assert.equal(prizes.filter(id => id === STORM).length, 2, "Two catch-up draws across the race");
  game.dispose();
}
// A hop takes a crate along. Off a ramp a kart sails over it, and on a rail
// it is never close enough.
{
  const { game, racers: [r] } = setup();
  assert.ok(!game.pick(Object.assign(r, { air: .5, height: crateReach + .1 }), 100, 1, 0) && r.item == null);
  assert.ok(!game.pick(Object.assign(r, { air: 0, height: 0, rail: {} }), 100, 1, 0));
  assert.ok(game.pick(Object.assign(r, { rail: null, air: .5, height: .9 }), 100, 1, 0) && r.item != null);
  game.dispose();
}
console.log(
  "Prizes by place, on-foot prizes, reel timing, trial stock, pickup models and coin magnet passed.",
);
