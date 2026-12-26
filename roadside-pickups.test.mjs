import assert from "node:assert/strict";
import { Group, Vector3 } from "three";
import { clearStands, pickupRows, refill, roadsideView } from "./roadside-pickups.js";
import { box, cyl, group } from "./scenery-parts.js";
import { kartItems } from "./kart-items.js";
import { items, spinTime, MALLET, STORM } from "./pickups.js";
import { startKart, switchKart, walk } from "./kart-party.js";
import { collect } from "./rewards.js";
import { courseCurve } from "./routes.js";
import { localDesktopCircuits, racePads } from "./catalog.js";
import { placeStations, POP } from "./block-party.js";

const route = { length: 2400, height: () => 0, cuts: [], stations: [],
  pads: [{ type: "crate", d: 500 }], wrap: d => (d % 2400 + 2400) % 2400,
  frame: (d, x = 0) => ({ pos: new Vector3(-x, 0, d), f: new Vector3(0,0,1), side: new Vector3(-1,0,0), yaw: 0, grade: 0, cross: 0 }) };
function setup() {
  const racers = [6,7,8,9].map((id, count) => {
    const r = { id, count, d: 200 - 30 * count, x: 0, cut: null, base: new Group(), coins: 5, v: 20,
      height: 0, hit: 0, boost: 0, travel: 0, aim: 0, m: null };
    startKart(r);
    return r;
  });
  const scene = new Group();
  return { racers, scene, game: kartItems(scene, route, racers, [racers[3]], 42, () => {}, () => {}) };
}

// Collect on foot only. One box refills for its driver after three seconds
// and is always full for everybody else.
{
  const { racers, game, scene } = setup();
  const [other,,, me] = racers, [box] = pickupRows(route).boxes;
  Object.assign(me, { d: box.d, x: box.x });
  assert.equal(game.forage(me, 1, 3), false, "Drive-through prize box");
  switchKart(me, racers, 1);
  Object.assign(me, { d: box.d, x: box.x });
  assert.ok(game.forage(me, 1, 3));
  assert.equal(me.ready, 1 + spinTime);
  assert.equal(game.forage(me, 1 + refill - .05, 3), false);
  switchKart(other, racers, 1);
  Object.assign(other, { d: box.d, x: box.x });
  assert.ok(game.forage(other, 1.5, 0), "Emptied by another driver");
  assert.ok(game.forage(me, 1 + refill, 3));
  assert.ok(me.reserve);
  assert.equal(game.forage(me, 9, 3), false, "Both hands are full");
  const view = roadsideView(scene, route);
  me.base.position.copy(box.pos);
  const crates = time => { view.draw(me, time); return scene.getObjectByName("Roadside pickups").children.at(-1).count; };
  assert.equal(crates(12) - crates(5), 1, "The empty box is still on show");
  view.dispose();
  // Boarding keeps both prizes.
  const { item, reserve } = me;
  Object.assign(me, { d: me.kart.d, x: me.kart.x });
  switchKart(me, racers, 10);
  assert.ok(!me.onFoot && me.item === item && me.reserve === reserve);
  game.dispose();
}

// Road crates work on foot, and so does every prize.
for (const type of items.keys()) for (const back of [false, true]) {
  const { racers, game } = setup();
  const me = racers[3];
  switchKart(me, racers, 1);
  Object.assign(me, { d: 500, x: 4 });
  assert.ok(game.forage(me, 1, 3), "Walker missed a road crate");
  Object.assign(me, { item: type, ready: 1, reserve: null, peppers: type === 9 ? 3 : 0, x: 11, aim: back ? Math.PI : 0 });
  const target = racers[0];
  Object.assign(target, { d: type === MALLET || type === 6 ? 503 : type === 1 || type === 16 ? (back ? 503 : 497) :
    back && type !== 11 && type !== 12 ? 486 : type === 11 || type === 12 ? 470 : 516, x: 11 });
  if ([7,8,11,12].includes(type)) target.x = 5;
  if (type === 4) target.x = 8;
  for (const r of racers.slice(1, 3)) r.finished = 1;
  game.use(me, 1);
  assert.equal(me.item, type === 9 ? 9 : null, items[type] + " did nothing on foot");
  const shoes = [3,5,9,10].includes(type);
  const start = me.d;
  for (let i = 0; i < 30; i++) walk(me, route, 1/60, 0, 1);
  assert.equal(me.d - start > 5.5, shoes, items[type] + " speed shoes");
  assert.equal(me.shield > 5, type === 5);
  assert.equal(me.boost, 0);
  for (let i = 1; i <= 240; i++) game.step(1 + i / 60, 1 / 60);
  if (!shoes && type !== 12) assert.ok(target.impact > 0, items[type] + (back ? " thrown back" : "") + " missed");
  game.step(20, 1 / 60);
  assert.equal(me.sprint ?? null, null);
  game.dispose();
}

// Coins by touch, or from further away with a magnet. No kart boost.
{
  const me = { onFoot: true, d: 50, x: 9, cut: null, coins: 0, hit: 0, v: 0, boost: 0 };
  const token = { d: 47, x: 0, cut: null, next: 0 };
  assert.ok(!collect(me, [token], route, 50, 1));
  me.magnet = 5;
  assert.ok(collect(me, [token], route, 50, 1) && me.coins === 1 && !me.boost && !me.v);
}

// A lamp steps aside, a fence opens and a building stays where it is.
{
  const world = new Group(), [a, b, c, d, e] = pickupRows(route).boxes.slice(6);
  const lamp = group(world, a.pos.x, 0, a.pos.z + .5);
  box(lamp, 0, 0, 3, 0, .3, 6, .3);
  const fence = group(world, b.pos.x, 0, b.pos.z);
  box(fence, 0, 0, .8, 0, .2, 1.6, 5);
  const shop = group(world, c.pos.x, 0, c.pos.z);
  box(shop, 0, 0, 4, 0, 9, 8, 12);
  const far = group(world, d.pos.x, 0, d.pos.z + 5);
  box(far, 0, 0, 3, 0, .3, 6, .3);
  // This lamp came with its pavement, which stays.
  const street = group(world, e.pos.x, 0, e.pos.z);
  const slab = box(street, 0, 0, .1, 0, 8, .2, 22);
  for (const [y, r, h] of [[3, .1, 6], [.7, .25, 1.4], [6.2, .5, .4]]) cyl(street, 0, 0, y, .3, r, h);
  const { moved, removed, blocked } = clearStands(world, route);
  assert.deepEqual([moved, removed, blocked.length], [2, 1, 1]);
  const light = world.children[4];
  assert.deepEqual(world.children, [lamp, shop, far, street, light]);
  assert.deepEqual(street.children, [slab]);
  assert.equal(light.children.length, 3);
  for (const part of light.children) {
    const p = new Vector3().setFromMatrixPosition(part.matrixWorld);
    assert.ok(Math.hypot(p.x - e.pos.x, p.z - e.pos.z) > 1.7);
  }
  const at = new Vector3().setFromMatrixPosition(lamp.matrix);
  assert.ok(at.z - a.pos.z > 1.7 && at.z - a.pos.z < 3 && at.x === a.pos.x);
  assert.equal(far.position.z, d.pos.z + 5);
}

// From any point on any road, a blaster and a prize are both a few seconds
// away at walking pace, clear of every lane.
let count = 0;
for (const { id, name } of localDesktopCircuits) {
  const course = courseCurve(id);
  course.pads = racePads(id, course);
  course.stations = placeStations(course, Array(6).fill(POP));
  const { blasters, boxes } = pickupRows(course);
  for (const list of [blasters, boxes]) {
    const near = (at, reach) => list.some(({ pos }) => (pos.x - at.x) ** 2 + (pos.z - at.z) ** 2 < reach ** 2);
    for (let d = 0; d < course.length; d += 6) assert.ok(near(course.point(d), 45), name + " at " + d);
    for (const cut of course.cuts) for (let u = 0; u <= 1; u += .04)
      assert.ok(near(cut.path.getPointAt(u), 45), name + " shortcut at " + u);
    assert.ok(list.filter(row => row.d < 40).length >= 4, name + " start");
    for (const s of course.stations)
      assert.ok(list.filter(row => row.d > s.d - 62 && row.d < s.d).length >= 2, name + " balloons");
  }
  for (let i = 1; i < blasters.length; i++) assert.notEqual(blasters[i].marker, blasters[i - 1].marker);
  const all = [...blasters, ...boxes];
  for (const [i, a] of all.entries()) for (let j = 0; j < i; j++)
    assert.ok(a.pos.distanceTo(all[j].pos) > 4.3, name + " overlapping pickups");
  count += all.length;
}
console.log("On-foot prizes, refills and " + count + " roadside pickups passed.");
